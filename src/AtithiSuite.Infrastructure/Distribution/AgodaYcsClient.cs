using System.Text.Json;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class AgodaYcsClient
{
    private readonly AgodaOptions _options;
    private readonly AgodaErrorMapper _errorMapper;

    public AgodaYcsClient(IOptions<AgodaOptions> options, AgodaErrorMapper errorMapper)
    {
        _options = options.Value;
        _errorMapper = errorMapper;
    }

    public Task<IReadOnlyList<AgodaProviderProduct>> FetchProductsAsync(AgodaConnectionSettingsRecord settings, CancellationToken cancellationToken = default)
    {
        if (!_options.AllowMockProviderResponses)
        {
            return Task.FromResult<IReadOnlyList<AgodaProviderProduct>>(Array.Empty<AgodaProviderProduct>());
        }

        var hotel = string.IsNullOrWhiteSpace(settings.ExternalHotelCode) ? "AGODA-HOTEL" : settings.ExternalHotelCode;
        IReadOnlyList<AgodaProviderProduct> products =
        [
            new() { HotelCode = hotel, RoomTypeCode = "DLX", RatePlanCode = "BAR", ProductCode = $"{hotel}-DLX-BAR", ProductName = "Deluxe / BAR" },
            new() { HotelCode = hotel, RoomTypeCode = "DLX", RatePlanCode = "NRF", ProductCode = $"{hotel}-DLX-NRF", ProductName = "Deluxe / Non-refundable" },
            new() { HotelCode = hotel, RoomTypeCode = "STE", RatePlanCode = "BAR", ProductCode = $"{hotel}-STE-BAR", ProductName = "Suite / BAR" }
        ];
        return Task.FromResult(products);
    }

    public Task<OtaSyncResult> SetAriAsync(OtaProviderRequest request, string operation, CancellationToken cancellationToken = default)
    {
        if (!_options.AllowMockProviderResponses)
        {
            return Task.FromResult(ProviderClientNotConfigured(operation));
        }

        var payload = string.IsNullOrWhiteSpace(request.PayloadJson)
            ? JsonSerializer.Serialize(new
            {
                provider = "AGODA",
                mode = "YCS",
                operation,
                hotelCode = request.Context.ExternalHotelCode,
                fromDate = request.FromDate,
                toDate = request.ToDate,
                roomTypeId = request.RoomTypeId,
                ratePlanId = request.RatePlanId
            })
            : request.PayloadJson;

        var response = payload.Length > Math.Max(10_000, _options.AriBatchSizeLimitBytes)
            ? "{ \"status\": \"Error\", \"code\": \"RequestTooLarge\" }"
            : "{ \"status\": \"Success\", \"providerCorrelationId\": \"ycs-local\" }";

        return Task.FromResult(_errorMapper.ToSyncResult(operation, payload, response));
    }

    public Task<IReadOnlyList<string>> PullBookingPayloadsAsync(OtaConnectionContext context, DateTime? modifiedSinceUtc, CancellationToken cancellationToken = default)
    {
        if (!_options.AllowMockProviderResponses)
        {
            return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        }

        var from = modifiedSinceUtc ?? DateTime.UtcNow.AddMinutes(-Math.Max(1, _options.DefaultBookingPollMinutes));
        var hotel = string.IsNullOrWhiteSpace(context.ExternalHotelCode) ? "AGODA-HOTEL" : context.ExternalHotelCode;
        IReadOnlyList<string> payloads =
        [
            JsonSerializer.Serialize(new
            {
                eventId = $"agoda-booking-{from:yyyyMMddHHmm}",
                eventType = "Create",
                hotelCode = hotel,
                reservation = new
                {
                    id = $"AGD-{from:yyyyMMddHHmm}",
                    confirmationNumber = $"CNF-{from:yyyyMMddHHmm}",
                    roomTypeCode = "DLX",
                    ratePlanCode = "BAR",
                    productCode = $"{hotel}-DLX-BAR",
                    checkInDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
                    checkoutDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
                    guestName = "Agoda Sandbox Guest",
                    guestEmail = "guest@example.invalid",
                    adults = 2,
                    children = 0,
                    referenceSellAmount = 4200m,
                    netInclusiveAmount = 3570m,
                    commissionAmount = 630m,
                    totalAmount = 4200m,
                    currency = "INR",
                    paymentCollectType = "AgodaCollect"
                }
            })
        ];
        return Task.FromResult(payloads);
    }

    private static OtaSyncResult ProviderClientNotConfigured(string operation) => new()
    {
        Success = false,
        SyncStatus = "Failed",
        ProviderCorrelationId = $"agoda-{operation.ToLowerInvariant()}-{Guid.NewGuid():N}",
        ProviderErrorCode = "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED",
        ProviderErrorMessage = "Agoda provider client is not configured for live traffic."
    };
}
