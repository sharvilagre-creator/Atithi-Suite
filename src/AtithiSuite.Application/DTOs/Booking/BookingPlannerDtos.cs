namespace AtithiSuite.Application.DTOs.Booking;

public sealed class BookingPlannerQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? View { get; set; }
    public Guid? RoomTypeId { get; set; }
    public long? FloorId { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public int? BookingSourceId { get; set; }
    public string? Search { get; set; }
}

public sealed class BookingPlannerDaySummaryQuery
{
    public DateOnly? Date { get; set; }
    public Guid? RoomTypeId { get; set; }
    public long? FloorId { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public int? BookingSourceId { get; set; }
    public string? Search { get; set; }
}

public sealed class BookingPlannerMonthSummaryQuery
{
    public int Year { get; set; }
    public int Month { get; set; }
    public Guid? RoomTypeId { get; set; }
    public long? FloorId { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public int? BookingSourceId { get; set; }
    public string? Search { get; set; }
}

public sealed class BookingPlannerResponse
{
    public Guid HotelId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string View { get; set; } = "week";
    public IReadOnlyList<BookingPlannerRoomDto> Rooms { get; set; } = Array.Empty<BookingPlannerRoomDto>();
    public IReadOnlyList<BookingPlannerBookingDto> Bookings { get; set; } = Array.Empty<BookingPlannerBookingDto>();
    public IReadOnlyList<BookingPlannerBlockDto> RoomBlocks { get; set; } = Array.Empty<BookingPlannerBlockDto>();
    public IReadOnlyList<BookingPlannerBlockDto> MaintenanceBlocks { get; set; } = Array.Empty<BookingPlannerBlockDto>();
    public IReadOnlyList<BookingPlannerDailySummaryDto> DailySummaries { get; set; } = Array.Empty<BookingPlannerDailySummaryDto>();
    public BookingPlannerSummaryDto Summary { get; set; } = new();
}

public sealed class BookingPlannerDaySummaryResponse
{
    public Guid HotelId { get; set; }
    public DateOnly Date { get; set; }
    public BookingPlannerSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<BookingPlannerBookingDto> Arrivals { get; set; } = Array.Empty<BookingPlannerBookingDto>();
    public IReadOnlyList<BookingPlannerBookingDto> Departures { get; set; } = Array.Empty<BookingPlannerBookingDto>();
    public IReadOnlyList<BookingPlannerBookingDto> InHouseGuests { get; set; } = Array.Empty<BookingPlannerBookingDto>();
    public IReadOnlyList<BookingPlannerRoomStatusDto> Rooms { get; set; } = Array.Empty<BookingPlannerRoomStatusDto>();
}

public sealed class BookingPlannerMonthSummaryResponse
{
    public Guid HotelId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public BookingPlannerSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<BookingPlannerDailySummaryDto> DailySummaries { get; set; } = Array.Empty<BookingPlannerDailySummaryDto>();
}

public sealed class BookingPlannerRoomDto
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

public sealed class BookingPlannerBookingDto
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

public sealed class BookingPlannerBlockDto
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

public sealed class BookingPlannerDailySummaryDto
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

public sealed class BookingPlannerSummaryDto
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

public sealed class BookingPlannerRoomStatusDto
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
    public Guid? CurrentBookingId { get; set; }
    public string? CurrentBookingNumber { get; set; }
    public string? CurrentGuestName { get; set; }
    public DateOnly? CurrentCheckoutDate { get; set; }
    public Guid? UpcomingBookingId { get; set; }
    public string? UpcomingBookingNumber { get; set; }
    public string? UpcomingGuestName { get; set; }
    public DateOnly? UpcomingCheckInDate { get; set; }
}

public sealed class BookingPlannerErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public IDictionary<string, string[]> Errors { get; set; } = new Dictionary<string, string[]>();
}
