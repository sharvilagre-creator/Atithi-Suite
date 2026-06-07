namespace AtithiSuite.Core.Interfaces;

public interface ICheckoutRepository
{
    Task<DepartureListResult> GetDeparturesAsync(DepartureListCommand command, CancellationToken cancellationToken = default);
    Task<CheckoutReadinessResult?> GetReadinessAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
    Task<InvoicePreviewResult?> PreviewInvoiceAsync(Guid bookingId, InvoiceBillingCommand command, Guid actorId, CancellationToken cancellationToken = default);
    Task<CheckoutResult?> ConfirmCheckoutAsync(CheckoutCommand command, CancellationToken cancellationToken = default);
    Task<InvoiceDetailResult?> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default);
    Task<InvoiceListResult> GetInvoicesAsync(InvoiceListCommand command, CancellationToken cancellationToken = default);
}

public sealed class DepartureListCommand
{
    public Guid HotelId { get; set; }
    public DateOnly DepartureDate { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public string? FolioStatus { get; set; }
    public string? BalanceStatus { get; set; }
    public Guid? RoomTypeId { get; set; }
    public int? FloorId { get; set; }
    public string? Search { get; set; }
    public bool IncludeOverdueDepartures { get; set; } = true;
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class DepartureListResult
{
    public Guid HotelId { get; set; }
    public DateOnly DepartureDate { get; set; }
    public IReadOnlyList<DepartureListItemResult> Items { get; set; } = Array.Empty<DepartureListItemResult>();
    public int TotalCount { get; set; }
}

public sealed class DepartureListItemResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? GuestEmail { get; set; }
    public string? CustomerEmail { get; set; }
    public string? BillingEmail { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string BedTypeName { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public decimal FolioTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string FolioStatus { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "INR";
    public string? DefaultCheckoutTimeLocal { get; set; }
    public byte[] BookingRowVersion { get; set; } = [];
    public byte[] FolioRowVersion { get; set; } = [];
}

public sealed class CheckoutReadinessResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public bool CanCheckout { get; set; }
    public byte[] BookingRowVersion { get; set; } = [];
    public byte[] FolioRowVersion { get; set; } = [];
    public IReadOnlyList<CheckoutIssueResult> Issues { get; set; } = Array.Empty<CheckoutIssueResult>();
    public IReadOnlyList<CheckoutIssueResult> Warnings { get; set; } = Array.Empty<CheckoutIssueResult>();
    public IReadOnlyList<CheckoutChecklistItemResult> Checklist { get; set; } = Array.Empty<CheckoutChecklistItemResult>();
    public CheckoutSummaryResult Summary { get; set; } = new();
}

public sealed class CheckoutIssueResult
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = "Error";
    public bool CanOverride { get; set; }
    public string? RequiredPermission { get; set; }
}

public sealed class CheckoutChecklistItemResult
{
    public string Code { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Status { get; set; } = "NotApplicable";
    public string? Message { get; set; }
}

public sealed class CheckoutSummaryResult
{
    public Guid FolioId { get; set; }
    public string FolioNumber { get; set; } = string.Empty;
    public string FolioStatus { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "INR";
    public decimal RoomCharges { get; set; }
    public decimal ExtraCharges { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalCharges { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string RoomNumbers { get; set; } = string.Empty;
    public string RoomTypeNames { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public DateTime? ActualCheckInOnUtc { get; set; }
}

public class InvoiceBillingCommand
{
    public string InvoiceType { get; set; } = "TaxInvoice";
    public string BillingTo { get; set; } = "Guest";
    public string BillingName { get; set; } = string.Empty;
    public string? BillingEmail { get; set; }
    public string? BillingPhone { get; set; }
    public string? BillingAddress { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? PlaceOfSupply { get; set; }
    public DateTime? InvoiceDateUtc { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? Notes { get; set; }
    public string? FooterText { get; set; }
}

public sealed class CheckoutCommand : InvoiceBillingCommand
{
    public Guid BookingId { get; set; }
    public Guid ActorId { get; set; }
    public byte[] BookingRowVersion { get; set; } = [];
    public byte[] FolioRowVersion { get; set; } = [];
    public bool RoomKeysReturned { get; set; }
    public bool MiniBarChecked { get; set; }
    public bool HousekeepingNotified { get; set; } = true;
    public bool BalanceAllowed { get; set; }
    public bool HasBalanceOverridePermission { get; set; }
    public string? BalanceAllowedReason { get; set; }
    public string? Remarks { get; set; }
}

public class InvoicePreviewResult
{
    public byte[] BookingRowVersion { get; set; } = [];
    public byte[] FolioRowVersion { get; set; } = [];
    public Guid? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public string InvoiceType { get; set; } = "TaxInvoice";
    public string BillingTo { get; set; } = "Guest";
    public string BillingName { get; set; } = string.Empty;
    public string? BillingEmail { get; set; }
    public string? BillingPhone { get; set; }
    public string? BillingAddress { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? PlaceOfSupply { get; set; }
    public DateTime InvoiceDateUtc { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string LanguageCode { get; set; } = "en-IN";
    public decimal SubTotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal RoundOffAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string InvoiceStatus { get; set; } = "Preview";
    public string? Notes { get; set; }
    public string? FooterText { get; set; }
    public IReadOnlyList<InvoiceLineResult> Lines { get; set; } = Array.Empty<InvoiceLineResult>();
    public IReadOnlyList<InvoiceTaxBreakdownResult> TaxBreakdowns { get; set; } = Array.Empty<InvoiceTaxBreakdownResult>();
}

public sealed class InvoiceLineResult
{
    public Guid? Id { get; set; }
    public Guid? BookingDailyRateId { get; set; }
    public Guid? FolioChargeId { get; set; }
    public string LineType { get; set; } = string.Empty;
    public DateOnly? ServiceDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitAmount { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public int? TaxProfileId { get; set; }
    public string TaxName { get; set; } = string.Empty;
    public decimal TaxPercentage { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal NetAmount { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class InvoiceTaxBreakdownResult
{
    public int? TaxProfileId { get; set; }
    public string TaxName { get; set; } = string.Empty;
    public decimal TaxPercentage { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
}

public sealed class CheckoutResult
{
    public bool Conflict { get; set; }
    public string? Message { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = "CheckedOut";
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string InvoiceStatus { get; set; } = "Issued";
    public string FolioStatus { get; set; } = "Closed";
    public string RoomStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Dirty";
    public DateTime CheckedOutOnUtc { get; set; }
}

public sealed class InvoiceListCommand
{
    public Guid HotelId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? InvoiceStatus { get; set; }
    public string? BillingTo { get; set; }
    public string? Search { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class InvoiceListResult
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<InvoiceListItemResult> Items { get; set; } = Array.Empty<InvoiceListItemResult>();
    public int TotalCount { get; set; }
}

public sealed class InvoiceListItemResult
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string BillingName { get; set; } = string.Empty;
    public DateTime InvoiceDateUtc { get; set; }
    public string BillingTo { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "INR";
    public string LanguageCode { get; set; } = "en-IN";
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string InvoiceStatus { get; set; } = string.Empty;
}

public sealed class InvoiceDetailResult : InvoicePreviewResult
{
    public Guid InvoiceIdValue { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string? HotelAddress { get; set; }
    public string? HotelTaxNumber { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? RoomNumbers { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public IReadOnlyList<InvoicePaymentResult> Payments { get; set; } = Array.Empty<InvoicePaymentResult>();
}

public sealed class InvoicePaymentResult
{
    public Guid PaymentId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentDirection { get; set; } = "In";
    public string PaymentMethodName { get; set; } = string.Empty;
    public decimal PaymentAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidOnUtc { get; set; }
    public string? TransactionReference { get; set; }
}

public sealed class CheckoutRepositoryException : Exception
{
    public CheckoutRepositoryException(string message, bool isConflict = false, Exception? innerException = null)
        : base(message, innerException) => IsConflict = isConflict;

    public bool IsConflict { get; }
}
