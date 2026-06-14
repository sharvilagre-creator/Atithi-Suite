using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Application.Services;

public interface IWalkInBookingService
{
    Task<WalkInQuoteResponse> QuoteAsync(WalkInQuoteRequest request, CancellationToken cancellationToken = default);
    Task<WalkInAvailabilityResponse> CheckAvailabilityAsync(WalkInAvailabilityRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WalkInGuestSearchResult>> SearchGuestsAsync(Guid? hotelId, string? mobileNumber, string? documentNumber, string? query, CancellationToken cancellationToken = default);
    Task<WalkInBookingResponse> SubmitAsync(WalkInBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
}

public sealed class WalkInBookingService : IWalkInBookingService
{
    private const int DefaultWalkInBookingSourceId = 5;
    private const int DefaultCustomerTypeId = 1;
    private const int DefaultGuestTypeId = 1;
    private const string QuoteTokenVersion = "v2";
    private const int QuoteTokenFieldCount = 20;
    private const int QuoteTokenIssuedIndex = 18;
    private const int QuoteTokenExpiresIndex = 19;
    private const string QuoteConflictMessage = "Booking request conflicts with the latest quote or hotel policy.";

    private static readonly HashSet<string> Actions = new(StringComparer.OrdinalIgnoreCase)
    {
        "SaveAsReservation",
        "ConfirmBooking",
        "ConfirmAndCheckIn",
    };

    private static readonly HashSet<string> PaymentOptions = new(StringComparer.OrdinalIgnoreCase)
    {
        "PayNow",
        "PayAtHotel",
        "NoPayment",
    };

    private static readonly HashSet<string> ReferenceRequiredModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Card",
        "UPI",
        "BankTransfer",
        "PaymentGateway",
    };

    private readonly IWalkInBookingRepository _repository;
    private readonly IBookingQuoteService _quoteService;
    private readonly INewReservationService _reservationService;
    private readonly ILogger<WalkInBookingService> _logger;
    private readonly IWalkInRoomHoldService _roomHolds;
    private readonly WalkInBookingOptions _options;
    private readonly TimeProvider _timeProvider;

    public WalkInBookingService(
        IWalkInBookingRepository repository,
        IBookingQuoteService quoteService,
        INewReservationService reservationService,
        ILogger<WalkInBookingService> logger,
        IOptions<WalkInBookingOptions>? options = null,
        IWalkInRoomHoldService? roomHolds = null,
        TimeProvider? timeProvider = null)
    {
        _repository = repository;
        _quoteService = quoteService;
        _reservationService = reservationService;
        _logger = logger;
        _options = options?.Value ?? new WalkInBookingOptions();
        _timeProvider = timeProvider ?? TimeProvider.System;
        _roomHolds = roomHolds ?? new InMemoryWalkInRoomHoldService(_timeProvider);
    }

    public async Task<WalkInQuoteResponse> QuoteAsync(WalkInQuoteRequest request, CancellationToken cancellationToken = default)
    {
        var requestedRoomLines = RequestedRoomLines(request);
        ValidateQuoteRequest(request, requestedRoomLines);
        var roomLines = NormalizeRoomLines(requestedRoomLines);
        var totals = Totals(roomLines);

        var quote = await QuoteCoreAsync(
            request.HotelId,
            request.CheckInDate,
            request.CheckoutDate,
            roomLines,
            totals,
            cancellationToken);

        var selectedRoomLines = roomLines.Where(line => line.RoomId != Guid.Empty).ToList();
        foreach (var roomLine in selectedRoomLines)
        {
            var existingHold = FindRoomHold(request.RoomHolds, request.RoomId, request.RoomHoldId, request.RoomHoldToken, roomLine.RoomId);
            await EnsureRoomIsAssignableAsync(
                request.HotelId,
                roomLine.RoomId,
                request.CheckInDate,
                request.CheckoutDate,
                roomLine.RoomTypeId,
                roomLine.RatePlanId,
                existingHold.HoldToken,
                cancellationToken);
        }

        var holds = new List<WalkInRoomHold>();
        var newlyCreatedHolds = new List<WalkInRoomHold>();
        try
        {
            foreach (var roomLine in selectedRoomLines)
            {
                var existingHold = FindRoomHold(request.RoomHolds, request.RoomId, request.RoomHoldId, request.RoomHoldToken, roomLine.RoomId);
                var hold = _roomHolds.CreateOrRefresh(new WalkInRoomHoldCommand
                {
                    HotelId = request.HotelId,
                    RoomId = roomLine.RoomId,
                    CheckInDate = request.CheckInDate,
                    CheckoutDate = request.CheckoutDate,
                    ExistingHoldId = existingHold.HoldId,
                    ExistingHoldToken = existingHold.HoldToken,
                    Duration = RoomHoldDuration()
                });

                holds.Add(hold);
                if (!existingHold.HoldId.HasValue || hold.HoldId != existingHold.HoldId.Value)
                {
                    newlyCreatedHolds.Add(hold);
                }
            }
        }
        catch
        {
            foreach (var hold in newlyCreatedHolds)
            {
                _roomHolds.Consume(hold.HoldId, hold.HoldToken);
            }

            throw;
        }

        var issuedOnUtc = _timeProvider.GetUtcNow();
        var expiresOnUtc = issuedOnUtc.Add(QuoteTokenDuration());
        return MapQuote(
            quote,
            CreateQuoteToken(request, quote, issuedOnUtc, expiresOnUtc),
            issuedOnUtc,
            expiresOnUtc,
            holds);
    }

    public async Task<WalkInAvailabilityResponse> CheckAvailabilityAsync(WalkInAvailabilityRequest request, CancellationToken cancellationToken = default)
    {
        ValidateAvailabilityRequest(request);

        var rooms = await LoadAssignableRoomsAsync(
            request.HotelId,
            request.CheckInDate,
            request.CheckoutDate,
            request.RoomTypeId,
            request.RatePlanId,
            request.RoomHoldToken,
            cancellationToken);

        if (rooms.Count == 0)
        {
            throw new WalkInBookingConflictException("No assignable clean vacant rooms are available for the selected stay.");
        }

        return new WalkInAvailabilityResponse
        {
            HotelId = request.HotelId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            Nights = Nights(request.CheckInDate, request.CheckoutDate),
            RoomTypeId = request.RoomTypeId,
            RatePlanId = request.RatePlanId,
            AvailableRooms = rooms
        };
    }

    public async Task<IReadOnlyList<WalkInGuestSearchResult>> SearchGuestsAsync(Guid? hotelId, string? mobileNumber, string? documentNumber, string? query, CancellationToken cancellationToken = default)
    {
        var normalizedMobile = Normalize(mobileNumber);
        var normalizedDocument = Normalize(documentNumber);
        var normalizedQuery = Normalize(query);
        if (normalizedMobile is null && normalizedDocument is null && normalizedQuery is null)
        {
            throw new WalkInBookingValidationException("Guest search request is invalid.", new Dictionary<string, string[]>
            {
                ["search"] = ["Search text, mobile number, or document number is required."]
            });
        }

        var rows = await _repository.SearchGuestsAsync(new WalkInGuestSearchCommand
        {
            HotelId = hotelId,
            MobileNumber = normalizedMobile,
            MobileDigits = DigitsOnly(normalizedMobile),
            DocumentNumber = normalizedDocument,
            Query = normalizedQuery,
            QueryDigits = DigitsOnly(normalizedQuery)
        }, cancellationToken);

        return rows.Select(MapGuestSearchResult).ToList();
    }

    public async Task<WalkInBookingResponse> SubmitAsync(WalkInBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var requestedRoomLines = RequestedRoomLines(request);
        ValidateSubmitRequest(request, requestedRoomLines);
        var roomLines = NormalizeRoomLines(requestedRoomLines);

        var action = NormalizeAction(request.Action);
        var totals = Totals(roomLines);
        var quote = await QuoteCoreAsync(
            request.HotelId,
            request.CheckInDate,
            request.CheckoutDate,
            roomLines,
            totals,
            cancellationToken);

        EnsureQuoteIsFresh(request.QuoteId, quote.QuoteId);
        EnsureQuoteTokenIsValid(request, quote);
        EnsureRoomHoldIsValid(request, roomLines);
        ValidatePayment(request.Payment, quote);

        IReadOnlyList<WalkInAssignableRoomDto> selectedRooms = [];
        if (action.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase))
        {
            selectedRooms = await EnsureSelectedRoomsAssignableAsync(request, roomLines, cancellationToken);
        }

        var reservation = await _reservationService.CreateAsync(BuildReservationRequest(request, quote, action, roomLines, totals), actorUserId, cancellationToken);
        ConsumeRoomHolds(request, roomLines);
        _logger.LogInformation(
            "Walk-in booking action {Action} completed for hotel {HotelId}, booking {BookingId}, rooms {RoomCount}",
            action,
            request.HotelId,
            reservation.BookingId,
            roomLines.Count);

        return new WalkInBookingResponse
        {
            BookingId = reservation.BookingId,
            BookingNumber = reservation.BookingNumber,
            HotelId = reservation.HotelId,
            CustomerId = reservation.CustomerId,
            GuestId = reservation.PrimaryGuestId ?? Guid.Empty,
            RoomId = roomLines.Count == 1 ? roomLines[0].RoomId : null,
            RoomNumber = selectedRooms.Count == 0 ? null : string.Join(", ", selectedRooms.Select(room => room.RoomNumber)),
            GuestName = GuestName(request.Guest),
            CheckInDate = reservation.CheckInDate,
            CheckoutDate = reservation.CheckoutDate,
            Nights = reservation.TotalNights,
            CurrencyCode = reservation.CurrencyCode,
            GrandTotal = reservation.GrandTotalAmount,
            PaidAmount = reservation.PaidAmount,
            BalanceAmount = reservation.BalanceAmount,
            PaymentStatus = reservation.PaymentStatus,
            BookingStatus = reservation.BookingStatus,
            ViewUrl = $"/admin/front-office/bookings/{reservation.BookingId}/view",
            Message = action.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase)
                ? "Walk-in check-in completed."
                : "Walk-in booking saved successfully."
        };
    }

    private async Task<IReadOnlyList<WalkInAssignableRoomDto>> LoadAssignableRoomsAsync(
        Guid hotelId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        Guid roomTypeId,
        Guid? ratePlanId,
        string? currentHoldToken,
        CancellationToken cancellationToken)
    {
        var rooms = await _repository.GetAssignableRoomsAsync(new WalkInAvailabilityCommand
        {
            HotelId = hotelId,
            CheckInDate = checkInDate,
            CheckoutDate = checkoutDate,
            RoomTypeId = roomTypeId,
            RatePlanId = ratePlanId
        }, cancellationToken);

        return rooms
            .Select(MapAssignableRoom)
            .Where(room => !_roomHolds.IsRoomHeldByAnother(new WalkInRoomHoldLookup
            {
                HotelId = hotelId,
                RoomId = room.RoomId,
                CheckInDate = checkInDate,
                CheckoutDate = checkoutDate,
                CurrentHoldToken = currentHoldToken
            }))
            .ToList();
    }

    private async Task EnsureRoomIsAssignableAsync(
        Guid hotelId,
        Guid roomId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        Guid roomTypeId,
        Guid? ratePlanId,
        string? currentHoldToken,
        CancellationToken cancellationToken)
    {
        var rooms = await LoadAssignableRoomsAsync(
            hotelId,
            checkInDate,
            checkoutDate,
            roomTypeId,
            ratePlanId,
            currentHoldToken,
            cancellationToken);

        if (rooms.Any(room => room.RoomId == roomId))
        {
            return;
        }

        throw new WalkInBookingConflictException(
            "Selected room is no longer available for the requested stay.",
            new Dictionary<string, string[]> { ["roomId"] = ["Refresh availability and select an available room."] });
    }

    private void EnsureRoomHoldIsValid(WalkInBookingRequest request, IReadOnlyList<WalkInBookingRoomLineInput> roomLines)
    {
        foreach (var roomLine in roomLines.Where(line => line.RoomId != Guid.Empty))
        {
            var hold = FindRoomHold(request.RoomHolds, request.RoomId, request.RoomHoldId, request.RoomHoldToken, roomLine.RoomId);
            _roomHolds.EnsureHoldIsValid(new WalkInRoomHoldValidationCommand
            {
                HotelId = request.HotelId,
                RoomId = roomLine.RoomId,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                HoldId = hold.HoldId,
                HoldToken = hold.HoldToken
            });
        }
    }

    private void ConsumeRoomHolds(WalkInBookingRequest request, IReadOnlyList<WalkInBookingRoomLineInput> roomLines)
    {
        var consumed = new HashSet<Guid>();
        foreach (var roomLine in roomLines.Where(line => line.RoomId != Guid.Empty))
        {
            var hold = FindRoomHold(request.RoomHolds, request.RoomId, request.RoomHoldId, request.RoomHoldToken, roomLine.RoomId);
            if (hold.HoldId.HasValue && consumed.Add(hold.HoldId.Value))
            {
                _roomHolds.Consume(hold.HoldId, hold.HoldToken);
            }
        }
    }

    private static (Guid? HoldId, string? HoldToken) FindRoomHold(
        IReadOnlyList<WalkInRoomHoldInput>? roomHolds,
        Guid? legacyRoomId,
        Guid? legacyHoldId,
        string? legacyHoldToken,
        Guid roomId)
    {
        var matchingHold = roomHolds?.FirstOrDefault(hold => hold.RoomId == roomId);
        if (matchingHold is not null)
        {
            return (matchingHold.HoldId, Normalize(matchingHold.HoldToken));
        }

        if (legacyRoomId.HasValue && legacyRoomId.Value == roomId)
        {
            return (legacyHoldId, Normalize(legacyHoldToken));
        }

        return (null, null);
    }

    private async Task<BookingQuoteResponse> QuoteCoreAsync(
        Guid hotelId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        IReadOnlyList<WalkInBookingRoomLineInput> roomLines,
        WalkInRoomLineTotals totals,
        CancellationToken cancellationToken)
    {
        var firstLine = roomLines[0];
        try
        {
            return await _quoteService.QuoteAsync(new BookingQuoteRequest
            {
                HotelId = hotelId,
                RoomTypeId = firstLine.RoomTypeId,
                RatePlanId = firstLine.RatePlanId,
                CheckInDate = checkInDate,
                CheckoutDate = checkoutDate,
                Adults = totals.Adults,
                Children = totals.Children,
                Rooms = totals.Rooms <= 0 ? 1 : totals.Rooms,
                ExtraBeds = totals.ExtraBedCount,
                RoomLines = roomLines.Count > 1 ? BuildQuoteRoomLineRequests(roomLines) : []
            }, cancellationToken);
        }
        catch (BookingQuoteValidationException ex)
        {
            throw new WalkInBookingValidationException(ex.Message, ex.Errors);
        }
        catch (BookingQuoteNotFoundException ex)
        {
            throw new WalkInBookingNotFoundException(ex.Message);
        }
    }

    private async Task<IReadOnlyList<WalkInAssignableRoomDto>> EnsureSelectedRoomsAssignableAsync(
        WalkInBookingRequest request,
        IReadOnlyList<WalkInBookingRoomLineInput> roomLines,
        CancellationToken cancellationToken)
    {
        var selectedRooms = new List<WalkInAssignableRoomDto>();
        foreach (var line in roomLines.Where(line => line.RoomId != Guid.Empty))
        {
            var hold = FindRoomHold(request.RoomHolds, request.RoomId, request.RoomHoldId, request.RoomHoldToken, line.RoomId);
            var rooms = await LoadAssignableRoomsAsync(
                request.HotelId,
                request.CheckInDate,
                request.CheckoutDate,
                line.RoomTypeId,
                line.RatePlanId,
                hold.HoldToken,
                cancellationToken);
            var availableRoom = rooms.FirstOrDefault(room => room.RoomId == line.RoomId);
            if (availableRoom is null)
            {
                throw new WalkInBookingConflictException(
                    "One or more selected rooms are no longer available for check-in.",
                    new Dictionary<string, string[]> { ["roomLines"] = ["Refresh availability and select available rooms."] });
            }

            selectedRooms.Add(availableRoom);
        }

        return selectedRooms;
    }

    private static NewReservationRequest BuildReservationRequest(
        WalkInBookingRequest request,
        BookingQuoteResponse quote,
        string action,
        IReadOnlyList<WalkInBookingRoomLineInput> roomLines,
        WalkInRoomLineTotals totals)
    {
        var paidAmount = request.Payment.PaymentAmount;
        var firstLine = roomLines[0];
        return new NewReservationRequest
        {
            HotelId = request.HotelId,
            QuoteId = Normalize(request.QuoteId) ?? quote.QuoteId,
            BookingType = "WalkIn",
            BookingSourceId = request.BookingSourceId <= 0 ? DefaultWalkInBookingSourceId : request.BookingSourceId,
            RoomTypeId = firstLine.RoomTypeId,
            RatePlanId = firstLine.RatePlanId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            ExpectedArrivalTime = request.CheckInTime,
            Adults = totals.Adults,
            Children = totals.Children,
            Infants = totals.Infants,
            Rooms = totals.Rooms,
            TotalRooms = totals.Rooms,
            ExtraBeds = totals.ExtraBedCount,
            CurrencyCode = quote.CurrencyCode,
            PaymentOption = Normalize(request.Payment.PaymentOption) ?? "PayAtHotel",
            SpecialRequest = Normalize(request.SpecialRequest),
            Remarks = Normalize(request.Guest.Remarks),
            BookingAction = action.Equals("SaveAsReservation", StringComparison.OrdinalIgnoreCase) ? "ConfirmBooking" : action,
            ConfirmBooking = true,
            AssignedRoomId = PrimaryRoomId(request.RoomId, roomLines),
            Customer = new NewReservationCustomerInput
            {
                CustomerId = request.Guest.CustomerId,
                CustomerTypeId = request.Guest.CustomerTypeId <= 0 ? DefaultCustomerTypeId : request.Guest.CustomerTypeId,
                FirstName = request.Guest.FirstName.Trim(),
                LastName = Normalize(request.Guest.LastName),
                MobileNumber = request.Guest.MobileNumber.Trim(),
                Phone = request.Guest.MobileNumber.Trim(),
                Email = Normalize(request.Guest.Email),
                BillingName = GuestName(request.Guest),
                BillingAddress = Normalize(request.Guest.AddressLine),
                IsVip = false
            },
            RoomLines = roomLines
                .Select((line, index) => new NewReservationRoomLineInput
                {
                    LineNumber = line.LineNumber <= 0 ? index + 1 : line.LineNumber,
                    RoomTypeId = line.RoomTypeId,
                    RatePlanId = line.RatePlanId,
                    RoomId = line.RoomId == Guid.Empty ? null : line.RoomId,
                    NumberOfRooms = 1,
                    Adults = line.Adults <= 0 ? 1 : line.Adults,
                    Children = Math.Max(0, line.Children),
                    ExtraBedRequired = line.ExtraBedRequired || line.ExtraBedCount > 0,
                    ExtraBedCount = Math.Max(0, line.ExtraBedCount),
                    RoomPreference = Normalize(line.RoomPreference) ?? Normalize(request.SpecialRequest)
                })
                .ToList(),
            Guests =
            [
                new()
                {
                    GuestInputId = 1,
                    GuestId = request.Guest.GuestId,
                    GuestTypeId = request.Guest.GuestTypeId <= 0 ? DefaultGuestTypeId : request.Guest.GuestTypeId,
                    GuestCategoryId = request.Guest.GuestCategoryId,
                    FirstName = request.Guest.FirstName.Trim(),
                    LastName = Normalize(request.Guest.LastName),
                    Gender = Normalize(request.Guest.Gender),
                    DateOfBirth = request.Guest.DateOfBirth,
                    IsPrimary = true,
                    IsPrimaryGuest = true,
                    IsBooker = true,
                    IsPayer = true,
                    IdentityVerified = request.Guest.DocumentTypeId.HasValue && !string.IsNullOrWhiteSpace(request.Guest.DocumentNumber),
                    MobileNumber = request.Guest.MobileNumber.Trim(),
                    Phone = request.Guest.MobileNumber.Trim(),
                    Email = Normalize(request.Guest.Email),
                    Nationality = Normalize(request.Guest.Nationality) ?? "Indian",
                    AddressLine = Normalize(request.Guest.AddressLine),
                    City = Normalize(request.Guest.City),
                    State = Normalize(request.Guest.State),
                    Country = Normalize(request.Guest.Country) ?? "India",
                    PostalCode = Normalize(request.Guest.PostalCode),
                    RoomLineIndex = 0,
                    RoomLineNumber = 1,
                    Remarks = Normalize(request.Guest.Remarks),
                    Documents = BuildGuestDocuments(request.Guest)
                }
            ],
            Payment = paidAmount <= 0
                ? null
                : new NewReservationPaymentInput
                {
                    PaymentStatus = "Success",
                    PaymentMethodId = request.Payment.PaymentMethodId,
                    Amount = paidAmount,
                    PaymentType = request.Payment.DepositAmount > 0 ? "Deposit" : "BookingPayment",
                    PaymentDirection = "In",
                    PaymentAmount = paidAmount,
                    CurrencyCode = quote.CurrencyCode,
                    PaymentMode = Normalize(request.Payment.PaymentMode) ?? "Cash",
                    TransactionReference = Normalize(request.Payment.TransactionReference),
                    Remarks = Normalize(request.Payment.Remarks),
                    PaidOnUtc = DateTime.UtcNow
                }
        };
    }

    private static List<NewReservationGuestDocumentInput> BuildGuestDocuments(WalkInGuestInput guest)
    {
        if (!guest.DocumentTypeId.HasValue && string.IsNullOrWhiteSpace(guest.DocumentNumber))
        {
            return [];
        }

        return
        [
            new()
            {
                GuestInputId = 1,
                GuestId = guest.GuestId,
                DocumentTypeId = guest.DocumentTypeId ?? 0,
                DocumentNumber = guest.DocumentNumber?.Trim() ?? string.Empty,
                IssuingCountry = Normalize(guest.Country) ?? "India",
                FileName = Normalize(guest.DocumentFileName),
                FileUrl = Normalize(guest.DocumentFileUrl),
                FileStoragePath = Normalize(guest.DocumentFileStoragePath),
                IsVerified = true,
                VerifiedOnUtc = DateTime.UtcNow
            }
        ];
    }

    private static IReadOnlyList<WalkInBookingRoomLineInput> RequestedRoomLines(WalkInQuoteRequest request)
    {
        if (request.RoomLines.Count > 0)
        {
            return request.RoomLines;
        }

        return
        [
            new()
            {
                LineNumber = 1,
                RoomTypeId = request.RoomTypeId,
                RatePlanId = request.RatePlanId,
                RoomId = request.RoomId ?? Guid.Empty,
                Adults = request.Adults,
                Children = request.Children,
                Infants = request.Infants,
                ExtraBedRequired = request.ExtraBedRequired || request.ExtraBedCount > 0,
                ExtraBedCount = request.ExtraBedCount
            }
        ];
    }

    private static IReadOnlyList<WalkInBookingRoomLineInput> RequestedRoomLines(WalkInBookingRequest request)
    {
        if (request.RoomLines.Count > 0)
        {
            return request.RoomLines;
        }

        return
        [
            new()
            {
                LineNumber = 1,
                RoomTypeId = request.RoomTypeId,
                RatePlanId = request.RatePlanId,
                RoomId = request.RoomId ?? Guid.Empty,
                Adults = request.Adults,
                Children = request.Children,
                Infants = request.Infants,
                ExtraBedRequired = request.ExtraBedRequired || request.ExtraBedCount > 0,
                ExtraBedCount = request.ExtraBedCount,
                RoomPreference = Normalize(request.SpecialRequest)
            }
        ];
    }

    private static IReadOnlyList<WalkInBookingRoomLineInput> EffectiveRoomLines(WalkInQuoteRequest request) =>
        NormalizeRoomLines(RequestedRoomLines(request));

    private static IReadOnlyList<WalkInBookingRoomLineInput> EffectiveRoomLines(WalkInBookingRequest request) =>
        NormalizeRoomLines(RequestedRoomLines(request));

    private static IReadOnlyList<WalkInBookingRoomLineInput> NormalizeRoomLines(IEnumerable<WalkInBookingRoomLineInput> roomLines) =>
        roomLines
            .Select((line, index) => new WalkInBookingRoomLineInput
            {
                LineNumber = line.LineNumber <= 0 ? index + 1 : line.LineNumber,
                RoomTypeId = line.RoomTypeId,
                RatePlanId = line.RatePlanId,
                RoomId = line.RoomId,
                Adults = line.Adults <= 0 ? 1 : line.Adults,
                Children = Math.Max(0, line.Children),
                Infants = Math.Max(0, line.Infants),
                ExtraBedRequired = line.ExtraBedRequired || line.ExtraBedCount > 0,
                ExtraBedCount = Math.Max(0, line.ExtraBedCount),
                RoomPreference = Normalize(line.RoomPreference)
            })
            .ToList();

    private static List<BookingQuoteRoomLineRequest> BuildQuoteRoomLineRequests(IReadOnlyList<WalkInBookingRoomLineInput> roomLines) =>
        roomLines
            .Select((line, index) => new BookingQuoteRoomLineRequest
            {
                LineNumber = line.LineNumber <= 0 ? index + 1 : line.LineNumber,
                RoomTypeId = line.RoomTypeId,
                RatePlanId = line.RatePlanId,
                Rooms = 1,
                NumberOfRooms = 1,
                Adults = Math.Max(1, line.Adults),
                Children = Math.Max(0, line.Children),
                ExtraBeds = Math.Max(0, line.ExtraBedCount)
            })
            .ToList();

    private static WalkInRoomLineTotals Totals(IReadOnlyList<WalkInBookingRoomLineInput> roomLines)
    {
        var adults = roomLines.Sum(line => Math.Max(1, line.Adults));
        return new WalkInRoomLineTotals(
            Rooms: Math.Max(1, roomLines.Count),
            Adults: Math.Max(1, adults),
            Children: roomLines.Sum(line => Math.Max(0, line.Children)),
            Infants: roomLines.Sum(line => Math.Max(0, line.Infants)),
            ExtraBedCount: roomLines.Sum(line => Math.Max(0, line.ExtraBedCount)),
            ExtraBedRequired: roomLines.Any(line => line.ExtraBedRequired || line.ExtraBedCount > 0));
    }

    private static Guid? PrimaryRoomId(Guid? requestedRoomId, IReadOnlyList<WalkInBookingRoomLineInput> roomLines)
    {
        var firstRoomId = roomLines.FirstOrDefault(line => line.RoomId != Guid.Empty)?.RoomId;
        if (firstRoomId.HasValue && firstRoomId.Value != Guid.Empty)
        {
            return firstRoomId.Value;
        }

        return requestedRoomId.HasValue && requestedRoomId.Value != Guid.Empty ? requestedRoomId.Value : null;
    }

    private static void ValidateRoomLines(IReadOnlyList<WalkInBookingRoomLineInput> roomLines, Dictionary<string, string[]> errors, bool requireRoom)
    {
        if (roomLines.Count == 0)
        {
            errors["roomLines"] = ["At least one room is required."];
            return;
        }

        for (var index = 0; index < roomLines.Count; index++)
        {
            var line = roomLines[index];
            if (line.RoomTypeId == Guid.Empty) errors[$"roomLines[{index}].roomTypeId"] = ["Room type is required."];
            if (line.RatePlanId == Guid.Empty) errors[$"roomLines[{index}].ratePlanId"] = ["Rate plan is required."];
            if (requireRoom && line.RoomId == Guid.Empty) errors[$"roomLines[{index}].roomId"] = ["Room number is required for Confirm & Check-in."];
            if (line.Adults <= 0) errors[$"roomLines[{index}].adults"] = ["Adults must be at least 1."];
            if (line.Children < 0) errors[$"roomLines[{index}].children"] = ["Children cannot be negative."];
            if (line.Infants < 0) errors[$"roomLines[{index}].infants"] = ["Infants cannot be negative."];
            if (line.ExtraBedCount < 0) errors[$"roomLines[{index}].extraBedCount"] = ["Extra bed count cannot be negative."];
        }

        if (roomLines.Where(line => line.RoomId != Guid.Empty).GroupBy(line => line.RoomId).Any(group => group.Count() > 1))
        {
            errors["roomLines"] = ["The same physical room cannot be added more than once."];
        }

        if (requireRoom && roomLines.Any(line => line.RoomId == Guid.Empty))
        {
            errors["roomLines"] = ["A unique physical room is required for every selected room before Confirm & Check-in."];
        }
    }

    private static void ValidateQuoteRequest(WalkInQuoteRequest request, IReadOnlyList<WalkInBookingRoomLineInput> roomLines)
    {
        var totals = Totals(roomLines);
        var firstLine = roomLines.FirstOrDefault();
        var errors = CommonStayErrors(
            request.HotelId,
            firstLine?.RoomTypeId ?? request.RoomTypeId,
            firstLine?.RatePlanId ?? request.RatePlanId,
            request.CheckInDate,
            request.CheckoutDate,
            totals.Adults,
            totals.Children,
            totals.Infants);
        ValidateRoomLines(roomLines, errors, requireRoom: false);
        if (string.IsNullOrWhiteSpace(request.PaymentOption) || !PaymentOptions.Contains(request.PaymentOption)) errors["paymentOption"] = ["Payment option is required and must be valid."];
        ThrowIfInvalid(errors, "Walk-in quote request is invalid.");
    }

    private static void ValidateAvailabilityRequest(WalkInAvailabilityRequest request)
    {
        var errors = CommonStayErrors(
            request.HotelId,
            request.RoomTypeId,
            request.RatePlanId,
            request.CheckInDate,
            request.CheckoutDate,
            request.Adults,
            request.Children,
            request.Infants,
            requireRatePlan: false);
        ThrowIfInvalid(errors, "Walk-in availability request is invalid.");
    }

    private static void ValidateSubmitRequest(WalkInBookingRequest request, IReadOnlyList<WalkInBookingRoomLineInput> roomLines)
    {
        var totals = Totals(roomLines);
        var firstLine = roomLines.FirstOrDefault();
        var errors = CommonStayErrors(
            request.HotelId,
            firstLine?.RoomTypeId ?? request.RoomTypeId,
            firstLine?.RatePlanId ?? request.RatePlanId,
            request.CheckInDate,
            request.CheckoutDate,
            totals.Adults,
            totals.Children,
            totals.Infants);
        var action = NormalizeAction(request.Action);
        if (!Actions.Contains(action)) errors["action"] = ["Walk-in action is required and must be valid."];
        ValidateRoomLines(roomLines, errors, requireRoom: action.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(request.Guest.FirstName)) errors["guest.firstName"] = ["First name is required."];
        if (string.IsNullOrWhiteSpace(request.Guest.MobileNumber)) errors["guest.mobileNumber"] = ["Mobile number is required."];
        if (request.Guest.DateOfBirth.HasValue && request.Guest.DateOfBirth.Value > DateOnly.FromDateTime(DateTime.UtcNow)) errors["guest.dateOfBirth"] = ["Date of birth cannot be a future date."];
        if (action.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase))
        {
            if (!request.Guest.DocumentTypeId.HasValue || request.Guest.DocumentTypeId <= 0) errors["guest.documentTypeId"] = ["Document type is required for walk-in check-in."];
            if (string.IsNullOrWhiteSpace(request.Guest.DocumentNumber)) errors["guest.documentNumber"] = ["Document number is required for walk-in check-in."];
        }
        if (string.IsNullOrWhiteSpace(request.Payment.PaymentOption) || !PaymentOptions.Contains(request.Payment.PaymentOption)) errors["payment.paymentOption"] = ["Payment option is required and must be valid."];
        if (request.Payment.PaymentAmount < 0) errors["payment.paymentAmount"] = ["Payment amount cannot be negative."];
        if (request.Payment.PaymentAmount > 0 && !request.Payment.PaymentMethodId.HasValue) errors["payment.paymentMethodId"] = ["Payment method is required when collecting payment."];
        if (request.Payment.PaymentAmount > 0 && ReferenceRequiredModes.Contains(request.Payment.PaymentMode) && string.IsNullOrWhiteSpace(request.Payment.TransactionReference))
        {
            errors["payment.transactionReference"] = ["Transaction reference is required for the selected payment method."];
        }

        ThrowIfInvalid(errors, "Walk-in booking request is invalid.");
    }

    private static void ValidatePayment(WalkInPaymentInput payment, BookingQuoteResponse quote)
    {
        var errors = new Dictionary<string, string[]>();
        if (payment.PaymentAmount > quote.GrandTotalAmount)
        {
            errors["payment.paymentAmount"] = ["Payment amount cannot exceed grand total."];
        }

        ThrowIfInvalid(errors, "Walk-in booking request conflicts with the latest quote or hotel policy.");
    }

    private static void EnsureQuoteIsFresh(string? submittedQuoteId, string latestQuoteId)
    {
        var normalized = Normalize(submittedQuoteId);
        if (normalized is null)
        {
            throw new WalkInBookingConflictException(
                QuoteConflictMessage,
                new Dictionary<string, string[]>
                {
                    ["quoteId"] = ["Recalculate price before confirming."]
                });
        }

        if (string.Equals(normalized, latestQuoteId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new WalkInBookingConflictException(
            QuoteConflictMessage,
            new Dictionary<string, string[]>
            {
                ["quoteId"] = ["Price has changed. Recalculate price before confirming."]
            });
    }

    private void EnsureQuoteTokenIsValid(WalkInBookingRequest request, BookingQuoteResponse latestQuote)
    {
        var token = Normalize(request.QuoteToken);
        if (token is null)
        {
            throw QuoteTokenConflict("Quote expired or missing. Recalculate price before confirming.");
        }

        var parts = token.Split('.', 2);
        if (parts.Length != 2)
        {
            throw QuoteTokenConflict("Quote token is invalid. Recalculate price before confirming.");
        }

        var payload = DecodeBase64UrlText(parts[0]);
        if (payload is null)
        {
            throw QuoteTokenConflict("Quote token is invalid. Recalculate price before confirming.");
        }

        var signature = DecodeBase64UrlBytes(parts[1]);
        if (signature is null || !CryptographicOperations.FixedTimeEquals(signature, SignQuotePayload(payload)))
        {
            throw QuoteTokenConflict("Quote token is invalid. Recalculate price before confirming.");
        }

        var fields = payload.Split('|');
        if (fields.Length != QuoteTokenFieldCount
            || fields[0] != QuoteTokenVersion
            || !long.TryParse(fields[QuoteTokenIssuedIndex], NumberStyles.Integer, CultureInfo.InvariantCulture, out var issuedUnixSeconds)
            || !long.TryParse(fields[QuoteTokenExpiresIndex], NumberStyles.Integer, CultureInfo.InvariantCulture, out var expiresUnixSeconds))
        {
            throw QuoteTokenConflict("Quote token is invalid. Recalculate price before confirming.");
        }

        if (_timeProvider.GetUtcNow().ToUnixTimeSeconds() > expiresUnixSeconds)
        {
            throw QuoteTokenConflict("Quote expired. Recalculate price before confirming.");
        }

        var expectedPayload = BuildQuotePayload(
            request,
            latestQuote,
            DateTimeOffset.FromUnixTimeSeconds(issuedUnixSeconds),
            DateTimeOffset.FromUnixTimeSeconds(expiresUnixSeconds));

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(payload), Encoding.UTF8.GetBytes(expectedPayload)))
        {
            throw QuoteTokenConflict("Quote no longer matches this booking. Recalculate price before confirming.");
        }
    }

    private string CreateQuoteToken(WalkInQuoteRequest request, BookingQuoteResponse quote, DateTimeOffset issuedOnUtc, DateTimeOffset expiresOnUtc)
    {
        var payload = BuildQuotePayload(request, quote, issuedOnUtc, expiresOnUtc);
        return $"{EncodeBase64Url(Encoding.UTF8.GetBytes(payload))}.{EncodeBase64Url(SignQuotePayload(payload))}";
    }

    private string BuildQuotePayload(WalkInQuoteRequest request, BookingQuoteResponse quote, DateTimeOffset issuedOnUtc, DateTimeOffset expiresOnUtc)
    {
        var roomLines = EffectiveRoomLines(request);
        var totals = Totals(roomLines);
        var firstLine = roomLines[0];
        return string.Join('|',
        [
            QuoteTokenVersion,
            quote.QuoteId,
            request.HotelId.ToString("D"),
            firstLine.RoomTypeId.ToString("D"),
            firstLine.RatePlanId.ToString("D"),
            PrimaryRoomId(request.RoomId, roomLines)?.ToString("D") ?? string.Empty,
            request.CheckInDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            request.CheckoutDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Number(totals.Adults),
            Number(totals.Children),
            Number(totals.Infants),
            totals.ExtraBedRequired ? "1" : "0",
            Number(totals.ExtraBedCount),
            Number(totals.Rooms),
            RoomLineTokenKey(roomLines),
            quote.CurrencyCode,
            Money(quote.GrandTotalAmount),
            Money(quote.AdvanceRequiredAmount),
            Number(issuedOnUtc.ToUnixTimeSeconds()),
            Number(expiresOnUtc.ToUnixTimeSeconds())
        ]);
    }

    private string BuildQuotePayload(WalkInBookingRequest request, BookingQuoteResponse quote, DateTimeOffset issuedOnUtc, DateTimeOffset expiresOnUtc)
    {
        var roomLines = EffectiveRoomLines(request);
        var totals = Totals(roomLines);
        var firstLine = roomLines[0];
        return string.Join('|',
        [
            QuoteTokenVersion,
            quote.QuoteId,
            request.HotelId.ToString("D"),
            firstLine.RoomTypeId.ToString("D"),
            firstLine.RatePlanId.ToString("D"),
            PrimaryRoomId(request.RoomId, roomLines)?.ToString("D") ?? string.Empty,
            request.CheckInDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            request.CheckoutDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Number(totals.Adults),
            Number(totals.Children),
            Number(totals.Infants),
            totals.ExtraBedRequired ? "1" : "0",
            Number(totals.ExtraBedCount),
            Number(totals.Rooms),
            RoomLineTokenKey(roomLines),
            quote.CurrencyCode,
            Money(quote.GrandTotalAmount),
            Money(quote.AdvanceRequiredAmount),
            Number(issuedOnUtc.ToUnixTimeSeconds()),
            Number(expiresOnUtc.ToUnixTimeSeconds())
        ]);
    }

    private byte[] SignQuotePayload(string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(QuoteTokenSecret()));
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
    }

    private string QuoteTokenSecret() =>
        string.IsNullOrWhiteSpace(_options.QuoteTokenSecret)
            ? new WalkInBookingOptions().QuoteTokenSecret
            : _options.QuoteTokenSecret.Trim();

    private static WalkInBookingConflictException QuoteTokenConflict(string message) => new(
        QuoteConflictMessage,
        new Dictionary<string, string[]> { ["quoteToken"] = [message] });

    private TimeSpan QuoteTokenDuration() => TimeSpan.FromMinutes(_options.QuoteTokenMinutes > 0 ? _options.QuoteTokenMinutes : 10);

    private TimeSpan RoomHoldDuration() => TimeSpan.FromMinutes(_options.RoomHoldMinutes > 0 ? _options.RoomHoldMinutes : 10);

    private static string RoomLineTokenKey(IReadOnlyList<WalkInBookingRoomLineInput> roomLines) =>
        string.Join(';', roomLines
            .OrderBy(line => line.LineNumber <= 0 ? int.MaxValue : line.LineNumber)
            .ThenBy(line => line.RoomId)
            .Select(line => string.Join(',',
            [
                Number(line.LineNumber),
                line.RoomTypeId.ToString("D"),
                line.RatePlanId.ToString("D"),
                line.RoomId == Guid.Empty ? string.Empty : line.RoomId.ToString("D"),
                Number(line.Adults),
                Number(line.Children),
                Number(line.Infants),
                line.ExtraBedRequired ? "1" : "0",
                Number(line.ExtraBedCount)
            ])));

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Money(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.00", CultureInfo.InvariantCulture);

    private static string EncodeBase64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[]? DecodeBase64UrlBytes(string value)
    {
        try
        {
            var padded = value.Replace('-', '+').Replace('_', '/');
            padded = padded.PadRight(padded.Length + ((4 - padded.Length % 4) % 4), '=');
            return Convert.FromBase64String(padded);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string? DecodeBase64UrlText(string value)
    {
        var bytes = DecodeBase64UrlBytes(value);
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    private static Dictionary<string, string[]> CommonStayErrors(Guid hotelId, Guid roomTypeId, Guid? ratePlanId, DateOnly checkInDate, DateOnly checkoutDate, int adults, int children, int infants, bool requireRatePlan = true)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (roomTypeId == Guid.Empty) errors["roomTypeId"] = ["Room type is required."];
        if (requireRatePlan && (!ratePlanId.HasValue || ratePlanId.Value == Guid.Empty)) errors["ratePlanId"] = ["Rate plan is required."];
        if (checkInDate == default) errors["checkInDate"] = ["Check-in date is required."];
        if (checkoutDate == default) errors["checkoutDate"] = ["Checkout date is required."];
        if (checkInDate != default && checkoutDate != default && checkoutDate <= checkInDate) errors["checkoutDate"] = ["Checkout date must be greater than check-in date."];
        if (adults < 1) errors["adults"] = ["Adults must be at least 1."];
        if (children < 0) errors["children"] = ["Children cannot be negative."];
        if (infants < 0) errors["infants"] = ["Infants cannot be negative."];
        return errors;
    }

    private static void ThrowIfInvalid(Dictionary<string, string[]> errors, string message)
    {
        if (errors.Count > 0)
        {
            throw new WalkInBookingValidationException(message, errors);
        }
    }

    private static WalkInQuoteResponse MapQuote(
        BookingQuoteResponse quote,
        string quoteToken,
        DateTimeOffset quoteIssuedOnUtc,
        DateTimeOffset quoteExpiresOnUtc,
        IReadOnlyList<WalkInRoomHold> holds)
    {
        var primaryHold = holds.FirstOrDefault();
        return new WalkInQuoteResponse
        {
        QuoteId = quote.QuoteId,
        QuoteToken = quoteToken,
        QuoteIssuedOnUtc = quoteIssuedOnUtc,
        QuoteExpiresOnUtc = quoteExpiresOnUtc,
        RoomHoldId = primaryHold?.HoldId,
        RoomHoldToken = primaryHold?.HoldToken,
        RoomHoldExpiresOnUtc = primaryHold?.ExpiresOnUtc,
        RoomHolds = holds.Select(hold => new WalkInRoomHoldDto
        {
            RoomId = hold.RoomId,
            HoldId = hold.HoldId,
            HoldToken = hold.HoldToken,
            ExpiresOnUtc = hold.ExpiresOnUtc
        }).ToList(),
        CurrencyCode = quote.CurrencyCode,
        RoomCharges = quote.RoomCharges,
        ExtraAdultCharge = quote.ExtraAdultAmount,
        ExtraChildCharge = quote.ExtraChildAmount,
        ExtraBedCharge = quote.ExtraBedAmount,
        Discount = quote.DiscountAmount,
        Tax = quote.TaxAmount,
        GrandTotal = quote.GrandTotalAmount,
        AdvanceRequired = quote.AdvanceRequiredAmount,
        PaidAmount = 0m,
        BalanceAmount = quote.GrandTotalAmount,
        DailyRates = quote.NightlyBreakdown.Select(rate => new WalkInDailyRateDto
        {
            StayDate = rate.Date,
            RoomRate = rate.RoomCharge,
            TaxAmount = rate.TaxAmount,
            TotalAmount = rate.TotalAmount
        }).ToList(),
        RoomLines = quote.RoomLines.Select(line => new WalkInQuoteRoomLineDto
        {
            LineNumber = line.LineNumber,
            RoomTypeId = line.RoomTypeId,
            RatePlanId = line.RatePlanId,
            Rooms = line.Rooms,
            Adults = line.Adults,
            Children = line.Children,
            ExtraBeds = line.ExtraBeds,
            RoomCharges = line.RoomCharges,
            ExtraAdultCharge = line.ExtraAdultAmount,
            ExtraChildCharge = line.ExtraChildAmount,
            ExtraBedCharge = line.ExtraBedAmount,
            Discount = line.DiscountAmount,
            Tax = line.TaxAmount,
            LineTotal = line.LineTotalAmount,
            DailyRates = line.NightlyBreakdown.Select(rate => new WalkInDailyRateDto
            {
                StayDate = rate.Date,
                RoomRate = rate.RoomCharge,
                TaxAmount = rate.TaxAmount,
                TotalAmount = rate.TotalAmount
            }).ToList()
        }).ToList()
        };
    }

    private static WalkInAssignableRoomDto MapAssignableRoom(WalkInAssignableRoomResult room) => new()
    {
        RoomId = room.RoomId,
        RoomTypeId = room.RoomTypeId,
        RoomNumber = room.RoomNumber,
        RoomDisplayName = room.RoomDisplayName,
        RoomTypeName = room.RoomTypeName,
        BedTypeName = room.BedTypeName,
        FloorName = room.FloorName,
        BuildingName = room.BuildingName,
        OccupancyStatus = room.OccupancyStatus,
        HousekeepingStatus = room.HousekeepingStatus,
        MaintenanceStatus = room.MaintenanceStatus,
        OperationalStatus = room.OperationalStatus,
        IsAvailableForBooking = room.IsAvailableForBooking
    };

    private static WalkInGuestSearchResult MapGuestSearchResult(WalkInGuestSearchResultRecord row) => new()
    {
        CustomerId = row.CustomerId,
        GuestId = row.GuestId,
        FirstName = row.FirstName,
        LastName = row.LastName,
        MobileNumber = row.MobileNumber,
        Email = row.Email,
        Gender = row.Gender,
        DateOfBirth = row.DateOfBirth,
        Nationality = row.Nationality,
        AddressLine = row.AddressLine,
        City = row.City,
        State = row.State,
        Country = row.Country,
        PostalCode = row.PostalCode,
        IsBlacklisted = row.IsBlacklisted,
        BlacklistReason = row.BlacklistReason,
        Documents = row.Documents.Select(document => new WalkInGuestDocumentSummary
        {
            Id = document.Id,
            DocumentTypeId = document.DocumentTypeId,
            MaskedDocumentNumber = MaskDocumentNumber(document.DocumentNumber),
            Status = document.Status
        }).ToList()
    };

    private static int Nights(DateOnly checkInDate, DateOnly checkoutDate) =>
        Math.Max(0, checkoutDate.DayNumber - checkInDate.DayNumber);

    private static string NormalizeAction(string? action) =>
        string.IsNullOrWhiteSpace(action) ? "ConfirmAndCheckIn" : action.Trim();

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? DigitsOnly(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length == 0 ? null : digits;
    }

    private static string GuestName(WalkInGuestInput guest) =>
        string.Join(' ', new[] { guest.FirstName, guest.LastName }.Where(x => !string.IsNullOrWhiteSpace(x))).Trim();

    private static string MaskDocumentNumber(string documentNumber)
    {
        var trimmed = documentNumber.Trim();
        return trimmed.Length <= 4 ? new string('*', trimmed.Length) : $"{new string('*', trimmed.Length - 4)}{trimmed[^4..]}";
    }

    private readonly record struct WalkInRoomLineTotals(
        int Rooms,
        int Adults,
        int Children,
        int Infants,
        int ExtraBedCount,
        bool ExtraBedRequired);
}

public sealed class WalkInBookingValidationException : Exception
{
    public WalkInBookingValidationException(string message, Dictionary<string, string[]> errors) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }
}

public sealed class WalkInBookingConflictException : Exception
{
    public WalkInBookingConflictException(string message, Dictionary<string, string[]>? errors = null) : base(message) =>
        Errors = errors ?? new Dictionary<string, string[]>();

    public Dictionary<string, string[]> Errors { get; }
}

public sealed class WalkInBookingNotFoundException : Exception
{
    public WalkInBookingNotFoundException(string message) : base(message)
    {
    }
}
