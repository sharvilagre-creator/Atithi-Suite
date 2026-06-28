using AtithiSuite.Application.Caching;
using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class CacheTelemetryTests
{
    [Fact]
    public void Cache_telemetry_exposes_stable_event_and_property_names()
    {
        Assert.Equal("cache_hit", CacheTelemetry.Hit);
        Assert.Equal("cache_miss", CacheTelemetry.Miss);
        Assert.Equal("cache_set", CacheTelemetry.Set);
        Assert.Equal("cache_remove", CacheTelemetry.Remove);
        Assert.Equal("cache_error", CacheTelemetry.Error);
        Assert.Equal("cache.operation", CacheTelemetry.Operation);
        Assert.Equal("cache.error_code", CacheTelemetry.ErrorCode);
        Assert.Equal("cache.fallback_count", CacheTelemetry.FallbackCount);
    }

    [Fact]
    public void Fail_open_counter_records_sanitized_error_code()
    {
        var before = CacheTelemetry.CurrentFallbackCount;

        CacheTelemetry.RecordFailOpen(new InvalidOperationException("password=secret"));

        Assert.True(CacheTelemetry.CurrentFallbackCount > before);
        Assert.Equal(nameof(InvalidOperationException), CacheTelemetry.LastErrorCode);
        Assert.DoesNotContain("password", CacheTelemetry.LastErrorCode, StringComparison.OrdinalIgnoreCase);
    }
}
