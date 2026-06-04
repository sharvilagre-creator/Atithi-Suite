using AtithiSuite.Application.DTOs.Auth;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class CustomerOtpAuthServiceTests
{
    [Fact]
    public void CustomerAuthService_HashesOtpAndCreatesCustomerScopedIdentity()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Application", "Services", "IdentityAccessService.cs"));

        Assert.Contains("RequestOtpAsync", source);
        Assert.Contains("VerifyOtpAsync", source);
        Assert.Contains("RandomNumberGenerator.GetInt32", source);
        Assert.Contains("SecurityTokenHasher.Hash", source);
        Assert.Contains("CreateCustomerOtpAsync", source);
        Assert.Contains("GetOrCreateCustomerAccountAsync", source);
        Assert.Contains("\"Customer\"", source);
        Assert.Contains("customerAccountId", source);
    }

    [Fact]
    public void CustomerAuthService_OnlyReturnsDevelopmentOtpWhenExplicitlyEnabled()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Application", "Services", "IdentityAccessService.cs"));

        Assert.Contains("Identity:ExposeDevelopmentSecrets", source);
        Assert.Contains("DevelopmentOtp", source);
    }

    [Fact]
    public async Task RequestOtpAsync_StoresHashedOtpAndDoesNotExposePlainOtpByDefault()
    {
        var repository = new FakeIdentityAccessRepository();
        var service = new CustomerAuthService(repository, new FakeJwtService(), Config());

        var response = await service.RequestOtpAsync(new CustomerOtpRequestDto
        {
            MobileNumber = " +919876543210 ",
            Purpose = " Login "
        });

        Assert.Null(response.DevelopmentOtp);
        Assert.NotEqual(Guid.Empty, response.OtpRequestId);
        Assert.NotNull(repository.CreatedOtp);
        Assert.Equal("+919876543210", repository.CreatedOtp.MobileNumber);
        Assert.Equal(" Login ", repository.CreatedOtp.Purpose);
        Assert.NotEmpty(repository.CreatedOtp.OtpHash);
        Assert.DoesNotMatch("^[0-9]{6}$", repository.CreatedOtp.OtpHash);
        Assert.All(repository.LoginActivities, activity => Assert.DoesNotContain(repository.CreatedOtp.OtpHash, activity.FailureReason ?? string.Empty));
    }

    [Fact]
    public async Task RequestOtpAsync_OnlyReturnsDevelopmentOtpWhenConfiguredAndStillStoresHash()
    {
        var repository = new FakeIdentityAccessRepository();
        var service = new CustomerAuthService(repository, new FakeJwtService(), Config(exposeDevelopmentSecrets: true));

        var response = await service.RequestOtpAsync(new CustomerOtpRequestDto { Email = "guest@example.test" });

        Assert.Matches("^[0-9]{6}$", response.DevelopmentOtp);
        Assert.NotNull(repository.CreatedOtp);
        Assert.Equal(SecurityTokenHasher.Hash(response.DevelopmentOtp!), repository.CreatedOtp.OtpHash);
        Assert.NotEqual(response.DevelopmentOtp, repository.CreatedOtp.OtpHash);
        Assert.All(repository.LoginActivities, activity => Assert.DoesNotContain(response.DevelopmentOtp!, activity.FailureReason ?? string.Empty));
    }

    [Fact]
    public async Task VerifyOtpAsync_CreatesCustomerSessionAndRefreshTokenForValidOtp()
    {
        var otpRequestId = Guid.NewGuid();
        var repository = new FakeIdentityAccessRepository
        {
            StoredOtp = new CustomerOtpRecord
            {
                OtpRequestId = otpRequestId,
                MobileNumber = "+919876543210",
                OtpHash = SecurityTokenHasher.Hash("123456"),
                Purpose = "Login",
                ExpiresOnUtc = DateTime.UtcNow.AddMinutes(5),
                CreatedOnUtc = DateTime.UtcNow
            }
        };
        var jwt = new FakeJwtService();
        var service = new CustomerAuthService(repository, jwt, Config());
        var context = new LoginRequest { DeviceId = "device-1", DeviceName = "Pixel" };
        context.SetRequestMetadata("127.0.0.1", "unit-test");

        var response = await service.VerifyOtpAsync(new CustomerOtpVerifyRequest { OtpRequestId = otpRequestId, Otp = "123456" }, context);

        Assert.NotNull(response);
        Assert.Equal("access-token", response.AccessToken);
        Assert.Equal("refresh-token", response.RefreshToken);
        Assert.True(repository.LastOtpAttemptVerified);
        Assert.NotNull(repository.CreatedRefreshToken);
        Assert.Equal(SecurityTokenHasher.Hash("refresh-token"), repository.CreatedRefreshToken.TokenHash);
        Assert.Equal(repository.CustomerAccount.CustomerAccountId, repository.CreatedRefreshToken.CustomerAccountId);
        Assert.NotNull(repository.CreatedSession);
        Assert.Equal("CustomerWeb", repository.CreatedSession.SessionType);
        Assert.Equal("device-1", repository.CreatedSession.DeviceId);
        Assert.Contains(repository.LoginActivities, activity => activity.LoginStatus == "Success" && activity.CustomerAccountId == repository.CustomerAccount.CustomerAccountId);
        Assert.Equal(repository.CustomerAccount.CustomerAccountId, jwt.CustomerAccountId);
        Assert.Equal("Customer", jwt.UserType);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 5)]
    public async Task VerifyOtpAsync_RejectsExpiredOrAttemptLimitedOtpBeforeSessionCreation(bool expired, int attemptCount)
    {
        var otpRequestId = Guid.NewGuid();
        var repository = new FakeIdentityAccessRepository
        {
            StoredOtp = new CustomerOtpRecord
            {
                OtpRequestId = otpRequestId,
                MobileNumber = "+919876543210",
                OtpHash = SecurityTokenHasher.Hash("123456"),
                Purpose = "Login",
                ExpiresOnUtc = expired ? DateTime.UtcNow.AddMinutes(-1) : DateTime.UtcNow.AddMinutes(5),
                AttemptCount = attemptCount,
                CreatedOnUtc = DateTime.UtcNow
            }
        };
        var service = new CustomerAuthService(repository, new FakeJwtService(), Config(otpMaxAttempts: 5));

        var response = await service.VerifyOtpAsync(new CustomerOtpVerifyRequest { OtpRequestId = otpRequestId, Otp = "123456" }, new LoginRequest());

        Assert.Null(response);
        Assert.Null(repository.LastOtpAttemptVerified);
        Assert.Null(repository.CreatedRefreshToken);
        Assert.Null(repository.CreatedSession);
    }

    [Fact]
    public async Task VerifyOtpAsync_RecordsFailedAttemptWithoutCreatingSessionForBadOtp()
    {
        var otpRequestId = Guid.NewGuid();
        var repository = new FakeIdentityAccessRepository
        {
            StoredOtp = new CustomerOtpRecord
            {
                OtpRequestId = otpRequestId,
                Email = "guest@example.test",
                OtpHash = SecurityTokenHasher.Hash("123456"),
                Purpose = "Login",
                ExpiresOnUtc = DateTime.UtcNow.AddMinutes(5),
                CreatedOnUtc = DateTime.UtcNow
            }
        };
        var service = new CustomerAuthService(repository, new FakeJwtService(), Config());

        var response = await service.VerifyOtpAsync(new CustomerOtpVerifyRequest { OtpRequestId = otpRequestId, Otp = "999999" }, new LoginRequest());

        Assert.Null(response);
        Assert.False(repository.LastOtpAttemptVerified);
        Assert.Null(repository.CreatedRefreshToken);
        Assert.Null(repository.CreatedSession);
        Assert.Contains(repository.LoginActivities, activity => activity.LoginStatus == "Failed" && activity.FailureReason == "Invalid OTP");
    }

    private static IConfiguration Config(bool exposeDevelopmentSecrets = false, int otpMaxAttempts = 5) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Identity:ExposeDevelopmentSecrets"] = exposeDevelopmentSecrets.ToString(),
                ["Identity:OtpMinutes"] = "5",
                ["Identity:OtpMaxAttempts"] = otpMaxAttempts.ToString(),
                ["Jwt:RefreshTokenDays"] = "7"
            })
            .Build();

    private sealed class FakeJwtService : IJwtService
    {
        public Guid? CustomerAccountId { get; private set; }
        public string? UserType { get; private set; }

        public string GenerateJwtToken(AtithiSuite.Core.Entities.User user, IList<string> roles, IEnumerable<string>? permissions = null, string? userType = null, Guid? customerAccountId = null)
        {
            UserType = userType;
            CustomerAccountId = customerAccountId;
            return "access-token";
        }

        public string GenerateRefreshToken() => "refresh-token";
    }

    private sealed class FakeIdentityAccessRepository : IIdentityAccessRepository
    {
        public CustomerOtpCreateCommand? CreatedOtp { get; private set; }
        public CustomerOtpRecord? StoredOtp { get; set; }
        public bool? LastOtpAttemptVerified { get; private set; }
        public RefreshTokenCreateCommand? CreatedRefreshToken { get; private set; }
        public UserSessionCreateCommand? CreatedSession { get; private set; }
        public List<LoginActivityCreateCommand> LoginActivities { get; } = new();
        public CustomerAccountRecord CustomerAccount { get; } = new()
        {
            CustomerAccountId = Guid.Parse("cacacaca-caca-caca-caca-cacacacacaca"),
            UserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            MobileNumber = "+919876543210",
            Email = "guest@example.test",
            IsMobileVerified = true,
            IsEmailVerified = true,
            Status = "Active",
            CreatedOnUtc = DateTime.UtcNow
        };

        public Task<CustomerOtpCreateRecord> CreateCustomerOtpAsync(CustomerOtpCreateCommand command, CancellationToken cancellationToken = default)
        {
            CreatedOtp = command;
            return Task.FromResult(new CustomerOtpCreateRecord { OtpRequestId = Guid.NewGuid(), ExpiresOnUtc = command.ExpiresOnUtc });
        }

        public Task<CustomerOtpRecord?> GetCustomerOtpAsync(Guid otpRequestId, CancellationToken cancellationToken = default) =>
            Task.FromResult(StoredOtp);

        public Task MarkCustomerOtpAttemptAsync(Guid otpRequestId, bool isVerified, CancellationToken cancellationToken = default)
        {
            LastOtpAttemptVerified = isVerified;
            return Task.CompletedTask;
        }

        public Task<CustomerAccountRecord> GetOrCreateCustomerAccountAsync(string? mobileNumber, string? email, CancellationToken cancellationToken = default) =>
            Task.FromResult(CustomerAccount);

        public Task<Guid> CreateRefreshTokenAsync(RefreshTokenCreateCommand command, CancellationToken cancellationToken = default)
        {
            CreatedRefreshToken = command;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task<Guid> CreateSessionAsync(UserSessionCreateCommand command, CancellationToken cancellationToken = default)
        {
            CreatedSession = command;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task RecordLoginActivityAsync(LoginActivityCreateCommand command, CancellationToken cancellationToken = default)
        {
            LoginActivities.Add(command);
            return Task.CompletedTask;
        }

        public Task<IdentityContextRecord?> GetContextAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdentityContextRecord?>(new IdentityContextRecord
            {
                User = new IdentityUserRecord
                {
                    UserId = userId,
                    FirstName = "Asha",
                    LastName = "Patel",
                    FullName = "Asha Patel",
                    Email = "guest@example.test",
                    MobileNumber = "+919876543210",
                    PasswordHash = "not-used",
                    UserType = "Customer",
                    Status = "Active",
                    IsActive = true
                },
                Roles = [new IdentityRoleRecord { RoleCode = "CUSTOMER", RoleName = "Customer" }],
                Permissions = [new IdentityPermissionRecord { PermissionCode = "customer.api.access", PermissionName = "Customer API", ModuleName = "Customer" }]
            });

        public Task<IdentityUserRecord?> GetUserByIdentifierAsync(string identifier, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityUserRecord?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<IdentityRoleRecord>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<IdentityPermissionRecord>> GetUserPermissionsAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RecordFailedLoginAsync(Guid userId, int threshold, int lockoutMinutes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RecordSuccessfulLoginAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityRefreshTokenRecord?> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RevokeRefreshTokenAsync(string tokenHash, string? replacedByTokenHash = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RevokeAllRefreshTokensForUserAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<StaffMfaChallengeCreateRecord> CreateStaffMfaChallengeAsync(StaffMfaChallengeCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<StaffMfaChallengeRecord?> GetStaffMfaChallengeAsync(Guid mfaChallengeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task MarkStaffMfaAttemptAsync(Guid mfaChallengeId, bool isVerified, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> HasHotelAccessAsync(Guid userId, Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityPagedResult<SecurityUserListRecord>> ListUsersAsync(SecurityUserListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SecurityUserDetailRecord?> GetSecurityUserAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Guid> SaveUserAsync(SecurityUserSaveCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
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
        public Task<PasswordResetCreateRecord> CreatePasswordResetAsync(PasswordResetCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PasswordResetTokenRecord?> GetPasswordResetAsync(string tokenHash, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task UpdatePasswordAsync(PasswordUpdateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityPagedResult<CustomerAccountRecord>> ListCustomerAccountsAsync(SecurityListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityPagedResult<LoginActivityRecord>> ListLoginActivityAsync(LoginActivityListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<UserSessionRecord?> GetUserSessionAsync(Guid sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityPagedResult<UserSessionRecord>> ListUserSessionsAsync(UserSessionListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RevokeSessionAsync(Guid sessionId, string? reason, Guid? actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdentityPagedResult<AuditLogRecord>> ListAuditLogsAsync(AuditLogListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
