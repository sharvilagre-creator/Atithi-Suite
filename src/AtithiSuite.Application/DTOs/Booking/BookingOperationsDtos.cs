namespace AtithiSuite.Application.DTOs.Booking;

public sealed class BookingOperationsListQuery
{
    public string DateType { get; set; } = "CheckIn";
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public int? BookingSourceId { get; set; }
    public string? BookingType { get; set; }
    public Guid? RoomTypeId { get; set; }
    public int? CustomerTypeId { get; set; }
    public string? Search { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public string? SortBy { get; set; }
    public string SortDirection { get; set; } = "desc";
}

public sealed class BookingOperationsPagedResponse
{
    public IReadOnlyList<BookingOperationsListRow> Items { get; set; } = Array.Empty<BookingOperationsListRow>();
    public BookingOperationsSummary Summary { get; set; } = new();
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
}

public sealed class BookingOperationsListRow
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
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class BookingOperationsSummary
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

public sealed class BookingOperationsDetailResponse
{
    public BookingOperationsHeader Booking { get; set; } = new();
    public BookingOperationsCustomer? Customer { get; set; }
    public BookingOperationsPrimaryGuest? PrimaryGuest { get; set; }
    public IReadOnlyList<BookingOperationsGuest> Guests { get; set; } = Array.Empty<BookingOperationsGuest>();
    public IReadOnlyList<BookingOperationsRoomLine> RoomLines { get; set; } = Array.Empty<BookingOperationsRoomLine>();
    public IReadOnlyList<BookingOperationsRoomAssignment> RoomAssignments { get; set; } = Array.Empty<BookingOperationsRoomAssignment>();
    public IReadOnlyList<BookingOperationsDailyRate> DailyRates { get; set; } = Array.Empty<BookingOperationsDailyRate>();
    public IReadOnlyList<BookingOperationsPayment> Payments { get; set; } = Array.Empty<BookingOperationsPayment>();
    public IReadOnlyList<BookingOperationsDocument> Documents { get; set; } = Array.Empty<BookingOperationsDocument>();
    public IReadOnlyList<BookingOperationsStatusHistory> StatusHistory { get; set; } = Array.Empty<BookingOperationsStatusHistory>();
    public BookingOperationsPermissions Permissions { get; set; } = new();
    public IReadOnlyList<BookingOperationsAction> Actions { get; set; } = Array.Empty<BookingOperationsAction>();
}

public sealed class BookingOperationsHeader
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string BookingType { get; set; } = string.Empty;
    public int? BookingSourceId { get; set; }
    public string? BookingSourceName { get; set; }
    public string? SourceReferenceNumber { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string PrimaryGuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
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
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public TimeOnly? ExpectedArrivalTime { get; set; }
    public string? SpecialRequest { get; set; }
    public string? Remarks { get; set; }
    public string? VehicleNumber { get; set; }
    public string? CheckInRemarks { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? LastModifiedOnUtc { get; set; }
    public string? CreatedByName { get; set; }
    public string? FolioStatus { get; set; }
    public string? InvoiceStatus { get; set; }
    public bool HasOtaSource { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class BookingOperationsCustomer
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
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class BookingOperationsPrimaryGuest
{
    public Guid GuestId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public bool IdentityVerified { get; set; }
}

public sealed class BookingOperationsGuest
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

public sealed class BookingOperationsRoomLine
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

public sealed class BookingOperationsRoomAssignment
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
    public string AssignmentStatus { get; set; } = string.Empty;
    public DateTime AssignedOnUtc { get; set; }
    public string? Remarks { get; set; }
}

public sealed class BookingOperationsDailyRate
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

public sealed class BookingOperationsPayment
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

public sealed class BookingOperationsDocument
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

public sealed class BookingOperationsStatusHistory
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

public sealed class BookingOperationsPermissions
{
    public bool CanEdit { get; set; }
    public bool CanEditNotes { get; set; }
    public bool CanModifyStay { get; set; }
    public bool CanModifyRate { get; set; }
    public bool CanModifyRoomType { get; set; }
    public bool CanChangeRoom { get; set; }
    public bool CanAssignRoom { get; set; }
    public bool CanModifyGuest { get; set; }
    public bool CanEditGuestIdentity { get; set; }
    public bool CanModifyCustomer { get; set; }
    public bool CanCollectPayment { get; set; }
    public bool CanCheckIn { get; set; }
    public bool CanCheckout { get; set; }
    public bool CanCancel { get; set; }
    public bool CanMarkNoShow { get; set; }
    public bool CanPrintVoucher { get; set; }
    public bool CanSendConfirmation { get; set; }
    public bool CanViewFolio { get; set; }
    public bool CanViewInvoice { get; set; }
    public bool CanAddNote { get; set; }
    public bool CanViewHistory { get; set; }
}

public sealed class BookingOperationsAction
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public bool Visible { get; set; } = true;
    public bool Enabled { get; set; }
    public string? Reason { get; set; }
    public string? PermissionCode { get; set; }
    public string? TargetTab { get; set; }
    public string? TargetRoute { get; set; }
}

public sealed class BookingBasicEditRequest
{
    public string RowVersion { get; set; } = string.Empty;
    public string? SourceReferenceNumber { get; set; }
    public string? SpecialRequest { get; set; }
    public string? Remarks { get; set; }
    public TimeOnly? ExpectedArrivalTime { get; set; }
}

public sealed class BookingCustomerEditRequest
{
    public string BookingRowVersion { get; set; } = string.Empty;
    public string CustomerRowVersion { get; set; } = string.Empty;
    public int? CustomerTypeId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? CompanyName { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? BillingName { get; set; }
    public string? BillingAddress { get; set; }
    public Guid? CorporateCustomerId { get; set; }
    public Guid? TravelAgentId { get; set; }
    public string? SourceReferenceNumber { get; set; }
}

public sealed class BookingGuestEditRequest
{
    public string BookingRowVersion { get; set; } = string.Empty;
    public string? VehicleNumber { get; set; }
    public string? CheckInRemarks { get; set; }
    public IReadOnlyList<BookingGuestEditItem> Guests { get; set; } = Array.Empty<BookingGuestEditItem>();
}

public sealed class BookingGuestEditItem
{
    public Guid? BookingGuestId { get; set; }
    public Guid? GuestId { get; set; }
    public int? GuestTypeId { get; set; }
    public int? GuestCategoryId { get; set; }
    public bool IsPrimaryGuest { get; set; }
    public bool IdentityVerified { get; set; }
    public string Status { get; set; } = "Active";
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
    public Guid? DocumentId { get; set; }
    public int? DocumentTypeId { get; set; }
    public string? DocumentNumber { get; set; }
    public string? DocumentFileName { get; set; }
    public string? DocumentFileUrl { get; set; }
    public string? DocumentFileStoragePath { get; set; }
}

public sealed class BookingModificationQuoteRequest
{
    public string BookingRowVersion { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public int NumberOfRooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public string? Reason { get; set; }
}

public sealed class BookingModificationQuoteResponse
{
    public Guid BookingId { get; set; }
    public BookingModificationStay OldStay { get; set; } = new();
    public BookingModificationStay NewStay { get; set; } = new();
    public string OldRoomSummary { get; set; } = string.Empty;
    public string NewRoomSummary { get; set; } = string.Empty;
    public decimal OldTotalAmount { get; set; }
    public decimal NewTotalAmount { get; set; }
    public decimal DifferenceAmount { get; set; }
    public decimal TaxDifferenceAmount { get; set; }
    public decimal BalanceDifferenceAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string AvailabilityStatus { get; set; } = "NotChecked";
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
    public DateTime ExpiresOnUtc { get; set; }
}

public sealed class BookingModificationApplyResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public BookingModificationStay OldStay { get; set; } = new();
    public BookingModificationStay NewStay { get; set; } = new();
    public string OldRoomSummary { get; set; } = string.Empty;
    public string NewRoomSummary { get; set; } = string.Empty;
    public decimal OldTotalAmount { get; set; }
    public decimal NewTotalAmount { get; set; }
    public decimal DifferenceAmount { get; set; }
    public decimal TaxDifferenceAmount { get; set; }
    public decimal BalanceDifferenceAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string AvailabilityStatus { get; set; } = "Applied";
    public string BookingRowVersion { get; set; } = string.Empty;
    public DateTime AppliedOnUtc { get; set; }
}

public sealed class BookingModificationStay
{
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int TotalNights { get; set; }
}

public sealed class BookingOperationsErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public IDictionary<string, string[]> Errors { get; set; } = new Dictionary<string, string[]>();
}
