using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class CacheConfigurationContractTests
{
    [Fact]
    public void Appsettings_defines_cache_defaults_without_connection_secret()
    {
        var appsettings = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.API", "appsettings.json"));

        Assert.Contains("\"Cache\"", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"Enabled\": false", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"Provider\": \"None\"", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"ConnectionString\": \"\"", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password=", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("localhost:6379,password", appsettings, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Cache_health_contract_documents_sanitized_messages()
    {
        var contract = File.ReadAllText(ProductionReadinessTestPaths.Source("specs", "042-pms-cache-configuration", "contracts", "cache-configuration.md"));

        Assert.Contains("Cache is disabled by configuration.", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Configured cache provider is unavailable; reads will fall back to source data.", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Messages must not include connection strings or secrets.", contract, StringComparison.OrdinalIgnoreCase);
    }
}

