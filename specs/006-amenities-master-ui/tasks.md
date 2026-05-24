# Tasks: Amenities Master UI

**Input**: Design documents from `/specs/006-amenities-master-ui/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/amenities-master-ui.md](./contracts/amenities-master-ui.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite constitution. Angular service, UI, validation, query-param, and error-handling tests are included. Backend integration tests are included where UI requirements require API contract changes.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after setup and foundational tasks.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and has no dependency on incomplete tasks in the same phase
- **[Story]**: User story label from [spec.md](./spec.md)
- Every task includes an exact path to update or verify

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Prepare the Angular project and feature folders for Material table-based screens.

- [X] T001 Add Angular Material and CDK dependencies in `frontend/package.json` and `frontend/package-lock.json`
- [X] T002 Configure the Angular Material theme, table density, dialog, form-field, and snackbar baseline styles in `frontend/src/styles.css`
- [X] T003 [P] Create the Amenities Master feature folder scaffold under `frontend/src/app/features/amenities-master/`
- [X] T004 [P] Create feature subfolders for `amenity-categories`, `amenities`, `hotel-amenities`, `room-type-amenities`, `room-amenities`, and `shared` under `frontend/src/app/features/amenities-master/`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared models, services, query-param handling, backend list contracts, and reusable UI helpers needed by all user stories.

**CRITICAL**: No user story work can begin until this phase is complete.

### Tests and Contracts

- [ ] T005 [P] Add amenity model and payload type tests in `frontend/src/app/core/models/amenity.model.spec.ts`
- [X] T006 [P] Add list query parsing, serialization, and defaults tests in `frontend/src/app/features/amenities-master/amenity-list-query.spec.ts`
- [X] T007 [P] Add amenity service query-param and paged-response adaptation tests in `frontend/src/app/core/services/amenity-master.service.spec.ts`
- [X] T008 [P] Add backend integration tests for `page`, `size`, `sort`, and `search` on amenity category and amenity lists in `tests/AtithiSuite.API.Tests/Amenities/AmenityListQueryEndpointsTests.cs`

### Implementation

- [X] T009 [P] Add amenity category, amenity, assignment, target selector, list query, and paged-list interfaces in `frontend/src/app/core/models/amenity.model.ts`
- [X] T010 [P] Implement shared list query helpers in `frontend/src/app/features/amenities-master/amenity-list-query.ts`
- [X] T011 Implement the `AmenityMasterService` shell, shared HTTP query builder, and paged-response adapter in `frontend/src/app/core/services/amenity-master.service.ts`
- [X] T012 Update category and amenity list actions to accept `page`, `size`, `sort`, and `search` in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T013 Update the UI/API query contract details in `specs/006-amenities-master-ui/contracts/amenities-master-ui.md`
- [X] T014 Update the backend amenity API contract with paged list query details in `specs/005-amenity-endpoints/contracts/amenity-api.md`
- [X] T015 [P] Add shared form error mapping helpers in `frontend/src/app/features/amenities-master/amenity-form-errors.ts`
- [X] T016 [P] Add shared empty, loading, and recoverable error state component in `frontend/src/app/features/amenities-master/shared/amenity-empty-state.component.ts`
- [X] T017 [P] Add unsaved-change guard utilities in `frontend/src/app/features/amenities-master/amenity-unsaved-changes.guard.ts`

**Checkpoint**: Angular Material, shared models, shared query handling, service shell, and backend list-query contract support are ready.

---

## Phase 3: User Story 1 - Open Amenities Master Workspace (Priority: P1)

**Goal**: Authorized users can discover the "Amenities Master" menu and navigate to all five setup screens.

**Independent Test**: Sign in as an authorized user, open the main navigation, select "Amenities Master", and confirm the five setup routes are reachable; sign in without access and confirm the menu is not available.

### Tests for User Story 1

- [ ] T018 [P] [US1] Add admin menu visibility and link tests in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts`
- [ ] T019 [P] [US1] Add owner menu visibility and link tests in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`
- [ ] T020 [P] [US1] Add shell navigation and default route tests in `frontend/src/app/features/amenities-master/amenities-master-shell.component.spec.ts`

### Implementation for User Story 1

- [X] T021 [US1] Implement lazy Amenities Master routes for all five screens in `frontend/src/app/features/amenities-master/amenities-master.routes.ts`
- [X] T022 [US1] Implement the workspace shell and internal navigation in `frontend/src/app/features/amenities-master/amenities-master-shell.component.ts`
- [X] T023 [US1] Add shell responsive layout styles in `frontend/src/app/features/amenities-master/amenities-master-shell.component.css`
- [X] T024 [US1] Register admin and owner lazy route entries in `frontend/src/app/app.routes.ts`
- [X] T025 [US1] Add the "Amenities Master" menu entry and child links in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts`
- [X] T026 [US1] Add the "Amenities Master" menu entry and child links in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`

**Checkpoint**: User Story 1 is independently demoable with navigation and placeholder route targets.

---

## Phase 4: User Story 2 - Maintain Amenity Categories (Priority: P1)

**Goal**: Administrators can list, search, add, and edit amenity categories using a Material table and validated form.

**Independent Test**: Open the Amenity Categories list, create a new category, edit it, and confirm the current query-param table state refreshes with the updated category.

### Tests and Contracts for User Story 2

- [ ] T027 [P] [US2] Add API integration tests for category paging, search, sort, create, and update in `tests/AtithiSuite.API.Tests/Amenities/AmenityCategoryEndpointsTests.cs`
- [ ] T028 [P] [US2] Add category service tests for list, create, update, duplicate, and validation error mapping in `frontend/src/app/core/services/amenity-master.service.spec.ts`
- [ ] T029 [P] [US2] Add category `MatTable`, paginator, sort, search, and query-param tests in `frontend/src/app/features/amenities-master/amenity-categories/amenity-category-list.component.spec.ts`
- [ ] T030 [P] [US2] Add category add/edit form validation and error-handling tests in `frontend/src/app/features/amenities-master/amenity-categories/amenity-category-dialog.component.spec.ts`

### Implementation for User Story 2

- [X] T031 [US2] Implement `PUT /api/v1/amenity-categories/{id}` category update behavior in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T032 [US2] Add amenity category list, create, and update methods in `frontend/src/app/core/services/amenity-master.service.ts`
- [X] T033 [US2] Implement the amenity category add/edit dialog in `frontend/src/app/features/amenities-master/amenity-categories/amenity-category-dialog.component.ts`
- [X] T034 [US2] Implement the amenity category `MatTable` list with paginator, sort, search, empty state, and reload-after-save in `frontend/src/app/features/amenities-master/amenity-categories/amenity-category-list.component.ts`
- [X] T035 [US2] Add amenity category route wiring in `frontend/src/app/features/amenities-master/amenities-master.routes.ts`
- [X] T036 [US2] Map backend duplicate and field validation errors into the category dialog in `frontend/src/app/features/amenities-master/amenity-categories/amenity-category-dialog.component.ts`
- [X] T037 [US2] Update category list and update contract documentation in `specs/006-amenities-master-ui/contracts/amenities-master-ui.md`

**Checkpoint**: Amenity Categories add/edit/list works independently with URL-backed table state.

---

## Phase 5: User Story 3 - Maintain Amenities (Priority: P1)

**Goal**: Administrators can list, search, add, edit, and delete amenities with category, level, charge, display order, and status fields.

**Independent Test**: Open the Amenities list, create a hotel-compatible or room-compatible amenity, edit it, and confirm it can be found by category, level, status, and search.

### Tests and Contracts for User Story 3

- [ ] T038 [P] [US3] Add API integration tests for amenity paging, search, sort, category filter, level filter, create, update, and delete in `tests/AtithiSuite.API.Tests/Amenities/AmenityEndpointsTests.cs`
- [ ] T039 [P] [US3] Add amenity service tests for list, create, update, delete, filter params, and error mapping in `frontend/src/app/core/services/amenity-master.service.spec.ts`
- [ ] T040 [P] [US3] Add amenities `MatTable`, paginator, sort, search, and query-param tests in `frontend/src/app/features/amenities-master/amenities/amenity-list.component.spec.ts`
- [ ] T041 [P] [US3] Add amenity add/edit form validation, chargeable-state, category-empty-state, and backend-error tests in `frontend/src/app/features/amenities-master/amenities/amenity-dialog.component.spec.ts`

### Implementation for User Story 3

- [X] T042 [US3] Add amenity list, create, update, and delete methods in `frontend/src/app/core/services/amenity-master.service.ts`
- [X] T043 [US3] Implement the amenity add/edit dialog with category, level, charge, icon, display order, and status controls in `frontend/src/app/features/amenities-master/amenities/amenity-dialog.component.ts`
- [X] T044 [US3] Implement the amenities `MatTable` list with paginator, sort, search, category/level filters, empty state, delete action, and reload-after-save in `frontend/src/app/features/amenities-master/amenities/amenity-list.component.ts`
- [X] T045 [US3] Add amenities route wiring in `frontend/src/app/features/amenities-master/amenities-master.routes.ts`
- [X] T046 [US3] Implement amenity chargeable validation and category loading fallback in `frontend/src/app/features/amenities-master/amenities/amenity-dialog.component.ts`
- [X] T047 [US3] Update amenity list/filter/delete contract documentation in `specs/006-amenities-master-ui/contracts/amenities-master-ui.md`

**Checkpoint**: Amenities add/edit/list/delete works independently and supplies active amenity choices for assignment stories.

---

## Phase 6: User Story 4 - Configure Hotel and Room Type Amenities (Priority: P2)

**Goal**: Owners, managers, or admins can select a hotel or room type, list current assignments, edit assignment rows, and save one replacement set per target.

**Independent Test**: Select a hotel, assign hotel-compatible amenities, save, reload, then select a room type and repeat the flow for room-compatible amenities.

### Tests and Contracts for User Story 4

- [ ] T048 [P] [US4] Add API integration tests for paged hotel and room-type amenity assignment lists in `tests/AtithiSuite.API.Tests/Amenities/AmenityAssignmentListQueryEndpointsTests.cs`
- [ ] T049 [P] [US4] Add assignment service tests for target selection, hotel assignments, room-type assignments, and validation errors in `frontend/src/app/core/services/amenity-master.service.spec.ts`
- [ ] T050 [P] [US4] Add reusable assignment editor validation tests for duplicate amenities and paid charge rows in `frontend/src/app/features/amenities-master/shared/amenity-assignment-editor.component.spec.ts`
- [ ] T051 [P] [US4] Add hotel amenities table, target-selection, query-param, and save tests in `frontend/src/app/features/amenities-master/hotel-amenities/hotel-amenity-list.component.spec.ts`
- [ ] T052 [P] [US4] Add room type amenities table, target-selection, query-param, and save tests in `frontend/src/app/features/amenities-master/room-type-amenities/room-type-amenity-list.component.spec.ts`

### Implementation for User Story 4

- [X] T053 [US4] Update hotel and room-type assignment list actions to accept `page`, `size`, `sort`, and `search` in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T054 [US4] Add hotel target, room type target, hotel assignment, and room type assignment methods in `frontend/src/app/core/services/amenity-master.service.ts`
- [X] T055 [US4] Implement reusable assignment editor rows with amenity picker, availability, free/paid, charge, description, display order, and status controls in `frontend/src/app/features/amenities-master/shared/amenity-assignment-editor.component.ts`
- [X] T056 [US4] Implement the hotel amenities target selector and `MatTable` assignment screen in `frontend/src/app/features/amenities-master/hotel-amenities/hotel-amenity-list.component.ts`
- [X] T057 [US4] Implement the room type amenities target selector and `MatTable` assignment screen in `frontend/src/app/features/amenities-master/room-type-amenities/room-type-amenity-list.component.ts`
- [X] T058 [US4] Add hotel amenities and room type amenities route wiring in `frontend/src/app/features/amenities-master/amenities-master.routes.ts`
- [X] T059 [US4] Apply assignment compatibility, duplicate-row, paid-charge, and unsaved-change handling in `frontend/src/app/features/amenities-master/shared/amenity-assignment-editor.component.ts`
- [X] T060 [US4] Update hotel and room type assignment contract documentation in `specs/006-amenities-master-ui/contracts/amenities-master-ui.md`

**Checkpoint**: Hotel Amenities and Room Type Amenities work independently with one save action per selected target.

---

## Phase 7: User Story 5 - Configure Room Amenities (Priority: P3)

**Goal**: Owners, managers, or admins can select an individual room and configure room-specific amenity assignments, or see a safe disabled state if the backend save capability is unavailable.

**Independent Test**: Select a room, add or edit room amenity assignments, save, reload the room, and confirm assignments persist; if room-level API is unavailable, confirm save is disabled with a clear dependency message.

### Tests and Contracts for User Story 5

- [X] T061 [P] [US5] Add backend integration tests for `GET /api/v1/rooms/{roomId}/amenities` and `PUT /api/v1/rooms/{roomId}/amenities` in `tests/AtithiSuite.API.Tests/Amenities/RoomAmenityEndpointsTests.cs`
- [ ] T062 [P] [US5] Add room amenity service tests for room targets, list, save, unavailable API fallback, and error mapping in `frontend/src/app/core/services/amenity-master.service.spec.ts`
- [ ] T063 [P] [US5] Add room amenities table, target-selection, query-param, save, and disabled-save fallback tests in `frontend/src/app/features/amenities-master/room-amenities/room-amenity-list.component.spec.ts`
- [X] T064 [P] [US5] Add room amenity API contract details in `specs/006-amenities-master-ui/contracts/amenities-master-ui.md`

### Implementation for User Story 5

- [X] T065 [US5] Implement `GET /api/v1/rooms/{roomId}/amenities` and `PUT /api/v1/rooms/{roomId}/amenities` in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T066 [US5] Implement room amenity compatibility, duplicate, inactive, missing, and paid-charge validation in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T067 [US5] Add room target, room amenity list, and room amenity save methods in `frontend/src/app/core/services/amenity-master.service.ts`
- [X] T068 [US5] Implement the room amenities target selector and `MatTable` assignment screen in `frontend/src/app/features/amenities-master/room-amenities/room-amenity-list.component.ts`
- [X] T069 [US5] Add room amenities route wiring in `frontend/src/app/features/amenities-master/amenities-master.routes.ts`
- [ ] T070 [US5] Implement disabled-save fallback and dependency messaging for unavailable room amenity API in `frontend/src/app/features/amenities-master/room-amenities/room-amenity-list.component.ts`
- [X] T071 [US5] Update backend amenity API contract documentation for room amenities in `specs/005-amenity-endpoints/contracts/amenity-api.md`

**Checkpoint**: Room Amenities is either fully functional with backend save support or safely discoverable with save disabled when the backend capability is unavailable.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Final hardening across the feature.

- [ ] T072 [P] Add accessibility labels and keyboard checks for all Material tables, dialogs, controls, and icon buttons in `frontend/src/app/features/amenities-master/`
- [X] T073 [P] Review responsive layout and text wrapping for the Amenities Master workspace in `frontend/src/app/features/amenities-master/amenities-master-shell.component.css`
- [X] T074 [P] Update manual validation instructions with final routes and known room-amenity behavior in `specs/006-amenities-master-ui/quickstart.md`
- [X] T075 Run `npm run build` and fix Angular build issues in `frontend/src/app/features/amenities-master/`
- [X] T076 Run `npm test` and fix frontend test failures in `frontend/src/app/features/amenities-master/`
- [X] T077 Run `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj` and fix amenity API regressions in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T078 Verify Swagger exposes changed amenity contracts and update Swagger notes in `specs/006-amenities-master-ui/quickstart.md`
- [X] T079 Review rollback steps for hiding the menu and routes in `specs/006-amenities-master-ui/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1 Setup**: No dependencies; can start immediately.
- **Phase 2 Foundational**: Depends on Phase 1; blocks all user stories.
- **US1 Workspace Navigation**: Depends on Phase 2.
- **US2 Amenity Categories**: Depends on Phase 2; can proceed after US1 route shell exists.
- **US3 Amenities**: Depends on Phase 2 and benefits from US2 category service/form patterns.
- **US4 Hotel and Room Type Amenities**: Depends on Phase 2 and active amenities from US3.
- **US5 Room Amenities**: Depends on Phase 2, active amenities from US3, and assignment editor patterns from US4.
- **Polish**: Depends on the desired user stories being complete.

### User Story Dependencies

- **US1 (P1)**: First MVP slice; establishes menu, shell, and routes.
- **US2 (P1)**: Can be completed after shell routes are available.
- **US3 (P1)**: Can be completed after category patterns are ready; it is required before assignment screens are useful.
- **US4 (P2)**: Requires amenity master choices from US3.
- **US5 (P3)**: Requires room amenity API capability or disabled-save fallback; reuses US4 assignment editor patterns.

### Parallel Opportunities

- Setup tasks T003 and T004 can run in parallel after dependency install planning.
- Foundational model, query helper, service tests, backend tests, and shared UI helper tasks T005-T008 and T015-T017 can run in parallel.
- US1 layout tests T018-T020 can run in parallel.
- US2 category API, service, table, and dialog tests T027-T030 can run in parallel.
- US3 amenity API, service, table, and dialog tests T038-T041 can run in parallel.
- US4 assignment API, service, editor, hotel UI, and room-type UI tests T048-T052 can run in parallel.
- US5 backend, service, UI, and contract tests T061-T064 can run in parallel.
- Polish checks T072-T074 can run in parallel before final build/test verification.

## Parallel Execution Examples

### User Story 1

```text
Task A: T018 admin layout tests
Task B: T019 owner layout tests
Task C: T020 shell navigation tests
Then: T021-T026 implementation
```

### User Story 2

```text
Task A: T027 category API tests
Task B: T028 category service tests
Task C: T029 category table tests
Task D: T030 category dialog tests
Then: T031-T037 implementation
```

### User Story 3

```text
Task A: T038 amenity API tests
Task B: T039 amenity service tests
Task C: T040 amenity table tests
Task D: T041 amenity dialog tests
Then: T042-T047 implementation
```

### User Story 4

```text
Task A: T048 assignment API tests
Task B: T049 assignment service tests
Task C: T050 shared assignment editor tests
Task D: T051 hotel amenities tests
Task E: T052 room type amenities tests
Then: T053-T060 implementation
```

### User Story 5

```text
Task A: T061 room amenity backend tests
Task B: T062 room amenity service tests
Task C: T063 room amenities UI tests
Task D: T064 room amenity contract update
Then: T065-T071 implementation
```

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 so the menu and workspace exist.
3. Complete US2 and US3 so amenity master data is manageable.
4. Stop and validate the user can navigate, add/edit categories, and add/edit amenities.

### Incremental Delivery

1. Deliver US1 for workspace navigation.
2. Deliver US2 for Amenity Categories.
3. Deliver US3 for Amenities.
4. Deliver US4 for Hotel Amenities and Room Type Amenities.
5. Deliver US5 for Room Amenities or the safe disabled-save state if room-level API support is deferred.
6. Run Phase 8 build, tests, Swagger, quickstart, accessibility, and rollback checks.

## Notes

- Query params for all list screens are `page`, `size`, `sort`, and `search`.
- `MatPaginator` uses zero-based page indexes, but route query params use one-based `page` values.
- Backend validation remains authoritative for duplicate codes, incompatible amenity levels, inactive records, and paid charge rules.
- Room Amenities should not fake persistence. Save only when the backend room amenity API exists; otherwise show the disabled-save fallback.
