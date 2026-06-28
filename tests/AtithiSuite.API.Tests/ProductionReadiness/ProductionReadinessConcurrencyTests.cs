using System.Reflection;
using AtithiSuite.Infrastructure.Repositories;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessConcurrencyTests
{
    [Fact]
    public void Booking_creation_locks_last_room_inventory_and_prevents_negative_availability()
    {
        var sql = ReadSource("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Booking", "sp_CreateBooking.sql");

        Assert.Contains("SET TRANSACTION ISOLATION LEVEL SERIALIZABLE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("(ri.TotalRooms - ri.BookedRooms - ri.BlockedRooms) < req.RequiredRooms", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UPDATE ri WITH (UPDLOCK, HOLDLOCK)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@@ROWCOUNT <> (SELECT COUNT(*) FROM @RequiredInventory)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("THROW 51000", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Room" + "Availability", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Room_assignment_uses_serializable_locks_rowversion_and_overlap_checks()
    {
        var repository = ReadSource("src", "AtithiSuite.Infrastructure", "Repositories", "CheckInRepository.cs");
        var contracts = ReadSource("src", "AtithiSuite.Core", "Interfaces", "ICheckInRepository.cs");

        Assert.Contains("BeginTransaction(IsolationLevel.Serializable)", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FROM dbo.Rooms r WITH (UPDLOCK, HOLDLOCK)", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Booking was updated by another user.", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Room assignment was updated by another user.", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("HasRoomDateConflictAsync", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FROM dbo.RoomMaintenanceBlocks rb WITH (UPDLOCK, HOLDLOCK)", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("public byte[]? BookingRowVersion", contracts, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("public byte[]? AssignmentRowVersion", contracts, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Check_in_housekeeping_override_only_relaxes_housekeeping_readiness()
    {
        var assignedRoom = PrivateRow("AssignedRoomStatusSqlRow",
            ("RoomNumber", "101"),
            ("IsAvailableForBooking", true),
            ("OperationalStatus", "Active"),
            ("MaintenanceStatus", "None"),
            ("OccupancyStatus", "Vacant"),
            ("HousekeepingStatus", "Dirty"));
        var isReady = typeof(CheckInRepository).GetMethod("IsRoomReadyForCheckIn", BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.False((bool)isReady.Invoke(null, [assignedRoom, true, false])!);
        Assert.True((bool)isReady.Invoke(null, [assignedRoom, true, true])!);

        SetPrivateProperty(assignedRoom, "MaintenanceStatus", "Maintenance");
        Assert.False((bool)isReady.Invoke(null, [assignedRoom, true, true])!);

        var assignableRoom = PrivateRow("AssignableRoomSqlRow",
            ("RoomId", Guid.NewGuid()),
            ("RoomTypeId", Guid.NewGuid()),
            ("RoomNumber", "102"),
            ("RoomTypeName", "Suite"),
            ("IsAvailableForBooking", true),
            ("OperationalStatus", "Active"),
            ("MaintenanceStatus", "None"),
            ("OccupancyStatus", "Vacant"),
            ("HousekeepingStatus", "Dirty"));
        var assignableType = assignableRoom.GetType();
        var roomBlockReason = typeof(CheckInRepository).GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(method => method.Name == "RoomBlockReason" && method.GetParameters()[0].ParameterType == assignableType);

        Assert.Equal("Room housekeeping is not ready.", roomBlockReason.Invoke(null, [assignableRoom, true, false]));
        Assert.Null(roomBlockReason.Invoke(null, [assignableRoom, true, true]));

        SetPrivateProperty(assignableRoom, "OccupancyStatus", "Occupied");
        Assert.Equal("Room is not vacant.", roomBlockReason.Invoke(null, [assignableRoom, true, true]));
    }

    [Fact]
    public void Booking_invoice_and_receipt_numbers_are_unique_per_hotel_and_generated_under_locks()
    {
        var bookingSql = ReadSource("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Booking", "sp_CreateBooking.sql");
        var checkoutRepository = ReadSource("src", "AtithiSuite.Infrastructure", "Repositories", "CheckoutRepository.cs");
        var paymentRepository = ReadSource("src", "AtithiSuite.Infrastructure", "Repositories", "BookingPaymentRepository.cs");
        var hardeningSql = ReadSource("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "SystemAdministration", "production-readiness-hardening.sql");

        Assert.Contains("HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)", bookingSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)", checkoutRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SequenceType = 'Invoice'", checkoutRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)", paymentRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SequenceType = @SequenceType", paymentRepository, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("UQ_Bookings_Hotel_BookingNumber", hardeningSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UQ_Invoices_Hotel_InvoiceNumber", hardeningSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UQ_BookingPayments_Hotel_ReceiptNumber", hardeningSql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Folio_and_maintenance_workflows_keep_rowversion_and_capacity_guards()
    {
        var folioRepository = ReadSource("src", "AtithiSuite.Infrastructure", "Repositories", "GuestFolioRepository.cs");
        var roomBlockRepository = ReadSource("src", "AtithiSuite.Infrastructure", "Repositories", "RoomBlockRepository.cs");
        var hardeningSql = ReadSource("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "SystemAdministration", "production-readiness-hardening.sql");

        Assert.Contains("command.FolioRowVersion", folioRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("command.ChargeRowVersion", folioRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WITH (UPDLOCK, HOLDLOCK)", folioRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UQ_GuestFolios_ActiveMain", hardeningSql, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("BeginTransaction(IsolationLevel.Serializable)", roomBlockRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Room block would make inventory unavailable count invalid.", roomBlockRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("inventory.BookedRooms + blockedRooms > totalRooms", roomBlockRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CK_RoomInventories_Capacity", hardeningSql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Room_setup_inventory_adjustment_creates_missing_future_inventory_dates()
    {
        var roomSetupSql = ReadSource("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "RoomSetup", "room-setup-dapper-stored-procedures.sql");

        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomInventory_AdjustFuture", roomSetupSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FROM dbo.Rooms r", roomSetupSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MAX(InventoryDate)", roomSetupSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DATEADD(DAY, 365, @FromDate)", roomSetupSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INSERT INTO dbo.RoomInventories", roomSetupSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WITH (UPDLOCK, HOLDLOCK)", roomSetupSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("OPTION (MAXRECURSION 0)", roomSetupSql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Room_setup_inventory_mutations_remain_audited()
    {
        var roomSetupService = ReadSource("src", "AtithiSuite.Application", "Services", "RoomSetupService.cs");

        Assert.Contains("AdjustFutureInventoryAsync", roomSetupService, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AuditLogWriter.WriteAsync(_auditLogService, \"Room\"", roomSetupService, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AuditLogWriter.WriteAsync(_auditLogService, \"RoomStatus\"", roomSetupService, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AuditLogWriter.WriteAsync(_auditLogService, \"RoomBulkCreate\"", roomSetupService, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ApplyRoomInventoryChangeAsync", roomSetupService, StringComparison.OrdinalIgnoreCase);
    }

    private static string ReadSource(params string[] parts) =>
        File.ReadAllText(ProductionReadinessTestPaths.Source(parts));

    private static object PrivateRow(string typeName, params (string Name, object? Value)[] values)
    {
        var type = typeof(CheckInRepository).GetNestedType(typeName, BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"Could not find private type {typeName}.");
        var instance = Activator.CreateInstance(type, nonPublic: true)
            ?? throw new InvalidOperationException($"Could not create private type {typeName}.");

        foreach (var (name, value) in values)
        {
            SetPrivateProperty(instance, name, value);
        }

        return instance;
    }

    private static void SetPrivateProperty(object instance, string propertyName, object? value)
    {
        var property = instance.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Could not find property {propertyName}.");
        property.SetValue(instance, value);
    }
}
