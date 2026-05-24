# Tasks: Walk-in Booking Front-Desk Screen

**Input**: Design documents from `specs/019-walk-in-booking/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/walk-in-bookings.md](./contracts/walk-in-bookings.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite constitution. Backend unit/integration, transaction rollback, OpenAPI, authorization, Angular service, UI, validation, and error-handling tests are included.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after shared foundations are complete.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the Walk-in Booking work area, keep documentation aligned, and make existing booking/check-in reuse points explicit before implementation.

- [X] T001 Review existing reservation and check-in reuse points for walk-in behavior in `specs/018-new-reservation-booking/tasks.md`
- [X] T002 [P] Verify the Walk-in Booking plan and API contract are aligned in `specs/019-walk-in-booking/plan.md`
- [X] T003 [P] Verify Walk-in Booking route ownership and target Angular paths in `frontend/src/app/app.routes.ts`
- [X] T004 [P] Verify existing booking create DTO/action support for `WalkIn` and `ConfirmAndCheckIn` in `src/AtithiSuite.Application/DTOs/Booking/NewReservationDtos.cs`
- [X] T005 [P] Verify existing check-in room assignment contract and table assumptions in `src/AtithiSuite.Application/DTOs/Booking/CheckInDtos.cs`
- [X] T006 [P] Verify Dapper repository registration pattern for new walk-in services in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T007 [P] Verify seeded hotel, room, document, payment, and booking source data needed by walk-in tests in `tests/AtithiSuite.API.Tests/TestSupport/NewReservationTestData.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared contracts, schema support, repository interfaces, route shell, lookup shape, and validation primitives required by all walk-in stories.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T008 Add Walk-in Booking request/response, quote, availability, guest search, payment, and action DTOs in `src/AtithiSuite.Application/DTOs/Booking/WalkInBookingDtos.cs`
- [X] T009 Add walk-in repository command/result contracts for quote, availability, guest search, and submit actions in `src/AtithiSuite.Core/Interfaces/IWalkInBookingRepository.cs`
- [X] T010 Add walk-in service interface and orchestration shell in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`
- [X] T011 Register walk-in application and repository services in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T012 Add walk-in controller route shell for `/api/v1/bookings/walk-in` endpoints in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T013 Add TypeScript walk-in models matching the API contract in `frontend/src/app/core/models/walk-in-booking.model.ts`
- [X] T014 Add Angular walk-in service shell for quote, check availability, guest search, and submit in `frontend/src/app/core/services/walk-in-booking.service.ts`
- [X] T015 Add standalone Angular Walk-in Booking component shell with compact sections in `frontend/src/app/features/walk-in-booking/walk-in-booking-page.component.ts`
- [X] T016 Register `/admin/front-office/walk-in` and booking detail redirect route ownership in `frontend/src/app/app.routes.ts`
- [X] T017 Add Front Office > Walk-in Booking navigation entry in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T018 Review and extend `BookingRoomAssignments` status/date/guest/audit schema support if needed in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T019 Mirror walk-in assignment schema support in `database/AtithiSuite_V1 database entire schema_and_data.sql`
- [X] T020 Add shared backend validation helpers for walk-in dates, payment, document, source/customer defaults, and action values in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`
- [X] T021 Add baseline OpenAPI schema expectations for walk-in quote, availability, submit, errors, and auth in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingOpenApiTests.cs`
- [X] T022 Add baseline Angular service contract tests for walk-in models and endpoints in `frontend/src/app/core/services/walk-in-booking.service.spec.ts`

**Checkpoint**: Foundation ready. User story phases can begin.

---

## Phase 3: User Story 1 - Confirm and Check In a Walk-in Guest (Priority: P1)

**Goal**: Staff creates a walk-in booking, assigns a clean vacant room, captures ID proof/payment, and completes check-in in one transaction.

**Independent Test**: Submit a valid walk-in Confirm & Check-in request and verify shared booking rows, daily rates, guest/document mapping, payment, room assignment, inventory, room occupancy, histories, and booking detail redirect.

### Tests and Contracts for User Story 1

- [ ] T023 [P] [US1] Add backend validation tests for required hotel, dates, adults, room type, rate plan, room id, guest, document, and payment fields in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingValidationTests.cs`
- [ ] T024 [P] [US1] Add payment rule tests for PayNow, PayAtHotel, NoPayment, overpayment, negative amount, and transaction reference requirements in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingPaymentTests.cs`
- [ ] T025 [P] [US1] Add integration tests for successful Confirm & Check-in persistence across booking, guest, document, payment, assignment, inventory, and status history tables in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingEndpointsTests.cs`
- [ ] T026 [P] [US1] Add rollback tests proving failed payment, sequence, assignment, or room status update leaves no partial rows in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingTransactionTests.cs`
- [ ] T027 [P] [US1] Add room occupancy and housekeeping preservation tests for successful check-in in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingRoomStatusTests.cs`
- [ ] T028 [P] [US1] Extend OpenAPI tests for `POST /api/v1/bookings/walk-in` success, validation, conflict, auth, and forbidden schemas in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingOpenApiTests.cs`
- [ ] T029 [P] [US1] Add Angular submit, validation, conflict, success dialog, and redirect tests in `frontend/src/app/features/walk-in-booking/walk-in-booking-page.component.spec.ts`

### Implementation for User Story 1

- [X] T030 [US1] Implement walk-in request validation and defaulting for booking type/source/customer type/payment option in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`
- [X] T031 [US1] Implement quote revalidation and payment status derivation for final submit in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`
- [ ] T032 [US1] Implement Dapper transaction for Confirm & Check-in orchestration in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T033 [US1] Implement shared booking header, room line, and checkout-exclusive daily rate persistence for walk-in submit in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T034 [US1] Implement customer/guest reuse-or-create, guest document insert, and booking guest mapping in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T035 [US1] Implement booking payment insert, receipt sequence handling, and paid/balance updates in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T036 [US1] Implement inventory update for stayed dates and booking number sequence locking in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T037 [US1] Implement room assignment insert/update with `CheckedIn` status in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T038 [US1] Implement room occupancy update to `Occupied` and room status history insert without changing housekeeping to `Occupied` in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T039 [US1] Implement booking status history insert and safe SQL exception/conflict mapping in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [X] T040 [US1] Implement `POST /api/v1/bookings/walk-in` response mapping and status codes in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T041 [US1] Implement Angular compact form submit flow, local usability validation, success dialog, and booking detail navigation in `frontend/src/app/features/walk-in-booking/walk-in-booking-page.component.ts`
- [X] T042 [US1] Implement Angular service normalization for walk-in submit payloads in `frontend/src/app/core/services/walk-in-booking.service.ts`

**Checkpoint**: User Story 1 is independently functional for the core walk-in Confirm & Check-in flow.

---

## Phase 4: User Story 2 - Check Availability and Pick a Physical Room (Priority: P1)

**Goal**: Staff checks stayed-date availability and selects only physically assignable room numbers for the chosen hotel, room type, and rate plan.

**Independent Test**: Call the walk-in availability endpoint and verify only active, vacant, clean/inspected, no-maintenance, available-for-booking rooms are returned, with checkout date excluded.

### Tests and Contracts for User Story 2

- [ ] T043 [P] [US2] Add backend availability validation tests for required date, hotel, room type, rate plan, and checkout-exclusive nights in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingAvailabilityTests.cs`
- [ ] T044 [P] [US2] Add room filter tests excluding dirty, occupied, inactive, unavailable, blocked, and under-maintenance rooms in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingAvailabilityTests.cs`
- [ ] T045 [P] [US2] Add concurrency conflict tests for room becoming unavailable between check availability and submit in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingConcurrencyTests.cs`
- [ ] T046 [P] [US2] Extend OpenAPI tests for `POST /api/v1/bookings/walk-in/check-availability` schemas and `409` response in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingOpenApiTests.cs`
- [ ] T047 [P] [US2] Add Angular availability, room dropdown, refresh rooms, and conflict message tests in `frontend/src/app/features/walk-in-booking/walk-in-booking-page.component.spec.ts`

### Implementation for User Story 2

- [X] T048 [US2] Implement walk-in availability request validation in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`
- [X] T049 [US2] Implement Dapper query for stayed-date room inventory and assignable physical room filtering in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T050 [US2] Implement final submit revalidation locks for `RoomInventories` and selected `Rooms` row in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [X] T051 [US2] Implement `POST /api/v1/bookings/walk-in/check-availability` endpoint mapping in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T052 [US2] Implement Angular Check Availability and Refresh Rooms interactions in `frontend/src/app/features/walk-in-booking/walk-in-booking-page.component.ts`
- [X] T053 [US2] Implement assignable room response models and display labels in `frontend/src/app/core/models/walk-in-booking.model.ts`

**Checkpoint**: User Story 2 is independently functional for physical room selection and stale-room conflict handling.

---

## Phase 5: User Story 3 - Search or Reuse Existing Guest (Priority: P2)

**Goal**: Staff searches by mobile/document number, reuses an existing non-blacklisted customer/guest, and still validates current ID proof and blacklist rules during submit.

**Independent Test**: Search by mobile/document number, select an existing guest, submit a walk-in, and verify existing customer/guest ids are reused with new booking guest/document mapping.

### Tests and Contracts for User Story 3

- [ ] T054 [P] [US3] Add guest search endpoint tests for mobile, document number, no result, and hotel/owner scoping in `tests/AtithiSuite.API.Tests/NewReservation/WalkInGuestSearchTests.cs`
- [ ] T055 [P] [US3] Add existing guest/customer reuse integration tests in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingGuestReuseTests.cs`
- [ ] T056 [P] [US3] Add blacklist and manager-override validation tests in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingGuestReuseTests.cs`
- [ ] T057 [P] [US3] Extend OpenAPI tests for `GET /api/v1/guests/search` response and errors in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingOpenApiTests.cs`
- [ ] T058 [P] [US3] Add Angular guest search, populate form, blacklist warning, and submit reuse tests in `frontend/src/app/features/walk-in-booking/walk-in-booking-page.component.spec.ts`

### Implementation for User Story 3

- [X] T059 [US3] Implement guest search orchestration and safe document-number matching in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`
- [X] T060 [US3] Implement Dapper guest/customer lookup by mobile and document number in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T061 [US3] Implement reuse mapping for existing `CustomerId` and `GuestId` during walk-in submit in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T062 [US3] Implement blacklist block or manager-override validation in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`
- [X] T063 [US3] Implement `GET /api/v1/guests/search` endpoint mapping or reuse existing guest-customer controller route in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T064 [US3] Implement Angular guest search controls and form population in `frontend/src/app/features/walk-in-booking/walk-in-booking-page.component.ts`
- [X] T065 [US3] Implement Angular service guest search normalization in `frontend/src/app/core/services/walk-in-booking.service.ts`

**Checkpoint**: User Story 3 is independently functional for returning guest reuse with backend-controlled identity and blacklist rules.

---

## Phase 6: User Story 4 - Save Walk-in as Reservation or Confirm Without Check-in (Priority: P2)

**Goal**: Staff uses the compact walk-in screen for secondary actions: Save as Reservation or Confirm Booking without marking a room occupied.

**Independent Test**: Submit the compact form with Save as Reservation and Confirm Booking actions and verify booking status, inventory behavior, room assignment behavior, and navigation are correct.

### Tests and Contracts for User Story 4

- [ ] T066 [P] [US4] Add backend action validation tests for SaveAsReservation, ConfirmBooking, ConfirmAndCheckIn, and Cancel behavior in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingActionTests.cs`
- [ ] T067 [P] [US4] Add integration tests proving Save as Reservation does not mark room occupied in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingActionTests.cs`
- [ ] T068 [P] [US4] Add integration tests proving Confirm Booking sets status `Confirmed` without check-in room occupancy changes in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingActionTests.cs`
- [ ] T069 [P] [US4] Extend OpenAPI tests for walk-in action enum and action-specific responses in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingOpenApiTests.cs`
- [ ] T070 [P] [US4] Add Angular button behavior tests for Save as Reservation, Confirm Booking, Confirm & Check-in, and Cancel in `frontend/src/app/features/walk-in-booking/walk-in-booking-page.component.spec.ts`

### Implementation for User Story 4

- [X] T071 [US4] Implement action-specific validation and status target mapping in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`
- [ ] T072 [US4] Implement Save as Reservation persistence path without room occupancy update in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [ ] T073 [US4] Implement Confirm Booking persistence path with confirmed status and no check-in side effects in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`
- [X] T074 [US4] Implement action-specific API response messages and status codes in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T075 [US4] Implement Angular secondary action buttons and cancel navigation in `frontend/src/app/features/walk-in-booking/walk-in-booking-page.component.ts`
- [X] T076 [US4] Implement Angular action payload normalization in `frontend/src/app/core/services/walk-in-booking.service.ts`

**Checkpoint**: User Story 4 is independently functional for non-check-in actions from the compact screen.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Operational readiness, documentation, compatibility, and final verification.

- [ ] T077 [P] Review mobile/API compatibility and update notes in `specs/019-walk-in-booking/contracts/walk-in-bookings.md`
- [ ] T078 [P] Update manual smoke and verification notes after implementation in `specs/019-walk-in-booking/quickstart.md`
- [ ] T079 [P] Add monitoring and rollback verification notes for walk-in confirm failures in `specs/019-walk-in-booking/quickstart.md`
- [X] T080 [P] Review route/menu naming consistency for Front Office navigation in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T081 [P] Review safe logging for document numbers, payment references, hotel id, actor id, room id, and correlation id in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`
- [X] T082 Review Swagger/OpenAPI output compatibility for walk-in endpoints in `tests/AtithiSuite.API.Tests/NewReservation/WalkInBookingOpenApiTests.cs`
- [X] T083 Run targeted backend tests with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "WalkInBooking|RoomAssignment|CheckIn"` using `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [ ] T084 Run full backend test suite with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore` using `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [ ] T085 Run Angular tests with `npm test -- --watch=false` from `frontend/package.json`
- [ ] T086 Run Angular build with `npm run build` from `frontend/package.json`
- [ ] T087 Perform manual smoke test from `specs/019-walk-in-booking/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 7)**: Depends on all desired stories being complete.

### User Story Dependencies

- **User Story 1 (P1)**: First MVP story after Foundation; creates and checks in a walk-in booking transactionally.
- **User Story 2 (P1)**: Can run after Foundation, but final submit locking should be coordinated with US1 repository transaction work.
- **User Story 3 (P2)**: Can run after Foundation; submit reuse mapping should be coordinated with US1 customer/guest persistence.
- **User Story 4 (P2)**: Depends on US1 submit action plumbing and shared transaction/status primitives.

### Within Each User Story

- Tests and OpenAPI checks should be written first and fail before implementation.
- DTOs and service contracts precede repository and controller consumption.
- Backend validation and transaction behavior precede Angular orchestration.
- Angular displays backend totals and conflicts; it does not own pricing, payment, availability, inventory, assignment, or booking status rules.
- Each checkpoint should pass before moving to lower-priority stories unless work is intentionally parallelized.

## Parallel Execution Examples

### US1

- T023 through T029 can run in parallel because they touch separate test or frontend spec files.
- T030 and T041 can proceed in parallel after foundational DTO/model files are stable.
- T032 through T039 must be coordinated because they edit `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`.

### US2

- T043 through T047 can run in parallel because backend availability tests, OpenAPI tests, and Angular tests are separate files.
- T048 and T052 can run in parallel after request/response models are stable.
- T049 and T050 must be coordinated because both edit `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`.

### US3

- T054 through T058 can run in parallel because they touch separate test files.
- T059, T060, and T064 can proceed in parallel once the guest search DTO shape is stable.
- T061 must be coordinated with US1 persistence work in `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`.

### US4

- T066 through T070 can run in parallel because action tests and Angular tests are separate.
- T071 and T075 can run in parallel after the action enum/model is stable.
- T072 and T073 must be coordinated because both edit `src/AtithiSuite.Infrastructure/Repositories/WalkInBookingRepository.cs`.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 for User Story 1.
3. Validate `POST /api/v1/bookings/walk-in` creates a checked-in walk-in booking atomically.
4. Demo the compact Angular flow from `/admin/front-office/walk-in` through booking detail redirect.

### Incremental Delivery

1. US1 proves the core one-click Confirm & Check-in flow, shared booking persistence, payment capture, assignment, room status, histories, and rollback.
2. US2 hardens availability, physical room filtering, and stale room conflict behavior.
3. US3 adds returning guest search/reuse and blacklist handling.
4. US4 adds secondary actions for Save as Reservation and Confirm Booking.
5. Polish validates contracts, tests, build, monitoring, rollback, and manual smoke.

## Task Summary

- Total tasks: 87
- Setup: 7
- Foundational: 15
- US1 Confirm and Check In a Walk-in Guest: 20
- US2 Check Availability and Pick a Physical Room: 11
- US3 Search or Reuse Existing Guest: 12
- US4 Save Walk-in as Reservation or Confirm Without Check-in: 11
- Polish: 11

## Notes

- All tasks use the required checklist format.
- `[P]` marks tasks that can run in parallel because they touch different files or independent test files.
- User story labels follow the story ids from [spec.md](./spec.md).
- Walk-in Booking must not introduce a separate booking model or table.
- Backend rules remain authoritative for pricing, payment, availability, inventory, room assignment, room status, and booking status.
