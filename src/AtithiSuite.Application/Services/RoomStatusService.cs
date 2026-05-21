using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IRoomStatusService
{
    Task<RoomStatusBoardResponse> GetBoardAsync(Guid hotelId, RoomStatusBoardQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<RoomStatusHistoryResponse> GetHistoryAsync(Guid roomId, RoomStatusHistoryQuery query, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class RoomStatusService : IRoomStatusService
{
    private static readonly HashSet<string> OccupancyStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Vacant", "Occupied", "Reserved", "DueIn", "DueOut", "CheckedOut"
    };

    private static readonly HashSet<string> HousekeepingStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Clean", "Dirty", "InCleaning", "Inspected", "Blocked"
    };

    private static readonly HashSet<string> MaintenanceStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "None", "UnderMaintenance", "OutOfService", "OutOfOrder"
    };

    private static readonly HashSet<string> OperationalStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Active", "Inactive"
    };

    private readonly IRoomStatusRepository _repository;

    public RoomStatusService(IRoomStatusRepository repository) => _repository = repository;

    public async Task<RoomStatusBoardResponse> GetBoardAsync(Guid hotelId, RoomStatusBoardQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        HousekeepingService.ValidateOptional("occupancyStatus", query.OccupancyStatus, OccupancyStatuses, errors);
        HousekeepingService.ValidateOptional("housekeepingStatus", query.HousekeepingStatus, HousekeepingStatuses, errors);
        HousekeepingService.ValidateOptional("maintenanceStatus", query.MaintenanceStatus, MaintenanceStatuses, errors);
        HousekeepingService.ValidateOptional("operationalStatus", query.OperationalStatus, OperationalStatuses, errors);
        HousekeepingService.ThrowIfInvalid("Room status board query is invalid.", errors);

        var pageNumber = HousekeepingService.Page(query.PageNumber);
        var pageSize = HousekeepingService.PageSize(query.PageSize);
        var result = await _repository.GetBoardAsync(new RoomStatusBoardCommand
        {
            HotelId = hotelId,
            LanguageCode = HousekeepingService.CurrentLanguageCode(),
            BuildingId = query.BuildingId,
            FloorId = query.FloorId,
            RoomTypeId = query.RoomTypeId,
            OccupancyStatus = HousekeepingService.NormalizeOptional(query.OccupancyStatus),
            HousekeepingStatus = HousekeepingService.NormalizeOptional(query.HousekeepingStatus),
            MaintenanceStatus = HousekeepingService.NormalizeOptional(query.MaintenanceStatus),
            OperationalStatus = HousekeepingService.NormalizeOptional(query.OperationalStatus),
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return new RoomStatusBoardResponse
        {
            HotelId = result.HotelId,
            Items = result.Items.Select(MapBoardRow).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<RoomStatusHistoryResponse> GetHistoryAsync(Guid roomId, RoomStatusHistoryQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (roomId == Guid.Empty) errors["roomId"] = ["Room is required."];
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.ToDate.Value < query.FromDate.Value)
        {
            errors["toDate"] = ["To date must be on or after from date."];
        }

        HousekeepingService.ThrowIfInvalid("Room status history query is invalid.", errors);

        var pageNumber = HousekeepingService.Page(query.PageNumber);
        var pageSize = HousekeepingService.PageSize(query.PageSize);
        var result = await _repository.GetHistoryAsync(new RoomStatusHistoryCommand
        {
            RoomId = roomId,
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            StatusCategory = HousekeepingService.NormalizeOptional(query.StatusCategory),
            SourceTransactionType = HousekeepingService.NormalizeOptional(query.SourceTransactionType),
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return new RoomStatusHistoryResponse
        {
            RoomId = result.RoomId,
            Items = result.Items.Select(MapHistory).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    private static RoomStatusBoardRowDto MapBoardRow(RoomStatusBoardRowResult row) => new()
    {
        RoomId = row.RoomId,
        RoomNumber = row.RoomNumber,
        RoomTypeName = row.RoomTypeName,
        FloorName = row.FloorName,
        OccupancyStatus = row.OccupancyStatus,
        HousekeepingStatus = row.HousekeepingStatus,
        MaintenanceStatus = row.MaintenanceStatus,
        OperationalStatus = row.OperationalStatus,
        CurrentGuest = row.CurrentGuest,
        CurrentBookingId = row.CurrentBookingId,
        NextArrivalDate = row.NextArrivalDate,
        NextArrivalGuest = row.NextArrivalGuest,
        RowVersion = HousekeepingService.EncodeRowVersion(row.RowVersion),
        Actions = HousekeepingService.MapActions(row.Actions)
    };

    private static RoomStatusHistoryDto MapHistory(RoomStatusHistoryEntryResult row) => new()
    {
        Id = row.Id,
        RoomId = row.RoomId,
        HotelId = row.HotelId,
        StatusCategory = row.StatusCategory,
        OldStatus = row.OldStatus,
        NewStatus = row.NewStatus,
        Reason = row.Reason,
        Remarks = row.Remarks,
        SourceTransactionType = row.SourceTransactionType,
        SourceTransactionId = row.SourceTransactionId,
        ChangedBy = row.ChangedBy,
        ChangedOnUtc = row.ChangedOnUtc
    };
}
