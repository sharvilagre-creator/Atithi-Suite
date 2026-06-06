using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaReservationClient
{
    private readonly ExpediaOptions _options;

    public ExpediaReservationClient(IOptions<ExpediaOptions> options) => _options = options.Value;

    public Task<IReadOnlyList<ExpediaProviderProduct>> FetchProductsAsync(ExpediaConnectionSettingsRecord settings, CancellationToken cancellationToken = default)
    {
        if (!settings.ProductApiEnabled)
        {
            return Task.FromResult<IReadOnlyList<ExpediaProviderProduct>>(Array.Empty<ExpediaProviderProduct>());
        }

        var hotel = string.IsNullOrWhiteSpace(settings.ExternalHotelCode) ? "EXPEDIA-HOTEL" : settings.ExternalHotelCode;
        IReadOnlyList<ExpediaProviderProduct> products =
        [
            new() { HotelCode = hotel, RoomTypeCode = "DLX", RatePlanCode = "BAR", ProductCode = $"{hotel}-DLX-BAR", ProductName = "Deluxe / BAR", RateTransmissionType = settings.RateTransmissionType },
            new() { HotelCode = hotel, RoomTypeCode = "DLX", RatePlanCode = "NRF", ProductCode = $"{hotel}-DLX-NRF", ProductName = "Deluxe / Non-refundable", RateTransmissionType = settings.RateTransmissionType },
            new() { HotelCode = hotel, RoomTypeCode = "STE", RatePlanCode = "BAR", ProductCode = $"{hotel}-STE-BAR", ProductName = "Suite / BAR", RateTransmissionType = settings.RateTransmissionType }
        ];

        return Task.FromResult(products);
    }

    public Task<IReadOnlyList<string>> PullReservationPayloadsAsync(OtaConnectionContext context, DateTime? modifiedSinceUtc, CancellationToken cancellationToken = default)
    {
        var from = modifiedSinceUtc ?? DateTime.UtcNow.AddMinutes(-Math.Max(1, _options.DefaultReservationPollMinutes));
        var hotel = string.IsNullOrWhiteSpace(context.ExternalHotelCode) ? "EXPEDIA-HOTEL" : context.ExternalHotelCode;
        IReadOnlyList<string> payloads =
        [
            JsonSerializer.Serialize(new
            {
                eventId = $"expedia-reservation-{from:yyyyMMddHHmm}",
                eventType = "Create",
                hotelCode = hotel,
                reservation = new
                {
                    id = $"EXP-{from:yyyyMMddHHmm}",
                    confirmationNumber = $"ECNF-{from:yyyyMMddHHmm}",
                    roomTypeCode = "DLX",
                    ratePlanCode = "BAR",
                    productCode = $"{hotel}-DLX-BAR",
                    checkInDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
                    checkoutDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
                    guestName = "Expedia Sandbox Guest",
                    guestEmail = "guest@example.invalid",
                    adults = 2,
                    children = 0,
                    grossAmount = 4800m,
                    netAmount = 4080m,
                    commissionAmount = 720m,
                    totalAmount = 4800m,
                    currency = "INR",
                    businessModel = "ExpediaCollect",
                    virtualCardStatus = "NotProvided",
                    providerConfirmationStatus = "Pending"
                }
            })
        ];
        return Task.FromResult(payloads);
    }

    public Task<ExpediaReservationConfirmationResponse> ConfirmReservationAsync(
        OtaReservationImportRecord import,
        ExpediaReservationConfirmationRequest request,
        CancellationToken cancellationToken = default)
    {
        var status = string.IsNullOrWhiteSpace(request.ConfirmationStatus) ? "Confirmed" : request.ConfirmationStatus.Trim();
        return Task.FromResult(new ExpediaReservationConfirmationResponse
        {
            ReservationImportId = import.OtaReservationImportId,
            ProviderConfirmationStatus = status,
            ProviderConfirmationNumber = string.IsNullOrWhiteSpace(request.ProviderConfirmationNumber)
                ? import.ExternalReservationCode ?? import.ExternalReservationId
                : request.ProviderConfirmationNumber.Trim(),
            ProviderConfirmedOnUtc = status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) ? DateTime.UtcNow : null,
            ProviderConfirmationError = status.Equals("Failed", StringComparison.OrdinalIgnoreCase) ? request.Reason : null,
            ProviderCorrelationId = $"expedia-confirm-{Guid.NewGuid():N}"
        });
    }
}
