using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Persistence;

public sealed class SqlScriptConventionTests
{
    [Fact]
    public void Stored_procedure_scripts_are_idempotent_and_schema_qualified()
    {
        var scripts = Directory
            .EnumerateFiles(
                RepositorySourceAssertions.SourcePath("src", "AtithiSuite.Infrastructure", "Persistence", "Sql"),
                "*.sql",
                SearchOption.AllDirectories)
            .Where(path => File.ReadAllText(path).Contains("CREATE OR ALTER PROCEDURE", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.NotEmpty(scripts);

        foreach (var script in scripts)
        {
            var sql = File.ReadAllText(script);
            SqlScriptAssertions.AssertIdempotentTableOrProcedureScript(sql);

            foreach (var procedureName in SqlScriptAssertions.ProcedureNames(sql))
            {
                Assert.StartsWith("dbo.sp_", procedureName, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void Existing_US2_customer_payment_sql_artifacts_preserve_hotel_scope_markers()
    {
        var customerSql = SqlScriptAssertions.ReadSql("Customer", "customer-website-mobile-api.sql");
        var paymentSql = SqlScriptAssertions.ReadSql("Payments", "payment-gateway-module.sql");

        RepositorySourceAssertions.AssertContainsAll(
            customerSql,
            "HotelId",
            "RoomInventories ri WITH (UPDLOCK, HOLDLOCK)",
            "sp_CustomerApi_Booking_ListOwned");
        RepositorySourceAssertions.AssertContainsAll(
            paymentSql,
            "HotelId",
            "PaymentGatewaySettings",
            "PaymentSessions");
    }
}
