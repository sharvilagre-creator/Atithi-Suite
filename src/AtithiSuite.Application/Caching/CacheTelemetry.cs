namespace AtithiSuite.Application.Caching;

public static class CacheTelemetry
{
    public const string Hit = "cache_hit";
    public const string Miss = "cache_miss";
    public const string Set = "cache_set";
    public const string Remove = "cache_remove";
    public const string Bypass = "cache_bypass";
    public const string Error = "cache_error";
    public const string Invalidation = "cache_invalidation";
    public const string InvalidationError = "cache_invalidation_error";

    public const string Domain = "cache.domain";
    public const string Provider = "cache.provider";
    public const string ScopeHash = "cache.scope_hash";
    public const string KeyHash = "cache.key_hash";
    public const string ElapsedMs = "cache.elapsed_ms";
    public const string Outcome = "cache.outcome";
    public const string Operation = "cache.operation";
    public const string ErrorCode = "cache.error_code";
    public const string FallbackCount = "cache.fallback_count";

    private static int _fallbackCount;
    private static string? _lastErrorCode;

    public static int CurrentFallbackCount => Volatile.Read(ref _fallbackCount);
    public static string? LastErrorCode => Volatile.Read(ref _lastErrorCode);

    public static void RecordFailOpen(Exception exception)
    {
        Interlocked.Increment(ref _fallbackCount);
        Volatile.Write(ref _lastErrorCode, exception.GetType().Name);
    }
}
