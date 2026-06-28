using AtithiSuite.Application.Caching;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class MasterDataCachePolicyTests
{
    [Fact]
    public async Task Active_amenity_lookup_uses_master_data_cache_when_domain_enabled()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledOptions();
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var cache = new HybridAppCache(memory, keyBuilder, Options.Create(options), NullLogger<HybridAppCache>.Instance);
        var repository = new CountingAmenityLookupRepository();
        var service = new AmenityLookupService(repository, cache);

        var first = await service.ListActiveAmenitiesAsync();
        var second = await service.ListActiveAmenitiesAsync();

        Assert.Single(first);
        Assert.Single(second);
        Assert.Equal(1, repository.Calls);
    }

    [Fact]
    public async Task Disabled_master_data_domain_bypasses_amenity_cache()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var options = EnabledOptions();
        options.Domain(CacheDomain.MasterData).Enabled = false;
        var keyBuilder = new CacheKeyBuilder(Options.Create(options));
        var cache = new HybridAppCache(memory, keyBuilder, Options.Create(options), NullLogger<HybridAppCache>.Instance);
        var repository = new CountingAmenityLookupRepository();
        var service = new AmenityLookupService(repository, cache);

        await service.ListActiveAmenitiesAsync();
        await service.ListActiveAmenitiesAsync();

        Assert.Equal(2, repository.Calls);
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

    private sealed class CountingAmenityLookupRepository : IAmenityLookupRepository
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyList<ActiveAmenityRecord>> ListActiveAmenitiesAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult<IReadOnlyList<ActiveAmenityRecord>>([
                new ActiveAmenityRecord { AmenityId = 7, AmenityName = "WiFi" }
            ]);
        }
    }
}
