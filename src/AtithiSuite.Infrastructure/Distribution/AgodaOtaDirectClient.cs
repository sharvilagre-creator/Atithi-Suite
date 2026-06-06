using System.Text.Json;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class AgodaOtaDirectClient
{
    private readonly AgodaErrorMapper _errorMapper;
    private readonly AgodaOptions _options;

    public AgodaOtaDirectClient(AgodaErrorMapper errorMapper, IOptions<AgodaOptions>? options = null)
    {
        _errorMapper = errorMapper;
        _options = options?.Value ?? new AgodaOptions();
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
            new() { HotelCode = hotel, RoomTypeCode = "STD", RatePlanCode = "OTA", ProductCode = $"{hotel}-STD-OTA", ProductName = "Standard OTA direct" },
            new() { HotelCode = hotel, RoomTypeCode = "DLX", RatePlanCode = "OTA", ProductCode = $"{hotel}-DLX-OTA", ProductName = "Deluxe OTA direct" }
        ];
        return Task.FromResult(products);
    }

    public Task<OtaSyncResult> PushAvailabilityAsync(OtaProviderRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(request, "Availability", cancellationToken);

    public Task<OtaSyncResult> PushRatesAsync(OtaProviderRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(request, "Rate", cancellationToken);

    public Task<OtaSyncResult> PushRestrictionsAsync(OtaProviderRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(request, "Restriction", cancellationToken);

    public Task<IReadOnlyList<string>> PullReservationPayloadsAsync(OtaConnectionContext context, DateTime? modifiedSinceUtc, CancellationToken cancellationToken = default)
    {
        if (!_options.AllowMockProviderResponses)
        {
            return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        }

        var from = modifiedSinceUtc ?? DateTime.UtcNow.AddMinutes(-5);
        var hotel = string.IsNullOrWhiteSpace(context.ExternalHotelCode) ? "AGODA-HOTEL" : context.ExternalHotelCode;
        IReadOnlyList<string> payloads =
        [
            JsonSerializer.Serialize(new
            {
                eventId = $"agoda-direct-{from:yyyyMMddHHmm}",
                action = "Create",
                hotelCode = hotel,
                reservationId = $"AGD-DIRECT-{from:yyyyMMddHHmm}",
                confirmationNumber = $"DIR-{from:yyyyMMddHHmm}",
                roomTypeCode = "STD",
                ratePlanCode = "OTA",
                productCode = $"{hotel}-STD-OTA",
                checkInDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
                checkoutDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
                guestName = "Agoda Direct Guest",
                adults = 1,
                referenceSellAmount = 3200m,
                netInclusiveAmount = 2816m,
                commissionAmount = 384m,
                totalAmount = 3200m,
                currencyCode = "INR",
                paymentCollectType = "HotelCollect"
            })
        ];
        return Task.FromResult(payloads);
    }

    private Task<OtaSyncResult> SendAsync(OtaProviderRequest request, string operation, CancellationToken cancellationToken)
    {
        if (!_options.AllowMockProviderResponses)
        {
            return Task.FromResult(new OtaSyncResult
            {
                Success = false,
                SyncStatus = "Failed",
                ProviderCorrelationId = $"agoda-{operation.ToLowerInvariant()}-{Guid.NewGuid():N}",
                ProviderErrorCode = "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED",
                ProviderErrorMessage = "Agoda provider client is not configured for live traffic."
            });
        }

        var payload = string.IsNullOrWhiteSpace(request.PayloadJson)
            ? JsonSerializer.Serialize(new
            {
                provider = "AGODA",
                mode = "OTA_DIRECT",
                operation,
                hotelCode = request.Context.ExternalHotelCode,
                fromDate = request.FromDate,
                toDate = request.ToDate
            })
            : request.PayloadJson;

        return Task.FromResult(_errorMapper.ToSyncResult(operation, payload, "{ \"status\": \"Success\", \"providerCorrelationId\": \"direct-local\" }"));
    }
}
