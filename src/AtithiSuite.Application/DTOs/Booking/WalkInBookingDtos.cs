namespace AtithiSuite.Application.DTOs.Booking;

public sealed class WalkInAvailabilityRequest
{
    public Guid HotelId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public int Infants { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? RoomHoldToken { get; set; }
}

public sealed class WalkInAvailabilityResponse
{
    public Guid HotelId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public IReadOnlyList<WalkInAssignableRoomDto> AvailableRooms { get; set; } = Array.Empty<WalkInAssignableRoomDto>();
    public string Message { get; set; } = "Assignable rooms loaded successfully.";
}

public sealed class WalkInAssignableRoomDto
{
    public Guid RoomId { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomDisplayName { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? BedTypeName { get; set; }
    public string? FloorName { get; set; }
    public string? BuildingName { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; }
}

public sealed class WalkInQuoteRequest
{
    public Guid HotelId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public int Infants { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public Guid? RoomId { get; set; }
    public Guid? RoomHoldId { get; set; }
    public string? RoomHoldToken { get; set; }
    public List<WalkInRoomHoldInput> RoomHolds { get; set; } = new();
    public bool ExtraBedRequired { get; set; }
    public int ExtraBedCount { get; set; }
    public List<WalkInBookingRoomLineInput> RoomLines { get; set; } = new();
    public string PaymentOption { get; set; } = "PayAtHotel";
}

public sealed class WalkInQuoteResponse
{
    public string QuoteId { get; set; } = string.Empty;
    public string QuoteToken { get; set; } = string.Empty;
    public DateTimeOffset QuoteIssuedOnUtc { get; set; }
    public DateTimeOffset QuoteExpiresOnUtc { get; set; }
    public Guid? RoomHoldId { get; set; }
    public string? RoomHoldToken { get; set; }
    public DateTimeOffset? RoomHoldExpiresOnUtc { get; set; }
    public IReadOnlyList<WalkInRoomHoldDto> RoomHolds { get; set; } = Array.Empty<WalkInRoomHoldDto>();
    public string CurrencyCode { get; set; } = "INR";
    public decimal RoomCharges { get; set; }
    public decimal ExtraAdultCharge { get; set; }
    public decimal ExtraChildCharge { get; set; }
    public decimal ExtraBedCharge { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal AdvanceRequired { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public IReadOnlyList<WalkInDailyRateDto> DailyRates { get; set; } = Array.Empty<WalkInDailyRateDto>();
    public IReadOnlyList<WalkInQuoteRoomLineDto> RoomLines { get; set; } = Array.Empty<WalkInQuoteRoomLineDto>();
}

public sealed class WalkInRoomHoldInput
{
    public Guid RoomId { get; set; }
    public Guid? HoldId { get; set; }
    public string? HoldToken { get; set; }
}

public sealed class WalkInRoomHoldDto
{
    public Guid RoomId { get; set; }
    public Guid HoldId { get; set; }
    public string HoldToken { get; set; } = string.Empty;
    public DateTimeOffset ExpiresOnUtc { get; set; }
}

public sealed class WalkInQuoteRoomLineDto
{
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public int Rooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int ExtraBeds { get; set; }
    public decimal RoomCharges { get; set; }
    public decimal ExtraAdultCharge { get; set; }
    public decimal ExtraChildCharge { get; set; }
    public decimal ExtraBedCharge { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal LineTotal { get; set; }
    public IReadOnlyList<WalkInDailyRateDto> DailyRates { get; set; } = Array.Empty<WalkInDailyRateDto>();
}

public sealed class WalkInDailyRateDto
{
    public DateOnly StayDate { get; set; }
    public decimal RoomRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class WalkInBookingRequest
{
    public Guid HotelId { get; set; }
    public string? QuoteId { get; set; }
    public string? QuoteToken { get; set; }
    public string BookingType { get; set; } = "WalkIn";
    public int BookingSourceId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public TimeOnly? CheckInTime { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public int Infants { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public Guid? RoomId { get; set; }
    public Guid? RoomHoldId { get; set; }
    public string? RoomHoldToken { get; set; }
    public List<WalkInRoomHoldInput> RoomHolds { get; set; } = new();
    public bool ExtraBedRequired { get; set; }
    public int ExtraBedCount { get; set; }
    public List<WalkInBookingRoomLineInput> RoomLines { get; set; } = new();
    public WalkInGuestInput Guest { get; set; } = new();
    public WalkInPaymentInput Payment { get; set; } = new();
    public string? VehicleNumber { get; set; }
    public string? SpecialRequest { get; set; }
    public string Action { get; set; } = "ConfirmAndCheckIn";
}

public sealed class WalkInBookingRoomLineInput
{
    public int LineNumber { get; set; } = 1;
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public Guid RoomId { get; set; }
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public int Infants { get; set; }
    public bool ExtraBedRequired { get; set; }
    public int ExtraBedCount { get; set; }
    public string? RoomPreference { get; set; }
}

public sealed class WalkInGuestInput
{
    public Guid? CustomerId { get; set; }
    public Guid? GuestId { get; set; }
    public int CustomerTypeId { get; set; }
    public int GuestTypeId { get; set; }
    public int? GuestCategoryId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string MobileNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Nationality { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public int? DocumentTypeId { get; set; }
    public string? DocumentNumber { get; set; }
    public string? DocumentFileName { get; set; }
    public string? DocumentFileUrl { get; set; }
    public string? DocumentFileStoragePath { get; set; }
    public string? Remarks { get; set; }
}

public sealed class WalkInDocumentUploadResponse
{
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string FileStoragePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeInBytes { get; set; }
}

public sealed class WalkInPaymentInput
{
    public string PaymentOption { get; set; } = "PayAtHotel";
    public int? PaymentMethodId { get; set; }
    public string PaymentMode { get; set; } = "PayAtHotel";
    public decimal PaymentAmount { get; set; }
    public decimal DepositAmount { get; set; }
    public string? TransactionReference { get; set; }
    public string? Remarks { get; set; }
}

public sealed class WalkInBookingResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public Guid GuestId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? RoomId { get; set; }
    public string? RoomNumber { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string PaymentStatus { get; set; } = "Unpaid";
    public string BookingStatus { get; set; } = "Draft";
    public string ViewUrl { get; set; } = string.Empty;
    public string Message { get; set; } = "Walk-in booking completed.";
}

public sealed class WalkInGuestSearchResult
{
    public Guid? CustomerId { get; set; }
    public Guid GuestId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Nationality { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public bool IsBlacklisted { get; set; }
    public string? BlacklistReason { get; set; }
    public IReadOnlyList<WalkInGuestDocumentSummary> Documents { get; set; } = Array.Empty<WalkInGuestDocumentSummary>();
}

public sealed class WalkInGuestDocumentSummary
{
    public Guid Id { get; set; }
    public int DocumentTypeId { get; set; }
    public string MaskedDocumentNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}
