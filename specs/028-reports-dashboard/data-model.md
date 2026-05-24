# Data Model: Reports + Dashboard Module

## ReportDefinition

Represents a report available in the Reports menu.

| Field | Type | Notes |
|-------|------|-------|
| Id | int identity | Primary key |
| ReportCode | nvarchar(50) | Unique stable code, e.g. `booking-report` |
| ReportName | nvarchar(150) | Display name |
| ReportCategory | nvarchar(50) | Reservation, Occupancy, Revenue, Payment, Invoice, Tax, Guest, Housekeeping, Maintenance, Audit |
| Description | nvarchar(500) nullable | Help text |
| RoutePath | nvarchar(250) nullable | Angular route |
| ApiEndpoint | nvarchar(250) nullable | API route |
| SupportsExportExcel | bit | Default true |
| SupportsExportPdf | bit | Default true |
| DisplayOrder | int | Sort order |
| Status | nvarchar(20) | Active/Inactive |

Validation:
- `ReportCode` is unique.
- Category and status use constrained values.
- Only `Active` definitions are shown by default.

## ReportExportHistory

Tracks report export/download requests.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | New sequential id |
| HotelId | uniqueidentifier nullable | Hotel scope when supplied |
| ReportDefinitionId | int | FK to report definition |
| ExportFormat | nvarchar(20) | Excel/Pdf/Csv |
| FilterJson | nvarchar(max) nullable | Submitted filters |
| FileName | nvarchar(255) nullable | Export file name or placeholder |
| FileUrl | nvarchar(1000) nullable | Future file URL |
| ExportStatus | nvarchar(30) | Pending/Processing/Completed/Failed |
| RequestedBy | uniqueidentifier nullable | User who requested export |
| RequestedOnUtc | datetime2 | Request time |

Validation:
- Export format is `Excel`, `Pdf`, or `Csv`.
- Status is `Pending`, `Processing`, `Completed`, or `Failed`.

## DailyHotelStatistic

Optional performance table for future cached dashboard aggregates.

Key fields:
- HotelId, BusinessDate, total/available/booked/occupied/blocked rooms
- arrivals, departures, in-house, new bookings, cancellations, no-shows
- room/extra/tax/total revenue, paid, balance
- occupancy percentage, ADR, RevPAR, calculated timestamp

Validation:
- Unique `(HotelId, BusinessDate)`.
- Amount and count fields default to zero.

## Dashboard Response Models

### ManagementDashboard

- Summary: booking, occupancy, revenue, payment, cancellation, no-show, ADR, RevPAR KPIs.
- RevenueTrend: date/group label, room revenue, extra revenue, tax, total.
- OccupancyTrend: date/group label, total rooms, blocked rooms, booked rooms, occupancy percentage.
- BookingSourceBreakdown: source name, booking count, revenue.
- RoomTypePerformance: room type, rooms sold, revenue, ADR, occupancy percentage, RevPAR.

### FrontDeskDashboard

- Summary: arrivals, departures, in-house, pending check-ins/checkouts, unassigned rooms, balance due, no-show pending, available rooms.
- Panels: arrivals, departures, in-house guests, dirty rooms, pending payments, maintenance alerts.

### RevenueDashboard

- Summary: room revenue, extra revenue, invoice revenue, tax amount, payment collection, refunds, outstanding balance.
- RevenueTrend and PaymentMethodSplit collections.

### HousekeepingDashboardSummary

- Dirty, in-cleaning, clean, inspected rooms.
- Pending, assigned, completed tasks.
- Failed inspections.

### MaintenanceDashboardSummary

- Open, assigned, in-progress, completed, urgent requests.
- Out-of-service and out-of-order rooms.
- Average resolution time in hours.

## Report Result Models

### ReportQuery

Common filters:
- hotelId, fromDate, toDate, dateType
- bookingStatus, paymentStatus, roomTypeId, bookingSourceId, paymentMethodId
- searchText, pageNumber, pageSize, sortBy, sortDirection

### ReportResult

- reportCode, reportName, category
- summary: totalRecords, totalAmount, totalPaid, totalBalance
- columns: key, label, dataType, align
- rows: dictionary values keyed by column key
- pagination: pageNumber, pageSize, totalCount
- sorting: sortBy, sortDirection

## State Rules

- Reports never transition booking, payment, room, folio, invoice, housekeeping, or maintenance records.
- Export history creates a reporting audit record only.
- Dashboard and report filters must pass validation before hitting stored procedures.
