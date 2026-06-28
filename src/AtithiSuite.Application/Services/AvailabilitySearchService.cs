using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IAvailabilitySearchService
{
    Task<AvailabilitySearchResponse> SearchAsync(AvailabilitySearchRequest request, CancellationToken cancellationToken = default);
}

public sealed class AvailabilitySearchService : IAvailabilitySearchService
{
    private readonly IAvailabilitySearchRepository _repository;
    private readonly ILogger<AvailabilitySearchService> _logger;
    private readonly IAppCache? _cache;

    public AvailabilitySearchService(
        IAvailabilitySearchRepository repository,
        ILogger<AvailabilitySearchService> logger,
        IAppCache? cache = null)
    {
        _repository = repository;
        _logger = logger;
        _cache = cache;
    }

    public async Task<AvailabilitySearchResponse> SearchAsync(AvailabilitySearchRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequestShape(request);
        if (_cache is null)
        {
            return await SearchCoreAsync(request, cancellationToken);
        }

        var requestKey = BuildAvailabilityRequestKey(request);
        return await _cache.GetOrCreateAsync(
            CacheDomain.AvailabilitySearch,
            new CacheKeyScope(HotelId: request.HotelId, RequestHash: HashKey(requestKey)),
            "display-only-search",
            token => SearchCoreAsync(request, token),
            cancellationToken: cancellationToken);
    }

    private async Task<AvailabilitySearchResponse> SearchCoreAsync(AvailabilitySearchRequest request, CancellationToken cancellationToken)
    {
        var nights = ExpandStayedNights(request.CheckInDate, request.CheckoutDate);
        var data = await _repository.GetSearchDataAsync(
            request.HotelId,
            request.CheckInDate,
            request.CheckoutDate,
            request.RoomTypeId,
            request.RatePlanId,
            request.PromoCode,
            cancellationToken);

        if (data.Hotel is null || data.Hotel.IsDeleted || !IsActive(data.Hotel.Status) || !data.Hotel.IsActive)
        {
            throw new AvailabilityNotFoundException("Hotel was not found.");
        }

        ValidateHotelStayRules(request, nights.Count, data.OperationalSettings, data.BookingPolicySettings);
        ValidateFilters(request, data);

        var roomTypes = data.RoomTypes
            .Where(x => !x.IsDeleted && x.IsActive && IsActive(x.Status))
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => DisplayRoomTypeName(x))
            .ToList();
        var ratePlans = data.RatePlans
            .Where(x => !x.IsDeleted && IsActive(x.Status))
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.RatePlanName)
            .ToList();
        var results = new List<AvailabilitySearchResult>();

        foreach (var roomType in roomTypes)
        {
            if (!OccupancyFits(request, roomType))
            {
                continue;
            }

            var inventoryByDate = data.Inventories
                .Where(x => x.RoomTypeId == roomType.RoomTypeId && IsActive(x.Status) && !x.StopSell)
                .ToDictionary(x => x.InventoryDate, x => x);

            if (!nights.All(inventoryByDate.ContainsKey))
            {
                continue;
            }

            var availableByDate = nights.ToDictionary(date => date, date => AvailableRooms(inventoryByDate[date]));
            if (availableByDate.Values.Any(value => value < request.Rooms))
            {
                continue;
            }

            foreach (var ratePlan in ratePlans)
            {
                if (!StayLengthFits(nights.Count, ratePlan.MinimumStayNights, ratePlan.MaximumStayNights))
                {
                    continue;
                }

                var rateRows = data.RateCalendars
                    .Where(x =>
                        x.RoomTypeId == roomType.RoomTypeId &&
                        x.RatePlanId == ratePlan.Id &&
                        IsActive(x.Status) &&
                        !x.StopSell)
                    .ToDictionary(x => x.RateDate, x => x);

                if (!nights.All(rateRows.ContainsKey))
                {
                    continue;
                }

                if (nights.Any(date => !StayLengthFits(nights.Count, rateRows[date].MinimumStayNights, rateRows[date].MaximumStayNights)))
                {
                    continue;
                }

                results.Add(BuildResult(request, data, roomType, ratePlan, nights, availableByDate, rateRows));
            }
        }

        var firstPromo = results.Select(x => x.Promo).FirstOrDefault(x => x is not null);
        var response = new AvailabilitySearchResponse
        {
            HotelId = request.HotelId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            Nights = nights.Count,
            RoomsRequested = request.Rooms,
            Adults = request.Adults,
            Children = request.Children,
            CurrencyCode = data.Hotel.DefaultCurrencyCode,
            Promo = firstPromo ?? BuildPromoEvaluation(request.PromoCode, data.PromoCode, null, null, null),
            Items = results,
            Message = results.Count == 0 ? "No rooms are available for the selected stay." : $"{results.Count} available option{(results.Count == 1 ? string.Empty : "s")} found.",
        };

        _logger.LogInformation(
            "Availability search completed for hotel {HotelId}, nights {Nights}, rooms {Rooms}, results {ResultCount}, promo submitted {PromoSubmitted}",
            request.HotelId,
            nights.Count,
            request.Rooms,
            results.Count,
            !string.IsNullOrWhiteSpace(request.PromoCode));

        return response;
    }

    private static string BuildAvailabilityRequestKey(AvailabilitySearchRequest request) =>
        string.Join(
            '|',
            request.HotelId.ToString("N"),
            request.RoomTypeId?.ToString("N") ?? string.Empty,
            request.RatePlanId?.ToString("N") ?? string.Empty,
            request.CheckInDate.ToString("yyyy-MM-dd"),
            request.CheckoutDate.ToString("yyyy-MM-dd"),
            request.Adults.ToString(CultureInfo.InvariantCulture),
            request.Children.ToString(CultureInfo.InvariantCulture),
            request.Rooms.ToString(CultureInfo.InvariantCulture),
            request.PromoCode?.Trim() ?? string.Empty);

    private static string HashKey(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    public static IReadOnlyList<DateOnly> ExpandStayedNights(DateOnly checkInDate, DateOnly checkoutDate)
    {
        var nights = new List<DateOnly>();
        for (var date = checkInDate; date < checkoutDate; date = date.AddDays(1))
        {
            nights.Add(date);
        }

        return nights;
    }

    private static void ValidateRequestShape(AvailabilitySearchRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.HotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (request.CheckInDate == default) errors["checkInDate"] = ["Check-in date is required."];
        if (request.CheckoutDate == default) errors["checkoutDate"] = ["Checkout date is required."];
        if (request.CheckoutDate <= request.CheckInDate) errors["checkoutDate"] = ["Checkout date must be after check-in date."];
        if (request.Adults <= 0) errors["adults"] = ["Adults must be greater than zero."];
        if (request.Children < 0) errors["children"] = ["Children cannot be negative."];
        if (request.Rooms <= 0) errors["rooms"] = ["Rooms must be greater than zero."];

        if (errors.Count > 0)
        {
            throw new AvailabilityValidationException("Availability search request is invalid.", errors);
        }
    }

    private static void ValidateHotelStayRules(
        AvailabilitySearchRequest request,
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
            throw new AvailabilityValidationException("Availability search request is invalid.", errors);
        }
    }

    private static void ValidateFilters(AvailabilitySearchRequest request, AvailabilitySearchData data)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.RoomTypeId.HasValue && !data.RoomTypes.Any(x => x.RoomTypeId == request.RoomTypeId.Value && x.HotelId == request.HotelId && !x.IsDeleted && x.IsActive && IsActive(x.Status)))
        {
            errors["roomTypeId"] = ["Selected room type is not active for this hotel."];
        }

        if (request.RatePlanId.HasValue && !data.RatePlans.Any(x => x.Id == request.RatePlanId.Value && x.HotelId == request.HotelId && !x.IsDeleted && IsActive(x.Status)))
        {
            errors["ratePlanId"] = ["Selected rate plan is not active for this hotel."];
        }

        if (errors.Count > 0)
        {
            throw new AvailabilityValidationException("Availability search request is invalid.", errors);
        }
    }

    private static AvailabilitySearchResult BuildResult(
        AvailabilitySearchRequest request,
        AvailabilitySearchData data,
        RoomType roomType,
        RatePlan ratePlan,
        IReadOnlyList<DateOnly> nights,
        IReadOnlyDictionary<DateOnly, int> availableByDate,
        IReadOnlyDictionary<DateOnly, RoomRateCalendar> rateRows)
    {
        var breakdown = new List<NightlyAvailabilityPrice>();
        foreach (var date in nights)
        {
            var rateRow = rateRows[date];
            var tax = CalculateTax(rateRow.BaseRate * request.Rooms, date, rateRow.TaxProfileId, data.TaxProfiles);
            breakdown.Add(new NightlyAvailabilityPrice
            {
                Date = date,
                AvailableRooms = availableByDate[date],
                BaseRate = rateRow.BaseRate * request.Rooms,
                TaxProfileId = rateRow.TaxProfileId,
                Tax = tax,
            });
        }

        var baseRate = Money(breakdown.Sum(x => x.BaseRate));
        var taxAmount = Money(breakdown.Sum(x => x.Tax));
        var promo = BuildPromoEvaluation(request.PromoCode, data.PromoCode, roomType, ratePlan, baseRate);
        var discount = promo?.DiscountAmount ?? 0m;
        var total = Math.Max(0m, Money(baseRate + taxAmount - discount));
        var optionId = $"{roomType.RoomTypeId}:{ratePlan.Id}:{request.CheckInDate:yyyy-MM-dd}:{request.CheckoutDate:yyyy-MM-dd}:{request.Rooms}";

        return new AvailabilitySearchResult
        {
            OptionId = optionId,
            HotelId = request.HotelId,
            RoomTypeId = roomType.RoomTypeId,
            RoomTypeName = DisplayRoomTypeName(roomType),
            RatePlanId = ratePlan.Id,
            RatePlanName = ratePlan.RatePlanName,
            AvailableRooms = availableByDate.Values.Min(),
            BaseRate = baseRate,
            Tax = taxAmount,
            Discount = discount,
            TotalAmount = total,
            CurrencyCode = data.Hotel?.DefaultCurrencyCode ?? "INR",
            CancellationPolicy = BuildCancellationPolicy(ratePlan, data),
            Promo = promo,
            NightlyBreakdown = breakdown,
            Selection = new AvailabilitySelectionPayload
            {
                OptionId = optionId,
                HotelId = request.HotelId,
                RoomTypeId = roomType.RoomTypeId,
                RatePlanId = ratePlan.Id,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                Adults = request.Adults,
                Children = request.Children,
                Rooms = request.Rooms,
                BaseRate = baseRate,
                Tax = taxAmount,
                Discount = discount,
                TotalAmount = total,
                CurrencyCode = data.Hotel?.DefaultCurrencyCode ?? "INR",
                PromoCode = promo?.Applied == true ? promo.Code : null,
            },
        };
    }

    private static PromoEvaluationSummary? BuildPromoEvaluation(string? submittedCode, PromoCode? promo, RoomType? roomType, RatePlan? ratePlan, decimal? baseRate)
    {
        var normalizedCode = string.IsNullOrWhiteSpace(submittedCode) ? null : submittedCode.Trim().ToUpperInvariant();
        if (normalizedCode is null)
        {
            return null;
        }

        if (promo is null || promo.IsDeleted || !IsActive(promo.Status))
        {
            return new PromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code is not valid." };
        }

        var now = DateTime.UtcNow;
        if (promo.ValidFrom > now || promo.ValidTo < now)
        {
            return new PromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code is not valid for the selected date." };
        }

        if (promo.UsageLimit.HasValue && promo.UsedCount >= promo.UsageLimit.Value)
        {
            return new PromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code usage limit has been reached." };
        }

        if (baseRate is null || roomType is null || ratePlan is null)
        {
            return new PromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code will be evaluated per available option." };
        }

        if (promo.RoomTypes.Count > 0 && promo.RoomTypes.All(x => x.RoomTypeId != roomType.RoomTypeId))
        {
            return new PromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code does not apply to this room type." };
        }

        if (promo.RatePlans.Count > 0 && promo.RatePlans.All(x => x.RatePlanId != ratePlan.Id))
        {
            return new PromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code does not apply to this rate plan." };
        }

        if (promo.MinimumBookingAmount.HasValue && baseRate.Value < promo.MinimumBookingAmount.Value)
        {
            return new PromoEvaluationSummary { Code = normalizedCode, Applied = false, Message = "Promo code minimum booking amount was not met." };
        }

        var discount = promo.DiscountType.Equals("Flat", StringComparison.OrdinalIgnoreCase)
            ? promo.DiscountValue
            : baseRate.Value * promo.DiscountValue / 100m;
        if (promo.MaximumDiscountAmount.HasValue)
        {
            discount = Math.Min(discount, promo.MaximumDiscountAmount.Value);
        }

        discount = Math.Min(baseRate.Value, Money(discount));
        return new PromoEvaluationSummary
        {
            Code = normalizedCode,
            Applied = discount > 0,
            DiscountType = promo.DiscountType,
            DiscountValue = promo.DiscountValue,
            DiscountAmount = discount,
            Message = discount > 0 ? "Promo code applied." : "Promo code did not change the amount.",
        };
    }

    private static CancellationPolicySummary? BuildCancellationPolicy(RatePlan ratePlan, AvailabilitySearchData data)
    {
        var policy = ratePlan.CancellationPolicy
            ?? data.CancellationPolicies.FirstOrDefault(x => x.Id == ratePlan.CancellationPolicyId)
            ?? data.CancellationPolicies.FirstOrDefault(x => x.Id == data.BookingPolicySettings?.DefaultCancellationPolicyId);

        if (policy is null || !IsActive(policy.Status))
        {
            return null;
        }

        return new CancellationPolicySummary
        {
            Id = policy.Id,
            Name = policy.PolicyName,
            Summary = string.IsNullOrWhiteSpace(policy.Description)
                ? BuildPolicySummary(policy)
                : policy.Description,
            RefundAllowed = policy.RefundAllowed,
        };
    }

    private static string BuildPolicySummary(CancellationPolicy policy) =>
        policy.CancellationChargeType.Equals("None", StringComparison.OrdinalIgnoreCase)
            ? $"Free cancellation before {policy.FreeCancellationBeforeHours} hour(s)."
            : $"{policy.CancellationChargeType} cancellation charge applies after {policy.FreeCancellationBeforeHours} hour(s).";

    private static bool OccupancyFits(AvailabilitySearchRequest request, RoomType roomType)
    {
        var adultCapacity = roomType.MaxAdults <= 0 ? int.MaxValue : roomType.MaxAdults * request.Rooms;
        var childCapacity = roomType.MaxChildren * request.Rooms;
        var maxOccupancy = roomType.MaxOccupancy <= 0 ? int.MaxValue : roomType.MaxOccupancy * request.Rooms;
        return request.Adults <= adultCapacity &&
            request.Children <= childCapacity &&
            request.Adults + request.Children <= maxOccupancy;
    }

    private static bool StayLengthFits(int nights, int? minimum, int? maximum) =>
        (!minimum.HasValue || nights >= minimum.Value) &&
        (!maximum.HasValue || nights <= maximum.Value);

    private static int AvailableRooms(RoomInventory inventory) =>
        Math.Max(0, inventory.TotalRooms - inventory.BookedRooms - inventory.BlockedRooms);

    private static decimal CalculateTax(decimal taxableAmount, DateOnly date, int? taxProfileId, IReadOnlyList<TaxProfile> taxProfiles)
    {
        var taxProfile = taxProfileId.HasValue
            ? taxProfiles.FirstOrDefault(x => x.Id == taxProfileId.Value && IsActive(x.Status) && x.EffectiveFrom <= date && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= date))
            : null;

        return Money(taxProfile is null ? 0m : taxableAmount * taxProfile.TaxPercentage / 100m);
    }

    private static string DisplayRoomTypeName(RoomType roomType) =>
        string.IsNullOrWhiteSpace(roomType.RoomTypeName) ? roomType.Name : roomType.RoomTypeName;

    private static bool IsActive(string? status) =>
        string.IsNullOrWhiteSpace(status) || status.Equals("Active", StringComparison.OrdinalIgnoreCase);

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}

public sealed class AvailabilityValidationException : Exception
{
    public AvailabilityValidationException(string message, Dictionary<string, string[]> errors) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }
}

public sealed class AvailabilityNotFoundException : Exception
{
    public AvailabilityNotFoundException(string message) : base(message)
    {
    }
}
