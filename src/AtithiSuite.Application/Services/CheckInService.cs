using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ICheckInService
{
    Task<IReadOnlyList<ArrivalBookingDto>> GetArrivalsAsync(CheckInListQuery query, CancellationToken cancellationToken = default);
    Task<ArrivalListResponse> GetHotelArrivalsAsync(Guid hotelId, CheckInListQuery query, CancellationToken cancellationToken = default);
    Task<RoomAssignmentOptionsDto> GetRoomAssignmentOptionsAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssignableRoomDto>> GetAvailableRoomsAsync(Guid bookingId, AvailableRoomsRequest request, CancellationToken cancellationToken = default);
    Task<RoomAssignmentResponse> AssignRoomAsync(Guid bookingId, AssignRoomRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<OperationResponse> ReleaseRoomAssignmentAsync(Guid assignmentId, ReleaseRoomAssignmentRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CheckInReadinessDto> GetCheckInReadinessAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<CheckInResponse> CheckInAsync(Guid bookingId, CheckInRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<InHouseGuestsResponse> GetInHouseGuestsAsync(Guid hotelId, InHouseGuestsQuery query, CancellationToken cancellationToken = default);
    Task<RegistrationCardDto> GetRegistrationCardAsync(Guid bookingId, CancellationToken cancellationToken = default);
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
    private readonly IAuditLogService? _auditLogService;
    private readonly IReportLabelLocalizationService _labels;

    public CheckInService(ICheckInRepository repository, ILogger<CheckInService> logger, IAuditLogService? auditLogService = null, IReportLabelLocalizationService? labels = null)
    {
        _repository = repository;
        _logger = logger;
        _auditLogService = auditLogService;
        _labels = labels ?? new ReportLabelLocalizationService();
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

    public async Task<ArrivalListResponse> GetHotelArrivalsAsync(Guid hotelId, CheckInListQuery query, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty)
        {
            throw new CheckInValidationException("Arrival query is invalid.", new Dictionary<string, string[]>
            {
                ["hotelId"] = ["Hotel id is required."]
            });
        }

        var date = query.ArrivalDate ?? query.Date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var result = await _repository.GetHotelArrivalsAsync(new HotelArrivalsQuery
        {
            HotelId = hotelId,
            ArrivalDate = date,
            BookingStatus = Normalize(query.BookingStatus ?? query.Status),
            PaymentStatus = Normalize(query.PaymentStatus),
            RoomAssigned = Normalize(query.RoomAssigned),
            Search = Normalize(query.Search),
            PageNumber = NormalizePageNumber(query.PageNumber),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new ArrivalListResponse
        {
            HotelId = result.HotelId,
            ArrivalDate = result.ArrivalDate,
            Summary = new ArrivalSummaryDto
            {
                Arrivals = result.Summary.Arrivals,
                RoomAssigned = result.Summary.RoomAssigned,
                PendingAssignment = result.Summary.PendingAssignment,
                PendingPayment = result.Summary.PendingPayment
            },
            Items = result.Items.Select(MapArrival).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = NormalizePageNumber(query.PageNumber),
            PageSize = NormalizePageSize(query.PageSize)
        };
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

    public async Task<IReadOnlyList<AssignableRoomDto>> GetAvailableRoomsAsync(Guid bookingId, AvailableRoomsRequest request, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw new CheckInValidationException("Available room request is invalid.", new Dictionary<string, string[]>
            {
                ["bookingId"] = ["Booking id is required."]
            });
        }

        var rooms = await _repository.GetAvailableRoomsAsync(new AvailableRoomsQuery
        {
            BookingId = bookingId,
            RoomTypeId = request.RoomTypeId,
            CheckInDate = request.CheckInDate,
            CheckoutDate = request.CheckoutDate,
            FloorId = request.FloorId,
            BedTypeId = request.BedTypeId,
            ViewTypeId = request.ViewTypeId
        }, cancellationToken);

        return rooms.Select(MapAssignableRoom).ToList();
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
                GuestId = request.GuestId,
                AssignedFromDate = request.AssignedFromDate,
                AssignedToDate = request.AssignedToDate,
                ReplaceExistingAssignment = request.ReplaceExistingAssignment,
                OverrideHousekeeping = request.OverrideHousekeeping,
                ActorUserId = actorUserId,
                Remarks = Normalize(request.Remarks),
                BookingRowVersion = DecodeRowVersion(request.BookingRowVersion)
            }, cancellationToken);

            if (result is null)
            {
                throw new CheckInNotFoundException("Booking was not found.");
            }

            _logger.LogInformation("Room {RoomId} assigned to booking {BookingId}", request.RoomId, bookingId);
            await AuditLogWriter.WriteAsync(_auditLogService, "RoomAssignment", AuditLogWriter.Create, actorUserId, entityId: result.AssignmentId, newValue: new
            {
                result.BookingId,
                result.BookingNumber,
                request.RoomId,
                result.RoomNumber,
                result.AssignmentStatus,
                result.AssignedRooms,
                result.RequiredRooms
            }, cancellationToken: cancellationToken);

            return new RoomAssignmentResponse
            {
                BookingId = result.BookingId,
                BookingNumber = result.BookingNumber,
                BookingStatus = result.BookingStatus,
                AssignmentId = result.AssignmentId,
                RoomNumber = result.RoomNumber,
                AssignmentStatus = result.AssignmentStatus,
                AssignedRooms = result.AssignedRooms,
                RequiredRooms = result.RequiredRooms,
                RowVersion = EncodeRowVersion(result.RowVersion),
                Message = _labels.Message("checkin.roomAssigned", "Room assigned successfully.")
            };
        }
        catch (CheckInRepositoryException ex) when (ex.IsConflict)
        {
            throw new CheckInConflictException(ex.Message);
        }
    }

    public async Task<OperationResponse> ReleaseRoomAssignmentAsync(Guid assignmentId, ReleaseRoomAssignmentRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (assignmentId == Guid.Empty)
        {
            throw new CheckInValidationException("Room assignment release request is invalid.", new Dictionary<string, string[]>
            {
                ["assignmentId"] = ["Assignment id is required."]
            });
        }

        try
        {
            var released = await _repository.ReleaseRoomAssignmentAsync(new ReleaseRoomAssignmentCommand
            {
                AssignmentId = assignmentId,
                ActorUserId = actorUserId,
                Reason = Normalize(request.Reason) ?? "Released",
                Remarks = Normalize(request.Remarks),
                AssignmentRowVersion = DecodeRowVersion(request.AssignmentRowVersion, "assignmentRowVersion")
            }, cancellationToken);

            if (!released)
            {
                throw new CheckInNotFoundException("Room assignment was not found.");
            }

            _logger.LogInformation("Room assignment {AssignmentId} released", assignmentId);
            await AuditLogWriter.WriteAsync(_auditLogService, "RoomAssignment", AuditLogWriter.StatusChange, actorUserId, entityId: assignmentId, newValue: new
            {
                AssignmentId = assignmentId,
                Reason = request.Reason,
                request.Remarks
            }, cancellationToken: cancellationToken);
            return new OperationResponse { Message = _labels.Message("checkin.assignmentReleased", "Room assignment released successfully.") };
        }
        catch (CheckInRepositoryException ex) when (ex.IsConflict)
        {
            throw new CheckInConflictException(ex.Message);
        }
    }

    public async Task<CheckInReadinessDto> GetCheckInReadinessAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw new CheckInValidationException("Check-in readiness request is invalid.", new Dictionary<string, string[]>
            {
                ["bookingId"] = ["Booking id is required."]
            });
        }

        var result = await _repository.GetCheckInReadinessAsync(bookingId, cancellationToken);
        if (result is null)
        {
            throw new CheckInNotFoundException("Booking was not found.");
        }

        return MapReadiness(result);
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
                BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
                GuestDocumentsVerified = request.GuestDocumentsVerified || request.IdentityVerified,
                IdentityVerified = request.IdentityVerified || request.GuestDocumentsVerified,
                PaymentVerified = request.PaymentVerified,
                BalanceAllowed = request.BalanceAllowed,
                BalanceAllowedReason = Normalize(request.BalanceAllowedReason),
                VehicleNumber = Normalize(request.VehicleNumber),
                GuestSignatureUrl = Normalize(request.GuestSignatureUrl),
                OverrideHousekeeping = request.OverrideHousekeeping,
                ActorUserId = actorUserId,
                Remarks = Normalize(request.Remarks),
            }, cancellationToken);

            if (result is null)
            {
                throw new CheckInNotFoundException("Booking was not found.");
            }

            _logger.LogInformation("Booking {BookingId} checked in", bookingId);
            await AuditLogWriter.WriteAsync(_auditLogService, "CheckIn", AuditLogWriter.StatusChange, actorUserId, entityId: bookingId, newValue: new
            {
                result.BookingId,
                result.BookingNumber,
                result.BookingStatus,
                result.CheckedInOnUtc,
                result.AssignedRoomNumbers,
                request.GuestDocumentsVerified,
                request.PaymentVerified,
                request.BalanceAllowed
            }, cancellationToken: cancellationToken);

            return new CheckInResponse
            {
                BookingId = result.BookingId,
                BookingNumber = result.BookingNumber,
                BookingStatus = result.BookingStatus,
                CheckedInOnUtc = result.CheckedInOnUtc,
                AssignedRoomNumbers = result.AssignedRoomNumbers,
                RowVersion = EncodeRowVersion(result.RowVersion),
                RegistrationCardAvailable = true,
                Message = _labels.Message("checkin.completed", "Guest checked in successfully.")
            };
        }
        catch (CheckInRepositoryException ex) when (ex.IsConflict)
        {
            throw new CheckInConflictException(ex.Message);
        }
    }

    public async Task<InHouseGuestsResponse> GetInHouseGuestsAsync(Guid hotelId, InHouseGuestsQuery query, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty)
        {
            throw new CheckInValidationException("In-house guests query is invalid.", new Dictionary<string, string[]>
            {
                ["hotelId"] = ["Hotel id is required."]
            });
        }

        var date = query.Date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var result = await _repository.GetInHouseGuestsAsync(new InHouseGuestsQueryCore
        {
            HotelId = hotelId,
            Date = date,
            RoomTypeId = query.RoomTypeId,
            FloorId = query.FloorId,
            PaymentStatus = Normalize(query.PaymentStatus),
            Search = Normalize(query.Search),
            PageNumber = NormalizePageNumber(query.PageNumber),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new InHouseGuestsResponse
        {
            HotelId = result.HotelId,
            Date = result.Date,
            Items = result.Items.Select(x => new InHouseGuestDto
            {
                BookingId = x.BookingId,
                BookingNumber = x.BookingNumber,
                GuestName = x.GuestName,
                MobileNumber = x.MobileNumber,
                RoomNumbers = x.RoomNumbers,
                RoomTypeNames = x.RoomTypeNames,
                FloorNames = x.FloorNames,
                ActualCheckInOnUtc = x.ActualCheckInOnUtc,
                CheckInDate = x.CheckInDate,
                CheckoutDate = x.CheckoutDate,
                Nights = x.Nights,
                PaymentStatus = x.PaymentStatus,
                BalanceAmount = x.BalanceAmount,
                FolioBalanceAmount = x.BalanceAmount,
                CanCollectPayment = x.BalanceAmount > 0,
                CanViewFolio = true,
                CanPostCharge = true,
                CanRoomMove = true,
                CanExtendStay = false,
                CanCheckout = false
            }).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = NormalizePageNumber(query.PageNumber),
            PageSize = NormalizePageSize(query.PageSize)
        };
    }

    public async Task<RegistrationCardDto> GetRegistrationCardAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw new CheckInValidationException("Registration card request is invalid.", new Dictionary<string, string[]>
            {
                ["bookingId"] = ["Booking id is required."]
            });
        }

        RegistrationCardResult? result;
        try
        {
            result = await _repository.GetRegistrationCardAsync(bookingId, cancellationToken);
        }
        catch (CheckInRepositoryException ex) when (ex.IsConflict)
        {
            throw new CheckInConflictException(ex.Message);
        }
        if (result is null)
        {
            throw new CheckInNotFoundException("Booking was not found.");
        }

        return new RegistrationCardDto
        {
            HotelName = result.HotelName,
            HotelAddress = result.HotelAddress,
            BookingNumber = result.BookingNumber,
            GuestName = result.GuestName,
            MobileNumber = result.MobileNumber,
            Email = result.Email,
            DocumentType = result.DocumentType,
            DocumentNumber = MaskDocumentNumber(result.DocumentNumber),
            RoomNumbers = result.RoomNumbers,
            RoomTypeNames = result.RoomTypeNames,
            ActualCheckInOnUtc = result.ActualCheckInOnUtc,
            CheckoutDate = result.CheckoutDate,
            Adults = result.Adults,
            Children = result.Children,
            GrandTotalAmount = result.GrandTotalAmount,
            PaidAmount = result.PaidAmount,
            BalanceAmount = result.BalanceAmount,
            PaymentStatus = result.PaymentStatus,
            CurrencyCode = result.CurrencyCode,
            TermsAndConditions = result.TermsAndConditions,
        };
    }

    private static void ValidateAssignRoom(Guid bookingId, AssignRoomRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (bookingId == Guid.Empty) errors["bookingId"] = ["Booking id is required."];
        if (request.RoomId == Guid.Empty) errors["roomId"] = ["Physical room is required."];
        if (request.BookingRoomLineId == Guid.Empty) errors["bookingRoomLineId"] = ["Booking room line id is invalid."];
        if (request.AssignedFromDate.HasValue && request.AssignedToDate.HasValue && request.AssignedToDate <= request.AssignedFromDate)
        {
            errors["assignedToDate"] = ["Assigned to date must be after assigned from date."];
        }

        if (errors.Count > 0)
        {
            throw new CheckInValidationException("Room assignment request is invalid.", errors);
        }
    }

    private static void ValidateCheckIn(Guid bookingId, CheckInRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (bookingId == Guid.Empty) errors["bookingId"] = ["Booking id is required."];
        if (request.RoomId.HasValue && request.RoomId == Guid.Empty) errors["roomId"] = ["Room id is invalid."];
        if (request.BookingRoomLineId.HasValue && request.BookingRoomLineId == Guid.Empty) errors["bookingRoomLineId"] = ["Booking room line id is invalid."];
        if (request.BalanceAllowed && string.IsNullOrWhiteSpace(request.BalanceAllowedReason))
        {
            errors["balanceAllowedReason"] = ["Reason is required when check-in is allowed with balance."];
        }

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
        IdProofStatus = result.IdProofStatus,
        RoomAssignmentStatus = result.RoomAssignmentStatus,
        ExpectedArrivalTime = result.ExpectedArrivalTime,
        CanAssignRoom = result.CanAssignRoom,
        CanCheckIn = result.CanCheckIn,
        CanCollectPayment = result.CanCollectPayment,
        CanPrintRegistrationCard = result.CanPrintRegistrationCard,
        RowVersion = EncodeRowVersion(result.RowVersion),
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
                AssignmentStatus = assignment.AssignmentStatus,
                AssignedOnUtc = assignment.AssignedOnUtc,
            }).ToList()
        }).ToList(),
        Rooms = result.Rooms.Select(MapAssignableRoom).ToList()
    };

    private static AssignableRoomDto MapAssignableRoom(AssignableRoomResult room) => new()
    {
        RoomId = room.RoomId,
        RoomTypeId = room.RoomTypeId,
        RoomNumber = room.RoomNumber,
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
        BlockedReason = room.BlockedReason,
    };

    private static CheckInReadinessDto MapReadiness(CheckInReadinessResult result) => new()
    {
        BookingId = result.BookingId,
        BookingNumber = result.BookingNumber,
        CanCheckIn = result.CanCheckIn,
        RowVersion = EncodeRowVersion(result.RowVersion),
        Issues = result.Issues.Select(MapIssue).ToList(),
        Warnings = result.Warnings.Select(MapIssue).ToList(),
        Checklist = result.Checklist.Select(item => new CheckInChecklistItemDto
        {
            Code = item.Code,
            Label = item.Label,
            Status = item.Status,
            Message = item.Message
        }).ToList()
    };

    private static CheckInReadinessIssueDto MapIssue(CheckInReadinessIssueResult issue) => new()
    {
        Code = issue.Code,
        Message = issue.Message,
        Severity = issue.Severity,
        CanOverride = issue.CanOverride,
        RequiredPermission = issue.RequiredPermission
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int NormalizePageNumber(int value) => value < 1 ? 1 : value;

    private static int NormalizePageSize(int value) => value is < 1 or > 200 ? 50 : value;

    private static string? EncodeRowVersion(byte[]? rowVersion) =>
        rowVersion is null || rowVersion.Length == 0 ? null : Convert.ToBase64String(rowVersion);

    private static byte[]? DecodeRowVersion(string? rowVersion, string fieldName = "bookingRowVersion")
    {
        if (string.IsNullOrWhiteSpace(rowVersion)) return null;
        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            throw new CheckInValidationException("Check-in request is invalid.", new Dictionary<string, string[]>
            {
                [fieldName] = ["Row version is invalid."]
            });
        }
    }

    private static string? MaskDocumentNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var trimmed = value.Trim();
        if (trimmed.Length <= 4) return trimmed;
        return $"XXXX-XXXX-{trimmed[^4..]}";
    }
}

public sealed class AvailableRoomsRequest
{
    public Guid? RoomTypeId { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public int? FloorId { get; set; }
    public int? BedTypeId { get; set; }
    public int? ViewTypeId { get; set; }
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
