namespace AtithiSuite.Core.Entities;

public class Payment
{
    public Guid PaymentId { get; set; }
    public Guid BookingId { get; set; }
    public string? Provider { get; set; }
    public string? TransactionId { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? PaidAt { get; set; }

    public Booking Booking { get; set; } = null!;
}
