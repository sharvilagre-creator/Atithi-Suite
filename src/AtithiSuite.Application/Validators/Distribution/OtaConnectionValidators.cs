using AtithiSuite.Application.DTOs.Distribution;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Distribution;

public sealed class OtaConnectionSaveRequestValidator : AbstractValidator<OtaConnectionSaveRequest>
{
    private static readonly HashSet<string> ValidEnvironments = new(StringComparer.OrdinalIgnoreCase) { "Sandbox", "Production" };
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.OrdinalIgnoreCase) { "Draft", "Testing", "Active", "Paused", "Disabled", "Failed" };

    public OtaConnectionSaveRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.OtaChannelId).GreaterThan(0);
        RuleFor(x => x.ExternalHotelCode).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Environment).Must(value => ValidEnvironments.Contains(value)).WithMessage("Invalid OTA environment.");
        RuleFor(x => x.ConnectionName).MaximumLength(150);
        RuleFor(x => x.CredentialReference).NotEmpty().MaximumLength(300);
        RuleFor(x => x.WebhookSecretReference).MaximumLength(300);
        RuleFor(x => x.CertificateReference).MaximumLength(300);
        RuleFor(x => x.Status).Must(value => ValidStatuses.Contains(value)).WithMessage("Invalid OTA connection status.");
        RuleFor(x => x)
            .Must(x => !x.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrWhiteSpace(x.CredentialReference))
            .WithMessage("Credential reference is required before activating an OTA connection.");
    }
}

public sealed class AgodaConnectionSettingsRequestValidator : AbstractValidator<AgodaConnectionSettingsRequest>
{
    private static readonly HashSet<string> ProviderModes = new(StringComparer.OrdinalIgnoreCase) { "YCS", "OTA_DIRECT" };
    private static readonly HashSet<string> ApiVersions = new(StringComparer.OrdinalIgnoreCase) { "YCS5", "OTA2014B" };

    public AgodaConnectionSettingsRequestValidator()
    {
        RuleFor(x => x.ProviderMode).Must(value => ProviderModes.Contains(value)).WithMessage("Invalid Agoda provider mode.");
        RuleFor(x => x.AgodaApiVersion).Must(value => ApiVersions.Contains(value)).WithMessage("Invalid Agoda API version.");
        RuleFor(x => x.ExternalHotelCode).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ApiBaseUrl).MaximumLength(500);
        RuleFor(x => x.OAuthClientIdReference).MaximumLength(300);
        RuleFor(x => x.OAuthClientSecretReference).MaximumLength(300);
        RuleFor(x => x.AccessTokenCacheKey).MaximumLength(300);
        RuleFor(x => x.WhitelistedIpNotes).MaximumLength(1000);
        RuleFor(x => x.BookingPollingIntervalMinutes).InclusiveBetween(5, 60);
        RuleFor(x => x.MaxRequestsPerHour).GreaterThan(0).When(x => x.MaxRequestsPerHour.HasValue);
        RuleFor(x => x.MaxRequestsPerDay).GreaterThan(0).When(x => x.MaxRequestsPerDay.HasValue);
        RuleFor(x => x.AriBatchSizeLimitBytes).InclusiveBetween(10_000, 1_000_000).When(x => x.AriBatchSizeLimitBytes.HasValue);
        RuleFor(x => x.AutoApplyAgodaModifications)
            .Equal(false)
            .WithMessage("Agoda modification auto-apply is not supported; use manual review.");
    }
}

public sealed class AgodaTokenRefreshRequestValidator : AbstractValidator<AgodaTokenRefreshRequest>
{
    public AgodaTokenRefreshRequestValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class AgodaProductFetchRequestValidator : AbstractValidator<AgodaProductFetchRequest>
{
    public AgodaProductFetchRequestValidator()
    {
        RuleFor(x => x.RefreshFromProvider).Equal(true).WithMessage("Agoda product fetch must read from the provider boundary.");
    }
}

public sealed class AgodaBookingPullRequestValidator : AbstractValidator<AgodaBookingPullRequest>
{
    public AgodaBookingPullRequestValidator()
    {
        RuleFor(x => x.FromUtc).NotEmpty();
        RuleFor(x => x.ToUtc).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.ToUtc > x.FromUtc && x.ToUtc - x.FromUtc <= TimeSpan.FromHours(24))
            .WithMessage("Agoda booking pull window must be greater than zero and no more than 24 hours.");
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class ExpediaConnectionSettingsRequestValidator : AbstractValidator<ExpediaConnectionSettingsRequest>
{
    private static readonly HashSet<string> ProviderModes = new(StringComparer.OrdinalIgnoreCase) { "EXPEDIA_CONNECT", "QUICKCONNECT", "GRAPHQL" };
    private static readonly HashSet<string> ReservationModes = new(StringComparer.OrdinalIgnoreCase) { "BookingNotification", "BookingRetrieval", "ConfirmationRequired" };
    private static readonly HashSet<string> RateTransmissionTypes = new(StringComparer.OrdinalIgnoreCase) { "SellRate", "NetRate", "LowestAvailableRate" };

    public ExpediaConnectionSettingsRequestValidator()
    {
        RuleFor(x => x.ProviderMode).Must(value => ProviderModes.Contains(value)).WithMessage("Invalid Expedia provider mode.");
        RuleFor(x => x.ReservationManagementMode).Must(value => ReservationModes.Contains(value)).WithMessage("Invalid Expedia reservation management mode.");
        RuleFor(x => x.ExternalHotelCode).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ApiBaseUrl).MaximumLength(500);
        RuleFor(x => x.CredentialReference).NotEmpty().MaximumLength(300);
        RuleFor(x => x.WebhookSecretReference).MaximumLength(300);
        RuleFor(x => x.RateTransmissionType).Must(value => RateTransmissionTypes.Contains(value)).WithMessage("Invalid Expedia rate transmission type.");
        RuleFor(x => x.BookingPollingIntervalMinutes).InclusiveBetween(5, 60);
        RuleFor(x => x.MaxRequestsPerHour).GreaterThan(0).When(x => x.MaxRequestsPerHour.HasValue);
        RuleFor(x => x.MaxRequestsPerDay).GreaterThan(0).When(x => x.MaxRequestsPerDay.HasValue);
        RuleFor(x => x.AriBatchSizeLimitBytes).InclusiveBetween(10_000, 1_000_000).When(x => x.AriBatchSizeLimitBytes.HasValue);
    }
}

public sealed class ExpediaProductFetchRequestValidator : AbstractValidator<ExpediaProductFetchRequest>
{
    public ExpediaProductFetchRequestValidator()
    {
        RuleFor(x => x.RefreshFromProvider).Equal(true).WithMessage("Expedia product fetch must read from the provider boundary.");
    }
}

public sealed class ExpediaReservationPullRequestValidator : AbstractValidator<ExpediaReservationPullRequest>
{
    public ExpediaReservationPullRequestValidator()
    {
        RuleFor(x => x.FromUtc).NotEmpty();
        RuleFor(x => x.ToUtc).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.ToUtc > x.FromUtc && x.ToUtc - x.FromUtc <= TimeSpan.FromHours(24))
            .WithMessage("Expedia reservation pull window must be greater than zero and no more than 24 hours.");
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class ExpediaReservationConfirmationRequestValidator : AbstractValidator<ExpediaReservationConfirmationRequest>
{
    private static readonly HashSet<string> ConfirmationStatuses = new(StringComparer.OrdinalIgnoreCase) { "Confirmed", "Failed", "Retrying", "NotRequired" };

    public ExpediaReservationConfirmationRequestValidator()
    {
        RuleFor(x => x.ConfirmationStatus).Must(value => ConfirmationStatuses.Contains(value)).WithMessage("Invalid Expedia confirmation status.");
        RuleFor(x => x.ProviderConfirmationNumber).MaximumLength(100);
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class GoMmtConnectionSettingsRequestValidator : AbstractValidator<GoMmtConnectionSettingsRequest>
{
    private static readonly HashSet<string> ProviderModes = new(StringComparer.OrdinalIgnoreCase) { "Manual", "ApiPull", "Webhook", "Hybrid" };
    private static readonly HashSet<string> BrandModes = new(StringComparer.OrdinalIgnoreCase) { "PayloadBrand", "VoucherBrand", "DefaultBrand", "ManualReview" };

    public GoMmtConnectionSettingsRequestValidator()
    {
        RuleFor(x => x.ProviderMode).Must(value => ProviderModes.Contains(value)).WithMessage("Invalid Go-MMT provider mode.");
        RuleFor(x => x.BrandMappingMode).Must(value => BrandModes.Contains(value)).WithMessage("Invalid Go-MMT brand mapping mode.");
        RuleFor(x => x.ExternalHotelCode).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ExternalHotelName).MaximumLength(200);
        RuleFor(x => x.ApiBaseUrl).MaximumLength(500);
        RuleFor(x => x.AccessTokenReference).NotEmpty().MaximumLength(500);
        RuleFor(x => x.WebhookSecretReference).MaximumLength(500);
        RuleFor(x => x.ApprovedApiContractVersion).MaximumLength(100);
        RuleFor(x => x.BookingPollingIntervalMinutes).InclusiveBetween(5, 60);
        RuleFor(x => x.AriBatchSizeLimitBytes).InclusiveBetween(10_000, 1_000_000).When(x => x.AriBatchSizeLimitBytes.HasValue);
        RuleFor(x => x)
            .Must(x => x.EnableMakeMyTrip || x.EnableGoibibo)
            .WithMessage("At least one Go-MMT brand must be enabled.");
    }
}

public sealed class GoMmtTokenValidationRequestValidator : AbstractValidator<GoMmtTokenValidationRequest>
{
    public GoMmtTokenValidationRequestValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class GoMmtProductFetchRequestValidator : AbstractValidator<GoMmtProductFetchRequest>
{
    public GoMmtProductFetchRequestValidator()
    {
        RuleFor(x => x)
            .Must(x => x.IncludeRooms || x.IncludeRatePlans || x.IncludePackages)
            .WithMessage("Select at least one Go-MMT product candidate type.");
    }
}

public sealed class GoMmtBookingPullRequestValidator : AbstractValidator<GoMmtBookingPullRequest>
{
    public GoMmtBookingPullRequestValidator()
    {
        RuleFor(x => x.FromUtc).NotEmpty();
        RuleFor(x => x.ToUtc).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.ToUtc > x.FromUtc && x.ToUtc - x.FromUtc <= TimeSpan.FromHours(24))
            .WithMessage("Go-MMT booking pull window must be greater than zero and no more than 24 hours.");
        RuleFor(x => x.Brand).MaximumLength(50);
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class GoMmtPaymentPullRequestValidator : AbstractValidator<GoMmtPaymentPullRequest>
{
    public GoMmtPaymentPullRequestValidator()
    {
        RuleFor(x => x.ToDate).GreaterThanOrEqualTo(x => x.FromDate);
        RuleFor(x => x.Brand).MaximumLength(50);
        RuleFor(x => x.ExternalReservationId).MaximumLength(150);
    }
}
