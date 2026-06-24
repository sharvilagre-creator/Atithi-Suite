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
[Route("api/v1/bookings")]
[Authorize]
public sealed class BookingsV1Controller : ControllerBase
{
    private const long WalkInDocumentUploadMaxBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> WalkInDocumentExtensions = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly HashSet<string> WalkInDocumentContentTypes = new(StringComparer.OrdinalIgnoreCase) { "application/pdf", "image/jpeg", "image/png", "image/webp" };

    private readonly INewReservationService _service;
    private readonly IWalkInBookingService _walkInService;
    private readonly IBookingOperationsService _bookingOperationsService;
    private readonly IBookingLifecycleService _bookingLifecycleService;
    private readonly IBookingPaymentService _bookingPaymentService;
    private readonly IIdentityAccessRepository _identityAccess;
    private readonly IConfiguration _configuration;

    public BookingsV1Controller(
        INewReservationService service,
        IWalkInBookingService walkInService,
        IBookingOperationsService bookingOperationsService,
        IBookingLifecycleService bookingLifecycleService,
        IBookingPaymentService bookingPaymentService,
        IIdentityAccessRepository identityAccess,
        IConfiguration configuration)
    {
        _service = service;
        _walkInService = walkInService;
        _bookingOperationsService = bookingOperationsService;
        _bookingLifecycleService = bookingLifecycleService;
        _bookingPaymentService = bookingPaymentService;
        _identityAccess = identityAccess;
        _configuration = configuration;
    }

    [HttpGet("/api/v1/hotels/{hotelId:guid}/bookings")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(BookingOperationsPagedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SearchByHotel(Guid hotelId, [FromQuery] BookingOperationsListQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingOperationsService.SearchAsync(hotelId, query, CurrentUserId(), cancellationToken));
        }
        catch (BookingOperationsValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("{bookingId:guid}")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(BookingOperationsDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetail(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _bookingOperationsService.GetDetailAsync(bookingId, CurrentUserId(), cancellationToken);
            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, detail.Booking.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(detail);
        }
        catch (BookingOperationsValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingOperationsNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpPut("{bookingId:guid}/basic")]
    [RequirePermission(ProductionPermissions.BookingEdit)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingOperationsDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateBasic(Guid bookingId, [FromBody] BookingBasicEditRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingOperationsService.UpdateBasicAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingOperationsValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingOperationsNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
        catch (BookingOperationsConflictException ex)
        {
            return Conflict(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpPut("{bookingId:guid}/customer")]
    [RequirePermission(ProductionPermissions.BookingEdit)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingOperationsDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateCustomer(Guid bookingId, [FromBody] BookingCustomerEditRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingOperationsService.UpdateCustomerAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingOperationsValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingOperationsNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
        catch (BookingOperationsConflictException ex)
        {
            return Conflict(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpPut("{bookingId:guid}/guests")]
    [RequirePermission(ProductionPermissions.BookingEdit)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingOperationsDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateGuests(Guid bookingId, [FromBody] BookingGuestEditRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingOperationsService.UpdateGuestsAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingOperationsValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingOperationsNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
        catch (BookingOperationsConflictException ex)
        {
            return Conflict(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("{bookingId:guid}/modification-quote")]
    [RequirePermission(ProductionPermissions.BookingEdit)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingModificationQuoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> QuoteModification(Guid bookingId, [FromBody] BookingModificationQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _bookingOperationsService.GetDetailAsync(bookingId, CurrentUserId(), cancellationToken);
            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, detail.Booking.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _bookingOperationsService.QuoteModificationAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingOperationsValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingOperationsNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
        catch (BookingOperationsConflictException ex)
        {
            return Conflict(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("{bookingId:guid}/modification-apply")]
    [RequirePermission(ProductionPermissions.BookingModifyStay)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingModificationApplyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApplyModification(Guid bookingId, [FromBody] BookingModificationQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _bookingOperationsService.GetDetailAsync(bookingId, CurrentUserId(), cancellationToken);
            if (!await FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, detail.Booking.HotelId, cancellationToken))
            {
                return Forbid();
            }

            return Ok(await _bookingOperationsService.ApplyModificationAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingOperationsValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingOperationsNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
        catch (BookingOperationsConflictException ex)
        {
            return Conflict(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("{bookingId:guid}/cancellation-quote")]
    [RequirePermission(ProductionPermissions.BookingCancel)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(CancellationQuoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> QuoteCancellation(Guid bookingId, [FromBody] CancellationQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingLifecycleService.QuoteCancellationAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingLifecycleValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingLifecycleNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("{bookingId:guid}/cancel")]
    [RequirePermission(ProductionPermissions.BookingCancel)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(CancelBookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid bookingId, [FromBody] CancelBookingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingLifecycleService.CancelAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingLifecycleValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingLifecycleNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
        catch (BookingLifecycleConflictException ex)
        {
            return Conflict(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("/api/v1/hotels/{hotelId:guid}/bookings/no-show-candidates")]
    [RequirePermission(ProductionPermissions.BookingNoShow)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(NoShowCandidatesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetNoShowCandidates(Guid hotelId, [FromQuery] DateOnly? date, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingLifecycleService.GetNoShowCandidatesAsync(
                hotelId,
                date ?? DateOnly.FromDateTime(DateTime.UtcNow),
                CurrentUserId(),
                cancellationToken));
        }
        catch (BookingLifecycleValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("{bookingId:guid}/no-show-quote")]
    [RequirePermission(ProductionPermissions.BookingNoShow)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(NoShowQuoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> QuoteNoShow(Guid bookingId, [FromBody] NoShowQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingLifecycleService.QuoteNoShowAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingLifecycleValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingLifecycleNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("{bookingId:guid}/mark-no-show")]
    [RequirePermission(ProductionPermissions.BookingNoShow)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(MarkNoShowResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingOperationsErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkNoShow(Guid bookingId, [FromBody] MarkNoShowRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingLifecycleService.MarkNoShowAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingLifecycleValidationException ex)
        {
            return BadRequest(new BookingOperationsErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingLifecycleNotFoundException ex)
        {
            return NotFound(new BookingOperationsErrorResponse { Message = ex.Message });
        }
        catch (BookingLifecycleConflictException ex)
        {
            return Conflict(new BookingOperationsErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("{bookingId:guid}/payment-summary")]
    [RequirePermission(ProductionPermissions.PaymentCollect)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(PaymentSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPaymentSummary(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingPaymentService.GetPaymentSummaryAsync(bookingId, CurrentUserId(), cancellationToken));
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

    [HttpGet("{bookingId:guid}/payments")]
    [RequirePermission(ProductionPermissions.PaymentCollect)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(BookingPaymentsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBookingPayments(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingPaymentService.GetBookingPaymentsAsync(bookingId, CurrentUserId(), cancellationToken));
        }
        catch (BookingPaymentValidationException ex)
        {
            return BadRequest(new BookingPaymentErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("{bookingId:guid}/payments")]
    [RequirePermission(ProductionPermissions.PaymentCollect)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPaymentApiResponse<CollectPaymentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CollectPayment(Guid bookingId, [FromBody] CollectPaymentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingPaymentService.CollectPaymentAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPaymentValidationException ex)
        {
            return BadRequest(new BookingPaymentErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingPaymentNotFoundException ex)
        {
            return NotFound(new BookingPaymentErrorResponse { Message = ex.Message });
        }
        catch (BookingPaymentConflictException ex)
        {
            return Conflict(new BookingPaymentErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("{bookingId:guid}/refunds")]
    [RequirePermission(ProductionPermissions.PaymentRefund)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPaymentApiResponse<ProcessRefundResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ProcessRefund(Guid bookingId, [FromBody] ProcessRefundRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingPaymentService.ProcessRefundAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPaymentValidationException ex)
        {
            return BadRequest(new BookingPaymentErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingPaymentNotFoundException ex)
        {
            return NotFound(new BookingPaymentErrorResponse { Message = ex.Message });
        }
        catch (BookingPaymentConflictException ex)
        {
            return Conflict(new BookingPaymentErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("{bookingId:guid}/refunds")]
    [RequirePermission(ProductionPermissions.PaymentRefund)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(BookingRefundsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPaymentErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBookingRefunds(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _bookingPaymentService.GetBookingRefundsAsync(bookingId, CurrentUserId(), cancellationToken));
        }
        catch (BookingPaymentValidationException ex)
        {
            return BadRequest(new BookingPaymentErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost]
    [RequirePermission(ProductionPermissions.BookingCreate)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(NewReservationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    /// <remarks>
    /// Example request:
    ///
    ///     POST /api/v1/bookings
    ///     {
    ///       "hotelId": "11111111-1111-1111-1111-111111111111",
    ///       "bookingType": "Phone",
    ///       "bookingSourceId": 3,
    ///       "checkInDate": "2026-06-01",
    ///       "checkoutDate": "2026-06-04",
    ///       "adults": 2,
    ///       "children": 1,
    ///       "infants": 0,
    ///       "totalRooms": 1,
    ///       "paymentOption": "PayAtHotel",
    ///       "bookingAction": "ConfirmBooking",
    ///       "customer": { "customerTypeId": 1, "firstName": "Asha", "mobileNumber": "+919876543210" },
    ///       "roomLines": [{ "lineNumber": 1, "roomTypeId": "22222222-2222-2222-2222-222222222222", "ratePlanId": "33333333-3333-3333-3333-333333333333", "numberOfRooms": 1, "adults": 2, "children": 1 }],
    ///       "guests": [{ "guestInputId": 1, "guestTypeId": 1, "isPrimaryGuest": true, "firstName": "Asha", "roomLineNumber": 1 }],
    ///       "payment": { "paymentStatus": "Unpaid", "paymentAmount": 0, "paymentMode": "PayAtHotel" }
    ///     }
    ///
    /// Example response:
    ///
    ///     201 Created
    ///     { "bookingId": "55555555-5555-5555-5555-555555555555", "bookingNumber": "BK-000123", "bookingStatus": "Confirmed", "paymentStatus": "Unpaid" }
    /// </remarks>
    public async Task<IActionResult> Create([FromBody] NewReservationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _service.CreateAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/bookings/{response.BookingId}", response);
        }
        catch (NewReservationValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (NewReservationNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (NewReservationConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("{bookingId:guid}/confirm")]
    [RequirePermission(ProductionPermissions.BookingEdit)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(ConfirmReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Confirm(Guid bookingId, [FromBody] ConfirmReservationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.ConfirmAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (NewReservationValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (NewReservationNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (NewReservationConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("walk-in/quote")]
    [RequirePermission(ProductionPermissions.BookingCreate)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(WalkInQuoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> QuoteWalkIn([FromBody] WalkInQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _walkInService.QuoteAsync(request, cancellationToken));
        }
        catch (WalkInBookingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (WalkInBookingNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (WalkInBookingConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("walk-in/check-availability")]
    [RequirePermission(ProductionPermissions.BookingCreate)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(WalkInAvailabilityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CheckWalkInAvailability([FromBody] WalkInAvailabilityRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _walkInService.CheckAvailabilityAsync(request, cancellationToken));
        }
        catch (WalkInBookingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (WalkInBookingConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("walk-in/document-upload")]
    [RequirePermission(ProductionPermissions.BookingCreate)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.DocumentUpload)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(WalkInDocumentUploadMaxBytes)]
    [ProducesResponseType(typeof(WalkInDocumentUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> UploadWalkInDocument([FromQuery] Guid hotelId, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (hotelId == Guid.Empty)
        {
            return BadRequest(new NewReservationErrorResponse
            {
                Message = "ID proof upload is invalid.",
                Errors = new Dictionary<string, string[]> { ["hotelId"] = ["Hotel is required."] }
            });
        }

        if (file is null || file.Length <= 0)
        {
            return BadRequest(new NewReservationErrorResponse
            {
                Message = "ID proof upload is invalid.",
                Errors = new Dictionary<string, string[]> { ["file"] = ["File is required."] }
            });
        }

        if (file.Length > WalkInDocumentUploadMaxBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new NewReservationErrorResponse
            {
                Message = "ID proof upload is invalid.",
                Errors = new Dictionary<string, string[]> { ["file"] = ["File size must be 10 MB or smaller."] }
            });
        }

        var originalFileName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(originalFileName);
        var contentType = NormalizeContentType(file.ContentType);
        if (!WalkInDocumentExtensions.Contains(extension) || !WalkInDocumentContentTypes.Contains(contentType))
        {
            return StatusCode(StatusCodes.Status415UnsupportedMediaType, new NewReservationErrorResponse
            {
                Message = "ID proof upload is invalid.",
                Errors = new Dictionary<string, string[]> { ["file"] = ["Only PDF, JPEG, PNG, and WebP ID proof files are supported."] }
            });
        }

        if (!await WalkInDocumentSignatureMatchesContentTypeAsync(file, contentType, cancellationToken))
        {
            return StatusCode(StatusCodes.Status415UnsupportedMediaType, new NewReservationErrorResponse
            {
                Message = "ID proof upload is invalid.",
                Errors = new Dictionary<string, string[]> { ["file"] = ["File content does not match the selected file type."] }
            });
        }

        var now = DateTime.UtcNow;
        var root = WalkInDocumentUploadRoot();
        var relativeFolder = Path.Combine(hotelId.ToString("D"), now.ToString("yyyy"), now.ToString("MM"));
        var physicalFolder = Path.Combine(root, relativeFolder);
        Directory.CreateDirectory(physicalFolder);

        var storedFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var storagePath = Path.Combine(relativeFolder, storedFileName).Replace('\\', '/');
        var physicalPath = Path.Combine(physicalFolder, storedFileName);
        await using (var stream = System.IO.File.Create(physicalPath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        return Ok(new WalkInDocumentUploadResponse
        {
            FileName = originalFileName,
            FileUrl = BuildWalkInDocumentDownloadUrl(storagePath),
            FileStoragePath = storagePath,
            ContentType = contentType,
            FileSizeInBytes = file.Length
        });
    }

    [HttpGet("walk-in/documents/{hotelId:guid}/{year:int}/{month:int}/{fileName}")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DownloadWalkInDocument(Guid hotelId, int year, int month, string fileName)
    {
        if (hotelId == Guid.Empty ||
            year is < 2000 or > 9999 ||
            month is < 1 or > 12 ||
            string.IsNullOrWhiteSpace(fileName) ||
            fileName != Path.GetFileName(fileName) ||
            !WalkInDocumentExtensions.Contains(Path.GetExtension(fileName)))
        {
            return NotFound();
        }

        var storagePath = Path.Combine(hotelId.ToString("D"), year.ToString("0000"), month.ToString("00"), fileName);
        var physicalPath = ResolveWalkInDocumentPath(storagePath);
        if (physicalPath is null || !System.IO.File.Exists(physicalPath))
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "no-store, max-age=0";
        Response.Headers.Pragma = "no-cache";
        Response.Headers.Expires = "0";
        return PhysicalFile(physicalPath, WalkInDocumentContentType(Path.GetExtension(fileName)), enableRangeProcessing: false);
    }

    [HttpPost("walk-in")]
    [RequirePermission(ProductionPermissions.BookingCreate)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(WalkInBookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateWalkIn([FromBody] WalkInBookingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _walkInService.SubmitAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/bookings/{response.BookingId}", response);
        }
        catch (WalkInBookingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (WalkInBookingNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (WalkInBookingConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (NewReservationValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (NewReservationNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (NewReservationConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("/api/v1/guests/search")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<WalkInGuestSearchResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SearchGuests(
        [FromQuery] Guid? hotelId,
        [FromQuery] string? mobileNumber,
        [FromQuery] string? documentNumber,
        [FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _walkInService.SearchGuestsAsync(hotelId, mobileNumber, documentNumber, query, cancellationToken));
        }
        catch (WalkInBookingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private string WalkInDocumentUploadRoot()
    {
        var root = _configuration["WalkInDocumentUploads:RootPath"];
        root = string.IsNullOrWhiteSpace(root)
            ? Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "walk-in-documents")
            : (Path.IsPathRooted(root) ? root : Path.GetFullPath(root));
        Directory.CreateDirectory(root);
        return root;
    }

    private string BuildWalkInDocumentDownloadUrl(string storagePath)
    {
        var requestPath = (_configuration["WalkInDocumentUploads:RequestPath"] ?? "/api/v1/bookings/walk-in/documents").TrimEnd('/');
        var urlPath = storagePath
            .Replace(Path.DirectorySeparatorChar, '/')
            .Replace(Path.AltDirectorySeparatorChar, '/');
        return $"{requestPath}/{urlPath}";
    }

    private string? ResolveWalkInDocumentPath(string storagePath)
    {
        var root = Path.GetFullPath(WalkInDocumentUploadRoot())
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var physicalPath = Path.GetFullPath(Path.Combine(root, storagePath));
        var rootWithSeparator = root + Path.DirectorySeparatorChar;
        return physicalPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) ? physicalPath : null;
    }

    private static string NormalizeContentType(string? contentType) =>
        string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim().ToLowerInvariant();

    private static string WalkInDocumentContentType(string extension) =>
        extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

    private static async Task<bool> WalkInDocumentSignatureMatchesContentTypeAsync(IFormFile file, string contentType, CancellationToken cancellationToken)
    {
        var buffer = new byte[Math.Min(contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) ? 4 : 12, (int)Math.Min(file.Length, 12))];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(buffer, cancellationToken);

        return contentType switch
        {
            "application/pdf" => read >= 4 && buffer[0] == 0x25 && buffer[1] == 0x50 && buffer[2] == 0x44 && buffer[3] == 0x46,
            "image/jpeg" => read >= 3 && buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF,
            "image/png" => read >= 8 && buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47 && buffer[4] == 0x0D && buffer[5] == 0x0A && buffer[6] == 0x1A && buffer[7] == 0x0A,
            "image/webp" => read >= 12 && buffer[0] == 0x52 && buffer[1] == 0x49 && buffer[2] == 0x46 && buffer[3] == 0x46 && buffer[8] == 0x57 && buffer[9] == 0x45 && buffer[10] == 0x42 && buffer[11] == 0x50,
            _ => false
        };
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
