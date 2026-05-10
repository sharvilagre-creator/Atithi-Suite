using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize(Roles = RoomSetupAuthorization.SetupRoles)]
public sealed class CommunicationController : ControllerBase
{
    private readonly ICommunicationService _service;

    public CommunicationController(ICommunicationService service) => _service = service;

    [HttpGet("communication/lookups")]
    public async Task<IActionResult> GetLookups(CancellationToken cancellationToken) =>
        Ok(await _service.GetLookupsAsync(cancellationToken));

    [HttpGet("notification-templates")]
    public async Task<IActionResult> GetNotificationTemplates([FromQuery] NotificationTemplateListQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetNotificationTemplatesAsync(query, cancellationToken));
        }
        catch (CommunicationValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPost("notification-templates")]
    public async Task<IActionResult> CreateNotificationTemplate([FromBody] UpsertNotificationTemplateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateNotificationTemplateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetNotificationTemplates), new { id = created.Id }, created);
        }
        catch (CommunicationConflictException ex) { return Conflict(ToError(ex)); }
        catch (CommunicationValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPut("notification-templates/{id:guid}")]
    public async Task<IActionResult> UpdateNotificationTemplate(Guid id, [FromBody] UpsertNotificationTemplateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.UpdateNotificationTemplateAsync(id, request, cancellationToken) ? NoContent() : NotFound();
        }
        catch (CommunicationConflictException ex) { return Conflict(ToError(ex)); }
        catch (CommunicationValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpDelete("notification-templates/{id:guid}")]
    public async Task<IActionResult> DeleteNotificationTemplate(Guid id, CancellationToken cancellationToken) =>
        await _service.DeleteNotificationTemplateAsync(id, cancellationToken) ? NoContent() : NotFound();

    private static CommunicationErrorResponse ToError(CommunicationValidationException exception) => new()
    {
        Message = exception.Message,
        Errors = exception.Errors
    };
}
