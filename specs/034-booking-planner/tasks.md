# Tasks: Admin Booking Planner

**Input**: Design documents from `/specs/034-booking-planner/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/booking-planner-api.md`, `quickstart.md`

**Tests**: Backend API/service changes require unit or integration coverage where practical. Angular planner changes require service/component coverage for major view behavior, filters, navigation, and error states.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after the shared foundation is complete.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and does not depend on incomplete tasks.
- **[Story]**: User story label from `spec.md`.
- All task descriptions include exact file paths.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Prepare dependencies, feature docs, and route/menu ownership before feature work.

- [X] T001 Add Angular CDK virtual scroll dependency in `frontend/package.json` and `frontend/package-lock.json`
- [X] T002 [P] Confirm Booking Planner feature docs reference current requirements in `specs/034-booking-planner/spec.md`
- [X] T003 [P] Confirm implementation plan includes Angular CDK virtual scroll and stored procedure constraints in `specs/034-booking-planner/plan.md`
- [X] T004 [P] Confirm API contract includes planner, day summary, and month summary endpoints in `specs/034-booking-planner/contracts/booking-planner-api.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared backend and frontend contracts that all planner views consume.

**CRITICAL**: No user story can be completed until this phase is complete.

- [X] T005 Define planner API DTOs including room building metadata in `src/AtithiSuite.Application/DTOs/Booking/BookingPlannerDtos.cs`
- [X] T006 Define planner repository commands and records including room, booking, block, summary, and room status records in `src/AtithiSuite.Core/Interfaces/IBookingPlannerRepository.cs`
- [X] T007 Implement `dbo.sp_BookingPlanner_Get` multi-result stored procedure for rooms, bookings, room blocks, maintenance blocks, daily summaries, and summary in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/booking-planner-stored-procedures.sql`
- [X] T008 Implement Dapper `QueryMultipleAsync` planner repository and day/month transformations in `src/AtithiSuite.Infrastructure/Repositories/BookingPlannerRepository.cs`
- [X] T009 Implement planner service validation for views, date ranges, booking statuses, and payment statuses in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T010 Implement planner API controller endpoints and response metadata in `src/AtithiSuite.API/Controllers/BookingPlannerController.cs`
- [X] T011 Register booking planner repository in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T012 Register booking planner service in `src/AtithiSuite.API/Program.cs`
- [X] T013 Define Angular planner API models in `frontend/src/app/core/models/booking-planner.model.ts`
- [X] T014 Implement Angular planner HTTP service in `frontend/src/app/core/services/booking-planner.service.ts`
- [X] T015 Add admin planner, new booking, payment, check-in, and cancel routes in `frontend/src/app/app.routes.ts`
- [X] T016 Add Front Office Booking Planner menu item in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

**Checkpoint**: Foundation ready. User story implementation can begin.

---

## Phase 3: User Story 1 - Weekly Room Rack (Priority: P1)

**Goal**: Admin opens Booking Planner and sees rooms as rows, dates as columns, and bookings or blocks as horizontal bars.

**Independent Test**: Select a hotel and week; verify default Week Room Rack, sticky room/date axes, grouped/virtualized room rows, booking bars, maintenance blocks, legend, date navigation, empty-cell action, and booking quick drawer.

### Tests and Contracts for User Story 1

- [X] T017 [P] [US1] Add backend integration test for overlapping booking range and room/block result sets in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerApiTests.cs`
- [X] T018 [P] [US1] Add backend service validation tests for week planner date range and payment status filters in `tests/AtithiSuite.Application.Tests/BookingPlanner/BookingPlannerServiceTests.cs`
- [X] T019 [P] [US1] Add Angular service tests for planner query parameter serialization in `frontend/src/app/core/services/booking-planner.service.spec.ts`
- [X] T020 [P] [US1] Add Angular component tests for default week view, legend, date navigation, and empty-cell navigation in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 1

- [X] T021 [US1] Build Booking Planner toolbar, hotel/date filters, view switcher, Today/Prev/Next navigation, summary cards, and legend in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T022 [US1] Implement Week Room Rack rendering with sticky date header, sticky room column, CDK virtual scroll rows, and floor/room-type grouping in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T023 [US1] Precompute rack row data, booking bar grid positions, block bar grid positions, busy dates, and status CSS classes in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T024 [US1] Render booking bars with guest name, booking number, booking status, payment status, and room type in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T025 [US1] Render maintenance and out-of-order blocks with text labels and non-color-only status cues in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T026 [US1] Implement empty room/date click navigation to New Reservation with hotel, room, room type, preferred room, and check-in query parameters in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T027 [US1] Implement booking quick view drawer with full booking actions including View, Edit, Payment, Check-in, Checkout, Cancel, Mark No-show, Print Voucher, and Send Confirmation in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T028 [US1] Implement date header click Date Summary drawer with arrivals, departures, in-house, available, blocked, occupancy, and revenue in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T029 [US1] Move shared drawer styling under the planner selector in `frontend/src/styles.css`

**Checkpoint**: User Story 1 is independently usable as the operational room rack MVP.

---

## Phase 4: User Story 2 - Daily Operations (Priority: P1)

**Goal**: Reception can switch to Today or Day view and manage arrivals, departures, in-house guests, room assignment readiness, balances, and housekeeping coordination.

**Independent Test**: Select Day view for a known date; verify arrivals, departures, in-house sections, room statuses, summary counts, balance-aware actions, and room drawer.

### Tests and Contracts for User Story 2

- [X] T030 [P] [US2] Add backend integration test for day summary arrivals, departures, in-house guests, and room statuses in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerApiTests.cs`
- [X] T031 [P] [US2] Add Angular component tests for Today/Day view sections and balance-aware action labels in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 2

- [X] T032 [US2] Implement Today and Day view data loading through planner and day summary API calls in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T033 [US2] Implement Arrivals, Departures, and In-house sections with booking number, guest, room type/room, ETA, payment, balance, and action labels in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T034 [US2] Implement daily Room Status list with occupancy, housekeeping, current guest, upcoming booking, and action labels in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T035 [US2] Implement room detail drawer with room type, building, floor, occupancy, housekeeping, maintenance, current guest, upcoming booking, and room action links in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`

**Checkpoint**: User Story 2 works independently for front desk operations.

---

## Phase 5: User Story 3 - Month Management View (Priority: P2)

**Goal**: Manager can inspect month-level daily booking counts, arrivals, departures, in-house, available rooms, occupancy, and revenue, then drill into a date.

**Independent Test**: Select Month view for May 2026; verify daily summary cells and date click drill-down to Day view.

### Tests and Contracts for User Story 3

- [X] T036 [P] [US3] Add backend integration test for month summary daily rows and month aggregate values in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerApiTests.cs`
- [X] T037 [P] [US3] Add Angular component tests for month cell rendering and date drill-down behavior in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 3

- [X] T038 [US3] Implement Month view range calculation and daily summary mapping in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T039 [US3] Render month calendar cells with bookings, arrivals, departures, in-house, available rooms, occupancy, and revenue in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T040 [US3] Implement month date cell click to switch to Day view for the selected date in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`

**Checkpoint**: User Story 3 works independently for management overview.

---

## Phase 6: User Story 4 - Searchable List View (Priority: P2)

**Goal**: Admin can switch to List view and scan/search filtered bookings with operational actions.

**Independent Test**: Apply booking status, payment status, room type, floor, source, and search filters; verify list rows and quick drawer actions.

### Tests and Contracts for User Story 4

- [X] T041 [P] [US4] Add backend integration test for planner filters and unassigned booking list results in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerApiTests.cs`
- [X] T042 [P] [US4] Add Angular component tests for List view filters, row rendering, and quick drawer open behavior in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 4

- [X] T043 [US4] Implement List view deduplication, filter application, and booking table rendering in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T044 [US4] Wire List view row actions to existing booking view, edit, payment, check-in, checkout, cancel, and no-show routes in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T045 [US4] Ensure unassigned bookings display as unassigned without breaking rack, day, or list views in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`

**Checkpoint**: User Story 4 works independently for search and operational review.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Verification, performance, documentation, and production-readiness checks across all stories.

- [X] T046 [P] Verify SQL stored procedure deployment instructions in `specs/034-booking-planner/quickstart.md`
- [X] T047 [P] Update planner API contract examples with building metadata and legend/status notes in `specs/034-booking-planner/contracts/booking-planner-api.md`
- [X] T048 [P] Review responsive planner CSS and keep component styles under the hard Angular component budget in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T049 [P] Review global planner drawer styles for selector isolation in `frontend/src/styles.css`
- [X] T050 Run Angular production build and fix any planner template or style budget errors using `frontend/package.json`
- [X] T051 Run isolated API build and fix backend compile errors using `src/AtithiSuite.API/AtithiSuite.API.csproj`
- [X] T052 Run quickstart smoke checks against planner API and UI route using `specs/034-booking-planner/quickstart.md`
- [X] T053 Document residual warnings, locked-process build caveats, and rollback notes in `specs/034-booking-planner/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all stories.
- **US1 Weekly Room Rack (Phase 3)**: Depends on Foundational; recommended MVP.
- **US2 Daily Operations (Phase 4)**: Depends on Foundational; can run parallel with US1 only if component edits are coordinated.
- **US3 Month Management View (Phase 5)**: Depends on Foundational; can run after or beside US1/US2 with component edit coordination.
- **US4 Searchable List View (Phase 6)**: Depends on Foundational; can run after or beside other stories with component edit coordination.
- **Polish (Phase 7)**: Depends on the desired story set being complete.

### User Story Dependencies

- **US1 (P1)**: First recommended delivery because it provides the planner MVP.
- **US2 (P1)**: Same priority as US1, but operationally builds on shared booking drawer/action patterns.
- **US3 (P2)**: Independent after foundation; uses daily summaries.
- **US4 (P2)**: Independent after foundation; uses planner bookings and filters.

### Within Each User Story

- Tests and contract checks should be written first when practical.
- Backend read contracts and validation precede Angular service/component consumption.
- Component tasks touching `booking-planner-page.component.ts` should be sequenced unless split into separate components.
- Each story should be demoable from `/admin/front-office/bookings/planner` before moving to polish.

---

## Parallel Execution Examples

### User Story 1

- T017, T018, T019, and T020 can run in parallel because they target different test files.
- T021 through T029 should be sequenced because most edit `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`.

### User Story 2

- T030 and T031 can run in parallel.
- T032 through T035 should be sequenced because they share the planner component.

### User Story 3

- T036 and T037 can run in parallel.
- T038 through T040 should be sequenced because they share the planner component.

### User Story 4

- T041 and T042 can run in parallel.
- T043 through T045 should be sequenced because they share the planner component.

---

## Implementation Strategy

### MVP First

1. Complete Phase 1.
2. Complete Phase 2.
3. Complete Phase 3 for US1.
4. Validate Week Room Rack independently with a hotel, a week date range, assigned bookings, empty rooms, and maintenance blocks.

### Incremental Delivery

1. Deliver US1 Week Room Rack for operational planning.
2. Deliver US2 Today/Day front desk operations.
3. Deliver US3 Month management overview.
4. Deliver US4 List search and action surface.
5. Complete cross-cutting verification and quickstart smoke checks.

### Validation Commands

```powershell
npm run build
dotnet build src/AtithiSuite.API/AtithiSuite.API.csproj -p:OutDir=C:\Data\GitRepos\Atithi-Suite\.artifacts\verify-api\
```
