using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/payments")]
[Route("api/v1/payments")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private static readonly TimeSpan PendingPaymentWindow = TimeSpan.FromMinutes(30);

    private readonly IBookingRepository _bookingRepo;
    private readonly AppDbContext _context;
    private readonly IBookingPaymentService _bookingPaymentService;

    public PaymentsController(IBookingRepository bookingRepo, AppDbContext context, IBookingPaymentService bookingPaymentService)
    {
        _bookingRepo = bookingRepo;
        _context     = context;
        _bookingPaymentService = bookingPaymentService;
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("confirm")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Confirm([FromBody] ConfirmPaymentRequest request)
    {
        var booking = await _bookingRepo.GetByIdAsync(request.BookingId);
        if (booking is null || booking.UserId != CurrentUserId)
            return NotFound(new { error = "Booking not found." });

        if (booking.BookingStatus != "PendingPayment")
            return BadRequest(new { error = "Booking is not in pending state." });

        if (booking.CreatedAt < DateTime.UtcNow.Subtract(PendingPaymentWindow))
        {
            await _bookingRepo.UpdateStatusAndReleaseInventoryAsync(request.BookingId, "Cancelled");
            return BadRequest(new { error = "Booking payment window expired. Inventory was released." });
        }

        // Record payment
        var payment = new Payment
        {
            PaymentId     = Guid.NewGuid(),
            BookingId     = request.BookingId,
            Provider      = request.Provider,
            TransactionId = request.TransactionId,
            Amount        = booking.TotalAmount,
            Status        = "Success",
            PaidAt        = DateTime.UtcNow
        };
        _context.Payments.Add(payment);
        await _bookingRepo.UpdateStatusAsync(request.BookingId, "Confirmed");
        await _context.SaveChangesAsync();

        return Ok(new { message = "Payment confirmed, booking is now Confirmed." });
    }

    [HttpPost("fail")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Fail([FromBody] ConfirmPaymentRequest request)
    {
        var booking = await _bookingRepo.GetByIdAsync(request.BookingId);
        if (booking is null || booking.UserId != CurrentUserId)
            return NotFound(new { error = "Booking not found." });

        if (booking.BookingStatus != "PendingPayment")
            return BadRequest(new { error = "Booking is not in pending state." });

        var payment = new Payment
        {
            PaymentId     = Guid.NewGuid(),
            BookingId     = request.BookingId,
            Provider      = request.Provider,
            TransactionId = request.TransactionId,
            Amount        = booking.TotalAmount,
            Status        = "Failed",
            PaidAt        = DateTime.UtcNow
        };

        _context.Payments.Add(payment);
        await _bookingRepo.UpdateStatusAndReleaseInventoryAsync(request.BookingId, "Cancelled");

        return Ok(new { message = "Payment failed, booking was cancelled and inventory released." });
    }

    [HttpGet("/api/v1/hotels/{hotelId:guid}/payments/bookings-due")]
    [Authorize(Roles = "Admin,Manager,Staff")]
    [RequirePermission(ProductionPermissions.PaymentCollect)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(BookingPaymentDueListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBookingsDue(Guid hotelId, [FromQuery] BookingPaymentDueFilter filter, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingPaymentService.GetBookingsDueAsync(hotelId, filter, CurrentStaffUserId(), cancellationToken));
        }
        catch (BookingPaymentValidationException ex)
        {
            return BadRequest(new BookingPaymentErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("/api/v1/hotels/{hotelId:guid}/payments")]
    [Authorize(Roles = "Admin,Manager,Staff")]
    [RequirePermission(ProductionPermissions.PaymentCollect)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(PaymentHistoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPaymentHistory(Guid hotelId, [FromQuery] PaymentHistoryFilter filter, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingPaymentService.GetPaymentHistoryAsync(hotelId, filter, CurrentStaffUserId(), cancellationToken));
        }
        catch (BookingPaymentValidationException ex)
        {
            return BadRequest(new BookingPaymentErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("{paymentId:guid}/receipt")]
    [Authorize(Roles = "Admin,Manager,Staff")]
    [RequirePermission(ProductionPermissions.PaymentCollect)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(PaymentReceiptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetReceipt(Guid paymentId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingPaymentService.GetReceiptAsync(paymentId, CurrentStaffUserId(), cancellationToken));
        }
        catch (BookingPaymentValidationException ex)
        {
            return BadRequest(new BookingPaymentErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingPaymentNotFoundException ex)
        {
            return NotFound(new BookingPaymentErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("{paymentId:guid}/send-receipt")]
    [Authorize(Roles = "Admin,Manager,Staff")]
    [RequirePermission(ProductionPermissions.PaymentCollect)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPaymentApiResponse<object>), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendReceipt(Guid paymentId, [FromBody] SendReceiptRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Accepted(await _bookingPaymentService.SendReceiptAsync(paymentId, request, CurrentStaffUserId(), cancellationToken));
        }
        catch (BookingPaymentValidationException ex)
        {
            return BadRequest(new BookingPaymentErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("/api/v1/hotels/{hotelId:guid}/refunds/due")]
    [Authorize(Roles = "Admin,Manager,Staff")]
    [RequirePermission(ProductionPermissions.PaymentRefund)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(RefundDueListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRefundsDue(Guid hotelId, [FromQuery] RefundDueFilter filter, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingPaymentService.GetRefundsDueAsync(hotelId, filter, CurrentStaffUserId(), cancellationToken));
        }
        catch (BookingPaymentValidationException ex)
        {
            return BadRequest(new BookingPaymentErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private Guid CurrentStaffUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
