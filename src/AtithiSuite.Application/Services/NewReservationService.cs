using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface INewReservationService
{
    Task<NewReservationResponse> CreateAsync(NewReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<ConfirmReservationResponse> ConfirmAsync(Guid bookingId, ConfirmReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
}

public sealed class NewReservationService : INewReservationService
{
    private static readonly HashSet<string> PaymentStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Unpaid",
        "Partial",
        "PartiallyPaid",
        "Paid",
        "RefundDue",
        "Refunded",
        "Failed",
        "Pending",
        "Success",
        "Cancelled",
    };

    private static readonly HashSet<string> BookingTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Online",
        "WalkIn",
        "Phone",
        "Corporate",
        "TravelAgent",
        "OTA",
        "StaffBooking",
    };

    private static readonly HashSet<string> PaymentOptions = new(StringComparer.OrdinalIgnoreCase)
    {
        "PayNow",
        "PayAtHotel",
        "Hold",
        "CorporateCredit",
        "TravelAgentCredit",
        "NoPayment",
    };

    private static readonly HashSet<string> BookingActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "SaveDraft",
        "HoldBooking",
        "ConfirmBooking",
        "ConfirmAndCheckIn",
    };

    private readonly INewReservationRepository _repository;
    private readonly IBookingQuoteService _quoteService;
    private readonly ILogger<NewReservationService> _logger;
    private readonly IAuditLogService? _auditLogService;

    public NewReservationService(
        INewReservationRepository repository,
        IBookingQuoteService quoteService,
        ILogger<NewReservationService> logger,
        IAuditLogService? auditLogService = null)
    {
        _repository = repository;
        _quoteService = quoteService;
        _logger = logger;
        _auditLogService = auditLogService;
    }

    public async Task<NewReservationResponse> CreateAsync(NewReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        _ = CacheSafety.AuthoritativeSourceMessage("NewReservation.CreateAsync");
        ValidateCreateRequest(request);
        var roomTotals = BookingRoomTotals(request);

        BookingQuoteResponse quote;
        try
        {
            quote = await _quoteService.QuoteAsync(new BookingQuoteRequest
            {
                HotelId = request.HotelId,
                RoomTypeId = roomTotals.RoomTypeId,
                RatePlanId = roomTotals.RatePlanId,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                Adults = request.Adults,
                Children = request.Children,
                Rooms = roomTotals.Rooms,
                ExtraBeds = roomTotals.ExtraBeds,
                PromoCode = request.PromoCode,
                AvailabilityOptionId = request.AvailabilityOptionId,
                RoomLines = BuildQuoteRoomLineRequests(request)
            }, cancellationToken);
        }
        catch (BookingQuoteValidationException ex)
        {
            throw new NewReservationValidationException("Booking request is invalid.", ex.Errors);
        }
        catch (BookingQuoteNotFoundException ex)
        {
            throw new NewReservationNotFoundException(ex.Message);
        }

        ValidateQuoteMatch(request, quote);

        var command = BuildCreateCommand(request, quote, actorUserId);
        try
        {
            var result = await _repository.CreateAsync(command, cancellationToken);
            _logger.LogInformation(
                "New reservation created for hotel {HotelId}, booking {BookingId}, rooms {Rooms}, nights {Nights}",
                result.HotelId,
                result.BookingId,
                roomTotals.Rooms,
                quote.Nights);

            await AuditLogWriter.WriteAsync(_auditLogService, "Booking", AuditLogWriter.Create, actorUserId, result.HotelId, result.BookingId, newValue: new
            {
                result.BookingId,
                result.BookingNumber,
                result.HotelId,
                request.CheckInDate,
                request.CheckoutDate,
                roomTotals.Rooms,
                request.BookingAction,
                quote.GrandTotalAmount
            }, cancellationToken: cancellationToken);

            return MapCreateResponse(result, quote);
        }
        catch (NewReservationRepositoryException ex) when (ex.IsConflict)
        {
            throw new NewReservationConflictException(ex.Message);
        }
    }

    public async Task<ConfirmReservationResponse> ConfirmAsync(Guid bookingId, ConfirmReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        _ = CacheSafety.AuthoritativeSourceMessage("NewReservation.ConfirmAsync");
        ValidateConfirmRequest(bookingId, request);

        try
        {
            var result = await _repository.ConfirmAsync(new NewReservationConfirmCommand
            {
                BookingId = bookingId,
                ActorUserId = actorUserId,
                PaymentStatus = NormalizePaymentStatus(request.PaymentStatus),
                PaymentMethodId = request.PaymentMethodId,
                AmountPaid = request.AmountPaid,
                TransactionReference = Normalize(request.TransactionReference),
                Remarks = Normalize(request.Remarks),
                Payment = request.Payment is null ? null : new NewReservationPaymentCommand
                {
                    PaymentStatus = NormalizePaymentStatus(request.Payment.PaymentStatus),
                    PaymentMethodId = request.Payment.PaymentMethodId,
                    Amount = request.Payment.Amount,
                    PaymentType = request.Payment.PaymentType,
                    PaymentDirection = request.Payment.PaymentDirection,
                    PaymentAmount = request.Payment.PaymentAmount == 0 ? request.Payment.Amount : request.Payment.PaymentAmount,
                    CurrencyCode = request.Payment.CurrencyCode,
                    PaymentMode = request.Payment.PaymentMode,
                    ReceiptNumber = Normalize(request.Payment.ReceiptNumber),
                    TransactionReference = Normalize(request.Payment.TransactionReference),
                    GatewayTransactionId = Normalize(request.Payment.GatewayTransactionId),
                    PaidOnUtc = request.Payment.PaidOnUtc,
                    Remarks = Normalize(request.Payment.Remarks)
                },
                SourceAction = Normalize(request.SourceAction),
                ConfirmAndCheckIn = request.ConfirmAndCheckIn,
                AssignedRoomId = request.AssignedRoomId
            }, cancellationToken);

            if (result is null)
            {
                throw new NewReservationNotFoundException("Booking was not found.");
            }

            _logger.LogInformation("Reservation confirmed for booking {BookingId}", bookingId);
            await AuditLogWriter.WriteAsync(_auditLogService, "Booking", AuditLogWriter.StatusChange, actorUserId, entityId: bookingId, newValue: new
            {
                result.BookingId,
                result.BookingNumber,
                result.BookingStatus,
                result.PaymentStatus,
                result.AmountPaid,
                result.BalanceAmount,
                request.SourceAction
            }, cancellationToken: cancellationToken);

            return new ConfirmReservationResponse
            {
                BookingId = result.BookingId,
                BookingNumber = result.BookingNumber,
                BookingStatus = result.BookingStatus,
                PaymentStatus = result.PaymentStatus,
                AmountPaid = result.AmountPaid,
                PaidAmount = result.PaidAmount,
                BalanceAmount = result.BalanceAmount,
            };
        }
        catch (NewReservationRepositoryException ex) when (ex.IsConflict)
        {
            throw new NewReservationConflictException(ex.Message);
        }
    }

    private static void ValidateCreateRequest(NewReservationRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.HotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (string.IsNullOrWhiteSpace(request.BookingType) || !BookingTypes.Contains(request.BookingType)) errors["bookingType"] = ["Booking type is required and must be valid."];
        if (request.BookingSourceId <= 0) errors["bookingSourceId"] = ["Booking source is required."];
        if (request.RoomLines.Count == 0 && request.RoomTypeId == Guid.Empty) errors["roomTypeId"] = ["Room type is required."];
        if (request.RoomLines.Count == 0 && request.RatePlanId == Guid.Empty) errors["ratePlanId"] = ["Rate plan is required."];
        if (request.CheckInDate == default) errors["checkInDate"] = ["Check-in date is required."];
        if (request.CheckoutDate == default) errors["checkoutDate"] = ["Checkout date is required."];
        if (request.CheckoutDate <= request.CheckInDate) errors["checkoutDate"] = ["Checkout date must be after check-in date."];
        if (request.Adults <= 0) errors["adults"] = ["Adults must be greater than zero."];
        if (request.Children < 0) errors["children"] = ["Children cannot be negative."];
        if (request.Rooms <= 0) errors["rooms"] = ["Rooms must be greater than zero."];
        if (request.TotalRooms <= 0) errors["totalRooms"] = ["Total rooms must be greater than zero."];
        if (request.ExtraBeds < 0) errors["extraBeds"] = ["Extra beds cannot be negative."];
        if (request.Infants < 0) errors["infants"] = ["Infants cannot be negative."];
        if (string.IsNullOrWhiteSpace(request.PaymentOption) || !PaymentOptions.Contains(request.PaymentOption)) errors["paymentOption"] = ["Payment option is required and must be valid."];
        if (string.IsNullOrWhiteSpace(request.BookingAction) || !BookingActions.Contains(request.BookingAction)) errors["bookingAction"] = ["Booking action is required and must be valid."];

        ValidateCustomer(request.Customer, errors);
        ValidateGuests(request.Guests, errors);
        ValidateRoomLines(request, errors);
        ValidateSourceRules(request, errors);
        ValidatePayment(request.Payment, errors, "payment");
        if (request.BookingAction.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase)
            && !AllRequestedRoomsAssignedForCheckIn(request))
        {
            var message = "A unique physical room is required for every selected room before confirm and check-in.";
            errors["roomLines"] = errors.TryGetValue("roomLines", out var existing)
                ? existing.Append(message).Distinct().ToArray()
                : [message];
        }

        if (errors.Count > 0)
        {
            throw new NewReservationValidationException("Booking request is invalid.", errors);
        }
    }

    private static void ValidateCustomer(NewReservationCustomerInput? customer, Dictionary<string, string[]> errors)
    {
        if (customer is null)
        {
            errors["customer"] = ["Customer details are required."];
            return;
        }

        if (customer.CustomerId.HasValue && customer.CustomerId.Value == Guid.Empty)
        {
            errors["customer.customerId"] = ["Customer id is invalid."];
        }

        if (customer.CustomerTypeId <= 0)
        {
            errors["customer.customerTypeId"] = ["Customer type is required."];
        }

        if (string.IsNullOrWhiteSpace(customer.FirstName))
        {
            errors["customer.firstName"] = ["Customer first name is required."];
        }

        if (!customer.CustomerId.HasValue && string.IsNullOrWhiteSpace(customer.MobileNumber) && string.IsNullOrWhiteSpace(customer.Phone))
        {
            errors["customer.mobileNumber"] = ["Customer mobile number is required."];
        }
    }

    private static void ValidateGuests(IReadOnlyList<NewReservationGuestInput>? guests, Dictionary<string, string[]> errors)
    {
        if (guests is null || guests.Count == 0)
        {
            errors["guests"] = ["At least one guest is required."];
            return;
        }

        if (!guests.Any(x => x.IsPrimary))
        {
            errors["guests"] = ["At least one primary guest is required."];
        }

        for (var index = 0; index < guests.Count; index++)
        {
            var guest = guests[index];
            if (guest.GuestId.HasValue && guest.GuestId.Value == Guid.Empty)
            {
                errors[$"guests[{index}].guestId"] = ["Guest id is invalid."];
            }

            if (guest.GuestTypeId <= 0)
            {
                errors[$"guests[{index}].guestTypeId"] = ["Guest type is required."];
            }

            if (string.IsNullOrWhiteSpace(guest.FirstName))
            {
                errors[$"guests[{index}].firstName"] = ["Guest first name is required."];
            }

            if (guest.RoomLineIndex < 0)
            {
                errors[$"guests[{index}].roomLineIndex"] = ["Room line index is invalid."];
            }

            for (var documentIndex = 0; documentIndex < guest.Documents.Count; documentIndex++)
            {
                var document = guest.Documents[documentIndex];
                if (document.DocumentTypeId <= 0)
                {
                    errors[$"guests[{index}].documents[{documentIndex}].documentTypeId"] = ["Document type is required."];
                }

                if (string.IsNullOrWhiteSpace(document.DocumentNumber))
                {
                    errors[$"guests[{index}].documents[{documentIndex}].documentNumber"] = ["Document number is required."];
                }
            }
        }
    }

    private static void ValidateRoomLines(NewReservationRequest request, Dictionary<string, string[]> errors)
    {
        var roomLines = request.RoomLines;
        if (roomLines.Count == 0)
        {
            return;
        }

        var roomLineErrors = new List<string>();
        for (var index = 0; index < roomLines.Count; index++)
        {
            var line = roomLines[index];
            if (line.RoomTypeId == Guid.Empty) errors[$"roomLines[{index}].roomTypeId"] = ["Room type is required."];
            if (line.RatePlanId == Guid.Empty) errors[$"roomLines[{index}].ratePlanId"] = ["Rate plan is required."];
            if (line.RoomId.HasValue && line.RoomId.Value == Guid.Empty) errors[$"roomLines[{index}].roomId"] = ["Room id is invalid."];
            if (line.NumberOfRooms <= 0) errors[$"roomLines[{index}].numberOfRooms"] = ["Number of rooms must be greater than zero."];
            if (line.Adults <= 0) errors[$"roomLines[{index}].adults"] = ["Adults must be greater than zero."];
            if (line.Children < 0) errors[$"roomLines[{index}].children"] = ["Children cannot be negative."];
            if (line.ExtraBedCount < 0) errors[$"roomLines[{index}].extraBedCount"] = ["Extra bed count cannot be negative."];
        }

        var lineRoomTotal = roomLines.Sum(line => Math.Max(1, line.NumberOfRooms));
        if (request.Rooms > 0 && lineRoomTotal != request.Rooms)
        {
            errors["rooms"] = ["Rooms must match the selected room lines."];
        }

        if (request.TotalRooms > 0 && lineRoomTotal != request.TotalRooms)
        {
            errors["totalRooms"] = ["Total rooms must match the selected room lines."];
        }

        if (HasDuplicateAssignedRoomIds(roomLines))
        {
            roomLineErrors.Add("Each selected room line must use a different physical room.");
        }

        var lineAdults = roomLines.Sum(line => Math.Max(0, line.Adults));
        var lineChildren = roomLines.Sum(line => Math.Max(0, line.Children));
        var lineExtraBeds = roomLines.Sum(line => Math.Max(0, line.ExtraBedCount));
        if (lineAdults != request.Adults)
        {
            errors["adults"] = ["Adults must match the selected room lines."];
        }

        if (lineChildren != request.Children)
        {
            errors["children"] = ["Children must match the selected room lines."];
        }

        if (lineExtraBeds != request.ExtraBeds)
        {
            errors["extraBeds"] = ["Extra beds must match the selected room lines."];
        }

        if (request.BookingAction.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase)
            && roomLines.Any(line => Math.Max(1, line.NumberOfRooms) != 1))
        {
            roomLineErrors.Add("Confirm and check-in requires one physical room per room line.");
        }

        if (roomLineErrors.Count > 0)
        {
            errors["roomLines"] = roomLineErrors.Distinct().ToArray();
        }
    }

    private static void ValidateSourceRules(NewReservationRequest request, Dictionary<string, string[]> errors)
    {
        if (request.BookingType.Equals("Corporate", StringComparison.OrdinalIgnoreCase) && !request.CorporateCustomerId.HasValue)
        {
            errors["corporateCustomerId"] = ["Corporate customer is required for corporate booking."];
        }

        if ((request.BookingType.Equals("TravelAgent", StringComparison.OrdinalIgnoreCase) ||
             request.BookingType.Equals("OTA", StringComparison.OrdinalIgnoreCase)) &&
            !request.TravelAgentId.HasValue)
        {
            errors["travelAgentId"] = ["Travel agent or OTA partner is required for this booking type."];
        }

        if (request.BookingType.Equals("OTA", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(request.SourceReferenceNumber))
        {
            errors["sourceReferenceNumber"] = ["Source reference number is required for OTA booking."];
        }
    }

    private static bool AllRequestedRoomsAssignedForCheckIn(NewReservationRequest request)
    {
        if (request.RoomLines.Count == 0)
        {
            return request.AssignedRoomId.HasValue && request.AssignedRoomId.Value != Guid.Empty;
        }

        return request.RoomLines.All(line =>
                Math.Max(1, line.NumberOfRooms) == 1 &&
                line.RoomId.HasValue &&
                line.RoomId.Value != Guid.Empty)
            && !HasDuplicateAssignedRoomIds(request.RoomLines);
    }

    private static bool HasDuplicateAssignedRoomIds(IReadOnlyList<NewReservationRoomLineInput> roomLines)
    {
        var assignedRoomIds = roomLines
            .Where(line => line.RoomId.HasValue && line.RoomId.Value != Guid.Empty)
            .Select(line => line.RoomId!.Value)
            .ToList();

        return assignedRoomIds.Count != assignedRoomIds.Distinct().Count();
    }

    private static (Guid RoomTypeId, Guid RatePlanId, int Rooms, int ExtraBeds) BookingRoomTotals(NewReservationRequest request)
    {
        if (request.RoomLines.Count == 0)
        {
            return (
                request.RoomTypeId,
                request.RatePlanId,
                Math.Max(1, request.Rooms),
                Math.Max(0, request.ExtraBeds));
        }

        var firstLine = request.RoomLines[0];
        return (
            firstLine.RoomTypeId == Guid.Empty ? request.RoomTypeId : firstLine.RoomTypeId,
            firstLine.RatePlanId == Guid.Empty ? request.RatePlanId : firstLine.RatePlanId,
            request.RoomLines.Sum(line => Math.Max(1, line.NumberOfRooms)),
            request.RoomLines.Sum(line => Math.Max(0, line.ExtraBedCount)));
    }

    private static List<BookingQuoteRoomLineRequest> BuildQuoteRoomLineRequests(NewReservationRequest request) =>
        request.RoomLines
            .Select((line, index) => new BookingQuoteRoomLineRequest
            {
                LineNumber = line.LineNumber == 0 ? index + 1 : line.LineNumber,
                RoomTypeId = line.RoomTypeId,
                RatePlanId = line.RatePlanId,
                Rooms = Math.Max(1, line.NumberOfRooms),
                NumberOfRooms = Math.Max(1, line.NumberOfRooms),
                Adults = Math.Max(1, line.Adults),
                Children = Math.Max(0, line.Children),
                ExtraBeds = Math.Max(0, line.ExtraBedCount),
                AvailabilityOptionId = request.RoomLines.Count == 1 ? Normalize(request.AvailabilityOptionId) : null
            })
            .ToList();

    private static Guid? BookingAssignedRoomId(NewReservationRequest request)
    {
        if (request.RoomLines.Count == 0)
        {
            return request.AssignedRoomId;
        }

        if (request.RoomLines.Count == 1)
        {
            return request.RoomLines[0].RoomId ?? request.AssignedRoomId;
        }

        return null;
    }

    private static void ValidateConfirmRequest(Guid bookingId, ConfirmReservationRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (bookingId == Guid.Empty) errors["bookingId"] = ["Booking id is required."];
        ValidatePayment(new NewReservationPaymentInput
        {
            PaymentStatus = request.PaymentStatus,
            PaymentMethodId = request.PaymentMethodId,
            Amount = request.AmountPaid,
            TransactionReference = request.TransactionReference
        }, errors, "payment");
        ValidatePayment(request.Payment, errors, "payment");

        if (request.ConfirmAndCheckIn && request.AssignedRoomId is null)
        {
            errors["assignedRoomId"] = ["Physical room is required for confirm and check-in."];
        }

        if (errors.Count > 0)
        {
            throw new NewReservationValidationException("Booking confirmation request is invalid.", errors);
        }
    }

    private static void ValidatePayment(NewReservationPaymentInput? payment, Dictionary<string, string[]> errors, string prefix)
    {
        if (payment is null)
        {
            return;
        }

        if (!PaymentStatuses.Contains(payment.PaymentStatus))
        {
            errors[$"{prefix}.paymentStatus"] = ["Payment status is invalid."];
        }

        var amount = payment.PaymentAmount == 0 ? payment.Amount : payment.PaymentAmount;
        if (amount < 0)
        {
            errors[$"{prefix}.amount"] = ["Payment amount cannot be negative."];
        }

        if (amount > 0 && !payment.PaymentMethodId.HasValue)
        {
            errors[$"{prefix}.paymentMethodId"] = ["Payment method is required when amount is paid."];
        }
    }

    private static void ValidateQuoteMatch(NewReservationRequest request, BookingQuoteResponse quote)
    {
        var roomTotals = BookingRoomTotals(request);
        var errors = new Dictionary<string, string[]>();
        if (quote.HotelId != request.HotelId) errors["hotelId"] = ["Quote hotel does not match the booking request."];
        if (quote.RoomTypeId != roomTotals.RoomTypeId) errors["roomTypeId"] = ["Quote room type does not match the booking request."];
        if (quote.RatePlanId != roomTotals.RatePlanId) errors["ratePlanId"] = ["Quote rate plan does not match the booking request."];
        if (quote.CheckInDate != request.CheckInDate || quote.CheckoutDate != request.CheckoutDate)
        {
            errors["dates"] = ["Quote dates do not match the booking request."];
        }

        if (quote.Rooms != roomTotals.Rooms || quote.Adults != request.Adults || quote.Children != request.Children || quote.ExtraBeds != roomTotals.ExtraBeds)
        {
            errors["occupancy"] = ["Quote occupancy does not match the booking request."];
        }

        if (request.RoomLines.Count > 0)
        {
            ValidateQuoteRoomLines(request.RoomLines, quote.RoomLines, errors);
        }

        if (request.Payment is not null && request.Payment.Amount > quote.GrandTotalAmount)
        {
            errors["payment.amount"] = ["Payment amount cannot exceed grand total."];
        }

        var paidAmount = request.Payment is null
            ? 0m
            : request.Payment.PaymentAmount == 0 ? request.Payment.Amount : request.Payment.PaymentAmount;
        if (IsConfirming(request) && quote.AdvanceRequiredAmount > 0m && paidAmount < quote.AdvanceRequiredAmount)
        {
            errors["payment.amount"] = [$"Advance payment of {quote.AdvanceRequiredAmount:0.00} is required before confirming."];
        }

        if (errors.Count > 0)
        {
            throw new NewReservationConflictException("Booking request conflicts with the latest quote or hotel policy.", errors);
        }
    }

    private static void ValidateQuoteRoomLines(
        IReadOnlyList<NewReservationRoomLineInput> requestLines,
        IReadOnlyList<BookingQuoteRoomLineResponse> quoteLines,
        Dictionary<string, string[]> errors)
    {
        if (quoteLines.Count != requestLines.Count)
        {
            errors["roomLines"] = ["Quote room lines do not match the booking request."];
            return;
        }

        for (var index = 0; index < requestLines.Count; index++)
        {
            var requestLine = requestLines[index];
            var quoteLine = quoteLines.FirstOrDefault(line => line.LineIndex == index) ?? quoteLines[index];
            var prefix = $"roomLines[{index}]";

            if (quoteLine.RoomTypeId != requestLine.RoomTypeId)
            {
                errors[$"{prefix}.roomTypeId"] = ["Quote room type does not match this room line."];
            }

            if (quoteLine.RatePlanId != requestLine.RatePlanId)
            {
                errors[$"{prefix}.ratePlanId"] = ["Quote rate plan does not match this room line."];
            }

            if (quoteLine.Rooms != Math.Max(1, requestLine.NumberOfRooms)
                || quoteLine.Adults != Math.Max(1, requestLine.Adults)
                || quoteLine.Children != Math.Max(0, requestLine.Children)
                || quoteLine.ExtraBeds != Math.Max(0, requestLine.ExtraBedCount))
            {
                errors[$"{prefix}.occupancy"] = ["Quote occupancy does not match this room line."];
            }
        }
    }

    private static NewReservationCreateCommand BuildCreateCommand(NewReservationRequest request, BookingQuoteResponse quote, Guid actorUserId)
    {
        var roomTotals = BookingRoomTotals(request);
        return new NewReservationCreateCommand
        {
            BookingId = Guid.NewGuid(),
            HotelId = request.HotelId,
            ActorUserId = actorUserId,
            BookingType = request.BookingType.Trim(),
            BookingSourceId = request.BookingSourceId,
            CorporateCustomerId = request.CorporateCustomerId,
            TravelAgentId = request.TravelAgentId,
            SourceReferenceNumber = Normalize(request.SourceReferenceNumber),
            RoomTypeId = roomTotals.RoomTypeId,
            RatePlanId = roomTotals.RatePlanId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            ExpectedArrivalTime = request.ExpectedArrivalTime,
            Adults = request.Adults,
            Children = request.Children,
            Infants = request.Infants,
            Rooms = roomTotals.Rooms,
            TotalRooms = roomTotals.Rooms,
            ExtraBeds = roomTotals.ExtraBeds,
            QuoteId = Normalize(request.QuoteId) ?? quote.QuoteId,
            AvailabilityOptionId = Normalize(request.AvailabilityOptionId),
            PromoCodeId = request.PromoCodeId,
            PromoCode = Normalize(request.PromoCode),
            CancellationPolicyId = request.CancellationPolicyId,
            NoShowPolicyId = request.NoShowPolicyId,
            PaymentOption = request.PaymentOption.Trim(),
            SpecialRequests = Normalize(request.SpecialRequests),
            SpecialRequest = Normalize(request.SpecialRequest),
            Remarks = Normalize(request.Remarks),
            BookingAction = request.BookingAction.Trim(),
            ConfirmBooking = request.ConfirmBooking,
            SendEmail = request.SendEmail,
            SendSms = request.SendSms,
            SendWhatsApp = request.SendWhatsApp,
            HoldExpiresOnUtc = request.HoldExpiresOnUtc,
            AssignedRoomId = BookingAssignedRoomId(request),
            Customer = new NewReservationCustomerCommand
            {
                CustomerId = request.Customer.CustomerId,
                CustomerTypeId = request.Customer.CustomerTypeId,
                LinkedUserId = request.Customer.LinkedUserId,
                CustomerCode = Normalize(request.Customer.CustomerCode),
                FirstName = request.Customer.FirstName.Trim(),
                LastName = Normalize(request.Customer.LastName),
                CompanyName = Normalize(request.Customer.CompanyName),
                Phone = Normalize(request.Customer.Phone) ?? Normalize(request.Customer.MobileNumber) ?? string.Empty,
                MobileNumber = Normalize(request.Customer.MobileNumber) ?? Normalize(request.Customer.Phone) ?? string.Empty,
                Email = Normalize(request.Customer.Email),
                IdProofType = Normalize(request.Customer.IdProofType),
                IdProofNumber = Normalize(request.Customer.IdProofNumber),
                TaxRegistrationNumber = Normalize(request.Customer.TaxRegistrationNumber),
                BillingName = Normalize(request.Customer.BillingName),
                BillingAddress = Normalize(request.Customer.BillingAddress),
                IsVip = request.Customer.IsVip
            },
            Guests = request.Guests.Select(x => new NewReservationGuestCommand
            {
                GuestInputId = x.GuestInputId,
                GuestId = x.GuestId,
                GuestTypeId = x.GuestTypeId,
                GuestCategoryId = x.GuestCategoryId,
                FirstName = x.FirstName.Trim(),
                LastName = Normalize(x.LastName),
                Age = x.Age,
                Gender = Normalize(x.Gender),
                DateOfBirth = x.DateOfBirth,
                IsPrimary = x.IsPrimary,
                IsPrimaryGuest = x.IsPrimaryGuest,
                IsBooker = x.IsBooker,
                IsPayer = x.IsPayer,
                AgeAtCheckIn = x.Age,
                IdentityVerified = x.IdentityVerified,
                Phone = Normalize(x.Phone),
                MobileNumber = Normalize(x.MobileNumber) ?? Normalize(x.Phone),
                Email = Normalize(x.Email),
                IdProofType = Normalize(x.IdProofType),
                IdProofNumber = Normalize(x.IdProofNumber),
                RoomLineIndex = x.RoomLineIndex,
                RoomLineNumber = x.RoomLineNumber,
                Nationality = Normalize(x.Nationality),
                AddressLine = Normalize(x.AddressLine),
                City = Normalize(x.City),
                State = Normalize(x.State),
                Country = Normalize(x.Country),
                PostalCode = Normalize(x.PostalCode),
                IsVip = x.IsVip,
                Preferences = Normalize(x.Preferences),
                Remarks = Normalize(x.Remarks),
                Documents = x.Documents.Select(document => new NewReservationGuestDocumentCommand
                {
                    GuestInputId = document.GuestInputId == 0 ? x.GuestInputId : document.GuestInputId,
                    GuestId = document.GuestId ?? x.GuestId,
                    DocumentTypeId = document.DocumentTypeId,
                    DocumentNumber = document.DocumentNumber.Trim(),
                    IssuingCountry = Normalize(document.IssuingCountry),
                    IssueDate = document.IssueDate,
                    ExpiryDate = document.ExpiryDate,
                    FileName = Normalize(document.FileName),
                    FileUrl = Normalize(document.FileUrl),
                    FileStoragePath = Normalize(document.FileStoragePath),
                    IsVerified = document.IsVerified,
                    VerifiedBy = document.VerifiedBy,
                    VerifiedOnUtc = document.VerifiedOnUtc
                }).ToList()
            }).ToList(),
            RoomLines = BuildRoomLineCommands(request, quote),
            DailyRates = BuildDailyRateCommands(request, quote),
            Payment = request.Payment is null ? null : new NewReservationPaymentCommand
            {
                PaymentStatus = NormalizePaymentStatus(request.Payment.PaymentStatus),
                PaymentMethodId = request.Payment.PaymentMethodId,
                Amount = request.Payment.Amount,
                PaymentType = request.Payment.PaymentType,
                PaymentDirection = request.Payment.PaymentDirection,
                PaymentAmount = request.Payment.PaymentAmount == 0 ? request.Payment.Amount : request.Payment.PaymentAmount,
                CurrencyCode = request.Payment.CurrencyCode,
                PaymentMode = request.Payment.PaymentMode,
                ReceiptNumber = Normalize(request.Payment.ReceiptNumber),
                TransactionReference = Normalize(request.Payment.TransactionReference),
                GatewayTransactionId = Normalize(request.Payment.GatewayTransactionId),
                PaidOnUtc = request.Payment.PaidOnUtc,
                Remarks = Normalize(request.Payment.Remarks)
            },
            Amounts = new NewReservationAmountCommand
            {
                CurrencyCode = quote.CurrencyCode,
                RoomCharges = quote.RoomCharges,
                ExtraAdultAmount = quote.ExtraAdultAmount,
                ExtraChildAmount = quote.ExtraChildAmount,
                ExtraBedAmount = quote.ExtraBedAmount,
                DiscountAmount = quote.DiscountAmount,
                TaxAmount = quote.TaxAmount,
                GrandTotalAmount = quote.GrandTotalAmount,
                AdvanceRequiredAmount = quote.AdvanceRequiredAmount,
                BalanceAmount = quote.BalanceAmount
            }
        };
    }

    private static IReadOnlyList<NewReservationRoomLineCommand> BuildRoomLineCommands(NewReservationRequest request, BookingQuoteResponse quote)
    {
        var sourceLines = request.RoomLines.Count == 0
            ? [new NewReservationRoomLineInput
            {
                LineNumber = 1,
                RoomTypeId = request.RoomTypeId,
                RatePlanId = request.RatePlanId,
                NumberOfRooms = request.Rooms,
                Adults = request.Adults,
                Children = request.Children,
                ExtraBedRequired = request.ExtraBeds > 0,
                ExtraBedCount = request.ExtraBeds
            }]
            : request.RoomLines;

        if (quote.RoomLines.Count > 0)
        {
            return sourceLines.Select((line, index) =>
            {
                var quoteLine = quote.RoomLines.FirstOrDefault(x => x.LineIndex == index) ?? quote.RoomLines[index];
                var lineRooms = Math.Max(1, line.NumberOfRooms);
                return new NewReservationRoomLineCommand
                {
                    LineIndex = index,
                    LineNumber = line.LineNumber == 0 ? index + 1 : line.LineNumber,
                    RoomTypeId = line.RoomTypeId,
                    RatePlanId = line.RatePlanId,
                    RoomId = line.RoomId ?? (sourceLines.Count == 1 ? request.AssignedRoomId : null),
                    Rooms = lineRooms,
                    NumberOfRooms = lineRooms,
                    Adults = line.Adults,
                    Children = line.Children,
                    ExtraBeds = line.ExtraBedCount,
                    ExtraBedRequired = line.ExtraBedRequired,
                    ExtraBedCount = line.ExtraBedCount,
                    RoomPreference = Normalize(line.RoomPreference),
                    BaseAmount = quoteLine.RoomCharges,
                    ExtraAdultAmount = quoteLine.ExtraAdultAmount,
                    ExtraChildAmount = quoteLine.ExtraChildAmount,
                    ExtraBedAmount = quoteLine.ExtraBedAmount,
                    DiscountAmount = quoteLine.DiscountAmount,
                    TaxAmount = quoteLine.TaxAmount,
                    LineTotalAmount = quoteLine.LineTotalAmount
                };
            }).ToList();
        }

        var lineTotal = quote.RoomCharges + quote.ExtraAdultAmount + quote.ExtraChildAmount + quote.ExtraBedAmount - quote.DiscountAmount + quote.TaxAmount;
        var totalRooms = Math.Max(1, sourceLines.Sum(line => Math.Max(1, line.NumberOfRooms)));
        var allocatedLineTotal = 0m;
        var commands = new List<NewReservationRoomLineCommand>(sourceLines.Count);
        for (var index = 0; index < sourceLines.Count; index++)
        {
            var line = sourceLines[index];
            var lineRooms = Math.Max(1, line.NumberOfRooms);
            var allocatedTotal = index == sourceLines.Count - 1
                ? Money(lineTotal - allocatedLineTotal)
                : Money(lineTotal * lineRooms / totalRooms);
            allocatedLineTotal += allocatedTotal;

            commands.Add(new NewReservationRoomLineCommand
            {
                LineIndex = index,
                LineNumber = line.LineNumber == 0 ? index + 1 : line.LineNumber,
                RoomTypeId = line.RoomTypeId,
                RatePlanId = line.RatePlanId,
                RoomId = line.RoomId ?? (sourceLines.Count == 1 ? request.AssignedRoomId : null),
                Rooms = lineRooms,
                NumberOfRooms = lineRooms,
                Adults = line.Adults,
                Children = line.Children,
                ExtraBeds = line.ExtraBedCount,
                ExtraBedRequired = line.ExtraBedRequired,
                ExtraBedCount = line.ExtraBedCount,
                RoomPreference = Normalize(line.RoomPreference),
                BaseAmount = allocatedTotal,
                ExtraAdultAmount = 0,
                ExtraChildAmount = 0,
                ExtraBedAmount = 0,
                DiscountAmount = 0,
                TaxAmount = 0,
                LineTotalAmount = allocatedTotal
            });
        }

        return commands;
    }

    private static IReadOnlyList<NewReservationDailyRateCommand> BuildDailyRateCommands(NewReservationRequest request, BookingQuoteResponse quote)
    {
        var sourceLines = request.RoomLines.Count == 0
            ? [new NewReservationRoomLineInput
            {
                LineNumber = 1,
                RoomTypeId = request.RoomTypeId,
                RatePlanId = request.RatePlanId,
                NumberOfRooms = request.Rooms,
                Adults = request.Adults,
                Children = request.Children,
                ExtraBedRequired = request.ExtraBeds > 0,
                ExtraBedCount = request.ExtraBeds
            }]
            : request.RoomLines;

        if (quote.RoomLines.Count > 0)
        {
            var lineCommands = new List<NewReservationDailyRateCommand>();
            foreach (var quoteLine in quote.RoomLines.OrderBy(x => x.LineIndex))
            {
                foreach (var night in quoteLine.NightlyBreakdown)
                {
                    lineCommands.Add(new NewReservationDailyRateCommand
                    {
                        LineIndex = quoteLine.LineIndex,
                        LineNumber = quoteLine.LineNumber == 0 ? quoteLine.LineIndex + 1 : quoteLine.LineNumber,
                        RateDate = night.Date,
                        StayDate = night.Date,
                        BaseRate = night.BaseRate,
                        RoomCharge = night.RoomCharge,
                        RoomRate = night.BaseRate,
                        ExtraAdultAmount = night.ExtraAdultAmount,
                        ExtraChildAmount = night.ExtraChildAmount,
                        ExtraBedAmount = night.ExtraBedAmount,
                        ExtraAdultRate = night.ExtraAdultRate,
                        ExtraChildRate = night.ExtraChildRate,
                        ExtraBedRate = night.ExtraBedRate,
                        DiscountAmount = night.DiscountAmount,
                        TaxProfileId = night.TaxProfileId,
                        TaxPercentage = night.RoomCharge == 0 ? 0 : Math.Round((night.TaxAmount / night.RoomCharge) * 100m, 4, MidpointRounding.AwayFromZero),
                        TaxAmount = night.TaxAmount,
                        TotalAmount = night.TotalAmount
                    });
                }
            }

            return lineCommands;
        }

        var totalRooms = Math.Max(1, sourceLines.Sum(line => Math.Max(1, line.NumberOfRooms)));
        var commands = new List<NewReservationDailyRateCommand>(quote.NightlyBreakdown.Count * sourceLines.Count);

        foreach (var night in quote.NightlyBreakdown)
        {
            var allocatedRoomCharge = 0m;
            var allocatedExtraAdult = 0m;
            var allocatedExtraChild = 0m;
            var allocatedExtraBed = 0m;
            var allocatedDiscount = 0m;
            var allocatedTax = 0m;
            var allocatedTotal = 0m;

            for (var index = 0; index < sourceLines.Count; index++)
            {
                var line = sourceLines[index];
                var lineRooms = Math.Max(1, line.NumberOfRooms);
                var roomCharge = Allocate(night.RoomCharge, index, sourceLines.Count, lineRooms, totalRooms, ref allocatedRoomCharge);
                var extraAdult = Allocate(night.ExtraAdultAmount, index, sourceLines.Count, lineRooms, totalRooms, ref allocatedExtraAdult);
                var extraChild = Allocate(night.ExtraChildAmount, index, sourceLines.Count, lineRooms, totalRooms, ref allocatedExtraChild);
                var extraBed = Allocate(night.ExtraBedAmount, index, sourceLines.Count, lineRooms, totalRooms, ref allocatedExtraBed);
                var discount = Allocate(night.DiscountAmount, index, sourceLines.Count, lineRooms, totalRooms, ref allocatedDiscount);
                var tax = Allocate(night.TaxAmount, index, sourceLines.Count, lineRooms, totalRooms, ref allocatedTax);
                var total = Allocate(night.TotalAmount, index, sourceLines.Count, lineRooms, totalRooms, ref allocatedTotal);

                commands.Add(new NewReservationDailyRateCommand
                {
                    LineIndex = index,
                    LineNumber = line.LineNumber == 0 ? index + 1 : line.LineNumber,
                    RateDate = night.Date,
                    StayDate = night.Date,
                    BaseRate = night.BaseRate,
                    RoomCharge = roomCharge,
                    RoomRate = night.BaseRate,
                    ExtraAdultAmount = extraAdult,
                    ExtraChildAmount = extraChild,
                    ExtraBedAmount = extraBed,
                    ExtraAdultRate = night.ExtraAdultRate,
                    ExtraChildRate = night.ExtraChildRate,
                    ExtraBedRate = night.ExtraBedRate,
                    DiscountAmount = discount,
                    TaxProfileId = night.TaxProfileId,
                    TaxPercentage = roomCharge == 0 ? 0 : Math.Round((tax / roomCharge) * 100m, 4, MidpointRounding.AwayFromZero),
                    TaxAmount = tax,
                    TotalAmount = total
                });
            }
        }

        return commands;

        static decimal Allocate(decimal total, int index, int count, int lineRooms, int totalRooms, ref decimal allocated)
        {
            var amount = index == count - 1
                ? Money(total - allocated)
                : Money(total * lineRooms / totalRooms);
            allocated += amount;
            return amount;
        }
    }

    private static NewReservationResponse MapCreateResponse(NewReservationCreateResult result, BookingQuoteResponse quote)
    {
        var nights = Math.Max(0, result.CheckoutDate.DayNumber - result.CheckInDate.DayNumber);
        return new NewReservationResponse
        {
            BookingId = result.BookingId,
            BookingNumber = result.BookingNumber,
            HotelId = result.HotelId,
            CustomerId = result.CustomerId,
            PrimaryGuestId = result.PrimaryGuestId,
            BookingStatus = result.BookingStatus,
            PaymentStatus = result.PaymentStatus,
            CheckInDate = result.CheckInDate,
            CheckoutDate = result.CheckoutDate,
            Nights = nights,
            TotalNights = nights,
            CurrencyCode = result.Amounts.CurrencyCode,
            SubTotalAmount = result.Amounts.RoomCharges + result.Amounts.ExtraAdultAmount + result.Amounts.ExtraChildAmount + result.Amounts.ExtraBedAmount,
            RoomCharges = result.Amounts.RoomCharges,
            ExtraAdultAmount = result.Amounts.ExtraAdultAmount,
            ExtraChildAmount = result.Amounts.ExtraChildAmount,
            ExtraBedAmount = result.Amounts.ExtraBedAmount,
            DiscountAmount = result.Amounts.DiscountAmount,
            TaxAmount = result.Amounts.TaxAmount,
            GrandTotalAmount = result.Amounts.GrandTotalAmount,
            AdvanceRequiredAmount = result.Amounts.AdvanceRequiredAmount,
            BalanceAmount = result.Amounts.BalanceAmount,
            AmountPaid = result.AmountPaid,
            PaidAmount = result.PaidAmount == 0 ? result.AmountPaid : result.PaidAmount,
            RefundDueAmount = result.RefundDueAmount,
            HoldExpiresOnUtc = result.HoldExpiresOnUtc,
            RoomLines = result.RoomLines.Select(x => new NewReservationRoomLineResponse
            {
                BookingRoomLineId = x.BookingRoomLineId,
                Id = x.Id == Guid.Empty ? x.BookingRoomLineId : x.Id,
                LineNumber = x.LineNumber,
                RoomTypeId = x.RoomTypeId,
                RatePlanId = x.RatePlanId,
                RoomId = x.RoomId,
                Rooms = x.Rooms,
                NumberOfRooms = x.NumberOfRooms == 0 ? x.Rooms : x.NumberOfRooms,
                Adults = x.Adults,
                Children = x.Children,
                ExtraBeds = x.ExtraBeds,
                LineTotalAmount = x.LineTotalAmount
            }).ToList(),
            Guests = result.Guests.Select(x => new NewReservationGuestResponse
            {
                GuestId = x.GuestId,
                FirstName = x.FirstName,
                LastName = x.LastName,
                IsPrimary = x.IsPrimary,
                IsPrimaryGuest = x.IsPrimaryGuest || x.IsPrimary,
                RoomLineIndex = x.RoomLineIndex,
                RoomLineNumber = x.RoomLineNumber,
                Documents = x.Documents.Select(document => new NewReservationGuestDocumentResponse
                {
                    Id = document.Id,
                    DocumentTypeId = document.DocumentTypeId,
                    MaskedDocumentNumber = document.MaskedDocumentNumber,
                    Status = document.Status
                }).ToList()
            }).ToList(),
            Payments = result.Payments.Select(payment => new NewReservationPaymentResponse
            {
                BookingPaymentId = payment.BookingPaymentId,
                Id = payment.Id,
                PaymentStatus = payment.PaymentStatus,
                PaymentType = payment.PaymentType,
                PaymentMode = payment.PaymentMode,
                Amount = payment.Amount,
                PaymentAmount = payment.PaymentAmount,
                TransactionReference = payment.TransactionReference
            }).ToList(),
            Message = "Reservation created successfully."
        };
    }

    private static string NormalizePaymentStatus(string? status) =>
        string.IsNullOrWhiteSpace(status) ? "Unpaid" : status.Trim();

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsConfirming(NewReservationRequest request) =>
        request.ConfirmBooking &&
        (request.BookingAction.Equals("ConfirmBooking", StringComparison.OrdinalIgnoreCase) ||
         request.BookingAction.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase));

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}

public sealed class NewReservationValidationException : Exception
{
    public NewReservationValidationException(string message, Dictionary<string, string[]> errors) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }
}

public sealed class NewReservationConflictException : Exception
{
    public NewReservationConflictException(string message, Dictionary<string, string[]>? errors = null) : base(message) =>
        Errors = errors ?? new Dictionary<string, string[]>();

    public Dictionary<string, string[]> Errors { get; }
}

public sealed class NewReservationNotFoundException : Exception
{
    public NewReservationNotFoundException(string message) : base(message)
    {
    }
}
