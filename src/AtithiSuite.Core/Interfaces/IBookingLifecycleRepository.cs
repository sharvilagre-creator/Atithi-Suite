namespace AtithiSuite.Core.Interfaces;

public interface IBookingLifecycleRepository
{
    Task<BookingLifecycleQuoteRecord?> GetQuoteBaseAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NoShowCandidateRecord>> GetNoShowCandidatesAsync(Guid hotelId, DateOnly selectedDate, CancellationToken cancellationToken = default);
    Task<BookingCancellationResult?> CancelAsync(BookingCancellationCommand command, CancellationToken cancellationToken = default);
    Task<BookingNoShowResult?> MarkNoShowAsync(BookingNoShowCommand command, CancellationToken cancellationToken = default);
}

public sealed class BookingLifecycleQuoteRecord
{
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public TimeOnly? ExpectedArrivalTime { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public int TotalRooms { get; set; }
    public int? CancellationPolicyId { get; set; }
    public int? NoShowPolicyId { get; set; }
    public int? RatePlanCancellationPolicyId { get; set; }
    public int? RatePlanNoShowPolicyId { get; set; }
    public int? DefaultCancellationPolicyId { get; set; }
    public int? DefaultNoShowPolicyId { get; set; }
    public int? PolicyId { get; set; }
    public string? PolicyName { get; set; }
    public string? PolicyStatus { get; set; }
    public string? CancellationPolicyName { get; set; }
    public string? CancellationPolicyStatus { get; set; }
    public string? NoShowPolicyName { get; set; }
    public string? NoShowPolicyStatus { get; set; }
    public string? CancellationChargeType { get; set; }
    public decimal CancellationChargeValue { get; set; }
    public string? NoShowChargeType { get; set; }
    public decimal NoShowChargeValue { get; set; }
    public int FreeCancellationBeforeHours { get; set; }
    public bool RefundAllowed { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class NoShowCandidateRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public TimeOnly? ExpectedArrivalTime { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = "Confirmed";
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class BookingCancellationCommand
{
    public Guid BookingId { get; set; }
    public Guid ActorId { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string CancellationReason { get; set; } = string.Empty;
    public string? CancellationRemarks { get; set; }
    public int? CancellationPolicyId { get; set; }
    public decimal CancellationCharge { get; set; }
    public decimal RefundDueAmount { get; set; }
    public decimal BalanceToCollect { get; set; }
}

public sealed class BookingNoShowCommand
{
    public Guid BookingId { get; set; }
    public Guid ActorId { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string NoShowReason { get; set; } = string.Empty;
    public string? NoShowRemarks { get; set; }
    public int? NoShowPolicyId { get; set; }
    public decimal NoShowCharge { get; set; }
    public decimal RefundDueAmount { get; set; }
    public decimal BalanceToCollect { get; set; }
}

public sealed class BookingCancellationResult
{
    public bool Conflict { get; set; }
    public string? Message { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = "Cancelled";
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal CancellationCharge { get; set; }
    public decimal RefundDueAmount { get; set; }
    public decimal BalanceToCollect { get; set; }
    public bool InventoryReleased { get; set; }
    public DateTime CancelledOnUtc { get; set; }
    public Guid StatusHistoryId { get; set; }
    public Guid SnapshotId { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class BookingNoShowResult
{
    public bool Conflict { get; set; }
    public string? Message { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = "NoShow";
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal NoShowCharge { get; set; }
    public decimal RefundDueAmount { get; set; }
    public decimal BalanceToCollect { get; set; }
    public bool InventoryReleased { get; set; }
    public DateTime MarkedOnUtc { get; set; }
    public Guid StatusHistoryId { get; set; }
    public Guid SnapshotId { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
