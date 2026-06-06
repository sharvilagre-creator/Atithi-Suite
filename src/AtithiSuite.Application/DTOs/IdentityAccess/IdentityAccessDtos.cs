using AtithiSuite.Application.DTOs.Auth;

namespace AtithiSuite.Application.DTOs.IdentityAccess;

public sealed class PagedResponse<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class SecurityUserListQuery
{
    public string? Search { get; set; }
    public string? UserType { get; set; }
    public string? ExcludeUserType { get; set; }
    public string? Status { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class SecurityUserDto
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
}

public sealed class SecurityUserDetailDto
{
    public UserDto User { get; set; } = new();
    public IReadOnlyList<SecurityRoleDto> Roles { get; set; } = [];
    public IReadOnlyList<HotelAccessDto> HotelAccess { get; set; } = [];
}

public sealed class SecurityUserSaveRequest
{
    public string FullName { get; set; } = string.Empty;
    public string UserType { get; set; } = "Staff";
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? Password { get; set; }
    public bool IsMfaEnabled { get; set; }
    public string Status { get; set; } = "Active";
    public IReadOnlyList<int> RoleIds { get; set; } = [];
}

public sealed class SecurityRoleDto
{
    public int RoleId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; }
    public string Status { get; set; } = "Active";
    public int SecurityRank { get; set; }
    public int UserCount { get; set; }
    public int PermissionCount { get; set; }
}

public sealed class SecurityRoleSaveRequest
{
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; }
    public string Status { get; set; } = "Active";
    public int? SecurityRank { get; set; }
}

public sealed class PermissionDto
{
    public Guid PermissionId { get; set; }
    public string PermissionCode { get; set; } = string.Empty;
    public string PermissionName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public bool CanAccess { get; set; }
}

public sealed class RolePermissionSaveRequest
{
    public IReadOnlyList<RolePermissionSelectionDto> Permissions { get; set; } = [];
}

public sealed class RolePermissionSelectionDto
{
    public Guid PermissionId { get; set; }
    public bool CanAccess { get; set; }
}

public sealed class MenuPermissionDto
{
    public Guid MenuId { get; set; }
    public Guid? ParentMenuId { get; set; }
    public string MenuCode { get; set; } = string.Empty;
    public string MenuName { get; set; } = string.Empty;
    public string? RoutePath { get; set; }
    public string? Icon { get; set; }
    public string? ModuleName { get; set; }
    public int DisplayOrder { get; set; }
    public bool CanView { get; set; }
    public bool CanAdd { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public bool CanApprove { get; set; }
    public bool CanExport { get; set; }
    public IReadOnlyList<MenuPermissionDto> Children { get; set; } = [];
}

public sealed class RoleMenuPermissionSaveRequest
{
    public IReadOnlyList<MenuPermissionSelectionDto> Menus { get; set; } = [];
}

public sealed class MenuPermissionSelectionDto
{
    public Guid MenuId { get; set; }
    public bool CanView { get; set; }
    public bool CanAdd { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public bool CanApprove { get; set; }
    public bool CanExport { get; set; }
}

public sealed class HotelAccessDto
{
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public Guid? AssignmentId { get; set; }
    public string? EmployeeId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? Designation { get; set; }
    public bool CanAccessHotel { get; set; }
    public bool IsPrimaryHotel { get; set; }
    public string? Status { get; set; }
}

public sealed class HotelAccessSaveRequest
{
    public IReadOnlyList<HotelAccessSelectionDto> Hotels { get; set; } = [];
}

public sealed class HotelAccessSelectionDto
{
    public Guid HotelId { get; set; }
    public string? EmployeeId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Designation { get; set; }
    public bool CanAccessHotel { get; set; }
    public bool IsPrimaryHotel { get; set; }
}

public sealed class CustomerOtpRequestDto
{
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string Purpose { get; set; } = "Login";
}

public sealed class CustomerOtpRequestResponse
{
    public Guid OtpRequestId { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
    public string DeliveryStatus { get; set; } = "Queued";
    public string? DevelopmentOtp { get; set; }
}

public sealed class CustomerOtpVerifyRequest
{
    public Guid OtpRequestId { get; set; }
    public string Otp { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
    public string? DeviceName { get; set; }
}

public sealed class PasswordResetRequestDto
{
    public string Identifier { get; set; } = string.Empty;
    public Dictionary<string, string?> Metadata { get; set; } = new();
}

public sealed class PasswordResetRequestResponse
{
    public Guid? PasswordResetTokenId { get; set; }
    public DateTime? ExpiresOnUtc { get; set; }
    public string DeliveryStatus { get; set; } = "Queued";
    public string? DevelopmentResetToken { get; set; }
}

public sealed class PasswordResetConfirmRequest
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class AdminResetPasswordRequest
{
    public string TemporaryPassword { get; set; } = string.Empty;
}

public sealed class UserLockRequest
{
    public string? Reason { get; set; }
}

public sealed class CustomerAccountDto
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
}

public sealed class LoginActivityDto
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
}

public sealed class UserSessionDto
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
}

public sealed class RevokeSessionRequest
{
    public string? Reason { get; set; }
}

public sealed class AuditLogDto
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
}
