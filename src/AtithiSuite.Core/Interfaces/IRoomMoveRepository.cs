namespace AtithiSuite.Core.Interfaces;

public interface IRoomMoveRepository
{
    Task<RoomMoveOptionsResult?> GetOptionsAsync(RoomMoveOptionsQueryCore query, CancellationToken cancellationToken = default);
    Task<RoomMoveCommandResult?> MoveRoomAsync(RoomMoveCommand command, CancellationToken cancellationToken = default);
    Task<RoomMoveHistoryResult?> GetHistoryAsync(Guid bookingId, CancellationToken cancellationToken = default);
}

public sealed class RoomMoveOptionsQueryCore
{
    public Guid BookingId { get; set; }
    public Guid? CurrentRoomAssignmentId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public int? FloorId { get; set; }
    public string? Search { get; set; }
}

public sealed class RoomMoveOptionsResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public Guid? GuestId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public DateTime CheckInDate { get; set; }
    public DateTime CheckoutDate { get; set; }
    public byte[]? RowVersion { get; set; }
    public CurrentRoomMoveAssignmentResult CurrentAssignment { get; set; } = new();
    public IReadOnlyList<CurrentRoomMoveAssignmentResult> CurrentAssignments { get; set; } = Array.Empty<CurrentRoomMoveAssignmentResult>();
    public IReadOnlyList<RoomMoveAvailableRoomResult> AvailableRooms { get; set; } = Array.Empty<RoomMoveAvailableRoomResult>();
}

public sealed class CurrentRoomMoveAssignmentResult
{
    public Guid AssignmentId { get; set; }
    public Guid BookingRoomLineId { get; set; }
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? RatePlanName { get; set; }
    public string AssignmentStatus { get; set; } = "CheckedIn";
}

public sealed class RoomMoveAvailableRoomResult
{
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public string? BuildingName { get; set; }
    public string? BedTypeName { get; set; }
    public string? ViewTypeName { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; }
    public bool IsEligible { get; set; }
    public string? BlockedReason { get; set; }
}

public sealed class RoomMoveCommand
{
    public Guid BookingId { get; set; }
    public Guid CurrentRoomAssignmentId { get; set; }
    public Guid NewRoomId { get; set; }
    public string MoveReason { get; set; } = string.Empty;
    public string? MoveRemarks { get; set; }
    public DateTime MoveDateTimeUtc { get; set; }
    public bool MarkOldRoomDirty { get; set; } = true;
    public bool NotifyHousekeeping { get; set; } = true;
    public bool CreateMaintenanceRequest { get; set; }
    public decimal RateDifferenceAmount { get; set; }
    public decimal ChargeAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public byte[]? BookingRowVersion { get; set; }
    public Guid ActorUserId { get; set; }
}

public sealed class RoomMoveCommandResult
{
    public Guid RoomMoveHistoryId { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = "CheckedIn";
    public string OldRoomNumber { get; set; } = string.Empty;
    public string NewRoomNumber { get; set; } = string.Empty;
    public string OldAssignmentStatus { get; set; } = "Changed";
    public string NewAssignmentStatus { get; set; } = "CheckedIn";
    public string OldRoomStatusAfterMove { get; set; } = string.Empty;
    public string NewRoomStatusAfterMove { get; set; } = string.Empty;
    public DateTime MovedOnUtc { get; set; }
    public byte[]? RowVersion { get; set; }
}

public sealed class RoomMoveHistoryResult
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public IReadOnlyList<RoomMoveHistoryItemResult> Items { get; set; } = Array.Empty<RoomMoveHistoryItemResult>();
}

public sealed class RoomMoveHistoryItemResult
{
    public Guid RoomMoveHistoryId { get; set; }
    public string OldRoomNumber { get; set; } = string.Empty;
    public string NewRoomNumber { get; set; } = string.Empty;
    public string OldRoomTypeName { get; set; } = string.Empty;
    public string NewRoomTypeName { get; set; } = string.Empty;
    public string MoveReason { get; set; } = string.Empty;
    public string? MoveRemarks { get; set; }
    public DateTime MovedOnUtc { get; set; }
    public string? MovedByUserName { get; set; }
    public string OldRoomStatusAfterMove { get; set; } = string.Empty;
    public string NewRoomStatusAfterMove { get; set; } = string.Empty;
    public decimal RateDifferenceAmount { get; set; }
    public decimal ChargeAmount { get; set; }
    public decimal RefundAmount { get; set; }
}

public sealed class RoomMoveRepositoryException : Exception
{
    public RoomMoveRepositoryException(string message, bool isConflict = false, Exception? innerException = null)
        : base(message, innerException) => IsConflict = isConflict;

    public bool IsConflict { get; }
}
