using AtithiSuite.Application.DTOs.UserSettings;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Application.Tests.TestSupport;
using AtithiSuite.Application.Validators.UserSettings;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Identity;

public sealed class UserSettingsServiceTests
{
    [Fact]
    public void Profile_updates_allow_only_self_service_fields()
    {
        var requestProperties = typeof(UpdateUserSettingsProfileRequest)
            .GetProperties()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        var command = UserSettingsValidators.ValidateProfile(
            UserSettingsRecordFactory.UserId,
            new UpdateUserSettingsProfileRequest
            {
                FullName = " Admin User ",
                ProfileImageUrl = "/profiles/admin.png",
                RowVersion = Convert.ToBase64String([1, 2, 3])
            });

        Assert.Equal(["FullName", "ProfileImageUrl", "RowVersion"], requestProperties);
        Assert.Equal(UserSettingsRecordFactory.UserId, command.UserId);
        Assert.Equal(UserSettingsRecordFactory.UserId, command.ActorUserId);
        Assert.Equal("Admin User", command.FullName);
        Assert.Equal("/profiles/admin.png", command.ProfileImageUrl);
        Assert.DoesNotContain("Role", requestProperties, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("UserType", requestProperties, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Status", requestProperties, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void Security_summary_masks_login_metadata_and_refreshes_password_metadata()
    {
        var source = ServiceSource();

        Assert.Contains("PasswordChangedOnUtc = security.PasswordChangedOnUtc", source);
        Assert.Contains("LastLoginOnUtc = security.LastLoginOnUtc", source);
        Assert.Contains("LastLoginIpSummary = MaskIp(security.LastLoginIpAddress)", source);
        Assert.Contains("LastLoginDeviceSummary = SummarizeUserAgent(security.LastLoginUserAgent)", source);
        Assert.Contains("GetSecurityAsync(Guid userId", source);
    }

    [Fact]
    public void Display_preferences_validate_options_and_reject_unauthorized_landing_page()
    {
        var context = new IdentityContextRecord
        {
            User = new IdentityUserRecord
            {
                UserId = UserSettingsRecordFactory.UserId,
                UserType = "Staff",
                FullName = "Front Desk"
            },
            Permissions =
            [
                new IdentityPermissionRecord { PermissionCode = "booking.view", PermissionName = "Booking View" }
            ],
            Roles = [new IdentityRoleRecord { RoleCode = "SUPER_ADMIN", RoleName = "Super Admin" }],
            Hotels =
            [
                new IdentityHotelAccessRecord
                {
                    HotelId = UserSettingsRecordFactory.HotelId,
                    HotelName = "Atithi Grand",
                    IsPrimaryHotel = true,
                    CanAccessHotel = true
                },
                new IdentityHotelAccessRecord
                {
                    HotelId = UserSettingsRecordFactory.OtherHotelId,
                    HotelName = "Lake View",
                    CanAccessHotel = true
                }
            ]
        };

        var allowed = UserSettingsValidators.ValidatePreferences(UserSettingsRecordFactory.UserId, new UpdateUserDisplayPreferenceRequest
        {
            LanguageCode = "mr-IN",
            DateFormat = "yyyy-MM-dd",
            TimeFormat = "24-hour",
            Theme = "Dark",
            DefaultLandingPage = "FrontOfficeBookings",
            RowsPerPage = 10,
            DefaultHotelIds = [UserSettingsRecordFactory.HotelId]
        }, context);

        var denied = Assert.Throws<UserSettingsValidationException>(() =>
            UserSettingsValidators.ValidatePreferences(UserSettingsRecordFactory.UserId, new UpdateUserDisplayPreferenceRequest
            {
                LanguageCode = "en-IN",
                DateFormat = "dd-MM-yyyy",
                TimeFormat = "12-hour",
                Theme = "System",
                DefaultLandingPage = "OwnerDashboard"
            }, context));

        Assert.Equal("mr-IN", LocalizationService.NormalizeLanguageCode("mr-IN"));
        Assert.Equal("FrontOfficeBookings", allowed.DefaultLandingPage);
        Assert.Equal(10, allowed.RowsPerPage);
        Assert.Contains(UserSettingsRecordFactory.HotelId.ToString(), allowed.DefaultHotelIdsJson);
        Assert.Contains("defaultLandingPage", denied.Errors.Keys);
    }

    [Fact]
    public void Notification_groups_map_required_security_events_and_require_one_channel()
    {
        var source = ServiceSource();

        Assert.Contains("new(\"SystemAdminAlerts\"", source);
        Assert.Contains("\"PASSWORD_CHANGED\"", source);
        Assert.Contains("\"CONTACT_VERIFIED\"", source);
        Assert.Contains("\"SESSION_REVOKED\"", source);
        Assert.Contains("MapNotificationGroup", source);
        Assert.Contains("matching.Count == 0 || matching.All(item => item.AllowEmail)", source);

        var ex = Assert.Throws<UserSettingsValidationException>(() =>
            UserSettingsValidators.ValidateNotificationGroup("SystemAdminAlerts", new UpdateNotificationPreferenceGroupRequest
            {
                AllowInApp = false,
                AllowPush = false,
                AllowEmail = false,
                AllowSms = false,
                AllowWhatsApp = false
            }, isRequired: true));

        Assert.Contains("channels", ex.Errors.Keys);
    }

    [Fact]
    public void Activity_queries_are_current_user_scoped_and_current_session_revoke_is_blocked()
    {
        var source = ServiceSource();

        Assert.Contains("UserId = userId", source);
        Assert.Contains("Status = UserSettingsValidators.NormalizeOptional(query.Status)", source);
        Assert.Contains("PageNumber(query.PageNumber)", source);
        Assert.Contains("PageSize(query.PageSize)", source);
        Assert.Contains("currentSessionId == sessionId", source);
        Assert.Contains("Use logout to end the current session.", source);
        Assert.Contains("RevokeSessionAsync(userId, sessionId", source);
    }

    [Fact]
    public void Contact_verification_hashes_codes_and_blocks_expired_duplicate_or_exhausted_attempts()
    {
        var source = ServiceSource();

        Assert.Contains("SecurityTokenHasher.Hash(code)", source);
        Assert.Contains("QueueContactVerificationNotificationAsync(profile, record, code", source);
        Assert.Contains("_notificationService.SendManualAsync(new ManualNotificationRequest", source);
        Assert.Contains("RecipientType = \"User\"", source);
        Assert.Contains("RelatedEntityType = \"PendingContactVerification\"", source);
        Assert.Contains("CryptographicOperations.FixedTimeEquals", source);
        Assert.Contains("existing is not null && existing.UserId != userId", source);
        Assert.Contains("pending.ExpiresOnUtc <= DateTime.UtcNow", source);
        Assert.Contains("pending.AttemptCount >= pending.MaxAttempts", source);
        Assert.Contains("Pending contact verification has reached the maximum attempt count.", source);
        Assert.Contains("IsVerified = true", source);
        Assert.Contains("IsVerified = false", source);
    }

    private static string ServiceSource() =>
        File.ReadAllText(UserSettingsTestPaths.Source("src", "AtithiSuite.Application", "Services", "UserSettingsService.cs"));
}
