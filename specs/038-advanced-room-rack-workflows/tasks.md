# Tasks: Advanced Room Rack Operational Workflows

**Input**: Design documents from `/specs/038-advanced-room-rack-workflows/`  
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/advanced-booking-planner-api.md, quickstart.md

**Tests**: Required by the Atithi Suite constitution and this feature spec. Backend unit/integration tests, API/OpenAPI route tests, Angular service tests, UI interaction tests, validation tests, and error-handling tests are included before implementation tasks in each user story phase.

**Organization**: Tasks are grouped by user story so each workflow can be implemented and tested independently after the shared foundation is complete.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Prepare the repo, feature artifacts, and implementation surface before touching workflow logic.

- [X] T001 Update `.gitignore` to allow `specs/**` feature artifacts while preserving existing generated-output ignore rules in `.gitignore`
- [X] T002 Review current Room Rack component state and preserve existing user changes in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T003 [P] Review current planner API/controller surface in `src/AtithiSuite.API/Controllers/BookingPlannerController.cs`
- [X] T004 [P] Review current planner DTO/read-model surface in `src/AtithiSuite.Application/DTOs/Booking/BookingPlannerDtos.cs`
- [X] T005 [P] Review current planner service/repository seams in `src/AtithiSuite.Application/Services/BookingPlannerService.cs` and `src/AtithiSuite.Core/Interfaces/IBookingPlannerRepository.cs`
- [X] T006 [P] Review current SQL planner read procedure in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/booking-planner-stored-procedures.sql`
- [X] T007 [P] Review existing planner Angular models/services in `frontend/src/app/core/models/booking-planner.model.ts` and `frontend/src/app/core/services/booking-planner.service.ts`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared contracts, permissions, schema, and utility seams required before any workflow can safely mutate planner state.

**CRITICAL**: No user story implementation should begin until this phase is complete.

- [X] T008 Add planner and booking mutation permission constants in `src/AtithiSuite.API/Auth/ProductionPermissionConstants.cs`
- [X] T009 Extend planner booking read DTOs with `bookingRoomLineId`, `roomAssignmentId`, `assignmentStatus`, `bookingRowVersion`, `canDrag`, `canResize`, `canSplit`, and `canMerge` in `src/AtithiSuite.Application/DTOs/Booking/BookingPlannerDtos.cs`
- [X] T010 Extend planner repository records/commands for assignment ids, row version, and action flags in `src/AtithiSuite.Core/Interfaces/IBookingPlannerRepository.cs`
- [X] T011 Update planner read mapping for assignment ids, row version, and action flags in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T012 Update planner SQL read procedure to return booking room line id, room assignment id, assignment status, row version, and action flags in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/booking-planner-stored-procedures.sql`
- [X] T013 Create advanced workflow SQL artifact for audit table, split metadata, validation procedures, and rollback comments in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/advanced-booking-planner-mutations.sql`
- [X] T014 Add shared advanced planner request/response DTOs for move, resize, split, merge, quick view, warnings, errors, and impact enums in `src/AtithiSuite.Application/DTOs/Booking/BookingPlannerDtos.cs`
- [X] T015 Add advanced planner service interface methods for preview/apply, quick view, split, and merge in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T016 Add advanced planner repository interface methods for preview/apply, quick view, split, and merge in `src/AtithiSuite.Core/Interfaces/IBookingPlannerRepository.cs`
- [X] T017 Add Angular planner workflow models for event metadata, previews, applies, direct editing context, split, and merge in `frontend/src/app/core/models/booking-planner.model.ts`
- [X] T018 Add Angular planner workflow service method signatures for move, resize, quick view, split, and merge in `frontend/src/app/core/services/booking-planner.service.ts`
- [X] T019 [P] Add foundational API route and SQL contract assertions for new planner fields and mutation route names in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerWorkflowApiTests.cs`
- [X] T020 [P] Add foundational application tests for checkout-exclusive date math, status gates, and action flag calculation in `tests/AtithiSuite.Application.Tests/BookingPlanner/BookingPlannerWorkflowServiceTests.cs`
- [X] T021 [P] Add foundational Angular model/service tests for request serialization and endpoint URLs in `frontend/src/app/core/services/booking-planner.service.spec.ts`

**Checkpoint**: Planner event metadata, permissions, shared DTOs, SQL artifacts, and service seams are ready.

---

## Phase 3: User Story 1 - Controlled Drag Move (Priority: P1)

**Goal**: Staff can drag a booking bar to another room and/or date, preview backend impact, confirm, apply transactionally, and refresh the rack without frontend-only persistence.

**Independent Test**: Drag a future confirmed booking from Room 101, 2026-05-10 to 2026-05-13, onto Room 205 for 2026-05-12 to 2026-05-15. Verify `move-preview`, confirmation, `move`, audit, and rack refresh.

### Tests and Contracts for User Story 1

- [X] T022 [P] [US1] Add API tests for `POST /api/v1/booking-planner/move-preview` and `POST /api/v1/booking-planner/move` metadata, permissions, and error responses in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerWorkflowApiTests.cs`
- [X] T023 [P] [US1] Add application tests for drag move status gates, stale row version, checkout-exclusive overlap, room readiness, and future occupied-today allowance in `tests/AtithiSuite.Application.Tests/BookingPlanner/BookingPlannerMoveWorkflowTests.cs`
- [X] T024 [P] [US1] Add SQL artifact tests for move transaction, inventory/rate checks, modification history, and `BookingPlannerActionLogs` insertion in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerWorkflowSqlTests.cs`
- [X] T025 [P] [US1] Add Angular service tests for move preview/apply payloads and URL serialization in `frontend/src/app/core/services/booking-planner.service.spec.ts`
- [X] T026 [P] [US1] Add Angular Room Rack tests for drag snapping, preview-before-apply, confirmation, conflict reversion, and rack refresh in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 1

- [X] T027 [US1] Implement move preview validation and impact calculation in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T028 [US1] Implement move apply orchestration with row-version, status, room, overlap, inventory, rate, total, payment, history, and audit rules in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T029 [US1] Implement move preview/apply persistence and transaction calls in `src/AtithiSuite.Infrastructure/Repositories/BookingPlannerRepository.cs`
- [X] T030 [US1] Add move validation/apply SQL procedures or transaction statements in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/advanced-booking-planner-mutations.sql`
- [X] T031 [US1] Add move preview/apply controller endpoints with permissions, hotel scope, OpenAPI response metadata, and conflict responses in `src/AtithiSuite.API/Controllers/BookingPlannerController.cs`
- [X] T032 [US1] Add Angular move preview/apply service methods in `frontend/src/app/core/services/booking-planner.service.ts`
- [X] T033 [US1] Implement Room Rack drag state, ghost bar, target calculation, local indicators, drop preview call, confirmation modal, apply call, error snapback, and rack refresh in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T034 [US1] Add responsive drag and confirmation styling for desktop, tablet, and mobile in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`

**Checkpoint**: Controlled drag move is fully functional and testable independently.

---

## Phase 4: User Story 2 - Controlled Booking Resize (Priority: P1)

**Goal**: Authorized users can resize a booking bar edge, preview nights/inventory/price/payment impact, confirm, apply transactionally, and refresh the rack.

**Independent Test**: Resize the right edge of a confirmed booking from checkout 2026-05-13 to 2026-05-15. Verify `resize-preview`, confirmation, `resize`, audit, and rack refresh.

### Tests and Contracts for User Story 2

- [X] T035 [P] [US2] Add API tests for `POST /api/v1/booking-planner/resize-preview` and `POST /api/v1/booking-planner/resize` metadata, permissions, and error responses in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerWorkflowApiTests.cs`
- [X] T036 [P] [US2] Add application tests for resize type classification, checkout greater than check-in, min/max stay, checked-in shorten rejection, inventory, and payment impact in `tests/AtithiSuite.Application.Tests/BookingPlanner/BookingPlannerResizeWorkflowTests.cs`
- [X] T037 [P] [US2] Add SQL artifact tests for resize inventory release/reserve, daily-rate replacement, booking totals, payment status, and audit insertion in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerWorkflowSqlTests.cs`
- [X] T038 [P] [US2] Add Angular service tests for resize preview/apply payloads and URL serialization in `frontend/src/app/core/services/booking-planner.service.spec.ts`
- [X] T039 [P] [US2] Add Angular Room Rack tests for left/right handles, snapping, preview-before-apply, checked-in blocking, error reversion, and rack refresh in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 2

- [X] T040 [US2] Implement resize preview validation and impact calculation in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T041 [US2] Implement resize apply orchestration for booking dates, room line totals, daily rates, room assignment dates, inventory, payment status, history, and audit in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T042 [US2] Implement resize preview/apply persistence and transaction calls in `src/AtithiSuite.Infrastructure/Repositories/BookingPlannerRepository.cs`
- [X] T043 [US2] Add resize validation/apply SQL procedures or transaction statements in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/advanced-booking-planner-mutations.sql`
- [X] T044 [US2] Add resize preview/apply controller endpoints with permissions, hotel scope, OpenAPI response metadata, and conflict responses in `src/AtithiSuite.API/Controllers/BookingPlannerController.cs`
- [X] T045 [US2] Add Angular resize preview/apply service methods in `frontend/src/app/core/services/booking-planner.service.ts`
- [X] T046 [US2] Implement Room Rack resize handles, edge drag state, date snapping, temporary date range display, preview modal, apply call, error snapback, and rack refresh in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T047 [US2] Add responsive resize handle and preview styling for desktop, tablet, and mobile in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`

**Checkpoint**: Controlled booking resize is fully functional and testable independently.

---

## Phase 5: User Story 3 - Direct Calendar Editing (Priority: P2)

**Goal**: Staff can use context menus and quick drawers from empty cells, booking bars, room rows, and date headers to launch validated booking, block, maintenance, room status, and booking action workflows.

**Independent Test**: Right-click an empty Room 101 cell on 2026-05-20, choose Block Room, submit a reason, validate through backend, audit the action, and refresh the rack.

### Tests and Contracts for User Story 3

- [X] T048 [P] [US3] Add API tests for `GET /api/v1/bookings/{bookingId}/quick-view` metadata, permission requirements, and allowed action flags in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerWorkflowApiTests.cs`
- [X] T049 [P] [US3] Add application tests for quick-view status/action filtering and direct editing permission rules in `tests/AtithiSuite.Application.Tests/BookingPlanner/BookingPlannerDirectEditingTests.cs`
- [X] T050 [P] [US3] Add Angular service tests for quick-view retrieval and direct editing navigation/prefill helpers in `frontend/src/app/core/services/booking-planner.service.spec.ts`
- [X] T051 [P] [US3] Add Angular Room Rack tests for empty-cell menu, booking menu, room menu, date header drawer, permission filtering, drawer prefill, and backend error display in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 3

- [X] T052 [US3] Implement quick booking view DTO mapping and allowed action calculation in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T053 [US3] Implement quick booking view repository query in `src/AtithiSuite.Infrastructure/Repositories/BookingPlannerRepository.cs`
- [X] T054 [US3] Add quick booking view endpoint with permission, hotel scope, and OpenAPI response metadata in `src/AtithiSuite.API/Controllers/BookingPlannerController.cs`
- [X] T055 [US3] Add quick-view Angular service method in `frontend/src/app/core/services/booking-planner.service.ts`
- [X] T056 [US3] Implement empty-cell, booking-bar, room-row, and date-header context menu state in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T057 [US3] Implement direct action drawers and prefilled navigation for new reservation, walk-in booking, block room, maintenance request, room status, quick view, payment, check-in, checkout, cancel, no-show, print, and send confirmation in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T058 [US3] Wire direct room block and maintenance action submission to existing validated APIs or existing module routes in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T059 [US3] Add context menu, drawer, and touch-friendly responsive styling in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`

**Checkpoint**: Direct calendar editing is fully functional and testable independently.

---

## Phase 6: User Story 4 - Split and Merge Room Stay (Priority: P3)

**Goal**: Managers can preview/apply same-room-type split and adjacent merge workflows using room assignment segments, transaction validation, audit, and rack refresh.

**Independent Test**: Split BK-2026-000101 from Room 101, 2026-05-10 to 2026-05-15, at 2026-05-12 into Room 205, then merge adjacent segments back to one target room. Verify same-room-type validation, preview, apply, audit, and rack rendering.

### Tests and Contracts for User Story 4

- [X] T060 [P] [US4] Add API tests for `POST /api/v1/bookings/{bookingId}/room-split-preview`, `room-split`, `room-merge-preview`, and `room-merge` metadata, permissions, and error responses in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerWorkflowApiTests.cs`
- [X] T061 [P] [US4] Add application tests for split date rules, same-room-type validation, overlap rejection, checked-in room move history, and audit insertion in `tests/AtithiSuite.Application.Tests/BookingPlanner/BookingPlannerSplitMergeWorkflowTests.cs`
- [X] T062 [P] [US4] Add application tests for merge same-booking validation, adjacency, target availability, incompatible room type rejection, and merged/released statuses in `tests/AtithiSuite.Application.Tests/BookingPlanner/BookingPlannerSplitMergeWorkflowTests.cs`
- [X] T063 [P] [US4] Add SQL artifact tests for split metadata columns, split group index, split apply transaction, merge apply transaction, and `BookingPlannerActionLogs` entries in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerWorkflowSqlTests.cs`
- [X] T064 [P] [US4] Add Angular service tests for split/merge preview/apply payloads and URL serialization in `frontend/src/app/core/services/booking-planner.service.spec.ts`
- [X] T065 [P] [US4] Add Angular Room Rack tests for split modal, merge modal, segment display, non-adjacent rejection display, confirmation, and rack refresh in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`

### Implementation for User Story 4

- [X] T066 [US4] Implement split preview and apply validation/orchestration in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T067 [US4] Implement merge preview and apply validation/orchestration in `src/AtithiSuite.Application/Services/BookingPlannerService.cs`
- [X] T068 [US4] Implement split/merge persistence and transaction calls in `src/AtithiSuite.Infrastructure/Repositories/BookingPlannerRepository.cs`
- [X] T069 [US4] Add split/merge validation/apply SQL procedures or transaction statements in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/advanced-booking-planner-mutations.sql`
- [X] T070 [US4] Add split/merge controller endpoints with permissions, hotel scope, OpenAPI response metadata, and conflict responses in `src/AtithiSuite.API/Controllers/BookingPlannerController.cs`
- [X] T071 [US4] Add Angular split/merge preview/apply service methods in `frontend/src/app/core/services/booking-planner.service.ts`
- [X] T072 [US4] Implement split room stay modal, available-room selector, reason capture, preview, confirmation, apply, and rack refresh in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T073 [US4] Implement merge room segments modal, segment selection, target-room option, preview, confirmation, apply, and rack refresh in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T074 [US4] Update rack rendering to display split assignment segments and merge eligibility without breaking existing multi-room booking display in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`
- [X] T075 [US4] Add split/merge modal and segment styling for desktop, tablet, and mobile in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`

**Checkpoint**: Same-room-type split and adjacent merge are fully functional and testable independently.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Contract review, regression coverage, responsive validation, documentation, and final checks across all workflows.

- [X] T076 [P] Update API contract notes and implementation deviations in `specs/038-advanced-room-rack-workflows/contracts/advanced-booking-planner-api.md`
- [X] T077 [P] Update manual validation notes, rollout order, and rollback details in `specs/038-advanced-room-rack-workflows/quickstart.md`
- [X] T078 [P] Add or update OpenAPI regression assertions for all planner workflow endpoints in `tests/AtithiSuite.API.Tests/BookingPlanner/BookingPlannerWorkflowApiTests.cs`
- [X] T079 [P] Add focused Angular responsive and accessibility assertions for workflow controls in `frontend/src/app/features/booking-planner/booking-planner-page.component.spec.ts`
- [X] T080 Run backend planner test filters and record any remaining gaps in `specs/038-advanced-room-rack-workflows/quickstart.md`
- [X] T081 Run Angular planner service/component tests and record any remaining gaps in `specs/038-advanced-room-rack-workflows/quickstart.md`
- [X] T082 Run frontend production build and record any remaining gaps in `specs/038-advanced-room-rack-workflows/quickstart.md`
- [X] T083 Review permission, audit, row-version, and no-frontend-direct-save guarantees across `src/AtithiSuite.API/Controllers/BookingPlannerController.cs`, `src/AtithiSuite.Application/Services/BookingPlannerService.cs`, and `frontend/src/app/features/booking-planner/booking-planner-page.component.ts`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **US1 Controlled Drag Move (Phase 3)**: Depends on Foundation.
- **US2 Controlled Booking Resize (Phase 4)**: Depends on Foundation; can proceed in parallel with US1 after shared service/controller file coordination is settled.
- **US3 Direct Calendar Editing (Phase 5)**: Depends on Foundation; quick-view backend can proceed independently, but UI changes should coordinate with US1/US2 component edits.
- **US4 Split and Merge Room Stay (Phase 6)**: Depends on Foundation and benefits from direct booking context menu hooks from US3.
- **Polish (Phase 7)**: Depends on desired user stories being complete.

### User Story Dependencies

- **US1 (P1)**: MVP workflow for safe drag movement.
- **US2 (P1)**: MVP workflow for safe stay resize.
- **US3 (P2)**: Direct editing can ship after foundational action flags and permission filtering.
- **US4 (P3)**: Split/merge should ship after basic controlled workflows are stable.

### Within Each User Story

- Tests and API contract assertions first.
- DTO contracts before service/controller endpoint exposure.
- Application validation before infrastructure transaction wiring.
- Backend preview/apply before Angular apply controls.
- Angular must call preview before apply and refresh the rack only after backend success.

---

## Parallel Execution Examples

### Foundation

```text
T019 API route/SQL assertions
T020 Application action flag/date math tests
T021 Angular service serialization tests
```

### US1

```text
T022 API move endpoint tests
T023 Application move validation tests
T024 SQL move transaction tests
T025 Angular move service tests
T026 Angular drag UI tests
```

### US2

```text
T035 API resize endpoint tests
T036 Application resize validation tests
T037 SQL resize transaction tests
T038 Angular resize service tests
T039 Angular resize UI tests
```

### US3

```text
T048 Quick-view API tests
T049 Direct editing application tests
T050 Angular quick-view service tests
T051 Angular context menu UI tests
```

### US4

```text
T060 Split/merge API tests
T061 Split application tests
T062 Merge application tests
T063 SQL split/merge tests
T064 Angular split/merge service tests
T065 Angular split/merge UI tests
```

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 for same-room-type future confirmed booking room/date movement.
3. Complete US2 for right-edge checkout extension.
4. Validate no frontend-only persistence and backend audit for both workflows.

### Incremental Delivery

1. Foundation: event metadata, permissions, audit schema, service seams.
2. US1: drag move preview/apply.
3. US2: resize preview/apply.
4. US3: direct calendar menus and drawers using existing validated APIs.
5. US4: same-room-type split and adjacent merge.
6. Polish: OpenAPI, regression tests, responsive checks, quickstart validation.

### Risk Controls

- Keep each apply endpoint transactional and row-version protected.
- Treat frontend indicators as advisory only.
- Re-run backend preview validations inside apply endpoints.
- Insert `BookingPlannerActionLogs` only inside successful apply transactions.
- Roll back visual drag/resize state on any preview/apply failure.
