namespace AtithiSuite.Application.DTOs.Booking;

public static class CheckoutPermissions
{
    public const string View = "checkout.view";
    public const string Perform = "checkout.perform";
    public const string WithBalance = "checkout.with-balance";
    public const string Early = "checkout.early";
    public const string LateChargeWaive = "checkout.late-charge-waive";
    public const string DeparturesView = "departures.view";
}

public static class InvoicePermissions
{
    public const string View = "invoice.view";
    public const string Generate = "invoice.generate";
    public const string Print = "invoice.print";
    public const string Download = "invoice.download";
    public const string Send = "invoice.send";
    public const string Cancel = "invoice.cancel";
    public const string Void = "invoice.void";
}

public sealed class CheckoutApiResponse<T>
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}

public sealed class DepartureListQuery
{
    public DateOnly? DepartureDate { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public string? FolioStatus { get; set; }
    public string? BalanceStatus { get; set; }
    public Guid? RoomTypeId { get; set; }
    public int? FloorId { get; set; }
    public string? Search { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class DepartureListResponse
{
    public Guid HotelId { get; set; }
    public DateOnly DepartureDate { get; set; }
    public IReadOnlyList<DepartureListItemDto> Items { get; set; } = Array.Empty<DepartureListItemDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class DepartureListItemDto
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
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
    public bool CanCheckout { get; set; }
    public string BookingRowVersion { get; set; } = string.Empty;
    public string FolioRowVersion { get; set; } = string.Empty;
}

public sealed class CheckoutReadinessDto
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public bool CanCheckout { get; set; }
    public string BookingRowVersion { get; set; } = string.Empty;
    public string FolioRowVersion { get; set; } = string.Empty;
    public IReadOnlyList<CheckoutIssueDto> Issues { get; set; } = Array.Empty<CheckoutIssueDto>();
    public IReadOnlyList<CheckoutIssueDto> Warnings { get; set; } = Array.Empty<CheckoutIssueDto>();
    public IReadOnlyList<CheckoutChecklistItemDto> Checklist { get; set; } = Array.Empty<CheckoutChecklistItemDto>();
    public CheckoutSummaryDto Summary { get; set; } = new();
}

public sealed class CheckoutIssueDto
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = "Error";
    public bool CanOverride { get; set; }
    public string? RequiredPermission { get; set; }
}

public sealed class CheckoutChecklistItemDto
{
    public string Code { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Status { get; set; } = "NotApplicable";
    public string? Message { get; set; }
}

public sealed class CheckoutSummaryDto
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

public class InvoiceBillingRequest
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
    public string? LanguageCode { get; set; }
    public string? Notes { get; set; }
    public string? FooterText { get; set; }
}

public sealed class ConfirmCheckoutRequest : InvoiceBillingRequest
{
    public string? BookingRowVersion { get; set; }
    public string? FolioRowVersion { get; set; }
    public bool RoomKeysReturned { get; set; }
    public bool MiniBarChecked { get; set; }
    public bool HousekeepingNotified { get; set; } = true;
    public bool BalanceAllowed { get; set; }
    public string? BalanceAllowedReason { get; set; }
    public string? Remarks { get; set; }
}

public sealed class InvoicePreviewResponse
{
    public InvoicePreviewDto InvoicePreview { get; set; } = new();
    public string BookingRowVersion { get; set; } = string.Empty;
    public string FolioRowVersion { get; set; } = string.Empty;
}

public class InvoicePreviewDto
{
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
    public IReadOnlyDictionary<string, string> Labels { get; set; } = new Dictionary<string, string>();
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
    public IReadOnlyList<InvoiceLineDto> Lines { get; set; } = Array.Empty<InvoiceLineDto>();
    public IReadOnlyList<InvoiceTaxBreakdownDto> TaxBreakdowns { get; set; } = Array.Empty<InvoiceTaxBreakdownDto>();
}

public sealed class InvoiceLineDto
{
    public Guid? Id { get; set; }
    public string LineType { get; set; } = string.Empty;
    public DateOnly? ServiceDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitAmount { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public int? TaxProfileId { get; set; }
    public decimal TaxPercentage { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal NetAmount { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class InvoiceTaxBreakdownDto
{
    public int? TaxProfileId { get; set; }
    public string TaxName { get; set; } = string.Empty;
    public decimal TaxPercentage { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
}

public sealed class CheckoutConfirmationDto
{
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

public sealed class InvoiceListQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? InvoiceStatus { get; set; }
    public string? BillingTo { get; set; }
    public string? Search { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class InvoiceListResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<InvoiceListItemDto> Items { get; set; } = Array.Empty<InvoiceListItemDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class InvoiceListItemDto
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

public sealed class InvoiceDetailDto : InvoicePreviewDto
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
    public string? DownloadUrl { get; set; }
    public IReadOnlyList<InvoicePaymentDto> Payments { get; set; } = Array.Empty<InvoicePaymentDto>();
}

public sealed class InvoicePaymentDto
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
