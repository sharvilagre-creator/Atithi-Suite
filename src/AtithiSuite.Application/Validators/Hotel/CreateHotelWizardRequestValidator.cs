using AtithiSuite.Application.DTOs.Hotel;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Hotel;

public sealed class CreateHotelWizardRequestValidator : AbstractValidator<CreateHotelWizardRequest>
{
    private static readonly string[] HotelStatuses = ["Draft", "Active", "Inactive", "Suspended"];
    private static readonly string[] SettingsStatuses = ["Active", "Inactive"];
    private static readonly string[] IdProofAt = ["Booking", "CheckIn", "Both"];
    private static readonly string[] ResetFrequencies = ["Never", "Yearly", "Monthly", "Daily"];

    public CreateHotelWizardRequestValidator()
    {
        RuleFor(x => x.Hotel.HotelCode)
            .NotEmpty()
            .MaximumLength(30)
            .Matches("^[A-Z0-9_-]+$")
            .WithMessage("Hotel Code may contain uppercase letters, numbers, hyphen, and underscore only.");

        RuleFor(x => x.Hotel.HotelName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Hotel.LegalName).MaximumLength(250);
        RuleFor(x => x.Hotel.PropertyTypeId).NotNull();
        RuleFor(x => x.Hotel.StarRating).InclusiveBetween(1, 5).When(x => x.Hotel.StarRating.HasValue);
        RuleFor(x => x.Hotel.EstablishedYear)
            .InclusiveBetween(1800, DateTime.UtcNow.Year)
            .When(x => x.Hotel.EstablishedYear.HasValue);
        RuleFor(x => x.Hotel.DefaultCurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.Hotel.TimeZoneCode).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Hotel.DefaultLanguageCode).NotEmpty().MaximumLength(10);
        RuleFor(x => x.Hotel.Status).Must(v => HotelStatuses.Contains(v)).WithMessage("Invalid hotel status.");
        RuleFor(x => x.Hotel.Remarks).MaximumLength(1000);

        RuleFor(x => x.Address.AddressLine1).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Address.AddressLine2).MaximumLength(300);
        RuleFor(x => x.Address.Landmark).MaximumLength(200);
        RuleFor(x => x.Address.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address.State).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address.Country).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address.PostalCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Address.Latitude).InclusiveBetween(-90, 90).When(x => x.Address.Latitude.HasValue);
        RuleFor(x => x.Address.Longitude).InclusiveBetween(-180, 180).When(x => x.Address.Longitude.HasValue);
        RuleFor(x => x.Address.MapUrl).MaximumLength(1000);

        RuleFor(x => x.Contacts.PrimaryPhone).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Contacts.PrimaryEmail).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.Contacts.ReservationEmail).EmailAddress().MaximumLength(254).When(x => !string.IsNullOrWhiteSpace(x.Contacts.ReservationEmail));
        RuleFor(x => x.Contacts.WebsiteUrl).Must(BeUrl).When(x => !string.IsNullOrWhiteSpace(x.Contacts.WebsiteUrl)).WithMessage("Website URL must be valid.");
        RuleFor(x => x.Contacts.ContactPersonName).MaximumLength(150);

        RuleFor(x => x.OperationalSettings.MinimumBookingNights).GreaterThanOrEqualTo(1);
        RuleFor(x => x.OperationalSettings.MaximumBookingNights)
            .GreaterThanOrEqualTo(x => x.OperationalSettings.MinimumBookingNights)
            .When(x => x.OperationalSettings.MaximumBookingNights.HasValue);
        RuleFor(x => x.OperationalSettings.AdvanceBookingDays).GreaterThanOrEqualTo(0).When(x => x.OperationalSettings.AdvanceBookingDays.HasValue);
        RuleFor(x => x.OperationalSettings.DefaultRoomStatusOnCheckout).NotEmpty().MaximumLength(30);
        RuleFor(x => x.OperationalSettings.Status).Must(v => SettingsStatuses.Contains(v)).WithMessage("Invalid operational status.");

        RuleFor(x => x.BookingPolicy.IdProofRequiredAt)
            .NotEmpty()
            .Must(v => IdProofAt.Contains(v))
            .When(x => x.BookingPolicy.IdProofRequired)
            .WithMessage("ID Proof Required At must be Booking, CheckIn, or Both.");
        RuleFor(x => x.BookingPolicy.MinimumGuestAge).GreaterThanOrEqualTo(0);
        RuleFor(x => x.BookingPolicy.ChildAgeLimit).Null().When(x => !x.BookingPolicy.ChildrenAllowed);
        RuleFor(x => x.BookingPolicy.TermsAndConditions).MaximumLength(4000);
        RuleFor(x => x.BookingPolicy.PrivacyPolicyText).MaximumLength(4000);
        RuleFor(x => x.BookingPolicy.Status).Must(v => SettingsStatuses.Contains(v)).WithMessage("Invalid booking policy status.");

        RuleFor(x => x.BillingSettings.DefaultTaxProfileId).NotNull().When(x => x.BillingSettings.TaxApplicable);
        RuleFor(x => x.BillingSettings.DefaultAdvancePercentage)
            .NotNull()
            .InclusiveBetween(0, 100)
            .When(x => x.BillingSettings.AdvancePaymentRequired);
        RuleFor(x => x.BillingSettings.DefaultAdvancePercentage)
            .InclusiveBetween(0, 100)
            .When(x => x.BillingSettings.DefaultAdvancePercentage.HasValue);
        RuleFor(x => x.BillingSettings.InvoiceFooterText).MaximumLength(1000);
        RuleFor(x => x.BillingSettings.ReceiptFooterText).MaximumLength(1000);

        RuleForEach(x => x.TaxRegistrations).ChildRules(tax =>
        {
            tax.RuleFor(x => x.TaxRegistrationType).NotEmpty().When(x => !string.IsNullOrWhiteSpace(x.TaxRegistrationNumber));
            tax.RuleFor(x => x.TaxRegistrationNumber).MaximumLength(80);
            tax.RuleFor(x => x.EffectiveTo)
                .GreaterThanOrEqualTo(x => x.EffectiveFrom)
                .When(x => x.EffectiveFrom.HasValue && x.EffectiveTo.HasValue);
        });

        RuleFor(x => x.NumberSequences)
            .Must(rows => rows.Any(r => r.SequenceType == "Booking"))
            .WithMessage("Booking number sequence is required.");
        RuleFor(x => x.NumberSequences)
            .Must(rows => rows.Any(r => r.SequenceType == "Invoice"))
            .WithMessage("Invoice number sequence is required.");
        RuleFor(x => x.NumberSequences)
            .Must(rows => rows.Select(r => r.SequenceType).Distinct(StringComparer.OrdinalIgnoreCase).Count() == rows.Count)
            .WithMessage("Sequence Type must be unique per hotel.");
        RuleForEach(x => x.NumberSequences).ChildRules(sequence =>
        {
            sequence.RuleFor(x => x.SequenceType).NotEmpty().MaximumLength(30);
            sequence.RuleFor(x => x.StartingNumber).GreaterThanOrEqualTo(1);
            sequence.RuleFor(x => x.CurrentNumber).GreaterThanOrEqualTo(0);
            sequence.RuleFor(x => x.NumberLength).InclusiveBetween(3, 10);
            sequence.RuleFor(x => x.ResetFrequency).Must(v => ResetFrequencies.Contains(v)).WithMessage("Invalid reset frequency.");
        });

        RuleFor(x => x.Buildings)
            .Must(rows => rows.Select(r => NormalizeCode(r.BuildingCode)).Distinct(StringComparer.OrdinalIgnoreCase).Count() == rows.Count)
            .WithMessage("Building Code must be unique per hotel.");
        RuleForEach(x => x.Buildings).ChildRules(building =>
        {
            building.RuleFor(x => x.BuildingCode)
                .NotEmpty()
                .MaximumLength(30)
                .Matches("^[A-Z0-9_-]+$")
                .WithMessage("Building Code may contain uppercase letters, numbers, hyphen, and underscore only.");
            building.RuleFor(x => x.BuildingName).NotEmpty().MaximumLength(150);
            building.RuleFor(x => x.Description).MaximumLength(500);
            building.RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
            building.RuleFor(x => x.Status).Must(v => SettingsStatuses.Contains(v)).WithMessage("Invalid building status.");
        });
    }

    private static string NormalizeCode(string? value) => value?.Trim().ToUpperInvariant() ?? string.Empty;

    private static bool BeUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
