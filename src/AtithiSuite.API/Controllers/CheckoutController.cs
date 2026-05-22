using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize(Roles = "Admin,Manager,Staff,Accounts")]
public sealed class CheckoutController : ControllerBase
{
    private readonly ICheckoutService _checkoutService;

    public CheckoutController(ICheckoutService checkoutService) => _checkoutService = checkoutService;

    [HttpGet("hotels/{hotelId:guid}/departures")]
    [RequireHotelAccess]
    [Authorize(Policy = CheckoutPermissions.DeparturesView)]
    [ProducesResponseType(typeof(DepartureListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDepartures(Guid hotelId, [FromQuery] DepartureListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _checkoutService.GetDeparturesAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("bookings/{bookingId:guid}/checkout-readiness")]
    [Authorize(Policy = CheckoutPermissions.View)]
    [ProducesResponseType(typeof(CheckoutReadinessDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetReadiness(Guid bookingId, CancellationToken cancellationToken) =>
        await Execute(() => _checkoutService.GetReadinessAsync(bookingId, CurrentUserId(), cancellationToken));

    [HttpPost("bookings/{bookingId:guid}/invoice-preview")]
    [RequirePermission(ProductionPermissions.CheckoutPerform)]
    [Authorize(Policy = InvoicePermissions.Generate)]
    [ProducesResponseType(typeof(InvoicePreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PreviewInvoice(Guid bookingId, [FromBody] InvoiceBillingRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _checkoutService.PreviewInvoiceAsync(bookingId, request, CurrentUserId(), cancellationToken));

    [HttpPost("bookings/{bookingId:guid}/checkout")]
    [RequirePermission(ProductionPermissions.CheckoutPerform)]
    [Authorize(Policy = CheckoutPermissions.Perform)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(CheckoutApiResponse<CheckoutConfirmationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmCheckout(Guid bookingId, [FromBody] ConfirmCheckoutRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _checkoutService.ConfirmCheckoutAsync(bookingId, request, CurrentUserId(), HasBalanceOverridePermission(), cancellationToken));

    [HttpGet("invoices/{invoiceId:guid}")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [Authorize(Policy = InvoicePermissions.View)]
    [ProducesResponseType(typeof(InvoiceDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInvoice(Guid invoiceId, CancellationToken cancellationToken) =>
        await Execute(() => _checkoutService.GetInvoiceAsync(invoiceId, CurrentUserId(), cancellationToken));

    [HttpGet("hotels/{hotelId:guid}/invoices")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [Authorize(Policy = InvoicePermissions.View)]
    [ProducesResponseType(typeof(InvoiceListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetInvoices(Guid hotelId, [FromQuery] InvoiceListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _checkoutService.GetInvoicesAsync(hotelId, query, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> Execute<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (CheckoutValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = new Dictionary<string, string[]>(ex.Errors) });
        }
        catch (CheckoutNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (CheckoutConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (CheckoutRepositoryException ex) when (ex.IsConflict)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : Guid.Empty;
    }

    private bool HasBalanceOverridePermission() =>
        User.IsInRole("Admin") || User.IsInRole("Manager") || User.HasClaim("permission", CheckoutPermissions.WithBalance);
}
