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

    [Fact]
    public void Live_sql_scripts_do_not_use_legacy_room_calendar()
    {
        var forbidden = "Room" + "Availability";
        var scripts = Directory
            .EnumerateFiles(
                RepositorySourceAssertions.SourcePath("src", "AtithiSuite.Infrastructure", "Persistence", "Sql"),
                "*.sql",
                SearchOption.AllDirectories)
            .Where(path => !RepositorySourceAssertions.RelativePath(path).Equals(
                "src/AtithiSuite.Infrastructure/Persistence/Sql/RoomSetup/remove-room" + "availability-migration.sql",
                StringComparison.OrdinalIgnoreCase))
            .Where(path => File.ReadAllText(path).Contains(forbidden, StringComparison.OrdinalIgnoreCase))
            .Select(RepositorySourceAssertions.RelativePath)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        Assert.True(
            scripts.Length == 0,
            "Live SQL scripts still reference the legacy room calendar:" + Environment.NewLine + string.Join(Environment.NewLine, scripts));
    }
}
