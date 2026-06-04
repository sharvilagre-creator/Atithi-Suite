namespace AtithiSuite.Core.Interfaces;

public interface IBookingPlannerRepository
{
    Task<BookingPlannerResult> GetPlannerAsync(BookingPlannerCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerDaySummaryResult> GetDaySummaryAsync(BookingPlannerDaySummaryCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerMonthSummaryResult> GetMonthSummaryAsync(BookingPlannerMonthSummaryCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerMovePreviewRecord> PreviewMoveAsync(BookingPlannerMovePreviewCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerMoveApplyRecord> MoveAsync(BookingPlannerMoveCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerResizePreviewRecord> PreviewResizeAsync(BookingPlannerResizePreviewCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerResizeApplyRecord> ResizeAsync(BookingPlannerResizeCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerQuickViewRecord?> GetQuickViewAsync(Guid bookingId, Guid hotelId, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingPlannerModificationHistoryRecord>> GetModificationHistoryAsync(BookingPlannerModificationHistoryCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerSplitPreviewRecord> PreviewSplitAsync(BookingPlannerSplitPreviewCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerSplitApplyRecord> SplitAsync(BookingPlannerSplitCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerMergePreviewRecord> PreviewMergeAsync(BookingPlannerMergePreviewCommand command, CancellationToken cancellationToken = default);
    Task<BookingPlannerMergeApplyRecord> MergeAsync(BookingPlannerMergeCommand command, CancellationToken cancellationToken = default);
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

public sealed class BookingPlannerBookingRecord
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
    public byte[] BookingRowVersion { get; set; } = [];
    public bool CanDrag { get; set; }
    public bool CanResize { get; set; }
    public bool CanSplit { get; set; }
    public bool CanMerge { get; set; }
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

public sealed class BookingPlannerMovePreviewCommand
{
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid RoomAssignmentId { get; set; }
    public Guid FromRoomId { get; set; }
    public Guid ToRoomId { get; set; }
    public DateOnly OldCheckInDate { get; set; }
    public DateOnly OldCheckoutDate { get; set; }
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public byte[] BookingRowVersion { get; set; } = [];
    public Guid ActorId { get; set; }
}

public sealed class BookingPlannerMoveCommand
{
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid RoomAssignmentId { get; set; }
    public Guid ToRoomId { get; set; }
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public byte[] BookingRowVersion { get; set; } = [];
    public string? PreviewToken { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class BookingPlannerMovePreviewRecord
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

public sealed class BookingPlannerMoveApplyRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string NewRoomNumber { get; set; } = string.Empty;
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public decimal NewGrandTotal { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public byte[] BookingRowVersion { get; set; } = [];
}

public sealed class BookingPlannerResizePreviewCommand
{
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid RoomAssignmentId { get; set; }
    public DateOnly OldCheckInDate { get; set; }
    public DateOnly OldCheckoutDate { get; set; }
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public byte[] BookingRowVersion { get; set; } = [];
    public Guid ActorId { get; set; }
}

public sealed class BookingPlannerResizeCommand
{
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid RoomAssignmentId { get; set; }
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public byte[] BookingRowVersion { get; set; } = [];
    public string? PreviewToken { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class BookingPlannerResizePreviewRecord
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

public sealed class BookingPlannerResizeApplyRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public int NewNights { get; set; }
    public decimal NewGrandTotal { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public byte[] BookingRowVersion { get; set; } = [];
}

public sealed class BookingPlannerQuickViewRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public decimal BalanceAmount { get; set; }
    public byte[] BookingRowVersion { get; set; } = [];
    public IReadOnlyList<string> AllowedActions { get; set; } = Array.Empty<string>();
}

public sealed class BookingPlannerModificationHistoryCommand
{
    public Guid BookingId { get; set; }
    public Guid? HotelId { get; set; }
    public Guid ActorId { get; set; }
    public int PageSize { get; set; } = 20;
}

public sealed class BookingPlannerModificationHistoryRecord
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

public class BookingPlannerSplitPreviewCommand
{
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid CurrentRoomAssignmentId { get; set; }
    public DateOnly SplitDate { get; set; }
    public Guid NewRoomId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public byte[] BookingRowVersion { get; set; } = [];
    public Guid ActorId { get; set; }
}

public sealed class BookingPlannerSplitCommand : BookingPlannerSplitPreviewCommand
{
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerSplitPreviewRecord
{
    public bool CanSplit { get; set; }
    public DateOnly SplitDate { get; set; }
    public IReadOnlyList<BookingPlannerSegmentRecord> Segments { get; set; } = Array.Empty<BookingPlannerSegmentRecord>();
    public string PriceImpact { get; set; } = "NoChange";
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerSplitApplyRecord
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IReadOnlyList<BookingPlannerSegmentRecord> Segments { get; set; } = Array.Empty<BookingPlannerSegmentRecord>();
}

public class BookingPlannerMergePreviewCommand
{
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public IReadOnlyList<Guid> AssignmentIds { get; set; } = Array.Empty<Guid>();
    public Guid TargetRoomId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public byte[] BookingRowVersion { get; set; } = [];
    public Guid ActorId { get; set; }
}

public sealed class BookingPlannerMergeCommand : BookingPlannerMergePreviewCommand
{
    public string? PreviewToken { get; set; }
}

public sealed class BookingPlannerMergePreviewRecord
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

public sealed class BookingPlannerMergeApplyRecord
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public BookingPlannerSegmentRecord Segment { get; set; } = new();
}

public sealed class BookingPlannerSegmentRecord
{
    public Guid? RoomAssignmentId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
}
