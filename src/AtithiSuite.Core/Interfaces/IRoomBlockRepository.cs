namespace AtithiSuite.Core.Interfaces;

public interface IRoomBlockRepository
{
    Task<RoomBlockListResult> GetBlocksAsync(RoomBlockListCommand command, CancellationToken cancellationToken = default);
    Task<RoomBlockAccessRecord?> GetBlockAccessAsync(Guid blockId, CancellationToken cancellationToken = default);
    Task<RoomMaintenanceBlockResult?> CreateBlockAsync(CreateRoomBlockCommand command, CancellationToken cancellationToken = default);
    Task<RoomMaintenanceBlockResult?> ReleaseBlockAsync(RoomBlockActionCommand command, CancellationToken cancellationToken = default);
    Task<RoomMaintenanceBlockResult?> CancelBlockAsync(RoomBlockActionCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomBlockExpiryHotelContext>> ListActiveBlockExpiryHotelsAsync(string defaultTimeZoneId, CancellationToken cancellationToken = default);
    Task<int> ExpireDueBlocksAsync(DateOnly businessDate, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<int> ExpireDueBlocksAsync(Guid hotelId, DateOnly businessDate, Guid actorUserId, CancellationToken cancellationToken = default);
}

public sealed class RoomBlockExpiryHotelContext
{
    public Guid HotelId { get; set; }
    public string TimeZoneId { get; set; } = "India Standard Time";
}

public sealed class RoomBlockAccessRecord
{
    public Guid BlockId { get; set; }
    public Guid HotelId { get; set; }
}

public sealed class RoomBlockListCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? RoomNumber { get; set; }
    public string? BlockType { get; set; }
    public string? BlockStatus { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public Guid? MaintenanceRequestId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomBlockListResult
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<RoomMaintenanceBlockResult> Items { get; set; } = Array.Empty<RoomMaintenanceBlockResult>();
    public int TotalCount { get; set; }
}

public sealed class CreateRoomBlockCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public Guid RoomId { get; set; }
    public Guid? MaintenanceRequestId { get; set; }
    public string BlockType { get; set; } = "OutOfService";
    public string Reason { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public DateTime? FromDateTime { get; set; }
    public DateTime? ToDateTime { get; set; }
    public string? Description { get; set; }
    public byte[]? RoomRowVersion { get; set; }
    public Guid ActorUserId { get; set; }
}

public sealed class RoomBlockActionCommand
{
    public Guid BlockId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public byte[]? BlockRowVersion { get; set; }
    public Guid ActorUserId { get; set; }
    public string? ReleaseRemarks { get; set; }
    public string? Remarks { get; set; }
}

public class RoomMaintenanceBlockResult
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid? MaintenanceRequestId { get; set; }
    public string BlockType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public DateTime? FromDateTime { get; set; }
    public DateTime? ToDateTime { get; set; }
    public string? Description { get; set; }
    public string BlockStatus { get; set; } = "Active";
    public DateTime? ReleasedOnUtc { get; set; }
    public Guid? ReleasedBy { get; set; }
    public string? ReleaseRemarks { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public RoomActionFlagsResult Actions { get; set; } = new();
}
