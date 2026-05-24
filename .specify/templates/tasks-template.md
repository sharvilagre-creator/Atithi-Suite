---

description: "Task list template for feature implementation"
---

# Tasks: [FEATURE NAME]

**Input**: Design documents from `/specs/[###-feature-name]/`
**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md,
data-model.md, contracts/

**Tests**: Tests are REQUIRED where applicable by the constitution. Backend features require unit
and integration tests. API features require OpenAPI contract updates. Angular features require
service, UI, validation, and error-handling tests where applicable.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing
of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- **Backend**: `src/[Project].Domain/`, `src/[Project].Application/`,
  `src/[Project].Contracts/`, `src/[Project].Infrastructure/`, `src/[Project].API/`
- **Frontend**: `frontend/src/app/`
- **Tests**: backend unit/integration test projects and Angular spec files next to features
- **Contracts**: OpenAPI document/source and generated client artifacts, if used

<!--
  ============================================================================
  IMPORTANT: The tasks below are SAMPLE TASKS for illustration purposes only.

  The /speckit.tasks command MUST replace these with actual tasks based on:
  - User stories from spec.md (with their priorities P1, P2, P3...)
  - Feature requirements from plan.md
  - Entities from data-model.md
  - Endpoints from contracts/
  - Constitution gates for API-first contracts, backend business rules,
    audit logging, tests, CI, and operational readiness

  Tasks MUST be organized by user story so each story can be implemented,
  tested, and demonstrated independently.

  DO NOT keep these sample tasks in the generated tasks.md file.
  ============================================================================
-->

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and shared structure

- [ ] T001 Create project structure per implementation plan
- [ ] T002 Initialize .NET 10 backend and Angular dependencies
- [ ] T003 [P] Configure linting and formatting tools
- [ ] T004 [P] Configure OpenAPI generation and contract validation
- [ ] T005 [P] Configure CI build, tests, formatting, and security checks

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before ANY user story can be implemented

**CRITICAL**: No user story work can begin until this phase is complete

Examples of foundational tasks (adjust based on your project):

- [ ] T006 Setup database migrations framework
- [ ] T007 [P] Implement OAuth2/OIDC-compatible authentication foundation
- [ ] T008 [P] Implement role/policy authorization for customer, staff, manager, and admin
- [ ] T009 [P] Setup API routing, middleware, OpenAPI, and error response shape
- [ ] T010 Create base Domain, Application, Contracts, Infrastructure, and API types
- [ ] T011 Configure centralized logging, correlation IDs, audit logging, and health checks
- [ ] T012 Setup environment-based configuration and Docker-ready deployment structure

**Checkpoint**: Foundation ready - user story implementation can now begin in parallel

---

## Phase 3: User Story 1 - [Title] (Priority: P1)

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Tests and Contracts for User Story 1

> **NOTE: Write these tests FIRST, ensure they FAIL before implementation**

- [ ] T013 [P] [US1] Backend unit test for [use case] in [backend unit test path]
- [ ] T014 [P] [US1] Backend integration test for [journey/API] in [backend integration test path]
- [ ] T015 [P] [US1] OpenAPI contract update/test for [endpoint] in [contract path]
- [ ] T016 [P] [US1] Angular service test in [frontend test path]
- [ ] T017 [P] [US1] Angular UI, validation, and error-handling tests in [frontend test path]

### Implementation for User Story 1

- [ ] T018 [P] [US1] Create/update Domain model in src/[Project].Domain/
- [ ] T019 [P] [US1] Create/update Contracts DTOs in src/[Project].Contracts/
- [ ] T020 [US1] Implement Application use case in src/[Project].Application/
- [ ] T021 [US1] Implement Infrastructure persistence/integration in src/[Project].Infrastructure/
- [ ] T022 [US1] Implement API endpoint in src/[Project].API/
- [ ] T023 [US1] Implement Angular service/component flow in frontend/src/app/
- [ ] T024 [US1] Add validation, authorization, audit logging, and error handling
- [ ] T025 [US1] Add database migration if schema changes are required

**Checkpoint**: At this point, User Story 1 should be fully functional and testable independently

---

## Phase 4: User Story 2 - [Title] (Priority: P2)

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Tests and Contracts for User Story 2

- [ ] T026 [P] [US2] Backend unit test for [use case] in [backend unit test path]
- [ ] T027 [P] [US2] Backend integration test for [journey/API] in [backend integration test path]
- [ ] T028 [P] [US2] OpenAPI contract update/test for [endpoint] in [contract path]
- [ ] T029 [P] [US2] Angular service/UI/validation/error-handling tests in [frontend test path]

### Implementation for User Story 2

- [ ] T030 [P] [US2] Create/update Domain or Contracts model in src/[path]
- [ ] T031 [US2] Implement Application use case in src/[Project].Application/
- [ ] T032 [US2] Implement API/Infrastructure/Angular changes in [paths]
- [ ] T033 [US2] Add validation, authorization, audit logging, and error handling

**Checkpoint**: At this point, User Stories 1 AND 2 should both work independently

---

## Phase 5: User Story 3 - [Title] (Priority: P3)

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Tests and Contracts for User Story 3

- [ ] T034 [P] [US3] Backend unit test for [use case] in [backend unit test path]
- [ ] T035 [P] [US3] Backend integration test for [journey/API] in [backend integration test path]
- [ ] T036 [P] [US3] OpenAPI contract update/test for [endpoint] in [contract path]
- [ ] T037 [P] [US3] Angular service/UI/validation/error-handling tests in [frontend test path]

### Implementation for User Story 3

- [ ] T038 [P] [US3] Create/update Domain or Contracts model in src/[path]
- [ ] T039 [US3] Implement Application use case in src/[Project].Application/
- [ ] T040 [US3] Implement API/Infrastructure/Angular changes in [paths]
- [ ] T041 [US3] Add validation, authorization, audit logging, and error handling

**Checkpoint**: All user stories should now be independently functional

---

[Add more user story phases as needed, following the same pattern]

---

## Phase N: Polish & Cross-Cutting Concerns

**Purpose**: Improvements that affect multiple user stories

- [ ] TXXX [P] Documentation updates in docs/
- [ ] TXXX Code cleanup and refactoring
- [ ] TXXX Performance optimization across all stories
- [ ] TXXX [P] Additional backend unit/integration tests for uncovered behavior
- [ ] TXXX [P] Additional Angular tests for service, UI, validation, or error handling gaps
- [ ] TXXX [P] OpenAPI contract review and generated client compatibility check
- [ ] TXXX Security hardening and secret/configuration review
- [ ] TXXX Verify CI build, tests, formatting, and security checks pass
- [ ] TXXX Document monitoring and rollback plan for production-facing changes
- [ ] TXXX Run quickstart.md validation

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **User Stories (Phase 3+)**: All depend on Foundational phase completion
  - User stories can then proceed in parallel (if staffed)
  - Or sequentially in priority order (P1 -> P2 -> P3)
- **Polish (Final Phase)**: Depends on all desired user stories being complete

### User Story Dependencies

- **User Story 1 (P1)**: Can start after Foundational (Phase 2)
- **User Story 2 (P2)**: Can start after Foundational (Phase 2)
- **User Story 3 (P3)**: Can start after Foundational (Phase 2)

### Within Each User Story

- Required tests and contract updates MUST be written and fail or show missing implementation first
- Domain before Application use cases
- Contracts before API endpoint exposure
- Application before Infrastructure and API orchestration
- Backend business rules before Angular/mobile consumption
- Story complete before moving to next priority

### Parallel Opportunities

- All Setup tasks marked [P] can run in parallel
- All Foundational tasks marked [P] can run in parallel within Phase 2
- Tests and contract updates for a story marked [P] can run in parallel
- Domain and Contracts work can run in parallel when files do not overlap
- Different user stories can be worked on in parallel after Foundation is complete

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational
3. Complete Phase 3: User Story 1
4. Stop and validate User Story 1 independently
5. Deploy/demo if ready

### Incremental Delivery

1. Complete Setup + Foundational -> Foundation ready
2. Add User Story 1 -> Test independently -> Deploy/Demo
3. Add User Story 2 -> Test independently -> Deploy/Demo
4. Add User Story 3 -> Test independently -> Deploy/Demo
5. Each story adds value without breaking previous stories

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story should be independently completable and testable
- Verify required tests and contract checks fail before implementing
- Commit after each task or logical group
- Stop at any checkpoint to validate story independently
- Avoid vague tasks, same-file conflicts, and cross-story dependencies that break independence
