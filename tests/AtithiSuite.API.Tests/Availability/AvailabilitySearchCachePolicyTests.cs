using AtithiSuite.Application.Caching;
using AtithiSuite.Infrastructure.Caching;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public sealed class AvailabilitySearchCachePolicyTests
{
    [Fact]
    public void Availability_search_domain_defaults_to_short_lived_and_disabled()
    {
        var options = new CacheOptions();
        options.ApplyDefaults();

        var domain = options.Domain(CacheDomain.AvailabilitySearch);

        Assert.False(domain.Enabled);
        Assert.Equal(30, domain.TtlSeconds);
        Assert.Equal(5, domain.L1TtlSeconds);
    }

    [Fact]
    public void Availability_service_uses_display_only_cache_after_request_validation()
    {
        var source = ReadSource("src/AtithiSuite.Application/Services/AvailabilitySearchService.cs");
        var validateIndex = source.IndexOf("ValidateRequestShape(request);", StringComparison.Ordinal);
        var cacheIndex = source.IndexOf("CacheDomain.AvailabilitySearch", StringComparison.Ordinal);

        Assert.Contains("display-only-search", source);
        Assert.True(validateIndex >= 0);
        Assert.True(cacheIndex > validateIndex);
    }

    private static string ReadSource(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine(directory!.FullName, relativePath));
    }
}
