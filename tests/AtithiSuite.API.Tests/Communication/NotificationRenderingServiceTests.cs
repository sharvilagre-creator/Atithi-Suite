using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationRenderingServiceTests
{
    private readonly NotificationRenderingService _service = new();

    [Fact]
    public void RenderPreview_ReplacesKnownVariables_AndReportsMissingValues()
    {
        var template = Template("Hello {{GuestName}}", "Booking {{BookingNumber}} for {{MissingValue}}");

        var result = _service.RenderPreview(template, new Dictionary<string, string?>
        {
            ["GuestName"] = "Raj",
            ["BookingNumber"] = "BK-2026-000101"
        });

        Assert.Equal("Hello Raj", result.Subject);
        Assert.Equal("Booking BK-2026-000101 for ", result.Body);
        Assert.Contains("MissingValue", result.MissingVariables);
        Assert.Contains(result.Warnings, item => item.Contains("MissingValue", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void RenderProduction_Throws_WhenRequiredVariableIsMissing()
    {
        var template = Template("Booking {{BookingNumber}}", "Dear {{GuestName}}");

        var ex = Assert.Throws<NotificationRenderingException>(() =>
            _service.RenderProduction(template, new Dictionary<string, string?> { ["BookingNumber"] = "BK-2026-000101" }));

        Assert.Contains("GuestName", ex.Message);
    }

    [Fact]
    public void RenderProduction_ResolvesVariables_CaseInsensitively()
    {
        var template = Template("Booking {{BookingNumber}}", "Dear {{GuestName}}");

        var result = _service.RenderProduction(template, new Dictionary<string, string?>
        {
            ["bookingnumber"] = "BK-2026-000101",
            ["guestname"] = "Asha"
        });

        Assert.Equal("Booking BK-2026-000101", result.Subject);
        Assert.Equal("Dear Asha", result.Body);
    }

    private static NotificationTemplateRecord Template(string? subject, string body) => new()
    {
        Id = Guid.NewGuid(),
        TemplateCode = "BOOKING_CONFIRMED",
        TemplateName = "Booking Confirmation",
        TemplateType = "BookingConfirmation",
        Channel = "Email",
        SubjectTemplate = subject,
        BodyTemplate = body,
        Status = "Active"
    };
}
