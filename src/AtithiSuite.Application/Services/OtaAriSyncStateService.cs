using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaAriSyncStateService
{
    Task RecordSuccessAsync(OtaAriUpdateRequest request, string payloadHash, CancellationToken cancellationToken = default);
    Task RecordFailureAsync(OtaAriUpdateRequest request, string errorMessage, CancellationToken cancellationToken = default);
}

public sealed class OtaAriSyncStateService : IOtaAriSyncStateService
{
    private readonly IOtaRepository _repository;

    public OtaAriSyncStateService(IOtaRepository repository) => _repository = repository;

    public Task RecordSuccessAsync(OtaAriUpdateRequest request, string payloadHash, CancellationToken cancellationToken = default) =>
        RecordAsync(request, payloadHash, null, isSuccess: true, cancellationToken);

    public Task RecordFailureAsync(OtaAriUpdateRequest request, string errorMessage, CancellationToken cancellationToken = default) =>
        RecordAsync(request, null, errorMessage, isSuccess: false, cancellationToken);

    private async Task RecordAsync(OtaAriUpdateRequest request, string? payloadHash, string? errorMessage, bool isSuccess, CancellationToken cancellationToken)
    {
        foreach (var room in request.Rooms)
        {
            foreach (var date in room.Dates)
            {
                if (date.Rates.Count == 0)
                {
                    await UpsertAsync(request, room.RoomTypeId, null, date, null, payloadHash, errorMessage, isSuccess, cancellationToken);
                    continue;
                }

                foreach (var rate in date.Rates)
                {
                    await UpsertAsync(request, room.RoomTypeId, rate.RatePlanId, date, rate, payloadHash, errorMessage, isSuccess, cancellationToken);
                }
            }
        }
    }

    private Task UpsertAsync(
        OtaAriUpdateRequest request,
        Guid roomTypeId,
        Guid? ratePlanId,
        OtaAriDateUpdate date,
        OtaAriRateUpdate? rate,
        string? payloadHash,
        string? errorMessage,
        bool isSuccess,
        CancellationToken cancellationToken) =>
        _repository.UpsertAriSyncStateAsync(new UpsertOtaAriSyncStateCommand
        {
            OtaConnectionId = request.OtaConnectionId,
            HotelId = request.HotelId,
            OtaChannelId = request.OtaChannelId,
            RoomTypeId = roomTypeId,
            RatePlanId = ratePlanId,
            InventoryDate = date.Date,
            LastPushedRoomsToSell = date.RoomsToSell,
            LastPushedRateAmount = rate?.Price,
            LastPushedStopSell = rate?.StopSell ?? date.RoomClosed,
            LastPushedClosedToArrival = rate?.ClosedToArrival,
            LastPushedClosedToDeparture = rate?.ClosedToDeparture,
            LastPushedMinimumStay = rate?.MinimumStay,
            LastPushedMaximumStay = rate?.MaximumStay,
            LastPayloadHash = payloadHash,
            LastError = errorMessage,
            IsSuccess = isSuccess
        }, cancellationToken);
}
