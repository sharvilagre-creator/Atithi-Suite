using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ICustomerBookingService
{
    Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default);
    Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default);
    Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default);
    Task<CustomerBookingResponse> CreateBookingAsync(CustomerBookingCreateRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync(CustomerBookingListQuery query, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerBookingDetailDto> GetBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerBookingDetailDto> GetBookingByReferenceAsync(string bookingNumber, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerCancellationQuoteDto> QuoteCancellationAsync(Guid bookingId, CustomerCancellationQuoteRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerPaymentSessionDto> ConfirmPaymentAsync(Guid bookingId, CustomerPaymentConfirmRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerPaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<BookingPaymentStatusDto> GetPaymentStatusAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerPaymentHistoryDto>> GetPaymentHistoryAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
}

public sealed class CustomerBookingService : ICustomerBookingService
{
    private static readonly HashSet<string> CancellableStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft", "Hold", "PendingPayment", "Confirmed"
    };

    private static readonly HashSet<string> SupportedPaymentOptions = new(StringComparer.OrdinalIgnoreCase)
    {
        "PayNow", "PayAtHotel"
    };

    private static readonly HashSet<string> CreateForbiddenFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "bookingType",
        "bookingSourceId",
        "corporateCustomerId",
        "travelAgentId",
        "assignedRoomId",
        "roomId",
        "bookingStatus",
        "paymentStatus",
        "baseAmount",
        "taxAmount",
        "grandTotalAmount",
        "discountAmount",
        "advanceRequiredAmount",
        "balanceAmount",
        "overridePrice",
        "overridePolicy",
        "isVip",
        "identityVerified"
    };

    private readonly ICustomerBookingRepository _repository;
    private readonly ICustomerIdentityScopeService _scopeService;
    private readonly IAvailabilitySearchService _availabilityService;
    private readonly IBookingQuoteService _quoteService;
    private readonly INewReservationService _reservationService;
    private readonly IBookingLifecycleService _lifecycleService;
    private readonly INotificationEventPublisher _notificationPublisher;
    private readonly IPaymentGatewayApplicationService _paymentGatewayService;
    private readonly ILogger<CustomerBookingService> _logger;

    public CustomerBookingService(
        ICustomerBookingRepository repository,
        ICustomerIdentityScopeService scopeService,
        IAvailabilitySearchService availabilityService,
        IBookingQuoteService quoteService,
        INewReservationService reservationService,
        IBookingLifecycleService lifecycleService,
        INotificationEventPublisher notificationPublisher,
        IPaymentGatewayApplicationService paymentGatewayService,
        ILogger<CustomerBookingService> logger)
    {
        _repository = repository;
        _scopeService = scopeService;
        _availabilityService = availabilityService;
        _quoteService = quoteService;
        _reservationService = reservationService;
        _lifecycleService = lifecycleService;
        _notificationPublisher = notificationPublisher;
        _paymentGatewayService = paymentGatewayService;
        _logger = logger;
    }

    public async Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default)
    {
        ValidatePublicSearch(query);
        var result = await _repository.SearchPublicHotelsAsync(new PublicHotelSearchCriteria
        {
            Destination = Normalize(query.Destination),
            CheckInDate = query.CheckInDate,
            CheckoutDate = query.CheckoutDate,
            Adults = query.Adults,
            Children = query.Children,
            Rooms = query.Rooms,
            MinPrice = query.MinPrice,
            MaxPrice = query.MaxPrice,
            Amenities = query.Amenities.Select(Normalize).Where(x => x is not null).Select(x => x!).ToList(),
            PropertyTypes = query.PropertyTypes.Select(Normalize).Where(x => x is not null).Select(x => x!).ToList(),
            Sort = Normalize(query.Sort),
            Page = query.Page,
            PageSize = query.PageSize
        }, cancellationToken);

        return new CustomerPagedResult<PublicHotelSummaryDto>
        {
            Items = result.Items.Select(MapSummary).ToList(),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
    }

    public async Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw Validation("hotelId", "Hotel id is required.");
        var record = await _repository.GetPublicHotelAsync(hotelId, cancellationToken);
        return record is null ? throw new CustomerApiNotFoundException("Hotel was not found.") : MapDetail(record);
    }

    public async Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw Validation("hotelId", "Hotel id is required.");
        if (roomTypeId == Guid.Empty) throw Validation("roomTypeId", "Room type id is required.");
        var record = await _repository.GetPublicRoomTypeAsync(hotelId, roomTypeId, cancellationToken);
        return record is null ? throw new CustomerApiNotFoundException("Room type was not found.") : MapRoom(record);
    }

    public async Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default)
    {
        ValidateStay(request.HotelId, request.CheckInDate, request.CheckoutDate, request.Adults, request.Children, request.Rooms);
        try
        {
            var response = await _availabilityService.SearchAsync(new AvailabilitySearchRequest
            {
                HotelId = request.HotelId,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                Adults = request.Adults,
                Children = request.Children,
                Rooms = request.Rooms,
                RoomTypeId = request.RoomTypeId,
                RatePlanId = request.RatePlanId,
                PromoCode = Normalize(request.PromoCode)
            }, cancellationToken);

            return new CustomerAvailabilitySearchResponse
            {
                HotelId = response.HotelId,
                CheckInDate = response.CheckInDate,
                CheckoutDate = response.CheckoutDate,
                Nights = response.Nights,
                RoomsRequested = response.RoomsRequested,
                Adults = response.Adults,
                Children = response.Children,
                CurrencyCode = response.CurrencyCode,
                Promo = response.Promo is null ? null : MapPromo(response.Promo),
                Options = response.Items.Select(MapAvailabilityOption).ToList(),
                Message = response.Message
            };
        }
        catch (AvailabilityValidationException ex)
        {
            throw new CustomerApiValidationException(ex.Message, ex.Errors);
        }
        catch (AvailabilityNotFoundException ex)
        {
            throw new CustomerApiNotFoundException(ex.Message);
        }
    }

    public async Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default)
    {
        ValidateStay(request.HotelId, request.CheckInDate, request.CheckoutDate, request.Adults, request.Children, request.Rooms);
        if (request.RoomTypeId == Guid.Empty) throw Validation("roomTypeId", "Room type is required.");
        if (request.RatePlanId == Guid.Empty) throw Validation("ratePlanId", "Rate plan is required.");

        try
        {
            var quote = await _quoteService.QuoteAsync(new BookingQuoteRequest
            {
                HotelId = request.HotelId,
                RoomTypeId = request.RoomTypeId,
                RatePlanId = request.RatePlanId,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                Adults = request.Adults,
                Children = request.Children,
                Rooms = request.Rooms,
                ExtraBeds = request.ExtraBeds,
                PromoCode = Normalize(request.PromoCode),
                AvailabilityOptionId = Normalize(request.AvailabilityOptionId)
            }, cancellationToken);

            return MapQuote(quote);
        }
        catch (BookingQuoteValidationException ex)
        {
            throw new CustomerApiValidationException(ex.Message, ex.Errors);
        }
        catch (BookingQuoteNotFoundException ex)
        {
            throw new CustomerApiNotFoundException(ex.Message);
        }
    }

    public async Task<CustomerBookingResponse> CreateBookingAsync(CustomerBookingCreateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        ValidateCreateRequest(request);
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var paymentOption = Normalize(request.PaymentOption) ?? "PayAtHotel";
        if (!SupportedPaymentOptions.Contains(paymentOption))
        {
            throw Validation("paymentOption", "Payment option must be PayNow or PayAtHotel.");
        }

        if (paymentOption.Equals("PayAtHotel", StringComparison.OrdinalIgnoreCase) &&
            !await _repository.IsPayAtHotelAllowedAsync(request.HotelId, request.RatePlanId, cancellationToken))
        {
            throw new CustomerApiConflictException("Pay-at-hotel is not available for this rate plan.");
        }

        var publicHotel = await _repository.GetPublicHotelAsync(request.HotelId, cancellationToken)
            ?? throw new CustomerApiNotFoundException("Hotel was not found.");
        var room = await _repository.GetPublicRoomTypeAsync(request.HotelId, request.RoomTypeId, cancellationToken)
            ?? throw new CustomerApiNotFoundException("Room type was not found.");

        var quote = await QuoteAsync(new CustomerBookingQuoteRequest
        {
            HotelId = request.HotelId,
            RoomTypeId = request.RoomTypeId,
            RatePlanId = request.RatePlanId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            Adults = request.Adults,
            Children = request.Children,
            Rooms = request.Rooms,
            ExtraBeds = request.ExtraBeds,
            PromoCode = request.PromoCode,
            AvailabilityOptionId = request.AvailabilityOptionId
        }, cancellationToken);

        var bookingSourceId = await _repository.GetPublicBookingSourceIdAsync(cancellationToken)
            ?? throw new CustomerApiConflictException("Public online booking source is not configured.");
        var customerTypeId = await _repository.GetDefaultCustomerTypeIdAsync(cancellationToken) ?? 1;
        var guestTypeId = await _repository.GetDefaultGuestTypeIdAsync(cancellationToken) ?? 1;

        var reservation = BuildReservationRequest(request, quote, scope, bookingSourceId, customerTypeId, guestTypeId, paymentOption);

        try
        {
            var created = await _reservationService.CreateAsync(reservation, actorUserId, cancellationToken);
            var response = MapCreated(created, publicHotel.HotelName, room.RoomTypeName);
            if (paymentOption.Equals("PayNow", StringComparison.OrdinalIgnoreCase))
            {
                response.PaymentSession = MapPaymentSession(await _paymentGatewayService.CreatePaymentSessionForBookingAsync(
                    MapCreatedBooking(created, publicHotel.HotelName, room.RoomTypeName, request),
                    new CreateCustomerPaymentSessionRequest
                    {
                        PaymentPurpose = "BookingPayment",
                        ProviderCode = Normalize(request.GatewayProviderCode),
                        IdempotencyKey = Normalize(request.IdempotencyKey)
                    },
                    actorUserId,
                    cancellationToken));
            }
            else
            {
                await PublishBookingNotificationAsync(created, request, publicHotel.HotelName, cancellationToken);
            }

            _logger.LogInformation("Customer booking {BookingId} created by user {UserId}", created.BookingId, actorUserId);
            return response;
        }
        catch (NewReservationValidationException ex)
        {
            throw new CustomerApiValidationException(ex.Message, ex.Errors);
        }
        catch (NewReservationNotFoundException ex)
        {
            throw new CustomerApiNotFoundException(ex.Message);
        }
        catch (NewReservationConflictException ex)
        {
            throw new CustomerApiConflictException(ex.Message, ex.Errors);
        }
    }

    public async Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync(CustomerBookingListQuery query, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var result = await _repository.ListOwnedBookingsAsync(new CustomerBookingListCriteria
        {
            Status = Normalize(query.Status),
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            Page = query.Page,
            PageSize = query.PageSize
        }, scope, cancellationToken);

        return new CustomerPagedResult<CustomerBookingSummaryDto>
        {
            Items = result.Items.Select(MapSummary).ToList(),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
    }

    public async Task<CustomerBookingDetailDto> GetBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw Validation("bookingId", "Booking id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var booking = await _repository.GetOwnedBookingAsync(bookingId, scope, cancellationToken);
        if (booking is null) throw new CustomerApiNotFoundException("Booking was not found.");
        return await HydrateBookingAsync(booking, cancellationToken);
    }

    public async Task<CustomerBookingDetailDto> GetBookingByReferenceAsync(string bookingNumber, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var reference = Normalize(bookingNumber);
        if (string.IsNullOrWhiteSpace(reference)) throw Validation("bookingNumber", "Booking reference is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var booking = await _repository.GetOwnedBookingByNumberAsync(reference, scope, cancellationToken);
        if (booking is null) throw new CustomerApiNotFoundException("Booking was not found.");
        return await HydrateBookingAsync(booking, cancellationToken);
    }

    public async Task<CustomerCancellationQuoteDto> QuoteCancellationAsync(Guid bookingId, CustomerCancellationQuoteRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        try
        {
            var quote = await _lifecycleService.QuoteCancellationAsync(bookingId, new CancellationQuoteRequest
            {
                CancellationReason = Normalize(request.CancellationReason)
            }, actorUserId, cancellationToken);

            return new CustomerCancellationQuoteDto
            {
                BookingId = quote.BookingId,
                BookingNumber = quote.BookingNumber,
                BookingStatus = quote.BookingStatus,
                PaymentStatus = quote.PaymentStatus,
                GrandTotalAmount = quote.GrandTotalAmount,
                PaidAmount = quote.PaidAmount,
                CancellationCharge = quote.CancellationCharge,
                RefundDueAmount = quote.RefundDueAmount,
                BalanceToCollect = quote.BalanceToCollect,
                CancellationAllowed = true,
                RowVersion = quote.RowVersion
            };
        }
        catch (BookingLifecycleValidationException ex)
        {
            throw new CustomerApiValidationException(ex.Message, ex.Errors);
        }
        catch (BookingLifecycleNotFoundException)
        {
            throw new CustomerApiNotFoundException("Booking was not found.");
        }
    }

    public async Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        try
        {
            await _lifecycleService.CancelAsync(bookingId, new CancelBookingRequest
            {
                RowVersion = request.RowVersion,
                CancellationReason = Normalize(request.CancellationReason),
                CancellationRemarks = Normalize(request.CancellationRemarks)
            }, actorUserId, cancellationToken);

            await _notificationPublisher.PublishAsync(new NotificationEventPayload
            {
                EventCode = "BookingCancelled",
                Channel = "Email",
                RelatedEntityType = "Booking",
                RelatedEntityId = bookingId,
                ActorId = actorUserId,
                Subject = "Your booking was cancelled",
                Body = "Your booking cancellation has been recorded."
            }, cancellationToken);

            return await GetBookingAsync(bookingId, actorUserId, cancellationToken);
        }
        catch (BookingLifecycleValidationException ex)
        {
            throw new CustomerApiValidationException(ex.Message, ex.Errors);
        }
        catch (BookingLifecycleNotFoundException)
        {
            throw new CustomerApiNotFoundException("Booking was not found.");
        }
        catch (BookingLifecycleConflictException ex)
        {
            throw new CustomerApiConflictException(ex.Message);
        }
    }

    public async Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var booking = await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        if (booking.BalanceAmount <= 0)
        {
            throw new CustomerApiConflictException("This booking has no payment balance due.");
        }

        var session = await _paymentGatewayService.CreatePaymentSessionForBookingAsync(booking, new CreateCustomerPaymentSessionRequest
        {
            PaymentPurpose = Normalize(request.PaymentPurpose) ?? "BookingPayment",
            ProviderCode = Normalize(request.GatewayProviderCode),
            ReturnUrl = Normalize(request.ReturnUrl),
            CancelUrl = Normalize(request.CancelUrl),
            IdempotencyKey = Normalize(request.IdempotencyKey)
        }, actorUserId, cancellationToken);

        return MapPaymentSession(session);
    }

    public async Task<CustomerPaymentSessionDto> ConfirmPaymentAsync(Guid bookingId, CustomerPaymentConfirmRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.PaymentSessionId))
        {
            throw Validation("paymentSessionId", "Payment session id is required.");
        }
        if (!Guid.TryParse(request.PaymentSessionId, out var paymentSessionId))
        {
            throw Validation("paymentSessionId", "Payment session id is invalid.");
        }

        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = "CustomerPaymentSubmitted",
            Channel = "Email",
            RelatedEntityType = "Booking",
            RelatedEntityId = bookingId,
            ActorId = actorUserId,
            Subject = "Payment submitted",
            Body = "Your payment is being verified."
        }, cancellationToken);

        return MapPaymentSession(await _paymentGatewayService.GetPaymentSessionAsync(paymentSessionId, actorUserId, OwnsBookingAsync, cancellationToken));
    }

    public async Task<CustomerPaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, CancellationToken cancellationToken = default) =>
        MapPaymentSession(await _paymentGatewayService.GetPaymentSessionAsync(paymentSessionId, actorUserId, OwnsBookingAsync, cancellationToken));

    public async Task<BookingPaymentStatusDto> GetPaymentStatusAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var booking = await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        return await _paymentGatewayService.GetBookingPaymentStatusAsync(booking, cancellationToken);
    }

    public async Task<IReadOnlyList<CustomerPaymentHistoryDto>> GetPaymentHistoryAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        var payments = await _repository.GetOwnedBookingPaymentsAsync(bookingId, cancellationToken);
        return payments.Select(Map).ToList();
    }

    private async Task<CustomerOwnedBookingRecord> EnsureOwnedAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (bookingId == Guid.Empty) throw Validation("bookingId", "Booking id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var booking = await _repository.GetOwnedBookingAsync(bookingId, scope, cancellationToken);
        return booking ?? throw new CustomerApiNotFoundException("Booking was not found.");
    }

    private async Task<bool> OwnsBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken)
    {
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        return await _repository.GetOwnedBookingAsync(bookingId, scope, cancellationToken) is not null;
    }

    private async Task<CustomerBookingDetailDto> HydrateBookingAsync(CustomerOwnedBookingRecord booking, CancellationToken cancellationToken)
    {
        var detail = MapDetail(booking);
        detail.RoomLines = (await _repository.GetOwnedBookingRoomsAsync(booking.BookingId, cancellationToken)).Select(Map).ToList();
        detail.Payments = (await _repository.GetOwnedBookingPaymentsAsync(booking.BookingId, cancellationToken)).Select(Map).ToList();
        detail.Documents = BuildDocuments(booking, detail.Payments);
        return detail;
    }

    private static void ValidatePublicSearch(PublicHotelSearchQuery query)
    {
        if (query.Adults <= 0) throw Validation("adults", "Adults must be greater than zero.");
        if (query.Children < 0) throw Validation("children", "Children cannot be negative.");
        if (query.Rooms <= 0) throw Validation("rooms", "Rooms must be greater than zero.");
        if (query.CheckoutDate.HasValue && query.CheckInDate.HasValue && query.CheckoutDate <= query.CheckInDate)
        {
            throw Validation("checkoutDate", "Checkout date must be after check-in date.");
        }
    }

    private static void ValidateStay(Guid hotelId, DateOnly checkInDate, DateOnly checkoutDate, int adults, int children, int rooms)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (checkInDate == default) errors["checkInDate"] = ["Check-in date is required."];
        if (checkoutDate == default) errors["checkoutDate"] = ["Checkout date is required."];
        if (checkoutDate <= checkInDate) errors["checkoutDate"] = ["Checkout date must be after check-in date."];
        if (adults <= 0) errors["adults"] = ["Adults must be greater than zero."];
        if (children < 0) errors["children"] = ["Children cannot be negative."];
        if (rooms <= 0) errors["rooms"] = ["Rooms must be greater than zero."];
        if (errors.Count > 0) throw new CustomerApiValidationException("Request is invalid.", errors);
    }

    private static void ValidateCreateRequest(CustomerBookingCreateRequest request)
    {
        ValidateStay(request.HotelId, request.CheckInDate, request.CheckoutDate, request.Adults, request.Children, request.Rooms);
        var errors = new Dictionary<string, string[]>();
        if (request.RoomTypeId == Guid.Empty) errors["roomTypeId"] = ["Room type is required."];
        if (request.RatePlanId == Guid.Empty) errors["ratePlanId"] = ["Rate plan is required."];
        if (request.ExtraBeds < 0) errors["extraBeds"] = ["Extra beds cannot be negative."];
        if (request.Infants < 0) errors["infants"] = ["Infants cannot be negative."];
        if (string.IsNullOrWhiteSpace(request.Guest.FirstName)) errors["guest.firstName"] = ["Guest first name is required."];
        if (string.IsNullOrWhiteSpace(request.Guest.MobileNumber)) errors["guest.mobileNumber"] = ["Guest mobile number is required."];
        if (request.PaymentOption.Equals("PayNow", StringComparison.OrdinalIgnoreCase) && !request.TermsAccepted)
        {
            errors["termsAccepted"] = ["Terms must be accepted before online payment."];
        }

        if (request.AdditionalData is not null)
        {
            var forbidden = request.AdditionalData.Keys.Where(CreateForbiddenFields.Contains).ToArray();
            if (forbidden.Length > 0)
            {
                errors["request"] = [$"Customer booking request cannot set admin/internal fields: {string.Join(", ", forbidden)}."];
            }
        }

        if (errors.Count > 0) throw new CustomerApiValidationException("Booking request is invalid.", errors);
    }

    private static NewReservationRequest BuildReservationRequest(
        CustomerBookingCreateRequest request,
        CustomerAvailabilityOptionDto quote,
        CustomerIdentityScopeRecord scope,
        int bookingSourceId,
        int customerTypeId,
        int guestTypeId,
        string paymentOption)
    {
        var primaryGuest = new NewReservationGuestInput
        {
            GuestInputId = 1,
            GuestTypeId = guestTypeId,
            FirstName = request.Guest.FirstName.Trim(),
            LastName = Normalize(request.Guest.LastName),
            IsPrimary = true,
            IsPrimaryGuest = true,
            IsBooker = true,
            IsPayer = true,
            Phone = request.Guest.MobileNumber.Trim(),
            MobileNumber = request.Guest.MobileNumber.Trim(),
            Email = Normalize(request.Guest.Email),
            IdProofType = Normalize(request.Guest.IdProofType),
            IdProofNumber = Normalize(request.Guest.IdProofNumber),
            RoomLineIndex = 0,
            RoomLineNumber = 1
        };

        var guests = new List<NewReservationGuestInput> { primaryGuest };
        guests.AddRange(request.AdditionalGuests.Select((guest, index) => new NewReservationGuestInput
        {
            GuestInputId = index + 2,
            GuestTypeId = guestTypeId,
            FirstName = guest.FirstName.Trim(),
            LastName = Normalize(guest.LastName),
            Age = guest.Age,
            Gender = Normalize(guest.Gender),
            Nationality = Normalize(guest.Nationality),
            RoomLineIndex = 0,
            RoomLineNumber = 1
        }));

        var payNow = paymentOption.Equals("PayNow", StringComparison.OrdinalIgnoreCase);

        return new NewReservationRequest
        {
            HotelId = request.HotelId,
            QuoteId = quote.QuoteId,
            AvailabilityOptionId = request.AvailabilityOptionId ?? quote.OptionId,
            BookingType = "Online",
            BookingSourceId = bookingSourceId,
            RoomTypeId = request.RoomTypeId,
            RatePlanId = request.RatePlanId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            Adults = request.Adults,
            Children = request.Children,
            Infants = request.Infants,
            Rooms = request.Rooms,
            TotalRooms = request.Rooms,
            ExtraBeds = request.ExtraBeds,
            CurrencyCode = quote.CurrencyCode,
            PromoCode = Normalize(request.PromoCode),
            CancellationPolicyId = quote.CancellationPolicy?.PolicyId,
            NoShowPolicyId = quote.NoShowPolicy?.PolicyId,
            PaymentOption = paymentOption,
            BookingAction = payNow ? "HoldBooking" : "ConfirmBooking",
            ConfirmBooking = !payNow,
            HoldExpiresOnUtc = payNow ? DateTime.UtcNow.AddMinutes(15) : null,
            SendEmail = request.SendEmail,
            SendSms = request.SendSms,
            SendWhatsApp = request.SendWhatsApp,
            SpecialRequests = Normalize(request.SpecialRequests),
            SpecialRequest = Normalize(request.SpecialRequests),
            Customer = new NewReservationCustomerInput
            {
                CustomerId = scope.CustomerIds.FirstOrDefault() == Guid.Empty ? null : scope.CustomerIds.FirstOrDefault(),
                CustomerTypeId = customerTypeId,
                LinkedUserId = scope.UserId,
                FirstName = request.Guest.FirstName.Trim(),
                LastName = Normalize(request.Guest.LastName),
                Phone = request.Guest.MobileNumber.Trim(),
                MobileNumber = request.Guest.MobileNumber.Trim(),
                Email = Normalize(request.Guest.Email) ?? scope.Email,
                IdProofType = Normalize(request.Guest.IdProofType),
                IdProofNumber = Normalize(request.Guest.IdProofNumber)
            },
            Guests = guests,
            RoomLines =
            [
                new NewReservationRoomLineInput
                {
                    LineNumber = 1,
                    RoomTypeId = request.RoomTypeId,
                    RatePlanId = request.RatePlanId,
                    NumberOfRooms = request.Rooms,
                    Adults = request.Adults,
                    Children = request.Children,
                    ExtraBedRequired = request.ExtraBeds > 0,
                    ExtraBedCount = request.ExtraBeds
                }
            ],
            Payment = paymentOption.Equals("PayNow", StringComparison.OrdinalIgnoreCase)
                ? new NewReservationPaymentInput
                {
                    PaymentStatus = "Pending",
                    Amount = 0,
                    PaymentAmount = 0,
                    PaymentMode = "PaymentGateway",
                    CurrencyCode = quote.CurrencyCode,
                    Remarks = "Online payment to be completed by customer."
                }
                : null
        };
    }

    private async Task PublishBookingNotificationAsync(NewReservationResponse created, CustomerBookingCreateRequest request, string hotelName, CancellationToken cancellationToken)
    {
        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = "BookingConfirmed",
            HotelId = created.HotelId,
            Channel = "Email",
            RecipientType = "Guest",
            RecipientName = $"{request.Guest.FirstName} {request.Guest.LastName}".Trim(),
            RecipientAddress = Normalize(request.Guest.Email),
            Subject = $"Booking {created.BookingNumber} confirmed",
            Body = $"Your booking at {hotelName} is confirmed.",
            RelatedEntityType = "Booking",
            RelatedEntityId = created.BookingId,
            ActorId = created.CustomerId
        }, cancellationToken);
    }

    private static PublicHotelSummaryDto MapSummary(PublicHotelRecord record) => new()
    {
        HotelId = record.HotelId,
        HotelName = record.HotelName,
        Description = record.Description,
        City = record.City,
        State = record.State,
        Country = record.Country,
        StarRating = record.StarRating,
        CurrencyCode = record.CurrencyCode,
        LowestPricePerNight = record.LowestPricePerNight,
        ImageUrls = record.ImageUrls,
        Amenities = record.Amenities,
        PayAtHotelAvailable = record.PayAtHotelAvailable,
        OnlinePaymentAvailable = record.OnlinePaymentAvailable
    };

    private static PublicHotelDetailDto MapDetail(PublicHotelRecord record) => new()
    {
        HotelId = record.HotelId,
        HotelName = record.HotelName,
        Description = record.Description,
        City = record.City,
        State = record.State,
        Country = record.Country,
        StarRating = record.StarRating,
        CurrencyCode = record.CurrencyCode,
        LowestPricePerNight = record.LowestPricePerNight,
        ImageUrls = record.ImageUrls,
        Amenities = record.Amenities,
        PayAtHotelAvailable = record.PayAtHotelAvailable,
        OnlinePaymentAvailable = record.OnlinePaymentAvailable,
        CheckInTime = record.CheckInTime,
        CheckOutTime = record.CheckOutTime,
        Address = new PublicAddressDto
        {
            AddressLine1 = record.AddressLine1,
            AddressLine2 = record.AddressLine2,
            City = record.City,
            State = record.State,
            Country = record.Country,
            PostalCode = record.PostalCode,
            Latitude = record.Latitude,
            Longitude = record.Longitude
        },
        RoomTypes = record.RoomTypes.Select(MapRoom).ToList(),
        Policies = record.Policies
    };

    private static PublicRoomTypeDto MapRoom(PublicRoomTypeRecord record) => new()
    {
        RoomTypeId = record.RoomTypeId,
        HotelId = record.HotelId,
        RoomTypeName = record.RoomTypeName,
        Description = record.Description,
        BaseOccupancy = record.BaseOccupancy,
        MaxOccupancy = record.MaxOccupancy,
        MaxAdults = record.MaxAdults,
        MaxChildren = record.MaxChildren,
        BaseRate = record.BaseRate,
        AvailableRooms = record.AvailableRooms,
        ImageUrls = record.ImageUrls,
        Amenities = record.Amenities,
        RatePlans = record.RatePlans.Select(MapRatePlan).ToList()
    };

    private static PublicRatePlanDto MapRatePlan(PublicRatePlanRecord record) => new()
    {
        RatePlanId = record.RatePlanId,
        RatePlanName = record.RatePlanName,
        Description = record.Description,
        IsRefundable = record.IsRefundable,
        PayAtHotelAllowed = record.PayAtHotelAllowed,
        OnlinePaymentRequired = record.OnlinePaymentRequired,
        MinimumStayNights = record.MinimumStayNights,
        MaximumStayNights = record.MaximumStayNights,
        CancellationPolicy = record.CancellationPolicyId is null ? null : new CustomerPolicySummaryDto
        {
            PolicyId = record.CancellationPolicyId,
            PolicyName = record.CancellationPolicyName ?? string.Empty,
            Summary = record.CancellationPolicySummary ?? string.Empty,
            RefundAllowed = record.CancellationRefundAllowed
        }
    };

    private static CustomerAvailabilityOptionDto MapAvailabilityOption(AvailabilitySearchResult item) => new()
    {
        OptionId = item.OptionId,
        QuoteId = item.OptionId,
        HotelId = item.HotelId,
        RoomTypeId = item.RoomTypeId,
        RoomTypeName = item.RoomTypeName,
        RatePlanId = item.RatePlanId,
        RatePlanName = item.RatePlanName,
        AvailableRooms = item.AvailableRooms,
        Nights = item.NightlyBreakdown.Count,
        Rooms = item.Selection.Rooms,
        Adults = item.Selection.Adults,
        Children = item.Selection.Children,
        CurrencyCode = item.CurrencyCode,
        RoomCharges = item.BaseRate,
        DiscountAmount = item.Discount,
        TaxAmount = item.Tax,
        GrandTotalAmount = item.TotalAmount,
        BalanceAmount = item.TotalAmount,
        CancellationPolicy = item.CancellationPolicy is null ? null : new CustomerPolicySummaryDto
        {
            PolicyId = item.CancellationPolicy.Id,
            PolicyName = item.CancellationPolicy.Name,
            Summary = item.CancellationPolicy.Summary,
            RefundAllowed = item.CancellationPolicy.RefundAllowed
        },
        Promo = item.Promo is null ? null : MapPromo(item.Promo)
    };

    private static CustomerAvailabilityOptionDto MapQuote(BookingQuoteResponse quote) => new()
    {
        OptionId = quote.QuoteId,
        QuoteId = quote.QuoteId,
        HotelId = quote.HotelId,
        RoomTypeId = quote.RoomTypeId,
        RatePlanId = quote.RatePlanId,
        AvailableRooms = quote.Rooms,
        Nights = quote.Nights,
        Rooms = quote.Rooms,
        Adults = quote.Adults,
        Children = quote.Children,
        ExtraBeds = quote.ExtraBeds,
        CurrencyCode = quote.CurrencyCode,
        RoomCharges = quote.RoomCharges,
        DiscountAmount = quote.DiscountAmount,
        TaxAmount = quote.TaxAmount,
        GrandTotalAmount = quote.GrandTotalAmount,
        AdvanceRequiredAmount = quote.AdvanceRequiredAmount,
        BalanceAmount = quote.BalanceAmount,
        CancellationPolicy = quote.CancellationPolicy is null ? null : MapPolicy(quote.CancellationPolicy),
        NoShowPolicy = quote.NoShowPolicy is null ? null : MapPolicy(quote.NoShowPolicy),
        Promo = quote.Promo is null ? null : new CustomerPromoSummaryDto
        {
            Code = quote.Promo.Code,
            Applied = quote.Promo.Applied,
            DiscountType = quote.Promo.DiscountType,
            DiscountValue = quote.Promo.DiscountValue,
            DiscountAmount = quote.Promo.DiscountAmount,
            Message = quote.Promo.Message
        }
    };

    private static CustomerPolicySummaryDto MapPolicy(QuotePolicySummary policy) => new()
    {
        PolicyId = policy.Id,
        PolicyName = policy.Name,
        Summary = policy.Summary,
        RefundAllowed = policy.RefundAllowed,
        FreeCancellationBeforeHours = policy.FreeCancellationBeforeHours,
        ChargeType = policy.ChargeType,
        ChargeValue = policy.ChargeValue
    };

    private static CustomerPromoSummaryDto MapPromo(PromoEvaluationSummary promo) => new()
    {
        Code = promo.Code,
        Applied = promo.Applied,
        DiscountType = promo.DiscountType,
        DiscountValue = promo.DiscountValue,
        DiscountAmount = promo.DiscountAmount,
        Message = promo.Message
    };

    private static CustomerBookingResponse MapCreated(NewReservationResponse response, string hotelName, string roomTypeName) => new()
    {
        BookingId = response.BookingId,
        BookingNumber = response.BookingNumber,
        HotelId = response.HotelId,
        HotelName = hotelName,
        RoomTypeId = response.RoomLines.FirstOrDefault()?.RoomTypeId,
        RoomTypeName = roomTypeName,
        BookingStatus = response.BookingStatus,
        PaymentStatus = response.PaymentStatus,
        CheckInDate = response.CheckInDate,
        CheckoutDate = response.CheckoutDate,
        Nights = response.Nights,
        Rooms = response.RoomLines.Sum(x => x.Rooms == 0 ? x.NumberOfRooms : x.Rooms),
        Guests = response.Guests.Count,
        CurrencyCode = response.CurrencyCode,
        GrandTotalAmount = response.GrandTotalAmount,
        PaidAmount = response.PaidAmount,
        BalanceAmount = response.BalanceAmount,
        RoomLines = response.RoomLines.Select(x => new CustomerBookingRoomDto
        {
            RoomTypeId = x.RoomTypeId,
            RatePlanId = x.RatePlanId,
            Rooms = x.Rooms,
            Adults = x.Adults,
            Children = x.Children,
            LineTotalAmount = x.LineTotalAmount
        }).ToList(),
        Payments = response.Payments.Select(x => new CustomerPaymentHistoryDto
        {
            PaymentId = x.BookingPaymentId == Guid.Empty ? x.Id : x.BookingPaymentId,
            PaymentType = x.PaymentType,
            PaymentMode = x.PaymentMode,
            Amount = x.PaymentAmount == 0 ? x.Amount : x.PaymentAmount,
            PaymentStatus = x.PaymentStatus
        }).ToList(),
        Documents =
        [
            new CustomerDocumentDto
            {
                BookingId = response.BookingId,
                DocumentType = "Voucher",
                DisplayName = "Booking voucher",
                Status = "Available",
                DownloadUrl = $"/api/v1/customer/bookings/{response.BookingId}/voucher"
            }
        ],
        Actions = BuildActions(response.BookingStatus, response.BalanceAmount),
        Message = response.Message
    };

    private static CustomerOwnedBookingRecord MapCreatedBooking(NewReservationResponse response, string hotelName, string roomTypeName, CustomerBookingCreateRequest request) => new()
    {
        BookingId = response.BookingId,
        BookingNumber = response.BookingNumber,
        HotelId = response.HotelId,
        HotelName = hotelName,
        CustomerId = response.CustomerId,
        PrimaryGuestId = response.PrimaryGuestId,
        RoomTypeId = response.RoomLines.FirstOrDefault()?.RoomTypeId,
        RoomTypeName = roomTypeName,
        CheckInDate = response.CheckInDate,
        CheckoutDate = response.CheckoutDate,
        Nights = response.Nights,
        Rooms = response.RoomLines.Sum(x => x.Rooms == 0 ? x.NumberOfRooms : x.Rooms),
        Guests = response.Guests.Count,
        BookingStatus = response.BookingStatus,
        PaymentStatus = response.PaymentStatus,
        CurrencyCode = response.CurrencyCode,
        GrandTotalAmount = response.GrandTotalAmount,
        PaidAmount = response.PaidAmount,
        BalanceAmount = response.BalanceAmount,
        RefundDueAmount = response.RefundDueAmount,
        GuestName = $"{request.Guest.FirstName} {request.Guest.LastName}".Trim(),
        GuestEmail = Normalize(request.Guest.Email),
        GuestMobileNumber = request.Guest.MobileNumber
    };

    private static CustomerPaymentSessionDto MapPaymentSession(PaymentSessionDto session) => new()
    {
        PaymentSessionId = session.PaymentSessionId.ToString(),
        BookingId = session.BookingId,
        BookingNumber = session.BookingNumber,
        Provider = session.ProviderCode,
        ProviderName = session.ProviderName,
        GatewayOrderId = session.GatewayOrderId,
        AmountDue = session.Amount,
        AmountInSubUnits = session.AmountInSubUnits,
        CurrencyCode = session.CurrencyCode,
        Status = session.PaymentSessionStatus,
        ExpiresOnUtc = session.ExpiresOnUtc ?? DateTime.UtcNow,
        CheckoutOptions = session.CheckoutOptions is null ? null : new CustomerPaymentCheckoutOptionsDto
        {
            Key = session.CheckoutOptions.Key,
            OrderId = session.CheckoutOptions.OrderId,
            Name = session.CheckoutOptions.Name,
            Description = session.CheckoutOptions.Description,
            Prefill = new CustomerPaymentCheckoutPrefillDto
            {
                Name = session.CheckoutOptions.Prefill.Name,
                Email = session.CheckoutOptions.Prefill.Email,
                Contact = session.CheckoutOptions.Prefill.Contact
            }
        }
    };

    private static CustomerBookingSummaryDto MapSummary(CustomerOwnedBookingRecord booking) => new()
    {
        BookingId = booking.BookingId,
        BookingNumber = booking.BookingNumber,
        HotelId = booking.HotelId,
        HotelName = booking.HotelName,
        RoomTypeId = booking.RoomTypeId,
        RoomTypeName = booking.RoomTypeName,
        CheckInDate = booking.CheckInDate,
        CheckoutDate = booking.CheckoutDate,
        Nights = booking.Nights,
        Rooms = booking.Rooms,
        Guests = booking.Guests,
        BookingStatus = booking.BookingStatus,
        PaymentStatus = booking.PaymentStatus,
        CurrencyCode = booking.CurrencyCode,
        GrandTotalAmount = booking.GrandTotalAmount,
        PaidAmount = booking.PaidAmount,
        BalanceAmount = booking.BalanceAmount,
        RefundDueAmount = booking.RefundDueAmount,
        HeroImageUrl = booking.HeroImageUrl,
        Actions = BuildActions(booking.BookingStatus, booking.BalanceAmount)
    };

    private static CustomerBookingDetailDto MapDetail(CustomerOwnedBookingRecord booking)
    {
        var summary = MapSummary(booking);
        return new CustomerBookingDetailDto
        {
            BookingId = summary.BookingId,
            BookingNumber = summary.BookingNumber,
            HotelId = summary.HotelId,
            HotelName = summary.HotelName,
            RoomTypeId = summary.RoomTypeId,
            RoomTypeName = summary.RoomTypeName,
            CheckInDate = summary.CheckInDate,
            CheckoutDate = summary.CheckoutDate,
            Nights = summary.Nights,
            Rooms = summary.Rooms,
            Guests = summary.Guests,
            BookingStatus = summary.BookingStatus,
            PaymentStatus = summary.PaymentStatus,
            CurrencyCode = summary.CurrencyCode,
            GrandTotalAmount = summary.GrandTotalAmount,
            PaidAmount = summary.PaidAmount,
            BalanceAmount = summary.BalanceAmount,
            RefundDueAmount = summary.RefundDueAmount,
            HeroImageUrl = summary.HeroImageUrl,
            Actions = summary.Actions,
            GuestName = booking.GuestName,
            GuestEmail = booking.GuestEmail,
            GuestMobileNumber = booking.GuestMobileNumber,
            SpecialRequests = booking.SpecialRequests,
            RowVersion = booking.RowVersion.Length == 0 ? string.Empty : Convert.ToBase64String(booking.RowVersion)
        };
    }

    private static CustomerBookingRoomDto Map(CustomerOwnedBookingRoomRecord room) => new()
    {
        RoomTypeId = room.RoomTypeId,
        RoomTypeName = room.RoomTypeName,
        RatePlanId = room.RatePlanId,
        RatePlanName = room.RatePlanName,
        Rooms = room.Rooms,
        Adults = room.Adults,
        Children = room.Children,
        LineTotalAmount = room.LineTotalAmount
    };

    private static CustomerPaymentHistoryDto Map(CustomerOwnedPaymentRecord payment) => new()
    {
        PaymentId = payment.PaymentId,
        ReceiptNumber = payment.ReceiptNumber,
        PaymentType = payment.PaymentType,
        PaymentMode = payment.PaymentMode,
        Amount = payment.PaymentAmount,
        CurrencyCode = payment.CurrencyCode,
        PaymentStatus = payment.PaymentStatus,
        PaidOnUtc = payment.PaidOnUtc,
        MaskedTransactionReference = Mask(payment.TransactionReference)
    };

    private static CustomerPaymentSessionDto Map(CustomerPaymentSessionRecord session) => new()
    {
        PaymentSessionId = session.PaymentSessionId,
        BookingId = session.BookingId,
        AmountDue = session.AmountDue,
        CurrencyCode = session.CurrencyCode,
        ProviderName = session.ProviderName,
        Status = session.Status,
        ExpiresOnUtc = session.ExpiresOnUtc
    };

    private static IReadOnlyList<CustomerDocumentDto> BuildDocuments(CustomerOwnedBookingRecord booking, IReadOnlyList<CustomerPaymentHistoryDto> payments)
    {
        var documents = new List<CustomerDocumentDto>
        {
            new()
            {
                BookingId = booking.BookingId,
                DocumentType = "Voucher",
                DisplayName = "Booking voucher",
                Status = "Available",
                DownloadUrl = $"/api/v1/customer/bookings/{booking.BookingId}/voucher"
            }
        };

        documents.AddRange(payments
            .Where(payment => !string.IsNullOrWhiteSpace(payment.ReceiptNumber))
            .Select(payment => new CustomerDocumentDto
            {
                DocumentId = payment.PaymentId,
                BookingId = booking.BookingId,
                DocumentType = "Receipt",
                DisplayName = $"Receipt {payment.ReceiptNumber}",
                Status = "Available",
                DownloadUrl = $"/api/v1/customer/payments/{payment.PaymentId}/receipt/download"
            }));

        return documents;
    }

    private static IReadOnlyList<CustomerBookingActionStateDto> BuildActions(string bookingStatus, decimal balanceAmount) =>
    [
        new()
        {
            Action = "Cancel",
            Allowed = CancellableStatuses.Contains(bookingStatus),
            Reason = CancellableStatuses.Contains(bookingStatus) ? null : "Booking status does not allow cancellation."
        },
        new()
        {
            Action = "Pay",
            Allowed = balanceAmount > 0 && !bookingStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase),
            Reason = balanceAmount > 0 ? null : "No balance is due."
        }
    ];

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Mask(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (trimmed.Length <= 4) return "****";
        return $"{new string('*', Math.Min(8, trimmed.Length - 4))}{trimmed[^4..]}";
    }

    private static CustomerApiValidationException Validation(string field, string message) =>
        new("Request is invalid.", new Dictionary<string, string[]> { [field] = [message] });
}

public sealed class CustomerApiValidationException : Exception
{
    public CustomerApiValidationException(string message, IDictionary<string, string[]> errors) : base(message) => Errors = errors.ToDictionary(x => x.Key, x => x.Value);
    public Dictionary<string, string[]> Errors { get; }
}

public sealed class CustomerApiNotFoundException : Exception
{
    public CustomerApiNotFoundException(string message) : base(message)
    {
    }
}

public sealed class CustomerApiConflictException : Exception
{
    public CustomerApiConflictException(string message, IDictionary<string, string[]>? errors = null) : base(message) => Errors = errors?.ToDictionary(x => x.Key, x => x.Value) ?? new();
    public Dictionary<string, string[]> Errors { get; }
}

public sealed class CustomerApiForbiddenException : UnauthorizedAccessException
{
    public CustomerApiForbiddenException(string message) : base(message)
    {
    }
}
