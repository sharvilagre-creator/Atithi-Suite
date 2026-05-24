# Feature Specification: Reports + Dashboard Module

**Feature Branch**: `028-reports-dashboard`
**Created**: 2026-05-15
**Status**: Draft
**Input**: Admin/manager/front desk/accounts/housekeeping/maintenance reporting and dashboard specification supplied for company-standard hotel operations.

## User Scenarios & Testing

### Scenario 1 - Front Desk Dashboard (Priority: P1)

Front desk users can open a hotel/date dashboard and immediately see arrivals, departures, in-house guests, pending check-ins/checkouts, unassigned rooms, balance due, no-show pending, and room availability.

**Why this priority**: This is the highest daily operational value and turns dashboard cards into actionable work queues.

**Independent Test**: Open the front desk dashboard for a hotel and business date, verify KPI cards and operational panels load without any write operation.

**Acceptance Criteria**

1. Given a hotel and business date, when the dashboard loads, then arrival, departure, in-house, pending, balance, no-show, and availability counts are displayed.
2. Given a KPI has underlying rows, when the user opens the linked report, then the report applies matching filters.
3. Given failed/cancelled payments exist, when balance and collection values are shown, then failed/cancelled payments are excluded from collected totals.

### Scenario 2 - Management Dashboard (Priority: P1)

Management users can view booking, occupancy, revenue, payment, cancellation, no-show, ADR, RevPAR, booking source, and room type performance for a date range.

**Why this priority**: Owners and managers need the combined management view before deeper analytics.

**Independent Test**: Open the management dashboard with a date range and verify summary, trends, source breakdown, and room type performance are populated from read-only stored procedures.

**Acceptance Criteria**

1. Given a date range, when the dashboard loads, then booking, occupancy, revenue, payment, balance, cancellation, no-show, ADR, and RevPAR KPIs are shown.
2. Given invoice data exists, when financial revenue is shown, then invoice/invoice-line snapshots are preferred for official financial values.
3. Given cancelled or no-show bookings exist, when occupancy is calculated, then cancelled and no-show bookings are excluded from occupied room counts.

### Scenario 3 - Revenue and Payment Dashboard (Priority: P1)

Accounts and management users can view room revenue, extra revenue, invoice revenue, tax, payment collection, refunds, outstanding balance, revenue trend, and payment method split.

**Why this priority**: Accounts needs a read-only daily view of revenue and collections without opening multiple reports.

**Independent Test**: Open revenue dashboard for a hotel/date range and group by day/month, then verify financial, collection, refund, trend, and method split values.

**Acceptance Criteria**

1. Given successful payments exist, when payment collection is calculated, then only `Success` inbound payments are included.
2. Given refunds exist, when refund values are shown, then outbound refund payments are separate from collections.
3. Given groupBy is day, week, or month, when the trend loads, then rows are grouped consistently and sorted ascending.

### Scenario 4 - Housekeeping and Maintenance Dashboards (Priority: P1)

Housekeeping supervisors and maintenance supervisors can see dirty rooms, cleaning tasks, inspections, open requests, urgent issues, out-of-service, out-of-order, and average resolution time.

**Why this priority**: The previous module created operational data; this module summarizes it for supervisors.

**Independent Test**: Open housekeeping and maintenance dashboard summaries and verify room/task/request counts are read-only and hotel-scoped.

**Acceptance Criteria**

1. Given rooms have housekeeping statuses, when the housekeeping dashboard loads, then dirty, in-cleaning, clean, inspected, pending, completed, assigned, and failed inspection counts are shown.
2. Given maintenance requests exist, when the maintenance dashboard loads, then open, assigned, in-progress, completed, urgent, out-of-service, out-of-order, and average resolution values are shown.

### Scenario 5 - MVP Report Workbench (Priority: P1)

Admin, manager, front desk, and accounts users can open company-standard report screens with common filters, summary totals, server-side pagination, print, and export actions.

**Why this priority**: Reports are the detailed drill-down from dashboard KPIs.

**Independent Test**: Open each MVP report, apply date/status/search filters, sort/paginate results, print the screen, and request Excel/PDF export metadata.

**Acceptance Criteria**

1. Given report filters are changed, when View Report is selected, then the table reloads server-side with pagination and sorting.
2. Given a report has totals, when the report loads, then total records, amount, paid, and balance are displayed above the grid.
3. Given a user prints a report, when Print is selected, then a formatted report header, filters, summary, and grid are printable.
4. Given export is requested, when format is Excel/Pdf/Csv, then the export request is tracked in `ReportExportHistories` and returns a downloadable metadata response.

## Edge Cases

- Empty hotel/date ranges show zero-valued KPI cards and a polished empty report grid.
- `toDate` before `fromDate` is rejected with validation errors.
- Page size outside allowed bounds is clamped to a safe server-side maximum.
- Payment calculations exclude `Failed` and `Cancelled`.
- Voided folio charges and voided/cancelled invoices are excluded from revenue unless an explicit audit report includes them.
- Missing optional source, room type, payment method, or assigned staff data displays a company-standard fallback label.
- Reports use hotel local business date for date-only filters; MVP stores UTC timestamps and converts boundaries in the application contract.

## Requirements

### Functional Requirements

- **FR-001**: System MUST expose read-only dashboard APIs for front desk, management, revenue, housekeeping, and maintenance.
- **FR-002**: System MUST expose a generic report metadata API listing active reports and categories.
- **FR-003**: System MUST expose MVP report APIs for booking, arrival, departure, in-house guest, cancellation, no-show, daily occupancy, payment collection, balance due, invoice, tax, housekeeping task, and maintenance request reports.
- **FR-004**: System MUST use stored procedures for report/dashboard data retrieval and export history writes.
- **FR-005**: Reports MUST NOT modify booking, payment, room, invoice, folio, housekeeping, or maintenance operational data.
- **FR-006**: Dashboard and report APIs MUST be hotel-scoped and role/policy protected.
- **FR-007**: Reports MUST support hotel, date range/date type, status, room type, booking source, payment method, search, sorting, and pagination where applicable.
- **FR-008**: Dashboards MUST return KPI cards, trend/breakdown collections, and operational panels needed by the UI.
- **FR-009**: Occupancy percentage MUST calculate as `BookedRooms / (TotalRooms - BlockedRooms) * 100` with divide-by-zero protection.
- **FR-010**: ADR MUST calculate as room revenue divided by rooms sold.
- **FR-011**: RevPAR MUST calculate as room revenue divided by available rooms.
- **FR-012**: Financial reports MUST prefer `Invoices`, `InvoiceLines`, and `InvoiceTaxBreakdowns`; operational dashboard values MAY use bookings, daily rates, folios, and payments.
- **FR-013**: Export requests MUST support Excel, Pdf, and Csv formats and write `ReportExportHistories`.
- **FR-014**: Angular UI MUST provide responsive dashboard and report screens with common filters, KPI cards, grids, export actions, and print formatting.
- **FR-015**: OpenAPI contracts MUST include dashboard/report schemas, authorization requirements, and error responses.

### Operational Requirements

- **OR-001**: Add database script for `ReportDefinitions`, `ReportExportHistories`, optional `DailyHotelStatistics`, recommended indexes, and stored procedures.
- **OR-002**: Read-only report access does not emit booking/payment/room audit events; export history is captured for reporting audit.
- **OR-003**: Dashboard queries should remain hotel/date scoped and paginated where detailed rows are returned.
- **OR-004**: Rollback is limited to dropping report metadata/export tables and stored procedures; operational tables are not mutated by reports.

## Key Entities

- **ReportDefinition**: Active report catalog with category, route, API endpoint, export support, status, and display order.
- **ReportExportHistory**: Export/download audit record including hotel, report definition, format, filters, status, requester, and requested time.
- **DailyHotelStatistic**: Optional aggregated hotel/day KPI snapshot for future dashboard performance.
- **DashboardSummary**: Read-only KPI aggregate for a dashboard type and date scope.
- **ReportResult**: Company-standard report response with metadata, filters, summary, rows, sorting, and pagination.

## Success Criteria

- **SC-001**: Front desk, management, revenue, housekeeping, and maintenance dashboards load in under 3 seconds for a normal hotel/date range.
- **SC-002**: MVP reports use server-side pagination and never require Angular to load all rows.
- **SC-003**: Official financial report values match invoice snapshots for the same filter period.
- **SC-004**: Export requests are tracked with report code, format, filters, requester, and status.
- **SC-005**: Report screens are usable without horizontal page overflow on mobile, tablet, and desktop.

## Assumptions

- MVP export returns tracked export metadata and uses browser print for print output; generated Excel/PDF binary rendering can be expanded in a later slice.
- Existing roles (`Admin`, `Manager`, `Staff`, `Accounts`) are reused and mapped to new report/dashboard policies.
- Existing hotel lookup, invoice, payment, housekeeping, and maintenance data remains the source of truth.
- Current Angular admin shell and menu system remain the navigation host.
