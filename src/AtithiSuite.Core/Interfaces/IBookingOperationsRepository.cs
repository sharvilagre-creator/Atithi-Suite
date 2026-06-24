namespace AtithiSuite.Core.Interfaces;

public interface IBookingOperationsRepository
{
    Task<BookingOperationsListResult> SearchAsync(BookingOperationsListCommand command, CancellationToken cancellationToken = default);
    Task<BookingOperationsDetailRecord?> GetDetailAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingOperationsUpdateResult> UpdateBasicAsync(Guid bookingId, BookingOperationsBasicUpdateCommand command, CancellationToken cancellationToken = default);
    Task<BookingOperationsUpdateResult> UpdateCustomerAsync(Guid bookingId, BookingOperationsCustomerUpdateCommand command, CancellationToken cancellationToken = default);
    Task<BookingOperationsUpdateResult> UpdateGuestsAsync(Guid bookingId, BookingOperationsGuestUpdateCommand command, CancellationToken cancellationToken = default);
    Task<BookingOperationsModificationQuoteRecord?> GetModificationQuoteBaseAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<BookingOperationsModificationApplyRecord> ApplyStayModificationAsync(Guid bookingId, BookingOperationsStayModificationCommand command, CancellationToken cancellationToken = default);
}

public sealed class BookingOperationsListCommand
{
    public Guid HotelId { get; set; }
    public string DateType { get; set; } = "CheckIn";
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public int? BookingSourceId { get; set; }
    public string? BookingType { get; set; }
    public Guid? RoomTypeId { get; set; }
    public int? CustomerTypeId { get; set; }
    public string? Search { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public string SortBy { get; set; } = "CreatedOnUtc";
    public string SortDirection { get; set; } = "desc";
}

public sealed class BookingOperationsListResult
{
    public IReadOnlyList<BookingOperationsListRecord> Items { get; set; } = Array.Empty<BookingOperationsListRecord>();
    public BookingOperationsSummaryRecord Summary { get; set; } = new();
    public int TotalRecords { get; set; }
}

public class BookingOperationsListRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string PrimaryGuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int TotalNights { get; set; }
    public string RoomSummary { get; set; } = string.Empty;
    public string RoomTypeSummary { get; set; } = string.Empty;
    public string RoomNumberSummary { get; set; } = string.Empty;
    public string BedTypeSummary { get; set; } = string.Empty;
    public int Rooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int Infants { get; set; }
    public decimal RoomChargesAmount { get; set; }
    public decimal ExtraChargesAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public int? BookingSourceId { get; set; }
    public string? BookingSourceName { get; set; }
    public string BookingType { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string? SourceReferenceNumber { get; set; }
    public string? SpecialRequest { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class BookingOperationsSummaryRecord
{
    public int TotalBookings { get; set; }
    public int Confirmed { get; set; }
    public int CheckedIn { get; set; }
    public int Cancelled { get; set; }
    public int NoShow { get; set; }
    public int Unpaid { get; set; }
    public int PartiallyPaid { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalBalance { get; set; }
}

public sealed class BookingOperationsDetailRecord
{
    public BookingOperationsHeaderRecord Booking { get; set; } = new();
    public BookingOperationsCustomerRecord? Customer { get; set; }
    public BookingOperationsPrimaryGuestRecord? PrimaryGuest { get; set; }
    public IReadOnlyList<BookingOperationsGuestRecord> Guests { get; set; } = Array.Empty<BookingOperationsGuestRecord>();
    public IReadOnlyList<BookingOperationsRoomLineRecord> RoomLines { get; set; } = Array.Empty<BookingOperationsRoomLineRecord>();
    public IReadOnlyList<BookingOperationsRoomAssignmentRecord> RoomAssignments { get; set; } = Array.Empty<BookingOperationsRoomAssignmentRecord>();
    public IReadOnlyList<BookingOperationsDailyRateRecord> DailyRates { get; set; } = Array.Empty<BookingOperationsDailyRateRecord>();
    public IReadOnlyList<BookingOperationsPaymentRecord> Payments { get; set; } = Array.Empty<BookingOperationsPaymentRecord>();
    public IReadOnlyList<BookingOperationsDocumentRecord> Documents { get; set; } = Array.Empty<BookingOperationsDocumentRecord>();
    public IReadOnlyList<BookingOperationsStatusHistoryRecord> StatusHistory { get; set; } = Array.Empty<BookingOperationsStatusHistoryRecord>();
}

public sealed class BookingOperationsHeaderRecord : BookingOperationsListRecord
{
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public TimeOnly? ExpectedArrivalTime { get; set; }
    public string? Remarks { get; set; }
    public string? VehicleNumber { get; set; }
    public string? CheckInRemarks { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? LastModifiedOnUtc { get; set; }
    public string? FolioStatus { get; set; }
    public string? InvoiceStatus { get; set; }
}

public sealed class BookingOperationsCustomerRecord
{
    public Guid CustomerId { get; set; }
    public int? CustomerTypeId { get; set; }
    public string? CustomerTypeName { get; set; }
    public string? CustomerCode { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? CompanyName { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? BillingName { get; set; }
    public string? BillingAddress { get; set; }
    public bool IsVip { get; set; }
    public bool IsBlacklisted { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class BookingOperationsPrimaryGuestRecord
{
    public Guid GuestId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public bool IdentityVerified { get; set; }
}

public sealed class BookingOperationsGuestRecord
{
    public Guid BookingGuestId { get; set; }
    public Guid GuestId { get; set; }
    public Guid? BookingRoomLineId { get; set; }
    public int? GuestTypeId { get; set; }
    public int? GuestCategoryId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? Nationality { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public string? Preferences { get; set; }
    public string? Remarks { get; set; }
    public bool IsPrimaryGuest { get; set; }
    public bool IdentityVerified { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class BookingOperationsRoomLineRecord
{
    public Guid BookingRoomLineId { get; set; }
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string RatePlanName { get; set; } = string.Empty;
    public int NumberOfRooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public bool ExtraBedRequired { get; set; }
    public int ExtraBedCount { get; set; }
    public string? RoomPreference { get; set; }
    public decimal LineTotalAmount { get; set; }
    public string LineStatus { get; set; } = "Active";
}

public sealed class BookingOperationsRoomAssignmentRecord
{
    public Guid AssignmentId { get; set; }
    public Guid BookingId { get; set; }
    public Guid BookingRoomLineId { get; set; }
    public Guid RoomId { get; set; }
    public Guid? GuestId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string? RoomTypeName { get; set; }
    public string? FloorName { get; set; }
    public string? GuestName { get; set; }
    public DateOnly? AssignedFromDate { get; set; }
    public DateOnly? AssignedToDate { get; set; }
    public string AssignmentStatus { get; set; } = "Assigned";
    public DateTime AssignedOnUtc { get; set; }
    public string? Remarks { get; set; }
}

public sealed class BookingOperationsDailyRateRecord
{
    public Guid DailyRateId { get; set; }
    public Guid BookingRoomLineId { get; set; }
    public DateOnly StayDate { get; set; }
    public decimal RoomRate { get; set; }
    public decimal ExtraAdultRate { get; set; }
    public decimal ExtraChildRate { get; set; }
    public decimal ExtraBedRate { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercentage { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class BookingOperationsPaymentRecord
{
    public Guid PaymentId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentMode { get; set; } = string.Empty;
    public decimal PaymentAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
    public DateTime? PaidOnUtc { get; set; }
    public string? Remarks { get; set; }
}

public sealed class BookingOperationsDocumentRecord
{
    public Guid DocumentId { get; set; }
    public Guid GuestId { get; set; }
    public int? DocumentTypeId { get; set; }
    public string? DocumentTypeName { get; set; }
    public string? DocumentNumber { get; set; }
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? FileStoragePath { get; set; }
    public bool Verified { get; set; }
    public DateTime? VerifiedOnUtc { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class BookingOperationsStatusHistoryRecord
{
    public Guid Id { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
    public Guid? ChangedBy { get; set; }
    public DateTime ChangedOnUtc { get; set; }
    public string? SourceAction { get; set; }
}

public sealed class BookingOperationsBasicUpdateCommand
{
    public Guid ActorId { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string? SourceReferenceNumber { get; set; }
    public string? SpecialRequest { get; set; }
    public string? Remarks { get; set; }
    public TimeOnly? ExpectedArrivalTime { get; set; }
}

public sealed class BookingOperationsCustomerUpdateCommand
{
    public Guid ActorId { get; set; }
    public byte[] BookingRowVersion { get; set; } = [];
    public byte[] CustomerRowVersion { get; set; } = [];
    public int? CustomerTypeId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? CompanyName { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? BillingName { get; set; }
    public string? BillingAddress { get; set; }
    public string? SourceReferenceNumber { get; set; }
}

public sealed class BookingOperationsGuestUpdateCommand
{
    public Guid ActorId { get; set; }
    public byte[] BookingRowVersion { get; set; } = [];
    public string? VehicleNumber { get; set; }
    public string? CheckInRemarks { get; set; }
    public IReadOnlyList<BookingOperationsGuestUpdateItemCommand> Guests { get; set; } = Array.Empty<BookingOperationsGuestUpdateItemCommand>();
}

public sealed class BookingOperationsGuestUpdateItemCommand
{
    public Guid BookingGuestId { get; set; }
    public Guid GuestId { get; set; }
    public int? GuestTypeId { get; set; }
    public int? GuestCategoryId { get; set; }
    public bool IsPrimaryGuest { get; set; }
    public bool IdentityVerified { get; set; }
    public string Status { get; set; } = "Active";
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? Nationality { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public string? Preferences { get; set; }
    public string? Remarks { get; set; }
    public Guid? DocumentId { get; set; }
    public int? DocumentTypeId { get; set; }
    public string? DocumentNumber { get; set; }
    public string? DocumentFileName { get; set; }
    public string? DocumentFileUrl { get; set; }
    public string? DocumentFileStoragePath { get; set; }
}

public sealed class BookingOperationsUpdateResult
{
    public bool Updated { get; set; }
    public bool Conflict { get; set; }
    public string? Message { get; set; }
}

public sealed class BookingOperationsModificationQuoteRecord
{
    public Guid BookingId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int TotalRooms { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public decimal GrandTotalAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string RoomSummary { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class BookingOperationsStayModificationCommand
{
    public Guid ActorId { get; set; }
    public byte[] BookingRowVersion { get; set; } = [];
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public int NumberOfRooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class BookingOperationsModificationApplyRecord
{
    public bool Updated { get; set; }
    public bool Conflict { get; set; }
    public bool NotFound { get; set; }
    public string? Message { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public DateOnly OldCheckInDate { get; set; }
    public DateOnly OldCheckoutDate { get; set; }
    public DateOnly NewCheckInDate { get; set; }
    public DateOnly NewCheckoutDate { get; set; }
    public string OldRoomSummary { get; set; } = string.Empty;
    public string NewRoomSummary { get; set; } = string.Empty;
    public decimal OldTotalAmount { get; set; }
    public decimal NewTotalAmount { get; set; }
    public decimal OldTaxAmount { get; set; }
    public decimal NewTaxAmount { get; set; }
    public decimal OldBalanceAmount { get; set; }
    public decimal NewBalanceAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string AvailabilityStatus { get; set; } = "Applied";
    public byte[] BookingRowVersion { get; set; } = [];
    public DateTime AppliedOnUtc { get; set; }
}
