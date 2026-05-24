# Tasks: Booking List and Booking View/Edit

**Input**: Design documents from `specs/020-booking-list-view-edit/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/booking-list-view-edit.md](./contracts/booking-list-view-edit.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite constitution and this feature plan. Backend unit/integration, OpenAPI, authorization, hotel-scope, validation, concurrency, Angular service, UI, validation, and error-handling tests are included.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after shared foundations are complete.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the Booking Operations work area, confirm current placeholders, and keep the planning artifacts aligned before implementation.

- [X] T001 Review the Booking List/View/Edit implementation plan in `specs/020-booking-list-view-edit/plan.md`
- [X] T002 [P] Review the API contract and response shapes in `specs/020-booking-list-view-edit/contracts/booking-list-view-edit.md`
- [X] T003 [P] Review the Booking Operations data model and status/edit rules in `specs/020-booking-list-view-edit/data-model.md`
- [X] T004 [P] Verify the current placeholder routes for Booking List and Booking View in `frontend/src/app/app.routes.ts`
- [X] T005 [P] Verify Front Office > Booking List menu ownership and route naming in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T006 [P] Verify existing v1 booking controller patterns for route, auth, response, and error handling in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T007 [P] Verify existing booking service and repository registration patterns in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T008 [P] Verify existing booking SQL columns and read-side index coverage in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T009 [P] Verify database baseline script has equivalent booking tables and indexes in `database/AtithiSuite_V1 database entire schema_and_data.sql`
- [X] T010 [P] Verify seeded bookings, customers, guests, room lines, payments, and status history support list/detail tests in `tests/AtithiSuite.API.Tests/TestSupport/NewReservationTestData.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared DTOs, repository/service contracts, route shells, Angular models/services, route ownership, and index support required by all Booking Operations stories.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T011 Add Booking Operations list, summary, detail, edit, permission, and modification quote DTOs in `src/AtithiSuite.Application/DTOs/Booking/BookingOperationsDtos.cs`
- [X] T012 Add booking operations repository query and command contracts in `src/AtithiSuite.Core/Interfaces/IBookingOperationsRepository.cs`
- [X] T013 Add booking operations service interface, validation shell, and exception types in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [X] T014 Add Dapper booking operations repository shell in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T015 Register booking operations service and repository dependencies in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T016 Add Booking Operations route shells for list, detail, basic edit, customer edit, guest edit, and modification quote in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T017 Add TypeScript Booking Operations enums, list, detail, edit, permission, and quote models in `frontend/src/app/core/models/booking-operations.model.ts`
- [X] T018 Add Angular Booking Operations service shell for list, detail, edit, and modification quote endpoints in `frontend/src/app/core/services/booking-operations.service.ts`
- [ ] T019 Add Angular service contract tests for Booking Operations endpoint URLs, params, and payload normalization in `frontend/src/app/core/services/booking-operations.service.spec.ts`
- [X] T020 Add standalone Booking List component shell in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`
- [X] T021 Add standalone Booking Detail component shell in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`
- [X] T022 Add standalone Booking Edit component shell in `frontend/src/app/features/booking-operations/booking-edit-page.component.ts`
- [X] T023 Replace placeholder Booking List/View routes and add Edit route ownership in `frontend/src/app/app.routes.ts`
- [X] T024 Update Front Office > Booking List route from placeholder to `/admin/front-office/bookings` in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T025 Add or verify booking list indexes in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T026 Mirror booking list index support in `database/AtithiSuite_V1 database entire schema_and_data.sql`
- [ ] T027 Add shared backend validation tests for date range, page size, sort allowlist, RowVersion, status edit rules, and primary guest rules in `tests/AtithiSuite.API.Tests/NewReservation/BookingOperationsValidationTests.cs`
- [ ] T028 Add baseline OpenAPI tests for Booking Operations list, detail, edit, auth, validation, conflict, and forbidden responses in `tests/AtithiSuite.API.Tests/NewReservation/BookingOperationsOpenApiTests.cs`
- [ ] T029 Add route/menu tests for Booking Operations navigation in `frontend/src/app/app.spec.ts`
- [ ] T030 Add Booking Operations component smoke test shells in `frontend/src/app/features/booking-operations/booking-list-page.component.spec.ts`

**Checkpoint**: Foundation ready. User story phases can begin.

---

## Phase 3: User Story 1 - Search and Filter Bookings (Priority: P1)

**Goal**: Admin/front desk users can search, filter, sort, paginate, and summarize operational bookings from Front Office -> Booking List.

**Independent Test**: Seed bookings across dates/status/source/payment state, call `GET /api/v1/hotels/{hotelId}/bookings`, and use the Angular list page to verify rows and summary totals match the same filters.

### Tests and Contracts for User Story 1

- [ ] T031 [P] [US1] Add backend list validation tests for required hotel, date type, date range, max one-year range, page size, and sort allowlist in `tests/AtithiSuite.API.Tests/NewReservation/BookingListEndpointsTests.cs`
- [ ] T032 [P] [US1] Add backend date-type tests for CheckIn, Checkout, Created, Stay, Cancelled, and NoShow filters in `tests/AtithiSuite.API.Tests/NewReservation/BookingListEndpointsTests.cs`
- [ ] T033 [P] [US1] Add backend quick-filter expectation tests for today, tomorrow, this week, this month, arrivals, departures, in-house, unpaid, hold, pending payment, cancelled, and no-show in `tests/AtithiSuite.API.Tests/NewReservation/BookingListEndpointsTests.cs`
- [ ] T034 [P] [US1] Add backend search tests for booking number, guest name, mobile, customer mobile, and email in `tests/AtithiSuite.API.Tests/NewReservation/BookingListEndpointsTests.cs`
- [ ] T035 [P] [US1] Add backend summary-card tests proving totals use the filtered dataset excluding pagination only in `tests/AtithiSuite.API.Tests/NewReservation/BookingListEndpointsTests.cs`
- [ ] T036 [P] [US1] Add backend pagination and sorting tests for booking number, check-in date, payment status, booking status, and created date in `tests/AtithiSuite.API.Tests/NewReservation/BookingListEndpointsTests.cs`
- [ ] T037 [P] [US1] Add authorization and hotel-scope tests for `booking.list` in `tests/AtithiSuite.API.Tests/NewReservation/BookingListAuthorizationTests.cs`
- [ ] T038 [P] [US1] Extend OpenAPI tests for `GET /api/v1/hotels/{hotelId}/bookings` schemas and errors in `tests/AtithiSuite.API.Tests/NewReservation/BookingOperationsOpenApiTests.cs`
- [ ] T039 [P] [US1] Add Angular service tests for list query parameter serialization and response typing in `frontend/src/app/core/services/booking-operations.service.spec.ts`
- [ ] T040 [P] [US1] Add Angular list page tests for filters, quick filters, reset, pagination, sorting, loading, empty, and error states in `frontend/src/app/features/booking-operations/booking-list-page.component.spec.ts`

### Implementation for User Story 1

- [X] T041 [US1] Implement list query DTO validation and defaults in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [X] T042 [US1] Implement booking status, payment status, date type, and sort allowlist normalization in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [X] T043 [US1] Implement Dapper filtered list CTE/query with CheckIn, Checkout, Created, Stay, Cancelled, and NoShow date logic in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T044 [US1] Implement text search joins for booking number, guest name, mobile, customer mobile, and email in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T045 [US1] Implement paid, balance, room summary, room type summary, guest counts, and row version projection in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T046 [US1] Implement filtered summary aggregation for total bookings, statuses, payment counts, revenue, paid, and balance in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T047 [US1] Implement `GET /api/v1/hotels/{hotelId}/bookings` controller mapping and status codes in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T048 [US1] Implement Angular list service method with typed query params in `frontend/src/app/core/services/booking-operations.service.ts`
- [X] T049 [US1] Implement Booking List filter form, quick filters, search/reset, and default date behavior in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`
- [X] T050 [US1] Implement Booking List summary cards and status/payment badges with readable text in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`
- [X] T051 [US1] Implement Booking List grid columns, clickable booking number, pagination, sorting, loading, empty, and error states in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`
- [X] T052 [US1] Finalize Booking List route/menu active matching in `frontend/src/app/app.routes.ts`

**Checkpoint**: User Story 1 is independently functional for operational booking search and summary.

---

## Phase 4: User Story 2 - Review Booking Details (Priority: P1)

**Goal**: Admin/front desk users can open one booking and review all MVP detail tabs from one initial API response.

**Independent Test**: Open a seeded booking with rooms, daily rates, customer, guests, payments, notes, documents, and status history and verify the header and tabs render from `GET /api/v1/bookings/{bookingId}`.

### Tests and Contracts for User Story 2

- [ ] T053 [P] [US2] Add backend detail tests for header summary, totals, statuses, primary guest, hotel, dates, and permissions in `tests/AtithiSuite.API.Tests/NewReservation/BookingDetailEndpointsTests.cs`
- [ ] T054 [P] [US2] Add backend detail tests for room lines and daily rate snapshots in `tests/AtithiSuite.API.Tests/NewReservation/BookingDetailEndpointsTests.cs`
- [ ] T055 [P] [US2] Add backend detail tests for customer, guests, payments, documents, notes, and status history sections in `tests/AtithiSuite.API.Tests/NewReservation/BookingDetailEndpointsTests.cs`
- [ ] T056 [P] [US2] Add backend not found, deleted booking, hotel-scope, and `booking.view` authorization tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingDetailAuthorizationTests.cs`
- [ ] T057 [P] [US2] Extend OpenAPI tests for `GET /api/v1/bookings/{bookingId}` response and errors in `tests/AtithiSuite.API.Tests/NewReservation/BookingOperationsOpenApiTests.cs`
- [ ] T058 [P] [US2] Add Angular service tests for detail endpoint and response typing in `frontend/src/app/core/services/booking-operations.service.spec.ts`
- [ ] T059 [P] [US2] Add Angular detail page tests for header, tabs, readonly states, loading, not found, forbidden, and error states in `frontend/src/app/features/booking-operations/booking-detail-page.component.spec.ts`

### Implementation for User Story 2

- [X] T060 [US2] Implement detail request validation, hotel-scope guard, and permission derivation in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [X] T061 [US2] Implement Dapper booking header, customer, primary guest, notes, totals, and permission projection in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T062 [US2] Implement Dapper room lines and daily rate retrieval in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T063 [US2] Implement Dapper guest, document, payment, and status history retrieval in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T064 [US2] Implement `GET /api/v1/bookings/{bookingId}` controller mapping and status codes in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T065 [US2] Implement Angular detail service method in `frontend/src/app/core/services/booking-operations.service.ts`
- [X] T066 [US2] Implement Booking Detail header, actions, status/payment badges, and back/edit navigation in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`
- [X] T067 [US2] Implement Summary, Stay & Rooms, Customer, Guests, Price Breakdown, Payments, Documents, Notes & Requests, and Status History tabs in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`
- [ ] T068 [US2] Wire successful New Reservation and Walk-in booking redirects to the functional detail route if needed in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [X] T069 [US2] Verify Walk-in success response view URL remains compatible with the detail route in `src/AtithiSuite.Application/Services/WalkInBookingService.cs`

**Checkpoint**: User Story 2 is independently functional for full readonly booking detail.

---

## Phase 5: User Story 3 - Quick View and Row Actions (Priority: P2)

**Goal**: Front desk users can inspect booking essentials from the list and choose safe current actions without leaving the page.

**Independent Test**: Open quick view from a booking row and verify the drawer presents the operational summary and only View/Edit enabled for MVP.

### Tests and Contracts for User Story 3

- [ ] T070 [P] [US3] Add Angular quick-view tests for row click, drawer open/close, summary fields, and loading state in `frontend/src/app/features/booking-operations/booking-list-page.component.spec.ts`
- [ ] T071 [P] [US3] Add Angular row action menu tests for enabled View/Edit and disabled or hidden future actions in `frontend/src/app/features/booking-operations/booking-list-page.component.spec.ts`
- [ ] T072 [P] [US3] Add Angular navigation tests for booking number, View, and Edit actions in `frontend/src/app/features/booking-operations/booking-list-page.component.spec.ts`
- [ ] T073 [P] [US3] Add backend list row projection tests for quick-view fields used by the drawer in `tests/AtithiSuite.API.Tests/NewReservation/BookingListEndpointsTests.cs`

### Implementation for User Story 3

- [X] T074 [US3] Extend list row response mapping with quick-view fields in `src/AtithiSuite.Application/DTOs/Booking/BookingOperationsDtos.cs`
- [X] T075 [US3] Ensure quick-view fields are projected from the list query without extra row API calls in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T076 [US3] Implement quick-view drawer state, row click, close, and keyboard escape behavior in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`
- [X] T077 [US3] Implement row action menu with View/Edit enabled and future actions hidden or disabled in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`
- [X] T078 [US3] Implement quick-view View Full Booking and Edit Booking navigation in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`

**Checkpoint**: User Story 3 is independently functional for list-side inspection and safe row actions.

---

## Phase 6: User Story 4 - Basic Safe Edit (Priority: P2)

**Goal**: Admin/front desk users can edit only low-risk booking, customer, and guest fields according to booking status, with backend validation and RowVersion conflict protection.

**Independent Test**: Open an editable booking, update allowed fields, save, and verify disallowed financial/date/room/rate fields cannot mutate while stale RowVersion and invalid guest state return conflicts or validation errors.

### Tests and Contracts for User Story 4

- [ ] T079 [P] [US4] Add backend basic edit tests for notes, special request, expected arrival time, source reference, status allowlist, and readonly statuses in `tests/AtithiSuite.API.Tests/NewReservation/BookingEditEndpointsTests.cs`
- [ ] T080 [P] [US4] Add backend customer edit tests for contact, billing, customer type, corporate/travel agent requirements, duplicate source reference, and blacklist behavior in `tests/AtithiSuite.API.Tests/NewReservation/BookingEditEndpointsTests.cs`
- [ ] T081 [P] [US4] Add backend guest edit tests for add, edit, remove, primary guest change, one primary rule, primary adult rule, identity verified, and blacklist behavior in `tests/AtithiSuite.API.Tests/NewReservation/BookingEditEndpointsTests.cs`
- [ ] T082 [P] [US4] Add backend RowVersion conflict tests for booking, customer, and guest edits in `tests/AtithiSuite.API.Tests/NewReservation/BookingEditConcurrencyTests.cs`
- [ ] T083 [P] [US4] Add backend tests proving basic edit cannot mutate financial totals, dates, room type, room count, or rate plan in `tests/AtithiSuite.API.Tests/NewReservation/BookingEditEndpointsTests.cs`
- [ ] T084 [P] [US4] Extend OpenAPI tests for basic, customer, and guest edit endpoints with validation, conflict, forbidden, and not found responses in `tests/AtithiSuite.API.Tests/NewReservation/BookingOperationsOpenApiTests.cs`
- [ ] T085 [P] [US4] Add Angular service tests for basic, customer, and guest edit payloads and conflict handling in `frontend/src/app/core/services/booking-operations.service.spec.ts`
- [ ] T086 [P] [US4] Add Angular edit page tests for status-based disabled fields, save flows, validation messages, stale RowVersion conflict, and readonly booking states in `frontend/src/app/features/booking-operations/booking-edit-page.component.spec.ts`

### Implementation for User Story 4

- [X] T087 [US4] Implement status-based edit permission matrix in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [ ] T088 [US4] Implement basic booking edit validation, RowVersion check, duplicate source reference check, and audit/history intent in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [ ] T089 [US4] Implement customer edit validation for customer type, corporate/travel agent requirements, duplicate source reference, and blacklist rules in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [ ] T090 [US4] Implement guest edit validation for active primary adult guest, one primary guest, removal rules, identity verification, and blacklist rules in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [X] T091 [US4] Implement Dapper basic booking update with RowVersion conflict handling and actor/timestamp fields in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [ ] T092 [US4] Implement Dapper customer update with RowVersion conflict handling in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [ ] T093 [US4] Implement Dapper guest and booking guest update transaction with primary guest validation persistence in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [X] T094 [US4] Implement controller mappings for `PUT /api/v1/bookings/{bookingId}/basic`, `/customer`, and `/guests` in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T095 [US4] Implement Angular edit service methods in `frontend/src/app/core/services/booking-operations.service.ts`
- [X] T096 [US4] Implement Booking Edit tabs, readonly high-risk stay/room/price fields, status-based enabled fields, save buttons, and cancel/back navigation in `frontend/src/app/features/booking-operations/booking-edit-page.component.ts`
- [X] T097 [US4] Implement Angular edit conflict, validation, success, forbidden, and not found UI states in `frontend/src/app/features/booking-operations/booking-edit-page.component.ts`

**Checkpoint**: User Story 4 is independently functional for safe low-risk booking edits.

---

## Phase 7: User Story 5 - Prepare Major Modification Flow (Priority: P3)

**Goal**: Admin/front desk users can preview high-risk stay/room/rate modifications through backend quote and availability checks without mutating the booking.

**Independent Test**: Request a modification quote for a confirmed booking and verify old/new dates, room summary, totals, difference, availability, balance/refund due impact, and no booking mutation.

### Tests and Contracts for User Story 5

- [ ] T098 [P] [US5] Add backend modification quote validation tests for booking status, RowVersion, dates, room type, room count, rate plan, and permissions in `tests/AtithiSuite.API.Tests/NewReservation/BookingModificationQuoteTests.cs`
- [ ] T099 [P] [US5] Add backend modification quote tests for availability conflicts and no-mutation behavior in `tests/AtithiSuite.API.Tests/NewReservation/BookingModificationQuoteTests.cs`
- [ ] T100 [P] [US5] Add backend modification quote tests for increased price, decreased price, balance impact, and refund due impact in `tests/AtithiSuite.API.Tests/NewReservation/BookingModificationQuoteTests.cs`
- [ ] T101 [P] [US5] Extend OpenAPI tests for `POST /api/v1/bookings/{bookingId}/modification-quote` and future apply-modification disabled/contract behavior in `tests/AtithiSuite.API.Tests/NewReservation/BookingOperationsOpenApiTests.cs`
- [ ] T102 [P] [US5] Add Angular edit page tests for modification preview, availability conflict, price difference, refund due, and disabled apply behavior in `frontend/src/app/features/booking-operations/booking-edit-page.component.spec.ts`

### Implementation for User Story 5

- [X] T103 [US5] Add modification quote request and response DTOs if not already complete in `src/AtithiSuite.Application/DTOs/Booking/BookingOperationsDtos.cs`
- [ ] T104 [US5] Implement modification quote validation and no-mutation orchestration in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [ ] T105 [US5] Implement Dapper loading of current stay, room lines, daily rates, totals, and RowVersion for modification quote in `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`
- [ ] T106 [US5] Reuse or call backend quote/availability services to calculate new totals and availability in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [X] T107 [US5] Implement `POST /api/v1/bookings/{bookingId}/modification-quote` controller mapping and conflict responses in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T108 [US5] Implement Angular modification quote service method in `frontend/src/app/core/services/booking-operations.service.ts`
- [ ] T109 [US5] Implement Booking Edit modification preview UI with old/new values, inventory status, price difference, balance/refund due, and disabled apply action in `frontend/src/app/features/booking-operations/booking-edit-page.component.ts`
- [ ] T110 [US5] Document future apply-modification transaction checklist in `specs/020-booking-list-view-edit/quickstart.md`

**Checkpoint**: User Story 5 is independently functional for safe major modification preview without mutation.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Operational readiness, compatibility, route/menu consistency, documentation, and final verification.

- [ ] T111 [P] Review mobile/API compatibility notes for Booking Operations in `specs/020-booking-list-view-edit/contracts/booking-list-view-edit.md`
- [ ] T112 [P] Update manual smoke results and edge-case notes in `specs/020-booking-list-view-edit/quickstart.md`
- [ ] T113 [P] Add monitoring and rollback verification notes for list, detail, edit, and modification quote in `specs/020-booking-list-view-edit/quickstart.md`
- [ ] T114 [P] Review safe logging for booking id, hotel id, actor id, source reference, guest/customer ids, and correlation id in `src/AtithiSuite.Application/Services/BookingOperationsService.cs`
- [ ] T115 Review Swagger/OpenAPI output compatibility for Booking Operations endpoints in `tests/AtithiSuite.API.Tests/NewReservation/BookingOperationsOpenApiTests.cs`
- [ ] T116 Run targeted backend tests with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "BookingList|BookingDetail|BookingEdit|BookingModification|BookingOperations"` using `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [ ] T117 Run full backend test suite with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore` using `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [ ] T118 Run Angular tests with `npm test -- --watch=false` from `frontend/package.json`
- [ ] T119 Run Angular build with `npm run build` from `frontend/package.json`
- [ ] T120 Perform manual smoke test from `specs/020-booking-list-view-edit/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 8)**: Depends on all desired stories being complete.

### User Story Dependencies

- **User Story 1 (P1)**: First MVP story after Foundation; creates list API/UI and reusable list row data.
- **User Story 2 (P1)**: Can run after Foundation; shares DTO/service/repository files with US1 and should coordinate backend file edits.
- **User Story 3 (P2)**: Depends on US1 list rows; can be implemented once list grid data exists.
- **User Story 4 (P2)**: Depends on US2 detail model for edit shell and on Foundation edit endpoint shells.
- **User Story 5 (P3)**: Depends on US2 detail/stay data and US4 edit shell, but can keep apply-modification disabled.

### Within Each User Story

- Tests and OpenAPI checks should be written first and fail before implementation.
- DTO/model changes precede service/controller/component consumption.
- Backend validation and repository behavior precede Angular save/preview flows.
- Angular displays backend totals, permissions, conflicts, and validation errors; it does not own pricing, payment, inventory, or booking status rules.
- Each checkpoint should pass before moving to lower-priority stories unless work is intentionally parallelized.

## Parallel Execution Examples

### US1

- T031 through T040 can run in parallel because backend endpoint tests, authorization tests, OpenAPI tests, Angular service tests, and Angular component tests are separate files.
- T041 and T048 can proceed in parallel after foundational DTO/model files are stable.
- T043 through T046 must be coordinated because they edit `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`.

### US2

- T053 through T059 can run in parallel because detail endpoint, authorization, OpenAPI, Angular service, and Angular component tests are separate files.
- T060 and T065 can proceed in parallel after DTO/model files are stable.
- T061 through T063 must be coordinated because they edit `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`.

### US3

- T070 through T073 can run in parallel because Angular list tests and backend projection tests are separate concerns.
- T076 through T078 are same-file Angular component work and should be coordinated.
- T074 and T075 can proceed in parallel only if DTO and repository projection ownership is clear.

### US4

- T079 through T086 can run in parallel because backend edit tests, concurrency tests, OpenAPI tests, Angular service tests, and Angular component tests are separate files.
- T087 through T090 must be coordinated because they edit `src/AtithiSuite.Application/Services/BookingOperationsService.cs`.
- T091 through T093 must be coordinated because they edit `src/AtithiSuite.Infrastructure/Repositories/BookingOperationsRepository.cs`.

### US5

- T098 through T102 can run in parallel because backend quote tests, OpenAPI tests, and Angular edit tests are separate files.
- T104 and T106 must be coordinated because both edit `src/AtithiSuite.Application/Services/BookingOperationsService.cs`.
- T108 and T109 can proceed in parallel with backend quote implementation after the request/response model stabilizes.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 for User Story 1.
3. Complete Phase 4 for User Story 2.
4. Complete Phase 5 for User Story 3 if reception quick inspection is desired in the first demo.
5. Validate `/admin/front-office/bookings` and `/admin/front-office/bookings/{bookingId}/view` from seeded data and from New Reservation/Walk-in redirects.

### Incremental Delivery

1. US1 delivers operational search, filters, summary cards, and grid.
2. US2 delivers the shared booking detail destination.
3. US3 adds the quick-view drawer and row action ergonomics.
4. US4 adds safe basic edits for customer, guest, and notes without touching inventory or amounts.
5. US5 adds major modification preview while keeping transactional apply disabled until later.
6. Polish validates contracts, tests, build, monitoring, rollback, and manual smoke.

## Task Summary

- Total tasks: 120
- Setup: 10
- Foundational: 20
- US1 Search and Filter Bookings: 22
- US2 Review Booking Details: 17
- US3 Quick View and Row Actions: 9
- US4 Basic Safe Edit: 19
- US5 Prepare Major Modification Flow: 13
- Polish: 10

## Notes

- All tasks use the required checklist format.
- `[P]` marks tasks that can run in parallel because they touch different files or independent test files.
- User story labels follow the story ids from [spec.md](./spec.md).
- Booking Operations must not introduce a separate booking table or bypass shared booking tables.
- Backend rules remain authoritative for permissions, date-type filtering, summary totals, status-based editing, RowVersion conflicts, guest rules, source reference uniqueness, pricing, payment, availability, inventory, and booking status.
