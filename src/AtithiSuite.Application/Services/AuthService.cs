using AtithiSuite.Application.DTOs.Auth;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IAuthService
{
    Task<(bool Success, string? Error)> RegisterAsync(RegisterRequest request);
    Task<AuthResponse?> LoginAsync(LoginRequest request);
    Task<AuthResponse?> RefreshAsync(string? refreshToken);
    Task RevokeTokenAsync(string? refreshToken);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IRefreshTokenRepository _refreshTokenRepo;
    private readonly IJwtService _jwtService;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthService> _logger;

    // Role name → Role ID mapping (matches seed data: Admin=1, Owner=2, Customer=3)
    private static readonly Dictionary<string, int> RoleMap = new()
    {
        ["Admin"]    = 1,
        ["Owner"]    = 2,
        ["Customer"] = 3
    };

    public AuthService(
        IUserRepository userRepo,
        IRefreshTokenRepository refreshTokenRepo,
        IJwtService jwtService,
        IConfiguration config,
        ILogger<AuthService> logger)
    {
        _userRepo         = userRepo;
        _refreshTokenRepo = refreshTokenRepo;
        _jwtService       = jwtService;
        _config           = config;
        _logger           = logger;
    }

    public async Task<(bool Success, string? Error)> RegisterAsync(RegisterRequest request)
    {
        if (await _userRepo.GetByEmailAsync(request.Email) is not null)
            return (false, "Email already registered.");

        if (!RoleMap.TryGetValue(request.Role, out var roleId))
            return (false, "Invalid role.");

        var user = new User
        {
            UserId       = Guid.NewGuid(),
            FirstName    = request.FirstName,
            LastName     = request.LastName,
            Email        = request.Email.ToLower(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12),
            Phone        = request.Phone,
            IsActive     = true
        };

        await _userRepo.CreateAsync(user);
        await _userRepo.AssignRoleAsync(user.UserId, roleId);

        _logger.LogInformation("User registered {UserId} with role {Role}", user.UserId, request.Role);
        return (true, null);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _userRepo.GetByEmailAsync(request.Email);
        if (user is null || !user.IsActive) return null;
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash)) return null;

        var roles        = await _userRepo.GetRolesAsync(user.UserId);
        var accessToken  = _jwtService.GenerateJwtToken(user, roles);
        var refreshToken = _jwtService.GenerateRefreshToken();

        await _refreshTokenRepo.CreateAsync(new RefreshToken
        {
            RefreshTokenId = Guid.NewGuid(),
            UserId         = user.UserId,
            Token          = refreshToken,
            ExpiresAt      = DateTime.UtcNow.AddDays(int.Parse(_config["Jwt:RefreshTokenDays"] ?? "7")),
            CreatedAt      = DateTime.UtcNow
        });

        return new AuthResponse
        {
            AccessToken  = accessToken,
            RefreshToken = refreshToken,
            User = new UserDto
            {
                UserId    = user.UserId,
                FirstName = user.FirstName,
                LastName  = user.LastName,
                Email     = user.Email,
                Roles     = roles
            }
        };
    }

    public async Task<AuthResponse?> RefreshAsync(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return null;

        var stored = await _refreshTokenRepo.GetByTokenAsync(refreshToken);
        if (stored is null || !stored.IsActive) return null;

        var user  = await _userRepo.GetByIdAsync(stored.UserId);
        if (user is null || !user.IsActive) return null;

        var roles       = await _userRepo.GetRolesAsync(user.UserId);
        var newAccess   = _jwtService.GenerateJwtToken(user, roles);
        var newRefresh  = _jwtService.GenerateRefreshToken();

        // Rotate: revoke old, issue new
        await _refreshTokenRepo.RevokeAsync(refreshToken, newRefresh);
        await _refreshTokenRepo.CreateAsync(new RefreshToken
        {
            RefreshTokenId = Guid.NewGuid(),
            UserId         = user.UserId,
            Token          = newRefresh,
            ExpiresAt      = DateTime.UtcNow.AddDays(int.Parse(_config["Jwt:RefreshTokenDays"] ?? "7")),
            CreatedAt      = DateTime.UtcNow
        });

        return new AuthResponse
        {
            AccessToken  = newAccess,
            RefreshToken = newRefresh,
            User = new UserDto
            {
                UserId    = user.UserId,
                FirstName = user.FirstName,
                LastName  = user.LastName,
                Email     = user.Email,
                Roles     = roles
            }
        };
    }

    public async Task RevokeTokenAsync(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        await _refreshTokenRepo.RevokeAsync(refreshToken);
    }
}
