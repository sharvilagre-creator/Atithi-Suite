using System.Security.Claims;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Application.DTOs.UserSettings;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Validators.UserSettings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/user-settings")]
[Produces("application/json")]
public sealed class UserSettingsController : ControllerBase
{
    private readonly IUserSettingsService _service;

    public UserSettingsController(IUserSettingsService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(UserSettingsOverviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetOverviewAsync(CurrentUserId(), cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpPut("profile")]
    [ProducesResponseType(typeof(UserSettingsProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateUserSettingsProfileRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpdateProfileAsync(CurrentUserId(), request, cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpPost("contact-changes")]
    [ProducesResponseType(typeof(ContactChangeRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestContactChange([FromBody] RequestContactChangeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.RequestContactChangeAsync(
                CurrentUserId(),
                request,
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                Request.Headers.UserAgent.ToString(),
                cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpDelete("contact-changes/{verificationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CancelContactChange(Guid verificationId, CancellationToken cancellationToken)
    {
        try
        {
            await _service.CancelContactChangeAsync(CurrentUserId(), verificationId, cancellationToken);
            return NoContent();
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpPost("contact-changes/{verificationId:guid}/verify")]
    [ProducesResponseType(typeof(VerifyContactChangeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VerifyContactChange(Guid verificationId, [FromBody] VerifyContactChangeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.VerifyContactChangeAsync(CurrentUserId(), verificationId, request, cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpGet("security")]
    [ProducesResponseType(typeof(UserSettingsSecurityDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSecurity(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetSecurityAsync(CurrentUserId(), cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpGet("preferences")]
    [ProducesResponseType(typeof(UserDisplayPreferenceDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPreferences(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetPreferencesAsync(CurrentUserId(), cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpPut("preferences")]
    [ProducesResponseType(typeof(UserDisplayPreferenceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SavePreferences([FromBody] UpdateUserDisplayPreferenceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.SavePreferencesAsync(CurrentUserId(), request, cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpGet("notification-preferences")]
    [ProducesResponseType(typeof(IReadOnlyList<UserSettingsNotificationGroupDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotificationPreferences(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetNotificationPreferencesAsync(CurrentUserId(), cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpPut("notification-preferences/{groupCode}")]
    [ProducesResponseType(typeof(UserSettingsNotificationGroupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SaveNotificationPreferenceGroup(
        string groupCode,
        [FromBody] UpdateNotificationPreferenceGroupRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.SaveNotificationPreferenceGroupAsync(CurrentUserId(), groupCode, request, cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpGet("activity/login-history")]
    [ProducesResponseType(typeof(PagedResponse<UserSettingsLoginActivityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLoginHistory([FromQuery] UserSettingsActivityQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetLoginHistoryAsync(CurrentUserId(), query, cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpGet("activity/sessions")]
    [ProducesResponseType(typeof(PagedResponse<UserSettingsSessionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions([FromQuery] UserSettingsSessionQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetSessionsAsync(CurrentUserId(), query, CurrentSessionId(), cancellationToken));
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    [HttpPost("activity/sessions/{sessionId:guid}/revoke")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(UserSettingsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RevokeSession(
        Guid sessionId,
        [FromBody] RevokeUserSettingsSessionRequest? request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _service.RevokeSessionAsync(CurrentUserId(), sessionId, request ?? new RevokeUserSettingsSessionRequest(), CurrentSessionId(), cancellationToken);
            return NoContent();
        }
        catch (Exception ex) when (IsHandled(ex))
        {
            return ToActionResult(ex);
        }
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }

    private Guid? CurrentSessionId()
    {
        var value = User.FindFirstValue("session_id");
        if (string.IsNullOrWhiteSpace(value) && Request.Headers.TryGetValue("X-Session-Id", out var headerValue))
        {
            value = headerValue.ToString();
        }

        return Guid.TryParse(value, out var sessionId) ? sessionId : null;
    }

    private static bool IsHandled(Exception ex) =>
        ex is UserSettingsValidationException
            or UserSettingsNotFoundException
            or UserSettingsConflictException
            or UserSettingsForbiddenException
            or NotificationValidationException
            or NotificationNotFoundException
            or SqlException;

    private ObjectResult ToActionResult(Exception ex)
    {
        return ex switch
        {
            UserSettingsValidationException validation => BadRequest(new UserSettingsErrorResponse
            {
                Error = validation.Message,
                Code = "UserSettings.Validation",
                Errors = validation.Errors
            }),
            UserSettingsNotFoundException => NotFound(Error(ex.Message, "UserSettings.NotFound")),
            UserSettingsConflictException => Conflict(Error(ex.Message, "UserSettings.Conflict")),
            UserSettingsForbiddenException => StatusCode(StatusCodes.Status403Forbidden, Error(ex.Message, "UserSettings.Forbidden")),
            NotificationValidationException validation => BadRequest(new UserSettingsErrorResponse
            {
                Error = validation.Message,
                Code = "UserSettings.NotificationValidation",
                Errors = validation.Errors
            }),
            NotificationNotFoundException => Conflict(Error(ex.Message, "UserSettings.Notification")),
            SqlException sql when sql.Number is 51020 or 51021 or 51022 or 51023 or 51024 => Conflict(Error(sql.Message, "UserSettings.Conflict")),
            SqlException sql => StatusCode(StatusCodes.Status400BadRequest, Error(sql.Message, "UserSettings.Persistence")),
            _ => StatusCode(StatusCodes.Status500InternalServerError, Error("Unexpected user settings error.", "UserSettings.Unexpected"))
        };
    }

    private static UserSettingsErrorResponse Error(string message, string code) => new()
    {
        Error = message,
        Code = code
    };
}
