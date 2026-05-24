# Tasks: Customer Website / Mobile API Module

**Input**: Design documents from `specs/031-customer-website-mobile-api/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/customer-website-mobile-api.md`, `quickstart.md`
**Tests**: Required for public/customer OpenAPI contracts, backend ownership/security, quote revalidation, booking/cancellation/payment/document flows, Angular API services, UI validation, loading/error states, and responsive customer pages.
**Organization**: Tasks are grouped by independently testable user story so public discovery, booking creation, self-service lookup, cancellation/payment, and ID proof/profile can be delivered incrementally.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files or independent tests.
- **[Story]**: User story label, required only in user story phases.
- Every task includes concrete file paths.

---

## Phase 1: Setup (Shared Context)

**Purpose**: Confirm scope and inspect existing admin/customer surfaces before changing contracts or code.

- [X] T001 Confirm customer API scope, user stories, and acceptance criteria in `specs/031-customer-website-mobile-api/spec.md` and `specs/031-customer-website-mobile-api/plan.md`
- [X] T002 [P] Review public/customer endpoint contracts in `specs/031-customer-website-mobile-api/contracts/customer-website-mobile-api.md`
- [X] T003 [P] Review customer entities and state transitions in `specs/031-customer-website-mobile-api/data-model.md`
- [X] T004 [P] Review implementation decisions and smoke-test guidance in `specs/031-customer-website-mobile-api/research.md` and `specs/031-customer-website-mobile-api/quickstart.md`
- [X] T005 [P] Inspect existing admin booking APIs in `src/AtithiSuite.API/Controllers/AvailabilityController.cs`, `src/AtithiSuite.API/Controllers/BookingQuoteController.cs`, `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`, `src/AtithiSuite.API/Controllers/PaymentsController.cs`, and `src/AtithiSuite.API/Controllers/CheckoutController.cs`
- [X] T006 [P] Inspect existing booking application services in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`, `src/AtithiSuite.Application/Services/BookingQuoteService.cs`, `src/AtithiSuite.Application/Services/NewReservationService.cs`, `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`, `src/AtithiSuite.Application/Services/BookingPaymentService.cs`, and `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [X] T007 [P] Inspect existing public Angular site and mock booking service in `frontend/src/app/app.routes.ts`, `frontend/src/app/core/services/customer-booking-mock.service.ts`, `frontend/src/app/features/booking-search/booking-search-page.component.ts`, `frontend/src/app/features/booking/booking.component.ts`, `frontend/src/app/features/booking/my-bookings.component.ts`, and `frontend/src/app/features/booking/booking-detail.component.ts`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Create shared DTOs, customer scope, repository/service foundations, DI, API policies, Angular API models, and test fixtures required by every story.

**CRITICAL**: No user story should be implemented until this phase is complete.

- [X] T008 Define shared customer API DTOs, request filters, action-state models, and error contracts in `src/AtithiSuite.Application/DTOs/Customer/CustomerBookingDtos.cs`
- [X] T009 [P] Define customer repository contracts and result records in `src/AtithiSuite.Core/Interfaces/ICustomerBookingRepository.cs` and `src/AtithiSuite.Core/Interfaces/ICustomerDocumentRepository.cs`
- [X] T010 [P] Define customer identity scope service contract and implementation shell in `src/AtithiSuite.Application/Services/CustomerIdentityScopeService.cs`
- [X] T011 [P] Define customer Angular API models in `frontend/src/app/core/models/customer-api.model.ts`
- [X] T012 Create additive customer SQL support script for public projections, ownership queries, document metadata, and payment sessions in `src/AtithiSuite.Infrastructure/Persistence/Sql/Customer/customer-booking-api.sql`
- [X] T013 Implement customer repository skeletons and shared Dapper helpers in `src/AtithiSuite.Infrastructure/Repositories/CustomerBookingRepository.cs` and `src/AtithiSuite.Infrastructure/Repositories/CustomerDocumentRepository.cs`
- [X] T014 Implement shared customer service validation, ownership, mapping, and safe-field helpers in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T015 Implement customer document and profile service skeletons in `src/AtithiSuite.Application/Services/CustomerDocumentService.cs` and `src/AtithiSuite.Application/Services/CustomerProfileService.cs`
- [X] T016 Register customer repositories, services, authorization policies, feature flags, upload limits, and rate-limit usage in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`, `src/AtithiSuite.API/Program.cs`, and `src/AtithiSuite.API/appsettings.json`
- [X] T017 [P] Add backend customer test fixtures, auth helpers, and sample rows in `tests/AtithiSuite.API.Tests/TestSupport/CustomerApiTestData.cs` and `tests/AtithiSuite.API.Tests/TestSupport/AtithiSuiteApiFactory.cs`
- [X] T018 [P] Add Angular customer API service foundations in `frontend/src/app/core/services/customer-booking-api.service.ts`, `frontend/src/app/core/services/customer-document.service.ts`, and `frontend/src/app/core/services/customer-profile.service.ts`
- [X] T019 [P] Add baseline Angular service specs for customer API URL construction and auth/public separation in `frontend/src/app/core/services/customer-booking-api.service.spec.ts`, `frontend/src/app/core/services/customer-document.service.spec.ts`, and `frontend/src/app/core/services/customer-profile.service.spec.ts`

**Checkpoint**: Shared contracts, ownership scope, repository/service wiring, and frontend API foundations are ready.

---

## Phase 3: User Story 1 - Public Hotel and Room Discovery (Priority: P1)

**Goal**: Anonymous customers can search active public hotels/rooms, check availability, and view customer-safe room/rate/policy details.

**Independent Test**: Open `/`, search a valid destination/date/guest combination, and verify `/api/v1/public/*` results contain no room numbers, internal notes, staff assignments, cost data, reports, audit fields, or override controls.

### Tests and Contracts for User Story 1

- [X] T020 [P] [US1] Add OpenAPI assertions for public hotel, room, availability, and quote endpoints in `tests/AtithiSuite.API.Tests/Customer/CustomerPublicApiOpenApiTests.cs`
- [ ] T021 [P] [US1] Add public API endpoint tests for anonymous access, rate-limited routes, validation errors, and active-only filtering in `tests/AtithiSuite.API.Tests/Customer/CustomerPublicEndpointsTests.cs`
- [ ] T022 [P] [US1] Add service tests for public-safe mapping and admin-field exclusion in `tests/AtithiSuite.API.Tests/Customer/CustomerPublicMappingTests.cs`
- [ ] T023 [P] [US1] Add Angular public search service tests for filters, quote requests, validation, empty states, and HTTP errors in `frontend/src/app/core/services/customer-booking-api.service.spec.ts`
- [ ] T024 [P] [US1] Add Angular public page tests for search, accommodation, and room detail loading/empty/error states in `frontend/src/app/features/booking-search/booking-search-page.component.spec.ts`, `frontend/src/app/features/accommodation/accommodation-page.component.spec.ts`, and `frontend/src/app/features/room-details/room-details.component.spec.ts`

### Implementation for User Story 1

- [X] T025 [US1] Implement public hotel list/detail, room detail, and rate summary repository methods in `src/AtithiSuite.Infrastructure/Repositories/CustomerBookingRepository.cs`
- [X] T026 [US1] Implement public availability and quote facade methods over existing services in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T027 [US1] Expose anonymous public discovery endpoints in `src/AtithiSuite.API/Controllers/PublicBookingController.cs`
- [X] T028 [US1] Add public endpoint validation, rate limiting attributes, response metadata, and safe error mapping in `src/AtithiSuite.API/Controllers/PublicBookingController.cs`
- [X] T029 [US1] Implement Angular public hotel/search/room/quote methods in `frontend/src/app/core/services/customer-booking-api.service.ts`
- [ ] T030 [US1] Replace mock-backed public search flow with API-backed loading, validation, and empty states in `frontend/src/app/features/booking-search/booking-search-page.component.ts`
- [ ] T031 [US1] Replace mock-backed accommodation and room detail data with API-backed room/rate/policy data in `frontend/src/app/features/accommodation/accommodation-page.component.ts` and `frontend/src/app/features/room-details/room-details.component.ts`
- [ ] T032 [US1] Update home featured hotel/search widgets to use public API data or graceful fallback in `frontend/src/app/features/home/home.component.ts`
- [ ] T033 [US1] Remove public discovery dependency on `CustomerBookingMockService` while preserving demo fallback only where explicitly configured in `frontend/src/app/core/services/customer-booking-mock.service.ts`
- [ ] T034 [US1] Document public discovery smoke tests and safe-field checks in `specs/031-customer-website-mobile-api/quickstart.md`

**Checkpoint**: Public discovery works independently without requiring customer authentication.

---

## Phase 4: User Story 2 - Customer Booking Creation (Priority: P1)

**Goal**: Authenticated customers can create a booking from a public quote using customer-safe DTOs, server-side revalidation, allowed payment options, transactional reservation creation, and post-commit notifications.

**Independent Test**: Complete a booking from the public website using a public quote, verify backend recalculates price/availability, creates a reservation, and returns a customer-safe confirmation.

### Tests and Contracts for User Story 2

- [X] T035 [P] [US2] Add OpenAPI assertions for `POST /api/v1/customer/bookings` request/response schemas and auth in `tests/AtithiSuite.API.Tests/Customer/CustomerBookingOpenApiTests.cs`
- [ ] T036 [P] [US2] Add service tests for stale quote rejection, pay-at-hotel denial, admin-field rejection, and customer-safe confirmation mapping in `tests/AtithiSuite.API.Tests/Customer/CustomerBookingServiceTests.cs`
- [ ] T037 [P] [US2] Add endpoint tests for authenticated customer booking creation, unauthorized access, invalid DTOs, and conflict responses in `tests/AtithiSuite.API.Tests/Customer/CustomerBookingEndpointsTests.cs`
- [ ] T038 [P] [US2] Add reservation/notification integration tests for customer booking confirmation event queueing in `tests/AtithiSuite.API.Tests/Customer/CustomerBookingNotificationTests.cs`
- [ ] T039 [P] [US2] Add Angular booking creation service and checkout form tests in `frontend/src/app/core/services/customer-booking-api.service.spec.ts` and `frontend/src/app/features/booking/booking.component.spec.ts`
- [ ] T040 [P] [US2] Add Angular confirmation page tests for API-created booking response and missing booking state in `frontend/src/app/features/booking/booking-confirmation.component.spec.ts`

### Implementation for User Story 2

- [X] T041 [US2] Implement customer booking creation request normalization and prohibited-field validation in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T042 [US2] Implement quote revalidation, payment-option enforcement, public booking source selection, and `NewReservationRequest` mapping in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T043 [US2] Implement customer booking creation repository support for source/profile lookup and post-create summary hydration in `src/AtithiSuite.Infrastructure/Repositories/CustomerBookingRepository.cs`
- [X] T044 [US2] Expose authenticated booking creation endpoint in `src/AtithiSuite.API/Controllers/CustomerBookingsController.cs`
- [X] T045 [US2] Add booking creation response metadata, `201 Created` location, validation, conflict, and forbidden response mapping in `src/AtithiSuite.API/Controllers/CustomerBookingsController.cs`
- [X] T046 [US2] Publish or verify post-commit booking confirmation notification path for customer bookings in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T047 [US2] Implement Angular customer booking creation API method and DTO mapper in `frontend/src/app/core/services/customer-booking-api.service.ts`
- [ ] T048 [US2] Connect public booking form to API quote/booking creation, validation, stale quote, and pay-at-hotel denial states in `frontend/src/app/features/booking/booking.component.ts`
- [ ] T049 [US2] Connect confirmation page to customer-safe booking confirmation response in `frontend/src/app/features/booking/booking-confirmation.component.ts`
- [ ] T050 [US2] Remove checkout/confirmation reliance on dummy booking creation in `frontend/src/app/core/services/customer-booking-mock.service.ts`
- [ ] T051 [US2] Document booking creation smoke tests and conflict behavior in `specs/031-customer-website-mobile-api/quickstart.md`

**Checkpoint**: Customer booking creation works independently from public quote to confirmation.

---

## Phase 5: User Story 3 - Guest Self-Service Booking Lookup (Priority: P1)

**Goal**: Authenticated customers can list/view only their own bookings and access owned voucher, receipt, and invoice metadata/downloads.

**Independent Test**: Log in as one customer and request another customer's valid booking id/reference; verify the API returns not found or forbidden without leaking booking data.

### Tests and Contracts for User Story 3

- [X] T052 [P] [US3] Add OpenAPI assertions for customer booking list/detail/reference lookup and document endpoints in `tests/AtithiSuite.API.Tests/Customer/CustomerBookingOpenApiTests.cs` and `tests/AtithiSuite.API.Tests/Customer/CustomerDocumentOpenApiTests.cs`
- [ ] T053 [P] [US3] Add ownership tests for list/detail/reference lookup, voucher, receipt, and invoice access in `tests/AtithiSuite.API.Tests/Customer/CustomerBookingOwnershipTests.cs`
- [ ] T054 [P] [US3] Add service tests for customer-safe booking detail mapping, document metadata, and admin-field exclusion in `tests/AtithiSuite.API.Tests/Customer/CustomerBookingServiceTests.cs`
- [ ] T055 [P] [US3] Add document endpoint tests for authorized voucher, invoice, and receipt download behavior in `tests/AtithiSuite.API.Tests/Customer/CustomerDocumentEndpointsTests.cs`
- [ ] T056 [P] [US3] Add Angular my-bookings and booking-detail service/UI tests for owner-only states, documents, loading, and not found in `frontend/src/app/features/booking/my-bookings.component.spec.ts` and `frontend/src/app/features/booking/booking-detail.component.spec.ts`

### Implementation for User Story 3

- [X] T057 [US3] Implement customer-owned booking list, detail, and reference lookup repository methods in `src/AtithiSuite.Infrastructure/Repositories/CustomerBookingRepository.cs`
- [X] T058 [US3] Implement customer-owned booking list/detail service methods with safe action/document summaries in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T059 [US3] Implement voucher, receipt, and invoice metadata/download ownership checks in `src/AtithiSuite.Application/Services/CustomerDocumentService.cs`
- [X] T060 [US3] Implement customer document repository methods over payment/invoice/document records in `src/AtithiSuite.Infrastructure/Repositories/CustomerDocumentRepository.cs`
- [X] T061 [US3] Expose customer booking list/detail/reference endpoints in `src/AtithiSuite.API/Controllers/CustomerBookingsController.cs`
- [X] T062 [US3] Expose customer voucher, invoice, and receipt endpoints in `src/AtithiSuite.API/Controllers/CustomerDocumentsController.cs`
- [X] T063 [US3] Implement Angular owned booking list/detail/document methods in `frontend/src/app/core/services/customer-booking-api.service.ts` and `frontend/src/app/core/services/customer-document.service.ts`
- [ ] T064 [US3] Connect My Bookings page to customer API filters, auth errors, empty states, and pagination in `frontend/src/app/features/booking/my-bookings.component.ts`
- [ ] T065 [US3] Connect Booking Detail page to owned booking API and document actions in `frontend/src/app/features/booking/booking-detail.component.ts`
- [ ] T066 [US3] Remove self-service lookup dependency on `CustomerBookingMockService` in `frontend/src/app/core/services/customer-booking-mock.service.ts`
- [ ] T067 [US3] Document ownership and document download smoke tests in `specs/031-customer-website-mobile-api/quickstart.md`

**Checkpoint**: Customer self-service lookup and owned document access work independently.

---

## Phase 6: User Story 4 - Customer Cancellation and Payment (Priority: P1)

**Goal**: Authenticated booking owners can quote/cancel eligible bookings and initiate/confirm online payments using server-calculated amounts and ownership checks.

**Independent Test**: Log in as a customer, quote/cancel an owned eligible booking, attempt non-owned cancellation, initiate payment, and verify server-calculated payment/cancellation outcomes.

### Tests and Contracts for User Story 4

- [X] T068 [P] [US4] Add OpenAPI assertions for customer cancellation quote/cancel, payment initiate/confirm, payment history, and receipt endpoints in `tests/AtithiSuite.API.Tests/Customer/CustomerBookingOpenApiTests.cs`
- [ ] T069 [P] [US4] Add service tests for customer cancellation policy enforcement, non-owned cancellation denial, stale row-version conflicts, and notification events in `tests/AtithiSuite.API.Tests/Customer/CustomerCancellationServiceTests.cs`
- [ ] T070 [P] [US4] Add service tests for payment session amount calculation, provider reference validation, non-owned payment denial, and receipt mapping in `tests/AtithiSuite.API.Tests/Customer/CustomerPaymentServiceTests.cs`
- [ ] T071 [P] [US4] Add endpoint tests for cancellation/payment happy paths, validation failures, conflicts, and unauthorized access in `tests/AtithiSuite.API.Tests/Customer/CustomerPaymentCancellationEndpointsTests.cs`
- [ ] T072 [P] [US4] Add Angular cancellation/payment UI tests for allowed, denied, pending, failed, and success states in `frontend/src/app/features/booking/booking-detail.component.spec.ts` and `frontend/src/app/features/booking/booking.component.spec.ts`

### Implementation for User Story 4

- [X] T073 [US4] Implement customer cancellation quote and cancel orchestration over `IBookingLifecycleService` in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T074 [US4] Implement customer cancellation repository ownership and row-version helpers in `src/AtithiSuite.Infrastructure/Repositories/CustomerBookingRepository.cs`
- [X] T075 [US4] Implement payment session initiation, amount-due calculation, and provider-safe confirmation facade in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T076 [US4] Implement payment session and receipt repository support in `src/AtithiSuite.Infrastructure/Repositories/CustomerBookingRepository.cs` and `src/AtithiSuite.Infrastructure/Persistence/Sql/Customer/customer-booking-api.sql`
- [X] T077 [US4] Expose customer cancellation quote/cancel and payment initiate/confirm/history endpoints in `src/AtithiSuite.API/Controllers/CustomerBookingsController.cs`
- [X] T078 [US4] Add customer payment receipt download endpoint ownership checks in `src/AtithiSuite.API/Controllers/CustomerDocumentsController.cs`
- [X] T079 [US4] Queue or verify notification events after customer payment and cancellation completion in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [X] T080 [US4] Implement Angular cancellation and payment methods in `frontend/src/app/core/services/customer-booking-api.service.ts` and `frontend/src/app/core/services/customer-document.service.ts`
- [ ] T081 [US4] Connect Booking Detail cancellation quote/cancel/payment/receipt actions to API states in `frontend/src/app/features/booking/booking-detail.component.ts`
- [ ] T082 [US4] Connect booking checkout PayNow initiation and payment return handling in `frontend/src/app/features/booking/booking.component.ts` and `frontend/src/app/app.routes.ts`
- [ ] T083 [US4] Document payment and cancellation smoke tests, rollback flags, and monitoring signals in `specs/031-customer-website-mobile-api/quickstart.md`

**Checkpoint**: Customer cancellation and payment work independently with ownership and backend policy enforcement.

---

## Phase 7: User Story 5 - ID Proof Upload and Customer Profile (Priority: P2)

**Goal**: Authenticated customers can upload ID proof for owned bookings and maintain only their own editable profile fields.

**Independent Test**: Upload a valid ID proof file for an owned booking, verify invalid files/non-owned bookings are rejected, and update profile fields without changing staff-only controls.

### Tests and Contracts for User Story 5

- [X] T084 [P] [US5] Add OpenAPI assertions for ID proof upload and customer profile endpoints in `tests/AtithiSuite.API.Tests/Customer/CustomerDocumentOpenApiTests.cs` and `tests/AtithiSuite.API.Tests/Customer/CustomerProfileOpenApiTests.cs`
- [ ] T085 [P] [US5] Add ID proof upload tests for file type, file size, masked document number, pending verification status, and non-owned booking denial in `tests/AtithiSuite.API.Tests/Customer/CustomerDocumentEndpointsTests.cs`
- [ ] T086 [P] [US5] Add profile service tests for owned-field updates and staff-only field rejection in `tests/AtithiSuite.API.Tests/Customer/CustomerProfileServiceTests.cs`
- [ ] T087 [P] [US5] Add Angular profile and ID upload tests for validation, upload errors, and success states in `frontend/src/app/features/booking/profile.component.spec.ts` and `frontend/src/app/features/booking/booking-detail.component.spec.ts`

### Implementation for User Story 5

- [X] T088 [US5] Implement ID proof upload validation, storage metadata, masking, and pending verification mapping in `src/AtithiSuite.Application/Services/CustomerDocumentService.cs`
- [X] T089 [US5] Implement ID proof metadata persistence and ownership queries in `src/AtithiSuite.Infrastructure/Repositories/CustomerDocumentRepository.cs` and `src/AtithiSuite.Infrastructure/Persistence/Sql/Customer/customer-booking-api.sql`
- [X] T090 [US5] Implement ID proof upload endpoint with multipart limits and safe error responses in `src/AtithiSuite.API/Controllers/CustomerDocumentsController.cs`
- [X] T091 [US5] Implement customer profile read/update service with editable-field whitelist in `src/AtithiSuite.Application/Services/CustomerProfileService.cs`
- [X] T092 [US5] Implement customer profile repository methods in `src/AtithiSuite.Infrastructure/Repositories/CustomerBookingRepository.cs`
- [X] T093 [US5] Expose customer profile endpoints in `src/AtithiSuite.API/Controllers/CustomerProfileController.cs`
- [X] T094 [US5] Implement Angular profile and ID proof service methods in `frontend/src/app/core/services/customer-profile.service.ts` and `frontend/src/app/core/services/customer-document.service.ts`
- [ ] T095 [US5] Connect profile page to owned profile API, validation, and save/error states in `frontend/src/app/features/booking/profile.component.ts`
- [ ] T096 [US5] Add ID proof upload controls and states to owned booking detail in `frontend/src/app/features/booking/booking-detail.component.ts`
- [ ] T097 [US5] Document ID proof/profile smoke tests and upload configuration in `specs/031-customer-website-mobile-api/quickstart.md`

**Checkpoint**: ID proof upload and customer profile work independently without exposing staff verification controls.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Validate privacy, contracts, responsiveness, monitoring, rollback, and release readiness across all stories.

- [ ] T098 [P] Add customer API privacy/security tests for admin-field leakage, masked documents, masked provider references, and unauthorized access logging in `tests/AtithiSuite.API.Tests/Customer/CustomerApiPrivacyTests.cs`
- [X] T099 [P] Add OpenAPI route coverage for every public/customer endpoint listed in `specs/031-customer-website-mobile-api/contracts/customer-website-mobile-api.md` in `tests/AtithiSuite.API.Tests/Customer/CustomerPublicApiOpenApiTests.cs`, `tests/AtithiSuite.API.Tests/Customer/CustomerBookingOpenApiTests.cs`, `tests/AtithiSuite.API.Tests/Customer/CustomerDocumentOpenApiTests.cs`, and `tests/AtithiSuite.API.Tests/Customer/CustomerProfileOpenApiTests.cs`
- [ ] T100 [P] Add Angular route smoke tests for customer public routes and auth-required self-service routes in `frontend/src/app/app.spec.ts`
- [ ] T101 Review and tune public/customer indexes, query plans, idempotency keys, and upload metadata in `src/AtithiSuite.Infrastructure/Persistence/Sql/Customer/customer-booking-api.sql`
- [X] T102 Review rate-limit policies, feature flags, CORS, upload size limits, and payment provider secret references in `src/AtithiSuite.API/Program.cs`, `src/AtithiSuite.API/appsettings.json`, and `frontend/src/app/core/http/refresh.interceptor.ts`
- [ ] T103 Verify public customer pages have no page-level horizontal overflow or text overlap on desktop/tablet/mobile in `frontend/src/app/features/booking-search/booking-search-page.component.ts`, `frontend/src/app/features/room-details/room-details.component.ts`, `frontend/src/app/features/booking/booking.component.ts`, and `frontend/src/app/features/booking/booking-detail.component.ts`
- [ ] T104 Remove obsolete mock-only flows or clearly isolate demo fallback in `frontend/src/app/core/services/customer-booking-mock.service.ts`
- [ ] T105 Update rollout notes, monitoring signals, and rollback steps in `specs/031-customer-website-mobile-api/quickstart.md`
- [X] T106 Run backend build from `atithi-suite.slnx`
- [X] T107 Run focused customer backend tests from `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [X] T108 Run Angular build and focused customer/public specs from `frontend/package.json`
- [ ] T109 Execute quickstart smoke tests and record any environment-specific caveats in `specs/031-customer-website-mobile-api/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup and blocks all user stories.
- **US1 Public Discovery**: Depends on Foundation and should land first because booking creation needs public hotel/room/quote data.
- **US2 Customer Booking Creation**: Depends on Foundation and US1 quote/search contracts.
- **US3 Self-Service Lookup**: Depends on Foundation and can start after owned booking mapping contracts are ready; demo data is easiest after US2 creates bookings.
- **US4 Cancellation and Payment**: Depends on Foundation and US3 ownership/detail mapping; cancellation/payment actions attach to owned booking detail.
- **US5 ID Proof and Profile**: Depends on Foundation and US3 owned booking/profile scope; can run after core ownership helpers stabilize.
- **Polish**: Depends on all desired stories.

### User Story Dependencies

- **US1 (P1)**: Can start after Foundation.
- **US2 (P1)**: Starts after US1 public quote contracts exist.
- **US3 (P1)**: Can start after Foundation but is safest after US2 has booking response/summary mapping.
- **US4 (P1)**: Starts after US3 ownership helpers and booking detail action model exist.
- **US5 (P2)**: Starts after US3 ownership helpers and customer scope services are stable.

### Within Each User Story

- Write OpenAPI, service, endpoint, and Angular tests first.
- Implement DTOs and repository query support before application service methods.
- Implement application validation/ownership/mapping before controllers.
- Implement backend endpoint behavior before Angular consumption.
- Complete the independent test before marking a story done.

---

## Parallel Opportunities

- Setup tasks T002-T007 can run in parallel.
- Foundational tasks T009-T011, T017-T019 can run in parallel.
- Story test tasks marked `[P]` can run in parallel within each story.
- Angular service/component tests can be written in parallel with backend OpenAPI and service tests.
- US3 document metadata and booking-list work can split between `CustomerBookingService` and `CustomerDocumentService` after shared ownership helpers exist.
- US5 profile work can run in parallel with ID proof upload because it writes separate service/controller/spec files.

## Parallel Execution Examples

### US1 Public Discovery

```text
Task A: T020 CustomerPublicApiOpenApiTests.cs
Task B: T021 CustomerPublicEndpointsTests.cs
Task C: T022 CustomerPublicMappingTests.cs
Task D: T024 booking-search/accommodation/room-details specs
```

### US2 Booking Creation

```text
Task A: T036 CustomerBookingServiceTests.cs
Task B: T037 CustomerBookingEndpointsTests.cs
Task C: T038 CustomerBookingNotificationTests.cs
Task D: T039 booking component and API service specs
```

### US3 Self-Service Lookup

```text
Task A: T053 CustomerBookingOwnershipTests.cs
Task B: T055 CustomerDocumentEndpointsTests.cs
Task C: T056 my-bookings and booking-detail specs
```

### US4 Cancellation and Payment

```text
Task A: T069 CustomerCancellationServiceTests.cs
Task B: T070 CustomerPaymentServiceTests.cs
Task C: T071 CustomerPaymentCancellationEndpointsTests.cs
Task D: T072 booking UI specs
```

### US5 ID Proof and Profile

```text
Task A: T085 CustomerDocumentEndpointsTests.cs
Task B: T086 CustomerProfileServiceTests.cs
Task C: T087 profile and booking-detail specs
```

---

## Implementation Strategy

### MVP First

1. Complete Setup and Foundational phases.
2. Complete US1 Public Discovery.
3. Complete US2 Customer Booking Creation.
4. Complete US3 Self-Service Lookup for owned bookings and documents.
5. Validate the end-to-end public website flow from search to confirmation to owned booking detail.

### Incremental Delivery

1. Public search/detail/quote demo.
2. Authenticated customer booking creation demo.
3. My bookings/detail/document ownership demo.
4. Cancellation/payment demo.
5. ID proof/profile demo.

### Suggested MVP Scope

US1 through US3 form the first shippable customer booking MVP: public discovery, booking creation, and customer-owned booking detail/documents. US4 adds financial self-service, and US5 adds pre-arrival identity/profile convenience.

---

## Format Validation

All tasks use the required markdown checkbox format with sequential task IDs. User-story tasks include `[US#]`; setup, foundation, and polish tasks omit story labels. Parallelizable tasks use `[P]` only where they touch distinct files or independent test files.

## Notes

- Do not relax existing admin endpoint authorization for public/customer use.
- Customer APIs must derive owner scope from the authenticated token and linked customer/guest records.
- Backend services must recalculate price, policy, availability, payment amount, cancellation charge, refund, and document ownership.
- Angular/mobile clients receive customer-safe DTOs only and must not depend on backend internal entities.
