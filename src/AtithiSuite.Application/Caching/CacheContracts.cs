namespace AtithiSuite.Application.Caching;

public enum CacheDomain
{
    Localization,
    MasterData,
    HotelSettings,
    RoomSetup,
    RateInventoryLookups,
    AvailabilitySearch,
    WalkInRoomHold
}

public enum CacheProviderMode
{
    None,
    Memory,
    Redis
}

public enum CacheGetStatus
{
    Hit,
    Miss,
    Bypass,
    Error
}

public sealed record CacheKeyScope(
    Guid? HotelId = null,
    Guid? TenantId = null,
    string? LanguageCode = null,
    string? UserScope = null,
    string? AccessScope = null,
    string? RequestHash = null)
{
    public static CacheKeyScope Global { get; } = new();
}

public sealed record CacheGetResult<T>(
    CacheGetStatus Status,
    T? Value,
    string? Reason = null,
    string? CacheKeyHash = null)
{
    public bool HasValue => Status == CacheGetStatus.Hit;

    public static CacheGetResult<T> Hit(T? value, string? cacheKeyHash = null) =>
        new(CacheGetStatus.Hit, value, null, cacheKeyHash);

    public static CacheGetResult<T> Miss(string? reason = null, string? cacheKeyHash = null) =>
        new(CacheGetStatus.Miss, default, reason, cacheKeyHash);

    public static CacheGetResult<T> Bypass(string? reason = null) =>
        new(CacheGetStatus.Bypass, default, reason);

    public static CacheGetResult<T> Error(string? reason = null) =>
        new(CacheGetStatus.Error, default, reason);
}

public sealed class CacheEntryEnvelope<T>
{
    public string SchemaVersion { get; set; } = "v1";
    public DateTimeOffset StoredOnUtc { get; set; }
    public DateTimeOffset ExpiresOnUtc { get; set; }
    public bool HasValue { get; set; }
    public string PayloadType { get; set; } = typeof(T).FullName ?? typeof(T).Name;
    public T? Payload { get; set; }
}

public sealed class CacheHealthSnapshot
{
    public bool Enabled { get; set; }
    public string Provider { get; set; } = CacheProviderMode.None.ToString();
    public string Status { get; set; } = "Disabled";
    public string Message { get; set; } = "Cache is disabled by configuration.";
    public int? ElapsedMs { get; set; }
    public string? LastErrorCode { get; set; }
    public int FallbackCount { get; set; }
    public DateTimeOffset CheckedOnUtc { get; set; } = DateTimeOffset.UtcNow;
}
