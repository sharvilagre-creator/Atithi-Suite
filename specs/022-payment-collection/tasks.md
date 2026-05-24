# Tasks: Payment Collection

**Input**: Design documents from `/specs/022-payment-collection/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/payment-collection.md](./contracts/payment-collection.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite Constitution. Backend features require unit/integration tests, API features require OpenAPI contract updates, and Angular features require service, UI, validation, and error-handling tests where applicable.

**Organization**: Tasks are grouped by user story so each story can be implemented and validated independently.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Create the shared payment module scaffolding, schema baseline, and route/menu entry points.

- [X] T001 Verify existing `BookingPayments`, `Bookings`, `PaymentMethods`, and `HotelNumberSequences` schema support against Payment Collection requirements in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T002 Add missing payment indexes for hotel/date, method/status, transaction reference, balance due, and refund due queries in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T003 Add or verify `Receipt` and `Refund` sequence seed guidance for `HotelNumberSequences` in `database/AtithiSuite_V1 database entire schema_and_data.sql`
- [X] T004 [P] Create booking payment DTO scaffold in `src/AtithiSuite.Application/DTOs/Booking/BookingPaymentDtos.cs`
- [X] T005 [P] Create booking payment repository interface scaffold in `src/AtithiSuite.Core/Interfaces/IBookingPaymentRepository.cs`
- [X] T006 [P] Create booking payment service scaffold in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T007 [P] Create booking payment repository scaffold in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T008 Register `IBookingPaymentRepository` and `BookingPaymentService` in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T009 Add payment route placeholders to `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T010 Add hotel/payment route placeholders to `src/AtithiSuite.API/Controllers/PaymentsController.cs`
- [X] T011 [P] Create Angular payment models scaffold in `frontend/src/app/core/models/booking-payment.model.ts`
- [X] T012 [P] Create Angular payment service scaffold in `frontend/src/app/core/services/booking-payment.service.ts`
- [X] T013 [P] Create Billing & Payments feature folder shell in `frontend/src/app/features/billing-payments/billing-payments.routes.ts`
- [X] T014 Add Billing & Payments navigation shell entries in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T015 Add Billing & Payments route registration in `frontend/src/app/app.routes.ts`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared rules, permissions, sequence generation, and test data used by all payment stories.

**CRITICAL**: No user story work can begin until this phase is complete.

- [X] T016 Add payment permission constants and role mapping for `payment.view`, `payment.collect`, `payment.refund`, `payment.print-receipt`, `payment.send-receipt`, `payment.cancel-pending`, `payment.adjust`, and `payment.export` in `src/AtithiSuite.Application/DTOs/Booking/BookingPaymentDtos.cs`
- [X] T017 Implement shared payment method transaction-reference rule helper in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T018 Implement shared booking payment status recalculation helper in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T019 Implement receipt number generation contract for `Receipt` and `Refund` sequence types in `src/AtithiSuite.Core/Interfaces/IBookingPaymentRepository.cs`
- [X] T020 Implement locked `HotelNumberSequences` receipt/refund generation in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T021 Implement shared hotel-scope and RowVersion loading query for payment mutations in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T022 Implement payment status history insert helper for financial status changes in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [ ] T023 [P] Add payment test data builders for bookings, methods, sequences, and payments in `tests/AtithiSuite.API.Tests/TestSupport/BookingPaymentTestData.cs`
- [ ] T024 [P] Add backend unit tests for payment method reference and status recalculation rules in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentRuleTests.cs`
- [ ] T025 [P] Add OpenAPI test scaffolding for payment endpoints in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentOpenApiTests.cs`
- [ ] T026 [P] Add Angular payment service test scaffold in `frontend/src/app/core/services/booking-payment.service.spec.ts`
- [ ] T027 [P] Add Angular billing payment test utilities in `frontend/src/app/features/billing-payments/billing-payments.test-helpers.ts`

**Checkpoint**: Foundation ready - user story implementation can now begin in priority order or in parallel by separate owners.

---

## Phase 3: User Story 1 - Collect Booking Payment From Booking View (Priority: P1)

**Goal**: Staff can open a booking's Payments tab, review payment summary, collect advance/balance payment, and receive a receipt number.

**Independent Test**: Seed confirmed, pending-payment, hold, and checked-in bookings with balances; post valid and invalid payment requests and verify `BookingPayments`, `Bookings.PaidAmount`, `Bookings.BalanceAmount`, `Bookings.PaymentStatus`, and receipt number commit atomically.

### Tests and Contracts for User Story 1

- [ ] T028 [P] [US1] Add backend integration tests for `GET /api/v1/bookings/{bookingId}/payment-summary` in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentSummaryTests.cs`
- [ ] T029 [P] [US1] Add backend integration tests for successful cash and UPI collection in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentCollectionTests.cs`
- [ ] T030 [P] [US1] Add backend integration tests for stale RowVersion, missing digital reference, excessive amount, invalid currency, inactive method, and blocked status in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentCollectionTests.cs`
- [ ] T031 [P] [US1] Add OpenAPI contract assertions for payment summary and collect payment endpoints in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentOpenApiTests.cs`
- [ ] T032 [P] [US1] Add Angular service tests for payment summary and collect payment calls in `frontend/src/app/core/services/booking-payment.service.spec.ts`
- [ ] T033 [P] [US1] Add Angular dialog validation tests for payment mode reference requirements in `frontend/src/app/features/billing-payments/collect-payment-dialog.component.spec.ts`
- [ ] T034 [P] [US1] Add Booking Detail Payments tab tests for summary rendering and Collect Payment visibility in `frontend/src/app/features/booking-operations/booking-detail-page.component.spec.ts`

### Implementation for User Story 1

- [X] T035 [P] [US1] Add `PaymentSummary`, `CollectPaymentRequest`, and `CollectPaymentResponse` DTOs in `src/AtithiSuite.Application/DTOs/Booking/BookingPaymentDtos.cs`
- [X] T036 [US1] Implement payment summary query in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T037 [US1] Implement collect payment transaction with receipt sequence, `BookingPayments` insert, booking totals update, and status history in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T038 [US1] Implement collect payment validation and orchestration in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T039 [US1] Add payment summary and collect payment endpoints to `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [ ] T040 [US1] Update OpenAPI metadata, response types, auth requirements, and error responses for US1 endpoints in `src/AtithiSuite.API/Program.cs`
- [X] T041 [US1] Implement Angular payment summary and collect payment methods in `frontend/src/app/core/services/booking-payment.service.ts`
- [X] T042 [US1] Implement collect payment dialog UI and validation in `frontend/src/app/features/billing-payments/collect-payment-dialog.component.ts`
- [ ] T043 [US1] Enhance Booking Detail Payments tab with summary, Collect Payment action, reload behavior, and receipt modal trigger in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`

**Checkpoint**: User Story 1 is functional and independently testable from Booking View.

---

## Phase 4: User Story 2 - View Booking Payment History And Receipts (Priority: P1)

**Goal**: Staff can view booking-level payment history and open/print/download payment, advance, and refund receipts without generating a final invoice.

**Independent Test**: Seed booking payments with multiple types, directions, statuses, methods, and references; call history and receipt endpoints and verify filtering, ordering, totals, receipt payloads, and `isTaxInvoice = false`.

### Tests and Contracts for User Story 2

- [ ] T044 [P] [US2] Add backend integration tests for booking payment history ordering and paid-amount exclusions in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentHistoryTests.cs`
- [ ] T045 [P] [US2] Add backend integration tests for payment receipt projection and `isTaxInvoice = false` in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentReceiptTests.cs`
- [ ] T046 [P] [US2] Add OpenAPI contract assertions for booking payments and payment receipt endpoints in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentOpenApiTests.cs`
- [ ] T047 [P] [US2] Add Angular payment history and receipt service tests in `frontend/src/app/core/services/booking-payment.service.spec.ts`
- [ ] T048 [P] [US2] Add receipt dialog print/download behavior tests in `frontend/src/app/features/billing-payments/payment-receipt-dialog.component.spec.ts`
- [ ] T049 [P] [US2] Add Booking Detail payment history grid tests in `frontend/src/app/features/booking-operations/booking-detail-page.component.spec.ts`

### Implementation for User Story 2

- [X] T050 [P] [US2] Add `BookingPaymentHistoryItem` and `PaymentReceipt` DTOs in `src/AtithiSuite.Application/DTOs/Booking/BookingPaymentDtos.cs`
- [X] T051 [US2] Implement booking payment history query in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T052 [US2] Implement payment receipt projection query in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T053 [US2] Implement history and receipt service methods with receipt type mapping in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T054 [US2] Add booking payments endpoint to `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T055 [US2] Add payment receipt endpoint to `src/AtithiSuite.API/Controllers/PaymentsController.cs`
- [X] T056 [US2] Implement Angular payment history and receipt service methods in `frontend/src/app/core/services/booking-payment.service.ts`
- [X] T057 [US2] Implement receipt dialog with print and simple download behavior in `frontend/src/app/features/billing-payments/payment-receipt-dialog.component.ts`
- [ ] T058 [US2] Render payment history grid and receipt actions in Booking Detail Payments tab in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`

**Checkpoint**: User Story 2 is functional and independently testable from Booking View and receipt endpoint.

---

## Phase 5: User Story 3 - Payment Collection List For Balance Due Bookings (Priority: P1)

**Goal**: Staff can open Billing & Payments -> Payment Collection, find bookings with collectible balances, and start collection from the queue.

**Independent Test**: Seed hotel bookings across statuses, payment statuses, dates, guest names, and mobile numbers; query due bookings and verify only eligible hotel-scoped records with balances appear.

### Tests and Contracts for User Story 3

- [ ] T059 [P] [US3] Add backend integration tests for `GET /api/v1/hotels/{hotelId}/payments/bookings-due` filters and hotel scope in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentDueListTests.cs`
- [ ] T060 [P] [US3] Add backend integration tests for Cancelled/NoShow collectible-balance exception cases in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentDueListTests.cs`
- [ ] T061 [P] [US3] Add OpenAPI contract assertions for due bookings endpoint in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentOpenApiTests.cs`
- [ ] T062 [P] [US3] Add Angular service tests for due booking filters in `frontend/src/app/core/services/booking-payment.service.spec.ts`
- [ ] T063 [P] [US3] Add Payment Collection page filter, grid, and Collect action tests in `frontend/src/app/features/billing-payments/payment-collection-page.component.spec.ts`

### Implementation for User Story 3

- [X] T064 [P] [US3] Add `BookingPaymentDueFilter` and `BookingPaymentDueItem` DTOs in `src/AtithiSuite.Application/DTOs/Booking/BookingPaymentDtos.cs`
- [X] T065 [US3] Implement due bookings query with status, date, search, balance, and hotel-scope filters in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T066 [US3] Implement due bookings service method and collection eligibility rules in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T067 [US3] Add bookings-due endpoint to `src/AtithiSuite.API/Controllers/PaymentsController.cs`
- [X] T068 [US3] Implement due booking filters in Angular payment service in `frontend/src/app/core/services/booking-payment.service.ts`
- [X] T069 [US3] Implement Payment Collection page with filters, grid, and collect dialog integration in `frontend/src/app/features/billing-payments/payment-collection-page.component.ts`
- [X] T070 [US3] Wire Payment Collection route and navigation entry in `frontend/src/app/features/billing-payments/billing-payments.routes.ts`

**Checkpoint**: User Story 3 is functional and independently testable from Billing & Payments -> Payment Collection.

---

## Phase 6: User Story 4 - Process Refund Due (Priority: P1)

**Goal**: Authorized staff can list refund-due bookings, process partial or full refunds, and receive refund receipt numbers.

**Independent Test**: Seed cancelled/no-show bookings with `RefundDueAmount`; process partial and full refunds and verify outgoing `BookingPayments` rows, refund receipt numbers, reduced refund due amount, and payment status transitions.

### Tests and Contracts for User Story 4

- [ ] T071 [P] [US4] Add backend integration tests for refund due list filters and hotel scope in `tests/AtithiSuite.API.Tests/NewReservation/BookingRefundProcessingTests.cs`
- [ ] T072 [P] [US4] Add backend integration tests for full refund, partial refund, excessive refund, missing digital reference, missing permission, and stale RowVersion in `tests/AtithiSuite.API.Tests/NewReservation/BookingRefundProcessingTests.cs`
- [ ] T073 [P] [US4] Add OpenAPI contract assertions for refund due, process refund, and booking refunds endpoints in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentOpenApiTests.cs`
- [ ] T074 [P] [US4] Add Angular service tests for refund due and process refund calls in `frontend/src/app/core/services/booking-payment.service.spec.ts`
- [ ] T075 [P] [US4] Add Refund Due page and Process Refund dialog validation tests in `frontend/src/app/features/billing-payments/refund-due-page.component.spec.ts`
- [ ] T076 [P] [US4] Add Process Refund dialog reference and amount validation tests in `frontend/src/app/features/billing-payments/process-refund-dialog.component.spec.ts`

### Implementation for User Story 4

- [X] T077 [P] [US4] Add `RefundDueBooking`, `ProcessRefundRequest`, `ProcessRefundResponse`, and `BookingRefundHistoryItem` DTOs in `src/AtithiSuite.Application/DTOs/Booking/BookingPaymentDtos.cs`
- [X] T078 [US4] Implement refund due list query with cancellation/no-show charge lookup in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T079 [US4] Implement process refund transaction with refund sequence, outgoing `BookingPayments` insert, refund due update, and status history in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T080 [US4] Implement refund validation and orchestration in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T081 [US4] Add refund due endpoint to `src/AtithiSuite.API/Controllers/PaymentsController.cs`
- [X] T082 [US4] Add process refund and booking refunds endpoints to `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T083 [US4] Implement refund due and process refund service methods in `frontend/src/app/core/services/booking-payment.service.ts`
- [X] T084 [US4] Implement Refund Due page with filters, grid, and process action in `frontend/src/app/features/billing-payments/refund-due-page.component.ts`
- [X] T085 [US4] Implement Process Refund dialog with reference, amount, RowVersion, and receipt modal handling in `frontend/src/app/features/billing-payments/process-refund-dialog.component.ts`
- [ ] T086 [US4] Add Process Refund action visibility to Booking Detail Payments tab in `frontend/src/app/features/booking-operations/booking-detail-page.component.ts`

**Checkpoint**: User Story 4 is functional and independently testable from Billing & Payments -> Refund Due and Booking View.

---

## Phase 7: User Story 5 - Payment History Screen (Priority: P2)

**Goal**: Accounting staff can filter hotel-level payment history by date, type, method, status, direction, booking, guest, mobile, receipt, and transaction reference.

**Independent Test**: Seed payments across hotels, dates, methods, statuses, and guests; verify filters and paging return only authorized hotel-scoped rows.

### Tests and Contracts for User Story 5

- [ ] T087 [P] [US5] Add backend integration tests for hotel payment history filters, paging, direction, receipt number, transaction reference, and hotel scope in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentHistoryTests.cs`
- [ ] T088 [P] [US5] Add OpenAPI contract assertions for hotel payment history endpoint in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentOpenApiTests.cs`
- [ ] T089 [P] [US5] Add Angular service tests for hotel payment history filters in `frontend/src/app/core/services/booking-payment.service.spec.ts`
- [ ] T090 [P] [US5] Add Payment History page filter, grid, and receipt action tests in `frontend/src/app/features/billing-payments/payment-history-page.component.spec.ts`

### Implementation for User Story 5

- [X] T091 [P] [US5] Add `PaymentHistoryFilter` and `HotelPaymentHistoryItem` DTOs in `src/AtithiSuite.Application/DTOs/Booking/BookingPaymentDtos.cs`
- [X] T092 [US5] Implement hotel payment history query with filters and paging in `src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs`
- [X] T093 [US5] Implement hotel payment history service method in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T094 [US5] Add hotel payment history endpoint to `src/AtithiSuite.API/Controllers/PaymentsController.cs`
- [X] T095 [US5] Implement hotel payment history service call in `frontend/src/app/core/services/booking-payment.service.ts`
- [X] T096 [US5] Implement Payment History page with filters, grid, receipt action, and empty/error states in `frontend/src/app/features/billing-payments/payment-history-page.component.ts`
- [X] T097 [US5] Wire Payment History route and navigation entry in `frontend/src/app/features/billing-payments/billing-payments.routes.ts`

**Checkpoint**: User Story 5 is functional and independently testable from Billing & Payments -> Payment History.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Hardening, consistency, operations, and final verification across all payment stories.

- [X] T098 [P] Add send-receipt placeholder endpoint with controlled `202` or not-implemented behavior in `src/AtithiSuite.API/Controllers/PaymentsController.cs`
- [ ] T099 [P] Add send-receipt contract tests in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentOpenApiTests.cs`
- [ ] T100 [P] Add permission and forbidden-response tests for all payment endpoints in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentAuthorizationTests.cs`
- [ ] T101 Add structured logging for collection/refund validation failures, rollbacks, sequence conflicts, and receipt retrieval in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T102 Add operational notes for monitoring and rollback outcomes to `specs/022-payment-collection/quickstart.md`
- [ ] T103 [P] Run backend payment tests and record command in `specs/022-payment-collection/quickstart.md`
- [ ] T104 [P] Run Angular payment tests and record command in `specs/022-payment-collection/quickstart.md`
- [X] T105 [P] Run frontend build and record command in `specs/022-payment-collection/quickstart.md`
- [ ] T106 Verify all payment endpoints document `400`, `401`, `403`, `404`, and `409` responses in `tests/AtithiSuite.API.Tests/NewReservation/BookingPaymentOpenApiTests.cs`
- [X] T107 Review Payment Collection module for final-invoice leakage and remove any invoice/tax-invoice behavior from `frontend/src/app/features/billing-payments/payment-receipt-dialog.component.ts`
- [X] T108 Review successful payment immutability and ensure direct edit/delete actions are absent from `src/AtithiSuite.API/Controllers/PaymentsController.cs`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion - blocks all user stories.
- **User Stories (Phase 3+)**: All depend on Foundational completion.
- **Polish (Phase 8)**: Depends on all selected user stories being complete.

### User Story Dependencies

- **US1 Collect Booking Payment From Booking View (P1)**: Start after Foundation. This is the MVP and unlocks payment collection from booking detail.
- **US2 View Booking Payment History And Receipts (P1)**: Start after Foundation; works best after US1 because it displays collected payments, but can be built against seeded rows independently.
- **US3 Payment Collection List For Balance Due Bookings (P1)**: Start after Foundation; can reuse US1 collect dialog when available.
- **US4 Process Refund Due (P1)**: Start after Foundation and after cancellation/no-show refund due data exists.
- **US5 Payment History Screen (P2)**: Start after Foundation; can be implemented after US2 receipt projection to reuse receipt actions.

### Within Each User Story

- Write tests and OpenAPI assertions first.
- Add/extend DTOs before service/controller use.
- Implement repository queries/transactions before service orchestration.
- Implement backend validation before Angular consumption.
- Add Angular service calls before components.
- Validate each checkpoint independently before continuing.

### Parallel Opportunities

- T004-T007 and T011-T013 can run in parallel after schema verification starts.
- T023-T027 can run in parallel because they create separate test/helper files.
- Within US1, T028-T034 can run in parallel before implementation.
- Within US2, T044-T049 can run in parallel before implementation.
- Within US3, T059-T063 can run in parallel before implementation.
- Within US4, T071-T076 can run in parallel before implementation.
- Within US5, T087-T090 can run in parallel before implementation.
- US2, US3, US4, and US5 can be staffed in parallel after Foundation if owners coordinate shared files `BookingPaymentDtos.cs`, `BookingPaymentService.cs`, `BookingPaymentRepository.cs`, and `booking-payment.service.ts`.

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 Setup.
2. Complete Phase 2 Foundation.
3. Complete Phase 3 US1 Collect Booking Payment From Booking View.
4. Validate US1 with backend integration tests and Booking View manual smoke.
5. Add US2 receipts/history so collected payments are auditable.

### Incremental Delivery

1. US1: Booking View collection and payment status updates.
2. US2: Booking payment history and receipts.
3. US3: Payment Collection due-booking queue.
4. US4: Refund Due and Process Refund.
5. US5: Hotel-level Payment History.

### Validation Commands

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "BookingPayment|PaymentCollection|BookingRefund"
Set-Location frontend
npm test -- --watch=false
npm run build
```

## Notes

- `[P]` tasks touch different files or can be completed before same-file integration begins.
- `[US#]` labels map directly to user stories in [spec.md](./spec.md).
- Every successful payment/refund must be immutable in MVP.
- Payment receipts, advance receipts, and refund receipts are allowed; final tax invoices are explicitly out of scope.
- Commit after each task or logical group once local validation passes.
