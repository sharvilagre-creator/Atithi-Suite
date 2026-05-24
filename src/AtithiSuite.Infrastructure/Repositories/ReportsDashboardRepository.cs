using System.Data;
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
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_Dashboard_Management",
            new { command.HotelId, command.LanguageCode, command.FromDate, command.ToDate },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return new ManagementDashboardResult
        {
            HotelId = command.HotelId,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            Summary = await multi.ReadFirstOrDefaultAsync<ManagementDashboardSummaryResult>() ?? new ManagementDashboardSummaryResult(),
            RevenueTrend = (await multi.ReadAsync<RevenueTrendResult>()).ToList(),
            OccupancyTrend = (await multi.ReadAsync<OccupancyTrendResult>()).ToList(),
            BookingSourceBreakdown = (await multi.ReadAsync<BookingSourceBreakdownResult>()).ToList(),
            RoomTypePerformance = (await multi.ReadAsync<RoomTypePerformanceResult>()).ToList()
        };
    }

    public async Task<FrontDeskDashboardResult> GetFrontDeskDashboardAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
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
            Summary = await multi.ReadFirstOrDefaultAsync<FrontDeskDashboardSummaryResult>() ?? new FrontDeskDashboardSummaryResult(),
            Arrivals = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
            Departures = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
            InHouseGuests = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
            DirtyRooms = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
            PendingPayments = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList(),
            MaintenanceAlerts = (await multi.ReadAsync<DashboardPanelItemResult>()).ToList()
        };
    }

    public async Task<RevenueDashboardResult> GetRevenueDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_Dashboard_Revenue",
            new { command.HotelId, command.LanguageCode, command.FromDate, command.ToDate, command.GroupBy },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return new RevenueDashboardResult
        {
            HotelId = command.HotelId,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            GroupBy = command.GroupBy,
            Summary = await multi.ReadFirstOrDefaultAsync<RevenueDashboardSummaryResult>() ?? new RevenueDashboardSummaryResult(),
            RevenueTrend = (await multi.ReadAsync<RevenueTrendResult>()).ToList(),
            PaymentMethodSplit = (await multi.ReadAsync<PaymentMethodSplitResult>()).ToList()
        };
    }

    public async Task<ReportsHousekeepingDashboardSummaryResult> GetHousekeepingSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var result = await connection.QueryFirstOrDefaultAsync<ReportsHousekeepingDashboardSummaryResult>(new CommandDefinition(
            "dbo.sp_Dashboard_HousekeepingSummary",
            new { command.HotelId, command.BusinessDate },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return result ?? new ReportsHousekeepingDashboardSummaryResult { HotelId = command.HotelId, BusinessDate = command.BusinessDate };
    }

    public async Task<MaintenanceDashboardSummaryResult> GetMaintenanceSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var result = await connection.QueryFirstOrDefaultAsync<MaintenanceDashboardSummaryResult>(new CommandDefinition(
            "dbo.sp_Dashboard_MaintenanceSummary",
            new { command.HotelId, command.BusinessDate },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return result ?? new MaintenanceDashboardSummaryResult { HotelId = command.HotelId, BusinessDate = command.BusinessDate };
    }

    public async Task<ReportAggregationRunResult> AggregateDailyHotelStatisticsAsync(ReportAggregationCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryFirstAsync<ReportAggregationRunResult>(new CommandDefinition(
            "dbo.sp_Report_AggregateDailyHotelStatistics",
            new { command.BusinessDate },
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
                    command.PageNumber,
                    command.PageSize,
                    command.SortBy,
                    command.SortDirection
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            var header = await multi.ReadFirstOrDefaultAsync<ReportHeaderRow>();
            if (header is null)
            {
                return null;
            }

            var summary = await multi.ReadFirstOrDefaultAsync<ReportSummaryResult>() ?? new ReportSummaryResult();
            var columns = (await multi.ReadAsync<ReportColumnResult>()).ToList();
            var dynamicRows = (await multi.ReadAsync()).ToList();
            var rows = dynamicRows.Select(ToDictionary).ToList();

            return new ReportResult
            {
                ReportCode = header.ReportCode,
                ReportName = header.ReportName,
                ReportCategory = header.ReportCategory,
                Summary = summary,
                Columns = columns,
                Rows = rows,
                TotalCount = summary.TotalRecords,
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
        return await connection.QueryFirstOrDefaultAsync<ReportExportResult>(new CommandDefinition(
            "dbo.sp_Report_CreateExportHistory",
            new
            {
                command.ReportCode,
                command.HotelId,
                command.ExportFormat,
                command.FilterJson,
                command.FileName,
                command.RequestedBy
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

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

    private static bool IsOperationCancelledMessage(string message) =>
        message.Contains("Operation cancelled by user", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("Operation canceled by user", StringComparison.OrdinalIgnoreCase);

    private sealed class ReportHeaderRow
    {
        public string ReportCode { get; set; } = string.Empty;
        public string ReportName { get; set; } = string.Empty;
        public string ReportCategory { get; set; } = string.Empty;
    }
}
