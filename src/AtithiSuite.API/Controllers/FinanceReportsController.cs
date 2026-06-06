using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/finance")]
[Authorize]
public sealed class FinanceReportsController : ControllerBase
{
    private readonly IFinanceReportService _service;

    public FinanceReportsController(IFinanceReportService service) => _service = service;

    [HttpGet("tax/gst-output-register")]
    [RequirePermission(ProductionPermissions.FinanceTaxView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> GstOutputRegister([FromQuery] FinanceReportQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetGstOutputRegisterAsync(query, cancellationToken));

    [HttpGet("reports/trial-balance")]
    [RequirePermission(ProductionPermissions.FinanceReportTrialBalance)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> TrialBalance([FromQuery] FinanceReportQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetTrialBalanceAsync(query, cancellationToken));

    [HttpGet("reports/general-ledger")]
    [RequirePermission(ProductionPermissions.FinanceReportGeneralLedger)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> GeneralLedger([FromQuery] FinanceReportQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetGeneralLedgerAsync(query, cancellationToken));

    [HttpGet("reports/profit-loss")]
    [RequirePermission(ProductionPermissions.FinanceReportProfitLoss)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> ProfitLoss([FromQuery] FinanceReportQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetProfitAndLossAsync(query, cancellationToken));

    [HttpGet("reports/balance-sheet")]
    [RequirePermission(ProductionPermissions.FinanceReportBalanceSheet)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> BalanceSheet([FromQuery] FinanceReportQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetBalanceSheetAsync(query, cancellationToken));

    [HttpGet("reports/day-book")]
    [RequirePermission(ProductionPermissions.FinanceReportGeneralLedger)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> DayBook([FromQuery] FinanceReportQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetDayBookAsync(query, cancellationToken));

    [HttpGet("reports/cash-book")]
    [RequirePermission(ProductionPermissions.FinanceReportGeneralLedger)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> CashBook([FromQuery] FinanceReportQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetCashBookAsync(query, cancellationToken));

    [HttpGet("reports/bank-book")]
    [RequirePermission(ProductionPermissions.FinanceReportGeneralLedger)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> BankBook([FromQuery] FinanceReportQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetBankBookAsync(query, cancellationToken));
}
