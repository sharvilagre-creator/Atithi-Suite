using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class RoomMoveRepository : IRoomMoveRepository
{
    private static readonly HashSet<string> CleanStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Clean",
        "Ready",
        "Inspected"
    };

    private readonly IDbConnectionFactory _db;

    public RoomMoveRepository(IDbConnectionFactory db) => _db = db;

    public async Task<RoomMoveOptionsResult?> GetOptionsAsync(RoomMoveOptionsQueryCore query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var current = await LoadCurrentAssignmentAsync(connection, null, query.BookingId, query.CurrentRoomAssignmentId, forUpdate: false, cancellationToken);
        if (current is null)
        {
            return null;
        }

        if (!current.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase))
        {
            throw new RoomMoveRepositoryException("Room move is allowed only for checked-in bookings.", isConflict: true);
        }

        var currentAssignments = await LoadCurrentAssignmentsAsync(connection, null, query.BookingId, cancellationToken);
        var rooms = await LoadAvailableRoomsAsync(connection, null, current, query, cancellationToken);

        return new RoomMoveOptionsResult
        {
            BookingId = current.BookingId,
            BookingNumber = current.BookingNumber,
            HotelId = current.HotelId,
            GuestId = current.GuestId,
            GuestName = current.GuestName,
            BookingStatus = current.BookingStatus,
            CheckInDate = current.CheckInDate,
            CheckoutDate = current.CheckoutDate,
            RowVersion = current.RowVersion,
            CurrentAssignment = MapCurrentAssignment(current),
            CurrentAssignments = currentAssignments.Select(MapCurrentAssignment).ToList(),
            AvailableRooms = rooms.Select(room => MapAvailableRoom(room, current.RoomId)).ToList()
        };
    }

    public async Task<RoomMoveCommandResult?> MoveRoomAsync(RoomMoveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var booking = await LoadBookingForUpdateAsync(connection, transaction, command.BookingId, cancellationToken);
            if (booking is null)
            {
                transaction.Rollback();
                return null;
            }

            if (command.BookingRowVersion is { Length: > 0 } && !booking.RowVersion.SequenceEqual(command.BookingRowVersion))
            {
                throw new RoomMoveRepositoryException("Booking was changed by another user. Refresh and try again.", isConflict: true);
            }

            if (!booking.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase))
            {
                throw new RoomMoveRepositoryException("Room move is allowed only for checked-in bookings.", isConflict: true);
            }

            var current = await LoadCurrentAssignmentAsync(connection, transaction, command.BookingId, command.CurrentRoomAssignmentId, forUpdate: true, cancellationToken);
            if (current is null)
            {
                transaction.Rollback();
                return null;
            }

            var newRoom = await LoadRoomForUpdateAsync(connection, transaction, command.NewRoomId, cancellationToken);
            if (newRoom is null || newRoom.HotelId != booking.HotelId)
            {
                transaction.Rollback();
                return null;
            }

            if (newRoom.RoomId == current.RoomId)
            {
                throw new RoomMoveRepositoryException("New room must be different from the current room.", isConflict: true);
            }

            if (newRoom.RoomTypeId != current.RoomTypeId)
            {
                throw new RoomMoveRepositoryException("MVP room move allows same-room-type moves only.", isConflict: true);
            }

            var blockReason = RoomBlockReason(newRoom, current.RoomId);
            if (blockReason is not null)
            {
                throw new RoomMoveRepositoryException(blockReason, isConflict: true);
            }

            var hasOverlap = await HasOverlappingAssignmentAsync(connection, transaction, command.BookingId, command.CurrentRoomAssignmentId, newRoom.RoomId, booking.CheckInDate, booking.CheckoutDate, cancellationToken);
            if (hasOverlap)
            {
                throw new RoomMoveRepositoryException("New room has an overlapping active assignment.", isConflict: true);
            }

            var movedOnUtc = command.MoveDateTimeUtc == default ? DateTime.UtcNow : command.MoveDateTimeUtc;
            if (movedOnUtc > DateTime.UtcNow.AddMinutes(1))
            {
                throw new RoomMoveRepositoryException("Move date cannot be in the future.", isConflict: true);
            }

            if (movedOnUtc.Date < booking.CheckInDate.Date || movedOnUtc.Date > booking.CheckoutDate.Date)
            {
                throw new RoomMoveRepositoryException("Move date must be within the current stay.", isConflict: true);
            }

            var moveDate = DateOnly.FromDateTime(movedOnUtc);
            var oldRoomStatusAfter = command.MarkOldRoomDirty ? "Vacant/Dirty" : $"Vacant/{current.HousekeepingStatus}";
            var newRoomStatusAfter = $"Occupied/{newRoom.HousekeepingStatus}";

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.BookingRoomAssignments
                SET AssignmentStatus = 'Changed',
                    ReleasedOnUtc = @MovedOnUtc,
                    ReleasedBy = @ActorUserId,
                    ReleaseReason = @Reason,
                    Remarks = @Remarks,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = @MovedOnUtc
                WHERE Id = @AssignmentId
                  AND BookingId = @BookingId
                """,
                new
                {
                    command.BookingId,
                    AssignmentId = current.AssignmentId,
                    MovedOnUtc = movedOnUtc,
                    ActorUserId = command.ActorUserId,
                    Reason = command.MoveReason,
                    Remarks = command.MoveRemarks ?? $"Moved to Room {newRoom.RoomNumber}"
                },
                transaction,
                cancellationToken: cancellationToken));

            var newAssignmentId = Guid.NewGuid();
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.BookingRoomAssignments
                    (Id, BookingId, BookingRoomLineId, HotelId, RoomId, GuestId, AssignedFromDate, AssignedToDate,
                     AssignmentStatus, AssignedOnUtc, AssignedBy, Remarks, CreatedBy, CreatedOnUtc)
                VALUES
                    (@NewAssignmentId, @BookingId, @BookingRoomLineId, @HotelId, @RoomId, @GuestId, @AssignedFromDate, @AssignedToDate,
                     'CheckedIn', @MovedOnUtc, @ActorUserId, @Remarks, @ActorUserId, @MovedOnUtc)
                """,
                new
                {
                    NewAssignmentId = newAssignmentId,
                    command.BookingId,
                    current.BookingRoomLineId,
                    booking.HotelId,
                    RoomId = newRoom.RoomId,
                    current.GuestId,
                    AssignedFromDate = moveDate.ToDateTime(TimeOnly.MinValue),
                    AssignedToDate = booking.CheckoutDate,
                    MovedOnUtc = movedOnUtc,
                    ActorUserId = command.ActorUserId,
                    Remarks = command.MoveRemarks ?? $"Moved from Room {current.RoomNumber}"
                },
                transaction,
                cancellationToken: cancellationToken));

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.Rooms
                SET OccupancyStatus = 'Vacant',
                    HousekeepingStatus = CASE WHEN @MarkOldRoomDirty = 1 THEN 'Dirty' ELSE HousekeepingStatus END,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = @MovedOnUtc
                WHERE RoomId = @OldRoomId
                """,
                new
                {
                    OldRoomId = current.RoomId,
                    command.MarkOldRoomDirty,
                    command.ActorUserId,
                    MovedOnUtc = movedOnUtc
                },
                transaction,
                cancellationToken: cancellationToken));

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.Rooms
                SET OccupancyStatus = 'Occupied',
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = @MovedOnUtc
                WHERE RoomId = @NewRoomId
                """,
                new
                {
                    NewRoomId = newRoom.RoomId,
                    command.ActorUserId,
                    MovedOnUtc = movedOnUtc
                },
                transaction,
                cancellationToken: cancellationToken));

            var historyId = Guid.NewGuid();
            await InsertMoveHistoryAsync(connection, transaction, command, current, newRoom, historyId, newAssignmentId, oldRoomStatusAfter, newRoomStatusAfter, movedOnUtc, cancellationToken);
            await InsertRoomStatusHistoryAsync(connection, transaction, current, current.RoomId, "Vacant", command.MarkOldRoomDirty ? "Dirty" : current.HousekeepingStatus, $"Room moved to {newRoom.RoomNumber}: {command.MoveReason}", command.ActorUserId, movedOnUtc, cancellationToken);
            await InsertRoomStatusHistoryAsync(connection, transaction, newRoom, newRoom.RoomId, "Occupied", newRoom.HousekeepingStatus, $"Guest moved from {current.RoomNumber}: {command.MoveReason}", command.ActorUserId, movedOnUtc, cancellationToken);
            await InsertBookingHistoryAsync(connection, transaction, command.BookingId, command.ActorUserId, command.MoveReason, command.MoveRemarks ?? $"Room moved from {current.RoomNumber} to {newRoom.RoomNumber}", movedOnUtc, cancellationToken);

            var rowVersion = await connection.ExecuteScalarAsync<byte[]>(new CommandDefinition(
                "SELECT RowVersion FROM dbo.Bookings WHERE BookingId = @BookingId",
                new { command.BookingId },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();

            return new RoomMoveCommandResult
            {
                RoomMoveHistoryId = historyId,
                BookingId = command.BookingId,
                BookingNumber = booking.BookingNumber,
                BookingStatus = "CheckedIn",
                OldRoomNumber = current.RoomNumber,
                NewRoomNumber = newRoom.RoomNumber,
                OldAssignmentStatus = "Changed",
                NewAssignmentStatus = "CheckedIn",
                OldRoomStatusAfterMove = oldRoomStatusAfter,
                NewRoomStatusAfterMove = newRoomStatusAfter,
                MovedOnUtc = movedOnUtc,
                RowVersion = rowVersion
            };
        }
        catch (RoomMoveRepositoryException)
        {
            RollbackQuietly(transaction);
            throw;
        }
        catch (SqlException ex)
        {
            RollbackQuietly(transaction);
            throw new RoomMoveRepositoryException("Room move could not be completed.", innerException: ex);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<RoomMoveHistoryResult?> GetHistoryAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var booking = await connection.QuerySingleOrDefaultAsync<BookingHeaderSqlRow>(new CommandDefinition(
            """
            SELECT BookingId, ISNULL(BookingNumber, '') AS BookingNumber
            FROM dbo.Bookings
            WHERE BookingId = @BookingId
              AND ISNULL(IsDeleted, 0) = 0
            """,
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));

        if (booking is null)
        {
            return null;
        }

        var rows = await connection.QueryAsync<RoomMoveHistoryItemResult>(new CommandDefinition(
            """
            SELECT
                rmh.Id AS RoomMoveHistoryId,
                ISNULL(oldRoom.RoomNumber, '') AS OldRoomNumber,
                ISNULL(newRoom.RoomNumber, '') AS NewRoomNumber,
                ISNULL(oldType.RoomTypeName, '') AS OldRoomTypeName,
                ISNULL(newType.RoomTypeName, '') AS NewRoomTypeName,
                rmh.MoveReason,
                rmh.MoveRemarks,
                rmh.MovedOnUtc,
                LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, ''), ' ', ISNULL(u.LastName, '')))) AS MovedByUserName,
                rmh.OldRoomStatusAfterMove,
                rmh.NewRoomStatusAfterMove,
                ISNULL(rmh.RateDifferenceAmount, 0) AS RateDifferenceAmount,
                ISNULL(rmh.ChargeAmount, 0) AS ChargeAmount,
                ISNULL(rmh.RefundAmount, 0) AS RefundAmount
            FROM dbo.RoomMoveHistories rmh
            LEFT JOIN dbo.Rooms oldRoom ON oldRoom.RoomId = rmh.OldRoomId
            LEFT JOIN dbo.Rooms newRoom ON newRoom.RoomId = rmh.NewRoomId
            LEFT JOIN dbo.RoomTypes oldType ON oldType.RoomTypeId = rmh.OldRoomTypeId
            LEFT JOIN dbo.RoomTypes newType ON newType.RoomTypeId = rmh.NewRoomTypeId
            LEFT JOIN dbo.Users u ON u.UserId = rmh.MovedBy
            WHERE rmh.BookingId = @BookingId
            ORDER BY rmh.MovedOnUtc DESC
            """,
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));

        return new RoomMoveHistoryResult
        {
            BookingId = booking.BookingId,
            BookingNumber = booking.BookingNumber,
            Items = rows.ToList()
        };
    }

    private static async Task<CurrentAssignmentSqlRow?> LoadCurrentAssignmentAsync(IDbConnection connection, IDbTransaction? transaction, Guid bookingId, Guid? assignmentId, bool forUpdate, CancellationToken cancellationToken)
    {
        var lockHint = forUpdate ? "WITH (UPDLOCK, HOLDLOCK)" : string.Empty;
        var sql = $"""
            SELECT TOP (1)
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                b.HotelId,
                b.BookingStatus,
                b.CheckInDate,
                b.CheckoutDate,
                b.RowVersion,
                bra.Id AS AssignmentId,
                bra.BookingRoomLineId,
                bra.GuestId,
                bra.RoomId,
                r.RoomNumber,
                r.RoomTypeId,
                ISNULL(rt.RoomTypeName, '') AS RoomTypeName,
                f.FloorName,
                COALESCE(brl.RatePlanId, CAST(NULL AS uniqueidentifier)) AS RatePlanId,
                rp.RatePlanName,
                bra.AssignmentStatus,
                ISNULL(r.OccupancyStatus, 'Occupied') AS OccupancyStatus,
                ISNULL(r.HousekeepingStatus, 'Clean') AS HousekeepingStatus,
                ISNULL(r.MaintenanceStatus, 'None') AS MaintenanceStatus,
                ISNULL(r.OperationalStatus, 'Active') AS OperationalStatus,
                ISNULL(r.IsAvailableForBooking, 1) AS IsAvailableForBooking,
                COALESCE(bra.GuestId, pg.GuestId) AS EffectiveGuestId,
                LTRIM(RTRIM(CONCAT(ISNULL(pg.FirstName, ''), ' ', ISNULL(pg.LastName, '')))) AS GuestName
            FROM dbo.Bookings b {lockHint}
            INNER JOIN dbo.BookingRoomAssignments bra {lockHint} ON bra.BookingId = b.BookingId
            INNER JOIN dbo.Rooms r {lockHint} ON r.RoomId = bra.RoomId
            INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
            LEFT JOIN dbo.BookingRoomLines brl ON brl.BookingId = b.BookingId AND COALESCE(brl.Id, brl.BookingRoomLineId) = bra.BookingRoomLineId
            LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            OUTER APPLY
            (
                SELECT TOP (1) g.GuestId, g.FirstName, g.LastName
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1 OR bg.GuestId = bra.GuestId)
                ORDER BY CASE WHEN bg.GuestId = bra.GuestId THEN 0 ELSE 1 END, ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
            ) pg
            WHERE b.BookingId = @BookingId
              AND ISNULL(b.IsDeleted, 0) = 0
              AND bra.AssignmentStatus IN ('Active','CheckedIn')
              AND (@AssignmentId IS NULL OR bra.Id = @AssignmentId)
            ORDER BY CASE WHEN bra.AssignmentStatus = 'CheckedIn' THEN 0 ELSE 1 END, bra.AssignedOnUtc DESC
            """;

        var row = await connection.QuerySingleOrDefaultAsync<CurrentAssignmentSqlRow>(new CommandDefinition(
            sql,
            new { BookingId = bookingId, AssignmentId = assignmentId },
            transaction,
            cancellationToken: cancellationToken));

        if (row is not null)
        {
            row.GuestId = row.GuestId ?? row.EffectiveGuestId;
        }

        return row;
    }

    private static async Task<IReadOnlyList<CurrentAssignmentSqlRow>> LoadCurrentAssignmentsAsync(IDbConnection connection, IDbTransaction? transaction, Guid bookingId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                b.HotelId,
                b.BookingStatus,
                b.CheckInDate,
                b.CheckoutDate,
                b.RowVersion,
                bra.Id AS AssignmentId,
                bra.BookingRoomLineId,
                bra.GuestId,
                bra.RoomId,
                r.RoomNumber,
                r.RoomTypeId,
                ISNULL(rt.RoomTypeName, '') AS RoomTypeName,
                f.FloorName,
                COALESCE(brl.RatePlanId, CAST(NULL AS uniqueidentifier)) AS RatePlanId,
                rp.RatePlanName,
                bra.AssignmentStatus,
                ISNULL(r.OccupancyStatus, 'Occupied') AS OccupancyStatus,
                ISNULL(r.HousekeepingStatus, 'Clean') AS HousekeepingStatus,
                ISNULL(r.MaintenanceStatus, 'None') AS MaintenanceStatus,
                ISNULL(r.OperationalStatus, 'Active') AS OperationalStatus,
                ISNULL(r.IsAvailableForBooking, 1) AS IsAvailableForBooking,
                COALESCE(bra.GuestId, pg.GuestId) AS EffectiveGuestId,
                LTRIM(RTRIM(CONCAT(ISNULL(pg.FirstName, ''), ' ', ISNULL(pg.LastName, '')))) AS GuestName
            FROM dbo.Bookings b
            INNER JOIN dbo.BookingRoomAssignments bra ON bra.BookingId = b.BookingId
            INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
            INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
            LEFT JOIN dbo.BookingRoomLines brl ON brl.BookingId = b.BookingId AND COALESCE(brl.Id, brl.BookingRoomLineId) = bra.BookingRoomLineId
            LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            OUTER APPLY
            (
                SELECT TOP (1) g.GuestId, g.FirstName, g.LastName
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1 OR bg.GuestId = bra.GuestId)
                ORDER BY CASE WHEN bg.GuestId = bra.GuestId THEN 0 ELSE 1 END, ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
            ) pg
            WHERE b.BookingId = @BookingId
              AND ISNULL(b.IsDeleted, 0) = 0
              AND bra.AssignmentStatus IN ('Active','CheckedIn')
            ORDER BY CASE WHEN bra.AssignmentStatus = 'CheckedIn' THEN 0 ELSE 1 END, bra.AssignedOnUtc DESC
            """;

        var rows = (await connection.QueryAsync<CurrentAssignmentSqlRow>(new CommandDefinition(
            sql,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken))).ToList();

        foreach (var row in rows)
        {
            row.GuestId = row.GuestId ?? row.EffectiveGuestId;
        }

        return rows;
    }

    private static async Task<IReadOnlyList<RoomSqlRow>> LoadAvailableRoomsAsync(IDbConnection connection, IDbTransaction? transaction, CurrentAssignmentSqlRow current, RoomMoveOptionsQueryCore query, CancellationToken cancellationToken)
    {
        var where = new List<string>
        {
            "r.HotelId = @HotelId",
            "ISNULL(r.IsDeleted, 0) = 0"
        };

        if (query.RoomTypeId.HasValue)
        {
            where.Add("r.RoomTypeId = @RoomTypeId");
        }
        else
        {
            where.Add("r.RoomTypeId = @CurrentRoomTypeId");
        }

        if (query.FloorId.HasValue)
        {
            where.Add("r.FloorId = @FloorId");
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            where.Add("(r.RoomNumber LIKE @Search OR r.RoomName LIKE @Search OR r.RoomDisplayName LIKE @Search)");
        }

        var sql = $"""
            SELECT
                r.RoomId,
                r.HotelId,
                r.RoomTypeId,
                r.RoomNumber,
                ISNULL(rt.RoomTypeName, '') AS RoomTypeName,
                f.FloorName,
                bu.BuildingName,
                bt.BedTypeName,
                rv.ViewTypeName AS ViewTypeName,
                ISNULL(r.OccupancyStatus, 'Vacant') AS OccupancyStatus,
                ISNULL(r.HousekeepingStatus, 'Clean') AS HousekeepingStatus,
                ISNULL(r.MaintenanceStatus, 'None') AS MaintenanceStatus,
                ISNULL(r.OperationalStatus, 'Active') AS OperationalStatus,
                ISNULL(r.IsAvailableForBooking, 0) AS IsAvailableForBooking,
                CASE WHEN EXISTS
                (
                    SELECT 1
                    FROM dbo.BookingRoomAssignments a
                    INNER JOIN dbo.Bookings ob ON ob.BookingId = a.BookingId
                    WHERE a.RoomId = r.RoomId
                      AND a.Id <> @CurrentAssignmentId
                      AND ob.BookingId <> @BookingId
                      AND a.AssignmentStatus IN ('Active','Assigned','CheckedIn')
                      AND ISNULL(ob.IsDeleted, 0) = 0
                      AND ob.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')
                      AND COALESCE(a.AssignedFromDate, ob.CheckInDate) < @CheckoutDate
                      AND COALESCE(a.AssignedToDate, ob.CheckoutDate) > @CheckInDate
                ) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS HasDateConflict
            FROM dbo.Rooms r
            INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            LEFT JOIN dbo.Buildings bu ON bu.Id = r.BuildingId
            LEFT JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId
            LEFT JOIN dbo.RoomViewTypes rv ON rv.Id = r.RoomViewTypeId
            WHERE {string.Join(" AND ", where)}
            ORDER BY rt.DisplayOrder, r.RoomNumber
            """;

        var rows = await connection.QueryAsync<RoomSqlRow>(new CommandDefinition(
            sql,
            new
            {
                current.HotelId,
                current.BookingId,
                CurrentAssignmentId = current.AssignmentId,
                CurrentRoomTypeId = current.RoomTypeId,
                query.RoomTypeId,
                query.FloorId,
                Search = string.IsNullOrWhiteSpace(query.Search) ? null : $"%{query.Search.Trim()}%",
                current.CheckInDate,
                current.CheckoutDate
            },
            transaction,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    private static async Task<BookingForUpdateSqlRow?> LoadBookingForUpdateAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<BookingForUpdateSqlRow>(new CommandDefinition(
            """
            SELECT BookingId, ISNULL(BookingNumber, '') AS BookingNumber, HotelId, BookingStatus, CheckInDate, CheckoutDate, RowVersion
            FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
            WHERE BookingId = @BookingId
              AND ISNULL(IsDeleted, 0) = 0
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<RoomSqlRow?> LoadRoomForUpdateAsync(IDbConnection connection, IDbTransaction transaction, Guid roomId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<RoomSqlRow>(new CommandDefinition(
            """
            SELECT
                r.RoomId,
                r.HotelId,
                r.RoomTypeId,
                r.RoomNumber,
                ISNULL(rt.RoomTypeName, '') AS RoomTypeName,
                f.FloorName,
                bu.BuildingName,
                bt.BedTypeName,
                rv.ViewTypeName AS ViewTypeName,
                ISNULL(r.OccupancyStatus, 'Vacant') AS OccupancyStatus,
                ISNULL(r.HousekeepingStatus, 'Clean') AS HousekeepingStatus,
                ISNULL(r.MaintenanceStatus, 'None') AS MaintenanceStatus,
                ISNULL(r.OperationalStatus, 'Active') AS OperationalStatus,
                ISNULL(r.IsAvailableForBooking, 0) AS IsAvailableForBooking,
                CAST(0 AS bit) AS HasDateConflict
            FROM dbo.Rooms r WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            LEFT JOIN dbo.Buildings bu ON bu.Id = r.BuildingId
            LEFT JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId
            LEFT JOIN dbo.RoomViewTypes rv ON rv.Id = r.RoomViewTypeId
            WHERE r.RoomId = @RoomId
              AND ISNULL(r.IsDeleted, 0) = 0
            """,
            new { RoomId = roomId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<bool> HasOverlappingAssignmentAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid currentAssignmentId, Guid newRoomId, DateTime checkInDate, DateTime checkoutDate, CancellationToken cancellationToken)
    {
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.Bookings ob WITH (UPDLOCK, HOLDLOCK) ON ob.BookingId = a.BookingId
            WHERE a.RoomId = @NewRoomId
              AND a.Id <> @CurrentAssignmentId
              AND ob.BookingId <> @BookingId
              AND a.AssignmentStatus IN ('Active','Assigned','CheckedIn')
              AND ISNULL(ob.IsDeleted, 0) = 0
              AND ob.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')
              AND COALESCE(a.AssignedFromDate, ob.CheckInDate) < @CheckoutDate
              AND COALESCE(a.AssignedToDate, ob.CheckoutDate) > @CheckInDate
            """,
            new { NewRoomId = newRoomId, CurrentAssignmentId = currentAssignmentId, BookingId = bookingId, CheckInDate = checkInDate, CheckoutDate = checkoutDate },
            transaction,
            cancellationToken: cancellationToken));

        return count > 0;
    }

    private static async Task InsertMoveHistoryAsync(IDbConnection connection, IDbTransaction transaction, RoomMoveCommand command, CurrentAssignmentSqlRow current, RoomSqlRow newRoom, Guid historyId, Guid newAssignmentId, string oldRoomStatusAfter, string newRoomStatusAfter, DateTime movedOnUtc, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.RoomMoveHistories
                (Id, BookingId, HotelId, GuestId, OldRoomAssignmentId, NewRoomAssignmentId,
                 OldRoomId, NewRoomId, OldRoomTypeId, NewRoomTypeId, MoveReason, MoveRemarks,
                 MovedOnUtc, MovedBy, OldRoomStatusAfterMove, NewRoomStatusAfterMove,
                 RateDifferenceAmount, ChargeAmount, RefundAmount, NotifyHousekeeping,
                 MarkOldRoomDirty, CreateMaintenanceRequest, CreatedBy, CreatedOnUtc)
            VALUES
                (@HistoryId, @BookingId, @HotelId, @GuestId, @OldRoomAssignmentId, @NewRoomAssignmentId,
                 @OldRoomId, @NewRoomId, @OldRoomTypeId, @NewRoomTypeId, @MoveReason, @MoveRemarks,
                 @MovedOnUtc, @MovedBy, @OldRoomStatusAfterMove, @NewRoomStatusAfterMove,
                 @RateDifferenceAmount, @ChargeAmount, @RefundAmount, @NotifyHousekeeping,
                 @MarkOldRoomDirty, @CreateMaintenanceRequest, @CreatedBy, @MovedOnUtc)
            """,
            new
            {
                HistoryId = historyId,
                command.BookingId,
                current.HotelId,
                current.GuestId,
                OldRoomAssignmentId = current.AssignmentId,
                NewRoomAssignmentId = newAssignmentId,
                OldRoomId = current.RoomId,
                NewRoomId = newRoom.RoomId,
                OldRoomTypeId = current.RoomTypeId,
                NewRoomTypeId = newRoom.RoomTypeId,
                command.MoveReason,
                command.MoveRemarks,
                MovedOnUtc = movedOnUtc,
                MovedBy = command.ActorUserId,
                OldRoomStatusAfterMove = oldRoomStatusAfter,
                NewRoomStatusAfterMove = newRoomStatusAfter,
                command.RateDifferenceAmount,
                command.ChargeAmount,
                command.RefundAmount,
                command.NotifyHousekeeping,
                command.MarkOldRoomDirty,
                command.CreateMaintenanceRequest,
                CreatedBy = command.ActorUserId
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertRoomStatusHistoryAsync(IDbConnection connection, IDbTransaction transaction, IRoomStatusSnapshot previous, Guid roomId, string newOccupancyStatus, string newHousekeepingStatus, string reason, Guid actorUserId, DateTime movedOnUtc, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.RoomStatusHistory
                (Id, RoomId, PreviousOccupancyStatus, NewOccupancyStatus, PreviousHousekeepingStatus, NewHousekeepingStatus,
                 PreviousMaintenanceStatus, NewMaintenanceStatus, PreviousOperationalStatus, NewOperationalStatus,
                 PreviousIsAvailableForBooking, NewIsAvailableForBooking, Reason, OverrideAllowed, CreatedBy, CreatedOnUtc, CorrelationId)
            VALUES
                (NEWID(), @RoomId, @PreviousOccupancyStatus, @NewOccupancyStatus, @PreviousHousekeepingStatus, @NewHousekeepingStatus,
                 @PreviousMaintenanceStatus, @PreviousMaintenanceStatus, @PreviousOperationalStatus, @PreviousOperationalStatus,
                 @PreviousIsAvailableForBooking, @PreviousIsAvailableForBooking, @Reason, 0, @ActorUserId, @MovedOnUtc, CONVERT(nvarchar(36), NEWID()))
            """,
            new
            {
                RoomId = roomId,
                PreviousOccupancyStatus = previous.OccupancyStatus,
                NewOccupancyStatus = newOccupancyStatus,
                PreviousHousekeepingStatus = previous.HousekeepingStatus,
                NewHousekeepingStatus = newHousekeepingStatus,
                PreviousMaintenanceStatus = previous.MaintenanceStatus,
                PreviousOperationalStatus = previous.OperationalStatus,
                PreviousIsAvailableForBooking = previous.IsAvailableForBooking,
                Reason = reason,
                ActorUserId = actorUserId,
                MovedOnUtc = movedOnUtc
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertBookingHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid actorUserId, string reason, string remarks, DateTime movedOnUtc, CancellationToken cancellationToken)
    {
        var availableColumns = await TableColumnsAsync(connection, "BookingStatusHistories", cancellationToken, transaction);
        if (availableColumns.Count == 0) return;

        var columns = new List<string>();
        var values = new List<string>();
        AddInsert(availableColumns, columns, values, "BookingStatusHistoryId", "NEWID()");
        AddInsert(availableColumns, columns, values, "Id", "NEWID()");
        AddInsert(availableColumns, columns, values, "BookingId", "@BookingId");
        AddInsert(availableColumns, columns, values, "FromStatus", "'CheckedIn'");
        AddInsert(availableColumns, columns, values, "ToStatus", "'CheckedIn'");
        AddInsert(availableColumns, columns, values, "Reason", "@Reason");
        AddInsert(availableColumns, columns, values, "Remarks", "@Remarks");
        AddInsert(availableColumns, columns, values, "ChangedBy", "@ActorUserId");
        AddInsert(availableColumns, columns, values, "ChangedOnUtc", "@MovedOnUtc");
        AddInsert(availableColumns, columns, values, "SourceAction", "'RoomMove'");

        if (!columns.Contains("BookingId", StringComparer.OrdinalIgnoreCase) ||
            !columns.Contains("ToStatus", StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        var sql = $"INSERT INTO dbo.BookingStatusHistories ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)});";
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { BookingId = bookingId, ActorUserId = actorUserId, Reason = reason, Remarks = remarks, MovedOnUtc = movedOnUtc },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<HashSet<string>> TableColumnsAsync(IDbConnection connection, string tableName, CancellationToken cancellationToken, IDbTransaction? transaction = null)
    {
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = 'dbo'
              AND TABLE_NAME = @TableName;
            """,
            new { TableName = tableName },
            transaction,
            cancellationToken: cancellationToken));
        return new HashSet<string>(rows, StringComparer.OrdinalIgnoreCase);
    }

    private static void AddInsert(HashSet<string> availableColumns, List<string> insertColumns, List<string> values, string column, string value)
    {
        if (!availableColumns.Contains(column)) return;
        insertColumns.Add(column);
        values.Add(value);
    }

    private static CurrentRoomMoveAssignmentResult MapCurrentAssignment(CurrentAssignmentSqlRow current) => new()
    {
        AssignmentId = current.AssignmentId,
        BookingRoomLineId = current.BookingRoomLineId,
        RoomId = current.RoomId,
        RoomNumber = current.RoomNumber,
        RoomTypeId = current.RoomTypeId,
        RoomTypeName = current.RoomTypeName,
        FloorName = current.FloorName,
        RatePlanId = current.RatePlanId,
        RatePlanName = current.RatePlanName,
        AssignmentStatus = current.AssignmentStatus
    };

    private static RoomMoveAvailableRoomResult MapAvailableRoom(RoomSqlRow room, Guid currentRoomId)
    {
        var blockedReason = RoomBlockReason(room, currentRoomId);
        return new RoomMoveAvailableRoomResult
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
            IsEligible = blockedReason is null,
            BlockedReason = blockedReason
        };
    }

    private static string? RoomBlockReason(IRoomStatusSnapshot room, Guid currentRoomId)
    {
        if (room.RoomId == currentRoomId) return "Room is the current room.";
        if (!room.IsAvailableForBooking) return "Room is not available for booking.";
        if (!room.OperationalStatus.Equals("Active", StringComparison.OrdinalIgnoreCase)) return "Room is not operationally active.";
        if (!room.MaintenanceStatus.Equals("None", StringComparison.OrdinalIgnoreCase)) return "Room is under maintenance or out of order.";
        if (!room.OccupancyStatus.Equals("Vacant", StringComparison.OrdinalIgnoreCase)) return "Room is already occupied.";
        if (!CleanStatuses.Contains(room.HousekeepingStatus)) return "Room housekeeping is not ready.";
        if (room.HasDateConflict) return "Room has an overlapping active assignment.";
        return null;
    }

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try
        {
            transaction.Rollback();
        }
        catch
        {
            // Preserve original exception.
        }
    }

    private interface IRoomStatusSnapshot
    {
        Guid RoomId { get; }
        string OccupancyStatus { get; }
        string HousekeepingStatus { get; }
        string MaintenanceStatus { get; }
        string OperationalStatus { get; }
        bool IsAvailableForBooking { get; }
        bool HasDateConflict { get; }
    }

    private sealed class BookingHeaderSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
    }

    private sealed class BookingForUpdateSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class CurrentAssignmentSqlRow : IRoomStatusSnapshot
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
        public byte[]? RowVersion { get; set; }
        public Guid AssignmentId { get; set; }
        public Guid BookingRoomLineId { get; set; }
        public Guid? GuestId { get; set; }
        public Guid? EffectiveGuestId { get; set; }
        public string GuestName { get; set; } = string.Empty;
        public Guid RoomId { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public Guid RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public string? FloorName { get; set; }
        public Guid? RatePlanId { get; set; }
        public string? RatePlanName { get; set; }
        public string AssignmentStatus { get; set; } = "CheckedIn";
        public string OccupancyStatus { get; set; } = "Occupied";
        public string HousekeepingStatus { get; set; } = "Clean";
        public string MaintenanceStatus { get; set; } = "None";
        public string OperationalStatus { get; set; } = "Active";
        public bool IsAvailableForBooking { get; set; }
        public bool HasDateConflict { get; set; }
    }

    private sealed class RoomSqlRow : IRoomStatusSnapshot
    {
        public Guid RoomId { get; set; }
        public Guid HotelId { get; set; }
        public Guid RoomTypeId { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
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
        public bool HasDateConflict { get; set; }
    }
}
