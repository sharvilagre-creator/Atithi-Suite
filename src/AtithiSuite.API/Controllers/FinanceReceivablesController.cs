using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/finance")]
[Authorize]
public sealed class FinanceReceivablesController : ControllerBase
{
    private readonly IFinanceReceivableService _service;

    public FinanceReceivablesController(IFinanceReceivableService service) => _service = service;

    [HttpGet("receivables")]
    [RequirePermission(ProductionPermissions.FinanceReceivableView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> Receivables([FromQuery] FinanceLedgerQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.ListAsync(query, cancellationToken));

    [HttpGet("receivables/ageing")]
    [RequirePermission(ProductionPermissions.FinanceReportReceivables)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> ReceivableAgeing([FromQuery] Guid hotelId, [FromQuery] DateOnly asOfDate, CancellationToken cancellationToken) =>
        Ok(await _service.GetAgeingAsync(hotelId, asOfDate, cancellationToken));
}
