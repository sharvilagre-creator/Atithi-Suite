using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IWalkInBookingService
{
    Task<WalkInQuoteResponse> QuoteAsync(WalkInQuoteRequest request, CancellationToken cancellationToken = default);
    Task<WalkInAvailabilityResponse> CheckAvailabilityAsync(WalkInAvailabilityRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WalkInGuestSearchResult>> SearchGuestsAsync(Guid? hotelId, string? mobileNumber, string? documentNumber, CancellationToken cancellationToken = default);
    Task<WalkInBookingResponse> SubmitAsync(WalkInBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
}

public sealed class WalkInBookingService : IWalkInBookingService
{
    private const int DefaultWalkInBookingSourceId = 5;
    private const int DefaultCustomerTypeId = 1;
    private const int DefaultGuestTypeId = 1;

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

    public WalkInBookingService(
        IWalkInBookingRepository repository,
        IBookingQuoteService quoteService,
        INewReservationService reservationService,
        ILogger<WalkInBookingService> logger)
    {
        _repository = repository;
        _quoteService = quoteService;
        _reservationService = reservationService;
        _logger = logger;
    }

    public async Task<WalkInQuoteResponse> QuoteAsync(WalkInQuoteRequest request, CancellationToken cancellationToken = default)
    {
        ValidateQuoteRequest(request);

        var quote = await QuoteCoreAsync(
            request.HotelId,
            request.RoomTypeId,
            request.RatePlanId,
            request.CheckInDate,
            request.CheckoutDate,
            request.Adults,
            request.Children,
            request.ExtraBedCount,
            cancellationToken);

        return MapQuote(quote);
    }

    public async Task<WalkInAvailabilityResponse> CheckAvailabilityAsync(WalkInAvailabilityRequest request, CancellationToken cancellationToken = default)
    {
        ValidateAvailabilityRequest(request);

        var rooms = await _repository.GetAssignableRoomsAsync(new WalkInAvailabilityCommand
        {
            HotelId = request.HotelId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            RoomTypeId = request.RoomTypeId,
            RatePlanId = request.RatePlanId
        }, cancellationToken);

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
            AvailableRooms = rooms.Select(MapAssignableRoom).ToList()
        };
    }

    public async Task<IReadOnlyList<WalkInGuestSearchResult>> SearchGuestsAsync(Guid? hotelId, string? mobileNumber, string? documentNumber, CancellationToken cancellationToken = default)
    {
        var normalizedMobile = Normalize(mobileNumber);
        var normalizedDocument = Normalize(documentNumber);
        if (normalizedMobile is null && normalizedDocument is null)
        {
            throw new WalkInBookingValidationException("Guest search request is invalid.", new Dictionary<string, string[]>
            {
                ["search"] = ["Mobile number or document number is required."]
            });
        }

        var rows = await _repository.SearchGuestsAsync(new WalkInGuestSearchCommand
        {
            HotelId = hotelId,
            MobileNumber = normalizedMobile,
            DocumentNumber = normalizedDocument
        }, cancellationToken);

        return rows.Select(MapGuestSearchResult).ToList();
    }

    public async Task<WalkInBookingResponse> SubmitAsync(WalkInBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        ValidateSubmitRequest(request);

        var action = NormalizeAction(request.Action);
        var quote = await QuoteCoreAsync(
            request.HotelId,
            request.RoomTypeId,
            request.RatePlanId,
            request.CheckInDate,
            request.CheckoutDate,
            request.Adults,
            request.Children,
            request.ExtraBedCount,
            cancellationToken);

        ValidatePayment(request.Payment, quote);

        WalkInAssignableRoomDto? selectedRoom = null;
        if (action.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase))
        {
            var rooms = await CheckAvailabilityAsync(new WalkInAvailabilityRequest
            {
                HotelId = request.HotelId,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                Adults = request.Adults,
                Children = request.Children,
                Infants = request.Infants,
                RoomTypeId = request.RoomTypeId,
                RatePlanId = request.RatePlanId
            }, cancellationToken);
            selectedRoom = rooms.AvailableRooms.FirstOrDefault(room => room.RoomId == request.RoomId);
            if (selectedRoom is null)
            {
                throw new WalkInBookingConflictException("Selected room is no longer available for check-in.");
            }
        }

        var reservation = await _reservationService.CreateAsync(BuildReservationRequest(request, quote, action), actorUserId, cancellationToken);
        _logger.LogInformation(
            "Walk-in booking action {Action} completed for hotel {HotelId}, booking {BookingId}, room {RoomId}",
            action,
            request.HotelId,
            reservation.BookingId,
            request.RoomId);

        return new WalkInBookingResponse
        {
            BookingId = reservation.BookingId,
            BookingNumber = reservation.BookingNumber,
            HotelId = reservation.HotelId,
            CustomerId = reservation.CustomerId,
            GuestId = reservation.PrimaryGuestId ?? Guid.Empty,
            RoomId = request.RoomId,
            RoomNumber = selectedRoom?.RoomNumber,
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

    private async Task<BookingQuoteResponse> QuoteCoreAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid ratePlanId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        int adults,
        int children,
        int extraBeds,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _quoteService.QuoteAsync(new BookingQuoteRequest
            {
                HotelId = hotelId,
                RoomTypeId = roomTypeId,
                RatePlanId = ratePlanId,
                CheckInDate = checkInDate,
                CheckoutDate = checkoutDate,
                Adults = adults,
                Children = children,
                Rooms = 1,
                ExtraBeds = extraBeds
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

    private static NewReservationRequest BuildReservationRequest(WalkInBookingRequest request, BookingQuoteResponse quote, string action)
    {
        var paidAmount = request.Payment.PaymentAmount;
        return new NewReservationRequest
        {
            HotelId = request.HotelId,
            QuoteId = Normalize(request.QuoteId) ?? quote.QuoteId,
            BookingType = "WalkIn",
            BookingSourceId = request.BookingSourceId <= 0 ? DefaultWalkInBookingSourceId : request.BookingSourceId,
            RoomTypeId = request.RoomTypeId,
            RatePlanId = request.RatePlanId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            ExpectedArrivalTime = request.CheckInTime,
            Adults = request.Adults,
            Children = request.Children,
            Infants = request.Infants,
            Rooms = 1,
            TotalRooms = 1,
            ExtraBeds = request.ExtraBedCount,
            CurrencyCode = quote.CurrencyCode,
            PaymentOption = Normalize(request.Payment.PaymentOption) ?? "PayAtHotel",
            SpecialRequest = Normalize(request.SpecialRequest),
            Remarks = Normalize(request.Guest.Remarks),
            BookingAction = action.Equals("SaveAsReservation", StringComparison.OrdinalIgnoreCase) ? "ConfirmBooking" : action,
            ConfirmBooking = true,
            AssignedRoomId = request.RoomId,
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
            RoomLines =
            [
                new()
                {
                    LineNumber = 1,
                    RoomTypeId = request.RoomTypeId,
                    RatePlanId = request.RatePlanId,
                    NumberOfRooms = 1,
                    Adults = request.Adults,
                    Children = request.Children,
                    ExtraBedRequired = request.ExtraBedRequired || request.ExtraBedCount > 0,
                    ExtraBedCount = request.ExtraBedCount,
                    RoomPreference = Normalize(request.SpecialRequest)
                }
            ],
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
                IsVerified = true,
                VerifiedOnUtc = DateTime.UtcNow
            }
        ];
    }

    private static void ValidateQuoteRequest(WalkInQuoteRequest request)
    {
        var errors = CommonStayErrors(request.HotelId, request.RoomTypeId, request.RatePlanId, request.CheckInDate, request.CheckoutDate, request.Adults, request.Children, request.Infants);
        if (request.ExtraBedCount < 0) errors["extraBedCount"] = ["Extra bed count cannot be negative."];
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

    private static void ValidateSubmitRequest(WalkInBookingRequest request)
    {
        var errors = CommonStayErrors(request.HotelId, request.RoomTypeId, request.RatePlanId, request.CheckInDate, request.CheckoutDate, request.Adults, request.Children, request.Infants);
        var action = NormalizeAction(request.Action);
        if (!Actions.Contains(action)) errors["action"] = ["Walk-in action is required and must be valid."];
        if (action.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase) && !request.RoomId.HasValue) errors["roomId"] = ["Room number is required for Confirm & Check-in."];
        if (request.ExtraBedCount < 0) errors["extraBedCount"] = ["Extra bed count cannot be negative."];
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

    private static WalkInQuoteResponse MapQuote(BookingQuoteResponse quote) => new()
    {
        QuoteId = quote.QuoteId,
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
        }).ToList()
    };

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

    private static string GuestName(WalkInGuestInput guest) =>
        string.Join(' ', new[] { guest.FirstName, guest.LastName }.Where(x => !string.IsNullOrWhiteSpace(x))).Trim();

    private static string MaskDocumentNumber(string documentNumber)
    {
        var trimmed = documentNumber.Trim();
        return trimmed.Length <= 4 ? new string('*', trimmed.Length) : $"{new string('*', trimmed.Length - 4)}{trimmed[^4..]}";
    }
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
