namespace AtithiSuite.Core.Interfaces;

public interface IOtaAriChangePublisher
{
    Task<int> PublishAvailabilityChangedAsync(
        Guid hotelId,
        Guid roomTypeId,
        DateOnly fromDate,
        DateOnly toDate,
        string entityType,
        Guid? entityId,
        string priority,
        CancellationToken cancellationToken = default);

    Task<int> PublishRateChangedAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid ratePlanId,
        DateOnly fromDate,
        DateOnly toDate,
        Guid? entityId,
        CancellationToken cancellationToken = default);

    Task<int> PublishRestrictionChangedAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid? ratePlanId,
        DateOnly fromDate,
        DateOnly toDate,
        Guid? entityId,
        CancellationToken cancellationToken = default);

    Task<int> PublishFullRefreshAsync(
        Guid hotelId,
        Guid? roomTypeId,
        Guid? ratePlanId,
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyList<string> syncTypes,
        Guid? entityId,
        CancellationToken cancellationToken = default);
}

