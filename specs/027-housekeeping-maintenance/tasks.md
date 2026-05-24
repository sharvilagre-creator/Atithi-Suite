# Tasks: Housekeeping + Maintenance Module

**Input**: Design documents from `specs/027-housekeeping-maintenance/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/housekeeping-maintenance.md`, `quickstart.md`
**Tests**: Required by the Atithi Suite constitution. Backend work needs unit/integration/OpenAPI coverage; Angular work needs service, UI, validation, and error-handling coverage where applicable.
**Organization**: Tasks are grouped by user story so each scenario can be implemented, tested, and demonstrated independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and has no dependency on incomplete tasks.
- **[Story]**: User story label, required only in user story phases.
- Every task includes a concrete file path.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm the feature context and prepare the implementation workstreams.

- [X] T001 Confirm `.specify/feature.json` points to `specs/027-housekeeping-maintenance`
- [X] T002 [P] Review housekeeping and maintenance requirements in `specs/027-housekeeping-maintenance/spec.md`
- [X] T003 [P] Review implementation structure and constitutional gates in `specs/027-housekeeping-maintenance/plan.md`
- [X] T004 [P] Review table, status, transition, and validation decisions in `specs/027-housekeeping-maintenance/data-model.md`
- [X] T005 [P] Review endpoint and permission contracts in `specs/027-housekeeping-maintenance/contracts/housekeeping-maintenance.md`
- [X] T006 [P] Review smoke-test and rollback expectations in `specs/027-housekeeping-maintenance/quickstart.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared schema, DTOs, permissions, repository/service/controller shells, Angular API bindings, routes, and navigation required by all stories.

**CRITICAL**: No user story implementation should begin until this phase is complete.

- [X] T007 Add `HousekeepingTasks`, `MaintenanceRequests`, `RoomMaintenanceBlocks`, `RoomStatusHistory` compatibility columns, and module indexes in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T008 Add matching housekeeping, maintenance, block, and status-history schema changes to `database/AtithiSuite_V1 database entire schema_and_data.sql`
- [X] T009 [P] Add housekeeping, maintenance, room block, status history DTOs, query types, action request types, result DTOs, and permission constants in `src/AtithiSuite.Application/DTOs/Housekeeping/HousekeepingDtos.cs`
- [X] T010 [P] Add housekeeping repository commands/results and interface in `src/AtithiSuite.Core/Interfaces/IHousekeepingRepository.cs`
- [X] T011 [P] Add maintenance repository commands/results and interface in `src/AtithiSuite.Core/Interfaces/IMaintenanceRepository.cs`
- [X] T012 [P] Add room block repository commands/results and interface in `src/AtithiSuite.Core/Interfaces/IRoomBlockRepository.cs`
- [X] T013 [P] Add room status repository commands/results and interface in `src/AtithiSuite.Core/Interfaces/IRoomStatusRepository.cs`
- [X] T014 Add housekeeping application service interface, validation helpers, and mapping shell in `src/AtithiSuite.Application/Services/HousekeepingService.cs`
- [X] T015 Add maintenance application service interface, validation helpers, and mapping shell in `src/AtithiSuite.Application/Services/MaintenanceService.cs`
- [X] T016 Add room block application service interface, validation helpers, and mapping shell in `src/AtithiSuite.Application/Services/RoomBlockService.cs`
- [X] T017 Add room status application service interface, validation helpers, and mapping shell in `src/AtithiSuite.Application/Services/RoomStatusService.cs`
- [X] T018 Add Dapper housekeeping repository shell, task-number helper, row-version helper, and status-history helper calls in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [X] T019 Add Dapper maintenance repository shell, request-number helper, row-version helper, and status-history helper calls in `src/AtithiSuite.Infrastructure/Repositories/MaintenanceRepository.cs`
- [X] T020 Add Dapper room block repository shell, inventory lock/update helper, exclusive-date helper, and status-history helper calls in `src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs`
- [X] T021 Add Dapper room status repository shell for status board and history projections in `src/AtithiSuite.Infrastructure/Repositories/RoomStatusRepository.cs`
- [X] T022 Register housekeeping, maintenance, room block, and room status repositories in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T023 Register housekeeping, maintenance, room block, and room status services and authorization policies in `src/AtithiSuite.API/Program.cs`
- [X] T024 Add housekeeping controller route shell and shared error mapping in `src/AtithiSuite.API/Controllers/HousekeepingController.cs`
- [X] T025 Add maintenance controller route shell and shared error mapping in `src/AtithiSuite.API/Controllers/MaintenanceController.cs`
- [X] T026 Add room blocks controller route shell and shared error mapping in `src/AtithiSuite.API/Controllers/RoomBlocksController.cs`
- [X] T027 Add room status controller route shell and shared error mapping in `src/AtithiSuite.API/Controllers/RoomStatusController.cs`
- [X] T028 [P] Add Angular housekeeping/maintenance interfaces and status option constants in `frontend/src/app/core/models/housekeeping-maintenance.model.ts`
- [X] T029 Add Angular housekeeping/maintenance API methods in `frontend/src/app/core/services/housekeeping-maintenance.service.ts`
- [X] T030 Add Angular housekeeping/maintenance service tests for endpoint URLs, query params, action payloads, and row-version payloads in `frontend/src/app/core/services/housekeeping-maintenance.service.spec.ts`
- [X] T031 Add lazy admin routes for Housekeeping Dashboard, Room Cleaning Tasks, Room Status Board, Maintenance Requests, Out of Service, and Room Status History in `frontend/src/app/app.routes.ts`
- [X] T032 Rename the operation menu to `Housekeeping & Maintenance` and add the six required submenu entries in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T033 Update operation menu expectations for `Housekeeping & Maintenance` in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`
- [X] T034 Update admin layout menu tests for the renamed menu and six submenu entries in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts`
- [X] T035 Add admin feature fallback metadata for all housekeeping/maintenance routes in `frontend/src/app/features/admin/admin-feature.config.ts`
- [X] T036 [P] Add shared Angular test data builders for rooms, tasks, maintenance requests, blocks, and history in `frontend/src/app/features/housekeeping-maintenance/housekeeping-maintenance-test-data.ts`
- [X] T037 [P] Add backend test data helpers for rooms, tasks, requests, blocks, inventory, and checkout links in `tests/AtithiSuite.API.Tests/TestSupport/HousekeepingMaintenanceTestData.cs`
- [X] T038 Add OpenAPI baseline assertions for all housekeeping, maintenance, room block, and status-history routes in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingOpenApiTests.cs`

**Checkpoint**: Schema, contracts, route shells, DI, policies, Angular service bindings, and menu structure are ready.

---

## Phase 3: User Story 1 - Monitor Housekeeping Dashboard (Priority: P1)

**Goal**: Staff can open a live dashboard with filters, summary cards, room rows, current task state, and permitted row actions.

**Independent Test**: Seed rooms and tasks across mixed statuses, call dashboard API with filters, and open the Angular dashboard to verify cards, rows, filters, and actions.

### Tests and Contracts for User Story 1

- [ ] T039 [P] [US1] Add dashboard summary/filter integration tests in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingDashboardEndpointsTests.cs`
- [ ] T040 [P] [US1] Add dashboard service validation and mapping tests in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingServiceTests.cs`
- [ ] T041 [P] [US1] Add OpenAPI assertions for `GET /api/v1/hotels/{hotelId}/housekeeping/dashboard` in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingOpenApiTests.cs`
- [ ] T042 [P] [US1] Add Angular dashboard service query tests in `frontend/src/app/core/services/housekeeping-maintenance.service.spec.ts`
- [ ] T043 [P] [US1] Add Angular dashboard filter/card/grid/error-state tests in `frontend/src/app/features/housekeeping-maintenance/housekeeping-dashboard-page.component.spec.ts`

### Implementation for User Story 1

- [ ] T044 [US1] Implement hotel-scoped dashboard query, filters, summary counts, current-task projection, and action flags in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T045 [US1] Implement dashboard query validation, paging defaults, and DTO mapping in `src/AtithiSuite.Application/Services/HousekeepingService.cs`
- [ ] T046 [US1] Expose `GET /api/v1/hotels/{hotelId}/housekeeping/dashboard` in `src/AtithiSuite.API/Controllers/HousekeepingController.cs`
- [ ] T047 [US1] Implement Housekeeping Dashboard filters, summary cards, grid, action buttons, loading, and error handling in `frontend/src/app/features/housekeeping-maintenance/housekeeping-dashboard-page.component.ts`
- [ ] T048 [US1] Wire dashboard row actions to task, maintenance request, block, and history routes in `frontend/src/app/features/housekeeping-maintenance/housekeeping-dashboard-page.component.ts`
- [ ] T049 [US1] Document dashboard smoke-test outcome placeholder in `specs/027-housekeeping-maintenance/quickstart.md`

**Checkpoint**: Housekeeping Dashboard works independently as the live status view.

---

## Phase 4: User Story 2 - Checkout Creates Cleaning Work (Priority: P1)

**Goal**: Checkout marks rooms vacant/dirty and automatically creates pending checkout cleaning tasks in the checkout transaction.

**Independent Test**: Complete checkout for a booking with assigned rooms and verify booking, assignment, room, task, and room status history changes commit together and roll back together on failure.

### Tests and Contracts for User Story 2

- [ ] T050 [P] [US2] Add checkout-created housekeeping task integration tests in `tests/AtithiSuite.API.Tests/Housekeeping/CheckoutHousekeepingIntegrationTests.cs`
- [ ] T051 [P] [US2] Add checkout rollback test for task creation failure in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutControllerEndpointsTests.cs`
- [ ] T052 [P] [US2] Add OpenAPI assertion that checkout response remains mobile-compatible after housekeeping integration in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutInvoiceOpenApiTests.cs`

### Implementation for User Story 2

- [ ] T053 [US2] Add checkout cleaning task insert helper and per-room task-number generation in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [ ] T054 [US2] Link checkout task rows to `BookingId` and `CheckOutRecordId` inside the checkout transaction in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [ ] T055 [US2] Preserve room `Vacant + Dirty` updates while adding task creation conflict handling in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [ ] T056 [US2] Map checkout confirmation housekeeping task summary or compatibility-safe null behavior in `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [ ] T057 [US2] Add checkout housekeeping integration notes to `specs/027-housekeeping-maintenance/quickstart.md`

**Checkpoint**: Checkout cannot leave a checked-out dirty room without a pending cleaning task.

---

## Phase 5: User Story 3 - Manage Room Cleaning Tasks (Priority: P1)

**Goal**: Staff can create/list housekeeping tasks and drive the dirty-to-inspected cleaning workflow with assign, start, complete, inspect, fail inspection, cancel, and maintenance-report actions.

**Independent Test**: Create or seed a task and drive it through assign, start, complete, pass inspection, fail inspection, and cancel paths while verifying room status and history.

### Tests and Contracts for User Story 3

- [ ] T058 [P] [US3] Add housekeeping task list and create endpoint tests in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingTaskEndpointsTests.cs`
- [ ] T059 [P] [US3] Add housekeeping assign/start/complete/inspect/fail/cancel transition tests in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingTaskTransitionTests.cs`
- [ ] T060 [P] [US3] Add housekeeping task validation and closed-task readonly tests in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingServiceTests.cs`
- [ ] T061 [P] [US3] Add OpenAPI assertions for housekeeping task list/create/action endpoints in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingOpenApiTests.cs`
- [ ] T062 [P] [US3] Add Angular Room Cleaning Tasks page UI/action/error tests in `frontend/src/app/features/housekeeping-maintenance/room-cleaning-tasks-page.component.spec.ts`

### Implementation for User Story 3

- [ ] T063 [US3] Implement housekeeping task list query with filters, paging, room joins, staff joins, and action flags in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T064 [US3] Implement manual housekeeping task creation with hotel-scope validation and task-number uniqueness in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T065 [US3] Implement assign staff transition with row-version checks and assignment audit fields in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T066 [US3] Implement start cleaning transition, room `HousekeepingStatus = InCleaning`, and room status history write in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T067 [US3] Implement complete cleaning transition, room `HousekeepingStatus = Clean`, completion timestamp, and room status history write in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T068 [US3] Implement inspect room transition, room `HousekeepingStatus = Inspected`, inspection audit fields, and room status history write in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T069 [US3] Implement fail inspection transition, required failure reason, room `HousekeepingStatus = Dirty`, optional `ReCleaning` task, and room status history write in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T070 [US3] Implement cancel task transition with closed-task and in-cleaning validation in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T071 [US3] Implement housekeeping task action validation, status vocabulary validation, row-version decoding, and DTO mapping in `src/AtithiSuite.Application/Services/HousekeepingService.cs`
- [ ] T072 [US3] Expose task list, create, assign, start, complete, inspect, fail-inspection, and cancel endpoints in `src/AtithiSuite.API/Controllers/HousekeepingController.cs`
- [ ] T073 [US3] Implement Room Cleaning Tasks filters, grid, form drawer/dialog, action buttons, failure reason capture, loading, and error handling in `frontend/src/app/features/housekeeping-maintenance/room-cleaning-tasks-page.component.ts`
- [ ] T074 [US3] Wire report-maintenance action from task rows to maintenance request creation route/state in `frontend/src/app/features/housekeeping-maintenance/room-cleaning-tasks-page.component.ts`
- [ ] T075 [US3] Document cleaning task smoke-test outcome placeholder in `specs/027-housekeeping-maintenance/quickstart.md`

**Checkpoint**: Dirty rooms can move through the normal cleaning and inspection lifecycle.

---

## Phase 6: User Story 4 - Enforce Room Assignment Eligibility (Priority: P1)

**Goal**: Assignment and check-in APIs only show or accept rooms that are active, vacant, clean/inspected, no-maintenance, and available for booking.

**Independent Test**: Seed every allowed and disallowed room status combination and verify assignment/check-in/walk-in paths exclude or reject invalid rooms.

### Tests and Contracts for User Story 4

- [ ] T076 [P] [US4] Add available-room eligibility tests for all status combinations in `tests/AtithiSuite.API.Tests/NewReservation/RoomAssignmentTests.cs`
- [ ] T077 [P] [US4] Add check-in readiness rejection tests for dirty, in-cleaning, maintenance, occupied, inactive, and unavailable rooms in `tests/AtithiSuite.API.Tests/NewReservation/CheckInReadinessTests.cs`
- [ ] T078 [P] [US4] Add walk-in room eligibility tests for the final assignment condition in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingOpenApiTests.cs`
- [ ] T079 [P] [US4] Add Angular ineligible room display tests in `frontend/src/app/features/check-in/front-office-arrivals-page.component.spec.ts`

### Implementation for User Story 4

- [ ] T080 [US4] Centralize final room eligibility SQL predicate for assignment queries in `src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs`
- [ ] T081 [US4] Enforce final room eligibility during direct room assignment mutation in `src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs`
- [ ] T082 [US4] Enforce final room eligibility during check-in readiness and confirm check-in validation in `src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs`
- [ ] T083 [US4] Enforce final room eligibility during walk-in room selection/creation in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T084 [US4] Align assignment and check-in service error codes/messages with housekeeping and maintenance statuses in `src/AtithiSuite.Application/Services/CheckInService.cs`
- [ ] T085 [US4] Align walk-in service error codes/messages with housekeeping and maintenance statuses in `src/AtithiSuite.Application/Services/CheckInService.cs`
- [ ] T086 [US4] Remove or gate any frontend housekeeping override that would bypass backend eligibility messaging in `frontend/src/app/features/check-in/front-office-arrivals-page.component.ts`
- [ ] T087 [US4] Document assignment eligibility validation results in `specs/027-housekeeping-maintenance/quickstart.md`

**Checkpoint**: Only final-eligible rooms can be assigned or checked in.

---

## Phase 7: User Story 5 - Manage Maintenance Requests (Priority: P2)

**Goal**: Staff can create, list, assign, start, complete, reopen, cancel, and optionally block a room from a maintenance request.

**Independent Test**: Create a maintenance request, assign it, start work, complete it, reopen it, cancel another request, and verify room status/history changes.

### Tests and Contracts for User Story 5

- [ ] T088 [P] [US5] Add maintenance request list/create endpoint tests in `tests/AtithiSuite.API.Tests/Housekeeping/MaintenanceRequestEndpointsTests.cs`
- [ ] T089 [P] [US5] Add assign/start/complete/reopen/cancel transition tests in `tests/AtithiSuite.API.Tests/Housekeeping/MaintenanceRequestTransitionTests.cs`
- [ ] T090 [P] [US5] Add maintenance request validation and mapping tests in `tests/AtithiSuite.API.Tests/Housekeeping/MaintenanceServiceTests.cs`
- [ ] T091 [P] [US5] Add OpenAPI assertions for maintenance request endpoints in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingOpenApiTests.cs`
- [ ] T092 [P] [US5] Add Angular Maintenance Requests page form/list/action tests in `frontend/src/app/features/housekeeping-maintenance/maintenance-requests-page.component.spec.ts`

### Implementation for User Story 5

- [ ] T093 [US5] Implement maintenance request list query with filters, paging, room joins, staff joins, and action flags in `src/AtithiSuite.Infrastructure/Repositories/MaintenanceRepository.cs`
- [ ] T094 [US5] Implement maintenance request creation with optional room block command handoff in `src/AtithiSuite.Infrastructure/Repositories/MaintenanceRepository.cs`
- [ ] T095 [US5] Implement assign technician transition with row-version checks and assignment audit fields in `src/AtithiSuite.Infrastructure/Repositories/MaintenanceRepository.cs`
- [ ] T096 [US5] Implement start work transition, room `MaintenanceStatus = UnderMaintenance`, and room status history write in `src/AtithiSuite.Infrastructure/Repositories/MaintenanceRepository.cs`
- [ ] T097 [US5] Implement complete work transition, room `MaintenanceStatus = None`, room `HousekeepingStatus = Dirty`, and room status history writes in `src/AtithiSuite.Infrastructure/Repositories/MaintenanceRepository.cs`
- [ ] T098 [US5] Implement reopen and cancel transitions with row-version checks in `src/AtithiSuite.Infrastructure/Repositories/MaintenanceRepository.cs`
- [ ] T099 [US5] Implement maintenance request validation, issue/priority/status vocabulary checks, row-version decoding, and DTO mapping in `src/AtithiSuite.Application/Services/MaintenanceService.cs`
- [ ] T100 [US5] Expose maintenance request list, create, assign, start, complete, reopen, and cancel endpoints in `src/AtithiSuite.API/Controllers/MaintenanceController.cs`
- [ ] T101 [US5] Implement Maintenance Requests filters, grid, create/edit form, optional room block fields, action buttons, loading, and error handling in `frontend/src/app/features/housekeeping-maintenance/maintenance-requests-page.component.ts`
- [ ] T102 [US5] Document maintenance request smoke-test outcome placeholder in `specs/027-housekeeping-maintenance/quickstart.md`

**Checkpoint**: Maintenance requests can be tracked and update room maintenance/housekeeping state correctly.

---

## Phase 8: User Story 6 - Block and Release Rooms (Priority: P2)

**Goal**: Authorized staff can create and release out-of-service/out-of-order blocks that update date-wise inventory and prevent sale/assignment/check-in.

**Independent Test**: Block a room from 2026-05-10 to 2026-05-13, verify inventory is blocked only for May 10-12, then release and verify inventory reversal, dirty status, cleaning task creation, and history.

### Tests and Contracts for User Story 6

- [ ] T103 [P] [US6] Add room block create/release inventory transaction tests in `tests/AtithiSuite.API.Tests/Housekeeping/RoomBlockInventoryTests.cs`
- [ ] T104 [P] [US6] Add room block overlap, occupied-room, assignment-conflict, and invalid-date validation tests in `tests/AtithiSuite.API.Tests/Housekeeping/RoomBlockValidationTests.cs`
- [ ] T105 [P] [US6] Add OpenAPI assertions for room block list/create/release/cancel endpoints in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingOpenApiTests.cs`
- [ ] T106 [P] [US6] Add Angular Out of Service page block/release/date validation tests in `frontend/src/app/features/housekeeping-maintenance/out-of-service-page.component.spec.ts`

### Implementation for User Story 6

- [ ] T107 [US6] Implement room block list query with filters, paging, room joins, maintenance request joins, and action flags in `src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs`
- [ ] T108 [US6] Implement room block creation transaction with hotel scope, room row-version, occupied-room restriction, assignment overlap checks, and future booking checks in `src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs`
- [ ] T109 [US6] Implement exclusive-date inventory update with `UPDLOCK, HOLDLOCK` and `BookedRooms + BlockedRooms <= TotalRooms` validation in `src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs`
- [ ] T110 [US6] Implement block-created room maintenance status update and room status history write in `src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs`
- [ ] T111 [US6] Implement block release transaction with one-time inventory decrement, room `MaintenanceStatus = None`, room `HousekeepingStatus = Dirty`, cleaning task creation, and history writes in `src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs`
- [ ] T112 [US6] Implement block cancel transaction with inventory reversal when applicable in `src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs`
- [ ] T113 [US6] Implement room block validation, date-range validation, row-version decoding, status mapping, and DTO mapping in `src/AtithiSuite.Application/Services/RoomBlockService.cs`
- [ ] T114 [US6] Expose room block list, create, release, and cancel endpoints in `src/AtithiSuite.API/Controllers/RoomBlocksController.cs`
- [ ] T115 [US6] Exclude active out-of-service/out-of-order blocks from assignment/check-in queries in `src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs`
- [ ] T116 [US6] Exclude active out-of-service/out-of-order blocks from availability search results in `src/AtithiSuite.Infrastructure/Repositories/AvailabilitySearchRepository.cs`
- [ ] T117 [US6] Implement Out of Service page filters, block form, exclusive `ToDate` validation, release dialog, grid, loading, and error handling in `frontend/src/app/features/housekeeping-maintenance/out-of-service-page.component.ts`
- [ ] T118 [US6] Document room block inventory smoke-test outcome placeholder in `specs/027-housekeeping-maintenance/quickstart.md`

**Checkpoint**: Active room blocks affect inventory and prevent assignment/check-in until released and cleaned.

---

## Phase 9: User Story 7 - Review Room Status Board and History (Priority: P3)

**Goal**: Staff can view room-wise operational status, use permitted quick status actions, and inspect room status history.

**Independent Test**: Perform cleaning, maintenance, checkout, and block actions, then verify status board rows and status history entries show category, old/new status, reason, remarks, source transaction, actor, and timestamp.

### Tests and Contracts for User Story 7

- [ ] T119 [P] [US7] Add room status board endpoint tests in `tests/AtithiSuite.API.Tests/Housekeeping/RoomStatusBoardEndpointsTests.cs`
- [ ] T120 [P] [US7] Add room status history endpoint and projection tests in `tests/AtithiSuite.API.Tests/Housekeeping/RoomStatusHistoryEndpointsTests.cs`
- [ ] T121 [P] [US7] Add manual room status override validation tests in `tests/AtithiSuite.API.Tests/Housekeeping/RoomStatusServiceTests.cs`
- [ ] T122 [P] [US7] Add OpenAPI assertions for room status board and history endpoints in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingOpenApiTests.cs`
- [ ] T123 [P] [US7] Add Angular Room Status Board page tests in `frontend/src/app/features/housekeeping-maintenance/room-status-board-page.component.spec.ts`
- [ ] T124 [P] [US7] Add Angular Room Status History page tests in `frontend/src/app/features/housekeeping-maintenance/room-status-history-page.component.spec.ts`

### Implementation for User Story 7

- [ ] T125 [US7] Implement room status board query with filters, current guest projection, next arrival projection, row versions, and action flags in `src/AtithiSuite.Infrastructure/Repositories/RoomStatusRepository.cs`
- [ ] T126 [US7] Implement room status history query over existing `RoomStatusHistory` with compatibility mapping to category/source fields in `src/AtithiSuite.Infrastructure/Repositories/RoomStatusRepository.cs`
- [ ] T127 [US7] Implement mark dirty, mark clean, mark inspected, create cleaning task, create maintenance request, block room, and release room orchestration in `src/AtithiSuite.Application/Services/RoomStatusService.cs`
- [ ] T128 [US7] Expose room status board and room status history endpoints in `src/AtithiSuite.API/Controllers/RoomStatusController.cs`
- [ ] T129 [US7] Implement Room Status Board filters, grid, current guest, next arrival, quick actions, loading, and error handling in `frontend/src/app/features/housekeeping-maintenance/room-status-board-page.component.ts`
- [ ] T130 [US7] Implement Room Status History filters, timeline/grid, source transaction display, loading, and error handling in `frontend/src/app/features/housekeeping-maintenance/room-status-history-page.component.ts`
- [ ] T131 [US7] Document status board and history smoke-test outcome placeholder in `specs/027-housekeeping-maintenance/quickstart.md`

**Checkpoint**: Room board and status history provide operational traceability across the module.

---

## Phase 10: Polish & Cross-Cutting Concerns

**Purpose**: Quality, operations, documentation, and end-to-end validation across the module.

- [ ] T132 [P] Add end-to-end backend scenario test from checkout to cleaning to inspection to assignment eligibility in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingEndToEndTests.cs`
- [ ] T133 [P] Add end-to-end backend scenario test from maintenance request to block to release to cleaning task in `tests/AtithiSuite.API.Tests/Housekeeping/MaintenanceRoomBlockEndToEndTests.cs`
- [ ] T134 [P] Add Angular route smoke tests for all Housekeeping & Maintenance routes in `frontend/src/app/app.routes.spec.ts`
- [ ] T135 Review OpenAPI/mobile compatibility coverage for all module endpoints in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingOpenApiTests.cs`
- [ ] T136 Review structured logging and correlation ids for housekeeping, maintenance, block, and status actions in `src/AtithiSuite.Application/Services/HousekeepingService.cs`
- [ ] T137 Review SQL query performance and index usage for dashboard, task, request, block, and status board queries in `src/AtithiSuite.Infrastructure/Repositories/HousekeepingRepository.cs`
- [ ] T138 Update production monitoring, rollback, and migration notes after implementation in `specs/027-housekeeping-maintenance/quickstart.md`
- [ ] T139 Run backend validation commands and record results in `specs/027-housekeeping-maintenance/quickstart.md`
- [ ] T140 Run Angular validation commands and record results in `specs/027-housekeeping-maintenance/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: depends on Setup and blocks all user stories.
- **US1 Dashboard (Phase 3)**: depends on Foundational.
- **US2 Checkout Cleaning Work (Phase 4)**: depends on Foundational and existing checkout module.
- **US3 Room Cleaning Tasks (Phase 5)**: depends on Foundational; naturally follows US2 for the checkout-cleaning workflow but can be seeded independently.
- **US4 Assignment Eligibility (Phase 6)**: depends on Foundational; should land before any operational rollout.
- **US5 Maintenance Requests (Phase 7)**: depends on Foundational.
- **US6 Room Blocks (Phase 8)**: depends on Foundational; integrates with US5 when requests create blocks.
- **US7 Status Board and History (Phase 9)**: depends on Foundational and benefits from status changes created by US2-US6.
- **Polish (Phase 10)**: depends on all desired user stories.

### User Story Dependencies

- **US1 (P1)**: First operational read slice; can use seeded tasks/rooms.
- **US2 (P1)**: Critical checkout integration; should precede US3 in the natural flow.
- **US3 (P1)**: Cleaning lifecycle; can be seeded but completes the checkout-to-assignable path with US2 and US4.
- **US4 (P1)**: Guardrail for assignment/check-in; should be implemented before using US2/US3 in production.
- **US5 (P2)**: Maintenance request lifecycle; can start after Foundation.
- **US6 (P2)**: Room block/inventory lifecycle; can start after Foundation but shares workflows with US5.
- **US7 (P3)**: Operational board/history; can use seeded data, but richest after US2-US6.

### Within Each User Story

- Write tests and OpenAPI assertions first.
- Implement repository transaction/query behavior before application mapping.
- Expose controller endpoints after service contracts are stable.
- Implement Angular service consumption before page-level UI.
- Complete the independent test criteria before moving to the next story.

---

## Parallel Opportunities

- **Setup**: T002-T006 can run in parallel.
- **Foundation**: T009-T013, T024-T028, T036, and T037 can run in parallel because they touch separate files.
- **US1**: T039-T043 can run in parallel before implementation.
- **US2**: T050-T052 can run in parallel before checkout repository changes.
- **US3**: T058-T062 can run in parallel; repository transition tasks T065-T070 should remain coordinated.
- **US4**: T076-T079 can run in parallel; repository enforcement tasks should be coordinated with active check-in work.
- **US5**: T088-T092 can run in parallel; repository transition tasks T095-T098 should remain coordinated.
- **US6**: T103-T106 can run in parallel; inventory transaction tasks T108-T112 should remain sequential.
- **US7**: T119-T124 can run in parallel; frontend board/history pages can be split after service types are stable.
- **Polish**: T132-T134 can run in parallel with documentation review tasks.

## Parallel Execution Examples

### US1

```text
Task A: T039 HousekeepingDashboardEndpointsTests.cs
Task B: T041 HousekeepingOpenApiTests.cs dashboard assertions
Task C: T043 housekeeping-dashboard-page.component.spec.ts
```

### US3

```text
Task A: T058 HousekeepingTaskEndpointsTests.cs
Task B: T059 HousekeepingTaskTransitionTests.cs
Task C: T062 room-cleaning-tasks-page.component.spec.ts
```

### US6

```text
Task A: T103 RoomBlockInventoryTests.cs
Task B: T104 RoomBlockValidationTests.cs
Task C: T106 out-of-service-page.component.spec.ts
```

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US2 so checkout creates cleaning work.
3. Complete US3 so housekeeping can clean and inspect rooms.
4. Complete US4 so assignment/check-in eligibility is enforced.
5. Complete US1 dashboard for operational visibility.
6. Validate the checkout-to-clean-to-inspected-to-assignable flow in `specs/027-housekeeping-maintenance/quickstart.md`.

### Incremental Delivery

1. Foundation ready.
2. Checkout cleaning task creation demo.
3. Room cleaning task lifecycle demo.
4. Assignment eligibility guardrail demo.
5. Dashboard demo.
6. Maintenance request demo.
7. Room block and inventory demo.
8. Room status board/history demo.
9. Cross-cutting validation, monitoring, rollback, OpenAPI, and build/test pass.

### Suggested MVP Scope

US1 through US4 form the MVP: live dashboard, checkout-created cleaning tasks, cleaning/inspection workflow, and final room assignment eligibility. US5 and US6 add maintenance and inventory blocking. US7 adds broader operational traceability.

---

## Format Validation

All tasks use the required markdown checkbox format with sequential task IDs. Story-phase tasks include `[US#]`; setup, foundation, and polish tasks omit story labels. Parallelizable tasks use `[P]` only where they touch distinct files or are test/documentation tasks with no dependency on incomplete implementation.

## Notes

- `[P]` tasks are safe to parallelize because they touch separate files or are independent tests/docs.
- The backend remains authoritative for room status transitions, assignment eligibility, inventory blocking, and row-version conflicts.
- `RoomMaintenanceBlocks.ToDate` is exclusive and must match booking checkout-date semantics.
- Releasing maintenance or room blocks must make rooms dirty, not inspected.
- Use existing `Rooms.RoomId`, `RoomInventories`, and singular `RoomStatusHistory` names throughout implementation.
