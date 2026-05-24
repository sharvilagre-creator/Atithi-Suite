# Tasks: Availability Search

**Input**: Design documents from `specs/016-availability-search/`
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/availability-search.md](./contracts/availability-search.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite constitution. Backend business rules, API integration, OpenAPI exposure, Angular service behavior, UI validation, and error handling are covered below.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after shared foundations are complete.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Create feature structure and align the existing table/model vocabulary before implementation.

- [X] T001 Create Availability backend folders in `src/AtithiSuite.Application/DTOs/Availability/`, `src/AtithiSuite.Infrastructure/Persistence/Sql/Availability/`, and `tests/AtithiSuite.API.Tests/Availability/`
- [X] T002 [P] Create Angular feature folders in `frontend/src/app/features/availability-search/` and prepare spec files beside the new component files
- [X] T003 [P] Create database index script placeholder in `database/availability_search_indexes.sql` for availability query indexes
- [X] T004 [P] Add availability test data skeleton in `tests/AtithiSuite.API.Tests/TestSupport/AvailabilitySearchTestData.cs`
- [X] T005 [P] Confirm existing `RoomInventory` entity/table mapping for the `RoomInventoryCalendar` contract in `src/AtithiSuite.Infrastructure/Data/AppDbContext.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared DTOs, contracts, service boundaries, repository boundaries, routing, and lookup plumbing required by all stories.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T006 Create availability request/response DTOs in `src/AtithiSuite.Application/DTOs/Availability/AvailabilitySearchDtos.cs`
- [X] T007 [P] Create availability repository interface in `src/AtithiSuite.Core/Interfaces/IAvailabilitySearchRepository.cs`
- [X] T008 [P] Create availability repository skeleton in `src/AtithiSuite.Infrastructure/Repositories/AvailabilitySearchRepository.cs`
- [X] T009 Create availability service interface and exception/result helpers in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T010 Create `AvailabilityController` skeleton with `POST /api/v1/availability/search` in `src/AtithiSuite.API/Controllers/AvailabilityController.cs`
- [X] T011 Register availability repository and service in `src/AtithiSuite.Infrastructure/DependencyInjection.cs` and `src/AtithiSuite.API/Program.cs`
- [X] T012 [P] Create TypeScript availability models in `frontend/src/app/core/models/availability-search.model.ts`
- [X] T013 [P] Create Angular availability service skeleton in `frontend/src/app/core/services/availability-search.service.ts`
- [X] T014 [P] Add Front Office route placeholder for availability search in `frontend/src/app/app.routes.ts`
- [X] T015 [P] Add or verify Front Office menu test coverage for Availability Search in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`

**Checkpoint**: Foundation ready. User story phases can now begin.

---

## Phase 3: User Story 1 - Search Available Inventory (Priority: P1)

**Goal**: A front-office user can search dates and guest counts and see only room type/rate plan options that are bookable for every stayed night.

**Independent Test**: Seed a hotel with date-wise inventory and rates, search from check-in through checkout, and confirm only options with sufficient non-stop-sell inventory for every stayed night are returned.

### Tests and Contracts for User Story 1

- [X] T016 [P] [US1] Add backend unit tests for checkout-exclusive stayed nights and request validation in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchInventoryTests.cs`
- [X] T017 [P] [US1] Add backend integration tests for available, stop-sell, missing inventory, missing rate, and insufficient-room searches in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchEndpointsTests.cs`
- [X] T018 [P] [US1] Add OpenAPI path test for `/api/v1/availability/search` in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchOpenApiTests.cs`
- [X] T019 [P] [US1] Add Angular service success and validation tests in `frontend/src/app/core/services/availability-search.service.spec.ts`
- [X] T020 [P] [US1] Add Angular form validation, submit, empty-state, and result-grid tests in `frontend/src/app/features/availability-search/availability-search-page.component.spec.ts`

### Implementation for User Story 1

- [X] T021 [US1] Implement required field, date-order, rooms, adults, children, and stayed-night validation in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T022 [US1] Implement active hotel, room type, rate plan, inventory, and rate calendar query methods in `src/AtithiSuite.Infrastructure/Repositories/AvailabilitySearchRepository.cs`
- [X] T023 [US1] Implement optional Dapper query for date-wise candidate rows in `src/AtithiSuite.Infrastructure/Persistence/Sql/Availability/SearchAvailability.sql`
- [X] T024 [US1] Implement stop-sell, missing-row, inactive-row, and every-night room-count exclusion rules in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T025 [US1] Implement controller status codes and error shape for validation, not found, unauthorized, and forbidden cases in `src/AtithiSuite.API/Controllers/AvailabilityController.cs`
- [X] T026 [US1] Implement Angular search form and result grid shell in `frontend/src/app/features/availability-search/availability-search-page.component.ts`
- [X] T027 [US1] Connect Angular service, loading state, validation errors, empty state, and backend message display in `frontend/src/app/features/availability-search/availability-search-page.component.ts`
- [X] T028 [US1] Update Swagger response metadata for availability search in `src/AtithiSuite.API/Controllers/AvailabilityController.cs`

**Checkpoint**: User Story 1 is independently functional and testable.

---

## Phase 4: User Story 2 - Calculate Rates, Tax, Discounts, And Totals (Priority: P1)

**Goal**: Each available option shows backend-calculated base rate, tax, promo discount, and total amount.

**Independent Test**: Seed rate calendar, tax profile, and promo code data, search with and without a promo code, and verify result totals in the API response and Angular grid.

### Tests and Contracts for User Story 2

- [X] T029 [P] [US2] Add backend unit tests for base rate, tax, discount cap, invalid promo, and total calculations in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchPricingTests.cs`
- [X] T030 [P] [US2] Add backend integration tests for tax profile and promo code scenarios in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchPricingEndpointsTests.cs`
- [X] T031 [P] [US2] Extend OpenAPI test to assert pricing and promo schemas in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchOpenApiTests.cs`
- [X] T032 [P] [US2] Add Angular pricing display tests for Base Rate, Tax, Discount, and Total Amount columns in `frontend/src/app/features/availability-search/availability-search-page.component.spec.ts`

### Implementation for User Story 2

- [X] T033 [US2] Extend availability DTOs for promo summary, nightly breakdown, currency, tax, discount, and total fields in `src/AtithiSuite.Application/DTOs/Availability/AvailabilitySearchDtos.cs`
- [X] T034 [US2] Implement nightly base-rate aggregation from `RoomRateCalendar` rows in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T035 [US2] Implement tax profile resolution and tax calculation in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T036 [US2] Implement promo code lookup, applicability checks, usage-limit checks, and discount calculation in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T037 [US2] Add promo, tax profile, and rate data builders in `tests/AtithiSuite.API.Tests/TestSupport/AvailabilitySearchTestData.cs`
- [X] T038 [US2] Render formatted Base Rate, Tax, Discount, and Total Amount columns in `frontend/src/app/features/availability-search/availability-search-page.component.ts`
- [X] T039 [US2] Ensure Angular formats amounts only and does not recalculate totals in `frontend/src/app/features/availability-search/availability-search-page.component.ts`

**Checkpoint**: User Story 2 is independently functional and testable with User Story 1 inventory search.

---

## Phase 5: User Story 3 - Enforce Stay Rules And Policies (Priority: P1)

**Goal**: Hotel and rate stay rules are enforced by the backend, and each result includes the applicable cancellation policy.

**Independent Test**: Seed hotel operational settings, rate-plan limits, rate-calendar limits, and cancellation policies, then verify validation errors and policy display.

### Tests and Contracts for User Story 3

- [X] T040 [P] [US3] Add backend unit tests for hotel minimum stay, hotel maximum stay, rate-plan limits, and rate-calendar limits in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchStayRulesTests.cs`
- [X] T041 [P] [US3] Add backend integration tests for cancellation policy precedence and fallback in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchPolicyEndpointsTests.cs`
- [X] T042 [P] [US3] Add Angular validation and cancellation-policy display tests in `frontend/src/app/features/availability-search/availability-search-page.component.spec.ts`

### Implementation for User Story 3

- [X] T043 [US3] Apply hotel operational minimum and maximum stay validation in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T044 [US3] Apply rate plan minimum and maximum stay exclusion rules in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T045 [US3] Apply date-wise rate calendar minimum and maximum stay exclusion rules in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T046 [US3] Implement cancellation policy precedence and hotel default fallback in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T047 [US3] Extend repository query includes for operational settings, booking policy settings, and cancellation policies in `src/AtithiSuite.Infrastructure/Repositories/AvailabilitySearchRepository.cs`
- [X] T048 [US3] Display cancellation policy name and summary in `frontend/src/app/features/availability-search/availability-search-page.component.ts`

**Checkpoint**: User Story 3 is independently functional and testable with inventory and pricing foundations.

---

## Phase 6: User Story 4 - Filter By Optional Room Type And Rate Plan (Priority: P2)

**Goal**: A front-office user can narrow results by room type and rate plan.

**Independent Test**: Search the same dates with no filters, a room type filter, a rate plan filter, and invalid filters; verify returned options and validation messages.

### Tests and Contracts for User Story 4

- [X] T049 [P] [US4] Add backend unit tests for room type and rate plan filter validation in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchFilterTests.cs`
- [X] T050 [P] [US4] Add backend integration tests for filtered searches and invalid filter ownership in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchFilterEndpointsTests.cs`
- [X] T051 [P] [US4] Add Angular lookup and filtered request tests in `frontend/src/app/features/availability-search/availability-search-page.component.spec.ts`

### Implementation for User Story 4

- [X] T052 [US4] Implement room type and rate plan filter validation in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T053 [US4] Apply room type and rate plan filters in repository candidate queries in `src/AtithiSuite.Infrastructure/Repositories/AvailabilitySearchRepository.cs`
- [X] T054 [US4] Add room type and rate plan lookup loading to Angular service usage in `frontend/src/app/features/availability-search/availability-search-page.component.ts`
- [X] T055 [US4] Implement room type and rate plan filter controls in `frontend/src/app/features/availability-search/availability-search-page.component.ts`

**Checkpoint**: User Story 4 is independently functional and testable after foundational search works.

---

## Phase 7: User Story 5 - Select An Available Option For Booking (Priority: P2)

**Goal**: Selecting a result carries backend-derived option details into the booking workflow, while booking still revalidates before inventory mutation.

**Independent Test**: Click Select on a returned result and verify the selected option payload reaches the booking workflow; then verify booking creation rechecks availability before holding or confirming inventory.

### Tests and Contracts for User Story 5

- [X] T056 [P] [US5] Add Angular select-action tests in `frontend/src/app/features/availability-search/availability-search-page.component.spec.ts`
- [X] T057 [P] [US5] Add booking handoff state tests in `frontend/src/app/core/services/booking-draft.service.spec.ts`
- [X] T058 [P] [US5] Add backend booking revalidation test coverage in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchBookingHandoffTests.cs`

### Implementation for User Story 5

- [X] T059 [US5] Add stable non-reservation option payload fields to `src/AtithiSuite.Application/DTOs/Availability/AvailabilitySearchDtos.cs`
- [X] T060 [US5] Implement Select action payload creation in `frontend/src/app/features/availability-search/availability-search-page.component.ts`
- [X] T061 [US5] Store selected availability option in `frontend/src/app/core/services/booking-draft.service.ts`
- [X] T062 [US5] Route selected availability option toward the existing booking flow in `frontend/src/app/features/availability-search/availability-search-page.component.ts`
- [X] T063 [US5] Add booking-time availability and pricing revalidation hook in `src/AtithiSuite.Application/Services/BookingService.cs`
- [X] T064 [US5] Ensure booking repository inventory mutation remains transactional in `src/AtithiSuite.Infrastructure/Repositories/BookingRepository.cs`

**Checkpoint**: User Story 5 is independently functional and preserves booking integrity.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Operational readiness, performance, security, documentation, and final verification across all stories.

- [X] T065 [P] Add structured availability search logging without guest PII in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`
- [X] T066 [P] Add endpoint authorization and role/scope negative tests in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchAuthorizationTests.cs`
- [X] T067 Apply availability query indexes or document no-op migration decision in `database/availability_search_indexes.sql`
- [X] T068 Review generated Swagger compatibility and examples against `specs/016-availability-search/contracts/availability-search.md`
- [X] T069 [P] Update quickstart verification notes after implementation in `specs/016-availability-search/quickstart.md`
- [X] T070 Run backend availability tests with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter Availability`
- [X] T071 Run Angular tests with `npm test -- --watch=false` from `frontend/`
- [X] T072 Run Angular build with `npm run build` from `frontend/`
- [X] T073 Run full backend test suite with `dotnet test atithi-suite.slnx`
- [ ] T074 Perform manual smoke test from `specs/016-availability-search/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all story work.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 8)**: Depends on all desired stories being complete.

### User Story Dependencies

- **US1 Search Available Inventory (P1)**: First MVP story after Foundation.
- **US2 Calculate Rates, Tax, Discounts, And Totals (P1)**: Depends on US1 candidate availability because pricing is attached to returned options.
- **US3 Enforce Stay Rules And Policies (P1)**: Depends on Foundation and can run alongside US2 if service files are coordinated, but should pass before booking usage.
- **US4 Filter By Optional Room Type And Rate Plan (P2)**: Depends on US1 candidate search.
- **US5 Select An Available Option For Booking (P2)**: Depends on US1, US2, and US3 because selection must carry priced and policy-aware options.

### Within Each User Story

- Tests and OpenAPI checks should be written first and fail before implementation.
- DTO and contract changes precede service/controller/frontend consumption.
- Repository query work precedes service aggregation rules.
- Backend business rules precede Angular display logic.
- Each story checkpoint should pass before moving to the next priority unless work is intentionally parallelized.

## Parallel Execution Examples

### US1

- T016, T017, T018, T019, and T020 can run in parallel because they create separate test files.
- T022 and T026 can run in parallel after T006-T014 because backend repository and Angular component files are separate.

### US2

- T029, T030, T031, and T032 can run in parallel.
- T035 and T036 can be split after T033 if developers coordinate edits in `AvailabilitySearchService.cs`.

### US3

- T040, T041, and T042 can run in parallel.
- T047 can run in parallel with T048 after DTO fields are stable.

### US4

- T049, T050, and T051 can run in parallel.
- T053 and T055 can run in parallel after T052 defines validation behavior.

### US5

- T056, T057, and T058 can run in parallel.
- T060, T061, and T063 can run in parallel after T059 defines the option payload.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 for US1.
3. Validate checkout-exclusive, date-wise inventory, stop-sell, and sufficient-room behavior.
4. Demo a read-only availability result grid before adding pricing, policies, filters, or booking handoff.

### Incremental Delivery

1. US1 proves date-wise bookability.
2. US2 adds financial quote correctness.
3. US3 adds stay-rule and cancellation-policy correctness.
4. US4 adds operator filtering.
5. US5 connects search to booking while preserving revalidation.

## Task Summary

- Total tasks: 74
- Setup: 5
- Foundational: 10
- US1: 13
- US2: 11
- US3: 9
- US4: 7
- US5: 9
- Polish: 10

## Notes

- All tasks use the required checklist format.
- `[P]` marks tasks that can run in parallel because they touch different files or independent test files.
- Search must remain read-only; booking is the inventory mutation boundary.
- Angular may format amounts but must not authoritatively recalculate availability, tax, discounts, or totals.
