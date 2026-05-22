using System.Security.Cryptography;
using AtithiSuite.Application.DTOs.Auth;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Configuration;

namespace AtithiSuite.Application.Services;

public interface IIdentityAccessService
{
    Task<PagedResponse<SecurityUserDto>> ListUsersAsync(SecurityUserListQuery query, CancellationToken cancellationToken = default);
    Task<SecurityUserDetailDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Guid> SaveUserAsync(Guid? userId, SecurityUserSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task SetUserRolesAsync(Guid userId, IReadOnlyList<int> roleIds, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task LockUserAsync(Guid userId, string? reason, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task UnlockUserAsync(Guid userId, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task ResetUserPasswordAsync(Guid userId, AdminResetPasswordRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SecurityRoleDto>> ListRolesAsync(CancellationToken cancellationToken = default);
    Task<int> SaveRoleAsync(int? roleId, SecurityRoleSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PermissionDto>> ListPermissionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PermissionDto>> GetRolePermissionsAsync(int roleId, CancellationToken cancellationToken = default);
    Task SetRolePermissionsAsync(int roleId, RolePermissionSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuPermissionDto>> ListMenusAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuPermissionDto>> GetRoleMenusAsync(int roleId, CancellationToken cancellationToken = default);
    Task SetRoleMenusAsync(int roleId, RoleMenuPermissionSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelAccessDto>> GetHotelAccessAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SetHotelAccessAsync(Guid userId, HotelAccessSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<PagedResponse<CustomerAccountDto>> ListCustomerAccountsAsync(SecurityListCommand query, CancellationToken cancellationToken = default);
    Task<PagedResponse<LoginActivityDto>> ListLoginActivityAsync(LoginActivityListCommand query, CancellationToken cancellationToken = default);
    Task<PagedResponse<UserSessionDto>> ListSessionsAsync(SecurityListCommand query, CancellationToken cancellationToken = default);
    Task RevokeSessionAsync(Guid sessionId, RevokeSessionRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<PagedResponse<AuditLogDto>> ListAuditLogsAsync(AuditLogListCommand query, CancellationToken cancellationToken = default);
}

public sealed class IdentityAccessService : IIdentityAccessService
{
    private readonly IIdentityAccessRepository _repository;
    private readonly IAuditLogService? _auditLogService;

    public IdentityAccessService(IIdentityAccessRepository repository, IAuditLogService? auditLogService = null)
    {
        _repository = repository;
        _auditLogService = auditLogService;
    }

    public async Task<PagedResponse<SecurityUserDto>> ListUsersAsync(SecurityUserListQuery query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListUsersAsync(new SecurityUserListCommand
        {
            Search = Normalize(query.Search),
            UserType = Normalize(query.UserType),
            Status = Normalize(query.Status),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        }, cancellationToken);

        return Page(result, query.PageNumber, query.PageSize, x => new SecurityUserDto
        {
            UserId = x.UserId,
            FullName = x.FullName,
            UserName = x.UserName,
            Email = x.Email,
            MobileNumber = x.MobileNumber,
            UserType = x.UserType,
            Status = x.Status,
            LastLoginOnUtc = x.LastLoginOnUtc,
            IsMfaEnabled = x.IsMfaEnabled,
            AccessFailedCount = x.AccessFailedCount,
            PasswordChangedOnUtc = x.PasswordChangedOnUtc,
            CreatedOnUtc = x.CreatedOnUtc,
            LastActivityOnUtc = x.LastActivityOnUtc,
            LockoutEndUtc = x.LockoutEndUtc,
            Roles = x.Roles,
            PrimaryHotel = x.PrimaryHotel,
            Department = x.Department
        });
    }

    public async Task<SecurityUserDetailDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var detail = await _repository.GetSecurityUserAsync(userId, cancellationToken);
        if (detail is null) return null;

        return new SecurityUserDetailDto
        {
            User = AuthService.MapUser(new IdentityContextRecord
            {
                User = detail.User,
                Roles = detail.Roles,
                Hotels = detail.HotelAccess,
                Permissions = [],
                Menus = []
            }),
            Roles = detail.Roles.Select(Map).ToList(),
            HotelAccess = detail.HotelAccess.Select(Map).ToList()
        };
    }

    public async Task<Guid> SaveUserAsync(Guid? userId, SecurityUserSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName)) throw new IdentityAccessValidationException("Full name is required.");
        if (string.IsNullOrWhiteSpace(request.Email)) throw new IdentityAccessValidationException("Email is required.");
        if (userId is null && string.IsNullOrWhiteSpace(request.Password)) throw new IdentityAccessValidationException("Password is required for new users.");
        if (!string.IsNullOrWhiteSpace(request.Password) && request.Password.Length < 10) throw new IdentityAccessValidationException("Password must be at least 10 characters.");

        var savedUserId = await _repository.SaveUserAsync(new SecurityUserSaveCommand
        {
            UserId = userId,
            UserType = request.UserType,
            UserName = string.IsNullOrWhiteSpace(request.UserName) ? request.Email : request.UserName,
            Email = request.Email,
            MobileNumber = Normalize(request.MobileNumber),
            PasswordHash = string.IsNullOrWhiteSpace(request.Password) ? null : BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12),
            FullName = request.FullName,
            IsMfaEnabled = request.IsMfaEnabled,
            Status = request.Status,
            ActorUserId = actorUserId
        }, cancellationToken);

        if (request.RoleIds.Count > 0)
        {
            await _repository.SetUserRolesAsync(savedUserId, request.RoleIds, actorUserId, cancellationToken);
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "Users", userId.HasValue ? AuditLogWriter.Update : AuditLogWriter.Create, actorUserId, entityId: savedUserId, newValue: new
        {
            savedUserId,
            request.UserType,
            request.UserName,
            request.Email,
            request.FullName,
            request.IsMfaEnabled,
            request.Status,
            request.RoleIds
        }, cancellationToken: cancellationToken);

        return savedUserId;
    }

    public async Task SetUserRolesAsync(Guid userId, IReadOnlyList<int> roleIds, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        await _repository.SetUserRolesAsync(userId, roleIds, actorUserId, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Users", AuditLogWriter.Update, actorUserId, entityId: userId, newValue: new { userId, roleIds }, cancellationToken: cancellationToken);
    }

    public async Task LockUserAsync(Guid userId, string? reason, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        await _repository.SetUserStatusAsync(userId, "Locked", actorUserId, Normalize(reason), cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Users", AuditLogWriter.StatusChange, actorUserId, entityId: userId, newValue: new { userId, Status = "Locked", Reason = reason }, cancellationToken: cancellationToken);
    }

    public async Task UnlockUserAsync(Guid userId, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        await _repository.SetUserStatusAsync(userId, "Active", actorUserId, cancellationToken: cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Users", AuditLogWriter.StatusChange, actorUserId, entityId: userId, newValue: new { userId, Status = "Active" }, cancellationToken: cancellationToken);
    }

    public async Task ResetUserPasswordAsync(Guid userId, AdminResetPasswordRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        if (request.TemporaryPassword.Length < 10) throw new IdentityAccessValidationException("Temporary password must be at least 10 characters.");
        await _repository.UpdatePasswordAsync(new PasswordUpdateCommand
        {
            UserId = userId,
            ActorUserId = actorUserId,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.TemporaryPassword, workFactor: 12)
        }, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Users", AuditLogWriter.Update, actorUserId, entityId: userId, newValue: new { userId, PasswordReset = true }, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<SecurityRoleDto>> ListRolesAsync(CancellationToken cancellationToken = default) =>
        (await _repository.ListRolesAsync(cancellationToken)).Select(Map).ToList();

    public async Task<int> SaveRoleAsync(int? roleId, SecurityRoleSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var savedRoleId = await _repository.SaveRoleAsync(new SecurityRoleSaveCommand
        {
            RoleId = roleId,
            RoleCode = request.RoleCode,
            RoleName = request.RoleName,
            Description = request.Description,
            IsSystemRole = request.IsSystemRole,
            Status = request.Status,
            ActorUserId = actorUserId
        }, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Roles", roleId.HasValue ? AuditLogWriter.Update : AuditLogWriter.Create, actorUserId, entityId: savedRoleId, newValue: request, cancellationToken: cancellationToken);
        return savedRoleId;
    }

    public async Task<IReadOnlyList<PermissionDto>> ListPermissionsAsync(CancellationToken cancellationToken = default) =>
        (await _repository.ListPermissionsAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<PermissionDto>> GetRolePermissionsAsync(int roleId, CancellationToken cancellationToken = default) =>
        (await _repository.GetRolePermissionsAsync(roleId, cancellationToken)).Select(Map).ToList();

    public async Task SetRolePermissionsAsync(int roleId, RolePermissionSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        await _repository.SetRolePermissionsAsync(
            roleId,
            request.Permissions.Select(x => new RolePermissionSetRecord { PermissionId = x.PermissionId, CanAccess = x.CanAccess }).ToList(),
            actorUserId,
            cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Roles", AuditLogWriter.Update, actorUserId, entityId: roleId, newValue: new { roleId, request.Permissions }, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<MenuPermissionDto>> ListMenusAsync(CancellationToken cancellationToken = default) =>
        BuildMenuTree((await _repository.ListMenusAsync(cancellationToken)).Select(Map).ToList());

    public async Task<IReadOnlyList<MenuPermissionDto>> GetRoleMenusAsync(int roleId, CancellationToken cancellationToken = default) =>
        BuildMenuTree((await _repository.GetRoleMenuPermissionsAsync(roleId, cancellationToken)).Select(Map).ToList());

    public async Task SetRoleMenusAsync(int roleId, RoleMenuPermissionSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        await _repository.SetRoleMenuPermissionsAsync(
            roleId,
            request.Menus.Select(x => new MenuPermissionSetRecord
            {
                MenuId = x.MenuId,
                CanView = x.CanView,
                CanAdd = x.CanAdd,
                CanEdit = x.CanEdit,
                CanDelete = x.CanDelete,
                CanApprove = x.CanApprove,
                CanExport = x.CanExport
            }).ToList(),
            actorUserId,
            cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Roles", AuditLogWriter.Update, actorUserId, entityId: roleId, newValue: new { roleId, request.Menus }, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<HotelAccessDto>> GetHotelAccessAsync(Guid userId, CancellationToken cancellationToken = default) =>
        (await _repository.GetHotelAccessAsync(userId, cancellationToken)).Select(Map).ToList();

    public async Task SetHotelAccessAsync(Guid userId, HotelAccessSaveRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        await _repository.SetHotelAccessAsync(
            userId,
            request.Hotels.Select(x => new HotelAccessSetRecord
            {
                HotelId = x.HotelId,
                EmployeeId = Normalize(x.EmployeeId),
                DepartmentId = x.DepartmentId,
                Designation = Normalize(x.Designation),
                CanAccessHotel = x.CanAccessHotel,
                IsPrimaryHotel = x.IsPrimaryHotel
            }).ToList(),
            actorUserId,
            cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Users", AuditLogWriter.Update, actorUserId, entityId: userId, newValue: new { userId, request.Hotels }, cancellationToken: cancellationToken);
    }

    public async Task<PagedResponse<CustomerAccountDto>> ListCustomerAccountsAsync(SecurityListCommand query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListCustomerAccountsAsync(query, cancellationToken);
        return Page(result, query.PageNumber, query.PageSize, x => new CustomerAccountDto
        {
            CustomerAccountId = x.CustomerAccountId,
            UserId = x.UserId,
            CustomerId = x.CustomerId,
            GuestId = x.GuestId,
            MobileNumber = x.MobileNumber,
            Email = x.Email,
            IsMobileVerified = x.IsMobileVerified,
            IsEmailVerified = x.IsEmailVerified,
            Status = x.Status,
            LastLoginOnUtc = x.LastLoginOnUtc,
            CreatedOnUtc = x.CreatedOnUtc
        });
    }

    public async Task<PagedResponse<LoginActivityDto>> ListLoginActivityAsync(LoginActivityListCommand query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListLoginActivityAsync(query, cancellationToken);
        return Page(result, query.PageNumber, query.PageSize, x => new LoginActivityDto
        {
            Id = x.Id,
            UserId = x.UserId,
            FullName = x.FullName,
            CustomerAccountId = x.CustomerAccountId,
            LoginType = x.LoginType,
            LoginIdentifier = x.LoginIdentifier,
            IpAddress = x.IpAddress,
            UserAgent = x.UserAgent,
            DeviceId = x.DeviceId,
            LoginStatus = x.LoginStatus,
            FailureReason = x.FailureReason,
            CreatedOnUtc = x.CreatedOnUtc
        });
    }

    public async Task<PagedResponse<UserSessionDto>> ListSessionsAsync(SecurityListCommand query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListUserSessionsAsync(query, cancellationToken);
        return Page(result, query.PageNumber, query.PageSize, x => new UserSessionDto
        {
            SessionId = x.SessionId,
            UserId = x.UserId,
            FullName = x.FullName,
            CustomerAccountId = x.CustomerAccountId,
            SessionType = x.SessionType,
            IpAddress = x.IpAddress,
            UserAgent = x.UserAgent,
            DeviceId = x.DeviceId,
            StartedOnUtc = x.StartedOnUtc,
            LastActivityOnUtc = x.LastActivityOnUtc,
            ExpiresOnUtc = x.ExpiresOnUtc,
            RevokedOnUtc = x.RevokedOnUtc,
            RevokeReason = x.RevokeReason,
            Status = x.Status
        });
    }

    public Task RevokeSessionAsync(Guid sessionId, RevokeSessionRequest request, Guid? actorUserId, CancellationToken cancellationToken = default) =>
        _repository.RevokeSessionAsync(sessionId, request.Reason, actorUserId, cancellationToken);

    public async Task<PagedResponse<AuditLogDto>> ListAuditLogsAsync(AuditLogListCommand query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListAuditLogsAsync(query, cancellationToken);
        return Page(result, query.PageNumber, query.PageSize, x => new AuditLogDto
        {
            AuditLogId = x.AuditLogId,
            ActorUserId = x.ActorUserId,
            ActorName = x.ActorName,
            Action = x.Action,
            EntityName = x.EntityName,
            EntityId = x.EntityId,
            HotelId = x.HotelId,
            HotelName = x.HotelName,
            CorrelationId = x.CorrelationId,
            IpAddress = x.IpAddress,
            UserAgent = x.UserAgent,
            BeforeValue = x.BeforeValue,
            AfterValue = x.AfterValue,
            CreatedOnUtc = x.CreatedOnUtc
        });
    }

    private static PagedResponse<TDto> Page<TRecord, TDto>(IdentityPagedResult<TRecord> result, int pageNumber, int pageSize, Func<TRecord, TDto> map) => new()
    {
        Items = result.Items.Select(map).ToList(),
        TotalCount = result.TotalCount,
        PageNumber = pageNumber,
        PageSize = pageSize
    };

    private static SecurityRoleDto Map(SecurityRoleRecord role) => new()
    {
        RoleId = role.RoleId,
        RoleCode = role.RoleCode,
        RoleName = role.RoleName,
        Description = role.Description,
        IsSystemRole = role.IsSystemRole,
        Status = role.Status,
        UserCount = role.UserCount,
        PermissionCount = role.PermissionCount
    };

    private static SecurityRoleDto Map(IdentityRoleRecord role) => new()
    {
        RoleId = role.RoleId,
        RoleCode = role.RoleCode,
        RoleName = role.RoleName
    };

    private static PermissionDto Map(IdentityPermissionRecord permission) => new()
    {
        PermissionId = permission.PermissionId,
        PermissionCode = permission.PermissionCode,
        PermissionName = permission.PermissionName,
        ModuleName = permission.ModuleName,
        Description = permission.Description,
        DisplayOrder = permission.DisplayOrder,
        Status = permission.Status
    };

    private static PermissionDto Map(RolePermissionRecord permission)
    {
        var dto = Map((IdentityPermissionRecord)permission);
        dto.CanAccess = permission.CanAccess;
        return dto;
    }

    private static MenuPermissionDto Map(MenuPermissionRecord menu) => new()
    {
        MenuId = menu.MenuId,
        ParentMenuId = menu.ParentMenuId,
        MenuCode = menu.MenuCode,
        MenuName = menu.MenuName,
        RoutePath = menu.RoutePath,
        Icon = menu.Icon,
        ModuleName = menu.ModuleName,
        DisplayOrder = menu.DisplayOrder,
        CanView = menu.CanView,
        CanAdd = menu.CanAdd,
        CanEdit = menu.CanEdit,
        CanDelete = menu.CanDelete,
        CanApprove = menu.CanApprove,
        CanExport = menu.CanExport
    };

    private static HotelAccessDto Map(HotelAccessRecord access) => new()
    {
        HotelId = access.HotelId,
        HotelName = access.HotelName,
        AssignmentId = access.AssignmentId,
        EmployeeId = access.EmployeeId,
        DepartmentId = access.DepartmentId,
        DepartmentName = access.DepartmentName,
        Designation = access.Designation,
        CanAccessHotel = access.CanAccessHotel,
        IsPrimaryHotel = access.IsPrimaryHotel,
        Status = access.Status
    };

    private static IReadOnlyList<MenuPermissionDto> BuildMenuTree(IReadOnlyList<MenuPermissionDto> menus)
    {
        var byParent = menus.Where(x => x.ParentMenuId is not null).GroupBy(x => x.ParentMenuId!.Value).ToDictionary(x => x.Key, x => x.OrderBy(y => y.DisplayOrder).ThenBy(y => y.MenuName).ToList());
        foreach (var menu in menus)
        {
            if (byParent.TryGetValue(menu.MenuId, out var children))
            {
                menu.Children = children;
            }
        }

        return menus.Where(x => x.ParentMenuId is null).OrderBy(x => x.DisplayOrder).ThenBy(x => x.MenuName).ToList();
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public interface ICustomerAuthService
{
    Task<CustomerOtpRequestResponse> RequestOtpAsync(CustomerOtpRequestDto request, CancellationToken cancellationToken = default);
    Task<AuthResponse?> VerifyOtpAsync(CustomerOtpVerifyRequest request, LoginRequest context, CancellationToken cancellationToken = default);
    Task<AuthResponse?> RefreshAsync(string? refreshToken, LoginRequest context, CancellationToken cancellationToken = default);
    Task RevokeTokenAsync(string? refreshToken, CancellationToken cancellationToken = default);
    Task<UserDto?> GetMeAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class CustomerAuthService : ICustomerAuthService
{
    private readonly IIdentityAccessRepository _repository;
    private readonly IJwtService _jwtService;
    private readonly IConfiguration _configuration;

    public CustomerAuthService(IIdentityAccessRepository repository, IJwtService jwtService, IConfiguration configuration)
    {
        _repository = repository;
        _jwtService = jwtService;
        _configuration = configuration;
    }

    public async Task<CustomerOtpRequestResponse> RequestOtpAsync(CustomerOtpRequestDto request, CancellationToken cancellationToken = default)
    {
        var mobile = Normalize(request.MobileNumber);
        var email = Normalize(request.Email);
        if (mobile is null && email is null) throw new IdentityAccessValidationException("Mobile number or email is required.");

        var otp = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        var expires = DateTime.UtcNow.AddMinutes(ReadInt("Identity:OtpMinutes", 5));
        var created = await _repository.CreateCustomerOtpAsync(new CustomerOtpCreateCommand
        {
            MobileNumber = mobile,
            Email = email,
            Purpose = string.IsNullOrWhiteSpace(request.Purpose) ? "Login" : request.Purpose,
            OtpHash = SecurityTokenHasher.Hash(otp),
            ExpiresOnUtc = expires
        }, cancellationToken);

        await _repository.RecordLoginActivityAsync(new LoginActivityCreateCommand
        {
            LoginType = "CustomerOtp",
            LoginIdentifier = mobile ?? email,
            LoginStatus = "Success",
            FailureReason = "OTP requested"
        }, cancellationToken);

        return new CustomerOtpRequestResponse
        {
            OtpRequestId = created.OtpRequestId,
            ExpiresOnUtc = created.ExpiresOnUtc,
            DeliveryStatus = "Queued",
            DevelopmentOtp = ReadBool("Identity:ExposeDevelopmentSecrets", false) ? otp : null
        };
    }

    public async Task<AuthResponse?> VerifyOtpAsync(CustomerOtpVerifyRequest request, LoginRequest context, CancellationToken cancellationToken = default)
    {
        var otp = await _repository.GetCustomerOtpAsync(request.OtpRequestId, cancellationToken);
        if (otp is null || otp.IsUsed || otp.ExpiresOnUtc <= DateTime.UtcNow || otp.AttemptCount >= ReadInt("Identity:OtpMaxAttempts", 5))
        {
            return null;
        }

        var isValid = SecurityTokenHasher.Hash(request.Otp.Trim()) == otp.OtpHash;
        await _repository.MarkCustomerOtpAttemptAsync(request.OtpRequestId, isValid, cancellationToken);
        if (!isValid)
        {
            await _repository.RecordLoginActivityAsync(new LoginActivityCreateCommand
            {
                LoginType = "CustomerOtp",
                LoginIdentifier = otp.MobileNumber ?? otp.Email,
                LoginStatus = "Failed",
                FailureReason = "Invalid OTP",
                IpAddress = context.IpAddress(),
                UserAgent = context.UserAgent(),
                DeviceId = context.DeviceId
            }, cancellationToken);
            return null;
        }

        var account = await _repository.GetOrCreateCustomerAccountAsync(otp.MobileNumber, otp.Email, cancellationToken);
        if (account.UserId is null) return null;

        var rawRefresh = _jwtService.GenerateRefreshToken();
        var tokenHash = SecurityTokenHasher.Hash(rawRefresh);
        var expires = DateTime.UtcNow.AddDays(ReadInt("Jwt:RefreshTokenDays", 7));
        await _repository.CreateRefreshTokenAsync(new RefreshTokenCreateCommand
        {
            UserId = account.UserId,
            CustomerAccountId = account.CustomerAccountId,
            TokenHash = tokenHash,
            DeviceId = context.DeviceId,
            DeviceName = context.DeviceName,
            IpAddress = context.IpAddress(),
            UserAgent = context.UserAgent(),
            ExpiresOnUtc = expires
        }, cancellationToken);

        await _repository.CreateSessionAsync(new UserSessionCreateCommand
        {
            UserId = account.UserId,
            CustomerAccountId = account.CustomerAccountId,
            SessionType = "CustomerWeb",
            DeviceId = context.DeviceId,
            IpAddress = context.IpAddress(),
            UserAgent = context.UserAgent(),
            ExpiresOnUtc = expires
        }, cancellationToken);

        await _repository.RecordLoginActivityAsync(new LoginActivityCreateCommand
        {
            UserId = account.UserId,
            CustomerAccountId = account.CustomerAccountId,
            LoginType = "CustomerOtp",
            LoginIdentifier = otp.MobileNumber ?? otp.Email,
            LoginStatus = "Success",
            IpAddress = context.IpAddress(),
            UserAgent = context.UserAgent(),
            DeviceId = context.DeviceId
        }, cancellationToken);

        return await BuildCustomerAuthResponseAsync(account.UserId.Value, account.CustomerAccountId, rawRefresh, cancellationToken);
    }

    public async Task<AuthResponse?> RefreshAsync(string? refreshToken, LoginRequest context, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return null;

        var tokenHash = SecurityTokenHasher.Hash(refreshToken);
        var stored = await _repository.GetRefreshTokenAsync(tokenHash, cancellationToken)
            ?? await _repository.GetRefreshTokenAsync(refreshToken, cancellationToken);
        if (stored is null || !stored.IsActive || stored.UserId is null || stored.CustomerAccountId is null) return null;

        var newRawRefresh = _jwtService.GenerateRefreshToken();
        var newHash = SecurityTokenHasher.Hash(newRawRefresh);
        await _repository.RevokeRefreshTokenAsync(stored.TokenHash, newHash, cancellationToken);
        await _repository.CreateRefreshTokenAsync(new RefreshTokenCreateCommand
        {
            UserId = stored.UserId,
            CustomerAccountId = stored.CustomerAccountId,
            TokenHash = newHash,
            DeviceId = context.DeviceId,
            DeviceName = context.DeviceName,
            IpAddress = context.IpAddress(),
            UserAgent = context.UserAgent(),
            ExpiresOnUtc = DateTime.UtcNow.AddDays(ReadInt("Jwt:RefreshTokenDays", 7))
        }, cancellationToken);

        return await BuildCustomerAuthResponseAsync(stored.UserId.Value, stored.CustomerAccountId.Value, newRawRefresh, cancellationToken);
    }

    public async Task RevokeTokenAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        var tokenHash = SecurityTokenHasher.Hash(refreshToken);
        var stored = await _repository.GetRefreshTokenAsync(tokenHash, cancellationToken)
            ?? await _repository.GetRefreshTokenAsync(refreshToken, cancellationToken);
        if (stored is null) return;
        await _repository.RevokeRefreshTokenAsync(stored.TokenHash, null, cancellationToken);
    }

    public async Task<UserDto?> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var context = await _repository.GetContextAsync(userId, cancellationToken);
        return context is null ? null : AuthService.MapUser(context);
    }

    private async Task<AuthResponse?> BuildCustomerAuthResponseAsync(Guid userId, Guid customerAccountId, string refreshToken, CancellationToken cancellationToken)
    {
        var context = await _repository.GetContextAsync(userId, cancellationToken);
        if (context is null) return null;

        var user = new User
        {
            UserId = context.User.UserId,
            FirstName = context.User.FirstName,
            LastName = context.User.LastName,
            Email = context.User.Email,
            PasswordHash = context.User.PasswordHash,
            IsActive = context.User.IsActive
        };
        var roles = context.Roles.Select(x => x.RoleName).ToList();
        var permissions = context.Permissions.Select(x => x.PermissionCode).ToList();

        return new AuthResponse
        {
            AccessToken = _jwtService.GenerateJwtToken(user, roles, permissions, "Customer", customerAccountId),
            RefreshToken = refreshToken,
            User = AuthService.MapUser(context)
        };
    }

    private int ReadInt(string key, int fallback) => int.TryParse(_configuration[key], out var value) ? value : fallback;
    private bool ReadBool(string key, bool fallback) => bool.TryParse(_configuration[key], out var value) ? value : fallback;
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class IdentityAccessValidationException : Exception
{
    public IdentityAccessValidationException(string message) : base(message)
    {
    }
}
