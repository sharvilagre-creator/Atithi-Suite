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
public sealed class FinanceJournalsController : ControllerBase
{
    private readonly IFinanceJournalService _service;
    private readonly IIdentityAccessRepository _identityAccess;

    public FinanceJournalsController(IFinanceJournalService service, IIdentityAccessRepository identityAccess)
    {
        _service = service;
        _identityAccess = identityAccess;
    }

    [HttpGet("journals")]
    [RequirePermission(ProductionPermissions.FinanceJournalView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> Journals([FromQuery] JournalListQuery query, CancellationToken cancellationToken)
    {
        if (!await CanReadHotelScopeAsync(query.HotelId, cancellationToken))
        {
            return Forbid();
        }

        return Ok(await _service.ListJournalsAsync(query, cancellationToken));
    }

    [HttpGet("journals/{journalEntryId:guid}")]
    [RequirePermission(ProductionPermissions.FinanceJournalView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> Journal(Guid journalEntryId, CancellationToken cancellationToken)
    {
        var row = await _service.GetJournalAsync(journalEntryId, cancellationToken);
        if (row is null)
        {
            return NotFound(new CustomerApiErrorResponse { Message = "Journal entry was not found." });
        }

        return await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, row.HotelId, cancellationToken) ? Ok(row) : Forbid();
    }

    [HttpPost("journals")]
    [RequirePermission(ProductionPermissions.FinanceJournalCreate)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> CreateManualJournal([FromBody] ManualJournalRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var saved = await _service.CreateManualJournalAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(Journal), new { journalEntryId = saved.JournalEntryId }, saved);
        });

    [HttpPost("journals/{journalEntryId:guid}/reverse")]
    [RequirePermission(ProductionPermissions.FinanceJournalReverse)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> ReverseJournal(Guid journalEntryId, [FromBody] ReasonRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var original = await _service.GetJournalAsync(journalEntryId, cancellationToken);
            if (original is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Journal entry was not found." });
            }

            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, original.HotelId, cancellationToken))
            {
                return Forbid();
            }

            var saved = await _service.ReverseJournalAsync(journalEntryId, request.Reason, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(Journal), new { journalEntryId = saved.JournalEntryId }, saved);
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

    private async Task<bool> CanReadHotelScopeAsync(Guid? hotelId, CancellationToken cancellationToken)
    {
        if (hotelId.HasValue)
        {
            return await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, hotelId.Value, cancellationToken);
        }

        return FinanceControllerAccess.CanUseGlobalScope(User);
    }
}
