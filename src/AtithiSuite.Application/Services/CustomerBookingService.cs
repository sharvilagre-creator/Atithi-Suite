using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Application.Services.Localization;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ICustomerBookingService
{
    Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default);
    Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PublicRoomTypeDto>> GetPublicHotelRoomsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PublicRoomTypeDto>>(Array.Empty<PublicRoomTypeDto>());
    Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetPublicHotelAmenitiesAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    Task<IReadOnlyList<string>> GetPublicHotelPoliciesAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    Task<IReadOnlyList<string>> GetPublicHotelGalleryAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    Task<PublicThemeDto> GetPublicThemeAsync(Guid? hotelId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new PublicThemeDto());
    Task<PublicSiteConfigDto> GetPublicSiteConfigAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new PublicSiteConfigDto());
    Task<IReadOnlyList<PublicLanguageDto>> GetPublicLanguagesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PublicLanguageDto>>(Array.Empty<PublicLanguageDto>());
    Task<PublicReviewSummaryDto> GetPublicHotelReviewsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new PublicReviewSummaryDto());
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
    Task<CustomerReviewDto> SubmitReviewAsync(Guid bookingId, CustomerReviewSubmitRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    Task<CustomerReviewDto> GetReviewAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    Task<MobileAppConfigDto> GetMobileAppConfigAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new MobileAppConfigDto());
    Task<MobileDeviceRegistrationResponse> RegisterMobileDeviceAsync(MobileDeviceRegistrationRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    Task UnregisterMobileDeviceAsync(MobileDeviceUnregisterRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    Task<CustomerPagedResult<CustomerNotificationDto>> ListNotificationsAsync(MobileNotificationsQuery query, Guid actorUserId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new CustomerPagedResult<CustomerNotificationDto> { Items = Array.Empty<CustomerNotificationDto>(), Page = query.Page, PageSize = query.PageSize });
    Task<MobileNotificationReadResponse> MarkNotificationReadAsync(Guid notificationId, Guid actorUserId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

public sealed class CustomerBookingService : ICustomerBookingService
{
    private const int IdempotencyLockMinutes = 5;

    private static readonly JsonSerializerOptions IdempotencyJsonOptions = new(JsonSerializerDefaults.Web);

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

    private static readonly HashSet<string> CancelForbiddenFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "bookingStatus",
        "paymentStatus",
        "cancellationCharge",
        "cancellationChargeAmount",
        "refundAmount",
        "refundDueAmount",
        "balanceToCollect",
        "waiveCharges",
        "overrideCharge",
        "overridePolicy",
        "inventoryRelease",
        "inventoryReleased",
        "releaseInventory",
        "cancelledOnUtc",
        "statusHistoryId",
        "snapshotId",
        "noShow",
        "noShowCharge"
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
    private readonly IProductionReadinessRepository? _idempotencyRepository;

    public CustomerBookingService(
        ICustomerBookingRepository repository,
        ICustomerIdentityScopeService scopeService,
        IAvailabilitySearchService availabilityService,
        IBookingQuoteService quoteService,
        INewReservationService reservationService,
        IBookingLifecycleService lifecycleService,
        INotificationEventPublisher notificationPublisher,
        IPaymentGatewayApplicationService paymentGatewayService,
        ILogger<CustomerBookingService> logger,
        IProductionReadinessRepository? idempotencyRepository = null)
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
        _idempotencyRepository = idempotencyRepository;
    }

    public async Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default)
    {
        ValidatePublicSearch(query);
        var languageCode = CurrentLanguageCode();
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
            LanguageCode = languageCode,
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
        var record = await _repository.GetPublicHotelAsync(hotelId, CurrentLanguageCode(), cancellationToken);
        return record is null ? throw new CustomerApiNotFoundException("Hotel was not found.") : MapDetail(record);
    }

    public async Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw Validation("hotelId", "Hotel id is required.");
        if (roomTypeId == Guid.Empty) throw Validation("roomTypeId", "Room type id is required.");
        var record = await _repository.GetPublicRoomTypeAsync(hotelId, roomTypeId, CurrentLanguageCode(), cancellationToken);
        return record is null ? throw new CustomerApiNotFoundException("Room type was not found.") : MapRoom(record);
    }

    public async Task<IReadOnlyList<PublicRoomTypeDto>> GetPublicHotelRoomsAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw Validation("hotelId", "Hotel id is required.");
        var rooms = await _repository.GetPublicHotelRoomsAsync(hotelId, CurrentLanguageCode(), cancellationToken);
        return rooms.Select(MapRoom).ToList();
    }

    public async Task<IReadOnlyList<string>> GetPublicHotelAmenitiesAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw Validation("hotelId", "Hotel id is required.");
        return await _repository.GetPublicHotelAmenitiesAsync(hotelId, CurrentLanguageCode(), cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetPublicHotelPoliciesAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw Validation("hotelId", "Hotel id is required.");
        return await _repository.GetPublicHotelPoliciesAsync(hotelId, CurrentLanguageCode(), cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetPublicHotelGalleryAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw Validation("hotelId", "Hotel id is required.");
        return await _repository.GetPublicHotelGalleryAsync(hotelId, cancellationToken);
    }

    public async Task<PublicThemeDto> GetPublicThemeAsync(Guid? hotelId = null, CancellationToken cancellationToken = default)
    {
        PublicHotelDetailDto? hotel = null;
        if (hotelId.HasValue && hotelId.Value != Guid.Empty)
        {
            hotel = await GetPublicHotelAsync(hotelId.Value, cancellationToken);
        }

        return new PublicThemeDto
        {
            BannerImageUrl = hotel?.ImageUrls.FirstOrDefault(),
            LogoUrl = null,
            FaviconUrl = null
        };
    }

    public async Task<PublicSiteConfigDto> GetPublicSiteConfigAsync(CancellationToken cancellationToken = default)
    {
        var theme = await GetPublicThemeAsync(null, cancellationToken);
        return new PublicSiteConfigDto
        {
            DefaultLanguage = "en-IN",
            DefaultCurrency = "INR",
            SupportedLanguages = await GetPublicLanguagesAsync(cancellationToken),
            Theme = theme,
            Features = new PublicFeatureFlagsDto()
        };
    }

    public Task<IReadOnlyList<PublicLanguageDto>> GetPublicLanguagesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PublicLanguageDto>>(
        [
            new() { LanguageCode = "en-IN", DisplayName = "English (India)", IsDefault = true },
            new() { LanguageCode = "mr-IN", DisplayName = "Marathi", IsDefault = false }
        ]);

    public async Task<PublicReviewSummaryDto> GetPublicHotelReviewsAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw Validation("hotelId", "Hotel id is required.");
        var reviews = await _repository.GetApprovedPublicReviewsAsync(hotelId, 10, cancellationToken);
        return new PublicReviewSummaryDto
        {
            AverageRating = reviews.Count == 0 ? 0 : (decimal)Math.Round(reviews.Average(x => x.Rating), 1),
            TotalReviews = reviews.Count,
            RecentReviews = reviews.Select(MapPublicReview).ToList()
        };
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
        var roomLines = NormalizeRoomLines(request);
        var totals = RoomLineTotals(roomLines);
        ValidateStay(request.HotelId, request.CheckInDate, request.CheckoutDate, totals.Adults, totals.Children, totals.Rooms);
        ValidateRoomLines(roomLines, request.RoomLines.Count > 0);

        try
        {
            var quote = await _quoteService.QuoteAsync(new BookingQuoteRequest
            {
                HotelId = request.HotelId,
                RoomTypeId = roomLines[0].RoomTypeId,
                RatePlanId = roomLines[0].RatePlanId,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                Adults = totals.Adults,
                Children = totals.Children,
                Rooms = totals.Rooms,
                ExtraBeds = totals.ExtraBeds,
                PromoCode = Normalize(request.PromoCode),
                AvailabilityOptionId = roomLines.Count == 1 ? Normalize(roomLines[0].AvailabilityOptionId) : Normalize(request.AvailabilityOptionId),
                RoomLines = roomLines.Count > 1 ? ToQuoteRoomLines(roomLines) : []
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
        var requestedRoomLines = NormalizeRoomLines(request);
        var requestedTotals = RoomLineTotals(requestedRoomLines);
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        async Task<CustomerBookingResponse> ExecuteAsync()
        {
            var paymentOption = Normalize(request.PaymentOption) ?? "PayAtHotel";
            if (!SupportedPaymentOptions.Contains(paymentOption))
            {
                throw Validation("paymentOption", "Payment option must be PayNow or PayAtHotel.");
            }

            if (paymentOption.Equals("PayAtHotel", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var line in requestedRoomLines)
                {
                    if (!await _repository.IsPayAtHotelAllowedAsync(request.HotelId, line.RatePlanId, cancellationToken))
                    {
                        throw new CustomerApiConflictException("Pay-at-hotel is not available for one or more selected rate plans.");
                    }
                }
            }

            var publicHotel = await _repository.GetPublicHotelAsync(request.HotelId, cancellationToken)
                ?? throw new CustomerApiNotFoundException("Hotel was not found.");
            var roomTypeNames = new Dictionary<Guid, string>();
            foreach (var roomTypeId in requestedRoomLines.Select(x => x.RoomTypeId).Distinct())
            {
                var room = await _repository.GetPublicRoomTypeAsync(request.HotelId, roomTypeId, cancellationToken)
                    ?? throw new CustomerApiNotFoundException("Room type was not found.");
                roomTypeNames[roomTypeId] = room.RoomTypeName;
            }
            var primaryRoomTypeName = RoomTypeLabel(requestedRoomLines.Select(x => x.RoomTypeId), roomTypeNames);

            var quote = await QuoteAsync(new CustomerBookingQuoteRequest
            {
                HotelId = request.HotelId,
                RoomTypeId = requestedRoomLines[0].RoomTypeId,
                RatePlanId = requestedRoomLines[0].RatePlanId,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                Adults = requestedTotals.Adults,
                Children = requestedTotals.Children,
                Rooms = requestedTotals.Rooms,
                ExtraBeds = requestedTotals.ExtraBeds,
                PromoCode = request.PromoCode,
                AvailabilityOptionId = request.AvailabilityOptionId,
                RoomLines = request.RoomLines.Count > 0 ? requestedRoomLines.ToList() : []
            }, cancellationToken);
            EnsureQuoteTokenCurrent(request, requestedRoomLines, quote);

            var bookingSourceId = await _repository.GetPublicBookingSourceIdAsync(cancellationToken)
                ?? throw new CustomerApiConflictException("Public online booking source is not configured.");
            var customerTypeId = await _repository.GetDefaultCustomerTypeIdAsync(cancellationToken) ?? 1;
            var guestTypeId = await _repository.GetDefaultGuestTypeIdAsync(cancellationToken) ?? 1;

            var reservation = BuildReservationRequest(request, requestedRoomLines, requestedTotals, quote, scope, bookingSourceId, customerTypeId, guestTypeId, paymentOption);

            try
            {
                var created = await _reservationService.CreateAsync(reservation, actorUserId, cancellationToken);
                var response = MapCreated(created, publicHotel.HotelName, roomTypeNames);
                if (paymentOption.Equals("PayNow", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        response.PaymentSession = MapPaymentSession(await _paymentGatewayService.CreatePaymentSessionForBookingAsync(
                            MapCreatedBooking(created, publicHotel.HotelName, primaryRoomTypeName, request),
                            new CreateCustomerPaymentSessionRequest
                            {
                                PaymentPurpose = "BookingPayment",
                                ProviderCode = Normalize(request.GatewayProviderCode),
                                IdempotencyKey = Normalize(request.IdempotencyKey)
                            },
                            actorUserId,
                            cancellationToken));
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Customer booking {BookingId} was created but payment session creation failed", created.BookingId);
                        response.Message = "Booking hold was created, but payment could not be started. Please retry payment from the confirmation page.";
                    }
                }
                else
                {
                    try
                    {
                        await PublishBookingNotificationAsync(created, request, publicHotel.HotelName, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Customer booking {BookingId} was created but confirmation notification failed", created.BookingId);
                    }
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

        return await RunIdempotentAsync(
            BuildCustomerIdempotencyScope(actorUserId, "booking-create"),
            request.IdempotencyKey,
            request.HotelId,
            request,
            ExecuteAsync,
            cancellationToken);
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
        var booking = await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        if (!CancellableStatuses.Contains(booking.BookingStatus))
        {
            return DeniedCancellationQuote(booking, "Booking status does not allow cancellation.");
        }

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
            if (IsCancellationPolicyDenial(ex))
            {
                return DeniedCancellationQuote(booking, ex.Message);
            }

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

    public async Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var booking = await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        RejectForbiddenCancelFields(request);
        EnsureCustomerCancellationAllowed(booking.BookingStatus);

        async Task<CustomerBookingDetailDto> ExecuteAsync()
        {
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

        return await RunIdempotentAsync(
            BuildCustomerIdempotencyScope(actorUserId, $"booking-{bookingId:N}-cancel"),
            request.IdempotencyKey,
            booking.HotelId,
            new { BookingId = bookingId, Request = request },
            ExecuteAsync,
            cancellationToken);
    }

    private static CustomerCancellationQuoteDto DeniedCancellationQuote(CustomerOwnedBookingRecord booking, string reason) => new()
    {
        BookingId = booking.BookingId,
        BookingNumber = booking.BookingNumber,
        BookingStatus = booking.BookingStatus,
        PaymentStatus = booking.PaymentStatus,
        GrandTotalAmount = booking.GrandTotalAmount,
        PaidAmount = booking.PaidAmount,
        CancellationCharge = 0m,
        RefundDueAmount = 0m,
        BalanceToCollect = booking.BalanceAmount,
        CancellationAllowed = false,
        DenialReason = reason,
        RowVersion = booking.RowVersion.Length == 0 ? string.Empty : Convert.ToBase64String(booking.RowVersion)
    };

    private static bool IsCancellationPolicyDenial(BookingLifecycleValidationException ex) =>
        ex.Errors.ContainsKey("bookingStatus") || ex.Errors.ContainsKey("policy");

    private static void EnsureCustomerCancellationAllowed(string bookingStatus)
    {
        if (!CancellableStatuses.Contains(bookingStatus))
        {
            throw new CustomerApiConflictException(
                "This booking cannot be cancelled in its current status.",
                new Dictionary<string, string[]>
                {
                    ["bookingStatus"] = ["Booking status does not allow cancellation."]
                });
        }
    }

    public async Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var booking = await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);

        async Task<CustomerPaymentSessionDto> ExecuteAsync()
        {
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

        return await RunIdempotentAsync(
            BuildCustomerIdempotencyScope(actorUserId, $"booking-{bookingId:N}-payment-session"),
            request.IdempotencyKey,
            booking.HotelId,
            new { BookingId = bookingId, Request = request },
            ExecuteAsync,
            cancellationToken);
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

        var session = await _paymentGatewayService.ConfirmCustomerPaymentAsync(
            paymentSessionId,
            request.ProviderOrderId,
            request.ProviderPaymentId,
            request.ProviderSignature,
            actorUserId,
            OwnsBookingAsync,
            cancellationToken);

        try
        {
            await _notificationPublisher.PublishAsync(new NotificationEventPayload
            {
                EventCode = "CustomerPaymentConfirmed",
                Channel = "Email",
                RelatedEntityType = "Booking",
                RelatedEntityId = bookingId,
                ActorId = actorUserId,
                Subject = "Payment confirmed",
                Body = "Your payment was verified successfully."
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Payment confirmation notification failed for booking {BookingId}.", bookingId);
        }

        return MapPaymentSession(session);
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

    public async Task<CustomerReviewDto> SubmitReviewAsync(Guid bookingId, CustomerReviewSubmitRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var booking = await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        var errors = new Dictionary<string, string[]>();
        if (request.Rating is < 1 or > 5) errors["rating"] = ["Rating must be between 1 and 5."];
        if (!string.IsNullOrWhiteSpace(request.Title) && request.Title.Length > 160) errors["title"] = ["Title must be 160 characters or less."];
        if (!string.IsNullOrWhiteSpace(request.Comment) && request.Comment.Length > 2000) errors["comment"] = ["Comment must be 2000 characters or less."];
        if (errors.Count > 0) throw new CustomerApiValidationException("Review request is invalid.", errors);

        if (booking.CheckoutDate >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new CustomerApiConflictException("Reviews can be submitted after checkout.");
        }

        async Task<CustomerReviewDto> ExecuteAsync()
        {
            var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
            if (await _repository.GetReviewForBookingAsync(bookingId, scope, cancellationToken) is not null)
            {
                throw new CustomerApiConflictException("A review has already been submitted for this booking.");
            }

            var record = await _repository.SubmitReviewAsync(new CustomerReviewCommand
            {
                BookingId = bookingId,
                ActorUserId = actorUserId,
                Rating = request.Rating,
                Title = Normalize(request.Title),
                Comment = Normalize(request.Comment)
            }, scope, cancellationToken);
            return MapCustomerReview(record);
        }

        return await RunIdempotentAsync(
            BuildCustomerIdempotencyScope(actorUserId, $"booking-{bookingId:N}-review"),
            request.IdempotencyKey,
            booking.HotelId,
            new { BookingId = bookingId, Request = request },
            ExecuteAsync,
            cancellationToken);
    }

    public async Task<CustomerReviewDto> GetReviewAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        await EnsureOwnedAsync(bookingId, actorUserId, cancellationToken);
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var record = await _repository.GetReviewForBookingAsync(bookingId, scope, cancellationToken);
        return record is null ? throw new CustomerApiNotFoundException("Review was not found.") : MapCustomerReview(record);
    }

    public Task<MobileAppConfigDto> GetMobileAppConfigAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new MobileAppConfigDto
        {
            MinimumAppVersion = "1.0.0",
            SupportedLanguages = ["en-IN", "mr-IN"],
            DefaultLanguage = "en-IN",
            DefaultCurrency = "INR",
            Features = new MobileFeatureFlagsDto(),
            MaintenanceMode = false
        });

    public async Task<MobileDeviceRegistrationResponse> RegisterMobileDeviceAsync(MobileDeviceRegistrationRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.DeviceToken)) errors["deviceToken"] = ["Device token is required."];
        if (string.IsNullOrWhiteSpace(request.Platform)) errors["platform"] = ["Platform is required."];
        if (errors.Count > 0) throw new CustomerApiValidationException("Device registration request is invalid.", errors);

        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var record = await _repository.UpsertMobileDeviceAsync(new MobileDeviceRegistrationCommand
        {
            UserId = actorUserId,
            DeviceId = Normalize(request.DeviceId),
            DeviceToken = request.DeviceToken.Trim(),
            Platform = request.Platform.Trim(),
            PushProvider = Normalize(request.PushProvider),
            DeviceName = Normalize(request.DeviceName),
            AppVersion = Normalize(request.AppVersion),
            OsVersion = Normalize(request.OsVersion)
        }, scope, cancellationToken);

        return new MobileDeviceRegistrationResponse
        {
            DeviceRegistrationId = record.DeviceRegistrationId,
            DeviceToken = record.DeviceToken,
            Platform = record.Platform,
            IsActive = record.IsActive,
            LastSeenOnUtc = record.LastSeenOnUtc
        };
    }

    public async Task UnregisterMobileDeviceAsync(MobileDeviceUnregisterRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.DeviceId) && string.IsNullOrWhiteSpace(request.DeviceToken))
        {
            throw Validation("device", "Device id or device token is required.");
        }

        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        await _repository.UnregisterMobileDeviceAsync(new MobileDeviceUnregisterCommand
        {
            UserId = actorUserId,
            DeviceId = Normalize(request.DeviceId),
            DeviceToken = Normalize(request.DeviceToken)
        }, scope, cancellationToken);
    }

    public async Task<CustomerPagedResult<CustomerNotificationDto>> ListNotificationsAsync(MobileNotificationsQuery query, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var result = await _repository.ListNotificationsAsync(new CustomerNotificationCriteria
        {
            UnreadOnly = query.UnreadOnly,
            Page = query.Page,
            PageSize = query.PageSize
        }, scope, cancellationToken);

        return new CustomerPagedResult<CustomerNotificationDto>
        {
            Items = result.Items.Select(MapNotification).ToList(),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
    }

    public async Task<MobileNotificationReadResponse> MarkNotificationReadAsync(Guid notificationId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (notificationId == Guid.Empty) throw Validation("notificationId", "Notification id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var record = await _repository.MarkNotificationReadAsync(notificationId, scope, cancellationToken);
        if (record is null) throw new CustomerApiNotFoundException("Notification was not found.");
        return new MobileNotificationReadResponse
        {
            NotificationId = record.NotificationId,
            IsRead = true,
            ReadOnUtc = record.ReadOnUtc ?? DateTime.UtcNow
        };
    }

    private async Task<T> RunIdempotentAsync<T>(
        string scope,
        string? idempotencyKey,
        Guid? hotelId,
        object request,
        Func<Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var normalizedKey = NormalizeIdempotencyKey(idempotencyKey);
        if (normalizedKey is null || _idempotencyRepository is null)
        {
            return await operation();
        }

        var requestHash = ComputeRequestHash(scope, request);
        var record = await _idempotencyRepository.TryCreateIdempotencyRecordAsync(new IdempotencyRecord
        {
            Scope = scope,
            IdempotencyKey = normalizedKey,
            HotelId = hotelId,
            RequestHash = requestHash,
            LockedUntilUtc = DateTime.UtcNow.AddMinutes(IdempotencyLockMinutes)
        }, cancellationToken);

        if (record is null)
        {
            record = await _idempotencyRepository.GetIdempotencyRecordAsync(scope, normalizedKey, cancellationToken);
        }

        if (record is null)
        {
            throw new CustomerApiConflictException("Idempotency record could not be created.");
        }

        ValidateIdempotencyRecord(record, requestHash);
        if (!record.WasCreated)
        {
            return ReplayIdempotentResponse<T>(record);
        }

        try
        {
            var response = await operation();
            await CompleteIdempotencyRecordAsync(scope, normalizedKey, response, cancellationToken);
            return response;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            await FailIdempotencyRecordAsync(scope, normalizedKey, ex, cancellationToken);
            throw;
        }
    }

    private async Task CompleteIdempotencyRecordAsync<T>(string scope, string idempotencyKey, T response, CancellationToken cancellationToken)
    {
        try
        {
            await _idempotencyRepository!.CompleteIdempotencyRecordAsync(
                scope,
                idempotencyKey,
                JsonSerializer.Serialize(response, IdempotencyJsonOptions),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Customer idempotency record {Scope}/{IdempotencyKey} could not be completed", scope, idempotencyKey);
        }
    }

    private async Task FailIdempotencyRecordAsync(string scope, string idempotencyKey, Exception exception, CancellationToken cancellationToken)
    {
        try
        {
            var response = JsonSerializer.Serialize(new
            {
                success = false,
                message = exception.Message,
                exceptionType = exception.GetType().Name
            }, IdempotencyJsonOptions);

            await _idempotencyRepository!.FailIdempotencyRecordAsync(scope, idempotencyKey, response, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Customer idempotency record {Scope}/{IdempotencyKey} could not be failed", scope, idempotencyKey);
        }
    }

    private static void ValidateIdempotencyRecord(IdempotencyRecord record, string requestHash)
    {
        if (!string.IsNullOrWhiteSpace(record.RequestHash) &&
            !string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal))
        {
            throw new CustomerApiConflictException("Idempotency key was reused with a different request.");
        }
    }

    private static T ReplayIdempotentResponse<T>(IdempotencyRecord record)
    {
        if (record.Status.Equals("Succeeded", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(record.ResponseJson))
        {
            var response = JsonSerializer.Deserialize<T>(record.ResponseJson, IdempotencyJsonOptions);
            return response is null
                ? throw new CustomerApiConflictException("Idempotent replay response was unavailable.")
                : response;
        }

        if (record.Status.Equals("Processing", StringComparison.OrdinalIgnoreCase))
        {
            throw new CustomerApiConflictException("Idempotency key is already processing.");
        }

        if (record.Status.Equals("Failed", StringComparison.OrdinalIgnoreCase))
        {
            throw new CustomerApiConflictException("Previous request for this idempotency key failed. Use a new key to retry.");
        }

        throw new CustomerApiConflictException("Idempotency key cannot be replayed.");
    }

    private static string? NormalizeIdempotencyKey(string? value)
    {
        var key = Normalize(value);
        if (key is null)
        {
            return null;
        }

        if (key.Length > 200 || key.Any(char.IsControl))
        {
            throw Validation("idempotencyKey", "Idempotency key must be 200 printable characters or less.");
        }

        return key;
    }

    private static string ComputeRequestHash(string scope, object request)
    {
        var payload = JsonSerializer.Serialize(new { Scope = scope, Request = request }, IdempotencyJsonOptions);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }

    private static string BuildCustomerIdempotencyScope(Guid actorUserId, string operation) =>
        $"customer:{actorUserId:N}:{operation}";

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
        var roomLines = NormalizeRoomLines(request);
        var totals = RoomLineTotals(roomLines);
        ValidateStay(request.HotelId, request.CheckInDate, request.CheckoutDate, totals.Adults, totals.Children, totals.Rooms);
        var errors = new Dictionary<string, string[]>();
        AddRoomLineValidationErrors(roomLines, request.RoomLines.Count > 0, errors);
        if (request.Infants < 0) errors["infants"] = ["Infants cannot be negative."];
        if (string.IsNullOrWhiteSpace(request.Guest.FirstName)) errors["guest.firstName"] = ["Guest first name is required."];
        if (string.IsNullOrWhiteSpace(request.Guest.MobileNumber)) errors["guest.mobileNumber"] = ["Guest mobile number is required."];
        if (string.IsNullOrWhiteSpace(request.QuoteToken) &&
            roomLines.All(line => string.IsNullOrWhiteSpace(line.QuoteToken)))
        {
            errors["quoteToken"] = ["Quote token is required."];
        }
        if (!request.TermsAccepted)
        {
            errors["termsAccepted"] = ["Terms must be accepted before booking."];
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

    private static IReadOnlyList<CustomerBookingRoomLineInputDto> NormalizeRoomLines(CustomerBookingQuoteRequest request)
    {
        if (request.RoomLines.Count == 0)
        {
            return
            [
                new CustomerBookingRoomLineInputDto
                {
                    LineNumber = 1,
                    RoomTypeId = request.RoomTypeId,
                    RatePlanId = request.RatePlanId,
                    Rooms = request.Rooms,
                    NumberOfRooms = request.Rooms,
                    Adults = request.Adults,
                    Children = request.Children,
                    ExtraBeds = request.ExtraBeds,
                    AvailabilityOptionId = request.AvailabilityOptionId
                }
            ];
        }

        return request.RoomLines.Select(NormalizeRoomLine).ToList();
    }

    private static IReadOnlyList<CustomerBookingRoomLineInputDto> NormalizeRoomLines(CustomerBookingCreateRequest request)
    {
        if (request.RoomLines.Count == 0)
        {
            return
            [
                new CustomerBookingRoomLineInputDto
                {
                    LineNumber = 1,
                    RoomTypeId = request.RoomTypeId,
                    RatePlanId = request.RatePlanId,
                    Rooms = request.Rooms,
                    NumberOfRooms = request.Rooms,
                    Adults = request.Adults,
                    Children = request.Children,
                    ExtraBeds = request.ExtraBeds,
                    AvailabilityOptionId = request.AvailabilityOptionId,
                    QuoteToken = request.QuoteToken
                }
            ];
        }

        return request.RoomLines.Select(NormalizeRoomLine).ToList();
    }

    private static CustomerBookingRoomLineInputDto NormalizeRoomLine(CustomerBookingRoomLineInputDto line, int index) => new()
    {
        LineNumber = line.LineNumber <= 0 ? index + 1 : line.LineNumber,
        RoomTypeId = line.RoomTypeId,
        RatePlanId = line.RatePlanId,
        Rooms = line.NumberOfRooms > 0 ? line.NumberOfRooms : line.Rooms,
        NumberOfRooms = line.NumberOfRooms > 0 ? line.NumberOfRooms : line.Rooms,
        Adults = line.Adults,
        Children = line.Children,
        ExtraBeds = line.ExtraBeds,
        AvailabilityOptionId = Normalize(line.AvailabilityOptionId),
        QuoteToken = Normalize(line.QuoteToken)
    };

    private static CustomerBookingRoomLineTotals RoomLineTotals(IReadOnlyList<CustomerBookingRoomLineInputDto> roomLines) => new(
        roomLines.Sum(line => Math.Max(0, line.Adults)),
        roomLines.Sum(line => Math.Max(0, line.Children)),
        roomLines.Sum(line => Math.Max(0, line.Rooms)),
        roomLines.Sum(line => Math.Max(0, line.ExtraBeds)));

    private static void ValidateRoomLines(IReadOnlyList<CustomerBookingRoomLineInputDto> roomLines, bool explicitRoomLines)
    {
        var errors = new Dictionary<string, string[]>();
        AddRoomLineValidationErrors(roomLines, explicitRoomLines, errors);
        if (errors.Count > 0) throw new CustomerApiValidationException("Request is invalid.", errors);
    }

    private static void AddRoomLineValidationErrors(
        IReadOnlyList<CustomerBookingRoomLineInputDto> roomLines,
        bool explicitRoomLines,
        Dictionary<string, string[]> errors)
    {
        for (var index = 0; index < roomLines.Count; index++)
        {
            var line = roomLines[index];
            var prefix = explicitRoomLines ? $"roomLines[{index}]" : string.Empty;
            if (line.RoomTypeId == Guid.Empty) errors[Field(prefix, "roomTypeId")] = ["Room type is required."];
            if (line.RatePlanId == Guid.Empty) errors[Field(prefix, "ratePlanId")] = ["Rate plan is required."];
            if (line.Rooms <= 0) errors[Field(prefix, "rooms")] = ["Rooms must be greater than zero."];
            if (line.Adults <= 0) errors[Field(prefix, "adults")] = ["Adults must be greater than zero."];
            if (line.Children < 0) errors[Field(prefix, "children")] = ["Children cannot be negative."];
            if (line.ExtraBeds < 0) errors[Field(prefix, "extraBeds")] = ["Extra beds cannot be negative."];
        }
    }

    private static string Field(string prefix, string name) =>
        string.IsNullOrWhiteSpace(prefix) ? name : $"{prefix}.{name}";

    private static List<BookingQuoteRoomLineRequest> ToQuoteRoomLines(IReadOnlyList<CustomerBookingRoomLineInputDto> roomLines) =>
        roomLines.Select(line => new BookingQuoteRoomLineRequest
        {
            LineNumber = line.LineNumber,
            RoomTypeId = line.RoomTypeId,
            RatePlanId = line.RatePlanId,
            Rooms = line.Rooms,
            NumberOfRooms = line.Rooms,
            Adults = line.Adults,
            Children = line.Children,
            ExtraBeds = line.ExtraBeds,
            AvailabilityOptionId = line.AvailabilityOptionId
        }).ToList();

    private static void RejectForbiddenCancelFields(CustomerCancelBookingRequest request)
    {
        if (request.AdditionalData is null)
        {
            return;
        }

        var forbidden = request.AdditionalData.Keys.Where(CancelForbiddenFields.Contains).ToArray();
        if (forbidden.Length == 0)
        {
            return;
        }

        throw new CustomerApiValidationException("Cancellation request is invalid.", new Dictionary<string, string[]>
        {
            ["request"] = [$"Customer cancellation request cannot set admin/internal fields: {string.Join(", ", forbidden)}."]
        });
    }

    private static void EnsureQuoteTokenCurrent(
        CustomerBookingCreateRequest request,
        IReadOnlyList<CustomerBookingRoomLineInputDto> roomLines,
        CustomerAvailabilityOptionDto quote)
    {
        var submittedQuoteToken = Normalize(request.QuoteToken);
        if (submittedQuoteToken is not null)
        {
            EnsureQuoteTokenMatches(submittedQuoteToken, roomLines, quote);
            return;
        }

        var lineTokens = roomLines
            .Select(line => Normalize(line.QuoteToken))
            .Where(token => token is not null)
            .Select(token => token!)
            .ToList();
        if (lineTokens.Count == 0) return;

        if (roomLines.Count == 1)
        {
            EnsureQuoteTokenMatches(lineTokens[0], roomLines, quote);
            return;
        }

        foreach (var token in lineTokens)
        {
            if (!quote.QuoteId.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                ThrowStaleQuote();
            }
        }
    }

    private static void EnsureQuoteTokenMatches(
        string token,
        IReadOnlyList<CustomerBookingRoomLineInputDto> roomLines,
        CustomerAvailabilityOptionDto quote)
    {
        var matchesCurrentQuote =
            string.Equals(token, quote.QuoteId, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(token, quote.OptionId, StringComparison.OrdinalIgnoreCase) ||
            (roomLines.Count > 1 && quote.QuoteId.Contains(token, StringComparison.OrdinalIgnoreCase));

        if (!matchesCurrentQuote)
        {
            ThrowStaleQuote();
        }
    }

    private static void ThrowStaleQuote()
    {
        throw new CustomerApiConflictException(
            "This quote is no longer valid. Please refresh the price.",
            new Dictionary<string, string[]>
            {
                ["quoteToken"] = ["Quote token does not match the latest price quote."]
            });
    }

    private static NewReservationRequest BuildReservationRequest(
        CustomerBookingCreateRequest request,
        IReadOnlyList<CustomerBookingRoomLineInputDto> roomLines,
        CustomerBookingRoomLineTotals totals,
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
            RoomTypeId = roomLines[0].RoomTypeId,
            RatePlanId = roomLines[0].RatePlanId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            Adults = totals.Adults,
            Children = totals.Children,
            Infants = request.Infants,
            Rooms = totals.Rooms,
            TotalRooms = totals.Rooms,
            ExtraBeds = totals.ExtraBeds,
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
            RoomLines = roomLines.Select(line => new NewReservationRoomLineInput
            {
                LineNumber = line.LineNumber,
                RoomTypeId = line.RoomTypeId,
                RatePlanId = line.RatePlanId,
                NumberOfRooms = line.Rooms,
                Adults = line.Adults,
                Children = line.Children,
                ExtraBedRequired = line.ExtraBeds > 0,
                ExtraBedCount = line.ExtraBeds
            }).ToList(),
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
        Slug = ValueOrDefault(record.Slug, StableSlug(record.HotelName)),
        HotelName = record.HotelName,
        Description = record.Description,
        LanguageCode = ValueOrDefault(record.LanguageCode, "en-IN"),
        TranslationFallbackUsed = record.TranslationFallbackUsed,
        SeoTitle = ValueOrDefault(record.SeoTitle, record.HotelName),
        SeoDescription = ValueOrDefault(record.SeoDescription, record.Description),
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
        Slug = ValueOrDefault(record.Slug, StableSlug(record.HotelName)),
        HotelName = record.HotelName,
        Description = record.Description,
        LanguageCode = ValueOrDefault(record.LanguageCode, "en-IN"),
        TranslationFallbackUsed = record.TranslationFallbackUsed,
        SeoTitle = ValueOrDefault(record.SeoTitle, record.HotelName),
        SeoDescription = ValueOrDefault(record.SeoDescription, record.Description),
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
        Slug = ValueOrDefault(record.Slug, StableSlug(record.RoomTypeName)),
        RoomTypeName = record.RoomTypeName,
        Description = record.Description,
        LanguageCode = ValueOrDefault(record.LanguageCode, "en-IN"),
        TranslationFallbackUsed = record.TranslationFallbackUsed,
        SeoTitle = ValueOrDefault(record.SeoTitle, record.RoomTypeName),
        SeoDescription = ValueOrDefault(record.SeoDescription, record.Description),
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

    private static PublicReviewDto MapPublicReview(PublicReviewRecord record) => new()
    {
        ReviewId = record.ReviewId,
        HotelId = record.HotelId,
        ReviewerName = string.IsNullOrWhiteSpace(record.ReviewerName) ? "Guest" : record.ReviewerName,
        Rating = record.Rating,
        Title = record.Title,
        Comment = record.Comment,
        SubmittedOnUtc = record.SubmittedOnUtc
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
        },
        RoomLines = quote.RoomLines.Select(MapQuoteRoomLine).ToList()
    };

    private static CustomerAvailabilityRoomLineDto MapQuoteRoomLine(BookingQuoteRoomLineResponse line) => new()
    {
        LineNumber = line.LineNumber,
        RoomTypeId = line.RoomTypeId,
        RatePlanId = line.RatePlanId,
        Rooms = line.Rooms == 0 ? line.NumberOfRooms : line.Rooms,
        Adults = line.Adults,
        Children = line.Children,
        ExtraBeds = line.ExtraBeds,
        CurrencyCode = line.CurrencyCode,
        RoomCharges = line.RoomCharges,
        DiscountAmount = line.DiscountAmount,
        TaxAmount = line.TaxAmount,
        LineTotalAmount = line.LineTotalAmount,
        CancellationPolicy = line.CancellationPolicy is null ? null : MapPolicy(line.CancellationPolicy),
        NoShowPolicy = line.NoShowPolicy is null ? null : MapPolicy(line.NoShowPolicy)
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

    private static CustomerBookingResponse MapCreated(
        NewReservationResponse response,
        string hotelName,
        IReadOnlyDictionary<Guid, string> roomTypeNames) => new()
    {
        BookingId = response.BookingId,
        BookingNumber = response.BookingNumber,
        HotelId = response.HotelId,
        HotelName = hotelName,
        RoomTypeId = response.RoomLines.FirstOrDefault()?.RoomTypeId,
        RoomTypeName = RoomTypeLabel(response.RoomLines.Select(x => x.RoomTypeId), roomTypeNames),
        BookingStatus = response.BookingStatus,
        PaymentStatus = response.PaymentStatus,
        CheckInDate = response.CheckInDate,
        CheckoutDate = response.CheckoutDate,
        Nights = response.Nights,
        Rooms = response.RoomLines.Sum(x => x.Rooms == 0 ? x.NumberOfRooms : x.Rooms),
        Guests = ResponseGuestCount(response),
        CurrencyCode = response.CurrencyCode,
        GrandTotalAmount = response.GrandTotalAmount,
        PaidAmount = response.PaidAmount,
        BalanceAmount = response.BalanceAmount,
        RoomLines = response.RoomLines.Select(x => new CustomerBookingRoomDto
        {
            RoomTypeId = x.RoomTypeId,
            RoomTypeName = RoomTypeName(x.RoomTypeId, roomTypeNames),
            RatePlanId = x.RatePlanId,
            Rooms = x.Rooms == 0 ? x.NumberOfRooms : x.Rooms,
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
        Guests = ResponseGuestCount(response),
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

    private static int ResponseGuestCount(NewReservationResponse response)
    {
        var roomLineGuests = response.RoomLines.Sum(x => Math.Max(0, x.Adults) + Math.Max(0, x.Children));
        return roomLineGuests > 0 ? roomLineGuests : response.Guests.Count;
    }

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

    private static CustomerReviewDto MapCustomerReview(CustomerReviewRecord record) => new()
    {
        ReviewId = record.ReviewId,
        BookingId = record.BookingId,
        HotelId = record.HotelId,
        Rating = record.Rating,
        Title = record.Title,
        Comment = record.Comment,
        Status = record.Status,
        SubmittedOnUtc = record.SubmittedOnUtc
    };

    private static CustomerNotificationDto MapNotification(CustomerNotificationRecord record) => new()
    {
        NotificationId = record.NotificationId,
        EventCode = record.EventCode,
        Title = record.Title,
        Body = record.Body,
        Channel = record.Channel,
        IsRead = record.IsRead,
        CreatedOnUtc = record.CreatedOnUtc,
        ReadOnUtc = record.ReadOnUtc,
        RelatedEntityType = record.RelatedEntityType,
        RelatedEntityId = record.RelatedEntityId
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

    private static string RoomTypeLabel(IEnumerable<Guid> roomTypeIds, IReadOnlyDictionary<Guid, string> roomTypeNames)
    {
        var names = roomTypeIds
            .Select(roomTypeId => RoomTypeName(roomTypeId, roomTypeNames))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return names.Count switch
        {
            0 => "Room",
            1 => names[0],
            _ => $"{names[0]} + {names.Count - 1} more"
        };
    }

    private static string RoomTypeName(Guid roomTypeId, IReadOnlyDictionary<Guid, string> roomTypeNames) =>
        roomTypeNames.TryGetValue(roomTypeId, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : "Room";

    private readonly record struct CustomerBookingRoomLineTotals(int Adults, int Children, int Rooms, int ExtraBeds);

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string ValueOrDefault(string? value, string? fallback) =>
        !string.IsNullOrWhiteSpace(value) ? value.Trim() : fallback?.Trim() ?? string.Empty;

    private static string StableSlug(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var builder = new StringBuilder(value.Length);
        var lastWasSeparator = false;
        foreach (var character in value.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                lastWasSeparator = false;
                continue;
            }

            if (!lastWasSeparator && builder.Length > 0)
            {
                builder.Append('-');
                lastWasSeparator = true;
            }
        }

        return builder.ToString().Trim('-');
    }

    private static string CurrentLanguageCode() =>
        LocalizationService.NormalizeLanguageCode(System.Globalization.CultureInfo.CurrentUICulture.Name);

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
