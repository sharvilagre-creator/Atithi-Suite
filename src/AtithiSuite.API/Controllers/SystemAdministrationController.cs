using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Owner,Manager")]
[RequirePermission(ProductionPermissions.AdminManage)]
[Route("api/v1/system")]
public sealed class SystemAdministrationController : ControllerBase
{
    private readonly IAuditLogService _auditLogs;
    private readonly IProductionReadinessService _productionReadiness;
    private readonly IBackgroundJobAdminService _backgroundJobs;
    private readonly ISystemHealthService _systemHealth;

    public SystemAdministrationController(
        IAuditLogService auditLogs,
        IProductionReadinessService productionReadiness,
        IBackgroundJobAdminService backgroundJobs,
        ISystemHealthService systemHealth)
    {
        _auditLogs = auditLogs;
        _productionReadiness = productionReadiness;
        _backgroundJobs = backgroundJobs;
        _systemHealth = systemHealth;
    }

    [HttpGet("audit-logs")]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<ActionResult<PagedResponse<AuditLogDto>>> ListAuditLogs([FromQuery] AuditLogListQuery query, CancellationToken cancellationToken) =>
        Ok(await _auditLogs.ListAsync(query, cancellationToken));

    [HttpGet("audit-logs/{id:guid}")]
    public async Task<ActionResult<AuditLogDto>> GetAuditLog(Guid id, CancellationToken cancellationToken)
    {
        var auditLog = await _auditLogs.GetAsync(id, cancellationToken);
        return auditLog is null ? NotFound() : Ok(auditLog);
    }

    [HttpGet("error-logs")]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<ActionResult<PagedResponse<ApiErrorLogDto>>> ListErrorLogs([FromQuery] ApiErrorLogListQuery query, CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.ListApiErrorLogsAsync(query, cancellationToken));

    [HttpGet("error-logs/{id:guid}")]
    public async Task<ActionResult<ApiErrorLogDto>> GetErrorLog(Guid id, CancellationToken cancellationToken)
    {
        var errorLog = await _productionReadiness.GetApiErrorLogAsync(id, cancellationToken);
        return errorLog is null ? NotFound() : Ok(errorLog);
    }

    [HttpGet("background-jobs")]
    public async Task<ActionResult<IReadOnlyList<BackgroundJobDto>>> ListBackgroundJobs(CancellationToken cancellationToken) =>
        Ok(await _backgroundJobs.ListJobsAsync(cancellationToken));

    [HttpGet("background-jobs/{jobName}/runs")]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<ActionResult<PagedResponse<BackgroundJobRunDto>>> ListBackgroundJobRuns(
        string jobName,
        [FromQuery] BackgroundJobRunQueryDto query,
        CancellationToken cancellationToken) =>
        Ok(await _backgroundJobs.ListRunsAsync(jobName, query, cancellationToken));

    [HttpPost("background-jobs/{jobName}/run-now")]
    public async Task<ActionResult<BackgroundJobRunDto>> RunBackgroundJobNow(
        string jobName,
        [FromBody] BackgroundJobActionRequest? request,
        CancellationToken cancellationToken) =>
        Accepted(await _backgroundJobs.RunNowAsync(jobName, CurrentUserId(), request ?? new BackgroundJobActionRequest(), cancellationToken));

    [HttpPost("background-jobs/{jobName}/retry")]
    public async Task<ActionResult<BackgroundJobRunDto>> RetryBackgroundJob(
        string jobName,
        [FromBody] BackgroundJobActionRequest? request,
        CancellationToken cancellationToken) =>
        Accepted(await _backgroundJobs.RetryAsync(jobName, CurrentUserId(), request ?? new BackgroundJobActionRequest(), cancellationToken));

    [HttpPatch("background-jobs/{jobName}/enabled")]
    public async Task<ActionResult<BackgroundJobDto>> SetBackgroundJobEnabled(
        string jobName,
        [FromBody] BackgroundJobEnabledRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _backgroundJobs.SetEnabledAsync(jobName, CurrentUserId(), request, cancellationToken));

    [HttpGet("failed-notifications")]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<ActionResult<PagedResponse<FailedNotificationDto>>> ListFailedNotifications(
        [FromQuery] FailedNotificationQuery query,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.ListFailedNotificationsAsync(query, cancellationToken));

    [HttpPost("failed-notifications/{id:guid}/retry")]
    public async Task<ActionResult<SupportOperationResponse>> RetryFailedNotification(
        Guid id,
        [FromBody] SupportOperationRequest? request,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.RetryFailedNotificationAsync(id, CurrentUserId(), request ?? new SupportOperationRequest(), cancellationToken));

    [HttpGet("failed-payments")]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<ActionResult<PagedResponse<FailedPaymentDto>>> ListFailedPayments(
        [FromQuery] FailedPaymentQuery query,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.ListFailedPaymentsAsync(query, cancellationToken));

    [HttpPost("failed-payments/{id:guid}/retry")]
    public async Task<ActionResult<SupportOperationResponse>> RetryFailedPayment(
        Guid id,
        [FromBody] SupportOperationRequest? request,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.RetryFailedPaymentAsync(id, CurrentUserId(), request ?? new SupportOperationRequest(), cancellationToken));

    [HttpPost("support-operations/{operationType}")]
    public async Task<ActionResult<SupportOperationResponse>> RecordSupportOperation(
        string operationType,
        [FromBody] SupportOperationRequest? request,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.RecordSupportOperationAsync(operationType, CurrentUserId(), request ?? new SupportOperationRequest(), cancellationToken));

    [HttpGet("support-operations")]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<ActionResult<PagedResponse<SupportOperationLogDto>>> ListSupportOperations(
        [FromQuery] SupportOperationListQueryDto query,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.ListSupportOperationsAsync(query, cancellationToken));

    [HttpGet("readiness-checklists")]
    public async Task<ActionResult<IReadOnlyList<ReadinessChecklistRunDto>>> ListReadinessChecklistRuns(
        [FromQuery] ReadinessChecklistRunQueryDto query,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.ListReadinessChecklistRunsAsync(query, cancellationToken));

    [HttpPost("readiness-checklists")]
    public async Task<ActionResult<ReadinessChecklistRunDto>> CreateReadinessChecklistRun(
        [FromBody] ReadinessChecklistCreateRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.CreateReadinessChecklistRunAsync(request, CurrentUserId(), cancellationToken));

    [HttpGet("readiness-checklists/{runId:guid}/items")]
    public async Task<ActionResult<IReadOnlyList<ReadinessChecklistItemDto>>> ListReadinessChecklistItems(
        Guid runId,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.ListReadinessChecklistItemsAsync(runId, cancellationToken));

    [HttpPatch("readiness-checklists/{runId:guid}/items/{itemId:guid}")]
    public async Task<ActionResult<ReadinessChecklistItemDto>> UpdateReadinessChecklistItem(
        Guid runId,
        Guid itemId,
        [FromBody] ReadinessChecklistItemUpdateRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.UpdateReadinessChecklistItemAsync(runId, itemId, request, CurrentUserId(), cancellationToken));

    [HttpPost("readiness-checklists/{runId:guid}/approve")]
    public async Task<ActionResult<ReadinessChecklistRunDto>> ApproveReadinessChecklistRun(
        Guid runId,
        [FromBody] ReadinessChecklistApprovalRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _productionReadiness.ApproveReadinessChecklistRunAsync(runId, request, CurrentUserId(), cancellationToken));

    [HttpGet("health")]
    public async Task<ActionResult<HealthCheckResponse>> GetSystemHealth(CancellationToken cancellationToken) =>
        Ok(await _systemHealth.GetReadinessAsync(HttpContext.TraceIdentifier, includeDiagnostics: true, cancellationToken: cancellationToken));

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }
}
