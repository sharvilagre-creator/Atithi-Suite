using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaModificationRiskServiceTests
{
    private readonly OtaModificationRiskService _service = new();

    [Theory]
    [InlineData("Low", true)]
    [InlineData("Medium", false)]
    [InlineData("High", false)]
    [InlineData("Critical", false)]
    public void Classify_UsesHighestSeverityAndPolicy(string severity, bool expectedAutoApply)
    {
        var connection = new OtaHotelConnectionRecord
        {
            AutoApplyLowRiskModifications = true,
            AutoApplyMediumRiskModifications = false,
            AutoApplyHighRiskModifications = true,
            RequireApprovalForDateChange = true,
            RequireApprovalForRoomTypeChange = true,
            RequireApprovalForPriceChange = true
        };

        var result = _service.Classify([Change(severity, severity == "High" ? "Stay" : "Guest")], connection);

        Assert.Equal(severity, result.RiskLevel);
        Assert.Equal(expectedAutoApply, result.CanAutoApply);
        Assert.Equal(!expectedAutoApply, result.RequiresApproval);
    }

    [Fact]
    public void Classify_BlocksAutoApplyForRoomAndPriceApprovalFlags()
    {
        var connection = new OtaHotelConnectionRecord
        {
            AutoApplyHighRiskModifications = true,
            RequireApprovalForRoomTypeChange = true,
            RequireApprovalForPriceChange = true
        };

        var room = _service.Classify([Change("High", "Room")], connection);
        var price = _service.Classify([Change("High", "Price")], connection);

        Assert.False(room.CanAutoApply);
        Assert.False(price.CanAutoApply);
    }

    private static OtaModificationChangeDto Change(string severity, string group) => new()
    {
        ChangeGroup = group,
        FieldName = $"{group}Field",
        ChangeSeverity = severity,
        ApplyStatus = "Pending"
    };
}
