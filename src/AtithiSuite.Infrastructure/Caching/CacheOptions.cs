using AtithiSuite.Application.Caching;

namespace AtithiSuite.Infrastructure.Caching;

public sealed class CacheOptions
{
    public bool Enabled { get; set; }
    public CacheProviderMode Provider { get; set; } = CacheProviderMode.None;
    public string KeyPrefix { get; set; } = "atithi:pms";
    public string EnvironmentName { get; set; } = "Development";
    public string SchemaVersion { get; set; } = "v1";
    public bool FailOpen { get; set; } = true;
    public bool RequireProviderOnStartup { get; set; }
    public LocalCacheOptions L1 { get; set; } = new();
    public RedisCacheOptions Redis { get; set; } = new();
    public Dictionary<CacheDomain, CacheDomainOptions> Domains { get; set; } = new();

    public CacheDomainOptions Domain(CacheDomain domain)
    {
        ApplyDefaults();
        return Domains[domain];
    }

    public bool IsDomainEnabled(CacheDomain domain) =>
        Enabled && Provider != CacheProviderMode.None && Domain(domain).Enabled == true;

    public bool ShouldFailOpen(CacheDomain domain) =>
        Domain(domain).FailOpen ?? FailOpen;

    public void ApplyDefaults()
    {
        KeyPrefix = string.IsNullOrWhiteSpace(KeyPrefix) ? "atithi:pms" : KeyPrefix.Trim().TrimEnd(':');
        SchemaVersion = string.IsNullOrWhiteSpace(SchemaVersion) ? "v1" : SchemaVersion.Trim();
        EnvironmentName = string.IsNullOrWhiteSpace(EnvironmentName) ? "Development" : EnvironmentName.Trim();
        L1 ??= new LocalCacheOptions();
        Redis ??= new RedisCacheOptions();
        Domains ??= new Dictionary<CacheDomain, CacheDomainOptions>();

        EnsureDomain(CacheDomain.Localization, enabled: true, ttlSeconds: 1800, l1TtlSeconds: 300, cacheNullValues: true);
        EnsureDomain(CacheDomain.MasterData, enabled: true, ttlSeconds: 3600, l1TtlSeconds: 300);
        EnsureDomain(CacheDomain.HotelSettings, enabled: true, ttlSeconds: 900, l1TtlSeconds: 120);
        EnsureDomain(CacheDomain.RoomSetup, enabled: true, ttlSeconds: 900, l1TtlSeconds: 120);
        EnsureDomain(CacheDomain.RateInventoryLookups, enabled: false, ttlSeconds: 300, l1TtlSeconds: 60);
        EnsureDomain(CacheDomain.AvailabilitySearch, enabled: false, ttlSeconds: 30, l1TtlSeconds: 5);
        EnsureDomain(CacheDomain.WalkInRoomHold, enabled: false, ttlSeconds: 600, l1TtlSeconds: null);
    }

    private void EnsureDomain(
        CacheDomain domain,
        bool enabled,
        int ttlSeconds,
        int? l1TtlSeconds,
        bool cacheNullValues = false)
    {
        if (!Domains.TryGetValue(domain, out var options))
        {
            options = new CacheDomainOptions();
            Domains[domain] = options;
        }

        options.Enabled = options.Enabled ?? enabled;
        options.TtlSeconds = options.TtlSeconds <= 0 ? ttlSeconds : options.TtlSeconds;
        options.L1TtlSeconds = options.L1TtlSeconds is <= 0 ? l1TtlSeconds : options.L1TtlSeconds ?? l1TtlSeconds;
        options.CacheNullValues = options.CacheNullValues ?? cacheNullValues;
    }
}

public sealed class LocalCacheOptions
{
    public bool Enabled { get; set; }
    public int DefaultTtlSeconds { get; set; } = 60;
    public int? SizeLimitEntries { get; set; } = 10000;
}

public sealed class RedisCacheOptions
{
    public string? ConnectionString { get; set; }
    public string InstanceName { get; set; } = "atithi:pms:";
    public int ConnectTimeoutMs { get; set; } = 5000;
    public int OperationTimeoutMs { get; set; } = 1000;
}

public sealed class CacheDomainOptions
{
    public bool? Enabled { get; set; }
    public int TtlSeconds { get; set; }
    public int? L1TtlSeconds { get; set; }
    public bool? CacheNullValues { get; set; }
    public bool? FailOpen { get; set; }
}
