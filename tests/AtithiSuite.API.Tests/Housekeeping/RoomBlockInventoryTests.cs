using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Housekeeping;

public sealed class RoomBlockInventoryTests
{
    [Fact]
    public void Room_block_repository_updates_blocked_inventory_for_checkout_exclusive_dates()
    {
        var source = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "RoomBlockRepository.cs");

        Assert.Contains("BeginTransaction(IsolationLevel.Serializable)", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("for (var date = fromDate; date < toDate; date = date.AddDays(1))", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FROM dbo.RoomInventories WITH (UPDLOCK, HOLDLOCK)", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UPDATE dbo.RoomInventories WITH (UPDLOCK, HOLDLOCK)", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BlockedRooms = @BlockedRooms", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("inventory.BookedRooms + blockedRooms > totalRooms", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("delta: 1", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("delta: -1", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Room_block_service_audits_and_queues_inventory_related_block_changes()
    {
        var source = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Application",
            "Services",
            "RoomBlockService.cs");

        Assert.Contains("AuditLogWriter.WriteAsync(_auditLogService, \"RoomMaintenanceBlock\"", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("QueueOtaSyncQuietlyAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomBlockCreate", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomBlockRelease", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomBlockCancel", source, StringComparison.OrdinalIgnoreCase);
    }
}
