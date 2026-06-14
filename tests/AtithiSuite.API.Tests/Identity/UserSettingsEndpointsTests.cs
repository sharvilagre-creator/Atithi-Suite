using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Identity;

public sealed class UserSettingsEndpointsTests
{
    [Fact]
    public void Controller_requires_authentication_and_exposes_overview_route()
    {
        var source = ControllerSource();

        Assert.Contains("[Authorize]", source);
        Assert.Contains("[Route(\"api/v1/user-settings\")]", source);
        Assert.Contains("[HttpGet]", source);
        Assert.Contains("GetOverview", source);
        Assert.Contains("typeof(UserSettingsOverviewDto)", source);
        Assert.Contains("StatusCodes.Status401Unauthorized", source);
        Assert.Contains("CurrentUserId()", source);
    }

    [Fact]
    public void Profile_and_contact_change_endpoints_have_validation_conflict_and_cancel_paths()
    {
        var source = ControllerSource();

        Assert.Contains("[HttpPut(\"profile\")]", source);
        Assert.Contains("[HttpPost(\"contact-changes\")]", source);
        Assert.Contains("[HttpDelete(\"contact-changes/{verificationId:guid}\")]", source);
        Assert.Contains("[HttpPost(\"contact-changes/{verificationId:guid}/verify\")]", source);
        Assert.Contains("StatusCodes.Status400BadRequest", source);
        Assert.Contains("StatusCodes.Status409Conflict", source);
        Assert.Contains("StatusCodes.Status404NotFound", source);
        Assert.Contains("Request.Headers.UserAgent", source);
        Assert.Contains("HttpContext.Connection.RemoteIpAddress", source);
    }

    [Fact]
    public void Security_preferences_notifications_activity_and_sessions_routes_are_self_scoped()
    {
        var source = ControllerSource();

        string[] routes =
        [
            "[HttpGet(\"security\")]",
            "[HttpGet(\"preferences\")]",
            "[HttpPut(\"preferences\")]",
            "[HttpGet(\"notification-preferences\")]",
            "[HttpPut(\"notification-preferences/{groupCode}\")]",
            "[HttpGet(\"activity/login-history\")]",
            "[HttpGet(\"activity/sessions\")]",
            "[HttpPost(\"activity/sessions/{sessionId:guid}/revoke\")]"
        ];

        foreach (var route in routes)
        {
            Assert.Contains(route, source);
        }

        Assert.Contains("CurrentSessionId()", source);
        Assert.Contains("X-Session-Id", source);
        Assert.DoesNotContain("{userId", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("users/{", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Controller_maps_user_settings_errors_to_documented_status_codes()
    {
        var source = ControllerSource();

        Assert.Contains("UserSettingsValidationException", source);
        Assert.Contains("UserSettingsNotFoundException", source);
        Assert.Contains("UserSettingsConflictException", source);
        Assert.Contains("UserSettingsForbiddenException", source);
        Assert.Contains("StatusCodes.Status403Forbidden", source);
        Assert.Contains("UserSettings.Validation", source);
        Assert.Contains("UserSettings.Conflict", source);
        Assert.Contains("UserSettings.Persistence", source);
    }

    private static string ControllerSource() =>
        UserSettingsTestData.ReadSource("src", "AtithiSuite.API", "Controllers", "UserSettingsController.cs");
}
