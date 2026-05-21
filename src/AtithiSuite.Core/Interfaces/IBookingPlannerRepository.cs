namespace AtithiSuite.Core.Interfaces;

public interface IBookingPlannerRepository
{
    Task<BookingPlannerResult> GetPlannerAsync(BookingPlannerCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerDaySummaryResult> GetDaySummaryAsync(BookingPlannerDaySummaryCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerMonthSummaryResult> GetMonthSummaryAsync(BookingPlannerMonthSummaryCommand command, CancellationToken cancellationToken = default);
}

public class BookingPlannerFilterCommand
{
    public Guid HotelId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public long? FloorId { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public int? BookingSourceId { get; set; }
    public string? Search { get; set; }
}

public sealed class BookingPlannerCommand : BookingPlannerFilterCommand
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string View { get; set; } = "week";
}

public sealed class BookingPlannerDaySummaryCommand : BookingPlannerFilterCommand
{
    public DateOnly Date { get; set; }
}

public sealed class BookingPlannerMonthSummaryCommand : BookingPlannerFilterCommand
{
    public int Year { get; set; }
    public int Month { get; set; }
}

public sealed class BookingPlannerResult
{
    public IReadOnlyList<BookingPlannerRoomRecord> Rooms { get; set; } = Array.Empty<BookingPlannerRoomRecord>();
    public IReadOnlyList<BookingPlannerBookingRecord> Bookings { get; set; } = Array.Empty<BookingPlannerBookingRecord>();
    public IReadOnlyList<BookingPlannerBlockRecord> RoomBlocks { get; set; } = Array.Empty<BookingPlannerBlockRecord>();
    public IReadOnlyList<BookingPlannerBlockRecord> MaintenanceBlocks { get; set; } = Array.Empty<BookingPlannerBlockRecord>();
    public IReadOnlyList<BookingPlannerDailySummaryRecord> DailySummaries { get; set; } = Array.Empty<BookingPlannerDailySummaryRecord>();
    public BookingPlannerSummaryRecord Summary { get; set; } = new();
}

public sealed class BookingPlannerDaySummaryResult
{
    public BookingPlannerSummaryRecord Summary { get; set; } = new();
    public IReadOnlyList<BookingPlannerBookingRecord> Arrivals { get; set; } = Array.Empty<BookingPlannerBookingRecord>();
    public IReadOnlyList<BookingPlannerBookingRecord> Departures { get; set; } = Array.Empty<BookingPlannerBookingRecord>();
    public IReadOnlyList<BookingPlannerBookingRecord> InHouseGuests { get; set; } = Array.Empty<BookingPlannerBookingRecord>();
    public IReadOnlyList<BookingPlannerRoomStatusRecord> Rooms { get; set; } = Array.Empty<BookingPlannerRoomStatusRecord>();
}

public sealed class BookingPlannerMonthSummaryResult
{
    public BookingPlannerSummaryRecord Summary { get; set; } = new();
    public IReadOnlyList<BookingPlannerDailySummaryRecord> DailySummaries { get; set; } = Array.Empty<BookingPlannerDailySummaryRecord>();
}

public class BookingPlannerRoomRecord
{
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public long? BuildingId { get; set; }
    public string? BuildingName { get; set; }
    public long? FloorId { get; set; }
    public string? FloorName { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; }
    public bool CanAssign { get; set; }
}

public sealed class BookingPlannerBookingRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public Guid? RoomId { get; set; }
    public string? RoomNumber { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public int? BookingSourceId { get; set; }
    public string? BookingSourceName { get; set; }
    public string? BookingType { get; set; }
    public string? SpecialRequest { get; set; }
    public TimeOnly? ExpectedArrivalTime { get; set; }
}

public sealed class BookingPlannerBlockRecord
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string BlockType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string BlockStatus { get; set; } = string.Empty;
}

public sealed class BookingPlannerDailySummaryRecord
{
    public DateOnly BusinessDate { get; set; }
    public int TotalBookings { get; set; }
    public int Arrivals { get; set; }
    public int Departures { get; set; }
    public int InHouse { get; set; }
    public int AvailableRooms { get; set; }
    public decimal OccupancyPercentage { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class BookingPlannerSummaryRecord
{
    public int Arrivals { get; set; }
    public int Departures { get; set; }
    public int InHouse { get; set; }
    public int AvailableRooms { get; set; }
    public int BlockedRooms { get; set; }
    public int MaintenanceRooms { get; set; }
    public decimal OccupancyPercentage { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class BookingPlannerRoomStatusRecord : BookingPlannerRoomRecord
{
    public Guid? CurrentBookingId { get; set; }
    public string? CurrentBookingNumber { get; set; }
    public string? CurrentGuestName { get; set; }
    public DateOnly? CurrentCheckoutDate { get; set; }
    public Guid? UpcomingBookingId { get; set; }
    public string? UpcomingBookingNumber { get; set; }
    public string? UpcomingGuestName { get; set; }
    public DateOnly? UpcomingCheckInDate { get; set; }
}
