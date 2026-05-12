namespace AtithiSuite.Application.DTOs.Booking;

public sealed class NewReservationRequest
{
    public Guid HotelId { get; set; }
    public string? QuoteId { get; set; }
    public string? AvailabilityOptionId { get; set; }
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
    public int Rooms { get; set; } = 1;
    public int TotalRooms { get; set; } = 1;
    public int ExtraBeds { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public Guid? PromoCodeId { get; set; }
    public string? PromoCode { get; set; }
    public int? CancellationPolicyId { get; set; }
    public int? NoShowPolicyId { get; set; }
    public string PaymentOption { get; set; } = "PayAtHotel";
    public NewReservationCustomerInput Customer { get; set; } = new();
    public List<NewReservationRoomLineInput> RoomLines { get; set; } = new();
    public List<NewReservationGuestInput> Guests { get; set; } = new();
    public NewReservationPaymentInput? Payment { get; set; }
    public string? SpecialRequests { get; set; }
    public string? SpecialRequest { get; set; }
    public string? Remarks { get; set; }
    public string BookingAction { get; set; } = "ConfirmBooking";
    public bool ConfirmBooking { get; set; } = true;
    public bool SendEmail { get; set; }
    public bool SendSms { get; set; }
    public bool SendWhatsApp { get; set; }
    public DateTime? HoldExpiresOnUtc { get; set; }
    public Guid? AssignedRoomId { get; set; }
}

public sealed class NewReservationCustomerInput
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

public sealed class NewReservationRoomLineInput
{
    public int LineNumber { get; set; } = 1;
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public int NumberOfRooms { get; set; } = 1;
    public int Adults { get; set; }
    public int Children { get; set; }
    public bool ExtraBedRequired { get; set; }
    public int ExtraBedCount { get; set; }
    public string? RoomPreference { get; set; }
}

public sealed class NewReservationGuestInput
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
    public List<NewReservationGuestDocumentInput> Documents { get; set; } = new();
}

public sealed class NewReservationGuestDocumentInput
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

public sealed class NewReservationPaymentInput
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

public sealed class ConfirmReservationRequest
{
    public string PaymentStatus { get; set; } = "Unpaid";
    public int? PaymentMethodId { get; set; }
    public decimal AmountPaid { get; set; }
    public string? TransactionReference { get; set; }
    public string? Remarks { get; set; }
    public NewReservationPaymentInput? Payment { get; set; }
    public string? SourceAction { get; set; }
    public bool ConfirmAndCheckIn { get; set; }
    public Guid? AssignedRoomId { get; set; }
}

public sealed class NewReservationResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? PrimaryGuestId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public int TotalNights { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal SubTotalAmount { get; set; }
    public decimal RoomCharges { get; set; }
    public decimal ExtraAdultAmount { get; set; }
    public decimal ExtraChildAmount { get; set; }
    public decimal ExtraBedAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal AdvanceRequiredAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public IReadOnlyList<NewReservationRoomLineResponse> RoomLines { get; set; } = Array.Empty<NewReservationRoomLineResponse>();
    public IReadOnlyList<NewReservationGuestResponse> Guests { get; set; } = Array.Empty<NewReservationGuestResponse>();
    public IReadOnlyList<NewReservationPaymentResponse> Payments { get; set; } = Array.Empty<NewReservationPaymentResponse>();
    public IReadOnlyList<NewReservationStatusHistoryResponse> StatusHistory { get; set; } = Array.Empty<NewReservationStatusHistoryResponse>();
    public bool SendEmail { get; set; }
    public bool SendSms { get; set; }
    public bool SendWhatsApp { get; set; }
    public DateTime? HoldExpiresOnUtc { get; set; }
    public string Message { get; set; } = "Reservation created successfully.";
}

public sealed class ConfirmReservationResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Confirmed";
    public string BookingStatus { get; set; } = "Confirmed";
    public string PaymentStatus { get; set; } = "Unpaid";
    public decimal AmountPaid { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string Message { get; set; } = "Reservation confirmed successfully.";
}

public sealed class NewReservationRoomLineResponse
{
    public Guid BookingRoomLineId { get; set; }
    public Guid Id { get; set; }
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

public sealed class NewReservationGuestResponse
{
    public Guid GuestId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsPrimaryGuest { get; set; }
    public int RoomLineIndex { get; set; }
    public int? RoomLineNumber { get; set; }
    public IReadOnlyList<NewReservationGuestDocumentResponse> Documents { get; set; } = Array.Empty<NewReservationGuestDocumentResponse>();
}

public sealed class NewReservationGuestDocumentResponse
{
    public Guid Id { get; set; }
    public int DocumentTypeId { get; set; }
    public string MaskedDocumentNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class NewReservationPaymentResponse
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

public sealed class NewReservationStatusHistoryResponse
{
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public DateTime ChangedOnUtc { get; set; }
}

public sealed class NewReservationErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}
