using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public sealed class OtaAriChangePublisher : IOtaAriChangePublisher
{
    private readonly IOtaRepository _repository;
    private readonly IOtaAriQueueService _queueService;

    public OtaAriChangePublisher(IOtaRepository repository, IOtaAriQueueService queueService)
    {
        _repository = repository;
        _queueService = queueService;
    }

    public Task<int> PublishAvailabilityChangedAsync(
        Guid hotelId,
        Guid roomTypeId,
        DateOnly fromDate,
        DateOnly toDate,
        string entityType,
        Guid? entityId,
        string priority,
        CancellationToken cancellationToken = default) =>
        PublishAsync(hotelId, "Availability", roomTypeId, null, fromDate, toDate, entityType, entityId, priority.Equals("High", StringComparison.OrdinalIgnoreCase) ? 5 : 10, cancellationToken);

    public Task<int> PublishRateChangedAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid ratePlanId,
        DateOnly fromDate,
        DateOnly toDate,
        Guid? entityId,
        CancellationToken cancellationToken = default) =>
        PublishAsync(hotelId, "Rate", roomTypeId, ratePlanId, fromDate, toDate, "RateCalendar", entityId, 20, cancellationToken);

    public Task<int> PublishRestrictionChangedAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid? ratePlanId,
        DateOnly fromDate,
        DateOnly toDate,
        Guid? entityId,
        CancellationToken cancellationToken = default) =>
        PublishAsync(hotelId, "Restriction", roomTypeId, ratePlanId, fromDate, toDate, "RestrictionCalendar", entityId, 20, cancellationToken);

    public async Task<int> PublishFullRefreshAsync(
        Guid hotelId,
        Guid? roomTypeId,
        Guid? ratePlanId,
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyList<string> syncTypes,
        Guid? entityId,
        CancellationToken cancellationToken = default)
    {
        var queued = 0;
        foreach (var syncType in syncTypes.Count == 0 ? new[] { "Availability", "Rate", "Restriction" } : syncTypes)
        {
            queued += await PublishAsync(hotelId, syncType, roomTypeId, ratePlanId, fromDate, toDate, "FullRefresh", entityId, 40, cancellationToken);
        }

        return queued;
    }

    private async Task<int> PublishAsync(
        Guid hotelId,
        string syncType,
        Guid? roomTypeId,
        Guid? ratePlanId,
        DateOnly fromDate,
        DateOnly toDate,
        string entityType,
        Guid? entityId,
        int priority,
        CancellationToken cancellationToken)
    {
        if (fromDate > toDate)
        {
            return 0;
        }

        var page = await _repository.ListConnectionsAsync(new OtaConnectionQuery
        {
            HotelId = hotelId,
            Status = "Active",
            PageNumber = 1,
            PageSize = 100
        }, cancellationToken);

        var queued = 0;
        foreach (var connection in page.Items.Where(connection => IsEnabledForSyncType(connection, syncType)))
        {
            var completeness = await _repository.GetMappingCompletenessAsync(connection.OtaConnectionId, cancellationToken);
            if (!completeness.IsComplete)
            {
                continue;
            }

            var boundedToDate = fromDate.AddDays(Math.Clamp(connection.AriSyncHorizonDays, 1, 365) - 1);
            var finalToDate = toDate > boundedToDate ? boundedToDate : toDate;
            await _queueService.QueueAsync(connection, syncType, roomTypeId, ratePlanId, fromDate, finalToDate, entityType, entityId, Guid.Empty, priority, cancellationToken);
            queued++;
        }

        return queued;
    }

    private static bool IsEnabledForSyncType(OtaHotelConnectionRecord connection, string syncType) =>
        connection.IsAriSyncEnabled &&
        syncType switch
        {
            "Availability" => connection.AutoSyncAvailability,
            "Rate" => connection.AutoSyncRates,
            "Restriction" => connection.AutoSyncRestrictions,
            _ => true
        };
}
