using System.Security.Claims;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/payments")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private static readonly TimeSpan PendingPaymentWindow = TimeSpan.FromMinutes(30);

    private readonly IBookingRepository _bookingRepo;
    private readonly AppDbContext _context;

    public PaymentsController(IBookingRepository bookingRepo, AppDbContext context)
    {
        _bookingRepo = bookingRepo;
        _context     = context;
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
}
