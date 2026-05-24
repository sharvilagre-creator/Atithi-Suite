# Tasks: New Reservation / Booking Module

**Input**: Design documents from `specs/018-new-reservation-booking/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/bookings.md](./contracts/bookings.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite constitution. Backend unit/integration, Dapper/stored-procedure, OpenAPI, authorization, rollback, concurrency, Angular service, UI, validation, and error-handling tests are included.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after shared foundations are complete.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the reservation work area, keep generated documentation aligned, and make legacy schema/API gaps visible before implementation.

- [X] T001 Review current booking implementation gaps against the expanded wizard spec in `database/new_reservation_booking_notes.md`
- [X] T002 [P] Verify the refreshed implementation plan references the expanded reservation flow in `specs/018-new-reservation-booking/plan.md`
- [X] T003 [P] Verify API contract source-specific requirements in `specs/018-new-reservation-booking/contracts/bookings.md`
- [X] T004 [P] Verify Dapper repository registration for new reservation services in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T005 [P] Verify v1 booking route ownership and endpoint names in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T006 [P] Verify Angular route and menu ownership for Front Office > New Reservation in `frontend/src/app/app.routes.ts`
- [X] T007 [P] Verify source/channel master data assumptions for BookingSources and TravelAgents in `tests/AtithiSuite.API.Tests/TestSupport/NewReservationTestData.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared schema, DTOs, TVPs, repository contracts, validation primitives, and OpenAPI surface required by all user stories.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T008 Add or verify company-standard booking DDL for `Customers`, `Guests`, and `GuestDocuments` in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T009 Add or verify company-standard booking DDL for `Bookings`, `BookingRoomLines`, `BookingDailyRates`, `BookingGuests`, `BookingPayments`, and `BookingStatusHistories` in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T010 Add source reference uniqueness, status constraints, payment constraints, and planner/search indexes in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- [X] T011 Mirror company-standard booking DDL changes into `database/company_standard_booking_tables.sql`
- [X] T012 Add or verify room line, daily rate, guest, guest document, and payment TVPs in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/tvp_BookingInputs.sql`
- [X] T013 Mirror TVP changes into `database/[sp_CreateBooking].sql`
- [X] T014 Update backend reservation DTOs for booking type, source, customer type, source reference, action flags, notifications, room lines, guests, documents, pricing, and payments in `src/AtithiSuite.Application/DTOs/Booking/NewReservationDtos.cs`
- [X] T015 Update repository command/result contracts for draft, hold, confirm, source-specific fields, and status/payment outputs in `src/AtithiSuite.Core/Interfaces/INewReservationRepository.cs`
- [X] T016 Update Dapper DataTable builders for company-standard TVPs in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [X] T017 Update TypeScript reservation models for the expanded request/response contract in `frontend/src/app/core/models/new-reservation.model.ts`
- [X] T018 Add common backend validation helpers for dates, parties, source/type/customer-type, payment, documents, and status values in `src/AtithiSuite.Application/Services/NewReservationService.cs`
- [X] T019 Add common seeded masters for customer types, guest types, document types, booking sources, travel agents, corporate customers, payment methods, room inventories, and hotel number sequences in `tests/AtithiSuite.API.Tests/TestSupport/NewReservationTestData.cs`
- [X] T020 Add baseline OpenAPI schema expectations for expanded reservation enums and models in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationOpenApiTests.cs`
- [X] T021 Add baseline Angular service contract tests for expanded reservation models in `frontend/src/app/core/services/new-reservation.service.spec.ts`

**Checkpoint**: Foundation ready. User story phases can now begin.

---

## Phase 3: User Story 1 - Create Reservation From Quote (Priority: P1)

**Goal**: A front-office user creates a reservation from validated availability and quote data, and the backend atomically persists booking data and updates `RoomInventories`.

**Independent Test**: Submit a valid `POST /api/v1/bookings` request and verify customer/guest/document rows, booking header, booking number, room lines, daily rates, booking guests, payment rows, status history, and `RoomInventories` updates commit together; simulated failure rolls back all changes.

### Tests and Contracts for User Story 1

- [X] T022 [P] [US1] Add create request validation tests for dates, rooms, adults, children, infants, and checkout-date exclusion in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationValidationTests.cs`
- [X] T023 [P] [US1] Add quote revalidation and quote mismatch conflict tests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationQuoteRevalidationTests.cs`
- [X] T024 [P] [US1] Add successful create endpoint integration tests for response fields and booking number in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationCreateEndpointsTests.cs`
- [X] T025 [P] [US1] Add checkout-exclusive daily rate and inventory update tests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationDailyRateInventoryTests.cs`
- [X] T026 [P] [US1] Add rollback tests for stored procedure failure leaving no partial rows in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationRollbackTests.cs`
- [X] T027 [P] [US1] Add concurrency tests preventing double booking for same room type/date inventory in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationConcurrencyTests.cs`
- [X] T028 [P] [US1] Add Dapper path tests verifying create calls `dbo.sp_CreateBooking` and does not use EF writes in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationDapperPathTests.cs`
- [X] T029 [P] [US1] Extend create endpoint OpenAPI tests for request, response, validation, conflict, auth, and forbidden schemas in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationOpenApiTests.cs`

### Implementation for User Story 1

- [X] T030 [US1] Implement backend create validation and quote revalidation orchestration in `src/AtithiSuite.Application/Services/NewReservationService.cs`
- [X] T031 [US1] Extend `dbo.sp_CreateBooking` parameters and outputs for company-standard booking creation in `database/[sp_CreateBooking].sql`
- [X] T032 [US1] Alter `dbo.sp_CreateBooking` to validate hotel, operational settings, booking policy, billing settings, source, dates, room type, rate plan, promo, tax, and quote totals in `database/[sp_CreateBooking].sql`
- [X] T033 [US1] Alter `dbo.sp_CreateBooking` to lock and increment `HotelNumberSequences` for booking numbers inside the transaction in `database/[sp_CreateBooking].sql`
- [X] T034 [US1] Alter `dbo.sp_CreateBooking` to lock and validate physical `RoomInventories` rows for every stayed date and room line in `database/[sp_CreateBooking].sql`
- [X] T035 [US1] Alter `dbo.sp_CreateBooking` to insert `Bookings`, `BookingRoomLines`, and `BookingDailyRates` with checkout date excluded in `database/[sp_CreateBooking].sql`
- [X] T036 [US1] Alter `dbo.sp_CreateBooking` to insert optional `BookingPayments` and initial `BookingStatusHistories` rows in `database/[sp_CreateBooking].sql`
- [X] T037 [US1] Alter `dbo.sp_CreateBooking` to update `RoomInventories.BookedRooms` and verify affected stayed-date row counts in `database/[sp_CreateBooking].sql`
- [X] T038 [US1] Mirror stored procedure changes into `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/sp_CreateBooking.sql`
- [X] T039 [US1] Implement Dapper parameter mapping, TVP binding, output reading, and SQL error mapping in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [X] T040 [US1] Implement create response mapping, conflict mapping, and safe structured logging in `src/AtithiSuite.Application/Services/NewReservationService.cs`
- [X] T041 [US1] Implement `POST /api/v1/bookings` status codes and response mapping in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [X] T042 [US1] Add API request/response examples for booking create in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`

**Checkpoint**: User Story 1 is independently functional through backend API and stored procedure transaction behavior.

---

## Phase 4: User Story 2 - Capture Customer And Guest Details (Priority: P1)

**Goal**: A front-office user selects or creates a customer, enters guest details and document metadata, and maps guests to the booking and room line.

**Independent Test**: Create reservations with existing customer, new customer, multiple guests, and optional guest documents; verify customer reuse/create, guest reuse/create, `GuestDocuments`, and `BookingGuests` mappings.

### Tests and Contracts for User Story 2

- [ ] T043 [P] [US2] Add customer type, mobile, email, company, blacklist, and billing validation tests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationCustomerGuestValidationTests.cs`
- [ ] T044 [P] [US2] Add guest type, primary guest, adult age, child age, blacklist, and same-as-customer validation tests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationCustomerGuestValidationTests.cs`
- [ ] T045 [P] [US2] Add integration tests for existing customer reuse in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationCustomerGuestEndpointsTests.cs`
- [ ] T046 [P] [US2] Add integration tests for new customer and guest creation in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationCustomerGuestEndpointsTests.cs`
- [ ] T047 [P] [US2] Add guest document insert and document-number redaction tests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationGuestDocumentTests.cs`
- [ ] T048 [P] [US2] Add booking guest room-line mapping and single primary guest tests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationBookingGuestMappingTests.cs`
- [ ] T049 [P] [US2] Extend OpenAPI tests for customer, guest, guest document, and booking guest schemas in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationOpenApiTests.cs`

### Implementation for User Story 2

- [ ] T050 [US2] Implement customer, guest, document, blacklist, and ID-proof policy validation in `src/AtithiSuite.Application/Services/NewReservationService.cs`
- [ ] T051 [US2] Alter `dbo.sp_CreateBooking` to reuse existing `Customers` by customer id or reliable owner-scoped identifiers in `database/[sp_CreateBooking].sql`
- [ ] T052 [US2] Alter `dbo.sp_CreateBooking` to create `Customers` with customer type, billing, VIP, blacklist, audit, and soft-delete fields in `database/[sp_CreateBooking].sql`
- [ ] T053 [US2] Alter `dbo.sp_CreateBooking` to reuse or create `Guests` with guest category, profile, VIP, blacklist, audit, and soft-delete fields in `database/[sp_CreateBooking].sql`
- [ ] T054 [US2] Alter `dbo.sp_CreateBooking` to insert `GuestDocuments` and verification metadata from `GuestDocumentInput` in `database/[sp_CreateBooking].sql`
- [ ] T055 [US2] Alter `dbo.sp_CreateBooking` to insert `BookingGuests` with guest type, room-line mapping, primary/booker/payer flags, age, identity, and status in `database/[sp_CreateBooking].sql`
- [ ] T056 [US2] Mirror customer, guest, document, and booking guest procedure changes in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/sp_CreateBooking.sql`
- [ ] T057 [US2] Update Dapper TVP mapping for customers, guests, documents, and booking guest flags in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [ ] T058 [US2] Populate customer, primary guest, guests, documents, and booking guest mapping fields in create responses in `src/AtithiSuite.Application/Services/NewReservationService.cs`

**Checkpoint**: User Story 2 is independently functional for customer, guest, document, and booking guest capture within booking creation.

---

## Phase 5: User Story 3 - Confirm Reservation And Payment (Priority: P1)

**Goal**: A front-office user confirms a draft/hold/pending-payment reservation and optionally records payment details with transactional status/payment/history updates.

**Independent Test**: Call `POST /api/v1/bookings/{bookingId}/confirm` and verify booking status, payment totals, `BookingPayments`, and `BookingStatusHistories` commit together; simulated failure leaves all rows unchanged.

### Tests and Contracts for User Story 3

- [ ] T059 [P] [US3] Add confirm request validation and allowed booking status transition tests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationConfirmValidationTests.cs`
- [ ] T060 [P] [US3] Add payment option and payment amount status derivation tests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationPaymentStatusTests.cs`
- [ ] T061 [P] [US3] Add integration tests for confirm with no payment, partial payment, full payment, corporate credit, and travel-agent credit in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationConfirmEndpointsTests.cs`
- [ ] T062 [P] [US3] Add rollback tests for confirm payment/status-history failure in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationConfirmRollbackTests.cs`
- [ ] T063 [P] [US3] Add idempotency or `409 Conflict` tests for repeated confirm requests in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationConfirmConflictTests.cs`
- [ ] T064 [P] [US3] Add authorization and hotel-scope tests for booking create/confirm endpoints in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationAuthorizationTests.cs`
- [ ] T065 [P] [US3] Extend OpenAPI tests for `POST /api/v1/bookings/{bookingId}/confirm` schemas and errors in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationOpenApiTests.cs`

### Implementation for User Story 3

- [ ] T066 [US3] Implement confirm validation, payment rule checks, and status transition checks in `src/AtithiSuite.Application/Services/NewReservationService.cs`
- [ ] T067 [US3] Implement Dapper confirm transaction that locks the booking row and validates current status in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [ ] T068 [US3] Implement payment insert/update inside confirm transaction using company-standard `BookingPayments` fields in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [ ] T069 [US3] Implement `Bookings` paid, balance, refund, payment status, and booking status update inside confirm transaction in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [ ] T070 [US3] Implement `BookingStatusHistories` insert with old/new status, reason, remarks, changed by, and source action in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [ ] T071 [US3] Implement confirm rollback, idempotency/conflict mapping, and SQL exception mapping in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [ ] T072 [US3] Implement confirm orchestration and safe structured logging in `src/AtithiSuite.Application/Services/NewReservationService.cs`
- [ ] T073 [US3] Implement `POST /api/v1/bookings/{bookingId}/confirm` response mapping and status codes in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`
- [ ] T074 [US3] Add API request/response examples for booking confirmation in `src/AtithiSuite.API/Controllers/BookingsV1Controller.cs`

**Checkpoint**: User Story 3 is independently functional for confirmation, payment, rollback, and status history.

---

## Phase 6: User Story 5 - Source-Specific Reservation Behavior (Priority: P1)

**Goal**: A staff user creates Website, Front Desk, Phone, Corporate, Travel Agent, and OTA reservations without mixing booking type, booking source, and customer type.

**Independent Test**: Submit booking requests for each source scenario and verify required fields, hidden/optional UI fields, database mappings, duplicate OTA reference checks, and source-specific business rules.

### Tests and Contracts for User Story 5

- [ ] T075 [P] [US5] Add backend unit tests proving booking type, booking source, and customer type are validated separately in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationSourceRulesTests.cs`
- [ ] T076 [P] [US5] Add backend unit tests for Website, Mobile App, Front Desk, and Phone required fields in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationSourceRulesTests.cs`
- [ ] T077 [P] [US5] Add backend unit tests for Corporate, Travel Agent, and OTA required fields in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationSourceRulesTests.cs`
- [ ] T078 [P] [US5] Add integration tests for duplicate OTA hotel/source/reference conflicts in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationSourceReferenceTests.cs`
- [ ] T079 [P] [US5] Add integration tests verifying stored `Bookings.BookingType`, `Bookings.BookingSourceId`, `Customers.CustomerTypeId`, `CorporateCustomerId`, `TravelAgentId`, and `SourceReferenceNumber` in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationSourceMappingTests.cs`
- [ ] T080 [P] [US5] Extend OpenAPI tests for source-specific validation errors and enum documentation in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationOpenApiTests.cs`
- [ ] T081 [P] [US5] Add Angular tests for source-specific field visibility and required markers in `frontend/src/app/features/new-reservation/new-reservation-page.component.spec.ts`

### Implementation for User Story 5

- [ ] T082 [US5] Implement source rule matrix and field requirement validation in `src/AtithiSuite.Application/Services/NewReservationService.cs`
- [ ] T083 [US5] Alter `dbo.sp_CreateBooking` to validate CorporateCustomerId, TravelAgentId, OTA reference, Website/Mobile contact, and source consistency rules in `database/[sp_CreateBooking].sql`
- [ ] T084 [US5] Alter `dbo.sp_CreateBooking` to enforce duplicate `HotelId + BookingSourceId + SourceReferenceNumber` prevention in `database/[sp_CreateBooking].sql`
- [ ] T085 [US5] Mirror source-specific stored procedure changes in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/sp_CreateBooking.sql`
- [ ] T086 [US5] Add source-specific error mapping and safe conflict messages in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [ ] T087 [US5] Add TypeScript source-rule helpers for field visibility and required state in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T088 [US5] Implement Corporate, Travel Agent, OTA, Website, Front Desk, Phone, and Walk-in source sections in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T089 [US5] Add booking-source and travel-agent lookup integration to the reservation UI in `frontend/src/app/core/services/new-reservation.service.ts`

**Checkpoint**: User Story 5 is independently functional for source-specific validation, persistence, and UI behavior.

---

## Phase 7: User Story 6 - Draft, Hold, Confirm, And Immediate Check-In Actions (Priority: P1)

**Goal**: A staff user saves incomplete reservations as drafts, temporarily holds availability, confirms bookings, or confirms and starts check-in from the review step.

**Independent Test**: Exercise Save Draft, Hold Booking, Confirm Booking, and Confirm & Check-in and verify status, inventory, payment, room assignment requirements, and status history behavior.

### Tests and Contracts for User Story 6

- [ ] T090 [P] [US6] Add backend unit tests for Draft, PendingPayment, Hold, Confirmed, CheckedIn, Expired, Cancelled, NoShow, and CheckedOut transition rules in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationStatusFlowTests.cs`
- [ ] T091 [P] [US6] Add integration tests proving Save Draft stores data without inventory update in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationDraftHoldEndpointsTests.cs`
- [ ] T092 [P] [US6] Add integration tests proving Hold validates and reserves inventory until expiry in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationDraftHoldEndpointsTests.cs`
- [ ] T093 [P] [US6] Add integration tests for Confirm Booking status history, booking number generation, and inventory update in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationConfirmEndpointsTests.cs`
- [ ] T094 [P] [US6] Add integration tests for Confirm & Check-in requiring physical room and ID proof according to policy in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationImmediateCheckInTests.cs`
- [ ] T095 [P] [US6] Extend OpenAPI tests for draft, hold, confirm, and confirm-and-check-in action contracts in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationOpenApiTests.cs`
- [ ] T096 [P] [US6] Add Angular review action tests for Save Draft, Hold Booking, Confirm Booking, Confirm & Check-in, Cancel, and Back in `frontend/src/app/features/new-reservation/new-reservation-page.component.spec.ts`

### Implementation for User Story 6

- [ ] T097 [US6] Add action fields for SaveDraft, HoldBooking, ConfirmBooking, and ConfirmAndCheckIn to backend DTOs in `src/AtithiSuite.Application/DTOs/Booking/NewReservationDtos.cs`
- [ ] T098 [US6] Implement draft, hold, confirm, and immediate check-in orchestration in `src/AtithiSuite.Application/Services/NewReservationService.cs`
- [ ] T099 [US6] Alter `dbo.sp_CreateBooking` to save Draft without inventory update and write draft status history in `database/[sp_CreateBooking].sql`
- [ ] T100 [US6] Alter `dbo.sp_CreateBooking` to save Hold with inventory reservation and hold expiry fields in `database/[sp_CreateBooking].sql`
- [ ] T101 [US6] Alter `dbo.sp_CreateBooking` to support Confirm & Check-in status and immediate check-in requirements in `database/[sp_CreateBooking].sql`
- [ ] T102 [US6] Mirror draft, hold, confirm, and check-in procedure changes in `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/sp_CreateBooking.sql`
- [ ] T103 [US6] Implement repository mapping for booking action, hold expiry, and immediate check-in fields in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs`
- [ ] T104 [US6] Implement review step action buttons and success navigation in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T105 [US6] Add redirect to `/admin/front-office/bookings/{bookingId}/view` after successful confirmation in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`

**Checkpoint**: User Story 6 is independently functional for draft, hold, confirm, and immediate check-in actions.

---

## Phase 8: User Story 4 - Stepper UI For New Reservation (Priority: P2)

**Goal**: A front-office user completes a guided seven-step Angular New Reservation flow that consumes backend availability, quote, create, and confirm APIs without calculating authoritative totals in Angular.

**Independent Test**: Complete the UI flow from Stay Details through Review & Confirm and verify Angular calls availability, quote, booking, and confirm APIs, displays backend amounts/errors, updates the right-side summary, and shows booking number after confirmation.

### Tests and Contracts for User Story 4

- [ ] T106 [P] [US4] Add Angular service tests for create, draft, hold, confirm, and lookup API calls in `frontend/src/app/core/services/new-reservation.service.spec.ts`
- [ ] T107 [P] [US4] Add Angular stepper rendering and navigation tests for all seven steps in `frontend/src/app/features/new-reservation/new-reservation-page.component.spec.ts`
- [ ] T108 [P] [US4] Add Angular validation and backend error display tests by step in `frontend/src/app/features/new-reservation/new-reservation-page.component.spec.ts`
- [ ] T109 [P] [US4] Add Angular tests proving Price Summary displays quote API values without recalculating totals in `frontend/src/app/features/new-reservation/new-reservation-page.component.spec.ts`
- [ ] T110 [P] [US4] Add Angular tests proving right-side summary updates after each step in `frontend/src/app/features/new-reservation/new-reservation-page.component.spec.ts`
- [ ] T111 [P] [US4] Add Angular review/confirm success tests showing booking number, booking status, payment status, paid amount, and balance amount in `frontend/src/app/features/new-reservation/new-reservation-page.component.spec.ts`
- [ ] T112 [P] [US4] Add navigation/menu tests for Front Office > New Reservation in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`

### Implementation for User Story 4

- [ ] T113 [US4] Implement typed Angular create, draft, hold, confirm, customer search, guest search, source lookup, and payment methods service calls in `frontend/src/app/core/services/new-reservation.service.ts`
- [ ] T114 [US4] Implement seven-step layout shell and responsive summary column in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T115 [US4] Implement Stay Details with booking type, source, dates, party counts, promo, arrival, special request, and source fields in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T116 [US4] Implement Room Selection with availability search, room type/rate plan selection, extra bed, preference, and selected room grid in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T117 [US4] Implement Customer Details with search/reuse/create, customer type, billing, tax, VIP, and blacklist warning controls in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T118 [US4] Implement Guest Details with same-as-customer, primary guest, additional guests, document metadata, and guest grid controls in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T119 [US4] Implement Price Summary using backend quote response values and daily rate breakdown only in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T120 [US4] Implement Payment with payment option, method, amount, currency, transaction reference, gateway reference, receipt, and remarks controls in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T121 [US4] Implement Review & Confirm summary, notification flags, backend error display, and action handling in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts`
- [ ] T122 [US4] Register New Reservation route in `frontend/src/app/app.routes.ts`
- [ ] T123 [US4] Add Front Office > New Reservation menu entry in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

**Checkpoint**: User Story 4 is independently functional in Angular and consumes backend booking APIs.

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: Operational readiness, documentation, compatibility, and final verification.

- [ ] T124 [P] Review mobile/API compatibility against `specs/018-new-reservation-booking/contracts/bookings.md`
- [ ] T125 [P] Update quickstart verification notes after implementation in `specs/018-new-reservation-booking/quickstart.md`
- [ ] T126 [P] Finalize stored procedure migration and rollback notes in `database/new_reservation_booking_notes.md`
- [ ] T127 [P] Review Swagger/OpenAPI output compatibility for create, draft, hold, confirm, and confirm-and-check-in in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationOpenApiTests.cs`
- [ ] T128 [P] Add monitoring and safe logging verification notes for booking create/confirm in `specs/018-new-reservation-booking/quickstart.md`
- [ ] T129 Run targeted backend tests with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "NewReservation|BookingCreate|BookingConfirm"`
- [ ] T130 Run full backend test suite with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore`
- [ ] T131 Run Angular tests with `npm test -- --watch=false` from `frontend/`
- [ ] T132 Run Angular build with `npm run build` from `frontend/`
- [ ] T133 Perform manual smoke test from `specs/018-new-reservation-booking/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 9)**: Depends on all desired stories being complete.

### User Story Dependencies

- **User Story 1 (P1)**: First MVP story after Foundation; creates reservation and proves stored procedure transaction behavior.
- **User Story 2 (P1)**: Depends on User Story 1 stored procedure shape and adds customer/guest/document completeness.
- **User Story 3 (P1)**: Depends on persisted booking data from User Story 1.
- **User Story 5 (P1)**: Can run after Foundation, but source-specific procedure edits should be coordinated with User Stories 1 and 2.
- **User Story 6 (P1)**: Depends on User Story 1 booking persistence and User Story 3 status/payment primitives.
- **User Story 4 (P2)**: Depends on backend contracts from User Stories 1, 2, 3, 5, and 6 for the complete UI flow.

### Within Each User Story

- Tests and OpenAPI checks should be written first and fail before implementation.
- DTO and TVP contracts precede repository and stored procedure consumption.
- Stored procedure edits and Dapper repository mapping must stay aligned.
- Backend validation and transaction behavior precede Angular display/orchestration.
- Each story checkpoint should pass before moving to the next priority unless work is intentionally parallelized.

## Parallel Execution Examples

### US1

- T022 through T029 can run in parallel because they touch separate test files.
- T030 and T039 can proceed in parallel after foundational DTO/repository contracts are stable.
- T031 through T037 should be coordinated because they edit `database/[sp_CreateBooking].sql`.

### US2

- T043 through T049 can run in parallel because they touch separate test/contract files.
- T050 and T057 can run in parallel with stored procedure edits if the TVP schema is stable.
- T051 through T055 should be coordinated because they edit `database/[sp_CreateBooking].sql`.

### US3

- T059 through T065 can run in parallel because they touch separate test/contract files.
- T067 through T070 can be split by helper methods in `src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs` after the transaction shape is agreed.

### US5

- T075 through T081 can run in parallel because backend source tests, OpenAPI checks, and Angular UI tests are independent files.
- T082, T086, and T087 can run in parallel after the rule matrix is stable.
- T083 and T084 must be coordinated because both edit `database/[sp_CreateBooking].sql`.

### US6

- T090 through T096 can run in parallel because they cover separate test files.
- T098 and T104 can proceed in parallel once action DTOs in T097 are stable.
- T099 through T101 must be coordinated because they edit `database/[sp_CreateBooking].sql`.

### US4

- T106 through T112 can run in parallel because they touch service, component, and navigation test files.
- T113 and T114 can run in parallel after TypeScript models are stable.
- T115 through T121 should be staged by wizard step but can be split when component ownership is coordinated.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 for User Story 1.
3. Validate `POST /api/v1/bookings` creates a reservation atomically through Dapper and `sp_CreateBooking`.
4. Demo backend reservation creation before adding fuller customer/guest/document, confirm, source, action, and UI depth.

### Incremental Delivery

1. US1 proves booking creation, booking number, daily rates, inventory update, status history, rollback, and concurrency.
2. US2 adds customer/guest reuse/create, guest documents, and booking guest mapping.
3. US3 adds transactional confirmation and payment handling.
4. US5 adds source-specific rules for Website, Front Desk, Phone, Corporate, Travel Agent, OTA, and Walk-in.
5. US6 adds Save Draft, Hold Booking, Confirm Booking, and Confirm & Check-in action behavior.
6. US4 adds the complete Front Office New Reservation stepper and summary UI.
7. Polish validates OpenAPI, auth, monitoring, build/tests, and manual smoke.

## Task Summary

- Total tasks: 133
- Setup: 7
- Foundational: 14
- US1 Create Reservation From Quote: 21
- US2 Capture Customer And Guest Details: 16
- US3 Confirm Reservation And Payment: 16
- US5 Source-Specific Reservation Behavior: 15
- US6 Draft, Hold, Confirm, And Immediate Check-In Actions: 16
- US4 Stepper UI For New Reservation: 18
- Polish: 10

## Notes

- All tasks use the required checklist format.
- `[P]` marks tasks that can run in parallel because they touch different files or independent test files.
- User story labels follow the story ids from [spec.md](./spec.md), so US5 and US6 appear before US4 because they are P1 while US4 is P2.
- Booking create and confirm write paths must use Dapper and must not use Entity Framework.
- Booking creation must use the existing stored procedure name `dbo.sp_CreateBooking`.
- New reservation inventory writes must lock and update physical `dbo.RoomInventories`.
- Angular may format and display values but must not authoritatively calculate booking totals, payment obligation, or inventory.
