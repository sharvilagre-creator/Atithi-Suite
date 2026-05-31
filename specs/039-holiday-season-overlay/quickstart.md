# Quickstart: Holiday / Season Demand Calendar Overlay

## Prerequisites

- SQL Server database with existing Atithi Suite schema.
- Existing Booking Planner feature is deployed and usable.
- A test hotel with rooms, rate plans, and planner data.
- User has `planner.view`, `planner.overlay.view`, `holiday-calendar.*`, and `season.*` permissions for smoke testing.

## Deployment Steps

1. Apply the SQL deployment artifact:

   ```powershell
   sqlcmd -S <server> -d <database> -i src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql
   ```

2. Apply or rerun permission seed changes in `src/AtithiSuite.Infrastructure/Persistence/Sql/IdentityAccess/identity-access-module.sql`.

3. Start the API:

   ```powershell
   dotnet run --project src/AtithiSuite.API/AtithiSuite.API.csproj
   ```

4. Start the Angular app:

   ```powershell
   Set-Location frontend
   npm start
   ```

## Smoke Data

Create these records for one test hotel:

- Calendar `IN_NATIONAL_2026`, scope `National`, year `2026`.
- Holiday item `2026-08-15`, `Independence Day`, type `NationalHoliday`, demand `High`.
- Calendar `PUNE_EVENTS_2026`, scope `Hotel` or `City`, year `2026`.
- Custom hotel event `2026-08-17`, demand `High`, to exercise Monday holiday/event long-weekend detection.
- Season `YEAR_END_PEAK`, type `PeakSeason`.
- Season range `2026-12-20` to `2027-01-05`.
- Optional season rate rule with 30% suggested increase and minimum stay 2 nights, left in `PendingApproval`.

## API Smoke Checks

```powershell
Invoke-RestMethod "https://localhost:<port>/api/v1/hotels/<hotelId>/planner-overlays?fromDate=2026-08-01&toDate=2026-08-31&includeHolidays=true&includeSeasons=true&includeEvents=true&includeLongWeekends=true"
```

Expected:

- Response includes the `Independence Day` overlay for `2026-08-15`.
- Response includes the custom event when mapped to the hotel.
- Long-weekend overlay appears only when enabled and a Friday, Monday, or Thursday holiday/event pattern exists.
- No rate calendar row is changed by this request.

Report/dashboard filter checks:

```powershell
Invoke-RestMethod "https://localhost:<port>/api/v1/hotels/<hotelId>/dashboard/management?fromDate=2026-08-01&toDate=2026-08-31&overlayType=Holiday&demandLevel=High"
Invoke-RestMethod "https://localhost:<port>/api/v1/reports/daily-occupancy-report?hotelId=<hotelId>&fromDate=2026-08-01&toDate=2026-08-31&overlayType=Holiday&demandLevel=High"
```

Expected:

- Dashboard trend metrics are limited to resolved holiday/high-demand overlay dates.
- `demandWarnings` includes manager-facing `MissingRateGuidance` or `LowInventory` cards when applicable.
- The report endpoint rejects overlay filters without `hotelId`.

## UI Smoke Checks

- Open Booking Planner for August 2026.
- Enable Holidays, Seasons, Local Events, Weekends, and Long Weekends.
- Verify date header text/badges and the legend are visible.
- Verify the holiday/event tooltip or drawer shows type, demand level, rate-impact guidance, and notes.
- Disable one overlay type and verify only that type disappears.
- Open Management or Revenue Dashboard, choose Demand Overlay and Demand Level filters, and verify trend metrics refresh.
- Confirm high-demand warning cards appear for missing rate guidance or low inventory.
- Open a report in Report Workbench, apply Demand Overlay and Demand Level filters, and verify the request/results refresh.
- Switch between Day, Week, Month, Room Rack, and List views and verify existing booking actions still work.
- Resize to tablet and mobile widths and verify date headers, badges, and tooltip/drawer content do not overlap.

## Test Commands

```powershell
dotnet build atithi-suite.slnx --no-restore
dotnet test atithi-suite.slnx --filter "PlannerOverlay|DemandCalendar|ReportsDashboard|DemandCalendarReport"
```

```powershell
Set-Location frontend
npm test -- --watch=false --include src/app/core/services/demand-calendar.service.spec.ts
npm test -- --watch=false --include src/app/core/services/reports-dashboard.service.spec.ts --include src/app/features/reports-dashboard/dashboard-page.component.spec.ts --include src/app/features/reports-dashboard/report-workbench-page.component.spec.ts
npm test -- --watch=false --include src/app/features/booking-planner/booking-planner-page.component.spec.ts
npm run build
```

## Implementation Status - 2026-05-29

- Planner overlay MVP is implemented: SQL schema/procedure, permissions, DTOs, repository/service/API, Angular service, and Booking Planner overlay UI.
- `dbo.sp_PlannerOverlays_Get` resolves mapped calendar and season overlays; weekend and long-weekend overlays are computed in `DemandCalendarService` so they remain display-only and do not require persisted rows.
- Rate-rule fields are exposed as guidance by default; `RoomRateCalendars` are updated only through the explicit approved apply action.
- Report filters and dashboard alerts are implemented in the reports/dashboard stack.

## Verification - 2026-05-29

- `dotnet build atithi-suite.slnx --no-restore` passed.
- `dotnet test atithi-suite.slnx --filter "PlannerOverlay|DemandCalendar"` passed: 9 focused backend tests.
- `npm test -- --watch=false --include src/app/core/services/demand-calendar.service.spec.ts` passed.
- `npm test -- --watch=false --include src/app/features/booking-planner/booking-planner-page.component.spec.ts` passed: 25 component tests.
- `npm run build` passed with existing Angular budget warnings for initial bundle size and Booking Planner component CSS size.

## US2 Implementation Status - 2026-05-29

- Holiday Calendar management is implemented for calendars, holiday/event dates, hotel mappings, and parsed spreadsheet-style imports.
- API endpoints support list/create/update/disable flows for calendars and dates, hotel mapping list/create/update/disable, and parsed import batch review results.
- Rate & Inventory Setup now includes `Holiday / Season Calendar` with tabs for Holiday Calendars, Holiday Dates, Hotel Mapping, and Import Holidays.
- Imported rows are staged with `NeedsReview` item status when valid; invalid rows are returned in the import response for manager review.

## US2 Verification - 2026-05-29

- `dotnet test atithi-suite.slnx --filter "HolidayCalendar|PlannerOverlay|DemandCalendar"` passed: 16 focused backend tests.
- `npm test -- --watch=false --include src/app/core/services/demand-calendar.service.spec.ts` passed: 5 service tests.
- `npm test -- --watch=false --include src/app/features/rate-inventory/holiday-season-calendar-page.component.spec.ts` passed: 3 component tests.
- `npm run build` passed with existing Angular budget warnings for initial bundle size and Booking Planner component CSS size.

## US3 Implementation Status - 2026-05-29

- Season management is implemented for hotel seasons, exclusive-end date ranges, rate-rule guidance, submit approval, approve, and apply workflows.
- Rate-rule apply is guarded by approval status and the `rate-rule.apply` endpoint permission, and updates only existing active `RoomRateCalendars` rows covered by active season ranges.
- Rate & Inventory Setup now includes Seasons, Date Ranges, and Rate Rules tabs inside `Holiday / Season Calendar`.
- Planner overlay rate guidance includes minimum stay plus stop-sell, CTA, and CTD details when rate rules are requested.

## US3 Verification - 2026-05-29

- `dotnet build atithi-suite.slnx --no-restore` passed.
- `dotnet test atithi-suite.slnx --filter "Season|HolidayCalendar|PlannerOverlay|DemandCalendar"` passed: 23 focused backend tests.
- `npm test -- --watch=false --include src/app/core/services/demand-calendar.service.spec.ts` passed: 6 service tests.
- `npm test -- --watch=false --include src/app/features/rate-inventory/holiday-season-calendar-page.component.spec.ts` passed: 5 component tests.
- `npm test -- --watch=false --include src/app/features/booking-planner/booking-planner-page.component.spec.ts` passed: 25 component tests.
- `npm run build -- --configuration development` passed.
- `npm run build` passed with existing Angular budget warnings for initial bundle size and Booking Planner component CSS size.

## US4 Implementation Status - 2026-05-29

- Management and revenue dashboards accept `overlayType` and `demandLevel` filters and return `demandWarnings`.
- Report execution and export filters accept demand-calendar filters; report execution requires `hotelId` when those filters are supplied.
- The reports repository resolves overlay dates from `dbo.sp_PlannerOverlays_Get`, includes computed weekend/long-weekend dates, filters report rows/trends against resolved dates, and emits manager warning metadata for missing rate guidance or low inventory.
- Reports Dashboard and Report Workbench include Demand Overlay and Demand Level controls; dashboard warning cards surface high-demand preparation issues.

## US4 Verification - 2026-05-29

- `dotnet build atithi-suite.slnx --no-restore` passed.
- `dotnet test atithi-suite.slnx --filter "DemandCalendarReport|ReportsDashboard" --no-build` passed: 32 focused backend/API tests.
- `npm test -- --watch=false --include src/app/core/services/reports-dashboard.service.spec.ts --include src/app/features/reports-dashboard/dashboard-page.component.spec.ts --include src/app/features/reports-dashboard/report-workbench-page.component.spec.ts` passed: 16 frontend tests.
- `npm run build` passed with existing Angular budget warnings for initial bundle size and Booking Planner component CSS size.

## Final Hardening Review - 2026-05-29

- Demand Calendar API endpoints were reviewed for permission attributes, hotel-access requirements, OpenAPI response metadata, and validation/error response shape.
- Booking Planner overlay indicators include text labels, checkbox controls, legend text, tooltips/ARIA labels, and badge text, so the overlay is not color-only.
- Rate & Inventory demand-calendar tabs were reviewed for wrapping tabs, responsive single-column form/table layout on smaller screens, and horizontally scrollable dense tables.
- Audit coverage now includes holiday calendar, holiday item, hotel mapping, import batch, season, date range, rate-rule create/update, approval, and apply actions.
- `CustomerBookingService` was checked for demand-calendar/rate-guidance fields; none are exposed to customer-facing booking APIs.
- SQL deployment was reviewed for rollback notes, idempotent table/procedure creation, indexes, check constraints, and permission seeds.
- `dotnet test atithi-suite.slnx --no-build` passed: 59 application tests and 513 API tests.

## Manual Smoke - 2026-05-29

- Applied `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql` to local `AtithiSuite_V1` with `sqlcmd`; `dbo.sp_PlannerOverlays_Get` was verified by live API calls.
- Local API smoke passed for planner overlays, management dashboard demand filters, revenue dashboard demand filters, booking report demand filters, and the expected 400 response when report overlay filters omit `hotelId`.
- Headless Chrome smoke after seeded admin login passed for `/admin/property/rate-inventory/holiday-season-calendar`, `/admin/front-office/bookings/planner`, `/admin/dashboards/management`, `/admin/dashboards/revenue`, and `/admin/reports/booking-report`.
- Screenshots and smoke summary were saved under `artifacts/manual-smoke/039-holiday-season-overlay/`.
- Final focused checks passed: `dotnet test atithi-suite.slnx --filter "PlannerOverlay|DemandCalendar|ReportsDashboard|DemandCalendarReport" --no-restore` and `npm test -- --watch=false --include src/app/core/services/reports-dashboard.service.spec.ts --include src/app/features/reports-dashboard/dashboard-page.component.spec.ts --include src/app/features/reports-dashboard/report-workbench-page.component.spec.ts`.

## Rollback

- Hide or disable planner overlay UI toggles.
- Remove or disable the overlay API route.
- Leave holiday/season tables intact if data has been entered, or run the SQL rollback section from the deployment artifact in non-production environments.
- Revoke new permissions from roles if the feature must be hidden.

## Monitoring

- Track overlay endpoint failures by route and hotel id.
- Track import batch failures and invalid row counts.
- Track approved/applied rate-rule actions separately from display-only overlay reads.
- Alert managers when a high-demand upcoming date has no reviewed calendar item or no rate guidance, if alerts are enabled.
