# Tasks: Hotel Booking Policy Settings

**Input**: Design documents from `/specs/010-hotel-booking-policy-settings/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/hotel-booking-policy-settings.md](./contracts/hotel-booking-policy-settings.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite Constitution for backend, API/OpenAPI, Angular service, UI, validation, and error handling changes.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after the shared foundation is complete.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because the task touches different files and has no dependency on incomplete tasks.
- **[Story]**: User story label, required only in user-story phases.
- Every task includes an exact repository file path.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm the feature context, existing schema, and shared documentation before implementation.

- [X] T001 Confirm `.specify/feature.json` points to `specs/010-hotel-booking-policy-settings`
- [X] T002 Review Hotel Booking Policy Settings requirements in `specs/010-hotel-booking-policy-settings/spec.md`
- [X] T003 Review API/UI contract requirements in `specs/010-hotel-booking-policy-settings/contracts/hotel-booking-policy-settings.md`
- [X] T004 Verify `dbo.HotelBookingPolicySettings` and `dbo.CancellationPolicies` already support the requested fields in `database/hotel_booking_master_tables.sql`
- [X] T005 Update current plan reference in `.github/copilot-instructions.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared backend/frontend contracts, repository hooks, DI, and lookup support required by all user stories.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T006 [P] Add booking-policy DTOs and list query types in `src/AtithiSuite.Application/DTOs/Hotel/HotelBookingPolicySettingsDtos.cs`
- [X] T007 [P] Add booking-policy Angular types and defaults in `frontend/src/app/core/models/hotel-booking-policy-settings.model.ts`
- [X] T008 Add `HotelBookingPolicySettings`, `CancellationPolicies`, and add method members to `src/AtithiSuite.Core/Interfaces/IHotelPropertyManagementRepository.cs`
- [X] T009 Implement booking-policy repository members in `src/AtithiSuite.Infrastructure/Repositories/HotelPropertyManagementRepository.cs`
- [X] T010 Add cancellation-policy lookup service method to `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [X] T011 Add cancellation-policy lookup client method to `frontend/src/app/core/services/hotel-property.service.ts`
- [X] T012 Register booking-policy settings application service in `src/AtithiSuite.API/Program.cs`
- [X] T013 [P] Add booking-policy endpoint seed data helper in `tests/AtithiSuite.API.Tests/Hotels/HotelBookingPolicySettingsTestData.cs`
- [X] T014 Add cancellation-policy lookup endpoint in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`

**Checkpoint**: Foundation ready; user story implementation can start.

---

## Phase 3: User Story 1 - Find Booking Policy Settings Under Hotel Master (Priority: P1)

**Goal**: Authorized users can reach Hotel Booking Policy Settings under Hotel Master and see an Amenity Master-consistent list shell with search, status filtering, paging, and row actions.

**Independent Test**: Sign in as Admin, Owner, or Manager, open Hotel Master, select Hotel Booking Policy Settings, and confirm the list shell loads with familiar search, status filter, add action, pagination, and row actions.

### Tests and Contracts for User Story 1

- [X] T015 [P] [US1] Add OpenAPI path assertions for booking-policy list/get endpoints in `tests/AtithiSuite.API.Tests/Hotels/HotelOperationalSettingsOpenApiTests.cs`
- [X] T016 [P] [US1] Add route test for `booking-policy-settings` child route in `frontend/src/app/features/property-management/property-management.routes.spec.ts`
- [X] T017 [P] [US1] Add shell tab test for Hotel Booking Policy Settings in `frontend/src/app/features/property-management/property-management-shell.component.spec.ts`
- [X] T018 [P] [US1] Add Admin layout menu test for Booking Policy Settings in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts`
- [X] T019 [P] [US1] Add Owner layout menu test for Booking Policy Settings in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`
- [X] T020 [P] [US1] Add list API integration test for search/status/paging in `tests/AtithiSuite.API.Tests/Hotels/HotelBookingPolicySettingsEndpointsTests.cs`
- [X] T021 [P] [US1] Add Angular list component loading/empty/error tests in `frontend/src/app/features/property-management/hotels/booking-policy-settings.component.spec.ts`

### Implementation for User Story 1

- [X] T022 [US1] Implement scoped list/get methods in `src/AtithiSuite.Application/Services/HotelBookingPolicySettingsService.cs`
- [X] T023 [US1] Add list/get API endpoints in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [X] T024 [US1] Add Angular booking-policy settings service list/get methods in `frontend/src/app/core/services/hotel-booking-policy-settings.service.ts`
- [X] T025 [US1] Add booking-policy route in `frontend/src/app/features/property-management/property-management.routes.ts`
- [X] T026 [US1] Add Hotel Booking Policy Settings tab in `frontend/src/app/features/property-management/property-management-shell.component.ts`
- [X] T027 [US1] Add Admin and Owner Hotel Master menu links in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts` and `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`
- [X] T028 [US1] Implement Amenity Master-consistent list shell, search, status filter, table, paging, loading, empty, and error states in `frontend/src/app/features/property-management/hotels/booking-policy-settings.component.ts`

**Checkpoint**: User Story 1 is independently functional and testable.

---

## Phase 4: User Story 2 - Maintain Booking Policy Settings (Priority: P1)

**Goal**: Authorized users can create, edit, delete/inactivate, and review booking policy settings for each hotel.

**Independent Test**: From the Hotel Booking Policy Settings tab, add a policy for a hotel, edit it, delete it, and verify the grid reflects each change.

### Tests and Contracts for User Story 2

- [X] T029 [P] [US2] Add API integration tests for create, update, delete, duplicate hotel conflict, and active-policy names in `tests/AtithiSuite.API.Tests/Hotels/HotelBookingPolicySettingsEndpointsTests.cs`
- [X] T030 [P] [US2] Add Angular service create/update/delete tests in `frontend/src/app/core/services/hotel-booking-policy-settings.service.spec.ts`
- [X] T031 [P] [US2] Add Angular dialog save/cancel/dirty-state tests in `frontend/src/app/features/property-management/hotels/booking-policy-settings-dialog.component.spec.ts`
- [X] T032 [P] [US2] Add Angular list row action and toast tests in `frontend/src/app/features/property-management/hotels/booking-policy-settings.component.spec.ts`

### Implementation for User Story 2

- [X] T033 [US2] Implement create/update/delete/inactivate methods with duplicate-per-hotel rule in `src/AtithiSuite.Application/Services/HotelBookingPolicySettingsService.cs`
- [X] T034 [US2] Add create/update/delete API endpoints and conflict handling in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [X] T035 [US2] Add Angular service create/update/delete methods and request normalization in `frontend/src/app/core/services/hotel-booking-policy-settings.service.ts`
- [X] T036 [US2] Implement add/edit modal fields, cancellation-policy dropdowns, checkboxes, text areas, and dirty-cancel behavior in `frontend/src/app/features/property-management/hotels/booking-policy-settings-dialog.component.ts`
- [X] T037 [US2] Wire Add Policy, Edit, Delete, save, confirmation, refresh, and toast behavior in `frontend/src/app/features/property-management/hotels/booking-policy-settings.component.ts`
- [X] T038 [US2] Ensure create/update/delete write actor and timestamp metadata in `src/AtithiSuite.Application/Services/HotelBookingPolicySettingsService.cs`

**Checkpoint**: User Stories 1 and 2 both work independently.

---

## Phase 5: User Story 3 - Validate Policy Data (Priority: P2)

**Goal**: Invalid booking-policy data is rejected clearly by the backend and mirrored by user-friendly Angular validation.

**Independent Test**: Submit the add/edit form with missing hotel, invalid ID proof timing, invalid ages, inactive policy references, or overlong text and confirm validation prevents save with clear feedback.

### Tests and Contracts for User Story 3

- [X] T039 [P] [US3] Add API integration tests for invalid `idProofRequiredAt`, inactive policy references, invalid ages, and out-of-scope hotels in `tests/AtithiSuite.API.Tests/Hotels/HotelBookingPolicySettingsEndpointsTests.cs`
- [X] T040 [P] [US3] Add validator tests for required fields, allowed ID proof values, age ranges, text length, and status values in `tests/AtithiSuite.API.Tests/Hotels/HotelBookingPolicySettingsValidatorTests.cs`
- [X] T041 [P] [US3] Add Angular dialog validation tests for required Hotel, minimum age, child age limit, and text length in `frontend/src/app/features/property-management/hotels/booking-policy-settings-dialog.component.spec.ts`
- [X] T042 [P] [US3] Add Angular API error toast tests for validation and conflict responses in `frontend/src/app/features/property-management/hotels/booking-policy-settings.component.spec.ts`

### Implementation for User Story 3

- [X] T043 [US3] Implement FluentValidation rules in `src/AtithiSuite.Application/Validators/Hotel/HotelBookingPolicySettingsRequestValidator.cs`
- [X] T044 [US3] Enforce active cancellation/no-show policy references and hotel scope checks in `src/AtithiSuite.Application/Services/HotelBookingPolicySettingsService.cs`
- [X] T045 [US3] Normalize child age and optional text values before persistence in `src/AtithiSuite.Application/Services/HotelBookingPolicySettingsService.cs`
- [X] T046 [US3] Add Angular form validators and inline validation messages in `frontend/src/app/features/property-management/hotels/booking-policy-settings-dialog.component.ts`
- [X] T047 [US3] Surface backend validation/conflict errors through existing toast helper in `frontend/src/app/features/property-management/hotels/booking-policy-settings.component.ts`

**Checkpoint**: All user stories are independently functional.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Documentation, compatibility, operational readiness, and final verification across the feature.

- [X] T048 [P] Update quickstart validation notes in `specs/010-hotel-booking-policy-settings/quickstart.md`
- [X] T049 [P] Review API/mobile compatibility details in `specs/010-hotel-booking-policy-settings/contracts/hotel-booking-policy-settings.md`
- [X] T050 [P] Confirm no schema migration is required and document rollback in `specs/010-hotel-booking-policy-settings/plan.md`
- [X] T051 Run backend test suite with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore`
- [X] T052 Run Angular development build with `npm run build -- --configuration development` from `frontend/package.json`
- [X] T053 Run Angular unit tests with `npm test -- --watch=false` from `frontend/package.json`
- [ ] T054 Perform manual quickstart validation against `/admin/property/hotels/booking-policy-settings` and `/owner/property/hotels/booking-policy-settings` using `specs/010-hotel-booking-policy-settings/quickstart.md`
- [X] T055 Review generated and hand-written changes for formatting, unrelated diffs, and build artifacts in `.gitignore`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion; blocks all user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 6)**: Depends on all desired user stories being complete.

### User Story Dependencies

- **US1 - Find Booking Policy Settings Under Hotel Master (P1)**: Can start after Foundation. Delivers route/menu/list shell.
- **US2 - Maintain Booking Policy Settings (P1)**: Can start after Foundation, but is easiest after US1 list shell exists for demonstration.
- **US3 - Validate Policy Data (P2)**: Can start after Foundation, but depends on US2 create/update paths for full end-to-end validation.

### Within Each User Story

- Tests and contract assertions should be written first and fail or expose missing implementation.
- DTO/model/service contracts should exist before endpoint/component wiring.
- Backend authoritative rules should be implemented before Angular mirrors them.
- Each story reaches a checkpoint where it can be manually demonstrated without relying on later stories.

---

## Parallel Execution Examples

### User Story 1

```text
Run T016, T017, T018, T019, T020, and T021 in parallel after Foundation.
Then run T022 -> T023 -> T024 -> T025/T026/T027 -> T028.
```

### User Story 2

```text
Run T029, T030, T031, and T032 in parallel.
Then run T033 -> T034 -> T035 -> T036/T037 -> T038.
```

### User Story 3

```text
Run T039, T040, T041, and T042 in parallel.
Then run T043 -> T044/T045 -> T046/T047.
```

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 (US1) so users can reach the feature and see the list shell.
3. Complete Phase 4 (US2) for full add/edit/delete/list value.
4. Stop and validate the quickstart before adding stricter edge-case coverage.

### Incremental Delivery

1. Deliver US1 for discoverability and list/read capability.
2. Deliver US2 for business-value CRUD.
3. Deliver US3 for hardening and policy correctness.
4. Finish Phase 6 verification and operational documentation.

### Team Parallelism

- Backend API/service work and Angular UI/service work can proceed in parallel after shared DTO/model contracts are agreed.
- Test-data and OpenAPI tests can proceed independently of Angular work.
- Admin and Owner layout updates can be split because they touch separate files.

---

## Task Validation

- Total tasks: 55
- Setup tasks: 5
- Foundational tasks: 9
- US1 tasks: 14
- US2 tasks: 10
- US3 tasks: 9
- Polish tasks: 8
- All tasks follow `- [ ] T### [P?] [US?] Description with file path` checklist format.
- All user-story tasks include `[US1]`, `[US2]`, or `[US3]`.
- Setup, Foundational, and Polish tasks intentionally omit story labels.
