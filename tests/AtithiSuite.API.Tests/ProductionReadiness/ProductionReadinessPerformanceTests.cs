using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessPerformanceTests
{
    [Fact]
    public void Performance_seed_documents_target_go_live_volume()
    {
        var seed = File.ReadAllText(ProductionReadinessTestPaths.Source("tests", "AtithiSuite.API.Tests", "ProductionReadiness", "ProductionReadinessPerformanceSeed.sql"));

        Assert.Contains("@TargetHotels INT = 10", seed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@TargetRooms INT = 1000", seed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@TargetBookings INT = 100000", seed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@TargetPayments INT = 200000", seed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@TargetInvoices INT = 100000", seed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@TargetFolioCharges INT = 500000", seed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@TargetNotifications INT = 1000000", seed, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_contains_required_indexes_for_high_volume_screens()
    {
        var sql = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "SystemAdministration", "production-readiness-hardening.sql"));

        string[] indexes =
        [
            "IX_Bookings_Hotel_CheckInDate",
            "IX_Bookings_Hotel_CheckoutDate",
            "IX_Bookings_Hotel_BookingStatus",
            "IX_RoomInventories_Hotel_RoomType_Date",
            "IX_BookingPayments_Hotel_PaidOnUtc",
            "IX_Invoices_Hotel_InvoiceDateUtc",
            "IX_FolioCharges_Hotel_ChargeDateUtc",
            "IX_NotificationQueue_Status_ScheduledOnUtc"
        ];

        foreach (var index in indexes)
        {
            Assert.Contains(index, sql, StringComparison.OrdinalIgnoreCase);
        }
    }
}
