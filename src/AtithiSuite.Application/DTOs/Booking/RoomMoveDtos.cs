namespace AtithiSuite.Application.DTOs.Booking;

public sealed class RoomMoveOptionsQuery
{
    public Guid? CurrentRoomAssignmentId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public int? FloorId { get; set; }
    public string? Search { get; set; }
}

public sealed class RoomMoveOptionsDto
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public Guid? GuestId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public DateTime CheckInDate { get; set; }
    public DateTime CheckoutDate { get; set; }
    public string? RowVersion { get; set; }
    public CurrentRoomMoveAssignmentDto CurrentAssignment { get; set; } = new();
    public IReadOnlyList<CurrentRoomMoveAssignmentDto> CurrentAssignments { get; set; } = Array.Empty<CurrentRoomMoveAssignmentDto>();
    public IReadOnlyList<string> AllowedReasons { get; set; } = Array.Empty<string>();
    public RoomMoveDefaultsDto Defaults { get; set; } = new();
    public RoomMovePricingImpactDto PricingImpact { get; set; } = new();
    public IReadOnlyList<RoomMoveAvailableRoomDto> AvailableRooms { get; set; } = Array.Empty<RoomMoveAvailableRoomDto>();
}

public sealed class CurrentRoomMoveAssignmentDto
{
    public Guid AssignmentId { get; set; }
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? RatePlanName { get; set; }
    public string AssignmentStatus { get; set; } = "CheckedIn";
}

public sealed class RoomMoveDefaultsDto
{
    public DateTime MoveDateTimeUtc { get; set; }
    public bool MarkOldRoomDirty { get; set; } = true;
    public bool NotifyHousekeeping { get; set; } = true;
    public bool CreateMaintenanceRequest { get; set; }
    public bool SameRoomTypeOnly { get; set; } = true;
}

public sealed class RoomMovePricingImpactDto
{
    public decimal RateDifferenceAmount { get; set; }
    public decimal ChargeAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PostingMode { get; set; } = "RecordOnly";
}

public sealed class RoomMoveAvailableRoomDto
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

public sealed class RoomMoveRequest
{
    public Guid CurrentRoomAssignmentId { get; set; }
    public Guid NewRoomId { get; set; }
    public string MoveReason { get; set; } = string.Empty;
    public string? MoveRemarks { get; set; }
    public DateTime? MoveDateTimeUtc { get; set; }
    public bool MarkOldRoomDirty { get; set; } = true;
    public bool NotifyHousekeeping { get; set; } = true;
    public bool CreateMaintenanceRequest { get; set; }
    public decimal RateDifferenceAmount { get; set; }
    public decimal ChargeAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public string? BookingRowVersion { get; set; }
}

public sealed class RoomMoveOperationResponse
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = "Room moved successfully.";
    public RoomMoveResultDto Data { get; set; } = new();
}

public sealed class RoomMoveResultDto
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
    public string? RowVersion { get; set; }
}

public sealed class RoomMoveHistoryResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public IReadOnlyList<RoomMoveHistoryDto> Items { get; set; } = Array.Empty<RoomMoveHistoryDto>();
}

public sealed class RoomMoveHistoryDto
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
    public string CurrencyCode { get; set; } = "INR";
}
