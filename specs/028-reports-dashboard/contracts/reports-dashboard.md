# API Contracts: Reports + Dashboard Module

Base route: `/api/v1`

All endpoints require authentication. Role mapping:
- Admin and Manager: all dashboards and reports.
- Staff: front desk, occupancy, housekeeping operational dashboards and reservation/arrival/departure/in-house reports.
- Accounts: revenue, payment, invoice, tax, balance due, and export reports.

## Dashboard Endpoints

### GET `/hotels/{hotelId}/dashboard/front-desk`

Query: `businessDate`

Returns:
- `summary`
- `arrivals`
- `departures`
- `inHouseGuests`
- `dirtyRooms`
- `pendingPayments`
- `maintenanceAlerts`

### GET `/hotels/{hotelId}/dashboard/management`

Query: `fromDate`, `toDate`

Returns:
- `summary`
- `revenueTrend`
- `occupancyTrend`
- `bookingSourceBreakdown`
- `roomTypePerformance`

### GET `/hotels/{hotelId}/dashboard/revenue`

Query: `fromDate`, `toDate`, `groupBy=day|week|month`

Returns:
- `summary`
- `revenueTrend`
- `paymentMethodSplit`

### GET `/hotels/{hotelId}/dashboard/housekeeping-summary`

Query: `businessDate`

Returns housekeeping KPI summary.

### GET `/hotels/{hotelId}/dashboard/maintenance-summary`

Query: `businessDate`

Returns maintenance KPI summary.

## Report Metadata

### GET `/reports/definitions`

Query: `category`, `activeOnly`

Returns active report definitions ordered by category/display order.

## Report Execution

### GET `/reports/{reportCode}`

Common query:
- `hotelId`
- `fromDate`
- `toDate`
- `dateType`
- `bookingStatus`
- `paymentStatus`
- `roomTypeId`
- `bookingSourceId`
- `paymentMethodId`
- `searchText`
- `pageNumber`
- `pageSize`
- `sortBy`
- `sortDirection`

MVP report codes:
- `booking-report`
- `arrival-report`
- `departure-report`
- `in-house-guest-report`
- `cancellation-report`
- `no-show-report`
- `daily-occupancy-report`
- `payment-collection-report`
- `balance-due-report`
- `invoice-report`
- `tax-report`
- `housekeeping-task-report`
- `maintenance-request-report`

Response:
- `reportCode`, `reportName`, `reportCategory`
- `summary`
- `columns`
- `rows`
- `totalCount`, `pageNumber`, `pageSize`
- `sortBy`, `sortDirection`

## Export

### POST `/reports/{reportCode}/export`

Body:

```json
{
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "exportFormat": "Excel",
  "filters": {
    "fromDate": "2026-05-01",
    "toDate": "2026-05-31",
    "bookingStatus": "Confirmed"
  }
}
```

Response:

```json
{
  "exportId": "00000000-0000-0000-0000-000000000000",
  "reportCode": "booking-report",
  "exportFormat": "Excel",
  "exportStatus": "Completed",
  "fileName": "booking-report-20260515.xlsx",
  "fileUrl": null,
  "requestedOnUtc": "2026-05-15T00:00:00Z"
}
```

## Errors

- `400` validation error for invalid hotel/date/report/export format/page/sort inputs.
- `401` unauthenticated.
- `403` authenticated but not authorized.
- `404` unknown report code.
- `500` unexpected server error handled by global exception middleware.
