using System.Security.Cryptography;
using System.Text;
using AtithiSuite.Application.DTOs.Auth;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IAuthService
{
    Task<(bool Success, string? Error)> RegisterAsync(RegisterRequest request);
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse?> VerifyMfaAsync(StaffMfaVerifyRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse?> RefreshAsync(string? refreshToken, LoginRequest? context = null, CancellationToken cancellationToken = default);
    Task RevokeTokenAsync(string? refreshToken, CancellationToken cancellationToken = default);
    Task<UserDto?> GetMeAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<PasswordResetRequestResponse> RequestPasswordResetAsync(PasswordResetRequestDto request, CancellationToken cancellationToken = default);
    Task<bool> ResetPasswordAsync(PasswordResetConfirmRequest request, CancellationToken cancellationToken = default);
    Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}

public sealed class AuthService : IAuthService
{
    private readonly IIdentityAccessRepository _identityRepository;
    private readonly IJwtService _jwtService;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IIdentityAccessRepository identityRepository,
        IJwtService jwtService,
        IConfiguration config,
        ILogger<AuthService> logger)
    {
        _identityRepository = identityRepository;
        _jwtService = jwtService;
        _config = config;
        _logger = logger;
    }

    public async Task<(bool Success, string? Error)> RegisterAsync(RegisterRequest request)
    {
        if (!string.Equals(request.Role, "Customer", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Public registration is limited to customer accounts.");
        }

        if (await _identityRepository.GetUserByIdentifierAsync(request.Email) is not null)
            return (false, "Email already registered.");

        if (request.Password.Length < 10)
            return (false, "Password must be at least 10 characters.");

        var roleCode = "CUSTOMER";
        var role = (await _identityRepository.ListRolesAsync()).FirstOrDefault(x => x.RoleCode == roleCode);
        if (role is null) return (false, "Requested role is not configured.");

        var fullName = string.Join(' ', new[] { request.FirstName, request.LastName }.Where(x => !string.IsNullOrWhiteSpace(x))).Trim();
        if (string.IsNullOrWhiteSpace(fullName)) fullName = request.Email;

        var userId = await _identityRepository.SaveUserAsync(new SecurityUserSaveCommand
        {
            UserType = "Customer",
            UserName = request.Email,
            Email = request.Email,
            MobileNumber = request.Phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12),
            FullName = fullName,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Status = "Active"
        });
        await _identityRepository.SetUserRolesAsync(userId, [role.RoleId], null);

        _logger.LogInformation("User registered {UserId} with role {Role}", userId, request.Role);
        return (true, null);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var identifier = request.Email.Trim();
        var user = await _identityRepository.GetUserByIdentifierAsync(identifier, cancellationToken);
        if (user is null)
        {
            await RecordLoginAsync(null, identifier, request, "Failed", "Invalid credentials.", cancellationToken);
            return null;
        }

        if (!CanAttemptPasswordLogin(user))
        {
            await RecordLoginAsync(user.UserId, identifier, request, user.Status == "Locked" ? "Locked" : "Blocked", $"User status is {user.Status}.", cancellationToken);
            return null;
        }

        if (!CanUseStaffPortal(user))
        {
            await RecordLoginAsync(user.UserId, identifier, request, "Blocked", $"User type {user.UserType} cannot use staff login.", cancellationToken);
            return null;
        }

        if (!VerifyPassword(request.Password, user.PasswordHash, user.UserId))
        {
            await _identityRepository.RecordFailedLoginAsync(user.UserId, ReadInt("Identity:LockoutThreshold", 5), ReadInt("Identity:LockoutMinutes", 15), cancellationToken);
            await RecordLoginAsync(user.UserId, identifier, request, "Failed", "Invalid credentials.", cancellationToken);
            return null;
        }

        if (user.IsMfaEnabled)
        {
            return await CreateMfaChallengeResponseAsync(user, identifier, request, cancellationToken);
        }

        await _identityRepository.RecordSuccessfulLoginAsync(user.UserId, cancellationToken);
        await RecordLoginAsync(user.UserId, identifier, request, "Success", null, cancellationToken);
        return await IssueAuthResponseAsync(user.UserId, request, "AdminWeb", null, cancellationToken);
    }

    public async Task<AuthResponse?> VerifyMfaAsync(StaffMfaVerifyRequest request, CancellationToken cancellationToken = default)
    {
        if (request.MfaChallengeId == Guid.Empty || string.IsNullOrWhiteSpace(request.Code)) return null;

        var context = request.ToLoginContext();
        var challenge = await _identityRepository.GetStaffMfaChallengeAsync(request.MfaChallengeId, cancellationToken);
        if (challenge is null)
        {
            await RecordMfaActivityAsync(null, null, context, "Failed", "Unknown MFA challenge.", cancellationToken);
            return null;
        }

        if (!challenge.IsActive || challenge.AttemptCount >= ReadInt("Identity:MfaMaxAttempts", 5))
        {
            await RecordMfaActivityAsync(challenge.UserId, null, context, "Failed", "Expired or exhausted MFA challenge.", cancellationToken);
            return null;
        }

        var isValid = IsMfaCodeValid(request.Code, challenge.OtpHash);
        await _identityRepository.MarkStaffMfaAttemptAsync(request.MfaChallengeId, isValid, cancellationToken);
        if (!isValid)
        {
            await RecordMfaActivityAsync(challenge.UserId, null, context, "Failed", "Invalid MFA code.", cancellationToken);
            return null;
        }

        var user = await _identityRepository.GetUserByIdAsync(challenge.UserId, cancellationToken);
        if (user is null || !CanAttemptPasswordLogin(user) || !CanUseStaffPortal(user))
        {
            await RecordMfaActivityAsync(challenge.UserId, null, context, "Blocked", "User cannot complete staff MFA.", cancellationToken);
            return null;
        }

        await _identityRepository.RecordSuccessfulLoginAsync(user.UserId, cancellationToken);
        await RecordMfaActivityAsync(user.UserId, user.Email, context, "Success", null, cancellationToken);
        return await IssueAuthResponseAsync(user.UserId, context, "AdminWeb", null, cancellationToken);
    }

    public async Task<AuthResponse?> RefreshAsync(string? refreshToken, LoginRequest? context = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return null;

        var tokenHash = SecurityTokenHasher.Hash(refreshToken);
        var stored = await _identityRepository.GetRefreshTokenAsync(tokenHash, cancellationToken)
            ?? await _identityRepository.GetRefreshTokenAsync(refreshToken, cancellationToken);

        if (stored is null || !stored.IsActive || stored.UserId is null) return null;

        var user = await _identityRepository.GetUserByIdAsync(stored.UserId.Value, cancellationToken);
        if (user is null || !CanAttemptPasswordLogin(user) || !CanUseStaffPortal(user)) return null;

        var requestContext = context ?? new LoginRequest();
        var identityContext = await _identityRepository.GetContextAsync(user.UserId, cancellationToken);
        if (identityContext is null) return null;
        if (RefreshTokenLifetimePolicy.IsIdleExpired(stored, identityContext, _config, "AdminWeb")) return null;

        var newRawRefresh = _jwtService.GenerateRefreshToken();
        var newHash = SecurityTokenHasher.Hash(newRawRefresh);
        var refreshExpires = RefreshTokenLifetimePolicy.ResolveExpiresOnUtc(identityContext, _config, "AdminWeb");
        await _identityRepository.RevokeRefreshTokenAsync(stored.TokenHash, newHash, cancellationToken);
        await _identityRepository.CreateRefreshTokenAsync(new RefreshTokenCreateCommand
        {
            UserId = user.UserId,
            TokenHash = newHash,
            DeviceId = requestContext.DeviceId,
            DeviceName = requestContext.DeviceName,
            IpAddress = requestContext.IpAddress(),
            UserAgent = requestContext.UserAgent(),
            ExpiresOnUtc = refreshExpires
        }, cancellationToken);

        await _identityRepository.RecordLoginActivityAsync(new LoginActivityCreateCommand
        {
            UserId = user.UserId,
            LoginType = "RefreshToken",
            LoginIdentifier = user.Email,
            LoginStatus = "Success",
            IpAddress = requestContext.IpAddress(),
            UserAgent = requestContext.UserAgent(),
            DeviceId = requestContext.DeviceId
        }, cancellationToken);

        return await BuildAuthResponseAsync(user.UserId, newRawRefresh, null, cancellationToken, identityContext, refreshExpires);
    }

    public async Task RevokeTokenAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        var tokenHash = SecurityTokenHasher.Hash(refreshToken);
        var stored = await _identityRepository.GetRefreshTokenAsync(tokenHash, cancellationToken)
            ?? await _identityRepository.GetRefreshTokenAsync(refreshToken, cancellationToken);
        if (stored is null) return;

        await _identityRepository.RevokeRefreshTokenAsync(stored.TokenHash, null, cancellationToken);
        if (stored.UserId is not null)
        {
            await _identityRepository.RecordLoginActivityAsync(new LoginActivityCreateCommand
            {
                UserId = stored.UserId,
                LoginType = "RefreshToken",
                LoginIdentifier = "logout",
                LoginStatus = "Success"
            }, cancellationToken);
        }
    }

    public async Task<UserDto?> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var context = await _identityRepository.GetContextAsync(userId, cancellationToken);
        return context is null ? null : MapUser(context);
    }

    public async Task<PasswordResetRequestResponse> RequestPasswordResetAsync(PasswordResetRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _identityRepository.GetUserByIdentifierAsync(request.Identifier, cancellationToken);
        if (user is null)
        {
            return new PasswordResetRequestResponse { DeliveryStatus = "Queued" };
        }

        var rawToken = _jwtService.GenerateRefreshToken();
        var expires = DateTime.UtcNow.AddMinutes(ReadInt("Identity:PasswordResetMinutes", 30));
        var created = await _identityRepository.CreatePasswordResetAsync(new PasswordResetCreateCommand
        {
            UserId = user.UserId,
            TokenHash = SecurityTokenHasher.Hash(rawToken),
            ExpiresOnUtc = expires,
            IpAddress = request.IpAddress(),
            UserAgent = request.UserAgent()
        }, cancellationToken);

        return new PasswordResetRequestResponse
        {
            PasswordResetTokenId = created.PasswordResetTokenId,
            ExpiresOnUtc = created.ExpiresOnUtc,
            DeliveryStatus = "Queued",
            DevelopmentResetToken = ReadBool("Identity:ExposeDevelopmentSecrets", false) ? rawToken : null
        };
    }

    public async Task<bool> ResetPasswordAsync(PasswordResetConfirmRequest request, CancellationToken cancellationToken = default)
    {
        if (request.NewPassword.Length < 10) return false;
        var tokenHash = SecurityTokenHasher.Hash(request.Token);
        var token = await _identityRepository.GetPasswordResetAsync(tokenHash, cancellationToken);
        if (token is null || !token.IsActive) return false;

        await _identityRepository.UpdatePasswordAsync(new PasswordUpdateCommand
        {
            UserId = token.UserId,
            TokenHash = tokenHash,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 12)
        }, cancellationToken);

        return true;
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (request.NewPassword.Length < 10) return false;
        var user = await _identityRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user is null || !VerifyPassword(request.CurrentPassword, user.PasswordHash, user.UserId)) return false;

        await _identityRepository.UpdatePasswordAsync(new PasswordUpdateCommand
        {
            UserId = userId,
            ActorUserId = userId,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 12)
        }, cancellationToken);

        return true;
    }

    private async Task<AuthResponse> CreateMfaChallengeResponseAsync(
        IdentityUserRecord user,
        string identifier,
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var code = GenerateMfaCode();
        var expires = DateTime.UtcNow.AddMinutes(ReadInt("Identity:MfaMinutes", 5));
        var created = await _identityRepository.CreateStaffMfaChallengeAsync(new StaffMfaChallengeCreateCommand
        {
            UserId = user.UserId,
            OtpHash = SecurityTokenHasher.Hash(code),
            ExpiresOnUtc = expires,
            DeviceId = request.DeviceId,
            IpAddress = request.IpAddress(),
            UserAgent = request.UserAgent()
        }, cancellationToken);

        await RecordLoginAsync(user.UserId, identifier, request, "Success", "MFA challenge issued.", cancellationToken);

        return new AuthResponse
        {
            MfaRequired = true,
            MfaChallengeId = created.MfaChallengeId,
            MfaExpiresOnUtc = created.ExpiresOnUtc,
            DevelopmentMfaCode = ReadBool("Identity:ExposeDevelopmentSecrets", false) ? code : null,
            User = MapMfaPendingUser(user)
        };
    }

    private async Task<AuthResponse?> IssueAuthResponseAsync(Guid userId, LoginRequest request, string sessionType, Guid? customerAccountId, CancellationToken cancellationToken)
    {
        var rawRefresh = _jwtService.GenerateRefreshToken();
        var tokenHash = SecurityTokenHasher.Hash(rawRefresh);
        var identityContext = await _identityRepository.GetContextAsync(userId, cancellationToken);
        if (identityContext is null) return null;
        var refreshExpires = RefreshTokenLifetimePolicy.ResolveExpiresOnUtc(identityContext, _config, sessionType);

        await _identityRepository.CreateRefreshTokenAsync(new RefreshTokenCreateCommand
        {
            UserId = userId,
            CustomerAccountId = customerAccountId,
            TokenHash = tokenHash,
            DeviceId = request.DeviceId,
            DeviceName = request.DeviceName,
            IpAddress = request.IpAddress(),
            UserAgent = request.UserAgent(),
            ExpiresOnUtc = refreshExpires
        }, cancellationToken);

        await _identityRepository.CreateSessionAsync(new UserSessionCreateCommand
        {
            UserId = userId,
            CustomerAccountId = customerAccountId,
            SessionType = sessionType,
            IpAddress = request.IpAddress(),
            UserAgent = request.UserAgent(),
            DeviceId = request.DeviceId,
            ExpiresOnUtc = refreshExpires
        }, cancellationToken);

        return await BuildAuthResponseAsync(userId, rawRefresh, customerAccountId, cancellationToken, identityContext, refreshExpires);
    }

    private async Task<AuthResponse?> BuildAuthResponseAsync(
        Guid userId,
        string refreshToken,
        Guid? customerAccountId,
        CancellationToken cancellationToken,
        IdentityContextRecord? existingContext = null,
        DateTime? refreshTokenExpiresOnUtc = null)
    {
        var context = existingContext ?? await _identityRepository.GetContextAsync(userId, cancellationToken);
        if (context is null) return null;

        var user = ToEntity(context.User);
        var roles = context.Roles.Select(x => x.RoleName).ToList();
        var permissions = context.Permissions.Select(x => x.PermissionCode).ToList();
        var accessToken = _jwtService.GenerateJwtToken(user, roles, permissions, context.User.UserType, customerAccountId);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            RefreshTokenExpiresOnUtc = refreshTokenExpiresOnUtc,
            User = MapUser(context),
            MfaRequired = false
        };
    }

    private async Task RecordMfaActivityAsync(Guid? userId, string? identifier, LoginRequest request, string status, string? failureReason, CancellationToken cancellationToken)
    {
        var loginIdentifier = identifier;
        if (loginIdentifier is null && userId is not null)
        {
            var user = await _identityRepository.GetUserByIdAsync(userId.Value, cancellationToken);
            loginIdentifier = user?.Email ?? user?.UserName;
        }

        await _identityRepository.RecordLoginActivityAsync(new LoginActivityCreateCommand
        {
            UserId = userId,
            LoginType = "StaffPassword",
            LoginIdentifier = loginIdentifier ?? "mfa",
            IpAddress = request.IpAddress(),
            UserAgent = request.UserAgent(),
            DeviceId = request.DeviceId,
            LoginStatus = status,
            FailureReason = failureReason
        }, cancellationToken);
    }

    private async Task RecordLoginAsync(Guid? userId, string identifier, LoginRequest request, string status, string? failureReason, CancellationToken cancellationToken)
    {
        await _identityRepository.RecordLoginActivityAsync(new LoginActivityCreateCommand
        {
            UserId = userId,
            LoginType = "StaffPassword",
            LoginIdentifier = identifier,
            IpAddress = request.IpAddress(),
            UserAgent = request.UserAgent(),
            DeviceId = request.DeviceId,
            LoginStatus = status,
            FailureReason = failureReason
        }, cancellationToken);
    }

    private static string GenerateMfaCode() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    private static bool IsMfaCodeValid(string code, string expectedHash)
    {
        var submittedHash = SecurityTokenHasher.Hash(code.Trim());
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(submittedHash),
            Encoding.UTF8.GetBytes(expectedHash));
    }

    private bool VerifyPassword(string password, string? passwordHash, Guid userId)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch (BCrypt.Net.SaltParseException ex)
        {
            _logger.LogWarning(ex, "User {UserId} has an invalid password hash.", userId);
            return false;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "User {UserId} has an unreadable password hash.", userId);
            return false;
        }
    }

    private static bool CanAttemptPasswordLogin(IdentityUserRecord user)
    {
        if (user.IsDeleted) return false;
        if (user.Status is "Blocked" or "Inactive" or "Pending") return false;
        if (user.Status == "Locked" && user.LockoutEndUtc is not null && user.LockoutEndUtc > DateTime.UtcNow) return false;
        return user.IsActive || user.Status == "Locked";
    }

    private static bool CanUseStaffPortal(IdentityUserRecord user)
    {
        var userType = user.UserType.Trim();
        return userType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)
            || userType.Equals("Owner", StringComparison.OrdinalIgnoreCase)
            || userType.Equals("HotelAdmin", StringComparison.OrdinalIgnoreCase)
            || userType.Equals("Manager", StringComparison.OrdinalIgnoreCase)
            || userType.Equals("Staff", StringComparison.OrdinalIgnoreCase);
    }

    private static UserDto MapMfaPendingUser(IdentityUserRecord user) => new()
    {
        UserId = user.UserId,
        FirstName = user.FirstName,
        LastName = user.LastName,
        FullName = user.FullName,
        Email = user.Email,
        MobileNumber = user.MobileNumber,
        UserType = user.UserType
    };

    internal static UserDto MapUser(IdentityContextRecord context)
    {
        var menuDtos = context.Menus.Select(MapMenu).ToList();
        var byParent = menuDtos.Where(x => x.ParentMenuId is not null).GroupBy(x => x.ParentMenuId!.Value).ToDictionary(x => x.Key, x => x.ToList());

        foreach (var menu in menuDtos)
        {
            if (byParent.TryGetValue(menu.MenuId, out var children))
            {
                menu.Children = children.OrderBy(x => x.DisplayOrder).ThenBy(x => x.MenuName).ToList();
            }
        }

        return new UserDto
        {
            UserId = context.User.UserId,
            FirstName = context.User.FirstName,
            LastName = context.User.LastName,
            FullName = context.User.FullName,
            Email = context.User.Email,
            MobileNumber = context.User.MobileNumber,
            UserType = context.User.UserType,
            Roles = context.Roles.Select(x => x.RoleName).ToList(),
            RoleCodes = context.Roles.Select(x => x.RoleCode).ToList(),
            Permissions = context.Permissions.Select(x => x.PermissionCode).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList(),
            Hotels = context.Hotels.Select(x => new UserHotelDto
            {
                HotelId = x.HotelId,
                HotelName = x.HotelName,
                IsPrimaryHotel = x.IsPrimaryHotel,
                CanAccessHotel = x.CanAccessHotel,
                DepartmentId = x.DepartmentId,
                DepartmentName = x.DepartmentName,
                EmployeeId = x.EmployeeId,
                Designation = x.Designation
            }).ToList(),
            Menus = menuDtos.Where(x => x.ParentMenuId is null).OrderBy(x => x.DisplayOrder).ThenBy(x => x.MenuName).ToList()
        };
    }

    private static UserMenuDto MapMenu(MenuPermissionRecord menu) => new()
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

    private static User ToEntity(IdentityUserRecord user) => new()
    {
        UserId = user.UserId,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Email = user.Email,
        Phone = user.Phone,
        PasswordHash = user.PasswordHash,
        IsActive = user.IsActive
    };

    private int ReadInt(string key, int fallback) => int.TryParse(_config[key], out var value) ? value : fallback;
    private bool ReadBool(string key, bool fallback) => bool.TryParse(_config[key], out var value) ? value : fallback;
}

public static class SecurityTokenHasher
{
    public static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToBase64String(bytes);
    }
}

public static class IdentityRequestMetadataExtensions
{
    private const string IpAddressKey = "__ipAddress";
    private const string UserAgentKey = "__userAgent";

    public static void SetRequestMetadata(this LoginRequest request, string? ipAddress, string? userAgent)
    {
        request.Metadata[IpAddressKey] = ipAddress;
        request.Metadata[UserAgentKey] = userAgent;
    }

    public static string? IpAddress(this LoginRequest request) =>
        request.Metadata.TryGetValue(IpAddressKey, out var value) ? value : null;

    public static string? UserAgent(this LoginRequest request) =>
        request.Metadata.TryGetValue(UserAgentKey, out var value) ? value : null;

    public static void SetRequestMetadata(this StaffMfaVerifyRequest request, string? ipAddress, string? userAgent)
    {
        request.Metadata[IpAddressKey] = ipAddress;
        request.Metadata[UserAgentKey] = userAgent;
    }

    public static LoginRequest ToLoginContext(this StaffMfaVerifyRequest request)
    {
        var context = new LoginRequest
        {
            DeviceId = request.DeviceId,
            DeviceName = request.DeviceName
        };

        foreach (var item in request.Metadata)
        {
            context.Metadata[item.Key] = item.Value;
        }

        return context;
    }

    public static void SetRequestMetadata(this PasswordResetRequestDto request, string? ipAddress, string? userAgent)
    {
        request.Metadata[IpAddressKey] = ipAddress;
        request.Metadata[UserAgentKey] = userAgent;
    }

    public static string? IpAddress(this PasswordResetRequestDto request) =>
        request.Metadata.TryGetValue(IpAddressKey, out var value) ? value : null;

    public static string? UserAgent(this PasswordResetRequestDto request) =>
        request.Metadata.TryGetValue(UserAgentKey, out var value) ? value : null;
}
