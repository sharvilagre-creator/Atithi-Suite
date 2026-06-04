using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IBookingPlannerService
{
    Task<BookingPlannerResponse> GetPlannerAsync(Guid hotelId, BookingPlannerQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerDaySummaryResponse> GetDaySummaryAsync(Guid hotelId, BookingPlannerDaySummaryQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerMonthSummaryResponse> GetMonthSummaryAsync(Guid hotelId, BookingPlannerMonthSummaryQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerMovePreviewResponse> PreviewMoveAsync(BookingPlannerMovePreviewRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerMoveResponse> MoveAsync(BookingPlannerMoveRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerResizePreviewResponse> PreviewResizeAsync(BookingPlannerResizePreviewRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerResizeResponse> ResizeAsync(BookingPlannerResizeRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerQuickViewResponse?> GetQuickViewAsync(Guid bookingId, Guid? hotelId, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingPlannerModificationHistoryDto>> GetModificationHistoryAsync(Guid bookingId, Guid? hotelId, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerRoomSplitPreviewResponse> PreviewSplitAsync(Guid bookingId, BookingPlannerRoomSplitPreviewRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerRoomSplitResponse> SplitAsync(Guid bookingId, BookingPlannerRoomSplitRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerRoomMergePreviewResponse> PreviewMergeAsync(Guid bookingId, BookingPlannerRoomMergePreviewRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerRoomMergeResponse> MergeAsync(Guid bookingId, BookingPlannerRoomMergeRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class BookingPlannerService : IBookingPlannerService
{
    private static readonly HashSet<string> Views = new(StringComparer.OrdinalIgnoreCase)
    {
        "today", "day", "week", "month", "room-rack", "list"
    };

    private static readonly HashSet<string> BookingStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft", "Hold", "PendingPayment", "Confirmed", "CheckedIn", "CheckedOut", "Cancelled", "NoShow", "Expired", "Failed"
    };

    private static readonly HashSet<string> PaymentStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Unpaid", "Partial", "PartiallyPaid", "Paid", "RefundDue", "Refunded", "Failed"
    };

    private readonly IBookingPlannerRepository _repository;

    public BookingPlannerService(IBookingPlannerRepository repository) => _repository = repository;

    public async Task<BookingPlannerResponse> GetPlannerAsync(Guid hotelId, BookingPlannerQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];

        var view = Normalize(query.View, "week").ToLowerInvariant();
        if (!Views.Contains(view)) errors["view"] = [$"Planner view '{query.View}' is not supported."];
        if (!query.FromDate.HasValue) errors["fromDate"] = ["From date is required."];
        if (!query.ToDate.HasValue) errors["toDate"] = ["To date is required."];

        if (query.FromDate.HasValue && query.ToDate.HasValue)
        {
            if (query.FromDate.Value > query.ToDate.Value) errors["dateRange"] = ["From date must be before or equal to to date."];
            if (query.ToDate.Value.DayNumber - query.FromDate.Value.DayNumber > 62) errors["dateRange"] = ["Booking planner date range cannot exceed 62 days."];
        }

        ValidateFilters(query.BookingStatus, query.PaymentStatus, errors);
        if (errors.Count > 0) throw new BookingPlannerValidationException("Booking planner filters are invalid.", errors);

        var command = new BookingPlannerCommand
        {
            HotelId = hotelId,
            FromDate = query.FromDate!.Value,
            ToDate = query.ToDate!.Value,
            View = view,
            RoomTypeId = query.RoomTypeId,
            FloorId = query.FloorId,
            BookingStatus = NormalizeOptional(query.BookingStatus),
            PaymentStatus = NormalizeOptional(query.PaymentStatus),
            BookingSourceId = query.BookingSourceId,
            Search = NormalizeOptional(query.Search)
        };

        var result = await _repository.GetPlannerAsync(command, cancellationToken);
        return new BookingPlannerResponse
        {
            HotelId = hotelId,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            View = command.View,
            Rooms = result.Rooms.Select(MapRoom).ToList(),
            Bookings = result.Bookings.Select(MapBooking).ToList(),
            RoomBlocks = result.RoomBlocks.Select(MapBlock).ToList(),
            MaintenanceBlocks = result.MaintenanceBlocks.Select(MapBlock).ToList(),
            DailySummaries = result.DailySummaries.Select(MapDailySummary).ToList(),
            Summary = MapSummary(result.Summary)
        };
    }

    public async Task<BookingPlannerDaySummaryResponse> GetDaySummaryAsync(Guid hotelId, BookingPlannerDaySummaryQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (!query.Date.HasValue) errors["date"] = ["Date is required."];
        ValidateFilters(query.BookingStatus, query.PaymentStatus, errors);
        if (errors.Count > 0) throw new BookingPlannerValidationException("Day summary filters are invalid.", errors);

        var command = new BookingPlannerDaySummaryCommand
        {
            HotelId = hotelId,
            Date = query.Date!.Value,
            RoomTypeId = query.RoomTypeId,
            FloorId = query.FloorId,
            BookingStatus = NormalizeOptional(query.BookingStatus),
            PaymentStatus = NormalizeOptional(query.PaymentStatus),
            BookingSourceId = query.BookingSourceId,
            Search = NormalizeOptional(query.Search)
        };

        var result = await _repository.GetDaySummaryAsync(command, cancellationToken);
        return new BookingPlannerDaySummaryResponse
        {
            HotelId = hotelId,
            Date = command.Date,
            Summary = MapSummary(result.Summary),
            Arrivals = result.Arrivals.Select(MapBooking).ToList(),
            Departures = result.Departures.Select(MapBooking).ToList(),
            InHouseGuests = result.InHouseGuests.Select(MapBooking).ToList(),
            Rooms = result.Rooms.Select(MapRoomStatus).ToList()
        };
    }

    public async Task<BookingPlannerMonthSummaryResponse> GetMonthSummaryAsync(Guid hotelId, BookingPlannerMonthSummaryQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (query.Year is < 2000 or > 2100) errors["year"] = ["Year must be between 2000 and 2100."];
        if (query.Month is < 1 or > 12) errors["month"] = ["Month must be between 1 and 12."];
        ValidateFilters(query.BookingStatus, query.PaymentStatus, errors);
        if (errors.Count > 0) throw new BookingPlannerValidationException("Month summary filters are invalid.", errors);

        var fromDate = new DateOnly(query.Year, query.Month, 1);
        var toDate = fromDate.AddMonths(1).AddDays(-1);
        var command = new BookingPlannerMonthSummaryCommand
        {
            HotelId = hotelId,
            Year = query.Year,
            Month = query.Month,
            RoomTypeId = query.RoomTypeId,
            FloorId = query.FloorId,
            BookingStatus = NormalizeOptional(query.BookingStatus),
            PaymentStatus = NormalizeOptional(query.PaymentStatus),
            BookingSourceId = query.BookingSourceId,
            Search = NormalizeOptional(query.Search)
        };

        var result = await _repository.GetMonthSummaryAsync(command, cancellationToken);
        return new BookingPlannerMonthSummaryResponse
        {
            HotelId = hotelId,
            Year = command.Year,
            Month = command.Month,
            FromDate = fromDate,
            ToDate = toDate,
            Summary = MapSummary(result.Summary),
            DailySummaries = result.DailySummaries.Select(MapDailySummary).ToList()
        };
    }

    public async Task<BookingPlannerMovePreviewResponse> PreviewMoveAsync(BookingPlannerMovePreviewRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateMovePreview(request);
        var hotelId = RequireHotelId(request.HotelId);
        var record = await _repository.PreviewMoveAsync(new BookingPlannerMovePreviewCommand
        {
            HotelId = hotelId,
            BookingId = request.BookingId,
            RoomAssignmentId = request.RoomAssignmentId,
            FromRoomId = request.FromRoomId,
            ToRoomId = request.ToRoomId,
            OldCheckInDate = request.OldCheckInDate,
            OldCheckoutDate = request.OldCheckoutDate,
            NewCheckInDate = request.NewCheckInDate,
            NewCheckoutDate = request.NewCheckoutDate,
            BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
            ActorId = actorId
        }, cancellationToken);
        return MapMovePreview(record);
    }

    public async Task<BookingPlannerMoveResponse> MoveAsync(BookingPlannerMoveRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateMove(request);
        var hotelId = RequireHotelId(request.HotelId);
        var record = await _repository.MoveAsync(new BookingPlannerMoveCommand
        {
            HotelId = hotelId,
            BookingId = request.BookingId,
            RoomAssignmentId = request.RoomAssignmentId,
            ToRoomId = request.ToRoomId,
            NewCheckInDate = request.NewCheckInDate,
            NewCheckoutDate = request.NewCheckoutDate,
            Reason = request.Reason.Trim(),
            BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
            PreviewToken = request.PreviewToken,
            ActorId = actorId
        }, cancellationToken);
        return new BookingPlannerMoveResponse
        {
            Success = true,
            Message = "Booking moved successfully.",
            Data = new BookingPlannerMoveResultDto
            {
                BookingId = record.BookingId,
                BookingNumber = record.BookingNumber,
                NewRoomNumber = record.NewRoomNumber,
                NewCheckInDate = record.NewCheckInDate,
                NewCheckoutDate = record.NewCheckoutDate,
                NewGrandTotal = record.NewGrandTotal,
                PaymentStatus = record.PaymentStatus,
                BookingRowVersion = EncodeRowVersion(record.BookingRowVersion)
            }
        };
    }

    public async Task<BookingPlannerResizePreviewResponse> PreviewResizeAsync(BookingPlannerResizePreviewRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateResizePreview(request);
        var hotelId = RequireHotelId(request.HotelId);
        var record = await _repository.PreviewResizeAsync(new BookingPlannerResizePreviewCommand
        {
            HotelId = hotelId,
            BookingId = request.BookingId,
            RoomAssignmentId = request.RoomAssignmentId,
            OldCheckInDate = request.OldCheckInDate,
            OldCheckoutDate = request.OldCheckoutDate,
            NewCheckInDate = request.NewCheckInDate,
            NewCheckoutDate = request.NewCheckoutDate,
            BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
            ActorId = actorId
        }, cancellationToken);
        return MapResizePreview(record);
    }

    public async Task<BookingPlannerResizeResponse> ResizeAsync(BookingPlannerResizeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateResize(request);
        var hotelId = RequireHotelId(request.HotelId);
        var record = await _repository.ResizeAsync(new BookingPlannerResizeCommand
        {
            HotelId = hotelId,
            BookingId = request.BookingId,
            RoomAssignmentId = request.RoomAssignmentId,
            NewCheckInDate = request.NewCheckInDate,
            NewCheckoutDate = request.NewCheckoutDate,
            Reason = request.Reason.Trim(),
            BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
            PreviewToken = request.PreviewToken,
            ActorId = actorId
        }, cancellationToken);
        return new BookingPlannerResizeResponse
        {
            Success = true,
            Message = "Booking dates updated successfully.",
            Data = new BookingPlannerResizeResultDto
            {
                BookingId = record.BookingId,
                BookingNumber = record.BookingNumber,
                NewCheckInDate = record.NewCheckInDate,
                NewCheckoutDate = record.NewCheckoutDate,
                NewNights = record.NewNights,
                NewGrandTotal = record.NewGrandTotal,
                PaymentStatus = record.PaymentStatus,
                BookingRowVersion = EncodeRowVersion(record.BookingRowVersion)
            }
        };
    }

    public async Task<BookingPlannerQuickViewResponse?> GetQuickViewAsync(Guid bookingId, Guid? hotelId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw BookingPlannerValidationException.For("bookingId", "Booking is required.");
        }

        var requiredHotelId = RequireHotelId(hotelId);
        var record = await _repository.GetQuickViewAsync(bookingId, requiredHotelId, actorId, cancellationToken);
        return record is null ? null : new BookingPlannerQuickViewResponse
        {
            BookingId = record.BookingId,
            BookingNumber = record.BookingNumber,
            GuestName = record.GuestName,
            BookingStatus = record.BookingStatus,
            PaymentStatus = record.PaymentStatus,
            CheckInDate = record.CheckInDate,
            CheckoutDate = record.CheckoutDate,
            BalanceAmount = record.BalanceAmount,
            BookingRowVersion = EncodeRowVersion(record.BookingRowVersion),
            AllowedActions = record.AllowedActions
        };
    }

    public async Task<IReadOnlyList<BookingPlannerModificationHistoryDto>> GetModificationHistoryAsync(Guid bookingId, Guid? hotelId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw BookingPlannerValidationException.For("bookingId", "Booking is required.");
        }

        var requiredHotelId = RequireHotelId(hotelId);

        var records = await _repository.GetModificationHistoryAsync(new BookingPlannerModificationHistoryCommand
        {
            BookingId = bookingId,
            HotelId = requiredHotelId,
            ActorId = actorId,
            PageSize = 20
        }, cancellationToken);

        return records.Select(MapModificationHistory).ToList();
    }

    public async Task<BookingPlannerRoomSplitPreviewResponse> PreviewSplitAsync(Guid bookingId, BookingPlannerRoomSplitPreviewRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateSplit(bookingId, request.CurrentRoomAssignmentId, request.SplitDate, request.NewRoomId, request.Reason, request.BookingRowVersion, requireReason: false);
        var hotelId = RequireHotelId(request.HotelId);
        var record = await _repository.PreviewSplitAsync(new BookingPlannerSplitPreviewCommand
        {
            HotelId = hotelId,
            BookingId = bookingId,
            CurrentRoomAssignmentId = request.CurrentRoomAssignmentId,
            SplitDate = request.SplitDate,
            NewRoomId = request.NewRoomId,
            Reason = request.Reason,
            BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
            ActorId = actorId
        }, cancellationToken);
        return MapSplitPreview(record);
    }

    public async Task<BookingPlannerRoomSplitResponse> SplitAsync(Guid bookingId, BookingPlannerRoomSplitRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateSplit(bookingId, request.CurrentRoomAssignmentId, request.SplitDate, request.NewRoomId, request.Reason, request.BookingRowVersion, requireReason: true);
        var hotelId = RequireHotelId(request.HotelId);
        var record = await _repository.SplitAsync(new BookingPlannerSplitCommand
        {
            HotelId = hotelId,
            BookingId = bookingId,
            CurrentRoomAssignmentId = request.CurrentRoomAssignmentId,
            SplitDate = request.SplitDate,
            NewRoomId = request.NewRoomId,
            Reason = request.Reason.Trim(),
            BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
            PreviewToken = request.PreviewToken,
            ActorId = actorId
        }, cancellationToken);
        return new BookingPlannerRoomSplitResponse
        {
            Success = record.Success,
            Message = record.Message,
            Segments = record.Segments.Select(MapSegment).ToList()
        };
    }

    public async Task<BookingPlannerRoomMergePreviewResponse> PreviewMergeAsync(Guid bookingId, BookingPlannerRoomMergePreviewRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateMerge(bookingId, request.AssignmentIds, request.TargetRoomId, request.Reason, request.BookingRowVersion, requireReason: false);
        var hotelId = RequireHotelId(request.HotelId);
        var record = await _repository.PreviewMergeAsync(new BookingPlannerMergePreviewCommand
        {
            HotelId = hotelId,
            BookingId = bookingId,
            AssignmentIds = request.AssignmentIds,
            TargetRoomId = request.TargetRoomId,
            Reason = request.Reason,
            BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
            ActorId = actorId
        }, cancellationToken);
        return MapMergePreview(record);
    }

    public async Task<BookingPlannerRoomMergeResponse> MergeAsync(Guid bookingId, BookingPlannerRoomMergeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateMerge(bookingId, request.AssignmentIds, request.TargetRoomId, request.Reason, request.BookingRowVersion, requireReason: true);
        var hotelId = RequireHotelId(request.HotelId);
        var record = await _repository.MergeAsync(new BookingPlannerMergeCommand
        {
            HotelId = hotelId,
            BookingId = bookingId,
            AssignmentIds = request.AssignmentIds,
            TargetRoomId = request.TargetRoomId,
            Reason = request.Reason.Trim(),
            BookingRowVersion = DecodeRowVersion(request.BookingRowVersion),
            PreviewToken = request.PreviewToken,
            ActorId = actorId
        }, cancellationToken);
        return new BookingPlannerRoomMergeResponse
        {
            Success = record.Success,
            Message = record.Message,
            Segment = MapSegment(record.Segment)
        };
    }

    public static int DaysBetween(DateOnly startDate, DateOnly endDate) => endDate.DayNumber - startDate.DayNumber;

    public static bool BookingStatusAllowsDrag(string? status) =>
        IsOneOf(status, "Confirmed", "Hold", "PendingPayment", "CheckedIn");

    public static bool BookingStatusAllowsResize(string? status) =>
        IsOneOf(status, "Draft", "Hold", "PendingPayment", "Confirmed", "CheckedIn");

    public static string ClassifyResize(DateOnly oldCheckIn, DateOnly oldCheckout, DateOnly newCheckIn, DateOnly newCheckout)
    {
        if (newCheckout > oldCheckout) return "ExtendStay";
        if (newCheckout < oldCheckout) return "ShortenStay";
        if (newCheckIn < oldCheckIn) return "EarlierCheckIn";
        if (newCheckIn > oldCheckIn) return "LaterCheckIn";
        return "NoChange";
    }

    private static void ValidateMovePreview(BookingPlannerMovePreviewRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.BookingId == Guid.Empty) errors["bookingId"] = ["Booking is required."];
        if (request.RoomAssignmentId == Guid.Empty) errors["roomAssignmentId"] = ["Room assignment is required."];
        if (request.FromRoomId == Guid.Empty) errors["fromRoomId"] = ["Current room is required."];
        if (request.ToRoomId == Guid.Empty) errors["toRoomId"] = ["Target room is required."];
        if (string.IsNullOrWhiteSpace(request.BookingRowVersion)) errors["bookingRowVersion"] = ["Booking row version is required."];
        ValidateDateRange(request.NewCheckInDate, request.NewCheckoutDate, "new", errors);
        ValidateDateRange(request.OldCheckInDate, request.OldCheckoutDate, "old", errors);
        if (errors.Count > 0) throw new BookingPlannerValidationException("Move preview request is invalid.", errors);
    }

    private static void ValidateMove(BookingPlannerMoveRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.BookingId == Guid.Empty) errors["bookingId"] = ["Booking is required."];
        if (request.RoomAssignmentId == Guid.Empty) errors["roomAssignmentId"] = ["Room assignment is required."];
        if (request.ToRoomId == Guid.Empty) errors["toRoomId"] = ["Target room is required."];
        if (string.IsNullOrWhiteSpace(request.Reason)) errors["reason"] = ["Reason is required."];
        if (string.IsNullOrWhiteSpace(request.BookingRowVersion)) errors["bookingRowVersion"] = ["Booking row version is required."];
        ValidateDateRange(request.NewCheckInDate, request.NewCheckoutDate, "new", errors);
        if (errors.Count > 0) throw new BookingPlannerValidationException("Move request is invalid.", errors);
    }

    private static void ValidateResizePreview(BookingPlannerResizePreviewRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.BookingId == Guid.Empty) errors["bookingId"] = ["Booking is required."];
        if (request.RoomAssignmentId == Guid.Empty) errors["roomAssignmentId"] = ["Room assignment is required."];
        if (string.IsNullOrWhiteSpace(request.BookingRowVersion)) errors["bookingRowVersion"] = ["Booking row version is required."];
        ValidateDateRange(request.OldCheckInDate, request.OldCheckoutDate, "old", errors);
        ValidateDateRange(request.NewCheckInDate, request.NewCheckoutDate, "new", errors);
        if (errors.Count > 0) throw new BookingPlannerValidationException("Resize preview request is invalid.", errors);
    }

    private static void ValidateResize(BookingPlannerResizeRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.BookingId == Guid.Empty) errors["bookingId"] = ["Booking is required."];
        if (request.RoomAssignmentId == Guid.Empty) errors["roomAssignmentId"] = ["Room assignment is required."];
        if (string.IsNullOrWhiteSpace(request.Reason)) errors["reason"] = ["Reason is required."];
        if (string.IsNullOrWhiteSpace(request.BookingRowVersion)) errors["bookingRowVersion"] = ["Booking row version is required."];
        ValidateDateRange(request.NewCheckInDate, request.NewCheckoutDate, "new", errors);
        if (errors.Count > 0) throw new BookingPlannerValidationException("Resize request is invalid.", errors);
    }

    private static void ValidateSplit(Guid bookingId, Guid assignmentId, DateOnly splitDate, Guid newRoomId, string reason, string rowVersion, bool requireReason)
    {
        var errors = new Dictionary<string, string[]>();
        if (bookingId == Guid.Empty) errors["bookingId"] = ["Booking is required."];
        if (assignmentId == Guid.Empty) errors["currentRoomAssignmentId"] = ["Current room assignment is required."];
        if (newRoomId == Guid.Empty) errors["newRoomId"] = ["New room is required."];
        if (splitDate == default) errors["splitDate"] = ["Split date is required."];
        if (requireReason && string.IsNullOrWhiteSpace(reason)) errors["reason"] = ["Reason is required."];
        if (string.IsNullOrWhiteSpace(rowVersion)) errors["bookingRowVersion"] = ["Booking row version is required."];
        if (errors.Count > 0) throw new BookingPlannerValidationException("Split room request is invalid.", errors);
    }

    private static void ValidateMerge(Guid bookingId, IReadOnlyList<Guid> assignmentIds, Guid targetRoomId, string reason, string rowVersion, bool requireReason)
    {
        var errors = new Dictionary<string, string[]>();
        if (bookingId == Guid.Empty) errors["bookingId"] = ["Booking is required."];
        if (assignmentIds.Count < 2 || assignmentIds.Any(id => id == Guid.Empty)) errors["assignmentIds"] = ["At least two assignment segments are required."];
        if (targetRoomId == Guid.Empty) errors["targetRoomId"] = ["Target room is required."];
        if (requireReason && string.IsNullOrWhiteSpace(reason)) errors["reason"] = ["Reason is required."];
        if (string.IsNullOrWhiteSpace(rowVersion)) errors["bookingRowVersion"] = ["Booking row version is required."];
        if (errors.Count > 0) throw new BookingPlannerValidationException("Merge room request is invalid.", errors);
    }

    private static void ValidateDateRange(DateOnly checkInDate, DateOnly checkoutDate, string prefix, IDictionary<string, string[]> errors)
    {
        if (checkInDate == default) errors[$"{prefix}CheckInDate"] = ["Check-in date is required."];
        if (checkoutDate == default) errors[$"{prefix}CheckoutDate"] = ["Checkout date is required."];
        if (checkoutDate <= checkInDate) errors[$"{prefix}DateRange"] = ["Checkout date must be after check-in date."];
    }

    private static Guid RequireHotelId(Guid? hotelId)
    {
        if (!hotelId.HasValue || hotelId.Value == Guid.Empty)
        {
            throw BookingPlannerValidationException.For("hotelId", "Hotel is required.");
        }

        return hotelId.Value;
    }

    private static void ValidateFilters(string? bookingStatus, string? paymentStatus, IDictionary<string, string[]> errors)
    {
        var normalizedBookingStatus = NormalizeOptional(bookingStatus);
        if (normalizedBookingStatus is not null && !BookingStatuses.Contains(normalizedBookingStatus))
        {
            errors["bookingStatus"] = [$"Booking status '{bookingStatus}' is not supported."];
        }

        var normalizedPaymentStatus = NormalizeOptional(paymentStatus);
        if (normalizedPaymentStatus is not null && !PaymentStatuses.Contains(normalizedPaymentStatus))
        {
            errors["paymentStatus"] = [$"Payment status '{paymentStatus}' is not supported."];
        }
    }

    private static string Normalize(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool IsOneOf(string? value, params string[] allowed) =>
        value is not null && allowed.Any(item => item.Equals(value, StringComparison.OrdinalIgnoreCase));
    private static string EncodeRowVersion(byte[]? rowVersion) =>
        rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : string.Empty;
    private static byte[] DecodeRowVersion(string? rowVersion)
    {
        try
        {
            return string.IsNullOrWhiteSpace(rowVersion) ? [] : Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            throw BookingPlannerValidationException.For("bookingRowVersion", "Booking row version is invalid.");
        }
    }

    private static BookingPlannerRoomDto MapRoom(BookingPlannerRoomRecord record) => new()
    {
        RoomId = record.RoomId,
        RoomNumber = record.RoomNumber,
        RoomTypeId = record.RoomTypeId,
        RoomTypeName = record.RoomTypeName,
        BedTypeCode = record.BedTypeCode,
        BuildingId = record.BuildingId,
        BuildingName = record.BuildingName,
        FloorId = record.FloorId,
        FloorName = record.FloorName,
        OccupancyStatus = record.OccupancyStatus,
        HousekeepingStatus = record.HousekeepingStatus,
        MaintenanceStatus = record.MaintenanceStatus,
        OperationalStatus = record.OperationalStatus,
        IsAvailableForBooking = record.IsAvailableForBooking,
        CanAssign = record.CanAssign
    };

    private static BookingPlannerRoomStatusDto MapRoomStatus(BookingPlannerRoomStatusRecord record) => new()
    {
        RoomId = record.RoomId,
        RoomNumber = record.RoomNumber,
        RoomTypeId = record.RoomTypeId,
        RoomTypeName = record.RoomTypeName,
        BedTypeCode = record.BedTypeCode,
        BuildingId = record.BuildingId,
        BuildingName = record.BuildingName,
        FloorId = record.FloorId,
        FloorName = record.FloorName,
        OccupancyStatus = record.OccupancyStatus,
        HousekeepingStatus = record.HousekeepingStatus,
        MaintenanceStatus = record.MaintenanceStatus,
        OperationalStatus = record.OperationalStatus,
        IsAvailableForBooking = record.IsAvailableForBooking,
        CanAssign = record.CanAssign,
        CurrentBookingId = record.CurrentBookingId,
        CurrentBookingNumber = record.CurrentBookingNumber,
        CurrentGuestName = record.CurrentGuestName,
        CurrentCheckoutDate = record.CurrentCheckoutDate,
        UpcomingBookingId = record.UpcomingBookingId,
        UpcomingBookingNumber = record.UpcomingBookingNumber,
        UpcomingGuestName = record.UpcomingGuestName,
        UpcomingCheckInDate = record.UpcomingCheckInDate
    };

    private static BookingPlannerBookingDto MapBooking(BookingPlannerBookingRecord record) => new()
    {
        BookingId = record.BookingId,
        BookingRoomLineId = record.BookingRoomLineId,
        RoomAssignmentId = record.RoomAssignmentId,
        BookingNumber = record.BookingNumber,
        GuestName = record.GuestName,
        MobileNumber = record.MobileNumber,
        RoomId = record.RoomId,
        RoomNumber = record.RoomNumber,
        RoomTypeId = record.RoomTypeId,
        RoomTypeName = record.RoomTypeName,
        CheckInDate = record.CheckInDate,
        CheckoutDate = record.CheckoutDate,
        Nights = record.Nights,
        BookingStatus = record.BookingStatus,
        PaymentStatus = record.PaymentStatus,
        GrandTotalAmount = record.GrandTotalAmount,
        PaidAmount = record.PaidAmount,
        BalanceAmount = record.BalanceAmount,
        BookingSourceId = record.BookingSourceId,
        BookingSourceName = record.BookingSourceName,
        BookingType = record.BookingType,
        SpecialRequest = record.SpecialRequest,
        ExpectedArrivalTime = record.ExpectedArrivalTime,
        AssignmentStatus = record.AssignmentStatus,
        BookingRowVersion = EncodeRowVersion(record.BookingRowVersion),
        CanDrag = record.CanDrag || BookingStatusAllowsDrag(record.BookingStatus),
        CanResize = record.CanResize || BookingStatusAllowsResize(record.BookingStatus),
        CanSplit = record.CanSplit || IsOneOf(record.BookingStatus, "Confirmed", "CheckedIn"),
        CanMerge = record.CanMerge || IsOneOf(record.BookingStatus, "Confirmed", "CheckedIn")
    };

    private static BookingPlannerMovePreviewResponse MapMovePreview(BookingPlannerMovePreviewRecord record) => new()
    {
        CanMove = record.CanMove,
        RequiresConfirmation = record.RequiresConfirmation,
        RequiresManagerApproval = record.RequiresManagerApproval,
        MovementType = record.MovementType,
        OldTotalAmount = record.OldTotalAmount,
        NewTotalAmount = record.NewTotalAmount,
        DifferenceAmount = record.DifferenceAmount,
        PaymentImpact = record.PaymentImpact,
        InventoryImpact = record.InventoryImpact,
        Warnings = record.Warnings,
        Errors = record.Errors,
        PreviewToken = record.PreviewToken
    };

    private static BookingPlannerResizePreviewResponse MapResizePreview(BookingPlannerResizePreviewRecord record) => new()
    {
        CanResize = record.CanResize,
        ResizeType = record.ResizeType,
        OldNights = record.OldNights,
        NewNights = record.NewNights,
        OldTotalAmount = record.OldTotalAmount,
        NewTotalAmount = record.NewTotalAmount,
        DifferenceAmount = record.DifferenceAmount,
        InventoryAvailable = record.InventoryAvailable,
        PaymentImpact = record.PaymentImpact,
        Warnings = record.Warnings,
        Errors = record.Errors,
        PreviewToken = record.PreviewToken
    };

    private static BookingPlannerRoomSplitPreviewResponse MapSplitPreview(BookingPlannerSplitPreviewRecord record) => new()
    {
        CanSplit = record.CanSplit,
        SplitDate = record.SplitDate,
        Segments = record.Segments.Select(MapSegment).ToList(),
        PriceImpact = record.PriceImpact,
        Warnings = record.Warnings,
        Errors = record.Errors,
        PreviewToken = record.PreviewToken
    };

    private static BookingPlannerRoomMergePreviewResponse MapMergePreview(BookingPlannerMergePreviewRecord record) => new()
    {
        CanMerge = record.CanMerge,
        MergedFromDate = record.MergedFromDate,
        MergedToDate = record.MergedToDate,
        TargetRoomNumber = record.TargetRoomNumber,
        AvailabilityImpact = record.AvailabilityImpact,
        PriceImpact = record.PriceImpact,
        Warnings = record.Warnings,
        Errors = record.Errors,
        PreviewToken = record.PreviewToken
    };

    private static BookingPlannerRoomSegmentDto MapSegment(BookingPlannerSegmentRecord record) => new()
    {
        RoomAssignmentId = record.RoomAssignmentId,
        RoomNumber = record.RoomNumber,
        FromDate = record.FromDate,
        ToDate = record.ToDate
    };

    private static BookingPlannerModificationHistoryDto MapModificationHistory(BookingPlannerModificationHistoryRecord record) => new()
    {
        Id = record.Id,
        HotelId = record.HotelId,
        BookingId = record.BookingId,
        ActionType = record.ActionType,
        OldValueJson = record.OldValueJson,
        NewValueJson = record.NewValueJson,
        Reason = record.Reason,
        ModifiedBy = record.ModifiedBy,
        ModifiedByName = record.ModifiedByName,
        ModifiedOnUtc = record.ModifiedOnUtc
    };

    private static BookingPlannerBlockDto MapBlock(BookingPlannerBlockRecord record) => new()
    {
        Id = record.Id,
        RoomId = record.RoomId,
        RoomNumber = record.RoomNumber,
        BlockType = record.BlockType,
        Reason = record.Reason,
        Description = record.Description,
        FromDate = record.FromDate,
        ToDate = record.ToDate,
        BlockStatus = record.BlockStatus
    };

    private static BookingPlannerDailySummaryDto MapDailySummary(BookingPlannerDailySummaryRecord record) => new()
    {
        BusinessDate = record.BusinessDate,
        TotalBookings = record.TotalBookings,
        Arrivals = record.Arrivals,
        Departures = record.Departures,
        InHouse = record.InHouse,
        AvailableRooms = record.AvailableRooms,
        OccupancyPercentage = record.OccupancyPercentage,
        Revenue = record.Revenue
    };

    private static BookingPlannerSummaryDto MapSummary(BookingPlannerSummaryRecord record) => new()
    {
        Arrivals = record.Arrivals,
        Departures = record.Departures,
        InHouse = record.InHouse,
        AvailableRooms = record.AvailableRooms,
        BlockedRooms = record.BlockedRooms,
        MaintenanceRooms = record.MaintenanceRooms,
        OccupancyPercentage = record.OccupancyPercentage,
        Revenue = record.Revenue
    };
}

public sealed class BookingPlannerValidationException : Exception
{
    public BookingPlannerValidationException(string message, IDictionary<string, string[]>? errors = null)
        : base(message) => Errors = errors ?? new Dictionary<string, string[]>();

    public IDictionary<string, string[]> Errors { get; }

    public static BookingPlannerValidationException For(string field, string message) =>
        new("Booking planner request is invalid.", new Dictionary<string, string[]> { [field] = [message] });
}

public sealed class BookingPlannerConflictException : Exception
{
    public BookingPlannerConflictException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
