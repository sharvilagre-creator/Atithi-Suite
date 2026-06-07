namespace AtithiSuite.Core.Interfaces;

public interface IReportsDashboardRepository
{
    Task<ManagementDashboardResult> GetManagementDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default);
    Task<FrontDeskDashboardResult> GetFrontDeskDashboardAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default);
    Task<RevenueDashboardResult> GetRevenueDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default);
    Task<ReportsHousekeepingDashboardSummaryResult> GetHousekeepingSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default);
    Task<MaintenanceDashboardSummaryResult> GetMaintenanceSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default);
    Task<ReportAggregationRunResult> AggregateDailyHotelStatisticsAsync(ReportAggregationCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReportDefinitionResult>> GetReportDefinitionsAsync(ReportDefinitionsCommand command, CancellationToken cancellationToken = default);
    Task<ReportResult?> ExecuteReportAsync(ReportCommand command, CancellationToken cancellationToken = default);
    Task<ReportExportResult?> CreateExportAsync(ReportExportCommand command, CancellationToken cancellationToken = default);
}

public sealed class DashboardDateRangeCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string GroupBy { get; set; } = "day";
    public string? OverlayType { get; set; }
    public string? DemandLevel { get; set; }
}

public sealed class FrontDeskDashboardCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public DateOnly BusinessDate { get; set; }
}

public sealed class ReportAggregationCommand
{
    public DateOnly BusinessDate { get; set; }
    public DateTime BusinessStartUtc { get; set; }
    public DateTime BusinessEndUtc { get; set; }
}

public sealed class ReportAggregationRunResult
{
    public DateOnly BusinessDate { get; set; }
    public int AggregatedCount { get; set; }
    public int ProcessedCount { get; set; }
    public int ChangedCount { get; set; }
    public int InsertedCount { get; set; }
    public int UpdatedCount { get; set; }
}

public sealed class ManagementDashboardResult
{
    public Guid HotelId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public ManagementDashboardSummaryResult Summary { get; set; } = new();
    public IReadOnlyList<RevenueTrendResult> RevenueTrend { get; set; } = Array.Empty<RevenueTrendResult>();
    public IReadOnlyList<OccupancyTrendResult> OccupancyTrend { get; set; } = Array.Empty<OccupancyTrendResult>();
    public IReadOnlyList<BookingSourceBreakdownResult> BookingSourceBreakdown { get; set; } = Array.Empty<BookingSourceBreakdownResult>();
    public IReadOnlyList<RoomTypePerformanceResult> RoomTypePerformance { get; set; } = Array.Empty<RoomTypePerformanceResult>();
    public IReadOnlyList<DemandCalendarWarningResult> DemandWarnings { get; set; } = Array.Empty<DemandCalendarWarningResult>();
}

public sealed class ManagementDashboardSummaryResult
{
    public int TotalBookings { get; set; }
    public int ConfirmedBookings { get; set; }
    public int CheckedInBookings { get; set; }
    public int CheckedOutBookings { get; set; }
    public int CancelledBookings { get; set; }
    public int NoShowBookings { get; set; }
    public decimal OccupancyPercentage { get; set; }
    public decimal RoomRevenue { get; set; }
    public decimal ExtraRevenue { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public decimal AverageDailyRate { get; set; }
    public decimal RevenuePerAvailableRoom { get; set; }
}

public sealed class FrontDeskDashboardResult
{
    public Guid HotelId { get; set; }
    public DateOnly BusinessDate { get; set; }
    public FrontDeskDashboardSummaryResult Summary { get; set; } = new();
    public IReadOnlyList<DashboardPanelItemResult> Arrivals { get; set; } = Array.Empty<DashboardPanelItemResult>();
    public IReadOnlyList<DashboardPanelItemResult> Departures { get; set; } = Array.Empty<DashboardPanelItemResult>();
    public IReadOnlyList<DashboardPanelItemResult> InHouseGuests { get; set; } = Array.Empty<DashboardPanelItemResult>();
    public IReadOnlyList<DashboardPanelItemResult> DirtyRooms { get; set; } = Array.Empty<DashboardPanelItemResult>();
    public IReadOnlyList<DashboardPanelItemResult> PendingPayments { get; set; } = Array.Empty<DashboardPanelItemResult>();
    public IReadOnlyList<DashboardPanelItemResult> MaintenanceAlerts { get; set; } = Array.Empty<DashboardPanelItemResult>();
}

public sealed class FrontDeskDashboardSummaryResult
{
    public int Arrivals { get; set; }
    public int Departures { get; set; }
    public int InHouseGuests { get; set; }
    public int PendingCheckIns { get; set; }
    public int PendingCheckouts { get; set; }
    public int UnassignedRooms { get; set; }
    public int BalanceDueBookings { get; set; }
    public int NoShowPending { get; set; }
    public int AvailableRooms { get; set; }
    public decimal BalanceDueAmount { get; set; }
}

public sealed class RevenueDashboardResult
{
    public Guid HotelId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string GroupBy { get; set; } = "day";
    public RevenueDashboardSummaryResult Summary { get; set; } = new();
    public IReadOnlyList<RevenueTrendResult> RevenueTrend { get; set; } = Array.Empty<RevenueTrendResult>();
    public IReadOnlyList<PaymentMethodSplitResult> PaymentMethodSplit { get; set; } = Array.Empty<PaymentMethodSplitResult>();
    public IReadOnlyList<DemandCalendarWarningResult> DemandWarnings { get; set; } = Array.Empty<DemandCalendarWarningResult>();
}

public sealed class RevenueDashboardSummaryResult
{
    public decimal RoomRevenue { get; set; }
    public decimal ExtraRevenue { get; set; }
    public decimal InvoiceRevenue { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal PaymentCollection { get; set; }
    public decimal RefundAmount { get; set; }
    public decimal OutstandingBalance { get; set; }
}

public sealed class ReportsHousekeepingDashboardSummaryResult
{
    public Guid HotelId { get; set; }
    public DateOnly BusinessDate { get; set; }
    public int DirtyRooms { get; set; }
    public int InCleaningRooms { get; set; }
    public int CleanRooms { get; set; }
    public int InspectedRooms { get; set; }
    public int PendingTasks { get; set; }
    public int AssignedTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int FailedInspections { get; set; }
}

public sealed class MaintenanceDashboardSummaryResult
{
    public Guid HotelId { get; set; }
    public DateOnly BusinessDate { get; set; }
    public int OpenRequests { get; set; }
    public int AssignedRequests { get; set; }
    public int InProgressRequests { get; set; }
    public int CompletedRequests { get; set; }
    public int UrgentRequests { get; set; }
    public int OutOfServiceRooms { get; set; }
    public int OutOfOrderRooms { get; set; }
    public decimal AverageResolutionHours { get; set; }
}

public sealed class RevenueTrendResult
{
    public DateOnly BusinessDate { get; set; }
    public string Label { get; set; } = string.Empty;
    public decimal RoomRevenue { get; set; }
    public decimal ExtraRevenue { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalRevenue { get; set; }
}

public sealed class OccupancyTrendResult
{
    public DateOnly BusinessDate { get; set; }
    public string Label { get; set; } = string.Empty;
    public int TotalRooms { get; set; }
    public int BookedRooms { get; set; }
    public int BlockedRooms { get; set; }
    public int AvailableRooms { get; set; }
    public decimal OccupancyPercentage { get; set; }
}

public sealed class BookingSourceBreakdownResult
{
    public string BookingSourceName { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public decimal RevenueAmount { get; set; }
}

public sealed class RoomTypePerformanceResult
{
    public Guid? RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public int RoomsSold { get; set; }
    public decimal RoomRevenue { get; set; }
    public decimal OccupancyPercentage { get; set; }
    public decimal AverageDailyRate { get; set; }
    public decimal RevenuePerAvailableRoom { get; set; }
}

public sealed class PaymentMethodSplitResult
{
    public string PaymentMethodName { get; set; } = string.Empty;
    public string PaymentMode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int PaymentCount { get; set; }
}

public sealed class DashboardPanelItemResult
{
    public Guid? EntityId { get; set; }
    public string PrimaryText { get; set; } = string.Empty;
    public string? SecondaryText { get; set; }
    public string? Status { get; set; }
    public decimal? Amount { get; set; }
    public DateOnly? BusinessDate { get; set; }
}

public sealed class DemandCalendarWarningResult
{
    public DateOnly Date { get; set; }
    public string WarningType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string DemandLevel { get; set; } = "High";
    public string? OverlayType { get; set; }
    public string? Source { get; set; }
    public int? AvailableRooms { get; set; }
    public int? TotalRooms { get; set; }
}

public sealed class ReportDefinitionsCommand
{
    public string LanguageCode { get; set; } = "en-IN";
    public string? Category { get; set; }
    public bool ActiveOnly { get; set; } = true;
}

public sealed class ReportDefinitionResult
{
    public int Id { get; set; }
    public string ReportCode { get; set; } = string.Empty;
    public string ReportName { get; set; } = string.Empty;
    public string ReportCategory { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? RoutePath { get; set; }
    public string? ApiEndpoint { get; set; }
    public bool SupportsExportExcel { get; set; }
    public bool SupportsExportPdf { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class ReportCommand
{
    public string ReportCode { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "en-IN";
    public Guid? HotelId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? DateType { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public Guid? RoomTypeId { get; set; }
    public int? BookingSourceId { get; set; }
    public int? PaymentMethodId { get; set; }
    public string? OverlayType { get; set; }
    public string? DemandLevel { get; set; }
    public string? SearchText { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public string SortBy { get; set; } = string.Empty;
    public string SortDirection { get; set; } = "asc";
}

public sealed class ReportResult
{
    public string ReportCode { get; set; } = string.Empty;
    public string ReportName { get; set; } = string.Empty;
    public string ReportCategory { get; set; } = string.Empty;
    public ReportSummaryResult Summary { get; set; } = new();
    public IReadOnlyList<ReportColumnResult> Columns { get; set; } = Array.Empty<ReportColumnResult>();
    public IReadOnlyList<Dictionary<string, object?>> Rows { get; set; } = Array.Empty<Dictionary<string, object?>>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public string SortBy { get; set; } = string.Empty;
    public string SortDirection { get; set; } = "asc";
}

public sealed class ReportSummaryResult
{
    public int TotalRecords { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalBalance { get; set; }
}

public sealed class ReportColumnResult
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string DataType { get; set; } = "text";
    public string Align { get; set; } = "left";
}

public sealed class ReportExportCommand
{
    public string ReportCode { get; set; } = string.Empty;
    public Guid? HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string ExportFormat { get; set; } = "Excel";
    public string? FilterJson { get; set; }
    public string? FileName { get; set; }
    public Guid? RequestedBy { get; set; }
}

public sealed class ReportExportResult
{
    public Guid ExportId { get; set; }
    public string ReportCode { get; set; } = string.Empty;
    public string ExportFormat { get; set; } = string.Empty;
    public string ExportStatus { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public DateTime RequestedOnUtc { get; set; }
}
