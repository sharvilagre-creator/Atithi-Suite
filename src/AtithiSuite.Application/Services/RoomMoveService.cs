using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IRoomMoveService
{
    Task<RoomMoveOptionsDto> GetOptionsAsync(Guid bookingId, RoomMoveOptionsQuery query, CancellationToken cancellationToken = default);
    Task<RoomMoveOperationResponse> MoveRoomAsync(Guid bookingId, RoomMoveRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<RoomMoveHistoryResponse> GetHistoryAsync(Guid bookingId, CancellationToken cancellationToken = default);
}

public sealed class RoomMoveService : IRoomMoveService
{
    private static readonly string[] Reasons =
    [
        "Guest Request",
        "AC Problem",
        "Plumbing Issue",
        "Electrical Issue",
        "Noise Complaint",
        "Cleaning Issue",
        "Wrong Room Assigned",
        "Maintenance Required",
        "Manager Decision",
        "Other"
    ];

    private static readonly HashSet<string> AllowedReasons = new(Reasons, StringComparer.OrdinalIgnoreCase);

    private readonly IRoomMoveRepository _repository;
    private readonly ILogger<RoomMoveService> _logger;
    private readonly IAuditLogService? _auditLogService;

    public RoomMoveService(IRoomMoveRepository repository, ILogger<RoomMoveService> logger, IAuditLogService? auditLogService = null)
    {
        _repository = repository;
        _logger = logger;
        _auditLogService = auditLogService;
    }

    public async Task<RoomMoveOptionsDto> GetOptionsAsync(Guid bookingId, RoomMoveOptionsQuery query, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw new RoomMoveValidationException("Room move options request is invalid.", new Dictionary<string, string[]>
            {
                ["bookingId"] = ["Booking id is required."]
            });
        }

        RoomMoveOptionsResult? result;
        try
        {
            result = await _repository.GetOptionsAsync(new RoomMoveOptionsQueryCore
            {
                BookingId = bookingId,
                CurrentRoomAssignmentId = query.CurrentRoomAssignmentId,
                RoomTypeId = query.RoomTypeId,
                FloorId = query.FloorId,
                Search = Normalize(query.Search)
            }, cancellationToken);
        }
        catch (RoomMoveRepositoryException ex) when (ex.IsConflict)
        {
            throw new RoomMoveConflictException(ex.Message);
        }

        if (result is null)
        {
            throw new RoomMoveNotFoundException("Checked-in room assignment was not found for this booking.");
        }

        return MapOptions(result);
    }

    public async Task<RoomMoveOperationResponse> MoveRoomAsync(Guid bookingId, RoomMoveRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        ValidateMoveRequest(bookingId, request);

        try
        {
            var result = await _repository.MoveRoomAsync(new RoomMoveCommand
            {
                BookingId = bookingId,
                CurrentRoomAssignmentId = request.CurrentRoomAssignmentId,
                NewRoomId = request.NewRoomId,
                MoveReason = request.MoveReason.Trim(),
                MoveRemarks = Normalize(request.MoveRemarks),
                MoveDateTimeUtc = request.MoveDateTimeUtc?.ToUniversalTime() ?? DateTime.UtcNow,
                MarkOldRoomDirty = request.MarkOldRoomDirty,
                NotifyHousekeeping = request.NotifyHousekeeping,
                CreateMaintenanceRequest = request.CreateMaintenanceRequest,
                RateDifferenceAmount = request.RateDifferenceAmount,
                ChargeAmount = request.ChargeAmount,
                RefundAmount = request.RefundAmount,
                BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
                ActorUserId = actorUserId
            }, cancellationToken);

            if (result is null)
            {
                throw new RoomMoveNotFoundException("Booking or checked-in room assignment was not found.");
            }

            _logger.LogInformation(
                "Room move completed for booking {BookingId}: {OldRoomNumber} to {NewRoomNumber} by {ActorUserId}",
                bookingId,
                result.OldRoomNumber,
                result.NewRoomNumber,
                actorUserId);

            await AuditLogWriter.WriteAsync(_auditLogService, "RoomMove", AuditLogWriter.StatusChange, actorUserId, entityId: result.RoomMoveHistoryId, newValue: new
            {
                result.BookingId,
                result.BookingNumber,
                result.OldRoomNumber,
                result.NewRoomNumber,
                request.MoveReason,
                request.MoveRemarks,
                request.MarkOldRoomDirty,
                request.NotifyHousekeeping
            }, cancellationToken: cancellationToken);

            return new RoomMoveOperationResponse
            {
                Success = true,
                Message = "Room moved successfully.",
                Data = MapResult(result)
            };
        }
        catch (RoomMoveRepositoryException ex) when (ex.IsConflict)
        {
            _logger.LogWarning(ex, "Room move conflict for booking {BookingId}", bookingId);
            throw new RoomMoveConflictException(ex.Message);
        }
    }

    public async Task<RoomMoveHistoryResponse> GetHistoryAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw new RoomMoveValidationException("Room move history request is invalid.", new Dictionary<string, string[]>
            {
                ["bookingId"] = ["Booking id is required."]
            });
        }

        var result = await _repository.GetHistoryAsync(bookingId, cancellationToken);
        if (result is null)
        {
            throw new RoomMoveNotFoundException("Booking was not found.");
        }

        return new RoomMoveHistoryResponse
        {
            BookingId = result.BookingId,
            BookingNumber = result.BookingNumber,
            Items = result.Items.Select(item => new RoomMoveHistoryDto
            {
                RoomMoveHistoryId = item.RoomMoveHistoryId,
                OldRoomNumber = item.OldRoomNumber,
                NewRoomNumber = item.NewRoomNumber,
                OldRoomTypeName = item.OldRoomTypeName,
                NewRoomTypeName = item.NewRoomTypeName,
                MoveReason = item.MoveReason,
                MoveRemarks = item.MoveRemarks,
                MovedOnUtc = item.MovedOnUtc,
                MovedByUserName = item.MovedByUserName,
                OldRoomStatusAfterMove = item.OldRoomStatusAfterMove,
                NewRoomStatusAfterMove = item.NewRoomStatusAfterMove,
                RateDifferenceAmount = item.RateDifferenceAmount,
                ChargeAmount = item.ChargeAmount,
                RefundAmount = item.RefundAmount,
                CurrencyCode = "INR"
            }).ToList()
        };
    }

    private static void ValidateMoveRequest(Guid bookingId, RoomMoveRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (bookingId == Guid.Empty) errors["bookingId"] = ["Booking id is required."];
        if (request.CurrentRoomAssignmentId == Guid.Empty) errors["currentRoomAssignmentId"] = ["Current room assignment is required."];
        if (request.NewRoomId == Guid.Empty) errors["newRoomId"] = ["New room is required."];
        if (string.IsNullOrWhiteSpace(request.MoveReason)) errors["moveReason"] = ["Move reason is required."];
        if (!string.IsNullOrWhiteSpace(request.MoveReason) && !AllowedReasons.Contains(request.MoveReason.Trim()))
        {
            errors["moveReason"] = ["Move reason is not valid."];
        }
        if (request.MoveReason.Equals("Other", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(request.MoveRemarks))
        {
            errors["moveRemarks"] = ["Remarks are required when move reason is Other."];
        }
        if (request.RateDifferenceAmount < 0) errors["rateDifferenceAmount"] = ["Rate difference amount cannot be negative."];
        if (request.ChargeAmount < 0) errors["chargeAmount"] = ["Charge amount cannot be negative."];
        if (request.RefundAmount < 0) errors["refundAmount"] = ["Refund amount cannot be negative."];

        if (errors.Count > 0)
        {
            throw new RoomMoveValidationException("Room move request is invalid.", errors);
        }
    }

    private static RoomMoveOptionsDto MapOptions(RoomMoveOptionsResult result) => new()
    {
        BookingId = result.BookingId,
        BookingNumber = result.BookingNumber,
        HotelId = result.HotelId,
        GuestId = result.GuestId,
        GuestName = result.GuestName,
        BookingStatus = result.BookingStatus,
        CheckInDate = result.CheckInDate,
        CheckoutDate = result.CheckoutDate,
        RowVersion = EncodeRowVersion(result.RowVersion),
        CurrentAssignment = MapAssignment(result.CurrentAssignment),
        CurrentAssignments = result.CurrentAssignments.Select(MapAssignment).ToList(),
        AllowedReasons = Reasons,
        Defaults = new RoomMoveDefaultsDto { MoveDateTimeUtc = DateTime.UtcNow },
        PricingImpact = new RoomMovePricingImpactDto(),
        AvailableRooms = result.AvailableRooms.Select(room => new RoomMoveAvailableRoomDto
        {
            RoomId = room.RoomId,
            RoomNumber = room.RoomNumber,
            RoomTypeId = room.RoomTypeId,
            RoomTypeName = room.RoomTypeName,
            FloorName = room.FloorName,
            BuildingName = room.BuildingName,
            BedTypeName = room.BedTypeName,
            ViewTypeName = room.ViewTypeName,
            OccupancyStatus = room.OccupancyStatus,
            HousekeepingStatus = room.HousekeepingStatus,
            MaintenanceStatus = room.MaintenanceStatus,
            OperationalStatus = room.OperationalStatus,
            IsAvailableForBooking = room.IsAvailableForBooking,
            IsEligible = room.IsEligible,
            BlockedReason = room.BlockedReason
        }).ToList()
    };

    private static CurrentRoomMoveAssignmentDto MapAssignment(CurrentRoomMoveAssignmentResult assignment) => new()
    {
        AssignmentId = assignment.AssignmentId,
        RoomId = assignment.RoomId,
        RoomNumber = assignment.RoomNumber,
        RoomTypeId = assignment.RoomTypeId,
        RoomTypeName = assignment.RoomTypeName,
        FloorName = assignment.FloorName,
        RatePlanId = assignment.RatePlanId,
        RatePlanName = assignment.RatePlanName,
        AssignmentStatus = assignment.AssignmentStatus
    };

    private static RoomMoveResultDto MapResult(RoomMoveCommandResult result) => new()
    {
        RoomMoveHistoryId = result.RoomMoveHistoryId,
        BookingId = result.BookingId,
        BookingNumber = result.BookingNumber,
        BookingStatus = result.BookingStatus,
        OldRoomNumber = result.OldRoomNumber,
        NewRoomNumber = result.NewRoomNumber,
        OldAssignmentStatus = result.OldAssignmentStatus,
        NewAssignmentStatus = result.NewAssignmentStatus,
        OldRoomStatusAfterMove = result.OldRoomStatusAfterMove,
        NewRoomStatusAfterMove = result.NewRoomStatusAfterMove,
        MovedOnUtc = result.MovedOnUtc,
        RowVersion = EncodeRowVersion(result.RowVersion)
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? EncodeRowVersion(byte[]? rowVersion) =>
        rowVersion is null || rowVersion.Length == 0 ? null : Convert.ToBase64String(rowVersion);

    private static byte[]? DecodeRowVersion(string? rowVersion)
    {
        if (string.IsNullOrWhiteSpace(rowVersion)) return null;
        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            throw new RoomMoveValidationException("Room move request is invalid.", new Dictionary<string, string[]>
            {
                ["bookingRowVersion"] = ["Booking row version is invalid."]
            });
        }
    }
}

public sealed class RoomMoveValidationException : Exception
{
    public RoomMoveValidationException(string message, Dictionary<string, string[]> errors) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }
}

public sealed class RoomMoveConflictException : Exception
{
    public RoomMoveConflictException(string message) : base(message)
    {
    }
}

public sealed class RoomMoveNotFoundException : Exception
{
    public RoomMoveNotFoundException(string message) : base(message)
    {
    }
}
