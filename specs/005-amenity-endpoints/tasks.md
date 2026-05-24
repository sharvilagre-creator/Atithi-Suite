# Tasks: Amenity Management Endpoints

**Input**: Design documents from `/specs/005-amenity-endpoints/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/amenity-api.md](./contracts/amenity-api.md), [quickstart.md](./quickstart.md)

**Tests**: Required for this backend API feature by the Atithi Suite Constitution. Tasks include backend integration tests and OpenAPI/Swagger verification. No Angular UI is included in this feature scope.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel with other tasks in the same phase when file ownership does not overlap
- **[Story]**: Which user story this task belongs to, for example `[US1]`
- Every task includes an exact file path

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Prepare test and contract surfaces used by all amenity endpoint stories.

- [X] T001 Create backend API test project file at `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [X] T002 Add `tests/AtithiSuite.API.Tests/AtithiSuite.Api.Tests.http` or equivalent test fixture entry point for amenity endpoint smoke coverage
- [X] T003 [P] Add shared WebApplicationFactory setup in `tests/AtithiSuite.API.Tests/TestSupport/AtithiSuiteApiFactory.cs`
- [X] T004 [P] Add EF Core test database seeding helpers in `tests/AtithiSuite.API.Tests/TestSupport/AmenityTestData.cs`
- [X] T005 [P] Add test project reference to `atithi-suite.slnx`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared API/controller groundwork that must be settled before story-specific behavior is finalized.

**CRITICAL**: No user story is complete until this phase is complete.

- [X] T006 Verify existing EF Core mappings for `AmenityCategory`, `Amenity`, `HotelAmenity`, and `RoomTypeAmenity` in `src/AtithiSuite.Infrastructure/Data/AppDbContext.cs`
- [X] T007 Verify amenity entity fields match `database/09_AtithiSuite Schema.sql` in `src/AtithiSuite.Core/Entities/Amenity.cs`
- [X] T008 Verify amenity configuration entities match `database/09_AtithiSuite Schema.sql` in `src/AtithiSuite.Core/Entities/AmenityConfiguration.cs`
- [X] T009 Verify hotel amenity entity fields match `database/09_AtithiSuite Schema.sql` in `src/AtithiSuite.Core/Entities/HotelAmenity.cs`
- [X] T010 Add or refine common amenity request/response DTOs in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T011 Add or refine shared amenity validation helpers in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T012 [P] Update API contract examples for all amenity endpoints in `specs/005-amenity-endpoints/contracts/amenity-api.md`

**Checkpoint**: Foundation ready; each user story can be implemented and tested independently.

---

## Phase 3: User Story 1 - Maintain Amenity Master Data (Priority: P1)

**Goal**: Administrators can create, list, update, and soft-delete amenity categories and amenities.

**Independent Test**: Create a category, create an amenity under it, list amenities, update the amenity, delete it, and confirm it no longer appears in active list responses.

### Tests and Contracts for User Story 1

- [X] T013 [P] [US1] Add integration tests for `GET /api/v1/amenity-categories` in `tests/AtithiSuite.API.Tests/Amenities/AmenityCategoryEndpointsTests.cs`
- [X] T014 [P] [US1] Add integration tests for `POST /api/v1/amenity-categories` success, validation, and duplicate code cases in `tests/AtithiSuite.API.Tests/Amenities/AmenityCategoryEndpointsTests.cs`
- [X] T015 [P] [US1] Add integration tests for `GET /api/v1/amenities` filters by category and level in `tests/AtithiSuite.API.Tests/Amenities/AmenityMasterEndpointsTests.cs`
- [X] T016 [P] [US1] Add integration tests for `POST /api/v1/amenities` success, inactive category, invalid level, and duplicate code cases in `tests/AtithiSuite.API.Tests/Amenities/AmenityMasterEndpointsTests.cs`
- [X] T017 [P] [US1] Add integration tests for `PUT /api/v1/amenities/{id}` and `DELETE /api/v1/amenities/{id}` in `tests/AtithiSuite.API.Tests/Amenities/AmenityMasterEndpointsTests.cs`
- [X] T018 [P] [US1] Verify OpenAPI exposes category and amenity schemas in `specs/005-amenity-endpoints/contracts/amenity-api.md`

### Implementation for User Story 1

- [X] T019 [US1] Implement or verify `GET /api/v1/amenity-categories` in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T020 [US1] Implement or verify `POST /api/v1/amenity-categories` in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T021 [US1] Implement or verify `GET /api/v1/amenities` with category and level filters in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T022 [US1] Implement or verify `POST /api/v1/amenities` with duplicate code and category validation in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T023 [US1] Implement or verify `PUT /api/v1/amenities/{id}` partial update behavior in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T024 [US1] Implement or verify `DELETE /api/v1/amenities/{id}` soft-delete behavior for amenity and related assignments in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`

**Checkpoint**: Amenity master data can be managed independently.

---

## Phase 4: User Story 2 - Configure Hotel Amenities (Priority: P2)

**Goal**: Hotel amenity assignments can be listed and replaced for a hotel, while rejecting room-type-only amenities.

**Independent Test**: Replace a hotel's assignments with hotel-compatible amenities, confirm ordered response, then submit a room-type-only amenity and confirm the request is rejected.

### Tests and Contracts for User Story 2

- [X] T025 [P] [US2] Add integration tests for `GET /api/v1/hotels/{hotelId}/amenities` success and missing hotel cases in `tests/AtithiSuite.API.Tests/Amenities/HotelAmenityEndpointsTests.cs`
- [X] T026 [P] [US2] Add integration tests for simple `amenityIds` replacement in `PUT /api/v1/hotels/{hotelId}/amenities` in `tests/AtithiSuite.API.Tests/Amenities/HotelAmenityEndpointsTests.cs`
- [X] T027 [P] [US2] Add integration tests for detailed hotel assignment metadata replacement in `tests/AtithiSuite.API.Tests/Amenities/HotelAmenityEndpointsTests.cs`
- [X] T028 [P] [US2] Add integration tests for duplicate, missing, inactive, and room-type-only amenity rejection in `tests/AtithiSuite.API.Tests/Amenities/HotelAmenityEndpointsTests.cs`
- [X] T029 [P] [US2] Verify OpenAPI documents hotel amenity assignment request and response examples in `specs/005-amenity-endpoints/contracts/amenity-api.md`

### Implementation for User Story 2

- [X] T030 [US2] Implement or verify `GET /api/v1/hotels/{hotelId}/amenities` in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T031 [US2] Implement or verify replace-style `PUT /api/v1/hotels/{hotelId}/amenities` in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T032 [US2] Implement or verify hotel assignment validation for `Hotel` and `Both` amenity levels in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T033 [US2] Implement or verify hotel assignment metadata persistence for availability, free/charge state, charge amount, description, display order, and status in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`

**Checkpoint**: Hotel amenity assignment can be demonstrated without room-type assignment work.

---

## Phase 5: User Story 3 - Configure Room Type Amenities (Priority: P3)

**Goal**: Room-type amenity assignments can be listed and replaced for a room type, while rejecting hotel-only amenities.

**Independent Test**: Replace a room type's assignments with room-compatible amenities, confirm ordered response, then submit a hotel-only amenity and confirm the request is rejected.

### Tests and Contracts for User Story 3

- [X] T034 [P] [US3] Add integration tests for `GET /api/v1/room-types/{roomTypeId}/amenities` success and missing room type cases in `tests/AtithiSuite.API.Tests/Amenities/RoomTypeAmenityEndpointsTests.cs`
- [X] T035 [P] [US3] Add integration tests for simple `amenityIds` replacement in `PUT /api/v1/room-types/{roomTypeId}/amenities` in `tests/AtithiSuite.API.Tests/Amenities/RoomTypeAmenityEndpointsTests.cs`
- [X] T036 [P] [US3] Add integration tests for detailed room-type assignment metadata replacement in `tests/AtithiSuite.API.Tests/Amenities/RoomTypeAmenityEndpointsTests.cs`
- [X] T037 [P] [US3] Add integration tests for duplicate, missing, inactive, and hotel-only amenity rejection in `tests/AtithiSuite.API.Tests/Amenities/RoomTypeAmenityEndpointsTests.cs`
- [X] T038 [P] [US3] Verify OpenAPI documents room-type amenity assignment request and response examples in `specs/005-amenity-endpoints/contracts/amenity-api.md`

### Implementation for User Story 3

- [X] T039 [US3] Implement or verify `GET /api/v1/room-types/{roomTypeId}/amenities` in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T040 [US3] Implement or verify replace-style `PUT /api/v1/room-types/{roomTypeId}/amenities` in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T041 [US3] Implement or verify room-type assignment validation for `RoomType` and `Both` amenity levels in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T042 [US3] Implement or verify room-type assignment metadata persistence for availability, free/charge state, charge amount, description, display order, and status in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`

**Checkpoint**: All amenity master, hotel assignment, and room-type assignment stories are independently functional.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Quality, security, operations, and release validation across all amenity endpoint stories.

- [X] T043 [P] Add authorization policy notes or attributes for admin/owner/manager follow-up in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [X] T044 [P] Add audit logging follow-up notes for amenity assignment changes in `specs/005-amenity-endpoints/plan.md`
- [X] T045 [P] Review Swagger endpoint visibility and schema names using `specs/005-amenity-endpoints/quickstart.md`
- [X] T046 Run API build verification for amenity endpoint changes using `src/AtithiSuite.API/AtithiSuite.API.csproj`
- [X] T047 Run backend integration tests for amenity endpoints using `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [X] T048 Update quickstart validation results in `specs/005-amenity-endpoints/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion; blocks story completion.
- **User Story 1 (Phase 3)**: Depends on Foundational; suggested MVP.
- **User Story 2 (Phase 4)**: Depends on Foundational and active amenity master data from US1 test setup.
- **User Story 3 (Phase 5)**: Depends on Foundational and active amenity master data from US1 test setup.
- **Polish (Phase 6)**: Depends on all selected user stories being implemented.

### User Story Dependencies

- **US1 Maintain Amenity Master Data**: First priority and MVP.
- **US2 Configure Hotel Amenities**: Can proceed after foundational tasks, using seeded amenity data.
- **US3 Configure Room Type Amenities**: Can proceed after foundational tasks, using seeded amenity data.

### Parallel Opportunities

- T003, T004, and T005 can run in parallel after T001.
- T006 through T009 can be reviewed in parallel because they cover different files.
- US1 tests T013 through T018 can be written in parallel.
- US2 tests T025 through T029 can be written in parallel.
- US3 tests T034 through T038 can be written in parallel.
- US2 and US3 can be implemented in parallel after foundational tasks because they target separate test files and separate endpoint groups.

---

## Parallel Execution Examples

### User Story 1

```text
Task group A: T013, T014 in tests/AtithiSuite.API.Tests/Amenities/AmenityCategoryEndpointsTests.cs
Task group B: T015, T016, T017 in tests/AtithiSuite.API.Tests/Amenities/AmenityMasterEndpointsTests.cs
Task group C: T018 in specs/005-amenity-endpoints/contracts/amenity-api.md
```

### User Story 2

```text
Task group A: T025, T026 in tests/AtithiSuite.API.Tests/Amenities/HotelAmenityEndpointsTests.cs
Task group B: T027, T028 in tests/AtithiSuite.API.Tests/Amenities/HotelAmenityEndpointsTests.cs
Task group C: T029 in specs/005-amenity-endpoints/contracts/amenity-api.md
```

### User Story 3

```text
Task group A: T034, T035 in tests/AtithiSuite.API.Tests/Amenities/RoomTypeAmenityEndpointsTests.cs
Task group B: T036, T037 in tests/AtithiSuite.API.Tests/Amenities/RoomTypeAmenityEndpointsTests.cs
Task group C: T038 in specs/005-amenity-endpoints/contracts/amenity-api.md
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 setup tasks.
2. Complete Phase 2 foundational verification tasks.
3. Complete Phase 3 master data tests and implementation.
4. Validate `GET/POST /api/v1/amenity-categories` and `GET/POST/PUT/DELETE /api/v1/amenities` through Swagger.

### Incremental Delivery

1. Deliver US1 to make amenity master data manageable.
2. Deliver US2 to configure hotel-level amenities.
3. Deliver US3 to configure room-type amenities.
4. Run Phase 6 build, test, Swagger, and quickstart validation before handoff.

### Current Implementation Note

`src/AtithiSuite.API/Controllers/AmenityMasterController.cs` already exists in the working tree. Tasks that say "Implement or verify" should confirm existing behavior, add missing tests, and adjust code only where the tests or contracts reveal gaps.

---

## Notes

- `[P]` tasks are parallelizable when file ownership does not overlap.
- `[US1]`, `[US2]`, and `[US3]` map directly to the user stories in [spec.md](./spec.md).
- No database migration task is included because the existing schema already contains the required amenity tables.
- Stop at each checkpoint to validate the story independently.
