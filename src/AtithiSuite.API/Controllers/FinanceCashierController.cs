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
public sealed class FinanceCashierController : ControllerBase
{
    private readonly ICashierShiftService _service;
    private readonly IFinanceRepository _financeRepository;
    private readonly IIdentityAccessRepository _identityAccess;

    public FinanceCashierController(ICashierShiftService service, IFinanceRepository financeRepository, IIdentityAccessRepository identityAccess)
    {
        _service = service;
        _financeRepository = financeRepository;
        _identityAccess = identityAccess;
    }

    [HttpGet("cashier-shifts")]
    [RequirePermission(ProductionPermissions.FinanceCashierOpen)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> CashierShifts([FromQuery] Guid hotelId, [FromQuery] string? status, CancellationToken cancellationToken) =>
        Ok(await _service.ListAsync(hotelId, status, cancellationToken));

    [HttpPost("cashier-shifts")]
    [RequirePermission(ProductionPermissions.FinanceCashierOpen)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> OpenCashierShift([FromBody] OpenCashierShiftRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var saved = await _service.OpenAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(CashierShifts), new { hotelId = saved.HotelId }, saved);
        });

    [HttpPost("cashier-shifts/{cashierShiftSessionId:guid}/close")]
    [RequirePermission(ProductionPermissions.FinanceCashierClose)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> CloseCashierShift(Guid cashierShiftSessionId, [FromBody] CloseCashierShiftRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var shift = await _financeRepository.GetCashierShiftAsync(cashierShiftSessionId, cancellationToken);
            if (shift is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Cashier shift was not found." });
            }

            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, shift.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _service.CloseAsync(cashierShiftSessionId, request, CurrentUserId(), cancellationToken));
        });

    [HttpPost("cashier-shifts/{cashierShiftSessionId:guid}/approve")]
    [RequirePermission(ProductionPermissions.FinanceCashierApprove)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> ApproveCashierShift(Guid cashierShiftSessionId, [FromBody] ReasonRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var shift = await _financeRepository.GetCashierShiftAsync(cashierShiftSessionId, cancellationToken);
            if (shift is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Cashier shift was not found." });
            }

            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, shift.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _service.ApproveAsync(cashierShiftSessionId, request.Reason, CurrentUserId(), cancellationToken));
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
}
