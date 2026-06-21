using System.Data;
using System.Globalization;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class ReportsDashboardRepository : IReportsDashboardRepository
{
    private readonly IDbConnectionFactory _db;

    public ReportsDashboardRepository(IDbConnectionFactory db) => _db = db;

    public async Task<ManagementDashboardResult> GetManagementDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            var demandScope = await ResolveDemandCalendarScopeAsync(
                connection,
                command.HotelId,
                command.FromDate,
                command.ToDate,
                command.OverlayType,
                command.DemandLevel,
                includeWarnings: true,
                cancellationToken);

            using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_Dashboard_Management",
                new { command.HotelId, command.LanguageCode, command.FromDate, command.ToDate },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            var result = new ManagementDashboardResult
            {
                HotelId = command.HotelId,
                FromDate = command.FromDate,
                ToDate = command.ToDate,
                Summary = await multi.ReadSingleOrDefaultAsync<ManagementDashboardSummaryResult>() ?? new ManagementDashboardSummaryResult(),
                RevenueTrend = (await multi.ReadAsync<RevenueTrendResult>()).ToList(),
                OccupancyTrend = (await multi.ReadAsync<OccupancyTrendResult>()).ToList(),
                BookingSourceBreakdown = (await multi.ReadAsync<BookingSourceBreakdownResult>()).ToList(),
                RoomTypePerformance = (await multi.ReadAsync<RoomTypePerformanceResult>()).ToList(),
                DemandWarnings = demandScope.Warnings
            };

            if (HasDemandCalendarFilter(command))
            {
                ApplyDemandCalendarFilter(result, demandScope);
            }

            return result;
        }
        catch (SqlException ex) when (IsSqlCancellation(ex, cancellationToken))
        {
            throw DashboardCancelled(ex, cancellationToken);
        }
    }

    public async Task<FrontDeskDashboardResult> GetFrontDeskDashboardAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_Dashboard_FrontDesk",
                new { command.HotelId, command.LanguageCode, command.BusinessDate },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            return new FrontDeskDashboardResult
            {
                HotelId = command.HotelId,
                BusinessDate = command.BusinessDate,
                Summary = await multi.ReadSingleOrDefaultAsync<FrontDeskDashboardSummaryResult>() ?? new FrontDeskDashboardSummaryResult(),
                Arrivals = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
                Departures = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
                InHouseGuests = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
                DirtyRooms = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
                PendingPayments = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
                MaintenanceAlerts = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList()
            };
        }
        catch (SqlException ex) when (IsSqlCancellation(ex, cancellationToken))
        {
            throw DashboardCancelled(ex, cancellationToken);
        }
    }

    public async Task<RevenueDashboardResult> GetRevenueDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            var demandScope = await ResolveDemandCalendarScopeAsync(
                connection,
                command.HotelId,
                command.FromDate,
                command.ToDate,
                command.OverlayType,
                command.DemandLevel,
                includeWarnings: true,
                cancellationToken);

            using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_Dashboard_Revenue",
                new { command.HotelId, command.LanguageCode, command.FromDate, command.ToDate, command.GroupBy },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            var result = new RevenueDashboardResult
            {
                HotelId = command.HotelId,
                FromDate = command.FromDate,
                ToDate = command.ToDate,
                GroupBy = command.GroupBy,
                Summary = await multi.ReadSingleOrDefaultAsync<RevenueDashboardSummaryResult>() ?? new RevenueDashboardSummaryResult(),
                RevenueTrend = (await multi.ReadAsync<RevenueTrendResult>()).ToList(),
                PaymentMethodSplit = (await multi.ReadAsync<PaymentMethodSplitResult>()).ToList(),
                DemandWarnings = demandScope.Warnings
            };

            if (HasDemandCalendarFilter(command))
            {
                ApplyDemandCalendarFilter(result, demandScope);
            }

            return result;
        }
        catch (SqlException ex) when (IsSqlCancellation(ex, cancellationToken))
        {
            throw DashboardCancelled(ex, cancellationToken);
        }
    }

    public async Task<ReportsHousekeepingDashboardSummaryResult> GetHousekeepingSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            var result = await connection.QuerySingleOrDefaultAsync<ReportsHousekeepingDashboardSummaryResult>(new CommandDefinition(
                "dbo.sp_Dashboard_HousekeepingSummary",
                new { command.HotelId, command.BusinessDate },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            return result ?? new ReportsHousekeepingDashboardSummaryResult { HotelId = command.HotelId, BusinessDate = command.BusinessDate };
        }
        catch (SqlException ex) when (IsSqlCancellation(ex, cancellationToken))
        {
            throw DashboardCancelled(ex, cancellationToken);
        }
    }

    public async Task<MaintenanceDashboardSummaryResult> GetMaintenanceSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            var result = await connection.QuerySingleOrDefaultAsync<MaintenanceDashboardSummaryResult>(new CommandDefinition(
                "dbo.sp_Dashboard_MaintenanceSummary",
                new { command.HotelId, command.BusinessDate },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            return result ?? new MaintenanceDashboardSummaryResult { HotelId = command.HotelId, BusinessDate = command.BusinessDate };
        }
        catch (SqlException ex) when (IsSqlCancellation(ex, cancellationToken))
        {
            throw DashboardCancelled(ex, cancellationToken);
        }
    }

    public async Task<ReportAggregationRunResult> AggregateDailyHotelStatisticsAsync(ReportAggregationCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var businessStartUtc = command.BusinessStartUtc == default
            ? DateTime.SpecifyKind(command.BusinessDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc)
            : command.BusinessStartUtc;
        var businessEndUtc = command.BusinessEndUtc == default
            ? businessStartUtc.AddDays(1)
            : command.BusinessEndUtc;

        return await connection.QueryFirstAsync<ReportAggregationRunResult>(new CommandDefinition(
            "dbo.sp_Report_AggregateDailyHotelStatistics",
            new { command.BusinessDate, BusinessStartUtc = businessStartUtc, BusinessEndUtc = businessEndUtc },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<ReportDefinitionResult>> GetReportDefinitionsAsync(ReportDefinitionsCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<ReportDefinitionResult>(new CommandDefinition(
            "dbo.sp_Report_GetDefinitions",
            new { command.LanguageCode, command.Category, command.ActiveOnly },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<ReportResult?> ExecuteReportAsync(ReportCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _db.CreateConnection();
            var hasDemandCalendarFilter = HasDemandCalendarFilter(command);
            var procedurePageNumber = hasDemandCalendarFilter ? 1 : command.PageNumber;
            var procedurePageSize = hasDemandCalendarFilter ? 200 : command.PageSize;
            var demandScope = hasDemandCalendarFilter && command.HotelId.HasValue
                ? await ResolveDemandCalendarScopeAsync(
                    connection,
                    command.HotelId.Value,
                    command.FromDate ?? DateOnly.FromDateTime(DateTime.UtcNow.Date),
                    command.ToDate ?? command.FromDate ?? DateOnly.FromDateTime(DateTime.UtcNow.Date),
                    command.OverlayType,
                    command.DemandLevel,
                    includeWarnings: false,
                    cancellationToken)
                : DemandCalendarScope.Empty;

            using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_Report_Execute",
                new
                {
                    command.ReportCode,
                    command.LanguageCode,
                    command.HotelId,
                    command.FromDate,
                    command.ToDate,
                    command.DateType,
                    command.BookingStatus,
                    command.PaymentStatus,
                    command.RoomTypeId,
                    command.BookingSourceId,
                    command.PaymentMethodId,
                    command.SearchText,
                    PageNumber = procedurePageNumber,
                    PageSize = procedurePageSize,
                    command.SortBy,
                    command.SortDirection
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            var header = await multi.ReadSingleOrDefaultAsync<ReportHeaderRow>();
            if (header is null)
            {
                return null;
            }

            var summary = await multi.ReadSingleOrDefaultAsync<ReportSummaryResult>() ?? new ReportSummaryResult();
            var columns = (await multi.ReadAsync<ReportColumnResult>()).ToList();
            var dynamicRows = (await multi.ReadAsync()).ToList();
            var rows = dynamicRows.Select(ToDictionary).ToList();
            if (hasDemandCalendarFilter)
            {
                rows = FilterReportRows(rows, demandScope).ToList();
                summary = BuildReportSummary(rows);
            }

            return new ReportResult
            {
                ReportCode = header.ReportCode,
                ReportName = header.ReportName,
                ReportCategory = header.ReportCategory,
                Summary = summary,
                Columns = columns,
                Rows = hasDemandCalendarFilter ? PageRows(rows, command).ToList() : rows,
                TotalCount = hasDemandCalendarFilter ? rows.Count : summary.TotalRecords,
                PageNumber = command.PageNumber,
                PageSize = command.PageSize,
                SortBy = command.SortBy,
                SortDirection = command.SortDirection
            };
        }
        catch (SqlException ex) when (IsSqlCancellation(ex, cancellationToken))
        {
            throw new OperationCanceledException("Report execution was cancelled.", ex, cancellationToken);
        }
    }

    public async Task<ReportExportResult?> CreateExportAsync(ReportExportCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ReportExportResult>(new CommandDefinition(
            "dbo.sp_Report_CreateExportHistory",
            new
            {
                command.ReportCode,
                command.HotelId,
                command.LanguageCode,
                command.ExportFormat,
                command.FilterJson,
                command.FileName,
                command.RequestedBy
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private static bool HasDemandCalendarFilter(DashboardDateRangeCommand command) =>
        !string.IsNullOrWhiteSpace(command.OverlayType) || !string.IsNullOrWhiteSpace(command.DemandLevel);

    private static bool HasDemandCalendarFilter(ReportCommand command) =>
        !string.IsNullOrWhiteSpace(command.OverlayType) || !string.IsNullOrWhiteSpace(command.DemandLevel);

    private static async Task<DemandCalendarScope> ResolveDemandCalendarScopeAsync(
        IDbConnection connection,
        Guid hotelId,
        DateOnly fromDate,
        DateOnly toDate,
        string? overlayType,
        string? demandLevel,
        bool includeWarnings,
        CancellationToken cancellationToken)
    {
        var rows = (await connection.QueryAsync<PlannerOverlayRecord>(new CommandDefinition(
            "dbo.sp_PlannerOverlays_Get",
            new
            {
                HotelId = hotelId,
                FromDate = fromDate,
                ToDate = toDate,
                IncludeHolidays = true,
                IncludeSeasons = true,
                IncludeEvents = true,
                IncludeRateRules = true
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        if (string.IsNullOrWhiteSpace(overlayType) || overlayType.Equals("LongWeekend", StringComparison.OrdinalIgnoreCase))
        {
            rows.AddRange(BuildLongWeekendOverlays(fromDate, toDate, rows));
        }
        if (string.IsNullOrWhiteSpace(overlayType) || overlayType.Equals("Weekend", StringComparison.OrdinalIgnoreCase))
        {
            rows.AddRange(BuildWeekendOverlays(fromDate, toDate));
        }

        var filteredRows = rows
            .Where(row => MatchesDemandCalendarFilter(row, overlayType, demandLevel))
            .ToList();
        var dates = ExpandOverlayDates(filteredRows, fromDate, toDate).ToHashSet();
        var warnings = includeWarnings
            ? await BuildDemandWarningsAsync(connection, hotelId, fromDate, toDate, filteredRows, cancellationToken)
            : Array.Empty<DemandCalendarWarningResult>();

        return new DemandCalendarScope(dates, warnings);
    }

    private static bool MatchesDemandCalendarFilter(PlannerOverlayRecord row, string? overlayType, string? demandLevel)
    {
        if (!string.IsNullOrWhiteSpace(overlayType) && !row.OverlayType.Equals(overlayType, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return string.IsNullOrWhiteSpace(demandLevel) || row.DemandLevel.Equals(demandLevel, StringComparison.OrdinalIgnoreCase);
    }

    private static IEnumerable<DateOnly> ExpandOverlayDates(IEnumerable<PlannerOverlayRecord> rows, DateOnly fromDate, DateOnly toDate)
    {
        foreach (var row in rows)
        {
            if (row.Date.HasValue)
            {
                if (row.Date.Value >= fromDate && row.Date.Value <= toDate)
                {
                    yield return row.Date.Value;
                }

                continue;
            }

            if (!row.FromDate.HasValue || !row.ToDate.HasValue)
            {
                continue;
            }

            var current = row.FromDate.Value < fromDate ? fromDate : row.FromDate.Value;
            var exclusiveEnd = row.ToDate.Value > toDate.AddDays(1) ? toDate.AddDays(1) : row.ToDate.Value;
            while (current < exclusiveEnd)
            {
                yield return current;
                current = current.AddDays(1);
            }
        }
    }

    private static IEnumerable<PlannerOverlayRecord> BuildLongWeekendOverlays(DateOnly fromDate, DateOnly toDate, IReadOnlyList<PlannerOverlayRecord> existingRows)
    {
        var holidayDates = existingRows
            .Where(row => row.Date.HasValue && row.OverlayType is "Holiday" or "Event")
            .Select(row => row.Date!.Value)
            .Distinct()
            .ToList();

        var dates = new SortedSet<DateOnly>();
        foreach (var holiday in holidayDates)
        {
            if (holiday.DayOfWeek == DayOfWeek.Friday)
            {
                AddDateRange(holiday, holiday.AddDays(2), dates);
            }
            else if (holiday.DayOfWeek == DayOfWeek.Monday)
            {
                AddDateRange(holiday.AddDays(-2), holiday, dates);
            }
            else if (holiday.DayOfWeek == DayOfWeek.Thursday)
            {
                AddDateRange(holiday, holiday.AddDays(3), dates);
            }
        }

        foreach (var date in dates.Where(date => date >= fromDate && date <= toDate))
        {
            yield return new PlannerOverlayRecord
            {
                Date = date,
                OverlayType = "LongWeekend",
                Title = "Long Weekend",
                DemandLevel = "High",
                DisplayColor = "#EDE9FE",
                IconName = "calendar-range",
                Priority = 180,
                IsRateImpact = true,
                Tooltip = "Holiday and weekend demand pattern detected.",
                Source = "ComputedLongWeekend"
            };
        }
    }

    private static IEnumerable<PlannerOverlayRecord> BuildWeekendOverlays(DateOnly fromDate, DateOnly toDate)
    {
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                continue;
            }

            yield return new PlannerOverlayRecord
            {
                Date = date,
                OverlayType = "Weekend",
                Title = "Weekend",
                DemandLevel = "Normal",
                DisplayColor = "#F1F5F9",
                IconName = "calendar-days",
                Priority = 100,
                Tooltip = "Weekend demand marker.",
                Source = "ComputedWeekend"
            };
        }
    }

    private static void AddDateRange(DateOnly fromDate, DateOnly toDate, ISet<DateOnly> dates)
    {
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            dates.Add(date);
        }
    }

    private static async Task<IReadOnlyList<DemandCalendarWarningResult>> BuildDemandWarningsAsync(
        IDbConnection connection,
        Guid hotelId,
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyList<PlannerOverlayRecord> filteredRows,
        CancellationToken cancellationToken)
    {
        var highDemandRows = filteredRows
            .Where(row => row.DemandLevel.Equals("High", StringComparison.OrdinalIgnoreCase) || row.DemandLevel.Equals("Peak", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (highDemandRows.Count == 0)
        {
            return Array.Empty<DemandCalendarWarningResult>();
        }

        var lowInventory = (await connection.QueryAsync<LowInventoryRow>(new CommandDefinition(
            """
            SELECT InventoryDate AS [Date],
                   SUM(TotalRooms) AS TotalRooms,
                   SUM(TotalRooms - BookedRooms - BlockedRooms) AS AvailableRooms,
                   MAX(CASE WHEN StopSell = 1 THEN 1 ELSE 0 END) AS HasStopSell
            FROM dbo.RoomInventories
            WHERE HotelId = @HotelId
              AND InventoryDate BETWEEN @FromDate AND @ToDate
              AND Status = N'Active'
            GROUP BY InventoryDate
            HAVING SUM(TotalRooms) > 0
               AND (
                   SUM(TotalRooms - BookedRooms - BlockedRooms) <= CASE WHEN SUM(TotalRooms) <= 10 THEN 1 ELSE CEILING(SUM(TotalRooms) * 0.1) END
                   OR MAX(CASE WHEN StopSell = 1 THEN 1 ELSE 0 END) = 1
               );
            """,
            new { HotelId = hotelId, FromDate = fromDate, ToDate = toDate },
            cancellationToken: cancellationToken))).ToDictionary(row => row.Date);

        var warningDates = ExpandOverlayDates(highDemandRows, fromDate, toDate)
            .Distinct()
            .OrderBy(date => date)
            .Take(14)
            .ToList();
        var warnings = new List<DemandCalendarWarningResult>();
        foreach (var date in warningDates)
        {
            var rowsForDate = highDemandRows
                .Where(row => OverlayCoversDate(row, date))
                .OrderByDescending(row => row.Priority)
                .ToList();
            if (rowsForDate.Count == 0)
            {
                continue;
            }

            var primary = rowsForDate[0];
            if (!rowsForDate.Any(HasRateGuidance))
            {
                warnings.Add(new DemandCalendarWarningResult
                {
                    Date = date,
                    WarningType = "MissingRateGuidance",
                    Title = $"{primary.Title}: missing rate guidance",
                    Message = "High-demand date has no active season rate guidance. Review rates before inventory tightens.",
                    DemandLevel = primary.DemandLevel,
                    OverlayType = primary.OverlayType,
                    Source = primary.Source
                });
            }

            if (lowInventory.TryGetValue(date, out var inventory))
            {
                warnings.Add(new DemandCalendarWarningResult
                {
                    Date = date,
                    WarningType = "LowInventory",
                    Title = $"{primary.Title}: low inventory",
                    Message = inventory.HasStopSell
                        ? "A stop-sell flag is active on a high-demand date. Review availability and channel restrictions."
                        : "Available rooms are below the high-demand threshold. Review inventory and staffing plans.",
                    DemandLevel = primary.DemandLevel,
                    OverlayType = primary.OverlayType,
                    Source = primary.Source,
                    AvailableRooms = inventory.AvailableRooms,
                    TotalRooms = inventory.TotalRooms
                });
            }
        }

        return warnings;
    }

    private static bool OverlayCoversDate(PlannerOverlayRecord row, DateOnly date)
    {
        if (row.Date.HasValue)
        {
            return row.Date.Value == date;
        }

        return row.FromDate.HasValue && row.ToDate.HasValue && row.FromDate.Value <= date && date < row.ToDate.Value;
    }

    private static bool HasRateGuidance(PlannerOverlayRecord row) =>
        !string.IsNullOrWhiteSpace(row.RateRuleSummary) || row.MinimumStay.HasValue;

    private static void ApplyDemandCalendarFilter(ManagementDashboardResult result, DemandCalendarScope scope)
    {
        var revenueTrend = result.RevenueTrend.Where(item => scope.Dates.Contains(item.BusinessDate)).ToList();
        var occupancyTrend = result.OccupancyTrend.Where(item => scope.Dates.Contains(item.BusinessDate)).ToList();

        result.RevenueTrend = revenueTrend;
        result.OccupancyTrend = occupancyTrend;
        result.Summary.RoomRevenue = revenueTrend.Sum(item => item.RoomRevenue);
        result.Summary.ExtraRevenue = revenueTrend.Sum(item => item.ExtraRevenue);
        result.Summary.TotalRevenue = revenueTrend.Sum(item => item.TotalRevenue);

        var availableRoomBase = occupancyTrend.Sum(item => item.TotalRooms - item.BlockedRooms);
        var bookedRooms = occupancyTrend.Sum(item => item.BookedRooms);
        result.Summary.OccupancyPercentage = availableRoomBase == 0 ? 0 : decimal.Round(bookedRooms * 100m / availableRoomBase, 2);
        result.Summary.AverageDailyRate = bookedRooms == 0 ? 0 : decimal.Round(result.Summary.RoomRevenue / bookedRooms, 2);
        result.Summary.RevenuePerAvailableRoom = availableRoomBase == 0 ? 0 : decimal.Round(result.Summary.RoomRevenue / availableRoomBase, 2);
    }

    private static void ApplyDemandCalendarFilter(RevenueDashboardResult result, DemandCalendarScope scope)
    {
        var revenueTrend = result.RevenueTrend.Where(item => scope.Dates.Contains(item.BusinessDate)).ToList();

        result.RevenueTrend = revenueTrend;
        result.Summary.RoomRevenue = revenueTrend.Sum(item => item.RoomRevenue);
        result.Summary.ExtraRevenue = revenueTrend.Sum(item => item.ExtraRevenue);
        result.Summary.TaxAmount = revenueTrend.Sum(item => item.TaxAmount);
        result.Summary.InvoiceRevenue = revenueTrend.Sum(item => item.TotalRevenue);
    }

    private static IEnumerable<Dictionary<string, object?>> FilterReportRows(IEnumerable<Dictionary<string, object?>> rows, DemandCalendarScope scope) =>
        rows.Where(row => TryGetReportDate(row, out var date) && scope.Dates.Contains(date));

    private static IEnumerable<Dictionary<string, object?>> PageRows(IReadOnlyList<Dictionary<string, object?>> rows, ReportCommand command) =>
        rows.Skip((Math.Max(1, command.PageNumber) - 1) * command.PageSize).Take(command.PageSize);

    private static ReportSummaryResult BuildReportSummary(IReadOnlyList<Dictionary<string, object?>> rows) => new()
    {
        TotalRecords = rows.Count,
        TotalAmount = rows.Sum(row => ValueAsDecimal(row, "totalAmount")),
        TotalPaid = rows.Sum(row => ValueAsDecimal(row, "paidAmount")),
        TotalBalance = rows.Sum(row => ValueAsDecimal(row, "balanceAmount"))
    };

    private static bool TryGetReportDate(IReadOnlyDictionary<string, object?> row, out DateOnly date)
    {
        foreach (var key in ReportDateKeys)
        {
            if (row.TryGetValue(key, out var value) && TryValueAsDate(value, out date))
            {
                return true;
            }
        }

        date = default;
        return false;
    }

    private static bool TryValueAsDate(object? value, out DateOnly date)
    {
        switch (value)
        {
            case DateOnly dateOnly:
                date = dateOnly;
                return true;
            case DateTime dateTime:
                date = DateOnly.FromDateTime(dateTime);
                return true;
            case string text when DateOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed):
                date = parsed;
                return true;
            default:
                date = default;
                return false;
        }
    }

    private static decimal ValueAsDecimal(IReadOnlyDictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) && value is not null
            ? Convert.ToDecimal(value, CultureInfo.InvariantCulture)
            : 0m;

    private static Dictionary<string, object?> ToDictionary(dynamic row)
    {
        var dictionary = (IDictionary<string, object>)row;
        return dictionary.ToDictionary(pair => ToCamelCase(pair.Key), pair => (object?)pair.Value);
    }

    private static string ToCamelCase(string value) =>
        string.IsNullOrWhiteSpace(value) || char.IsLower(value[0])
            ? value
            : char.ToLowerInvariant(value[0]) + value[1..];

    private static bool IsSqlCancellation(SqlException exception, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested || IsOperationCancelledMessage(exception.Message))
        {
            return true;
        }

        foreach (SqlError error in exception.Errors)
        {
            if (IsOperationCancelledMessage(error.Message))
            {
                return true;
            }
        }

        return false;
    }

    private static OperationCanceledException DashboardCancelled(SqlException exception, CancellationToken cancellationToken) =>
        new("Dashboard execution was cancelled.", exception, cancellationToken);

    private static bool IsOperationCancelledMessage(string message) =>
        message.Contains("Operation cancelled by user", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("Operation canceled by user", StringComparison.OrdinalIgnoreCase);

    private static readonly string[] ReportDateKeys =
    [
        "reportDate",
        "businessDate",
        "stayDate",
        "inventoryDate",
        "invoiceDate",
        "paymentDate",
        "checkInDate",
        "checkoutDate"
    ];

    private sealed class DemandCalendarScope
    {
        public static readonly DemandCalendarScope Empty = new(new HashSet<DateOnly>(), Array.Empty<DemandCalendarWarningResult>());

        public DemandCalendarScope(IReadOnlySet<DateOnly> dates, IReadOnlyList<DemandCalendarWarningResult> warnings)
        {
            Dates = dates;
            Warnings = warnings;
        }

        public IReadOnlySet<DateOnly> Dates { get; }
        public IReadOnlyList<DemandCalendarWarningResult> Warnings { get; }
    }

    private sealed class LowInventoryRow
    {
        public DateOnly Date { get; set; }
        public int TotalRooms { get; set; }
        public int AvailableRooms { get; set; }
        public bool HasStopSell { get; set; }
    }

    private sealed class ReportHeaderRow
    {
        public string ReportCode { get; set; } = string.Empty;
        public string ReportName { get; set; } = string.Empty;
        public string ReportCategory { get; set; } = string.Empty;
    }
}
