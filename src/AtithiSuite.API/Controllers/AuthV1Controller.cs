using System.Security.Claims;
using AtithiSuite.Application.DTOs.Auth;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthV1Controller : ControllerBase
{
    private const string CookieName = "refreshToken";
    private readonly IAuthService _auth;
    private readonly IWebHostEnvironment _environment;

    public AuthV1Controller(IAuthService auth, IWebHostEnvironment environment)
    {
        _auth = auth;
        _environment = environment;
    }

    [HttpPost("staff/login")]
    [EnableRateLimiting("LoginPolicy")]
    public async Task<IActionResult> StaffLogin([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        ApplyMetadata(request);
        var result = await _auth.LoginAsync(request, cancellationToken);
        if (result is null) return Unauthorized(new { error = "Invalid credentials or account is locked." });
        if (!result.MfaRequired && !string.IsNullOrWhiteSpace(result.RefreshToken))
        {
            SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresOnUtc);
        }

        return Ok(new
        {
            result.AccessToken,
            result.User,
            result.MfaRequired,
            result.MfaChallengeId,
            result.MfaExpiresOnUtc,
            result.DevelopmentMfaCode
        });
    }

    [HttpPost("staff/refresh")]
    public async Task<IActionResult> StaffRefresh(CancellationToken cancellationToken)
    {
        var context = new LoginRequest();
        ApplyMetadata(context);
        var result = await _auth.RefreshAsync(Request.Cookies[CookieName], context, cancellationToken);
        if (result is null) return Unauthorized(new { error = "Invalid or expired refresh token." });
        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresOnUtc);
        return Ok(new { result.AccessToken, result.User });
    }

    [Authorize]
    [HttpPost("staff/logout")]
    public async Task<IActionResult> StaffLogout(CancellationToken cancellationToken)
    {
        await _auth.RevokeTokenAsync(Request.Cookies[CookieName], cancellationToken);
        Response.Cookies.Delete(CookieName);
        return NoContent();
    }

    [HttpPost("staff/forgot-password")]
    [EnableRateLimiting("LoginPolicy")]
    public async Task<IActionResult> ForgotPassword([FromBody] PasswordResetRequestDto request, CancellationToken cancellationToken)
    {
        request.SetRequestMetadata(ClientIp(), Request.Headers.UserAgent.ToString());
        return Ok(await _auth.RequestPasswordResetAsync(request, cancellationToken));
    }

    [HttpPost("staff/reset-password")]
    [EnableRateLimiting("LoginPolicy")]
    public async Task<IActionResult> ResetPassword([FromBody] PasswordResetConfirmRequest request, CancellationToken cancellationToken)
    {
        return await _auth.ResetPasswordAsync(request, cancellationToken)
            ? NoContent()
            : BadRequest(new { error = "Invalid reset token or password policy violation." });
    }

    [Authorize]
    [HttpPost("staff/change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        return await _auth.ChangePasswordAsync(CurrentUserId(), request, cancellationToken)
            ? NoContent()
            : BadRequest(new { error = "Invalid current password or password policy violation." });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var me = await _auth.GetMeAsync(CurrentUserId(), cancellationToken);
        return me is null ? Unauthorized() : Ok(new { user = me, me.Roles, me.Permissions, me.Hotels, me.Menus });
    }

    [HttpPost("staff/mfa/verify")]
    [EnableRateLimiting("LoginPolicy")]
    public async Task<IActionResult> VerifyMfa([FromBody] StaffMfaVerifyRequest request, CancellationToken cancellationToken)
    {
        request.SetRequestMetadata(ClientIp(), Request.Headers.UserAgent.ToString());
        var result = await _auth.VerifyMfaAsync(request, cancellationToken);
        if (result is null) return Unauthorized(new { error = "Invalid or expired verification code." });

        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresOnUtc);
        return Ok(new { result.AccessToken, result.User, result.MfaRequired });
    }

    private void SetRefreshCookie(string token, DateTime? expiresOnUtc)
    {
        Response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = !_environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Expires = expiresOnUtc is null
                ? DateTimeOffset.UtcNow.AddDays(1)
                : new DateTimeOffset(DateTime.SpecifyKind(expiresOnUtc.Value, DateTimeKind.Utc))
        });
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
