using AtithiSuite.Application.DTOs.Distribution;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Distribution;

public sealed class OtaAriSettingsRequestValidator : AbstractValidator<OtaAriSettingsRequest>
{
    private static readonly string[] RateModes = ["SellRate", "NetRate", "LowestAvailableRate"];
    private static readonly string[] RestrictionModes = ["ProviderSupportedOnly", "FullPmsRules"];

    public OtaAriSettingsRequestValidator()
    {
        RuleFor(x => x.SyncDelaySeconds).InclusiveBetween(0, 300);
        RuleFor(x => x.SyncHorizonDays).InclusiveBetween(1, 365);
        RuleFor(x => x.RetryMaxAttempts).InclusiveBetween(1, 10);
        RuleFor(x => x.FullRefreshSchedule).MaximumLength(100);
        RuleFor(x => x.RateSyncMode).Must(value => RateModes.Contains(value, StringComparer.OrdinalIgnoreCase)).WithMessage("Invalid ARI rate sync mode.");
        RuleFor(x => x.RestrictionSyncMode).Must(value => RestrictionModes.Contains(value, StringComparer.OrdinalIgnoreCase)).WithMessage("Invalid ARI restriction sync mode.");
    }
}

public sealed class OtaAriFullRefreshRequestValidator : AbstractValidator<OtaAriFullRefreshRequest>
{
    private static readonly string[] SyncTypes = ["Availability", "Rate", "Restriction", "ARI"];

    public OtaAriFullRefreshRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.SyncTypes).NotEmpty();
        RuleForEach(x => x.SyncTypes).Must(value => SyncTypes.Contains(value, StringComparer.OrdinalIgnoreCase)).WithMessage("Invalid ARI sync type.");
        RuleFor(x => x.FromDate).NotEmpty();
        RuleFor(x => x.ToDate).NotEmpty();
        RuleFor(x => x).Must(x => x.FromDate <= x.ToDate).WithMessage("From date must be before or equal to to date.");
        RuleFor(x => x).Must(x => x.ToDate.DayNumber - x.FromDate.DayNumber <= 365).WithMessage("Full refresh range cannot exceed 365 days.");
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class OtaAriRetryRequestValidator : AbstractValidator<OtaAriRetryRequest>
{
    public OtaAriRetryRequestValidator() => RuleFor(x => x.Reason).MaximumLength(500);
}

public sealed class OtaAriValidationResolutionRequestValidator : AbstractValidator<OtaAriValidationResolutionRequest>
{
    private static readonly string[] Statuses = ["Open", "Resolved", "Ignored"];

    public OtaAriValidationResolutionRequestValidator()
    {
        RuleFor(x => x.ResolutionStatus).Must(value => Statuses.Contains(value, StringComparer.OrdinalIgnoreCase)).WithMessage("Invalid ARI validation resolution status.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class OtaAriMatrixQueryDtoValidator : AbstractValidator<OtaAriMatrixQueryDto>
{
    public OtaAriMatrixQueryDtoValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.ConnectionId).NotEmpty();
        RuleFor(x => x.FromDate).NotEmpty();
        RuleFor(x => x.ToDate).NotEmpty();
        RuleFor(x => x).Must(x => x.FromDate <= x.ToDate).WithMessage("From date must be before or equal to to date.");
        RuleFor(x => x).Must(x => x.ToDate.DayNumber - x.FromDate.DayNumber <= 365).WithMessage("ARI matrix range cannot exceed 365 days.");
    }
}
