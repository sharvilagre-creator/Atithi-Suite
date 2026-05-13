namespace AtithiSuite.Application.DTOs.Booking;

public sealed class CancellationQuoteRequest
{
    public string? CancellationReason { get; set; }
    public DateTime? CancelledOnUtc { get; set; }
}

public sealed class CancelBookingRequest
{
    public string RowVersion { get; set; } = string.Empty;
    public string? CancellationReason { get; set; }
    public string? CancellationRemarks { get; set; }
}

public sealed class NoShowQuoteRequest
{
    public DateTime? MarkedOnUtc { get; set; }
    public string? Remarks { get; set; }
}

public sealed class MarkNoShowRequest
{
    public string RowVersion { get; set; } = string.Empty;
    public string? NoShowReason { get; set; }
    public string? NoShowRemarks { get; set; }
}

public sealed class CancellationQuoteResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal CancellationCharge { get; set; }
    public decimal RefundDueAmount { get; set; }
    public decimal BalanceToCollect { get; set; }
    public bool InventoryWillBeReleased { get; set; }
    public int? PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string RowVersion { get; set; } = string.Empty;
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
}

public sealed class NoShowQuoteResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal NoShowCharge { get; set; }
    public decimal RefundDueAmount { get; set; }
    public decimal BalanceToCollect { get; set; }
    public bool InventoryWillBeReleased { get; set; }
    public int? PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string RowVersion { get; set; } = string.Empty;
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
}

public sealed class CancelBookingResponse
{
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
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class MarkNoShowResponse
{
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
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class NoShowCandidatesResponse
{
    public Guid HotelId { get; set; }
    public DateOnly SelectedDate { get; set; }
    public IReadOnlyList<NoShowCandidateResponse> Items { get; set; } = Array.Empty<NoShowCandidateResponse>();
}

public sealed class NoShowCandidateResponse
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
    public string RowVersion { get; set; } = string.Empty;
}
