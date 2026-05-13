namespace AtithiSuite.Application.DTOs.Booking;

public sealed class CheckInListQuery
{
    public Guid? HotelId { get; set; }
    public DateOnly? Date { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public string? Mode { get; set; }
}

public sealed class ArrivalBookingDto
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int TotalRooms { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerMobile { get; set; }
    public string PrimaryGuestName { get; set; } = string.Empty;
    public string? PrimaryGuestMobile { get; set; }
    public string RoomTypeNames { get; set; } = string.Empty;
    public string AssignedRoomNumbers { get; set; } = string.Empty;
    public int RequiredRooms { get; set; }
    public int AssignedRooms { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public DateTime? ExpectedArrivalOnUtc { get; set; }
    public DateTime? ConfirmedOnUtc { get; set; }
    public DateTime? CheckedInOnUtc { get; set; }
}

public sealed class RoomAssignmentOptionsDto
{
    public ArrivalBookingDto Booking { get; set; } = new();
    public IReadOnlyList<BookingRoomLineAssignmentDto> RoomLines { get; set; } = Array.Empty<BookingRoomLineAssignmentDto>();
    public IReadOnlyList<AssignableRoomDto> Rooms { get; set; } = Array.Empty<AssignableRoomDto>();
}

public sealed class BookingRoomLineAssignmentDto
{
    public Guid BookingRoomLineId { get; set; }
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid RatePlanId { get; set; }
    public string RatePlanName { get; set; } = string.Empty;
    public int NumberOfRooms { get; set; }
    public int AssignedRooms { get; set; }
    public IReadOnlyList<AssignedRoomDto> Assignments { get; set; } = Array.Empty<AssignedRoomDto>();
}

public sealed class AssignedRoomDto
{
    public Guid AssignmentId { get; set; }
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public string? BuildingName { get; set; }
    public DateTime AssignedOnUtc { get; set; }
}

public sealed class AssignableRoomDto
{
    public Guid RoomId { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public string? BuildingName { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; }
    public bool IsEligible { get; set; }
    public string? BlockedReason { get; set; }
}

public sealed class AssignRoomRequest
{
    public Guid? BookingRoomLineId { get; set; }
    public Guid RoomId { get; set; }
    public bool ReplaceExistingAssignment { get; set; } = true;
    public bool OverrideHousekeeping { get; set; }
    public string? Remarks { get; set; }
}

public sealed class CheckInRequest
{
    public Guid? BookingRoomLineId { get; set; }
    public Guid? RoomId { get; set; }
    public bool GuestDocumentsVerified { get; set; }
    public bool OverrideHousekeeping { get; set; }
    public string? Remarks { get; set; }
}

public sealed class RoomAssignmentResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public int AssignedRooms { get; set; }
    public int RequiredRooms { get; set; }
    public string Message { get; set; } = "Room assigned successfully.";
}

public sealed class CheckInResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = "CheckedIn";
    public DateTime CheckedInOnUtc { get; set; }
    public string AssignedRoomNumbers { get; set; } = string.Empty;
    public string Message { get; set; } = "Guest checked in successfully.";
}
