using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class CommunicationController : ControllerBase
{
    private readonly ICommunicationService _service;

    public CommunicationController(ICommunicationService service) => _service = service;

    [HttpGet("communication/lookups")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    public async Task<IActionResult> GetLookups(CancellationToken cancellationToken) =>
        Ok(await _service.GetLookupsAsync(CurrentUserId(), CanManageAll, cancellationToken));

    [HttpGet("notification-templates")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    public async Task<IActionResult> GetNotificationTemplates([FromQuery] NotificationTemplateListQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetNotificationTemplatesAsync(query, cancellationToken));
        }
        catch (CommunicationValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPost("notification-templates")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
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
    [RequirePermission(ProductionPermissions.NotificationManage)]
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
    [RequirePermission(ProductionPermissions.NotificationManage)]
    public async Task<IActionResult> DeleteNotificationTemplate(Guid id, CancellationToken cancellationToken) =>
        await _service.DeleteNotificationTemplateAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpPost("notification-templates/{id:guid}/preview")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    public async Task<IActionResult> PreviewNotificationTemplate(Guid id, [FromBody] NotificationTemplatePreviewRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.PreviewNotificationTemplateAsync(id, request, cancellationToken));
        }
        catch (NotificationNotFoundException ex) { return NotFound(new CommunicationErrorResponse { Message = ex.Message }); }
    }

    [HttpPost("notification-templates/{id:guid}/test-send")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    public async Task<IActionResult> TestSendNotificationTemplate(Guid id, [FromBody] NotificationTemplateTestSendRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.TestSendNotificationTemplateAsync(id, request, CurrentUserId(), cancellationToken));
        }
        catch (CommunicationValidationException ex) { return BadRequest(ToError(ex)); }
        catch (NotificationRenderingException ex) { return BadRequest(new CommunicationErrorResponse { Message = ex.Message }); }
        catch (NotificationNotFoundException ex) { return NotFound(new CommunicationErrorResponse { Message = ex.Message }); }
    }

    private static CommunicationErrorResponse ToError(CommunicationValidationException exception) => new()
    {
        Message = exception.Message,
        Errors = exception.Errors
    };

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : Guid.Empty;
    }

    private bool CanManageAll => User.IsInRole("Admin");
}
