namespace AtithiSuite.Core.Interfaces;

public interface ICheckInRepository
{
    Task<IReadOnlyList<CheckInArrivalResult>> GetArrivalsAsync(CheckInQuery command, CancellationToken cancellationToken = default);
    Task<RoomAssignmentOptionsResult?> GetRoomAssignmentOptionsAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<RoomAssignmentResult?> AssignRoomAsync(RoomAssignmentCommand command, CancellationToken cancellationToken = default);
    Task<CheckInResult?> CheckInAsync(CheckInCommand command, CancellationToken cancellationToken = default);
}

public sealed class CheckInQuery
{
    public Guid? HotelId { get; set; }
    public DateOnly? Date { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public string? Mode { get; set; }
}

public sealed class CheckInArrivalResult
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

public sealed class RoomAssignmentOptionsResult
{
    public CheckInArrivalResult Booking { get; set; } = new();
    public IReadOnlyList<BookingRoomLineAssignmentResult> RoomLines { get; set; } = Array.Empty<BookingRoomLineAssignmentResult>();
    public IReadOnlyList<AssignableRoomResult> Rooms { get; set; } = Array.Empty<AssignableRoomResult>();
}

public sealed class BookingRoomLineAssignmentResult
{
    public Guid BookingRoomLineId { get; set; }
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid RatePlanId { get; set; }
    public string RatePlanName { get; set; } = string.Empty;
    public int NumberOfRooms { get; set; }
    public int AssignedRooms { get; set; }
    public IReadOnlyList<AssignedRoomResult> Assignments { get; set; } = Array.Empty<AssignedRoomResult>();
}

public sealed class AssignedRoomResult
{
    public Guid AssignmentId { get; set; }
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public string? BuildingName { get; set; }
    public DateTime AssignedOnUtc { get; set; }
}

public sealed class AssignableRoomResult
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

public sealed class RoomAssignmentCommand
{
    public Guid BookingId { get; set; }
    public Guid? BookingRoomLineId { get; set; }
    public Guid RoomId { get; set; }
    public bool ReplaceExistingAssignment { get; set; } = true;
    public bool OverrideHousekeeping { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Remarks { get; set; }
}

public sealed class CheckInCommand
{
    public Guid BookingId { get; set; }
    public Guid? BookingRoomLineId { get; set; }
    public Guid? RoomId { get; set; }
    public bool GuestDocumentsVerified { get; set; }
    public bool OverrideHousekeeping { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Remarks { get; set; }
}

public sealed class RoomAssignmentResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public int AssignedRooms { get; set; }
    public int RequiredRooms { get; set; }
}

public sealed class CheckInResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = "CheckedIn";
    public DateTime CheckedInOnUtc { get; set; }
    public string AssignedRoomNumbers { get; set; } = string.Empty;
}

public sealed class CheckInRepositoryException : Exception
{
    public CheckInRepositoryException(string message, bool isConflict = false, Exception? innerException = null)
        : base(message, innerException) => IsConflict = isConflict;

    public bool IsConflict { get; }
}
