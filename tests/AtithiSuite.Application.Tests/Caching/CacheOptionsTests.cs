using AtithiSuite.Application.Caching;
using AtithiSuite.Infrastructure.Caching;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class CacheOptionsTests
{
    [Fact]
    public void ApplyDefaults_sets_safe_disabled_defaults_and_domain_policies()
    {
        var options = new CacheOptions();

        options.ApplyDefaults();

        Assert.False(options.Enabled);
        Assert.Equal(CacheProviderMode.None, options.Provider);
        Assert.Equal("atithi:pms", options.KeyPrefix);
        Assert.Equal("v1", options.SchemaVersion);
        Assert.False(options.IsDomainEnabled(CacheDomain.Localization));
        Assert.True(options.Domain(CacheDomain.Localization).Enabled);
        Assert.True(options.Domain(CacheDomain.Localization).CacheNullValues);
        Assert.False(options.Domain(CacheDomain.AvailabilitySearch).Enabled);
        Assert.Equal(30, options.Domain(CacheDomain.AvailabilitySearch).TtlSeconds);
    }

    [Fact]
    public void Configuration_binding_supports_global_and_domain_switches()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cache:Enabled"] = "true",
                ["Cache:Provider"] = "Memory",
                ["Cache:Domains:AvailabilitySearch:Enabled"] = "true",
                ["Cache:Domains:AvailabilitySearch:TtlSeconds"] = "45"
            })
            .Build();
        var options = new CacheOptions();

        configuration.GetSection("Cache").Bind(options);
        options.ApplyDefaults();

        Assert.True(options.Enabled);
        Assert.Equal(CacheProviderMode.Memory, options.Provider);
        Assert.True(options.IsDomainEnabled(CacheDomain.Localization));
        Assert.True(options.IsDomainEnabled(CacheDomain.AvailabilitySearch));
        Assert.Equal(45, options.Domain(CacheDomain.AvailabilitySearch).TtlSeconds);
    }
}

