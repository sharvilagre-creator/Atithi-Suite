namespace AtithiSuite.Core.Interfaces;

public interface IIdentityAccessRepository
{
    Task<IdentityUserRecord?> GetUserByIdentifierAsync(string identifier, CancellationToken cancellationToken = default);
    Task<IdentityUserRecord?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IdentityRoleRecord>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IdentityPermissionRecord>> GetUserPermissionsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default);
    Task<IdentityContextRecord?> GetContextAsync(Guid userId, CancellationToken cancellationToken = default);
    Task RecordLoginActivityAsync(LoginActivityCreateCommand command, CancellationToken cancellationToken = default);
    Task RecordFailedLoginAsync(Guid userId, int threshold, int lockoutMinutes, CancellationToken cancellationToken = default);
    Task RecordSuccessfulLoginAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Guid> CreateRefreshTokenAsync(RefreshTokenCreateCommand command, CancellationToken cancellationToken = default);
    Task<IdentityRefreshTokenRecord?> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task RevokeRefreshTokenAsync(string tokenHash, string? replacedByTokenHash = null, CancellationToken cancellationToken = default);
    Task RevokeAllRefreshTokensForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<StaffMfaChallengeCreateRecord> CreateStaffMfaChallengeAsync(StaffMfaChallengeCreateCommand command, CancellationToken cancellationToken = default);
    Task<StaffMfaChallengeRecord?> GetStaffMfaChallengeAsync(Guid mfaChallengeId, CancellationToken cancellationToken = default);
    Task MarkStaffMfaAttemptAsync(Guid mfaChallengeId, bool isVerified, CancellationToken cancellationToken = default);
    Task<Guid> CreateSessionAsync(UserSessionCreateCommand command, CancellationToken cancellationToken = default);
    Task<bool> HasHotelAccessAsync(Guid userId, Guid hotelId, CancellationToken cancellationToken = default);

    Task<IdentityPagedResult<SecurityUserListRecord>> ListUsersAsync(SecurityUserListCommand command, CancellationToken cancellationToken = default);
    Task<SecurityUserDetailRecord?> GetSecurityUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Guid> SaveUserAsync(SecurityUserSaveCommand command, CancellationToken cancellationToken = default);
    Task SetUserRolesAsync(Guid userId, IReadOnlyList<int> roleIds, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task SetUserStatusAsync(Guid userId, string status, Guid? actorUserId, string? reason = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SecurityRoleRecord>> ListRolesAsync(Guid? actorUserId = null, CancellationToken cancellationToken = default);
    Task<int> SaveRoleAsync(SecurityRoleSaveCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IdentityPermissionRecord>> ListPermissionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RolePermissionRecord>> GetRolePermissionsAsync(int roleId, CancellationToken cancellationToken = default);
    Task SetRolePermissionsAsync(int roleId, IReadOnlyList<RolePermissionSetRecord> permissions, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuPermissionRecord>> ListMenusAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuPermissionRecord>> GetRoleMenuPermissionsAsync(int roleId, CancellationToken cancellationToken = default);
    Task SetRoleMenuPermissionsAsync(int roleId, IReadOnlyList<MenuPermissionSetRecord> menus, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelAccessRecord>> GetHotelAccessAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SetHotelAccessAsync(Guid userId, IReadOnlyList<HotelAccessSetRecord> hotels, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerOtpCreateRecord> CreateCustomerOtpAsync(CustomerOtpCreateCommand command, CancellationToken cancellationToken = default);
    Task<CustomerOtpRecord?> GetCustomerOtpAsync(Guid otpRequestId, CancellationToken cancellationToken = default);
    Task MarkCustomerOtpAttemptAsync(Guid otpRequestId, bool isVerified, CancellationToken cancellationToken = default);
    Task<CustomerAccountRecord> GetOrCreateCustomerAccountAsync(string? mobileNumber, string? email, CancellationToken cancellationToken = default);
    Task<PasswordResetCreateRecord> CreatePasswordResetAsync(PasswordResetCreateCommand command, CancellationToken cancellationToken = default);
    Task<PasswordResetTokenRecord?> GetPasswordResetAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task UpdatePasswordAsync(PasswordUpdateCommand command, CancellationToken cancellationToken = default);
    Task<IdentityPagedResult<CustomerAccountRecord>> ListCustomerAccountsAsync(SecurityListCommand command, CancellationToken cancellationToken = default);
    Task<IdentityPagedResult<LoginActivityRecord>> ListLoginActivityAsync(LoginActivityListCommand command, CancellationToken cancellationToken = default);
    Task<UserSessionRecord?> GetUserSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<IdentityPagedResult<UserSessionRecord>> ListUserSessionsAsync(UserSessionListCommand command, CancellationToken cancellationToken = default);
    Task RevokeSessionAsync(Guid sessionId, string? reason, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<IdentityPagedResult<AuditLogRecord>> ListAuditLogsAsync(AuditLogListCommand command, CancellationToken cancellationToken = default);
}

public sealed class IdentityContextRecord
{
    public IdentityUserRecord User { get; set; } = new();
    public IReadOnlyList<IdentityRoleRecord> Roles { get; set; } = [];
    public IReadOnlyList<IdentityPermissionRecord> Permissions { get; set; } = [];
    public IReadOnlyList<IdentityHotelAccessRecord> Hotels { get; set; } = [];
    public IReadOnlyList<MenuPermissionRecord> Menus { get; set; } = [];
}

public sealed class IdentityUserRecord
{
    public Guid UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public string UserType { get; set; } = "Customer";
    public string? UserName { get; set; }
    public string? NormalizedUserName { get; set; }
    public string? NormalizedEmail { get; set; }
    public string? MobileNumber { get; set; }
    public string FullName { get; set; } = string.Empty;
    public bool IsMfaEnabled { get; set; }
    public int AccessFailedCount { get; set; }
    public bool LockoutEnabled { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public DateTime? LastLoginOnUtc { get; set; }
    public string Status { get; set; } = "Active";
    public bool IsDeleted { get; set; }
}

public class IdentityRoleRecord
{
    public int RoleId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public int SecurityRank { get; set; }
}

public class IdentityPermissionRecord
{
    public Guid PermissionId { get; set; }
    public string PermissionCode { get; set; } = string.Empty;
    public string PermissionName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public class IdentityHotelAccessRecord
{
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public bool IsPrimaryHotel { get; set; }
    public bool CanAccessHotel { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? EmployeeId { get; set; }
    public string? Designation { get; set; }
}

public sealed class MenuPermissionRecord
{
    public Guid MenuId { get; set; }
    public Guid? ParentMenuId { get; set; }
    public string MenuCode { get; set; } = string.Empty;
    public string MenuName { get; set; } = string.Empty;
    public string? RoutePath { get; set; }
    public string? Icon { get; set; }
    public string? ModuleName { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsVisible { get; set; }
    public string Status { get; set; } = "Active";
    public bool CanView { get; set; }
    public bool CanAdd { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public bool CanApprove { get; set; }
    public bool CanExport { get; set; }
}

public sealed class LoginActivityCreateCommand
{
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public string LoginType { get; set; } = string.Empty;
    public string? LoginIdentifier { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceId { get; set; }
    public string LoginStatus { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
}

public sealed class RefreshTokenCreateCommand
{
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
    public string? DeviceName { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
}

public sealed class IdentityRefreshTokenRecord
{
    public Guid RefreshTokenId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresOnUtc { get; set; }
    public DateTime? RevokedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public bool IsActive => RevokedOnUtc is null && ExpiresOnUtc > DateTime.UtcNow;
}

public sealed class StaffMfaChallengeCreateCommand
{
    public Guid UserId { get; set; }
    public string OtpHash { get; set; } = string.Empty;
    public DateTime ExpiresOnUtc { get; set; }
    public string? DeviceId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

public class StaffMfaChallengeCreateRecord
{
    public Guid MfaChallengeId { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
}

public sealed class StaffMfaChallengeRecord : StaffMfaChallengeCreateRecord
{
    public Guid UserId { get; set; }
    public string OtpHash { get; set; } = string.Empty;
    public DateTime? VerifiedOnUtc { get; set; }
    public int AttemptCount { get; set; }
    public bool IsUsed { get; set; }
    public string? DeviceId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public bool IsActive => !IsUsed && VerifiedOnUtc is null && ExpiresOnUtc > DateTime.UtcNow;
}

public sealed class UserSessionCreateCommand
{
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public string SessionType { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceId { get; set; }
    public DateTime? ExpiresOnUtc { get; set; }
}

public sealed class IdentityPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public class SecurityListCommand
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class SecurityUserListCommand : SecurityListCommand
{
    public string? UserType { get; set; }
    public string? ExcludeUserType { get; set; }
    public Guid? ActorUserId { get; set; }
}

public sealed class SecurityUserListRecord
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string UserType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? LastLoginOnUtc { get; set; }
    public bool IsMfaEnabled { get; set; }
    public int AccessFailedCount { get; set; }
    public DateTime? PasswordChangedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? LastActivityOnUtc { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public string? Roles { get; set; }
    public string? PrimaryHotel { get; set; }
    public string? Department { get; set; }
    public int HighestRoleRank { get; set; }
    public int TotalCount { get; set; }
}

public sealed class SecurityUserDetailRecord
{
    public IdentityUserRecord User { get; set; } = new();
    public IReadOnlyList<IdentityRoleRecord> Roles { get; set; } = [];
    public IReadOnlyList<HotelAccessRecord> HotelAccess { get; set; } = [];
}

public sealed class SecurityUserSaveCommand
{
    public Guid? UserId { get; set; }
    public string UserType { get; set; } = "Staff";
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? PasswordHash { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public bool IsMfaEnabled { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? ActorUserId { get; set; }
}

public sealed class SecurityRoleRecord : IdentityRoleRecord
{
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; }
    public string Status { get; set; } = "Active";
    public int UserCount { get; set; }
    public int PermissionCount { get; set; }
}

public sealed class SecurityRoleSaveCommand
{
    public int? RoleId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; }
    public string Status { get; set; } = "Active";
    public int? SecurityRank { get; set; }
    public Guid? ActorUserId { get; set; }
}

public sealed class RolePermissionRecord : IdentityPermissionRecord
{
    public bool CanAccess { get; set; }
}

public sealed class RolePermissionSetRecord
{
    public Guid PermissionId { get; set; }
    public bool CanAccess { get; set; }
}

public sealed class MenuPermissionSetRecord
{
    public Guid MenuId { get; set; }
    public bool CanView { get; set; }
    public bool CanAdd { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public bool CanApprove { get; set; }
    public bool CanExport { get; set; }
}

public sealed class HotelAccessRecord : IdentityHotelAccessRecord
{
    public Guid? AssignmentId { get; set; }
    public string? Status { get; set; }
}

public sealed class HotelAccessSetRecord
{
    public Guid HotelId { get; set; }
    public string? EmployeeId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Designation { get; set; }
    public bool CanAccessHotel { get; set; }
    public bool IsPrimaryHotel { get; set; }
}

public sealed class CustomerOtpCreateCommand
{
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string OtpHash { get; set; } = string.Empty;
    public string Purpose { get; set; } = "Login";
    public DateTime ExpiresOnUtc { get; set; }
}

public class CustomerOtpCreateRecord
{
    public Guid OtpRequestId { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
}

public sealed class CustomerOtpRecord : CustomerOtpCreateRecord
{
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string OtpHash { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public DateTime? VerifiedOnUtc { get; set; }
    public int AttemptCount { get; set; }
    public bool IsUsed { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class CustomerAccountRecord
{
    public Guid CustomerAccountId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? GuestId { get; set; }
    public string? FullName { get; set; }
    public string? UserName { get; set; }
    public string? UserType { get; set; }
    public string? UserEmail { get; set; }
    public string? UserMobileNumber { get; set; }
    public bool HasLinkedUser { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public bool IsMobileVerified { get; set; }
    public bool IsEmailVerified { get; set; }
    public string? UserStatus { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime? LastLoginOnUtc { get; set; }
    public bool IsMfaEnabled { get; set; }
    public int AccessFailedCount { get; set; }
    public DateTime? PasswordChangedOnUtc { get; set; }
    public DateTime? LastActivityOnUtc { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public string? Roles { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class PasswordResetCreateCommand
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresOnUtc { get; set; }
    public Guid? CreatedBy { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

public sealed class PasswordResetCreateRecord
{
    public Guid PasswordResetTokenId { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
}

public sealed class PasswordResetTokenRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresOnUtc { get; set; }
    public DateTime? UsedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public bool IsActive => UsedOnUtc is null && ExpiresOnUtc > DateTime.UtcNow;
}

public sealed class PasswordUpdateCommand
{
    public Guid UserId { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string? TokenHash { get; set; }
    public Guid? ActorUserId { get; set; }
}

public sealed class LoginActivityListCommand : SecurityListCommand
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public sealed class LoginActivityRecord
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string? FullName { get; set; }
    public Guid? CustomerAccountId { get; set; }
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

public sealed class UserSessionRecord
{
    public Guid SessionId { get; set; }
    public Guid? UserId { get; set; }
    public string? FullName { get; set; }
    public Guid? CustomerAccountId { get; set; }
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
    public int HighestRoleRank { get; set; }
    public int TotalCount { get; set; }
}

public sealed class UserSessionListCommand : SecurityListCommand
{
    public Guid? ActorUserId { get; set; }
}

public sealed class AuditLogListCommand : SecurityListCommand
{
    public string? Action { get; set; }
}

public sealed class AuditLogRecord
{
    public Guid AuditLogId { get; set; }
    public Guid? ActorUserId { get; set; }
    public string? ActorName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public Guid? HotelId { get; set; }
    public string? HotelName { get; set; }
    public string? CorrelationId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? BeforeValue { get; set; }
    public string? AfterValue { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}
