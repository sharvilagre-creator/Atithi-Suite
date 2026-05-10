namespace AtithiSuite.Application.DTOs.Hotel;

public sealed class HotelPropertyListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public Guid? OwnerId { get; set; }
    public int? PropertyTypeId { get; set; }
    public string? City { get; set; }
    public string? Status { get; set; }
    public bool? IsDefaultHotel { get; set; }
    public int? StarRating { get; set; }
    public string? Sort { get; set; }
}

public sealed class HotelPropertyPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
    public int PageSize { get; set; }
}

public sealed class HotelPropertyListItemDto
{
    public Guid HotelId { get; set; }
    public string HotelCode { get; set; } = string.Empty;
    public string HotelName { get; set; } = string.Empty;
    public string? PropertyType { get; set; }
    public int? StarRating { get; set; }
    public string? City { get; set; }
    public string? PrimaryPhone { get; set; }
    public string? PrimaryEmail { get; set; }
    public string DefaultCurrencyCode { get; set; } = "INR";
    public string Status { get; set; } = "Draft";
    public bool IsDefaultHotel { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class CreateHotelWizardRequest
{
    public HotelSaveMode SaveMode { get; set; } = HotelSaveMode.Draft;
    public HotelBasicDetailsRequest Hotel { get; set; } = new();
    public HotelAddressRequest Address { get; set; } = new();
    public HotelSimplifiedContactsRequest Contacts { get; set; } = new();
    public HotelOperationalSettingsRequest OperationalSettings { get; set; } = new();
    public HotelBookingPolicyRequest BookingPolicy { get; set; } = new();
    public HotelBillingSettingsRequest BillingSettings { get; set; } = new();
    public List<HotelTaxRegistrationRequest> TaxRegistrations { get; set; } = new();
    public List<HotelNumberSequenceRequest> NumberSequences { get; set; } = new();
    public List<HotelBuildingRequest> Buildings { get; set; } = new();
    public List<int> AmenityIds { get; set; } = new();
}

public enum HotelSaveMode
{
    Draft,
    Activate,
    AddRooms,
    AddRoomTypes
}

public sealed class HotelBasicDetailsRequest
{
    public string? HotelCode { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public int? PropertyTypeId { get; set; }
    public int? StarRating { get; set; }
    public int? EstablishedYear { get; set; }
    public string? Description { get; set; }
    public string DefaultCurrencyCode { get; set; } = "INR";
    public string TimeZoneCode { get; set; } = "Asia/Kolkata";
    public string DefaultLanguageCode { get; set; } = "en-IN";
    public bool IsDefaultHotel { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Draft";
    public string? Remarks { get; set; }
}

public sealed class HotelAddressRequest
{
    public string AddressType { get; set; } = "Physical";
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? Landmark { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string Country { get; set; } = "India";
    public string? PostalCode { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? MapUrl { get; set; }
    public bool IsPrimary { get; set; } = true;
    public string Status { get; set; } = "Active";
}

public sealed class HotelSimplifiedContactsRequest
{
    public string? PrimaryPhone { get; set; }
    public string? PrimaryEmail { get; set; }
    public string? ReservationEmail { get; set; }
    public string? WhatsAppNumber { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? ContactPersonName { get; set; }
}

public sealed class HotelOperationalSettingsRequest
{
    public TimeOnly DefaultCheckInTime { get; set; } = new(14, 0);
    public TimeOnly DefaultCheckoutTime { get; set; } = new(11, 0);
    public bool EarlyCheckInAllowed { get; set; }
    public bool LateCheckoutAllowed { get; set; }
    public int MinimumBookingNights { get; set; } = 1;
    public int? MaximumBookingNights { get; set; } = 30;
    public int? AdvanceBookingDays { get; set; } = 365;
    public bool SameDayBookingAllowed { get; set; } = true;
    public bool AutoRoomAssignment { get; set; } = true;
    public bool OverbookingAllowed { get; set; }
    public bool HousekeepingRequiredBeforeCheckIn { get; set; } = true;
    public string DefaultRoomStatusOnCheckout { get; set; } = "Dirty";
    public string Status { get; set; } = "Active";
}

public sealed class HotelBookingPolicyRequest
{
    public bool IdProofRequired { get; set; } = true;
    public string IdProofRequiredAt { get; set; } = "CheckIn";
    public int MinimumGuestAge { get; set; } = 18;
    public bool ChildrenAllowed { get; set; } = true;
    public int? ChildAgeLimit { get; set; } = 12;
    public bool PetsAllowed { get; set; }
    public bool SmokingAllowed { get; set; }
    public bool UnmarriedCouplesAllowed { get; set; } = true;
    public bool LocalIdAllowed { get; set; } = true;
    public int? DefaultCancellationPolicyId { get; set; }
    public int? DefaultNoShowPolicyId { get; set; }
    public string? TermsAndConditions { get; set; }
    public string? PrivacyPolicyText { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class HotelBillingSettingsRequest
{
    public int? DefaultPaymentMethodId { get; set; }
    public bool TaxApplicable { get; set; } = true;
    public int? DefaultTaxProfileId { get; set; }
    public bool AdvancePaymentRequired { get; set; }
    public decimal? DefaultAdvancePercentage { get; set; }
    public bool AllowPayAtHotel { get; set; } = true;
    public bool AllowOnlinePayment { get; set; } = true;
    public bool AllowPartialPayment { get; set; }
    public string? InvoiceFooterText { get; set; }
    public string? ReceiptFooterText { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class HotelTaxRegistrationRequest
{
    public string? TaxRegistrationType { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? BusinessIdType { get; set; }
    public string? BusinessIdNumber { get; set; }
    public string? LegalBillingName { get; set; }
    public string? PlaceOfSupply { get; set; }
    public string? StateCode { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class HotelNumberSequenceRequest
{
    public string SequenceType { get; set; } = string.Empty;
    public string? Prefix { get; set; }
    public string? Suffix { get; set; }
    public long StartingNumber { get; set; } = 1;
    public long CurrentNumber { get; set; }
    public int NumberLength { get; set; } = 6;
    public string ResetFrequency { get; set; } = "Yearly";
    public DateOnly? LastResetDate { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class HotelBuildingRequest
{
    public long Id { get; set; }
    public string BuildingCode { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class CreateHotelWizardResponse
{
    public Guid HotelId { get; set; }
    public string HotelCode { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public HotelRecommendedNextStepDto RecommendedNextStep { get; set; } = new();
}

public sealed class HotelRecommendedNextStepDto
{
    public string Label { get; set; } = "Room Type Master";
    public string Route { get; set; } = string.Empty;
}

public sealed class HotelPropertyErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}
