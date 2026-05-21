using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class BookingPlannerRepository : IBookingPlannerRepository
{
    private readonly IDbConnectionFactory _db;

    public BookingPlannerRepository(IDbConnectionFactory db) => _db = db;

    public async Task<BookingPlannerResult> GetPlannerAsync(BookingPlannerCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BookingPlanner_Get",
            new
            {
                command.HotelId,
                command.FromDate,
                command.ToDate,
                command.View,
                command.RoomTypeId,
                command.FloorId,
                command.BookingStatus,
                command.PaymentStatus,
                command.BookingSourceId,
                command.Search
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return new BookingPlannerResult
        {
            Rooms = (await multi.ReadAsync<BookingPlannerRoomRecord>()).ToList(),
            Bookings = (await multi.ReadAsync<BookingPlannerBookingRecord>()).ToList(),
            RoomBlocks = (await multi.ReadAsync<BookingPlannerBlockRecord>()).ToList(),
            MaintenanceBlocks = (await multi.ReadAsync<BookingPlannerBlockRecord>()).ToList(),
            DailySummaries = (await multi.ReadAsync<BookingPlannerDailySummaryRecord>()).ToList(),
            Summary = await multi.ReadFirstOrDefaultAsync<BookingPlannerSummaryRecord>() ?? new BookingPlannerSummaryRecord()
        };
    }

    public async Task<BookingPlannerDaySummaryResult> GetDaySummaryAsync(BookingPlannerDaySummaryCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BookingPlanner_Get",
            new
            {
                command.HotelId,
                FromDate = command.Date,
                ToDate = command.Date,
                View = "day",
                command.RoomTypeId,
                command.FloorId,
                command.BookingStatus,
                command.PaymentStatus,
                command.BookingSourceId,
                command.Search
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var rooms = (await multi.ReadAsync<BookingPlannerRoomRecord>()).ToList();
        var bookings = (await multi.ReadAsync<BookingPlannerBookingRecord>()).ToList();
        await multi.ReadAsync<BookingPlannerBlockRecord>();
        await multi.ReadAsync<BookingPlannerBlockRecord>();
        await multi.ReadAsync<BookingPlannerDailySummaryRecord>();
        var summary = await multi.ReadFirstOrDefaultAsync<BookingPlannerSummaryRecord>() ?? new BookingPlannerSummaryRecord();

        return new BookingPlannerDaySummaryResult
        {
            Summary = summary,
            Arrivals = DistinctBookings(bookings.Where(booking => booking.CheckInDate == command.Date && IsPendingArrivalStatus(booking.BookingStatus))),
            Departures = DistinctBookings(bookings.Where(booking => booking.CheckoutDate == command.Date && IsCheckedIn(booking.BookingStatus))),
            InHouseGuests = DistinctBookings(bookings.Where(booking => IsCheckedIn(booking.BookingStatus) && booking.CheckInDate <= command.Date && booking.CheckoutDate > command.Date)),
            Rooms = BuildRoomStatuses(rooms, bookings, command.Date)
        };
    }

    public async Task<BookingPlannerMonthSummaryResult> GetMonthSummaryAsync(BookingPlannerMonthSummaryCommand command, CancellationToken cancellationToken = default)
    {
        var fromDate = new DateOnly(command.Year, command.Month, 1);
        var toDate = fromDate.AddMonths(1).AddDays(-1);
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BookingPlanner_Get",
            new
            {
                command.HotelId,
                FromDate = fromDate,
                ToDate = toDate,
                View = "month",
                command.RoomTypeId,
                command.FloorId,
                command.BookingStatus,
                command.PaymentStatus,
                command.BookingSourceId,
                command.Search
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        await multi.ReadAsync<BookingPlannerRoomRecord>();
        await multi.ReadAsync<BookingPlannerBookingRecord>();
        await multi.ReadAsync<BookingPlannerBlockRecord>();
        await multi.ReadAsync<BookingPlannerBlockRecord>();
        var dailySummaries = (await multi.ReadAsync<BookingPlannerDailySummaryRecord>()).ToList();
        var summary = await multi.ReadFirstOrDefaultAsync<BookingPlannerSummaryRecord>() ?? new BookingPlannerSummaryRecord();

        return new BookingPlannerMonthSummaryResult
        {
            Summary = summary,
            DailySummaries = dailySummaries
        };
    }

    private static IReadOnlyList<BookingPlannerBookingRecord> DistinctBookings(IEnumerable<BookingPlannerBookingRecord> bookings) =>
        bookings
            .GroupBy(booking => booking.BookingId)
            .Select(group => group.OrderBy(booking => booking.RoomNumber ?? string.Empty).First())
            .OrderBy(booking => booking.ExpectedArrivalTime)
            .ThenBy(booking => booking.BookingNumber)
            .ToList();

    private static bool IsCheckedIn(string? status) =>
        string.Equals(status, "CheckedIn", StringComparison.OrdinalIgnoreCase);

    private static bool IsPendingArrivalStatus(string? status) =>
        status is not null &&
        (status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) ||
         status.Equals("Hold", StringComparison.OrdinalIgnoreCase) ||
         status.Equals("PendingPayment", StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<BookingPlannerRoomStatusRecord> BuildRoomStatuses(
        IReadOnlyList<BookingPlannerRoomRecord> rooms,
        IReadOnlyList<BookingPlannerBookingRecord> bookings,
        DateOnly date)
    {
        return rooms.Select(room =>
        {
            var current = bookings
                .Where(booking => booking.RoomId == room.RoomId && IsCheckedIn(booking.BookingStatus) && booking.CheckInDate <= date && booking.CheckoutDate > date)
                .OrderBy(booking => booking.CheckoutDate)
                .ThenBy(booking => booking.BookingNumber)
                .FirstOrDefault();

            var upcoming = bookings
                .Where(booking => booking.RoomId == room.RoomId && IsPendingArrivalStatus(booking.BookingStatus) && booking.CheckInDate >= date)
                .OrderBy(booking => booking.CheckInDate)
                .ThenBy(booking => booking.BookingNumber)
                .FirstOrDefault();

            return new BookingPlannerRoomStatusRecord
            {
                RoomId = room.RoomId,
                RoomNumber = room.RoomNumber,
                RoomTypeId = room.RoomTypeId,
                RoomTypeName = room.RoomTypeName,
                BuildingId = room.BuildingId,
                BuildingName = room.BuildingName,
                FloorId = room.FloorId,
                FloorName = room.FloorName,
                OccupancyStatus = room.OccupancyStatus,
                HousekeepingStatus = room.HousekeepingStatus,
                MaintenanceStatus = room.MaintenanceStatus,
                OperationalStatus = room.OperationalStatus,
                IsAvailableForBooking = room.IsAvailableForBooking,
                CanAssign = room.CanAssign,
                CurrentBookingId = current?.BookingId,
                CurrentBookingNumber = current?.BookingNumber,
                CurrentGuestName = current?.GuestName,
                CurrentCheckoutDate = current?.CheckoutDate,
                UpcomingBookingId = upcoming?.BookingId,
                UpcomingBookingNumber = upcoming?.BookingNumber,
                UpcomingGuestName = upcoming?.GuestName,
                UpcomingCheckInDate = upcoming?.CheckInDate
            };
        }).ToList();
    }
}
