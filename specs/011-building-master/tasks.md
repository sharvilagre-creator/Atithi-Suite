# Tasks: Building Master in Hotel Wizard

**Input**: Design documents from `/specs/011-building-master/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/hotel-building-master.md, quickstart.md

**Tests**: Required by the Atithi Suite Constitution and this feature plan. Backend integration tests, API/OpenAPI compatibility checks, Angular UI/model validation tests, and build verification are included.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and has no dependency on incomplete tasks
- **[Story]**: Maps the task to a user story from `spec.md`
- Every task includes an exact file path

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm existing project surfaces and prepare shared contracts for the Building Master tab.

- [X] T001 Confirm the current hotel wizard payload and save flow in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [X] T002 Confirm the existing `Building` entity fields and relationships in `src/AtithiSuite.Core/Entities/RoomSetupEntities.cs`
- [X] T003 [P] Confirm the existing `Buildings` table schema and indexes in `database/hotel_booking_master_tables.sql`
- [X] T004 [P] Review the hotel wizard API contract expectations in `specs/011-building-master/contracts/hotel-building-master.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared backend and frontend contract foundation required before any story can be completed.

**CRITICAL**: No user story can be fully delivered until this phase is complete.

- [X] T005 Add the `buildings` collection to `CreateHotelWizardRequest` and define `HotelBuildingRequest` in `src/AtithiSuite.Application/DTOs/Hotel/HotelPropertyDtos.cs`
- [X] T006 Add `buildings` and `HotelBuildingRequest` to the Angular hotel property model in `frontend/src/app/core/models/hotel-property.model.ts`
- [X] T007 Add the `Hotel.Buildings` navigation collection in `src/AtithiSuite.Core/Entities/Hotel.cs`
- [X] T008 Configure the `Hotel` to `Building` relationship and hotel-scoped building code unique index in `src/AtithiSuite.Infrastructure/Data/AppDbContext.cs`
- [X] T009 Enable string enum JSON serialization for hotel wizard `saveMode` values in `src/AtithiSuite.API/Program.cs`
- [X] T010 [P] Add OpenAPI/schema review notes for the updated hotel wizard payload in `specs/011-building-master/contracts/hotel-building-master.md`

**Checkpoint**: Hotel wizard payload can carry building rows end-to-end.

---

## Phase 3: User Story 1 - Add Building While Creating Hotel (Priority: P1)

**Goal**: A hotel administrator can add one or more building rows inside the Add Hotel wizard and persist them with a new hotel draft or activation.

**Independent Test**: Start Add Hotel, add a MAIN building in the Building Master tab, save as draft, reopen the hotel, and verify the building is listed.

### Tests and Contracts for User Story 1

- [X] T011 [P] [US1] Add backend integration test for creating a hotel with building rows in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyBuildingEndpointsTests.cs`
- [X] T012 [P] [US1] Add Angular model/default test coverage for default `buildings: []` in `frontend/src/app/core/models/hotel-property.model.spec.ts`
- [X] T013 [P] [US1] Add Angular UI test that the Buildings tab appears after Amenities & Media in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.spec.ts`

### Implementation for User Story 1

- [X] T014 [US1] Build building persistence for create hotel by mapping request rows to `Building` entities in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [X] T015 [US1] Include non-deleted building rows in the edit payload returned by `GetHotelAsync` in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [X] T016 [US1] Add the Buildings tab entry after Amenities & Media in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [X] T017 [US1] Add the Building Master form fields and Add Building action in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [X] T018 [US1] Add the Building Master listing grid with Hotel Name, Building Code, Building Name, Display Order, Status, and Actions in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [X] T019 [US1] Style the Building Master form and grid to match the existing hotel wizard and amenities-master table style in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.css`

**Checkpoint**: User Story 1 is independently functional and testable.

---

## Phase 4: User Story 2 - Edit or Delete Building Rows (Priority: P2)

**Goal**: A hotel administrator can edit existing building rows and remove incorrect rows while editing a hotel.

**Independent Test**: Open a hotel with buildings, edit one building, delete another, save, reopen, and verify only retained rows appear with updated values.

### Tests and Contracts for User Story 2

- [X] T020 [P] [US2] Add backend integration test for update hotel building edit and soft-delete behavior in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyBuildingEndpointsTests.cs`
- [X] T021 [P] [US2] Add Angular UI test for Edit, Update Building, Cancel, and Delete actions in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.spec.ts`

### Implementation for User Story 2

- [X] T022 [US2] Implement hotel update building upsert and omission-based soft-delete behavior in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [X] T023 [US2] Preserve existing building IDs when editing rows in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [X] T024 [US2] Implement Edit, Update Building, Cancel, and Delete row actions in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [X] T025 [US2] Ensure deleted building rows are omitted from active building selectors used by floor setup in `src/AtithiSuite.Application/Services/RoomSetupService.cs`

**Checkpoint**: User Stories 1 and 2 both work independently.

---

## Phase 5: User Story 3 - Prevent Invalid Building Setup (Priority: P3)

**Goal**: A hotel administrator gets clear validation feedback for blank, duplicate, malformed, or invalid building values without losing valid rows.

**Independent Test**: Try blank required fields, duplicate building codes, invalid code characters, and invalid status values; verify each is rejected by the UI or backend as appropriate.

### Tests and Contracts for User Story 3

- [X] T026 [P] [US3] Add backend integration test for duplicate building code rejection in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyBuildingEndpointsTests.cs`
- [X] T027 [P] [US3] Add backend validation test for required fields, invalid code characters, display order, and status in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyBuildingEndpointsTests.cs`
- [X] T028 [P] [US3] Add Angular validation test for blank and duplicate building rows in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.spec.ts`

### Implementation for User Story 3

- [X] T029 [US3] Add backend FluentValidation rules for `Buildings` rows in `src/AtithiSuite.Application/Validators/Hotel/CreateHotelWizardRequestValidator.cs`
- [X] T030 [US3] Normalize building codes, trim names/descriptions, clamp display order, and default status in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [X] T031 [US3] Add Angular client-side validation and visible error messages for required, duplicate, and malformed building rows in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [X] T032 [US3] Keep the user in the wizard and surface API validation failures through the existing message area in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`

**Checkpoint**: All user stories are independently functional.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Final validation, documentation, and compatibility checks across the feature.

- [X] T033 [P] Update quickstart verification notes if commands or paths change in `specs/011-building-master/quickstart.md`
- [X] T034 [P] Review generated Swagger/OpenAPI output includes `HotelBuildingRequest` fields for `/api/v1/property/hotels` in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [X] T035 [P] Run Angular production build from `frontend/package.json` using `npm run build`
- [X] T036 Run backend integration tests from `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [X] T037 Run `git diff --check` for Building Master changes across `src/`, `frontend/src/app/`, `tests/`, and `specs/011-building-master/`
- [X] T038 Document audit-log follow-up for property setup changes in `specs/011-building-master/plan.md`
- [X] T039 Remove any temporary isolated test output directories such as `.test-out/` from `C:/Data/GitRepos/Atithi-Suite/`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup; blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Foundational.
- **User Story 2 (Phase 4)**: Depends on Foundational and is easiest after User Story 1 because it extends the same grid and persistence path.
- **User Story 3 (Phase 5)**: Depends on Foundational and can start after the row model exists.
- **Polish (Phase 6)**: Depends on completed desired user stories.

### User Story Dependencies

- **US1 Add Building While Creating Hotel**: MVP scope; can be delivered first.
- **US2 Edit or Delete Building Rows**: Builds on the same UI grid and update payload, but can be validated independently on an existing hotel.
- **US3 Prevent Invalid Building Setup**: Cross-cuts create and update flows; validation can be added after the field model exists.

### Parallel Opportunities

- T003 and T004 can run in parallel during setup.
- T010 can run in parallel with backend model tasks T005-T009 after contracts are understood.
- T011, T012, and T013 can run in parallel because they touch backend tests, model tests, and UI tests.
- T020 and T021 can run in parallel because they touch backend and frontend test files.
- T026, T027, and T028 can run in parallel if backend validation and Angular validation tests are split carefully.
- T033, T034, and T035 can run in parallel during polish.

---

## Parallel Execution Examples

### User Story 1

```text
Task A: T011 backend integration test in tests/AtithiSuite.API.Tests/Hotels/HotelPropertyBuildingEndpointsTests.cs
Task B: T013 Angular tab-order UI test in frontend/src/app/features/property-management/hotels/hotel-wizard.component.spec.ts
Task C: T019 CSS styling in frontend/src/app/features/property-management/hotels/hotel-wizard.component.css
```

### User Story 2

```text
Task A: T020 backend edit/delete integration test in tests/AtithiSuite.API.Tests/Hotels/HotelPropertyBuildingEndpointsTests.cs
Task B: T021 Angular row-action UI test in frontend/src/app/features/property-management/hotels/hotel-wizard.component.spec.ts
```

### User Story 3

```text
Task A: T027 backend validation test in tests/AtithiSuite.API.Tests/Hotels/HotelPropertyBuildingEndpointsTests.cs
Task B: T028 Angular validation test in frontend/src/app/features/property-management/hotels/hotel-wizard.component.spec.ts
Task C: T029 FluentValidation rules in src/AtithiSuite.Application/Validators/Hotel/CreateHotelWizardRequestValidator.cs
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 tasks T011-T019.
3. Validate by creating a hotel draft with a MAIN building and reopening the hotel.
4. Stop for review or demo.

### Incremental Delivery

1. Deliver US1 so new hotel drafts can store buildings.
2. Deliver US2 so existing hotel building rows can be edited or removed.
3. Deliver US3 so invalid setup is rejected clearly and consistently.
4. Run polish tasks and quickstart validation.

### Final Validation

1. Run `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore -p:OutDir=C:\Data\GitRepos\Atithi-Suite\.test-out\ --logger "console;verbosity=minimal"`.
2. Run `npm run build` from `frontend/`.
3. Run manual smoke test from `specs/011-building-master/quickstart.md`.
4. Remove `.test-out/` after verification.
