using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Validators.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtMappingValidationTests
{
    [Fact]
    public void RoomMapping_RequiresExternalRoomCode()
    {
        var validator = new OtaRoomMappingBatchRequestValidator();

        var result = validator.Validate(new OtaRoomMappingBatchRequest
        {
            Mappings = [new OtaRoomMappingSaveItem { ExternalRoomTypeCode = "", RoomTypeId = Guid.NewGuid() }]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(OtaRoomMappingSaveItem.ExternalRoomTypeCode), StringComparison.Ordinal));
    }

    [Fact]
    public void RateMapping_AcceptsGoMmtPackageMealInclusionAndLinkedRateFields()
    {
        var validator = new OtaRateMappingBatchRequestValidator();

        var result = validator.Validate(new OtaRateMappingBatchRequest
        {
            Mappings =
            [
                new OtaRateMappingSaveItem
                {
                    ExternalRoomTypeCode = "DLX",
                    ExternalRatePlanCode = "BAR",
                    ExternalPackageCode = "DLX-BAR-BF",
                    ExternalMealPlanCode = "BF",
                    ExternalInclusionCode = "BREAKFAST",
                    IsLinkedRate = true,
                    LinkedRateRuleJson = """{"parentRatePlanCode":"BAR","offsetType":"Amount","offset":500}""",
                    RatePlanId = Guid.NewGuid(),
                    PricingMode = "SellRate"
                }
            ]
        });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "SellRate")]
    [InlineData("BAR", "Mystery")]
    public void RateMapping_RejectsMissingRateCodeOrInvalidPricingMode(string externalRatePlanCode, string pricingMode)
    {
        var validator = new OtaRateMappingBatchRequestValidator();

        var result = validator.Validate(new OtaRateMappingBatchRequest
        {
            Mappings =
            [
                new OtaRateMappingSaveItem
                {
                    ExternalRatePlanCode = externalRatePlanCode,
                    RatePlanId = Guid.NewGuid(),
                    PricingMode = pricingMode
                }
            ]
        });

        Assert.False(result.IsValid);
    }
}
