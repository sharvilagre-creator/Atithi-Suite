using System.Text.Json;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaAvailabilityRateClient
{
    private readonly ExpediaOptions _options;
    private readonly ExpediaErrorMapper _errorMapper;

    public ExpediaAvailabilityRateClient(IOptions<ExpediaOptions> options, ExpediaErrorMapper errorMapper)
    {
        _options = options.Value;
        _errorMapper = errorMapper;
    }

    public Task<OtaSyncResult> PushAvailabilityAsync(OtaProviderRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(request, "Availability", cancellationToken);

    public Task<OtaSyncResult> PushRatesAsync(OtaProviderRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(request, "Rate", cancellationToken);

    public Task<OtaSyncResult> PushRestrictionsAsync(OtaProviderRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(request, "Restriction", cancellationToken);

    private Task<OtaSyncResult> SendAsync(OtaProviderRequest request, string operation, CancellationToken cancellationToken)
    {
        var payload = string.IsNullOrWhiteSpace(request.PayloadJson)
            ? JsonSerializer.Serialize(new
            {
                provider = "EXPEDIA",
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
            : "{ \"status\": \"Success\", \"providerCorrelationId\": \"expedia-local\" }";

        return Task.FromResult(_errorMapper.ToSyncResult(operation, payload, response));
    }
}
