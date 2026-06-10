using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/notifications/preferences")]
[Authorize]
public sealed class NotificationPreferencesController : ControllerBase
{
    private readonly INotificationService _service;

    public NotificationPreferencesController(INotificationService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(NotificationPreferenceListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromQuery] string? eventCode, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetPreferencesAsync(eventCode, CurrentUserId(), cancellationToken));

    [HttpPut]
    [ProducesResponseType(typeof(NotificationPreferenceDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Save([FromBody] NotificationPreferenceUpsertRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SavePreferenceAsync(request, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> Execute<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (NotificationValidationException ex)
        {
            return BadRequest(new CommunicationErrorResponse { Message = ex.Message, Errors = new Dictionary<string, string[]>(ex.Errors) });
        }
        catch (NotificationNotFoundException ex)
        {
            return NotFound(new CommunicationErrorResponse { Message = ex.Message });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : Guid.Empty;
    }
}
