using AtithiSuite.Application.DTOs.UserSettings;
using AtithiSuite.Application.Validators.UserSettings;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Identity;

public sealed class UserSettingsValidatorTests
{
    [Fact]
    public void Profile_validation_rejects_blank_name_and_external_profile_image()
    {
        var ex = Assert.Throws<UserSettingsValidationException>(() =>
            UserSettingsValidators.ValidateProfile(Guid.NewGuid(), new UpdateUserSettingsProfileRequest
            {
                FullName = " ",
                ProfileImageUrl = "https://example.com/photo.png"
            }));

        Assert.Contains("fullName", ex.Errors.Keys);
        Assert.Contains("profileImageUrl", ex.Errors.Keys);
    }

    [Fact]
    public void Contact_change_validation_normalizes_email_and_mobile_delivery()
    {
        var email = UserSettingsValidators.ValidateContactChange(new RequestContactChangeRequest
        {
            ContactType = "Email",
            NewValue = " Admin@Example.COM "
        });
        var mobile = UserSettingsValidators.ValidateContactChange(new RequestContactChangeRequest
        {
            ContactType = "Mobile",
            NewValue = " +91 98765 43210 ",
            DeliveryChannel = "WhatsApp"
        });

        Assert.Equal("Email", email.ContactType);
        Assert.Equal("admin@example.com", email.PendingValue);
        Assert.Equal("ADMIN@EXAMPLE.COM", email.PendingNormalizedValue);
        Assert.Equal("Email", email.DeliveryChannel);
        Assert.Equal("Mobile", mobile.ContactType);
        Assert.Equal("+919876543210", mobile.PendingValue);
        Assert.Equal("919876543210", mobile.PendingNormalizedValue);
        Assert.Equal("WhatsApp", mobile.DeliveryChannel);
    }

    [Fact]
    public void Preferences_validation_rejects_unauthorized_landing_page()
    {
        var context = new IdentityContextRecord
        {
            User = new IdentityUserRecord
            {
                UserId = Guid.NewGuid(),
                UserType = "Staff",
                FullName = "Front Desk"
            },
            Permissions = [],
            Roles = []
        };

        var ex = Assert.Throws<UserSettingsValidationException>(() =>
            UserSettingsValidators.ValidatePreferences(context.User.UserId, new UpdateUserDisplayPreferenceRequest
            {
                LanguageCode = "en-IN",
                DateFormat = "dd-MM-yyyy",
                TimeFormat = "24-hour",
                Theme = "System",
                DefaultLandingPage = "AdminDashboard"
            }, context));

        Assert.Contains("defaultLandingPage", ex.Errors.Keys);
    }

    [Fact]
    public void Preferences_validation_rejects_invalid_rows_per_page()
    {
        var context = new IdentityContextRecord
        {
            User = new IdentityUserRecord
            {
                UserId = Guid.NewGuid(),
                UserType = "Staff",
                FullName = "Front Desk"
            },
            Permissions = [],
            Roles = []
        };

        var ex = Assert.Throws<UserSettingsValidationException>(() =>
            UserSettingsValidators.ValidatePreferences(context.User.UserId, new UpdateUserDisplayPreferenceRequest
            {
                LanguageCode = "en-IN",
                DateFormat = "dd-MM-yyyy",
                TimeFormat = "24-hour",
                Theme = "System",
                RowsPerPage = 0
            }, context));

        Assert.Contains("rowsPerPage", ex.Errors.Keys);
    }

    [Fact]
    public void Preferences_validation_allows_only_super_admin_default_hotel_selection()
    {
        var hotelId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var context = new IdentityContextRecord
        {
            User = new IdentityUserRecord
            {
                UserId = Guid.NewGuid(),
                UserType = "Staff",
                FullName = "Front Desk"
            },
            Permissions = [],
            Roles = [],
            Hotels =
            [
                new IdentityHotelAccessRecord
                {
                    HotelId = hotelId,
                    HotelName = "Atithi Grand",
                    CanAccessHotel = true,
                    IsPrimaryHotel = true
                }
            ]
        };

        var ex = Assert.Throws<UserSettingsValidationException>(() =>
            UserSettingsValidators.ValidatePreferences(context.User.UserId, new UpdateUserDisplayPreferenceRequest
            {
                LanguageCode = "en-IN",
                DateFormat = "dd-MM-yyyy",
                TimeFormat = "24-hour",
                Theme = "System",
                RowsPerPage = 20,
                DefaultHotelIds = [hotelId]
            }, context));

        Assert.Contains("defaultHotelIds", ex.Errors.Keys);

        context.User.UserType = "SuperAdmin";
        var allowed = UserSettingsValidators.ValidatePreferences(context.User.UserId, new UpdateUserDisplayPreferenceRequest
        {
            LanguageCode = "en-IN",
            DateFormat = "dd-MM-yyyy",
            TimeFormat = "24-hour",
            Theme = "System",
            RowsPerPage = 20,
            DefaultHotelIds = [hotelId]
        }, context);

        Assert.Contains(hotelId.ToString(), allowed.DefaultHotelIdsJson);
    }

    [Fact]
    public void Required_notification_group_keeps_one_channel_enabled()
    {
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
}
