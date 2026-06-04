using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class DemandCalendarRepository : IDemandCalendarRepository
{
    private readonly IDbConnectionFactory _db;

    public DemandCalendarRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<PlannerOverlayRecord>> GetPlannerOverlaysAsync(PlannerOverlayCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<PlannerOverlayRecord>(new CommandDefinition(
            "dbo.sp_PlannerOverlays_Get",
            new
            {
                command.HotelId,
                command.FromDate,
                command.ToDate,
                command.IncludeHolidays,
                command.IncludeSeasons,
                command.IncludeEvents,
                command.IncludeRateRules
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyList<HolidayCalendarRecord>> ListHolidayCalendarsAsync(HolidayCalendarListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<HolidayCalendarRecord>(new CommandDefinition(
            """
            SELECT HolidayCalendarId, CalendarCode, CalendarName, CountryCode, StateCode, CityName,
                   CalendarScope, YearNumber, IsSystemCalendar, Status
            FROM dbo.HolidayCalendars cal
            WHERE (@YearNumber IS NULL OR cal.YearNumber = @YearNumber)
              AND (@Scope IS NULL OR cal.CalendarScope = @Scope)
              AND (@Status IS NULL OR cal.Status = @Status)
              AND (
                  @HotelId IS NULL
                  OR cal.IsSystemCalendar = 1
                  OR EXISTS
                  (
                      SELECT 1
                      FROM dbo.HotelHolidayCalendarMappings mapping
                      WHERE mapping.HolidayCalendarId = cal.HolidayCalendarId
                        AND mapping.HotelId = @HotelId
                        AND mapping.Status = N'Active'
                  )
              )
            ORDER BY cal.YearNumber DESC, cal.CalendarScope, cal.CalendarName;
            """,
            new { command.HotelId, command.YearNumber, command.Scope, command.Status },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<HolidayCalendarRecord?> GetHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<HolidayCalendarRecord>(new CommandDefinition(
            """
            SELECT HolidayCalendarId, CalendarCode, CalendarName, CountryCode, StateCode, CityName,
                   CalendarScope, YearNumber, IsSystemCalendar, Status
            FROM dbo.HolidayCalendars
            WHERE HolidayCalendarId = @HolidayCalendarId;
            """,
            new { HolidayCalendarId = holidayCalendarId },
            cancellationToken: cancellationToken));
    }

    public async Task<bool> HolidayCalendarCodeExistsAsync(string calendarCode, int yearNumber, Guid? exceptHolidayCalendarId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.HolidayCalendars
            WHERE CalendarCode = @CalendarCode
              AND YearNumber = @YearNumber
              AND (@ExceptHolidayCalendarId IS NULL OR HolidayCalendarId <> @ExceptHolidayCalendarId);
            """,
            new { CalendarCode = calendarCode, YearNumber = yearNumber, ExceptHolidayCalendarId = exceptHolidayCalendarId },
            cancellationToken: cancellationToken));
        return count > 0;
    }

    public async Task<HolidayCalendarRecord> CreateHolidayCalendarAsync(UpsertHolidayCalendarCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.HolidayCalendars
            (
                HolidayCalendarId, CalendarCode, CalendarName, CountryCode, StateCode, CityName,
                CalendarScope, YearNumber, IsSystemCalendar, Status, CreatedBy, CreatedOnUtc
            )
            VALUES
            (
                @HolidayCalendarId, @CalendarCode, @CalendarName, @CountryCode, @StateCode, @CityName,
                @CalendarScope, @YearNumber, @IsSystemCalendar, @Status, @ActorId, SYSUTCDATETIME()
            );
            """,
            new
            {
                HolidayCalendarId = id,
                command.CalendarCode,
                command.CalendarName,
                command.CountryCode,
                command.StateCode,
                command.CityName,
                command.CalendarScope,
                command.YearNumber,
                command.IsSystemCalendar,
                command.Status,
                command.ActorId
            },
            cancellationToken: cancellationToken));
        return (await GetHolidayCalendarAsync(id, cancellationToken))!;
    }

    public async Task<bool> UpdateHolidayCalendarAsync(Guid holidayCalendarId, UpsertHolidayCalendarCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.HolidayCalendars
            SET CalendarCode = @CalendarCode,
                CalendarName = @CalendarName,
                CountryCode = @CountryCode,
                StateCode = @StateCode,
                CityName = @CityName,
                CalendarScope = @CalendarScope,
                YearNumber = @YearNumber,
                IsSystemCalendar = @IsSystemCalendar,
                Status = @Status,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE HolidayCalendarId = @HolidayCalendarId;
            """,
            new
            {
                HolidayCalendarId = holidayCalendarId,
                command.CalendarCode,
                command.CalendarName,
                command.CountryCode,
                command.StateCode,
                command.CityName,
                command.CalendarScope,
                command.YearNumber,
                command.IsSystemCalendar,
                command.Status,
                command.ActorId
            },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<bool> DeleteHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.HolidayCalendars
            SET Status = N'Inactive', ModifiedOnUtc = SYSUTCDATETIME()
            WHERE HolidayCalendarId = @HolidayCalendarId;
            """,
            new { HolidayCalendarId = holidayCalendarId },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<IReadOnlyList<HolidayCalendarItemRecord>> ListHolidayCalendarItemsAsync(HolidayCalendarItemListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<HolidayCalendarItemRecord>(new CommandDefinition(
            """
            SELECT HolidayCalendarItemId, HolidayCalendarId, HolidayDate, HolidayName, HolidayNameLocal,
                   HolidayType, IsFullDay, StartTime, EndTime, DemandLevel, DisplayColor, IconName,
                   IsPublicHoliday, IsRateImpact, Notes, Status, ReviewStatus
            FROM dbo.HolidayCalendarItems
            WHERE HolidayCalendarId = @HolidayCalendarId
              AND (@FromDate IS NULL OR HolidayDate >= @FromDate)
              AND (@ToDate IS NULL OR HolidayDate <= @ToDate)
              AND (@Status IS NULL OR Status = @Status)
            ORDER BY HolidayDate, HolidayName;
            """,
            new { command.HolidayCalendarId, command.FromDate, command.ToDate, command.Status },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<HolidayCalendarItemRecord> CreateHolidayCalendarItemAsync(UpsertHolidayCalendarItemCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = _db.CreateConnection();
        await InsertHolidayCalendarItemAsync(connection, null, id, command, null, cancellationToken);
        return await GetHolidayCalendarItemAsync(connection, id, null, cancellationToken);
    }

    public async Task<bool> UpdateHolidayCalendarItemAsync(Guid holidayCalendarItemId, UpsertHolidayCalendarItemCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.HolidayCalendarItems
            SET HolidayCalendarId = @HolidayCalendarId,
                HolidayDate = @HolidayDate,
                HolidayName = @HolidayName,
                HolidayNameLocal = @HolidayNameLocal,
                HolidayType = @HolidayType,
                IsFullDay = @IsFullDay,
                StartTime = @StartTime,
                EndTime = @EndTime,
                DemandLevel = @DemandLevel,
                DisplayColor = @DisplayColor,
                IconName = @IconName,
                IsPublicHoliday = @IsPublicHoliday,
                IsRateImpact = @IsRateImpact,
                Notes = @Notes,
                Status = @Status,
                ReviewStatus = @ReviewStatus,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE HolidayCalendarItemId = @HolidayCalendarItemId;
            """,
            new
            {
                HolidayCalendarItemId = holidayCalendarItemId,
                command.HolidayCalendarId,
                command.HolidayDate,
                command.HolidayName,
                command.HolidayNameLocal,
                command.HolidayType,
                command.IsFullDay,
                command.StartTime,
                command.EndTime,
                command.DemandLevel,
                command.DisplayColor,
                command.IconName,
                command.IsPublicHoliday,
                command.IsRateImpact,
                command.Notes,
                command.Status,
                command.ReviewStatus,
                command.ActorId
            },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<bool> DeleteHolidayCalendarItemAsync(Guid holidayCalendarItemId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.HolidayCalendarItems SET Status = N'Inactive', ModifiedOnUtc = SYSUTCDATETIME() WHERE HolidayCalendarItemId = @HolidayCalendarItemId;",
            new { HolidayCalendarItemId = holidayCalendarItemId },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<IReadOnlyList<HotelHolidayCalendarMappingRecord>> ListHotelHolidayCalendarMappingsAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<HotelHolidayCalendarMappingRecord>(new CommandDefinition(
            """
            SELECT mapping.Id, mapping.HotelId, mapping.HolidayCalendarId, cal.CalendarName,
                   mapping.IsPrimary, mapping.ApplyToPlanner, mapping.ApplyToRateRules, mapping.Priority, mapping.Status
            FROM dbo.HotelHolidayCalendarMappings mapping
            JOIN dbo.HolidayCalendars cal ON cal.HolidayCalendarId = mapping.HolidayCalendarId
            WHERE mapping.HotelId = @HotelId
            ORDER BY mapping.IsPrimary DESC, mapping.Priority DESC, cal.CalendarName;
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<bool> HotelCalendarMappingExistsAsync(Guid hotelId, Guid holidayCalendarId, Guid? exceptMappingId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.HotelHolidayCalendarMappings
            WHERE HotelId = @HotelId
              AND HolidayCalendarId = @HolidayCalendarId
              AND Status = N'Active'
              AND (@ExceptMappingId IS NULL OR Id <> @ExceptMappingId);
            """,
            new { HotelId = hotelId, HolidayCalendarId = holidayCalendarId, ExceptMappingId = exceptMappingId },
            cancellationToken: cancellationToken));
        return count > 0;
    }

    public async Task<HotelHolidayCalendarMappingRecord> CreateHotelHolidayCalendarMappingAsync(UpsertHotelHolidayCalendarMappingCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.HotelHolidayCalendarMappings
            (
                Id, HotelId, HolidayCalendarId, IsPrimary, ApplyToPlanner, ApplyToRateRules,
                Priority, Status, CreatedBy, CreatedOnUtc
            )
            VALUES
            (
                @Id, @HotelId, @HolidayCalendarId, @IsPrimary, @ApplyToPlanner, @ApplyToRateRules,
                @Priority, @Status, @ActorId, SYSUTCDATETIME()
            );
            """,
            new
            {
                Id = id,
                command.HotelId,
                command.HolidayCalendarId,
                command.IsPrimary,
                command.ApplyToPlanner,
                command.ApplyToRateRules,
                command.Priority,
                command.Status,
                command.ActorId
            },
            cancellationToken: cancellationToken));
        return (await ListHotelHolidayCalendarMappingsAsync(command.HotelId, cancellationToken)).First(row => row.Id == id);
    }

    public async Task<bool> UpdateHotelHolidayCalendarMappingAsync(Guid mappingId, UpsertHotelHolidayCalendarMappingCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.HotelHolidayCalendarMappings
            SET HolidayCalendarId = @HolidayCalendarId,
                IsPrimary = @IsPrimary,
                ApplyToPlanner = @ApplyToPlanner,
                ApplyToRateRules = @ApplyToRateRules,
                Priority = @Priority,
                Status = @Status
            WHERE Id = @MappingId
              AND HotelId = @HotelId;
            """,
            new
            {
                MappingId = mappingId,
                command.HotelId,
                command.HolidayCalendarId,
                command.IsPrimary,
                command.ApplyToPlanner,
                command.ApplyToRateRules,
                command.Priority,
                command.Status
            },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<bool> DeleteHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.HotelHolidayCalendarMappings SET Status = N'Inactive' WHERE Id = @MappingId AND HotelId = @HotelId;",
            new { HotelId = hotelId, MappingId = mappingId },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<HolidayImportBatchRecord> CreateHolidayImportBatchAsync(CreateHolidayImportBatchCommand command, CancellationToken cancellationToken = default)
    {
        var batchId = Guid.NewGuid();
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.HolidayImportBatches
                (
                    HolidayImportBatchId, HotelId, HolidayCalendarId, SourceType, FileName, YearNumber,
                    Status, TotalRows, ValidRows, InvalidRows, ErrorSummary, CreatedBy, CreatedOnUtc
                )
                VALUES
                (
                    @HolidayImportBatchId, @HotelId, @HolidayCalendarId, @SourceType, @FileName, @YearNumber,
                    @Status, @TotalRows, @ValidRows, @InvalidRows, @ErrorSummary, @ActorId, SYSUTCDATETIME()
                );
                """,
                new
                {
                    HolidayImportBatchId = batchId,
                    command.HotelId,
                    command.HolidayCalendarId,
                    command.SourceType,
                    command.FileName,
                    command.YearNumber,
                    command.Status,
                    command.TotalRows,
                    command.ValidRows,
                    command.InvalidRows,
                    command.ErrorSummary,
                    command.ActorId
                },
                transaction,
                cancellationToken: cancellationToken));

            foreach (var item in command.ValidItems)
            {
                await InsertHolidayCalendarItemAsync(connection, transaction, Guid.NewGuid(), item, batchId, cancellationToken);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return new HolidayImportBatchRecord
        {
            HolidayImportBatchId = batchId,
            HotelId = command.HotelId,
            HolidayCalendarId = command.HolidayCalendarId,
            SourceType = command.SourceType,
            FileName = command.FileName,
            YearNumber = command.YearNumber,
            Status = command.Status,
            TotalRows = command.TotalRows,
            ValidRows = command.ValidRows,
            InvalidRows = command.InvalidRows,
            ErrorSummary = command.ErrorSummary
        };
    }

    public async Task<IReadOnlyList<SeasonRecord>> ListSeasonsAsync(SeasonListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<SeasonRecord>(new CommandDefinition(
            """
            SELECT season.SeasonId, season.HotelId, season.SeasonCode, season.SeasonName, season.SeasonNameLocal,
                   season.SeasonType, season.DemandLevel, season.DisplayColor, season.IconName,
                   season.IsRateImpact, season.Status
            FROM dbo.Seasons season
            WHERE season.HotelId = @HotelId
              AND (@Status IS NULL OR season.Status = @Status)
              AND (@SeasonType IS NULL OR season.SeasonType = @SeasonType)
              AND (
                  @YearNumber IS NULL
                  OR EXISTS
                  (
                      SELECT 1
                      FROM dbo.SeasonDateRanges ranges
                      WHERE ranges.SeasonId = season.SeasonId
                        AND ranges.Status = N'Active'
                        AND ranges.FromDate < DATEFROMPARTS(@YearNumber + 1, 1, 1)
                        AND ranges.ToDate > DATEFROMPARTS(@YearNumber, 1, 1)
                  )
              )
            ORDER BY season.SeasonType, season.SeasonName;
            """,
            new { command.HotelId, command.Status, command.SeasonType, command.YearNumber },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<SeasonRecord?> GetSeasonAsync(Guid seasonId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<SeasonRecord>(new CommandDefinition(
            """
            SELECT SeasonId, HotelId, SeasonCode, SeasonName, SeasonNameLocal,
                   SeasonType, DemandLevel, DisplayColor, IconName, IsRateImpact, Status
            FROM dbo.Seasons
            WHERE SeasonId = @SeasonId;
            """,
            new { SeasonId = seasonId },
            cancellationToken: cancellationToken));
    }

    public async Task<bool> SeasonCodeExistsAsync(Guid hotelId, string seasonCode, Guid? exceptSeasonId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.Seasons
            WHERE HotelId = @HotelId
              AND SeasonCode = @SeasonCode
              AND (@ExceptSeasonId IS NULL OR SeasonId <> @ExceptSeasonId);
            """,
            new { HotelId = hotelId, SeasonCode = seasonCode, ExceptSeasonId = exceptSeasonId },
            cancellationToken: cancellationToken));
        return count > 0;
    }

    public async Task<SeasonRecord> CreateSeasonAsync(UpsertSeasonCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.Seasons
            (
                SeasonId, HotelId, SeasonCode, SeasonName, SeasonNameLocal, SeasonType,
                DemandLevel, DisplayColor, IconName, IsRateImpact, Status, CreatedBy, CreatedOnUtc
            )
            VALUES
            (
                @SeasonId, @HotelId, @SeasonCode, @SeasonName, @SeasonNameLocal, @SeasonType,
                @DemandLevel, @DisplayColor, @IconName, @IsRateImpact, @Status, @ActorId, SYSUTCDATETIME()
            );
            """,
            new
            {
                SeasonId = id,
                command.HotelId,
                command.SeasonCode,
                command.SeasonName,
                command.SeasonNameLocal,
                command.SeasonType,
                command.DemandLevel,
                command.DisplayColor,
                command.IconName,
                command.IsRateImpact,
                command.Status,
                command.ActorId
            },
            cancellationToken: cancellationToken));
        return (await GetSeasonAsync(id, cancellationToken))!;
    }

    public async Task<bool> UpdateSeasonAsync(Guid seasonId, UpsertSeasonCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.Seasons
            SET SeasonCode = @SeasonCode,
                SeasonName = @SeasonName,
                SeasonNameLocal = @SeasonNameLocal,
                SeasonType = @SeasonType,
                DemandLevel = @DemandLevel,
                DisplayColor = @DisplayColor,
                IconName = @IconName,
                IsRateImpact = @IsRateImpact,
                Status = @Status,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE SeasonId = @SeasonId
              AND HotelId = @HotelId;
            """,
            new
            {
                SeasonId = seasonId,
                command.HotelId,
                command.SeasonCode,
                command.SeasonName,
                command.SeasonNameLocal,
                command.SeasonType,
                command.DemandLevel,
                command.DisplayColor,
                command.IconName,
                command.IsRateImpact,
                command.Status,
                command.ActorId
            },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<bool> DeleteSeasonAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.Seasons SET Status = N'Inactive', ModifiedOnUtc = SYSUTCDATETIME() WHERE SeasonId = @SeasonId AND HotelId = @HotelId;",
            new { HotelId = hotelId, SeasonId = seasonId },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<IReadOnlyList<SeasonDateRangeRecord>> ListSeasonDateRangesAsync(Guid seasonId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<SeasonDateRangeRecord>(new CommandDefinition(
            """
            SELECT SeasonDateRangeId, SeasonId, FromDate, ToDate, AppliesToWeekdays, AppliesToWeekends, Notes, Status
            FROM dbo.SeasonDateRanges
            WHERE SeasonId = @SeasonId
            ORDER BY FromDate, ToDate;
            """,
            new { SeasonId = seasonId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<SeasonDateRangeRecord?> GetSeasonDateRangeAsync(Guid seasonDateRangeId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<SeasonDateRangeRecord>(new CommandDefinition(
            """
            SELECT SeasonDateRangeId, SeasonId, FromDate, ToDate, AppliesToWeekdays, AppliesToWeekends, Notes, Status
            FROM dbo.SeasonDateRanges
            WHERE SeasonDateRangeId = @SeasonDateRangeId;
            """,
            new { SeasonDateRangeId = seasonDateRangeId },
            cancellationToken: cancellationToken));
    }

    public async Task<SeasonDateRangeRecord> CreateSeasonDateRangeAsync(UpsertSeasonDateRangeCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.SeasonDateRanges
            (
                SeasonDateRangeId, SeasonId, FromDate, ToDate, AppliesToWeekdays, AppliesToWeekends,
                Notes, Status, CreatedBy, CreatedOnUtc
            )
            VALUES
            (
                @SeasonDateRangeId, @SeasonId, @FromDate, @ToDate, @AppliesToWeekdays, @AppliesToWeekends,
                @Notes, @Status, @ActorId, SYSUTCDATETIME()
            );
            """,
            new
            {
                SeasonDateRangeId = id,
                command.SeasonId,
                command.FromDate,
                command.ToDate,
                command.AppliesToWeekdays,
                command.AppliesToWeekends,
                command.Notes,
                command.Status,
                command.ActorId
            },
            cancellationToken: cancellationToken));
        return (await GetSeasonDateRangeAsync(id, cancellationToken))!;
    }

    public async Task<bool> UpdateSeasonDateRangeAsync(Guid seasonDateRangeId, UpsertSeasonDateRangeCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.SeasonDateRanges
            SET FromDate = @FromDate,
                ToDate = @ToDate,
                AppliesToWeekdays = @AppliesToWeekdays,
                AppliesToWeekends = @AppliesToWeekends,
                Notes = @Notes,
                Status = @Status
            WHERE SeasonDateRangeId = @SeasonDateRangeId
              AND SeasonId = @SeasonId;
            """,
            new
            {
                SeasonDateRangeId = seasonDateRangeId,
                command.SeasonId,
                command.FromDate,
                command.ToDate,
                command.AppliesToWeekdays,
                command.AppliesToWeekends,
                command.Notes,
                command.Status
            },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<bool> DeleteSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ranges
            SET Status = N'Inactive'
            FROM dbo.SeasonDateRanges ranges
            JOIN dbo.Seasons season ON season.SeasonId = ranges.SeasonId
            WHERE ranges.SeasonDateRangeId = @SeasonDateRangeId
              AND season.HotelId = @HotelId;
            """,
            new { HotelId = hotelId, SeasonDateRangeId = seasonDateRangeId },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<IReadOnlyList<SeasonRateRuleRecord>> ListSeasonRateRulesAsync(Guid seasonId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<SeasonRateRuleRecord>(new CommandDefinition(
            """
            SELECT SeasonRateRuleId, SeasonId, HotelId, RoomTypeId, RatePlanId, AdjustmentType, AdjustmentValue,
                   MinimumStay, MaximumStay, StopSell, ClosedToArrival, ClosedToDeparture, ApprovalStatus, Status
            FROM dbo.SeasonRateRules
            WHERE SeasonId = @SeasonId
            ORDER BY CreatedOnUtc DESC;
            """,
            new { SeasonId = seasonId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<SeasonRateRuleRecord?> GetSeasonRateRuleAsync(Guid seasonRateRuleId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<SeasonRateRuleRecord>(new CommandDefinition(
            """
            SELECT SeasonRateRuleId, SeasonId, HotelId, RoomTypeId, RatePlanId, AdjustmentType, AdjustmentValue,
                   MinimumStay, MaximumStay, StopSell, ClosedToArrival, ClosedToDeparture, ApprovalStatus, Status
            FROM dbo.SeasonRateRules
            WHERE SeasonRateRuleId = @SeasonRateRuleId;
            """,
            new { SeasonRateRuleId = seasonRateRuleId },
            cancellationToken: cancellationToken));
    }

    public async Task<SeasonRateRuleRecord> CreateSeasonRateRuleAsync(UpsertSeasonRateRuleCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.SeasonRateRules
            (
                SeasonRateRuleId, SeasonId, HotelId, RoomTypeId, RatePlanId, AdjustmentType, AdjustmentValue,
                MinimumStay, MaximumStay, StopSell, ClosedToArrival, ClosedToDeparture, ApprovalStatus,
                Status, CreatedBy, CreatedOnUtc
            )
            VALUES
            (
                @SeasonRateRuleId, @SeasonId, @HotelId, @RoomTypeId, @RatePlanId, @AdjustmentType, @AdjustmentValue,
                @MinimumStay, @MaximumStay, @StopSell, @ClosedToArrival, @ClosedToDeparture, N'Draft',
                @Status, @ActorId, SYSUTCDATETIME()
            );
            """,
            new
            {
                SeasonRateRuleId = id,
                command.SeasonId,
                command.HotelId,
                command.RoomTypeId,
                command.RatePlanId,
                command.AdjustmentType,
                command.AdjustmentValue,
                command.MinimumStay,
                command.MaximumStay,
                command.StopSell,
                command.ClosedToArrival,
                command.ClosedToDeparture,
                command.Status,
                command.ActorId
            },
            cancellationToken: cancellationToken));
        return (await GetSeasonRateRuleAsync(id, cancellationToken))!;
    }

    public async Task<bool> UpdateSeasonRateRuleAsync(Guid seasonRateRuleId, UpsertSeasonRateRuleCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.SeasonRateRules
            SET RoomTypeId = @RoomTypeId,
                RatePlanId = @RatePlanId,
                AdjustmentType = @AdjustmentType,
                AdjustmentValue = @AdjustmentValue,
                MinimumStay = @MinimumStay,
                MaximumStay = @MaximumStay,
                StopSell = @StopSell,
                ClosedToArrival = @ClosedToArrival,
                ClosedToDeparture = @ClosedToDeparture,
                ApprovalStatus = N'Draft',
                ApprovedBy = NULL,
                ApprovedOnUtc = NULL,
                AppliedOnUtc = NULL,
                Status = @Status
            WHERE SeasonRateRuleId = @SeasonRateRuleId
              AND SeasonId = @SeasonId
              AND HotelId = @HotelId;
            """,
            new
            {
                SeasonRateRuleId = seasonRateRuleId,
                command.SeasonId,
                command.HotelId,
                command.RoomTypeId,
                command.RatePlanId,
                command.AdjustmentType,
                command.AdjustmentValue,
                command.MinimumStay,
                command.MaximumStay,
                command.StopSell,
                command.ClosedToArrival,
                command.ClosedToDeparture,
                command.Status
            },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<bool> DeleteSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.SeasonRateRules SET Status = N'Inactive' WHERE SeasonRateRuleId = @SeasonRateRuleId AND HotelId = @HotelId;",
            new { HotelId = hotelId, SeasonRateRuleId = seasonRateRuleId },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<bool> UpdateSeasonRateRuleApprovalStatusAsync(Guid hotelId, Guid seasonRateRuleId, string approvalStatus, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.SeasonRateRules
            SET ApprovalStatus = @ApprovalStatus,
                ApprovedBy = CASE WHEN @ApprovalStatus = N'Approved' THEN @ActorId ELSE ApprovedBy END,
                ApprovedOnUtc = CASE WHEN @ApprovalStatus = N'Approved' THEN SYSUTCDATETIME() ELSE ApprovedOnUtc END,
                AppliedOnUtc = CASE WHEN @ApprovalStatus = N'Applied' THEN SYSUTCDATETIME() ELSE AppliedOnUtc END
            WHERE SeasonRateRuleId = @SeasonRateRuleId
              AND HotelId = @HotelId;
            """,
            new { HotelId = hotelId, SeasonRateRuleId = seasonRateRuleId, ApprovalStatus = approvalStatus, ActorId = actorId },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<int> ApplyApprovedSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var affectedRows = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
                """
                DECLARE @AffectedRows INT = 0;

                ;WITH RuleContext AS
                (
                    SELECT *
                    FROM dbo.SeasonRateRules
                    WHERE SeasonRateRuleId = @SeasonRateRuleId
                      AND HotelId = @HotelId
                      AND ApprovalStatus = N'Approved'
                      AND Status = N'Active'
                )
                UPDATE calendar
                SET BaseRate =
                    CASE rule.AdjustmentType
                        WHEN N'FixedIncrease' THEN calendar.BaseRate + rule.AdjustmentValue
                        WHEN N'FixedDecrease' THEN CASE WHEN calendar.BaseRate - rule.AdjustmentValue < 0 THEN 0 ELSE calendar.BaseRate - rule.AdjustmentValue END
                        WHEN N'PercentageIncrease' THEN ROUND(calendar.BaseRate * (1 + (rule.AdjustmentValue / 100.0)), 2)
                        WHEN N'PercentageDecrease' THEN CASE WHEN calendar.BaseRate * (1 - (rule.AdjustmentValue / 100.0)) < 0 THEN 0 ELSE ROUND(calendar.BaseRate * (1 - (rule.AdjustmentValue / 100.0)), 2) END
                        WHEN N'OverrideRate' THEN rule.AdjustmentValue
                        ELSE calendar.BaseRate
                    END,
                    MinimumStayNights = COALESCE(rule.MinimumStay, calendar.MinimumStayNights),
                    MaximumStayNights = COALESCE(rule.MaximumStay, calendar.MaximumStayNights),
                    StopSell = rule.StopSell,
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                FROM dbo.RoomRateCalendars calendar
                JOIN RuleContext rule ON rule.HotelId = calendar.HotelId
                JOIN dbo.SeasonDateRanges ranges ON ranges.SeasonId = rule.SeasonId
                WHERE ranges.Status = N'Active'
                  AND calendar.Status = N'Active'
                  AND calendar.RateDate >= ranges.FromDate
                  AND calendar.RateDate < ranges.ToDate
                  AND (
                      (ranges.AppliesToWeekdays = 1 AND DATEDIFF(DAY, '19000101', calendar.RateDate) % 7 BETWEEN 0 AND 4)
                      OR (ranges.AppliesToWeekends = 1 AND DATEDIFF(DAY, '19000101', calendar.RateDate) % 7 IN (5, 6))
                  )
                  AND (rule.RoomTypeId IS NULL OR calendar.RoomTypeId = rule.RoomTypeId)
                  AND (rule.RatePlanId IS NULL OR calendar.RatePlanId = rule.RatePlanId);

                SET @AffectedRows = @@ROWCOUNT;

                UPDATE dbo.SeasonRateRules
                SET ApprovalStatus = N'Applied',
                    AppliedOnUtc = SYSUTCDATETIME()
                WHERE SeasonRateRuleId = @SeasonRateRuleId
                  AND HotelId = @HotelId
                  AND ApprovalStatus = N'Approved';

                SELECT @AffectedRows;
                """,
                new { HotelId = hotelId, SeasonRateRuleId = seasonRateRuleId, ActorId = actorId },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return affectedRows;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static async Task InsertHolidayCalendarItemAsync(
        IDbConnection connection,
        IDbTransaction? transaction,
        Guid itemId,
        UpsertHolidayCalendarItemCommand command,
        Guid? importBatchId,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.HolidayCalendarItems
            (
                HolidayCalendarItemId, HolidayCalendarId, HolidayDate, HolidayName, HolidayNameLocal,
                HolidayType, IsFullDay, StartTime, EndTime, DemandLevel, DisplayColor, IconName,
                IsPublicHoliday, IsRateImpact, Notes, Status, ReviewStatus, ImportBatchId, CreatedBy, CreatedOnUtc
            )
            VALUES
            (
                @HolidayCalendarItemId, @HolidayCalendarId, @HolidayDate, @HolidayName, @HolidayNameLocal,
                @HolidayType, @IsFullDay, @StartTime, @EndTime, @DemandLevel, @DisplayColor, @IconName,
                @IsPublicHoliday, @IsRateImpact, @Notes, @Status, @ReviewStatus, @ImportBatchId, @ActorId, SYSUTCDATETIME()
            );
            """,
            new
            {
                HolidayCalendarItemId = itemId,
                command.HolidayCalendarId,
                command.HolidayDate,
                command.HolidayName,
                command.HolidayNameLocal,
                command.HolidayType,
                command.IsFullDay,
                command.StartTime,
                command.EndTime,
                command.DemandLevel,
                command.DisplayColor,
                command.IconName,
                command.IsPublicHoliday,
                command.IsRateImpact,
                command.Notes,
                command.Status,
                command.ReviewStatus,
                ImportBatchId = importBatchId,
                command.ActorId
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<HolidayCalendarItemRecord> GetHolidayCalendarItemAsync(IDbConnection connection, Guid itemId, IDbTransaction? transaction, CancellationToken cancellationToken) =>
        await connection.QuerySingleAsync<HolidayCalendarItemRecord>(new CommandDefinition(
            """
            SELECT HolidayCalendarItemId, HolidayCalendarId, HolidayDate, HolidayName, HolidayNameLocal,
                   HolidayType, IsFullDay, StartTime, EndTime, DemandLevel, DisplayColor, IconName,
                   IsPublicHoliday, IsRateImpact, Notes, Status, ReviewStatus
            FROM dbo.HolidayCalendarItems
            WHERE HolidayCalendarItemId = @HolidayCalendarItemId;
            """,
            new { HolidayCalendarItemId = itemId },
            transaction,
            cancellationToken: cancellationToken));
}
