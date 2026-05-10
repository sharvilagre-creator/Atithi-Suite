using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Application.Validators.Hotel;
using Xunit;

namespace AtithiSuite.API.Tests.Hotels;

public class HotelBookingPolicySettingsValidatorTests
{
    private readonly HotelBookingPolicySettingsRequestValidator _validator = new();

    [Fact]
    public void Validate_WithValidRequest_Passes()
    {
        var result = _validator.Validate(ValidRequest());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WithMissingHotel_Fails()
    {
        var request = ValidRequest();
        request.HotelId = Guid.Empty;

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(request.HotelId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Arrival")]
    [InlineData("Check-In")]
    public void Validate_WithInvalidIdProofRequiredAt_Fails(string value)
    {
        var request = ValidRequest();
        request.IdProofRequiredAt = value;

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(request.IdProofRequiredAt));
    }

    [Theory]
    [InlineData(-1, 12)]
    [InlineData(121, 12)]
    [InlineData(18, -1)]
    [InlineData(18, 121)]
    public void Validate_WithInvalidAges_Fails(int minimumGuestAge, int childAgeLimit)
    {
        var request = ValidRequest();
        request.MinimumGuestAge = minimumGuestAge;
        request.ChildAgeLimit = childAgeLimit;

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_WithOverlongText_Fails()
    {
        var request = ValidRequest();
        request.TermsAndConditions = new string('T', 4001);
        request.PrivacyPolicyText = new string('P', 4001);

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(request.TermsAndConditions));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(request.PrivacyPolicyText));
    }

    [Fact]
    public void Validate_WithInvalidStatus_Fails()
    {
        var request = ValidRequest();
        request.Status = "Draft";

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(request.Status));
    }

    private static UpsertHotelBookingPolicySettingsRequest ValidRequest() => new()
    {
        HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        IdProofRequired = true,
        IdProofRequiredAt = "CheckIn",
        MinimumGuestAge = 18,
        ChildrenAllowed = true,
        ChildAgeLimit = 12,
        PetsAllowed = false,
        SmokingAllowed = false,
        UnmarriedCouplesAllowed = true,
        LocalIdAllowed = true,
        Status = "Active"
    };
}
