using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Auth;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/customer/auth")]
public sealed class CustomerAuthController : ControllerBase
{
    private const string CookieName = "customerRefreshToken";
    private readonly ICustomerAuthService _auth;
    private readonly IWebHostEnvironment _environment;

    public CustomerAuthController(ICustomerAuthService auth, IWebHostEnvironment environment)
    {
        _auth = auth;
        _environment = environment;
    }

    [HttpPost("request-otp")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerOtp)]
    public async Task<IActionResult> RequestOtp([FromBody] CustomerOtpRequestDto request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _auth.RequestOtpAsync(request, cancellationToken));
        }
        catch (IdentityAccessValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("verify-otp")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerOtp)]
    public async Task<IActionResult> VerifyOtp([FromBody] CustomerOtpVerifyRequest request, CancellationToken cancellationToken)
    {
        var context = new LoginRequest { DeviceId = request.DeviceId, DeviceName = request.DeviceName };
        context.SetRequestMetadata(ClientIp(), Request.Headers.UserAgent.ToString());

        var result = await _auth.VerifyOtpAsync(request, context, cancellationToken);
        if (result is null) return Unauthorized(new { error = "Invalid or expired OTP." });

        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresOnUtc);
        return Ok(new { result.AccessToken, result.User });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var context = new LoginRequest();
        context.SetRequestMetadata(ClientIp(), Request.Headers.UserAgent.ToString());
        var result = await _auth.RefreshAsync(Request.Cookies[CookieName], context, cancellationToken);
        if (result is null) return Unauthorized(new { error = "Invalid or expired refresh token." });

        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresOnUtc);
        return Ok(new { result.AccessToken, result.User });
    }

    [HttpPost("refresh-token")]
    public Task<IActionResult> RefreshToken(CancellationToken cancellationToken) => Refresh(cancellationToken);

    [Authorize(Policy = "customer.self-service")]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await _auth.RevokeTokenAsync(Request.Cookies[CookieName], cancellationToken);
        Response.Cookies.Delete(CookieName);
        return NoContent();
    }

    [Authorize(Policy = "customer.self-service")]
    [HttpGet("/api/v1/customer/me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var me = await _auth.GetMeAsync(CurrentUserId(), cancellationToken);
        return me is null ? Unauthorized() : Ok(new { user = me });
    }

    private void SetRefreshCookie(string token, DateTime? expiresOnUtc)
    {
        Response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = !_environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Expires = expiresOnUtc is null
                ? DateTimeOffset.UtcNow.AddDays(30)
                : new DateTimeOffset(DateTime.SpecifyKind(expiresOnUtc.Value, DateTimeKind.Utc))
        });
    }

    private string? ClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }
}
