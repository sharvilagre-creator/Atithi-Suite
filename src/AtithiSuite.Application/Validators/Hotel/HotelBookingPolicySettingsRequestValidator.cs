using AtithiSuite.Application.DTOs.Hotel;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Hotel;

public sealed class HotelBookingPolicySettingsRequestValidator : AbstractValidator<UpsertHotelBookingPolicySettingsRequest>
{
    private static readonly string[] SettingsStatuses = ["Active", "Inactive"];
    private static readonly string[] IdProofAt = ["Booking", "CheckIn", "Both"];

    public HotelBookingPolicySettingsRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.IdProofRequiredAt)
            .NotEmpty()
            .Must(v => IdProofAt.Contains(v))
            .WithMessage("ID Proof Required At must be Booking, CheckIn, or Both.");
        RuleFor(x => x.MinimumGuestAge).InclusiveBetween(0, 120);
        RuleFor(x => x.ChildAgeLimit)
            .InclusiveBetween(0, 120)
            .When(x => x.ChildAgeLimit.HasValue);
        RuleFor(x => x.TermsAndConditions).MaximumLength(4000);
        RuleFor(x => x.PrivacyPolicyText).MaximumLength(4000);
        RuleFor(x => x.Status).Must(v => SettingsStatuses.Contains(v)).WithMessage("Invalid booking policy status.");
    }
}
