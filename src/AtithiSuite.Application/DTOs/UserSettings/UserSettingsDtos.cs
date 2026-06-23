using AtithiSuite.Application.DTOs.IdentityAccess;

namespace AtithiSuite.Application.DTOs.UserSettings;

public sealed class UserSettingsOverviewDto
{
    public UserSettingsProfileDto Profile { get; set; } = new();
    public UserSettingsSecurityDto Security { get; set; } = new();
    public UserDisplayPreferenceDto Preferences { get; set; } = new();
    public IReadOnlyList<UserSettingsNotificationGroupDto> NotificationGroups { get; set; } = [];
    public UserSettingsActivitySummaryDto ActivitySummary { get; set; } = new();
}

public sealed class UserSettingsProfileDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? PendingEmail { get; set; }
    public string? MobileNumber { get; set; }
    public bool MobileConfirmed { get; set; }
    public string? PendingMobileNumber { get; set; }
    public string? ProfileImageUrl { get; set; }
    public string UserType { get; set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; set; } = [];
    public IReadOnlyList<string> RoleCodes { get; set; } = [];
    public Guid? PrimaryHotelId { get; set; }
    public string? PrimaryHotelName { get; set; }
    public string? DepartmentName { get; set; }
    public string? Designation { get; set; }
    public string Status { get; set; } = "Active";
    public string? RowVersion { get; set; }
}

public sealed class UpdateUserSettingsProfileRequest
{
    public string FullName { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class RequestContactChangeRequest
{
    public string ContactType { get; set; } = string.Empty;
    public string NewValue { get; set; } = string.Empty;
    public string? DeliveryChannel { get; set; }
}

public sealed class ContactChangeRequestResponse
{
    public Guid VerificationId { get; set; }
    public string ContactType { get; set; } = string.Empty;
    public string MaskedValue { get; set; } = string.Empty;
    public string DeliveryChannel { get; set; } = string.Empty;
    public DateTime ExpiresOnUtc { get; set; }
    public string DeliveryStatus { get; set; } = "Queued";
    public string? DevelopmentCode { get; set; }
}

public sealed class VerifyContactChangeRequest
{
    public string Code { get; set; } = string.Empty;
}

public sealed class VerifyContactChangeResponse
{
    public string ContactType { get; set; } = string.Empty;
    public string VerifiedValue { get; set; } = string.Empty;
    public DateTime VerifiedOnUtc { get; set; }
    public UserSettingsProfileDto Profile { get; set; } = new();
}

public sealed class UserSettingsSecurityDto
{
    public DateTime? PasswordChangedOnUtc { get; set; }
    public bool IsMfaEnabled { get; set; }
    public int AccessFailedCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public DateTime? LastLoginOnUtc { get; set; }
    public string? LastLoginIpSummary { get; set; }
    public string? LastLoginDeviceSummary { get; set; }
}

public sealed class UserDisplayPreferenceDto
{
    public string LanguageCode { get; set; } = "en-IN";
    public string DateFormat { get; set; } = "dd-MM-yyyy";
    public string TimeFormat { get; set; } = "12-hour";
    public string Theme { get; set; } = "System";
    public string? DefaultLandingPage { get; set; }
    public int RowsPerPage { get; set; } = 20;
    public IReadOnlyList<Guid> DefaultHotelIds { get; set; } = [];
    public IReadOnlyList<UserSettingsHotelOptionDto> HotelOptions { get; set; } = [];
    public IReadOnlyList<UserSettingsLandingPageOptionDto> LandingPageOptions { get; set; } = [];
    public string? RowVersion { get; set; }
}

public sealed class UserSettingsHotelOptionDto
{
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public bool IsPrimaryHotel { get; set; }
    public bool CanAccessHotel { get; set; }
}

public sealed class UserSettingsLandingPageOptionDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
}

public sealed class UpdateUserDisplayPreferenceRequest
{
    public string LanguageCode { get; set; } = "en-IN";
    public string DateFormat { get; set; } = "dd-MM-yyyy";
    public string TimeFormat { get; set; } = "12-hour";
    public string Theme { get; set; } = "System";
    public string? DefaultLandingPage { get; set; }
    public int RowsPerPage { get; set; } = 20;
    public IReadOnlyList<Guid> DefaultHotelIds { get; set; } = [];
    public string? RowVersion { get; set; }
}

public sealed class UserSettingsNotificationGroupDto
{
    public string GroupCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public IReadOnlyList<string> EventCodes { get; set; } = [];
    public bool AllowInApp { get; set; } = true;
    public bool AllowPush { get; set; } = true;
    public bool AllowEmail { get; set; } = true;
    public bool AllowSms { get; set; } = true;
    public bool AllowWhatsApp { get; set; } = true;
    public bool IsMuted { get; set; }
    public DateTime? MutedUntilUtc { get; set; }
    public string PreferredLanguageCode { get; set; } = "en-IN";
    public bool IsRequired { get; set; }
}

public sealed class UpdateNotificationPreferenceGroupRequest
{
    public bool AllowInApp { get; set; } = true;
    public bool AllowPush { get; set; } = true;
    public bool AllowEmail { get; set; } = true;
    public bool AllowSms { get; set; } = true;
    public bool AllowWhatsApp { get; set; } = true;
    public bool IsMuted { get; set; }
    public DateTime? MutedUntilUtc { get; set; }
    public string PreferredLanguageCode { get; set; } = "en-IN";
}

public sealed class UserSettingsActivitySummaryDto
{
    public int RecentFailedLoginCount { get; set; }
    public int ActiveSessionCount { get; set; }
}

public sealed class UserSettingsActivityQuery
{
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class UserSettingsSessionQuery
{
    public string? Status { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class UserSettingsLoginActivityDto
{
    public Guid Id { get; set; }
    public string LoginType { get; set; } = string.Empty;
    public string? LoginIdentifier { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceId { get; set; }
    public string LoginStatus { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class UserSettingsSessionDto
{
    public Guid SessionId { get; set; }
    public string SessionType { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceId { get; set; }
    public DateTime StartedOnUtc { get; set; }
    public DateTime? LastActivityOnUtc { get; set; }
    public DateTime? ExpiresOnUtc { get; set; }
    public DateTime? RevokedOnUtc { get; set; }
    public string? RevokeReason { get; set; }
    public string Status { get; set; } = "Active";
    public bool IsCurrent { get; set; }
}

public sealed class RevokeUserSettingsSessionRequest
{
    public string? Reason { get; set; }
}

public sealed class UserSettingsErrorResponse
{
    public string Error { get; set; } = string.Empty;
    public string? Code { get; set; }
    public IDictionary<string, string[]>? Errors { get; set; }
}

public static class UserSettingsPaging
{
    public static PagedResponse<T> Page<T>(IReadOnlyList<T> items, int totalCount, int pageNumber, int pageSize) => new()
    {
        Items = items,
        TotalCount = totalCount,
        PageNumber = pageNumber,
        PageSize = pageSize
    };
}
