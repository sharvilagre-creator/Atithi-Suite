using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/push")]
[Authorize]
public sealed class PushDevicesController : ControllerBase
{
    private readonly INotificationService _service;

    public PushDevicesController(INotificationService service) => _service = service;

    [HttpGet("devices")]
    [ProducesResponseType(typeof(PushDeviceListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDevices(CancellationToken cancellationToken) =>
        await Execute(() => _service.GetPushDevicesAsync(CurrentUserId(), cancellationToken));

    [HttpPost("devices/register")]
    [ProducesResponseType(typeof(PushDeviceDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Register([FromBody] PushDeviceRegistrationRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.RegisterPushDeviceAsync(request, CurrentUserId(), cancellationToken));

    [HttpPost("devices/unregister")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unregister([FromBody] PushDeviceUnregisterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _service.UnregisterPushDeviceAsync(request, CurrentUserId(), cancellationToken);
            return NoContent();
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

    [HttpPost("test")]
    [ProducesResponseType(typeof(PushTestResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> SendTest([FromBody] PushTestRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SendPushTestAsync(request, CurrentUserId(), cancellationToken));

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
