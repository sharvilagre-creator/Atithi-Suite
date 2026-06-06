using AtithiSuite.Application.DTOs.Distribution;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Distribution;

public sealed class OtaNeedsReviewResolutionRequestValidator : AbstractValidator<OtaNeedsReviewResolutionRequest>
{
    private static readonly HashSet<string> Actions = new(StringComparer.OrdinalIgnoreCase)
    {
        "MapAndRetry", "Retry", "LinkBooking", "CreateManualBooking", "Ignore", "MarkResolved"
    };

    public OtaNeedsReviewResolutionRequestValidator()
    {
        RuleFor(x => x.ResolutionAction).Must(value => Actions.Contains(value)).WithMessage("Invalid NeedsReview resolution action.");
        RuleFor(x => x.BookingId).NotEmpty().When(x => x.ResolutionAction.Equals("LinkBooking", StringComparison.OrdinalIgnoreCase));
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}

public sealed class OtaErrorResolutionRequestValidator : AbstractValidator<OtaErrorResolutionRequest>
{
    public OtaErrorResolutionRequestValidator()
    {
        RuleFor(x => x.ResolutionAction).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}
