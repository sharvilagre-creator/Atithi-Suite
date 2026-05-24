# Tasks: Room Move

**Input**: Design documents from `/specs/024-room-move/`  
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/room-move.md, quickstart.md

**Tests**: Tests are REQUIRED by the Atithi Suite constitution. Backend work needs unit/integration/OpenAPI coverage; Angular work needs service, UI, validation, and error-handling coverage where applicable.

**Organization**: Tasks are grouped by user story so each story can be implemented, tested, and demonstrated independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and has no dependency on incomplete tasks.
- **[Story]**: User story label, required only in user story phases.
- Every task includes a concrete file path.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Prepare the existing Front Office and Check-in module area for Room Move contracts, schema, services, and route surfaces.

- [X] T001 Create Room Move DTO file shell in src/AtithiSuite.Application/DTOs/Booking/RoomMoveDtos.cs
- [X] T002 [P] Create Room Move repository interface shell in src/AtithiSuite.Core/Interfaces/IRoomMoveRepository.cs
- [X] T003 [P] Create Room Move application service shell in src/AtithiSuite.Application/Services/RoomMoveService.cs
- [X] T004 [P] Create Room Move repository shell in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T005 [P] Create Angular Room Move model shell in frontend/src/app/core/models/room-move.model.ts
- [X] T006 [P] Create Angular Room Move service shell in frontend/src/app/core/services/room-move.service.ts
- [X] T007 [P] Create Angular Room Move page shell in frontend/src/app/features/check-in/room-move-page.component.ts
- [X] T008 Register Room Move service and repository dependencies in src/AtithiSuite.Infrastructure/DependencyInjection.cs

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared schema, permissions, contracts, dependency wiring, and test helpers needed by all Room Move stories.

**CRITICAL**: No user story implementation should begin until this phase is complete.

- [X] T009 Add RoomMoveHistories table and indexes in src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql
- [X] T010 [P] Add RoomMoveHistories table and indexes to database/AtithiSuite_V1 database entire schema_and_data.sql
- [X] T011 Add Room Move permission constants and policy names in src/AtithiSuite.API/Program.cs
- [X] T012 Define Room Move request, response, option, room, history, and pricing DTOs in src/AtithiSuite.Application/DTOs/Booking/RoomMoveDtos.cs
- [X] T013 Define Room Move repository commands/results in src/AtithiSuite.Core/Interfaces/IRoomMoveRepository.cs
- [X] T014 Define Room Move application service interface, validation exceptions, and mapping skeleton in src/AtithiSuite.Application/Services/RoomMoveService.cs
- [X] T015 Add Room Move controller route scaffolding and response metadata in src/AtithiSuite.API/Controllers/CheckInController.cs
- [ ] T016 [P] Add Room Move backend seed helpers for checked-in bookings, assignments, rooms, and row versions in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveTestSupport.cs
- [ ] T017 [P] Add Angular Room Move test data builders in frontend/src/app/features/check-in/room-move-test-data.ts
- [X] T018 [P] Add Angular Room Move route placeholder in frontend/src/app/app.routes.ts
- [X] T019 [P] Add Room Move menu placeholder below Room Assignment in frontend/src/app/features/admin/admin-feature.config.ts
- [X] T020 Add OpenAPI Room Move baseline coverage in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveOpenApiTests.cs
- [X] T021 Update Room Move quickstart assumptions after schema and permission decisions in specs/024-room-move/quickstart.md

**Checkpoint**: Foundation ready; user story implementation can begin.

---

## Phase 3: User Story 1 - Move Checked-in Guest to Same Room Type (Priority: P1)

**Goal**: Staff can move a CheckedIn guest from one occupied room to another vacant clean room of the same room type in a single atomic backend transaction.

**Independent Test**: Seed a CheckedIn booking with room 101 and a clean vacant same-type room 205; post Room Move and verify old assignment Changed, new assignment CheckedIn, old room Vacant/Dirty, new room Occupied, booking still CheckedIn, and rollback on invalid cases.

### Tests and Contracts for User Story 1

- [ ] T022 [P] [US1] Add successful same-room-type move integration test in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveCommandTests.cs
- [ ] T023 [P] [US1] Add Room Move transaction rollback integration tests for stale row version and invalid room state in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveCommandTests.cs
- [ ] T024 [P] [US1] Add Room Move service validation unit tests for missing reason, same room, non-CheckedIn booking, and cross-room-type MVP block in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveServiceTests.cs
- [X] T025 [P] [US1] Add OpenAPI contract assertions for POST /api/v1/bookings/{bookingId}/room-move in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveOpenApiTests.cs
- [ ] T026 [P] [US1] Add Angular RoomMoveService POST normalization tests in frontend/src/app/core/services/room-move.service.spec.ts

### Implementation for User Story 1

- [X] T027 [US1] Implement RoomMoveService request validation for booking id, assignment id, new room id, reason, row version, and same-room-type MVP in src/AtithiSuite.Application/Services/RoomMoveService.cs
- [X] T028 [US1] Implement row-version decode and response mapping for Room Move command in src/AtithiSuite.Application/Services/RoomMoveService.cs
- [X] T029 [US1] Implement RoomMoveRepository serializable transaction wrapper in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T030 [US1] Implement booking and current assignment locking validation in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T031 [US1] Implement old room and new room locking plus eligibility validation in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T032 [US1] Implement overlapping active assignment check for the new room in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T033 [US1] Implement old assignment update to AssignmentStatus Changed in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T034 [US1] Implement new BookingRoomAssignments insert with AssignmentStatus CheckedIn in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T035 [US1] Implement old room Vacant and Dirty update in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T036 [US1] Implement new room Occupied update without housekeeping downgrade in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T037 [US1] Expose POST /api/v1/bookings/{bookingId}/room-move with 400, 403, 404, and 409 handling in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T038 [US1] Implement Angular RoomMoveService moveRoom method and request normalization in frontend/src/app/core/services/room-move.service.ts
- [X] T039 [US1] Document US1 API smoke result placeholder in specs/024-room-move/quickstart.md

**Checkpoint**: Same-room-type Room Move mutation works independently.

---

## Phase 4: User Story 2 - Find Eligible New Rooms (Priority: P1)

**Goal**: Staff can load Room Move options showing the current checked-in assignment and eligible replacement rooms with blocked reasons.

**Independent Test**: Seed clean, inspected, dirty, occupied, maintenance, inactive, unavailable, and overlapping rooms; call options and verify only valid rooms are eligible with correct blocked reasons.

### Tests and Contracts for User Story 2

- [ ] T040 [P] [US2] Add Room Move options integration tests for eligible and blocked rooms in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveOptionsTests.cs
- [ ] T041 [P] [US2] Add Room Move options integration tests for missing current assignment and multiple assignment selection in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveOptionsTests.cs
- [ ] T042 [P] [US2] Add Room Move options service mapping tests in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveServiceTests.cs
- [X] T043 [P] [US2] Add OpenAPI contract assertions for GET /api/v1/bookings/{bookingId}/room-move-options in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveOpenApiTests.cs
- [ ] T044 [P] [US2] Add Angular RoomMoveService options tests in frontend/src/app/core/services/room-move.service.spec.ts

### Implementation for User Story 2

- [X] T045 [US2] Implement roomMoveOptions query DTO normalization in src/AtithiSuite.Application/DTOs/Booking/RoomMoveDtos.cs
- [X] T046 [US2] Implement RoomMoveService options validation and move reason list mapping in src/AtithiSuite.Application/Services/RoomMoveService.cs
- [X] T047 [US2] Implement current assignment, room type, guest, floor, and rate plan projection query in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T048 [US2] Implement eligible new-room query with floor and search filters in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T049 [US2] Implement blocked reason mapping for dirty, occupied, inactive, unavailable, maintenance, out-of-order, same-room, and overlap states in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T050 [US2] Expose GET /api/v1/bookings/{bookingId}/room-move-options in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T051 [US2] Implement Angular RoomMoveService roomMoveOptions method in frontend/src/app/core/services/room-move.service.ts
- [X] T052 [US2] Implement Room Move page option loading, current room summary, filters, available room select, loading state, and error state in frontend/src/app/features/check-in/room-move-page.component.ts

**Checkpoint**: Room Move options work independently.

---

## Phase 5: User Story 3 - Preserve Move, Assignment, and Room Status History (Priority: P1)

**Goal**: The system stores and exposes Room Move history plus old and new room status history for every successful move.

**Independent Test**: Execute a successful move and verify RoomMoveHistories, BookingRoomAssignments, RoomStatusHistory, and booking audit/history fields contain expected old/new room, reason, actor, timestamps, and statuses.

### Tests and Contracts for User Story 3

- [ ] T053 [P] [US3] Add RoomMoveHistories persistence integration tests in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveHistoryTests.cs
- [ ] T054 [P] [US3] Add RoomStatusHistory old-room and new-room integration tests in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveHistoryTests.cs
- [ ] T055 [P] [US3] Add room move history endpoint integration tests in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveHistoryTests.cs
- [X] T056 [P] [US3] Add OpenAPI contract assertions for GET /api/v1/bookings/{bookingId}/room-move-history in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveOpenApiTests.cs
- [ ] T057 [P] [US3] Add Angular RoomMoveService history tests in frontend/src/app/core/services/room-move.service.spec.ts

### Implementation for User Story 3

- [X] T058 [US3] Insert RoomMoveHistories row inside move transaction in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T059 [US3] Insert old room RoomStatusHistory transition inside move transaction in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T060 [US3] Insert new room RoomStatusHistory transition inside move transaction in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T061 [US3] Insert booking audit/status history with SourceAction RoomMove in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T062 [US3] Implement room move history query with user, room, and room type names in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T063 [US3] Expose GET /api/v1/bookings/{bookingId}/room-move-history in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T064 [US3] Implement Angular RoomMoveService roomMoveHistory method in frontend/src/app/core/services/room-move.service.ts
- [X] T065 [US3] Render Room Move history section on Room Move page in frontend/src/app/features/check-in/room-move-page.component.ts

**Checkpoint**: Room Move history and room status audit work independently.

---

## Phase 6: User Story 4 - Expose Room Move from Front Office UI (Priority: P1)

**Goal**: Room Move is available from Front Office navigation, In-house Guests, and checked-in Booking View only when booking status is CheckedIn.

**Independent Test**: Render In-house Guests and Booking View for Confirmed, CheckedIn, Cancelled, NoShow, and CheckedOut bookings; verify Move Room appears only for CheckedIn and opens the Room Move workflow.

### Tests and Contracts for User Story 4

- [ ] T066 [P] [US4] Add in-house canRoomMove action integration tests in tests/AtithiSuite.API.Tests/NewReservation/InHouseGuestsRoomMoveActionTests.cs
- [ ] T067 [P] [US4] Add Angular In-house Guests Move Room action tests in frontend/src/app/features/check-in/in-house-guests-page.component.spec.ts
- [ ] T068 [P] [US4] Add Angular Room Move route tests in frontend/src/app/app.spec.ts
- [ ] T069 [P] [US4] Add Angular Booking Detail Room Move action and history tests in frontend/src/app/features/booking-operations/booking-detail-page.component.spec.ts
- [ ] T070 [P] [US4] Add Angular Room Move form validation and success/error tests in frontend/src/app/features/check-in/room-move-page.component.spec.ts

### Implementation for User Story 4

- [X] T071 [US4] Set canRoomMove true for eligible checked-in stays in src/AtithiSuite.Application/Services/CheckInService.cs
- [X] T072 [US4] Add Room Move route /admin/front-office/room-move in frontend/src/app/app.routes.ts
- [X] T073 [US4] Add Front Office Room Move navigation item below Room Assignment in frontend/src/app/features/admin/admin-feature.config.ts
- [X] T074 [US4] Link In-house Guests Move Room action to Room Move route in frontend/src/app/features/check-in/in-house-guests-page.component.ts
- [X] T075 [US4] Implement Room Move form controls, reason dropdown, remarks, flags, confirm button, cancel button, and validation in frontend/src/app/features/check-in/room-move-page.component.ts
- [X] T076 [US4] Implement Room Move submit success handling and refresh behavior in frontend/src/app/features/check-in/room-move-page.component.ts
- [ ] T077 [US4] Add Booking View Move Room action visibility for CheckedIn bookings in frontend/src/app/features/booking-operations/booking-detail-page.component.ts
- [ ] T078 [US4] Add Booking View Room Move history panel in frontend/src/app/features/booking-operations/booking-detail-page.component.ts

**Checkpoint**: Room Move is reachable and action-gated from Front Office UI.

---

## Phase 7: User Story 5 - Record Pricing Impact Without Posting Folio Entries (Priority: P2)

**Goal**: Staff can capture rate, charge, and refund impact as record-only history without mutating folio, payments, charges, refunds, taxes, or booking totals.

**Independent Test**: Submit optional pricing fields during a same-room-type move and verify history stores the values while BookingPayments, GuestFolios, BookingCharges, and booking totals are unchanged.

### Tests and Contracts for User Story 5

- [ ] T079 [P] [US5] Add pricing impact record-only integration tests in tests/AtithiSuite.API.Tests/NewReservation/RoomMovePricingImpactTests.cs
- [ ] T080 [P] [US5] Add no-payment-or-folio-mutation regression tests in tests/AtithiSuite.API.Tests/NewReservation/RoomMovePricingImpactTests.cs
- [ ] T081 [P] [US5] Add pricing amount validation unit tests in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveServiceTests.cs
- [ ] T082 [P] [US5] Add Angular pricing impact form tests in frontend/src/app/features/check-in/room-move-page.component.spec.ts

### Implementation for User Story 5

- [X] T083 [US5] Add pricing impact validation and non-negative amount normalization in src/AtithiSuite.Application/Services/RoomMoveService.cs
- [X] T084 [US5] Persist rateDifferenceAmount, chargeAmount, and refundAmount in RoomMoveHistories insert in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T085 [US5] Verify move transaction does not write BookingPayments, GuestFolios, BookingCharges, or booking totals in src/AtithiSuite.Infrastructure/Repositories/RoomMoveRepository.cs
- [X] T086 [US5] Render record-only pricing impact fields in frontend/src/app/features/check-in/room-move-page.component.ts
- [X] T087 [US5] Document pricing impact as record-only in specs/024-room-move/quickstart.md

**Checkpoint**: Pricing impact is captured without financial side effects.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Final quality, operational readiness, compatibility, and documentation checks across all Room Move stories.

- [ ] T088 [P] Update Room Move API contract examples after implementation in specs/024-room-move/contracts/room-move.md
- [ ] T089 [P] Add structured logging fields for room move success, validation failure, conflict, and rollback in src/AtithiSuite.Application/Services/RoomMoveService.cs
- [ ] T090 [P] Add operational monitoring and rollback notes to specs/024-room-move/quickstart.md
- [X] T091 Run Room Move backend test filter and record result in specs/024-room-move/quickstart.md
- [ ] T092 Run Angular Room Move service and component tests and record result in specs/024-room-move/quickstart.md
- [ ] T093 Run dotnet test for tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj and fix Room Move regressions in tests/AtithiSuite.API.Tests/NewReservation/RoomMoveCommandTests.cs
- [ ] T094 Run npm test and fix Room Move Angular regressions in frontend/src/app/features/check-in/room-move-page.component.spec.ts
- [ ] T095 Run npm run build and fix Room Move build issues in frontend/src/app/features/check-in/room-move-page.component.ts
- [ ] T096 Review authorization, hotel scope, and secret/configuration handling for Room Move in src/AtithiSuite.API/Controllers/CheckInController.cs

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion; blocks user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 8)**: Depends on all selected user stories being complete.

### User Story Dependencies

- **US1 - Move Checked-in Guest to Same Room Type (P1)**: Can start after Foundational. This is the MVP mutation.
- **US2 - Find Eligible New Rooms (P1)**: Can start after Foundational and can run alongside US1 if repository write areas are coordinated.
- **US3 - Preserve Move, Assignment, and Room Status History (P1)**: Depends on US1 transaction structure; can be added before UI.
- **US4 - Expose Room Move from Front Office UI (P1)**: Depends on US1 and US2 backend contracts for a complete UI workflow.
- **US5 - Record Pricing Impact Without Posting Folio Entries (P2)**: Depends on US1 and US3 history persistence.

### Within Each User Story

- Tests and OpenAPI assertions should be written first and fail or show missing implementation.
- DTOs/contracts before service mapping and controller exposure.
- Application validation before Infrastructure transaction writes.
- Backend business rules before Angular consumption.
- Story complete before moving to the next priority unless working in parallel with clear file ownership.

### Parallel Opportunities

- T002 to T007 can run in parallel after T001 because they create separate files.
- T010, T016, T017, T018, T019, and T020 can run in parallel after T009 is understood.
- US1 test tasks T022 to T026 can run in parallel.
- US2 test tasks T040 to T044 can run in parallel.
- US3 test tasks T053 to T057 can run in parallel.
- US4 test tasks T066 to T070 can run in parallel.
- US5 test tasks T079 to T082 can run in parallel.
- Angular route/menu/page tasks can run in parallel with backend repository work after contracts stabilize.

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup.
2. Complete Phase 2: Foundational.
3. Complete Phase 3: US1 same-room-type Room Move mutation.
4. Validate with backend integration tests and the API smoke flow.
5. Demo via API if UI is not complete yet.

### Incremental Delivery

1. Complete Setup and Foundational work.
2. Deliver US1 backend mutation with atomic assignment and room status changes.
3. Deliver US2 options so staff can safely pick eligible rooms.
4. Deliver US3 history so operations can audit completed moves.
5. Deliver US4 UI exposure from In-house Guests, Booking View, and Front Office navigation.
6. Deliver US5 pricing record-only fields without financial side effects.

### Team Parallel Strategy

1. Backend worker owns `RoomMoveService.cs`, `IRoomMoveRepository.cs`, `RoomMoveRepository.cs`, and backend tests.
2. Frontend worker owns `room-move.model.ts`, `room-move.service.ts`, `room-move-page.component.ts`, route/menu changes, and Angular tests.
3. Schema/API worker owns `company-standard-booking-tables.sql`, OpenAPI tests, and contract documentation.

---

## Notes

- MVP scope is US1, with US2 strongly recommended before enabling the UI because staff need safe room selection.
- Same-room-type is enforced for MVP; upgrade/downgrade remains future work except record-only pricing fields in US5.
- `BookingRoomAssignments` and `RoomStatusHistory` are reused; only `RoomMoveHistories` is new.
- Booking status remains CheckedIn throughout the move.
- Avoid posting folio, payment, refund, tax, or booking total changes in this feature.
