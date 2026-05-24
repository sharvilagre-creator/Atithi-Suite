# Tasks: Hotel Property Management

**Input**: Design documents from `/specs/008-hotel-property-management/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/

**Tests**: Tests are REQUIRED by the constitution. Backend features require unit and integration tests. API features require OpenAPI contract coverage. Angular features require service, UI, validation, and error-handling tests where applicable.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- **Backend**: `src/AtithiSuite.API/`, `src/AtithiSuite.Application/`, `src/AtithiSuite.Core/`, `src/AtithiSuite.Infrastructure/`
- **Frontend**: `frontend/src/app/`
- **Tests**: `tests/AtithiSuite.API.Tests/` and Angular `.spec.ts` files next to frontend features/services
- **Database**: `database/`
- **Contracts**: Swagger/OpenAPI source in API plus feature contract docs in `specs/008-hotel-property-management/contracts/`

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish shared files, routes, and support artifacts for the property-management hotel module.

- [X] T001 Create backend DTO placeholder files for property hotel contracts in `src/AtithiSuite.Application/DTOs/Hotel/HotelPropertyDtos.cs`
- [X] T002 [P] Create backend lookup DTO placeholder file in `src/AtithiSuite.Application/DTOs/Hotel/HotelPropertyLookupDtos.cs`
- [X] T003 [P] Create validator folder and placeholder validators in `src/AtithiSuite.Application/Validators/Hotel/CreateHotelWizardRequestValidator.cs`
- [X] T004 [P] Create Angular model placeholder in `frontend/src/app/core/models/hotel-property.model.ts`
- [X] T005 [P] Create Angular service placeholders in `frontend/src/app/core/services/hotel-property.service.ts`, `frontend/src/app/core/services/hotel-media.service.ts`, and `frontend/src/app/core/services/hotel-lookup.service.ts`
- [X] T006 [P] Create Angular feature route placeholder in `frontend/src/app/features/property-management/property-management.routes.ts`
- [X] T007 [P] Create database support script placeholder in `database/12_HotelPropertyManagement_Constraints_And_SeedData.sql`
- [X] T008 Create backend test folder and seed helper placeholder in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyTestData.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core contracts, persistence boundaries, validation primitives, routing, and lookup support that block all user stories.

**CRITICAL**: No user story work can begin until this phase is complete.

- [X] T009 Define shared hotel property request/response DTO records and enums in `src/AtithiSuite.Application/DTOs/Hotel/HotelPropertyDtos.cs`
- [X] T010 [P] Define lookup DTOs and option response shapes in `src/AtithiSuite.Application/DTOs/Hotel/HotelPropertyLookupDtos.cs`
- [X] T011 Update hotel entities for `HotelName` and `CreatedOnUtc` compatibility without breaking legacy reads in `src/AtithiSuite.Core/Entities/Hotel.cs`
- [ ] T012 Update hotel configuration entities for missing navigation/audit fields used by property management in `src/AtithiSuite.Core/Entities/HotelConfiguration.cs`
- [X] T013 Update EF Core mappings for hotel setup tables, unique keys, row versions, and relationships in `src/AtithiSuite.Infrastructure/Data/AppDbContext.cs`
- [X] T014 Add property-management repository interface in `src/AtithiSuite.Core/Interfaces/IHotelPropertyManagementRepository.cs`
- [X] T015 Implement property-management repository skeleton and lookup queries in `src/AtithiSuite.Infrastructure/Repositories/HotelPropertyManagementRepository.cs`
- [X] T016 Register property-management services and repositories in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T017 Create property-management application service interface and skeleton in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [X] T018 Create versioned property hotel controller skeleton with authorization attributes in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [ ] T019 Add OpenAPI tags, auth metadata, and error response conventions for property hotel endpoints in `src/AtithiSuite.API/Program.cs`
- [X] T020 Add hotel code and number sequence uniqueness checks plus lookup seed verification to `database/12_HotelPropertyManagement_Constraints_And_SeedData.sql`
- [X] T021 [P] Add SQL projection for hotel list search/filter rows in `src/AtithiSuite.Infrastructure/Persistence/Sql/Hotels/SearchPropertyHotels.sql`
- [X] T022 [P] Add Angular property-management lazy route wiring in `frontend/src/app/app.routes.ts`
- [X] T023 [P] Add Property Management menu entry metadata for Hotels / Properties in `frontend/src/app/features/admin/admin-feature.config.ts`
- [X] T024 [P] Define Angular hotel property models, lookup models, and validation constants in `frontend/src/app/core/models/hotel-property.model.ts`
- [X] T025 [P] Implement Angular lookup service methods for property setup dropdowns in `frontend/src/app/core/services/hotel-lookup.service.ts`

**Checkpoint**: Foundation ready. User story implementation can now begin.

---

## Phase 3: User Story 1 - Browse and Manage Hotels (Priority: P1)

**Goal**: Authorized property administrators can open Property Management > Hotels / Properties, search/filter hotels, and use row actions without duplicate or system-managed fields.

**Independent Test**: Sign in as an authorized property administrator, open Property Management > Hotels / Properties, search and filter the list, and verify the grid columns and row actions.

### Tests and Contracts for User Story 1

- [ ] T026 [P] [US1] Add backend integration tests for hotel list search, filters, and duplicate-field cleanup in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyEndpointsTests.cs`
- [ ] T027 [P] [US1] Add backend authorization tests for Admin/Owner/Manager/scoped hotel list access in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyEndpointsTests.cs`
- [ ] T028 [P] [US1] Add OpenAPI assertions for `GET /api/v1/property/hotels` in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyOpenApiTests.cs`
- [ ] T029 [P] [US1] Add Angular service tests for list query parameters in `frontend/src/app/core/services/hotel-property.service.spec.ts`
- [ ] T030 [P] [US1] Add Angular list UI tests for columns, filters, empty state, and actions in `frontend/src/app/features/property-management/hotels/hotel-list.component.spec.ts`

### Implementation for User Story 1

- [X] T031 [US1] Implement paged hotel list query and projection mapping in `src/AtithiSuite.Infrastructure/Repositories/HotelPropertyManagementRepository.cs`
- [X] T032 [US1] Implement hotel list use case with owner/property-scope authorization and duplicate-field cleanup in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [X] T033 [US1] Expose `GET /api/v1/property/hotels` in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [X] T034 [US1] Implement hotel action endpoints for activate, inactivate, set-default, and soft delete in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [X] T035 [US1] Implement backend action use cases for activate, inactivate, set-default, and soft delete with audit logging hooks in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [X] T036 [US1] Implement Angular hotel property list and action methods in `frontend/src/app/core/services/hotel-property.service.ts`
- [X] T037 [US1] Create property-management shell component using setup-screen conventions in `frontend/src/app/features/property-management/property-management-shell.component.ts`
- [X] T038 [US1] Create hotel list component with required columns, search, filters, row actions, pager, toast, and empty state in `frontend/src/app/features/property-management/hotels/hotel-list.component.ts`
- [X] T039 [US1] Wire Hotels / Properties routes to list, view, edit, media, amenities, and staff action targets in `frontend/src/app/features/property-management/property-management.routes.ts`
- [X] T040 [US1] Update admin and owner layout menu behavior for Property Management visibility in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts` and `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`

**Checkpoint**: User Story 1 is fully functional and independently testable.

---

## Phase 4: User Story 2 - Add a Hotel with MVP Wizard (Priority: P1)

**Goal**: Administrators can create a hotel through the MVP wizard covering basic details, address/contact, operations/policy, billing/tax, number sequences, amenities/media, and review.

**Independent Test**: Open Add Hotel, complete required fields across the MVP tabs, review the summary, save the hotel, and confirm it appears in the list.

### Tests and Contracts for User Story 2

- [ ] T041 [P] [US2] Add backend integration tests for `POST /api/v1/property/hotels` draft and activate saves in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyEndpointsTests.cs`
- [ ] T042 [P] [US2] Add backend persistence tests for creating hotel child rows in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyEndpointsTests.cs`
- [ ] T043 [P] [US2] Add OpenAPI assertions for Add Hotel request/response schema in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyOpenApiTests.cs`
- [ ] T044 [P] [US2] Add Angular service tests for create hotel wizard payload mapping in `frontend/src/app/core/services/hotel-property.service.spec.ts`
- [ ] T045 [P] [US2] Add Angular wizard UI tests for tab order, required-field indicators, defaults, amenities, and media placeholder behavior in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.spec.ts`

### Implementation for User Story 2

- [X] T046 [US2] Implement Add Hotel wizard DTOs for hotel, address, contacts, operations, policy, billing, tax, sequences, and amenities in `src/AtithiSuite.Application/DTOs/Hotel/HotelPropertyDtos.cs`
- [X] T047 [US2] Implement create wizard validator for MVP required fields and save modes in `src/AtithiSuite.Application/Validators/Hotel/CreateHotelWizardRequestValidator.cs`
- [X] T048 [US2] Implement transactional Add Hotel creation including hotel, one physical address, simplified contacts, operational settings, booking policy, billing settings, optional tax registration, number sequences, and amenities in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [X] T049 [US2] Implement repository create aggregate method for Add Hotel in `src/AtithiSuite.Infrastructure/Repositories/HotelPropertyManagementRepository.cs`
- [X] T050 [US2] Expose `POST /api/v1/property/hotels` with save mode response and recommended next step in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [X] T051 [US2] Implement Angular Add Hotel request models and default value factory in `frontend/src/app/core/models/hotel-property.model.ts`
- [X] T052 [US2] Implement Angular create hotel method and error mapping in `frontend/src/app/core/services/hotel-property.service.ts`
- [X] T053 [US2] Create hotel wizard component and tab state orchestration in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [ ] T054 [P] [US2] Create Basic Details form section in `frontend/src/app/features/property-management/hotels/hotel-form-sections/basic-details-section.component.ts`
- [ ] T055 [P] [US2] Create Address & Contact form section in `frontend/src/app/features/property-management/hotels/hotel-form-sections/address-contact-section.component.ts`
- [ ] T056 [P] [US2] Create Operations & Policy form section in `frontend/src/app/features/property-management/hotels/hotel-form-sections/operations-policy-section.component.ts`
- [ ] T057 [P] [US2] Create Billing & Tax form section in `frontend/src/app/features/property-management/hotels/hotel-form-sections/billing-tax-section.component.ts`
- [ ] T058 [P] [US2] Create Number Sequences form section with preview display in `frontend/src/app/features/property-management/hotels/hotel-form-sections/number-sequences-section.component.ts`
- [ ] T059 [P] [US2] Create Amenities & Media form section with post-save media placeholders in `frontend/src/app/features/property-management/hotels/hotel-form-sections/amenities-media-section.component.ts`
- [ ] T060 [US2] Add unsaved-change guard integration for the Add Hotel wizard in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`

**Checkpoint**: User Story 2 is fully functional and independently testable.

---

## Phase 5: User Story 3 - Validate Hotel Setup Data (Priority: P1)

**Goal**: Administrators receive clear backend and frontend validation for all hotel setup fields and conditional rules.

**Independent Test**: Enter invalid values in each wizard tab, verify field-level messages, correct the values, and complete the save.

### Tests and Contracts for User Story 3

- [ ] T061 [P] [US3] Add validator unit tests for hotel code, name, year, currency, language, and status in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyValidationTests.cs`
- [ ] T062 [P] [US3] Add validator unit tests for address, contact, operational, booking policy, billing, tax, and sequence rules in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyValidationTests.cs`
- [ ] T063 [P] [US3] Add integration tests for duplicate hotel code and duplicate sequence type conflicts in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyEndpointsTests.cs`
- [ ] T064 [P] [US3] Add Angular validation tests for conditional fields and field-level error rendering in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.spec.ts`
- [ ] T065 [P] [US3] Add OpenAPI assertions for validation error responses in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyOpenApiTests.cs`

### Implementation for User Story 3

- [X] T066 [US3] Complete `CreateHotelWizardRequestValidator` with all MVP field, range, enum, email, URL, conditional, tax, and sequence rules in `src/AtithiSuite.Application/Validators/Hotel/CreateHotelWizardRequestValidator.cs`
- [ ] T067 [US3] Add update-section validators for tab-wise edit payloads in `src/AtithiSuite.Application/Validators/Hotel/UpdateHotelSectionRequestValidator.cs`
- [X] T068 [US3] Implement repository uniqueness checks for hotel code and sequence types in `src/AtithiSuite.Infrastructure/Repositories/HotelPropertyManagementRepository.cs`
- [ ] T069 [US3] Normalize and map validation errors to consistent API responses in `src/AtithiSuite.API/Filters/ValidationFilter.cs`
- [X] T070 [US3] Add backend validation handling to create and action endpoints in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [ ] T071 [US3] Implement Angular validation constants and helper functions in `frontend/src/app/features/property-management/hotels/hotel-form-sections/hotel-form-validation.ts`
- [ ] T072 [US3] Wire conditional UI rules for children, ID proof, tax profile, advance percentage, and amenity charge in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [ ] T073 [US3] Add field-level and screen-level error rendering in all Add Hotel form sections under `frontend/src/app/features/property-management/hotels/hotel-form-sections/`
- [ ] T074 [US3] Add duplicate hotel code pre-submit check and conflict handling in `frontend/src/app/core/services/hotel-property.service.ts`

**Checkpoint**: User Story 3 is fully functional and independently testable.

---

## Phase 6: User Story 4 - Configure Advanced Hotel Details After Save (Priority: P2)

**Goal**: Administrators can edit advanced hotel setup sections independently after the hotel is saved.

**Independent Test**: Save a hotel, open Edit Hotel, update each advanced section independently, and verify changes persist without saving unrelated sections.

### Tests and Contracts for User Story 4

- [ ] T075 [P] [US4] Add backend integration tests for tab-wise edit endpoints in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyEndpointsTests.cs`
- [ ] T076 [P] [US4] Add backend integration tests for media upload validation and metadata persistence in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyMediaEndpointsTests.cs`
- [ ] T077 [P] [US4] Add backend tests ensuring integration responses never expose raw secrets in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyEndpointsTests.cs`
- [ ] T078 [P] [US4] Add Angular service tests for section saves, media upload, amenities, and staff access in `frontend/src/app/core/services/hotel-property.service.spec.ts` and `frontend/src/app/core/services/hotel-media.service.spec.ts`
- [ ] T079 [P] [US4] Add Angular edit shell UI tests for advanced section navigation and independent saves in `frontend/src/app/features/property-management/hotels/hotel-edit-shell.component.spec.ts`

### Implementation for User Story 4

- [X] T080 [US4] Implement `GET /api/v1/property/hotels/{hotelId}` detail mapping with audit-safe fields in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [ ] T081 [US4] Implement tab-wise section update use cases for basic details, addresses, contacts, operations, booking policy, billing, tax, sequences, amenities, notifications, integrations, departments, and staff in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [ ] T082 [US4] Implement section persistence methods in `src/AtithiSuite.Infrastructure/Repositories/HotelPropertyManagementRepository.cs`
- [ ] T083 [US4] Expose detail and tab-wise edit endpoints in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [ ] T084 [US4] Implement media upload validation and metadata save use cases in `src/AtithiSuite.Application/Validators/Hotel/HotelMediaUploadValidator.cs` and `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [ ] T085 [US4] Expose hotel media endpoints with multipart support in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [ ] T086 [US4] Implement Angular media service upload/list/update/delete methods in `frontend/src/app/core/services/hotel-media.service.ts`
- [ ] T087 [US4] Create hotel edit shell with advanced section navigation in `frontend/src/app/features/property-management/hotels/hotel-edit-shell.component.ts`
- [ ] T088 [P] [US4] Create repeatable Addresses edit section in `frontend/src/app/features/property-management/hotels/hotel-form-sections/addresses-edit-section.component.ts`
- [ ] T089 [P] [US4] Create repeatable Contacts edit section in `frontend/src/app/features/property-management/hotels/hotel-form-sections/contacts-edit-section.component.ts`
- [ ] T090 [P] [US4] Create Tax Registrations edit section in `frontend/src/app/features/property-management/hotels/hotel-form-sections/tax-registrations-edit-section.component.ts`
- [ ] T091 [P] [US4] Create Media management screen in `frontend/src/app/features/property-management/media/hotel-media.component.ts`
- [ ] T092 [P] [US4] Create Integrations edit section with masked secret references in `frontend/src/app/features/property-management/hotels/hotel-form-sections/integrations-edit-section.component.ts`
- [ ] T093 [P] [US4] Create Departments and Staff Access screens in `frontend/src/app/features/property-management/staff-access/hotel-staff-access.component.ts`

**Checkpoint**: User Story 4 is fully functional and independently testable.

---

## Phase 7: User Story 5 - Review and Continue Setup (Priority: P2)

**Goal**: Administrators can review captured setup details, save using the intended save actions, and continue to Room Type Master or Rooms.

**Independent Test**: Complete the wizard, open Review & Save, verify the summary, save with each allowed action, and confirm post-save navigation.

### Tests and Contracts for User Story 5

- [ ] T094 [P] [US5] Add backend integration tests for save modes Draft, Activate, AddRooms, and AddRoomTypes response routes in `tests/AtithiSuite.API.Tests/Hotels/HotelPropertyEndpointsTests.cs`
- [ ] T095 [P] [US5] Add Angular review UI tests for summary sections and save action routing in `frontend/src/app/features/property-management/hotels/hotel-review.component.spec.ts`
- [ ] T096 [P] [US5] Add Angular wizard tests for activation-required missing fields and draft fallback in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.spec.ts`

### Implementation for User Story 5

- [ ] T097 [US5] Implement save-mode result mapping for Draft, Activate, AddRooms, and AddRoomTypes in `src/AtithiSuite.Application/Services/HotelPropertyManagementService.cs`
- [ ] T098 [US5] Add recommended next-step route calculation for Room Type Master and Rooms in `src/AtithiSuite.Application/DTOs/Hotel/HotelPropertyDtos.cs`
- [ ] T099 [US5] Create review summary component for Basic, Address, Contacts, Operations, Billing, Amenities, and Status in `frontend/src/app/features/property-management/hotels/hotel-review.component.ts`
- [ ] T100 [US5] Wire Save as Draft, Save & Activate, Save & Add Rooms, Save & Add Room Types, and Cancel actions in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`
- [ ] T101 [US5] Implement post-save navigation to hotel list, Room Type Master, and Rooms routes in `frontend/src/app/features/property-management/hotels/hotel-wizard.component.ts`

**Checkpoint**: User Story 5 is fully functional and independently testable.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Quality, operations, documentation, and verification across the feature.

- [ ] T102 [P] Update feature contract examples and validation notes in `specs/008-hotel-property-management/contracts/hotel-property-management.md`
- [ ] T103 [P] Update quickstart verification notes after implementation in `specs/008-hotel-property-management/quickstart.md`
- [ ] T104 [P] Add missing audit event documentation for hotel activation, inactivation, default hotel, staff access, integrations, media, and number sequences in `specs/008-hotel-property-management/plan.md`
- [X] T105 Run backend build and tests with `dotnet build atithi-suite.slnx` and `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [X] T106 Run frontend build and tests with `npm run build` and `npm test` from `frontend/`
- [ ] T107 Verify OpenAPI output includes `/api/v1/property/hotels`, media multipart schema, auth requirements, and error responses in `src/AtithiSuite.API/Program.cs`
- [ ] T108 Review Angular text overflow, responsive layout, and form controls across hotel list, wizard, edit, media, amenities, and staff screens in `frontend/src/app/features/property-management/`
- [ ] T109 Verify no Add Hotel UI displays `HotelId`, `OwnerId`, `Name`, `IsActive`, `CreatedAt`, audit fields, delete fields, or row version in `frontend/src/app/features/property-management/hotels/`
- [ ] T110 Document rollback by disabling menu/routes/API endpoint exposure and preserving saved hotel data in `specs/008-hotel-property-management/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies, can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 8)**: Depends on all desired user stories being complete.

### User Story Dependencies

- **US1 Browse and Manage Hotels (P1)**: Can start after Foundation; provides navigation/list/action baseline.
- **US2 Add Hotel with MVP Wizard (P1)**: Can start after Foundation; benefits from US1 list route for verification but can be implemented independently.
- **US3 Validate Hotel Setup Data (P1)**: Can start after Foundation; strengthens US2 but has independent validator/API/UI tests.
- **US4 Configure Advanced Hotel Details After Save (P2)**: Requires an existing hotel from US2 or seed data.
- **US5 Review and Continue Setup (P2)**: Depends on US2 wizard save flow and can be completed before or after US4.

### Within Each User Story

- Tests and contract checks first.
- DTO/contracts before endpoints.
- Application validation and use cases before repository/API completion.
- Backend business rules before Angular consumption.
- Angular services before components.
- Story checkpoint before moving to the next priority story.

### Parallel Opportunities

- T002-T007 can run in parallel after T001 because they create different files.
- T010, T021, T022, T023, T024, and T025 can run in parallel during Foundation.
- US1 test tasks T026-T030 can run in parallel.
- US2 form-section tasks T054-T059 can run in parallel after the wizard shell exists.
- US3 test tasks T061-T065 can run in parallel.
- US4 section component tasks T088-T093 can run in parallel after edit shell routing is in place.
- US5 test tasks T094-T096 can run in parallel.
- Different user stories can be staffed in parallel after Phase 2, with coordination on shared files noted above.

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 for navigable Hotels / Properties list and actions.
3. Complete US2 for Add Hotel wizard save.
4. Complete US3 validation before release.
5. Stop and validate the core MVP: list, add, validate, save draft, activate, and confirm saved hotel appears in the list.

### Incremental Delivery

1. Deliver US1 list/actions for property-management visibility.
2. Deliver US2 add wizard as the main setup workflow.
3. Deliver US3 validation hardening.
4. Deliver US5 review/continue setup to polish the create flow.
5. Deliver US4 advanced edit/media/staff/integrations as post-create configuration.

### Team Parallel Plan

- Backend worker A: DTOs, validators, application service.
- Backend worker B: repository, SQL projection, database support script.
- Frontend worker A: models/services/routes/list.
- Frontend worker B: wizard sections and review.
- QA/test worker: API integration tests, OpenAPI assertions, Angular specs.

## Notes

- [P] tasks use different files and can run in parallel if their dependencies are complete.
- Story labels map directly to the user stories in `spec.md`.
- Existing public `/api/hotels` behavior should remain compatible unless a task explicitly changes it.
- Do not expose database-shaped duplicate fields in new property-management contracts.
- Commit after each phase or independently testable story slice.
