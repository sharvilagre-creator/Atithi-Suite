# Tasks: Booking Cancellation + No-show

**Input**: Design documents from `specs/021-booking-cancellation-no-show/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/booking-cancellation-no-show.md](./contracts/booking-cancellation-no-show.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite constitution. Backend unit/integration, transaction rollback, OpenAPI, authorization, Angular service, UI, validation, and error-handling tests are included.

**Organization**: Tasks are grouped by user story so cancellation and no-show can be built and tested independently after shared foundations are complete.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the lifecycle work area and verify existing booking, policy, inventory, and booking-operations reuse points.

- [X] T001 Review cancellation/no-show fields and policy references in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T002 [P] Review baseline schema fields in `database/AtithiSuite_V1 database entire schema_and_data.sql`
- [X] T003 [P] Review booking list/detail action extension points in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`
- [X] T004 [P] Review booking list preset/filter support in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`
- [X] T005 [P] Review existing booking operations DTO/service patterns in `src/AtithiSuite.Application/DTOs/Booking/BookingOperationsDtos.cs`
- [X] T006 [P] Review existing repository registration pattern in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T007 [P] Review seeded booking/payment/policy/inventory test data in `tests/AtithiSuite.API.Tests/TestSupport/NewReservationTestData.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared DTOs, schema support, repository interfaces, route shells, Angular service/model shells, and permissions required by cancellation and no-show stories.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T008 Add `BookingCancellations` schema, indexes, constraints, and defaults in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T009 Add `BookingNoShows` schema, indexes, constraints, and defaults in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T010 Mirror cancellation/no-show schema support in `database/AtithiSuite_V1 database entire schema_and_data.sql`
- [X] T011 Add booking lifecycle request/response/candidate DTOs in `src/AtithiSuite.Application/DTOs/Booking/BookingLifecycleDtos.cs`
- [X] T012 Add lifecycle repository command/result contracts in `src/AtithiSuite.Core/Interfaces/IBookingLifecycleRepository.cs`
- [X] T013 Add lifecycle service interface and validation shell in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`
- [X] T014 Register lifecycle service and repository in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T015 Add controller route shells for cancellation/no-show endpoints in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T016 Add Angular lifecycle models in `frontend/src/app/core/models/booking-lifecycle.model.ts`
- [X] T017 Add Angular lifecycle service shell in `frontend/src/app/core/services/booking-lifecycle.service.ts`
- [X] T018 Add cancel booking dialog shell in `frontend/src/app/features/booking-lifecycle/cancel-booking-dialog.component.ts`
- [X] T019 Add mark no-show dialog shell in `frontend/src/app/features/booking-lifecycle/mark-no-show-dialog.component.ts`
- [X] T020 Add No-show Pending page shell in `frontend/src/app/features/booking-lifecycle/no-show-pending-page.component.ts`
- [X] T021 Register No-show Pending route and cancelled/no-show route presets in `frontend/src/app/app.routes.ts`
- [X] T022 Add Front Office navigation entries in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [ ] T023 Add baseline OpenAPI tests for lifecycle endpoints in `tests/AtithiSuite.API.Tests/NewReservation/BookingLifecycleOpenApiTests.cs`
- [ ] T024 Add Angular lifecycle service contract tests in `frontend/src/app/core/services/booking-lifecycle.service.spec.ts`

**Checkpoint**: Foundation ready. User story phases can begin.

---

## Phase 3: User Story 1 - Preview Cancellation Charges (Priority: P1)

**Goal**: Staff previews cancellation policy, charge, refund due, balance to collect, and inventory release before cancellation.

**Independent Test**: Call cancellation quote for eligible and ineligible bookings and verify no database mutation occurs.

### Tests and Contracts for User Story 1

- [ ] T025 [P] [US1] Add backend cancellation quote validation tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingCancellationQuoteTests.cs`
- [ ] T026 [P] [US1] Add cancellation charge/refund/balance calculation tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingCancellationQuoteTests.cs`
- [ ] T027 [P] [US1] Add no-mutation quote tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingCancellationQuoteTests.cs`
- [ ] T028 [P] [US1] Extend OpenAPI tests for cancellation quote request/response/errors in `tests/AtithiSuite.API.Tests/NewReservation/BookingLifecycleOpenApiTests.cs`
- [ ] T029 [P] [US1] Add Angular cancel dialog preview tests in `frontend/src/app/features/booking-lifecycle/cancel-booking-dialog.component.spec.ts`

### Implementation for User Story 1

- [X] T030 [US1] Implement cancellation quote validation and allowed status rules in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`
- [X] T031 [US1] Implement cancellation policy selection and charge calculation in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`
- [X] T032 [US1] Implement Dapper read model for cancellation quote inputs in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T033 [US1] Implement `POST /api/v1/bookings/{bookingId}/cancellation-quote` mapping in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T034 [US1] Implement Angular cancel preview call and quote display in `frontend/src/app/features/booking-lifecycle/cancel-booking-dialog.component.ts`

**Checkpoint**: Cancellation quote is independently functional.

---

## Phase 4: User Story 2 - Cancel Booking Transactionally (Priority: P1)

**Goal**: Staff confirms cancellation and backend atomically updates status, inventory, financial fields, snapshot, and history.

**Independent Test**: Cancel a confirmed booking and verify all write-side rows commit together; forced failure rolls back all changes.

### Tests and Contracts for User Story 2

- [ ] T035 [P] [US2] Add cancel status transition tests for allowed/rejected statuses in `tests/AtithiSuite.API.Tests/NewReservation/BookingCancellationTransactionTests.cs`
- [ ] T036 [P] [US2] Add inventory release tests excluding checkout date in `tests/AtithiSuite.API.Tests/NewReservation/BookingCancellationTransactionTests.cs`
- [ ] T037 [P] [US2] Add refund due/payment status tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingCancellationTransactionTests.cs`
- [ ] T038 [P] [US2] Add rollback and RowVersion conflict tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingCancellationTransactionTests.cs`
- [ ] T039 [P] [US2] Add authorization tests for `booking.cancel` in `tests/AtithiSuite.API.Tests/NewReservation/BookingLifecycleAuthorizationTests.cs`
- [ ] T040 [P] [US2] Add Angular cancel confirm/success/error tests in `frontend/src/app/features/booking-lifecycle/cancel-booking-dialog.component.spec.ts`

### Implementation for User Story 2

- [X] T041 [US2] Implement cancel command validation, RowVersion decode, and final recalculation in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`
- [X] T042 [US2] Implement Dapper cancellation transaction with booking lock and status update in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T043 [US2] Implement checkout-exclusive inventory release with non-negative guard in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T044 [US2] Implement `BookingRoomLines` Cancelled update in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T045 [US2] Implement `BookingCancellations` snapshot insert in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T046 [US2] Implement `BookingStatusHistories` insert for cancellation in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T047 [US2] Implement `POST /api/v1/bookings/{bookingId}/cancel` mapping and status codes in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T048 [US2] Wire Cancel Booking action into booking detail header in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`
- [X] T049 [US2] Implement cancel confirm flow, toast, reload, and conflict handling in `frontend/src/app/features/booking-lifecycle/cancel-booking-dialog.component.ts`

**Checkpoint**: Booking cancellation is independently functional.

---

## Phase 5: User Story 3 - Review No-show Pending Bookings (Priority: P1)

**Goal**: Staff sees confirmed bookings expected on or before selected date that have not checked in.

**Independent Test**: Query candidates for a selected hotel/date and verify only eligible Confirmed bookings are returned.

### Tests and Contracts for User Story 3

- [ ] T050 [P] [US3] Add no-show candidate filter tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingNoShowCandidateTests.cs`
- [ ] T051 [P] [US3] Add hotel scope and date validation tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingNoShowCandidateTests.cs`
- [ ] T052 [P] [US3] Extend OpenAPI tests for candidates endpoint in `tests/AtithiSuite.API.Tests/NewReservation/BookingLifecycleOpenApiTests.cs`
- [ ] T053 [P] [US3] Add Angular No-show Pending page tests in `frontend/src/app/features/booking-lifecycle/no-show-pending-page.component.spec.ts`

### Implementation for User Story 3

- [X] T054 [US3] Implement no-show candidate query validation in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`
- [X] T055 [US3] Implement Dapper no-show candidate query in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T056 [US3] Implement `GET /api/v1/hotels/{hotelId}/bookings/no-show-candidates` mapping in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T057 [US3] Implement No-show Pending table, hotel/date filters, refresh, and row action in `frontend/src/app/features/booking-lifecycle/no-show-pending-page.component.ts`

**Checkpoint**: No-show Pending is independently functional.

---

## Phase 6: User Story 4 - Mark Booking as No-show Transactionally (Priority: P1)

**Goal**: Staff previews and confirms no-show; backend atomically updates status, inventory, financial fields, snapshot, and history.

**Independent Test**: Mark a confirmed past/today arrival no-show and verify all write-side rows commit together; forced failure rolls back all changes.

### Tests and Contracts for User Story 4

- [ ] T058 [P] [US4] Add no-show quote calculation tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingNoShowTransactionTests.cs`
- [ ] T059 [P] [US4] Add no-show date/status validation tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingNoShowTransactionTests.cs`
- [ ] T060 [P] [US4] Add no-show transaction inventory/snapshot/history tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingNoShowTransactionTests.cs`
- [ ] T061 [P] [US4] Add no-show rollback and RowVersion conflict tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingNoShowTransactionTests.cs`
- [ ] T062 [P] [US4] Add authorization tests for `booking.no-show` in `tests/AtithiSuite.API.Tests/NewReservation/BookingLifecycleAuthorizationTests.cs`
- [ ] T063 [P] [US4] Add Angular mark no-show dialog tests in `frontend/src/app/features/booking-lifecycle/mark-no-show-dialog.component.spec.ts`

### Implementation for User Story 4

- [X] T064 [US4] Implement no-show quote and command validation in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`
- [X] T065 [US4] Implement no-show policy selection and charge calculation in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`
- [X] T066 [US4] Implement Dapper no-show transaction with booking lock and status update in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T067 [US4] Implement no-show inventory release and non-negative guard in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T068 [US4] Implement `BookingRoomLines` NoShow update in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T069 [US4] Implement `BookingNoShows` snapshot insert in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T070 [US4] Implement `BookingStatusHistories` insert for no-show in `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`
- [X] T071 [US4] Implement no-show quote and mark no-show endpoint mappings in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T072 [US4] Wire Mark No-show action into booking detail and No-show Pending pages in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`
- [X] T073 [US4] Implement mark no-show preview/confirm/reload/conflict flow in `frontend/src/app/features/booking-lifecycle/mark-no-show-dialog.component.ts`

**Checkpoint**: No-show marking is independently functional.

---

## Phase 7: User Story 5 - Cancelled / No-show Filters and View Details (Priority: P2)

**Goal**: Staff can navigate to cancelled/no-show filtered lists and inspect lifecycle details.

**Independent Test**: Use navigation presets to load Cancelled and NoShow lists, then open detail and verify action visibility and history.

- [ ] T074 [P] [US5] Add route preset tests for Cancelled and NoShow filters in `frontend/src/app/features/booking-operations/booking-list-page.component.spec.ts`
- [ ] T075 [P] [US5] Add detail action visibility tests for Cancelled and NoShow bookings in `frontend/src/app/features/booking-operations/booking-detail-page.component.spec.ts`
- [ ] T076 [P] [US5] Extend booking detail response to include cancellation/no-show snapshot details in `src/AtithiSuite.Application/DTOs/Booking/BookingOperationsDtos.cs`
- [ ] T077 [US5] Load cancellation/no-show snapshot details in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [ ] T078 [US5] Render cancellation/no-show details in booking summary/status history area in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`
- [X] T079 [US5] Implement navigation presets for Cancelled Bookings and No-show Bookings in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

---

## Phase 8: Polish & Cross-Cutting Concerns

- [ ] T080 [P] Review mobile/API compatibility notes in `specs/021-booking-cancellation-no-show/contracts/booking-cancellation-no-show.md`
- [ ] T081 [P] Update manual smoke notes after implementation in `specs/021-booking-cancellation-no-show/quickstart.md`
- [ ] T082 [P] Review safe logging for reason/remarks, booking id, hotel id, actor id, and correlation id in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`
- [ ] T083 Verify OpenAPI output compatibility for lifecycle endpoints in `tests/AtithiSuite.API.Tests/NewReservation/BookingLifecycleOpenApiTests.cs`
- [ ] T084 Run targeted backend tests with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "BookingCancellation|BookingNoShow|BookingLifecycle"` using `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [ ] T085 Run full backend test suite with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore` using `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [ ] T086 Run Angular tests with `npm test -- --watch=false` from `frontend/package.json`
- [ ] T087 Run Angular build with `npm run build` from `frontend/package.json`
- [ ] T088 Perform manual smoke test from `specs/021-booking-cancellation-no-show/quickstart.md`

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 8)**: Depends on all desired user stories being complete.

### User Story Dependencies

- **US1 Preview Cancellation Charges (P1)**: First MVP story after Foundation; non-mutating and independently testable.
- **US2 Cancel Booking Transactionally (P1)**: Depends on US1 calculation rules and shared lifecycle foundation.
- **US3 Review No-show Pending Bookings (P1)**: Can start after Foundation and can run in parallel with US1/US2 because it is read-only.
- **US4 Mark Booking as No-show Transactionally (P1)**: Depends on shared policy/payment/inventory primitives from US1/US2; candidate UI from US3 is useful but not required for API tests.
- **US5 Cancelled / No-show Filters and View Details (P2)**: Depends on lifecycle status mutations and existing Booking List/View behavior.

### Within Each User Story

- Tests and OpenAPI checks should be written first and fail before implementation.
- DTOs and service contracts precede repository and controller consumption.
- Backend validation and transaction behavior precede Angular orchestration.
- Angular displays backend totals and conflicts; it does not own policy, charge, refund, balance, inventory, or status rules.
- Each checkpoint should pass before moving to lower-priority stories unless work is intentionally parallelized.

## Parallel Execution Examples

### US1

- T025 through T029 can run in parallel because they touch separate backend/OpenAPI/frontend spec files.
- T030 and T032 must be coordinated through the lifecycle service/repository contract.
- T033 and T034 can proceed after DTO response shapes are stable.

### US2

- T035 through T040 can run in parallel because backend transaction tests, authorization tests, and Angular tests are separate files.
- T042 through T046 must be coordinated because they all edit `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`.
- T048 and T049 can run after the cancel API contract and dialog model are stable.

### US3

- T050 through T053 can run in parallel because candidate tests, OpenAPI tests, and Angular page tests are separate files.
- T054, T055, and T057 can proceed in parallel after the candidate DTO shape is stable.

### US4

- T058 through T063 can run in parallel because no-show tests and Angular dialog tests are separate files.
- T066 through T070 must be coordinated because they all edit `src/AtithiSuite.Infrastructure/Repositories/BookingLifecycleRepository.cs`.
- T072 and T073 can proceed after no-show quote and mark endpoints are mapped.

### US5

- T074 through T076 can run in parallel because they touch list tests, detail tests, and backend DTOs.
- T077 and T078 should follow T076 because they depend on the snapshot detail response shape.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 Cancellation Quote.
3. Complete US2 Cancel Booking Transactionally.
4. Validate cancellation from Booking View through API, inventory release, snapshot, and status history.

### Incremental Delivery

1. Add US3 No-show Pending after the lifecycle foundation is stable.
2. Add US4 No-show Quote and Mark No-show.
3. Add US5 cancelled/no-show presets and detail snapshots.
4. Run targeted backend tests, Angular tests, build, and manual smoke from `specs/021-booking-cancellation-no-show/quickstart.md`.

### Suggested MVP Scope

- MVP should include US1 and US2 so the hotel can safely preview and commit normal booking cancellations.
- No-show work can follow immediately after cancellation because it reuses the same policy, inventory, payment-impact, and status-history primitives.

## Task Summary

- Total tasks: 88
- Setup: 7
- Foundational: 17
- US1 Cancellation Quote: 10
- US2 Cancel Booking: 15
- US3 No-show Pending: 8
- US4 Mark No-show: 16
- US5 Filters/Details: 6
- Polish: 9

## Independent Test Criteria

- **US1**: Cancellation quote returns policy, charge, refund due, balance to collect, inventory release flag, and leaves all tables unchanged.
- **US2**: Cancel booking updates `Bookings`, `BookingRoomLines`, `RoomInventories`, `BookingCancellations`, and `BookingStatusHistories` atomically.
- **US3**: No-show Pending returns only Confirmed, hotel-scoped, today-or-past arrivals that have not checked in.
- **US4**: Mark no-show updates `Bookings`, `BookingRoomLines`, `RoomInventories`, `BookingNoShows`, and `BookingStatusHistories` atomically.
- **US5**: Cancelled and NoShow navigation presets load filtered Booking List rows and detail pages hide repeat lifecycle actions.

## Format Validation

- All tasks use the required checklist format: `- [ ] T### [P?] [US?] Description with file path`.
- Setup, Foundational, and Polish tasks omit user-story labels.
- User-story phase tasks include `[US1]` through `[US5]`.
- `[P]` appears only where tasks touch separate files or can be safely parallelized.
