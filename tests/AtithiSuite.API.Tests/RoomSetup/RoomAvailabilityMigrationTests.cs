using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public sealed class RoomAvailabilityMigrationTests
{
    [Fact]
    public void Migration_classifies_legacy_rows_before_drop()
    {
        var sql = MigrationSql();

        Assert.Contains("BookedByAssignment", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BookedByLegacyBookingRoom", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ExistingMaintenanceBlock", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ManualOrUnknownBlock", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MissingPhysicalRoom", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("#RoomAvailabilityReconciliation", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_stops_drop_when_unresolved_booked_rows_exist()
    {
        var sql = MigrationSql();

        Assert.Contains("@UnresolvedBookedRows", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@CanDropRoomAvailability = 1 AND @UnresolvedBookedRows > 0", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("THROW 51190", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@CanDropRoomAvailability = 0", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DROP TABLE dbo.RoomAvailability", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_outputs_audit_summary_and_optional_block_migration()
    {
        var sql = MigrationSql();

        Assert.Contains("RoomAvailabilityRemovalAudit", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MigratedMaintenanceBlocks", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@MigrateUnknownBookedRowsToMaintenanceBlocks", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomMaintenanceBlocks", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomInventories", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BlockedRooms", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string MigrationSql() =>
        File.ReadAllText(RepositorySourceAssertions.SourcePath(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "RoomSetup",
            "remove-roomavailability-migration.sql"));
}
