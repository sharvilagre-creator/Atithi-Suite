using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaAriModelBuilder
{
    Task<OtaAriUpdateRequest> BuildAsync(OtaHotelConnectionRecord connection, OtaSyncQueueRecord queueItem, CancellationToken cancellationToken = default);
}

public sealed class OtaAriModelBuilder : IOtaAriModelBuilder
{
    private readonly IOtaRepository _repository;
    private readonly IRateInventoryRepository? _rateInventoryRepository;

    public OtaAriModelBuilder(IOtaRepository repository, IRateInventoryRepository? rateInventoryRepository = null)
    {
        _repository = repository;
        _rateInventoryRepository = rateInventoryRepository;
    }

    public async Task<OtaAriUpdateRequest> BuildAsync(OtaHotelConnectionRecord connection, OtaSyncQueueRecord queueItem, CancellationToken cancellationToken = default)
    {
        var roomMappings = await _repository.ListRoomTypeMappingsAsync(connection.OtaConnectionId, cancellationToken);
        var rateMappings = await _repository.ListRatePlanMappingsAsync(connection.OtaConnectionId, cancellationToken);
        var fromDate = queueItem.FromDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var toDate = queueItem.ToDate ?? fromDate.AddDays(Math.Clamp(connection.AriSyncHorizonDays, 1, 365) - 1);
        var syncType = NormalizeSyncType(queueItem.SyncType);

        var accessScope = new RateInventoryAccessScope(null, true, null);
        var inventoryRows = _rateInventoryRepository is null
            ? []
            : (await _rateInventoryRepository.ListRoomInventoriesAsync(
                new RateInventoryInventoryListQuery(
                    connection.HotelId,
                    queueItem.RoomTypeId,
                    fromDate,
                    toDate,
                    null,
                    null,
                    1,
                    int.MaxValue,
                    accessScope),
                cancellationToken)).Items;

        var rateRows = _rateInventoryRepository is null
            ? []
            : (await _rateInventoryRepository.ListRoomRateCalendarsAsync(
                new RateInventoryCalendarListQuery(
                    connection.HotelId,
                    queueItem.RoomTypeId,
                    queueItem.RatePlanId,
                    fromDate,
                    toDate,
                    null,
                    null,
                    1,
                    int.MaxValue,
                    accessScope),
                cancellationToken)).Items;

        var request = new OtaAriUpdateRequest
        {
            HotelId = connection.HotelId,
            OtaConnectionId = connection.OtaConnectionId,
            OtaChannelId = connection.OtaChannelId,
            ExternalHotelCode = connection.ExternalHotelCode,
            SyncType = syncType,
            ProviderMode = string.IsNullOrWhiteSpace(connection.ProviderMode) ? "YCS" : connection.ProviderMode,
            AriBatchSizeLimitBytes = connection.AriBatchSizeLimitBytes,
            FromDate = fromDate,
            ToDate = toDate
        };

        foreach (var room in roomMappings.Where(item => item.IsActive && (!queueItem.RoomTypeId.HasValue || item.RoomTypeId == queueItem.RoomTypeId.Value)))
        {
            var roomUpdate = new OtaAriRoomUpdate
            {
                RoomTypeId = room.RoomTypeId,
                ExternalRoomTypeCode = room.ExternalRoomTypeCode,
                ExternalProductCode = room.ExternalProductCode,
                ExternalProductName = room.ExternalProductName
            };

            for (var date = fromDate; date <= toDate; date = date.AddDays(1))
            {
                var inventory = inventoryRows.FirstOrDefault(item => item.RoomTypeId == room.RoomTypeId && item.InventoryDate == date);
                var dateUpdate = new OtaAriDateUpdate
                {
                    Date = date,
                    RoomsToSell = syncType.Equals("Rate", StringComparison.OrdinalIgnoreCase)
                        ? null
                        : inventory is null ? 0 : Math.Max(0, inventory.TotalRooms - inventory.BookedRooms - inventory.BlockedRooms),
                    RoomClosed = inventory?.StopSell
                };

                foreach (var rate in rateMappings.Where(item =>
                    item.IsActive &&
                    item.ExternalRoomTypeCode == room.ExternalRoomTypeCode &&
                    (!queueItem.RatePlanId.HasValue || item.RatePlanId == queueItem.RatePlanId.Value)))
                {
                    var rateRow = rateRows.FirstOrDefault(item =>
                        item.RoomTypeId == room.RoomTypeId &&
                        item.RatePlanId == rate.RatePlanId &&
                        item.RateDate == date);

                    dateUpdate.Rates.Add(new OtaAriRateUpdate
                    {
                        RatePlanId = rate.RatePlanId,
                        ExternalRatePlanCode = rate.ExternalRatePlanCode,
                        ExternalProductCode = rate.ExternalProductCode,
                        ExternalProductName = rate.ExternalProductName,
                        ExternalPackageCode = rate.ExternalPackageCode,
                        ExternalPackageName = rate.ExternalPackageName,
                        ExternalMealPlanCode = rate.ExternalMealPlanCode,
                        ExternalInclusionCode = rate.ExternalInclusionCode,
                        IsLinkedRate = rate.IsLinkedRate,
                        LinkedRateRuleJson = rate.LinkedRateRuleJson,
                        RateTransmissionType = string.IsNullOrWhiteSpace(rate.PricingMode)
                            ? connection.RateSyncMode
                            : rate.PricingMode,
                        Price = syncType.Equals("Availability", StringComparison.OrdinalIgnoreCase) ? null : rateRow?.BaseRate ?? 0,
                        StopSell = syncType.Equals("Restriction", StringComparison.OrdinalIgnoreCase) ? rateRow?.StopSell ?? inventory?.StopSell ?? false : null,
                        MinimumStay = syncType.Equals("Restriction", StringComparison.OrdinalIgnoreCase) ? rateRow?.MinimumStayNights : null,
                        MaximumStay = syncType.Equals("Restriction", StringComparison.OrdinalIgnoreCase) ? rateRow?.MaximumStayNights : null
                    });
                }

                roomUpdate.Dates.Add(dateUpdate);
            }

            request.Rooms.Add(roomUpdate);
        }

        return request;
    }

    private static string NormalizeSyncType(string? syncType)
    {
        var value = string.IsNullOrWhiteSpace(syncType) ? "Availability" : syncType.Trim();
        return value.Equals("FullAri", StringComparison.OrdinalIgnoreCase) || value.Equals("ARI", StringComparison.OrdinalIgnoreCase)
            ? "Availability"
            : value;
    }
}
