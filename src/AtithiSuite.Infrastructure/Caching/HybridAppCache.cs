using System.Diagnostics;
using System.Text.Json;
using AtithiSuite.Application.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Caching;

public sealed class HybridAppCache : IAppCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IMemoryCache _memoryCache;
    private readonly IDistributedCache? _distributedCache;
    private readonly ICacheKeyBuilder _keyBuilder;
    private readonly ILogger<HybridAppCache> _logger;
    private readonly CacheOptions _options;

    public HybridAppCache(
        IMemoryCache memoryCache,
        ICacheKeyBuilder keyBuilder,
        IOptions<CacheOptions> options,
        ILogger<HybridAppCache> logger,
        IDistributedCache? distributedCache = null)
    {
        _memoryCache = memoryCache;
        _distributedCache = distributedCache;
        _keyBuilder = keyBuilder;
        _logger = logger;
        _options = options.Value;
        _options.ApplyDefaults();
    }

    public async Task<CacheGetResult<T>> GetAsync<T>(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        CancellationToken cancellationToken = default)
    {
        if (!_options.IsDomainEnabled(domain))
        {
            LogBypass(domain, "domain-disabled");
            return CacheGetResult<T>.Bypass("Cache domain is disabled.");
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var key = await BuildKeyAsync(domain, scope, valueKey, cancellationToken);
            var keyHash = _keyBuilder.BuildValueHash(key);
            var domainOptions = _options.Domain(domain);

            if (UseMemoryLayer() && _memoryCache.TryGetValue<CacheEntryEnvelope<T>>(key, out var memoryEnvelope) && IsUsable(memoryEnvelope, domainOptions))
            {
                LogEvent(CacheTelemetry.Hit, domain, keyHash, stopwatch.ElapsedMilliseconds, "l1");
                return CacheGetResult<T>.Hit(memoryEnvelope!.Payload, keyHash);
            }

            if (_distributedCache is not null && _options.Provider == CacheProviderMode.Redis)
            {
                var json = await _distributedCache.GetStringAsync(key, cancellationToken);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    var envelope = JsonSerializer.Deserialize<CacheEntryEnvelope<T>>(json, JsonOptions);
                    if (IsUsable(envelope, domainOptions))
                    {
                        SetL1(key, envelope!, domainOptions);
                        LogEvent(CacheTelemetry.Hit, domain, keyHash, stopwatch.ElapsedMilliseconds, "l2");
                        return CacheGetResult<T>.Hit(envelope!.Payload, keyHash);
                    }
                }
            }

            LogEvent(CacheTelemetry.Miss, domain, keyHash, stopwatch.ElapsedMilliseconds, "miss");
            return CacheGetResult<T>.Miss("Cache entry was not found.", keyHash);
        }
        catch (Exception ex) when (_options.ShouldFailOpen(domain))
        {
            CacheTelemetry.RecordFailOpen(ex);
            LogError(domain, stopwatch.ElapsedMilliseconds, ex);
            return CacheGetResult<T>.Miss("Cache read failed; falling back to source data.");
        }
    }

    public async Task SetAsync<T>(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        T? value,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default)
    {
        if (!_options.IsDomainEnabled(domain))
        {
            LogBypass(domain, "domain-disabled");
            return;
        }

        var domainOptions = _options.Domain(domain);
        if (value is null && domainOptions.CacheNullValues != true)
        {
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var effectiveTtl = ttl ?? TimeSpan.FromSeconds(domainOptions.TtlSeconds);
            var envelope = new CacheEntryEnvelope<T>
            {
                SchemaVersion = _options.SchemaVersion,
                StoredOnUtc = DateTimeOffset.UtcNow,
                ExpiresOnUtc = DateTimeOffset.UtcNow.Add(effectiveTtl),
                HasValue = value is not null,
                Payload = value
            };
            var key = await BuildKeyAsync(domain, scope, valueKey, cancellationToken);
            var keyHash = _keyBuilder.BuildValueHash(key);

            SetL1(key, envelope, domainOptions, effectiveTtl);

            if (_distributedCache is not null && _options.Provider == CacheProviderMode.Redis)
            {
                var json = JsonSerializer.Serialize(envelope, JsonOptions);
                await _distributedCache.SetStringAsync(key, json, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = effectiveTtl
                }, cancellationToken);
            }

            LogEvent(CacheTelemetry.Set, domain, keyHash, stopwatch.ElapsedMilliseconds, "set");
        }
        catch (Exception ex) when (_options.ShouldFailOpen(domain))
        {
            CacheTelemetry.RecordFailOpen(ex);
            LogError(domain, stopwatch.ElapsedMilliseconds, ex);
        }
    }

    public async Task<T> GetOrCreateAsync<T>(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default)
    {
        var cached = await GetAsync<T>(domain, scope, valueKey, cancellationToken);
        if (cached.HasValue)
        {
            return cached.Value!;
        }

        var value = await factory(cancellationToken);
        await SetAsync(domain, scope, valueKey, value, ttl, cancellationToken);
        return value;
    }

    public async Task RemoveAsync(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        CancellationToken cancellationToken = default)
    {
        if (!_options.IsDomainEnabled(domain))
        {
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var key = await BuildKeyAsync(domain, scope, valueKey, cancellationToken);
            var keyHash = _keyBuilder.BuildValueHash(key);
            _memoryCache.Remove(key);
            if (_distributedCache is not null && _options.Provider == CacheProviderMode.Redis)
            {
                await _distributedCache.RemoveAsync(key, cancellationToken);
            }

            LogEvent(CacheTelemetry.Remove, domain, keyHash, stopwatch.ElapsedMilliseconds, "remove");
        }
        catch (Exception ex) when (_options.ShouldFailOpen(domain))
        {
            CacheTelemetry.RecordFailOpen(ex);
            LogError(domain, stopwatch.ElapsedMilliseconds, ex);
        }
    }

    private async Task<string> BuildKeyAsync(CacheDomain domain, CacheKeyScope scope, string valueKey, CancellationToken cancellationToken)
    {
        var generation = await ReadGenerationAsync(domain, scope, cancellationToken);
        return _keyBuilder.BuildKey(domain, scope, valueKey, generation);
    }

    private async Task<string> ReadGenerationAsync(CacheDomain domain, CacheKeyScope scope, CancellationToken cancellationToken)
    {
        var generations = new List<string>();
        foreach (var generationScope in GenerationScopes(scope))
        {
            generations.Add(await ReadSingleGenerationAsync(domain, generationScope, cancellationToken));
        }

        return string.Join('.', generations);
    }

    private async Task<string> ReadSingleGenerationAsync(CacheDomain domain, CacheKeyScope scope, CancellationToken cancellationToken)
    {
        var key = _keyBuilder.BuildGenerationKey(domain, scope);
        if (_memoryCache.TryGetValue<string>(key, out var memoryGeneration) && !string.IsNullOrWhiteSpace(memoryGeneration))
        {
            return memoryGeneration;
        }

        if (_distributedCache is not null && _options.Provider == CacheProviderMode.Redis)
        {
            var distributedGeneration = await _distributedCache.GetStringAsync(key, cancellationToken);
            if (!string.IsNullOrWhiteSpace(distributedGeneration))
            {
                _memoryCache.Set(key, distributedGeneration, TimeSpan.FromMinutes(5));
                return distributedGeneration;
            }
        }

        return "0";
    }

    private void SetL1<T>(string key, CacheEntryEnvelope<T> envelope, CacheDomainOptions domainOptions, TimeSpan? ttl = null)
    {
        if (!UseMemoryLayer())
        {
            return;
        }

        var l1Ttl = _options.Provider == CacheProviderMode.Memory
            ? ttl ?? TimeSpan.FromSeconds(domainOptions.TtlSeconds)
            : TimeSpan.FromSeconds(domainOptions.L1TtlSeconds ?? _options.L1.DefaultTtlSeconds);
        if (ttl.HasValue && ttl.Value < l1Ttl)
        {
            l1Ttl = ttl.Value;
        }

        _memoryCache.Set(key, envelope, l1Ttl);
    }

    private bool IsUsable<T>(CacheEntryEnvelope<T>? envelope, CacheDomainOptions domainOptions) =>
        envelope is not null &&
        envelope.SchemaVersion.Equals(_options.SchemaVersion, StringComparison.OrdinalIgnoreCase) &&
        envelope.ExpiresOnUtc > DateTimeOffset.UtcNow &&
        (envelope.HasValue || domainOptions.CacheNullValues == true);

    private bool UseMemoryLayer() =>
        _options.L1.Enabled || _options.Provider == CacheProviderMode.Memory;

    private static IReadOnlyList<CacheKeyScope> GenerationScopes(CacheKeyScope scope)
    {
        var scopes = new List<CacheKeyScope> { CacheKeyScope.Global };
        Add(scope with { RequestHash = null });
        Add(scope with { LanguageCode = null, RequestHash = null });
        Add(scope with { UserScope = null, RequestHash = null });
        Add(scope with { AccessScope = null, RequestHash = null });
        Add(scope);
        return scopes;

        void Add(CacheKeyScope candidate)
        {
            if (!scopes.Contains(candidate))
            {
                scopes.Add(candidate);
            }
        }
    }

    private void LogBypass(CacheDomain domain, string outcome) =>
        _logger.LogDebug("{EventName}: {Domain} bypassed with outcome {Outcome}", CacheTelemetry.Bypass, domain, outcome);

    private void LogEvent(string eventName, CacheDomain domain, string keyHash, long elapsedMs, string outcome) =>
        _logger.LogDebug(
            "{EventName}: {Domain} {Outcome} in {ElapsedMs}ms for {KeyHash}",
            eventName,
            domain,
            outcome,
            elapsedMs,
            keyHash);

    private void LogError(CacheDomain domain, long elapsedMs, Exception exception) =>
        _logger.LogWarning(
            exception,
            "{EventName}: {Domain} failed open after {ElapsedMs}ms",
            CacheTelemetry.Error,
            domain,
            elapsedMs);
}
