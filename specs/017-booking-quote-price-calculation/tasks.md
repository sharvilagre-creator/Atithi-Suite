# Tasks: Booking Quote / Price Calculation

**Input**: Design documents from `specs/017-booking-quote-price-calculation/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/bookings-quote.md](./contracts/bookings-quote.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite constitution. Backend unit/integration, API OpenAPI, authorization, Angular service, UI, validation, and error-handling tests are included.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after shared foundations are complete.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Create feature structure and confirm quote uses existing rate, policy, promo, and tax data.

- [X] T001 Create backend quote folders in `src/AtithiSuite.Application/DTOs/Booking/`, `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingQuote/`, and `tests/AtithiSuite.API.Tests/BookingQuote/`
- [X] T002 [P] Create Angular quote feature folder in `frontend/src/app/features/booking-quote/`
- [X] T003 [P] Create Angular quote model and service placeholders in `frontend/src/app/core/models/booking-quote.model.ts` and `frontend/src/app/core/services/booking-quote.service.ts`
- [ ] T004 [P] Create backend quote test data skeleton in `tests/AtithiSuite.API.Tests/TestSupport/BookingQuoteTestData.cs`
- [X] T005 [P] Document no new quote persistence table and required existing indexes in `database/booking_quote_indexes.md`
- [X] T006 [P] Confirm existing rate, tax, promo, cancellation, no-show, and hotel booking policy entity fields in `src/AtithiSuite.Core/Entities/RateInventoryEntities.cs`, `src/AtithiSuite.Core/Entities/BillingPromotionEntities.cs`, and `src/AtithiSuite.Core/Entities/HotelConfiguration.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared contracts, service/repository boundaries, routing, and DI required by all stories.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T007 Create quote request/response, nightly breakdown, promo, policy, and error DTOs in `src/AtithiSuite.Application/DTOs/Booking/BookingQuoteDtos.cs`
- [X] T008 [P] Create quote repository interface and read model in `src/AtithiSuite.Core/Interfaces/IBookingQuoteRepository.cs`
- [X] T009 [P] Create quote repository skeleton in `src/AtithiSuite.Infrastructure/Repositories/BookingQuoteRepository.cs`
- [X] T010 Create quote service interface, validation exception, and service skeleton in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T011 Create `POST /api/v1/bookings/quote` controller skeleton in `src/AtithiSuite.API/Controllers/BookingQuoteController.cs`
- [X] T012 Register quote repository and service in `src/AtithiSuite.Infrastructure/DependencyInjection.cs` and `src/AtithiSuite.API/Program.cs`
- [X] T013 [P] Add optional SQL query placeholder for quote reads in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingQuote/GetBookingQuoteData.sql`
- [X] T014 [P] Add Angular quote route placeholder for `front-office-booking-quote-price-calculation` in `frontend/src/app/app.routes.ts`
- [ ] T015 [P] Add or verify navigation route coverage for Booking Quote / Price Calculation in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`

**Checkpoint**: Foundation ready. User story phases can now begin.

---

## Phase 3: User Story 1 - Generate Backend Quote (Priority: P1)

**Goal**: A front-office user can request an authoritative backend quote with room charges, promo discount, tax, grand total, advance, and balance.

**Independent Test**: Submit a valid quote request after availability search and verify the API returns backend-calculated quote fields, excludes checkout date, and rejects missing/stop-sell rate rows.

### Tests and Contracts for User Story 1

- [ ] T016 [P] [US1] Add backend unit tests for checkout-exclusive nights and request validation in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuoteValidationTests.cs`
- [ ] T017 [P] [US1] Add backend unit tests for base room charge, promo discount cap, tax, grand total, advance, and balance calculations in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuoteCalculationTests.cs`
- [ ] T018 [P] [US1] Add backend integration tests for successful quote, missing rate row, inactive rate row, and stop-sell rate row in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuoteEndpointsTests.cs`
- [ ] T019 [P] [US1] Add OpenAPI contract test for `POST /api/v1/bookings/quote` schemas and responses in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuoteOpenApiTests.cs`
- [ ] T020 [P] [US1] Add quote test builders for hotel, room type, rate plan, rate calendar, promo, tax, and policy data in `tests/AtithiSuite.API.Tests/TestSupport/BookingQuoteTestData.cs`

### Implementation for User Story 1

- [X] T021 [US1] Implement required field, date-order, adults, children, rooms, promo code, and stayed-night validation in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T022 [US1] Implement repository loading for hotel, room type, rate plan, rate calendar rows, tax profiles, promo code, booking policy settings, and policies in `src/AtithiSuite.Infrastructure/Repositories/BookingQuoteRepository.cs`
- [X] T023 [US1] Implement missing, inactive, and stop-sell rate calendar rejection rules in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T024 [US1] Implement checkout-exclusive room charge aggregation from date-wise `RoomRateCalendar` rows in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T025 [US1] Implement promo code evaluation, applicability, usage limit, minimum booking amount, discount cap, and invalid promo summary in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T026 [US1] Implement tax calculation from effective tax profiles and grand total calculation in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T027 [US1] Implement advance required and balance calculation with zero-advance fallback in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T028 [US1] Implement controller success, validation, not found, unauthorized, and forbidden error handling in `src/AtithiSuite.API/Controllers/BookingQuoteController.cs`
- [ ] T029 [US1] Add Swagger response metadata and examples for quote endpoint in `src/AtithiSuite.API/Controllers/BookingQuoteController.cs`

**Checkpoint**: User Story 1 is independently functional and testable through the backend API.

---

## Phase 4: User Story 2 - Price Extra Occupancy And Beds (Priority: P1)

**Goal**: Backend quote includes extra adult, extra child, and extra bed charges with capacity and room configuration validation.

**Independent Test**: Quote a stay with additional adults, children, and extra beds and verify each charge bucket is returned separately and invalid capacity is rejected.

### Tests and Contracts for User Story 2

- [ ] T030 [P] [US2] Add backend unit tests for extra adult, extra child, and extra bed calculations in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuoteExtraChargeTests.cs`
- [ ] T031 [P] [US2] Add backend integration tests for extra charge response buckets and invalid extra bed capacity in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuoteExtraChargeEndpointsTests.cs`
- [ ] T032 [P] [US2] Extend OpenAPI contract test for extra guest and extra bed fields in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuoteOpenApiTests.cs`

### Implementation for User Story 2

- [X] T033 [US2] Implement room type occupancy and extra bed limit validation in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T034 [US2] Implement extra adult count calculation from room base occupancy and max adult rules in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T035 [US2] Implement extra child count calculation from room child capacity rules in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T036 [US2] Implement nightly extra bed charge calculation from `RoomRateCalendar.ExtraBedRate` in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T037 [US2] Populate `extraAdultAmount`, `extraChildAmount`, `extraBedAmount`, and nightly extra charge fields in `src/AtithiSuite.Application/DTOs/Booking/BookingQuoteDtos.cs` and `src/AtithiSuite.Application/Services/BookingQuoteService.cs`

**Checkpoint**: User Story 2 is independently functional with extra occupancy and bed pricing.

---

## Phase 5: User Story 3 - Return Payment And Policy Details (Priority: P2)

**Goal**: Quote response includes advance payment, balance, cancellation policy, and no-show policy using rate-plan-first precedence and hotel fallback.

**Independent Test**: Quote a stay for configured rate plan and hotel policies and verify advance, balance, cancellation policy, and no-show policy response fields.

### Tests and Contracts for User Story 3

- [ ] T038 [P] [US3] Add backend unit tests for advance required, balance, cancellation policy, and no-show policy precedence in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuotePolicyTests.cs`
- [ ] T039 [P] [US3] Add backend integration tests for rate-plan policy precedence and hotel policy fallback in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuotePolicyEndpointsTests.cs`
- [ ] T040 [P] [US3] Add authorization and hotel-scope tests for the quote endpoint in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuoteAuthorizationTests.cs`
- [ ] T041 [P] [US3] Extend OpenAPI contract test for cancellation and no-show policy schemas in `tests/AtithiSuite.API.Tests/BookingQuote/BookingQuoteOpenApiTests.cs`

### Implementation for User Story 3

- [X] T042 [US3] Extend repository includes for `HotelBookingPolicySettings`, rate-plan cancellation/no-show policies, and hotel default policies in `src/AtithiSuite.Infrastructure/Repositories/BookingQuoteRepository.cs`
- [X] T043 [US3] Implement cancellation policy summary resolution from rate plan first and hotel default second in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T044 [US3] Implement no-show policy summary resolution from rate plan first and hotel default second in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T045 [US3] Implement advance payment percentage/amount policy calculation and cap advance to grand total in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T046 [US3] Add structured quote logging without guest PII in `src/AtithiSuite.Application/Services/BookingQuoteService.cs`
- [X] T047 [US3] Add backend quote revalidation hook before booking creation in `src/AtithiSuite.Application/Services/BookingService.cs`

**Checkpoint**: User Story 3 is independently functional for payment obligation and policy review.

---

## Phase 6: User Story 4 - Display Backend Quote In Angular (Priority: P2)

**Goal**: Angular displays quote amounts and policies returned by the backend without recalculating financial totals.

**Independent Test**: Fill the quote form, submit to API, and verify Angular displays backend amounts, policy summaries, promo status, and validation errors exactly from the response.

### Tests and Contracts for User Story 4

- [ ] T048 [P] [US4] Add Angular quote service request/response tests in `frontend/src/app/core/services/booking-quote.service.spec.ts`
- [ ] T049 [P] [US4] Add Angular quote component validation, submit, result display, policy display, and backend error tests in `frontend/src/app/features/booking-quote/booking-quote-page.component.spec.ts`
- [ ] T050 [P] [US4] Add Angular test proving displayed totals come from API response and are not recomputed in `frontend/src/app/features/booking-quote/booking-quote-page.component.spec.ts`
- [ ] T051 [P] [US4] Add booking draft handoff test for quote inputs from Availability Search in `frontend/src/app/core/services/booking-draft.service.spec.ts`

### Implementation for User Story 4

- [X] T052 [US4] Implement TypeScript quote request/response models in `frontend/src/app/core/models/booking-quote.model.ts`
- [X] T053 [US4] Implement typed Angular quote service calling `POST /api/v1/bookings/quote` in `frontend/src/app/core/services/booking-quote.service.ts`
- [X] T054 [US4] Implement quote page form, lookup loading, and Availability Search draft prefill in `frontend/src/app/features/booking-quote/booking-quote-page.component.ts`
- [X] T055 [US4] Implement quote response display for room charges, extra charges, discount, tax, grand total, advance, balance, promo, cancellation policy, and no-show policy in `frontend/src/app/features/booking-quote/booking-quote-page.component.ts`
- [X] T056 [US4] Implement backend validation error and empty/error states in `frontend/src/app/features/booking-quote/booking-quote-page.component.ts`
- [X] T057 [US4] Replace placeholder route with the real quote component in `frontend/src/app/app.routes.ts`
- [X] T058 [US4] Add quote action from selected availability option toward quote route in `frontend/src/app/features/availability-search/availability-search-page.component.ts`
- [X] T059 [US4] Ensure booking page displays backend quote values without recalculating totals in `frontend/src/app/features/booking/booking.component.ts` and `frontend/src/app/shared/components/booking-summary/booking-summary.component.ts`

**Checkpoint**: User Story 4 is independently functional in Angular and consumes backend quote values only.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Operational readiness, documentation, performance, and final verification.

- [ ] T060 [P] Review mobile/API compatibility against `specs/017-booking-quote-price-calculation/contracts/bookings-quote.md`
- [X] T061 [P] Update quickstart verification notes after implementation in `specs/017-booking-quote-price-calculation/quickstart.md`
- [ ] T062 [P] Review generated Swagger compatibility and examples against `specs/017-booking-quote-price-calculation/contracts/bookings-quote.md`
- [X] T063 [P] Verify no quote persistence migration is required or add migration note in `database/booking_quote_indexes.md`
- [X] T064 Run targeted backend quote tests with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter BookingQuote` documented in `specs/017-booking-quote-price-calculation/quickstart.md`
- [ ] T065 Run full backend test suite with `dotnet test atithi-suite.slnx` documented in `specs/017-booking-quote-price-calculation/quickstart.md`
- [ ] T066 Run Angular tests with `npm test -- --watch=false` from `frontend/` documented in `specs/017-booking-quote-price-calculation/quickstart.md`
- [X] T067 Run Angular build with `npm run build` from `frontend/` documented in `specs/017-booking-quote-price-calculation/quickstart.md`
- [ ] T068 Perform manual smoke test from `specs/017-booking-quote-price-calculation/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 7)**: Depends on all desired stories being complete.

### User Story Dependencies

- **US1 Generate Backend Quote (P1)**: First MVP story after Foundation.
- **US2 Price Extra Occupancy And Beds (P1)**: Depends on US1 quote base calculation and shared DTO/service shapes.
- **US3 Return Payment And Policy Details (P2)**: Depends on US1 totals and can run alongside US2 if service edits are coordinated.
- **US4 Display Backend Quote In Angular (P2)**: Depends on US1 API contract and benefits from US2/US3 response fields for full display.

### Within Each User Story

- Tests and OpenAPI checks should be written first and fail before implementation.
- DTO and contract changes precede service/controller/frontend consumption.
- Repository query work precedes service calculation rules.
- Backend business rules precede Angular display logic.
- Each story checkpoint should pass before moving to the next priority unless work is intentionally parallelized.

## Parallel Execution Examples

### US1

- T016, T017, T018, T019, and T020 can run in parallel because they touch separate test/fixture files.
- T022 can run in parallel with T024 after T007-T010 because repository and calculation code can be coordinated by interface contracts.

### US2

- T030, T031, and T032 can run in parallel.
- T034, T035, and T036 can be split if service edit ownership is coordinated around separate helper methods.

### US3

- T038, T039, T040, and T041 can run in parallel.
- T043 and T044 can run in parallel after T042 if cancellation and no-show policy helpers are kept separate.

### US4

- T048, T049, T050, and T051 can run in parallel.
- T052 and T053 can run in parallel with T054 after request/response fields are stable.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 for US1.
3. Validate backend quote endpoint calculates room charges, promo, tax, grand total, advance, and balance.
4. Demo API response before adding extra occupancy pricing, policies, or Angular UI.

### Incremental Delivery

1. US1 proves backend-owned quote calculation.
2. US2 adds extra adult, child, and bed pricing.
3. US3 adds payment obligation and cancellation/no-show policy review.
4. US4 adds Angular display-only quote workflow.
5. Polish validates OpenAPI, auth, monitoring, build/tests, and manual smoke.

## Task Summary

- Total tasks: 68
- Setup: 6
- Foundational: 9
- US1: 14
- US2: 8
- US3: 10
- US4: 12
- Polish: 9

## Notes

- All tasks use the required checklist format.
- `[P]` marks tasks that can run in parallel because they touch different files or independent test files.
- Quote is read-only and must not mutate inventory.
- Angular may format amounts but must not authoritatively recalculate room charges, tax, discounts, advance, balance, or grand total.
- Booking creation remains the inventory mutation boundary and must revalidate quote/availability on the backend.
