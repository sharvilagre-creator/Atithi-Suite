# Tasks: Hotel Operational Settings

**Input**: Design documents from `/specs/009-hotel-operational-settings/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/hotel-operational-settings.md, quickstart.md

**Tests**: Tests are required by the Atithi Suite constitution for backend API, OpenAPI, Angular service, UI, validation, and error-handling changes.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after the shared foundation is complete.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and does not depend on an incomplete task.
- **[Story]**: User story label for story phases only.
- Every task includes concrete file paths.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm existing structure and create shared test/data scaffolding without changing behavior.

- [x] T001 Verify existing `dbo.HotelOperationalSettings` schema, defaults, constraints, and seed rows against `database/hotel_booking_master_tables.sql` and `database/hotel_booking_master_tables_seedData.sql`
- [x] T002 [P] Create hotel operational settings backend test data helper in `tests/AtithiSuite.API.Tests/Hotels/HotelOperationalSettingsTestData.cs`
- [x] T003 [P] Create Angular operational settings model placeholder in `frontend/src/app/core/models/hotel-operational-settings.model.ts`
- [x] T004 [P] Create Angular service spec placeholder in `frontend/src/app/core/services/hotel-operational-settings.service.spec.ts`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared DTOs, validation, service/repository access, API routing, and Angular service foundation required by all stories.

**CRITICAL**: No user story work can begin until this phase is complete.

- [x] T005 Define operational settings DTOs, list query, paged result, request, response, and conflict/error shapes in `src/AtithiSuite.Application/DTOs/Hotel/HotelOperationalSettingsDtos.cs`
- [x] T006 Implement FluentValidation rules for operational settings requests in `src/AtithiSuite.Application/Validators/Hotel/HotelOperationalSettingsRequestValidator.cs`
- [x] T007 Extend hotel property repository contract with operational settings query access in `src/AtithiSuite.Core/Interfaces/IHotelPropertyManagementRepository.cs`
- [x] T008 Implement operational settings query access in `src/AtithiSuite.Infrastructure/Repositories/HotelPropertyManagementRepository.cs`
- [x] T009 Add application service interface and implementation for operational settings CRUD in `src/AtithiSuite.Application/Services/HotelOperationalSettingsService.cs`
- [x] T010 Register operational settings service dependency injection in `src/AtithiSuite.API/Program.cs`
- [x] T011 Add operational settings endpoint methods and shared response helpers in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [x] T012 Add typed operational settings model defaults and option lists in `frontend/src/app/core/models/hotel-operational-settings.model.ts`
- [x] T013 Implement Angular HTTP service skeleton for operational settings CRUD in `frontend/src/app/core/services/hotel-operational-settings.service.ts`

**Checkpoint**: Foundation ready. User story implementation can now proceed.

---

## Phase 3: User Story 1 - Find Operational Settings Under Hotel Master (Priority: P1)

**Goal**: Authorized users can reach Hotel Operational Settings under Hotel Master or the existing property-management hotel area, with Amenity Master-consistent screen conventions.

**Independent Test**: Sign in as an authorized hotel administrator, open Hotel Master or Property Management, select Hotel Operational Settings, and confirm the list shell loads with familiar toolbar/search/action structure.

### Tests and Contracts for User Story 1

- [x] T014 [P] [US1] Add route/menu visibility tests for operational settings navigation in `frontend/src/app/features/property-management/property-management-shell.component.spec.ts`
- [x] T015 [P] [US1] Add route configuration test coverage for operational settings lazy route in `frontend/src/app/features/property-management/property-management.routes.spec.ts`
- [x] T016 [P] [US1] Add OpenAPI path assertions for operational settings endpoints in `tests/AtithiSuite.API.Tests/Hotels/HotelOperationalSettingsOpenApiTests.cs`

### Implementation for User Story 1

- [x] T017 [US1] Wire Hotel Operational Settings route under the existing hotel master/property-management area in `frontend/src/app/features/property-management/property-management.routes.ts`
- [x] T018 [US1] Update property-management shell tabs/navigation to show Hotel Operational Settings consistently in `frontend/src/app/features/property-management/property-management-shell.component.ts`
- [x] T019 [US1] Refactor the operational settings component shell to use Amenity Master toolbar/grid/action conventions in `frontend/src/app/features/property-management/hotels/operational-settings.component.ts`

**Checkpoint**: User Story 1 can be demonstrated independently.

---

## Phase 4: User Story 2 - List Existing Operational Settings (Priority: P1)

**Goal**: Administrators can review operational settings in a searchable, paged grid with all required columns.

**Independent Test**: Open the Hotel Operational Settings tab with seeded settings, search by hotel name/status, and verify the grid columns and empty state.

### Tests and Contracts for User Story 2

- [x] T020 [P] [US2] Add backend list/search/status integration tests in `tests/AtithiSuite.API.Tests/Hotels/HotelOperationalSettingsEndpointsTests.cs`
- [x] T021 [P] [US2] Add Angular service list query tests in `frontend/src/app/core/services/hotel-operational-settings.service.spec.ts`
- [x] T022 [P] [US2] Add Angular grid, loading, search, and empty-state tests in `frontend/src/app/features/property-management/hotels/operational-settings.component.spec.ts`

### Implementation for User Story 2

- [x] T023 [US2] Implement list/search/status/sort query handling in `src/AtithiSuite.Application/Services/HotelOperationalSettingsService.cs`
- [x] T024 [US2] Implement `GET /api/v1/property/hotel-operational-settings` response behavior in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [x] T025 [US2] Implement `listSettings` query parameters and paged response adaptation in `frontend/src/app/core/services/hotel-operational-settings.service.ts`
- [x] T026 [US2] Render required grid columns, paging/search controls, loading state, and empty state in `frontend/src/app/features/property-management/hotels/operational-settings.component.ts`

**Checkpoint**: User Story 2 can be demonstrated independently.

---

## Phase 5: User Story 3 - Add Hotel Operational Settings (Priority: P1)

**Goal**: Administrators can add operational settings for a hotel using the required fields and recommended defaults.

**Independent Test**: Open Add Hotel Operational Settings, choose a hotel, confirm defaults, save valid data, and verify the new row appears in the list.

### Tests and Contracts for User Story 3

- [x] T027 [P] [US3] Add backend create/defaults/validation/duplicate-conflict integration tests in `tests/AtithiSuite.API.Tests/Hotels/HotelOperationalSettingsEndpointsTests.cs`
- [x] T028 [P] [US3] Add Angular service create payload tests in `frontend/src/app/core/services/hotel-operational-settings.service.spec.ts`
- [x] T029 [P] [US3] Add Angular add dialog default-value and validation tests in `frontend/src/app/features/property-management/hotels/operational-settings.component.spec.ts`

### Implementation for User Story 3

- [x] T030 [P] [US3] Create add/edit dialog component with all operational settings fields in `frontend/src/app/features/property-management/hotels/operational-settings-dialog.component.ts`
- [x] T031 [US3] Implement create validation, hotel scope check, duplicate hotel conflict, and audit stamping in `src/AtithiSuite.Application/Services/HotelOperationalSettingsService.cs`
- [x] T032 [US3] Implement `POST /api/v1/property/hotel-operational-settings` in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [x] T033 [US3] Implement `createSetting` in `frontend/src/app/core/services/hotel-operational-settings.service.ts`
- [x] T034 [US3] Connect Add action, defaults, field validation, save success, conflict errors, and list refresh in `frontend/src/app/features/property-management/hotels/operational-settings.component.ts`

**Checkpoint**: User Story 3 can be demonstrated independently.

---

## Phase 6: User Story 4 - Edit Hotel Operational Settings (Priority: P2)

**Goal**: Administrators can edit saved settings without recreating hotel setup or overwriting unrelated hotel sections.

**Independent Test**: Select an existing row, edit values, save, and verify the grid and later edit view show the updated values.

### Tests and Contracts for User Story 4

- [x] T035 [P] [US4] Add backend get/update/not-found/conflict integration tests in `tests/AtithiSuite.API.Tests/Hotels/HotelOperationalSettingsEndpointsTests.cs`
- [x] T036 [P] [US4] Add Angular service get/update tests in `frontend/src/app/core/services/hotel-operational-settings.service.spec.ts`
- [x] T037 [P] [US4] Add Angular edit dialog population, validation, and refresh tests in `frontend/src/app/features/property-management/hotels/operational-settings.component.spec.ts`

### Implementation for User Story 4

- [x] T038 [US4] Implement get-by-id and update service behavior with hotel scope and duplicate target-hotel checks in `src/AtithiSuite.Application/Services/HotelOperationalSettingsService.cs`
- [x] T039 [US4] Implement `GET` and `PUT /api/v1/property/hotel-operational-settings/{id}` in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [x] T040 [US4] Implement `getSetting` and `updateSetting` in `frontend/src/app/core/services/hotel-operational-settings.service.ts`
- [x] T041 [US4] Connect row Edit action, populated dialog state, unsaved-change guard behavior, save errors, and list refresh in `frontend/src/app/features/property-management/hotels/operational-settings.component.ts`

**Checkpoint**: User Story 4 can be demonstrated independently.

---

## Phase 7: User Story 5 - Delete Hotel Operational Settings (Priority: P3)

**Goal**: Administrators can remove obsolete settings through a confirmed delete action that preserves operational history where needed.

**Independent Test**: Delete an existing setting from the list, confirm deletion, and verify the row is removed from active results or shown as Inactive according to the implemented pattern.

### Tests and Contracts for User Story 5

- [x] T042 [P] [US5] Add backend delete/inactivate/not-found/scope tests in `tests/AtithiSuite.API.Tests/Hotels/HotelOperationalSettingsEndpointsTests.cs`
- [x] T043 [P] [US5] Add Angular service delete tests in `frontend/src/app/core/services/hotel-operational-settings.service.spec.ts`
- [x] T044 [P] [US5] Add Angular delete confirmation, blocked delete, success, and refresh tests in `frontend/src/app/features/property-management/hotels/operational-settings.component.spec.ts`

### Implementation for User Story 5

- [x] T045 [US5] Implement delete-as-inactivate behavior with audit stamping in `src/AtithiSuite.Application/Services/HotelOperationalSettingsService.cs`
- [x] T046 [US5] Implement `DELETE /api/v1/property/hotel-operational-settings/{id}` in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [x] T047 [US5] Implement `deleteSetting` in `frontend/src/app/core/services/hotel-operational-settings.service.ts`
- [x] T048 [US5] Connect row Delete action, confirmation, blocked/error messaging, and list refresh in `frontend/src/app/features/property-management/hotels/operational-settings.component.ts`

**Checkpoint**: User Story 5 can be demonstrated independently.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Final verification, quality gates, contract review, and operational readiness across all stories.

- [x] T049 [P] Review OpenAPI output and documented contract alignment in `specs/009-hotel-operational-settings/contracts/hotel-operational-settings.md`
- [x] T050 [P] Update quickstart verification notes with any final implemented route or delete behavior in `specs/009-hotel-operational-settings/quickstart.md`
- [x] T051 [P] Review monitoring, rollback, and audit assumptions for operational settings in `specs/009-hotel-operational-settings/plan.md`
- [x] T052 Run backend build and tests listed in `specs/009-hotel-operational-settings/quickstart.md`
- [x] T053 Run frontend build and tests listed in `specs/009-hotel-operational-settings/quickstart.md`
- [x] T054 Verify all acceptance smoke test steps in `specs/009-hotel-operational-settings/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Phase 1 and blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Phase 2.
- **User Story 2 (Phase 4)**: Depends on Phase 2; can run in parallel with User Story 1 after routes are agreed, but is usually the best MVP with User Story 1.
- **User Story 3 (Phase 5)**: Depends on Phase 2 and benefits from User Story 2 list refresh behavior.
- **User Story 4 (Phase 6)**: Depends on Phase 2 and benefits from User Story 2 list row selection.
- **User Story 5 (Phase 7)**: Depends on Phase 2 and benefits from User Story 2 list row actions.
- **Polish (Phase 8)**: Depends on all desired stories being complete.

### User Story Dependencies

- **US1 - Find Operational Settings Under Hotel Master**: Can start after foundation.
- **US2 - List Existing Operational Settings**: Can start after foundation and is independently testable through API and direct route access.
- **US3 - Add Hotel Operational Settings**: Can start after foundation; list refresh is easiest after US2.
- **US4 - Edit Hotel Operational Settings**: Can start after foundation; list row action is easiest after US2.
- **US5 - Delete Hotel Operational Settings**: Can start after foundation; list row action is easiest after US2.

### Parallel Opportunities

- T002, T003, and T004 can run in parallel.
- T014, T015, and T016 can run in parallel.
- T020, T021, and T022 can run in parallel.
- T027, T028, and T029 can run in parallel.
- T035, T036, and T037 can run in parallel.
- T042, T043, and T044 can run in parallel.
- Backend tests and Angular tests for different user stories can run in parallel after Phase 2 if workers avoid editing the same files at the same time.
- API/service implementation and Angular dialog implementation can run in parallel for US3 because they primarily touch different files.

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 to expose the workspace.
3. Complete US2 to deliver a read-only but correct operational settings grid.
4. Complete US3 to make the feature useful for adding settings.
5. Validate with backend tests, Angular tests, and quickstart smoke steps before proceeding.

### Incremental Delivery

1. Add US1 navigation and shell, then test independently.
2. Add US2 listing, then test independently.
3. Add US3 create flow, then test independently.
4. Add US4 edit flow, then test independently.
5. Add US5 delete/inactivate flow, then test independently.
6. Run Phase 8 verification and update docs.

### TDD Order

For each user story, write the backend integration/OpenAPI and Angular service/component tests first, verify they fail because behavior is missing, then implement the story tasks until those tests pass.

## Notes

- [P] tasks use separate files or can be completed before shared implementation work begins.
- Story labels map directly to the five user stories in `specs/009-hotel-operational-settings/spec.md`.
- The existing untracked `frontend/src/app/features/property-management/hotels/operational-settings.component.ts` should be treated as current work and upgraded, not discarded.
- The plan reuses the existing table and entity; schema migration tasks are intentionally omitted unless implementation discovers drift from `database/hotel_booking_master_tables.sql`.
