using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class IdentityAccessHierarchyTests
{
    private static readonly Guid ActorUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TargetUserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid SessionId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task SaveUserAsync_RejectsUserTypeAtOrAboveActorRank()
    {
        var repository = new HierarchyRepositoryDouble
        {
            ActorRoles = [Role(8, "HOTEL_ADMIN", "Hotel Admin", 800)]
        };
        var service = new IdentityAccessService(repository);

        await Assert.ThrowsAsync<IdentityAccessForbiddenException>(() =>
            service.SaveUserAsync(null, new SecurityUserSaveRequest
            {
                FullName = "Blocked Admin",
                UserName = "blocked-admin",
                Email = "blocked-admin@example.test",
                Password = "Temporary1!",
                UserType = "HotelAdmin",
                Status = "Active",
                RoleIds = []
            }, ActorUserId));

        Assert.Null(repository.SavedUser);
    }

    [Fact]
    public async Task SaveUserAsync_AllowsLowerUserTypeWithinActorHierarchy()
    {
        var repository = new HierarchyRepositoryDouble
        {
            ActorRoles = [Role(8, "HOTEL_ADMIN", "Hotel Admin", 800)]
        };
        var service = new IdentityAccessService(repository);

        await service.SaveUserAsync(null, new SecurityUserSaveRequest
        {
            FullName = "Front Desk",
            UserName = "front-desk",
            Email = "front-desk@example.test",
            Password = "Temporary1!",
            UserType = "Staff",
            Status = "Active",
            RoleIds = []
        }, ActorUserId);

        Assert.NotNull(repository.SavedUser);
        Assert.Equal("Staff", repository.SavedUser.UserType);
    }

    [Fact]
    public async Task GetUserAsync_RejectsTargetUserTypeAtOrAboveActorRank()
    {
        var repository = new HierarchyRepositoryDouble
        {
            ActorRoles = [Role(8, "HOTEL_ADMIN", "Hotel Admin", 800)],
            TargetUser = new SecurityUserDetailRecord
            {
                User = new IdentityUserRecord
                {
                    UserId = TargetUserId,
                    FullName = "Owner User",
                    Email = "owner@example.test",
                    PasswordHash = "not-used",
                    UserType = "Owner",
                    Status = "Active",
                    IsActive = true
                },
                Roles = [Role(4, "STAFF", "Staff", 300)],
                HotelAccess = []
            }
        };
        var service = new IdentityAccessService(repository);

        await Assert.ThrowsAsync<IdentityAccessForbiddenException>(() =>
            service.GetUserAsync(TargetUserId, ActorUserId));
    }

    [Fact]
    public async Task ListSessionsAsync_PassesActorIdentityForStoredProcedureFiltering()
    {
        var repository = new HierarchyRepositoryDouble
        {
            ActorRoles = [Role(8, "HOTEL_ADMIN", "Hotel Admin", 800)]
        };
        var service = new IdentityAccessService(repository);

        await service.ListSessionsAsync(new SecurityListCommand { Search = "10.0.0.1", Status = "Active", PageNumber = 2, PageSize = 10 }, ActorUserId);

        Assert.NotNull(repository.LastSessionListCommand);
        Assert.Equal(ActorUserId, repository.LastSessionListCommand.ActorUserId);
        Assert.Equal("10.0.0.1", repository.LastSessionListCommand.Search);
        Assert.Equal("Active", repository.LastSessionListCommand.Status);
    }

    [Fact]
    public async Task RevokeSessionAsync_RejectsSessionsForUsersAtOrAboveActorRank()
    {
        var repository = new HierarchyRepositoryDouble
        {
            ActorRoles = [Role(8, "HOTEL_ADMIN", "Hotel Admin", 800)],
            Session = new UserSessionRecord
            {
                SessionId = SessionId,
                UserId = TargetUserId,
                FullName = "Admin User",
                SessionType = "StaffWeb",
                StartedOnUtc = DateTime.UtcNow,
                Status = "Active",
                HighestRoleRank = 1000
            }
        };
        var service = new IdentityAccessService(repository);

        await Assert.ThrowsAsync<IdentityAccessForbiddenException>(() =>
            service.RevokeSessionAsync(SessionId, new RevokeSessionRequest { Reason = "test" }, ActorUserId));

        Assert.False(repository.RevokedSession);
    }

    private static SecurityRoleRecord Role(int roleId, string roleCode, string roleName, int securityRank) => new()
    {
        RoleId = roleId,
        RoleCode = roleCode,
        RoleName = roleName,
        SecurityRank = securityRank,
        Status = "Active"
    };

    private sealed class HierarchyRepositoryDouble : IIdentityAccessRepository
    {
        public IReadOnlyList<IdentityRoleRecord> ActorRoles { get; set; } = [];
        public SecurityUserSaveCommand? SavedUser { get; private set; }
        public SecurityUserDetailRecord? TargetUser { get; set; }
        public UserSessionRecord? Session { get; set; }
        public UserSessionListCommand? LastSessionListCommand { get; private set; }
        public bool RevokedSession { get; private set; }

        public Task<IReadOnlyList<IdentityRoleRecord>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(ActorRoles);

        public Task<Guid> SaveUserAsync(SecurityUserSaveCommand command, CancellationToken cancellationToken = default)
        {
            SavedUser = command;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task<SecurityUserDetailRecord?> GetSecurityUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(TargetUser);

        public Task<UserSessionRecord?> GetUserSessionAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Session?.SessionId == sessionId ? Session : null);

        public Task<IdentityPagedResult<UserSessionRecord>> ListUserSessionsAsync(UserSessionListCommand command, CancellationToken cancellationToken = default)
        {
            LastSessionListCommand = command;
            return Task.FromResult(new IdentityPagedResult<UserSessionRecord> { Items = [], TotalCount = 0 });
        }

        public Task RevokeSessionAsync(Guid sessionId, string? reason, Guid? actorUserId, CancellationToken cancellationToken = default)
        {
            RevokedSession = true;
            return Task.CompletedTask;
        }

        public Task<IdentityUserRecord?> GetUserByIdentifierAsync(string identifier, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdentityUserRecord?>(null);
        public Task<IdentityUserRecord?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<IdentityPermissionRecord>> GetUserPermissionsAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityContextRecord?> GetContextAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RecordLoginActivityAsync(LoginActivityCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RecordFailedLoginAsync(Guid userId, int threshold, int lockoutMinutes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RecordSuccessfulLoginAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Guid> CreateRefreshTokenAsync(RefreshTokenCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityRefreshTokenRecord?> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RevokeRefreshTokenAsync(string tokenHash, string? replacedByTokenHash = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RevokeAllRefreshTokensForUserAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<StaffMfaChallengeCreateRecord> CreateStaffMfaChallengeAsync(StaffMfaChallengeCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<StaffMfaChallengeRecord?> GetStaffMfaChallengeAsync(Guid mfaChallengeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task MarkStaffMfaAttemptAsync(Guid mfaChallengeId, bool isVerified, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Guid> CreateSessionAsync(UserSessionCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> HasHotelAccessAsync(Guid userId, Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityPagedResult<SecurityUserListRecord>> ListUsersAsync(SecurityUserListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetUserRolesAsync(Guid userId, IReadOnlyList<int> roleIds, Guid? actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetUserStatusAsync(Guid userId, string status, Guid? actorUserId, string? reason = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<SecurityRoleRecord>> ListRolesAsync(Guid? actorUserId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> SaveRoleAsync(SecurityRoleSaveCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<IdentityPermissionRecord>> ListPermissionsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<RolePermissionRecord>> GetRolePermissionsAsync(int roleId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetRolePermissionsAsync(int roleId, IReadOnlyList<RolePermissionSetRecord> permissions, Guid? actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<MenuPermissionRecord>> ListMenusAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<MenuPermissionRecord>> GetRoleMenuPermissionsAsync(int roleId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetRoleMenuPermissionsAsync(int roleId, IReadOnlyList<MenuPermissionSetRecord> menus, Guid? actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<HotelAccessRecord>> GetHotelAccessAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetHotelAccessAsync(Guid userId, IReadOnlyList<HotelAccessSetRecord> hotels, Guid? actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOtpCreateRecord> CreateCustomerOtpAsync(CustomerOtpCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOtpRecord?> GetCustomerOtpAsync(Guid otpRequestId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task MarkCustomerOtpAttemptAsync(Guid otpRequestId, bool isVerified, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAccountRecord> GetOrCreateCustomerAccountAsync(string? mobileNumber, string? email, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PasswordResetCreateRecord> CreatePasswordResetAsync(PasswordResetCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PasswordResetTokenRecord?> GetPasswordResetAsync(string tokenHash, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task UpdatePasswordAsync(PasswordUpdateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityPagedResult<CustomerAccountRecord>> ListCustomerAccountsAsync(SecurityListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityPagedResult<LoginActivityRecord>> ListLoginActivityAsync(LoginActivityListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityPagedResult<AuditLogRecord>> ListAuditLogsAsync(AuditLogListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
