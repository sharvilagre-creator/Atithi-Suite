using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/finance")]
[Authorize]
public sealed class FinanceReconciliationController : ControllerBase
{
    private readonly IBankReconciliationService _service;
    private readonly IFinanceRepository _financeRepository;
    private readonly IIdentityAccessRepository _identityAccess;

    public FinanceReconciliationController(IBankReconciliationService service, IFinanceRepository financeRepository, IIdentityAccessRepository identityAccess)
    {
        _service = service;
        _financeRepository = financeRepository;
        _identityAccess = identityAccess;
    }

    [HttpGet("bank-reconciliation-lines")]
    [RequirePermission(ProductionPermissions.FinanceBankReconciliationView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> Lines(
        [FromQuery] FinanceLedgerQuery query,
        [FromQuery] string? matchStatus,
        CancellationToken cancellationToken)
    {
        query.Status = string.IsNullOrWhiteSpace(query.Status) ? matchStatus : query.Status;
        return Ok(await _service.ListAsync(query, cancellationToken));
    }

    [HttpPost("bank-reconciliation-lines")]
    [RequirePermission(ProductionPermissions.FinanceBankReconciliationManage)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> Import([FromBody] BankReconciliationImportRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var saved = await _service.ImportAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(Lines), new { hotelId = request.HotelId, bankAccountId = request.BankAccountId }, saved);
        });

    [HttpPost("bank-reconciliation-lines/{lineId:guid}/match")]
    [RequirePermission(ProductionPermissions.FinanceBankReconciliationManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> Match(Guid lineId, [FromBody] BankMatchRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var line = await _financeRepository.GetBankReconciliationLineAsync(lineId, cancellationToken);
            if (line is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Bank reconciliation line was not found." });
            }

            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, line.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _service.MatchAsync(lineId, request, CurrentUserId(), cancellationToken));
        });

    [HttpPost("bank-reconciliation-lines/{lineId:guid}/ignore")]
    [RequirePermission(ProductionPermissions.FinanceBankReconciliationManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> Ignore(Guid lineId, [FromBody] ReasonRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var line = await _financeRepository.GetBankReconciliationLineAsync(lineId, cancellationToken);
            if (line is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Bank reconciliation line was not found." });
            }

            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, line.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _service.IgnoreAsync(lineId, request.Reason, CurrentUserId(), cancellationToken));
        });

    [HttpGet("bank-reconciliation-lines/candidates")]
    [RequirePermission(ProductionPermissions.FinanceBankReconciliationView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> Candidates(
        [FromQuery] Guid hotelId,
        [FromQuery] Guid bankAccountId,
        [FromQuery] decimal amount,
        [FromQuery] DateOnly statementDate,
        CancellationToken cancellationToken) =>
        Ok(await _service.CandidatesAsync(hotelId, bankAccountId, amount, statementDate, cancellationToken));

    private async Task<IActionResult> ResultAsync(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (FinanceValidationException ex) { return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors }); }
        catch (FinanceNotFoundException ex) { return NotFound(new CustomerApiErrorResponse { Message = ex.Message }); }
        catch (FinanceConflictException ex) { return Conflict(new CustomerApiErrorResponse { Message = ex.Message }); }
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
