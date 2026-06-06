using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/admin/ota/go-mmt")]
[Authorize]
public sealed class GoMmtOtaController : ControllerBase
{
    private readonly IGoMmtIntegrationService _service;

    public GoMmtOtaController(IGoMmtIntegrationService service) => _service = service;

    [HttpGet("health")]
    [RequirePermission(ProductionPermissions.GoMmtHealthView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(GoMmtHealthPage), StatusCodes.Status200OK)]
    public async Task<IActionResult> Health([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListHealthAsync(query, cancellationToken));

    [HttpGet("settlements")]
    [RequirePermission(ProductionPermissions.GoMmtSettlementManage)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(GoMmtSettlementPage), StatusCodes.Status200OK)]
    public async Task<IActionResult> Settlements([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListSettlementsAsync(query, cancellationToken));

    [HttpPost("settlements/{settlementRecordId:guid}/reconcile")]
    [RequirePermission(ProductionPermissions.GoMmtSettlementManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<GoMmtSettlementRecordDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReconcileSettlement(Guid settlementRecordId, [FromBody] GoMmtSettlementReconcileRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.ReconcileSettlementAsync(settlementRecordId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("invoice-uploads")]
    [RequirePermission(ProductionPermissions.GoMmtInvoiceManage)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(GoMmtInvoiceUploadPage), StatusCodes.Status200OK)]
    public async Task<IActionResult> InvoiceUploads([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListInvoiceUploadsAsync(query, cancellationToken));

    [HttpPost("invoice-uploads/{invoiceUploadRecordId:guid}/upload")]
    [RequirePermission(ProductionPermissions.GoMmtInvoiceManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<GoMmtInvoiceUploadRecordDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UploadInvoice(Guid invoiceUploadRecordId, [FromBody] GoMmtInvoiceUploadRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.UploadInvoiceAsync(invoiceUploadRecordId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
