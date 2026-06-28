using AtithiSuite.Application.Caching;
using AtithiSuite.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class CacheFailureFallbackTests
{
    [Fact]
    public async Task Distributed_get_set_and_remove_fail_open_when_provider_throws()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledRedisOptions();
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var cache = new HybridAppCache(
            memory,
            keyBuilder,
            Options.Create(options),
            NullLogger<HybridAppCache>.Instance,
            new ThrowingDistributedCache());
        var before = CacheTelemetry.CurrentFallbackCount;

        var value = await cache.GetOrCreateAsync(CacheDomain.Localization, CacheKeyScope.Global, "label", _ => Task.FromResult("source"));
        await cache.SetAsync(CacheDomain.Localization, CacheKeyScope.Global, "label", "value");
        await cache.RemoveAsync(CacheDomain.Localization, CacheKeyScope.Global, "label");

        Assert.Equal("source", value);
        Assert.True(CacheTelemetry.CurrentFallbackCount >= before + 3);
        Assert.Equal(nameof(InvalidOperationException), CacheTelemetry.LastErrorCode);
    }

    private static CacheOptions EnabledRedisOptions()
    {
        var options = new CacheOptions
        {
            Enabled = true,
            Provider = CacheProviderMode.Redis,
            EnvironmentName = "Test",
            L1 = new LocalCacheOptions { Enabled = false, DefaultTtlSeconds = 60 }
        };
        options.ApplyDefaults();
        return options;
    }

    private sealed class ThrowingDistributedCache : IDistributedCache
    {
        public byte[]? Get(string key) => throw new InvalidOperationException("cache unavailable password=secret");
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => throw new InvalidOperationException("cache unavailable password=secret");
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw new InvalidOperationException("cache unavailable password=secret");
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => throw new InvalidOperationException("cache unavailable password=secret");
        public void Refresh(string key) => throw new InvalidOperationException("cache unavailable password=secret");
        public Task RefreshAsync(string key, CancellationToken token = default) => throw new InvalidOperationException("cache unavailable password=secret");
        public void Remove(string key) => throw new InvalidOperationException("cache unavailable password=secret");
        public Task RemoveAsync(string key, CancellationToken token = default) => throw new InvalidOperationException("cache unavailable password=secret");
    }
}
