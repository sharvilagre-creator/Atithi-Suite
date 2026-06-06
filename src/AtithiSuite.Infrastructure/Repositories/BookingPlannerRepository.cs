using System.Data;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;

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
            Summary = await multi.ReadSingleOrDefaultAsync<BookingPlannerSummaryRecord>() ?? new BookingPlannerSummaryRecord()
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
        var summary = await multi.ReadSingleOrDefaultAsync<BookingPlannerSummaryRecord>() ?? new BookingPlannerSummaryRecord();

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
        var summary = await multi.ReadSingleOrDefaultAsync<BookingPlannerSummaryRecord>() ?? new BookingPlannerSummaryRecord();

        return new BookingPlannerMonthSummaryResult
        {
            Summary = summary,
            DailySummaries = dailySummaries
        };
    }

    public async Task<BookingPlannerMovePreviewRecord> PreviewMoveAsync(BookingPlannerMovePreviewCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BookingPlanner_MovePreview",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        var preview = await multi.ReadSingleOrDefaultAsync<BookingPlannerMovePreviewRecord>() ?? new BookingPlannerMovePreviewRecord { CanMove = false };
        preview.Warnings = (await multi.ReadAsync<string>()).ToList();
        preview.Errors = (await multi.ReadAsync<string>()).ToList();
        return preview;
    }

    public async Task<BookingPlannerMoveApplyRecord> MoveAsync(BookingPlannerMoveCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            return await connection.QueryFirstAsync<BookingPlannerMoveApplyRecord>(new CommandDefinition(
                "dbo.sp_BookingPlanner_Move",
                command,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        }
        catch (SqlException ex) when (IsPlannerConflict(ex))
        {
            throw new BookingPlannerConflictException(SafeSqlMessage(ex), ex);
        }
    }

    public async Task<BookingPlannerResizePreviewRecord> PreviewResizeAsync(BookingPlannerResizePreviewCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BookingPlanner_ResizePreview",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        var preview = await multi.ReadSingleOrDefaultAsync<BookingPlannerResizePreviewRecord>() ?? new BookingPlannerResizePreviewRecord { CanResize = false };
        preview.Warnings = (await multi.ReadAsync<string>()).ToList();
        preview.Errors = (await multi.ReadAsync<string>()).ToList();
        return preview;
    }

    public async Task<BookingPlannerResizeApplyRecord> ResizeAsync(BookingPlannerResizeCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            return await connection.QueryFirstAsync<BookingPlannerResizeApplyRecord>(new CommandDefinition(
                "dbo.sp_BookingPlanner_Resize",
                command,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        }
        catch (SqlException ex) when (IsPlannerConflict(ex))
        {
            throw new BookingPlannerConflictException(SafeSqlMessage(ex), ex);
        }
    }

    public async Task<BookingPlannerQuickViewRecord?> GetQuickViewAsync(Guid bookingId, Guid hotelId, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BookingPlanner_QuickView",
            new { BookingId = bookingId, HotelId = hotelId, ActorId = actorId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        var record = await multi.ReadSingleOrDefaultAsync<BookingPlannerQuickViewRecord>();
        if (record is null)
        {
            return null;
        }

        record.AllowedActions = (await multi.ReadAsync<string>()).ToList();
        return record;
    }

    public async Task<IReadOnlyList<BookingPlannerModificationHistoryRecord>> GetModificationHistoryAsync(BookingPlannerModificationHistoryCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<BookingPlannerModificationHistoryRecord>(new CommandDefinition(
            "dbo.sp_BookingPlanner_ModificationHistory",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<BookingPlannerSplitPreviewRecord> PreviewSplitAsync(BookingPlannerSplitPreviewCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BookingPlanner_RoomSplitPreview",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        var preview = await multi.ReadSingleOrDefaultAsync<BookingPlannerSplitPreviewRecord>() ?? new BookingPlannerSplitPreviewRecord { CanSplit = false };
        preview.Segments = (await multi.ReadAsync<BookingPlannerSegmentRecord>()).ToList();
        preview.Warnings = (await multi.ReadAsync<string>()).ToList();
        preview.Errors = (await multi.ReadAsync<string>()).ToList();
        return preview;
    }

    public async Task<BookingPlannerSplitApplyRecord> SplitAsync(BookingPlannerSplitCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_BookingPlanner_RoomSplit",
                command,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
            var result = await multi.ReadSingleOrDefaultAsync<BookingPlannerSplitApplyRecord>() ?? new BookingPlannerSplitApplyRecord();
            result.Segments = (await multi.ReadAsync<BookingPlannerSegmentRecord>()).ToList();
            return result;
        }
        catch (SqlException ex) when (IsPlannerConflict(ex))
        {
            throw new BookingPlannerConflictException(SafeSqlMessage(ex), ex);
        }
    }

    public async Task<BookingPlannerMergePreviewRecord> PreviewMergeAsync(BookingPlannerMergePreviewCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BookingPlanner_RoomMergePreview",
            new
            {
                command.HotelId,
                command.BookingId,
                AssignmentIdsCsv = string.Join(",", command.AssignmentIds),
                command.TargetRoomId,
                command.Reason,
                command.BookingRowVersion,
                command.ActorId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        var preview = await multi.ReadSingleOrDefaultAsync<BookingPlannerMergePreviewRecord>() ?? new BookingPlannerMergePreviewRecord { CanMerge = false };
        preview.Warnings = (await multi.ReadAsync<string>()).ToList();
        preview.Errors = (await multi.ReadAsync<string>()).ToList();
        return preview;
    }

    public async Task<BookingPlannerMergeApplyRecord> MergeAsync(BookingPlannerMergeCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_BookingPlanner_RoomMerge",
                new
                {
                    command.HotelId,
                    command.BookingId,
                    AssignmentIdsCsv = string.Join(",", command.AssignmentIds),
                    command.TargetRoomId,
                    command.Reason,
                    command.BookingRowVersion,
                    command.PreviewToken,
                    command.ActorId
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
            var result = await multi.ReadSingleOrDefaultAsync<BookingPlannerMergeApplyRecord>() ?? new BookingPlannerMergeApplyRecord();
            result.Segment = await multi.ReadSingleOrDefaultAsync<BookingPlannerSegmentRecord>() ?? new BookingPlannerSegmentRecord();
            return result;
        }
        catch (SqlException ex) when (IsPlannerConflict(ex))
        {
            throw new BookingPlannerConflictException(SafeSqlMessage(ex), ex);
        }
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

    private static bool IsPlannerConflict(SqlException exception) =>
        exception.Number is >= 51000 and <= 51399;

    private static string SafeSqlMessage(SqlException exception) =>
        exception.Errors.Count > 0 ? exception.Errors[0].Message : exception.Message;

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
