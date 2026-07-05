# Tasks: Remove RoomAvailability Legacy Calendar

**Input**: Design documents from `/specs/041-remove-roomavailability/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/room-inventory-authority.md](./contracts/room-inventory-authority.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite Constitution because this changes booking, availability, inventory, SQL persistence, API contracts, Angular clients, and migration behavior.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after the foundational migration/test scaffolding is in place.

## Phase 1: Setup (Shared Planning And Baseline)

**Purpose**: Confirm the active feature context and capture the current legacy surface before implementation.

- [X] T001 Review the RoomAvailability removal plan and scope in `specs/041-remove-roomavailability/plan.md`
- [X] T002 Review the replacement inventory and block contract in `specs/041-remove-roomavailability/contracts/room-inventory-authority.md`
- [X] T003 [P] Record the current `RoomAvailability` source-reference baseline in `specs/041-remove-roomavailability/quickstart.md`
- [X] T004 [P] Record the current affected SQL procedure list in `specs/041-remove-roomavailability/research.md`
- [X] T005 [P] Confirm `RoomInventories`, `BookingRoomAssignments`, and `RoomMaintenanceBlocks` invariants in `specs/041-remove-roomavailability/data-model.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Add migration and test guardrails that all user stories depend on.

**CRITICAL**: No user story implementation should begin until these guardrails exist.

- [X] T006 Create the non-destructive reconciliation/drop migration script shell in `src/AtithiSuite.Infrastructure/Persistence/Sql/RoomSetup/remove-roomavailability-migration.sql`
- [X] T007 [P] Add SQL script discovery coverage for `remove-roomavailability-migration.sql` in `tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSqlScriptTests.cs`
- [X] T008 [P] Add repository-wide live-source guard test for forbidden `RoomAvailability` references in `tests/AtithiSuite.API.Tests/ProductionReadiness/RoomAvailabilityRemovalTests.cs`
- [X] T009 [P] Add migration dry-run contract tests for legacy row classification in `tests/AtithiSuite.API.Tests/RoomSetup/RoomAvailabilityMigrationTests.cs`
- [X] T010 Add reconciliation result shape and unresolved-row stop checks to `src/AtithiSuite.Infrastructure/Persistence/Sql/RoomSetup/remove-roomavailability-migration.sql`
- [X] T011 Add migration audit-output verification to `tests/AtithiSuite.API.Tests/RoomSetup/RoomAvailabilityMigrationTests.cs`
- [X] T012 [P] Add shared test seed helpers for room inventory stayed-date rows in `tests/AtithiSuite.API.Tests/TestSupport/RoomInventoryTestData.cs`
- [X] T013 [P] Add shared test seed helpers for maintenance block migration rows in `tests/AtithiSuite.API.Tests/TestSupport/RoomBlockTestData.cs`

**Checkpoint**: Migration dry run and forbidden-reference guardrails are ready.

---

## Phase 3: User Story 1 - Inventory Remains Authoritative (Priority: P1)

**Goal**: Reservation, public booking, OTA/rate inventory, and owner reporting flows use `RoomInventories` as the only sellable date-wise availability source.

**Independent Test**: Run availability search, booking confirmation, cancellation/no-show/expiry/payment-failure release, and daily occupancy tests against seeded `RoomInventories` without any `RoomAvailability` table or rows.

### Tests And Contracts For User Story 1

- [X] T014 [P] [US1] Add availability search SQL guard assertions for `RoomInventories` and absence of `RoomAvailability` in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchEndpointsTests.cs`
- [X] T015 [P] [US1] Add public customer API SQL guard assertions for `RoomInventories` and absence of `RoomAvailability` in `tests/AtithiSuite.API.Tests/Customer/CustomerWebsiteMobileSqlTests.cs`
- [X] T016 [P] [US1] Add booking confirmation inventory increment tests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationConcurrencyTests.cs`
- [X] T017 [P] [US1] Add booking cancel/no-show inventory release tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingCancellationInventoryTests.cs`
- [X] T018 [P] [US1] Add pending booking expiry inventory release tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingExpiryInventoryTests.cs`
- [X] T019 [P] [US1] Add payment failure inventory release tests in `tests/AtithiSuite.API.Tests/PaymentGateway/BookingPaymentHoldExpiryJobTests.cs`
- [X] T020 [P] [US1] Add owner dashboard occupancy tests based on `RoomInventories` in `tests/AtithiSuite.API.Tests/Reports/OwnerDashboardInventoryTests.cs`
- [X] T021 [P] [US1] Add room create future inventory capacity tests in `tests/AtithiSuite.API.Tests/RoomSetup/RoomMasterCreateEndpointsTests.cs`
- [X] T022 [P] [US1] Add room deactivate/delete future inventory capacity tests in `tests/AtithiSuite.API.Tests/RoomSetup/RoomStatusInventoryEndpointsTests.cs`

### Implementation For User Story 1

- [X] T023 [US1] Replace old hotel search `RoomAvailability` filter with `RoomInventories` availability logic in `src/AtithiSuite.Infrastructure/Persistence/Sql/PropertySetup/property-setup-stored-procedures.sql`
- [X] T024 [US1] Replace booking status release `RoomAvailability` updates with `RoomInventories.BookedRooms` release logic in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/booking-stored-procedures.sql`
- [X] T025 [US1] Replace pending booking expiry `RoomAvailability` updates with `RoomInventories.BookedRooms` release logic in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/booking-stored-procedures.sql`
- [X] T026 [US1] Replace payment failure `RoomAvailability` updates with `RoomInventories.BookedRooms` release logic in `src/AtithiSuite.Infrastructure/Persistence/Sql/Payments/payment-persistence-stored-procedures.sql`
- [X] T027 [US1] Replace owner dashboard occupancy join to `RoomAvailability` with `RoomInventories` aggregation in `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
- [X] T028 [US1] Remove `sp_RoomSetup_RoomAvailability_Generate` from `src/AtithiSuite.Infrastructure/Persistence/Sql/RoomSetup/room-setup-stored-procedures.sql`
- [X] T029 [US1] Remove `sp_RoomSetup_RoomAvailability_SetBooked` from `src/AtithiSuite.Infrastructure/Persistence/Sql/RoomSetup/room-setup-stored-procedures.sql`
- [X] T030 [US1] Route room creation capacity updates through future `RoomInventories` adjustment in `src/AtithiSuite.Infrastructure/Persistence/Sql/RoomSetup/room-setup-dapper-stored-procedures.sql`
- [X] T031 [US1] Replace `GenerateAvailabilityAsync` persistence calls with inventory-adjustment persistence in `src/AtithiSuite.Infrastructure/Repositories/RoomRepository.cs`
- [X] T032 [US1] Remove `GenerateAvailabilityAsync` from `IRoomRepository` in `src/AtithiSuite.Core/Interfaces/IRoomRepository.cs`
- [X] T033 [US1] Remove the 365-day legacy generation call from `CreateRoomAsync` in `src/AtithiSuite.Application/Services/RoomService.cs`
- [X] T034 [US1] Ensure inventory mutations keep audit logging for room inventory changes in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [X] T035 [US1] Update production concurrency/readiness SQL assertions for `RoomInventories` only in `tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessConcurrencyTests.cs`
- [X] T036 [US1] Update SQL convention tests to reject `RoomAvailability` in live scripts in `tests/AtithiSuite.API.Tests/Persistence/SqlScriptConventionTests.cs`

**Checkpoint**: User Story 1 is independently testable with all sellable availability paths using `RoomInventories`.

---

## Phase 4: User Story 2 - Physical Room Planning Uses Assignment And Blocks (Priority: P2)

**Goal**: Front desk and housekeeping screens rely on physical room assignments and maintenance blocks instead of a per-room `RoomAvailability` calendar.

**Independent Test**: Create room assignments, check in, create/release maintenance blocks, and verify physical-room views use `BookingRoomAssignments`, `RoomMaintenanceBlocks`, and room status fields while `RoomInventories.BlockedRooms` reflects active sellable blocks.

### Tests And Contracts For User Story 2

- [X] T037 [P] [US2] Add check-in tests proving no `RoomAvailability` update occurs in `tests/AtithiSuite.API.Tests/NewReservation/CheckInInventoryAssignmentTests.cs`
- [X] T038 [P] [US2] Add room assignment report tests proving `BookingRoomAssignments` remains the source in `tests/AtithiSuite.API.Tests/RoomSetup/RoomHistoryReportEndpointsTests.cs`
- [X] T039 [P] [US2] Add room block create/release inventory impact tests in `tests/AtithiSuite.API.Tests/Housekeeping/RoomBlockInventoryTests.cs`
- [X] T040 [P] [US2] Add room block API contract assertions for `/api/v1/rooms/{roomId}/blocks` in `tests/AtithiSuite.API.Tests/Housekeeping/HousekeepingOpenApiTests.cs`
- [X] T041 [P] [US2] Add Angular room block service tests for create/release/cancel flows in `frontend/src/app/core/services/housekeeping-maintenance.service.spec.ts`

### Implementation For User Story 2

- [X] T042 [US2] Remove `MarkLegacyRoomAvailabilityBookedAsync` caller from check-in transaction flow in `src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs`
- [X] T043 [US2] Remove `MarkLegacyRoomAvailabilityBookedAsync` implementation from `src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs`
- [X] T044 [US2] Verify check-in assignment writes remain transactional with `BookingRoomAssignments` in `src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs`
- [X] T045 [US2] Verify room block create logic increments `RoomInventories.BlockedRooms` with checkout-exclusive dates in `src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs`
- [X] T046 [US2] Verify room block release/cancel logic decrements `RoomInventories.BlockedRooms` safely in `src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs`
- [X] T047 [US2] Ensure room block service audit events include room inventory impact context in `src/AtithiSuite.Application/Services/RoomBlockService.cs`
- [X] T048 [US2] Ensure room block OpenAPI metadata includes authorization and error responses in `src/AtithiSuite.API/Controllers/RoomBlocksController.cs`
- [X] T049 [US2] Update booking planner physical block documentation to reference `RoomMaintenanceBlocks` only in `src/AtithiSuite.Application/DTOs/Booking/BookingPlannerDtos.cs`
- [X] T050 [US2] Update Angular physical block consumers to use housekeeping maintenance service methods in `frontend/src/app/core/services/housekeeping-maintenance.service.ts`

**Checkpoint**: User Story 2 is independently testable with physical room assignment and block workflows free of legacy calendar writes.

---

## Phase 5: User Story 3 - Legacy API And UI Paths Are Removed Or Replaced (Priority: P3)

**Goal**: Backend contracts, Angular services/components, test fakes, and SQL scripts no longer expose or reference `RoomAvailability`.

**Independent Test**: Build backend and frontend, run SQL convention tests, and run affected API/Angular tests with a text search proving no live source or test assertion references `RoomAvailability` except historical specs or migration notes.

### Tests And Contracts For User Story 3

- [X] T051 [P] [US3] Add OpenAPI removal assertion for `PUT /api/rooms/{roomId}/availability` in `tests/AtithiSuite.API.Tests/RoomSetup/RoomSetupOpenApiTests.cs`
- [X] T052 [P] [US3] Add backend compile guard for removed `RoomAvailability` entity in `tests/AtithiSuite.API.Tests/ProductionReadiness/RoomAvailabilityRemovalTests.cs`
- [X] T053 [P] [US3] Add test data store removal assertion for `RoomAvailability` in `tests/AtithiSuite.API.Tests/TestSupport/TestDataStoreTests.cs`
- [X] T054 [P] [US3] Add Angular model/service removal tests in `frontend/src/app/core/models/room.model.spec.ts`
- [X] T055 [P] [US3] Add Angular owner service replacement tests in `frontend/src/app/core/services/owner.service.spec.ts`
- [X] T056 [P] [US3] Add Angular availability calendar removal or replacement tests in `frontend/src/app/shared/components/availability-calendar/availability-calendar.component.spec.ts`

### Implementation For User Story 3

- [X] T057 [US3] Delete legacy `RoomAvailability` entity from `src/AtithiSuite.Core/Entities/RoomAvailability.cs`
- [X] T058 [US3] Remove `Room.Availability` navigation from `src/AtithiSuite.Core/Entities/Room.cs`
- [X] T059 [US3] Remove `BlockDatesAsync` and `UnblockDatesAsync` from `IRoomRepository` in `src/AtithiSuite.Core/Interfaces/IRoomRepository.cs`
- [X] T060 [US3] Remove `BlockDatesAsync`, `UnblockDatesAsync`, and `SetAvailabilityAsync` from `src/AtithiSuite.Infrastructure/Repositories/RoomRepository.cs`
- [X] T061 [US3] Remove `BlockDatesAsync` from `IRoomService` and `RoomService` in `src/AtithiSuite.Application/Services/RoomService.cs`
- [X] T062 [US3] Remove `PUT /api/rooms/{roomId}/availability` from `src/AtithiSuite.API/Controllers/RoomsController.cs`
- [X] T063 [US3] Remove legacy `RoomAvailabilityDto` and `BlockDatesRequest` DTOs from `src/AtithiSuite.Application/DTOs/Room/RoomDto.cs`
- [X] T064 [US3] Remove `RoomAvailability` and legacy `BlockDatesRequest` models from `frontend/src/app/core/models/room.model.ts`
- [X] T065 [US3] Remove `HotelService.getRoomAvailability` from `frontend/src/app/core/services/hotel.service.ts`
- [X] T066 [US3] Remove or reroute `OwnerService.blockDates` to room block APIs in `frontend/src/app/core/services/owner.service.ts`
- [X] T067 [US3] Remove or refactor legacy room-level `AvailabilityCalendarComponent` in `frontend/src/app/shared/components/availability-calendar/availability-calendar.component.ts`
- [X] T068 [US3] Update any Angular imports of `AvailabilityCalendarComponent` in `frontend/src/app/`
- [X] T069 [US3] Remove `RoomAvailability` from `TestDataStore` in `tests/AtithiSuite.API.Tests/TestSupport/TestDataStore.cs`
- [X] T070 [US3] Remove fake repository methods for `GenerateAvailabilityAsync`, `BlockDatesAsync`, and `UnblockDatesAsync` in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchBookingHandoffTests.cs`
- [X] T071 [US3] Update OpenAPI generated contract expectations after endpoint removal in `tests/AtithiSuite.API.Tests/RoomSetup/RoomSetupOpenApiTests.cs`
- [X] T072 [US3] Update frontend build references after model/service removal in `frontend/src/app/core/services/hotel.service.ts`

**Checkpoint**: User Story 3 is independently testable with live code free of legacy API/UI/test references.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Final verification, migration readiness, and operational documentation.

- [X] T073 [P] Update implementation notes and rollback details in `specs/041-remove-roomavailability/quickstart.md`
- [X] T074 [P] Update API removal notes in `specs/041-remove-roomavailability/contracts/room-inventory-authority.md`
- [X] T075 [P] Update historical migration assumptions in `specs/041-remove-roomavailability/research.md`
- [X] T076 Run backend test command from quickstart and record result in `specs/041-remove-roomavailability/quickstart.md`
- [X] T077 Run Angular test/build command from quickstart and record result in `specs/041-remove-roomavailability/quickstart.md`
- [X] T078 Run final `rg -n "RoomAvailability" src frontend tests database` guard and record allowed migration-only references in `specs/041-remove-roomavailability/quickstart.md`
- [X] T079 Verify final SQL migration order and rollback instructions in `src/AtithiSuite.Infrastructure/Persistence/Sql/RoomSetup/remove-roomavailability-migration.sql`
- [X] T080 Verify CI-relevant production readiness tests include the removal guard in `tests/AtithiSuite.API.Tests/ProductionReadiness/RoomAvailabilityRemovalTests.cs`
- [X] T081 Review mobile compatibility impact of the removed API in `specs/041-remove-roomavailability/contracts/room-inventory-authority.md`
- [X] T082 Final review of generated task completion and unresolved risks in `specs/041-remove-roomavailability/tasks.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup and blocks user story implementation.
- **US1 Inventory Authority (Phase 3)**: Depends on Foundational. This is the MVP.
- **US2 Physical Room Planning (Phase 4)**: Depends on Foundational and can run after or beside US1 if SQL inventory mutation conflicts are coordinated.
- **US3 Legacy API/UI Removal (Phase 5)**: Depends on Foundational; should land after US1/US2 replacement behavior exists to avoid broken callers.
- **Polish (Phase 6)**: Depends on selected user stories being complete.

### User Story Dependencies

- **US1 (P1)**: Can start after Foundational and should be completed first.
- **US2 (P2)**: Can start after Foundational; safest after room block inventory tests from US1 are green.
- **US3 (P3)**: Can start after Foundational but endpoint/model deletion should wait until replacements from US1 and US2 compile.

### Parallel Opportunities

- T003, T004, and T005 can run in parallel.
- T007, T008, T009, T012, and T013 can run in parallel after T006.
- US1 test tasks T014 through T022 can run in parallel because they touch different test files.
- US2 test tasks T037 through T041 can run in parallel because they touch different test/API/frontend files.
- US3 test tasks T051 through T056 can run in parallel because they touch different guard and Angular test files.
- Documentation polish tasks T073 through T075 can run in parallel.

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 setup.
2. Complete Phase 2 migration/test guardrails.
3. Complete Phase 3 so all sellable availability paths use `RoomInventories`.
4. Run the US1 independent tests and the final live-reference guard.
5. Stop before deleting UI/API compatibility if a staged rollout is required.

### Incremental Delivery

1. US1: make sellable availability authoritative through `RoomInventories`.
2. US2: ensure physical room assignments and maintenance blocks cover staff workflows.
3. US3: delete legacy API/UI/domain/test references once replacement paths are stable.
4. Polish: run migration dry run, backend tests, Angular tests/build, OpenAPI checks, and final repository search.

### Cutover Guidance

- Do not drop `RoomAvailability` until reconciliation returns zero unresolved rows.
- Prefer a deploy where application code stops using `RoomAvailability` before the final destructive table drop.
- Keep rollback focused on migration reports and `RoomInventories`/`RoomMaintenanceBlocks`; do not reintroduce dual writable availability sources.
