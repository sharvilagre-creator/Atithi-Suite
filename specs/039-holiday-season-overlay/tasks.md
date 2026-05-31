# Tasks: Holiday / Season Demand Calendar Overlay

**Input**: Design documents from `/specs/039-holiday-season-overlay/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/demand-calendar-api.md`, `quickstart.md`

**Tests**: Required by the Atithi Suite constitution. Backend API/application changes need unit or integration coverage, API changes need OpenAPI metadata or contract assertions, and Angular changes need service/UI/error-state coverage where applicable.

**Organization**: Tasks are grouped by user story to keep each increment independently buildable, testable, and demoable.

## Phase 1: Setup (Shared Context)

**Purpose**: Confirm the existing planner, rate-inventory, reporting, permission, and audit patterns before implementation.

- [x] T001 Confirm feature docs and MVP boundaries in `specs/039-holiday-season-overlay/spec.md`
- [x] T002 [P] Review existing planner API/service/repository contracts in `src/AtithiSuite.API/Controllers/BookingPlannerController.cs`, `src/AtithiSuite.Application/Services/BookingPlannerService.cs`, and `src/AtithiSuite.Core/Interfaces/IBookingPlannerRepository.cs`
- [x] T003 [P] Review existing planner Angular models/service/component in `frontend/src/app/core/models/booking-planner.model.ts`, `frontend/src/app/core/services/booking-planner.service.ts`, and `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [x] T004 [P] Review Rate & Inventory setup routes and shell conventions in `frontend/src/app/features/rate-inventory/rate-inventory.routes.ts` and `frontend/src/app/features/rate-inventory/rate-inventory-page.component.ts`
- [x] T005 [P] Review permission and audit seed patterns in `src/AtithiSuite.API/Auth/ProductionPermissionConstants.cs` and `src/AtithiSuite.Infrastructure/Persistence/Sql/IdentityAccess/identity-access-module.sql`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared data, contracts, permissions, and service seams required before any user story can be completed.

**CRITICAL**: No user story implementation should begin until this phase is complete.

- [x] T006 Create demand calendar SQL schema, constraints, indexes, and rollback comments in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql`
- [x] T007 Add holiday calendar, season, planner overlay, and rate-rule permission constants in `src/AtithiSuite.API/Auth/ProductionPermissionConstants.cs`
- [x] T008 Update production permission seed rows and role defaults in `src/AtithiSuite.Infrastructure/Persistence/Sql/IdentityAccess/identity-access-module.sql`
- [x] T009 [P] Define demand calendar API DTOs, query types, result types, and enum string constants in `src/AtithiSuite.Application/DTOs/RateInventory/DemandCalendarDtos.cs`
- [x] T010 [P] Define demand calendar repository commands and records in `src/AtithiSuite.Core/Interfaces/IDemandCalendarRepository.cs`
- [x] T011 [P] Add Angular demand calendar models for calendars, items, mappings, seasons, rate rules, imports, and overlays in `frontend/src/app/core/models/demand-calendar.model.ts`
- [x] T012 Implement Dapper demand calendar repository shell and shared mapping helpers in `src/AtithiSuite.Infrastructure/Repositories/DemandCalendarRepository.cs`
- [x] T013 Implement demand calendar service shell, validation helpers, enum checks, and audit helper calls in `src/AtithiSuite.Application/Services/DemandCalendarService.cs`
- [x] T014 Register demand calendar service and repository dependencies in `src/AtithiSuite.API/Program.cs` and `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [x] T015 Add demand calendar Angular HTTP service shell and query serialization helpers in `frontend/src/app/core/services/demand-calendar.service.ts`
- [x] T016 [P] Add foundational SQL/schema contract assertions for table names, indexes, permissions, and stored procedure names in `tests/AtithiSuite.API.Tests/RateInventory/DemandCalendarSqlContractTests.cs`
- [x] T017 [P] Add foundational service validation tests for enum values, date ranges, and approval states in `tests/AtithiSuite.Application.Tests/RateInventory/DemandCalendarServiceTests.cs`
- [x] T018 [P] Add foundational Angular model/service serialization tests in `frontend/src/app/core/services/demand-calendar.service.spec.ts`

**Checkpoint**: Demand calendar storage, permissions, DTOs, repository/service seams, and Angular service shell are ready.

---

## Phase 3: User Story 1 - Planner Demand Overlay (Priority: P1)

**Goal**: Staff can toggle and view holiday, season, local event, weekend, long-weekend, and rate-guidance overlays in the Booking Planner without changing existing planner behavior.

**Independent Test**: Select a hotel/date range with a national holiday, a weekend, and a season; verify highlighted date headers, badges, tooltips/drawers, legend, toggles, priority behavior, and graceful fallback when no overlay data exists.

### Tests and Contracts for User Story 1

- [x] T019 [P] [US1] Add backend unit tests for planner overlay query validation and existing 62-day range limits in `tests/AtithiSuite.Application.Tests/BookingPlanner/PlannerOverlayServiceTests.cs`
- [x] T020 [P] [US1] Add backend unit tests for custom-event priority, overlapping overlays, and display-first rate guidance in `tests/AtithiSuite.Application.Tests/BookingPlanner/PlannerOverlayResolutionTests.cs`
- [x] T021 [P] [US1] Add API integration tests for `GET /api/v1/hotels/{hotelId}/planner-overlays` metadata, permissions, and error responses in `tests/AtithiSuite.API.Tests/BookingPlanner/PlannerOverlayApiTests.cs`
- [x] T022 [P] [US1] Add SQL contract assertions for overlay stored procedures and active-mapping filters in `tests/AtithiSuite.API.Tests/BookingPlanner/PlannerOverlaySqlContractTests.cs`
- [x] T023 [P] [US1] Add Angular service tests for planner overlay query flags and URL serialization in `frontend/src/app/core/services/demand-calendar.service.spec.ts`
- [x] T024 [P] [US1] Add Angular Booking Planner tests for overlay toggles, date-header badges, tooltip/drawer details, legend, and empty overlay fallback in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 1

- [x] T025 [US1] Implement `dbo.sp_PlannerOverlays_Get` for mapped calendars, seasons, weekend overlays, and date-range filtering in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql`
- [x] T026 [US1] Implement long-weekend detection and overlay-priority resolution in `src/AtithiSuite.Application/Services/DemandCalendarService.cs`
- [x] T027 [US1] Implement `GetPlannerOverlaysAsync` repository call and Dapper mapping in `src/AtithiSuite.Infrastructure/Repositories/DemandCalendarRepository.cs`
- [x] T028 [US1] Add planner overlay service contract methods in `src/AtithiSuite.Application/Services/DemandCalendarService.cs`
- [x] T029 [US1] Add `GET /api/v1/hotels/{hotelId}/planner-overlays` endpoint with response metadata and hotel access checks in `src/AtithiSuite.API/Controllers/DemandCalendarController.cs`
- [x] T030 [US1] Update OpenAPI contract notes for planner overlay schemas and errors in `specs/039-holiday-season-overlay/contracts/demand-calendar-api.md`
- [x] T031 [US1] Add Angular `plannerOverlays` service method and flag serialization in `frontend/src/app/core/services/demand-calendar.service.ts`
- [x] T032 [US1] Extend Booking Planner date state with overlay collections, include flags, loading state, and fallback state in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [x] T033 [US1] Render overlay toggles in the Booking Planner toolbar in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [x] T034 [US1] Render date-header badges, primary background priority, and non-color-only labels in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [x] T035 [US1] Render overlay tooltip or date drawer details with all same-date overlays in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [x] T036 [US1] Add overlay legend entries without breaking existing booking/status legends in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [x] T037 [US1] Add responsive overlay styles for desktop, tablet, and mobile date headers in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [x] T038 [US1] Ensure overlay load failures show non-blocking planner errors and keep existing planner data visible in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [x] T039 [US1] Update planner quickstart smoke checks for overlay toggles, fallback, and no rate mutation in `specs/039-holiday-season-overlay/quickstart.md`

**Checkpoint**: Planner overlay MVP works independently and does not mutate bookings, inventory, or rate calendars.

---

## Phase 4: User Story 2 - Manage Holiday Calendars And Events (Priority: P1)

**Goal**: Managers/admins can create, edit, import, review, and map holiday calendars and custom hotel events to a hotel.

**Independent Test**: Create national, state, and custom hotel calendars; add holiday dates; map calendars to a hotel; verify mapped and custom-priority events appear in planner overlays.

### Tests and Contracts for User Story 2

- [x] T040 [P] [US2] Add backend validation tests for holiday calendar create/update, item create/update, mapping uniqueness, and custom override flags in `tests/AtithiSuite.Application.Tests/RateInventory/HolidayCalendarServiceTests.cs`
- [x] T041 [P] [US2] Add API tests for holiday calendar, item, mapping, and import endpoints with permissions and bad-request metadata in `tests/AtithiSuite.API.Tests/RateInventory/HolidayCalendarApiTests.cs`
- [x] T042 [P] [US2] Add import validation tests for spreadsheet row errors and review states in `tests/AtithiSuite.Application.Tests/RateInventory/HolidayCalendarServiceTests.cs`
- [x] T043 [P] [US2] Add Angular service tests for holiday calendar, item, mapping, and import calls in `frontend/src/app/core/services/demand-calendar.service.spec.ts`
- [x] T044 [P] [US2] Add Angular Rate & Inventory UI tests for calendar tabs, forms, validation errors, mapping, and import review in `frontend/src/app/features/rate-inventory/holiday-season-calendar-page.component.spec.ts`

### Implementation for User Story 2

- [x] T045 [US2] Implement holiday calendar CRUD parameterized repository persistence backed by `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql`
- [x] T046 [US2] Implement holiday calendar item CRUD and review-state persistence backed by `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql`
- [x] T047 [US2] Implement hotel calendar mapping persistence and uniqueness checks backed by `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql`
- [x] T048 [US2] Implement holiday import batch persistence and row-level validation storage backed by `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql`
- [x] T049 [US2] Implement repository methods for calendars, items, mappings, and imports in `src/AtithiSuite.Infrastructure/Repositories/DemandCalendarRepository.cs`
- [x] T050 [US2] Implement service methods, authorization-sensitive validation, import row validation, and audit events in `src/AtithiSuite.Application/Services/DemandCalendarService.cs`
- [x] T051 [US2] Add holiday calendar, item, mapping, and import endpoints with response metadata in `src/AtithiSuite.API/Controllers/DemandCalendarController.cs`
- [x] T052 [US2] Add Angular service methods for holiday calendars, items, mappings, imports, and review actions in `frontend/src/app/core/services/demand-calendar.service.ts`
- [x] T053 [US2] Add Holiday / Season Calendar route under Rate & Inventory setup in `frontend/src/app/features/rate-inventory/rate-inventory.routes.ts`
- [x] T054 [US2] Add Masters / Setup menu entry for Holiday / Season Calendar in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [x] T055 [US2] Build Holiday Calendars, Holiday Dates, Hotel Mapping, and Import Holidays tabs in `frontend/src/app/features/rate-inventory/holiday-season-calendar-page.component.ts`
- [x] T056 [US2] Add form validation, disabled states, import row errors, and audit-friendly user messages in `frontend/src/app/features/rate-inventory/holiday-season-calendar-page.component.ts`
- [x] T057 [US2] Update API contract examples for calendar, item, mapping, and import workflows in `specs/039-holiday-season-overlay/contracts/demand-calendar-api.md`

**Checkpoint**: Calendar management and hotel mapping can be tested independently and feed the planner overlay endpoint.

---

## Phase 5: User Story 3 - Manage Seasons And Rate Suggestions (Priority: P2)

**Goal**: Managers can define seasons, date ranges, and rate-impact guidance while manager approval remains mandatory before rate calendar changes.

**Independent Test**: Create a peak season with a date range and suggested minimum stay; verify the planner highlights the range and shows guidance while `RoomRateCalendars` remain unchanged until approval/apply.

### Tests and Contracts for User Story 3

- [X] T058 [P] [US3] Add backend validation tests for season, date range, weekday/weekend applicability, and exclusive end-date rules in `tests/AtithiSuite.Application.Tests/RateInventory/SeasonServiceTests.cs`
- [X] T059 [P] [US3] Add backend validation tests for season rate-rule approval and no automatic `RoomRateCalendar` mutation in `tests/AtithiSuite.Application.Tests/RateInventory/SeasonRateRuleServiceTests.cs`
- [X] T060 [P] [US3] Add API tests for season, date range, rate-rule, submit, approve, and apply endpoint metadata in `tests/AtithiSuite.API.Tests/RateInventory/SeasonApiTests.cs`
- [X] T061 [P] [US3] Add Angular UI tests for Seasons, Date Ranges, and Rate Rules tabs in `frontend/src/app/features/rate-inventory/holiday-season-calendar-page.component.spec.ts`
- [X] T062 [P] [US3] Add planner UI tests for season range badges and rate-guidance tooltip text in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 3

- [X] T063 [US3] Implement season, season date range, and season rate-rule SQL persistence in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql`
- [X] T064 [US3] Implement season repository methods for list, create, update, date ranges, and rate rules in `src/AtithiSuite.Infrastructure/Repositories/DemandCalendarRepository.cs`
- [X] T065 [US3] Implement season service validation, exclusive end-date handling, rate-rule approval transitions, and audit events in `src/AtithiSuite.Application/Services/DemandCalendarService.cs`
- [X] T066 [US3] Add season, date range, rate-rule, submit-approval, approve, and apply endpoints in `src/AtithiSuite.API/Controllers/DemandCalendarController.cs`
- [X] T067 [US3] Guard rate-rule apply behavior so only approved rules with `rate-rule.apply` can update `RoomRateCalendars` in `src/AtithiSuite.Application/Services/DemandCalendarService.cs`
- [X] T068 [US3] Integrate approved rate-rule application with existing rate inventory repository paths in `src/AtithiSuite.Infrastructure/Repositories/DemandCalendarRepository.cs`
- [X] T069 [US3] Add Angular service methods for seasons, date ranges, rate rules, approval, and apply actions in `frontend/src/app/core/services/demand-calendar.service.ts`
- [X] T070 [US3] Build Seasons, Season Date Ranges, and Rate Rules tabs in `frontend/src/app/features/rate-inventory/holiday-season-calendar-page.component.ts`
- [X] T071 [US3] Add approval-state labels, manager approval actions, and no-auto-apply warnings in `frontend/src/app/features/rate-inventory/holiday-season-calendar-page.component.ts`
- [X] T072 [US3] Show season rate guidance, minimum stay, stop-sell, CTA, and CTD details in planner overlay tooltip/drawer in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T073 [US3] Update quickstart with season range and approval smoke checks in `specs/039-holiday-season-overlay/quickstart.md`

**Checkpoint**: Seasons and rate suggestions are usable while rate application remains controlled and auditable.

---

## Phase 6: User Story 4 - Demand Calendar Reporting And Alerts (Priority: P3)

**Goal**: Managers can filter reports and dashboard warnings by holiday, season, event, long weekend, and demand level.

**Independent Test**: Filter a revenue or occupancy report to holiday/season dates and verify manager-facing metrics and upcoming-demand warnings are correct.

### Tests and Contracts for User Story 4

- [X] T074 [P] [US4] Add backend tests for overlay filter criteria and demand-level filtering in `tests/AtithiSuite.Application.Tests/Reports/DemandCalendarReportFilterTests.cs`
- [X] T075 [P] [US4] Add API tests for report/dashboard overlay filters and warning metadata in `tests/AtithiSuite.API.Tests/Reports/DemandCalendarReportApiTests.cs`
- [X] T076 [P] [US4] Add Angular report/dashboard UI tests for overlay filters and warning cards in `frontend/src/app/features/reports-dashboard/dashboard-page.component.spec.ts` and `frontend/src/app/features/reports-dashboard/report-workbench-page.component.spec.ts`

### Implementation for User Story 4

- [X] T077 [US4] Add overlay filter parameters to report DTOs and queries in `src/AtithiSuite.Application/DTOs/Reports/ReportsDashboardDtos.cs`
- [X] T078 [US4] Add demand-calendar filter support to report service aggregation in `src/AtithiSuite.Application/Services/ReportsDashboardService.cs`
- [X] T079 [US4] Add report repository filtering against resolved overlay dates in `src/AtithiSuite.Infrastructure/Repositories/ReportsDashboardRepository.cs`
- [X] T080 [US4] Add report/dashboard API metadata for overlay filters and warning responses in `src/AtithiSuite.API/Controllers/ReportsDashboardController.cs`
- [X] T081 [US4] Add frontend overlay filter controls to reports/dashboard views in `frontend/src/app/features/reports-dashboard/dashboard-page.component.ts` and `frontend/src/app/features/reports-dashboard/report-workbench-page.component.ts`
- [X] T082 [US4] Add upcoming high-demand warning cards for missing rate guidance or low inventory in `frontend/src/app/features/reports-dashboard/dashboard-page.component.ts`
- [X] T083 [US4] Update report and dashboard contract notes in `specs/039-holiday-season-overlay/contracts/demand-calendar-api.md`
- [X] T084 [US4] Update quickstart with report filtering and warning smoke checks in `specs/039-holiday-season-overlay/quickstart.md`

**Checkpoint**: Demand calendar context is available for manager reporting without exposing internal revenue notes to customers.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Final hardening, documentation, accessibility, and verification across all selected stories.

- [X] T085 [P] Review all new API endpoints for OpenAPI schemas, auth requirements, and error responses in `src/AtithiSuite.API/Controllers/DemandCalendarController.cs`
- [X] T086 [P] Review accessibility and non-color-only overlay indicators in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T087 [P] Review responsive behavior for Rate & Inventory calendar tabs on mobile/tablet/desktop in `frontend/src/app/features/rate-inventory/holiday-season-calendar-page.component.ts`
- [X] T088 [P] Review audit log coverage for calendar, mapping, season, import, approval, and apply actions in `src/AtithiSuite.Application/Services/DemandCalendarService.cs`
- [X] T089 [P] Review customer-facing boundary to prevent internal demand and revenue notes from leaking in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T090 Run backend test suite and record residual gaps in `specs/039-holiday-season-overlay/quickstart.md`
- [x] T091 Run Angular service/component tests and production build and record residual gaps in `specs/039-holiday-season-overlay/quickstart.md`
- [X] T092 Verify SQL deployment, rollback comments, and permission seeds in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/holiday-season-overlays.sql`
- [x] T093 Update final implementation notes, monitoring, and rollback status in `specs/039-holiday-season-overlay/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks every user story.
- **User Story 1 (Phase 3)**: Depends on Foundational; recommended MVP.
- **User Story 2 (Phase 4)**: Depends on Foundational and can run alongside US1, but planner verification is easier after US1 overlay endpoint exists.
- **User Story 3 (Phase 5)**: Depends on Foundational and benefits from US2 setup UI patterns.
- **User Story 4 (Phase 6)**: Depends on resolved overlay data from US1 and master data from US2/US3.
- **Polish (Phase 7)**: Depends on all selected stories for the release.

### User Story Dependencies

- **US1 Planner Demand Overlay (P1)**: MVP after Foundation.
- **US2 Manage Holiday Calendars And Events (P1)**: Can start after Foundation; required for production-quality overlay data.
- **US3 Manage Seasons And Rate Suggestions (P2)**: Can start after Foundation; rate-rule application should wait until season CRUD is complete.
- **US4 Demand Calendar Reporting And Alerts (P3)**: Starts after overlay resolution and master data are stable.

### Parallel Opportunities

- T002 through T005 can run in parallel.
- T009 through T011 and T016 through T018 can run in parallel after T006 through T008 are scoped.
- US1 tests T019 through T024 can run in parallel before US1 implementation.
- US2 tests T040 through T044 can run in parallel before US2 implementation.
- US3 tests T058 through T062 can run in parallel before US3 implementation.
- US4 tests T074 through T076 can run in parallel before US4 implementation.
- Different UI and backend tasks can run in parallel when they do not touch the same file.

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 for display-only planner overlays.
3. Validate that planner views still work with overlays disabled, enabled, and unavailable.
4. Stop before rate-rule application if the release only needs planner highlighting.

### Incremental Delivery

1. Deliver planner overlay MVP from US1.
2. Add calendar/event management from US2 so hotel admins can maintain real data.
3. Add season/rate guidance from US3 with approval before rate mutation.
4. Add report/dashboard filters and alerts from US4.

### Risk Controls

- Keep overlay reads separate from booking planner reads until the endpoint is stable.
- Keep rate-rule guidance display-only until approval and audit are verified.
- Preserve existing booking, room rack, room block, maintenance, drag, resize, split, and merge behavior.
- Run quickstart smoke checks after each story checkpoint.
