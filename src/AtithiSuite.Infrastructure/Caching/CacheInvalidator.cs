using AtithiSuite.Application.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Caching;

public sealed class CacheInvalidator : ICacheInvalidator
{
    private readonly IMemoryCache _memoryCache;
    private readonly IDistributedCache? _distributedCache;
    private readonly ICacheKeyBuilder _keyBuilder;
    private readonly CacheOptions _options;
    private readonly ILogger<CacheInvalidator> _logger;

    public CacheInvalidator(
        IMemoryCache memoryCache,
        ICacheKeyBuilder keyBuilder,
        IOptions<CacheOptions> options,
        ILogger<CacheInvalidator> logger,
        IDistributedCache? distributedCache = null)
    {
        _memoryCache = memoryCache;
        _distributedCache = distributedCache;
        _keyBuilder = keyBuilder;
        _options = options.Value;
        _options.ApplyDefaults();
        _logger = logger;
    }

    public async Task InvalidateAsync(
        CacheDomain domain,
        CacheKeyScope scope,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (!_options.IsDomainEnabled(domain))
        {
            return;
        }

        var generationKey = _keyBuilder.BuildGenerationKey(domain, scope);
        var generation = Guid.NewGuid().ToString("N");
        try
        {
            _memoryCache.Set(generationKey, generation, TimeSpan.FromHours(12));
            if (_distributedCache is not null && _options.Provider == CacheProviderMode.Redis)
            {
                await _distributedCache.SetStringAsync(generationKey, generation, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7)
                }, cancellationToken);
            }

            _logger.LogInformation(
                "{EventName}: invalidated {Domain} cache scope for {Reason}",
                CacheTelemetry.Invalidation,
                domain,
                string.IsNullOrWhiteSpace(reason) ? "unspecified" : reason.Trim());
        }
        catch (Exception ex) when (_options.ShouldFailOpen(domain))
        {
            CacheTelemetry.RecordFailOpen(ex);
            _logger.LogWarning(
                ex,
                "{EventName}: failed to invalidate {Domain} cache scope",
                CacheTelemetry.InvalidationError,
                domain);
        }
    }
}
