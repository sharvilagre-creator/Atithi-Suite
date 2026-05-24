# Tasks: Source Channel Masters

**Input**: Design documents from `/specs/014-source-channel-masters/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/source-channel-masters.md, quickstart.md

**Tests**: Tests are REQUIRED by the Atithi Suite constitution. Backend features require integration tests, API features require OpenAPI contract coverage, and Angular features require service, UI, validation, and error-handling tests where applicable.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3, US4)
- Include exact file paths in descriptions

## Path Conventions

- **Backend**: `src/AtithiSuite.API/`, `src/AtithiSuite.Application/`, `src/AtithiSuite.Core/`, `src/AtithiSuite.Infrastructure/`
- **Frontend**: `frontend/src/app/`
- **Tests**: `tests/AtithiSuite.API.Tests/` and Angular `.spec.ts` files next to services/features
- **Database**: `database/`

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Create the shared files and feature folders needed for source/channel implementation.

- [X] T001 Create backend source/channel folders in `src/AtithiSuite.Application/DTOs/SourceChannels/`, `src/AtithiSuite.Application/Validators/SourceChannels/`, and `tests/AtithiSuite.API.Tests/SourceChannels/`
- [X] T002 [P] Create frontend source/channel feature folder in `frontend/src/app/features/source-channels/`
- [X] T003 [P] Create source/channel model and service placeholders in `frontend/src/app/core/models/source-channel.model.ts` and `frontend/src/app/core/services/source-channel.service.ts`
- [X] T004 [P] Create database support script placeholder in `database/source_channels_master_support.sql`
- [X] T005 [P] Create source/channel backend contract test placeholder in `tests/AtithiSuite.API.Tests/SourceChannels/SourceChannelOpenApiTests.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core data model, contracts, persistence, service, API, routing, and test support that MUST be complete before user stories can be implemented.

**CRITICAL**: No user story work can begin until this phase is complete.

- [X] T006 Implement idempotent schema support for requested source types, agent types, commission types, `TravelAgents.Remarks`, and safe reruns in `database/source_channels_master_support.sql`
- [X] T007 Update seed data for WEBSITE, MOBILE_APP, FRONT_DESK, PHONE, WALK_IN, OTA, TRAVEL_AGENT, CORPORATE, and representative agents in `database/hotel_booking_master_tables_seedData.sql`
- [X] T008 [P] Add BookingSource and TravelAgent entity mappings in `src/AtithiSuite.Core/Entities/SourceChannelEntities.cs`
- [X] T009 Add `DbSet` mappings, table configuration, constraints, indexes, and row version configuration in `src/AtithiSuite.Infrastructure/Data/AppDbContext.cs`
- [X] T010 [P] Define common source/channel list query, paged result, lookup, and error DTOs in `src/AtithiSuite.Application/DTOs/SourceChannels/SourceChannelCommonDtos.cs`
- [X] T011 [P] Define booking source DTOs and upsert request DTOs in `src/AtithiSuite.Application/DTOs/SourceChannels/BookingSourceDtos.cs`
- [X] T012 [P] Define travel agent DTOs and upsert request DTOs in `src/AtithiSuite.Application/DTOs/SourceChannels/TravelAgentDtos.cs`
- [X] T013 Define `ISourceChannelRepository` query roots and mutation methods in `src/AtithiSuite.Core/Interfaces/ISourceChannelRepository.cs`
- [X] T014 Implement `SourceChannelRepository` with EF Core query roots, add methods, soft-delete helpers, and save method in `src/AtithiSuite.Infrastructure/Repositories/SourceChannelRepository.cs`
- [X] T015 Define `ISourceChannelService`, allowed value sets, normalization helpers, validation exception, and conflict exception in `src/AtithiSuite.Application/Services/SourceChannelService.cs`
- [X] T016 Create `SourceChannelsController` skeleton with route prefix, authorization, lookup endpoint, and shared error response mapping in `src/AtithiSuite.API/Controllers/SourceChannelsController.cs`
- [X] T017 Register `ISourceChannelService` and `ISourceChannelRepository` in `src/AtithiSuite.API/Program.cs` and `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T018 [P] Create reusable source/channel test data helpers in `tests/AtithiSuite.API.Tests/SourceChannels/SourceChannelTestData.cs`
- [X] T019 [P] Define TypeScript source/channel models, query types, lookup types, and request types in `frontend/src/app/core/models/source-channel.model.ts`
- [X] T020 Implement base `SourceChannelService` HTTP methods for lookups and typed error handling in `frontend/src/app/core/services/source-channel.service.ts`
- [X] T021 Create source/channel route definitions with default redirect in `frontend/src/app/features/source-channels/source-channels.routes.ts`
- [X] T022 Add lazy admin and owner routes for source/channels in `frontend/src/app/app.routes.ts`

**Checkpoint**: Foundation ready - user story implementation can now begin in parallel.

---

## Phase 3: User Story 1 - Open Source & Channels Workspace (Priority: P1)

**Goal**: Authorized setup users can navigate to Source & Channels and see a two-tab workspace consistent with Room Setup.

**Independent Test**: Sign in as an authorized setup user, open Source & Channels, and confirm the Booking Source Master and Travel Agent / OTA Master tabs are visible, ordered, and consistent with Room Setup behavior.

### Tests and Contracts for User Story 1

- [X] T023 [P] [US1] Add route tests for source/channel routes and default redirect in `frontend/src/app/features/source-channels/source-channels.routes.spec.ts`
- [X] T024 [P] [US1] Add shell tests for title, description, tab order, active tab, and Room Setup-style classes in `frontend/src/app/features/source-channels/source-channels-shell.component.spec.ts`
- [X] T025 [P] [US1] Update menu configuration tests for available Source & Channels items and active route matching in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`
- [X] T026 [P] [US1] Add layout tests proving Source & Channels menu entries render for admin and owner layouts in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts` and `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`

### Implementation for User Story 1

- [X] T027 [US1] Implement Source & Channels shell with two numbered tabs and Room Setup styling reuse in `frontend/src/app/features/source-channels/source-channels-shell.component.ts`
- [X] T028 [US1] Add placeholder tab components for booking sources and travel agents in `frontend/src/app/features/source-channels/booking-source-page.component.ts` and `frontend/src/app/features/source-channels/travel-agent-page.component.ts`
- [X] T029 [US1] Update Source & Channels navigation items from future to available with route paths in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T030 [US1] Verify admin and owner route integration for `/property/source-channels/booking-sources` and `/property/source-channels/travel-agents-ota` in `frontend/src/app/app.routes.ts`

**Checkpoint**: Source & Channels workspace is navigable and independently testable.

---

## Phase 4: User Story 2 - Maintain Booking Sources (Priority: P1)

**Goal**: Users can list, add, edit, validate, and delete booking sources with requested fields, grid columns, values, and backend-owned rules.

**Independent Test**: Create a booking source, edit its commission defaults and display order, verify it appears in the list grid, attempt duplicate and invalid saves, then delete it from active use.

### Tests and Contracts for User Story 2

- [X] T031 [P] [US2] Add booking source API integration tests for list, create, update, delete, duplicate code, allowed source types, and commission validation in `tests/AtithiSuite.API.Tests/SourceChannels/BookingSourceEndpointsTests.cs`
- [X] T032 [P] [US2] Add OpenAPI contract assertions for booking source endpoints, schemas, authorization, and error responses in `tests/AtithiSuite.API.Tests/SourceChannels/SourceChannelOpenApiTests.cs`
- [X] T033 [P] [US2] Add Angular service tests for booking source list, create, update, delete, query params, and error mapping in `frontend/src/app/core/services/source-channel.service.spec.ts`
- [X] T034 [P] [US2] Add Angular UI tests for booking source grid columns, form fields, required indicators, allowed values, validation messages, and delete confirmation in `frontend/src/app/features/source-channels/booking-source-page.component.spec.ts`

### Implementation for User Story 2

- [X] T035 [US2] Implement booking source list, create, update, delete, duplicate, commission, status, and source type rules in `src/AtithiSuite.Application/Services/SourceChannelService.cs`
- [X] T036 [US2] Implement booking source repository filtering, sorting, paging, uniqueness checks, and soft delete in `src/AtithiSuite.Infrastructure/Repositories/SourceChannelRepository.cs`
- [X] T037 [US2] Expose booking source GET, POST, PUT, DELETE endpoints in `src/AtithiSuite.API/Controllers/SourceChannelsController.cs`
- [X] T038 [US2] Add booking source HTTP methods to `frontend/src/app/core/services/source-channel.service.ts`
- [X] T039 [US2] Implement Booking Source Master grid, filters, modal form, required validation, commission controls, row actions, delete flow, loading state, empty state, and save feedback in `frontend/src/app/features/source-channels/booking-source-page.component.ts`
- [X] T040 [US2] Add audit logging calls or audit-ready mutation points for booking source create, update, and delete in `src/AtithiSuite.Application/Services/SourceChannelService.cs`

**Checkpoint**: Booking Source Master works independently from list through delete.

---

## Phase 5: User Story 3 - Maintain Travel Agents and OTAs (Priority: P1)

**Goal**: Users can list, add, edit, validate, and delete property-scoped travel agent and OTA records with requested fields, grid columns, values, and backend-owned rules.

**Independent Test**: Create an OTA partner, create a travel agent partner, edit contact and commission details, verify the grid columns, attempt duplicate and invalid saves, and delete a partner from active use.

### Tests and Contracts for User Story 3

- [X] T041 [P] [US3] Add travel agent API integration tests for property-scoped list, create, update, delete, duplicate code, allowed agent types, email, payment terms, and commission validation in `tests/AtithiSuite.API.Tests/SourceChannels/TravelAgentEndpointsTests.cs`
- [X] T042 [P] [US3] Extend OpenAPI contract assertions for travel agent endpoints, schemas, property authorization, and error responses in `tests/AtithiSuite.API.Tests/SourceChannels/SourceChannelOpenApiTests.cs`
- [X] T043 [P] [US3] Extend Angular service tests for travel agent list, create, update, delete, hotel route params, query params, and error mapping in `frontend/src/app/core/services/source-channel.service.spec.ts`
- [X] T044 [P] [US3] Add Angular UI tests for travel agent grid columns, hotel selection, form fields, required indicators, allowed values, validation messages, and delete confirmation in `frontend/src/app/features/source-channels/travel-agent-page.component.spec.ts`

### Implementation for User Story 3

- [X] T045 [US3] Implement travel agent list, create, update, delete, duplicate, email, payment terms, commission, status, agent type, and property-scope rules in `src/AtithiSuite.Application/Services/SourceChannelService.cs`
- [X] T046 [US3] Implement travel agent repository filtering, sorting, paging, property-scoped uniqueness checks, concurrency handling, and soft delete in `src/AtithiSuite.Infrastructure/Repositories/SourceChannelRepository.cs`
- [X] T047 [US3] Expose travel agent GET, POST, PUT, DELETE endpoints under hotel scope in `src/AtithiSuite.API/Controllers/SourceChannelsController.cs`
- [X] T048 [US3] Add travel agent HTTP methods to `frontend/src/app/core/services/source-channel.service.ts`
- [X] T049 [US3] Implement Travel Agent / OTA Master grid, hotel selector, filters, modal form, required validation, commission controls, row actions, delete flow, loading state, empty state, and save feedback in `frontend/src/app/features/source-channels/travel-agent-page.component.ts`
- [X] T050 [US3] Add audit logging calls or audit-ready mutation points for travel agent create, update, and delete in `src/AtithiSuite.Application/Services/SourceChannelService.cs`

**Checkpoint**: Travel Agent / OTA Master works independently from list through delete.

---

## Phase 6: User Story 4 - Search, Filter, and Recover From Errors (Priority: P2)

**Goal**: Users can search, filter, page, preserve state, and recover from validation or loading errors without losing work.

**Independent Test**: Search each list by code or name, filter by type and status, trigger validation errors, retry a failed save, and confirm the form preserves user-entered values.

### Tests and Contracts for User Story 4

- [X] T051 [P] [US4] Add backend integration tests for search, type filter, status filter, paging, sort, whitespace/case duplicate handling, and validation error shape in `tests/AtithiSuite.API.Tests/SourceChannels/SourceChannelListAndValidationTests.cs`
- [X] T052 [P] [US4] Add Angular state tests for preserving selected tab, search, filters, paging, and draft form values after validation failures in `frontend/src/app/features/source-channels/source-channels-state.spec.ts`
- [X] T053 [P] [US4] Add Angular error-state tests for failed load, failed save, failed delete, and retry behavior in `frontend/src/app/features/source-channels/source-channels-errors.spec.ts`

### Implementation for User Story 4

- [X] T054 [US4] Harden shared query normalization, case-insensitive search, type/status filters, paging defaults, and sort handling in `src/AtithiSuite.Application/Services/SourceChannelService.cs`
- [X] T055 [US4] Preserve list state through query params or component state for both tabs in `frontend/src/app/features/source-channels/booking-source-page.component.ts` and `frontend/src/app/features/source-channels/travel-agent-page.component.ts`
- [X] T056 [US4] Preserve draft form values and map backend field errors to controls in `frontend/src/app/features/source-channels/booking-source-page.component.ts` and `frontend/src/app/features/source-channels/travel-agent-page.component.ts`
- [X] T057 [US4] Add unsaved-change warnings for modal close and tab navigation in `frontend/src/app/features/source-channels/source-channels-shell.component.ts`
- [X] T058 [US4] Ensure backend error responses use consistent field names for Angular error mapping in `src/AtithiSuite.API/Controllers/SourceChannelsController.cs`

**Checkpoint**: Search, filter, paging, and recovery behavior works across both tabs.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Final validation, documentation, and production-readiness work across all stories.

- [X] T059 [P] Update implementation notes and rollback guidance in `specs/014-source-channel-masters/quickstart.md`
- [X] T060 [P] Update database README with source/channel support script usage in `database/README.md`
- [X] T061 [P] Review OpenAPI output and mobile compatibility for all source/channel endpoints in `src/AtithiSuite.API/Program.cs`
- [X] T062 Run backend build and source/channel tests using `dotnet build atithi-suite.slnx` and `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter SourceChannels`
- [X] T063 Run Angular source/channel tests and build using `npm test -- --include "src/app/features/source-channels/**/*.spec.ts"`, `npm test -- --include "src/app/core/services/source-channel.service.spec.ts"`, and `npm run build` from `frontend/`
- [ ] T064 Run manual quickstart smoke test and record any follow-up fixes in `specs/014-source-channel-masters/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **User Stories (Phase 3+)**: All depend on Foundational phase completion
- **Polish (Phase 7)**: Depends on all desired user stories being complete

### User Story Dependencies

- **User Story 1 (P1)**: Can start after Foundational; MVP navigation shell
- **User Story 2 (P1)**: Can start after Foundational; depends only on shared service/repository/controller skeleton
- **User Story 3 (P1)**: Can start after Foundational; depends only on shared service/repository/controller skeleton
- **User Story 4 (P2)**: Best after US2 and US3 because it hardens shared list and error behavior across both masters

### Dependency Graph

```text
Phase 1 Setup
  -> Phase 2 Foundation
      -> US1 Source & Channels Workspace
      -> US2 Booking Source Master
      -> US3 Travel Agent / OTA Master
          -> US4 Search, Filter, and Recovery
              -> Phase 7 Polish
```

### Parallel Opportunities

- T002, T003, T004, and T005 can run in parallel after T001.
- T008, T010, T011, T012, T018, and T019 can run in parallel during foundation.
- US1 test tasks T023 through T026 can run in parallel.
- US2 test tasks T031 through T034 can run in parallel before implementation.
- US3 test tasks T041 through T044 can run in parallel before implementation.
- US2 and US3 can be implemented by separate developers after Phase 2 if they coordinate shared files `SourceChannelService.cs`, `SourceChannelRepository.cs`, `SourceChannelsController.cs`, and `source-channel.service.ts`.
- Polish documentation tasks T059 and T060 can run in parallel with final OpenAPI review T061.

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 setup.
2. Complete Phase 2 foundation enough to register routes and lookups.
3. Complete Phase 3 User Story 1.
4. Validate Source & Channels is visible, navigable, tabbed, and consistent with Room Setup.

### Incremental Delivery

1. Deliver US1 navigation shell.
2. Deliver US2 Booking Source Master end to end.
3. Deliver US3 Travel Agent / OTA Master end to end.
4. Deliver US4 search, filter, paging, state preservation, and recovery hardening.
5. Complete Phase 7 verification and documentation.

### Team Parallel Strategy

- Developer A can own database, entities, DbContext, repository, and backend tests.
- Developer B can own Angular shell, routing, models, service, and page tests.
- Developer C can own API controller, OpenAPI contract tests, and quickstart validation.

## Independent Test Criteria Summary

- **US1**: Open Source & Channels and confirm the two tabs are visible, ordered, and Room Setup-consistent.
- **US2**: Create, edit, validate duplicate/invalid data, list, and delete a booking source.
- **US3**: Create, edit, validate duplicate/invalid data, list, and delete a travel agent or OTA for a property.
- **US4**: Search, filter, page, trigger validation errors, retry, and confirm list/form state is preserved.
