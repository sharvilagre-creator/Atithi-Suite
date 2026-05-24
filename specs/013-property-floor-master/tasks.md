# Tasks: Property Floor Master

**Input**: Design documents from `/specs/013-property-floor-master/`  
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/property-floor-master.md, quickstart.md

**Tests**: Required by the Atithi Suite Constitution for Angular route, UI, validation, and error-handling behavior. Backend floor endpoint tests already exist and are confirmed before implementation.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and has no dependency on incomplete tasks
- **[Story]**: Maps the task to a user story from `spec.md`
- Every task includes an exact file path

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm the existing Floor Master backend and the Property Setup UI surfaces that will host the screen.

- [X] T001 Confirm the `Floors` table contains HotelId, BuildingId, FloorCode, FloorName, FloorNumber, Description, DisplayOrder, Status, and soft-delete fields in `database/hotel_booking_master_tables.sql`
- [X] T002 Confirm existing floor DTO fields and request shape in `src/AtithiSuite.Application/DTOs/RoomSetup/FloorDtos.cs`
- [X] T003 Confirm existing floor CRUD and building selector endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [X] T004 [P] Confirm existing floor validation, duplicate-code handling, and soft-delete behavior in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [X] T005 [P] Review Buildings / Wings Master UI conventions in `frontend/src/app/features/property-management/hotels/building-list.component.ts`
- [X] T006 [P] Review Buildings / Wings Master styling conventions in `frontend/src/app/features/property-management/hotels/building-list.component.css`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared route, service, and model foundation required before the user stories can be completed.

**CRITICAL**: No user story can be fully delivered until this phase is complete.

- [X] T007 Confirm `RoomApiService` exposes `listBuildings`, `listFloors`, `createFloor`, `updateFloor`, and `deleteFloor` in `frontend/src/app/core/services/room-api.service.ts`
- [X] T008 Confirm `FloorMaster`, `BuildingSelector`, and `UpsertFloorRequest` contain all requested fields in `frontend/src/app/core/models/room-setup.model.ts`
- [X] T009 Confirm `HotelPropertyService.listHotels` can provide hotel options for Floor Master filters and forms in `frontend/src/app/core/services/hotel-property.service.ts`
- [X] T010 Add a Property Management `floors` child route loading the Floor Master component in `frontend/src/app/features/property-management/property-management.routes.ts`
- [X] T011 [P] Add route coverage for the Property Management `floors` child route in `frontend/src/app/features/property-management/property-management.routes.spec.ts`
- [X] T012 Update Masters / Setup Floors route to `property/hotels/floors` in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T013 [P] Update menu route coverage for Admin and Owner Floor links in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`
- [X] T014 [P] Update Admin layout master-item route expectation in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts`
- [X] T015 [P] Update Owner layout master-item route expectation in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`

**Checkpoint**: The application can route to a Property Setup Floor Master screen.

---

## Phase 3: User Story 1 - List Floors From Property Setup (Priority: P1)

**Goal**: An authorized user can open Property Setup -> Floors and review floors in a grid that matches Buildings / Wings Master.

**Independent Test**: Open `/admin/property/hotels/floors` or `/owner/property/hotels/floors` and verify hotel/building/floor rows render with filters and required columns.

### Tests and Contracts for User Story 1

- [X] T016 [P] [US1] Add component test data for hotels, buildings, and floor rows in `frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts`
- [X] T017 [P] [US1] Add component test for listing Hotel Name, Building Name, Floor Code, and Floor Name in `frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts`
- [X] T018 [P] [US1] Add component test for search, hotel, building, and status filtering in `frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts`

### Implementation for User Story 1

- [X] T019 [US1] Create the standalone Property Floor Master component shell in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T020 [US1] Load hotels with `HotelPropertyService.listHotels` in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T021 [US1] Load buildings and floors per hotel with `RoomApiService` and `forkJoin` in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T022 [US1] Build the grid with Hotel Name, Building Name, Floor Code, Floor Name, Floor Number, Display Order, Status, and Actions in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T023 [US1] Implement search, hotel, building, and status filters in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T024 [US1] Add loading, error, and empty-state rendering in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T025 [US1] Style toolbar, grid, actions, and responsive behavior to match Buildings / Wings Master in `frontend/src/app/features/property-management/hotels/floor-list.component.css`

**Checkpoint**: User Story 1 is independently functional and testable.

---

## Phase 4: User Story 2 - Add and Edit Floor Rows (Priority: P1)

**Goal**: An authorized user can add and edit floor rows with the requested fields and required validation.

**Independent Test**: Add `G - Ground Floor`, edit display order or description, reload, and verify the saved row remains correct.

### Tests and Contracts for User Story 2

- [X] T026 [P] [US2] Add component test for Add Floor payload normalization and API call in `frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts`
- [X] T027 [P] [US2] Add component test for Edit Floor dialog population and update API call in `frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts`
- [X] T028 [P] [US2] Add component test for required Hotel, Building / Wing, Floor Code, and Floor Name validation in `frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts`

### Implementation for User Story 2

- [X] T029 [US2] Add Add/Edit modal with Hotel, Building / Wing, Floor Code, Floor Name, Floor Number, Description, Display Order, and Status fields in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T030 [US2] Populate Building / Wing options from the selected hotel and default to the first active building in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T031 [US2] Implement Floor Draft state for add, edit, cancel, dirty close confirmation, and reset behavior in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T032 [US2] Normalize Floor Code to uppercase, trim text values, normalize status, and clamp Display Order in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T033 [US2] Call `RoomApiService.createFloor` and `RoomApiService.updateFloor` with the selected hotel in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T034 [US2] Show success and error toasts for add/edit outcomes in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T035 [US2] Style the modal and form grid to match Buildings / Wings Master in `frontend/src/app/features/property-management/hotels/floor-list.component.css`

**Checkpoint**: User Stories 1 and 2 both work independently.

---

## Phase 5: User Story 3 - Delete Floors Safely and Surface Errors (Priority: P2)

**Goal**: An authorized user can delete a floor through the soft-delete API and receives useful feedback for invalid or failed operations.

**Independent Test**: Delete a floor after confirmation and verify it disappears from the grid; force a duplicate code or backend failure and verify the toast error is shown.

### Tests and Contracts for User Story 3

- [X] T036 [P] [US3] Add component test for Delete confirmation and `RoomApiService.deleteFloor` call in `frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts`
- [X] T037 [P] [US3] Add component test that backend save errors are shown without closing the dialog in `frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts`
- [X] T038 [P] [US3] Add component test that backend delete errors are shown in `frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts`

### Implementation for User Story 3

- [X] T039 [US3] Implement Delete action with browser confirmation and `RoomApiService.deleteFloor` in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T040 [US3] Keep the modal open and preserve draft values when create/update fails in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T041 [US3] Reload floor data after successful create, update, or delete operations in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`
- [X] T042 [US3] Surface backend validation messages for duplicate floor code and invalid building ownership in `frontend/src/app/features/property-management/hotels/floor-list.component.ts`

**Checkpoint**: All user stories are independently functional.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Final validation, documentation, and cleanup across the feature.

- [X] T043 [P] Update quickstart validation notes for commands and routes in `specs/013-property-floor-master/quickstart.md`
- [X] T044 [P] Review the UI/API contract fields and examples in `specs/013-property-floor-master/contracts/property-floor-master.md`
- [X] T045 [P] Run Angular tests from `frontend/package.json` using `npm.cmd test -- --watch=false`
- [X] T046 Run Angular build from `frontend/package.json` using `npm.cmd run build`
- [X] T047 If default build output is locked, verify using `npm.cmd run build -- --output-path=dist-verify` and remove `frontend/dist-verify`
- [X] T048 Run `git diff --check` for `frontend/src/app/features/property-management/`, `frontend/src/app/shared/navigation/`, `frontend/src/app/shared/layouts/`, and `specs/013-property-floor-master/`
- [X] T049 Document audit-log follow-up for floor setup changes in `specs/013-property-floor-master/plan.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup; blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Foundational.
- **User Story 2 (Phase 4)**: Depends on Foundational and is easiest after User Story 1 because it extends the same component state.
- **User Story 3 (Phase 5)**: Depends on Foundational and can start after the row action model exists.
- **Polish (Phase 6)**: Depends on completed desired user stories.

### User Story Dependencies

- **US1 List Floors From Property Setup**: MVP scope; can be delivered first.
- **US2 Add and Edit Floor Rows**: Depends on the component shell and hotel/building/floor loading from US1.
- **US3 Delete Floors Safely and Surface Errors**: Builds on the row action and toast patterns from US1 and US2.

### Parallel Opportunities

- T004, T005, and T006 can run in parallel during setup.
- T011, T013, T014, and T015 can run in parallel after route decisions are made because they touch different spec files.
- T016, T017, and T018 can run in parallel with implementation tasks T019 through T025 if using TDD.
- T026, T027, and T028 can run in parallel because they cover different component behaviors.
- T036, T037, and T038 can run in parallel because they cover different error/delete paths.
- T043, T044, and T045 can run in parallel during polish.

---

## Parallel Execution Examples

### User Story 1

```text
Task A: T017 listing component test in frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts
Task B: T022 grid template implementation in frontend/src/app/features/property-management/hotels/floor-list.component.ts
Task C: T025 CSS styling in frontend/src/app/features/property-management/hotels/floor-list.component.css
```

### User Story 2

```text
Task A: T026 add-floor API-call test in frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts
Task B: T029 add/edit modal template in frontend/src/app/features/property-management/hotels/floor-list.component.ts
Task C: T035 modal styling in frontend/src/app/features/property-management/hotels/floor-list.component.css
```

### User Story 3

```text
Task A: T036 delete confirmation test in frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts
Task B: T039 delete action implementation in frontend/src/app/features/property-management/hotels/floor-list.component.ts
Task C: T038 delete error test in frontend/src/app/features/property-management/hotels/floor-list.component.spec.ts
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 tasks T016-T025.
3. Validate that Property Setup -> Floors opens and lists existing floors.
4. Stop for review or demo.

### Incremental Delivery

1. Deliver US1 so floors are discoverable and reviewable under Property Setup.
2. Deliver US2 so users can add and edit floor records.
3. Deliver US3 so users can delete rows and see backend validation/errors.
4. Run polish tasks and quickstart validation.

### Final Validation

1. Run `npm.cmd test -- --watch=false` from `frontend/`.
2. Run `npm.cmd run build` from `frontend/`.
3. If `frontend/dist` is locked, run `npm.cmd run build -- --output-path=dist-verify` and remove `frontend/dist-verify`.
4. Run the manual smoke test in `specs/013-property-floor-master/quickstart.md`.
