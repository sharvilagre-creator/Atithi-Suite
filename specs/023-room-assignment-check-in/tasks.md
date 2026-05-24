# Tasks: Room Assignment + Check-in

**Input**: Design documents from `/specs/023-room-assignment-check-in/`  
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/room-assignment-check-in.md, quickstart.md

**Tests**: Tests are REQUIRED by the Atithi Suite constitution. Backend work needs unit/integration/OpenAPI coverage; Angular work needs service, UI, validation, and error-handling coverage where applicable.

**Organization**: Tasks are grouped by user story so each story can be implemented, tested, and demonstrated independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and has no dependency on incomplete tasks.
- **[Story]**: User story label, required only in user story phases.
- Every task includes a concrete file path.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Prepare the existing Check-in module area for the new contracts and route surfaces.

- [X] T001 Update Front Office route targets for Arrivals, Room Assignment, Check-in, and In-house Guests in frontend/src/app/app.routes.ts
- [X] T002 [P] Create Angular Room Assignment page shell in frontend/src/app/features/check-in/room-assignment-page.component.ts
- [X] T003 [P] Create Angular Check-in page shell in frontend/src/app/features/check-in/check-in-page.component.ts
- [X] T004 [P] Create Angular In-house Guests page shell in frontend/src/app/features/check-in/in-house-guests-page.component.ts
- [X] T005 [P] Create Angular Registration Card dialog shell in frontend/src/app/features/check-in/registration-card-dialog.component.ts
- [X] T006 Add Front Office menu entries and compatibility redirects in frontend/src/app/features/admin/admin-feature.config.ts

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared schema, DTO, permission, repository, service, controller, and Angular service foundations used by every story.

**CRITICAL**: No user story implementation should begin until this phase is complete.

- [X] T007 Add CheckInRecords table, assignment status compatibility, and required indexes in src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql
- [ ] T008 [P] Add CheckInRecords table and assignment status compatibility to database/AtithiSuite_V1 database entire schema_and_data.sql
- [X] T009 Add Room Assignment + Check-in DTOs for arrivals, available rooms, readiness, check-in, in-house guests, and registration cards in src/AtithiSuite.Application/DTOs/Booking/CheckInDtos.cs
- [X] T010 Update repository contracts for arrivals, assignment, release, readiness, check-in records, in-house guests, and registration cards in src/AtithiSuite.Core/Interfaces/ICheckInRepository.cs
- [X] T011 Update application service interface methods and shared validators in src/AtithiSuite.Application/Services/CheckInService.cs
- [X] T012 Update SQL repository shared helpers for active assignment statuses, RowVersion conversion, room eligibility, hotel scope, and paging in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T013 Update API controller route scaffolding and response metadata for the new v1 endpoints in src/AtithiSuite.API/Controllers/CheckInController.cs
- [ ] T014 Add permission constants and policy names for front-office check-in operations in src/AtithiSuite.API/Program.cs
- [X] T015 Update Angular check-in models for all contract DTOs in frontend/src/app/core/models/check-in.model.ts
- [X] T016 Update Angular CheckInService methods for arrivals, available rooms, assign, release, readiness, check-in, in-house guests, and registration card APIs in frontend/src/app/core/services/check-in.service.ts
- [ ] T017 [P] Add backend test fixture helpers for booking, room, assignment, ID, and check-in seed data in tests/AtithiSuite.API.Tests/NewReservation/CheckInTestSupport.cs
- [ ] T018 [P] Add Angular check-in test data builders in frontend/src/app/features/check-in/check-in-test-data.ts
- [ ] T019 Update OpenAPI endpoint coverage baseline for all new check-in routes in tests/AtithiSuite.API.Tests/NewReservation/CheckInOpenApiTests.cs
- [ ] T020 Update quickstart implementation notes after foundation decisions in specs/023-room-assignment-check-in/quickstart.md

**Checkpoint**: Foundation ready; user story implementation can begin.

---

## Phase 3: User Story 1 - View Arrivals Queue (Priority: P1)

**Goal**: Front desk staff can view and filter today's arrivals with assignment, payment, ID proof, summary, and action status.

**Independent Test**: Seed bookings for today, checked-in bookings, pending payment bookings, other-hotel bookings, and missing-ID bookings; call arrivals API and verify filtering, counts, paging, and action flags.

### Tests and Contracts for User Story 1

- [ ] T021 [P] [US1] Add backend arrivals API integration tests in tests/AtithiSuite.API.Tests/NewReservation/FrontOfficeArrivalsTests.cs
- [ ] T022 [P] [US1] Add arrivals application mapping and validation unit tests in tests/AtithiSuite.API.Tests/NewReservation/CheckInServiceArrivalsTests.cs
- [ ] T023 [P] [US1] Add Angular CheckInService arrivals tests in frontend/src/app/core/services/check-in.service.spec.ts
- [ ] T024 [P] [US1] Add Angular Arrivals page UI/filter/error tests in frontend/src/app/features/check-in/front-office-arrivals-page.component.spec.ts
- [ ] T025 [US1] Verify arrivals OpenAPI contract metadata in tests/AtithiSuite.API.Tests/NewReservation/CheckInOpenApiTests.cs

### Implementation for User Story 1

- [X] T026 [US1] Implement hotel-scoped arrivals query and summary counts in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T027 [US1] Implement arrivals service validation, action flags, ID proof status, and assignment status mapping in src/AtithiSuite.Application/Services/CheckInService.cs
- [X] T028 [US1] Expose GET /api/v1/hotels/{hotelId}/arrivals in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T029 [US1] Preserve compatibility behavior for GET /api/v1/check-in/arrivals in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T030 [US1] Wire arrivals API parameters and pagination normalization in frontend/src/app/core/services/check-in.service.ts
- [ ] T031 [US1] Revise Arrivals page filters, summary counts, grid columns, action visibility, and loading/error states in frontend/src/app/features/check-in/front-office-arrivals-page.component.ts
- [X] T032 [US1] Add Arrivals route alias /admin/front-office/arrivals in frontend/src/app/app.routes.ts
- [X] T033 [US1] Add Arrivals navigation menu entry in frontend/src/app/features/admin/admin-feature.config.ts
- [ ] T034 [US1] Document arrivals manual smoke result placeholder in specs/023-room-assignment-check-in/quickstart.md

**Checkpoint**: Arrivals queue works independently.

---

## Phase 4: User Story 2 - Assign Physical Rooms (Priority: P1)

**Goal**: Staff can search eligible physical rooms, assign matching room numbers, release assignments, and prevent overlapping or invalid room assignment.

**Independent Test**: Seed one-room and multi-room Confirmed bookings; assign eligible and ineligible rooms; verify room type, overlap, room count, status, and date-range validation.

### Tests and Contracts for User Story 2

- [ ] T035 [P] [US2] Add backend available-room and assignment integration tests in tests/AtithiSuite.API.Tests/NewReservation/RoomAssignmentTests.cs
- [ ] T036 [P] [US2] Add backend release assignment integration tests in tests/AtithiSuite.API.Tests/NewReservation/RoomAssignmentReleaseTests.cs
- [ ] T037 [P] [US2] Add assignment validation unit tests in tests/AtithiSuite.API.Tests/NewReservation/CheckInServiceRoomAssignmentTests.cs
- [ ] T038 [P] [US2] Add Angular Room Assignment service tests in frontend/src/app/core/services/check-in.service.spec.ts
- [ ] T039 [P] [US2] Add Angular Room Assignment page tests in frontend/src/app/features/check-in/room-assignment-page.component.spec.ts
- [ ] T040 [US2] Verify available-room, assign, and release OpenAPI contract metadata in tests/AtithiSuite.API.Tests/NewReservation/CheckInOpenApiTests.cs

### Implementation for User Story 2

- [X] T041 [US2] Implement available-room query with eligibility and blocked reasons in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T042 [US2] Implement assignment overlap detection using active statuses and exclusive checkout dates in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T043 [US2] Change new assignment writes to AssignmentStatus = Assigned while reading legacy Active in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T044 [US2] Implement release assignment transaction and legacy BookingRoomLines.RoomId cleanup in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [ ] T045 [US2] Implement room assignment service validation for booking status, room line ownership, room type, counts, and dates in src/AtithiSuite.Application/Services/CheckInService.cs
- [X] T046 [US2] Expose GET /api/v1/bookings/{bookingId}/available-rooms in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T047 [US2] Expose POST /api/v1/bookings/{bookingId}/room-assignments and POST /api/v1/room-assignments/{assignmentId}/release in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T048 [US2] Preserve compatibility behavior for room-assignment-options and assign-room endpoints in src/AtithiSuite.API/Controllers/CheckInController.cs
- [ ] T049 [US2] Implement Angular Room Assignment available room search, selected rooms, confirm assignment, release, and error handling in frontend/src/app/features/check-in/room-assignment-page.component.ts
- [ ] T050 [US2] Link Arrivals Assign Room action to the Room Assignment route in frontend/src/app/features/check-in/front-office-arrivals-page.component.ts
- [X] T051 [US2] Add Room Assignment route /admin/front-office/room-assignment in frontend/src/app/app.routes.ts
- [X] T052 [US2] Add Room Assignment navigation entry and legacy redirect in frontend/src/app/features/admin/admin-feature.config.ts

**Checkpoint**: Room assignment works independently.

---

## Phase 5: User Story 3 - Check-in Guest (Priority: P1)

**Goal**: Staff can review readiness, resolve ID/payment/room issues, and confirm check-in atomically.

**Independent Test**: Seed Confirmed bookings with complete and incomplete room assignment, ID, payment, room status, and RowVersion cases; confirm check-in and verify all writes commit or roll back together.

### Tests and Contracts for User Story 3

- [ ] T053 [P] [US3] Add backend check-in readiness integration tests in tests/AtithiSuite.API.Tests/NewReservation/CheckInReadinessTests.cs
- [ ] T054 [P] [US3] Add backend confirm check-in transaction tests in tests/AtithiSuite.API.Tests/NewReservation/ConfirmCheckInTests.cs
- [ ] T055 [P] [US3] Add backend check-in rollback and stale RowVersion tests in tests/AtithiSuite.API.Tests/NewReservation/CheckInTransactionRollbackTests.cs
- [ ] T056 [P] [US3] Add check-in service validation unit tests in tests/AtithiSuite.API.Tests/NewReservation/CheckInServiceConfirmTests.cs
- [ ] T057 [P] [US3] Add Angular Check-in service tests in frontend/src/app/core/services/check-in.service.spec.ts
- [ ] T058 [P] [US3] Add Angular Check-in page readiness and confirm tests in frontend/src/app/features/check-in/check-in-page.component.spec.ts
- [ ] T059 [US3] Verify readiness and confirm check-in OpenAPI contract metadata in tests/AtithiSuite.API.Tests/NewReservation/CheckInOpenApiTests.cs

### Implementation for User Story 3

- [X] T060 [US3] Implement readiness query for booking status, guest, ID proof, room assignment, room state, payment, date, and permission issue codes in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T061 [US3] Implement readiness service checklist mapping, warning/error severity, and override permission metadata in src/AtithiSuite.Application/Services/CheckInService.cs
- [X] T062 [US3] Implement check-in transaction to validate RowVersion and insert CheckInRecords in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T063 [US3] Implement check-in transaction updates for BookingRoomAssignments.AssignmentStatus = CheckedIn in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T064 [US3] Implement check-in transaction updates for Bookings.BookingStatus and CheckedInOnUtc in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T065 [US3] Implement check-in transaction updates for Rooms.OccupancyStatus = Occupied in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T066 [US3] Implement booking status history and room status history writes for check-in in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [ ] T067 [US3] Implement check-in service validation for identity, payment, balance override, date, primary guest, and duplicate check-in in src/AtithiSuite.Application/Services/CheckInService.cs
- [X] T068 [US3] Expose GET /api/v1/bookings/{bookingId}/check-in-readiness in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T069 [US3] Revise POST /api/v1/bookings/{bookingId}/check-in request/response handling in src/AtithiSuite.API/Controllers/CheckInController.cs
- [ ] T070 [US3] Implement Angular Check-in page summary, readiness checklist, payment/ID warnings, detail fields, and confirm action in frontend/src/app/features/check-in/check-in-page.component.ts
- [ ] T071 [US3] Link Arrivals Check-in action to the Check-in route in frontend/src/app/features/check-in/front-office-arrivals-page.component.ts
- [X] T072 [US3] Add Check-in route /admin/front-office/check-in in frontend/src/app/app.routes.ts
- [X] T073 [US3] Add Check-in navigation entry and legacy redirect in frontend/src/app/features/admin/admin-feature.config.ts

**Checkpoint**: Confirm check-in works independently and atomically.

---

## Phase 6: User Story 4 - View In-house Guests (Priority: P1)

**Goal**: Staff can view current checked-in guests with room, stay, payment, balance, and action state.

**Independent Test**: Seed checked-in and non-checked-in bookings across hotels, room types, floors, payment states, and dates; query in-house guests and verify only current hotel-scoped stays appear.

### Tests and Contracts for User Story 4

- [ ] T074 [P] [US4] Add backend in-house guest integration tests in tests/AtithiSuite.API.Tests/NewReservation/InHouseGuestsTests.cs
- [ ] T075 [P] [US4] Add in-house service mapping and filter unit tests in tests/AtithiSuite.API.Tests/NewReservation/CheckInServiceInHouseTests.cs
- [ ] T076 [P] [US4] Add Angular In-house Guests service tests in frontend/src/app/core/services/check-in.service.spec.ts
- [ ] T077 [P] [US4] Add Angular In-house Guests page tests in frontend/src/app/features/check-in/in-house-guests-page.component.spec.ts
- [ ] T078 [US4] Verify in-house guests OpenAPI contract metadata in tests/AtithiSuite.API.Tests/NewReservation/CheckInOpenApiTests.cs

### Implementation for User Story 4

- [X] T079 [US4] Implement hotel-scoped in-house guests query by selected date, room type, floor, payment status, and search in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T080 [US4] Implement in-house service action flags for collect payment and disabled future actions in src/AtithiSuite.Application/Services/CheckInService.cs
- [X] T081 [US4] Expose GET /api/v1/hotels/{hotelId}/in-house-guests in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T082 [US4] Wire Angular In-house Guests service method and query normalization in frontend/src/app/core/services/check-in.service.ts
- [X] T083 [US4] Implement In-house Guests page filters, grid, action states, empty state, and error handling in frontend/src/app/features/check-in/in-house-guests-page.component.ts
- [ ] T084 [US4] Link successful check-in response to In-house Guests action options in frontend/src/app/features/check-in/check-in-page.component.ts
- [X] T085 [US4] Add In-house Guests route /admin/front-office/in-house in frontend/src/app/app.routes.ts
- [X] T086 [US4] Add In-house Guests navigation entry in frontend/src/app/features/admin/admin-feature.config.ts
- [ ] T087 [US4] Document disabled Room Move and Checkout action behavior in specs/023-room-assignment-check-in/quickstart.md

**Checkpoint**: In-house Guests list works independently.

---

## Phase 7: User Story 5 - Print Registration Card (Priority: P2)

**Goal**: Staff can print a basic checked-in guest registration card without creating invoice, folio, checkout, or tax state.

**Independent Test**: Seed a checked-in booking with assigned room and primary guest document; call registration-card API and verify printable fields and authorization.

### Tests and Contracts for User Story 5

- [ ] T088 [P] [US5] Add backend registration card integration tests in tests/AtithiSuite.API.Tests/NewReservation/RegistrationCardTests.cs
- [ ] T089 [P] [US5] Add registration card service mapping unit tests in tests/AtithiSuite.API.Tests/NewReservation/CheckInServiceRegistrationCardTests.cs
- [ ] T090 [P] [US5] Add Angular registration card service tests in frontend/src/app/core/services/check-in.service.spec.ts
- [ ] T091 [P] [US5] Add Angular registration card dialog print tests in frontend/src/app/features/check-in/registration-card-dialog.component.spec.ts
- [ ] T092 [US5] Verify registration card OpenAPI contract metadata in tests/AtithiSuite.API.Tests/NewReservation/CheckInOpenApiTests.cs

### Implementation for User Story 5

- [X] T093 [US5] Implement registration card projection query from booking, hotel, guest, document, assignment, check-in, and payment fields in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [X] T094 [US5] Implement registration card service validation for CheckedIn status, hotel scope, and print permission metadata in src/AtithiSuite.Application/Services/CheckInService.cs
- [X] T095 [US5] Expose GET /api/v1/bookings/{bookingId}/registration-card in src/AtithiSuite.API/Controllers/CheckInController.cs
- [X] T096 [US5] Wire Angular registration card API method in frontend/src/app/core/services/check-in.service.ts
- [ ] T097 [US5] Implement Registration Card dialog layout and browser print action in frontend/src/app/features/check-in/registration-card-dialog.component.ts
- [ ] T098 [US5] Add Print Registration Card action after successful check-in in frontend/src/app/features/check-in/check-in-page.component.ts
- [ ] T099 [US5] Add Print Registration Card action for checked-in arrival rows in frontend/src/app/features/check-in/front-office-arrivals-page.component.ts
- [ ] T100 [US5] Add Print Registration Card action for in-house guest rows in frontend/src/app/features/check-in/in-house-guests-page.component.ts
- [ ] T101 [US5] Document registration card smoke validation in specs/023-room-assignment-check-in/quickstart.md

**Checkpoint**: Registration Card print works independently.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Quality, operations, documentation, and end-to-end validation across all desired user stories.

- [ ] T102 [P] Add end-to-end backend scenario test from arrivals to assignment to check-in to in-house list in tests/AtithiSuite.API.Tests/NewReservation/CheckInEndToEndTests.cs
- [ ] T103 [P] Add Angular route smoke tests for all Front Office check-in routes in frontend/src/app/app.routes.spec.ts
- [ ] T104 [P] Add Angular navigation tests for Front Office menu entries in frontend/src/app/features/admin/admin-feature.config.spec.ts
- [ ] T105 Review and update OpenAPI/mobile compatibility assertions in tests/AtithiSuite.API.Tests/NewReservation/CheckInOpenApiTests.cs
- [ ] T106 Review structured logging and correlation fields for assignment and check-in operations in src/AtithiSuite.Application/Services/CheckInService.cs
- [ ] T107 Review SQL query performance and index usage for arrivals, assignment, readiness, and in-house queries in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [ ] T108 Update monitoring and rollback details after implementation in specs/023-room-assignment-check-in/quickstart.md
- [ ] T109 Run backend validation command and record result in specs/023-room-assignment-check-in/quickstart.md
- [ ] T110 Run Angular validation command and record result in specs/023-room-assignment-check-in/quickstart.md

---

## Dependencies & Execution Order

### Phase Dependencies

- Setup (Phase 1): no dependencies.
- Foundational (Phase 2): depends on Setup and blocks all user stories.
- User Stories (Phases 3-7): depend on Foundational.
- Polish (Phase 8): depends on all desired user stories.

### User Story Dependencies

- US1 View Arrivals Queue: can start after Foundation and is the best first operational slice.
- US2 Assign Physical Rooms: can start after Foundation; Check-in uses it but it remains independently testable.
- US3 Check-in Guest: depends on Foundation and practically needs US2 assignment behavior for full success-path validation.
- US4 View In-house Guests: depends on Foundation; can be seeded independently, but naturally follows US3 in demo flow.
- US5 Print Registration Card: depends on Foundation; can be seeded independently, but naturally follows US3 in demo flow.

### Parallel Opportunities

- T002-T005 can run in parallel after T001 is understood.
- T008, T017, T018, and T019 can run in parallel with other foundation tasks that do not edit the same files.
- In each user story, test files marked [P] can be created in parallel.
- US1, US2, and US4 can be developed by separate agents after Foundation if their edits to shared service/repository/controller files are coordinated.
- US5 frontend dialog work can run in parallel with its backend projection after DTOs and service method shapes are stable.

## Parallel Execution Examples

### US1

```text
Task A: T021 FrontOfficeArrivalsTests.cs
Task B: T023 check-in.service.spec.ts arrivals coverage
Task C: T024 front-office-arrivals-page.component.spec.ts
```

### US2

```text
Task A: T035 RoomAssignmentTests.cs
Task B: T036 RoomAssignmentReleaseTests.cs
Task C: T039 room-assignment-page.component.spec.ts
```

### US3

```text
Task A: T053 CheckInReadinessTests.cs
Task B: T054 ConfirmCheckInTests.cs
Task C: T058 check-in-page.component.spec.ts
```

### US4

```text
Task A: T074 InHouseGuestsTests.cs
Task B: T075 CheckInServiceInHouseTests.cs
Task C: T077 in-house-guests-page.component.spec.ts
```

### US5

```text
Task A: T088 RegistrationCardTests.cs
Task B: T089 CheckInServiceRegistrationCardTests.cs
Task C: T091 registration-card-dialog.component.spec.ts
```

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 Arrivals Queue.
3. Complete US2 Room Assignment.
4. Complete US3 Check-in Guest.
5. Complete US4 In-house Guests.
6. Stop and validate the full MVP flow in quickstart.md.

US5 Registration Card is P2 and can follow immediately after the MVP check-in flow is stable.

### Incremental Delivery

1. Foundation ready.
2. Arrivals Queue demo.
3. Room Assignment demo.
4. Check-in transaction demo.
5. In-house Guests demo.
6. Registration Card print demo.
7. Cross-cutting validation, monitoring, rollback, OpenAPI, and build/test pass.

## Format Validation

All tasks use the required checkbox format with sequential IDs. Story-phase tasks include `[US#]`; setup, foundation, and polish tasks omit story labels. Parallelizable tasks use `[P]` only where they touch distinct files or are test/documentation tasks with no dependency on incomplete implementation.

## Extension Hooks

Optional pre-task hook available but not executed:

- Command: `/speckit.git.commit`
- Description: Auto-commit before task generation

Optional after-task hook available but not executed:

- Command: `/speckit.git.commit`
- Description: Auto-commit after task generation
