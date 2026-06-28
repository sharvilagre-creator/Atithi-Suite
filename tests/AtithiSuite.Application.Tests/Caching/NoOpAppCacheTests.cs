using AtithiSuite.Application.Caching;
using AtithiSuite.Infrastructure.Caching;
using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class NoOpAppCacheTests
{
    [Fact]
    public async Task NoOp_cache_always_bypasses_and_uses_factory()
    {
        var cache = new NoOpAppCache();
        var factoryCalls = 0;

        var get = await cache.GetAsync<string>(CacheDomain.Localization, CacheKeyScope.Global, "label");
        var value = await cache.GetOrCreateAsync(
            CacheDomain.Localization,
            CacheKeyScope.Global,
            "label",
            _ =>
            {
                factoryCalls++;
                return Task.FromResult("source");
            });

        Assert.Equal(CacheGetStatus.Bypass, get.Status);
        Assert.Equal("source", value);
        Assert.Equal(1, factoryCalls);
    }

    [Fact]
    public async Task NoOp_health_reports_disabled()
    {
        var cache = new NoOpAppCache();

        var health = await cache.CheckAsync();

        Assert.False(health.Enabled);
        Assert.Equal("Disabled", health.Status);
        Assert.DoesNotContain(":", health.Message);
    }
}

