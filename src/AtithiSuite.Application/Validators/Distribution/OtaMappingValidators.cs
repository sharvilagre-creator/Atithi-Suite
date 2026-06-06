using AtithiSuite.Application.DTOs.Distribution;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Distribution;

public sealed class OtaRoomMappingBatchRequestValidator : AbstractValidator<OtaRoomMappingBatchRequest>
{
    public OtaRoomMappingBatchRequestValidator()
    {
        RuleFor(x => x.Mappings).NotNull();
        RuleForEach(x => x.Mappings).ChildRules(mapping =>
        {
            mapping.RuleFor(x => x.ExternalRoomTypeCode).NotEmpty().MaximumLength(150);
            mapping.RuleFor(x => x.ExternalRoomTypeName).MaximumLength(250);
            mapping.RuleFor(x => x.ExternalProductCode).MaximumLength(150);
            mapping.RuleFor(x => x.ExternalProductName).MaximumLength(250);
            mapping.RuleFor(x => x.RoomTypeId).NotEmpty();
        });
    }
}

public sealed class OtaRateMappingBatchRequestValidator : AbstractValidator<OtaRateMappingBatchRequest>
{
    private static readonly HashSet<string> PricingModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SellRate", "NetRate", "LowestAvailableRate", "Unknown"
    };

    public OtaRateMappingBatchRequestValidator()
    {
        RuleFor(x => x.Mappings).NotNull();
        RuleForEach(x => x.Mappings).ChildRules(mapping =>
        {
            mapping.RuleFor(x => x.ExternalRoomTypeCode).MaximumLength(150);
            mapping.RuleFor(x => x.ExternalRatePlanCode).NotEmpty().MaximumLength(150);
            mapping.RuleFor(x => x.ExternalRatePlanName).MaximumLength(250);
            mapping.RuleFor(x => x.ExternalProductCode).MaximumLength(150);
            mapping.RuleFor(x => x.ExternalProductName).MaximumLength(250);
            mapping.RuleFor(x => x.ExternalPackageCode).MaximumLength(100);
            mapping.RuleFor(x => x.ExternalPackageName).MaximumLength(200);
            mapping.RuleFor(x => x.ExternalMealPlanCode).MaximumLength(100);
            mapping.RuleFor(x => x.ExternalInclusionCode).MaximumLength(100);
            mapping.RuleFor(x => x.LinkedRateRuleJson).MaximumLength(4000);
            mapping.RuleFor(x => x.RatePlanId).NotEmpty();
            mapping.RuleFor(x => x.PricingMode).Must(value => PricingModes.Contains(value)).WithMessage("Invalid pricing mode.");
        });
    }
}
