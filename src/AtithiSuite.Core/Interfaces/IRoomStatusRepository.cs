namespace AtithiSuite.Core.Interfaces;

public interface IRoomStatusRepository
{
    Task<RoomStatusBoardResult> GetBoardAsync(RoomStatusBoardCommand command, CancellationToken cancellationToken = default);
    Task<RoomStatusHistoryResult> GetHistoryAsync(RoomStatusHistoryCommand command, CancellationToken cancellationToken = default);
}

public sealed class RoomStatusBoardCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public int? BuildingId { get; set; }
    public int? FloorId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public string? OperationalStatus { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomStatusBoardResult
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<RoomStatusBoardRowResult> Items { get; set; } = Array.Empty<RoomStatusBoardRowResult>();
    public int TotalCount { get; set; }
}

public class RoomStatusBoardRowResult
{
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public string? CurrentGuest { get; set; }
    public Guid? CurrentBookingId { get; set; }
    public DateOnly? NextArrivalDate { get; set; }
    public string? NextArrivalGuest { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public RoomActionFlagsResult Actions { get; set; } = new();
}

public sealed class RoomStatusHistoryCommand
{
    public Guid RoomId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? StatusCategory { get; set; }
    public string? SourceTransactionType { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomStatusHistoryResult
{
    public Guid RoomId { get; set; }
    public IReadOnlyList<RoomStatusHistoryEntryResult> Items { get; set; } = Array.Empty<RoomStatusHistoryEntryResult>();
    public int TotalCount { get; set; }
}

public class RoomStatusHistoryEntryResult
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public Guid? HotelId { get; set; }
    public string StatusCategory { get; set; } = string.Empty;
    public string? OldStatus { get; set; }
    public string? NewStatus { get; set; }
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
    public string? SourceTransactionType { get; set; }
    public Guid? SourceTransactionId { get; set; }
    public Guid? ChangedBy { get; set; }
    public DateTime ChangedOnUtc { get; set; }
}
