using AtithiSuite.Application.DTOs.Distribution;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Distribution;

public sealed class OtaModificationSettingsRequestValidator : AbstractValidator<OtaModificationSettingsRequest>
{
    public OtaModificationSettingsRequestValidator()
    {
        RuleFor(x => x.ModificationPriceToleranceAmount)
            .GreaterThanOrEqualTo(0)
            .When(x => x.ModificationPriceToleranceAmount.HasValue);

        RuleFor(x => x.ModificationPriceTolerancePercentage)
            .InclusiveBetween(0, 100)
            .When(x => x.ModificationPriceTolerancePercentage.HasValue);

        RuleFor(x => x)
            .Must(x => !x.AutoApplyHighRiskModifications || (!x.RequireApprovalForDateChange && !x.RequireApprovalForRoomTypeChange && !x.RequireApprovalForPriceChange))
            .WithMessage("High-risk auto-apply cannot be enabled while date, room type, or price approval is required.");
    }
}

public sealed class OtaModificationQueryValidator : AbstractValidator<OtaModificationQueryDto>
{
    private static readonly HashSet<string> RiskLevels = new(StringComparer.OrdinalIgnoreCase) { "Low", "Medium", "High", "Critical" };
    private static readonly HashSet<string> ReviewStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Received", "Parsed", "Matched", "Compared", "Validated", "AutoApplied", "NeedsReview",
        "Approved", "Rejected", "Applied", "Failed", "Duplicate", "Ignored"
    };

    public OtaModificationQueryValidator()
    {
        RuleFor(x => x.RiskLevel)
            .Must(value => string.IsNullOrWhiteSpace(value) || RiskLevels.Contains(value))
            .WithMessage("Invalid modification risk level.");

        RuleFor(x => x.ReviewStatus)
            .Must(value => string.IsNullOrWhiteSpace(value) || ReviewStatuses.Contains(value))
            .WithMessage("Invalid modification review status.");

        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class OtaModificationDecisionRequestValidator : AbstractValidator<OtaModificationDecisionRequest>
{
    public OtaModificationDecisionRequestValidator()
    {
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class OtaModificationApplyRequestValidator : AbstractValidator<OtaModificationApplyRequest>
{
    public OtaModificationApplyRequestValidator()
    {
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}
