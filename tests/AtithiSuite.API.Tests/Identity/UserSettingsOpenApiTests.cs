using System.Text.RegularExpressions;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Identity;

public sealed class UserSettingsOpenApiTests
{
    [Fact]
    public void Overview_profile_and_security_endpoints_publish_response_and_auth_metadata()
    {
        var source = ControllerSource();

        Assert.Contains("[Produces(\"application/json\")]", source);
        Assert.Contains("[Authorize]", source);
        Assert.Contains("typeof(UserSettingsOverviewDto)", source);
        Assert.Contains("typeof(UserSettingsProfileDto)", source);
        Assert.Contains("typeof(ContactChangeRequestResponse)", source);
        Assert.Contains("typeof(VerifyContactChangeResponse)", source);
        Assert.Contains("typeof(UserSettingsSecurityDto)", source);
        Assert.Contains("typeof(UserSettingsErrorResponse)", source);
        Assert.Contains("StatusCodes.Status401Unauthorized", source);
    }

    [Fact]
    public void Preference_notification_activity_and_session_schemas_are_exposed()
    {
        var source = ControllerSource();
        var dtoSource = UserSettingsTestData.ReadSource("src", "AtithiSuite.Application", "DTOs", "UserSettings", "UserSettingsDtos.cs");

        Assert.Contains("typeof(UserDisplayPreferenceDto)", source);
        Assert.Contains("typeof(IReadOnlyList<UserSettingsNotificationGroupDto>)", source);
        Assert.Contains("typeof(UserSettingsNotificationGroupDto)", source);
        Assert.Contains("typeof(PagedResponse<UserSettingsLoginActivityDto>)", source);
        Assert.Contains("typeof(PagedResponse<UserSettingsSessionDto>)", source);
        Assert.Contains("UserSettingsLandingPageOptionDto", dtoSource);
        Assert.Contains("RowsPerPage", dtoSource);
        Assert.Contains("DefaultHotelIds", dtoSource);
        Assert.Contains("UserSettingsHotelOptionDto", dtoSource);
        Assert.Contains("UpdateNotificationPreferenceGroupRequest", dtoSource);
        Assert.Contains("isMfaEnabled", ToJsonNameShape(dtoSource));
    }

    [Fact]
    public void Error_responses_cover_validation_not_found_conflict_for_mobile_clients()
    {
        var source = ControllerSource();

        Assert.Contains("StatusCodes.Status400BadRequest", source);
        Assert.Contains("StatusCodes.Status404NotFound", source);
        Assert.Contains("StatusCodes.Status409Conflict", source);
        Assert.Contains("StatusCodes.Status403Forbidden", source);
        Assert.Contains("Error = message", source);
        Assert.Contains("Errors = validation.Errors", source);
    }

    [Fact]
    public void All_user_settings_routes_are_mobile_safe_kebab_case_without_user_id_parameters()
    {
        var source = ControllerSource();
        var routeMatches = Regex.Matches(source, @"\[Http(?:Get|Post|Put|Delete)\(""([^""]*)""\)\]");

        Assert.NotEmpty(routeMatches);
        foreach (Match match in routeMatches)
        {
            var route = match.Groups[1].Value;
            Assert.DoesNotContain(" ", route);
            Assert.DoesNotContain("{userId", route, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("_", route);
            Assert.DoesNotContain("//", route);
        }
    }

    [Fact]
    public void Openapi_contract_reviews_all_user_settings_endpoints()
    {
        var source = ControllerSource();
        var documentedRoutes = new[]
        {
            "GetOverview",
            "UpdateProfile",
            "RequestContactChange",
            "CancelContactChange",
            "VerifyContactChange",
            "GetSecurity",
            "GetPreferences",
            "SavePreferences",
            "GetNotificationPreferences",
            "SaveNotificationPreferenceGroup",
            "GetLoginHistory",
            "GetSessions",
            "RevokeSession"
        };

        foreach (var action in documentedRoutes)
        {
            Assert.Contains(action, source);
        }
    }

    private static string ControllerSource() =>
        UserSettingsTestData.ReadSource("src", "AtithiSuite.API", "Controllers", "UserSettingsController.cs");

    private static string ToJsonNameShape(string source) =>
        Regex.Replace(source, @"public\s+[\w?<>,\s]+\s+(\w+)\s*\{", match =>
        {
            var name = match.Groups[1].Value;
            return char.ToLowerInvariant(name[0]) + name[1..];
        });
}
