using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryIdentityAccessRepository : IIdentityAccessRepository
{
    private readonly TestDataStore _store;

    public InMemoryIdentityAccessRepository(TestDataStore store) => _store = store;

    public Task<IdentityUserRecord?> GetUserByIdentifierAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var user = _store.Users.FirstOrDefault(row =>
            Same(row.Email, identifier) ||
            Same(row.Phone, identifier) ||
            Same($"{row.FirstName}.{row.LastName}".Trim('.'), identifier));
        return Task.FromResult(user is null ? null : ToIdentityUser(user));
    }

    public Task<IdentityUserRecord?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = _store.Users.FirstOrDefault(row => row.UserId == userId);
        return Task.FromResult(user is null ? null : ToIdentityUser(user));
    }

    public Task<IReadOnlyList<IdentityRoleRecord>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<IdentityRoleRecord>>(RolesForUser(userId).Select(ToIdentityRole).ToList());

    public Task<IReadOnlyList<IdentityPermissionRecord>> GetUserPermissionsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<IdentityPermissionRecord>>([]);

    public Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<IdentityContextRecord?> GetContextAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = _store.Users.FirstOrDefault(row => row.UserId == userId);
        if (user is null) return Task.FromResult<IdentityContextRecord?>(null);

        var context = new IdentityContextRecord
        {
            User = ToIdentityUser(user),
            Roles = RolesForUser(userId).Select(ToIdentityRole).ToList(),
            Permissions = [],
            Hotels = HotelAccessForUser(userId).Select(row => new IdentityHotelAccessRecord
            {
                HotelId = row.HotelId,
                HotelName = row.HotelName,
                IsPrimaryHotel = row.IsPrimaryHotel,
                CanAccessHotel = row.CanAccessHotel,
                DepartmentId = row.DepartmentId,
                DepartmentName = row.DepartmentName,
                EmployeeId = row.EmployeeId,
                Designation = row.Designation
            }).ToList(),
            Menus = []
        };
        return Task.FromResult<IdentityContextRecord?>(context);
    }

    public Task RecordLoginActivityAsync(LoginActivityCreateCommand command, CancellationToken cancellationToken = default)
    {
        _store.LoginActivities.Add(new LoginActivityRecord
        {
            Id = Guid.NewGuid(),
            UserId = command.UserId,
            CustomerAccountId = command.CustomerAccountId,
            LoginType = command.LoginType,
            LoginIdentifier = command.LoginIdentifier,
            IpAddress = command.IpAddress,
            UserAgent = command.UserAgent,
            DeviceId = command.DeviceId,
            LoginStatus = command.LoginStatus,
            FailureReason = command.FailureReason,
            CreatedOnUtc = DateTime.UtcNow
        });
        return Task.CompletedTask;
    }

    public Task RecordFailedLoginAsync(Guid userId, int threshold, int lockoutMinutes, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task RecordSuccessfulLoginAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<Guid> CreateRefreshTokenAsync(RefreshTokenCreateCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        if (command.UserId.HasValue)
        {
            _store.RefreshTokens.Add(new RefreshToken
            {
                RefreshTokenId = id,
                UserId = command.UserId.Value,
                Token = command.TokenHash,
                ExpiresAt = command.ExpiresOnUtc,
                CreatedAt = DateTime.UtcNow
            });
        }

        return Task.FromResult(id);
    }

    public Task<IdentityRefreshTokenRecord?> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        var row = _store.RefreshTokens.FirstOrDefault(item => item.Token == tokenHash);
        if (row is null) return Task.FromResult<IdentityRefreshTokenRecord?>(null);
        return Task.FromResult<IdentityRefreshTokenRecord?>(new IdentityRefreshTokenRecord
        {
            RefreshTokenId = row.RefreshTokenId,
            UserId = row.UserId,
            TokenHash = row.Token,
            ExpiresOnUtc = row.ExpiresAt,
            RevokedOnUtc = row.RevokedAt,
            CreatedOnUtc = row.CreatedAt
        });
    }

    public Task RevokeRefreshTokenAsync(string tokenHash, string? replacedByTokenHash = null, CancellationToken cancellationToken = default)
    {
        var row = _store.RefreshTokens.FirstOrDefault(item => item.Token == tokenHash);
        if (row is not null)
        {
            row.RevokedAt = DateTime.UtcNow;
            row.ReplacedBy = replacedByTokenHash;
        }

        return Task.CompletedTask;
    }

    public Task RevokeAllRefreshTokensForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        foreach (var row in _store.RefreshTokens.Where(item => item.UserId == userId && item.RevokedAt is null))
        {
            row.RevokedAt = DateTime.UtcNow;
        }

        return Task.CompletedTask;
    }

    public Task<StaffMfaChallengeCreateRecord> CreateStaffMfaChallengeAsync(StaffMfaChallengeCreateCommand command, CancellationToken cancellationToken = default)
    {
        var row = new StaffMfaChallengeRecord
        {
            MfaChallengeId = Guid.NewGuid(),
            UserId = command.UserId,
            OtpHash = command.OtpHash,
            ExpiresOnUtc = command.ExpiresOnUtc,
            DeviceId = command.DeviceId,
            IpAddress = command.IpAddress,
            UserAgent = command.UserAgent,
            CreatedOnUtc = DateTime.UtcNow
        };
        _store.StaffMfaChallenges.Add(row);
        return Task.FromResult<StaffMfaChallengeCreateRecord>(row);
    }

    public Task<StaffMfaChallengeRecord?> GetStaffMfaChallengeAsync(Guid mfaChallengeId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.StaffMfaChallenges.FirstOrDefault(row => row.MfaChallengeId == mfaChallengeId));

    public Task MarkStaffMfaAttemptAsync(Guid mfaChallengeId, bool isVerified, CancellationToken cancellationToken = default)
    {
        var row = _store.StaffMfaChallenges.FirstOrDefault(item => item.MfaChallengeId == mfaChallengeId);
        if (row is not null)
        {
            row.AttemptCount++;
            row.IsUsed = isVerified;
            row.VerifiedOnUtc = isVerified ? DateTime.UtcNow : row.VerifiedOnUtc;
        }

        return Task.CompletedTask;
    }

    public Task<Guid> CreateSessionAsync(UserSessionCreateCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        _store.UserSessions.Add(new UserSessionRecord
        {
            SessionId = id,
            UserId = command.UserId,
            CustomerAccountId = command.CustomerAccountId,
            SessionType = command.SessionType,
            IpAddress = command.IpAddress,
            UserAgent = command.UserAgent,
            DeviceId = command.DeviceId,
            StartedOnUtc = DateTime.UtcNow,
            LastActivityOnUtc = DateTime.UtcNow,
            ExpiresOnUtc = command.ExpiresOnUtc,
            Status = "Active"
        });
        return Task.FromResult(id);
    }

    public Task<bool> HasHotelAccessAsync(Guid userId, Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(
            _store.Hotels.Any(row => row.HotelId == hotelId && row.OwnerId == userId && !row.IsDeleted) ||
            _store.HotelStaffAssignments.Any(row =>
                row.UserId == userId &&
                row.HotelId == hotelId &&
                row.CanAccessHotel &&
                Same(row.Status, "Active")));

    public Task<IdentityPagedResult<SecurityUserListRecord>> ListUsersAsync(SecurityUserListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _store.Users
            .Select(row => new { User = row, UserType = ToUserType(row.UserId) })
            .Where(row => MatchesSearch(command.Search, row.User.FirstName, row.User.LastName, row.User.Email, row.User.Phone))
            .Where(row => string.IsNullOrWhiteSpace(command.UserType) || Same(row.UserType, command.UserType))
            .Where(row => string.IsNullOrWhiteSpace(command.ExcludeUserType) || !Same(row.UserType, command.ExcludeUserType))
            .Where(row => string.IsNullOrWhiteSpace(command.Status) || Same(ToStatus(row.User), command.Status))
            .OrderBy(row => row.User.FirstName)
            .Select(row => new SecurityUserListRecord
            {
                UserId = row.User.UserId,
                FullName = FullName(row.User),
                Email = row.User.Email,
                MobileNumber = row.User.Phone,
                UserType = row.UserType,
                Status = ToStatus(row.User),
                CreatedOnUtc = row.User.CreatedAt,
                Roles = string.Join(", ", RolesForUser(row.User.UserId).Select(role => role.RoleName))
            })
            .ToList();
        return Task.FromResult(Paged(rows, command.PageNumber, command.PageSize));
    }

    public Task<SecurityUserDetailRecord?> GetSecurityUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = _store.Users.FirstOrDefault(row => row.UserId == userId);
        if (user is null) return Task.FromResult<SecurityUserDetailRecord?>(null);
        return Task.FromResult<SecurityUserDetailRecord?>(new SecurityUserDetailRecord
        {
            User = ToIdentityUser(user),
            Roles = RolesForUser(userId).Select(ToIdentityRole).ToList(),
            HotelAccess = HotelAccessForUser(userId).ToList()
        });
    }

    public Task<Guid> SaveUserAsync(SecurityUserSaveCommand command, CancellationToken cancellationToken = default)
    {
        var id = command.UserId.GetValueOrDefault(Guid.NewGuid());
        var user = _store.Users.FirstOrDefault(row => row.UserId == id);
        if (user is null)
        {
            user = new User { UserId = id, CreatedAt = DateTime.UtcNow };
            _store.Users.Add(user);
        }

        user.FirstName = command.FirstName ?? command.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? command.UserName;
        user.LastName = command.LastName;
        user.Email = command.Email;
        user.Phone = command.MobileNumber;
        user.PasswordHash = command.PasswordHash ?? user.PasswordHash;
        user.IsActive = Same(command.Status, "Active");
        return Task.FromResult(id);
    }

    public Task SetUserRolesAsync(Guid userId, IReadOnlyList<int> roleIds, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        _store.UserRoles.RemoveAll(row => row.UserId == userId);
        _store.UserRoles.AddRange(roleIds.Select(roleId => new UserRole { UserId = userId, RoleId = roleId }));
        return Task.CompletedTask;
    }

    public Task SetUserStatusAsync(Guid userId, string status, Guid? actorUserId, string? reason = null, CancellationToken cancellationToken = default)
    {
        var user = _store.Users.FirstOrDefault(row => row.UserId == userId);
        if (user is not null)
        {
            user.IsActive = Same(status, "Active");
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SecurityRoleRecord>> ListRolesAsync(Guid? actorUserId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SecurityRoleRecord>>(_store.Roles.Select(role => new SecurityRoleRecord
        {
            RoleId = role.RoleId,
            RoleCode = RoleCode(role),
            RoleName = role.RoleName,
            SecurityRank = role.RoleId,
            Status = "Active",
            UserCount = _store.UserRoles.Count(userRole => userRole.RoleId == role.RoleId)
        }).ToList());

    public Task<int> SaveRoleAsync(SecurityRoleSaveCommand command, CancellationToken cancellationToken = default)
    {
        var id = command.RoleId ?? NextInt(_store.Roles.Select(row => row.RoleId));
        var role = _store.Roles.FirstOrDefault(row => row.RoleId == id);
        if (role is null)
        {
            role = new Role { RoleId = id };
            _store.Roles.Add(role);
        }

        role.RoleName = string.IsNullOrWhiteSpace(command.RoleName) ? command.RoleCode : command.RoleName;
        return Task.FromResult(id);
    }

    public Task<IReadOnlyList<IdentityPermissionRecord>> ListPermissionsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<IdentityPermissionRecord>>([]);

    public Task<IReadOnlyList<RolePermissionRecord>> GetRolePermissionsAsync(int roleId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RolePermissionRecord>>([]);

    public Task SetRolePermissionsAsync(int roleId, IReadOnlyList<RolePermissionSetRecord> permissions, Guid? actorUserId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<IReadOnlyList<MenuPermissionRecord>> ListMenusAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MenuPermissionRecord>>([]);

    public Task<IReadOnlyList<MenuPermissionRecord>> GetRoleMenuPermissionsAsync(int roleId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MenuPermissionRecord>>([]);

    public Task SetRoleMenuPermissionsAsync(int roleId, IReadOnlyList<MenuPermissionSetRecord> menus, Guid? actorUserId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<IReadOnlyList<HotelAccessRecord>> GetHotelAccessAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<HotelAccessRecord>>(HotelAccessForUser(userId).ToList());

    public Task SetHotelAccessAsync(Guid userId, IReadOnlyList<HotelAccessSetRecord> hotels, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        _store.HotelStaffAssignments.RemoveAll(row => row.UserId == userId);
        _store.HotelStaffAssignments.AddRange(hotels.Select(row => new HotelStaffAssignment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            HotelId = row.HotelId,
            DepartmentId = row.DepartmentId,
            EmployeeId = row.EmployeeId,
            Designation = row.Designation,
            CanAccessHotel = row.CanAccessHotel,
            IsPrimaryHotel = row.IsPrimaryHotel,
            Status = "Active",
            CreatedBy = actorUserId,
            CreatedOnUtc = DateTime.UtcNow
        }));
        return Task.CompletedTask;
    }

    public Task<CustomerOtpCreateRecord> CreateCustomerOtpAsync(CustomerOtpCreateCommand command, CancellationToken cancellationToken = default)
    {
        var row = new CustomerOtpRecord
        {
            OtpRequestId = Guid.NewGuid(),
            MobileNumber = command.MobileNumber,
            Email = command.Email,
            OtpHash = command.OtpHash,
            Purpose = command.Purpose,
            ExpiresOnUtc = command.ExpiresOnUtc,
            CreatedOnUtc = DateTime.UtcNow
        };
        _store.CustomerOtps.Add(row);
        return Task.FromResult<CustomerOtpCreateRecord>(row);
    }

    public Task<CustomerOtpRecord?> GetCustomerOtpAsync(Guid otpRequestId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.CustomerOtps.FirstOrDefault(row => row.OtpRequestId == otpRequestId));

    public Task MarkCustomerOtpAttemptAsync(Guid otpRequestId, bool isVerified, CancellationToken cancellationToken = default)
    {
        var row = _store.CustomerOtps.FirstOrDefault(item => item.OtpRequestId == otpRequestId);
        if (row is not null)
        {
            row.AttemptCount++;
            row.IsUsed = isVerified;
            row.VerifiedOnUtc = isVerified ? DateTime.UtcNow : row.VerifiedOnUtc;
        }

        return Task.CompletedTask;
    }

    public Task<CustomerAccountRecord> GetOrCreateCustomerAccountAsync(string? mobileNumber, string? email, CancellationToken cancellationToken = default)
    {
        var row = _store.CustomerAccounts.FirstOrDefault(item =>
            (!string.IsNullOrWhiteSpace(mobileNumber) && Same(item.MobileNumber, mobileNumber)) ||
            (!string.IsNullOrWhiteSpace(email) && Same(item.Email, email)));
        if (row is null)
        {
            row = new CustomerAccountRecord
            {
                CustomerAccountId = Guid.NewGuid(),
                MobileNumber = mobileNumber,
                Email = email,
                IsMobileVerified = !string.IsNullOrWhiteSpace(mobileNumber),
                IsEmailVerified = !string.IsNullOrWhiteSpace(email),
                Status = "Active",
                CreatedOnUtc = DateTime.UtcNow
            };
            _store.CustomerAccounts.Add(row);
        }

        return Task.FromResult(row);
    }

    public Task<PasswordResetCreateRecord> CreatePasswordResetAsync(PasswordResetCreateCommand command, CancellationToken cancellationToken = default)
    {
        var row = new PasswordResetTokenRecord
        {
            Id = Guid.NewGuid(),
            UserId = command.UserId,
            TokenHash = command.TokenHash,
            ExpiresOnUtc = command.ExpiresOnUtc,
            CreatedOnUtc = DateTime.UtcNow
        };
        _store.PasswordResetTokens.Add(row);
        return Task.FromResult(new PasswordResetCreateRecord
        {
            PasswordResetTokenId = row.Id,
            ExpiresOnUtc = row.ExpiresOnUtc
        });
    }

    public Task<PasswordResetTokenRecord?> GetPasswordResetAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.PasswordResetTokens.FirstOrDefault(row => row.TokenHash == tokenHash));

    public Task UpdatePasswordAsync(PasswordUpdateCommand command, CancellationToken cancellationToken = default)
    {
        var user = _store.Users.FirstOrDefault(row => row.UserId == command.UserId);
        if (user is not null)
        {
            user.PasswordHash = command.PasswordHash;
        }

        if (!string.IsNullOrWhiteSpace(command.TokenHash))
        {
            var token = _store.PasswordResetTokens.FirstOrDefault(row => row.TokenHash == command.TokenHash);
            if (token is not null) token.UsedOnUtc = DateTime.UtcNow;
        }

        return Task.CompletedTask;
    }

    public Task<IdentityPagedResult<CustomerAccountRecord>> ListCustomerAccountsAsync(SecurityListCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(Paged(_store.CustomerAccounts
            .Select(row =>
            {
                var user = row.UserId.HasValue ? _store.Users.FirstOrDefault(item => item.UserId == row.UserId.Value) : null;
                return new CustomerAccountRecord
                {
                    CustomerAccountId = row.CustomerAccountId,
                    UserId = row.UserId,
                    CustomerId = row.CustomerId,
                    GuestId = row.GuestId,
                    FullName = user is null ? null : FullName(user),
                    UserName = user?.Email,
                    UserType = user is null ? null : "Customer",
                    UserEmail = user?.Email,
                    UserMobileNumber = user?.Phone,
                    HasLinkedUser = user is not null,
                    MobileNumber = row.MobileNumber,
                    Email = row.Email,
                    IsMobileVerified = row.IsMobileVerified,
                    IsEmailVerified = row.IsEmailVerified,
                    UserStatus = user is null ? null : ToStatus(user),
                    Status = row.Status,
                    LastLoginOnUtc = row.LastLoginOnUtc,
                    Roles = user is null ? null : string.Join(", ", RolesForUser(user.UserId).Select(role => role.RoleName)),
                    CreatedOnUtc = row.CreatedOnUtc
                };
            })
            .Where(row => MatchesSearch(command.Search, row.Email, row.MobileNumber, row.FullName, row.UserName))
            .Where(row => string.IsNullOrWhiteSpace(command.Status) || Same(row.UserStatus ?? row.Status, command.Status))
            .ToList(), command.PageNumber, command.PageSize));

    public Task<IdentityPagedResult<LoginActivityRecord>> ListLoginActivityAsync(LoginActivityListCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(Paged(_store.LoginActivities.Where(row =>
            (!command.FromDate.HasValue || row.CreatedOnUtc >= command.FromDate.Value) &&
            (!command.ToDate.HasValue || row.CreatedOnUtc <= command.ToDate.Value) &&
            MatchesSearch(command.Search, row.LoginIdentifier, row.IpAddress, row.LoginStatus)).ToList(), command.PageNumber, command.PageSize));

    public Task<UserSessionRecord?> GetUserSessionAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.UserSessions.FirstOrDefault(row => row.SessionId == sessionId));

    public Task<IdentityPagedResult<UserSessionRecord>> ListUserSessionsAsync(UserSessionListCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(Paged(_store.UserSessions.Where(row => MatchesSearch(command.Search, row.FullName, row.IpAddress, row.DeviceId, row.Status)).ToList(), command.PageNumber, command.PageSize));

    public Task RevokeSessionAsync(Guid sessionId, string? reason, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var row = _store.UserSessions.FirstOrDefault(item => item.SessionId == sessionId);
        if (row is not null)
        {
            row.RevokedOnUtc = DateTime.UtcNow;
            row.RevokeReason = reason;
            row.Status = "Revoked";
        }

        return Task.CompletedTask;
    }

    public Task<IdentityPagedResult<AtithiSuite.Core.Interfaces.AuditLogRecord>> ListAuditLogsAsync(AuditLogListCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(Paged(_store.SecurityAuditLogs.Where(row =>
            (string.IsNullOrWhiteSpace(command.Action) || Same(row.Action, command.Action)) &&
            MatchesSearch(command.Search, row.Action, row.EntityName, row.ActorName, row.HotelName)).ToList(), command.PageNumber, command.PageSize));

    private IEnumerable<Role> RolesForUser(Guid userId)
    {
        var roleIds = _store.UserRoles.Where(row => row.UserId == userId).Select(row => row.RoleId).ToHashSet();
        return _store.Roles.Where(row => roleIds.Contains(row.RoleId));
    }

    private string ToUserType(Guid userId) =>
        RolesForUser(userId).Any(role => Same(role.RoleName, "Customer"))
            ? "Customer"
            : "Staff";

    private IEnumerable<HotelAccessRecord> HotelAccessForUser(Guid userId) =>
        _store.HotelStaffAssignments
            .Where(row => row.UserId == userId)
            .Select(row =>
            {
                var hotel = _store.Hotels.FirstOrDefault(item => item.HotelId == row.HotelId);
                var department = row.DepartmentId.HasValue
                    ? _store.HotelDepartments.FirstOrDefault(item => item.Id == row.DepartmentId.Value)
                    : null;
                return new HotelAccessRecord
                {
                    AssignmentId = row.Id,
                    HotelId = row.HotelId,
                    HotelName = hotel?.Name ?? string.Empty,
                    IsPrimaryHotel = row.IsPrimaryHotel,
                    CanAccessHotel = row.CanAccessHotel,
                    DepartmentId = row.DepartmentId,
                    DepartmentName = department?.DepartmentName,
                    EmployeeId = row.EmployeeId,
                    Designation = row.Designation,
                    Status = row.Status
                };
            });

    private static IdentityUserRecord ToIdentityUser(User row) => new()
    {
        UserId = row.UserId,
        FirstName = row.FirstName,
        LastName = row.LastName,
        Email = row.Email,
        PasswordHash = row.PasswordHash,
        Phone = row.Phone,
        MobileNumber = row.Phone,
        IsActive = row.IsActive,
        FullName = FullName(row),
        Status = ToStatus(row),
        IsDeleted = false
    };

    private static IdentityRoleRecord ToIdentityRole(Role row) => new()
    {
        RoleId = row.RoleId,
        RoleCode = RoleCode(row),
        RoleName = row.RoleName,
        SecurityRank = row.RoleId
    };

    private static IdentityPagedResult<T> Paged<T>(IReadOnlyList<T> rows, int page, int size)
    {
        var pageSize = Math.Clamp(size <= 0 ? 25 : size, 1, 100);
        var pageNumber = Math.Max(1, page);
        return new IdentityPagedResult<T>
        {
            Items = rows.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = rows.Count
        };
    }

    private static int NextInt(IEnumerable<int> values) =>
        values.DefaultIfEmpty(0).Max() + 1;

    private static string FullName(User row) =>
        string.Join(" ", new[] { row.FirstName, row.LastName }.Where(value => !string.IsNullOrWhiteSpace(value)));

    private static string RoleCode(Role row) =>
        row.RoleName.Replace(" ", "_", StringComparison.Ordinal).ToUpperInvariant();

    private static string ToStatus(User row) =>
        row.IsActive ? "Active" : "Inactive";

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        return values.Any(value => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
