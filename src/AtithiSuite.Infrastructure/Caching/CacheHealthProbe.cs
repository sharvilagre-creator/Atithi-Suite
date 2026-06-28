using System.Diagnostics;
using AtithiSuite.Application.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Caching;

public sealed class CacheHealthProbe : ICacheHealthProbe
{
    private readonly IServiceProvider _services;
    private readonly CacheOptions _options;
    private readonly ILogger<CacheHealthProbe> _logger;

    public CacheHealthProbe(IServiceProvider services, IOptions<CacheOptions> options, ILogger<CacheHealthProbe> logger)
    {
        _services = services;
        _options = options.Value;
        _options.ApplyDefaults();
        _logger = logger;
    }

    public async Task<CacheHealthSnapshot> CheckAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var snapshot = new CacheHealthSnapshot
        {
            Enabled = _options.Enabled,
            Provider = _options.Provider.ToString(),
            FallbackCount = CacheTelemetry.CurrentFallbackCount,
            LastErrorCode = CacheTelemetry.LastErrorCode,
            CheckedOnUtc = DateTimeOffset.UtcNow
        };

        if (!_options.Enabled || _options.Provider == CacheProviderMode.None)
        {
            snapshot.Status = "Disabled";
            snapshot.Message = "Cache is disabled by configuration.";
            snapshot.ElapsedMs = 0;
            return snapshot;
        }

        if (_options.Provider == CacheProviderMode.Memory)
        {
            snapshot.Status = "Healthy";
            snapshot.Message = "Memory cache provider is enabled.";
            snapshot.ElapsedMs = 0;
            return snapshot;
        }

        var distributed = _services.GetService<IDistributedCache>();
        if (distributed is null)
        {
            snapshot.Status = "Degraded";
            snapshot.Message = "Configured cache provider is unavailable; reads will fall back to source data.";
            snapshot.ElapsedMs = 0;
            snapshot.LastErrorCode = "CACHE_PROVIDER_MISSING";
            return snapshot;
        }

        try
        {
            var key = $"{_options.KeyPrefix}:{_options.EnvironmentName}:{_options.SchemaVersion}:health";
            await distributed.SetStringAsync(key, "ok", new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
            }, cancellationToken);
            _ = await distributed.GetStringAsync(key, cancellationToken);
            snapshot.Status = "Healthy";
            snapshot.Message = "Redis cache provider is reachable.";
            snapshot.ElapsedMs = (int)Math.Max(0, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache health probe failed.");
            snapshot.Status = "Degraded";
            snapshot.Message = "Configured cache provider is unavailable; reads will fall back to source data.";
            snapshot.ElapsedMs = (int)Math.Max(0, stopwatch.ElapsedMilliseconds);
            snapshot.LastErrorCode = ex.GetType().Name;
        }

        return snapshot;
    }
}
