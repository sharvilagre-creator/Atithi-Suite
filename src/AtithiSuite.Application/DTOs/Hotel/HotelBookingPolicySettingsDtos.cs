namespace AtithiSuite.Application.DTOs.Hotel;

public sealed class HotelBookingPolicySettingsListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public Guid? HotelId { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
}

public sealed class UpsertHotelBookingPolicySettingsRequest
{
    public Guid HotelId { get; set; }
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

public sealed class HotelBookingPolicySettingsDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelCode { get; set; } = string.Empty;
    public string HotelName { get; set; } = string.Empty;
    public bool IdProofRequired { get; set; }
    public string IdProofRequiredAt { get; set; } = "CheckIn";
    public int MinimumGuestAge { get; set; } = 18;
    public bool ChildrenAllowed { get; set; }
    public int? ChildAgeLimit { get; set; }
    public bool PetsAllowed { get; set; }
    public bool SmokingAllowed { get; set; }
    public bool UnmarriedCouplesAllowed { get; set; }
    public bool LocalIdAllowed { get; set; }
    public int? DefaultCancellationPolicyId { get; set; }
    public string? DefaultCancellationPolicyName { get; set; }
    public int? DefaultNoShowPolicyId { get; set; }
    public string? DefaultNoShowPolicyName { get; set; }
    public string? TermsAndConditions { get; set; }
    public string? PrivacyPolicyText { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}
