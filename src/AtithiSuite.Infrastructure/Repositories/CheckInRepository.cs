using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class CheckInRepository : ICheckInRepository
{
    private static readonly HashSet<string> CleanStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Clean",
        "Ready",
        "Inspected"
    };

    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public CheckInRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public async Task<IReadOnlyList<CheckInArrivalResult>> GetArrivalsAsync(CheckInQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        var where = new List<string>
        {
            "ISNULL(b.IsDeleted, 0) = 0"
        };
        var parameters = new DynamicParameters();

        if (query.HotelId.HasValue)
        {
            where.Add("b.HotelId = @HotelId");
            parameters.Add("@HotelId", query.HotelId.Value);
        }

        var date = query.Date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (query.Mode?.Equals("assignment", StringComparison.OrdinalIgnoreCase) == true)
        {
            where.Add("@Date >= b.CheckInDate AND @Date < b.CheckoutDate");
        }
        else
        {
            where.Add("b.CheckInDate = @Date");
        }
        parameters.Add("@Date", date.ToDateTime(TimeOnly.MinValue));

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            where.Add("b.BookingStatus = @Status");
            parameters.Add("@Status", query.Status);
        }
        else
        {
            where.Add("b.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')");
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            where.Add("""
                (
                    b.BookingNumber LIKE @Search
                    OR c.FirstName LIKE @Search
                    OR c.LastName LIKE @Search
                    OR c.Phone LIKE @Search
                    OR c.MobileNumber LIKE @Search
                    OR pg.FirstName LIKE @Search
                    OR pg.LastName LIKE @Search
                    OR pg.MobileNumber LIKE @Search
                    OR pg.Phone LIKE @Search
                )
                """);
            parameters.Add("@Search", $"%{query.Search.Trim()}%");
        }

        var sql = $"""
            SELECT
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                b.HotelId,
                ISNULL(h.HotelName, '') AS HotelName,
                b.BookingStatus,
                ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                b.CheckInDate,
                b.CheckoutDate,
                DATEDIFF(DAY, b.CheckInDate, b.CheckoutDate) AS Nights,
                ISNULL(b.Adults, 0) AS Adults,
                ISNULL(b.Children, 0) AS Children,
                ISNULL(b.TotalRooms, 0) AS TotalRooms,
                LTRIM(RTRIM(CONCAT(ISNULL(c.FirstName, ''), ' ', ISNULL(c.LastName, '')))) AS CustomerName,
                COALESCE(c.MobileNumber, c.Phone) AS CustomerMobile,
                LTRIM(RTRIM(CONCAT(ISNULL(pg.FirstName, ''), ' ', ISNULL(pg.LastName, '')))) AS PrimaryGuestName,
                COALESCE(pg.MobileNumber, pg.Phone) AS PrimaryGuestMobile,
                ISNULL(roomTypes.RoomTypeNames, '') AS RoomTypeNames,
                ISNULL(assigned.AssignedRoomNumbers, '') AS AssignedRoomNumbers,
                ISNULL(roomTotals.RequiredRooms, b.TotalRooms) AS RequiredRooms,
                ISNULL(assigned.AssignedRooms, 0) AS AssignedRooms,
                COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
                COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
                ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
                b.ConfirmedOnUtc,
                b.CheckedInOnUtc
            FROM dbo.Bookings b
            INNER JOIN dbo.Hotels h ON h.HotelId = b.HotelId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            OUTER APPLY
            (
                SELECT TOP (1) g.FirstName, g.LastName, g.MobileNumber, g.Phone
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
                ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
            ) pg
            OUTER APPLY
            (
                SELECT SUM(COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1)) AS RequiredRooms
                FROM dbo.BookingRoomLines brl
                WHERE brl.BookingId = b.BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ) roomTotals
            OUTER APPLY
            (
                SELECT STRING_AGG(rt.RoomTypeName, ', ') AS RoomTypeNames
                FROM dbo.BookingRoomLines brl
                INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
                WHERE brl.BookingId = b.BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ) roomTypes
            OUTER APPLY
            (
                SELECT
                    COUNT(1) AS AssignedRooms,
                    STRING_AGG(r.RoomNumber, ', ') AS AssignedRoomNumbers
                FROM
                (
                    SELECT bra.RoomId
                    FROM dbo.BookingRoomAssignments bra
                    WHERE bra.BookingId = b.BookingId
                      AND bra.AssignmentStatus = 'Active'
                    UNION
                    SELECT brl.RoomId
                    FROM dbo.BookingRoomLines brl
                    WHERE brl.BookingId = b.BookingId
                      AND brl.RoomId IS NOT NULL
                      AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                ) assignedRooms
                INNER JOIN dbo.Rooms r ON r.RoomId = assignedRooms.RoomId
            ) assigned
            WHERE {string.Join(" AND ", where)}
            ORDER BY b.CheckInDate, ISNULL(b.ExpectedArrivalTime, '23:59:59'), b.BookingNumber
            """;

        var rows = await connection.QueryAsync<ArrivalSqlRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.Select(MapArrival).ToList();
    }

    public async Task<RoomAssignmentOptionsResult?> GetRoomAssignmentOptionsAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var booking = await GetArrivalByIdAsync(connection, null, bookingId, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        var lines = (await connection.QueryAsync<RoomLineSqlRow>(new CommandDefinition(
            """
            SELECT
                COALESCE(brl.Id, brl.BookingRoomLineId) AS BookingRoomLineId,
                ISNULL(brl.LineNumber, ROW_NUMBER() OVER (ORDER BY brl.CreatedOnUtc)) AS LineNumber,
                brl.RoomTypeId,
                ISNULL(rt.RoomTypeName, brl.RoomTypeNameSnapshot) AS RoomTypeName,
                brl.RatePlanId,
                ISNULL(rp.RatePlanName, brl.RatePlanNameSnapshot) AS RatePlanName,
                COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1) AS NumberOfRooms
            FROM dbo.BookingRoomLines brl
            LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
            LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
            WHERE brl.BookingId = @BookingId
              AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ORDER BY brl.LineNumber
            """,
            new { BookingId = bookingId },
            cancellationToken: cancellationToken))).ToList();

        var assignments = (await connection.QueryAsync<AssignedRoomSqlRow>(new CommandDefinition(
            """
            SELECT
                bra.Id AS AssignmentId,
                bra.BookingRoomLineId,
                bra.RoomId,
                r.RoomNumber,
                f.FloorName,
                bu.BuildingName,
                bra.AssignedOnUtc
            FROM dbo.BookingRoomAssignments bra
            INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            LEFT JOIN dbo.Buildings bu ON bu.Id = r.BuildingId
            WHERE bra.BookingId = @BookingId
              AND bra.AssignmentStatus = 'Active'
            UNION ALL
            SELECT
                NEWID() AS AssignmentId,
                COALESCE(brl.Id, brl.BookingRoomLineId) AS BookingRoomLineId,
                brl.RoomId,
                r.RoomNumber,
                f.FloorName,
                bu.BuildingName,
                ISNULL(brl.ModifiedOnUtc, brl.CreatedOnUtc) AS AssignedOnUtc
            FROM dbo.BookingRoomLines brl
            INNER JOIN dbo.Rooms r ON r.RoomId = brl.RoomId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            LEFT JOIN dbo.Buildings bu ON bu.Id = r.BuildingId
            WHERE brl.BookingId = @BookingId
              AND brl.RoomId IS NOT NULL
              AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
              AND NOT EXISTS
              (
                  SELECT 1
                  FROM dbo.BookingRoomAssignments bra
                  WHERE bra.BookingId = brl.BookingId
                    AND bra.BookingRoomLineId = COALESCE(brl.Id, brl.BookingRoomLineId)
                    AND bra.RoomId = brl.RoomId
                    AND bra.AssignmentStatus = 'Active'
              )
            ORDER BY RoomNumber
            """,
            new { BookingId = bookingId },
            cancellationToken: cancellationToken))).ToList();

        var housekeepingRequired = await HousekeepingRequiredAsync(connection, null, booking.HotelId, cancellationToken);
        var roomRows = (await connection.QueryAsync<AssignableRoomSqlRow>(new CommandDefinition(
            """
            SELECT
                r.RoomId,
                r.RoomTypeId,
                r.RoomNumber,
                rt.RoomTypeName,
                f.FloorName,
                bu.BuildingName,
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
                      AND a.AssignmentStatus = 'Active'
                      AND ob.BookingId <> @BookingId
                      AND ISNULL(ob.IsDeleted, 0) = 0
                      AND ob.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')
                      AND ob.CheckInDate < @CheckoutDate
                      AND ob.CheckoutDate > @CheckInDate
                )
                OR EXISTS
                (
                    SELECT 1
                    FROM dbo.BookingRoomLines legacy
                    INNER JOIN dbo.Bookings ob ON ob.BookingId = legacy.BookingId
                    WHERE legacy.RoomId = r.RoomId
                      AND legacy.BookingId <> @BookingId
                      AND ISNULL(ob.IsDeleted, 0) = 0
                      AND ob.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')
                      AND ob.CheckInDate < @CheckoutDate
                      AND ob.CheckoutDate > @CheckInDate
                )
                THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS HasDateConflict
            FROM dbo.Rooms r
            INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            LEFT JOIN dbo.Buildings bu ON bu.Id = r.BuildingId
            WHERE r.HotelId = @HotelId
              AND r.RoomTypeId IN @RoomTypeIds
              AND ISNULL(r.IsDeleted, 0) = 0
            ORDER BY rt.DisplayOrder, r.RoomNumber
            """,
            new
            {
                booking.HotelId,
                BookingId = bookingId,
                CheckInDate = booking.CheckInDate.ToDateTime(TimeOnly.MinValue),
                CheckoutDate = booking.CheckoutDate.ToDateTime(TimeOnly.MinValue),
                RoomTypeIds = lines.Select(x => x.RoomTypeId).Distinct().ToArray()
            },
            cancellationToken: cancellationToken))).ToList();

        var groupedAssignments = assignments
            .GroupBy(x => x.BookingRoomLineId)
            .ToDictionary(x => x.Key, x => x.Select(MapAssignment).ToList());

        return new RoomAssignmentOptionsResult
        {
            Booking = booking,
            RoomLines = lines.Select(line =>
            {
                groupedAssignments.TryGetValue(line.BookingRoomLineId, out var lineAssignments);
                lineAssignments ??= [];
                return new BookingRoomLineAssignmentResult
                {
                    BookingRoomLineId = line.BookingRoomLineId,
                    LineNumber = line.LineNumber,
                    RoomTypeId = line.RoomTypeId,
                    RoomTypeName = line.RoomTypeName,
                    RatePlanId = line.RatePlanId,
                    RatePlanName = line.RatePlanName,
                    NumberOfRooms = line.NumberOfRooms,
                    AssignedRooms = lineAssignments.Count,
                    Assignments = lineAssignments
                };
            }).ToList(),
            Rooms = roomRows.Select(room => MapAssignableRoom(room, housekeepingRequired, allowHousekeepingOverride: false)).ToList()
        };
    }

    public async Task<RoomAssignmentResult?> AssignRoomAsync(RoomAssignmentCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var result = await AssignRoomCoreAsync(connection, transaction, command, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch (CheckInRepositoryException)
        {
            RollbackQuietly(transaction);
            throw;
        }
        catch (SqlException ex)
        {
            RollbackQuietly(transaction);
            throw new CheckInRepositoryException("Room could not be assigned.", innerException: ex);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<CheckInResult?> CheckInAsync(CheckInCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var booking = await GetBookingForUpdateAsync(connection, transaction, command.BookingId, cancellationToken);
            if (booking is null)
            {
                transaction.Rollback();
                return null;
            }

            if (!booking.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Rollback();
                throw new CheckInRepositoryException("Only confirmed bookings can be checked in.", isConflict: true);
            }

            if (command.RoomId.HasValue)
            {
                var assignment = await AssignRoomCoreAsync(connection, transaction, new RoomAssignmentCommand
                {
                    BookingId = command.BookingId,
                    BookingRoomLineId = command.BookingRoomLineId,
                    RoomId = command.RoomId.Value,
                    ReplaceExistingAssignment = true,
                    OverrideHousekeeping = command.OverrideHousekeeping,
                    ActorUserId = command.ActorUserId,
                    Remarks = command.Remarks
                }, cancellationToken);

                if (assignment is null)
                {
                    transaction.Rollback();
                    return null;
                }
            }

            var requiredRooms = await RequiredRoomCountAsync(connection, transaction, command.BookingId, cancellationToken);
            var assignedRooms = (await connection.QueryAsync<AssignedRoomStatusSqlRow>(new CommandDefinition(
                """
                SELECT
                    bra.RoomId,
                    r.RoomNumber,
                    ISNULL(r.OccupancyStatus, 'Vacant') AS OccupancyStatus,
                    ISNULL(r.HousekeepingStatus, 'Clean') AS HousekeepingStatus,
                    ISNULL(r.MaintenanceStatus, 'None') AS MaintenanceStatus,
                    ISNULL(r.OperationalStatus, 'Active') AS OperationalStatus,
                    ISNULL(r.IsAvailableForBooking, 0) AS IsAvailableForBooking
                FROM dbo.BookingRoomAssignments bra
                INNER JOIN dbo.Rooms r WITH (UPDLOCK, HOLDLOCK) ON r.RoomId = bra.RoomId
                WHERE bra.BookingId = @BookingId
                  AND bra.AssignmentStatus = 'Active'
                ORDER BY r.RoomNumber
                """,
                new { command.BookingId },
                transaction,
                cancellationToken: cancellationToken))).ToList();

            if (assignedRooms.Count < requiredRooms)
            {
                transaction.Rollback();
                throw new CheckInRepositoryException("Assign all required physical rooms before check-in.", isConflict: true);
            }

            var housekeepingRequired = await HousekeepingRequiredAsync(connection, transaction, booking.HotelId, cancellationToken);
            var notReadyRoom = assignedRooms.FirstOrDefault(room => !IsRoomReadyForCheckIn(room, housekeepingRequired, command.OverrideHousekeeping));
            if (notReadyRoom is not null)
            {
                transaction.Rollback();
                throw new CheckInRepositoryException(RoomBlockReason(notReadyRoom, housekeepingRequired), isConflict: true);
            }

            var checkedInOnUtc = DateTime.UtcNow;
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.Bookings
                SET BookingStatus = 'CheckedIn',
                    CheckedInOnUtc = @CheckedInOnUtc,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = @CheckedInOnUtc
                WHERE BookingId = @BookingId
                """,
                new
                {
                    command.BookingId,
                    command.ActorUserId,
                    CheckedInOnUtc = checkedInOnUtc
                },
                transaction,
                cancellationToken: cancellationToken));

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE r
                SET OccupancyStatus = 'Occupied',
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = @CheckedInOnUtc
                FROM dbo.Rooms r
                INNER JOIN dbo.BookingRoomAssignments bra ON bra.RoomId = r.RoomId
                WHERE bra.BookingId = @BookingId
                  AND bra.AssignmentStatus = 'Active'
                """,
                new
                {
                    command.BookingId,
                    command.ActorUserId,
                    CheckedInOnUtc = checkedInOnUtc
                },
                transaction,
                cancellationToken: cancellationToken));

            await MarkLegacyRoomAvailabilityBookedAsync(connection, transaction, command.BookingId, cancellationToken);
            await InsertBookingStatusHistoryAsync(connection, transaction, command.BookingId, booking.BookingStatus, "CheckedIn", command.ActorUserId, command.Remarks ?? "Guest checked in", "CheckIn", cancellationToken);
            await InsertRoomStatusHistoryForCheckInAsync(connection, transaction, command.BookingId, command.ActorUserId, checkedInOnUtc, cancellationToken);

            transaction.Commit();

            return new CheckInResult
            {
                BookingId = booking.BookingId,
                BookingNumber = booking.BookingNumber,
                BookingStatus = "CheckedIn",
                CheckedInOnUtc = checkedInOnUtc,
                AssignedRoomNumbers = string.Join(", ", assignedRooms.Select(x => x.RoomNumber))
            };
        }
        catch (CheckInRepositoryException)
        {
            throw;
        }
        catch (SqlException ex)
        {
            RollbackQuietly(transaction);
            throw new CheckInRepositoryException("Check-in could not be completed.", innerException: ex);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    private async Task<RoomAssignmentResult?> AssignRoomCoreAsync(IDbConnection connection, IDbTransaction transaction, RoomAssignmentCommand command, CancellationToken cancellationToken)
    {
        var booking = await GetBookingForUpdateAsync(connection, transaction, command.BookingId, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        if (booking.BookingStatus is "Cancelled" or "NoShow" or "CheckedOut" or "Expired" or "Failed")
        {
            throw new CheckInRepositoryException("Room cannot be assigned to a closed booking.", isConflict: true);
        }

        var room = await connection.QuerySingleOrDefaultAsync<AssignableRoomSqlRow>(new CommandDefinition(
            """
            SELECT
                r.RoomId,
                r.RoomTypeId,
                r.RoomNumber,
                rt.RoomTypeName,
                f.FloorName,
                bu.BuildingName,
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
            WHERE r.RoomId = @RoomId
              AND r.HotelId = @HotelId
              AND ISNULL(r.IsDeleted, 0) = 0
            """,
            new { command.RoomId, booking.HotelId },
            transaction,
            cancellationToken: cancellationToken));

        if (room is null)
        {
            throw new CheckInRepositoryException("Selected room does not belong to this hotel.", isConflict: true);
        }

        var line = await ResolveRoomLineAsync(connection, transaction, command.BookingId, command.BookingRoomLineId, room.RoomTypeId, cancellationToken);
        if (line is null)
        {
            throw new CheckInRepositoryException("Selected room type does not match the booking room line.", isConflict: true);
        }

        var housekeepingRequired = await HousekeepingRequiredAsync(connection, transaction, booking.HotelId, cancellationToken);
        var assignable = MapAssignableRoom(room, housekeepingRequired, command.OverrideHousekeeping);
        if (!assignable.IsEligible)
        {
            throw new CheckInRepositoryException(assignable.BlockedReason ?? "Selected room is not eligible.", isConflict: true);
        }

        if (await HasRoomDateConflictAsync(
                connection,
                transaction,
                command.BookingId,
                command.RoomId,
                DateOnly.FromDateTime(booking.CheckInDate),
                DateOnly.FromDateTime(booking.CheckoutDate),
                cancellationToken))
        {
            throw new CheckInRepositoryException("Selected room is already assigned to an overlapping booking.", isConflict: true);
        }

        var activeAssignments = (await connection.QueryAsync<Guid>(new CommandDefinition(
            """
            SELECT RoomId
            FROM dbo.BookingRoomAssignments WITH (UPDLOCK, HOLDLOCK)
            WHERE BookingId = @BookingId
              AND BookingRoomLineId = @BookingRoomLineId
              AND AssignmentStatus = 'Active'
            """,
            new { command.BookingId, line.BookingRoomLineId },
            transaction,
            cancellationToken: cancellationToken))).ToList();

        if (activeAssignments.Contains(command.RoomId))
        {
            return await BuildAssignmentResultAsync(connection, transaction, booking, room.RoomNumber, cancellationToken);
        }

        if (command.ReplaceExistingAssignment && line.NumberOfRooms == 1 && activeAssignments.Count > 0)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.BookingRoomAssignments
                SET AssignmentStatus = 'Released',
                    ReleasedOnUtc = SYSUTCDATETIME(),
                    ReleasedBy = @ActorUserId,
                    ReleaseReason = 'Reassigned'
                WHERE BookingId = @BookingId
                  AND BookingRoomLineId = @BookingRoomLineId
                  AND AssignmentStatus = 'Active'
                """,
                new
                {
                    command.BookingId,
                    line.BookingRoomLineId,
                    command.ActorUserId
                },
                transaction,
                cancellationToken: cancellationToken));

            activeAssignments.Clear();
        }

        if (activeAssignments.Count >= line.NumberOfRooms)
        {
            throw new CheckInRepositoryException("All rooms for this booking line are already assigned.", isConflict: true);
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.BookingRoomAssignments
                (Id, BookingId, BookingRoomLineId, HotelId, RoomId, AssignmentStatus,
                 AssignedOnUtc, AssignedBy, Remarks, CreatedOnUtc)
            VALUES
                (NEWID(), @BookingId, @BookingRoomLineId, @HotelId, @RoomId, 'Active',
                 SYSUTCDATETIME(), @ActorUserId, @Remarks, SYSUTCDATETIME())
            """,
            new
            {
                command.BookingId,
                line.BookingRoomLineId,
                booking.HotelId,
                command.RoomId,
                command.ActorUserId,
                command.Remarks
            },
            transaction,
            cancellationToken: cancellationToken));

        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.BookingRoomLines
            SET RoomId = @RoomId,
                ModifiedBy = @ActorUserId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE COALESCE(Id, BookingRoomLineId) = @BookingRoomLineId
            """,
            new
            {
                command.RoomId,
                line.BookingRoomLineId,
                command.ActorUserId
            },
            transaction,
            cancellationToken: cancellationToken));

        await connection.ExecuteAsync(new CommandDefinition(
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.BookingRooms WHERE BookingId = @BookingId AND RoomId = @RoomId)
            BEGIN
                INSERT INTO dbo.BookingRooms (BookingRoomId, BookingId, RoomId, PricePerNight)
                VALUES (NEWID(), @BookingId, @RoomId, 0)
            END
            """,
            new { command.BookingId, command.RoomId },
            transaction,
            cancellationToken: cancellationToken));

        await InsertRoomStatusHistoryAsync(connection, transaction, command.RoomId, room, command.ActorUserId, command.Remarks ?? $"Assigned to booking {booking.BookingNumber}", cancellationToken);
        return await BuildAssignmentResultAsync(connection, transaction, booking, room.RoomNumber, cancellationToken);
    }

    private static async Task<CheckInArrivalResult?> GetArrivalByIdAsync(IDbConnection connection, IDbTransaction? transaction, Guid bookingId, CancellationToken cancellationToken)
    {
        var row = await connection.QuerySingleOrDefaultAsync<ArrivalSqlRow>(new CommandDefinition(
            """
            SELECT
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                b.HotelId,
                ISNULL(h.HotelName, '') AS HotelName,
                b.BookingStatus,
                ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                b.CheckInDate,
                b.CheckoutDate,
                DATEDIFF(DAY, b.CheckInDate, b.CheckoutDate) AS Nights,
                ISNULL(b.Adults, 0) AS Adults,
                ISNULL(b.Children, 0) AS Children,
                ISNULL(b.TotalRooms, 0) AS TotalRooms,
                LTRIM(RTRIM(CONCAT(ISNULL(c.FirstName, ''), ' ', ISNULL(c.LastName, '')))) AS CustomerName,
                COALESCE(c.MobileNumber, c.Phone) AS CustomerMobile,
                LTRIM(RTRIM(CONCAT(ISNULL(pg.FirstName, ''), ' ', ISNULL(pg.LastName, '')))) AS PrimaryGuestName,
                COALESCE(pg.MobileNumber, pg.Phone) AS PrimaryGuestMobile,
                ISNULL(roomTypes.RoomTypeNames, '') AS RoomTypeNames,
                ISNULL(assigned.AssignedRoomNumbers, '') AS AssignedRoomNumbers,
                ISNULL(roomTotals.RequiredRooms, b.TotalRooms) AS RequiredRooms,
                ISNULL(assigned.AssignedRooms, 0) AS AssignedRooms,
                COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
                COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
                ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
                b.ConfirmedOnUtc,
                b.CheckedInOnUtc
            FROM dbo.Bookings b
            INNER JOIN dbo.Hotels h ON h.HotelId = b.HotelId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            OUTER APPLY
            (
                SELECT TOP (1) g.FirstName, g.LastName, g.MobileNumber, g.Phone
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
                ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
            ) pg
            OUTER APPLY
            (
                SELECT SUM(COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1)) AS RequiredRooms
                FROM dbo.BookingRoomLines brl
                WHERE brl.BookingId = b.BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ) roomTotals
            OUTER APPLY
            (
                SELECT STRING_AGG(rt.RoomTypeName, ', ') AS RoomTypeNames
                FROM dbo.BookingRoomLines brl
                INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
                WHERE brl.BookingId = b.BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ) roomTypes
            OUTER APPLY
            (
                SELECT
                    COUNT(1) AS AssignedRooms,
                    STRING_AGG(r.RoomNumber, ', ') AS AssignedRoomNumbers
                FROM
                (
                    SELECT bra.RoomId
                    FROM dbo.BookingRoomAssignments bra
                    WHERE bra.BookingId = b.BookingId
                      AND bra.AssignmentStatus = 'Active'
                    UNION
                    SELECT brl.RoomId
                    FROM dbo.BookingRoomLines brl
                    WHERE brl.BookingId = b.BookingId
                      AND brl.RoomId IS NOT NULL
                      AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                ) assignedRooms
                INNER JOIN dbo.Rooms r ON r.RoomId = assignedRooms.RoomId
            ) assigned
            WHERE b.BookingId = @BookingId
              AND ISNULL(b.IsDeleted, 0) = 0
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

        return row is null ? null : MapArrival(row);
    }

    private static async Task<BookingForUpdateSqlRow?> GetBookingForUpdateAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<BookingForUpdateSqlRow>(new CommandDefinition(
            """
            SELECT
                BookingId,
                ISNULL(BookingNumber, '') AS BookingNumber,
                HotelId,
                BookingStatus,
                CheckInDate,
                CheckoutDate
            FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
            WHERE BookingId = @BookingId
              AND ISNULL(IsDeleted, 0) = 0
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<RoomLineSqlRow?> ResolveRoomLineAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid? bookingRoomLineId, Guid roomTypeId, CancellationToken cancellationToken)
    {
        var sql = bookingRoomLineId.HasValue
            ? """
              SELECT TOP (1)
                  COALESCE(Id, BookingRoomLineId) AS BookingRoomLineId,
                  ISNULL(LineNumber, 1) AS LineNumber,
                  RoomTypeId,
                  ISNULL(rt.RoomTypeName, brl.RoomTypeNameSnapshot) AS RoomTypeName,
                  RatePlanId,
                  ISNULL(rp.RatePlanName, brl.RatePlanNameSnapshot) AS RatePlanName,
                  COALESCE(NULLIF(NumberOfRooms, 0), NULLIF(Rooms, 0), 1) AS NumberOfRooms
              FROM dbo.BookingRoomLines brl WITH (UPDLOCK, HOLDLOCK)
              LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
              LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
              WHERE brl.BookingId = @BookingId
                AND COALESCE(brl.Id, brl.BookingRoomLineId) = @BookingRoomLineId
                AND brl.RoomTypeId = @RoomTypeId
                AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
              """
            : """
              SELECT TOP (1)
                  COALESCE(Id, BookingRoomLineId) AS BookingRoomLineId,
                  ISNULL(LineNumber, 1) AS LineNumber,
                  RoomTypeId,
                  ISNULL(rt.RoomTypeName, brl.RoomTypeNameSnapshot) AS RoomTypeName,
                  RatePlanId,
                  ISNULL(rp.RatePlanName, brl.RatePlanNameSnapshot) AS RatePlanName,
                  COALESCE(NULLIF(NumberOfRooms, 0), NULLIF(Rooms, 0), 1) AS NumberOfRooms
              FROM dbo.BookingRoomLines brl WITH (UPDLOCK, HOLDLOCK)
              LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
              LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
              WHERE brl.BookingId = @BookingId
                AND brl.RoomTypeId = @RoomTypeId
                AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
              ORDER BY ISNULL(LineNumber, 1)
              """;

        return await connection.QuerySingleOrDefaultAsync<RoomLineSqlRow>(new CommandDefinition(
            sql,
            new { BookingId = bookingId, BookingRoomLineId = bookingRoomLineId, RoomTypeId = roomTypeId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<bool> HasRoomDateConflictAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid roomId, DateOnly checkInDate, DateOnly checkoutDate, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT CASE WHEN EXISTS
            (
                SELECT 1
                FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.Bookings ob WITH (UPDLOCK, HOLDLOCK) ON ob.BookingId = a.BookingId
                WHERE a.RoomId = @RoomId
                  AND a.AssignmentStatus = 'Active'
                  AND ob.BookingId <> @BookingId
                  AND ISNULL(ob.IsDeleted, 0) = 0
                  AND ob.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')
                  AND ob.CheckInDate < @CheckoutDate
                  AND ob.CheckoutDate > @CheckInDate
            )
            OR EXISTS
            (
                SELECT 1
                FROM dbo.BookingRoomLines brl WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.Bookings ob WITH (UPDLOCK, HOLDLOCK) ON ob.BookingId = brl.BookingId
                WHERE brl.RoomId = @RoomId
                  AND brl.BookingId <> @BookingId
                  AND ISNULL(ob.IsDeleted, 0) = 0
                  AND ob.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')
                  AND ob.CheckInDate < @CheckoutDate
                  AND ob.CheckoutDate > @CheckInDate
            )
            THEN 1 ELSE 0 END
            """,
            new
            {
                BookingId = bookingId,
                RoomId = roomId,
                CheckInDate = checkInDate.ToDateTime(TimeOnly.MinValue),
                CheckoutDate = checkoutDate.ToDateTime(TimeOnly.MinValue)
            },
            transaction,
            cancellationToken: cancellationToken)) == 1;

    private static async Task<bool> HousekeepingRequiredAsync(IDbConnection connection, IDbTransaction? transaction, Guid hotelId, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """
            SELECT CAST(COALESCE(
                (
                    SELECT TOP (1) CAST(HousekeepingRequiredBeforeCheckIn AS bit)
                    FROM dbo.HotelOperationalSettings
                    WHERE HotelId = @HotelId
                      AND ISNULL(Status, 'Active') = 'Active'
                ),
                1
            ) AS bit)
            """,
            new { HotelId = hotelId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<int> RequiredRoomCountAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT ISNULL(SUM(COALESCE(NULLIF(NumberOfRooms, 0), NULLIF(Rooms, 0), 1)), 0)
            FROM dbo.BookingRoomLines
            WHERE BookingId = @BookingId
              AND ISNULL(LineStatus, 'Active') <> 'Cancelled'
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<RoomAssignmentResult> BuildAssignmentResultAsync(IDbConnection connection, IDbTransaction transaction, BookingForUpdateSqlRow booking, string roomNumber, CancellationToken cancellationToken)
    {
        var counts = await connection.QuerySingleAsync<AssignmentCountSqlRow>(new CommandDefinition(
            """
            SELECT
                ISNULL(required.RequiredRooms, 0) AS RequiredRooms,
                ISNULL(assigned.AssignedRooms, 0) AS AssignedRooms
            FROM
            (
                SELECT SUM(COALESCE(NULLIF(NumberOfRooms, 0), NULLIF(Rooms, 0), 1)) AS RequiredRooms
                FROM dbo.BookingRoomLines
                WHERE BookingId = @BookingId
                  AND ISNULL(LineStatus, 'Active') <> 'Cancelled'
            ) required
            CROSS JOIN
            (
                SELECT COUNT(1) AS AssignedRooms
                FROM dbo.BookingRoomAssignments
                WHERE BookingId = @BookingId
                  AND AssignmentStatus = 'Active'
            ) assigned
            """,
            new { booking.BookingId },
            transaction,
            cancellationToken: cancellationToken));

        return new RoomAssignmentResult
        {
            BookingId = booking.BookingId,
            BookingNumber = booking.BookingNumber,
            BookingStatus = booking.BookingStatus,
            RoomNumber = roomNumber,
            AssignedRooms = counts.AssignedRooms,
            RequiredRooms = counts.RequiredRooms
        };
    }

    private static async Task InsertBookingStatusHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, string? oldStatus, string newStatus, Guid actorUserId, string remarks, string sourceAction, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.BookingStatusHistories
                (BookingStatusHistoryId, Id, BookingId, FromStatus, ToStatus, OldStatus, NewStatus,
                 ChangedOnUtc, ChangedBy, Remarks, Reason, SourceAction)
            VALUES
                (NEWID(), NEWID(), @BookingId, @OldStatus, @NewStatus, @OldStatus, @NewStatus,
                 SYSUTCDATETIME(), @ActorUserId, @Remarks, @Remarks, @SourceAction)
            """,
            new
            {
                BookingId = bookingId,
                OldStatus = oldStatus,
                NewStatus = newStatus,
                ActorUserId = actorUserId,
                Remarks = remarks,
                SourceAction = sourceAction
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertRoomStatusHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid roomId, AssignableRoomSqlRow previous, Guid actorUserId, string reason, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.RoomStatusHistory
                (Id, RoomId, PreviousOccupancyStatus, NewOccupancyStatus, PreviousHousekeepingStatus, NewHousekeepingStatus,
                 PreviousMaintenanceStatus, NewMaintenanceStatus, PreviousOperationalStatus, NewOperationalStatus,
                 PreviousIsAvailableForBooking, NewIsAvailableForBooking, Reason, OverrideAllowed, CreatedBy, CreatedOnUtc, CorrelationId)
            VALUES
                (NEWID(), @RoomId, @OccupancyStatus, @OccupancyStatus, @HousekeepingStatus, @HousekeepingStatus,
                 @MaintenanceStatus, @MaintenanceStatus, @OperationalStatus, @OperationalStatus,
                 @IsAvailableForBooking, @IsAvailableForBooking, @Reason, 0, @ActorUserId, SYSUTCDATETIME(), CONVERT(nvarchar(36), NEWID()))
            """,
            new
            {
                RoomId = roomId,
                previous.OccupancyStatus,
                previous.HousekeepingStatus,
                previous.MaintenanceStatus,
                previous.OperationalStatus,
                previous.IsAvailableForBooking,
                Reason = reason,
                ActorUserId = actorUserId
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertRoomStatusHistoryForCheckInAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid actorUserId, DateTime checkedInOnUtc, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.RoomStatusHistory
                (Id, RoomId, PreviousOccupancyStatus, NewOccupancyStatus, PreviousHousekeepingStatus, NewHousekeepingStatus,
                 PreviousMaintenanceStatus, NewMaintenanceStatus, PreviousOperationalStatus, NewOperationalStatus,
                 PreviousIsAvailableForBooking, NewIsAvailableForBooking, Reason, OverrideAllowed, CreatedBy, CreatedOnUtc, CorrelationId)
            SELECT
                NEWID(), r.RoomId, NULL, 'Occupied', r.HousekeepingStatus, r.HousekeepingStatus,
                r.MaintenanceStatus, r.MaintenanceStatus, r.OperationalStatus, r.OperationalStatus,
                r.IsAvailableForBooking, r.IsAvailableForBooking, 'Guest checked in', 0, @ActorUserId, @CheckedInOnUtc, CONVERT(nvarchar(36), @BookingId)
            FROM dbo.BookingRoomAssignments bra
            INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
            WHERE bra.BookingId = @BookingId
              AND bra.AssignmentStatus = 'Active'
            """,
            new
            {
                BookingId = bookingId,
                ActorUserId = actorUserId,
                CheckedInOnUtc = checkedInOnUtc
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task MarkLegacyRoomAvailabilityBookedAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            ;WITH StayDates AS
            (
                SELECT b.CheckInDate AS StayDate, b.CheckoutDate
                FROM dbo.Bookings b
                WHERE b.BookingId = @BookingId
                UNION ALL
                SELECT DATEADD(DAY, 1, StayDate), CheckoutDate
                FROM StayDates
                WHERE DATEADD(DAY, 1, StayDate) < CheckoutDate
            )
            UPDATE ra
            SET IsBooked = 1
            FROM dbo.RoomAvailability ra
            INNER JOIN dbo.BookingRoomAssignments bra ON bra.RoomId = ra.RoomId
            INNER JOIN StayDates sd ON sd.StayDate = ra.[Date]
            WHERE bra.BookingId = @BookingId
              AND bra.AssignmentStatus = 'Active'
            OPTION (MAXRECURSION 366)
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static bool IsRoomReadyForCheckIn(AssignedRoomStatusSqlRow room, bool housekeepingRequired, bool overrideHousekeeping)
    {
        if (!room.IsAvailableForBooking) return false;
        if (!room.OperationalStatus.Equals("Active", StringComparison.OrdinalIgnoreCase)) return false;
        if (!room.MaintenanceStatus.Equals("None", StringComparison.OrdinalIgnoreCase)) return false;
        if (room.OccupancyStatus.Equals("Occupied", StringComparison.OrdinalIgnoreCase)) return false;
        if (housekeepingRequired && !overrideHousekeeping && !CleanStatuses.Contains(room.HousekeepingStatus)) return false;
        return true;
    }

    private static AssignableRoomResult MapAssignableRoom(AssignableRoomSqlRow room, bool housekeepingRequired, bool allowHousekeepingOverride)
    {
        var blockedReason = RoomBlockReason(room, housekeepingRequired, allowHousekeepingOverride);
        return new AssignableRoomResult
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
            IsEligible = blockedReason is null,
            BlockedReason = blockedReason
        };
    }

    private static string? RoomBlockReason(AssignableRoomSqlRow room, bool housekeepingRequired, bool allowHousekeepingOverride)
    {
        if (!room.IsAvailableForBooking) return "Room is not available for booking.";
        if (!room.OperationalStatus.Equals("Active", StringComparison.OrdinalIgnoreCase)) return "Room is not operationally active.";
        if (!room.MaintenanceStatus.Equals("None", StringComparison.OrdinalIgnoreCase)) return "Room is under maintenance or out of service.";
        if (room.OccupancyStatus.Equals("Occupied", StringComparison.OrdinalIgnoreCase)) return "Room is already occupied.";
        if (room.HasDateConflict) return "Room is already assigned to an overlapping booking.";
        if (housekeepingRequired && !allowHousekeepingOverride && !CleanStatuses.Contains(room.HousekeepingStatus)) return "Room housekeeping is not ready.";
        return null;
    }

    private static string RoomBlockReason(AssignedRoomStatusSqlRow room, bool housekeepingRequired)
    {
        if (!room.IsAvailableForBooking) return $"Room {room.RoomNumber} is not available for booking.";
        if (!room.OperationalStatus.Equals("Active", StringComparison.OrdinalIgnoreCase)) return $"Room {room.RoomNumber} is not operationally active.";
        if (!room.MaintenanceStatus.Equals("None", StringComparison.OrdinalIgnoreCase)) return $"Room {room.RoomNumber} is under maintenance or out of service.";
        if (room.OccupancyStatus.Equals("Occupied", StringComparison.OrdinalIgnoreCase)) return $"Room {room.RoomNumber} is already occupied.";
        if (housekeepingRequired && !CleanStatuses.Contains(room.HousekeepingStatus)) return $"Room {room.RoomNumber} housekeeping is not ready.";
        return $"Room {room.RoomNumber} is not ready for check-in.";
    }

    private static CheckInArrivalResult MapArrival(ArrivalSqlRow row) => new()
    {
        BookingId = row.BookingId,
        BookingNumber = row.BookingNumber,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        BookingStatus = row.BookingStatus,
        PaymentStatus = row.PaymentStatus,
        CheckInDate = DateOnly.FromDateTime(row.CheckInDate),
        CheckoutDate = DateOnly.FromDateTime(row.CheckoutDate),
        Nights = row.Nights,
        Adults = row.Adults,
        Children = row.Children,
        TotalRooms = row.TotalRooms,
        CustomerName = row.CustomerName,
        CustomerMobile = row.CustomerMobile,
        PrimaryGuestName = row.PrimaryGuestName,
        PrimaryGuestMobile = row.PrimaryGuestMobile,
        RoomTypeNames = row.RoomTypeNames,
        AssignedRoomNumbers = row.AssignedRoomNumbers,
        RequiredRooms = row.RequiredRooms,
        AssignedRooms = row.AssignedRooms,
        GrandTotalAmount = row.GrandTotalAmount,
        PaidAmount = row.PaidAmount,
        BalanceAmount = row.BalanceAmount,
        ConfirmedOnUtc = row.ConfirmedOnUtc,
        CheckedInOnUtc = row.CheckedInOnUtc
    };

    private static AssignedRoomResult MapAssignment(AssignedRoomSqlRow row) => new()
    {
        AssignmentId = row.AssignmentId,
        RoomId = row.RoomId,
        RoomNumber = row.RoomNumber,
        FloorName = row.FloorName,
        BuildingName = row.BuildingName,
        AssignedOnUtc = row.AssignedOnUtc
    };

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

    private sealed class ArrivalSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public string HotelName { get; set; } = string.Empty;
        public string BookingStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
        public int Nights { get; set; }
        public int Adults { get; set; }
        public int Children { get; set; }
        public int TotalRooms { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? CustomerMobile { get; set; }
        public string PrimaryGuestName { get; set; } = string.Empty;
        public string? PrimaryGuestMobile { get; set; }
        public string RoomTypeNames { get; set; } = string.Empty;
        public string AssignedRoomNumbers { get; set; } = string.Empty;
        public int RequiredRooms { get; set; }
        public int AssignedRooms { get; set; }
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public DateTime? ConfirmedOnUtc { get; set; }
        public DateTime? CheckedInOnUtc { get; set; }
    }

    private sealed class BookingForUpdateSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
    }

    private sealed class RoomLineSqlRow
    {
        public Guid BookingRoomLineId { get; set; }
        public int LineNumber { get; set; }
        public Guid RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public Guid RatePlanId { get; set; }
        public string RatePlanName { get; set; } = string.Empty;
        public int NumberOfRooms { get; set; }
    }

    private sealed class AssignedRoomSqlRow
    {
        public Guid AssignmentId { get; set; }
        public Guid BookingRoomLineId { get; set; }
        public Guid RoomId { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public string? FloorName { get; set; }
        public string? BuildingName { get; set; }
        public DateTime AssignedOnUtc { get; set; }
    }

    private sealed class AssignableRoomSqlRow
    {
        public Guid RoomId { get; set; }
        public Guid RoomTypeId { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public string RoomTypeName { get; set; } = string.Empty;
        public string? FloorName { get; set; }
        public string? BuildingName { get; set; }
        public string OccupancyStatus { get; set; } = "Vacant";
        public string HousekeepingStatus { get; set; } = "Clean";
        public string MaintenanceStatus { get; set; } = "None";
        public string OperationalStatus { get; set; } = "Active";
        public bool IsAvailableForBooking { get; set; }
        public bool HasDateConflict { get; set; }
    }

    private sealed class AssignedRoomStatusSqlRow
    {
        public Guid RoomId { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public string OccupancyStatus { get; set; } = "Vacant";
        public string HousekeepingStatus { get; set; } = "Clean";
        public string MaintenanceStatus { get; set; } = "None";
        public string OperationalStatus { get; set; } = "Active";
        public bool IsAvailableForBooking { get; set; }
    }

    private sealed class AssignmentCountSqlRow
    {
        public int RequiredRooms { get; set; }
        public int AssignedRooms { get; set; }
    }
}
