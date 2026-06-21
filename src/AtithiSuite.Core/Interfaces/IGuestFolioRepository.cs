namespace AtithiSuite.Core.Interfaces;

public interface IGuestFolioRepository
{
    Task<ChargeTypeListResult> GetChargeTypesAsync(ChargeTypeListCommand command, CancellationToken cancellationToken = default);
    Task<ChargeTypeRecord?> CreateChargeTypeAsync(UpsertChargeTypeCommand command, CancellationToken cancellationToken = default);
    Task<ChargeTypeRecord?> UpdateChargeTypeAsync(int chargeTypeId, UpsertChargeTypeCommand command, CancellationToken cancellationToken = default);
    Task<bool> DeactivateChargeTypeAsync(int chargeTypeId, Guid actorId, CancellationToken cancellationToken = default);
    Task<GuestFolioListResult> GetFoliosAsync(GuestFolioListCommand command, CancellationToken cancellationToken = default);
    Task<GuestFolioDetailRecord?> GetFolioByBookingAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
    Task<PostFolioChargeResult?> PostChargeAsync(PostFolioChargeCommand command, CancellationToken cancellationToken = default);
    Task<VoidFolioChargeResult?> VoidChargeAsync(VoidFolioChargeCommand command, CancellationToken cancellationToken = default);
}

public sealed class ChargeTypeListCommand
{
    public Guid HotelId { get; set; }
    public string? Category { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class ChargeTypeListResult
{
    public IReadOnlyList<ChargeTypeRecord> Items { get; set; } = Array.Empty<ChargeTypeRecord>();
    public int TotalCount { get; set; }
}

public sealed class ChargeTypeRecord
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

public sealed class UpsertChargeTypeCommand
{
    public Guid ActorId { get; set; }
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

public sealed class GuestFolioListCommand
{
    public Guid HotelId { get; set; }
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

public sealed class GuestFolioListResult
{
    public IReadOnlyList<GuestFolioListItemRecord> Items { get; set; } = Array.Empty<GuestFolioListItemRecord>();
    public int TotalCount { get; set; }
}

public class GuestFolioListItemRecord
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

public sealed class GuestFolioDetailRecord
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
    public byte[] RowVersion { get; set; } = [];
    public FolioSummaryRecord Summary { get; set; } = new();
    public IReadOnlyList<FolioRoomChargeRecord> RoomCharges { get; set; } = Array.Empty<FolioRoomChargeRecord>();
    public IReadOnlyList<FolioChargeRecord> Charges { get; set; } = Array.Empty<FolioChargeRecord>();
    public IReadOnlyList<FolioPaymentRecord> Payments { get; set; } = Array.Empty<FolioPaymentRecord>();
}

public sealed class FolioSummaryRecord
{
    public decimal RoomCharges { get; set; }
    public decimal ExtraCharges { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalCharges { get; set; }
    public decimal Payments { get; set; }
    public decimal Balance { get; set; }
}

public sealed class FolioRoomChargeRecord
{
    public DateOnly StayDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal RoomRate { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class FolioChargeRecord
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
    public byte[] RowVersion { get; set; } = [];
}

public sealed class FolioPaymentRecord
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

public sealed class PostFolioChargeCommand
{
    public Guid FolioId { get; set; }
    public Guid ActorId { get; set; }
    public byte[] FolioRowVersion { get; set; } = [];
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
}

public sealed class PostFolioChargeResult
{
    public bool Conflict { get; set; }
    public string? Message { get; set; }
    public Guid ChargeId { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal FolioBalance { get; set; }
    public byte[] FolioRowVersion { get; set; } = [];
}

public sealed class VoidFolioChargeCommand
{
    public Guid ChargeId { get; set; }
    public Guid ActorId { get; set; }
    public byte[] ChargeRowVersion { get; set; } = [];
    public string VoidReason { get; set; } = string.Empty;
}

public sealed class VoidFolioChargeResult
{
    public bool Conflict { get; set; }
    public string? Message { get; set; }
    public Guid ChargeId { get; set; }
    public string ChargeStatus { get; set; } = "Voided";
    public decimal FolioBalance { get; set; }
    public byte[] FolioRowVersion { get; set; } = [];
}
