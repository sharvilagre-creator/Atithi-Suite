using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Application.DTOs.UserSettings;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Application.Validators.UserSettings;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Configuration;

namespace AtithiSuite.Application.Services;

public interface IUserSettingsService
{
    Task<UserSettingsOverviewDto> GetOverviewAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserSettingsProfileDto> UpdateProfileAsync(Guid userId, UpdateUserSettingsProfileRequest request, CancellationToken cancellationToken = default);
    Task<ContactChangeRequestResponse> RequestContactChangeAsync(Guid userId, RequestContactChangeRequest request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task CancelContactChangeAsync(Guid userId, Guid verificationId, CancellationToken cancellationToken = default);
    Task<VerifyContactChangeResponse> VerifyContactChangeAsync(Guid userId, Guid verificationId, VerifyContactChangeRequest request, CancellationToken cancellationToken = default);
    Task<UserSettingsSecurityDto> GetSecurityAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserDisplayPreferenceDto> GetPreferencesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserDisplayPreferenceDto> SavePreferencesAsync(Guid userId, UpdateUserDisplayPreferenceRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserSettingsNotificationGroupDto>> GetNotificationPreferencesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserSettingsNotificationGroupDto> SaveNotificationPreferenceGroupAsync(Guid userId, string groupCode, UpdateNotificationPreferenceGroupRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<UserSettingsLoginActivityDto>> GetLoginHistoryAsync(Guid userId, UserSettingsActivityQuery query, CancellationToken cancellationToken = default);
    Task<PagedResponse<UserSettingsSessionDto>> GetSessionsAsync(Guid userId, UserSettingsSessionQuery query, Guid? currentSessionId = null, CancellationToken cancellationToken = default);
    Task RevokeSessionAsync(Guid userId, Guid sessionId, RevokeUserSettingsSessionRequest request, Guid? currentSessionId = null, CancellationToken cancellationToken = default);
}

public sealed class UserSettingsService : IUserSettingsService
{
    private static readonly IReadOnlyList<NotificationGroupDefinition> NotificationGroups =
    [
        new("BookingAlerts", "Booking alerts", "Reservation confirmations, cancellations, and important booking changes.",
            ["BOOKING_CONFIRMED", "BOOKING_CANCELLED", "BOOKING_MODIFIED"], false),
        new("PaymentAlerts", "Payment alerts", "Payment receipts, failed payments, refunds, and settlement messages.",
            ["PAYMENT_RECEIVED", "PAYMENT_FAILED", "REFUND_PROCESSED"], false),
        new("CheckInOutReminders", "Check-in/check-out reminders", "Operational reminders for arrivals, departures, and guest lifecycle work.",
            ["CHECKIN_REMINDER", "CHECKOUT_REMINDER"], false),
        new("SystemAdminAlerts", "System and admin alerts", "Security, account, and administrator notifications.",
            ["PASSWORD_CHANGED", "CONTACT_VERIFIED", "SESSION_REVOKED", "SYSTEM_ADMIN_ALERT"], true)
    ];

    private readonly IUserSettingsRepository _repository;
    private readonly IIdentityAccessRepository _identityRepository;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly IConfiguration _configuration;

    public UserSettingsService(
        IUserSettingsRepository repository,
        IIdentityAccessRepository identityRepository,
        ILocalizationService localizationService,
        INotificationService notificationService,
        IConfiguration configuration)
    {
        _repository = repository;
        _identityRepository = identityRepository;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _configuration = configuration;
    }

    public async Task<UserSettingsOverviewDto> GetOverviewAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var profile = await GetProfileAsync(userId, cancellationToken);
        var security = await GetSecurityAsync(userId, cancellationToken);
        var preferences = await GetPreferencesAsync(userId, cancellationToken);
        var notificationGroups = await GetNotificationPreferencesAsync(userId, cancellationToken);
        var activitySummary = await GetActivitySummaryAsync(userId, cancellationToken);

        return new UserSettingsOverviewDto
        {
            Profile = profile,
            Security = security,
            Preferences = preferences,
            NotificationGroups = notificationGroups,
            ActivitySummary = activitySummary
        };
    }

    public async Task<UserSettingsProfileDto> UpdateProfileAsync(Guid userId, UpdateUserSettingsProfileRequest request, CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var command = UserSettingsValidators.ValidateProfile(userId, request);
        var updated = await _repository.UpdateProfileAsync(command, cancellationToken);

        return updated is null
            ? throw new UserSettingsConflictException("Profile was changed by another request. Refresh and try again.")
            : MapProfile(updated);
    }

    public async Task<ContactChangeRequestResponse> RequestContactChangeAsync(
        Guid userId,
        RequestContactChangeRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var profile = await _repository.GetProfileAsync(userId, cancellationToken)
            ?? throw new UserSettingsNotFoundException("User profile was not found.");
        var normalized = UserSettingsValidators.ValidateContactChange(request);
        EnsureContactIsChanged(profile, normalized);

        var existing = await _identityRepository.GetUserByIdentifierAsync(normalized.PendingValue, cancellationToken);
        if (existing is not null && existing.UserId != userId)
        {
            throw new UserSettingsConflictException($"{normalized.ContactType} is already used by another active account.");
        }

        var code = GenerateVerificationCode();
        var expires = DateTime.UtcNow.AddMinutes(ReadInt("Identity:ContactVerificationMinutes", 10));
        var record = await _repository.CreateContactVerificationAsync(new ContactVerificationCreateCommand
        {
            UserId = userId,
            ContactType = normalized.ContactType,
            PendingValue = normalized.PendingValue,
            PendingNormalizedValue = normalized.PendingNormalizedValue,
            VerificationHash = SecurityTokenHasher.Hash(code),
            DeliveryChannel = normalized.DeliveryChannel,
            ExpiresOnUtc = expires,
            MaxAttempts = ReadInt("Identity:ContactVerificationMaxAttempts", 5),
            RequestedFromIp = ipAddress,
            RequestedUserAgent = userAgent
        }, cancellationToken);
        var deliveryStatus = await QueueContactVerificationNotificationAsync(profile, record, code, cancellationToken);

        return new ContactChangeRequestResponse
        {
            VerificationId = record.PendingContactVerificationId,
            ContactType = record.ContactType,
            MaskedValue = UserSettingsValidators.MaskContactValue(record.ContactType, record.PendingValue),
            DeliveryChannel = record.DeliveryChannel,
            ExpiresOnUtc = record.ExpiresOnUtc,
            DeliveryStatus = deliveryStatus,
            DevelopmentCode = ReadBool("Identity:ExposeDevelopmentSecrets", false) ? code : null
        };
    }

    public async Task CancelContactChangeAsync(Guid userId, Guid verificationId, CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        if (verificationId == Guid.Empty) throw UserSettingsValidationException.For("verificationId", "Verification id is required.");
        await _repository.CancelContactVerificationAsync(verificationId, userId, cancellationToken);
    }

    public async Task<VerifyContactChangeResponse> VerifyContactChangeAsync(
        Guid userId,
        Guid verificationId,
        VerifyContactChangeRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        if (verificationId == Guid.Empty) throw UserSettingsValidationException.For("verificationId", "Verification id is required.");
        var code = UserSettingsValidators.ValidateVerificationCode(request.Code);
        var pending = await _repository.GetContactVerificationAsync(verificationId, userId, cancellationToken)
            ?? throw new UserSettingsNotFoundException("Pending contact verification was not found.");

        EnsureVerificationCanBeAttempted(pending);

        var isValid = IsHashMatch(code, pending.VerificationHash);
        if (!isValid)
        {
            await _repository.VerifyContactVerificationAsync(new ContactVerificationVerifyCommand
            {
                VerificationId = verificationId,
                UserId = userId,
                IsVerified = false
            }, cancellationToken);
            throw UserSettingsValidationException.For("code", "Verification code is invalid.");
        }

        var existing = await _identityRepository.GetUserByIdentifierAsync(pending.PendingValue, cancellationToken);
        if (existing is not null && existing.UserId != userId)
        {
            throw new UserSettingsConflictException($"{pending.ContactType} is already used by another active account.");
        }

        var verified = await _repository.VerifyContactVerificationAsync(new ContactVerificationVerifyCommand
        {
            VerificationId = verificationId,
            UserId = userId,
            IsVerified = true
        }, cancellationToken) ?? throw new UserSettingsConflictException("Pending contact verification could not be completed.");

        return new VerifyContactChangeResponse
        {
            ContactType = verified.ContactType,
            VerifiedValue = verified.PendingValue,
            VerifiedOnUtc = verified.VerifiedOnUtc ?? DateTime.UtcNow,
            Profile = await GetProfileAsync(userId, cancellationToken)
        };
    }

    public async Task<UserSettingsSecurityDto> GetSecurityAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var security = await _repository.GetSecurityAsync(userId, cancellationToken)
            ?? throw new UserSettingsNotFoundException("User security settings were not found.");

        return new UserSettingsSecurityDto
        {
            PasswordChangedOnUtc = security.PasswordChangedOnUtc,
            IsMfaEnabled = security.IsMfaEnabled,
            AccessFailedCount = security.AccessFailedCount,
            LockoutEndUtc = security.LockoutEndUtc,
            LastLoginOnUtc = security.LastLoginOnUtc,
            LastLoginIpSummary = MaskIp(security.LastLoginIpAddress),
            LastLoginDeviceSummary = SummarizeUserAgent(security.LastLoginUserAgent)
        };
    }

    public async Task<UserDisplayPreferenceDto> GetPreferencesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var context = await GetIdentityContextAsync(userId, cancellationToken);
        var language = await _localizationService.GetUserLanguagePreferenceAsync(userId, cancellationToken);
        var preference = await _repository.GetDisplayPreferenceAsync(userId, cancellationToken)
            ?? await _repository.SaveDisplayPreferenceAsync(new UserDisplayPreferenceSaveCommand { UserId = userId, ActorUserId = userId }, cancellationToken);

        return MapPreference(preference, language.LanguageCode, context);
    }

    public async Task<UserDisplayPreferenceDto> SavePreferencesAsync(Guid userId, UpdateUserDisplayPreferenceRequest request, CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var context = await GetIdentityContextAsync(userId, cancellationToken);
        var command = UserSettingsValidators.ValidatePreferences(userId, request, context);
        var language = await _localizationService.SaveUserLanguagePreferenceAsync(userId, LocalizationService.NormalizeLanguageCode(request.LanguageCode), cancellationToken);
        var saved = await _repository.SaveDisplayPreferenceAsync(command, cancellationToken);

        return MapPreference(saved, language.LanguageCode, context);
    }

    public async Task<IReadOnlyList<UserSettingsNotificationGroupDto>> GetNotificationPreferencesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var preferences = await _notificationService.GetPreferencesAsync(null, userId, cancellationToken);
        return NotificationGroups.Select(group => MapNotificationGroup(group, preferences.Items)).ToList();
    }

    public async Task<UserSettingsNotificationGroupDto> SaveNotificationPreferenceGroupAsync(
        Guid userId,
        string groupCode,
        UpdateNotificationPreferenceGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var group = NotificationGroups.FirstOrDefault(item => item.GroupCode.Equals(groupCode, StringComparison.OrdinalIgnoreCase))
            ?? throw new UserSettingsNotFoundException("Notification group was not found.");

        UserSettingsValidators.ValidateNotificationGroup(group.GroupCode, request, group.IsRequired);
        var existing = await _notificationService.GetPreferencesAsync(null, userId, cancellationToken);

        foreach (var eventCode in group.EventCodes)
        {
            var match = existing.Items.FirstOrDefault(item => item.EventCode.Equals(eventCode, StringComparison.OrdinalIgnoreCase));
            await _notificationService.SavePreferenceAsync(new NotificationPreferenceUpsertRequest
            {
                Id = match?.Id,
                HotelId = match?.HotelId,
                EventCode = eventCode,
                AllowInApp = request.AllowInApp,
                AllowPush = request.AllowPush,
                AllowEmail = request.AllowEmail,
                AllowSms = request.AllowSms,
                AllowWhatsApp = request.AllowWhatsApp,
                IsMuted = request.IsMuted,
                MutedUntilUtc = request.MutedUntilUtc,
                PreferredLanguageCode = request.PreferredLanguageCode
            }, userId, cancellationToken);
        }

        var refreshed = await _notificationService.GetPreferencesAsync(null, userId, cancellationToken);
        return MapNotificationGroup(group, refreshed.Items);
    }

    public async Task<PagedResponse<UserSettingsLoginActivityDto>> GetLoginHistoryAsync(
        Guid userId,
        UserSettingsActivityQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var pageNumber = UserSettingsValidators.PageNumber(query.PageNumber);
        var pageSize = UserSettingsValidators.PageSize(query.PageSize);
        var result = await _repository.ListLoginActivityAsync(new UserSettingsActivityListCommand
        {
            UserId = userId,
            Status = UserSettingsValidators.NormalizeOptional(query.Status),
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return UserSettingsPaging.Page(
            result.Items.Select(MapLoginActivity).ToList(),
            result.TotalCount,
            pageNumber,
            pageSize);
    }

    public async Task<PagedResponse<UserSettingsSessionDto>> GetSessionsAsync(
        Guid userId,
        UserSettingsSessionQuery query,
        Guid? currentSessionId = null,
        CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        var pageNumber = UserSettingsValidators.PageNumber(query.PageNumber);
        var pageSize = UserSettingsValidators.PageSize(query.PageSize);
        var result = await _repository.ListSessionsAsync(new UserSettingsSessionListCommand
        {
            UserId = userId,
            Status = UserSettingsValidators.NormalizeOptional(query.Status),
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return UserSettingsPaging.Page(
            result.Items.Select(item => MapSession(item, currentSessionId)).ToList(),
            result.TotalCount,
            pageNumber,
            pageSize);
    }

    public async Task RevokeSessionAsync(
        Guid userId,
        Guid sessionId,
        RevokeUserSettingsSessionRequest request,
        Guid? currentSessionId = null,
        CancellationToken cancellationToken = default)
    {
        EnsureUser(userId);
        if (sessionId == Guid.Empty) throw UserSettingsValidationException.For("sessionId", "Session id is required.");
        if (currentSessionId is not null && currentSessionId == sessionId)
        {
            throw new UserSettingsConflictException("Use logout to end the current session.");
        }

        await _repository.RevokeSessionAsync(userId, sessionId, UserSettingsValidators.NormalizeOptional(request.Reason), cancellationToken);
    }

    private async Task<UserSettingsProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await _repository.GetProfileAsync(userId, cancellationToken)
            ?? throw new UserSettingsNotFoundException("User profile was not found.");
        return MapProfile(profile);
    }

    private async Task<UserSettingsActivitySummaryDto> GetActivitySummaryAsync(Guid userId, CancellationToken cancellationToken)
    {
        var since = DateTime.UtcNow.AddDays(-30);
        var failed = await _repository.ListLoginActivityAsync(new UserSettingsActivityListCommand
        {
            UserId = userId,
            Status = "Failed",
            FromDate = since,
            PageNumber = 1,
            PageSize = 1
        }, cancellationToken);
        var sessions = await _repository.ListSessionsAsync(new UserSettingsSessionListCommand
        {
            UserId = userId,
            Status = "Active",
            PageNumber = 1,
            PageSize = 1
        }, cancellationToken);

        return new UserSettingsActivitySummaryDto
        {
            RecentFailedLoginCount = failed.TotalCount,
            ActiveSessionCount = sessions.TotalCount
        };
    }

    private async Task<IdentityContextRecord> GetIdentityContextAsync(Guid userId, CancellationToken cancellationToken) =>
        await _identityRepository.GetContextAsync(userId, cancellationToken)
        ?? throw new UserSettingsNotFoundException("User identity context was not found.");

    private static UserSettingsProfileDto MapProfile(UserSettingsProfileRecord record) => new()
    {
        UserId = record.UserId,
        FullName = record.FullName,
        UserName = record.UserName,
        Email = record.Email,
        EmailConfirmed = record.EmailConfirmed,
        PendingEmail = record.PendingEmail,
        MobileNumber = record.MobileNumber,
        MobileConfirmed = record.MobileConfirmed,
        PendingMobileNumber = record.PendingMobileNumber,
        ProfileImageUrl = record.ProfileImageUrl,
        UserType = record.UserType,
        Roles = SplitCsv(record.RoleNames),
        RoleCodes = SplitCsv(record.RoleCodes),
        PrimaryHotelId = record.PrimaryHotelId,
        PrimaryHotelName = record.PrimaryHotelName,
        DepartmentName = record.DepartmentName,
        Designation = record.Designation,
        Status = record.Status,
        RowVersion = UserSettingsValidators.EncodeRowVersion(record.RowVersion)
    };

    private static UserDisplayPreferenceDto MapPreference(UserDisplayPreferenceRecord record, string languageCode, IdentityContextRecord context)
    {
        var options = UserSettingsValidators.AllowedLandingPages(context);
        var defaultLandingPage = options.Any(option => option.Key.Equals(record.DefaultLandingPage, StringComparison.OrdinalIgnoreCase))
            ? record.DefaultLandingPage
            : null;
        var hotelOptions = UserSettingsValidators.AllowedHotelOptions(context);
        var allowedHotelIds = hotelOptions.Select(option => option.HotelId).ToHashSet();
        var defaultHotelIds = UserSettingsValidators.CanConfigureDefaultHotels(context)
            ? ParseDefaultHotelIds(record.DefaultHotelIdsJson)
                .Where(allowedHotelIds.Contains)
                .ToList()
            : [];

        return new UserDisplayPreferenceDto
        {
            LanguageCode = languageCode,
            DateFormat = record.DateFormat,
            TimeFormat = record.TimeFormat,
            Theme = record.Theme,
            DefaultLandingPage = defaultLandingPage,
            RowsPerPage = record.RowsPerPage,
            DefaultHotelIds = defaultHotelIds,
            HotelOptions = hotelOptions,
            LandingPageOptions = options,
            RowVersion = UserSettingsValidators.EncodeRowVersion(record.RowVersion)
        };
    }

    private static IReadOnlyList<Guid> ParseDefaultHotelIds(string? defaultHotelIdsJson)
    {
        if (string.IsNullOrWhiteSpace(defaultHotelIdsJson))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<Guid>>(defaultHotelIdsJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static UserSettingsNotificationGroupDto MapNotificationGroup(
        NotificationGroupDefinition group,
        IReadOnlyList<NotificationPreferenceDto> preferences)
    {
        var matching = preferences
            .Where(item => group.EventCodes.Contains(item.EventCode, StringComparer.OrdinalIgnoreCase))
            .ToList();
        var first = matching.FirstOrDefault();

        return new UserSettingsNotificationGroupDto
        {
            GroupCode = group.GroupCode,
            DisplayName = group.DisplayName,
            Description = group.Description,
            EventCodes = group.EventCodes,
            AllowInApp = matching.Count == 0 || matching.All(item => item.AllowInApp),
            AllowPush = matching.Count == 0 || matching.All(item => item.AllowPush),
            AllowEmail = matching.Count == 0 || matching.All(item => item.AllowEmail),
            AllowSms = matching.Count == 0 || matching.All(item => item.AllowSms),
            AllowWhatsApp = matching.Count == 0 || matching.All(item => item.AllowWhatsApp),
            IsMuted = matching.Any(item => item.IsMuted),
            MutedUntilUtc = matching.Where(item => item.MutedUntilUtc is not null).MaxBy(item => item.MutedUntilUtc)?.MutedUntilUtc,
            PreferredLanguageCode = first?.PreferredLanguageCode ?? LocalizationService.DefaultLanguageCode,
            IsRequired = group.IsRequired
        };
    }

    private static UserSettingsLoginActivityDto MapLoginActivity(UserSettingsLoginActivityRecord record) => new()
    {
        Id = record.Id,
        LoginType = record.LoginType,
        LoginIdentifier = record.LoginIdentifier,
        IpAddress = MaskIp(record.IpAddress),
        UserAgent = record.UserAgent,
        DeviceId = record.DeviceId,
        LoginStatus = record.LoginStatus,
        FailureReason = record.FailureReason,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static UserSettingsSessionDto MapSession(UserSettingsSessionRecord record, Guid? currentSessionId) => new()
    {
        SessionId = record.SessionId,
        SessionType = record.SessionType,
        IpAddress = MaskIp(record.IpAddress),
        UserAgent = record.UserAgent,
        DeviceId = record.DeviceId,
        StartedOnUtc = record.StartedOnUtc,
        LastActivityOnUtc = record.LastActivityOnUtc,
        ExpiresOnUtc = record.ExpiresOnUtc,
        RevokedOnUtc = record.RevokedOnUtc,
        RevokeReason = record.RevokeReason,
        Status = record.Status,
        IsCurrent = currentSessionId is not null && currentSessionId == record.SessionId
    };

    private static void EnsureContactIsChanged(UserSettingsProfileRecord profile, NormalizedContactChange request)
    {
        if (request.ContactType.Equals("Email", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(profile.Email, request.PendingValue, StringComparison.OrdinalIgnoreCase))
        {
            throw UserSettingsValidationException.For("newValue", "Email is already active on this account.");
        }

        if (request.ContactType.Equals("Mobile", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(NormalizeDigits(profile.MobileNumber), NormalizeDigits(request.PendingValue), StringComparison.OrdinalIgnoreCase))
        {
            throw UserSettingsValidationException.For("newValue", "Mobile number is already active on this account.");
        }
    }

    private static void EnsureVerificationCanBeAttempted(ContactVerificationRecord pending)
    {
        if (!pending.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new UserSettingsConflictException("Pending contact verification is no longer active.");
        }

        if (pending.ExpiresOnUtc <= DateTime.UtcNow)
        {
            throw new UserSettingsConflictException("Pending contact verification has expired.");
        }

        if (pending.AttemptCount >= pending.MaxAttempts)
        {
            throw new UserSettingsConflictException("Pending contact verification has reached the maximum attempt count.");
        }
    }

    private async Task<string> QueueContactVerificationNotificationAsync(
        UserSettingsProfileRecord profile,
        ContactVerificationRecord record,
        string code,
        CancellationToken cancellationToken)
    {
        var expiresAt = record.ExpiresOnUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
        var isEmail = record.DeliveryChannel.Equals("Email", StringComparison.OrdinalIgnoreCase);
        var response = await _notificationService.SendManualAsync(new ManualNotificationRequest
        {
            Channel = record.DeliveryChannel,
            RecipientType = "User",
            RecipientUserId = record.UserId,
            RecipientName = profile.FullName,
            RecipientAddress = record.PendingValue,
            LanguageCode = LocalizationService.DefaultLanguageCode,
            Subject = isEmail ? "Verify your Atithi Suite contact change" : null,
            Message = $"Your Atithi Suite verification code is {code}. It expires at {expiresAt}.",
            RelatedEntityType = "PendingContactVerification",
            RelatedEntityId = record.PendingContactVerificationId,
            Variables =
            {
                ["code"] = code,
                ["contactType"] = record.ContactType,
                ["expiresAt"] = expiresAt
            }
        }, record.UserId, cancellationToken);

        return response.QueueStatus.Equals("Pending", StringComparison.OrdinalIgnoreCase) ? "Queued" : response.QueueStatus;
    }

    private static void EnsureUser(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new UserSettingsForbiddenException("Authenticated user is required.");
        }
    }

    private static bool IsHashMatch(string code, string expectedHash)
    {
        var submittedHash = SecurityTokenHasher.Hash(code.Trim());
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(submittedHash),
            Encoding.UTF8.GetBytes(expectedHash));
    }

    private static string GenerateVerificationCode() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    private static IReadOnlyList<string> SplitCsv(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static string? MaskIp(string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress)) return null;
        var parts = ipAddress.Split('.');
        return parts.Length == 4 ? $"{parts[0]}.{parts[1]}.x.x" : ipAddress;
    }

    private static string? SummarizeUserAgent(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return null;
        var value = userAgent.Length > 120 ? userAgent[..120] : userAgent;
        return value.Contains("Chrome", StringComparison.OrdinalIgnoreCase) ? "Chrome" :
            value.Contains("Firefox", StringComparison.OrdinalIgnoreCase) ? "Firefox" :
            value.Contains("Safari", StringComparison.OrdinalIgnoreCase) ? "Safari" :
            value.Contains("Edge", StringComparison.OrdinalIgnoreCase) ? "Edge" :
            value;
    }

    private static string? NormalizeDigits(string? value) =>
        value is null ? null : new string(value.Where(char.IsDigit).ToArray());

    private int ReadInt(string key, int fallback) =>
        int.TryParse(_configuration[key], out var value) ? value : fallback;

    private bool ReadBool(string key, bool fallback) =>
        bool.TryParse(_configuration[key], out var value) ? value : fallback;
}

internal sealed record NotificationGroupDefinition(
    string GroupCode,
    string DisplayName,
    string Description,
    IReadOnlyList<string> EventCodes,
    bool IsRequired);
