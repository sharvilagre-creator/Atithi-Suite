# Tasks: Reports + Dashboard Module

**Input**: Design documents from `specs/028-reports-dashboard/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/reports-dashboard.md`, `quickstart.md`
**Tests**: Required for API/OpenAPI exposure, service validation, repository stored-procedure calls, Angular service contracts, dashboard UI, report workbench UI, and build validation.
**Organization**: Tasks are grouped by user story so each dashboard/report slice can be implemented and verified independently after the shared foundation is ready.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm current feature context, repo patterns, and navigation/API extension points before implementation.

- [X] T001 Review feature scope and priorities in `specs/028-reports-dashboard/spec.md`, `specs/028-reports-dashboard/plan.md`, and `specs/028-reports-dashboard/contracts/reports-dashboard.md`
- [X] T002 [P] Update active Speckit feature context in `.specify/feature.json` and `.github/copilot-instructions.md`
- [X] T003 [P] Review existing Dapper repository and stored procedure style in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T004 [P] Review existing API registration and policy style in `src/AtithiSuite.API/Program.cs` and `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T005 [P] Review existing Angular admin routing and menu style in `frontend/src/app/app.routes.ts` and `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Create shared DTOs, contracts, persistence script, service/repository skeletons, Angular models, and cross-cutting authorization that all stories depend on.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T006 Create dashboard/report DTOs, query models, export DTOs, and permission constants in `src/AtithiSuite.Application/DTOs/Reports/ReportsDashboardDtos.cs`
- [X] T007 Create repository interface, command models, and result models in `src/AtithiSuite.Core/Interfaces/IReportsDashboardRepository.cs`
- [X] T008 Create application service validation, default date handling, page-size clamping, and mapping skeleton in `src/AtithiSuite.Application/Services/ReportsDashboardService.cs`
- [X] T009 Create reporting SQL script with `ReportDefinitions`, `ReportExportHistories`, `DailyHotelStatistics`, recommended indexes, and stored procedure shells in `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
- [X] T010 Create Dapper stored-procedure repository skeleton in `src/AtithiSuite.Infrastructure/Repositories/ReportsDashboardRepository.cs`
- [X] T011 Register `IReportsDashboardRepository`, `IReportsDashboardService`, and dashboard/report/export policies in `src/AtithiSuite.Infrastructure/DependencyInjection.cs` and `src/AtithiSuite.API/Program.cs`
- [X] T012 [P] Create Angular dashboard/report TypeScript models in `frontend/src/app/core/models/reports-dashboard.model.ts`
- [X] T013 [P] Create Angular HTTP service skeleton in `frontend/src/app/core/services/reports-dashboard.service.ts`
- [X] T014 [P] Create API/OpenAPI test fixture for report/dashboard endpoint exposure in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs`

**Checkpoint**: Shared backend, SQL, authorization, and Angular contracts are ready.

---

## Phase 3: User Story 1 - Front Desk Dashboard (Priority: P1)

**Goal**: Front desk users can see arrivals, departures, in-house guests, pending check-ins/checkouts, unassigned rooms, balance due, no-show pending, and room availability for one hotel business date.

**Independent Test**: Open `/admin/dashboards/front-desk` for a hotel/date and verify KPI cards and operational panels load without any booking, payment, room, or invoice write operation.

### Tests and Contracts for User Story 1

- [X] T015 [P] [US1] Add OpenAPI assertions for `GET /api/v1/hotels/{hotelId}/dashboard/front-desk` in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs`
- [X] T016 [P] [US1] Add service validation tests for front desk `businessDate` and hotel scope in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardServiceTests.cs`
- [X] T017 [P] [US1] Add Angular service tests for `frontDeskDashboard` request parameters in `frontend/src/app/core/services/reports-dashboard.service.spec.ts`
- [X] T018 [P] [US1] Add Angular dashboard UI tests for front desk KPI and panel rendering in `frontend/src/app/features/reports-dashboard/dashboard-page.component.spec.ts`

### Implementation for User Story 1

- [X] T019 [US1] Implement `dbo.sp_Dashboard_FrontDesk` counts and operational panels in `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
- [X] T020 [US1] Implement `GetFrontDeskDashboardAsync` stored-procedure call in `src/AtithiSuite.Infrastructure/Repositories/ReportsDashboardRepository.cs`
- [X] T021 [US1] Implement front desk validation and DTO mapping in `src/AtithiSuite.Application/Services/ReportsDashboardService.cs`
- [X] T022 [US1] Add `GET hotels/{hotelId}/dashboard/front-desk` endpoint and policy response metadata in `src/AtithiSuite.API/Controllers/ReportsDashboardController.cs`
- [X] T023 [US1] Implement front desk dashboard mode, KPI cards, linked panels, empty states, and loading/error states in `frontend/src/app/features/reports-dashboard/dashboard-page.component.ts`
- [X] T024 [US1] Wire the Front Desk Dashboard menu item to `admin/dashboards/front-desk` in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

**Checkpoint**: Front Desk Dashboard works independently and can drill into linked reports.

---

## Phase 4: User Story 2 - Management Dashboard (Priority: P1)

**Goal**: Management users can view booking, occupancy, revenue, payment, cancellation, no-show, ADR, RevPAR, booking source, and room type performance for a date range.

**Independent Test**: Open `/admin/dashboards/management` with a date range and verify summary KPIs, trends, source breakdown, and room type performance load from read-only stored procedures.

### Tests and Contracts for User Story 2

- [X] T025 [P] [US2] Add OpenAPI assertions for `GET /api/v1/hotels/{hotelId}/dashboard/management` in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs`
- [X] T026 [P] [US2] Add service validation tests for management `fromDate`/`toDate` range behavior in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardServiceTests.cs`
- [X] T027 [P] [US2] Add Angular dashboard UI tests for management KPI, trend, source, and room-type sections in `frontend/src/app/features/reports-dashboard/dashboard-page.component.spec.ts`

### Implementation for User Story 2

- [X] T028 [US2] Implement `dbo.sp_Dashboard_Management` KPIs, revenue trend, occupancy trend, booking source breakdown, and room type performance in `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
- [X] T029 [US2] Implement `GetManagementDashboardAsync` multi-result stored-procedure mapping in `src/AtithiSuite.Infrastructure/Repositories/ReportsDashboardRepository.cs`
- [X] T030 [US2] Implement management date-range validation and DTO mapping in `src/AtithiSuite.Application/Services/ReportsDashboardService.cs`
- [X] T031 [US2] Add `GET hotels/{hotelId}/dashboard/management` endpoint and policy response metadata in `src/AtithiSuite.API/Controllers/ReportsDashboardController.cs`
- [X] T032 [US2] Implement management dashboard mode, KPI cards, chart bars, breakdown lists, room-type table, and responsive layout in `frontend/src/app/features/reports-dashboard/dashboard-page.component.ts`
- [X] T033 [US2] Wire the Management Dashboard menu item to `admin/dashboards/management` in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

**Checkpoint**: Management Dashboard works independently for any valid hotel/date range.

---

## Phase 5: User Story 3 - Revenue and Payment Dashboard (Priority: P1)

**Goal**: Accounts and management users can view room revenue, extra revenue, invoice revenue, tax, payment collection, refunds, outstanding balance, revenue trend, and payment method split.

**Independent Test**: Open `/admin/dashboards/revenue` for a hotel/date range and group by day, week, or month; verify successful inbound payments and outbound refunds are separated.

### Tests and Contracts for User Story 3

- [X] T034 [P] [US3] Add OpenAPI assertions for `GET /api/v1/hotels/{hotelId}/dashboard/revenue` in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs`
- [X] T035 [P] [US3] Add service validation tests for `groupBy=day|week|month` and invalid date ranges in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardServiceTests.cs`
- [X] T036 [P] [US3] Add Angular service tests for revenue dashboard group-by query parameters in `frontend/src/app/core/services/reports-dashboard.service.spec.ts`
- [X] T037 [P] [US3] Add Angular dashboard UI tests for revenue KPI, trend, and payment split rendering in `frontend/src/app/features/reports-dashboard/dashboard-page.component.spec.ts`

### Implementation for User Story 3

- [X] T038 [US3] Implement `dbo.sp_Dashboard_Revenue` invoice revenue, tax, payment collection, refunds, outstanding balance, trend, and method split in `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
- [X] T039 [US3] Implement `GetRevenueDashboardAsync` multi-result stored-procedure mapping in `src/AtithiSuite.Infrastructure/Repositories/ReportsDashboardRepository.cs`
- [X] T040 [US3] Implement revenue dashboard group-by validation and DTO mapping in `src/AtithiSuite.Application/Services/ReportsDashboardService.cs`
- [X] T041 [US3] Add `GET hotels/{hotelId}/dashboard/revenue` endpoint and policy response metadata in `src/AtithiSuite.API/Controllers/ReportsDashboardController.cs`
- [X] T042 [US3] Implement revenue dashboard mode, group-by control, revenue cards, trend chart, and payment method split in `frontend/src/app/features/reports-dashboard/dashboard-page.component.ts`
- [X] T043 [US3] Wire the Revenue Dashboard menu item to `admin/dashboards/revenue` in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

**Checkpoint**: Revenue Dashboard works independently and respects invoice/payment/refund reporting rules.

---

## Phase 6: User Story 4 - Housekeeping and Maintenance Dashboards (Priority: P1)

**Goal**: Housekeeping and maintenance supervisors can view dirty rooms, cleaning tasks, inspections, open requests, urgent issues, out-of-service, out-of-order, and average resolution time.

**Independent Test**: Open `/admin/dashboards/housekeeping` and `/admin/dashboards/maintenance` for a hotel/date and verify counts are hotel-scoped and read-only.

### Tests and Contracts for User Story 4

- [X] T044 [P] [US4] Add OpenAPI assertions for housekeeping and maintenance summary dashboard endpoints in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs`
- [X] T045 [P] [US4] Add service validation tests for housekeeping and maintenance business-date defaults in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardServiceTests.cs`
- [X] T046 [P] [US4] Add Angular dashboard UI tests for housekeeping and maintenance summary cards in `frontend/src/app/features/reports-dashboard/dashboard-page.component.spec.ts`

### Implementation for User Story 4

- [X] T047 [US4] Implement `dbo.sp_Dashboard_HousekeepingSummary` and `dbo.sp_Dashboard_MaintenanceSummary` in `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
- [X] T048 [US4] Implement `GetHousekeepingSummaryAsync` and `GetMaintenanceSummaryAsync` stored-procedure calls in `src/AtithiSuite.Infrastructure/Repositories/ReportsDashboardRepository.cs`
- [X] T049 [US4] Implement housekeeping and maintenance DTO mapping in `src/AtithiSuite.Application/Services/ReportsDashboardService.cs`
- [X] T050 [US4] Add `GET hotels/{hotelId}/dashboard/housekeeping-summary` and `GET hotels/{hotelId}/dashboard/maintenance-summary` endpoints in `src/AtithiSuite.API/Controllers/ReportsDashboardController.cs`
- [X] T051 [US4] Implement housekeeping and maintenance dashboard modes, cards, empty states, and linked report actions in `frontend/src/app/features/reports-dashboard/dashboard-page.component.ts`
- [X] T052 [US4] Wire Housekeeping and Maintenance Dashboard menu items in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

**Checkpoint**: Housekeeping and Maintenance dashboards work independently from the prior operational module.

---

## Phase 7: User Story 5 - MVP Report Workbench (Priority: P1)

**Goal**: Users can open company-standard report screens with common filters, summary totals, server-side pagination, sorting, print, and export tracking for the MVP report catalog.

**Independent Test**: Open `/admin/reports/booking-report`, apply filters, sort/paginate, print, and request Excel/PDF/Csv export metadata; repeat for the MVP report codes listed in the contract.

### Tests and Contracts for User Story 5

- [X] T053 [P] [US5] Add OpenAPI assertions for `GET /api/v1/reports/definitions`, `GET /api/v1/reports/{reportCode}`, and `POST /api/v1/reports/{reportCode}/export` in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs`
- [X] T054 [P] [US5] Add service validation tests for report codes, export formats, page sizes, sorting, and invalid date ranges in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardServiceTests.cs`
- [X] T055 [P] [US5] Add repository mapping tests for report grid multi-result sets and export history response in `tests/AtithiSuite.API.Tests/Reports/ReportsDashboardRepositoryTests.cs`
- [X] T056 [P] [US5] Add Angular service tests for definitions, report execution, and export requests in `frontend/src/app/core/services/reports-dashboard.service.spec.ts`
- [X] T057 [P] [US5] Add Angular workbench tests for filters, summary cards, sorting, pagination, export, empty state, and print controls in `frontend/src/app/features/reports-dashboard/report-workbench-page.component.spec.ts`

### Implementation for User Story 5

- [X] T058 [US5] Seed active MVP report definitions and report routes in `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
- [X] T059 [US5] Implement `dbo.sp_Report_GetDefinitions`, `dbo.sp_Report_Execute`, and `dbo.sp_Report_CreateExportHistory` in `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
- [X] T060 [US5] Implement report definition, report execution, dynamic row dictionary, and export history repository methods in `src/AtithiSuite.Infrastructure/Repositories/ReportsDashboardRepository.cs`
- [X] T061 [US5] Implement report definition, report query, pagination/sorting, export validation, and file-name mapping in `src/AtithiSuite.Application/Services/ReportsDashboardService.cs`
- [X] T062 [US5] Add report metadata, execution, and export endpoints in `src/AtithiSuite.API/Controllers/ReportsDashboardController.cs`
- [X] T063 [US5] Implement Angular report workbench filters, summary cards, data grid, sorting, pagination, export actions, print layout, loading, and error states in `frontend/src/app/features/reports-dashboard/report-workbench-page.component.ts`
- [X] T064 [US5] Wire report routes, legacy redirects, and MVP report menu items in `frontend/src/app/app.routes.ts` and `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T065 [US5] Update report quickstart and smoke-test examples in `specs/028-reports-dashboard/quickstart.md`

**Checkpoint**: MVP reports are company-standard, read-only, paginated, printable, and export-tracked.

---

## Final Phase: Polish & Cross-Cutting Concerns

**Purpose**: Validate quality gates, responsive behavior, SQL safety, and operational readiness across all stories.

- [X] T066 [P] Review report stored procedures for read-only behavior, failed/cancelled payment exclusion, invoice snapshot usage, and recommended indexes in `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
- [X] T067 [P] Review responsive layout, mobile overflow, printable sections, and empty/error states in `frontend/src/app/features/reports-dashboard/dashboard-page.component.ts` and `frontend/src/app/features/reports-dashboard/report-workbench-page.component.ts`
- [X] T068 Run backend build validation with `dotnet build .\atithi-suite.slnx` for `atithi-suite.slnx`
- [X] T069 Run focused report/dashboard API tests with `dotnet test .\tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter ReportsDashboard` for `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [X] T070 Run Angular development build with `npm run build -- --configuration development` for `frontend/package.json`
- [X] T071 Smoke-test dashboard and report routes from `specs/028-reports-dashboard/quickstart.md` using `frontend/src/app/app.routes.ts`
- [X] T072 Record implementation status, validation results, and any deferred binary export work in `specs/028-reports-dashboard/tasks.md` and `specs/028-reports-dashboard/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1: Setup** has no dependencies and can start immediately.
- **Phase 2: Foundational** depends on Phase 1 and blocks all user stories.
- **Phase 3: Front Desk Dashboard (US1)** depends on Phase 2.
- **Phase 4: Management Dashboard (US2)** depends on Phase 2.
- **Phase 5: Revenue and Payment Dashboard (US3)** depends on Phase 2.
- **Phase 6: Housekeeping and Maintenance Dashboards (US4)** depends on Phase 2.
- **Phase 7: MVP Report Workbench (US5)** depends on Phase 2 and provides drill-down targets for dashboard KPI links.
- **Final Phase** depends on whichever user stories are selected for release.

### User Story Dependencies

- **US1 Front Desk Dashboard**: Can be delivered first after foundation and is the recommended MVP demo slice.
- **US2 Management Dashboard**: Can run in parallel with US1 after foundation.
- **US3 Revenue and Payment Dashboard**: Can run in parallel with US2 after foundation; shares SQL source tables with US5 financial reports.
- **US4 Housekeeping and Maintenance Dashboards**: Can run in parallel with US1-US3 after foundation; depends on existing housekeeping/maintenance operational tables.
- **US5 MVP Report Workbench**: Can run in parallel after foundation, but dashboard card links become fully useful after US5 report routes are available.

### Within Each User Story

- Write tests and OpenAPI assertions first where practical.
- Implement SQL stored procedure outputs before repository mapping.
- Implement repository mapping before application service mapping.
- Implement service validation before controller endpoints are considered complete.
- Implement Angular service contract before Angular component UI.
- Complete each checkpoint before moving that story to done.

---

## Parallel Execution Examples

### Setup and Foundation

```text
Task: T003 Review Dapper patterns in src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs
Task: T004 Review API DI/policy patterns in src/AtithiSuite.API/Program.cs and src/AtithiSuite.Infrastructure/DependencyInjection.cs
Task: T012 Create Angular models in frontend/src/app/core/models/reports-dashboard.model.ts
Task: T014 Create OpenAPI test fixture in tests/AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs
```

### US1 Front Desk Dashboard

```text
Task: T015 OpenAPI assertions in tests/AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs
Task: T016 Service validation tests in tests/AtithiSuite.API.Tests/Reports/ReportsDashboardServiceTests.cs
Task: T017 Angular service tests in frontend/src/app/core/services/reports-dashboard.service.spec.ts
Task: T018 Angular UI tests in frontend/src/app/features/reports-dashboard/dashboard-page.component.spec.ts
```

### US2-US4 Dashboard Slices

```text
Task: T028 Management SQL in src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql
Task: T038 Revenue SQL in src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql
Task: T047 Housekeeping/Maintenance SQL in src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql
```

Only one worker should edit `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql` at a time, but test work and Angular work can proceed in parallel.

### US5 Report Workbench

```text
Task: T053 OpenAPI report endpoint assertions in tests/AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs
Task: T056 Angular service tests in frontend/src/app/core/services/reports-dashboard.service.spec.ts
Task: T057 Angular workbench tests in frontend/src/app/features/reports-dashboard/report-workbench-page.component.spec.ts
Task: T063 Angular report workbench implementation in frontend/src/app/features/reports-dashboard/report-workbench-page.component.ts
```

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 (US1 Front Desk Dashboard).
3. Complete the minimum US5 report routes needed for front desk KPI drill-downs.
4. Validate with backend build, focused API tests, Angular build, and quickstart smoke routes.

### Incremental Delivery

1. Add US1 Front Desk Dashboard for daily operations.
2. Add US2 Management Dashboard for owner/manager summaries.
3. Add US3 Revenue and Payment Dashboard for accounts.
4. Add US4 Housekeeping and Maintenance summaries for supervisors.
5. Add the full US5 MVP report workbench for company-standard drill-down reports, export history, and print support.

### Deferred Hardening

- Binary Excel/PDF file generation and storage after export metadata tracking is validated.
- Scheduled report delivery and email notifications after the Notification Module.
- Daily summary-table aggregation jobs when live dashboard procedures need additional performance tuning.

