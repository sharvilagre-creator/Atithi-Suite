using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessDataProtectionTests
{
    [Fact]
    public void Business_record_repositories_do_not_hard_delete_go_live_records()
    {
        string[] repositoryFiles =
        [
            "BookingRepository.cs",
            "BookingPaymentRepository.cs",
            "CheckoutRepository.cs",
            "GuestFolioRepository.cs",
            "RoomStatusRepository.cs"
        ];

        foreach (var file in repositoryFiles)
        {
            var source = ReadRepository(file);
            Assert.DoesNotContain("DELETE FROM dbo.Bookings", source, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("DELETE FROM dbo.BookingPayments", source, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("DELETE FROM dbo.Invoices", source, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("DELETE FROM dbo.GuestFolios", source, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("DELETE FROM dbo.FolioCharges", source, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("DELETE FROM dbo.BookingRoomAssignments", source, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("DELETE FROM dbo.RoomStatusHistories", source, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("DELETE FROM dbo.BookingStatusHistories", source, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Hardening_documents_status_change_and_void_flows_for_business_records()
    {
        var sql = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "SystemAdministration", "production-readiness-hardening.sql"));
        var plan = File.ReadAllText(ProductionReadinessTestPaths.Source("specs", "036-production-readiness-hardening", "quickstart.md"));

        Assert.Contains("ChargeStatus = 'Voided'", ReadRepository("GuestFolioRepository.cs"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("InvoiceStatus NOT IN ('Cancelled', 'Voided')", ReadRepository("CheckoutRepository.cs"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Status = 'Deleted'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status changed or voided instead of hard deleted", plan, StringComparison.OrdinalIgnoreCase);
    }

    private static string ReadRepository(string fileName) =>
        File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Repositories", fileName));
}
