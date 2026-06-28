using AtithiSuite.Application.Caching;
using AtithiSuite.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class HybridAppCacheTests
{
    [Fact]
    public async Task GetOrCreateAsync_caches_value_after_first_factory_call()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledMemoryOptions();
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var cache = new HybridAppCache(memory, keyBuilder, Options.Create(options), NullLogger<HybridAppCache>.Instance);
        var calls = 0;

        var first = await cache.GetOrCreateAsync(CacheDomain.Localization, CacheKeyScope.Global, "label", _ =>
        {
            calls++;
            return Task.FromResult("hello");
        });
        var second = await cache.GetOrCreateAsync(CacheDomain.Localization, CacheKeyScope.Global, "label", _ =>
        {
            calls++;
            return Task.FromResult("changed");
        });

        Assert.Equal("hello", first);
        Assert.Equal("hello", second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Domain_disabled_bypasses_cache()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledMemoryOptions();
        options.Domain(CacheDomain.AvailabilitySearch).Enabled = false;
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var cache = new HybridAppCache(memory, keyBuilder, Options.Create(options), NullLogger<HybridAppCache>.Instance);
        var calls = 0;

        var first = await cache.GetOrCreateAsync(CacheDomain.AvailabilitySearch, CacheKeyScope.Global, "search", _ =>
        {
            calls++;
            return Task.FromResult("first");
        });
        var second = await cache.GetOrCreateAsync(CacheDomain.AvailabilitySearch, CacheKeyScope.Global, "search", _ =>
        {
            calls++;
            return Task.FromResult("second");
        });

        Assert.Equal("first", first);
        Assert.Equal("second", second);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task RemoveAsync_forces_next_read_to_query_factory()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledMemoryOptions();
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var cache = new HybridAppCache(memory, keyBuilder, Options.Create(options), NullLogger<HybridAppCache>.Instance);
        var scope = new CacheKeyScope(HotelId: Guid.NewGuid());

        await cache.SetAsync(CacheDomain.HotelSettings, scope, "settings", "old");
        await cache.RemoveAsync(CacheDomain.HotelSettings, scope, "settings");
        var result = await cache.GetOrCreateAsync(CacheDomain.HotelSettings, scope, "settings", _ => Task.FromResult("new"));

        Assert.Equal("new", result);
    }

    [Fact]
    public async Task Distributed_cache_failure_falls_back_to_factory_when_fail_open()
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

        var result = await cache.GetOrCreateAsync(CacheDomain.Localization, CacheKeyScope.Global, "label", _ => Task.FromResult("source"));

        Assert.Equal("source", result);
    }

    [Fact]
    public async Task Memory_provider_caches_even_when_l1_option_is_disabled()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledMemoryOptions();
        options.L1.Enabled = false;
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var cache = new HybridAppCache(memory, keyBuilder, Options.Create(options), NullLogger<HybridAppCache>.Instance);
        var calls = 0;

        var first = await cache.GetOrCreateAsync(CacheDomain.MasterData, CacheKeyScope.Global, "amenities", _ =>
        {
            calls++;
            return Task.FromResult("source");
        });
        var second = await cache.GetOrCreateAsync(CacheDomain.MasterData, CacheKeyScope.Global, "amenities", _ =>
        {
            calls++;
            return Task.FromResult("changed");
        });

        Assert.Equal("source", first);
        Assert.Equal("source", second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Parent_scope_invalidation_invalidates_child_scope_entries()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledMemoryOptions();
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var cache = new HybridAppCache(memory, keyBuilder, Options.Create(options), NullLogger<HybridAppCache>.Instance);
        var invalidator = new CacheInvalidator(memory, keyBuilder, Options.Create(options), NullLogger<CacheInvalidator>.Instance);
        var childScope = new CacheKeyScope(LanguageCode: "mr-IN", AccessScope: "EntityTranslations");

        await cache.SetAsync(CacheDomain.Localization, childScope, "Hotels|1|DisplayName", "old");
        await invalidator.InvalidateAsync(CacheDomain.Localization, new CacheKeyScope(AccessScope: "EntityTranslations"), "test");

        var value = await cache.GetOrCreateAsync(CacheDomain.Localization, childScope, "Hotels|1|DisplayName", _ => Task.FromResult("new"));

        Assert.Equal("new", value);
    }

    [Fact]
    public async Task Null_envelopes_are_not_hits_when_domain_disallows_null_values()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledMemoryOptions();
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var cache = new HybridAppCache(memory, keyBuilder, Options.Create(options), NullLogger<HybridAppCache>.Instance);
        options.Domain(CacheDomain.Localization).CacheNullValues = true;

        await cache.SetAsync<string?>(CacheDomain.Localization, CacheKeyScope.Global, "missing-label", null);
        options.Domain(CacheDomain.Localization).CacheNullValues = false;

        var result = await cache.GetAsync<string?>(CacheDomain.Localization, CacheKeyScope.Global, "missing-label");

        Assert.False(result.HasValue);
    }

    private static CacheOptions EnabledMemoryOptions()
    {
        var options = new CacheOptions
        {
            Enabled = true,
            Provider = CacheProviderMode.Memory,
            EnvironmentName = "Test",
            L1 = new LocalCacheOptions { Enabled = true, DefaultTtlSeconds = 60 }
        };
        options.ApplyDefaults();
        return options;
    }

    private static CacheOptions EnabledRedisOptions()
    {
        var options = EnabledMemoryOptions();
        options.Provider = CacheProviderMode.Redis;
        options.L1.Enabled = false;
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
