using AtithiSuite.Application.DTOs.Auth;
using AtithiSuite.Application.Services;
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
        var result = await _auth.LoginAsync(request);
        if (result is null) return Unauthorized(new { error = "Invalid credentials." });

        SetRefreshCookie(result.RefreshToken);
        return Ok(new { result.AccessToken, result.User });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        var token  = Request.Cookies[CookieName];
        var result = await _auth.RefreshAsync(token);
        if (result is null) return Unauthorized(new { error = "Invalid or expired refresh token." });

        SetRefreshCookie(result.RefreshToken);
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

    private void SetRefreshCookie(string token)
    {
        var opts = new CookieOptions
        {
            HttpOnly  = true,
            Secure    = !_environment.IsDevelopment(),
            SameSite  = SameSiteMode.Strict,
            Expires   = DateTimeOffset.UtcNow.AddDays(7)
        };
        Response.Cookies.Append(CookieName, token, opts);
    }
}
