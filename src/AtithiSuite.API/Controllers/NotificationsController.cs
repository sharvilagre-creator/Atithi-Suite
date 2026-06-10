using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _service;

    public NotificationsController(INotificationService service) => _service = service;

    [HttpGet("dashboard")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.LogView)]
    [ProducesResponseType(typeof(NotificationDashboardResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard([FromQuery] NotificationDashboardQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetDashboardAsync(query, cancellationToken));

    [HttpGet("queue")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.QueueView)]
    [ProducesResponseType(typeof(NotificationQueueListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CommunicationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetQueue([FromQuery] NotificationQueueListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetQueueAsync(query, cancellationToken));

    [HttpGet("queue/{id:guid}")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.QueueView)]
    [ProducesResponseType(typeof(NotificationQueueDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CommunicationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetQueueItem(Guid id, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetQueueItemAsync(id, cancellationToken));

    [HttpPost("queue/{id:guid}/retry")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.QueueRetry)]
    [ProducesResponseType(typeof(NotificationOperationResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Retry(Guid id, [FromBody] NotificationActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.RetryQueueItemAsync(id, CurrentUserId(), request.Reason, cancellationToken));

    [HttpPost("queue/{id:guid}/cancel")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.QueueCancel)]
    [ProducesResponseType(typeof(NotificationOperationResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] NotificationActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CancelQueueItemAsync(id, CurrentUserId(), request.Reason, cancellationToken));

    [HttpPost("queue/{id:guid}/mark-skipped")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.QueueCancel)]
    [ProducesResponseType(typeof(NotificationOperationResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkSkipped(Guid id, [FromBody] NotificationActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.MarkQueueItemSkippedAsync(id, CurrentUserId(), request.Reason, cancellationToken));

    [HttpGet("logs")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.LogView)]
    [ProducesResponseType(typeof(NotificationLogListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CommunicationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetLogs([FromQuery] NotificationLogListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetLogsAsync(query, cancellationToken));

    [HttpGet("logs/{id:guid}")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.LogView)]
    [ProducesResponseType(typeof(NotificationLogDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CommunicationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLog(Guid id, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetLogAsync(id, cancellationToken));

    [HttpPost("logs/{id:guid}/resend")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.LogResend)]
    [ProducesResponseType(typeof(NotificationOperationResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Resend(Guid id, [FromBody] NotificationActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.ResendLogAsync(id, CurrentUserId(), request.Reason, cancellationToken));

    [HttpGet("providers")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.ProviderSettingsManage)]
    [ProducesResponseType(typeof(IReadOnlyList<NotificationProviderLookupDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProviders([FromQuery] Guid? hotelId, [FromQuery] string? channel, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetProviderLookupsAsync(hotelId, channel, cancellationToken));

    [HttpPost("providers")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.ProviderSettingsManage)]
    [ProducesResponseType(typeof(NotificationProviderLookupDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveProvider([FromBody] NotificationProviderSettingsRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveProviderSettingsAsync(request, CurrentUserId(), cancellationToken));

    [HttpPost("manual-send")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.ManualSend)]
    [ProducesResponseType(typeof(NotificationOperationResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ManualSend([FromBody] ManualNotificationRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SendManualAsync(request, CurrentUserId(), cancellationToken));

    [HttpGet("in-app")]
    [ProducesResponseType(typeof(InAppNotificationListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInApp([FromQuery] InAppNotificationListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetInAppNotificationsAsync(query, CurrentUserId(), cancellationToken));

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(NotificationUnreadCountResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetUnreadCountAsync(hotelId, CurrentUserId(), cancellationToken));

    [HttpGet("in-app/{id:guid}")]
    [ProducesResponseType(typeof(InAppNotificationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CommunicationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInAppDetail(Guid id, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetInAppNotificationAsync(id, CurrentUserId(), cancellationToken));

    [HttpPost("in-app")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.InAppSend)]
    [ProducesResponseType(typeof(InAppNotificationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateInApp([FromBody] CreateInAppNotificationRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CreateInAppNotificationAsync(request, CurrentUserId(), cancellationToken));

    [HttpPost("in-app/{id:guid}/mark-read")]
    [ProducesResponseType(typeof(InAppNotificationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkInAppRead(Guid id, CancellationToken cancellationToken) =>
        await Execute(() => _service.MarkInAppNotificationReadAsync(id, CurrentUserId(), cancellationToken));

    [HttpPost("in-app/{id:guid}/mark-unread")]
    [ProducesResponseType(typeof(InAppNotificationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkInAppUnread(Guid id, CancellationToken cancellationToken) =>
        await Execute(() => _service.MarkInAppNotificationUnreadAsync(id, CurrentUserId(), cancellationToken));

    [HttpPost("in-app/read-all")]
    [ProducesResponseType(typeof(InAppNotificationBulkActionResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllInAppRead([FromBody] InAppNotificationBulkActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.MarkAllInAppNotificationsReadAsync(request, CurrentUserId(), cancellationToken));

    [HttpPost("in-app/{id:guid}/archive")]
    [ProducesResponseType(typeof(InAppNotificationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ArchiveInApp(Guid id, CancellationToken cancellationToken) =>
        await Execute(() => _service.ArchiveInAppNotificationAsync(id, CurrentUserId(), cancellationToken));

    [HttpPost("in-app/archive-all")]
    [ProducesResponseType(typeof(InAppNotificationBulkActionResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ArchiveAllInApp([FromBody] InAppNotificationBulkActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.ArchiveAllInAppNotificationsAsync(request, CurrentUserId(), cancellationToken));

    [HttpGet("reminder-schedules")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.RemindersManage)]
    [ProducesResponseType(typeof(NotificationReminderScheduleListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReminderSchedules([FromQuery] NotificationReminderScheduleListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetReminderSchedulesAsync(query, cancellationToken));

    [HttpPost("reminder-schedules")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.RemindersManage)]
    [ProducesResponseType(typeof(NotificationReminderScheduleDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveReminderSchedule([FromBody] UpsertNotificationReminderScheduleRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveReminderScheduleAsync(request, CurrentUserId(), cancellationToken));

    [HttpGet("manager-summary-schedules")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.RemindersManage)]
    [ProducesResponseType(typeof(ManagerSummaryScheduleListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetManagerSummarySchedules([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetManagerSummarySchedulesAsync(hotelId, cancellationToken));

    [HttpPost("manager-summary-schedules")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.RemindersManage)]
    [ProducesResponseType(typeof(ManagerSummaryScheduleDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveManagerSummarySchedule([FromBody] UpsertManagerSummaryScheduleRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveManagerSummaryScheduleAsync(request, CurrentUserId(), cancellationToken));

    [HttpGet("rules")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.RulesManage)]
    [ProducesResponseType(typeof(NotificationRuleListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRules([FromQuery] NotificationRuleListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetRulesAsync(query, cancellationToken));

    [HttpPost("rules")]
    [RequirePermission(ProductionPermissions.NotificationManage)]
    [Authorize(Policy = NotificationPermissions.RulesManage)]
    [ProducesResponseType(typeof(NotificationRuleDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveRule([FromBody] UpsertNotificationRuleRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveRuleAsync(request, CurrentUserId(), cancellationToken));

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
