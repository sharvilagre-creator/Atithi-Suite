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
public sealed class FinanceSetupController : ControllerBase
{
    private readonly IFinanceSetupService _service;
    private readonly IFinanceRepository _financeRepository;
    private readonly IIdentityAccessRepository _identityAccess;

    public FinanceSetupController(IFinanceSetupService service, IFinanceRepository financeRepository, IIdentityAccessRepository identityAccess)
    {
        _service = service;
        _financeRepository = financeRepository;
        _identityAccess = identityAccess;
    }

    [HttpGet("account-groups")]
    [RequirePermission(ProductionPermissions.FinanceChartOfAccountsView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> AccountGroups(CancellationToken cancellationToken) =>
        Ok(await _service.ListAccountGroupsAsync(cancellationToken));

    [HttpPost("account-groups")]
    [RequirePermission(ProductionPermissions.FinanceChartOfAccountsManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> SaveAccountGroup([FromBody] SaveAccountGroupRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var saved = await _service.SaveAccountGroupAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(AccountGroups), saved);
        });

    [HttpGet("chart-of-accounts")]
    [RequirePermission(ProductionPermissions.FinanceChartOfAccountsView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> ChartOfAccounts([FromQuery] Guid? hotelId, [FromQuery] string? accountType, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        if (!await CanUseOptionalHotelScopeAsync(hotelId, cancellationToken))
        {
            return Forbid();
        }

        return Ok(await _service.ListChartOfAccountsAsync(hotelId, accountType, status, cancellationToken));
    }

    [HttpPost("chart-of-accounts")]
    [RequirePermission(ProductionPermissions.FinanceChartOfAccountsManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> SaveChartOfAccount([FromBody] SaveChartOfAccountRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            if (!await CanUseOptionalHotelScopeAsync(request.HotelId, cancellationToken))
            {
                return Forbid();
            }

            var saved = await _service.SaveChartOfAccountAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(ChartOfAccounts), new { hotelId = saved.HotelId }, saved);
        });

    [HttpPut("chart-of-accounts/{accountId:guid}")]
    [RequirePermission(ProductionPermissions.FinanceChartOfAccountsManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> UpdateChartOfAccount(Guid accountId, [FromBody] SaveChartOfAccountRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            request.AccountId = accountId;
            if (!await CanUseOptionalHotelScopeAsync(request.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _service.SaveChartOfAccountAsync(request, CurrentUserId(), cancellationToken));
        });

    [HttpGet("ledger-mappings")]
    [RequirePermission(ProductionPermissions.FinanceLedgerMappingView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> LedgerMappings([FromQuery] Guid hotelId, [FromQuery] string? mappingType, [FromQuery] string? status, CancellationToken cancellationToken) =>
        Ok(await _service.ListLedgerMappingsAsync(hotelId, mappingType, status, cancellationToken));

    [HttpPost("ledger-mappings")]
    [RequirePermission(ProductionPermissions.FinanceLedgerMappingManage)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> SaveLedgerMapping([FromBody] SaveLedgerMappingRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var saved = await _service.SaveLedgerMappingAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(LedgerMappings), new { hotelId = saved.HotelId, mappingType = saved.MappingType }, saved);
        });

    [HttpGet("fiscal-years")]
    [RequirePermission(ProductionPermissions.FinancePeriodView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> FiscalYears([FromQuery] Guid hotelId, CancellationToken cancellationToken) =>
        Ok(await _service.ListFiscalYearsAsync(hotelId, cancellationToken));

    [HttpPost("fiscal-years")]
    [RequirePermission(ProductionPermissions.FinancePeriodManage)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> SaveFiscalYear([FromBody] SaveFiscalYearRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var saved = await _service.SaveFiscalYearAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(FiscalYears), new { hotelId = saved.HotelId }, saved);
        });

    [HttpGet("accounting-periods")]
    [RequirePermission(ProductionPermissions.FinancePeriodView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> AccountingPeriods([FromQuery] Guid hotelId, CancellationToken cancellationToken) =>
        Ok(await _service.ListAccountingPeriodsAsync(hotelId, cancellationToken));

    [HttpPost("accounting-periods")]
    [RequirePermission(ProductionPermissions.FinancePeriodManage)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> SaveAccountingPeriod([FromBody] SaveAccountingPeriodRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var saved = await _service.SaveAccountingPeriodAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(AccountingPeriods), new { hotelId = saved.HotelId }, saved);
        });

    [HttpPost("accounting-periods/{periodId:guid}/lock")]
    [RequirePermission(ProductionPermissions.FinancePeriodLock)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> LockAccountingPeriod(Guid periodId, [FromBody] ReasonRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var period = await _financeRepository.GetAccountingPeriodAsync(periodId, cancellationToken);
            if (period is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Accounting period was not found." });
            }

            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, period.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _service.LockAccountingPeriodAsync(periodId, CurrentUserId(), request.Reason, cancellationToken));
        });

    [HttpPost("accounting-periods/{periodId:guid}/reopen")]
    [RequirePermission(ProductionPermissions.FinancePeriodReopen)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> ReopenAccountingPeriod(Guid periodId, [FromBody] ReasonRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var period = await _financeRepository.GetAccountingPeriodAsync(periodId, cancellationToken);
            if (period is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Accounting period was not found." });
            }

            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, period.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _service.ReopenAccountingPeriodAsync(periodId, CurrentUserId(), request.Reason, cancellationToken));
        });

    [HttpGet("posting-rules")]
    [RequirePermission(ProductionPermissions.FinancePostingView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> PostingRules([FromQuery] Guid? hotelId, [FromQuery] string? eventCode, CancellationToken cancellationToken)
    {
        if (!await CanUseOptionalHotelScopeAsync(hotelId, cancellationToken))
        {
            return Forbid();
        }

        return Ok(await _service.ListPostingRulesAsync(hotelId, eventCode, cancellationToken));
    }

    [HttpPost("posting-rules")]
    [RequirePermission(ProductionPermissions.FinancePostingManual)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> SavePostingRule([FromBody] SavePostingRuleRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            if (!await CanUseOptionalHotelScopeAsync(request.HotelId, cancellationToken))
            {
                return Forbid();
            }

            var saved = await _service.SavePostingRuleAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(PostingRules), new { hotelId = saved.HotelId, eventCode = saved.EventCode }, saved);
        });

    [HttpPost("posting-rules/{postingRuleId:guid}/test")]
    [RequirePermission(ProductionPermissions.FinancePostingManual)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> TestPostingRule(Guid postingRuleId, [FromBody] PostingRuleTestRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var rule = await _financeRepository.GetPostingRuleAsync(postingRuleId, cancellationToken);
            if (rule is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Posting rule was not found." });
            }

            if (!await CanUseOptionalHotelScopeAsync(rule.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _service.TestPostingRuleAsync(postingRuleId, request, cancellationToken));
        });

    [HttpGet("bank-accounts")]
    [RequirePermission(ProductionPermissions.FinanceBankReconciliationView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> BankAccounts([FromQuery] Guid hotelId, CancellationToken cancellationToken) =>
        Ok(await _service.ListBankAccountsAsync(hotelId, cancellationToken));

    [HttpPost("bank-accounts")]
    [RequirePermission(ProductionPermissions.FinanceBankReconciliationManage)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> SaveBankAccount([FromBody] SaveBankAccountRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var saved = await _service.SaveBankAccountAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(BankAccounts), new { hotelId = saved.HotelId }, saved);
        });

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

    private async Task<bool> CanUseOptionalHotelScopeAsync(Guid? hotelId, CancellationToken cancellationToken)
    {
        if (hotelId.HasValue)
        {
            return await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, hotelId.Value, cancellationToken);
        }

        return FinanceControllerAccess.CanUseGlobalScope(User);
    }
}
