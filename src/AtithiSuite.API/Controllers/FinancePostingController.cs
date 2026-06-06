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
public sealed class FinancePostingController : ControllerBase
{
    private readonly IAccountingPostingService _service;
    private readonly IIdentityAccessRepository _identityAccess;

    public FinancePostingController(IAccountingPostingService service, IIdentityAccessRepository identityAccess)
    {
        _service = service;
        _identityAccess = identityAccess;
    }

    [HttpPost("postings/source")]
    [RequirePermission(ProductionPermissions.FinancePostingRetry)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> QueueSource([FromBody] SourcePostingRequest request, CancellationToken cancellationToken) =>
        await ResultAsync(async () => Accepted(await _service.QueueSourceAsync(request, CurrentUserId(), true, cancellationToken)));

    [HttpPost("postings/invoice/{invoiceId:guid}")]
    [RequirePermission(ProductionPermissions.FinancePostingRetry)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> QueueInvoice(Guid invoiceId, [FromQuery] Guid hotelId, [FromQuery] DateOnly? postingDate, CancellationToken cancellationToken) =>
        await ResultAsync(async () => Accepted(await _service.QueueInvoiceAsync(hotelId, invoiceId, CurrentUserId(), postingDate, cancellationToken)));

    [HttpPost("postings/payment/{paymentId:guid}")]
    [RequirePermission(ProductionPermissions.FinancePostingRetry)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> QueuePayment(Guid paymentId, [FromQuery] Guid hotelId, [FromQuery] DateOnly? postingDate, CancellationToken cancellationToken) =>
        await ResultAsync(async () => Accepted(await _service.QueuePaymentAsync(hotelId, paymentId, CurrentUserId(), postingDate, cancellationToken)));

    [HttpPost("postings/refund/{refundId:guid}")]
    [RequirePermission(ProductionPermissions.FinancePostingRetry)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> QueueRefund(Guid refundId, [FromQuery] Guid hotelId, [FromQuery] DateOnly? postingDate, CancellationToken cancellationToken) =>
        await ResultAsync(async () => Accepted(await _service.QueueRefundAsync(hotelId, refundId, CurrentUserId(), postingDate, cancellationToken)));

    [HttpPost("postings/retry/{postingQueueId:guid}")]
    [RequirePermission(ProductionPermissions.FinancePostingRetry)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> Retry(Guid postingQueueId, CancellationToken cancellationToken) =>
        await ResultAsync(async () =>
        {
            var row = await _service.GetQueueItemAsync(postingQueueId, cancellationToken);
            if (row is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Posting queue item was not found." });
            }

            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, row.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Accepted(await _service.RetryAsync(postingQueueId, CurrentUserId(), cancellationToken));
        });

    [HttpGet("posting-queue")]
    [RequirePermission(ProductionPermissions.FinancePostingView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> Queue([FromQuery] AccountingPostingQueueQuery query, CancellationToken cancellationToken)
    {
        if (!await CanReadHotelScopeAsync(query.HotelId, cancellationToken))
        {
            return Forbid();
        }

        return Ok(await _service.ListQueueAsync(query, cancellationToken));
    }

    [HttpGet("posting-queue/{postingQueueId:guid}")]
    [RequirePermission(ProductionPermissions.FinancePostingView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> QueueItem(Guid postingQueueId, CancellationToken cancellationToken)
    {
        var row = await _service.GetQueueItemAsync(postingQueueId, cancellationToken);
        if (row is null)
        {
            return NotFound(new CustomerApiErrorResponse { Message = "Posting queue item was not found." });
        }

        return await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, row.HotelId, cancellationToken) ? Ok(row) : Forbid();
    }

    [HttpGet("posting-logs")]
    [RequirePermission(ProductionPermissions.FinancePostingView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    public async Task<IActionResult> Logs([FromQuery] Guid? hotelId, [FromQuery] Guid? postingQueueId, CancellationToken cancellationToken)
    {
        if ((hotelId.HasValue || !postingQueueId.HasValue) && !await CanReadHotelScopeAsync(hotelId, cancellationToken))
        {
            return Forbid();
        }

        if (postingQueueId.HasValue)
        {
            var row = await _service.GetQueueItemAsync(postingQueueId.Value, cancellationToken);
            if (row is null)
            {
                return NotFound(new CustomerApiErrorResponse { Message = "Posting queue item was not found." });
            }

            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, row.HotelId, cancellationToken))
            {
                return Forbid();
            }
        }

        return Ok(await _service.ListLogsAsync(hotelId, postingQueueId, cancellationToken));
    }

    private async Task<bool> CanReadHotelScopeAsync(Guid? hotelId, CancellationToken cancellationToken)
    {
        if (hotelId.HasValue)
        {
            return await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, hotelId.Value, cancellationToken);
        }

        return FinanceControllerAccess.CanUseGlobalScope(User);
    }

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
