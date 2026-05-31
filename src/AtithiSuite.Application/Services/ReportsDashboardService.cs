using System.Globalization;
using System.Text.Json;
using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.DTOs.Reports;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IReportsDashboardService
{
    Task<ManagementDashboardResponse> GetManagementDashboardAsync(Guid hotelId, DashboardDateRangeQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<FrontDeskDashboardResponse> GetFrontDeskDashboardAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<RevenueDashboardResponse> GetRevenueDashboardAsync(Guid hotelId, DashboardDateRangeQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingDashboardSummaryResponse> GetHousekeepingSummaryAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<MaintenanceDashboardSummaryResponse> GetMaintenanceSummaryAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReportDefinitionDto>> GetReportDefinitionsAsync(ReportDefinitionsQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<ReportResultDto> ExecuteReportAsync(string reportCode, ReportQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<ReportExportResponse> CreateExportAsync(string reportCode, ReportExportRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class ReportsDashboardService : IReportsDashboardService
{
    private static readonly HashSet<string> DashboardGroupByValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "day",
        "week",
        "month"
    };

    private static readonly HashSet<string> ReportCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "Reservation",
        "Occupancy",
        "Revenue",
        "Payment",
        "Invoice",
        "Tax",
        "Guest",
        "Housekeeping",
        "Maintenance",
        "Audit"
    };

    private static readonly HashSet<string> ExportFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "Excel",
        "Pdf",
        "Csv"
    };

    private readonly IReportsDashboardRepository _repository;
    private readonly ILogger<ReportsDashboardService> _logger;
    private readonly IReportLabelLocalizationService _labels;

    public ReportsDashboardService(IReportsDashboardRepository repository, ILogger<ReportsDashboardService> logger, IReportLabelLocalizationService? labels = null)
    {
        _repository = repository;
        _logger = logger;
        _labels = labels ?? new ReportLabelLocalizationService();
    }

    public async Task<ManagementDashboardResponse> GetManagementDashboardAsync(Guid hotelId, DashboardDateRangeQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = BuildDateRangeCommand(hotelId, query, includeGroupBy: false);
        var result = await _repository.GetManagementDashboardAsync(command, cancellationToken);
        return Map(result);
    }

    public async Task<FrontDeskDashboardResponse> GetFrontDeskDashboardAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = BuildBusinessDateCommand(hotelId, query);
        var result = await _repository.GetFrontDeskDashboardAsync(command, cancellationToken);
        return Map(result);
    }

    public async Task<RevenueDashboardResponse> GetRevenueDashboardAsync(Guid hotelId, DashboardDateRangeQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = BuildDateRangeCommand(hotelId, query, includeGroupBy: true);
        var result = await _repository.GetRevenueDashboardAsync(command, cancellationToken);
        return Map(result);
    }

    public async Task<HousekeepingDashboardSummaryResponse> GetHousekeepingSummaryAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = BuildBusinessDateCommand(hotelId, query);
        var result = await _repository.GetHousekeepingSummaryAsync(command, cancellationToken);
        return Map(result);
    }

    public async Task<MaintenanceDashboardSummaryResponse> GetMaintenanceSummaryAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = BuildBusinessDateCommand(hotelId, query);
        var result = await _repository.GetMaintenanceSummaryAsync(command, cancellationToken);
        return Map(result);
    }

    public async Task<IReadOnlyList<ReportDefinitionDto>> GetReportDefinitionsAsync(ReportDefinitionsQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var category = NormalizeOptional(query.Category);
        if (!string.IsNullOrWhiteSpace(category) && !ReportCategories.Contains(category))
        {
            throw new ReportsValidationException("Report definition query is invalid.", Error("category", "Report category is not supported."));
        }

        var definitions = await _repository.GetReportDefinitionsAsync(new ReportDefinitionsCommand
        {
            LanguageCode = CurrentLanguageCode(),
            Category = category,
            ActiveOnly = query.ActiveOnly
        }, cancellationToken);

        return definitions.Select(Map).ToList();
    }

    public async Task<ReportResultDto> ExecuteReportAsync(string reportCode, ReportQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = BuildReportCommand(reportCode, query);
        var result = await _repository.ExecuteReportAsync(command, cancellationToken);
        return result is null
            ? throw new ReportsNotFoundException("Report was not found.")
            : Map(_labels.LocalizeReport(result, command.LanguageCode));
    }

    public async Task<ReportExportResponse> CreateExportAsync(string reportCode, ReportExportRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var code = NormalizeReportCode(reportCode);
        var format = Normalize(request.ExportFormat, "Excel");
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(code)) errors["reportCode"] = ["Report code is required."];
        if (!ExportFormats.Contains(format)) errors["exportFormat"] = ["Export format must be Excel, Pdf, or Csv."];

        var filters = request.Filters ?? new ReportQuery();
        if (request.HotelId.HasValue && !filters.HotelId.HasValue)
        {
            filters.HotelId = request.HotelId.Value;
        }

        if (filters.FromDate.HasValue && filters.ToDate.HasValue && filters.ToDate.Value < filters.FromDate.Value)
        {
            errors["toDate"] = ["To date must be on or after from date."];
        }
        var overlayType = NormalizeDemandCalendarChoice(filters.OverlayType, DemandCalendarValues.OverlayTypes, "overlayType", errors);
        var demandLevel = NormalizeDemandCalendarChoice(filters.DemandLevel, DemandCalendarValues.DemandLevels, "demandLevel", errors);
        if ((overlayType is not null || demandLevel is not null) && !filters.HotelId.HasValue)
        {
            errors["hotelId"] = ["Hotel is required when filtering reports by demand calendar."];
        }

        if (errors.Count > 0)
        {
            throw new ReportsValidationException("Report export request is invalid.", errors);
        }

        var extension = format.Equals("Pdf", StringComparison.OrdinalIgnoreCase)
            ? "pdf"
            : format.Equals("Csv", StringComparison.OrdinalIgnoreCase) ? "csv" : "xlsx";

        var languageCode = CurrentLanguageCode();
        var exportFilters = new
        {
            languageCode,
            filters,
            headers = _labels.DocumentLabels("notification", languageCode)
        };

        var result = await _repository.CreateExportAsync(new ReportExportCommand
        {
            ReportCode = code,
            HotelId = filters.HotelId,
            LanguageCode = languageCode,
            ExportFormat = format,
            FilterJson = JsonSerializer.Serialize(exportFilters),
            FileName = $"{code}-{DateTime.UtcNow:yyyyMMddHHmmss}.{extension}",
            RequestedBy = actorId == Guid.Empty ? null : actorId
        }, cancellationToken);

        if (result is null)
        {
            throw new ReportsNotFoundException("Report was not found.");
        }

        _logger.LogInformation("Report {ReportCode} export {ExportId} requested in {ExportFormat}", code, result.ExportId, format);
        return Map(result);
    }

    private static DashboardDateRangeCommand BuildDateRangeCommand(Guid hotelId, DashboardDateRangeQuery query, bool includeGroupBy)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var fromDate = query.FromDate ?? today;
        var toDate = query.ToDate ?? fromDate;
        if (toDate < fromDate) errors["toDate"] = ["To date must be on or after from date."];

        var groupBy = Normalize(query.GroupBy, "day").ToLowerInvariant();
        if (includeGroupBy && !DashboardGroupByValues.Contains(groupBy))
        {
            errors["groupBy"] = ["Group by must be day, week, or month."];
        }
        var overlayType = NormalizeDemandCalendarChoice(query.OverlayType, DemandCalendarValues.OverlayTypes, "overlayType", errors);
        var demandLevel = NormalizeDemandCalendarChoice(query.DemandLevel, DemandCalendarValues.DemandLevels, "demandLevel", errors);

        if (errors.Count > 0)
        {
            throw new ReportsValidationException("Dashboard query is invalid.", errors);
        }

        return new DashboardDateRangeCommand
        {
            HotelId = hotelId,
            LanguageCode = CurrentLanguageCode(),
            FromDate = fromDate,
            ToDate = toDate,
            GroupBy = includeGroupBy ? groupBy : "day",
            OverlayType = overlayType,
            DemandLevel = demandLevel
        };
    }

    private static FrontDeskDashboardCommand BuildBusinessDateCommand(Guid hotelId, FrontDeskDashboardQuery query)
    {
        if (hotelId == Guid.Empty)
        {
            throw new ReportsValidationException("Dashboard query is invalid.", Error("hotelId", "Hotel is required."));
        }

        return new FrontDeskDashboardCommand
        {
            HotelId = hotelId,
            LanguageCode = CurrentLanguageCode(),
            BusinessDate = query.BusinessDate ?? DateOnly.FromDateTime(DateTime.UtcNow)
        };
    }

    private static ReportCommand BuildReportCommand(string reportCode, ReportQuery query)
    {
        var errors = new Dictionary<string, string[]>();
        var code = NormalizeReportCode(reportCode);
        if (string.IsNullOrWhiteSpace(code)) errors["reportCode"] = ["Report code is required."];
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.ToDate.Value < query.FromDate.Value)
        {
            errors["toDate"] = ["To date must be on or after from date."];
        }
        var overlayType = NormalizeDemandCalendarChoice(query.OverlayType, DemandCalendarValues.OverlayTypes, "overlayType", errors);
        var demandLevel = NormalizeDemandCalendarChoice(query.DemandLevel, DemandCalendarValues.DemandLevels, "demandLevel", errors);
        if ((overlayType is not null || demandLevel is not null) && !query.HotelId.HasValue)
        {
            errors["hotelId"] = ["Hotel is required when filtering reports by demand calendar."];
        }

        if (errors.Count > 0)
        {
            throw new ReportsValidationException("Report query is invalid.", errors);
        }

        return new ReportCommand
        {
            ReportCode = code,
            LanguageCode = CurrentLanguageCode(),
            HotelId = query.HotelId,
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            DateType = NormalizeOptional(query.DateType),
            BookingStatus = NormalizeOptional(query.BookingStatus),
            PaymentStatus = NormalizeOptional(query.PaymentStatus),
            RoomTypeId = query.RoomTypeId,
            BookingSourceId = query.BookingSourceId,
            PaymentMethodId = query.PaymentMethodId,
            OverlayType = overlayType,
            DemandLevel = demandLevel,
            SearchText = NormalizeOptional(query.SearchText),
            PageNumber = Page(query.PageNumber),
            PageSize = PageSize(query.PageSize),
            SortBy = NormalizeSort(query.SortBy),
            SortDirection = NormalizeSortDirection(query.SortDirection)
        };
    }

    private static string NormalizeReportCode(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();

    private static string NormalizeSort(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var cleaned = new string(value.Trim().Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-').ToArray());
        return cleaned.Length > 80 ? cleaned[..80] : cleaned;
    }

    private static string NormalizeSortDirection(string? value) =>
        value?.Equals("desc", StringComparison.OrdinalIgnoreCase) == true ? "desc" : "asc";

    private static int Page(int page) => page < 1 ? 1 : page;
    private static int PageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
    private static string Normalize(string? value, string fallback = "") => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string CurrentLanguageCode() => LocalizationService.NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name);
    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };

    private static string? NormalizeDemandCalendarChoice(string? value, IReadOnlyCollection<string> allowed, string field, IDictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var match = allowed.FirstOrDefault(item => item.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            errors[field] = [$"{field} must be one of: {string.Join(", ", allowed)}."];
        }

        return match;
    }

    private static ManagementDashboardResponse Map(ManagementDashboardResult result) => new()
    {
        HotelId = result.HotelId,
        FromDate = result.FromDate,
        ToDate = result.ToDate,
        Summary = new ManagementDashboardSummaryDto
        {
            TotalBookings = result.Summary.TotalBookings,
            ConfirmedBookings = result.Summary.ConfirmedBookings,
            CheckedInBookings = result.Summary.CheckedInBookings,
            CheckedOutBookings = result.Summary.CheckedOutBookings,
            CancelledBookings = result.Summary.CancelledBookings,
            NoShowBookings = result.Summary.NoShowBookings,
            OccupancyPercentage = result.Summary.OccupancyPercentage,
            RoomRevenue = result.Summary.RoomRevenue,
            ExtraRevenue = result.Summary.ExtraRevenue,
            TotalRevenue = result.Summary.TotalRevenue,
            PaidAmount = result.Summary.PaidAmount,
            BalanceAmount = result.Summary.BalanceAmount,
            AverageDailyRate = result.Summary.AverageDailyRate,
            RevenuePerAvailableRoom = result.Summary.RevenuePerAvailableRoom
        },
        RevenueTrend = result.RevenueTrend.Select(Map).ToList(),
        OccupancyTrend = result.OccupancyTrend.Select(Map).ToList(),
        BookingSourceBreakdown = result.BookingSourceBreakdown.Select(Map).ToList(),
        RoomTypePerformance = result.RoomTypePerformance.Select(Map).ToList(),
        DemandWarnings = result.DemandWarnings.Select(Map).ToList()
    };

    private static FrontDeskDashboardResponse Map(FrontDeskDashboardResult result) => new()
    {
        HotelId = result.HotelId,
        BusinessDate = result.BusinessDate,
        Summary = new FrontDeskDashboardSummaryDto
        {
            Arrivals = result.Summary.Arrivals,
            Departures = result.Summary.Departures,
            InHouseGuests = result.Summary.InHouseGuests,
            PendingCheckIns = result.Summary.PendingCheckIns,
            PendingCheckouts = result.Summary.PendingCheckouts,
            UnassignedRooms = result.Summary.UnassignedRooms,
            BalanceDueBookings = result.Summary.BalanceDueBookings,
            NoShowPending = result.Summary.NoShowPending,
            AvailableRooms = result.Summary.AvailableRooms,
            BalanceDueAmount = result.Summary.BalanceDueAmount
        },
        Arrivals = result.Arrivals.Select(Map).ToList(),
        Departures = result.Departures.Select(Map).ToList(),
        InHouseGuests = result.InHouseGuests.Select(Map).ToList(),
        DirtyRooms = result.DirtyRooms.Select(Map).ToList(),
        PendingPayments = result.PendingPayments.Select(Map).ToList(),
        MaintenanceAlerts = result.MaintenanceAlerts.Select(Map).ToList()
    };

    private static RevenueDashboardResponse Map(RevenueDashboardResult result) => new()
    {
        HotelId = result.HotelId,
        FromDate = result.FromDate,
        ToDate = result.ToDate,
        GroupBy = result.GroupBy,
        Summary = new RevenueDashboardSummaryDto
        {
            RoomRevenue = result.Summary.RoomRevenue,
            ExtraRevenue = result.Summary.ExtraRevenue,
            InvoiceRevenue = result.Summary.InvoiceRevenue,
            TaxAmount = result.Summary.TaxAmount,
            PaymentCollection = result.Summary.PaymentCollection,
            RefundAmount = result.Summary.RefundAmount,
            OutstandingBalance = result.Summary.OutstandingBalance
        },
        RevenueTrend = result.RevenueTrend.Select(Map).ToList(),
        PaymentMethodSplit = result.PaymentMethodSplit.Select(Map).ToList(),
        DemandWarnings = result.DemandWarnings.Select(Map).ToList()
    };

    private static HousekeepingDashboardSummaryResponse Map(ReportsHousekeepingDashboardSummaryResult result) => new()
    {
        HotelId = result.HotelId,
        BusinessDate = result.BusinessDate,
        DirtyRooms = result.DirtyRooms,
        InCleaningRooms = result.InCleaningRooms,
        CleanRooms = result.CleanRooms,
        InspectedRooms = result.InspectedRooms,
        PendingTasks = result.PendingTasks,
        AssignedTasks = result.AssignedTasks,
        CompletedTasks = result.CompletedTasks,
        FailedInspections = result.FailedInspections
    };

    private static MaintenanceDashboardSummaryResponse Map(MaintenanceDashboardSummaryResult result) => new()
    {
        HotelId = result.HotelId,
        BusinessDate = result.BusinessDate,
        OpenRequests = result.OpenRequests,
        AssignedRequests = result.AssignedRequests,
        InProgressRequests = result.InProgressRequests,
        CompletedRequests = result.CompletedRequests,
        UrgentRequests = result.UrgentRequests,
        OutOfServiceRooms = result.OutOfServiceRooms,
        OutOfOrderRooms = result.OutOfOrderRooms,
        AverageResolutionHours = result.AverageResolutionHours
    };

    private static RevenueTrendDto Map(RevenueTrendResult result) => new()
    {
        BusinessDate = result.BusinessDate,
        Label = result.Label,
        RoomRevenue = result.RoomRevenue,
        ExtraRevenue = result.ExtraRevenue,
        TaxAmount = result.TaxAmount,
        TotalRevenue = result.TotalRevenue
    };

    private static OccupancyTrendDto Map(OccupancyTrendResult result) => new()
    {
        BusinessDate = result.BusinessDate,
        Label = result.Label,
        TotalRooms = result.TotalRooms,
        BookedRooms = result.BookedRooms,
        BlockedRooms = result.BlockedRooms,
        AvailableRooms = result.AvailableRooms,
        OccupancyPercentage = result.OccupancyPercentage
    };

    private static BookingSourceBreakdownDto Map(BookingSourceBreakdownResult result) => new()
    {
        BookingSourceName = result.BookingSourceName,
        BookingCount = result.BookingCount,
        RevenueAmount = result.RevenueAmount
    };

    private static RoomTypePerformanceDto Map(RoomTypePerformanceResult result) => new()
    {
        RoomTypeId = result.RoomTypeId,
        RoomTypeName = result.RoomTypeName,
        RoomsSold = result.RoomsSold,
        RoomRevenue = result.RoomRevenue,
        OccupancyPercentage = result.OccupancyPercentage,
        AverageDailyRate = result.AverageDailyRate,
        RevenuePerAvailableRoom = result.RevenuePerAvailableRoom
    };

    private static PaymentMethodSplitDto Map(PaymentMethodSplitResult result) => new()
    {
        PaymentMethodName = result.PaymentMethodName,
        PaymentMode = result.PaymentMode,
        Amount = result.Amount,
        PaymentCount = result.PaymentCount
    };

    private static DashboardPanelItemDto Map(DashboardPanelItemResult result) => new()
    {
        EntityId = result.EntityId,
        PrimaryText = result.PrimaryText,
        SecondaryText = result.SecondaryText,
        Status = result.Status,
        Amount = result.Amount,
        BusinessDate = result.BusinessDate
    };

    private static DemandCalendarWarningDto Map(DemandCalendarWarningResult result) => new()
    {
        Date = result.Date,
        WarningType = result.WarningType,
        Title = result.Title,
        Message = result.Message,
        DemandLevel = result.DemandLevel,
        OverlayType = result.OverlayType,
        Source = result.Source,
        AvailableRooms = result.AvailableRooms,
        TotalRooms = result.TotalRooms
    };

    private static ReportDefinitionDto Map(ReportDefinitionResult result) => new()
    {
        Id = result.Id,
        ReportCode = result.ReportCode,
        ReportName = result.ReportName,
        ReportCategory = result.ReportCategory,
        Description = result.Description,
        RoutePath = result.RoutePath,
        ApiEndpoint = result.ApiEndpoint,
        SupportsExportExcel = result.SupportsExportExcel,
        SupportsExportPdf = result.SupportsExportPdf,
        DisplayOrder = result.DisplayOrder,
        Status = result.Status
    };

    private static ReportResultDto Map(ReportResult result) => new()
    {
        ReportCode = result.ReportCode,
        ReportName = result.ReportName,
        ReportCategory = result.ReportCategory,
        Summary = new ReportSummaryDto
        {
            TotalRecords = result.Summary.TotalRecords,
            TotalAmount = result.Summary.TotalAmount,
            TotalPaid = result.Summary.TotalPaid,
            TotalBalance = result.Summary.TotalBalance
        },
        Columns = result.Columns.Select(column => new ReportColumnDto
        {
            Key = column.Key,
            Label = column.Label,
            DataType = column.DataType,
            Align = column.Align
        }).ToList(),
        Rows = result.Rows,
        TotalCount = result.TotalCount,
        PageNumber = result.PageNumber,
        PageSize = result.PageSize,
        SortBy = result.SortBy,
        SortDirection = result.SortDirection
    };

    private static ReportExportResponse Map(ReportExportResult result) => new()
    {
        ExportId = result.ExportId,
        ReportCode = result.ReportCode,
        ExportFormat = result.ExportFormat,
        ExportStatus = result.ExportStatus,
        FileName = result.FileName,
        FileUrl = result.FileUrl,
        RequestedOnUtc = result.RequestedOnUtc
    };
}

public sealed class ReportsValidationException : Exception
{
    public ReportsValidationException(string message, IDictionary<string, string[]> errors) : base(message) => Errors = errors;
    public IDictionary<string, string[]> Errors { get; }
}

public sealed class ReportsNotFoundException : Exception
{
    public ReportsNotFoundException(string message) : base(message)
    {
    }
}
