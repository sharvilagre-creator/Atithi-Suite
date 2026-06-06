using AtithiSuite.API.Auth;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/finance")]
[Authorize]
public sealed class FinanceCashBankController : ControllerBase
{
    private readonly IFinanceCashBankService _service;

    public FinanceCashBankController(IFinanceCashBankService service) => _service = service;

    [HttpGet("cash-bank-ledger")]
    [RequirePermission(ProductionPermissions.FinanceBankReconciliationView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> CashBankLedger(
        [FromQuery] FinanceLedgerQuery query,
        [FromQuery] string? reconciliationStatus,
        CancellationToken cancellationToken)
    {
        query.Status = string.IsNullOrWhiteSpace(query.Status) ? reconciliationStatus : query.Status;
        return Ok(await _service.ListAsync(query, cancellationToken));
    }
}
