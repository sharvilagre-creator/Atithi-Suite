using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewaySqlScriptTests
{
    [Fact]
    public void PaymentGatewayModuleSql_StoresSecretReferencesOnly()
    {
        var sql = File.ReadAllText(SqlPath());

        Assert.Contains("ApiKeyReference", sql);
        Assert.Contains("SecretReference", sql);
        Assert.Contains("WebhookSecretReference", sql);
        Assert.DoesNotContain("ApiKey NVARCHAR", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("KeySecret NVARCHAR", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PaymentGatewayModuleSql_DefinesIdempotencyAndWebhookUniqueness()
    {
        var sql = File.ReadAllText(SqlPath());

        Assert.Contains("UX_PaymentSessions_IdempotencyKey", sql);
        Assert.Contains("UX_PaymentGatewayEvents_Provider_EventId", sql);
        Assert.Contains("UX_BookingPayments_GatewayTransaction", sql);
        Assert.Contains("PaymentGatewayProviders", sql);
        Assert.Contains("'RAZORPAY'", sql);
    }

    private static string SqlPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Payments", "payment-gateway-module.sql");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("payment-gateway-module.sql was not found from the test output directory.");
    }
}
