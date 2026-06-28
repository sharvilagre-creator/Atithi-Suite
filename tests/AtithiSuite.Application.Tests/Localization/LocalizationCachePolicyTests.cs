using AtithiSuite.Application.Caching;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Localization;

public sealed class LocalizationCachePolicyTests
{
    [Fact]
    public void Localization_cache_preserves_sync_contract_with_app_cache_backing()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledOptions();
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var appCache = new HybridAppCache(memory, keyBuilder, Options.Create(options), NullLogger<HybridAppCache>.Instance);
        var invalidator = new CacheInvalidator(memory, keyBuilder, Options.Create(options), NullLogger<CacheInvalidator>.Instance);
        var cache = new LocalizationCacheService(appCache, invalidator);
        var key = ILocalizationCacheService.BuildKey("Hotels", Guid.NewGuid().ToString("N"), "DisplayName");

        cache.Set("EntityTranslations", "mr-IN", key, "translated-name");

        Assert.True(cache.TryGet("EntityTranslations", "mr-IN", key, out var value));
        Assert.Equal("translated-name", value);
        Assert.Equal(1, cache.Invalidate("EntityTranslations", "mr-IN", key));
        Assert.False(cache.TryGet("EntityTranslations", "mr-IN", key, out _));
    }

    [Fact]
    public void Scope_invalidation_clears_matching_local_entries()
    {
        var cache = new LocalizationCacheService();
        cache.Set("EntityTranslations", "mr-IN", "a", "one");
        cache.Set("EntityTranslations", "en-IN", "b", "two");
        cache.Set("Menus", "mr-IN", "c", "three");

        var removed = cache.InvalidateScope("EntityTranslations");

        Assert.Equal(2, removed);
        Assert.False(cache.TryGet("EntityTranslations", "mr-IN", "a", out _));
        Assert.True(cache.TryGet("Menus", "mr-IN", "c", out var value));
        Assert.Equal("three", value);
    }

    private static CacheOptions EnabledOptions()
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
}
