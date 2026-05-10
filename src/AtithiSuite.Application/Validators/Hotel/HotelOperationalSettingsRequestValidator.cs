using AtithiSuite.Application.DTOs.Hotel;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Hotel;

public sealed class HotelOperationalSettingsRequestValidator : AbstractValidator<UpsertHotelOperationalSettingsRequest>
{
    private static readonly string[] SettingsStatuses = ["Active", "Inactive"];

    public HotelOperationalSettingsRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.DefaultCheckInTime)
            .NotEmpty()
            .Must(BeTime)
            .WithMessage("Default Check-in Time must be a valid time.");
        RuleFor(x => x.DefaultCheckoutTime)
            .NotEmpty()
            .Must(BeTime)
            .WithMessage("Default Checkout Time must be a valid time.");
        RuleFor(x => x.MinimumBookingNights).GreaterThanOrEqualTo(1);
        RuleFor(x => x.MaximumBookingNights)
            .GreaterThanOrEqualTo(x => x.MinimumBookingNights)
            .When(x => x.MaximumBookingNights.HasValue);
        RuleFor(x => x.AdvanceBookingDays).GreaterThanOrEqualTo(0).When(x => x.AdvanceBookingDays.HasValue);
        RuleFor(x => x.DefaultRoomStatusOnCheckout).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Status).Must(v => SettingsStatuses.Contains(v)).WithMessage("Invalid operational status.");
    }

    private static bool BeTime(string? value) =>
        !string.IsNullOrWhiteSpace(value) && TimeOnly.TryParse(value, out _);
}
