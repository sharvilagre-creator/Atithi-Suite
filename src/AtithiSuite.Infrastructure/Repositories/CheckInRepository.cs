using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class CheckInRepository : ICheckInRepository
{
    private const string ActiveAssignmentStatusSql = "'Active','Assigned','CheckedIn'";
    private const string PreCheckInAssignmentStatusSql = "'Active','Assigned'";

    private static readonly HashSet<string> CleanStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Clean",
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
                c.Email AS CustomerEmail,
                LTRIM(RTRIM(CONCAT(ISNULL(pg.FirstName, ''), ' ', ISNULL(pg.LastName, '')))) AS PrimaryGuestName,
                COALESCE(pg.MobileNumber, pg.Phone) AS PrimaryGuestMobile,
                pg.Email AS PrimaryGuestEmail,
                ISNULL(roomTypes.RoomTypeNames, '') AS RoomTypeNames,
                ISNULL(assigned.AssignedRoomNumbers, '') AS AssignedRoomNumbers,
                ISNULL(roomTotals.RequiredRooms, b.TotalRooms) AS RequiredRooms,
                ISNULL(assigned.AssignedRooms, 0) AS AssignedRooms,
                COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
                COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
                ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
                CASE
                    WHEN ISNULL(documentStatus.VerifiedDocuments, 0) > 0 THEN 'Verified'
                    WHEN ISNULL(documentStatus.TotalDocuments, 0) > 0 THEN 'Uploaded'
                    ELSE 'Missing'
                END AS IdProofStatus,
                CASE
                    WHEN ISNULL(assigned.AssignedRooms, 0) >= ISNULL(roomTotals.RequiredRooms, b.TotalRooms)
                         AND ISNULL(roomTotals.RequiredRooms, b.TotalRooms) > 0 THEN 'Assigned'
                    ELSE 'NotAssigned'
                END AS RoomAssignmentStatus,
                CONVERT(varchar(5), b.ExpectedArrivalTime, 108) AS ExpectedArrivalTime,
                CONVERT(varchar(5), ops.DefaultCheckInTime, 108) AS DefaultCheckInTimeLocal,
                b.RowVersion,
                b.ConfirmedOnUtc,
                b.CheckedInOnUtc
            FROM dbo.Bookings b
            INNER JOIN dbo.Hotels h ON h.HotelId = b.HotelId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            OUTER APPLY
            (
                SELECT TOP (1) g.FirstName, g.LastName, g.MobileNumber, g.Phone, g.Email
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
                ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
            ) pg
            OUTER APPLY
            (
                SELECT TOP (1) DefaultCheckInTime
                FROM dbo.HotelOperationalSettings
                WHERE HotelId = b.HotelId
                  AND ISNULL(Status, 'Active') = 'Active'
                ORDER BY CreatedOnUtc DESC
            ) ops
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
                      AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn')
                    UNION
                    SELECT brl.RoomId
                    FROM dbo.BookingRoomLines brl
                    WHERE brl.BookingId = b.BookingId
                      AND brl.RoomId IS NOT NULL
                      AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                ) assignedRooms
                INNER JOIN dbo.Rooms r ON r.RoomId = assignedRooms.RoomId
            ) assigned
            OUTER APPLY
            (
                SELECT
                    COUNT(1) AS TotalDocuments,
                    SUM(CASE WHEN ISNULL(gd.IsVerified, 0) = 1 THEN 1 ELSE 0 END) AS VerifiedDocuments
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.GuestDocuments gd ON gd.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
                  AND ISNULL(gd.IsDeleted, 0) = 0
                  AND ISNULL(gd.Status, 'Active') = 'Active'
            ) documentStatus
            WHERE {string.Join(" AND ", where)}
            ORDER BY b.CheckInDate, ISNULL(b.ExpectedArrivalTime, '23:59:59'), b.BookingNumber
            """;

        var rows = await connection.QueryAsync<ArrivalSqlRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.Select(MapArrival).ToList();
    }

    public async Task<ArrivalListResult> GetHotelArrivalsAsync(HotelArrivalsQuery query, CancellationToken cancellationToken = default)
    {
        var rows = (await GetArrivalsAsync(new CheckInQuery
        {
            HotelId = query.HotelId,
            Date = query.ArrivalDate,
            Status = query.BookingStatus?.Equals("All", StringComparison.OrdinalIgnoreCase) == true ? null : query.BookingStatus,
            Search = query.Search
        }, cancellationToken)).ToList();

        if (!string.IsNullOrWhiteSpace(query.PaymentStatus) && !query.PaymentStatus.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            rows = rows.Where(x => x.PaymentStatus.Equals(query.PaymentStatus, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(query.RoomAssigned) && !query.RoomAssigned.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            rows = rows.Where(x => x.RoomAssignmentStatus.Equals(query.RoomAssigned, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var total = rows.Count;
        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = query.PageSize is < 1 or > 200 ? 50 : query.PageSize;

        return new ArrivalListResult
        {
            HotelId = query.HotelId,
            ArrivalDate = query.ArrivalDate,
            Summary = new ArrivalSummaryResult
            {
                Arrivals = total,
                RoomAssigned = rows.Count(x => x.AssignedRooms >= x.RequiredRooms && x.RequiredRooms > 0),
                PendingAssignment = rows.Count(x => x.AssignedRooms < x.RequiredRooms),
                PendingPayment = rows.Count(x => x.BalanceAmount > 0)
            },
            Items = rows.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = total
        };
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
                bra.AssignedOnUtc,
                bra.AssignmentStatus
            FROM dbo.BookingRoomAssignments bra
            INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            LEFT JOIN dbo.Buildings bu ON bu.Id = r.BuildingId
            WHERE bra.BookingId = @BookingId
              AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn')
            UNION ALL
            SELECT
                NEWID() AS AssignmentId,
                COALESCE(brl.Id, brl.BookingRoomLineId) AS BookingRoomLineId,
                brl.RoomId,
                r.RoomNumber,
                f.FloorName,
                bu.BuildingName,
                ISNULL(brl.ModifiedOnUtc, brl.CreatedOnUtc) AS AssignedOnUtc,
                'Assigned' AS AssignmentStatus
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
                    AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn')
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
                      AND a.AssignmentStatus IN ('Active','Assigned','CheckedIn')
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
                OR EXISTS
                (
                    SELECT 1
                    FROM dbo.RoomMaintenanceBlocks rb
                    WHERE rb.RoomId = r.RoomId
                      AND rb.BlockStatus = 'Active'
                      AND rb.FromDate < @CheckoutDate
                      AND rb.ToDate > @CheckInDate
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

    public async Task<IReadOnlyList<AssignableRoomResult>> GetAvailableRoomsAsync(AvailableRoomsQuery query, CancellationToken cancellationToken = default)
    {
        var options = await GetRoomAssignmentOptionsAsync(query.BookingId, cancellationToken);
        if (options is null)
        {
            return Array.Empty<AssignableRoomResult>();
        }

        var rooms = options.Rooms.AsEnumerable();
        if (query.RoomTypeId.HasValue)
        {
            rooms = rooms.Where(x => x.RoomTypeId == query.RoomTypeId.Value);
        }

        return rooms.ToList();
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

    public async Task<bool> ReleaseRoomAssignmentAsync(ReleaseRoomAssignmentCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var assignmentRowVersionSelect = await ColumnExistsAsync(connection, transaction, "BookingRoomAssignments", "RowVersion", cancellationToken)
                ? "RowVersion"
                : "CAST(0x AS varbinary(8)) AS RowVersion";

            var assignment = await connection.QuerySingleOrDefaultAsync<AssignmentReleaseSqlRow>(new CommandDefinition(
                $"""
                SELECT
                    Id,
                    BookingId,
                    BookingRoomLineId,
                    RoomId,
                    AssignmentStatus,
                    {assignmentRowVersionSelect}
                FROM dbo.BookingRoomAssignments WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @AssignmentId
                  AND AssignmentStatus IN ({PreCheckInAssignmentStatusSql})
                """,
                new { command.AssignmentId },
                transaction,
                cancellationToken: cancellationToken));

            if (assignment is null)
            {
                transaction.Rollback();
                return false;
            }

            if (command.AssignmentRowVersion is not null &&
                assignment.RowVersion is { Length: > 0 } &&
                !assignment.RowVersion.SequenceEqual(command.AssignmentRowVersion))
            {
                throw new CheckInRepositoryException("Room assignment was updated by another user.", isConflict: true);
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.BookingRoomAssignments
                SET AssignmentStatus = 'Released',
                    ReleasedOnUtc = SYSUTCDATETIME(),
                    ReleasedBy = @ActorUserId,
                    ReleaseReason = @Reason,
                    Remarks = COALESCE(@Remarks, Remarks),
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @AssignmentId
                """,
                new
                {
                    command.AssignmentId,
                    command.ActorUserId,
                    command.Reason,
                    command.Remarks
                },
                transaction,
                cancellationToken: cancellationToken));

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.BookingRoomLines
                SET RoomId = NULL,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE COALESCE(Id, BookingRoomLineId) = @BookingRoomLineId
                  AND RoomId = @RoomId
                """,
                new
                {
                    assignment.BookingRoomLineId,
                    assignment.RoomId,
                    command.ActorUserId
                },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return true;
        }
        catch (SqlException ex)
        {
            RollbackQuietly(transaction);
            throw new CheckInRepositoryException("Room assignment could not be released.", innerException: ex);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<CheckInReadinessResult?> GetCheckInReadinessAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var booking = await GetArrivalByIdAsync(connection, null, bookingId, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        var issues = new List<CheckInReadinessIssueResult>();
        var warnings = new List<CheckInReadinessIssueResult>();
        var checklist = new List<CheckInChecklistItemResult>();

        AddChecklist(checklist, "BOOKING_CONFIRMED", "Booking is confirmed", booking.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase));
        if (!booking.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(Issue("BOOKING_STATUS_INVALID", "Only confirmed bookings can be checked in."));
        }

        var hasGuest = !string.IsNullOrWhiteSpace(booking.PrimaryGuestName);
        AddChecklist(checklist, "GUEST_DETAILS", "Guest details completed", hasGuest);
        if (!hasGuest) issues.Add(Issue("PRIMARY_GUEST_MISSING", "Primary guest is missing."));

        var idVerified = booking.IdProofStatus is "Verified" or "NotRequired";
        AddChecklist(checklist, "ID_PROOF", "ID proof verified", idVerified);
        if (!idVerified)
        {
            issues.Add(Issue("ID_PROOF_NOT_VERIFIED", "Primary guest ID proof is not verified.", canOverride: true, requiredPermission: "booking.checkin.override-id-proof"));
        }

        var roomsAssigned = booking.RequiredRooms > 0 && booking.AssignedRooms >= booking.RequiredRooms;
        AddChecklist(checklist, "ROOM_ASSIGNED", "Room assigned", roomsAssigned);
        if (!roomsAssigned) issues.Add(Issue("ROOM_NOT_ASSIGNED", "Assign all required rooms before check-in."));

        AddChecklist(checklist, "PAYMENT", "Payment verified", booking.BalanceAmount <= 0, booking.BalanceAmount > 0 ? "Balance amount is pending." : null, warning: booking.BalanceAmount > 0);
        if (booking.BalanceAmount > 0)
        {
            warnings.Add(Issue("BALANCE_PENDING", "Balance amount is pending.", severity: "Warning", canOverride: true, requiredPermission: "booking.checkin.with-balance"));
        }

        return new CheckInReadinessResult
        {
            BookingId = booking.BookingId,
            BookingNumber = booking.BookingNumber,
            RowVersion = booking.RowVersion,
            CanCheckIn = issues.Count == 0,
            Issues = issues,
            Warnings = warnings,
            Checklist = checklist
        };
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

            if (command.BookingRowVersion is not null && !booking.RowVersion.SequenceEqual(command.BookingRowVersion))
            {
                transaction.Rollback();
                throw new CheckInRepositoryException("Booking was changed by another user. Refresh and try again.", isConflict: true);
            }

            if (booking.PrimaryGuestId is null || booking.PrimaryGuestId == Guid.Empty)
            {
                transaction.Rollback();
                throw new CheckInRepositoryException("Primary guest is required before check-in.", isConflict: true);
            }

            if (booking.BalanceAmount > 0 && !command.BalanceAllowed)
            {
                transaction.Rollback();
                throw new CheckInRepositoryException("Balance amount is pending. Collect payment or allow check-in with balance.", isConflict: true);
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
                  AND bra.AssignmentStatus IN ('Active','Assigned')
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
                UPDATE dbo.BookingRoomAssignments
                SET AssignmentStatus = 'CheckedIn',
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = @CheckedInOnUtc
                WHERE BookingId = @BookingId
                  AND AssignmentStatus IN ('Active','Assigned')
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
                  AND bra.AssignmentStatus = 'CheckedIn'
                """,
                new
                {
                    command.BookingId,
                    command.ActorUserId,
                    CheckedInOnUtc = checkedInOnUtc
                },
                transaction,
                cancellationToken: cancellationToken));

            if (await TableExistsAsync(connection, transaction, "CheckInRecords", cancellationToken))
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.CheckInRecords
                        (Id, BookingId, HotelId, PrimaryGuestId, ActualCheckInOnUtc, CheckedInBy,
                         IdentityVerified, PaymentVerified, BalanceAllowed, BalanceAllowedBy, BalanceAllowedReason,
                         VehicleNumber, GuestSignatureUrl, Remarks, Status, CreatedBy, CreatedOnUtc)
                    VALUES
                        (NEWID(), @BookingId, @HotelId, @PrimaryGuestId, @CheckedInOnUtc, @ActorUserId,
                         @IdentityVerified, @PaymentVerified, @BalanceAllowed, @BalanceAllowedBy, @BalanceAllowedReason,
                         @VehicleNumber, @GuestSignatureUrl, @Remarks, 'Active', @ActorUserId, @CheckedInOnUtc)
                    """,
                    new
                    {
                        command.BookingId,
                        booking.HotelId,
                        PrimaryGuestId = booking.PrimaryGuestId.Value,
                        command.ActorUserId,
                        CheckedInOnUtc = checkedInOnUtc,
                        IdentityVerified = command.IdentityVerified || command.GuestDocumentsVerified,
                        command.PaymentVerified,
                        command.BalanceAllowed,
                        BalanceAllowedBy = command.BalanceAllowed ? command.ActorUserId : (Guid?)null,
                        command.BalanceAllowedReason,
                        command.VehicleNumber,
                        command.GuestSignatureUrl,
                        command.Remarks
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            await MarkLegacyRoomAvailabilityBookedAsync(connection, transaction, command.BookingId, cancellationToken);
            await InsertBookingStatusHistoryAsync(connection, transaction, command.BookingId, booking.BookingStatus, "CheckedIn", command.ActorUserId, command.Remarks ?? "Guest checked in", "CheckIn", cancellationToken);
            await InsertRoomStatusHistoryForCheckInAsync(connection, transaction, command.BookingId, command.ActorUserId, checkedInOnUtc, cancellationToken);

            var rowVersion = await connection.ExecuteScalarAsync<byte[]>(new CommandDefinition(
                """
                SELECT RowVersion
                FROM dbo.Bookings
                WHERE BookingId = @BookingId
                """,
                new { command.BookingId },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();

            return new CheckInResult
            {
                BookingId = booking.BookingId,
                BookingNumber = booking.BookingNumber,
                BookingStatus = "CheckedIn",
                CheckedInOnUtc = checkedInOnUtc,
                AssignedRoomNumbers = string.Join(", ", assignedRooms.Select(x => x.RoomNumber)),
                RowVersion = rowVersion
            };
        }
        catch (CheckInRepositoryException)
        {
            RollbackQuietly(transaction);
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

    public async Task<InHouseGuestsResult> GetInHouseGuestsAsync(InHouseGuestsQueryCore query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = new DynamicParameters();
        parameters.Add("@HotelId", query.HotelId);
        parameters.Add("@Date", query.Date.ToDateTime(TimeOnly.MinValue));
        parameters.Add("@Offset", (Math.Max(1, query.PageNumber) - 1) * (query.PageSize is < 1 or > 200 ? 50 : query.PageSize));
        parameters.Add("@PageSize", query.PageSize is < 1 or > 200 ? 50 : query.PageSize);

        var where = new List<string>
        {
            "b.HotelId = @HotelId",
            "ISNULL(b.IsDeleted, 0) = 0",
            "b.BookingStatus = 'CheckedIn'",
            "b.CheckInDate <= @Date",
            "b.CheckoutDate > @Date"
        };

        if (query.RoomTypeId.HasValue)
        {
            where.Add("EXISTS (SELECT 1 FROM dbo.BookingRoomLines brl WHERE brl.BookingId = b.BookingId AND brl.RoomTypeId = @RoomTypeId)");
            parameters.Add("@RoomTypeId", query.RoomTypeId.Value);
        }

        if (query.FloorId.HasValue)
        {
            where.Add("EXISTS (SELECT 1 FROM dbo.BookingRoomAssignments bra INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId WHERE bra.BookingId = b.BookingId AND r.FloorId = @FloorId)");
            parameters.Add("@FloorId", query.FloorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.PaymentStatus))
        {
            where.Add("ISNULL(b.PaymentStatus, 'Unpaid') = @PaymentStatus");
            parameters.Add("@PaymentStatus", query.PaymentStatus);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            where.Add("""
                (
                    b.BookingNumber LIKE @Search
                    OR pg.FirstName LIKE @Search
                    OR pg.LastName LIKE @Search
                    OR pg.MobileNumber LIKE @Search
                    OR pg.Phone LIKE @Search
                )
                """);
            parameters.Add("@Search", $"%{query.Search.Trim()}%");
        }

        var whereSql = string.Join(" AND ", where);
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            $"""
            SELECT COUNT(1)
            FROM dbo.Bookings b
            OUTER APPLY
            (
                SELECT TOP (1) g.FirstName, g.LastName, g.MobileNumber, g.Phone
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
                ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
            ) pg
            WHERE {whereSql}
            """,
            parameters,
            cancellationToken: cancellationToken));

        var rows = (await connection.QueryAsync<InHouseGuestSqlRow>(new CommandDefinition(
            $"""
            SELECT
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                LTRIM(RTRIM(CONCAT(ISNULL(pg.FirstName, ''), ' ', ISNULL(pg.LastName, '')))) AS GuestName,
                COALESCE(pg.MobileNumber, pg.Phone) AS MobileNumber,
                ISNULL(rooms.RoomNumbers, '') AS RoomNumbers,
                ISNULL(roomTypes.RoomTypeNames, '') AS RoomTypeNames,
                ISNULL(rooms.FloorNames, '') AS FloorNames,
                COALESCE(b.CheckedInOnUtc, rooms.FirstAssignedOnUtc) AS ActualCheckInOnUtc,
                b.CheckInDate,
                b.CheckoutDate,
                DATEDIFF(DAY, b.CheckInDate, b.CheckoutDate) AS Nights,
                ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                ISNULL(b.BalanceAmount, 0) AS BalanceAmount
            FROM dbo.Bookings b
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
                SELECT STRING_AGG(r.RoomNumber, ', ') AS RoomNumbers,
                       STRING_AGG(ISNULL(f.FloorName, ''), ', ') AS FloorNames,
                       MIN(bra.AssignedOnUtc) AS FirstAssignedOnUtc
                FROM dbo.BookingRoomAssignments bra
                INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
                LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
                WHERE bra.BookingId = b.BookingId
                  AND bra.AssignmentStatus IN ({ActiveAssignmentStatusSql})
            ) rooms
            OUTER APPLY
            (
                SELECT STRING_AGG(rt.RoomTypeName, ', ') AS RoomTypeNames
                FROM dbo.BookingRoomLines brl
                INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
                WHERE brl.BookingId = b.BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ) roomTypes
            WHERE {whereSql}
            ORDER BY rooms.RoomNumbers, b.BookingNumber
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            """,
            parameters,
            cancellationToken: cancellationToken))).ToList();

        return new InHouseGuestsResult
        {
            HotelId = query.HotelId,
            Date = query.Date,
            Items = rows.Select(row => new InHouseGuestResult
            {
                BookingId = row.BookingId,
                BookingNumber = row.BookingNumber,
                GuestName = string.IsNullOrWhiteSpace(row.GuestName) ? "Guest" : row.GuestName,
                MobileNumber = row.MobileNumber,
                RoomNumbers = row.RoomNumbers,
                RoomTypeNames = row.RoomTypeNames,
                FloorNames = row.FloorNames,
                ActualCheckInOnUtc = row.ActualCheckInOnUtc,
                CheckInDate = DateOnly.FromDateTime(row.CheckInDate),
                CheckoutDate = DateOnly.FromDateTime(row.CheckoutDate),
                Nights = row.Nights,
                PaymentStatus = row.PaymentStatus,
                BalanceAmount = row.BalanceAmount
            }).ToList(),
            TotalCount = total
        };
    }

    public async Task<RegistrationCardResult?> GetRegistrationCardAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var row = await connection.QuerySingleOrDefaultAsync<RegistrationCardSqlRow>(new CommandDefinition(
            $"""
            SELECT
                ISNULL(h.HotelName, '') AS HotelName,
                LTRIM(RTRIM(CONCAT(ISNULL(ha.AddressLine1, ''), ' ', ISNULL(ha.AddressLine2, ''), ' ', ISNULL(ha.City, ''), ' ', ISNULL(ha.State, ''), ' ', ISNULL(ha.PostalCode, '')))) AS HotelAddress,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                LTRIM(RTRIM(CONCAT(ISNULL(pg.FirstName, ''), ' ', ISNULL(pg.LastName, '')))) AS GuestName,
                COALESCE(pg.MobileNumber, pg.Phone) AS MobileNumber,
                pg.Email,
                dt.DocumentTypeName AS DocumentType,
                gd.DocumentNumber,
                ISNULL(rooms.RoomNumbers, '') AS RoomNumbers,
                ISNULL(roomTypes.RoomTypeNames, '') AS RoomTypeNames,
                COALESCE(b.CheckedInOnUtc, rooms.FirstAssignedOnUtc) AS ActualCheckInOnUtc,
                b.CheckoutDate,
                ISNULL(b.Adults, 0) AS Adults,
                ISNULL(b.Children, 0) AS Children,
                COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
                COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
                ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
                ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                ISNULL(b.CurrencyCode, 'INR') AS CurrencyCode,
                ISNULL(policy.TermsAndConditions, 'Standard hotel registration terms apply.') AS TermsAndConditions,
                b.BookingStatus
            FROM dbo.Bookings b
            INNER JOIN dbo.Hotels h ON h.HotelId = b.HotelId
            OUTER APPLY
            (
                SELECT TOP (1) AddressLine1, AddressLine2, City, State, PostalCode
                FROM dbo.HotelAddresses
                WHERE HotelId = b.HotelId
                  AND ISNULL(IsDeleted, 0) = 0
                  AND ISNULL(Status, 'Active') = 'Active'
                ORDER BY IsPrimary DESC, CreatedOnUtc DESC
            ) ha
            OUTER APPLY
            (
                SELECT TOP (1) g.GuestId, g.FirstName, g.LastName, g.MobileNumber, g.Phone, g.Email
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
                ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
            ) pg
            OUTER APPLY
            (
                SELECT TOP (1) DocumentTypeId, DocumentNumber
                FROM dbo.GuestDocuments
                WHERE GuestId = pg.GuestId
                  AND ISNULL(IsDeleted, 0) = 0
                  AND Status = 'Active'
                ORDER BY IsVerified DESC, CreatedOnUtc DESC
            ) gd
            LEFT JOIN dbo.DocumentTypes dt ON dt.Id = gd.DocumentTypeId
            OUTER APPLY
            (
                SELECT STRING_AGG(r.RoomNumber, ', ') AS RoomNumbers,
                       MIN(bra.AssignedOnUtc) AS FirstAssignedOnUtc
                FROM dbo.BookingRoomAssignments bra
                INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
                WHERE bra.BookingId = b.BookingId
                  AND bra.AssignmentStatus IN ({ActiveAssignmentStatusSql})
            ) rooms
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
                SELECT TOP (1) TermsAndConditions
                FROM dbo.HotelBookingPolicySettings
                WHERE HotelId = b.HotelId
                  AND ISNULL(Status, 'Active') = 'Active'
            ) policy
            WHERE b.BookingId = @BookingId
              AND ISNULL(b.IsDeleted, 0) = 0
            """,
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));

        if (row is null)
        {
            return null;
        }

        if (!row.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase))
        {
            throw new CheckInRepositoryException("Registration card is available after check-in.", isConflict: true);
        }

        return new RegistrationCardResult
        {
            HotelName = row.HotelName,
            HotelAddress = row.HotelAddress,
            BookingNumber = row.BookingNumber,
            GuestName = string.IsNullOrWhiteSpace(row.GuestName) ? "Guest" : row.GuestName,
            MobileNumber = row.MobileNumber,
            Email = row.Email,
            DocumentType = row.DocumentType,
            DocumentNumber = row.DocumentNumber,
            RoomNumbers = row.RoomNumbers,
            RoomTypeNames = row.RoomTypeNames,
            ActualCheckInOnUtc = row.ActualCheckInOnUtc,
            CheckoutDate = DateOnly.FromDateTime(row.CheckoutDate),
            Adults = row.Adults,
            Children = row.Children,
            GrandTotalAmount = row.GrandTotalAmount,
            PaidAmount = row.PaidAmount,
            BalanceAmount = row.BalanceAmount,
            PaymentStatus = row.PaymentStatus,
            CurrencyCode = row.CurrencyCode,
            TermsAndConditions = row.TermsAndConditions
        };
    }

    private async Task<RoomAssignmentResult?> AssignRoomCoreAsync(IDbConnection connection, IDbTransaction transaction, RoomAssignmentCommand command, CancellationToken cancellationToken)
    {
        var booking = await GetBookingForUpdateAsync(connection, transaction, command.BookingId, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        if (command.BookingRowVersion is not null &&
            booking.RowVersion.Length > 0 &&
            !booking.RowVersion.SequenceEqual(command.BookingRowVersion))
        {
            throw new CheckInRepositoryException("Booking was updated by another user.", isConflict: true);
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
              AND AssignmentStatus IN ('Active','Assigned')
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
                  AND AssignmentStatus IN ('Active','Assigned')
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
                 GuestId, AssignedFromDate, AssignedToDate, AssignedOnUtc, AssignedBy, Remarks, CreatedBy, CreatedOnUtc)
            VALUES
                (NEWID(), @BookingId, @BookingRoomLineId, @HotelId, @RoomId, 'Assigned',
                 @GuestId, @AssignedFromDate, @AssignedToDate, SYSUTCDATETIME(), @ActorUserId, @Remarks, @ActorUserId, SYSUTCDATETIME())
            """,
            new
            {
                command.BookingId,
                line.BookingRoomLineId,
                booking.HotelId,
                command.RoomId,
                command.GuestId,
                AssignedFromDate = (command.AssignedFromDate ?? DateOnly.FromDateTime(booking.CheckInDate)).ToDateTime(TimeOnly.MinValue),
                AssignedToDate = (command.AssignedToDate ?? DateOnly.FromDateTime(booking.CheckoutDate)).ToDateTime(TimeOnly.MinValue),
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
                c.Email AS CustomerEmail,
                LTRIM(RTRIM(CONCAT(ISNULL(pg.FirstName, ''), ' ', ISNULL(pg.LastName, '')))) AS PrimaryGuestName,
                COALESCE(pg.MobileNumber, pg.Phone) AS PrimaryGuestMobile,
                pg.Email AS PrimaryGuestEmail,
                ISNULL(roomTypes.RoomTypeNames, '') AS RoomTypeNames,
                ISNULL(assigned.AssignedRoomNumbers, '') AS AssignedRoomNumbers,
                ISNULL(roomTotals.RequiredRooms, b.TotalRooms) AS RequiredRooms,
                ISNULL(assigned.AssignedRooms, 0) AS AssignedRooms,
                COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
                COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
                ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
                CASE
                    WHEN ISNULL(documentStatus.VerifiedDocuments, 0) > 0 THEN 'Verified'
                    WHEN ISNULL(documentStatus.TotalDocuments, 0) > 0 THEN 'Uploaded'
                    ELSE 'Missing'
                END AS IdProofStatus,
                CASE
                    WHEN ISNULL(assigned.AssignedRooms, 0) >= ISNULL(roomTotals.RequiredRooms, b.TotalRooms)
                         AND ISNULL(roomTotals.RequiredRooms, b.TotalRooms) > 0 THEN 'Assigned'
                    ELSE 'NotAssigned'
                END AS RoomAssignmentStatus,
                CONVERT(varchar(5), b.ExpectedArrivalTime, 108) AS ExpectedArrivalTime,
                CONVERT(varchar(5), ops.DefaultCheckInTime, 108) AS DefaultCheckInTimeLocal,
                b.RowVersion,
                b.ConfirmedOnUtc,
                b.CheckedInOnUtc
            FROM dbo.Bookings b
            INNER JOIN dbo.Hotels h ON h.HotelId = b.HotelId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            OUTER APPLY
            (
                SELECT TOP (1) g.FirstName, g.LastName, g.MobileNumber, g.Phone, g.Email
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
                ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
            ) pg
            OUTER APPLY
            (
                SELECT TOP (1) DefaultCheckInTime
                FROM dbo.HotelOperationalSettings
                WHERE HotelId = b.HotelId
                  AND ISNULL(Status, 'Active') = 'Active'
                ORDER BY CreatedOnUtc DESC
            ) ops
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
                      AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn')
                    UNION
                    SELECT brl.RoomId
                    FROM dbo.BookingRoomLines brl
                    WHERE brl.BookingId = b.BookingId
                      AND brl.RoomId IS NOT NULL
                      AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                ) assignedRooms
                INNER JOIN dbo.Rooms r ON r.RoomId = assignedRooms.RoomId
            ) assigned
            OUTER APPLY
            (
                SELECT
                    COUNT(1) AS TotalDocuments,
                    SUM(CASE WHEN ISNULL(gd.IsVerified, 0) = 1 THEN 1 ELSE 0 END) AS VerifiedDocuments
                FROM dbo.BookingGuests bg
                INNER JOIN dbo.GuestDocuments gd ON gd.GuestId = bg.GuestId
                WHERE bg.BookingId = b.BookingId
                  AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
                  AND ISNULL(gd.IsDeleted, 0) = 0
                  AND ISNULL(gd.Status, 'Active') = 'Active'
            ) documentStatus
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
                CheckoutDate,
                ISNULL(BalanceAmount, 0) AS BalanceAmount,
                RowVersion,
                (
                    SELECT TOP (1) bg.GuestId
                    FROM dbo.BookingGuests bg
                    WHERE bg.BookingId = b.BookingId
                      AND ISNULL(bg.Status, 'Active') <> 'Cancelled'
                      AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
                    ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
                ) AS PrimaryGuestId
            FROM dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
            WHERE b.BookingId = @BookingId
              AND ISNULL(b.IsDeleted, 0) = 0
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<RoomLineSqlRow?> ResolveRoomLineAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid? bookingRoomLineId, Guid roomTypeId, CancellationToken cancellationToken)
    {
        var sql = bookingRoomLineId.HasValue
            ? """
              SELECT TOP (1)
                  COALESCE(brl.Id, brl.BookingRoomLineId) AS BookingRoomLineId,
                  ISNULL(brl.LineNumber, 1) AS LineNumber,
                  brl.RoomTypeId,
                  ISNULL(rt.RoomTypeName, brl.RoomTypeNameSnapshot) AS RoomTypeName,
                  brl.RatePlanId,
                  ISNULL(rp.RatePlanName, brl.RatePlanNameSnapshot) AS RatePlanName,
                  COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1) AS NumberOfRooms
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
                  COALESCE(brl.Id, brl.BookingRoomLineId) AS BookingRoomLineId,
                  ISNULL(brl.LineNumber, 1) AS LineNumber,
                  brl.RoomTypeId,
                  ISNULL(rt.RoomTypeName, brl.RoomTypeNameSnapshot) AS RoomTypeName,
                  brl.RatePlanId,
                  ISNULL(rp.RatePlanName, brl.RatePlanNameSnapshot) AS RatePlanName,
                  COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1) AS NumberOfRooms
              FROM dbo.BookingRoomLines brl WITH (UPDLOCK, HOLDLOCK)
              LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
              LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
              WHERE brl.BookingId = @BookingId
                AND brl.RoomTypeId = @RoomTypeId
                AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
              ORDER BY ISNULL(brl.LineNumber, 1)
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
                  AND a.AssignmentStatus IN ('Active','Assigned','CheckedIn')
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
            OR EXISTS
            (
                SELECT 1
                FROM dbo.RoomMaintenanceBlocks rb WITH (UPDLOCK, HOLDLOCK)
                WHERE rb.RoomId = @RoomId
                  AND rb.BlockStatus = 'Active'
                  AND rb.FromDate < @CheckoutDate
                  AND rb.ToDate > @CheckInDate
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

    private static async Task<bool> TableExistsAsync(IDbConnection connection, IDbTransaction? transaction, string tableName, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT CASE WHEN OBJECT_ID(CONCAT(N'dbo.', @TableName), N'U') IS NULL THEN 0 ELSE 1 END
            """,
            new { TableName = tableName },
            transaction,
            cancellationToken: cancellationToken)) == 1;

    private static async Task<bool> ColumnExistsAsync(IDbConnection connection, IDbTransaction? transaction, string tableName, string columnName, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT CASE WHEN COL_LENGTH(CONCAT(N'dbo.', @TableName), @ColumnName) IS NULL THEN 0 ELSE 1 END
            """,
            new { TableName = tableName, ColumnName = columnName },
            transaction,
            cancellationToken: cancellationToken)) == 1;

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
        var assignmentRowVersionSelect = await ColumnExistsAsync(connection, transaction, "BookingRoomAssignments", "RowVersion", cancellationToken)
            ? "bra.RowVersion"
            : "CAST(0x AS varbinary(8)) AS RowVersion";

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
                  AND AssignmentStatus IN ('Active','Assigned','CheckedIn')
            ) assigned
            """,
            new { booking.BookingId },
            transaction,
            cancellationToken: cancellationToken));

        var identity = await connection.QuerySingleOrDefaultAsync<AssignmentIdentitySqlRow>(new CommandDefinition(
            $"""
            SELECT TOP (1)
                bra.Id AS AssignmentId,
                bra.AssignmentStatus,
                {assignmentRowVersionSelect}
            FROM dbo.BookingRoomAssignments bra
            INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
            WHERE bra.BookingId = @BookingId
              AND r.RoomNumber = @RoomNumber
              AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn')
            ORDER BY bra.AssignedOnUtc DESC
            """,
            new { booking.BookingId, RoomNumber = roomNumber },
            transaction,
            cancellationToken: cancellationToken));

        return new RoomAssignmentResult
        {
            BookingId = booking.BookingId,
            BookingNumber = booking.BookingNumber,
            BookingStatus = booking.BookingStatus,
            AssignmentId = identity?.AssignmentId,
            RoomNumber = roomNumber,
            AssignmentStatus = identity?.AssignmentStatus ?? "Assigned",
            AssignedRooms = counts.AssignedRooms,
            RequiredRooms = counts.RequiredRooms,
            RowVersion = identity?.RowVersion ?? booking.RowVersion
        };
    }

    private static async Task InsertBookingStatusHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, string? oldStatus, string newStatus, Guid actorUserId, string remarks, string sourceAction, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.BookingStatusHistories
                (BookingStatusHistoryId, Id, BookingId, FromStatus, ToStatus, ChangedOnUtc, ChangedBy, Remarks, Reason, SourceAction)
            VALUES
                (NEWID(), NEWID(), @BookingId, @FromStatus, @ToStatus, SYSUTCDATETIME(), @ActorUserId, @Remarks, @Remarks, @SourceAction)
            """,
            new
            {
                BookingId = bookingId,
                FromStatus = oldStatus,
                ToStatus = newStatus,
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
              AND bra.AssignmentStatus = 'CheckedIn'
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
              AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn')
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
        if (!room.OccupancyStatus.Equals("Vacant", StringComparison.OrdinalIgnoreCase)) return false;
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
        if (!room.OccupancyStatus.Equals("Vacant", StringComparison.OrdinalIgnoreCase)) return "Room is not vacant.";
        if (room.HasDateConflict) return "Room is already assigned to an overlapping booking.";
        if (housekeepingRequired && !allowHousekeepingOverride && !CleanStatuses.Contains(room.HousekeepingStatus)) return "Room housekeeping is not ready.";
        return null;
    }

    private static string RoomBlockReason(AssignedRoomStatusSqlRow room, bool housekeepingRequired)
    {
        if (!room.IsAvailableForBooking) return $"Room {room.RoomNumber} is not available for booking.";
        if (!room.OperationalStatus.Equals("Active", StringComparison.OrdinalIgnoreCase)) return $"Room {room.RoomNumber} is not operationally active.";
        if (!room.MaintenanceStatus.Equals("None", StringComparison.OrdinalIgnoreCase)) return $"Room {room.RoomNumber} is under maintenance or out of service.";
        if (!room.OccupancyStatus.Equals("Vacant", StringComparison.OrdinalIgnoreCase)) return $"Room {room.RoomNumber} is not vacant.";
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
        CustomerEmail = row.CustomerEmail,
        PrimaryGuestName = row.PrimaryGuestName,
        PrimaryGuestMobile = row.PrimaryGuestMobile,
        PrimaryGuestEmail = row.PrimaryGuestEmail,
        RoomTypeNames = row.RoomTypeNames,
        AssignedRoomNumbers = row.AssignedRoomNumbers,
        RequiredRooms = row.RequiredRooms,
        AssignedRooms = row.AssignedRooms,
        GrandTotalAmount = row.GrandTotalAmount,
        PaidAmount = row.PaidAmount,
        BalanceAmount = row.BalanceAmount,
        IdProofStatus = row.IdProofStatus,
        RoomAssignmentStatus = row.RoomAssignmentStatus,
        ExpectedArrivalTime = row.ExpectedArrivalTime,
        DefaultCheckInTimeLocal = row.DefaultCheckInTimeLocal,
        CanAssignRoom = row.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase),
        CanCheckIn = row.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) && row.AssignedRooms >= row.RequiredRooms && row.RequiredRooms > 0,
        CanCollectPayment = row.BalanceAmount > 0,
        CanPrintRegistrationCard = row.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase),
        RowVersion = row.RowVersion,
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
        AssignmentStatus = row.AssignmentStatus,
        AssignedOnUtc = row.AssignedOnUtc
    };

    private static void AddChecklist(
        ICollection<CheckInChecklistItemResult> checklist,
        string code,
        string label,
        bool passed,
        string? message = null,
        bool warning = false) =>
        checklist.Add(new CheckInChecklistItemResult
        {
            Code = code,
            Label = label,
            Status = passed ? "Passed" : warning ? "Warning" : "Failed",
            Message = message
        });

    private static CheckInReadinessIssueResult Issue(
        string code,
        string message,
        string severity = "Error",
        bool canOverride = false,
        string? requiredPermission = null) => new()
        {
            Code = code,
            Message = message,
            Severity = severity,
            CanOverride = canOverride,
            RequiredPermission = requiredPermission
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
        public string? CustomerEmail { get; set; }
        public string PrimaryGuestName { get; set; } = string.Empty;
        public string? PrimaryGuestMobile { get; set; }
        public string? PrimaryGuestEmail { get; set; }
        public string RoomTypeNames { get; set; } = string.Empty;
        public string AssignedRoomNumbers { get; set; } = string.Empty;
        public int RequiredRooms { get; set; }
        public int AssignedRooms { get; set; }
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public string IdProofStatus { get; set; } = "Missing";
        public string RoomAssignmentStatus { get; set; } = "NotAssigned";
        public string? ExpectedArrivalTime { get; set; }
        public string? DefaultCheckInTimeLocal { get; set; }
        public byte[]? RowVersion { get; set; }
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
        public decimal BalanceAmount { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public Guid? PrimaryGuestId { get; set; }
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
        public string AssignmentStatus { get; set; } = "Assigned";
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

    private sealed class AssignmentIdentitySqlRow
    {
        public Guid AssignmentId { get; set; }
        public string AssignmentStatus { get; set; } = "Assigned";
        public byte[]? RowVersion { get; set; }
    }

    private sealed class AssignmentReleaseSqlRow
    {
        public Guid Id { get; set; }
        public Guid BookingId { get; set; }
        public Guid BookingRoomLineId { get; set; }
        public Guid RoomId { get; set; }
        public string AssignmentStatus { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }

    private sealed class InHouseGuestSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? MobileNumber { get; set; }
        public string RoomNumbers { get; set; } = string.Empty;
        public string RoomTypeNames { get; set; } = string.Empty;
        public string FloorNames { get; set; } = string.Empty;
        public DateTime? ActualCheckInOnUtc { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
        public int Nights { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public decimal BalanceAmount { get; set; }
    }

    private sealed class RegistrationCardSqlRow
    {
        public string HotelName { get; set; } = string.Empty;
        public string HotelAddress { get; set; } = string.Empty;
        public string BookingNumber { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? MobileNumber { get; set; }
        public string? Email { get; set; }
        public string? DocumentType { get; set; }
        public string? DocumentNumber { get; set; }
        public string RoomNumbers { get; set; } = string.Empty;
        public string RoomTypeNames { get; set; } = string.Empty;
        public DateTime? ActualCheckInOnUtc { get; set; }
        public DateTime CheckoutDate { get; set; }
        public int Adults { get; set; }
        public int Children { get; set; }
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string CurrencyCode { get; set; } = "INR";
        public string TermsAndConditions { get; set; } = string.Empty;
        public string BookingStatus { get; set; } = string.Empty;
    }
}
