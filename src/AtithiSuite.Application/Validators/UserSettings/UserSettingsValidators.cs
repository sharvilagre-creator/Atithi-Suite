using System.Text.Json;
using System.Text.RegularExpressions;
using AtithiSuite.Application.DTOs.UserSettings;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Validators.UserSettings;

public static partial class UserSettingsValidators
{
    private static readonly HashSet<string> DateFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "dd-MM-yyyy",
        "yyyy-MM-dd",
        "dd/MM/yyyy"
    };

    private static readonly HashSet<string> TimeFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "12-hour",
        "24-hour"
    };

    private static readonly HashSet<string> Themes = new(StringComparer.OrdinalIgnoreCase)
    {
        "System",
        "Light",
        "Dark"
    };

    private static readonly HashSet<string> ContactTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Email",
        "Mobile"
    };

    private static readonly HashSet<string> DeliveryChannels = new(StringComparer.OrdinalIgnoreCase)
    {
        "Email",
        "SMS",
        "WhatsApp"
    };

    public static readonly IReadOnlyList<LandingPageDefinition> LandingPages =
    [
        new("AdminDashboard", "Admin dashboard", "/admin/dashboard", ["report.view"], ["SUPER_ADMIN", "HOTEL_ADMIN", "GENERAL_MANAGER", "OWNER"]),
        new("FrontOfficeBookings", "Front office bookings", "/admin/front-office/bookings", ["booking.view"], []),
        new("HousekeepingDashboard", "Housekeeping dashboard", "/admin/housekeeping-maintenance/dashboard", ["housekeeping.task.assign", "housekeeping.task.inspect", "housekeeping.task.fail-inspection"], []),
        new("HousekeepingTasks", "Housekeeping tasks", "/admin/housekeeping-maintenance/tasks", ["housekeeping.task.view", "housekeeping.task.update"], ["HOUSEKEEPING_STAFF", "HOUSEKEEPING_SUPERVISOR"]),
        new("ReportsManagement", "Management reports", "/admin/dashboards/management", ["report.view"], ["SUPER_ADMIN", "HOTEL_ADMIN", "GENERAL_MANAGER", "OWNER"]),
        new("OwnerDashboard", "Owner dashboard", "/owner/dashboard", [], ["OWNER"]),
        new("OwnerHotelDashboard", "Owner hotel dashboard", "/owner/hotel-dashboard", [], ["OWNER"])
    ];

    public static UserSettingsProfileUpdateCommand ValidateProfile(Guid userId, UpdateUserSettingsProfileRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var fullName = NormalizeRequired(request.FullName);

        if (string.IsNullOrWhiteSpace(fullName))
        {
            errors["fullName"] = ["Full name is required."];
        }
        else if (fullName.Length > 150)
        {
            errors["fullName"] = ["Full name must be 150 characters or fewer."];
        }

        var profileImageUrl = NormalizeOptional(request.ProfileImageUrl);
        if (profileImageUrl is not null && (!profileImageUrl.StartsWith("/", StringComparison.Ordinal) || profileImageUrl.Contains("..", StringComparison.Ordinal)))
        {
            errors["profileImageUrl"] = ["Profile image must be an internal file reference."];
        }

        var rowVersion = DecodeRowVersion(request.RowVersion, errors, "rowVersion");
        ThrowIfInvalid(errors);

        return new UserSettingsProfileUpdateCommand
        {
            UserId = userId,
            FullName = fullName,
            ProfileImageUrl = profileImageUrl,
            RowVersion = rowVersion,
            ActorUserId = userId
        };
    }

    public static NormalizedContactChange ValidateContactChange(RequestContactChangeRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var contactType = NormalizeChoice(request.ContactType, ContactTypes, "contactType", "Contact type must be Email or Mobile.", errors);
        var newValue = NormalizeRequired(request.NewValue);
        var deliveryChannel = NormalizeOptional(request.DeliveryChannel);

        if (string.IsNullOrWhiteSpace(newValue))
        {
            errors["newValue"] = ["New contact value is required."];
        }

        if (contactType.Equals("Email", StringComparison.OrdinalIgnoreCase))
        {
            newValue = newValue.ToLowerInvariant();
            if (!EmailRegex().IsMatch(newValue))
            {
                errors["newValue"] = ["Enter a valid email address."];
            }

            deliveryChannel ??= "Email";
            if (!deliveryChannel.Equals("Email", StringComparison.OrdinalIgnoreCase))
            {
                errors["deliveryChannel"] = ["Email contact changes must use Email delivery."];
            }
        }
        else if (contactType.Equals("Mobile", StringComparison.OrdinalIgnoreCase))
        {
            newValue = NormalizeMobile(newValue);
            if (!MobileRegex().IsMatch(newValue))
            {
                errors["newValue"] = ["Enter a valid mobile number with 10 to 15 digits."];
            }

            deliveryChannel ??= "SMS";
            if (!deliveryChannel.Equals("SMS", StringComparison.OrdinalIgnoreCase) &&
                !deliveryChannel.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
            {
                errors["deliveryChannel"] = ["Mobile contact changes must use SMS or WhatsApp delivery."];
            }
        }

        if (deliveryChannel is not null)
        {
            deliveryChannel = NormalizeChoice(deliveryChannel, DeliveryChannels, "deliveryChannel", "Delivery channel is invalid.", errors);
        }

        ThrowIfInvalid(errors);

        return new NormalizedContactChange(
            NormalizeContactType(contactType),
            newValue,
            contactType.Equals("Email", StringComparison.OrdinalIgnoreCase) ? newValue.ToUpperInvariant() : DigitsOnly(newValue),
            NormalizeDeliveryChannel(deliveryChannel ?? (contactType.Equals("Email", StringComparison.OrdinalIgnoreCase) ? "Email" : "SMS")));
    }

    public static string ValidateVerificationCode(string code)
    {
        var normalized = NormalizeRequired(code);
        if (!VerificationCodeRegex().IsMatch(normalized))
        {
            throw UserSettingsValidationException.For("code", "Verification code must be 6 digits.");
        }

        return normalized;
    }

    public static UserDisplayPreferenceSaveCommand ValidatePreferences(
        Guid userId,
        UpdateUserDisplayPreferenceRequest request,
        IdentityContextRecord context)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var languageCode = LocalizationService.NormalizeLanguageCode(request.LanguageCode);
        if (!languageCode.Equals(LocalizationService.DefaultLanguageCode, StringComparison.OrdinalIgnoreCase) &&
            !languageCode.Equals(LocalizationService.MarathiLanguageCode, StringComparison.OrdinalIgnoreCase))
        {
            errors["languageCode"] = ["Language must be en-IN or mr-IN."];
        }

        var dateFormat = NormalizeChoice(request.DateFormat, DateFormats, "dateFormat", "Date format is invalid.", errors);
        var timeFormat = NormalizeChoice(request.TimeFormat, TimeFormats, "timeFormat", "Time format is invalid.", errors);
        var theme = NormalizeChoice(request.Theme, Themes, "theme", "Theme is invalid.", errors);
        var landingPage = NormalizeOptional(request.DefaultLandingPage);
        var rowsPerPage = request.RowsPerPage;
        if (rowsPerPage < 1 || rowsPerPage > 100)
        {
            errors["rowsPerPage"] = ["Rows per page must be between 1 and 100."];
            rowsPerPage = 20;
        }

        var defaultHotelIds = NormalizeDefaultHotelIds(request.DefaultHotelIds);
        var allowedHotelIds = AllowedHotelOptions(context)
            .Select(option => option.HotelId)
            .ToHashSet();
        if (defaultHotelIds.Count > 0 && !CanConfigureDefaultHotels(context))
        {
            errors["defaultHotelIds"] = ["Default hotels can be changed only by super admin users."];
        }
        else if (defaultHotelIds.Any(hotelId => !allowedHotelIds.Contains(hotelId)))
        {
            errors["defaultHotelIds"] = ["Default hotels must be selected from assigned hotels."];
        }

        if (landingPage is not null && AllowedLandingPages(context).All(option => !option.Key.Equals(landingPage, StringComparison.OrdinalIgnoreCase)))
        {
            errors["defaultLandingPage"] = ["Default landing page is not available for this user."];
        }

        var rowVersion = DecodeRowVersion(request.RowVersion, errors, "rowVersion");
        ThrowIfInvalid(errors);

        return new UserDisplayPreferenceSaveCommand
        {
            UserId = userId,
            DateFormat = dateFormat,
            TimeFormat = timeFormat,
            Theme = NormalizeTheme(theme),
            DefaultLandingPage = landingPage is null ? null : LandingPages.First(option => option.Key.Equals(landingPage, StringComparison.OrdinalIgnoreCase)).Key,
            RowsPerPage = rowsPerPage,
            DefaultHotelIdsJson = defaultHotelIds.Count > 0 ? JsonSerializer.Serialize(defaultHotelIds) : null,
            RowVersion = rowVersion,
            ActorUserId = userId
        };
    }

    public static bool CanConfigureDefaultHotels(IdentityContextRecord context) =>
        context.User.UserType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
        context.Roles.Any(role => role.RoleCode.Equals("SUPER_ADMIN", StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<UserSettingsHotelOptionDto> AllowedHotelOptions(IdentityContextRecord context) =>
        context.Hotels
            .Where(hotel => hotel.CanAccessHotel)
            .OrderByDescending(hotel => hotel.IsPrimaryHotel)
            .ThenBy(hotel => hotel.HotelName)
            .Select(hotel => new UserSettingsHotelOptionDto
            {
                HotelId = hotel.HotelId,
                HotelName = hotel.HotelName,
                IsPrimaryHotel = hotel.IsPrimaryHotel,
                CanAccessHotel = hotel.CanAccessHotel
            })
            .ToList();

    public static IReadOnlyList<UserSettingsLandingPageOptionDto> AllowedLandingPages(IdentityContextRecord context)
    {
        var permissions = context.Permissions.Select(item => item.PermissionCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var roleCodes = context.Roles.Select(item => item.RoleCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (context.User.UserType.Equals("Owner", StringComparison.OrdinalIgnoreCase))
        {
            roleCodes.Add("OWNER");
        }

        if (context.User.UserType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
        {
            roleCodes.Add("SUPER_ADMIN");
        }

        return LandingPages
            .Where(page => page.IsAllowed(permissions, roleCodes))
            .Select(page => new UserSettingsLandingPageOptionDto
            {
                Key = page.Key,
                Label = page.Label,
                Route = page.Route
            })
            .ToList();
    }

    public static void ValidateNotificationGroup(string groupCode, UpdateNotificationPreferenceGroupRequest request, bool isRequired)
    {
        if (isRequired &&
            !request.AllowInApp &&
            !request.AllowPush &&
            !request.AllowEmail &&
            !request.AllowSms &&
            !request.AllowWhatsApp)
        {
            throw UserSettingsValidationException.For("channels", "Required notifications must keep at least one channel enabled.");
        }

        if (request.MutedUntilUtc is not null && request.MutedUntilUtc <= DateTime.UtcNow)
        {
            throw UserSettingsValidationException.For("mutedUntilUtc", "Mute expiry must be in the future.");
        }
    }

    public static int PageNumber(int value) => Math.Clamp(value <= 0 ? 1 : value, 1, 10_000);

    public static int PageSize(int value) => Math.Clamp(value <= 0 ? 10 : value, 1, 100);

    public static string? EncodeRowVersion(byte[]? rowVersion) =>
        rowVersion is null || rowVersion.Length == 0 ? null : Convert.ToBase64String(rowVersion);

    public static string MaskContactValue(string contactType, string value)
    {
        if (contactType.Equals("Email", StringComparison.OrdinalIgnoreCase))
        {
            var parts = value.Split('@', 2);
            if (parts.Length != 2) return "***";
            var visible = parts[0].Length <= 1 ? parts[0] : parts[0][0].ToString();
            return $"{visible}***@{parts[1]}";
        }

        var digits = DigitsOnly(value);
        if (digits.Length <= 4) return "****";
        return $"***{digits[^4..]}";
    }

    public static string NormalizeContactType(string value) =>
        value.Equals("Mobile", StringComparison.OrdinalIgnoreCase) ? "Mobile" : "Email";

    public static string NormalizeDeliveryChannel(string value) =>
        value.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase) ? "WhatsApp" :
        value.Equals("SMS", StringComparison.OrdinalIgnoreCase) ? "SMS" :
        "Email";

    public static string NormalizeTheme(string value) =>
        value.Equals("Light", StringComparison.OrdinalIgnoreCase) ? "Light" :
        value.Equals("Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" :
        "System";

    public static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private static string NormalizeRequired(string? value) => value?.Trim() ?? string.Empty;

    private static IReadOnlyList<Guid> NormalizeDefaultHotelIds(IEnumerable<Guid>? hotelIds) =>
        hotelIds?
            .Where(hotelId => hotelId != Guid.Empty)
            .Distinct()
            .ToList()
        ?? [];

    private static string NormalizeChoice(
        string? value,
        ISet<string> allowedValues,
        string field,
        string message,
        Dictionary<string, string[]> errors)
    {
        var normalized = NormalizeRequired(value);
        if (string.IsNullOrWhiteSpace(normalized) || !allowedValues.Contains(normalized))
        {
            errors[field] = [message];
            return allowedValues.First();
        }

        return allowedValues.First(item => item.Equals(normalized, StringComparison.OrdinalIgnoreCase));
    }

    private static byte[]? DecodeRowVersion(string? rowVersion, Dictionary<string, string[]> errors, string field)
    {
        rowVersion = NormalizeOptional(rowVersion);
        if (rowVersion is null) return null;

        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            errors[field] = ["Row version is invalid."];
            return null;
        }
    }

    private static string NormalizeMobile(string value) =>
        value.StartsWith("+", StringComparison.Ordinal) ? $"+{DigitsOnly(value)}" : DigitsOnly(value);

    private static string DigitsOnly(string value) => new(value.Where(char.IsDigit).ToArray());

    private static void ThrowIfInvalid(Dictionary<string, string[]> errors)
    {
        if (errors.Count > 0)
        {
            throw new UserSettingsValidationException("User settings validation failed.", errors);
        }
    }

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^\+?[0-9]{10,15}$")]
    private static partial Regex MobileRegex();

    [GeneratedRegex(@"^[0-9]{6}$")]
    private static partial Regex VerificationCodeRegex();
}

public sealed record LandingPageDefinition(
    string Key,
    string Label,
    string Route,
    IReadOnlyList<string> PermissionAny,
    IReadOnlyList<string> RoleCodeAny)
{
    public bool IsAllowed(ISet<string> permissions, ISet<string> roleCodes) =>
        PermissionAny.Count == 0 && RoleCodeAny.Count == 0 ||
        PermissionAny.Any(permissions.Contains) ||
        RoleCodeAny.Any(roleCodes.Contains);
}

public sealed record NormalizedContactChange(
    string ContactType,
    string PendingValue,
    string PendingNormalizedValue,
    string DeliveryChannel);

public sealed class UserSettingsValidationException : Exception
{
    public UserSettingsValidationException(string message, IDictionary<string, string[]> errors)
        : base(message) => Errors = errors;

    public IDictionary<string, string[]> Errors { get; }

    public static UserSettingsValidationException For(string field, string message) =>
        new("User settings validation failed.", new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });
}

public sealed class UserSettingsNotFoundException : Exception
{
    public UserSettingsNotFoundException(string message) : base(message)
    {
    }
}

public sealed class UserSettingsConflictException : Exception
{
    public UserSettingsConflictException(string message) : base(message)
    {
    }
}

public sealed class UserSettingsForbiddenException : Exception
{
    public UserSettingsForbiddenException(string message) : base(message)
    {
    }
}
