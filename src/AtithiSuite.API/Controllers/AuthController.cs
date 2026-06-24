using AtithiSuite.Application.DTOs.Auth;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Application.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IWebHostEnvironment _environment;
    private const string CookieName = "refreshToken";

    public AuthController(IAuthService auth, IWebHostEnvironment environment)
    {
        _auth = auth;
        _environment = environment;
    }

    [HttpPost("register")]
    [EnableRateLimiting("LoginPolicy")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var (success, error) = await _auth.RegisterAsync(request);
        if (!success) return Conflict(new { error });
        return StatusCode(201, new { message = "Registration successful." });
    }

    [HttpPost("login")]
    [EnableRateLimiting("LoginPolicy")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        ApplyMetadata(request);
        var result = await _auth.LoginAsync(request);
        if (result is null) return Unauthorized(new { error = "Invalid credentials." });

        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresOnUtc);
        return Ok(new { result.AccessToken, result.User });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        var token  = Request.Cookies[CookieName];
        var context = new LoginRequest();
        ApplyMetadata(context);
        var result = await _auth.RefreshAsync(token, context);
        if (result is null) return Unauthorized(new { error = "Invalid or expired refresh token." });

        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresOnUtc);
        return Ok(new { result.AccessToken, result.User });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var token = Request.Cookies[CookieName];
        await _auth.RevokeTokenAsync(token);
        Response.Cookies.Delete(CookieName);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var me = await _auth.GetMeAsync(CurrentUserId());
        return me is null ? Unauthorized() : Ok(new { user = me, me.Roles, me.Permissions, me.Hotels, me.Menus });
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("LoginPolicy")]
    public async Task<IActionResult> ForgotPassword([FromBody] PasswordResetRequestDto request)
    {
        request.SetRequestMetadata(ClientIp(), Request.Headers.UserAgent.ToString());
        return Ok(await _auth.RequestPasswordResetAsync(request));
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("LoginPolicy")]
    public async Task<IActionResult> ResetPassword([FromBody] PasswordResetConfirmRequest request)
    {
        return await _auth.ResetPasswordAsync(request)
            ? NoContent()
            : BadRequest(new { error = "Invalid reset token or password policy violation." });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        return await _auth.ChangePasswordAsync(CurrentUserId(), request)
            ? NoContent()
            : BadRequest(new { error = "Invalid current password or password policy violation." });
    }

    private void SetRefreshCookie(string token, DateTime? expiresOnUtc)
    {
        var opts = new CookieOptions
        {
            HttpOnly  = true,
            Secure    = !_environment.IsDevelopment(),
            SameSite  = SameSiteMode.Strict,
            Expires   = expiresOnUtc is null
                ? DateTimeOffset.UtcNow.AddDays(1)
                : new DateTimeOffset(DateTime.SpecifyKind(expiresOnUtc.Value, DateTimeKind.Utc))
        };
        Response.Cookies.Append(CookieName, token, opts);
    }

    private void ApplyMetadata(LoginRequest request) =>
        request.SetRequestMetadata(ClientIp(), Request.Headers.UserAgent.ToString());

    private string? ClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }
}
