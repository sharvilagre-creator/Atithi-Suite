namespace AtithiSuite.Application.DTOs.Reports;

public static class DashboardPermissions
{
    public const string ManagementView = "dashboard.management.view";
    public const string FrontDeskView = "dashboard.frontdesk.view";
    public const string RevenueView = "dashboard.revenue.view";
    public const string HousekeepingView = "dashboard.housekeeping.view";
    public const string MaintenanceView = "dashboard.maintenance.view";
}

public static class ReportPermissions
{
    public const string DefinitionView = "report.definition.view";
    public const string BookingView = "report.booking.view";
    public const string OccupancyView = "report.occupancy.view";
    public const string RevenueView = "report.revenue.view";
    public const string PaymentView = "report.payment.view";
    public const string InvoiceView = "report.invoice.view";
    public const string TaxView = "report.tax.view";
    public const string GuestView = "report.guest.view";
    public const string HousekeepingView = "report.housekeeping.view";
    public const string MaintenanceView = "report.maintenance.view";
    public const string AuditView = "report.audit.view";
    public const string Export = "report.export";
    public const string ExportExcel = "report.export.excel";
    public const string ExportPdf = "report.export.pdf";
    public const string ExportCsv = "report.export.csv";
}

public sealed class DashboardDateRangeQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? GroupBy { get; set; }
    public string? OverlayType { get; set; }
    public string? DemandLevel { get; set; }
}

public sealed class FrontDeskDashboardQuery
{
    public DateOnly? BusinessDate { get; set; }
}

public sealed class ManagementDashboardResponse
{
    public Guid HotelId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public ManagementDashboardSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<RevenueTrendDto> RevenueTrend { get; set; } = Array.Empty<RevenueTrendDto>();
    public IReadOnlyList<OccupancyTrendDto> OccupancyTrend { get; set; } = Array.Empty<OccupancyTrendDto>();
    public IReadOnlyList<BookingSourceBreakdownDto> BookingSourceBreakdown { get; set; } = Array.Empty<BookingSourceBreakdownDto>();
    public IReadOnlyList<RoomTypePerformanceDto> RoomTypePerformance { get; set; } = Array.Empty<RoomTypePerformanceDto>();
    public IReadOnlyList<DemandCalendarWarningDto> DemandWarnings { get; set; } = Array.Empty<DemandCalendarWarningDto>();
}

public sealed class ManagementDashboardSummaryDto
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

public sealed class FrontDeskDashboardResponse
{
    public Guid HotelId { get; set; }
    public DateOnly BusinessDate { get; set; }
    public FrontDeskDashboardSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<DashboardPanelItemDto> Arrivals { get; set; } = Array.Empty<DashboardPanelItemDto>();
    public IReadOnlyList<DashboardPanelItemDto> Departures { get; set; } = Array.Empty<DashboardPanelItemDto>();
    public IReadOnlyList<DashboardPanelItemDto> InHouseGuests { get; set; } = Array.Empty<DashboardPanelItemDto>();
    public IReadOnlyList<DashboardPanelItemDto> DirtyRooms { get; set; } = Array.Empty<DashboardPanelItemDto>();
    public IReadOnlyList<DashboardPanelItemDto> PendingPayments { get; set; } = Array.Empty<DashboardPanelItemDto>();
    public IReadOnlyList<DashboardPanelItemDto> MaintenanceAlerts { get; set; } = Array.Empty<DashboardPanelItemDto>();
}

public sealed class FrontDeskDashboardSummaryDto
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

public sealed class RevenueDashboardResponse
{
    public Guid HotelId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string GroupBy { get; set; } = "day";
    public RevenueDashboardSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<RevenueTrendDto> RevenueTrend { get; set; } = Array.Empty<RevenueTrendDto>();
    public IReadOnlyList<PaymentMethodSplitDto> PaymentMethodSplit { get; set; } = Array.Empty<PaymentMethodSplitDto>();
    public IReadOnlyList<DemandCalendarWarningDto> DemandWarnings { get; set; } = Array.Empty<DemandCalendarWarningDto>();
}

public sealed class RevenueDashboardSummaryDto
{
    public decimal RoomRevenue { get; set; }
    public decimal ExtraRevenue { get; set; }
    public decimal InvoiceRevenue { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal PaymentCollection { get; set; }
    public decimal RefundAmount { get; set; }
    public decimal OutstandingBalance { get; set; }
}

public sealed class HousekeepingDashboardSummaryResponse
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

public sealed class MaintenanceDashboardSummaryResponse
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

public sealed class RevenueTrendDto
{
    public DateOnly BusinessDate { get; set; }
    public string Label { get; set; } = string.Empty;
    public decimal RoomRevenue { get; set; }
    public decimal ExtraRevenue { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalRevenue { get; set; }
}

public sealed class OccupancyTrendDto
{
    public DateOnly BusinessDate { get; set; }
    public string Label { get; set; } = string.Empty;
    public int TotalRooms { get; set; }
    public int BookedRooms { get; set; }
    public int BlockedRooms { get; set; }
    public int AvailableRooms { get; set; }
    public decimal OccupancyPercentage { get; set; }
}

public sealed class BookingSourceBreakdownDto
{
    public string BookingSourceName { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public decimal RevenueAmount { get; set; }
}

public sealed class RoomTypePerformanceDto
{
    public Guid? RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public int RoomsSold { get; set; }
    public decimal RoomRevenue { get; set; }
    public decimal OccupancyPercentage { get; set; }
    public decimal AverageDailyRate { get; set; }
    public decimal RevenuePerAvailableRoom { get; set; }
}

public sealed class PaymentMethodSplitDto
{
    public string PaymentMethodName { get; set; } = string.Empty;
    public string PaymentMode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int PaymentCount { get; set; }
}

public sealed class DashboardPanelItemDto
{
    public Guid? EntityId { get; set; }
    public string PrimaryText { get; set; } = string.Empty;
    public string? SecondaryText { get; set; }
    public string? Status { get; set; }
    public decimal? Amount { get; set; }
    public DateOnly? BusinessDate { get; set; }
}

public sealed class DemandCalendarWarningDto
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

public sealed class ReportDefinitionsQuery
{
    public string? Category { get; set; }
    public bool ActiveOnly { get; set; } = true;
}

public sealed class ReportDefinitionDto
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

public sealed class ReportQuery
{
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
    public string? SortBy { get; set; }
    public string? SortDirection { get; set; }
}

public sealed class ReportResultDto
{
    public string ReportCode { get; set; } = string.Empty;
    public string ReportName { get; set; } = string.Empty;
    public string ReportCategory { get; set; } = string.Empty;
    public ReportSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<ReportColumnDto> Columns { get; set; } = Array.Empty<ReportColumnDto>();
    public IReadOnlyList<Dictionary<string, object?>> Rows { get; set; } = Array.Empty<Dictionary<string, object?>>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public string SortBy { get; set; } = string.Empty;
    public string SortDirection { get; set; } = "asc";
}

public sealed class ReportSummaryDto
{
    public int TotalRecords { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalBalance { get; set; }
}

public sealed class ReportColumnDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string DataType { get; set; } = "text";
    public string Align { get; set; } = "left";
}

public sealed class ReportExportRequest
{
    public Guid? HotelId { get; set; }
    public string ExportFormat { get; set; } = "Excel";
    public ReportQuery? Filters { get; set; }
}

public sealed class ReportExportResponse
{
    public Guid ExportId { get; set; }
    public string ReportCode { get; set; } = string.Empty;
    public string ExportFormat { get; set; } = string.Empty;
    public string ExportStatus { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public DateTime RequestedOnUtc { get; set; }
}
