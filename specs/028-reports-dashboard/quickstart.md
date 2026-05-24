# Quickstart: Reports + Dashboard Module

## Database

1. Apply the report database script:

```powershell
sqlcmd -S <server> -d <database> -i src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql
```

2. Confirm report definitions exist:

```sql
SELECT ReportCode, ReportName, ReportCategory, Status
FROM dbo.ReportDefinitions
ORDER BY ReportCategory, DisplayOrder;
```

## Backend

1. Build the solution:

```powershell
dotnet build atithi-suite.slnx
```

2. Run report/dashboard OpenAPI tests:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter ReportsDashboard
```

3. Smoke-test endpoints:

```http
GET /api/v1/hotels/{hotelId}/dashboard/front-desk?businessDate=2026-05-15
GET /api/v1/hotels/{hotelId}/dashboard/management?fromDate=2026-05-01&toDate=2026-05-31
GET /api/v1/reports/booking-report?hotelId={hotelId}&fromDate=2026-05-01&toDate=2026-05-31&pageNumber=1&pageSize=25
POST /api/v1/reports/booking-report/export
```

## Frontend

1. Build Angular:

```powershell
npm run build -- --configuration development
```

2. Open routes:

```text
/admin/dashboards/front-desk
/admin/dashboards/management
/admin/dashboards/revenue
/admin/dashboards/housekeeping
/admin/dashboards/maintenance
/admin/reports/booking-report
```

3. Verify:
- Hotel selector loads active hotels.
- Dashboard cards resize cleanly on mobile and desktop.
- Report filters, View Report, Reset, Export Excel, Export PDF, and Print controls are visible.
- Report grid uses server-side pagination.

## Rollback

1. Remove Angular report routes/menu entries if the frontend release is reverted.
2. Drop stored procedures beginning with `dbo.sp_Report_` and `dbo.sp_Dashboard_`.
3. Keep `ReportExportHistories` unless export audit retention policy allows removal.

## Implementation Validation

Completed on 2026-05-15:

- `dotnet build .\atithi-suite.slnx`
- `dotnet test .\tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter ReportsDashboard`
- `npm run build -- --configuration development`
- `npm run test -- --watch=false --include "src/app/core/services/reports-dashboard.service.spec.ts" --include "src/app/features/reports-dashboard/dashboard-page.component.spec.ts" --include "src/app/features/reports-dashboard/report-workbench-page.component.spec.ts"`
- Smoke routes returned `200` for `/admin/dashboards/front-desk`, `/admin/reports/booking-report`, and `/swagger/v1/swagger.json`

Deferred hardening:

- Binary Excel/PDF generation remains a later slice; current export support records export history and returns metadata.
