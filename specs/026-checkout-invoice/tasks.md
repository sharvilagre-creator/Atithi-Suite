# Tasks: Checkout + Invoice Module

**Input**: Design documents from `specs/026-checkout-invoice/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/checkout-invoice.md`, `quickstart.md`
**Tests**: Required for backend API contracts, controller delegation, transactional checkout rules, Angular service contracts, UI validation, and error handling.
**Organization**: Tasks are grouped by user story so each story can be built, verified, and demoed independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and does not depend on incomplete tasks
- **[Story]**: User story label for story phases only
- Every task includes an exact file path

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm active feature context and prepare shared checkout/invoice implementation surfaces.

- [X] T001 Confirm `.specify/feature.json` points to `specs/026-checkout-invoice`
- [X] T002 [P] Review checkout/invoice business rules in `specs/026-checkout-invoice/spec.md`
- [X] T003 [P] Review checkout/invoice API contracts in `specs/026-checkout-invoice/contracts/checkout-invoice.md`
- [X] T004 [P] Review checkout/invoice entities and indexes in `specs/026-checkout-invoice/data-model.md`
- [X] T005 [P] Review implementation stack and file map in `specs/026-checkout-invoice/plan.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Add schema, contracts, DI, and shared frontend API surfaces required by all checkout and invoice stories.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T006 Add `CheckOutRecords`, `Invoices`, `InvoiceLines`, `InvoiceTaxBreakdowns`, and checkout indexes in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T007 [P] Add checkout and invoice DTOs plus permission constants in `src/AtithiSuite.Application/DTOs/Booking/CheckoutInvoiceDtos.cs`
- [X] T008 [P] Add checkout repository contract and result/command models in `src/AtithiSuite.Core/Interfaces/ICheckoutRepository.cs`
- [X] T009 Add checkout application service interface and validation shell in `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [X] T010 Add Dapper checkout repository shell and transaction helpers in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T011 Register `ICheckoutRepository` in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T012 Register `ICheckoutService` and checkout/invoice authorization policies in `src/AtithiSuite.API/Program.cs`
- [X] T013 Add checkout controller route shell and shared error mapping in `src/AtithiSuite.API/Controllers/CheckoutController.cs`
- [X] T014 [P] Add Angular checkout/invoice interfaces in `frontend/src/app/core/models/checkout-invoice.model.ts`
- [X] T015 Add Angular checkout/invoice API service in `frontend/src/app/core/services/checkout-invoice.service.ts`

**Checkpoint**: Shared schema, DTOs, service/repository/controller shells, policies, and Angular API bindings are ready.

---

## Phase 3: User Story 1 - View Departures (Priority: P1)

**Goal**: Front desk staff can view checked-in bookings due or overdue for checkout with folio totals, payments, balances, room details, and quick actions.

**Independent Test**: Open `/admin/front-office/departures`, select a hotel/date, and verify checked-in due or overdue departures display with folio, payment, balance, and checkout actions.

### Tests and Contracts for User Story 1

- [X] T016 [P] [US1] Add OpenAPI assertions for `GET /api/v1/hotels/{hotelId}/departures` in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutInvoiceOpenApiTests.cs`
- [X] T017 [P] [US1] Add controller delegation test for departures query mapping in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutControllerEndpointsTests.cs`
- [X] T018 [P] [US1] Add Angular service test for departures query params in `frontend/src/app/core/services/checkout-invoice.service.spec.ts`
- [X] T019 [P] [US1] Add Angular departures filter/action tests in `frontend/src/app/features/check-in/departures-page.component.spec.ts`

### Implementation for User Story 1

- [X] T020 [US1] Implement departures query and due/overdue filtering in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T021 [US1] Map departure repository results to DTOs in `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [X] T022 [US1] Expose hotel-scoped departures endpoint in `src/AtithiSuite.API/Controllers/CheckoutController.cs`
- [X] T023 [US1] Implement departures list, filters, quick filters, and row actions in `frontend/src/app/features/check-in/departures-page.component.ts`
- [X] T024 [US1] Add departures and checkout routes in `frontend/src/app/app.routes.ts`
- [X] T025 [US1] Add Front Office departures menu entries in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T026 [US1] Add departures admin feature metadata in `frontend/src/app/features/admin/admin-feature.config.ts`

**Checkpoint**: Departures list works independently and can launch folio, post charge, collect payment, booking view, and checkout actions.

---

## Phase 4: User Story 2 - Review Checkout Readiness (Priority: P1)

**Goal**: Staff can open checkout for a booking and review booking summary, room assignment, folio, payments, billing details, and readiness issues before finalizing.

**Independent Test**: Open `/admin/front-office/bookings/{bookingId}/checkout` for a checked-in booking and verify readiness checklist blocks invalid booking, folio, room assignment, and balance states.

### Tests and Contracts for User Story 2

- [X] T027 [P] [US2] Add OpenAPI assertions for `GET /api/v1/bookings/{bookingId}/checkout-readiness` in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutInvoiceOpenApiTests.cs`
- [X] T028 [P] [US2] Add application validation tests for non-checked-in bookings and closed folios in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutControllerEndpointsTests.cs`
- [X] T029 [P] [US2] Add Angular checkout readiness display and issue-state tests in `frontend/src/app/features/check-in/checkout-page.component.spec.ts`

### Implementation for User Story 2

- [X] T030 [US2] Implement readiness loading, folio recalculation, issue creation, warnings, and checklist generation in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T031 [US2] Validate checkout readiness query inputs and map summary/checklist DTOs in `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [X] T032 [US2] Expose checkout readiness endpoint in `src/AtithiSuite.API/Controllers/CheckoutController.cs`
- [X] T033 [US2] Implement checkout header, booking summary, room details, folio summary, payments, billing form, and readiness checklist in `frontend/src/app/features/check-in/checkout-page.component.ts`
- [X] T034 [US2] Wire in-house guest checkout navigation in `frontend/src/app/features/check-in/in-house-guests-page.component.ts`

**Checkpoint**: Checkout screen is independently usable for review and clearly blocks checkout when readiness issues exist.

---

## Phase 5: User Story 3 - Generate Invoice Preview (Priority: P1)

**Goal**: Staff can preview final invoice lines, tax breakdown, payments, and balance from current backend folio data without consuming an invoice number.

**Independent Test**: Enter billing details on checkout, generate preview twice, and verify both previews contain room and posted charge lines while no invoice number is persisted or consumed.

### Tests and Contracts for User Story 3

- [X] T035 [P] [US3] Add OpenAPI assertions for `POST /api/v1/bookings/{bookingId}/invoice-preview` in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutInvoiceOpenApiTests.cs`
- [X] T036 [P] [US3] Add backend preview tests for posted-charge inclusion and voided-charge exclusion in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutControllerEndpointsTests.cs`
- [X] T037 [P] [US3] Add Angular invoice preview generation and validation tests in `frontend/src/app/features/check-in/checkout-page.component.spec.ts`

### Implementation for User Story 3

- [X] T038 [US3] Implement invoice preview line loading from `BookingDailyRates` and posted `FolioCharges` in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T039 [US3] Implement invoice preview totals and tax breakdown mapping in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T040 [US3] Validate invoice billing details without generating invoice number in `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [X] T041 [US3] Expose invoice preview endpoint in `src/AtithiSuite.API/Controllers/CheckoutController.cs`
- [X] T042 [US3] Render invoice preview lines, totals, billing, tax, paid, and balance sections in `frontend/src/app/features/check-in/checkout-page.component.ts`

**Checkpoint**: Invoice preview works independently and does not create invoice records or consume invoice numbers.

---

## Phase 6: User Story 4 - Confirm Checkout (Priority: P1)

**Goal**: Staff can confirm checkout in one transaction that issues invoice, closes folio, marks booking checked out, and releases assigned rooms as vacant and dirty.

**Independent Test**: Confirm checkout for a fully paid checked-in booking and verify invoice, folio, booking, assignment, room, booking history, and room history changes commit together.

### Tests and Contracts for User Story 4

- [X] T043 [P] [US4] Add OpenAPI assertions for `POST /api/v1/bookings/{bookingId}/checkout` in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutInvoiceOpenApiTests.cs`
- [X] T044 [P] [US4] Add controller test for manager balance override permission in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutControllerEndpointsTests.cs`
- [X] T045 [P] [US4] Add backend transaction tests for row-version conflict, zero-balance rule, invoice uniqueness, and rollback behavior in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutControllerEndpointsTests.cs`
- [X] T046 [P] [US4] Add Angular confirm checkout validation and success-state tests in `frontend/src/app/features/check-in/checkout-page.component.spec.ts`

### Implementation for User Story 4

- [X] T047 [US4] Implement serializable checkout transaction and row-version checks in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T048 [US4] Generate hotel-scoped invoice number from `HotelNumberSequences` inside checkout transaction in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T049 [US4] Insert invoice header, invoice lines, invoice tax breakdowns, and checkout audit record in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T050 [US4] Close folio, update booking to `CheckedOut`, set `CheckedOutOnUtc`, and update payment/balance status in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T051 [US4] Mark room assignments `CheckedOut`, rooms `Vacant` and `Dirty`, and insert room status histories in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T052 [US4] Insert booking status history for `CheckedIn` to `CheckedOut` in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T053 [US4] Enforce balance override permission and final checkout validations in `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [X] T054 [US4] Expose confirm checkout endpoint and pass actor/override state in `src/AtithiSuite.API/Controllers/CheckoutController.cs`
- [X] T055 [US4] Implement final confirmation checkboxes, balance override reason, confirm button state, and success navigation in `frontend/src/app/features/check-in/checkout-page.component.ts`

**Checkpoint**: Checkout confirmation is transactional and leaves no partial invoice/status/room updates on failure.

---

## Phase 7: User Story 5 - View and Print Invoices (Priority: P2)

**Goal**: Accounts and front desk staff can list, open, print, and browser-download issued invoices.

**Independent Test**: Open `/admin/billing/invoices`, filter by hotel/date/status/search, open an invoice, and verify print layout contains hotel, booking, billing, lines, tax, payment summary, totals, and signature area.

### Tests and Contracts for User Story 5

- [X] T056 [P] [US5] Add OpenAPI assertions for `GET /api/v1/invoices/{invoiceId}` and `GET /api/v1/hotels/{hotelId}/invoices` in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutInvoiceOpenApiTests.cs`
- [X] T057 [P] [US5] Add controller delegation tests for invoice detail and invoice list filters in `tests/AtithiSuite.API.Tests/NewReservation/CheckoutControllerEndpointsTests.cs`
- [X] T058 [P] [US5] Add Angular invoice list service/filter tests in `frontend/src/app/core/services/checkout-invoice.service.spec.ts`
- [X] T059 [P] [US5] Add Angular invoice list and invoice print view tests in `frontend/src/app/features/billing-payments/invoice-list-page.component.spec.ts`
- [X] T060 [P] [US5] Add Angular invoice detail print layout tests in `frontend/src/app/features/billing-payments/invoice-view-page.component.spec.ts`

### Implementation for User Story 5

- [X] T061 [US5] Implement invoice detail and payment snapshot query in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T062 [US5] Implement paged invoice list query with date/status/billing/search filters in `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [X] T063 [US5] Map invoice detail and list DTOs in `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [X] T064 [US5] Expose invoice detail and invoice list endpoints in `src/AtithiSuite.API/Controllers/CheckoutController.cs`
- [X] T065 [US5] Add invoice list and invoice view routes in `frontend/src/app/features/billing-payments/billing-payments.routes.ts`
- [X] T066 [US5] Implement invoice list filters, totals, actions, and rows in `frontend/src/app/features/billing-payments/invoice-list-page.component.ts`
- [X] T067 [US5] Implement invoice view, tax/payment tables, browser print, and download action in `frontend/src/app/features/billing-payments/invoice-view-page.component.ts`
- [X] T068 [US5] Add Billing & Payments invoice menu entries in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T069 [US5] Add invoice admin feature metadata in `frontend/src/app/features/admin/admin-feature.config.ts`

**Checkpoint**: Issued invoices can be searched, opened, printed, and browser-downloaded independently.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Final hardening, documentation, and release checks that span all checkout/invoice stories.

- [X] T070 [P] Update quickstart verification notes in `specs/026-checkout-invoice/quickstart.md`
- [X] T071 [P] Update API contract notes in `specs/026-checkout-invoice/contracts/checkout-invoice.md`
- [X] T072 [P] Add production data migration notes for `HotelNumberSequences` invoice setup in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T073 [P] Review checkout/invoice authorization policies and role mapping in `src/AtithiSuite.API/Program.cs`
- [X] T074 Run backend build verification with `dotnet build atithi-suite.slnx`
- [X] T075 Run checkout-focused API tests with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter "Checkout"`
- [X] T076 Run Angular development build with `npm run build -- --configuration development` from `frontend/package.json`
- [X] T077 Resolve or document production Angular style budget blocker in `frontend/angular.json`
- [X] T078 Run full quickstart validation from `specs/026-checkout-invoice/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup; blocks all stories.
- **US1 Departures (Phase 3)**: Depends on Foundational.
- **US2 Readiness (Phase 4)**: Depends on Foundational; can be implemented independently from US1 by direct booking route.
- **US3 Invoice Preview (Phase 5)**: Depends on Foundational and readiness summary types.
- **US4 Confirm Checkout (Phase 6)**: Depends on Foundational and invoice preview line/tax generation helpers.
- **US5 Invoice List/View/Print (Phase 7)**: Depends on invoice schema and can use seeded issued invoice data if US4 is not complete.
- **Polish (Phase 8)**: Depends on desired user stories being complete.

### User Story Dependencies

- **US1 (P1)**: Earliest MVP entry point and independently demoable.
- **US2 (P1)**: Can start after Foundational; recommended after US1 for natural UI flow.
- **US3 (P1)**: Can start after US2 DTO/readiness work.
- **US4 (P1)**: Recommended after US3 because it reuses invoice line/tax generation.
- **US5 (P2)**: Can start after Foundational using seeded invoices; full demo follows US4.

### Within Each User Story

- Write contract and tests first.
- Implement repository behavior before application mapping.
- Expose controller endpoint after service contract is stable.
- Implement Angular service consumption before page-level UX.
- Complete independent test criteria before moving to the next story.

---

## Parallel Opportunities

- **Setup**: T002, T003, T004, and T005 can run in parallel.
- **Foundation**: T007, T008, and T014 can run in parallel after T006 is understood.
- **US1**: T016, T017, T018, and T019 can run in parallel; T023, T024, T025, and T026 touch different frontend files.
- **US2**: T027, T028, and T029 can run in parallel.
- **US3**: T035, T036, and T037 can run in parallel.
- **US4**: T043, T044, T045, and T046 can run in parallel; repository substeps T047-T052 should remain sequential.
- **US5**: T056-T060 can run in parallel; T066, T067, T068, and T069 touch separate frontend files.
- **Polish**: T070, T071, T072, and T073 can run in parallel.

### Example Parallel Commands

```powershell
# US1 test prep in separate workstreams
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter "CheckoutInvoiceOpenApiTests"
npm test -- --include frontend/src/app/features/check-in/departures-page.component.spec.ts
```

```powershell
# US5 frontend implementation split
npm test -- --include frontend/src/app/features/billing-payments/invoice-list-page.component.spec.ts
npm test -- --include frontend/src/app/features/billing-payments/invoice-view-page.component.spec.ts
```

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 departures so staff can find checkout candidates.
3. Complete US2 readiness so checkout blockers are visible.
4. Complete US3 invoice preview and US4 confirm checkout as the transactional MVP.
5. Validate the full checkout lifecycle with `quickstart.md`.

### Incremental Delivery

1. Deliver US1 as a read-only operational queue.
2. Add US2 as a safe checkout review workspace.
3. Add US3 as non-mutating invoice preview.
4. Add US4 as the transactional checkout commit.
5. Add US5 as post-checkout invoice search and print.

### Suggested MVP Scope

US1 through US4 form the true checkout MVP: departures, readiness review, invoice preview, and transactional checkout. US5 is the first post-MVP operational slice for billing/accounts.

---

## Notes

- `[P]` tasks are safe to parallelize because they touch separate files or are read/test preparation.
- All checkout business rules must remain backend-authoritative.
- Invoice preview must not generate or reserve invoice numbers.
- Confirm checkout must be one transaction and update invoice, folio, booking, assignments, rooms, and histories together.
- Browser print is acceptable for MVP invoice download/print behavior.

