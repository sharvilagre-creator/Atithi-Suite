namespace AtithiSuite.Core.Interfaces;

public interface ICheckInRepository
{
    Task<IReadOnlyList<CheckInArrivalResult>> GetArrivalsAsync(CheckInQuery command, CancellationToken cancellationToken = default);
    Task<ArrivalListResult> GetHotelArrivalsAsync(HotelArrivalsQuery query, CancellationToken cancellationToken = default);
    Task<RoomAssignmentOptionsResult?> GetRoomAssignmentOptionsAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssignableRoomResult>> GetAvailableRoomsAsync(AvailableRoomsQuery query, CancellationToken cancellationToken = default);
    Task<RoomAssignmentResult?> AssignRoomAsync(RoomAssignmentCommand command, CancellationToken cancellationToken = default);
    Task<bool> ReleaseRoomAssignmentAsync(ReleaseRoomAssignmentCommand command, CancellationToken cancellationToken = default);
    Task<CheckInReadinessResult?> GetCheckInReadinessAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<CheckInResult?> CheckInAsync(CheckInCommand command, CancellationToken cancellationToken = default);
    Task<InHouseGuestsResult> GetInHouseGuestsAsync(InHouseGuestsQueryCore query, CancellationToken cancellationToken = default);
    Task<RegistrationCardResult?> GetRegistrationCardAsync(Guid bookingId, CancellationToken cancellationToken = default);
}

public sealed class CheckInQuery
{
    public Guid? HotelId { get; set; }
    public DateOnly? Date { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public string? Mode { get; set; }
}

public sealed class HotelArrivalsQuery
{
    public Guid HotelId { get; set; }
    public DateOnly ArrivalDate { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public string? RoomAssigned { get; set; }
    public string? Search { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class ArrivalListResult
{
    public Guid HotelId { get; set; }
    public DateOnly ArrivalDate { get; set; }
    public ArrivalSummaryResult Summary { get; set; } = new();
    public IReadOnlyList<CheckInArrivalResult> Items { get; set; } = Array.Empty<CheckInArrivalResult>();
    public int TotalCount { get; set; }
}

public sealed class ArrivalSummaryResult
{
    public int Arrivals { get; set; }
    public int RoomAssigned { get; set; }
    public int PendingAssignment { get; set; }
    public int PendingPayment { get; set; }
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
    public string? CustomerEmail { get; set; }
    public string PrimaryGuestName { get; set; } = string.Empty;
    public string? PrimaryGuestMobile { get; set; }
    public string? PrimaryGuestEmail { get; set; }
    public string RoomTypeNames { get; set; } = string.Empty;
    public string AssignedRoomNumbers { get; set; } = string.Empty;
    public int RequiredRooms { get; set; }
    public int AssignedRooms { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string IdProofStatus { get; set; } = "Missing";
    public string RoomAssignmentStatus { get; set; } = "NotAssigned";
    public string? ExpectedArrivalTime { get; set; }
    public string? DefaultCheckInTimeLocal { get; set; }
    public bool CanAssignRoom { get; set; }
    public bool CanCheckIn { get; set; }
    public bool CanCollectPayment { get; set; }
    public bool CanPrintRegistrationCard { get; set; }
    public byte[]? RowVersion { get; set; }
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
    public string AssignmentStatus { get; set; } = "Assigned";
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
    public string? BedTypeName { get; set; }
    public string? ViewTypeName { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; }
    public bool IsEligible { get; set; }
    public string? BlockedReason { get; set; }
}

public sealed class AvailableRoomsQuery
{
    public Guid BookingId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public int? FloorId { get; set; }
    public int? BedTypeId { get; set; }
    public int? ViewTypeId { get; set; }
}

public sealed class RoomAssignmentCommand
{
    public Guid BookingId { get; set; }
    public Guid? BookingRoomLineId { get; set; }
    public Guid RoomId { get; set; }
    public Guid? GuestId { get; set; }
    public DateOnly? AssignedFromDate { get; set; }
    public DateOnly? AssignedToDate { get; set; }
    public bool ReplaceExistingAssignment { get; set; } = true;
    public bool OverrideHousekeeping { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Remarks { get; set; }
    public byte[]? BookingRowVersion { get; set; }
}

public sealed class ReleaseRoomAssignmentCommand
{
    public Guid AssignmentId { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
    public byte[]? AssignmentRowVersion { get; set; }
}

public sealed class CheckInCommand
{
    public Guid BookingId { get; set; }
    public Guid? BookingRoomLineId { get; set; }
    public Guid? RoomId { get; set; }
    public byte[]? BookingRowVersion { get; set; }
    public bool GuestDocumentsVerified { get; set; }
    public bool IdentityVerified { get; set; }
    public bool PaymentVerified { get; set; }
    public bool BalanceAllowed { get; set; }
    public string? BalanceAllowedReason { get; set; }
    public string? VehicleNumber { get; set; }
    public string? GuestSignatureUrl { get; set; }
    public bool OverrideHousekeeping { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Remarks { get; set; }
}

public sealed class RoomAssignmentResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public Guid? AssignmentId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string AssignmentStatus { get; set; } = "Assigned";
    public int AssignedRooms { get; set; }
    public int RequiredRooms { get; set; }
    public byte[]? RowVersion { get; set; }
}

public sealed class CheckInResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = "CheckedIn";
    public DateTime CheckedInOnUtc { get; set; }
    public string AssignedRoomNumbers { get; set; } = string.Empty;
    public byte[]? RowVersion { get; set; }
}

public sealed class CheckInReadinessResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public bool CanCheckIn { get; set; }
    public byte[]? RowVersion { get; set; }
    public IReadOnlyList<CheckInReadinessIssueResult> Issues { get; set; } = Array.Empty<CheckInReadinessIssueResult>();
    public IReadOnlyList<CheckInReadinessIssueResult> Warnings { get; set; } = Array.Empty<CheckInReadinessIssueResult>();
    public IReadOnlyList<CheckInChecklistItemResult> Checklist { get; set; } = Array.Empty<CheckInChecklistItemResult>();
}

public sealed class CheckInReadinessIssueResult
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = "Error";
    public bool CanOverride { get; set; }
    public string? RequiredPermission { get; set; }
}

public sealed class CheckInChecklistItemResult
{
    public string Code { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Status { get; set; } = "NotApplicable";
    public string? Message { get; set; }
}

public sealed class InHouseGuestsQueryCore
{
    public Guid HotelId { get; set; }
    public DateOnly Date { get; set; }
    public Guid? RoomTypeId { get; set; }
    public int? FloorId { get; set; }
    public string? PaymentStatus { get; set; }
    public string? Search { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class InHouseGuestsResult
{
    public Guid HotelId { get; set; }
    public DateOnly Date { get; set; }
    public IReadOnlyList<InHouseGuestResult> Items { get; set; } = Array.Empty<InHouseGuestResult>();
    public int TotalCount { get; set; }
}

public sealed class InHouseGuestResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string RoomNumbers { get; set; } = string.Empty;
    public string RoomTypeNames { get; set; } = string.Empty;
    public string FloorNames { get; set; } = string.Empty;
    public DateTime? ActualCheckInOnUtc { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal BalanceAmount { get; set; }
}

public sealed class RegistrationCardResult
{
    public string HotelName { get; set; } = string.Empty;
    public string HotelAddress { get; set; } = string.Empty;
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? DocumentType { get; set; }
    public string? DocumentNumber { get; set; }
    public string RoomNumbers { get; set; } = string.Empty;
    public string RoomTypeNames { get; set; } = string.Empty;
    public DateTime? ActualCheckInOnUtc { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "INR";
    public string TermsAndConditions { get; set; } = string.Empty;
}

public sealed class CheckInRepositoryException : Exception
{
    public CheckInRepositoryException(string message, bool isConflict = false, Exception? innerException = null)
        : base(message, innerException) => IsConflict = isConflict;

    public bool IsConflict { get; }
}
