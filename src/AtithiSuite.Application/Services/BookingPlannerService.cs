using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IBookingPlannerService
{
    Task<BookingPlannerResponse> GetPlannerAsync(Guid hotelId, BookingPlannerQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerDaySummaryResponse> GetDaySummaryAsync(Guid hotelId, BookingPlannerDaySummaryQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPlannerMonthSummaryResponse> GetMonthSummaryAsync(Guid hotelId, BookingPlannerMonthSummaryQuery query, Guid actorId, CancellationToken cancellationToken = default);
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

    private static BookingPlannerRoomDto MapRoom(BookingPlannerRoomRecord record) => new()
    {
        RoomId = record.RoomId,
        RoomNumber = record.RoomNumber,
        RoomTypeId = record.RoomTypeId,
        RoomTypeName = record.RoomTypeName,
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
        ExpectedArrivalTime = record.ExpectedArrivalTime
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
}
