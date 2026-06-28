using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AtithiSuite.Application.Services;

public interface IBookingQuoteService
{
    Task<BookingQuoteResponse> QuoteAsync(BookingQuoteRequest request, CancellationToken cancellationToken = default);
}

public sealed class BookingQuoteService : IBookingQuoteService
{
    private readonly IBookingQuoteRepository _repository;
    private readonly ILogger<BookingQuoteService> _logger;

    public BookingQuoteService(IBookingQuoteRepository repository, ILogger<BookingQuoteService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<BookingQuoteResponse> QuoteAsync(BookingQuoteRequest request, CancellationToken cancellationToken = default)
    {
        var roomLines = NormalizeRoomLines(request);
        return roomLines.Count > 0
            ? await QuoteCompositeAsync(request, roomLines, cancellationToken)
            : await QuoteSingleAsync(request, cancellationToken);
    }

    private async Task<BookingQuoteResponse> QuoteSingleAsync(BookingQuoteRequest request, CancellationToken cancellationToken)
    {
        ValidateRequestShape(request);

        var nights = ExpandStayedNights(request.CheckInDate, request.CheckoutDate);
        var data = await _repository.GetQuoteDataAsync(
            request.HotelId,
            request.RoomTypeId,
            request.RatePlanId,
            request.CheckInDate,
            request.CheckoutDate,
            request.PromoCode,
            cancellationToken);

        ValidateSelectedRecords(request, data);
        ValidateHotelStayRules(request, nights.Count, data.OperationalSettings, data.BookingPolicySettings);
        ValidateOccupancy(request, data.RoomType!);

        var rateRows = data.RateCalendars
            .Where(x => IsActive(x.Status) && !x.StopSell)
            .ToDictionary(x => x.RateDate, x => x);

        var errors = new Dictionary<string, string[]>();
        if (!nights.All(rateRows.ContainsKey))
        {
            errors["dates"] = ["One or more stayed nights are not bookable for the selected rate plan."];
        }

        if (!StayLengthFits(nights.Count, data.RatePlan!.MinimumStayNights, data.RatePlan.MaximumStayNights))
        {
            errors["stay"] = ["Selected rate plan does not allow this stay length."];
        }

        if (nights.Any(date => rateRows.ContainsKey(date) && !StayLengthFits(nights.Count, rateRows[date].MinimumStayNights, rateRows[date].MaximumStayNights)))
        {
            errors["stay"] = ["One or more stayed nights do not allow this stay length."];
        }

        if (errors.Count > 0)
        {
            throw new BookingQuoteValidationException("Booking quote request is invalid.", errors);
        }

        var occupancy = CalculateChargeableOccupancy(request, data.RoomType!);
        var nightlyBreakdown = BuildNightlyBreakdown(request, nights, rateRows, data.TaxProfiles, occupancy);
        var grossBeforeDiscount = Money(nightlyBreakdown.Sum(x => x.RoomCharge + x.ExtraAdultAmount + x.ExtraChildAmount + x.ExtraBedAmount));
        var promo = BuildPromoEvaluation(request.PromoCode, data.PromoCode, data.RoomType!, data.RatePlan!, grossBeforeDiscount);
        var discount = promo?.DiscountAmount ?? 0m;
        AllocateDiscountAndTax(nightlyBreakdown, discount, grossBeforeDiscount, data.TaxProfiles);

        var roomCharges = Money(nightlyBreakdown.Sum(x => x.RoomCharge));
        var extraAdultAmount = Money(nightlyBreakdown.Sum(x => x.ExtraAdultAmount));
        var extraChildAmount = Money(nightlyBreakdown.Sum(x => x.ExtraChildAmount));
        var extraBedAmount = Money(nightlyBreakdown.Sum(x => x.ExtraBedAmount));
        var taxAmount = Money(nightlyBreakdown.Sum(x => x.TaxAmount));
        var grandTotal = Math.Max(0m, Money(grossBeforeDiscount - discount + taxAmount));
        var advanceRequired = CalculateAdvanceRequired(grandTotal, data.BillingSettings);

        var response = new BookingQuoteResponse
        {
            QuoteId = QuoteId(request, roomCharges, extraAdultAmount, extraChildAmount, extraBedAmount, discount, taxAmount, grandTotal, advanceRequired),
            HotelId = request.HotelId,
            RoomTypeId = request.RoomTypeId,
            RatePlanId = request.RatePlanId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            Nights = nights.Count,
            Rooms = request.Rooms,
            Adults = request.Adults,
            Children = request.Children,
            ExtraBeds = request.ExtraBeds,
            CurrencyCode = data.Hotel?.DefaultCurrencyCode ?? "INR",
            RoomCharges = roomCharges,
            ExtraAdultAmount = extraAdultAmount,
            ExtraChildAmount = extraChildAmount,
            ExtraBedAmount = extraBedAmount,
            DiscountAmount = discount,
            TaxAmount = taxAmount,
            GrandTotalAmount = grandTotal,
            AdvanceRequiredAmount = advanceRequired,
            BalanceAmount = Money(grandTotal - advanceRequired),
            Promo = promo,
            CancellationPolicy = BuildPolicySummary(data.RatePlan!, data, false),
            NoShowPolicy = BuildPolicySummary(data.RatePlan!, data, true),
            NightlyBreakdown = nightlyBreakdown,
        };

        _logger.LogInformation(
            "Booking quote calculated for hotel {HotelId}, room type {RoomTypeId}, rate plan {RatePlanId}, nights {Nights}, rooms {Rooms}, promo submitted {PromoSubmitted}",
            request.HotelId,
            request.RoomTypeId,
            request.RatePlanId,
            nights.Count,
            request.Rooms,
            !string.IsNullOrWhiteSpace(request.PromoCode));

        return response;
    }

    private async Task<BookingQuoteResponse> QuoteCompositeAsync(
        BookingQuoteRequest request,
        IReadOnlyList<BookingQuoteRoomLineRequest> roomLines,
        CancellationToken cancellationToken)
    {
        ValidateCompositeRequestShape(request, roomLines);

        var lineQuotes = new List<BookingQuoteResponse>(roomLines.Count);
        for (var index = 0; index < roomLines.Count; index++)
        {
            var line = roomLines[index];
            try
            {
                lineQuotes.Add(await QuoteSingleAsync(new BookingQuoteRequest
                {
                    HotelId = request.HotelId,
                    RoomTypeId = line.RoomTypeId,
                    RatePlanId = line.RatePlanId,
                    CheckInDate = request.CheckInDate,
                    CheckoutDate = request.CheckoutDate,
                    Adults = line.Adults,
                    Children = line.Children,
                    Rooms = NormalizedLineRooms(line),
                    ExtraBeds = line.ExtraBeds,
                    PromoCode = request.PromoCode,
                    AvailabilityOptionId = line.AvailabilityOptionId ?? (roomLines.Count == 1 ? request.AvailabilityOptionId : null)
                }, cancellationToken));
            }
            catch (BookingQuoteValidationException ex)
            {
                throw new BookingQuoteValidationException(
                    "Booking quote request is invalid.",
                    PrefixLineErrors(index, ex.Errors));
            }
        }

        var firstQuote = lineQuotes[0];
        var roomLineResponses = lineQuotes
            .Select((quote, index) => MapLineQuote(roomLines[index], quote, index))
            .ToList();
        var roomCharges = Money(lineQuotes.Sum(x => x.RoomCharges));
        var extraAdultAmount = Money(lineQuotes.Sum(x => x.ExtraAdultAmount));
        var extraChildAmount = Money(lineQuotes.Sum(x => x.ExtraChildAmount));
        var extraBedAmount = Money(lineQuotes.Sum(x => x.ExtraBedAmount));
        var discountAmount = Money(lineQuotes.Sum(x => x.DiscountAmount));
        var taxAmount = Money(lineQuotes.Sum(x => x.TaxAmount));
        var grandTotal = Money(lineQuotes.Sum(x => x.GrandTotalAmount));
        var advanceRequired = Money(lineQuotes.Sum(x => x.AdvanceRequiredAmount));

        return new BookingQuoteResponse
        {
            QuoteId = CompositeQuoteId(lineQuotes),
            HotelId = request.HotelId,
            RoomTypeId = firstQuote.RoomTypeId,
            RatePlanId = firstQuote.RatePlanId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            Nights = firstQuote.Nights,
            Rooms = roomLineResponses.Sum(x => x.Rooms),
            Adults = roomLineResponses.Sum(x => x.Adults),
            Children = roomLineResponses.Sum(x => x.Children),
            ExtraBeds = roomLineResponses.Sum(x => x.ExtraBeds),
            CurrencyCode = firstQuote.CurrencyCode,
            RoomCharges = roomCharges,
            ExtraAdultAmount = extraAdultAmount,
            ExtraChildAmount = extraChildAmount,
            ExtraBedAmount = extraBedAmount,
            DiscountAmount = discountAmount,
            TaxAmount = taxAmount,
            GrandTotalAmount = grandTotal,
            AdvanceRequiredAmount = advanceRequired,
            BalanceAmount = Money(grandTotal - advanceRequired),
            Promo = CompositePromo(lineQuotes),
            CancellationPolicy = CompositePolicy(lineQuotes.Select(x => x.CancellationPolicy), "Mixed cancellation policies", "Cancellation policies vary by room line. Review each selected room before confirming."),
            NoShowPolicy = CompositePolicy(lineQuotes.Select(x => x.NoShowPolicy), "Mixed no-show policies", "No-show policies vary by room line. Review each selected room before confirming."),
            NightlyBreakdown = CombineNightlyBreakdown(lineQuotes),
            RoomLines = roomLineResponses,
            Message = "Multi-room quote calculated successfully."
        };
    }

    private static IReadOnlyList<BookingQuoteRoomLineRequest> NormalizeRoomLines(BookingQuoteRequest request) =>
        request.RoomLines
            .Select((line, index) => new BookingQuoteRoomLineRequest
            {
                LineNumber = line.LineNumber <= 0 ? index + 1 : line.LineNumber,
                RoomTypeId = line.RoomTypeId,
                RatePlanId = line.RatePlanId,
                Rooms = NormalizedLineRooms(line),
                NumberOfRooms = NormalizedLineRooms(line),
                Adults = line.Adults,
                Children = line.Children,
                ExtraBeds = line.ExtraBeds,
                AvailabilityOptionId = line.AvailabilityOptionId
            })
            .ToList();

    private static int NormalizedLineRooms(BookingQuoteRoomLineRequest line) =>
        line.NumberOfRooms > 0 ? line.NumberOfRooms : line.Rooms;

    private static void ValidateCompositeRequestShape(BookingQuoteRequest request, IReadOnlyList<BookingQuoteRoomLineRequest> roomLines)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.HotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (request.CheckInDate == default) errors["checkInDate"] = ["Check-in date is required."];
        if (request.CheckoutDate == default) errors["checkoutDate"] = ["Checkout date is required."];
        if (request.CheckoutDate <= request.CheckInDate) errors["checkoutDate"] = ["Checkout date must be after check-in date."];

        for (var index = 0; index < roomLines.Count; index++)
        {
            var line = roomLines[index];
            if (line.RoomTypeId == Guid.Empty) errors[$"roomLines[{index}].roomTypeId"] = ["Room type is required."];
            if (line.RatePlanId == Guid.Empty) errors[$"roomLines[{index}].ratePlanId"] = ["Rate plan is required."];
            if (NormalizedLineRooms(line) <= 0) errors[$"roomLines[{index}].rooms"] = ["Rooms must be greater than zero."];
            if (line.Adults <= 0) errors[$"roomLines[{index}].adults"] = ["Adults must be greater than zero."];
            if (line.Children < 0) errors[$"roomLines[{index}].children"] = ["Children cannot be negative."];
            if (line.ExtraBeds < 0) errors[$"roomLines[{index}].extraBeds"] = ["Extra beds cannot be negative."];
        }

        var adults = roomLines.Sum(x => Math.Max(0, x.Adults));
        var children = roomLines.Sum(x => Math.Max(0, x.Children));
        var rooms = roomLines.Sum(x => Math.Max(0, NormalizedLineRooms(x)));
        var extraBeds = roomLines.Sum(x => Math.Max(0, x.ExtraBeds));
        if (request.Adults > 0 && request.Adults != adults) errors["adults"] = ["Adults must match the selected room lines."];
        if (request.Children > 0 && request.Children != children) errors["children"] = ["Children must match the selected room lines."];
        if (request.Rooms > 0 && request.Rooms != rooms) errors["rooms"] = ["Rooms must match the selected room lines."];
        if (request.ExtraBeds > 0 && request.ExtraBeds != extraBeds) errors["extraBeds"] = ["Extra beds must match the selected room lines."];

        if (errors.Count > 0)
        {
            throw new BookingQuoteValidationException("Booking quote request is invalid.", errors);
        }
    }

    private static Dictionary<string, string[]> PrefixLineErrors(int lineIndex, Dictionary<string, string[]> errors) =>
        errors.ToDictionary(
            pair => $"roomLines[{lineIndex}].{pair.Key}",
            pair => pair.Value);

    private static BookingQuoteRoomLineResponse MapLineQuote(BookingQuoteRoomLineRequest line, BookingQuoteResponse quote, int index) => new()
    {
        LineIndex = index,
        LineNumber = line.LineNumber <= 0 ? index + 1 : line.LineNumber,
        RoomTypeId = quote.RoomTypeId,
        RatePlanId = quote.RatePlanId,
        Rooms = quote.Rooms,
        NumberOfRooms = quote.Rooms,
        Adults = quote.Adults,
        Children = quote.Children,
        ExtraBeds = quote.ExtraBeds,
        CurrencyCode = quote.CurrencyCode,
        RoomCharges = quote.RoomCharges,
        ExtraAdultAmount = quote.ExtraAdultAmount,
        ExtraChildAmount = quote.ExtraChildAmount,
        ExtraBedAmount = quote.ExtraBedAmount,
        DiscountAmount = quote.DiscountAmount,
        TaxAmount = quote.TaxAmount,
        LineTotalAmount = quote.GrandTotalAmount,
        CancellationPolicy = quote.CancellationPolicy,
        NoShowPolicy = quote.NoShowPolicy,
        NightlyBreakdown = quote.NightlyBreakdown
    };

    private static string CompositeQuoteId(IReadOnlyList<BookingQuoteResponse> lineQuotes) =>
        $"multi:{string.Join(";", lineQuotes.Select((quote, index) => $"{index + 1}:{quote.QuoteId}"))}";

    private static string QuoteId(
        BookingQuoteRequest request,
        decimal roomCharges,
        decimal extraAdultAmount,
        decimal extraChildAmount,
        decimal extraBedAmount,
        decimal discountAmount,
        decimal taxAmount,
        decimal grandTotal,
        decimal advanceRequired)
    {
        var payload = string.Join("|",
            request.HotelId,
            request.RoomTypeId,
            request.RatePlanId,
            request.CheckInDate.ToString("yyyy-MM-dd"),
            request.CheckoutDate.ToString("yyyy-MM-dd"),
            request.Rooms,
            request.Adults,
            request.Children,
            request.ExtraBeds,
            request.PromoCode?.Trim() ?? string.Empty,
            MoneyToken(roomCharges),
            MoneyToken(extraAdultAmount),
            MoneyToken(extraChildAmount),
            MoneyToken(extraBedAmount),
            MoneyToken(discountAmount),
            MoneyToken(taxAmount),
            MoneyToken(grandTotal),
            MoneyToken(advanceRequired));
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)))[..16].ToLowerInvariant();
        return $"{request.RoomTypeId}:{request.RatePlanId}:{request.CheckInDate:yyyy-MM-dd}:{request.CheckoutDate:yyyy-MM-dd}:{request.Rooms}:{hash}";
    }

    private static string MoneyToken(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    private static QuotePromoEvaluationSummary? CompositePromo(IReadOnlyList<BookingQuoteResponse> lineQuotes)
    {
        var promos = lineQuotes.Select(x => x.Promo).Where(x => x is not null).Select(x => x!).ToList();
        if (promos.Count == 0)
        {
            return null;
        }

        var discount = Money(promos.Sum(x => x.DiscountAmount));
        return new QuotePromoEvaluationSummary
        {
            Code = promos[0].Code,
            Applied = promos.Any(x => x.Applied),
            DiscountType = promos.Select(x => x.DiscountType).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1 ? promos[0].DiscountType : "Mixed",
            DiscountValue = promos.Select(x => x.DiscountValue).Distinct().Count() == 1 ? promos[0].DiscountValue : null,
            DiscountAmount = discount,
            Message = discount > 0m ? "Promo code applied to eligible room lines." : string.Join(" ", promos.Select(x => x.Message).Distinct())
        };
    }

    private static QuotePolicySummary? CompositePolicy(IEnumerable<QuotePolicySummary?> policies, string mixedName, string mixedSummary)
    {
        var activePolicies = policies.Where(x => x is not null).Select(x => x!).ToList();
        if (activePolicies.Count == 0)
        {
            return null;
        }

        if (activePolicies.All(x => x.Id == activePolicies[0].Id && x.Summary == activePolicies[0].Summary))
        {
            return activePolicies[0];
        }

        return new QuotePolicySummary
        {
            Name = mixedName,
            Summary = mixedSummary,
            ChargeType = "Mixed",
            RefundAllowed = activePolicies.Any(x => x.RefundAllowed),
            FreeCancellationBeforeHours = activePolicies.Min(x => x.FreeCancellationBeforeHours)
        };
    }

    private static IReadOnlyList<NightlyQuoteBreakdown> CombineNightlyBreakdown(IReadOnlyList<BookingQuoteResponse> lineQuotes) =>
        lineQuotes
            .SelectMany(x => x.NightlyBreakdown)
            .GroupBy(x => x.Date)
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var rooms = group.Sum(x => x.Rooms);
                var extraAdults = group.Sum(x => x.ExtraAdults);
                var extraChildren = group.Sum(x => x.ExtraChildren);
                var extraBeds = group.Sum(x => x.ExtraBeds);
                var roomCharge = Money(group.Sum(x => x.RoomCharge));
                var extraAdultAmount = Money(group.Sum(x => x.ExtraAdultAmount));
                var extraChildAmount = Money(group.Sum(x => x.ExtraChildAmount));
                var extraBedAmount = Money(group.Sum(x => x.ExtraBedAmount));
                var discountAmount = Money(group.Sum(x => x.DiscountAmount));
                var taxAmount = Money(group.Sum(x => x.TaxAmount));
                var taxProfileIds = group.Select(x => x.TaxProfileId).Distinct().ToList();

                return new NightlyQuoteBreakdown
                {
                    Date = group.Key,
                    BaseRate = rooms <= 0 ? 0m : Money(roomCharge / rooms),
                    Rooms = rooms,
                    RoomCharge = roomCharge,
                    ExtraAdults = extraAdults,
                    ExtraAdultRate = extraAdults <= 0 ? 0m : Money(extraAdultAmount / extraAdults),
                    ExtraAdultAmount = extraAdultAmount,
                    ExtraChildren = extraChildren,
                    ExtraChildRate = extraChildren <= 0 ? 0m : Money(extraChildAmount / extraChildren),
                    ExtraChildAmount = extraChildAmount,
                    ExtraBeds = extraBeds,
                    ExtraBedRate = extraBeds <= 0 ? 0m : Money(extraBedAmount / extraBeds),
                    ExtraBedAmount = extraBedAmount,
                    DiscountAmount = discountAmount,
                    TaxProfileId = taxProfileIds.Count == 1 ? taxProfileIds[0] : null,
                    TaxAmount = taxAmount,
                    TotalAmount = Money(group.Sum(x => x.TotalAmount))
                };
            })
            .ToList();

    public static IReadOnlyList<DateOnly> ExpandStayedNights(DateOnly checkInDate, DateOnly checkoutDate)
    {
        var nights = new List<DateOnly>();
        for (var date = checkInDate; date < checkoutDate; date = date.AddDays(1))
        {
            nights.Add(date);
        }

        return nights;
    }

    private static void ValidateRequestShape(BookingQuoteRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.HotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (request.RoomTypeId == Guid.Empty) errors["roomTypeId"] = ["Room type is required."];
        if (request.RatePlanId == Guid.Empty) errors["ratePlanId"] = ["Rate plan is required."];
        if (request.CheckInDate == default) errors["checkInDate"] = ["Check-in date is required."];
        if (request.CheckoutDate == default) errors["checkoutDate"] = ["Checkout date is required."];
        if (request.CheckoutDate <= request.CheckInDate) errors["checkoutDate"] = ["Checkout date must be after check-in date."];
        if (request.Adults <= 0) errors["adults"] = ["Adults must be greater than zero."];
        if (request.Children < 0) errors["children"] = ["Children cannot be negative."];
        if (request.Rooms <= 0) errors["rooms"] = ["Rooms must be greater than zero."];
        if (request.ExtraBeds < 0) errors["extraBeds"] = ["Extra beds cannot be negative."];

        if (errors.Count > 0)
        {
            throw new BookingQuoteValidationException("Booking quote request is invalid.", errors);
        }
    }

    private static void ValidateSelectedRecords(BookingQuoteRequest request, BookingQuoteData data)
    {
        if (data.Hotel is null || data.Hotel.IsDeleted || !data.Hotel.IsActive || !IsActive(data.Hotel.Status))
        {
            throw new BookingQuoteNotFoundException("Hotel, room type, or rate plan was not found.");
        }

        if (data.RoomType is null ||
            data.RoomType.HotelId != request.HotelId ||
            data.RoomType.IsDeleted ||
            !data.RoomType.IsActive ||
            !IsActive(data.RoomType.Status))
        {
            throw new BookingQuoteNotFoundException("Hotel, room type, or rate plan was not found.");
        }

        if (data.RatePlan is null ||
            data.RatePlan.HotelId != request.HotelId ||
            data.RatePlan.IsDeleted ||
            !IsActive(data.RatePlan.Status))
        {
            throw new BookingQuoteNotFoundException("Hotel, room type, or rate plan was not found.");
        }
    }

    private static void ValidateHotelStayRules(
        BookingQuoteRequest request,
        int nights,
        HotelOperationalSettings? operationalSettings,
        HotelBookingPolicySettings? bookingPolicySettings)
    {
        var errors = new Dictionary<string, string[]>();
        if (operationalSettings is not null)
        {
            if (operationalSettings.MinimumBookingNights > 0 && nights < operationalSettings.MinimumBookingNights)
            {
                errors["stay"] = [$"Minimum stay is {operationalSettings.MinimumBookingNights} night(s)."];
            }

            if (operationalSettings.MaximumBookingNights.HasValue && nights > operationalSettings.MaximumBookingNights.Value)
            {
                errors["stay"] = [$"Maximum stay is {operationalSettings.MaximumBookingNights.Value} night(s)."];
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (!operationalSettings.SameDayBookingAllowed && request.CheckInDate <= today)
            {
                errors["checkInDate"] = ["Same-day booking is not allowed for this hotel."];
            }

            if (operationalSettings.AdvanceBookingDays.HasValue && request.CheckInDate > today.AddDays(operationalSettings.AdvanceBookingDays.Value))
            {
                errors["checkInDate"] = [$"Advance booking is limited to {operationalSettings.AdvanceBookingDays.Value} day(s)."];
            }
        }

        if (bookingPolicySettings is { ChildrenAllowed: false } && request.Children > 0)
        {
            errors["children"] = ["Children are not allowed for this hotel."];
        }

        if (errors.Count > 0)
        {
            throw new BookingQuoteValidationException("Booking quote request is invalid.", errors);
        }
    }

    private static void ValidateOccupancy(BookingQuoteRequest request, RoomType roomType)
    {
        var errors = new Dictionary<string, string[]>();
        var adultCapacity = roomType.MaxAdults <= 0 ? int.MaxValue : roomType.MaxAdults * request.Rooms;
        var childCapacity = roomType.MaxChildren * request.Rooms;
        var maxOccupancy = roomType.MaxOccupancy <= 0 ? int.MaxValue : roomType.MaxOccupancy * request.Rooms;
        var baseOccupancy = Math.Max(1, roomType.BaseOccupancy) * request.Rooms;
        var extraBedCapacity = Math.Max(0, maxOccupancy - baseOccupancy);

        if (request.Adults > adultCapacity)
        {
            errors["adults"] = ["Requested adults exceed the room type capacity."];
        }

        if (request.Children > childCapacity)
        {
            errors["children"] = ["Requested children exceed the room type capacity."];
        }

        if (request.Adults + request.Children > maxOccupancy)
        {
            errors["occupancy"] = ["Requested guests exceed the room type maximum occupancy."];
        }

        if (request.ExtraBeds > extraBedCapacity)
        {
            errors["extraBeds"] = ["Requested extra beds exceed the room limit."];
        }

        if (errors.Count > 0)
        {
            throw new BookingQuoteValidationException("Booking quote request is invalid.", errors);
        }
    }

    private static ChargeableOccupancy CalculateChargeableOccupancy(BookingQuoteRequest request, RoomType roomType)
    {
        var includedGuests = Math.Max(1, roomType.BaseOccupancy) * request.Rooms;
        var includedAdults = Math.Min(request.Adults, includedGuests);
        var remainingIncludedGuests = Math.Max(0, includedGuests - includedAdults);
        var extraAdults = Math.Max(0, request.Adults - includedAdults);
        var extraChildren = Math.Max(0, request.Children - remainingIncludedGuests);

        return new ChargeableOccupancy(extraAdults, extraChildren);
    }

    private static List<NightlyQuoteBreakdown> BuildNightlyBreakdown(
        BookingQuoteRequest request,
        IReadOnlyList<DateOnly> nights,
        IReadOnlyDictionary<DateOnly, RoomRateCalendar> rateRows,
        IReadOnlyList<TaxProfile> taxProfiles,
        ChargeableOccupancy occupancy)
    {
        return nights.Select(date =>
        {
            var rateRow = rateRows[date];
            var roomCharge = Money(rateRow.BaseRate * request.Rooms);
            var extraAdultAmount = Money(rateRow.ExtraAdultRate * occupancy.ExtraAdults);
            var extraChildAmount = Money(rateRow.ExtraChildRate * occupancy.ExtraChildren);
            var extraBedAmount = Money(rateRow.ExtraBedRate * request.ExtraBeds);
            var nightlyTotalBeforeDiscount = Money(roomCharge + extraAdultAmount + extraChildAmount + extraBedAmount);

            return new NightlyQuoteBreakdown
            {
                Date = date,
                BaseRate = rateRow.BaseRate,
                Rooms = request.Rooms,
                RoomCharge = roomCharge,
                ExtraAdults = occupancy.ExtraAdults,
                ExtraAdultRate = rateRow.ExtraAdultRate,
                ExtraAdultAmount = extraAdultAmount,
                ExtraChildren = occupancy.ExtraChildren,
                ExtraChildRate = rateRow.ExtraChildRate,
                ExtraChildAmount = extraChildAmount,
                ExtraBeds = request.ExtraBeds,
                ExtraBedRate = rateRow.ExtraBedRate,
                ExtraBedAmount = extraBedAmount,
                TaxProfileId = rateRow.TaxProfileId,
                TotalAmount = nightlyTotalBeforeDiscount + CalculateTax(nightlyTotalBeforeDiscount, date, rateRow.TaxProfileId, taxProfiles),
            };
        }).ToList();
    }

    private static void AllocateDiscountAndTax(
        List<NightlyQuoteBreakdown> nightlyBreakdown,
        decimal discount,
        decimal grossBeforeDiscount,
        IReadOnlyList<TaxProfile> taxProfiles)
    {
        decimal allocatedDiscount = 0m;
        for (var index = 0; index < nightlyBreakdown.Count; index++)
        {
            var nightly = nightlyBreakdown[index];
            var nightlyGross = nightly.RoomCharge + nightly.ExtraAdultAmount + nightly.ExtraChildAmount + nightly.ExtraBedAmount;
            var nightlyDiscount = index == nightlyBreakdown.Count - 1
                ? Money(discount - allocatedDiscount)
                : Money(grossBeforeDiscount <= 0m ? 0m : discount * nightlyGross / grossBeforeDiscount);

            allocatedDiscount += nightlyDiscount;
            var taxableAmount = Math.Max(0m, Money(nightlyGross - nightlyDiscount));
            var tax = CalculateTax(taxableAmount, nightly.Date, nightly.TaxProfileId, taxProfiles);

            nightly.DiscountAmount = nightlyDiscount;
            nightly.TaxAmount = tax;
            nightly.TotalAmount = Money(taxableAmount + tax);
        }
    }

    private static QuotePromoEvaluationSummary? BuildPromoEvaluation(string? submittedCode, PromoCode? promo, RoomType roomType, RatePlan ratePlan, decimal grossBeforeDiscount)
    {
        var normalizedCode = string.IsNullOrWhiteSpace(submittedCode) ? null : submittedCode.Trim().ToUpperInvariant();
        if (normalizedCode is null)
        {
            return null;
        }

        if (promo is null || promo.IsDeleted || !IsActive(promo.Status))
        {
            return new QuotePromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code is not valid." };
        }

        var now = DateTime.UtcNow;
        if (promo.ValidFrom > now || promo.ValidTo < now)
        {
            return new QuotePromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code is not valid for the selected date." };
        }

        if (promo.UsageLimit.HasValue && promo.UsedCount >= promo.UsageLimit.Value)
        {
            return new QuotePromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code usage limit has been reached." };
        }

        if (promo.RoomTypes.Count > 0 && promo.RoomTypes.All(x => x.RoomTypeId != roomType.RoomTypeId))
        {
            return new QuotePromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code does not apply to this room type." };
        }

        if (promo.RatePlans.Count > 0 && promo.RatePlans.All(x => x.RatePlanId != ratePlan.Id))
        {
            return new QuotePromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code does not apply to this rate plan." };
        }

        if (promo.MinimumBookingAmount.HasValue && grossBeforeDiscount < promo.MinimumBookingAmount.Value)
        {
            return new QuotePromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code minimum booking amount was not met." };
        }

        var discount = promo.DiscountType.Equals("Flat", StringComparison.OrdinalIgnoreCase)
            ? promo.DiscountValue
            : grossBeforeDiscount * promo.DiscountValue / 100m;
        if (promo.MaximumDiscountAmount.HasValue)
        {
            discount = Math.Min(discount, promo.MaximumDiscountAmount.Value);
        }

        discount = Math.Min(grossBeforeDiscount, Money(discount));
        return new QuotePromoEvaluationSummary
        {
            Code = normalizedCode,
            Applied = discount > 0m,
            DiscountType = promo.DiscountType,
            DiscountValue = promo.DiscountValue,
            DiscountAmount = discount,
            Message = discount > 0m ? "Promo code applied." : "Promo code did not change the amount.",
        };
    }

    private static QuotePolicySummary? BuildPolicySummary(RatePlan ratePlan, BookingQuoteData data, bool noShow)
    {
        var policy = noShow
            ? ratePlan.NoShowPolicy
                ?? data.CancellationPolicies.FirstOrDefault(x => x.Id == ratePlan.NoShowPolicyId)
                ?? data.CancellationPolicies.FirstOrDefault(x => x.Id == data.BookingPolicySettings?.DefaultNoShowPolicyId)
            : ratePlan.CancellationPolicy
                ?? data.CancellationPolicies.FirstOrDefault(x => x.Id == ratePlan.CancellationPolicyId)
                ?? data.CancellationPolicies.FirstOrDefault(x => x.Id == data.BookingPolicySettings?.DefaultCancellationPolicyId);

        if (policy is null || !IsActive(policy.Status))
        {
            return null;
        }

        return new QuotePolicySummary
        {
            Id = policy.Id,
            Name = policy.PolicyName,
            PolicyType = policy.PolicyType,
            Summary = string.IsNullOrWhiteSpace(policy.Description)
                ? BuildGeneratedPolicySummary(policy, noShow)
                : policy.Description,
            RefundAllowed = policy.RefundAllowed,
            FreeCancellationBeforeHours = policy.FreeCancellationBeforeHours,
            ChargeType = noShow ? policy.NoShowChargeType : policy.CancellationChargeType,
            ChargeValue = noShow ? policy.NoShowChargeValue : policy.CancellationChargeValue,
        };
    }

    private static string BuildGeneratedPolicySummary(CancellationPolicy policy, bool noShow)
    {
        if (noShow)
        {
            return policy.NoShowChargeType.Equals("None", StringComparison.OrdinalIgnoreCase)
                ? "No no-show charge applies."
                : $"{policy.NoShowChargeType} no-show charge applies.";
        }

        return policy.CancellationChargeType.Equals("None", StringComparison.OrdinalIgnoreCase)
            ? $"Free cancellation before {policy.FreeCancellationBeforeHours} hour(s)."
            : $"{policy.CancellationChargeType} cancellation charge applies after {policy.FreeCancellationBeforeHours} hour(s).";
    }

    private static decimal CalculateAdvanceRequired(decimal grandTotal, HotelBillingSettings? billingSettings)
    {
        if (billingSettings is not { AdvancePaymentRequired: true } || !IsActive(billingSettings.Status))
        {
            return 0m;
        }

        var percentage = Math.Clamp(billingSettings.DefaultAdvancePercentage ?? 0m, 0m, 100m);
        return Math.Min(grandTotal, Money(grandTotal * percentage / 100m));
    }

    private static bool StayLengthFits(int nights, int? minimum, int? maximum) =>
        (!minimum.HasValue || nights >= minimum.Value) &&
        (!maximum.HasValue || nights <= maximum.Value);

    private static decimal CalculateTax(decimal taxableAmount, DateOnly date, int? taxProfileId, IReadOnlyList<TaxProfile> taxProfiles)
    {
        var taxProfile = taxProfileId.HasValue
            ? taxProfiles.FirstOrDefault(x => x.Id == taxProfileId.Value && IsActive(x.Status) && x.EffectiveFrom <= date && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= date))
            : null;

        return Money(taxProfile is null ? 0m : taxableAmount * taxProfile.TaxPercentage / 100m);
    }

    private static bool IsActive(string? status) =>
        string.IsNullOrWhiteSpace(status) || status.Equals("Active", StringComparison.OrdinalIgnoreCase);

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private sealed record ChargeableOccupancy(int ExtraAdults, int ExtraChildren);
}

public sealed class BookingQuoteValidationException : Exception
{
    public BookingQuoteValidationException(string message, Dictionary<string, string[]> errors) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }
}

public sealed class BookingQuoteNotFoundException : Exception
{
    public BookingQuoteNotFoundException(string message) : base(message)
    {
    }
}
