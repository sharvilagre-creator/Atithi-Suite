using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Validators.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaMappingValidationTests
{
    [Fact]
    public void RoomMappingValidator_RequiresExpediaRoomIdAndPmsRoomType()
    {
        var validator = new OtaRoomMappingBatchRequestValidator();

        var result = validator.Validate(new OtaRoomMappingBatchRequest
        {
            Mappings =
            [
                new()
                {
                    ExternalRoomTypeCode = "",
                    ExternalProductCode = "EXP100-DLX",
                    RoomTypeId = Guid.Empty,
                    IsActive = true
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName.Contains("ExternalRoomTypeCode", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.PropertyName.Contains("RoomTypeId", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void RateMappingValidator_RequiresExpediaRatePlanAndValidRateTransmission()
    {
        var validator = new OtaRateMappingBatchRequestValidator();

        var result = validator.Validate(new OtaRateMappingBatchRequest
        {
            Mappings =
            [
                new()
                {
                    ExternalRoomTypeCode = "DLX",
                    ExternalRatePlanCode = "",
                    ExternalProductCode = "EXP100-DLX-BAR",
                    RatePlanId = Guid.Empty,
                    PricingMode = "BadMode",
                    IsActive = true
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName.Contains("ExternalRatePlanCode", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.PropertyName.Contains("RatePlanId", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.ErrorMessage.Contains("pricing", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void RateMappingValidator_AllowsOneRatePlanPerRoomHierarchyAndLowestAvailableRate()
    {
        var validator = new OtaRateMappingBatchRequestValidator();
        var ratePlanId = Guid.NewGuid();

        var result = validator.Validate(new OtaRateMappingBatchRequest
        {
            Mappings =
            [
                new()
                {
                    ExternalRoomTypeCode = "DLX",
                    ExternalRatePlanCode = "BAR",
                    ExternalProductCode = "EXP100-DLX-BAR",
                    RatePlanId = ratePlanId,
                    PricingMode = "LowestAvailableRate",
                    IsActive = true
                },
                new()
                {
                    ExternalRoomTypeCode = "STD",
                    ExternalRatePlanCode = "BAR",
                    ExternalProductCode = "EXP100-STD-BAR",
                    RatePlanId = ratePlanId,
                    PricingMode = "NetRate",
                    IsActive = true
                }
            ]
        });

        Assert.True(result.IsValid);
    }
}
