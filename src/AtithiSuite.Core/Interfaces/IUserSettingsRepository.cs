namespace AtithiSuite.Core.Interfaces;

public interface IUserSettingsRepository
{
    Task<UserSettingsProfileRecord?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserSettingsProfileRecord?> UpdateProfileAsync(UserSettingsProfileUpdateCommand command, CancellationToken cancellationToken = default);
    Task<UserSettingsSecurityRecord?> GetSecurityAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserDisplayPreferenceRecord?> GetDisplayPreferenceAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserDisplayPreferenceRecord> SaveDisplayPreferenceAsync(UserDisplayPreferenceSaveCommand command, CancellationToken cancellationToken = default);
    Task<ContactVerificationRecord> CreateContactVerificationAsync(ContactVerificationCreateCommand command, CancellationToken cancellationToken = default);
    Task<ContactVerificationRecord?> GetContactVerificationAsync(Guid verificationId, Guid userId, CancellationToken cancellationToken = default);
    Task CancelContactVerificationAsync(Guid verificationId, Guid userId, CancellationToken cancellationToken = default);
    Task<ContactVerificationRecord?> VerifyContactVerificationAsync(ContactVerificationVerifyCommand command, CancellationToken cancellationToken = default);
    Task<IdentityPagedResult<UserSettingsLoginActivityRecord>> ListLoginActivityAsync(UserSettingsActivityListCommand command, CancellationToken cancellationToken = default);
    Task<IdentityPagedResult<UserSettingsSessionRecord>> ListSessionsAsync(UserSettingsSessionListCommand command, CancellationToken cancellationToken = default);
    Task RevokeSessionAsync(Guid userId, Guid sessionId, string? reason, CancellationToken cancellationToken = default);
}

public sealed class UserSettingsProfileRecord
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
    public string? RoleNames { get; set; }
    public string? RoleCodes { get; set; }
    public Guid? PrimaryHotelId { get; set; }
    public string? PrimaryHotelName { get; set; }
    public string? DepartmentName { get; set; }
    public string? Designation { get; set; }
    public string Status { get; set; } = "Active";
    public byte[]? RowVersion { get; set; }
}

public sealed class UserSettingsProfileUpdateCommand
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; }
    public byte[]? RowVersion { get; set; }
    public Guid? ActorUserId { get; set; }
}

public sealed class UserSettingsSecurityRecord
{
    public DateTime? PasswordChangedOnUtc { get; set; }
    public bool IsMfaEnabled { get; set; }
    public int AccessFailedCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public DateTime? LastLoginOnUtc { get; set; }
    public string? LastLoginIpAddress { get; set; }
    public string? LastLoginUserAgent { get; set; }
}

public sealed class UserDisplayPreferenceRecord
{
    public Guid UserDisplayPreferenceId { get; set; }
    public Guid UserId { get; set; }
    public string DateFormat { get; set; } = "dd-MM-yyyy";
    public string TimeFormat { get; set; } = "12-hour";
    public string Theme { get; set; } = "System";
    public string? DefaultLandingPage { get; set; }
    public int RowsPerPage { get; set; } = 20;
    public string? DefaultHotelIdsJson { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[]? RowVersion { get; set; }
}

public sealed class UserDisplayPreferenceSaveCommand
{
    public Guid UserId { get; set; }
    public string DateFormat { get; set; } = "dd-MM-yyyy";
    public string TimeFormat { get; set; } = "12-hour";
    public string Theme { get; set; } = "System";
    public string? DefaultLandingPage { get; set; }
    public int RowsPerPage { get; set; } = 20;
    public string? DefaultHotelIdsJson { get; set; }
    public byte[]? RowVersion { get; set; }
    public Guid? ActorUserId { get; set; }
}

public sealed class ContactVerificationCreateCommand
{
    public Guid UserId { get; set; }
    public string ContactType { get; set; } = string.Empty;
    public string PendingValue { get; set; } = string.Empty;
    public string PendingNormalizedValue { get; set; } = string.Empty;
    public string VerificationHash { get; set; } = string.Empty;
    public string DeliveryChannel { get; set; } = string.Empty;
    public string Purpose { get; set; } = "UserSettingsContactChange";
    public DateTime ExpiresOnUtc { get; set; }
    public int MaxAttempts { get; set; } = 5;
    public string? RequestedFromIp { get; set; }
    public string? RequestedUserAgent { get; set; }
}

public sealed class ContactVerificationVerifyCommand
{
    public Guid VerificationId { get; set; }
    public Guid UserId { get; set; }
    public bool IsVerified { get; set; }
}

public sealed class ContactVerificationRecord
{
    public Guid PendingContactVerificationId { get; set; }
    public Guid UserId { get; set; }
    public string ContactType { get; set; } = string.Empty;
    public string PendingValue { get; set; } = string.Empty;
    public string PendingNormalizedValue { get; set; } = string.Empty;
    public string VerificationHash { get; set; } = string.Empty;
    public string DeliveryChannel { get; set; } = string.Empty;
    public string Purpose { get; set; } = "UserSettingsContactChange";
    public string Status { get; set; } = "Pending";
    public DateTime ExpiresOnUtc { get; set; }
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 5;
    public DateTime? VerifiedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class UserSettingsActivityListCommand
{
    public Guid UserId { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class UserSettingsLoginActivityRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string LoginType { get; set; } = string.Empty;
    public string? LoginIdentifier { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceId { get; set; }
    public string LoginStatus { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class UserSettingsSessionListCommand
{
    public Guid UserId { get; set; }
    public string? Status { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class UserSettingsSessionRecord
{
    public Guid SessionId { get; set; }
    public Guid UserId { get; set; }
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
    public int TotalCount { get; set; }
}
