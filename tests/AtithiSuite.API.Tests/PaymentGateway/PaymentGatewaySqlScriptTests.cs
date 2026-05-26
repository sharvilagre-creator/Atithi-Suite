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

    [Fact]
    public void PaymentGatewayRepository_StatusHistoryInsertSupportsLegacyAndCurrentColumns()
    {
        var source = File.ReadAllText(SourcePath("src", "AtithiSuite.Infrastructure", "Repositories", "PaymentGatewayRepository.cs"));

        Assert.Contains("TableColumnsAsync(connection, \"BookingStatusHistories\"", source);
        Assert.Contains("\"FromStatus\", \"@OldStatus\"", source);
        Assert.Contains("\"OldStatus\", \"@OldStatus\"", source);
        Assert.Contains("\"ToStatus\", \"@NewStatus\"", source);
        Assert.Contains("\"NewStatus\", \"@NewStatus\"", source);
    }

    private static string SqlPath()
    {
        return SourcePath("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Payments", "payment-gateway-module.sql");
    }

    private static string SourcePath(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine([directory.FullName, .. parts]);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"{Path.Combine(parts)} was not found from the test output directory.");
    }
}
