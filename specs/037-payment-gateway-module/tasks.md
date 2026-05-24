# Tasks: Payment Gateway Module

**Input**: Design documents from `C:\Data\GitRepos\Atithi-Suite\specs\037-payment-gateway-module\`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/payment-gateway.openapi.yaml`, `quickstart.md`

**Tests**: Required by the feature specification and constitution for backend business rules, API/OpenAPI coverage, and Angular admin/customer flows.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after the shared foundation is complete.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and has no dependency on an incomplete task.
- **[Story]**: User story label, used only in user-story phases.
- Every task includes exact file paths.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish feature artifacts, contracts, and project locations.

- [X] T001 Update the active feature pointer in `.specify/feature.json`
- [X] T002 [P] Finalize the implementation plan in `specs/037-payment-gateway-module/plan.md`
- [X] T003 [P] Finalize provider and webhook research decisions in `specs/037-payment-gateway-module/research.md`
- [X] T004 [P] Finalize the payment gateway data model in `specs/037-payment-gateway-module/data-model.md`
- [X] T005 [P] Finalize the API contract in `specs/037-payment-gateway-module/contracts/payment-gateway.openapi.yaml`
- [X] T006 [P] Finalize validation and rollback instructions in `specs/037-payment-gateway-module/quickstart.md`
- [X] T007 [P] Confirm Angular SCSS support and dependency availability in `frontend/package.json`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared data, contracts, permissions, DI, and route surfaces required by every story.

**CRITICAL**: No user story work should start until this phase is complete.

- [X] T008 Create payment gateway repository contracts and records in `src/AtithiSuite.Core/Interfaces/IPaymentGatewayRepository.cs`
- [X] T009 [P] Create payment gateway DTOs and API response contracts in `src/AtithiSuite.Application/DTOs/Payments/PaymentGatewayDtos.cs`
- [X] T010 [P] Extend customer booking payment DTOs in `src/AtithiSuite.Application/DTOs/Customer/CustomerBookingDtos.cs`
- [X] T011 Create provider/settings/session/event/refund schema and seed data in `src/AtithiSuite.Infrastructure/Persistence/Sql/Payments/payment-gateway-module.sql`
- [X] T012 Add payment gateway permission constants in `src/AtithiSuite.API/Auth/ProductionPermissionConstants.cs`
- [X] T013 Register payment gateway repository, provider factory, Razorpay provider, and application service in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T014 Register payment gateway application service in `src/AtithiSuite.API/Program.cs`
- [X] T015 [P] Add Angular payment gateway model types in `frontend/src/app/core/models/payment-gateway.model.ts`
- [X] T016 [P] Add Angular payment gateway HTTP service in `frontend/src/app/core/services/payment-gateway.service.ts`
- [X] T017 [P] Add backend OpenAPI coverage tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayOpenApiTests.cs`
- [X] T018 [P] Add SQL script safety tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewaySqlScriptTests.cs`

**Checkpoint**: Foundation ready. User story implementation can proceed in priority order or in parallel where files do not conflict.

---

## Phase 3: User Story 1 - Customer Pays For Online Booking (Priority: P1)

**Goal**: Customer creates a PayNow booking hold, receives a backend-created gateway order/session, and booking confirmation happens only after verified backend webhook processing.

**Independent Test**: Create a PayNow booking, simulate a verified successful webhook with matching amount/currency/order/payment id, and verify exactly one BookingPayments row, one receipt, Paid session, and Confirmed booking.

### Tests and Contracts for User Story 1

- [X] T019 [P] [US1] Add amount subunit conversion unit tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayAmountTests.cs`
- [X] T020 [P] [US1] Add online booking payment-session integration tests in `tests/AtithiSuite.API.Tests/PaymentGateway/CustomerOnlineBookingPaymentTests.cs`
- [X] T021 [P] [US1] Add verified webhook success and duplicate webhook tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayWebhookTests.cs`
- [X] T022 [P] [US1] Add browser callback does-not-confirm booking tests in `tests/AtithiSuite.API.Tests/PaymentGateway/CustomerPaymentStatusTests.cs`
- [X] T023 [P] [US1] Add Razorpay signature verification tests in `tests/AtithiSuite.API.Tests/PaymentGateway/RazorpayPaymentGatewayServiceTests.cs`
- [X] T024 [P] [US1] Add customer checkout/status Angular tests in `frontend/src/app/features/booking/booking-confirmation.component.spec.ts`

### Implementation for User Story 1

- [X] T025 [US1] Implement provider-neutral `IPaymentGatewayService` and orchestration in `src/AtithiSuite.Application/Services/PaymentGatewayService.cs`
- [X] T026 [P] [US1] Implement Razorpay-compatible order and signature adapter in `src/AtithiSuite.Infrastructure/Payments/RazorpayPaymentGatewayService.cs`
- [X] T027 [P] [US1] Implement gateway factory dispatch in `src/AtithiSuite.Infrastructure/Payments/PaymentGatewayFactory.cs`
- [X] T028 [US1] Implement payment session creation and provider order persistence in `src/AtithiSuite.Infrastructure/Repositories/PaymentGatewayRepository.cs`
- [X] T029 [US1] Implement idempotent webhook success transaction and BookingPayments insert in `src/AtithiSuite.Infrastructure/Repositories/PaymentGatewayRepository.cs`
- [X] T030 [US1] Implement PayNow hold and payment-session orchestration in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T031 [US1] Expose online booking, session lookup, and status polling endpoints in `src/AtithiSuite.API/Controllers/CustomerBookingsController.cs`
- [X] T032 [US1] Expose raw-body public webhook processing in `src/AtithiSuite.API/Controllers/PaymentWebhooksController.cs`
- [X] T033 [US1] Queue booking confirmed and payment received notifications in `src/AtithiSuite.Application/Services/PaymentGatewayService.cs`
- [X] T034 [US1] Wire PayNow checkout options into customer booking flow in `frontend/src/app/features/booking/booking.component.ts`
- [X] T035 [US1] Implement payment verification polling state in `frontend/src/app/features/booking/booking-confirmation.component.ts`

**Checkpoint**: User Story 1 works independently and does not trust browser redirects or frontend amount values.

---

## Phase 4: User Story 2 - Payment Failure, Retry, And Hold Expiry (Priority: P1)

**Goal**: Failed payments can be retried while the booking hold is valid, and unpaid expired holds release inventory and expire sessions.

**Independent Test**: Simulate a failed webhook, retry before expiry, then run hold expiry after the expiry timestamp and verify booking/session status plus inventory release.

### Tests and Contracts for User Story 2

- [X] T036 [P] [US2] Add payment failure webhook tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayFailureTests.cs`
- [X] T037 [P] [US2] Add retry session and one-active-session tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayRetryTests.cs`
- [X] T038 [P] [US2] Add hold expiry background job tests in `tests/AtithiSuite.API.Tests/PaymentGateway/BookingPaymentHoldExpiryJobTests.cs`
- [X] T039 [P] [US2] Add customer retry UI tests in `frontend/src/app/features/booking/booking-detail.component.spec.ts`

### Implementation for User Story 2

- [X] T040 [US2] Implement failed webhook state handling in `src/AtithiSuite.Application/Services/PaymentGatewayService.cs`
- [X] T041 [US2] Implement retry session creation and active-session cancellation in `src/AtithiSuite.Infrastructure/Repositories/PaymentGatewayRepository.cs`
- [X] T042 [US2] Implement unpaid hold/session expiry and status history updates in `src/AtithiSuite.Infrastructure/Repositories/PaymentGatewayRepository.cs`
- [X] T043 [US2] Wire `BookingPaymentHoldExpiryJob` to payment hold expiry logic in `src/AtithiSuite.Infrastructure/BackgroundJobs/ProductionReadinessJobs.cs`
- [X] T044 [US2] Expose retry payment session endpoint behavior in `src/AtithiSuite.API/Controllers/CustomerBookingsController.cs`
- [X] T045 [US2] Add customer retry action and expired-hold messaging in `frontend/src/app/features/booking/booking-detail.component.ts`
- [X] T046 [US2] Queue payment failed and booking hold expired notifications in `src/AtithiSuite.Application/Services/PaymentGatewayService.cs`

**Checkpoint**: User Story 2 works independently and prevents stranded holds or duplicate active payment sessions.

---

## Phase 5: User Story 3 - Admin Operates Gateway Records (Priority: P2)

**Goal**: Admin, manager, and accountant users can view sessions/events, manage settings with secret references only, and reconcile one payment session.

**Independent Test**: With permissions, list/filter sessions and events, save gateway settings without plain secrets, view event payload, and run manual reconciliation safely.

### Tests and Contracts for User Story 3

- [X] T047 [P] [US3] Add admin payment session endpoint tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayAdminSessionTests.cs`
- [X] T048 [P] [US3] Add gateway event endpoint and payload tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayAdminEventTests.cs`
- [X] T049 [P] [US3] Add gateway settings permission and secret-reference tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewaySettingsTests.cs`
- [X] T050 [P] [US3] Add reconciliation API tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayReconciliationTests.cs`
- [X] T051 [P] [US3] Add Angular service tests in `frontend/src/app/core/services/payment-gateway.service.spec.ts`
- [X] T052 [P] [US3] Add online payment sessions UI tests in `frontend/src/app/features/billing-payments/online-payment-sessions-page.component.spec.ts`
- [X] T053 [P] [US3] Add gateway events UI tests in `frontend/src/app/features/billing-payments/payment-gateway-events-page.component.spec.ts`
- [X] T054 [P] [US3] Add gateway settings UI tests in `frontend/src/app/features/billing-payments/payment-gateway-settings-page.component.spec.ts`

### Implementation for User Story 3

- [X] T055 [US3] Implement admin providers/settings/sessions/events/reconcile endpoints in `src/AtithiSuite.API/Controllers/PaymentGatewayAdminController.cs`
- [X] T056 [US3] Implement settings list/save repository operations in `src/AtithiSuite.Infrastructure/Repositories/PaymentGatewayRepository.cs`
- [X] T057 [US3] Implement admin session/event list and event detail repository operations in `src/AtithiSuite.Infrastructure/Repositories/PaymentGatewayRepository.cs`
- [X] T058 [US3] Implement manual reconciliation service logic in `src/AtithiSuite.Application/Services/PaymentGatewayService.cs`
- [X] T059 [US3] Add Billing & Payments gateway routes in `frontend/src/app/features/billing-payments/billing-payments.routes.ts`
- [X] T060 [US3] Add gateway permissions to admin billing route guard in `frontend/src/app/app.routes.ts`
- [X] T061 [US3] Add gateway menu entries under Billing & Payments in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T062 [US3] Implement Online Payment Sessions admin page in `frontend/src/app/features/billing-payments/online-payment-sessions-page.component.ts`
- [X] T063 [US3] Add mobile/tablet/desktop/large SCSS for sessions page in `frontend/src/app/features/billing-payments/online-payment-sessions-page.component.scss`
- [X] T064 [US3] Implement Payment Gateway Events admin page in `frontend/src/app/features/billing-payments/payment-gateway-events-page.component.ts`
- [X] T065 [US3] Add mobile/tablet/desktop/large SCSS for events page in `frontend/src/app/features/billing-payments/payment-gateway-events-page.component.scss`
- [X] T066 [US3] Implement Payment Gateway Settings admin page in `frontend/src/app/features/billing-payments/payment-gateway-settings-page.component.ts`
- [X] T067 [US3] Add mobile/tablet/desktop/large SCSS for settings page in `frontend/src/app/features/billing-payments/payment-gateway-settings-page.component.scss`

**Checkpoint**: User Story 3 works independently and never exposes provider secrets to frontend or logs.

---

## Phase 6: User Story 4 - Refund Processing (Priority: P3)

**Goal**: Admin/accountant users can request online refunds to the original gateway payment method and track asynchronous refund status.

**Independent Test**: Create a refund request against a paid gateway payment, verify PaymentGatewayRefunds state, permission enforcement, provider call, and outgoing BookingPayments behavior when safely accepted or confirmed.

### Tests and Contracts for User Story 4

- [X] T068 [P] [US4] Add refund permission tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayRefundPermissionTests.cs`
- [X] T069 [P] [US4] Add refund request and provider response tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayRefundTests.cs`
- [X] T070 [P] [US4] Add refund OpenAPI contract tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayRefundOpenApiTests.cs`
- [X] T071 [P] [US4] Add refund UI integration tests in `frontend/src/app/features/billing-payments/process-refund-dialog.component.spec.ts`

### Implementation for User Story 4

- [X] T072 [US4] Add refund request and response DTOs in `src/AtithiSuite.Application/DTOs/Payments/PaymentGatewayDtos.cs`
- [X] T073 [US4] Implement refund repository operations in `src/AtithiSuite.Infrastructure/Repositories/PaymentGatewayRepository.cs`
- [X] T074 [US4] Implement Razorpay-compatible refund creation in `src/AtithiSuite.Infrastructure/Payments/RazorpayPaymentGatewayService.cs`
- [X] T075 [US4] Implement refund application workflow and async status handling in `src/AtithiSuite.Application/Services/PaymentGatewayService.cs`
- [X] T076 [US4] Expose admin/accountant refund endpoints in `src/AtithiSuite.API/Controllers/PaymentGatewayAdminController.cs`
- [X] T077 [US4] Insert outgoing BookingPayments for safely accepted or confirmed refunds in `src/AtithiSuite.Infrastructure/Repositories/PaymentGatewayRepository.cs`
- [X] T078 [US4] Wire online refund action into refund due UI in `frontend/src/app/features/billing-payments/process-refund-dialog.component.ts`
- [X] T079 [US4] Queue refund processed notifications in `src/AtithiSuite.Application/Services/PaymentGatewayService.cs`

**Checkpoint**: User Story 4 works independently and refund processing is permission-protected and auditable.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Strengthen security, tests, docs, and production readiness across all stories.

- [X] T080 [P] Add amount mismatch and suspicious webhook tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewaySecurityTests.cs`
- [X] T081 [P] Add customer ownership denial tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayOwnershipTests.cs`
- [X] T082 [P] Add permission mapping tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewayPermissionTests.cs`
- [X] T083 [P] Add no-secret-in-response regression tests in `tests/AtithiSuite.API.Tests/PaymentGateway/PaymentGatewaySecretExposureTests.cs`
- [X] T084 [P] Update operational rollback and sandbox/live notes in `specs/037-payment-gateway-module/quickstart.md`
- [X] T085 Verify backend build for the API project in `src/AtithiSuite.API/AtithiSuite.API.csproj`
- [X] T086 Verify Angular production build from `frontend/package.json`
- [X] T087 Run quickstart validation against `specs/037-payment-gateway-module/quickstart.md`
- [X] T088 Review generated bundle and logs for secret leakage in `frontend/dist/atithi-suite-frontend`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Phase 1 and blocks every user story.
- **User Story 1 (Phase 3)**: Depends on Phase 2.
- **User Story 2 (Phase 4)**: Depends on Phase 2; can be developed beside US1 after shared repository/service contracts exist, but validates best after US1 success flow.
- **User Story 3 (Phase 5)**: Depends on Phase 2; can be developed in parallel with US1/US2 once backend DTOs and routes are stable.
- **User Story 4 (Phase 6)**: Depends on US1 paid payment behavior and Phase 2 refund schema.
- **Polish (Phase 7)**: Depends on the stories selected for release.

### User Story Dependencies

- **US1 Customer Pays For Online Booking**: MVP and first production slice.
- **US2 Payment Failure, Retry, And Hold Expiry**: Same priority as US1; depends on payment session foundation and complements MVP safety.
- **US3 Admin Operates Gateway Records**: Depends on session/event/settings data being available.
- **US4 Refund Processing**: Depends on successful gateway payments and BookingPayments integration.

### Parallel Opportunities

- T002, T003, T004, T005, T006, and T007 can run in parallel.
- T009, T010, T015, T016, T017, and T018 can run in parallel after T008 defines shared records.
- US1 tests T019 through T024 can run in parallel.
- US3 Angular component tasks T062 through T067 can run in parallel once T015 and T016 are done.
- US4 tests T068 through T071 can run in parallel.
- Polish tests T080 through T084 can run in parallel.

### Parallel Execution Examples

```text
# US1
Task: T019 PaymentGatewayAmountTests.cs
Task: T021 PaymentGatewayWebhookTests.cs
Task: T023 RazorpayPaymentGatewayServiceTests.cs
Task: T024 booking-confirmation.component.spec.ts

# US3
Task: T051 payment-gateway.service.spec.ts
Task: T052 online-payment-sessions-page.component.spec.ts
Task: T053 payment-gateway-events-page.component.spec.ts
Task: T054 payment-gateway-settings-page.component.spec.ts
```

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 customer online payment success path.
3. Complete US2 failure, retry, and expiry path.
4. Complete the US3 MVP admin screens for settings, sessions, events, and reconcile.
5. Validate with backend build, Angular build, webhook tests, and quickstart.

### Incremental Delivery

1. Ship provider/settings/session schema and Razorpay-compatible payment session creation.
2. Add webhook verification and transactional booking confirmation.
3. Add retry and hold expiry safety.
4. Add admin visibility and reconciliation.
5. Add refund processing after incoming payments are stable.

### Quality Gates

- Backend amount, webhook, idempotency, transaction, ownership, and permission tests pass.
- OpenAPI tests include customer, webhook, and admin endpoints.
- Angular admin screens have service, UI, validation, error-handling, and responsive layout coverage.
- `dotnet build src/AtithiSuite.API/AtithiSuite.API.csproj` passes or uses an alternate output when a running API locks `bin`.
- `npm run build` passes from `frontend`.

---

## Notes

- [P] tasks use different files and can be done in parallel.
- Browser redirects are UX only; tasks must not confirm bookings from callback data.
- Store only secret references in SQL and never return gateway secrets to Angular.
- Commit after each story checkpoint or logical task group.
