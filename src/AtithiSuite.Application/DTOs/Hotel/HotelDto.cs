namespace AtithiSuite.Application.DTOs.Hotel;

public class CreateHotelRequest
{
    public string? HotelCode { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string? PropertyTypeCode { get; set; }
    public string? Description { get; set; }
    public int? StarRating { get; set; }
    public int? EstablishedYear { get; set; }
    public string DefaultCurrencyCode { get; set; } = "INR";
    public string TimeZoneCode { get; set; } = "Asia/Kolkata";
    public string DefaultLanguageCode { get; set; } = "en-IN";
    public TimeOnly CheckInTime { get; set; }
    public TimeOnly CheckOutTime { get; set; }
    public bool EarlyCheckInAllowed { get; set; }
    public bool LateCheckoutAllowed { get; set; }
    public int MinimumBookingNights { get; set; } = 1;
    public int? MaximumBookingNights { get; set; }
    public int? AdvanceBookingDays { get; set; }
    public bool SameDayBookingAllowed { get; set; } = true;
    public bool AutoRoomAssignment { get; set; } = true;
    public bool OverbookingAllowed { get; set; }
    public bool HousekeepingRequiredBeforeCheckIn { get; set; } = true;
    public string DefaultRoomStatusOnCheckout { get; set; } = "Dirty";
    // Address
    public string AddressType { get; set; } = "Physical";
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? Landmark { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? Pincode { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? MapUrl { get; set; }
    // Contacts
    public string? PrimaryPhone { get; set; }
    public string? AlternatePhone { get; set; }
    public string? WhatsAppNumber { get; set; }
    public string? PrimaryEmail { get; set; }
    public string? ReservationEmail { get; set; }
    public string? SupportEmail { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? ManagerMobile { get; set; }
    // Tax
    public string? TaxRegistrationType { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? BusinessIdType { get; set; }
    public string? BusinessIdNumber { get; set; }
    public string? LegalBillingName { get; set; }
    public string? PlaceOfSupply { get; set; }
    public string? StateCode { get; set; }
    // Billing and policy
    public bool TaxApplicable { get; set; } = true;
    public decimal? DefaultAdvancePercentage { get; set; }
    public bool AllowPayAtHotel { get; set; } = true;
    public bool AllowOnlinePayment { get; set; } = true;
    public bool AllowPartialPayment { get; set; }
    public bool IdProofRequired { get; set; } = true;
    public string IdProofRequiredAt { get; set; } = "CheckIn";
    public int MinimumGuestAge { get; set; } = 18;
    public bool ChildrenAllowed { get; set; } = true;
    public int? ChildAgeLimit { get; set; } = 12;
    public bool PetsAllowed { get; set; }
    public bool SmokingAllowed { get; set; }
    public bool UnmarriedCouplesAllowed { get; set; } = true;
    public bool LocalIdAllowed { get; set; } = true;
    public string? TermsAndConditions { get; set; }
    public string? PrivacyPolicyText { get; set; }
    // Media and notifications
    public string? LogoFileName { get; set; }
    public string? LogoFileUrl { get; set; }
    public bool SendBookingConfirmationEmail { get; set; } = true;
    public bool SendBookingConfirmationSms { get; set; }
    public bool SendBookingConfirmationWhatsApp { get; set; }
    public string? SenderEmailName { get; set; }
    public string? ReplyToEmail { get; set; }
    public string? SmsSenderId { get; set; }
    public string? WhatsAppBusinessNumber { get; set; }
    // Amenity IDs
    public List<int> AmenityIds { get; set; } = new();
}

public class UpdateHotelRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public int? StarRating { get; set; }
    public TimeOnly? CheckInTime { get; set; }
    public TimeOnly? CheckOutTime { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? Pincode { get; set; }
    public List<int>? AmenityIds { get; set; }
}

public class HotelSummaryDto
{
    public Guid HotelId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? City { get; set; }
    public int? StarRating { get; set; }
    public bool IsActive { get; set; }
    public decimal MinPrice { get; set; }
}

public class HotelDetailDto
{
    public Guid HotelId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? StarRating { get; set; }
    public TimeOnly CheckInTime { get; set; }
    public TimeOnly CheckOutTime { get; set; }
    public bool IsActive { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? Pincode { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public List<string> Amenities { get; set; } = new();
    public List<RoomTypeDto> RoomTypes { get; set; } = new();
}

public class HotelSearchRequestDto
{
    public string City { get; set; } = string.Empty;
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public int Adults { get; set; } = 1;
    public int Rooms { get; set; } = 1;
}
