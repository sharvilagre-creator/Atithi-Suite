using AtithiSuite.Application.DTOs.Distribution;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Distribution;

public sealed class OtaAriSyncRequestValidator : AbstractValidator<OtaAriSyncRequest>
{
    private static readonly HashSet<string> SyncTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Availability", "Rate", "Restriction", "FullAri"
    };

    public OtaAriSyncRequestValidator()
    {
        RuleFor(x => x.SyncTypes).NotEmpty();
        RuleForEach(x => x.SyncTypes).Must(value => SyncTypes.Contains(value)).WithMessage("Invalid OTA sync type.");
        RuleFor(x => x.FromDate).NotEmpty();
        RuleFor(x => x.ToDate).NotEmpty();
        RuleFor(x => x).Must(x => x.FromDate <= x.ToDate).WithMessage("From date must be before or equal to to date.");
        RuleFor(x => x).Must(x => x.ToDate.DayNumber - x.FromDate.DayNumber <= 365).WithMessage("ARI sync range cannot exceed 365 days.");
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
