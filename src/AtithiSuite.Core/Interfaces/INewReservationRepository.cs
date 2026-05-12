namespace AtithiSuite.Core.Interfaces;

public interface INewReservationRepository
{
    Task<NewReservationCreateResult> CreateAsync(NewReservationCreateCommand command, CancellationToken cancellationToken = default);
    Task<NewReservationConfirmResult?> ConfirmAsync(NewReservationConfirmCommand command, CancellationToken cancellationToken = default);
}

public sealed class NewReservationCreateCommand
{
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public Guid ActorUserId { get; set; }
    public string BookingType { get; set; } = "WalkIn";
    public int BookingSourceId { get; set; }
    public Guid? CorporateCustomerId { get; set; }
    public Guid? TravelAgentId { get; set; }
    public string? SourceReferenceNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public TimeOnly? ExpectedArrivalTime { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int Infants { get; set; }
    public int Rooms { get; set; }
    public int TotalRooms { get; set; }
    public int ExtraBeds { get; set; }
    public string? QuoteId { get; set; }
    public string? AvailabilityOptionId { get; set; }
    public Guid? PromoCodeId { get; set; }
    public string? PromoCode { get; set; }
    public int? CancellationPolicyId { get; set; }
    public int? NoShowPolicyId { get; set; }
    public string PaymentOption { get; set; } = "PayAtHotel";
    public string? SpecialRequests { get; set; }
    public string? SpecialRequest { get; set; }
    public string? Remarks { get; set; }
    public NewReservationCustomerCommand Customer { get; set; } = new();
    public IReadOnlyList<NewReservationGuestCommand> Guests { get; set; } = Array.Empty<NewReservationGuestCommand>();
    public IReadOnlyList<NewReservationRoomLineCommand> RoomLines { get; set; } = Array.Empty<NewReservationRoomLineCommand>();
    public IReadOnlyList<NewReservationDailyRateCommand> DailyRates { get; set; } = Array.Empty<NewReservationDailyRateCommand>();
    public NewReservationPaymentCommand? Payment { get; set; }
    public NewReservationAmountCommand Amounts { get; set; } = new();
    public string BookingAction { get; set; } = "ConfirmBooking";
    public bool ConfirmBooking { get; set; } = true;
    public bool SendEmail { get; set; }
    public bool SendSms { get; set; }
    public bool SendWhatsApp { get; set; }
    public DateTime? HoldExpiresOnUtc { get; set; }
    public Guid? AssignedRoomId { get; set; }
}

public sealed class NewReservationCustomerCommand
{
    public Guid? CustomerId { get; set; }
    public int CustomerTypeId { get; set; }
    public Guid? LinkedUserId { get; set; }
    public string? CustomerCode { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? CompanyName { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string MobileNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? IdProofType { get; set; }
    public string? IdProofNumber { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? BillingName { get; set; }
    public string? BillingAddress { get; set; }
    public bool IsVip { get; set; }
}

public sealed class NewReservationGuestCommand
{
    public int GuestInputId { get; set; }
    public Guid? GuestId { get; set; }
    public int GuestTypeId { get; set; }
    public int? GuestCategoryId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsPrimaryGuest { get; set; }
    public bool IsBooker { get; set; }
    public bool IsPayer { get; set; }
    public int? AgeAtCheckIn { get; set; }
    public bool IdentityVerified { get; set; }
    public string? Phone { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? IdProofType { get; set; }
    public string? IdProofNumber { get; set; }
    public int RoomLineIndex { get; set; }
    public int? RoomLineNumber { get; set; }
    public string? Nationality { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public bool IsVip { get; set; }
    public string? Preferences { get; set; }
    public string? Remarks { get; set; }
    public IReadOnlyList<NewReservationGuestDocumentCommand> Documents { get; set; } = Array.Empty<NewReservationGuestDocumentCommand>();
}

public sealed class NewReservationRoomLineCommand
{
    public int LineIndex { get; set; }
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public Guid? RoomId { get; set; }
    public int Rooms { get; set; }
    public int NumberOfRooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int ExtraBeds { get; set; }
    public bool ExtraBedRequired { get; set; }
    public int ExtraBedCount { get; set; }
    public string? RoomPreference { get; set; }
    public decimal BaseAmount { get; set; }
    public decimal ExtraAdultAmount { get; set; }
    public decimal ExtraChildAmount { get; set; }
    public decimal ExtraBedAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotalAmount { get; set; }
}

public sealed class NewReservationDailyRateCommand
{
    public int LineIndex { get; set; }
    public int LineNumber { get; set; }
    public DateOnly RateDate { get; set; }
    public DateOnly StayDate { get; set; }
    public decimal BaseRate { get; set; }
    public decimal RoomCharge { get; set; }
    public decimal RoomRate { get; set; }
    public decimal ExtraAdultAmount { get; set; }
    public decimal ExtraChildAmount { get; set; }
    public decimal ExtraBedAmount { get; set; }
    public decimal ExtraAdultRate { get; set; }
    public decimal ExtraChildRate { get; set; }
    public decimal ExtraBedRate { get; set; }
    public decimal DiscountAmount { get; set; }
    public int? TaxProfileId { get; set; }
    public decimal TaxPercentage { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class NewReservationGuestDocumentCommand
{
    public int GuestInputId { get; set; }
    public Guid? GuestId { get; set; }
    public int DocumentTypeId { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string? IssuingCountry { get; set; }
    public DateOnly? IssueDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? FileStoragePath { get; set; }
    public bool IsVerified { get; set; }
    public Guid? VerifiedBy { get; set; }
    public DateTime? VerifiedOnUtc { get; set; }
}

public sealed class NewReservationPaymentCommand
{
    public string PaymentStatus { get; set; } = "Unpaid";
    public int? PaymentMethodId { get; set; }
    public decimal Amount { get; set; }
    public string PaymentType { get; set; } = "BookingPayment";
    public string PaymentDirection { get; set; } = "In";
    public decimal PaymentAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentMode { get; set; } = "PayAtHotel";
    public string? ReceiptNumber { get; set; }
    public string? TransactionReference { get; set; }
    public string? GatewayTransactionId { get; set; }
    public DateTime? PaidOnUtc { get; set; }
    public string? Remarks { get; set; }
}

public sealed class NewReservationAmountCommand
{
    public string CurrencyCode { get; set; } = "INR";
    public decimal RoomCharges { get; set; }
    public decimal ExtraAdultAmount { get; set; }
    public decimal ExtraChildAmount { get; set; }
    public decimal ExtraBedAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal AdvanceRequiredAmount { get; set; }
    public decimal BalanceAmount { get; set; }
}

public sealed class NewReservationCreateResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? PrimaryGuestId { get; set; }
    public string Status { get; set; } = "Pending";
    public string BookingStatus { get; set; } = "Draft";
    public string PaymentStatus { get; set; } = "Unpaid";
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public NewReservationAmountCommand Amounts { get; set; } = new();
    public decimal AmountPaid { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public DateTime? HoldExpiresOnUtc { get; set; }
    public IReadOnlyList<NewReservationRoomLineResult> RoomLines { get; set; } = Array.Empty<NewReservationRoomLineResult>();
    public IReadOnlyList<NewReservationGuestResult> Guests { get; set; } = Array.Empty<NewReservationGuestResult>();
    public IReadOnlyList<NewReservationPaymentResult> Payments { get; set; } = Array.Empty<NewReservationPaymentResult>();
}

public sealed class NewReservationRoomLineResult
{
    public Guid BookingRoomLineId { get; set; }
    public Guid Id { get; set; }
    public int LineIndex { get; set; }
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public Guid? RoomId { get; set; }
    public int Rooms { get; set; }
    public int NumberOfRooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int ExtraBeds { get; set; }
    public decimal LineTotalAmount { get; set; }
}

public sealed class NewReservationGuestResult
{
    public Guid GuestId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsPrimaryGuest { get; set; }
    public int RoomLineIndex { get; set; }
    public int? RoomLineNumber { get; set; }
    public IReadOnlyList<NewReservationGuestDocumentResult> Documents { get; set; } = Array.Empty<NewReservationGuestDocumentResult>();
}

public sealed class NewReservationGuestDocumentResult
{
    public Guid Id { get; set; }
    public int DocumentTypeId { get; set; }
    public string MaskedDocumentNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class NewReservationPaymentResult
{
    public Guid BookingPaymentId { get; set; }
    public Guid Id { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentMode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PaymentAmount { get; set; }
    public string? TransactionReference { get; set; }
}

public sealed class NewReservationConfirmCommand
{
    public Guid BookingId { get; set; }
    public Guid ActorUserId { get; set; }
    public string PaymentStatus { get; set; } = "Unpaid";
    public int? PaymentMethodId { get; set; }
    public decimal AmountPaid { get; set; }
    public string? TransactionReference { get; set; }
    public string? Remarks { get; set; }
    public NewReservationPaymentCommand? Payment { get; set; }
    public string? SourceAction { get; set; }
    public bool ConfirmAndCheckIn { get; set; }
    public Guid? AssignedRoomId { get; set; }
}

public sealed class NewReservationConfirmResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Confirmed";
    public string BookingStatus { get; set; } = "Confirmed";
    public string PaymentStatus { get; set; } = "Unpaid";
    public decimal AmountPaid { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
}

public sealed class NewReservationRepositoryException : Exception
{
    public NewReservationRepositoryException(string message, bool isConflict = false, Exception? innerException = null)
        : base(message, innerException) => IsConflict = isConflict;

    public bool IsConflict { get; }
}
