namespace AtithiSuite.Application.DTOs.Booking;

public sealed class CheckInListQuery
{
    public Guid? HotelId { get; set; }
    public DateOnly? Date { get; set; }
    public DateOnly? ArrivalDate { get; set; }
    public string? Status { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public string? RoomAssigned { get; set; }
    public string? Search { get; set; }
    public string? Mode { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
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
    public string IdProofStatus { get; set; } = "Missing";
    public string RoomAssignmentStatus { get; set; } = "NotAssigned";
    public string? ExpectedArrivalTime { get; set; }
    public bool CanAssignRoom { get; set; }
    public bool CanCheckIn { get; set; }
    public bool CanCollectPayment { get; set; }
    public bool CanPrintRegistrationCard { get; set; }
    public string? RowVersion { get; set; }
    public DateTime? ExpectedArrivalOnUtc { get; set; }
    public DateTime? ConfirmedOnUtc { get; set; }
    public DateTime? CheckedInOnUtc { get; set; }
}

public sealed class ArrivalSummaryDto
{
    public int Arrivals { get; set; }
    public int RoomAssigned { get; set; }
    public int PendingAssignment { get; set; }
    public int PendingPayment { get; set; }
}

public sealed class ArrivalListResponse
{
    public Guid? HotelId { get; set; }
    public DateOnly ArrivalDate { get; set; }
    public ArrivalSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<ArrivalBookingDto> Items { get; set; } = Array.Empty<ArrivalBookingDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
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
    public string AssignmentStatus { get; set; } = "Assigned";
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

public sealed class AssignRoomRequest
{
    public Guid? BookingRoomLineId { get; set; }
    public Guid RoomId { get; set; }
    public Guid? GuestId { get; set; }
    public DateOnly? AssignedFromDate { get; set; }
    public DateOnly? AssignedToDate { get; set; }
    public bool ReplaceExistingAssignment { get; set; } = true;
    public bool OverrideHousekeeping { get; set; }
    public string? Remarks { get; set; }
    public string? BookingRowVersion { get; set; }
}

public sealed class ReleaseRoomAssignmentRequest
{
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
    public string? AssignmentRowVersion { get; set; }
}

public sealed class CheckInRequest
{
    public Guid? BookingRoomLineId { get; set; }
    public Guid? RoomId { get; set; }
    public string? BookingRowVersion { get; set; }
    public bool GuestDocumentsVerified { get; set; }
    public bool IdentityVerified { get; set; }
    public bool PaymentVerified { get; set; }
    public bool BalanceAllowed { get; set; }
    public string? BalanceAllowedReason { get; set; }
    public string? VehicleNumber { get; set; }
    public string? GuestSignatureUrl { get; set; }
    public bool OverrideHousekeeping { get; set; }
    public string? Remarks { get; set; }
}

public sealed class RoomAssignmentResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public Guid? AssignmentId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string AssignmentStatus { get; set; } = "Assigned";
    public int AssignedRooms { get; set; }
    public int RequiredRooms { get; set; }
    public string? RowVersion { get; set; }
    public string Message { get; set; } = "Room assigned successfully.";
}

public sealed class OperationResponse
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
}

public sealed class CheckInResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = "CheckedIn";
    public DateTime CheckedInOnUtc { get; set; }
    public string AssignedRoomNumbers { get; set; } = string.Empty;
    public string? RowVersion { get; set; }
    public bool RegistrationCardAvailable { get; set; }
    public string Message { get; set; } = "Guest checked in successfully.";
}

public sealed class CheckInReadinessDto
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public bool CanCheckIn { get; set; }
    public string? RowVersion { get; set; }
    public IReadOnlyList<CheckInReadinessIssueDto> Issues { get; set; } = Array.Empty<CheckInReadinessIssueDto>();
    public IReadOnlyList<CheckInReadinessIssueDto> Warnings { get; set; } = Array.Empty<CheckInReadinessIssueDto>();
    public IReadOnlyList<CheckInChecklistItemDto> Checklist { get; set; } = Array.Empty<CheckInChecklistItemDto>();
}

public sealed class CheckInReadinessIssueDto
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = "Error";
    public bool CanOverride { get; set; }
    public string? RequiredPermission { get; set; }
}

public sealed class CheckInChecklistItemDto
{
    public string Code { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Status { get; set; } = "NotApplicable";
    public string? Message { get; set; }
}

public sealed class InHouseGuestsQuery
{
    public DateOnly? Date { get; set; }
    public Guid? RoomTypeId { get; set; }
    public int? FloorId { get; set; }
    public string? PaymentStatus { get; set; }
    public string? Search { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class InHouseGuestsResponse
{
    public Guid HotelId { get; set; }
    public DateOnly Date { get; set; }
    public IReadOnlyList<InHouseGuestDto> Items { get; set; } = Array.Empty<InHouseGuestDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class InHouseGuestDto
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
    public decimal FolioBalanceAmount { get; set; }
    public bool CanCollectPayment { get; set; }
    public bool CanViewFolio { get; set; }
    public bool CanPostCharge { get; set; }
    public bool CanRoomMove { get; set; }
    public bool CanExtendStay { get; set; }
    public bool CanCheckout { get; set; }
}

public sealed class RegistrationCardDto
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
    public string GuestSignatureLabel { get; set; } = "Guest Signature";
    public string StaffSignatureLabel { get; set; } = "Staff Signature";
}
