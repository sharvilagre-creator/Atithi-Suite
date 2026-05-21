using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class RoomStatusRepository : IRoomStatusRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public RoomStatusRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public async Task<RoomStatusBoardResult> GetBoardAsync(RoomStatusBoardCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string>
        {
            "r.HotelId = @HotelId",
            "ISNULL(r.IsDeleted, 0) = 0"
        };
        var parameters = new DynamicParameters(command);

        if (command.BuildingId.HasValue) where.Add("r.BuildingId = @BuildingId");
        if (command.FloorId.HasValue) where.Add("r.FloorId = @FloorId");
        if (command.RoomTypeId.HasValue) where.Add("r.RoomTypeId = @RoomTypeId");
        if (!string.IsNullOrWhiteSpace(command.OccupancyStatus)) where.Add("ISNULL(r.OccupancyStatus, 'Vacant') = @OccupancyStatus");
        if (!string.IsNullOrWhiteSpace(command.HousekeepingStatus)) where.Add("ISNULL(r.HousekeepingStatus, 'Clean') = @HousekeepingStatus");
        if (!string.IsNullOrWhiteSpace(command.MaintenanceStatus)) where.Add("ISNULL(r.MaintenanceStatus, 'None') = @MaintenanceStatus");
        if (!string.IsNullOrWhiteSpace(command.OperationalStatus)) where.Add("ISNULL(r.OperationalStatus, 'Active') = @OperationalStatus");

        parameters.Add("Offset", (command.PageNumber - 1) * command.PageSize);
        parameters.Add("PageSize", command.PageSize);

        var sql = $"""
            WITH RoomRows AS
            (
                SELECT
                    r.RoomId,
                    r.RoomNumber,
                    COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
                    COALESCE(NULLIF(floorTranslation.TranslatedValue, N''), f.FloorName) AS FloorName,
                    ISNULL(r.OccupancyStatus, 'Vacant') AS OccupancyStatus,
                    ISNULL(r.HousekeepingStatus, 'Clean') AS HousekeepingStatus,
                    ISNULL(r.MaintenanceStatus, 'None') AS MaintenanceStatus,
                    ISNULL(r.OperationalStatus, 'Active') AS OperationalStatus,
                    currentStay.CurrentGuest,
                    currentStay.CurrentBookingId,
                    nextStay.NextArrivalDate,
                    nextStay.NextArrivalGuest,
                    r.RowVersion,
                    COUNT(1) OVER() AS TotalCount
                FROM dbo.Rooms r
                INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
                LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
                LEFT JOIN dbo.RoomTypeTranslations rtt
                    ON rtt.RoomTypeId = r.RoomTypeId
                   AND rtt.LanguageCode = @LanguageCode
                LEFT JOIN dbo.EntityTranslations floorTranslation
                    ON floorTranslation.EntityType = N'Floors'
                   AND floorTranslation.EntityId = CONVERT(NVARCHAR(100), f.Id)
                   AND floorTranslation.FieldName = N'FloorName'
                   AND floorTranslation.LanguageCode = @LanguageCode
                OUTER APPLY
                (
                    SELECT TOP (1)
                        b.BookingId AS CurrentBookingId,
                        LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS CurrentGuest
                    FROM dbo.BookingRoomAssignments a
                    INNER JOIN dbo.Bookings b ON b.BookingId = a.BookingId
                    LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
                    WHERE a.RoomId = r.RoomId
                      AND a.AssignmentStatus IN ('Active','CheckedIn')
                      AND b.BookingStatus = 'CheckedIn'
                    ORDER BY b.CheckedInOnUtc DESC
                ) currentStay
                OUTER APPLY
                (
                    SELECT TOP (1)
                        b.CheckInDate AS NextArrivalDate,
                        LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS NextArrivalGuest
                    FROM dbo.BookingRoomAssignments a
                    INNER JOIN dbo.Bookings b ON b.BookingId = a.BookingId
                    LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
                    WHERE a.RoomId = r.RoomId
                      AND a.AssignmentStatus IN ('Active','Assigned')
                      AND b.BookingStatus IN ('Confirmed','Hold','PendingPayment')
                      AND b.CheckInDate >= CAST(SYSUTCDATETIME() AS date)
                    ORDER BY b.CheckInDate
                ) nextStay
                WHERE {string.Join(" AND ", where)}
            )
            SELECT *
            FROM RoomRows
            ORDER BY RoomNumber
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var rows = (await connection.QueryAsync<RoomStatusBoardSqlRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        return new RoomStatusBoardResult
        {
            HotelId = command.HotelId,
            Items = rows.Select(MapBoardRow).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<RoomStatusHistoryResult> GetHistoryAsync(RoomStatusHistoryCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "h.RoomId = @RoomId" };
        var parameters = new DynamicParameters(command);

        if (command.FromDate.HasValue) where.Add("CAST(h.CreatedOnUtc AS date) >= @FromDate");
        if (command.ToDate.HasValue) where.Add("CAST(h.CreatedOnUtc AS date) <= @ToDate");
        if (!string.IsNullOrWhiteSpace(command.StatusCategory)) where.Add("COALESCE(h.StatusCategory, '') = @StatusCategory");
        if (!string.IsNullOrWhiteSpace(command.SourceTransactionType)) where.Add("COALESCE(h.SourceTransactionType, '') = @SourceTransactionType");

        parameters.Add("Offset", (command.PageNumber - 1) * command.PageSize);
        parameters.Add("PageSize", command.PageSize);

        var sql = $"""
            WITH HistoryRows AS
            (
                SELECT
                    h.Id,
                    h.RoomId,
                    h.HotelId,
                    COALESCE(h.StatusCategory,
                        CASE
                            WHEN h.NewHousekeepingStatus IS NOT NULL THEN 'HousekeepingStatus'
                            WHEN h.NewMaintenanceStatus IS NOT NULL THEN 'MaintenanceStatus'
                            WHEN h.NewOperationalStatus IS NOT NULL THEN 'OperationalStatus'
                            ELSE 'OccupancyStatus'
                        END) AS StatusCategory,
                    COALESCE(h.OldStatus, h.PreviousHousekeepingStatus, h.PreviousMaintenanceStatus, h.PreviousOperationalStatus, h.PreviousOccupancyStatus) AS OldStatus,
                    COALESCE(h.NewStatus, h.NewHousekeepingStatus, h.NewMaintenanceStatus, h.NewOperationalStatus, h.NewOccupancyStatus) AS NewStatus,
                    h.Reason,
                    h.Remarks,
                    h.SourceTransactionType,
                    h.SourceTransactionId,
                    h.CreatedBy AS ChangedBy,
                    h.CreatedOnUtc AS ChangedOnUtc,
                    COUNT(1) OVER() AS TotalCount
                FROM dbo.RoomStatusHistory h
                WHERE {string.Join(" AND ", where)}
            )
            SELECT *
            FROM HistoryRows
            ORDER BY ChangedOnUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var rows = (await connection.QueryAsync<RoomStatusHistorySqlRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        return new RoomStatusHistoryResult
        {
            RoomId = command.RoomId,
            Items = rows.Select(MapHistory).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    private static RoomStatusBoardRowResult MapBoardRow(RoomStatusBoardSqlRow row) => new()
    {
        RoomId = row.RoomId,
        RoomNumber = row.RoomNumber,
        RoomTypeName = row.RoomTypeName,
        FloorName = row.FloorName,
        OccupancyStatus = row.OccupancyStatus,
        HousekeepingStatus = row.HousekeepingStatus,
        MaintenanceStatus = row.MaintenanceStatus,
        OperationalStatus = row.OperationalStatus,
        CurrentGuest = string.IsNullOrWhiteSpace(row.CurrentGuest) ? null : row.CurrentGuest,
        CurrentBookingId = row.CurrentBookingId,
        NextArrivalDate = row.NextArrivalDate,
        NextArrivalGuest = string.IsNullOrWhiteSpace(row.NextArrivalGuest) ? null : row.NextArrivalGuest,
        RowVersion = row.RowVersion ?? [],
        Actions = new RoomActionFlagsResult
        {
            CanStartCleaning = row.HousekeepingStatus is "Dirty",
            CanMarkClean = row.HousekeepingStatus is "InCleaning",
            CanInspect = row.HousekeepingStatus is "Clean",
            CanFailInspection = row.HousekeepingStatus is "Clean",
            CanCreateMaintenanceRequest = true,
            CanBlockRoom = row.MaintenanceStatus is "None",
            CanReleaseRoom = row.MaintenanceStatus is "OutOfService" or "OutOfOrder",
            CanViewHistory = true
        }
    };

    private static RoomStatusHistoryEntryResult MapHistory(RoomStatusHistorySqlRow row) => new()
    {
        Id = row.Id,
        RoomId = row.RoomId,
        HotelId = row.HotelId,
        StatusCategory = row.StatusCategory,
        OldStatus = row.OldStatus,
        NewStatus = row.NewStatus,
        Reason = row.Reason,
        Remarks = row.Remarks,
        SourceTransactionType = row.SourceTransactionType,
        SourceTransactionId = row.SourceTransactionId,
        ChangedBy = row.ChangedBy,
        ChangedOnUtc = row.ChangedOnUtc
    };

    private sealed class RoomStatusBoardSqlRow : RoomStatusBoardRowResult
    {
        public int TotalCount { get; set; }
    }

    private sealed class RoomStatusHistorySqlRow : RoomStatusHistoryEntryResult
    {
        public int TotalCount { get; set; }
    }
}
