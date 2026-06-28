using AtithiSuite.Application.Caching;
using AtithiSuite.Infrastructure.Caching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class CacheDegradedHealthTests
{
    [Fact]
    public async Task Redis_config_without_provider_reports_degraded_sanitized_health()
    {
        var options = new CacheOptions
        {
            Enabled = true,
            Provider = CacheProviderMode.Redis,
            Redis = new RedisCacheOptions { ConnectionString = "localhost:6379,password=secret" }
        };
        options.ApplyDefaults();
        await using var services = new ServiceCollection().BuildServiceProvider();
        var probe = new CacheHealthProbe(services, Options.Create(options), NullLogger<CacheHealthProbe>.Instance);

        var snapshot = await probe.CheckAsync();

        Assert.Equal("Degraded", snapshot.Status);
        Assert.Equal("CACHE_PROVIDER_MISSING", snapshot.LastErrorCode);
        Assert.Contains("fall back", snapshot.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", snapshot.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("localhost:6379", snapshot.Message, StringComparison.OrdinalIgnoreCase);
    }
}
