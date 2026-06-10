using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class WalkInBookingRepository : IWalkInBookingRepository
{
    private static readonly string[] CleanStatuses = ["Clean", "Inspected"];

    private readonly IDbConnectionFactory _db;

    public WalkInBookingRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<WalkInAssignableRoomResult>> GetAssignableRoomsAsync(WalkInAvailabilityCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();

        try
        {
            var rows = await connection.QueryAsync<AssignableRoomSqlRow>(new CommandDefinition(
                """
                ;WITH StayedDates AS
                (
                    SELECT CAST(@CheckInDate AS date) AS StayDate
                    UNION ALL
                    SELECT DATEADD(DAY, 1, StayDate)
                    FROM StayedDates
                    WHERE DATEADD(DAY, 1, StayDate) < CAST(@CheckoutDate AS date)
                )
                SELECT
                    r.RoomId,
                    r.RoomTypeId,
                    r.RoomNumber,
                    ISNULL(NULLIF(r.RoomDisplayName, ''), r.RoomNumber) AS RoomDisplayName,
                    ISNULL(rt.RoomTypeName, '') AS RoomTypeName,
                    bt.BedTypeName,
                    f.FloorName,
                    bu.BuildingName,
                    ISNULL(r.OccupancyStatus, 'Vacant') AS OccupancyStatus,
                    ISNULL(r.HousekeepingStatus, 'Clean') AS HousekeepingStatus,
                    ISNULL(r.MaintenanceStatus, 'None') AS MaintenanceStatus,
                    ISNULL(r.OperationalStatus, 'Active') AS OperationalStatus,
                    ISNULL(r.IsAvailableForBooking, 0) AS IsAvailableForBooking
                FROM dbo.Rooms r WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
                LEFT JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId AND ISNULL(bt.IsDeleted, 0) = 0
                LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
                LEFT JOIN dbo.Buildings bu ON bu.Id = r.BuildingId
                WHERE r.HotelId = @HotelId
                  AND r.RoomTypeId = @RoomTypeId
                  AND ISNULL(r.IsDeleted, 0) = 0
                  AND ISNULL(r.OperationalStatus, 'Active') = 'Active'
                  AND ISNULL(r.OccupancyStatus, 'Vacant') = 'Vacant'
                  AND ISNULL(r.HousekeepingStatus, 'Clean') IN ('Clean', 'Inspected')
                  AND ISNULL(r.MaintenanceStatus, 'None') = 'None'
                  AND ISNULL(r.IsAvailableForBooking, 0) = 1
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM dbo.BookingRoomAssignments bra
                      INNER JOIN dbo.Bookings b ON b.BookingId = bra.BookingId
                      WHERE bra.RoomId = r.RoomId
                        AND bra.AssignmentStatus IN ('Active', 'Assigned', 'CheckedIn')
                        AND ISNULL(b.IsDeleted, 0) = 0
                        AND b.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')
                        AND b.CheckInDate < @CheckoutDate
                        AND b.CheckoutDate > @CheckInDate
                  )
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM dbo.BookingRoomLines brl
                      INNER JOIN dbo.Bookings b ON b.BookingId = brl.BookingId
                      WHERE brl.RoomId = r.RoomId
                        AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                        AND ISNULL(b.IsDeleted, 0) = 0
                        AND b.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')
                        AND b.CheckInDate < @CheckoutDate
                        AND b.CheckoutDate > @CheckInDate
                  )
                  AND NOT EXISTS
                  (
                      SELECT sd.StayDate
                      FROM StayedDates sd
                      EXCEPT
                      SELECT ri.InventoryDate
                      FROM dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
                      WHERE ri.HotelId = @HotelId
                        AND ri.RoomTypeId = @RoomTypeId
                        AND ri.InventoryDate >= @CheckInDate
                        AND ri.InventoryDate < @CheckoutDate
                        AND ISNULL(ri.Status, 'Active') = 'Active'
                        AND ISNULL(ri.StopSell, 0) = 0
                        AND (ri.TotalRooms - ri.BookedRooms - ri.BlockedRooms) > 0
                  )
                ORDER BY r.RoomNumber
                OPTION (MAXRECURSION 366)
                """,
                new
                {
                    command.HotelId,
                    command.RoomTypeId,
                    command.RatePlanId,
                    CheckInDate = command.CheckInDate.ToDateTime(TimeOnly.MinValue),
                    CheckoutDate = command.CheckoutDate.ToDateTime(TimeOnly.MinValue)
                },
                cancellationToken: cancellationToken));

            return rows.Select(MapAssignableRoom).ToList();
        }
        catch (SqlException ex)
        {
            throw new WalkInBookingRepositoryException("Assignable rooms could not be loaded.", innerException: ex);
        }
    }

    public async Task<IReadOnlyList<WalkInGuestSearchResultRecord>> SearchGuestsAsync(WalkInGuestSearchCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<GuestSearchSqlRow>(new CommandDefinition(
            """
            ;WITH matchedGuests AS
            (
            SELECT
                customer.CustomerId,
                g.GuestId,
                g.FirstName,
                g.LastName,
                COALESCE(g.MobileNumber, g.Phone) AS MobileNumber,
                g.Email,
                g.Gender,
                g.DateOfBirth,
                g.Nationality,
                g.AddressLine,
                g.City,
                g.State,
                g.Country,
                g.PostalCode,
                ISNULL(g.IsBlacklisted, 0) AS IsBlacklisted,
                g.BlacklistReason,
                g.ModifiedOnUtc,
                g.CreatedOnUtc,
                CASE
                    WHEN @MobileDigits IS NOT NULL AND LEN(@MobileDigits) >= 10
                         AND RIGHT(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(COALESCE(g.MobileNumber, g.Phone, ''), '+', ''), ' ', ''), '-', ''), '(', ''), ')', ''), 10) = RIGHT(@MobileDigits, 10) THEN 0
                    WHEN @DocumentNumber IS NOT NULL AND EXISTS
                    (
                        SELECT 1
                        FROM dbo.GuestDocuments gd
                        WHERE gd.GuestId = g.GuestId
                          AND ISNULL(gd.IsDeleted, 0) = 0
                          AND gd.DocumentNumber = @DocumentNumber
                    ) THEN 1
                    WHEN @Query IS NOT NULL AND g.Email = @Query THEN 2
                    WHEN @Query IS NOT NULL AND CONCAT(g.FirstName, ' ', COALESCE(g.LastName, '')) LIKE @Query + '%' THEN 3
                    ELSE 9
                END AS SearchRank
            FROM dbo.Guests g
            OUTER APPLY
            (
                SELECT TOP (1) c.CustomerId
                FROM dbo.Customers c
                WHERE ISNULL(c.IsDeleted, 0) = 0
                  AND (
                      NULLIF(COALESCE(g.MobileNumber, g.Phone), '') IS NOT NULL
                      AND (c.MobileNumber = COALESCE(g.MobileNumber, g.Phone) OR c.Phone = COALESCE(g.MobileNumber, g.Phone))
                  )
            ) customer
            WHERE ISNULL(g.IsDeleted, 0) = 0
              AND (@HotelId IS NULL OR g.HotelId = @HotelId OR g.OwnerId IN (SELECT OwnerId FROM dbo.Hotels WHERE HotelId = @HotelId))
              AND (
                    (@MobileNumber IS NOT NULL AND (g.MobileNumber = @MobileNumber OR g.Phone = @MobileNumber))
                 OR (@MobileDigits IS NOT NULL AND LEN(@MobileDigits) >= 10
                     AND RIGHT(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(COALESCE(g.MobileNumber, g.Phone, ''), '+', ''), ' ', ''), '-', ''), '(', ''), ')', ''), 10) = RIGHT(@MobileDigits, 10))
                 OR (@DocumentNumber IS NOT NULL AND EXISTS
                    (
                        SELECT 1
                        FROM dbo.GuestDocuments gd
                        WHERE gd.GuestId = g.GuestId
                          AND ISNULL(gd.IsDeleted, 0) = 0
                          AND gd.DocumentNumber = @DocumentNumber
                    ))
                 OR (@Query IS NOT NULL AND
                    (
                        g.FirstName LIKE @QueryLike
                     OR g.LastName LIKE @QueryLike
                     OR CONCAT(g.FirstName, ' ', COALESCE(g.LastName, '')) LIKE @QueryLike
                     OR g.Email LIKE @QueryLike
                     OR g.MobileNumber LIKE @QueryLike
                     OR g.Phone LIKE @QueryLike
                     OR (@QueryDigits IS NOT NULL AND LEN(@QueryDigits) >= 6
                         AND REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(COALESCE(g.MobileNumber, g.Phone, ''), '+', ''), ' ', ''), '-', ''), '(', ''), ')', '') LIKE '%' + @QueryDigits + '%')
                     OR EXISTS
                        (
                            SELECT 1
                            FROM dbo.GuestDocuments gd
                            WHERE gd.GuestId = g.GuestId
                              AND ISNULL(gd.IsDeleted, 0) = 0
                              AND gd.DocumentNumber LIKE @QueryLike
                        )
                    ))
              )
            )
            SELECT TOP (20)
                CustomerId,
                GuestId,
                FirstName,
                LastName,
                MobileNumber,
                Email,
                Gender,
                DateOfBirth,
                Nationality,
                AddressLine,
                City,
                State,
                Country,
                PostalCode,
                IsBlacklisted,
                BlacklistReason
            FROM matchedGuests
            ORDER BY SearchRank, ModifiedOnUtc DESC, CreatedOnUtc DESC
            """,
            new
            {
                command.HotelId,
                command.MobileNumber,
                command.MobileDigits,
                command.DocumentNumber,
                command.Query,
                command.QueryDigits,
                QueryLike = command.Query is null ? null : $"%{command.Query}%"
            },
            cancellationToken: cancellationToken))).ToList();

        if (rows.Count == 0)
        {
            return [];
        }

        var guestIds = rows.Select(x => x.GuestId).Distinct().ToArray();
        var documents = (await connection.QueryAsync<GuestDocumentSqlRow>(new CommandDefinition(
            """
            SELECT Id, GuestId, DocumentTypeId, DocumentNumber, Status
            FROM dbo.GuestDocuments
            WHERE GuestId IN @GuestIds
              AND ISNULL(IsDeleted, 0) = 0
            ORDER BY CreatedOnUtc DESC
            """,
            new { GuestIds = guestIds },
            cancellationToken: cancellationToken))).ToList();

        var documentMap = documents
            .GroupBy(x => x.GuestId)
            .ToDictionary(x => x.Key, x => x.Select(document => new WalkInGuestDocumentResultRecord
            {
                Id = document.Id,
                DocumentTypeId = document.DocumentTypeId,
                DocumentNumber = document.DocumentNumber,
                Status = document.Status
            }).ToList());

        return rows.Select(row => new WalkInGuestSearchResultRecord
        {
            CustomerId = row.CustomerId,
            GuestId = row.GuestId,
            FirstName = row.FirstName,
            LastName = row.LastName,
            MobileNumber = row.MobileNumber,
            Email = row.Email,
            Gender = row.Gender,
            DateOfBirth = row.DateOfBirth.HasValue ? DateOnly.FromDateTime(row.DateOfBirth.Value) : null,
            Nationality = row.Nationality,
            AddressLine = row.AddressLine,
            City = row.City,
            State = row.State,
            Country = row.Country,
            PostalCode = row.PostalCode,
            IsBlacklisted = row.IsBlacklisted,
            BlacklistReason = row.BlacklistReason,
            Documents = documentMap.GetValueOrDefault(row.GuestId, [])
        }).ToList();
    }

    private static WalkInAssignableRoomResult MapAssignableRoom(AssignableRoomSqlRow row) => new()
    {
        RoomId = row.RoomId,
        RoomTypeId = row.RoomTypeId,
        RoomNumber = row.RoomNumber,
        RoomDisplayName = row.RoomDisplayName,
        RoomTypeName = row.RoomTypeName,
        BedTypeName = row.BedTypeName,
        FloorName = row.FloorName,
        BuildingName = row.BuildingName,
        OccupancyStatus = row.OccupancyStatus,
        HousekeepingStatus = CleanStatuses.Contains(row.HousekeepingStatus, StringComparer.OrdinalIgnoreCase) ? row.HousekeepingStatus : "Clean",
        MaintenanceStatus = row.MaintenanceStatus,
        OperationalStatus = row.OperationalStatus,
        IsAvailableForBooking = row.IsAvailableForBooking
    };

    private sealed class AssignableRoomSqlRow
    {
        public Guid RoomId { get; set; }
        public Guid RoomTypeId { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public string RoomDisplayName { get; set; } = string.Empty;
        public string RoomTypeName { get; set; } = string.Empty;
        public string? BedTypeName { get; set; }
        public string? FloorName { get; set; }
        public string? BuildingName { get; set; }
        public string OccupancyStatus { get; set; } = "Vacant";
        public string HousekeepingStatus { get; set; } = "Clean";
        public string MaintenanceStatus { get; set; } = "None";
        public string OperationalStatus { get; set; } = "Active";
        public bool IsAvailableForBooking { get; set; }
    }

    private sealed class GuestSearchSqlRow
    {
        public Guid? CustomerId { get; set; }
        public Guid GuestId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public string? MobileNumber { get; set; }
        public string? Email { get; set; }
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Nationality { get; set; }
        public string? AddressLine { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? Country { get; set; }
        public string? PostalCode { get; set; }
        public bool IsBlacklisted { get; set; }
        public string? BlacklistReason { get; set; }
    }

    private sealed class GuestDocumentSqlRow
    {
        public Guid Id { get; set; }
        public Guid GuestId { get; set; }
        public int DocumentTypeId { get; set; }
        public string DocumentNumber { get; set; } = string.Empty;
        public string Status { get; set; } = "Active";
    }
}
