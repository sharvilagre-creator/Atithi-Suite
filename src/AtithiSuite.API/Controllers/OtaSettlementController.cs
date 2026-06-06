using System.Security.Claims;
using System.Security.Cryptography;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Validators.Distribution;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/admin/ota/settlements")]
[Authorize]
public sealed class OtaSettlementController : ControllerBase
{
    private readonly IOtaSettlementFinanceService _service;

    public OtaSettlementController(IOtaSettlementFinanceService service) => _service = service;

    [HttpGet("dashboard")]
    [RequirePermission(ProductionPermissions.OtaSettlementDashboardView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaSettlementDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard([FromQuery] OtaSettlementDashboardQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.GetDashboardAsync(query, cancellationToken));

    [HttpGet("batches")]
    [RequirePermission(ProductionPermissions.OtaSettlementBatchView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaSettlementBatchDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Batches([FromQuery] OtaSettlementBatchQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListBatchesAsync(query, cancellationToken));

    [HttpPost("batches")]
    [RequirePermission(ProductionPermissions.OtaSettlementBatchCreate)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementBatchDetailDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateBatch([FromBody] OtaSettlementBatchRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateBatchAsync(request, CurrentUserId(), cancellationToken);
        if (!result.Success || result.Data is null)
        {
            return Conflict(result);
        }

        return CreatedAtAction(nameof(Batch), new { batchId = result.Data.BatchId }, result);
    }

    [HttpGet("batches/{batchId:guid}")]
    [RequirePermission(ProductionPermissions.OtaSettlementBatchView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaSettlementBatchDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Batch(Guid batchId, CancellationToken cancellationToken)
    {
        var result = await _service.GetBatchAsync(batchId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("batches/{batchId:guid}")]
    [RequirePermission(ProductionPermissions.OtaSettlementBatchEdit)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementBatchDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateBatch(Guid batchId, [FromBody] OtaSettlementBatchRequest request, CancellationToken cancellationToken) =>
        Result(await _service.UpdateBatchAsync(batchId, request, CurrentUserId(), cancellationToken));

    [HttpPost("batches/{batchId:guid}/validate")]
    [RequirePermission(ProductionPermissions.OtaSettlementImport)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementValidationResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ValidateBatch(Guid batchId, CancellationToken cancellationToken) =>
        Result(await _service.ValidateBatchAsync(batchId, CurrentUserId(), cancellationToken));

    [HttpPost("batches/{batchId:guid}/auto-match")]
    [RequirePermission(ProductionPermissions.OtaSettlementAutoMatch)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementAutoMatchResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> AutoMatch(Guid batchId, [FromBody] OtaSettlementActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _service.AutoMatchBatchAsync(batchId, request ?? new OtaSettlementActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("batches/{batchId:guid}/mark-ready")]
    [RequirePermission(ProductionPermissions.OtaSettlementPostAccounting)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementBatchDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkReady(Guid batchId, [FromBody] OtaSettlementActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _service.MarkReadyAsync(batchId, request ?? new OtaSettlementActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("batches/{batchId:guid}/bank-match")]
    [RequirePermission(ProductionPermissions.OtaSettlementBankMatch)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementBankMatchDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BankMatch(Guid batchId, [FromBody] OtaSettlementBankMatchRequest request, CancellationToken cancellationToken) =>
        Result(await _service.BankMatchAsync(batchId, request, CurrentUserId(), cancellationToken));

    [HttpPost("batches/{batchId:guid}/manual-bank-match")]
    [RequirePermission(ProductionPermissions.OtaSettlementBankMatch)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementBankMatchDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ManualBankMatch(Guid batchId, [FromBody] OtaSettlementManualBankMatchRequest request, CancellationToken cancellationToken) =>
        Result(await _service.ManualBankMatchAsync(batchId, request, CurrentUserId(), cancellationToken));

    [HttpPost("batches/{batchId:guid}/post-accounting")]
    [RequirePermission(ProductionPermissions.OtaSettlementPostAccounting)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementAccountingPostingDto>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> PostAccounting(Guid batchId, [FromBody] OtaSettlementPostAccountingRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.PostAccountingAsync(batchId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : Conflict(result);
    }

    [HttpPost("batches/{batchId:guid}/close")]
    [RequirePermission(ProductionPermissions.OtaSettlementClose)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementBatchDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Close(Guid batchId, [FromBody] OtaSettlementActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _service.CloseBatchAsync(batchId, request ?? new OtaSettlementActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("import-file")]
    [RequirePermission(ProductionPermissions.OtaSettlementImport)]
    [EnableRateLimiting(ProductionRatePolicies.Upload)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSettlementImportResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportFile([FromForm] OtaSettlementImportFormRequest request, CancellationToken cancellationToken)
    {
        if (request.File is null || request.File.Length == 0)
        {
            return BadRequest(new OtaApiResponse<OtaSettlementImportResultDto> { Success = false, Message = "OTA_SETTLEMENT_IMPORT_FILE_REQUIRED: Import file is required." });
        }

        await using var stream = request.File.OpenReadStream();
        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync(cancellationToken);
        var hash = string.IsNullOrWhiteSpace(request.FileHash)
            ? Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(content))).ToLowerInvariant()
            : request.FileHash;

        var importRequest = new OtaSettlementImportRequest
        {
            HotelId = request.HotelId,
            OtaConnectionId = request.OtaConnectionId,
            OtaChannelId = request.OtaChannelId,
            BatchNumber = request.BatchNumber,
            ExternalSettlementId = request.ExternalSettlementId,
            SettlementPeriodFrom = request.SettlementPeriodFrom,
            SettlementPeriodTo = request.SettlementPeriodTo,
            SettlementDate = request.SettlementDate,
            CurrencyCode = request.CurrencyCode,
            GrossAmount = request.GrossAmount,
            CommissionAmount = request.CommissionAmount,
            TaxAmount = request.TaxAmount,
            TdsAmount = request.TdsAmount,
            NetAmount = request.NetAmount,
            FileName = request.File.FileName,
            ContentType = request.File.ContentType,
            FileSizeBytes = request.File.Length,
            FileHash = hash,
            FileContent = content,
            HasHeaderRow = request.HasHeaderRow,
            Note = request.Note
        };

        var validation = new OtaSettlementImportRequestValidator().Validate(importRequest);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(error => error.ErrorMessage));
            return BadRequest(new OtaApiResponse<OtaSettlementImportResultDto> { Success = false, Message = $"OTA_SETTLEMENT_IMPORT_VALIDATION_FAILED: {errors}" });
        }

        var result = await _service.ImportFileAsync(importRequest, CurrentUserId(), cancellationToken);

        return Result(result);
    }

    [HttpGet("lines")]
    [RequirePermission(ProductionPermissions.OtaSettlementBatchView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaSettlementLineDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Lines([FromQuery] OtaSettlementLineQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListLinesAsync(query, cancellationToken));

    [HttpGet("lines/{lineId:guid}")]
    [RequirePermission(ProductionPermissions.OtaSettlementBatchView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaSettlementLineDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Line(Guid lineId, [FromQuery] bool includeRawPayload, CancellationToken cancellationToken)
    {
        if (includeRawPayload && !CanViewRawPayload())
        {
            return Forbid();
        }

        var result = await _service.GetLineAsync(lineId, includeRawPayload, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("lines/{lineId:guid}/match")]
    [RequirePermission(ProductionPermissions.OtaSettlementManualMatch)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> MatchLine(Guid lineId, [FromBody] OtaSettlementManualMatchRequest request, CancellationToken cancellationToken) =>
        Result(await _service.MatchLineAsync(lineId, request, CurrentUserId(), cancellationToken));

    [HttpPost("lines/{lineId:guid}/unmatch")]
    [RequirePermission(ProductionPermissions.OtaSettlementManualMatch)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> UnmatchLine(Guid lineId, [FromBody] OtaSettlementUnmatchRequest request, CancellationToken cancellationToken) =>
        Result(await _service.UnmatchLineAsync(lineId, request, CurrentUserId(), cancellationToken));

    [HttpPost("lines/{lineId:guid}/accept-difference")]
    [RequirePermission(ProductionPermissions.OtaSettlementAcceptDifference)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> AcceptDifference(Guid lineId, [FromBody] OtaSettlementAcceptDifferenceRequest request, CancellationToken cancellationToken) =>
        Result(await _service.AcceptDifferenceAsync(lineId, request, CurrentUserId(), cancellationToken));

    [HttpGet("disputes")]
    [RequirePermission(ProductionPermissions.OtaSettlementBatchView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaSettlementDisputeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Disputes([FromQuery] OtaSettlementDisputeQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListDisputesAsync(query, cancellationToken));

    [HttpPost("disputes")]
    [RequirePermission(ProductionPermissions.OtaSettlementCreateDispute)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> CreateDispute([FromBody] OtaSettlementDisputeRequest request, CancellationToken cancellationToken) =>
        Result(await _service.CreateDisputeAsync(request, CurrentUserId(), cancellationToken));

    [HttpPut("disputes/{disputeId:guid}")]
    [RequirePermission(ProductionPermissions.OtaSettlementResolveDispute)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> UpdateDispute(Guid disputeId, [FromBody] OtaSettlementDisputeUpdateRequest request, CancellationToken cancellationToken) =>
        Result(await _service.UpdateDisputeAsync(disputeId, request, CurrentUserId(), cancellationToken));

    [HttpGet("reports/summary")]
    [RequirePermission(ProductionPermissions.OtaSettlementReportView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> SummaryReport([FromQuery] OtaSettlementReportQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.GetSummaryReportAsync(query, cancellationToken));

    [HttpGet("reports/unmatched")]
    [RequirePermission(ProductionPermissions.OtaSettlementReportView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> UnmatchedReport([FromQuery] OtaSettlementReportQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.GetUnmatchedReportAsync(query, cancellationToken));

    private IActionResult Result<T>(OtaApiResponse<T> result)
    {
        if (result.Success)
        {
            return Ok(result);
        }

        if (result.Message.Contains("NOT_FOUND", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(result);
        }

        return Conflict(result);
    }

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }

    private bool CanViewRawPayload()
    {
        var principal = HttpContext?.User;
        return principal?.IsInRole("Admin") == true ||
            HasPermission(principal, ProductionPermissions.OtaSettlementRawPayloadView) ||
            HasPermission(principal, ProductionPermissions.AdminManage);
    }

    private static bool HasPermission(ClaimsPrincipal? principal, string permission) =>
        principal?.Claims.Any(claim =>
            (claim.Type == "permission" || claim.Type == "permissions") &&
            string.Equals(claim.Value, permission, StringComparison.OrdinalIgnoreCase)) == true;
}

public sealed class OtaSettlementImportFormRequest
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public string? ExternalSettlementId { get; set; }
    public DateOnly SettlementPeriodFrom { get; set; }
    public DateOnly SettlementPeriodTo { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal GrossAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TdsAmount { get; set; }
    public decimal NetAmount { get; set; }
    public string? FileHash { get; set; }
    public bool HasHeaderRow { get; set; } = true;
    public string? Note { get; set; }
    public IFormFile? File { get; set; }
}
