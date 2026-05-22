using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/bookings")]
[Authorize(Roles = "Admin,Manager,Staff")]
public sealed class BookingsV1Controller : ControllerBase
{
    private readonly INewReservationService _service;
    private readonly IWalkInBookingService _walkInService;
    private readonly IBookingOperationsService _bookingOperationsService;
    private readonly IBookingLifecycleService _bookingLifecycleService;
    private readonly IBookingPaymentService _bookingPaymentService;

    public BookingsV1Controller(
        INewReservationService service,
        IWalkInBookingService walkInService,
        IBookingOperationsService bookingOperationsService,
        IBookingLifecycleService bookingLifecycleService,
        IBookingPaymentService bookingPaymentService)
    {
        _service = service;
        _walkInService = walkInService;
        _bookingOperationsService = bookingOperationsService;
        _bookingLifecycleService = bookingLifecycleService;
        _bookingPaymentService = bookingPaymentService;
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
            return Ok(await _bookingOperationsService.GetDetailAsync(bookingId, CurrentUserId(), cancellationToken));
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
    public async Task<IActionResult> SearchGuests([FromQuery] Guid? hotelId, [FromQuery] string? mobileNumber, [FromQuery] string? documentNumber, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _walkInService.SearchGuestsAsync(hotelId, mobileNumber, documentNumber, cancellationToken));
        }
        catch (WalkInBookingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
