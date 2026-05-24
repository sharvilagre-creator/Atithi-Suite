# Tasks: Room Setup Master

**Input**: Design documents from `/specs/007-room-setup-master/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/room-setup-master.md](./contracts/room-setup-master.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite Constitution. Backend/API tasks include integration and OpenAPI coverage. Angular tasks include service, route, UI, validation, and error-handling coverage where applicable.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel when files do not overlap and dependencies are complete
- **[Story]**: Maps to user stories in [spec.md](./spec.md)
- Every task includes exact file paths

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Prepare shared files, contracts, and feature structure.

- [X] T001 Create room setup backend DTO folder in `src/AtithiSuite.Application/DTOs/RoomSetup/`
- [X] T002 Create room setup validator folder in `src/AtithiSuite.Application/Validators/RoomSetup/`
- [X] T003 Create room setup backend test folder in `tests/AtithiSuite.API.Tests/RoomSetup/`
- [X] T004 Create Angular room setup feature folder in `frontend/src/app/features/room-setup/`
- [X] T005 Create Angular room setup model file in `frontend/src/app/core/models/room-setup.model.ts`
- [X] T006 Create Angular room setup service files in `frontend/src/app/core/services/room-api.service.ts`, `frontend/src/app/core/services/room-status.service.ts`, `frontend/src/app/core/services/room-media.service.ts`, and `frontend/src/app/core/services/room-amenity.service.ts`
- [X] T007 Add room setup OpenAPI coverage scaffold in `tests/AtithiSuite.API.Tests/RoomSetup/RoomSetupOpenApiTests.cs`
- [X] T008 Add room setup API contract examples to `specs/007-room-setup-master/contracts/room-setup-master.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared data model, persistence, validation, authorization, and UI shell foundations required by all stories.

**CRITICAL**: No user story implementation can begin until this phase is complete.

- [X] T009 Add or update room setup schema support script in `database/11_RoomSetup_Master_Constraints_And_Support.sql`
- [X] T010 Add `BedType`, `Building`, `Floor`, `RoomViewType`, `RoomMediaAsset`, `RoomStatusHistory`, `RoomImportBatch`, and `RoomImportRow` entities in `src/AtithiSuite.Core/Entities/`
- [X] T011 Update existing `Room` and `RoomType` entities with room setup fields and relationships in `src/AtithiSuite.Core/Entities/Room.cs` and `src/AtithiSuite.Core/Entities/RoomType.cs`
- [X] T012 Add room setup repository interface in `src/AtithiSuite.Core/Interfaces/IRoomSetupRepository.cs`
- [X] T013 Add EF Core mappings and DbSets for room setup entities in `src/AtithiSuite.Infrastructure/Data/AppDbContext.cs`
- [X] T014 Add room setup repository implementation in `src/AtithiSuite.Infrastructure/Repositories/RoomSetupRepository.cs`
- [X] T015 Register `IRoomSetupRepository` and room setup application services in `src/AtithiSuite.Infrastructure/DependencyInjection.cs` and `src/AtithiSuite.API/Program.cs`
- [X] T016 Add common room setup request/response DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/CommonRoomSetupDtos.cs`
- [X] T017 Add common room setup validation helpers in `src/AtithiSuite.Application/Services/RoomSetupValidation.cs`
- [X] T018 Add room setup application service interface and skeleton in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [X] T019 Add room setup controller skeleton with `/api/v1` route prefix in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [X] T020 Add room setup authorization policy constants in `src/AtithiSuite.Application/Services/RoomSetupAuthorization.cs`
- [X] T021 Add room setup test data seed helper in `tests/AtithiSuite.API.Tests/TestSupport/RoomSetupTestData.cs`
- [X] T022 Add room setup Angular routes skeleton in `frontend/src/app/features/room-setup/room-setup.routes.ts`
- [X] T023 Add room setup shell component and shared stylesheet in `frontend/src/app/features/room-setup/room-setup-shell.component.ts` and `frontend/src/app/features/room-setup/room-setup-shell.component.css`
- [X] T024 Add room setup unsaved-changes guard in `frontend/src/app/features/room-setup/room-setup-unsaved-changes.guard.ts`
- [X] T025 Add room setup shared list/query utilities in `frontend/src/app/features/room-setup/room-setup-list-query.ts`

**Checkpoint**: Foundation ready. User story implementation can proceed.

---

## Phase 3: User Story 1 - Open Room Setup Workspace (Priority: P1)

**Goal**: Authorized setup users can open Property Setup > Room Setup and see the eight tabs in the required sequence.

**Independent Test**: Sign in as an Admin or Owner, open Property Setup, choose Room Setup, and confirm the eight numbered tabs render in order with Amenities Master-style layout.

### Tests and Contracts for User Story 1

- [X] T026 [P] [US1] Add Angular route tests for admin and owner Room Setup routes in `frontend/src/app/features/room-setup/room-setup.routes.spec.ts`
- [X] T027 [P] [US1] Add Angular shell tab order tests in `frontend/src/app/features/room-setup/room-setup-shell.component.spec.ts`
- [X] T028 [P] [US1] Add layout navigation tests for admin menu entry in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts`
- [X] T029 [P] [US1] Add layout navigation tests for owner menu entry in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`
- [X] T030 [P] [US1] Update route and navigation contract examples in `specs/007-room-setup-master/contracts/room-setup-master.md`

### Implementation for User Story 1

- [X] T031 [US1] Add lazy admin and owner Room Setup routes in `frontend/src/app/app.routes.ts`
- [X] T032 [US1] Add Room Setup menu entry under Property Setup in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts`
- [X] T033 [US1] Add Room Setup menu entry under Property Setup in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`
- [X] T034 [US1] Implement Room Setup shell title and eight-tab navigation in `frontend/src/app/features/room-setup/room-setup-shell.component.ts`
- [X] T035 [US1] Style Room Setup shell to match Amenities Master in `frontend/src/app/features/room-setup/room-setup-shell.component.css`
- [X] T036 [US1] Add skeleton tab components for all eight Room Setup tabs in `frontend/src/app/features/room-setup/`

**Checkpoint**: User Story 1 works independently.

---

## Phase 4: User Story 2 - Maintain Room Setup Masters (Priority: P1)

**Goal**: Administrators can list, create, edit, deactivate, and reactivate bed types, room view types, floors, and room types with validation.

**Independent Test**: Create or update one record in each setup master, verify required-field and duplicate validation, and confirm active records become selectable in room forms.

### Tests and Contracts for User Story 2

- [X] T037 [P] [US2] Add backend integration tests for bed type list/create/update/delete in `tests/AtithiSuite.API.Tests/RoomSetup/BedTypeEndpointsTests.cs`
- [X] T038 [P] [US2] Add backend integration tests for room view type list/create/update/delete in `tests/AtithiSuite.API.Tests/RoomSetup/RoomViewTypeEndpointsTests.cs`
- [X] T039 [P] [US2] Add backend integration tests for floor hotel/building validation in `tests/AtithiSuite.API.Tests/RoomSetup/FloorEndpointsTests.cs`
- [X] T040 [P] [US2] Add backend integration tests for room type hotel validation and duplicate code in `tests/AtithiSuite.API.Tests/RoomSetup/RoomTypeMasterEndpointsTests.cs`
- [X] T041 [P] [US2] Add OpenAPI tests for master endpoints in `tests/AtithiSuite.API.Tests/RoomSetup/RoomSetupOpenApiTests.cs`
- [X] T042 [P] [US2] Add Angular service tests for master endpoints in `frontend/src/app/core/services/room-api.service.spec.ts`
- [X] T043 [P] [US2] Add Angular list/form validation tests for setup masters in `frontend/src/app/features/room-setup/masters/room-setup-masters.spec.ts`

### Implementation for User Story 2

- [X] T044 [P] [US2] Add bed type DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/BedTypeDtos.cs`
- [X] T045 [P] [US2] Add room view type DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/RoomViewTypeDtos.cs`
- [X] T046 [P] [US2] Add floor DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/FloorDtos.cs`
- [X] T047 [P] [US2] Add room type master DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/RoomTypeMasterDtos.cs`
- [X] T048 [US2] Implement bed type service methods in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [X] T049 [US2] Implement room view type service methods in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [X] T050 [US2] Implement floor service methods with hotel/building validation in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [X] T051 [US2] Implement room type master service methods in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [X] T052 [US2] Implement master persistence queries and soft delete in `src/AtithiSuite.Infrastructure/Repositories/RoomSetupRepository.cs`
- [X] T053 [US2] Expose bed type endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [X] T054 [US2] Expose room view type endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [X] T055 [US2] Expose building selector and floor endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [X] T056 [US2] Expose room type master endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [X] T057 [US2] Implement master API calls in `frontend/src/app/core/services/room-api.service.ts`
- [X] T058 [US2] Add typed master models in `frontend/src/app/core/models/room-setup.model.ts`
- [X] T059 [US2] Implement Bed Type Master screen in `frontend/src/app/features/room-setup/bed-types/bed-type-list.component.ts`
- [X] T060 [US2] Implement Room View Type Master screen in `frontend/src/app/features/room-setup/room-view-types/room-view-type-list.component.ts`
- [X] T061 [US2] Implement Floor Master screen in `frontend/src/app/features/room-setup/floors/floor-list.component.ts`
- [X] T062 [US2] Implement Room Type Master screen in `frontend/src/app/features/room-setup/room-types/room-type-list.component.ts`
- [X] T063 [US2] Wire setup master routes in `frontend/src/app/features/room-setup/room-setup.routes.ts`

**Checkpoint**: User Story 2 works independently.

---

## Phase 5: User Story 3 - Maintain Individual Rooms (Priority: P1)

**Goal**: Administrators can create, edit, view, filter, and deactivate physical rooms while preserving booking history and enforcing hotel-specific room rules.

**Independent Test**: Add a room, attempt duplicate and cross-hotel selections, edit allowed fields, deactivate a room without booking history, and confirm protected rooms cannot be deleted.

### Tests and Contracts for User Story 3

- [X] T064 [P] [US3] Add backend integration tests for room list filters and search in `tests/AtithiSuite.API.Tests/RoomSetup/RoomMasterListEndpointsTests.cs`
- [X] T065 [P] [US3] Add backend integration tests for room create defaults and required validation in `tests/AtithiSuite.API.Tests/RoomSetup/RoomMasterCreateEndpointsTests.cs`
- [X] T066 [P] [US3] Add backend integration tests for duplicate room number within hotel in `tests/AtithiSuite.API.Tests/RoomSetup/RoomMasterCreateEndpointsTests.cs`
- [X] T067 [P] [US3] Add backend integration tests for cross-hotel room type, floor, and building rejection in `tests/AtithiSuite.API.Tests/RoomSetup/RoomMasterValidationEndpointsTests.cs`
- [X] T068 [P] [US3] Add backend integration tests for soft delete and booking-history conflict in `tests/AtithiSuite.API.Tests/RoomSetup/RoomMasterDeleteEndpointsTests.cs`
- [X] T069 [P] [US3] Add backend integration tests for room type change blocked by future assignments in `tests/AtithiSuite.API.Tests/RoomSetup/RoomMasterUpdateEndpointsTests.cs`
- [X] T070 [P] [US3] Add OpenAPI tests for room master endpoints in `tests/AtithiSuite.API.Tests/RoomSetup/RoomSetupOpenApiTests.cs`
- [X] T071 [P] [US3] Add Angular service tests for room master APIs in `frontend/src/app/core/services/room-api.service.spec.ts`
- [X] T072 [P] [US3] Add Angular room list/filter tests in `frontend/src/app/features/room-setup/rooms/room-list.component.spec.ts`
- [X] T073 [P] [US3] Add Angular room form validation and backend error tests in `frontend/src/app/features/room-setup/rooms/room-form.component.spec.ts`

### Implementation for User Story 3

- [X] T074 [P] [US3] Add room master DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/RoomMasterDtos.cs`
- [X] T075 [P] [US3] Add room list filter DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/RoomMasterDtos.cs`
- [X] T076 [US3] Implement room list and detail service methods in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T077 [US3] Implement room create/update validation in `src/AtithiSuite.Application/Services/RoomSetupValidation.cs`
- [X] T078 [US3] Implement room create/update/delete service methods with soft delete rules in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T079 [US3] Implement room inventory generation and deactivation hooks in `src/AtithiSuite.Infrastructure/Repositories/RoomSetupRepository.cs`
- [ ] T080 [US3] Implement room master persistence queries in `src/AtithiSuite.Infrastructure/Repositories/RoomSetupRepository.cs`
- [X] T081 [US3] Expose `GET /api/v1/hotels/{hotelId}/rooms` in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [X] T082 [US3] Expose `GET /api/v1/rooms/{roomId}` in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [X] T083 [US3] Expose `POST /api/v1/rooms`, `PUT /api/v1/rooms/{roomId}`, and `DELETE /api/v1/rooms/{roomId}` in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [X] T084 [US3] Implement room master API calls in `frontend/src/app/core/services/room-api.service.ts`
- [X] T085 [US3] Add room master models in `frontend/src/app/core/models/room-setup.model.ts`
- [ ] T086 [US3] Implement room filter component in `frontend/src/app/features/room-setup/rooms/room-filter.component.ts`
- [X] T087 [US3] Implement room list component with actions in `frontend/src/app/features/room-setup/rooms/room-list.component.ts`
- [ ] T088 [US3] Implement room form component with defaults and validation in `frontend/src/app/features/room-setup/rooms/room-form.component.ts`
- [ ] T089 [US3] Implement room view component in `frontend/src/app/features/room-setup/rooms/room-view.component.ts`
- [ ] T090 [US3] Wire room master add/edit/view routes in `frontend/src/app/features/room-setup/room-setup.routes.ts`

**Checkpoint**: User Story 3 works independently.

---

## Phase 6: User Story 4 - Bulk Create and Import Rooms (Priority: P2)

**Goal**: Administrators can preview generated or imported room rows, save valid rows transactionally, and see success and failed-row results.

**Independent Test**: Generate rooms from a prefix and range, preview rows, save valid rows, then validate and import a file with mixed valid/invalid rows.

### Tests and Contracts for User Story 4

- [ ] T091 [P] [US4] Add backend integration tests for bulk preview generation and duplicate row detection in `tests/AtithiSuite.API.Tests/RoomSetup/RoomBulkPreviewEndpointsTests.cs`
- [ ] T092 [P] [US4] Add backend integration tests for transactional bulk create results in `tests/AtithiSuite.API.Tests/RoomSetup/RoomBulkCreateEndpointsTests.cs`
- [ ] T093 [P] [US4] Add backend integration tests for import template, validate, and commit in `tests/AtithiSuite.API.Tests/RoomSetup/RoomImportEndpointsTests.cs`
- [ ] T094 [P] [US4] Add OpenAPI tests for bulk and import endpoints in `tests/AtithiSuite.API.Tests/RoomSetup/RoomSetupOpenApiTests.cs`
- [ ] T095 [P] [US4] Add Angular bulk preview and result tests in `frontend/src/app/features/room-setup/bulk-room-creation/bulk-room-creation.component.spec.ts`
- [ ] T096 [P] [US4] Add Angular import workflow tests in `frontend/src/app/features/room-setup/bulk-room-creation/room-import.component.spec.ts`

### Implementation for User Story 4

- [ ] T097 [P] [US4] Add bulk room DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/BulkRoomDtos.cs`
- [ ] T098 [P] [US4] Add room import DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/RoomImportDtos.cs`
- [ ] T099 [US4] Implement bulk preview validation in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T100 [US4] Implement transactional bulk create in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T101 [US4] Implement import template and validate/commit service methods in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T102 [US4] Implement bulk/import persistence in `src/AtithiSuite.Infrastructure/Repositories/RoomSetupRepository.cs`
- [ ] T103 [US4] Expose bulk preview and bulk create endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [ ] T104 [US4] Expose room import template, validate, and commit endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [ ] T105 [US4] Implement Angular bulk/import API calls in `frontend/src/app/core/services/room-api.service.ts`
- [ ] T106 [US4] Add bulk/import models in `frontend/src/app/core/models/room-setup.model.ts`
- [ ] T107 [US4] Implement bulk room creation component in `frontend/src/app/features/room-setup/bulk-room-creation/bulk-room-creation.component.ts`
- [ ] T108 [US4] Implement room import component in `frontend/src/app/features/room-setup/bulk-room-creation/room-import.component.ts`
- [ ] T109 [US4] Wire bulk create and import routes in `frontend/src/app/features/room-setup/room-setup.routes.ts`

**Checkpoint**: User Story 4 works independently.

---

## Phase 7: User Story 5 - Update Room Status and Assignment Eligibility (Priority: P2)

**Goal**: Managers can update room status and the backend consistently determines whether a room can be assigned.

**Independent Test**: Change room statuses through active, dirty, occupied, out of service, out of order, inactive, and available states, then verify assignment eligibility and status history.

### Tests and Contracts for User Story 5

- [ ] T110 [P] [US5] Add backend unit tests for assignment eligibility matrix in `tests/AtithiSuite.API.Tests/RoomSetup/RoomAssignmentEligibilityTests.cs`
- [ ] T111 [P] [US5] Add backend integration tests for room status update and history in `tests/AtithiSuite.API.Tests/RoomSetup/RoomStatusEndpointsTests.cs`
- [ ] T112 [P] [US5] Add backend integration tests for dirty-room manager override authorization in `tests/AtithiSuite.API.Tests/RoomSetup/RoomStatusOverrideEndpointsTests.cs`
- [ ] T113 [P] [US5] Add backend integration tests for out-of-order inventory blocking in `tests/AtithiSuite.API.Tests/RoomSetup/RoomStatusInventoryEndpointsTests.cs`
- [ ] T114 [P] [US5] Add OpenAPI tests for status endpoints in `tests/AtithiSuite.API.Tests/RoomSetup/RoomSetupOpenApiTests.cs`
- [ ] T115 [P] [US5] Add Angular room status service tests in `frontend/src/app/core/services/room-status.service.spec.ts`
- [ ] T116 [P] [US5] Add Angular status dialog validation tests in `frontend/src/app/features/room-setup/room-status/room-status-dialog.component.spec.ts`

### Implementation for User Story 5

- [ ] T117 [P] [US5] Add room status DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/RoomStatusDtos.cs`
- [ ] T118 [US5] Implement assignment eligibility rules in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T119 [US5] Implement status update and history service methods in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T120 [US5] Implement out-of-order and deactivation inventory mutations in `src/AtithiSuite.Infrastructure/Repositories/RoomSetupRepository.cs`
- [ ] T121 [US5] Expose room status update, history, and assignment eligibility endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [ ] T122 [US5] Implement Angular room status API calls in `frontend/src/app/core/services/room-status.service.ts`
- [ ] T123 [US5] Add room status models in `frontend/src/app/core/models/room-setup.model.ts`
- [ ] T124 [US5] Implement room status dialog component in `frontend/src/app/features/room-setup/room-status/room-status-dialog.component.ts`
- [ ] T125 [US5] Implement room status update tab component in `frontend/src/app/features/room-setup/room-status/room-status-update.component.ts`
- [ ] T126 [US5] Wire status actions from room list in `frontend/src/app/features/room-setup/rooms/room-list.component.ts`

**Checkpoint**: User Story 5 works independently.

---

## Phase 8: User Story 6 - Upload Room Photos and Map Amenities (Priority: P3)

**Goal**: Administrators can manage room photos and room-specific amenity mappings.

**Independent Test**: Select a room, upload valid photos, mark one primary, remove an unused photo, map amenities, and confirm room view reflects saved data.

### Tests and Contracts for User Story 6

- [ ] T127 [P] [US6] Add backend integration tests for room photo list/upload/update/delete/primary in `tests/AtithiSuite.API.Tests/RoomSetup/RoomPhotoEndpointsTests.cs`
- [ ] T128 [P] [US6] Add backend integration tests for room amenity mapping compatibility in `tests/AtithiSuite.API.Tests/RoomSetup/RoomAmenityMappingEndpointsTests.cs`
- [ ] T129 [P] [US6] Add OpenAPI tests for photo multipart and room amenity endpoints in `tests/AtithiSuite.API.Tests/RoomSetup/RoomSetupOpenApiTests.cs`
- [ ] T130 [P] [US6] Add Angular room media service tests in `frontend/src/app/core/services/room-media.service.spec.ts`
- [ ] T131 [P] [US6] Add Angular room amenity service tests in `frontend/src/app/core/services/room-amenity.service.spec.ts`
- [ ] T132 [P] [US6] Add Angular photo upload tests in `frontend/src/app/features/room-setup/room-photo-upload/room-photo-upload.component.spec.ts`
- [ ] T133 [P] [US6] Add Angular room amenity mapping tests in `frontend/src/app/features/room-setup/room-amenities/room-amenity-mapping.component.spec.ts`

### Implementation for User Story 6

- [ ] T134 [P] [US6] Add room media DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/RoomMediaDtos.cs`
- [ ] T135 [P] [US6] Add room amenity mapping DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/RoomAmenityMappingDtos.cs`
- [ ] T136 [US6] Implement room photo service methods and primary-photo rule in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T137 [US6] Implement room amenity mapping service methods in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T138 [US6] Implement room media persistence in `src/AtithiSuite.Infrastructure/Repositories/RoomSetupRepository.cs`
- [ ] T139 [US6] Expose room photo endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [ ] T140 [US6] Expose or reuse room amenity mapping endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [ ] T141 [US6] Implement Angular room media API calls in `frontend/src/app/core/services/room-media.service.ts`
- [ ] T142 [US6] Implement Angular room amenity API calls in `frontend/src/app/core/services/room-amenity.service.ts`
- [ ] T143 [US6] Add room media and amenity models in `frontend/src/app/core/models/room-setup.model.ts`
- [ ] T144 [US6] Implement room photo upload component in `frontend/src/app/features/room-setup/room-photo-upload/room-photo-upload.component.ts`
- [ ] T145 [US6] Implement room amenity mapping component in `frontend/src/app/features/room-setup/room-amenities/room-amenity-mapping.component.ts`
- [ ] T146 [US6] Wire photo and amenity routes/actions in `frontend/src/app/features/room-setup/room-setup.routes.ts`

**Checkpoint**: User Story 6 works independently.

---

## Phase 9: User Story 7 - View Room Reports and History (Priority: P3)

**Goal**: Managers can view room reports, status history, assignment history, maintenance history, and audit history.

**Independent Test**: Open each room report and history view, apply hotel/status filters, and verify output matches room setup and status activity.

### Tests and Contracts for User Story 7

- [ ] T147 [P] [US7] Add backend integration tests for room list/status/floor-wise/room-type-wise reports in `tests/AtithiSuite.API.Tests/RoomSetup/RoomReportEndpointsTests.cs`
- [ ] T148 [P] [US7] Add backend integration tests for housekeeping/out-of-order/out-of-service reports in `tests/AtithiSuite.API.Tests/RoomSetup/RoomOperationalReportEndpointsTests.cs`
- [ ] T149 [P] [US7] Add backend integration tests for room maintenance and assignment history reports in `tests/AtithiSuite.API.Tests/RoomSetup/RoomHistoryReportEndpointsTests.cs`
- [ ] T150 [P] [US7] Add OpenAPI tests for room report endpoints in `tests/AtithiSuite.API.Tests/RoomSetup/RoomSetupOpenApiTests.cs`
- [ ] T151 [P] [US7] Add Angular report service tests in `frontend/src/app/core/services/room-api.service.spec.ts`
- [ ] T152 [P] [US7] Add Angular report and history view tests in `frontend/src/app/features/room-setup/reports/room-reports.component.spec.ts`

### Implementation for User Story 7

- [ ] T153 [P] [US7] Add room report DTOs in `src/AtithiSuite.Application/DTOs/RoomSetup/RoomReportDtos.cs`
- [ ] T154 [US7] Implement room report service methods in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T155 [US7] Implement report persistence queries in `src/AtithiSuite.Infrastructure/Repositories/RoomSetupRepository.cs`
- [ ] T156 [US7] Expose room report endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [ ] T157 [US7] Implement Angular report API calls in `frontend/src/app/core/services/room-api.service.ts`
- [ ] T158 [US7] Add report models in `frontend/src/app/core/models/room-setup.model.ts`
- [ ] T159 [US7] Implement room reports component in `frontend/src/app/features/room-setup/reports/room-reports.component.ts`
- [ ] T160 [US7] Implement room status history component in `frontend/src/app/features/room-setup/room-status/room-status-history.component.ts`
- [ ] T161 [US7] Wire report and history routes in `frontend/src/app/features/room-setup/room-setup.routes.ts`

**Checkpoint**: User Story 7 works independently.

---

## Phase 10: Polish & Cross-Cutting Concerns

**Purpose**: Finish quality, contracts, operations, and documentation across stories.

- [ ] T162 [P] Review and update `specs/007-room-setup-master/contracts/room-setup-master.md` against implemented endpoints
- [ ] T163 [P] Update quickstart validation results in `specs/007-room-setup-master/quickstart.md`
- [ ] T164 [P] Add missing accessibility labels and keyboard behavior in `frontend/src/app/features/room-setup/`
- [ ] T165 [P] Add centralized user-facing room setup error mapping in `frontend/src/app/features/room-setup/room-setup-form-errors.ts`
- [ ] T166 Add room setup audit logging calls in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [ ] T167 Add room setup rollback and monitoring notes to `specs/007-room-setup-master/quickstart.md`
- [ ] T168 Run backend build with `dotnet build atithi-suite.slnx`
- [ ] T169 Run backend integration tests with `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [ ] T170 Run Angular tests with `npm test` from `frontend/`
- [ ] T171 Run Angular production build with `npm run build` from `frontend/`
- [ ] T172 Verify task completion and mark finished tasks in `specs/007-room-setup-master/tasks.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- Phase 1 Setup has no dependencies.
- Phase 2 Foundational depends on Phase 1 and blocks all user stories.
- Phase 3 User Story 1 depends on Phase 2.
- Phase 4 User Story 2 depends on Phase 2 and can run after or alongside US1 if staffed.
- Phase 5 User Story 3 depends on Phase 2 and benefits from US2 selectors but backend rules are independently testable.
- Phase 6 User Story 4 depends on Phase 5 room create validation and persistence.
- Phase 7 User Story 5 depends on Phase 5 room persistence and inventory hooks.
- Phase 8 User Story 6 depends on Phase 5 room persistence and existing amenity mapping support.
- Phase 9 User Story 7 depends on room/status/history data from Phases 5, 7, and 8.
- Phase 10 Polish depends on desired story phases being complete.

### User Story Dependencies

- US1: MVP navigation shell, can be demonstrated after foundation.
- US2: Setup masters, can be implemented independently after foundation.
- US3: Room master, core business value and prerequisite for bulk/status/photos/reports.
- US4: Bulk/import depends on room validation from US3.
- US5: Status/assignment depends on room state from US3.
- US6: Photos/amenities depends on existing rooms from US3.
- US7: Reports/history depends on the data generated by US3, US5, and US6.

### Within Each User Story

- Tests and OpenAPI checks come before implementation.
- DTOs and models come before services.
- Application service rules come before controller and Angular consumption.
- Repository persistence comes before endpoint success paths.
- Angular services come before Angular components.
- Each checkpoint should pass before moving to the next priority when working sequentially.

---

## Parallel Execution Examples

### User Story 1

```text
Task: "T026 [P] [US1] Add Angular route tests for admin and owner Room Setup routes in frontend/src/app/features/room-setup/room-setup.routes.spec.ts"
Task: "T027 [P] [US1] Add Angular shell tab order tests in frontend/src/app/features/room-setup/room-setup-shell.component.spec.ts"
Task: "T028 [P] [US1] Add layout navigation tests for admin menu entry in frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts"
Task: "T029 [P] [US1] Add layout navigation tests for owner menu entry in frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts"
```

### User Story 2

```text
Task: "T037 [P] [US2] Add backend integration tests for bed type list/create/update/delete in tests/AtithiSuite.API.Tests/RoomSetup/BedTypeEndpointsTests.cs"
Task: "T038 [P] [US2] Add backend integration tests for room view type list/create/update/delete in tests/AtithiSuite.API.Tests/RoomSetup/RoomViewTypeEndpointsTests.cs"
Task: "T039 [P] [US2] Add backend integration tests for floor hotel/building validation in tests/AtithiSuite.API.Tests/RoomSetup/FloorEndpointsTests.cs"
Task: "T040 [P] [US2] Add backend integration tests for room type hotel validation and duplicate code in tests/AtithiSuite.API.Tests/RoomSetup/RoomTypeMasterEndpointsTests.cs"
```

### User Story 3

```text
Task: "T064 [P] [US3] Add backend integration tests for room list filters and search in tests/AtithiSuite.API.Tests/RoomSetup/RoomMasterListEndpointsTests.cs"
Task: "T071 [P] [US3] Add Angular service tests for room master APIs in frontend/src/app/core/services/room-api.service.spec.ts"
Task: "T072 [P] [US3] Add Angular room list/filter tests in frontend/src/app/features/room-setup/rooms/room-list.component.spec.ts"
Task: "T073 [P] [US3] Add Angular room form validation and backend error tests in frontend/src/app/features/room-setup/rooms/room-form.component.spec.ts"
```

### User Story 4

```text
Task: "T091 [P] [US4] Add backend integration tests for bulk preview generation and duplicate row detection in tests/AtithiSuite.API.Tests/RoomSetup/RoomBulkPreviewEndpointsTests.cs"
Task: "T093 [P] [US4] Add backend integration tests for import template, validate, and commit in tests/AtithiSuite.API.Tests/RoomSetup/RoomImportEndpointsTests.cs"
Task: "T095 [P] [US4] Add Angular bulk preview and result tests in frontend/src/app/features/room-setup/bulk-room-creation/bulk-room-creation.component.spec.ts"
```

### User Story 5

```text
Task: "T110 [P] [US5] Add backend unit tests for assignment eligibility matrix in tests/AtithiSuite.API.Tests/RoomSetup/RoomAssignmentEligibilityTests.cs"
Task: "T111 [P] [US5] Add backend integration tests for room status update and history in tests/AtithiSuite.API.Tests/RoomSetup/RoomStatusEndpointsTests.cs"
Task: "T115 [P] [US5] Add Angular room status service tests in frontend/src/app/core/services/room-status.service.spec.ts"
```

### User Story 6

```text
Task: "T127 [P] [US6] Add backend integration tests for room photo list/upload/update/delete/primary in tests/AtithiSuite.API.Tests/RoomSetup/RoomPhotoEndpointsTests.cs"
Task: "T128 [P] [US6] Add backend integration tests for room amenity mapping compatibility in tests/AtithiSuite.API.Tests/RoomSetup/RoomAmenityMappingEndpointsTests.cs"
Task: "T130 [P] [US6] Add Angular room media service tests in frontend/src/app/core/services/room-media.service.spec.ts"
Task: "T131 [P] [US6] Add Angular room amenity service tests in frontend/src/app/core/services/room-amenity.service.spec.ts"
```

### User Story 7

```text
Task: "T147 [P] [US7] Add backend integration tests for room list/status/floor-wise/room-type-wise reports in tests/AtithiSuite.API.Tests/RoomSetup/RoomReportEndpointsTests.cs"
Task: "T148 [P] [US7] Add backend integration tests for housekeeping/out-of-order/out-of-service reports in tests/AtithiSuite.API.Tests/RoomSetup/RoomOperationalReportEndpointsTests.cs"
Task: "T152 [P] [US7] Add Angular report and history view tests in frontend/src/app/features/room-setup/reports/room-reports.component.spec.ts"
```

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 Setup.
2. Complete Phase 2 Foundational.
3. Complete Phase 3 User Story 1 for discoverable Room Setup navigation and tab shell.
4. Complete Phase 4 User Story 2 and Phase 5 User Story 3 for usable setup masters and core room master.
5. Stop and validate Room Setup masters and Room Master independently.

### Incremental Delivery

1. Deliver US1 navigation shell.
2. Deliver US2 setup masters.
3. Deliver US3 room master validation and physical room management.
4. Deliver US4 bulk/import room onboarding.
5. Deliver US5 status update and assignment eligibility.
6. Deliver US6 photos and room amenity mapping.
7. Deliver US7 reports and history.

### Team Parallelism

- Backend entity/migration work and Angular shell work can begin after Setup if files do not overlap.
- US2 master endpoints and US1 shell can run in parallel after Foundation.
- US4, US5, and US6 can split after US3 room persistence contracts stabilize.
- Report work in US7 should wait until status/history persistence is available.

## Notes

- Keep room validation, assignment eligibility, inventory changes, and soft delete rules backend-owned.
- Keep Angular validation as usability-only mirrors of backend rules.
- Update OpenAPI coverage whenever endpoint signatures change.
- Mark tasks complete in this file as implementation progresses.
