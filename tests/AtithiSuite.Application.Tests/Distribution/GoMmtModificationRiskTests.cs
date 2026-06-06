using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtModificationRiskTests
{
    [Fact]
    public void LowRiskContactUpdateDoesNotAutoApplyWhenPolicyDisabled()
    {
        var service = new OtaModificationRiskService();
        var connection = GoMmtConnection(autoApplyLowRisk: false);

        var decision = service.Classify([Change("Guest", "GuestMobile", "9999999999", "8888888888", "Low")], connection);

        Assert.Equal("Low", decision.RiskLevel);
        Assert.False(decision.CanAutoApply);
        Assert.True(decision.RequiresApproval);
    }

    [Theory]
    [InlineData("Guest", "GuestEmail")]
    [InlineData("Request", "SpecialRequest")]
    public void LowRiskContactAndSpecialRequestUpdatesCanAutoApplyWhenEnabled(string group, string field)
    {
        var service = new OtaModificationRiskService();
        var connection = GoMmtConnection(autoApplyLowRisk: true);

        var decision = service.Classify([Change(group, field, "old", "new", "Low")], connection);

        Assert.Equal("Low", decision.RiskLevel);
        Assert.True(decision.CanAutoApply);
        Assert.False(decision.RequiresApproval);
    }

    [Theory]
    [InlineData("Package", "ExternalPackageCode")]
    [InlineData("Payment", "GoMmtPaymentStatus")]
    [InlineData("GST", "GoMmtInvoiceStatus")]
    public void GoMmtOperationalChangesAreHighRiskAndManual(string group, string field)
    {
        var service = new OtaModificationRiskService();
        var connection = GoMmtConnection(autoApplyLowRisk: true);

        var decision = service.Classify([Change(group, field, "old", "new", "Low")], connection);

        Assert.Equal("High", decision.RiskLevel);
        Assert.False(decision.CanAutoApply);
        Assert.True(decision.RequiresApproval);
    }

    [Fact]
    public void CheckedInLifecycleChangeIsCriticalAndManual()
    {
        var service = new OtaModificationRiskService();
        var connection = GoMmtConnection(autoApplyLowRisk: true);

        var decision = service.Classify([Change("Lifecycle", "BookingStatus", "Confirmed", "CheckedIn", "Low")], connection);

        Assert.Equal("Critical", decision.RiskLevel);
        Assert.False(decision.CanAutoApply);
        Assert.True(decision.RequiresApproval);
    }

    private static OtaHotelConnectionRecord GoMmtConnection(bool autoApplyLowRisk) => new()
    {
        OtaConnectionId = Guid.NewGuid(),
        HotelId = Guid.NewGuid(),
        OtaChannelId = 4,
        ChannelCode = "GO_MMT",
        ChannelName = "MakeMyTrip / Goibibo",
        Status = "Active",
        AutoApplyLowRiskModifications = autoApplyLowRisk,
        AutoApplyMediumRiskModifications = false,
        AutoApplyHighRiskModifications = true
    };

    private static OtaModificationChangeDto Change(string group, string field, string oldValue, string newValue, string severity) => new()
    {
        ChangeGroup = group,
        FieldName = field,
        OldValue = oldValue,
        NewValue = newValue,
        ChangeSeverity = severity
    };
}
