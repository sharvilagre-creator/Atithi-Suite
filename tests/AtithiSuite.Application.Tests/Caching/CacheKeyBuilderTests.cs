using AtithiSuite.Application.Caching;
using AtithiSuite.Infrastructure.Caching;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class CacheKeyBuilderTests
{
    [Fact]
    public void BuildKey_includes_environment_domain_scope_generation_and_value_hash()
    {
        var builder = CreateBuilder();
        var hotelId = Guid.NewGuid();

        var key = builder.BuildKey(
            CacheDomain.HotelSettings,
            new CacheKeyScope(HotelId: hotelId, LanguageCode: "en-IN"),
            "settings",
            "g1");

        Assert.StartsWith("atithi:pms:test:v9:hotelsettings:", key);
        Assert.Contains(":g1:", key);
        Assert.DoesNotContain(hotelId.ToString(), key, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Scope_hash_changes_by_hotel_and_language()
    {
        var builder = CreateBuilder();
        var hotelId = Guid.NewGuid();

        var first = builder.BuildScopeHash(CacheDomain.Localization, new CacheKeyScope(HotelId: hotelId, LanguageCode: "en-IN"));
        var second = builder.BuildScopeHash(CacheDomain.Localization, new CacheKeyScope(HotelId: Guid.NewGuid(), LanguageCode: "en-IN"));
        var third = builder.BuildScopeHash(CacheDomain.Localization, new CacheKeyScope(HotelId: hotelId, LanguageCode: "mr-IN"));

        Assert.NotEqual(first, second);
        Assert.NotEqual(first, third);
    }

    private static CacheKeyBuilder CreateBuilder()
    {
        var options = new CacheOptions
        {
            Enabled = true,
            Provider = CacheProviderMode.Memory,
            EnvironmentName = "Test",
            SchemaVersion = "v9"
        };
        options.ApplyDefaults();
        return new CacheKeyBuilder(Options.Create(options));
    }
}

