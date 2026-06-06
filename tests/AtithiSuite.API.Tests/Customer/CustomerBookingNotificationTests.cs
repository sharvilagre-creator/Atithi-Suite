using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerBookingNotificationTests
{
    [Fact]
    public void CustomerBookingCreate_ReservesInventoryInsideSerializableSqlTransaction()
    {
        var sql = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Booking", "sp_CreateBooking.sql"));

        Assert.Contains("SET TRANSACTION ISOLATION LEVEL SERIALIZABLE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LEFT JOIN dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UPDATE ri WITH (UPDLOCK, HOLDLOCK)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SET BookedRooms = ri.BookedRooms + req.RequiredRooms", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("(ri.TotalRooms - ri.BookedRooms - ri.BlockedRooms) < req.RequiredRooms", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COMMIT;", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ROLLBACK;", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomerBookingCreate_QueuesConfirmationNotificationAfterReservationCreate()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "CustomerBookingService.cs"));
        var createBlock = Extract(source, "public async Task<CustomerBookingResponse> CreateBookingAsync", "public async Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync");

        var createIndex = createBlock.IndexOf("var created = await _reservationService.CreateAsync", StringComparison.OrdinalIgnoreCase);
        var notificationIndex = createBlock.IndexOf("await PublishBookingNotificationAsync(created", StringComparison.OrdinalIgnoreCase);

        Assert.True(createIndex >= 0, "Customer booking creation must call reservation creation.");
        Assert.True(notificationIndex > createIndex, "Confirmation notification must be queued after reservation creation completes.");
        Assert.Contains("EventCode = \"BookingConfirmed\"", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Channel = \"Email\"", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RecipientType = \"Guest\"", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RelatedEntityType = \"Booking\"", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RelatedEntityId = created.BookingId", source, StringComparison.OrdinalIgnoreCase);
    }

    private static string Extract(string source, string startMarker, string endMarker)
    {
        var start = source.IndexOf(startMarker, StringComparison.OrdinalIgnoreCase);
        Assert.True(start >= 0, $"Missing start marker: {startMarker}");

        var end = source.IndexOf(endMarker, start + startMarker.Length, StringComparison.OrdinalIgnoreCase);
        Assert.True(end > start, $"Missing end marker: {endMarker}");

        return source[start..end];
    }

    private static string Source(params string[] parts) => Path.Combine([RepoRoot(), .. parts]);

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Unable to locate repository root.");
    }
}
