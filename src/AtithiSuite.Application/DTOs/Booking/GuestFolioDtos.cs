namespace AtithiSuite.Application.DTOs.Booking;

public static class GuestFolioPermissions
{
    public const string View = "folio.view";
    public const string PostCharge = "folio.post-charge";
    public const string VoidCharge = "folio.void-charge";
    public const string PrintStatement = "folio.print-statement";
    public const string Adjust = "folio.adjust";
    public const string Close = "folio.close";
    public const string ChargeTypeView = "charge-type.view";
    public const string ChargeTypeCreate = "charge-type.create";
    public const string ChargeTypeEdit = "charge-type.edit";
    public const string ChargeTypeDelete = "charge-type.delete";
}

public static class GuestFolioPermissionRoleMaps
{
    public static readonly IReadOnlyDictionary<string, string[]> Defaults = new Dictionary<string, string[]>
    {
        ["FrontDesk"] = [GuestFolioPermissions.View, GuestFolioPermissions.PostCharge, GuestFolioPermissions.PrintStatement],
        ["Accounts"] = [GuestFolioPermissions.View, GuestFolioPermissions.PostCharge, GuestFolioPermissions.VoidCharge, GuestFolioPermissions.Adjust],
        ["Manager"] = [GuestFolioPermissions.View, GuestFolioPermissions.VoidCharge, GuestFolioPermissions.Close, GuestFolioPermissions.Adjust]
    };
}

public sealed class GuestFolioApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}

public sealed class ChargeTypeListQuery
{
    public string? Category { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class ChargeTypeListResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<ChargeTypeDto> Items { get; set; } = Array.Empty<ChargeTypeDto>();
    public int TotalCount { get; set; }
}

public sealed class ChargeTypeDto
{
    public int Id { get; set; }
    public string ChargeTypeCode { get; set; } = string.Empty;
    public string ChargeTypeName { get; set; } = string.Empty;
    public string ChargeCategory { get; set; } = string.Empty;
    public int? DefaultTaxProfileId { get; set; }
    public decimal? DefaultRate { get; set; }
    public bool IsTaxable { get; set; }
    public bool AllowManualRate { get; set; }
    public bool RequiresQuantity { get; set; }
    public bool IsRefundable { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public string? Description { get; set; }
}

public sealed class UpsertChargeTypeRequest
{
    public string ChargeTypeCode { get; set; } = string.Empty;
    public string ChargeTypeName { get; set; } = string.Empty;
    public string ChargeCategory { get; set; } = string.Empty;
    public int? DefaultTaxProfileId { get; set; }
    public decimal? DefaultRate { get; set; }
    public bool IsTaxable { get; set; } = true;
    public bool AllowManualRate { get; set; } = true;
    public bool RequiresQuantity { get; set; } = true;
    public bool IsRefundable { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public string? Description { get; set; }
}

public sealed class GuestFolioListQuery
{
    public string? FolioStatus { get; set; }
    public string? BookingStatus { get; set; }
    public DateOnly? CheckInFrom { get; set; }
    public DateOnly? CheckInTo { get; set; }
    public DateOnly? CheckoutFrom { get; set; }
    public DateOnly? CheckoutTo { get; set; }
    public string? GuestName { get; set; }
    public string? MobileNumber { get; set; }
    public string? RoomNumber { get; set; }
    public string? BookingNumber { get; set; }
    public string? BalanceStatus { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class GuestFolioListResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<GuestFolioListItemDto> Items { get; set; } = Array.Empty<GuestFolioListItemDto>();
    public int TotalCount { get; set; }
}

public sealed class GuestFolioListItemDto
{
    public Guid FolioId { get; set; }
    public Guid BookingId { get; set; }
    public string FolioNumber { get; set; } = string.Empty;
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? RoomNumber { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string FolioStatus { get; set; } = "Open";
    public string CurrencyCode { get; set; } = "INR";
    public decimal RoomCharges { get; set; }
    public decimal ExtraCharges { get; set; }
    public decimal Payments { get; set; }
    public decimal Balance { get; set; }
}

public class GuestFolioDetailResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid FolioId { get; set; }
    public string FolioNumber { get; set; } = string.Empty;
    public string FolioStatus { get; set; } = "Open";
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? GuestAddress { get; set; }
    public string? MobileNumber { get; set; }
    public string? RoomNumber { get; set; }
    public string? RoomTypeName { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "INR";
    public string RowVersion { get; set; } = string.Empty;
    public GuestFolioSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<FolioRoomChargeDto> RoomCharges { get; set; } = Array.Empty<FolioRoomChargeDto>();
    public IReadOnlyList<FolioChargeDto> Charges { get; set; } = Array.Empty<FolioChargeDto>();
    public IReadOnlyList<FolioPaymentDto> Payments { get; set; } = Array.Empty<FolioPaymentDto>();
}

public sealed class GuestFolioSummaryDto
{
    public decimal RoomCharges { get; set; }
    public decimal ExtraCharges { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalCharges { get; set; }
    public decimal Payments { get; set; }
    public decimal Balance { get; set; }
}

public sealed class FolioRoomChargeDto
{
    public DateOnly StayDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal RoomRate { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class FolioChargeDto
{
    public Guid ChargeId { get; set; }
    public DateTime ChargeDateUtc { get; set; }
    public DateOnly? ServiceDate { get; set; }
    public int ChargeTypeId { get; set; }
    public string ChargeTypeName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitAmount { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercentage { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal NetAmount { get; set; }
    public string ChargeSource { get; set; } = string.Empty;
    public string ChargeStatus { get; set; } = string.Empty;
    public string? SourceReferenceNumber { get; set; }
    public string? PostedByName { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class FolioPaymentDto
{
    public Guid PaymentId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentDirection { get; set; } = "In";
    public decimal Amount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidOnUtc { get; set; }
    public string? Reference { get; set; }
}

public sealed class PostFolioChargeRequest
{
    public int ChargeTypeId { get; set; }
    public Guid? RoomId { get; set; }
    public Guid? GuestId { get; set; }
    public DateOnly? ServiceDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public decimal UnitAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public int? TaxProfileId { get; set; }
    public string ChargeSource { get; set; } = "Manual";
    public string? SourceReferenceNumber { get; set; }
    public string? Remarks { get; set; }
    public string? FolioRowVersion { get; set; }
}

public sealed class PostFolioChargeResponse
{
    public Guid ChargeId { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal FolioBalance { get; set; }
    public string FolioRowVersion { get; set; } = string.Empty;
}

public sealed class VoidFolioChargeRequest
{
    public string VoidReason { get; set; } = string.Empty;
    public string? ChargeRowVersion { get; set; }
}

public sealed class VoidFolioChargeResponse
{
    public Guid ChargeId { get; set; }
    public string ChargeStatus { get; set; } = "Voided";
    public decimal FolioBalance { get; set; }
    public string FolioRowVersion { get; set; } = string.Empty;
}

public sealed class FolioStatementResponse : GuestFolioDetailResponse
{
    public string StatementLabel { get; set; } = "Folio Statement / Provisional Bill";
    public IReadOnlyList<FolioStatementLineDto> Lines { get; set; } = Array.Empty<FolioStatementLineDto>();
}

public sealed class FolioStatementLineDto
{
    public DateOnly Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal Balance { get; set; }
}
