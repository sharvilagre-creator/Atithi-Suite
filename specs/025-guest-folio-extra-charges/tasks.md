# Tasks: Guest Folio + Extra Charges Module

**Input**: Design documents from `specs/025-guest-folio-extra-charges/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/guest-folio-extra-charges.md](./contracts/guest-folio-extra-charges.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite constitution. Backend unit/integration/transaction/OpenAPI tests and Angular service/UI/validation/error-handling tests are included.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after shared foundations are complete.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the Guest Folio work area and verify reuse points before implementation.

- [X] T001 Review Payment Collection reuse points for `BookingPayments`, receipt projection, and recalculation hooks in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T002 [P] Review Check-in folio creation hook points in `src/AtithiSuite.Application/Services/CheckInService.cs`
- [X] T003 [P] Review In-house Guests action projection fields in `src/AtithiSuite.Application/DTOs/Booking/CheckInDtos.cs`
- [X] T004 [P] Review Booking Detail tab/action extension points in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`
- [X] T005 [P] Review Billing & Payments route shell in `frontend/src/app/features/billing-payments/billing-payments.routes.ts`
- [X] T006 [P] Review Billing & Payments navigation entries in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T007 [P] Review existing tax/currency lookup APIs for charge type defaults in `src/AtithiSuite.API/Controllers/RateInventoryController.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared schema, contracts, permissions, service/repository shells, and Angular models required by all folio stories.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T008 Add `ChargeTypes`, `GuestFolios`, `FolioCharges`, indexes, constraints, and seed charge types to `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T009 Mirror folio schema and seed charge types in `database/AtithiSuite_V1 database entire schema_and_data.sql`
- [X] T010 Add Guest Folio DTOs, request/response contracts, permissions, and role maps in `src/AtithiSuite.Application/DTOs/Booking/GuestFolioDtos.cs`
- [X] T011 Add repository command/result contracts for charge types, folio detail/list, post charge, void charge, recalculation, and statement in `src/AtithiSuite.Core/Interfaces/IGuestFolioRepository.cs`
- [X] T012 Add Guest Folio service interface and orchestration shell in `src/AtithiSuite.Application/Services/GuestFolioService.cs`
- [X] T013 Add Dapper repository shell for Guest Folio data access in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [X] T014 Register Guest Folio application service and repository in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T015 Add Folios API controller shell for `/api/v1` folio and charge-type endpoints in `src/AtithiSuite.API/Controllers/FoliosController.cs`
- [X] T016 [P] Add TypeScript Guest Folio models matching API contracts in `frontend/src/app/core/models/guest-folio.model.ts`
- [X] T017 [P] Add Angular Guest Folio service shell for charge types, folios, charges, voids, and statement in `frontend/src/app/core/services/guest-folio.service.ts`
- [X] T018 [P] Add baseline OpenAPI expectations for Guest Folio endpoints in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioOpenApiTests.cs`
- [X] T019 [P] Add baseline Angular service endpoint tests in `frontend/src/app/core/services/guest-folio.service.spec.ts`
- [X] T020 Add Billing & Payments routes for folios, folio detail, post charges, and charge types in `frontend/src/app/features/billing-payments/billing-payments.routes.ts`
- [X] T021 Add Billing & Payments navigation entries for Guest Folio, Post Extra Charges, Charge Type Master, Folio Statement, and Folio Adjustments in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T022 Add admin feature metadata for folio screens in `frontend/src/app/features/admin/admin-feature.config.ts`

**Checkpoint**: Foundation ready. User story phases can begin.

---

## Phase 3: User Story 1 - View Running Guest Folio (Priority: P1)

**Goal**: Staff opens a checked-in booking folio and sees room charges, extra charges, payments/refunds, and backend-calculated balance.

**Independent Test**: Seed a checked-in booking with `BookingDailyRates`, posted `FolioCharges`, and `BookingPayments`; call `GET /api/v1/bookings/{bookingId}/folio` and verify the summary and grid projections.

### Tests and Contracts for User Story 1

- [ ] T023 [P] [US1] Add backend detail calculation tests for room charges, posted extras, incoming payments, outgoing refunds, and failed payment exclusion in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioDetailTests.cs`
- [ ] T024 [P] [US1] Add integration tests for checked-in folio creation on first open and one-open-main-folio enforcement in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioDetailTests.cs`
- [ ] T025 [P] [US1] Extend OpenAPI tests for `GET /api/v1/bookings/{bookingId}/folio` and `GET /api/v1/hotels/{hotelId}/folios` in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioOpenApiTests.cs`
- [ ] T026 [P] [US1] Add Angular folio detail service tests for response normalization in `frontend/src/app/core/services/guest-folio.service.spec.ts`
- [ ] T027 [P] [US1] Add Angular folio detail UI, loading, empty-state, and error tests in `frontend/src/app/features/billing-payments/guest-folio-detail-page.component.spec.ts`
- [ ] T028 [P] [US1] Add Angular folio list filter and action tests in `frontend/src/app/features/billing-payments/guest-folio-list-page.component.spec.ts`

### Implementation for User Story 1

- [X] T029 [US1] Implement `EnsureOpenMainFolioAsync` validation, folio number creation, and checked-in guard in `src/AtithiSuite.Application/Services/GuestFolioService.cs`
- [X] T030 [US1] Implement Dapper query to load booking, guest, room, folio header, room charges, extra charges, and payments in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [X] T031 [US1] Implement backend folio summary calculation from `BookingDailyRates`, `FolioCharges`, and `BookingPayments` in `src/AtithiSuite.Application/Services/GuestFolioService.cs`
- [X] T032 [US1] Implement persisted folio total recalculation and update logic in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [X] T033 [US1] Implement `GET /api/v1/bookings/{bookingId}/folio` response mapping and status codes in `src/AtithiSuite.API/Controllers/FoliosController.cs`
- [X] T034 [US1] Implement `GET /api/v1/hotels/{hotelId}/folios` query filters and paging in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [X] T035 [US1] Implement Angular folio list page with filters, summary columns, and row actions in `frontend/src/app/features/billing-payments/guest-folio-list-page.component.ts`
- [X] T036 [US1] Implement Angular folio detail page with header, summary cards, charges tab, and payments tab in `frontend/src/app/features/billing-payments/guest-folio-detail-page.component.ts`
- [X] T037 [US1] Add Booking View Folio / Charges tab shell and View Folio action in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`
- [X] T038 [US1] Add In-house Guests View Folio action and balance display in `frontend/src/app/features/check-in/in-house-guests-page.component.ts`
- [X] T039 [US1] Expose `canViewFolio`, `canPostCharge`, and folio balance fields in in-house guests DTOs in `src/AtithiSuite.Application/DTOs/Booking/CheckInDtos.cs`
- [X] T040 [US1] Map in-house guest folio action flags and current balance in `src/AtithiSuite.Application/Services/CheckInService.cs`

**Checkpoint**: User Story 1 is independently functional for viewing a running folio.

---

## Phase 4: User Story 2 - Post Extra Charge (Priority: P1)

**Goal**: Staff posts an extra charge to an open folio, with backend-owned gross/tax/net calculation and total recalculation.

**Independent Test**: Post Laundry quantity 2 at INR 100 with GST 12% and verify gross 200, tax 24, net 224, charge status `Posted`, and updated folio balance.

### Tests and Contracts for User Story 2

- [ ] T041 [P] [US2] Add backend validation tests for checked-in booking, open folio, active charge type, quantity, unit amount, discount, tax profile, and currency in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioPostChargeTests.cs`
- [ ] T042 [P] [US2] Add backend calculation tests for gross, taxable amount, tax amount, net amount, rounding, and backend-over-Angular authority in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioPostChargeTests.cs`
- [ ] T043 [P] [US2] Add integration tests for charge post transaction insert and folio total recalculation in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioPostChargeTests.cs`
- [ ] T044 [P] [US2] Extend OpenAPI tests for `POST /api/v1/folios/{folioId}/charges` success, validation, conflict, auth, and forbidden responses in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioOpenApiTests.cs`
- [ ] T045 [P] [US2] Add Angular post charge service tests for payload normalization and response mapping in `frontend/src/app/core/services/guest-folio.service.spec.ts`
- [ ] T046 [P] [US2] Add Angular post extra charge UI, validation, calculation-preview, success, and error tests in `frontend/src/app/features/billing-payments/post-extra-charge-page.component.spec.ts`

### Implementation for User Story 2

- [X] T047 [US2] Implement post-charge request validation and default charge-type/tax-profile resolution in `src/AtithiSuite.Application/Services/GuestFolioService.cs`
- [X] T048 [US2] Implement backend gross/tax/net calculation and rounding in `src/AtithiSuite.Application/Services/GuestFolioService.cs`
- [X] T049 [US2] Implement Dapper post-charge transaction with folio/booking locks in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [X] T050 [US2] Implement `FolioCharges` insert with posted metadata, source reference, and row version handling in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [X] T051 [US2] Implement post-charge response mapping and error/conflict handling in `src/AtithiSuite.API/Controllers/FoliosController.cs`
- [X] T052 [US2] Implement Angular Post Extra Charge search/select booking flow in `frontend/src/app/features/billing-payments/post-extra-charge-page.component.ts`
- [X] T053 [US2] Implement Angular Post Charge action from folio detail and in-house guest rows in `frontend/src/app/features/billing-payments/guest-folio-detail-page.component.ts`
- [X] T054 [US2] Implement Angular calculation preview and backend response refresh for post charge in `frontend/src/app/features/billing-payments/post-extra-charge-page.component.ts`
- [X] T055 [US2] Add payment recalculation hook after successful payment/refund processing in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T056 [US2] Implement repository recalculation call after payment/refund writes in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`

**Checkpoint**: User Story 2 is independently functional for posting extra charges.

---

## Phase 5: User Story 3 - Manage Charge Type Master (Priority: P1)

**Goal**: Admin or manager users maintain charge types used by post-charge workflows.

**Independent Test**: Create, edit, list, and deactivate charge types; verify code uniqueness, valid categories/statuses, default tax profile, and active-only posting selection.

### Tests and Contracts for User Story 3

- [ ] T057 [P] [US3] Add backend charge type validation tests for required code/name/category/status/default rate/default tax profile in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioChargeTypeTests.cs`
- [ ] T058 [P] [US3] Add backend integration tests for create, update, list, duplicate code conflict, and deactivate behavior in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioChargeTypeTests.cs`
- [ ] T059 [P] [US3] Extend OpenAPI tests for charge type CRUD endpoints and permission responses in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioOpenApiTests.cs`
- [ ] T060 [P] [US3] Add Angular charge type service tests for list/create/update/deactivate in `frontend/src/app/core/services/guest-folio.service.spec.ts`
- [ ] T061 [P] [US3] Add Angular Charge Type Master UI, validation, duplicate error, and inactive-state tests in `frontend/src/app/features/billing-payments/charge-type-master-page.component.spec.ts`

### Implementation for User Story 3

- [X] T062 [US3] Implement charge type validation, category/status normalization, and duplicate-code checks in `src/AtithiSuite.Application/Services/GuestFolioService.cs`
- [X] T063 [US3] Implement Dapper charge type list/create/update/deactivate queries in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [X] T064 [US3] Implement charge type CRUD endpoint mapping and status codes in `src/AtithiSuite.API/Controllers/FoliosController.cs`
- [X] T065 [US3] Implement Angular Charge Type Master page with listing, filters, create/edit form, and deactivate action in `frontend/src/app/features/billing-payments/charge-type-master-page.component.ts`
- [X] T066 [US3] Wire active charge types and tax profile defaults into Post Extra Charge controls in `frontend/src/app/features/billing-payments/post-extra-charge-page.component.ts`
- [ ] T067 [US3] Add charge type permission checks and UI disabled states in `frontend/src/app/features/billing-payments/charge-type-master-page.component.ts`

**Checkpoint**: User Story 3 is independently functional for charge type master management.

---

## Phase 6: User Story 4 - Void Posted Charge (Priority: P2)

**Goal**: Authorized users void incorrect posted charges with a required reason while preserving financial history.

**Independent Test**: Void a posted charge with row version and reason; verify status `Voided`, void metadata, visible row, and recalculated totals excluding the charge.

### Tests and Contracts for User Story 4

- [ ] T068 [P] [US4] Add backend void validation tests for posted-only status, open folio, required reason, permission, and stale row version in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioVoidChargeTests.cs`
- [ ] T069 [P] [US4] Add integration tests proving void updates metadata, preserves row visibility, and recalculates totals in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioVoidChargeTests.cs`
- [ ] T070 [P] [US4] Extend OpenAPI tests for `POST /api/v1/folio-charges/{chargeId}/void` schemas and errors in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioOpenApiTests.cs`
- [ ] T071 [P] [US4] Add Angular void charge dialog validation and conflict tests in `frontend/src/app/features/billing-payments/void-charge-dialog.component.spec.ts`
- [ ] T072 [P] [US4] Add Angular folio detail void action state tests in `frontend/src/app/features/billing-payments/guest-folio-detail-page.component.spec.ts`

### Implementation for User Story 4

- [X] T073 [US4] Implement void-charge request validation and permission checks in `src/AtithiSuite.Application/Services/GuestFolioService.cs`
- [X] T074 [US4] Implement Dapper void-charge transaction with charge/folio locks and row version checks in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [X] T075 [US4] Implement void metadata update and folio total recalculation in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [X] T076 [US4] Implement void endpoint response mapping and conflict handling in `src/AtithiSuite.API/Controllers/FoliosController.cs`
- [ ] T077 [US4] Implement Angular Void Charge dialog with required reason and confirm flow in `frontend/src/app/features/billing-payments/void-charge-dialog.component.ts`
- [ ] T078 [US4] Add Void Charge action visibility for posted rows only in `frontend/src/app/features/billing-payments/guest-folio-detail-page.component.ts`
- [ ] T079 [US4] Ensure voided charges remain visible but styled as voided in `frontend/src/app/features/billing-payments/guest-folio-detail-page.component.ts`

**Checkpoint**: User Story 4 is independently functional for audit-safe voiding.

---

## Phase 7: User Story 5 - Print Provisional Folio Statement (Priority: P2)

**Goal**: Staff prints a provisional folio statement that is explicitly not the final invoice.

**Independent Test**: Generate statement projection for a folio and verify title, guest/stay details, debit/credit lines, running balance, totals, and `isFinalInvoice = false`.

### Tests and Contracts for User Story 5

- [ ] T080 [P] [US5] Add backend statement projection tests for hotel/guest/stay header, debit/credit lines, running balance, and summary totals in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioStatementTests.cs`
- [ ] T081 [P] [US5] Add backend tests ensuring statement is labeled provisional and not invoice in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioStatementTests.cs`
- [ ] T082 [P] [US5] Extend OpenAPI tests for `GET /api/v1/bookings/{bookingId}/folio/statement` in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioOpenApiTests.cs`
- [ ] T083 [P] [US5] Add Angular statement dialog print and provisional-label tests in `frontend/src/app/features/billing-payments/folio-statement-dialog.component.spec.ts`

### Implementation for User Story 5

- [ ] T084 [US5] Implement statement projection assembly from folio, room charges, extra charges, and payments in `src/AtithiSuite.Application/Services/GuestFolioService.cs`
- [ ] T085 [US5] Implement Dapper statement source queries in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`
- [ ] T086 [US5] Implement statement endpoint mapping and permission handling in `src/AtithiSuite.API/Controllers/FoliosController.cs`
- [ ] T087 [US5] Implement Angular folio statement dialog with print action and provisional title in `frontend/src/app/features/billing-payments/folio-statement-dialog.component.ts`
- [ ] T088 [US5] Wire Print Statement action from folio detail and folio list in `frontend/src/app/features/billing-payments/guest-folio-detail-page.component.ts`
- [ ] T089 [US5] Record statement print audit/log event in `src/AtithiSuite.Application/Services/GuestFolioService.cs`

**Checkpoint**: User Story 5 is independently functional for provisional folio statements.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Operational readiness, documentation, compatibility, and final verification.

- [ ] T090 [P] Review mobile/API compatibility and update notes in `specs/025-guest-folio-extra-charges/contracts/guest-folio-extra-charges.md`
- [ ] T091 [P] Update manual smoke results and verification notes in `specs/025-guest-folio-extra-charges/quickstart.md`
- [ ] T092 [P] Add monitoring and rollback implementation notes in `specs/025-guest-folio-extra-charges/quickstart.md`
- [ ] T093 Review safe logging for booking id, folio id, charge id, hotel id, actor id, source reference, and correlation id in `src/AtithiSuite.Application/Services/GuestFolioService.cs`
- [ ] T094 Review route/menu naming consistency for Billing & Payments in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [ ] T095 Review OpenAPI output compatibility for Guest Folio endpoints in `tests/AtithiSuite.API.Tests/NewReservation/GuestFolioOpenApiTests.cs`
- [ ] T096 Run targeted backend tests with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "GuestFolio|FolioCharge|ChargeType"` using `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [ ] T097 Run full backend test suite with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore` using `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [ ] T098 Run Angular tests with `npm test -- --watch=false` from `frontend/package.json`
- [ ] T099 Run Angular build with `npm run build` from `frontend/package.json`
- [ ] T100 Perform manual smoke test from `specs/025-guest-folio-extra-charges/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 8)**: Depends on all desired stories being complete.

### User Story Dependencies

- **US1 - View Running Guest Folio (P1)**: First MVP story after Foundation; establishes folio detail, totals, list, and shortcuts.
- **US2 - Post Extra Charge (P1)**: Depends on US1 folio detail/recalculation primitives and charge type lookup availability.
- **US3 - Manage Charge Type Master (P1)**: Can run after Foundation, but Post Charge depends on active charge type selection for a complete workflow.
- **US4 - Void Posted Charge (P2)**: Depends on US2 posted charge persistence and recalculation.
- **US5 - Print Provisional Folio Statement (P2)**: Depends on US1 projection primitives and benefits from US2/US4 charge status behavior.

### Within Each User Story

- Tests and OpenAPI checks should be written first and fail before implementation.
- DTOs and repository contracts precede service/controller consumption.
- Backend financial calculations and validation precede Angular display.
- Angular previews are usability only; backend responses overwrite financial values.
- Each checkpoint should pass before moving to lower-priority stories unless work is intentionally parallelized.

## Parallel Execution Examples

### US1

- T023 through T028 can run in parallel because they touch separate test/spec files.
- T035 and T036 can proceed in parallel after T016 and T017 are stable.
- T030 and T034 must be coordinated because both edit `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`.

### US2

- T041 through T046 can run in parallel because backend tests, OpenAPI tests, service tests, and component tests are separate files.
- T047 and T052 can proceed in parallel after foundational DTO/model files are stable.
- T049, T050, and T056 must be coordinated because repository transaction and payment recalculation work share persistence boundaries.

### US3

- T057 through T061 can run in parallel because they touch separate test files.
- T062 and T065 can proceed in parallel after DTO/model contracts are stable.
- T063 must be coordinated with other repository work in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`.

### US4

- T068 through T072 can run in parallel because tests and dialog specs are separate.
- T073 and T077 can proceed in parallel after void request/response contracts are stable.
- T074 and T075 must be coordinated because both edit the void transaction in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`.

### US5

- T080 through T083 can run in parallel because backend statement tests, OpenAPI tests, and Angular dialog tests are separate.
- T084 and T087 can proceed in parallel after statement DTO contracts are stable.
- T085 must be coordinated with other repository read-model work in `src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs`.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US3 enough to seed/list active charge types if not already seeded.
3. Complete US1 for folio creation, detail, list, and payment display.
4. Complete US2 for post extra charge and balance recalculation.
5. Demo checked-in booking folio from In-house Guests and Booking View.

### Incremental Delivery

1. US1 proves the running folio and balance model.
2. US2 adds the core mutation: extra charge posting.
3. US3 makes charge types maintainable by admin/manager users.
4. US4 adds audit-safe correction of wrong charges.
5. US5 adds provisional statement printing before Checkout + Invoice.
6. Polish validates contracts, tests, build, monitoring, rollback, and manual smoke.

## Task Summary

- Total tasks: 100
- Setup: 7
- Foundational: 15
- US1 View Running Guest Folio: 18
- US2 Post Extra Charge: 16
- US3 Manage Charge Type Master: 11
- US4 Void Posted Charge: 12
- US5 Print Provisional Folio Statement: 10
- Polish: 11

## Notes

- All tasks use the required checklist format.
- `[P]` marks tasks that can run in parallel because they touch different files or independent test files.
- User story labels follow the story ids from [spec.md](./spec.md).
- Guest Folio must not generate the final invoice.
- Backend rules remain authoritative for tax, net amount, charge posting, voiding, payment inclusion, and balance recalculation.
- Financial charges must never be deleted; wrong charges are voided or reversed with reason and audit trail.
