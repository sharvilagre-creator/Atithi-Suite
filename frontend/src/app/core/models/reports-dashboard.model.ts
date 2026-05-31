export type DashboardType = 'front-desk' | 'management' | 'revenue' | 'housekeeping' | 'maintenance';
export type ReportExportFormat = 'Excel' | 'Pdf' | 'Csv';
export type DemandCalendarOverlayType = 'Holiday' | 'Season' | 'Event' | 'LongWeekend' | 'Weekend' | 'RateRule';
export type DemandCalendarDemandLevel = 'Low' | 'Normal' | 'High' | 'Peak';

export interface DashboardDateRangeQuery {
  fromDate?: string | null;
  toDate?: string | null;
  groupBy?: 'day' | 'week' | 'month' | string | null;
  overlayType?: DemandCalendarOverlayType | string | null;
  demandLevel?: DemandCalendarDemandLevel | string | null;
}

export interface FrontDeskDashboardQuery {
  businessDate?: string | null;
}

export interface ManagementDashboardResponse {
  hotelId: string;
  fromDate: string;
  toDate: string;
  summary: ManagementDashboardSummary;
  revenueTrend: RevenueTrend[];
  occupancyTrend: OccupancyTrend[];
  bookingSourceBreakdown: BookingSourceBreakdown[];
  roomTypePerformance: RoomTypePerformance[];
  demandWarnings?: DemandCalendarWarning[];
}

export interface ManagementDashboardSummary {
  totalBookings: number;
  confirmedBookings: number;
  checkedInBookings: number;
  checkedOutBookings: number;
  cancelledBookings: number;
  noShowBookings: number;
  occupancyPercentage: number;
  roomRevenue: number;
  extraRevenue: number;
  totalRevenue: number;
  paidAmount: number;
  balanceAmount: number;
  averageDailyRate: number;
  revenuePerAvailableRoom: number;
}

export interface FrontDeskDashboardResponse {
  hotelId: string;
  businessDate: string;
  summary: FrontDeskDashboardSummary;
  arrivals: DashboardPanelItem[];
  departures: DashboardPanelItem[];
  inHouseGuests: DashboardPanelItem[];
  dirtyRooms: DashboardPanelItem[];
  pendingPayments: DashboardPanelItem[];
  maintenanceAlerts: DashboardPanelItem[];
}

export interface FrontDeskDashboardSummary {
  arrivals: number;
  departures: number;
  inHouseGuests: number;
  pendingCheckIns: number;
  pendingCheckouts: number;
  unassignedRooms: number;
  balanceDueBookings: number;
  noShowPending: number;
  availableRooms: number;
  balanceDueAmount: number;
}

export interface RevenueDashboardResponse {
  hotelId: string;
  fromDate: string;
  toDate: string;
  groupBy: string;
  summary: RevenueDashboardSummary;
  revenueTrend: RevenueTrend[];
  paymentMethodSplit: PaymentMethodSplit[];
  demandWarnings?: DemandCalendarWarning[];
}

export interface RevenueDashboardSummary {
  roomRevenue: number;
  extraRevenue: number;
  invoiceRevenue: number;
  taxAmount: number;
  paymentCollection: number;
  refundAmount: number;
  outstandingBalance: number;
}

export interface HousekeepingDashboardSummaryResponse {
  hotelId: string;
  businessDate: string;
  dirtyRooms: number;
  inCleaningRooms: number;
  cleanRooms: number;
  inspectedRooms: number;
  pendingTasks: number;
  assignedTasks: number;
  completedTasks: number;
  failedInspections: number;
}

export interface MaintenanceDashboardSummaryResponse {
  hotelId: string;
  businessDate: string;
  openRequests: number;
  assignedRequests: number;
  inProgressRequests: number;
  completedRequests: number;
  urgentRequests: number;
  outOfServiceRooms: number;
  outOfOrderRooms: number;
  averageResolutionHours: number;
}

export interface RevenueTrend {
  businessDate: string;
  label: string;
  roomRevenue: number;
  extraRevenue: number;
  taxAmount: number;
  totalRevenue: number;
}

export interface OccupancyTrend {
  businessDate: string;
  label: string;
  totalRooms: number;
  bookedRooms: number;
  blockedRooms: number;
  availableRooms: number;
  occupancyPercentage: number;
}

export interface BookingSourceBreakdown {
  bookingSourceName: string;
  bookingCount: number;
  revenueAmount: number;
}

export interface RoomTypePerformance {
  roomTypeId?: string | null;
  roomTypeName: string;
  roomsSold: number;
  roomRevenue: number;
  occupancyPercentage: number;
  averageDailyRate: number;
  revenuePerAvailableRoom: number;
}

export interface PaymentMethodSplit {
  paymentMethodName: string;
  paymentMode: string;
  amount: number;
  paymentCount: number;
}

export interface DashboardPanelItem {
  entityId?: string | null;
  primaryText: string;
  secondaryText?: string | null;
  status?: string | null;
  amount?: number | null;
  businessDate?: string | null;
}

export interface DemandCalendarWarning {
  date: string;
  warningType: string;
  title: string;
  message: string;
  demandLevel: DemandCalendarDemandLevel | string;
  overlayType?: DemandCalendarOverlayType | string | null;
  source?: string | null;
  availableRooms?: number | null;
  totalRooms?: number | null;
}

export interface ReportDefinitionsQuery {
  category?: string | null;
  activeOnly?: boolean | null;
}

export interface ReportDefinition {
  id: number;
  reportCode: string;
  reportName: string;
  reportCategory: string;
  description?: string | null;
  routePath?: string | null;
  apiEndpoint?: string | null;
  supportsExportExcel: boolean;
  supportsExportPdf: boolean;
  displayOrder: number;
  status: string;
}

export interface ReportQuery {
  hotelId?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  dateType?: string | null;
  bookingStatus?: string | null;
  paymentStatus?: string | null;
  roomTypeId?: string | null;
  bookingSourceId?: number | null;
  paymentMethodId?: number | null;
  overlayType?: DemandCalendarOverlayType | string | null;
  demandLevel?: DemandCalendarDemandLevel | string | null;
  searchText?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
  sortBy?: string | null;
  sortDirection?: 'asc' | 'desc' | string | null;
}

export interface ReportResult {
  reportCode: string;
  reportName: string;
  reportCategory: string;
  summary: ReportSummary;
  columns: ReportColumn[];
  rows: ReportRow[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  sortBy: string;
  sortDirection: string;
}

export interface ReportSummary {
  totalRecords: number;
  totalAmount: number;
  totalPaid: number;
  totalBalance: number;
}

export interface ReportColumn {
  key: string;
  label: string;
  dataType: 'text' | 'date' | 'number' | 'currency' | string;
  align: 'left' | 'right' | 'center' | string;
}

export type ReportRow = Record<string, string | number | boolean | null | undefined>;

export interface ReportExportRequest {
  hotelId?: string | null;
  exportFormat: ReportExportFormat;
  filters?: ReportQuery | null;
}

export interface ReportExportResponse {
  exportId: string;
  reportCode: string;
  exportFormat: string;
  exportStatus: string;
  fileName?: string | null;
  fileUrl?: string | null;
  requestedOnUtc: string;
}
