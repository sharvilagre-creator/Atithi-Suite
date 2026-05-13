using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ICheckInService
{
    Task<IReadOnlyList<ArrivalBookingDto>> GetArrivalsAsync(CheckInListQuery query, CancellationToken cancellationToken = default);
    Task<RoomAssignmentOptionsDto> GetRoomAssignmentOptionsAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<RoomAssignmentResponse> AssignRoomAsync(Guid bookingId, AssignRoomRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CheckInResponse> CheckInAsync(Guid bookingId, CheckInRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
}

public sealed class CheckInService : ICheckInService
{
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "PendingPayment",
        "Hold",
        "Confirmed",
        "CheckedIn",
    };

    private readonly ICheckInRepository _repository;
    private readonly ILogger<CheckInService> _logger;

    public CheckInService(ICheckInRepository repository, ILogger<CheckInService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ArrivalBookingDto>> GetArrivalsAsync(CheckInListQuery query, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(query.Status) && !AllowedStatuses.Contains(query.Status))
        {
            throw new CheckInValidationException("Arrival query is invalid.", new Dictionary<string, string[]>
            {
                ["status"] = ["Status is not valid for check-in or room assignment."]
            });
        }

        var rows = await _repository.GetArrivalsAsync(new CheckInQuery
        {
            HotelId = query.HotelId,
            Date = query.Date,
            Status = Normalize(query.Status),
            Search = Normalize(query.Search),
            Mode = Normalize(query.Mode),
        }, cancellationToken);

        return rows.Select(MapArrival).ToList();
    }

    public async Task<RoomAssignmentOptionsDto> GetRoomAssignmentOptionsAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw new CheckInValidationException("Room assignment request is invalid.", new Dictionary<string, string[]>
            {
                ["bookingId"] = ["Booking id is required."]
            });
        }

        var result = await _repository.GetRoomAssignmentOptionsAsync(bookingId, cancellationToken);
        if (result is null)
        {
            throw new CheckInNotFoundException("Booking was not found.");
        }

        return MapOptions(result);
    }

    public async Task<RoomAssignmentResponse> AssignRoomAsync(Guid bookingId, AssignRoomRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        ValidateAssignRoom(bookingId, request);

        try
        {
            var result = await _repository.AssignRoomAsync(new RoomAssignmentCommand
            {
                BookingId = bookingId,
                BookingRoomLineId = request.BookingRoomLineId,
                RoomId = request.RoomId,
                ReplaceExistingAssignment = request.ReplaceExistingAssignment,
                OverrideHousekeeping = request.OverrideHousekeeping,
                ActorUserId = actorUserId,
                Remarks = Normalize(request.Remarks),
            }, cancellationToken);

            if (result is null)
            {
                throw new CheckInNotFoundException("Booking was not found.");
            }

            _logger.LogInformation("Room {RoomId} assigned to booking {BookingId}", request.RoomId, bookingId);

            return new RoomAssignmentResponse
            {
                BookingId = result.BookingId,
                BookingNumber = result.BookingNumber,
                BookingStatus = result.BookingStatus,
                RoomNumber = result.RoomNumber,
                AssignedRooms = result.AssignedRooms,
                RequiredRooms = result.RequiredRooms,
                Message = "Room assigned successfully."
            };
        }
        catch (CheckInRepositoryException ex) when (ex.IsConflict)
        {
            throw new CheckInConflictException(ex.Message);
        }
    }

    public async Task<CheckInResponse> CheckInAsync(Guid bookingId, CheckInRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        ValidateCheckIn(bookingId, request);

        try
        {
            var result = await _repository.CheckInAsync(new CheckInCommand
            {
                BookingId = bookingId,
                BookingRoomLineId = request.BookingRoomLineId,
                RoomId = request.RoomId,
                GuestDocumentsVerified = request.GuestDocumentsVerified,
                OverrideHousekeeping = request.OverrideHousekeeping,
                ActorUserId = actorUserId,
                Remarks = Normalize(request.Remarks),
            }, cancellationToken);

            if (result is null)
            {
                throw new CheckInNotFoundException("Booking was not found.");
            }

            _logger.LogInformation("Booking {BookingId} checked in", bookingId);

            return new CheckInResponse
            {
                BookingId = result.BookingId,
                BookingNumber = result.BookingNumber,
                BookingStatus = result.BookingStatus,
                CheckedInOnUtc = result.CheckedInOnUtc,
                AssignedRoomNumbers = result.AssignedRoomNumbers,
                Message = "Guest checked in successfully."
            };
        }
        catch (CheckInRepositoryException ex) when (ex.IsConflict)
        {
            throw new CheckInConflictException(ex.Message);
        }
    }

    private static void ValidateAssignRoom(Guid bookingId, AssignRoomRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (bookingId == Guid.Empty) errors["bookingId"] = ["Booking id is required."];
        if (request.RoomId == Guid.Empty) errors["roomId"] = ["Physical room is required."];
        if (request.BookingRoomLineId == Guid.Empty) errors["bookingRoomLineId"] = ["Booking room line id is invalid."];

        if (errors.Count > 0)
        {
            throw new CheckInValidationException("Room assignment request is invalid.", errors);
        }
    }

    private static void ValidateCheckIn(Guid bookingId, CheckInRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (bookingId == Guid.Empty) errors["bookingId"] = ["Booking id is required."];
        if (request.RoomId == Guid.Empty) errors["roomId"] = ["Room id is invalid."];
        if (request.BookingRoomLineId == Guid.Empty) errors["bookingRoomLineId"] = ["Booking room line id is invalid."];

        if (errors.Count > 0)
        {
            throw new CheckInValidationException("Check-in request is invalid.", errors);
        }
    }

    private static ArrivalBookingDto MapArrival(CheckInArrivalResult result) => new()
    {
        BookingId = result.BookingId,
        BookingNumber = result.BookingNumber,
        HotelId = result.HotelId,
        HotelName = result.HotelName,
        BookingStatus = result.BookingStatus,
        PaymentStatus = result.PaymentStatus,
        CheckInDate = result.CheckInDate,
        CheckoutDate = result.CheckoutDate,
        Nights = result.Nights,
        Adults = result.Adults,
        Children = result.Children,
        TotalRooms = result.TotalRooms,
        CustomerName = result.CustomerName,
        CustomerMobile = result.CustomerMobile,
        PrimaryGuestName = result.PrimaryGuestName,
        PrimaryGuestMobile = result.PrimaryGuestMobile,
        RoomTypeNames = result.RoomTypeNames,
        AssignedRoomNumbers = result.AssignedRoomNumbers,
        RequiredRooms = result.RequiredRooms,
        AssignedRooms = result.AssignedRooms,
        GrandTotalAmount = result.GrandTotalAmount,
        PaidAmount = result.PaidAmount,
        BalanceAmount = result.BalanceAmount,
        ExpectedArrivalOnUtc = result.ExpectedArrivalOnUtc,
        ConfirmedOnUtc = result.ConfirmedOnUtc,
        CheckedInOnUtc = result.CheckedInOnUtc,
    };

    private static RoomAssignmentOptionsDto MapOptions(RoomAssignmentOptionsResult result) => new()
    {
        Booking = MapArrival(result.Booking),
        RoomLines = result.RoomLines.Select(line => new BookingRoomLineAssignmentDto
        {
            BookingRoomLineId = line.BookingRoomLineId,
            LineNumber = line.LineNumber,
            RoomTypeId = line.RoomTypeId,
            RoomTypeName = line.RoomTypeName,
            RatePlanId = line.RatePlanId,
            RatePlanName = line.RatePlanName,
            NumberOfRooms = line.NumberOfRooms,
            AssignedRooms = line.AssignedRooms,
            Assignments = line.Assignments.Select(assignment => new AssignedRoomDto
            {
                AssignmentId = assignment.AssignmentId,
                RoomId = assignment.RoomId,
                RoomNumber = assignment.RoomNumber,
                FloorName = assignment.FloorName,
                BuildingName = assignment.BuildingName,
                AssignedOnUtc = assignment.AssignedOnUtc,
            }).ToList()
        }).ToList(),
        Rooms = result.Rooms.Select(room => new AssignableRoomDto
        {
            RoomId = room.RoomId,
            RoomTypeId = room.RoomTypeId,
            RoomNumber = room.RoomNumber,
            RoomTypeName = room.RoomTypeName,
            FloorName = room.FloorName,
            BuildingName = room.BuildingName,
            OccupancyStatus = room.OccupancyStatus,
            HousekeepingStatus = room.HousekeepingStatus,
            MaintenanceStatus = room.MaintenanceStatus,
            OperationalStatus = room.OperationalStatus,
            IsAvailableForBooking = room.IsAvailableForBooking,
            IsEligible = room.IsEligible,
            BlockedReason = room.BlockedReason,
        }).ToList()
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class CheckInValidationException : Exception
{
    public CheckInValidationException(string message, Dictionary<string, string[]> errors) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }
}

public sealed class CheckInConflictException : Exception
{
    public CheckInConflictException(string message) : base(message)
    {
    }
}

public sealed class CheckInNotFoundException : Exception
{
    public CheckInNotFoundException(string message) : base(message)
    {
    }
}
