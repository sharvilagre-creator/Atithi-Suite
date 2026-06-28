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
    // Physical planning blocks come from RoomMaintenanceBlocks; sellable capacity is handled by RoomInventories.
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
    public string? BedTypeCode { get; set; }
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
    public Guid? BookingRoomLineId { get; set; }
    public Guid? RoomAssignmentId { get; set; }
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
    public string AssignmentStatus { get; set; } = string.Empty;
    public string BookingRowVersion { get; set; } = string.Empty;
    public bool CanDrag { get; set; }
    public bool CanResize { get; set; }
    public bool CanSplit { get; set; }
    public bool CanMerge { get; set; }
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
    public string? BedTypeCode { get; set; }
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

public sealed class BookingPlannerMovePreviewRequest
{
    public Guid? HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid RoomAssignmentId { get; set; }
    public Guid FromRoomId { get; set; }
    public Guid ToRoomId { get; set; }
    public DateOnly OldCheckInDate { get; set; }
    public DateOnly OldCheckoutDate { get; set; }
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public string BookingRowVersion { get; set; } = string.Empty;
}

public sealed class BookingPlannerMoveRequest
{
    public Guid? HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid RoomAssignmentId { get; set; }
    public Guid ToRoomId { get; set; }
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string BookingRowVersion { get; set; } = string.Empty;
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerMovePreviewResponse
{
    public bool CanMove { get; set; }
    public bool RequiresConfirmation { get; set; } = true;
    public bool RequiresManagerApproval { get; set; }
    public string MovementType { get; set; } = "RoomChange";
    public decimal OldTotalAmount { get; set; }
    public decimal NewTotalAmount { get; set; }
    public decimal DifferenceAmount { get; set; }
    public string PaymentImpact { get; set; } = "NoChange";
    public string InventoryImpact { get; set; } = "Available";
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerMoveResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public BookingPlannerMoveResultDto Data { get; set; } = new();
}

public sealed class BookingPlannerMoveResultDto
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string NewRoomNumber { get; set; } = string.Empty;
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public decimal NewGrandTotal { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string BookingRowVersion { get; set; } = string.Empty;
}

public sealed class BookingPlannerResizePreviewRequest
{
    public Guid? HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid RoomAssignmentId { get; set; }
    public DateOnly OldCheckInDate { get; set; }
    public DateOnly OldCheckoutDate { get; set; }
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public string BookingRowVersion { get; set; } = string.Empty;
}

public sealed class BookingPlannerResizeRequest
{
    public Guid? HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid RoomAssignmentId { get; set; }
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string BookingRowVersion { get; set; } = string.Empty;
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerResizePreviewResponse
{
    public bool CanResize { get; set; }
    public string ResizeType { get; set; } = "ExtendStay";
    public int OldNights { get; set; }
    public int NewNights { get; set; }
    public decimal OldTotalAmount { get; set; }
    public decimal NewTotalAmount { get; set; }
    public decimal DifferenceAmount { get; set; }
    public bool InventoryAvailable { get; set; }
    public string PaymentImpact { get; set; } = "NoChange";
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerResizeResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public BookingPlannerResizeResultDto Data { get; set; } = new();
}

public sealed class BookingPlannerResizeResultDto
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public int NewNights { get; set; }
    public decimal NewGrandTotal { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string BookingRowVersion { get; set; } = string.Empty;
}

public sealed class BookingPlannerQuickViewResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public decimal BalanceAmount { get; set; }
    public string BookingRowVersion { get; set; } = string.Empty;
    public IReadOnlyList<string> AllowedActions { get; set; } = Array.Empty<string>();
}

public sealed class BookingPlannerModificationHistoryDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? OldValueJson { get; set; }
    public string? NewValueJson { get; set; }
    public string? Reason { get; set; }
    public Guid? ModifiedBy { get; set; }
    public string? ModifiedByName { get; set; }
    public DateTime ModifiedOnUtc { get; set; }
}

public class BookingPlannerRoomSplitPreviewRequest
{
    public Guid? HotelId { get; set; }
    public Guid CurrentRoomAssignmentId { get; set; }
    public DateOnly SplitDate { get; set; }
    public Guid NewRoomId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string BookingRowVersion { get; set; } = string.Empty;
}

public sealed class BookingPlannerRoomSplitRequest : BookingPlannerRoomSplitPreviewRequest
{
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerRoomSplitPreviewResponse
{
    public bool CanSplit { get; set; }
    public DateOnly SplitDate { get; set; }
    public IReadOnlyList<BookingPlannerRoomSegmentDto> Segments { get; set; } = Array.Empty<BookingPlannerRoomSegmentDto>();
    public string PriceImpact { get; set; } = "NoChange";
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerRoomSplitResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IReadOnlyList<BookingPlannerRoomSegmentDto> Segments { get; set; } = Array.Empty<BookingPlannerRoomSegmentDto>();
}

public class BookingPlannerRoomMergePreviewRequest
{
    public Guid? HotelId { get; set; }
    public IReadOnlyList<Guid> AssignmentIds { get; set; } = Array.Empty<Guid>();
    public Guid TargetRoomId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string BookingRowVersion { get; set; } = string.Empty;
}

public sealed class BookingPlannerRoomMergeRequest : BookingPlannerRoomMergePreviewRequest
{
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerRoomMergePreviewResponse
{
    public bool CanMerge { get; set; }
    public DateOnly MergedFromDate { get; set; }
    public DateOnly MergedToDate { get; set; }
    public string TargetRoomNumber { get; set; } = string.Empty;
    public string AvailabilityImpact { get; set; } = "Available";
    public string PriceImpact { get; set; } = "NoChange";
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerRoomMergeResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public BookingPlannerRoomSegmentDto Segment { get; set; } = new();
}

public sealed class BookingPlannerRoomSegmentDto
{
    public Guid? RoomAssignmentId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
}

public sealed class BookingPlannerErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public IDictionary<string, string[]> Errors { get; set; } = new Dictionary<string, string[]>();
}
