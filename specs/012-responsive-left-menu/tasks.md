# Tasks: Responsive Left Menu

**Input**: Design documents from `/specs/012-responsive-left-menu/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/responsive-left-menu.md, quickstart.md

**Tests**: Angular catalog, layout, active-state, responsive-toggle, unavailable-item, and future access filtering tests are required for this frontend navigation feature.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently.

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Can run in parallel because it touches different files or does not depend on an incomplete task.
- **[Story]**: Maps to a user story from `spec.md`; setup, foundational, and polish tasks do not use story labels.
- Every task includes exact repository paths.

## Phase 1: Setup

**Purpose**: Confirm the approved responsive left menu design, current Angular surfaces, and test scope before implementation.

- [X] T001 Review the responsive left menu specification and 24-item menu catalog in `specs/012-responsive-left-menu/spec.md`
- [X] T002 Review the UI contract, route strategy, unavailable-item behavior, and palette contract in `specs/012-responsive-left-menu/contracts/responsive-left-menu.md`
- [X] T003 Review current Admin and Owner layout menu implementations in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts` and `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`
- [X] T004 [P] Review current shared navigation catalog and tests in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts` and `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`
- [X] T005 [P] Review legacy sidebar, nested submenu, responsive toggle, and active-link styles in `frontend/src/styles.css`

---

## Phase 2: Foundational

**Purpose**: Establish the shared typed catalog structure and baseline tests that all user stories depend on.

**CRITICAL**: User story work depends on this phase.

- [X] T006 Define or update `MenuAvailability`, `MenuLevel`, `MenuRoutePrefix`, `MenuNode`, and `MenuAccessRule` types in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T007 Define the seven revised group IDs and all 24 revised setup item IDs, labels, sequence values, purposes, and access scopes in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T008 [P] Add baseline catalog test fixtures for the seven groups and 24 item IDs in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`
- [X] T009 [P] Add baseline Admin layout test selectors for revised menu groups and setup item IDs in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts`
- [X] T010 [P] Add baseline Owner layout test selectors for revised menu groups and setup item IDs in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`

**Checkpoint**: Shared catalog shape and test fixtures are ready for story implementation.

---

## Phase 3: User Story 1 - Browse Masters Setup Navigation (Priority: P1)

**Goal**: Admin and Owner users can browse the complete "Masters / Setup" hierarchy with all 24 revised setup items in the required sequence.

**Independent Test**: Open the management layout and verify the parent menu, seven submenu groups, and all 24 revised item labels appear in the exact catalog order.

### Tests for User Story 1

- [X] T011 [P] [US1] Add catalog tests for the "Masters / Setup" parent and seven revised groups in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`
- [X] T012 [P] [US1] Add catalog tests proving global item sequences 1 through 24 and labels match `specs/012-responsive-left-menu/spec.md` in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`
- [X] T013 [P] [US1] Add Admin layout rendering tests for revised group labels, item labels, available links, and disabled future entries in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts`
- [X] T014 [P] [US1] Add Owner layout rendering tests for revised group labels, item labels, available links, and disabled future entries in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`

### Implementation for User Story 1

- [X] T015 [US1] Implement the revised "Masters / Setup" group and item catalog in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T016 [US1] Map Admin route prefixes for all available Property Setup, Room Setup, Rate & Inventory, and Guest & Customer items in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T017 [US1] Map Owner route prefixes for all available Property Setup, Room Setup, Rate & Inventory, and Guest & Customer items in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T018 [US1] Update Admin layout rendering to consume the shared catalog, show nested groups, and prevent broken navigation for future items in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts`
- [X] T019 [US1] Update Owner layout rendering to consume the shared catalog, show nested groups, and prevent broken navigation for future items in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`
- [X] T020 [US1] Implement active item and active group detection for direct route visits in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

**Checkpoint**: User Story 1 is independently functional and demonstrates the revised catalog.

---

## Phase 4: User Story 2 - Use the Menu Across Screen Sizes (Priority: P2)

**Goal**: The same left pane menu remains usable on desktop, tablet, and mobile while preserving the existing application color combination.

**Independent Test**: View the menu at desktop, tablet, and mobile widths and confirm all hierarchy levels remain reachable, readable, and free of overlap or horizontal scrolling.

### Tests for User Story 2

- [X] T021 [P] [US2] Add Admin layout tests for responsive menu toggle state, expanded group state, mobile close behavior, and revised item labels in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts`
- [X] T022 [P] [US2] Add Owner layout tests for responsive menu toggle state, expanded group state, mobile close behavior, and revised item labels in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`

### Implementation for User Story 2

- [X] T023 [US2] Add or adjust responsive navigation toggle behavior for the Admin layout in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts`
- [X] T024 [US2] Add or adjust responsive navigation toggle behavior for the Owner layout in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`
- [X] T025 [US2] Adjust nested submenu indentation, scroll containment, line wrapping, touch targets, and overlay behavior in `frontend/src/styles.css`
- [X] T026 [US2] Preserve the existing gray sidebar, navy accents, gold divider, gray labels, teal active/hover states, and legacy icon treatment in `frontend/src/styles.css`
- [X] T027 [US2] Update desktop, tablet, mobile, and color smoke-test steps in `specs/012-responsive-left-menu/quickstart.md`

**Checkpoint**: User Stories 1 and 2 can be validated independently through tests and manual responsive checks.

---

## Phase 5: User Story 3 - Prepare Navigation for Future Role Access (Priority: P3)

**Goal**: Every menu node has a stable access identity so later role based access can filter inaccessible items and hide empty groups.

**Independent Test**: Review the catalog and verify every parent, group, and item has a stable ID, access scope, sequence, and future filtering behavior.

### Tests for User Story 3

- [X] T028 [P] [US3] Add catalog tests proving every parent, group, and item has a unique stable ID and access scope in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`
- [X] T029 [P] [US3] Add catalog filtering tests for allow rules, deny rules, and empty group removal in `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`
- [X] T030 [P] [US3] Add Admin and Owner layout assertions that rendered nodes expose `data-menu-id` and `data-access-scope` attributes in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts` and `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`

### Implementation for User Story 3

- [X] T031 [US3] Add stable access scope values for "Masters / Setup", all seven revised groups, and all 24 revised setup items in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T032 [US3] Implement or update `filterMenuByAccess` to support allow rules, deny rules, inherited group visibility, and empty group removal in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T033 [US3] Ensure Admin layout consumes the future-compatible filtering helper without changing route guard behavior in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts`
- [X] T034 [US3] Ensure Owner layout consumes the future-compatible filtering helper without changing route guard behavior in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`
- [X] T035 [US3] Document that menu filtering is a navigation aid and backend authorization remains the security boundary in `specs/012-responsive-left-menu/quickstart.md`

**Checkpoint**: All user stories are independently functional and future role access identities are stable.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Validate quality, documentation, and rollout readiness for the revised menu.

- [X] T036 [P] Run targeted Angular catalog and layout tests using `frontend/package.json`
- [X] T037 [P] Run the frontend production build using `frontend/package.json`
- [ ] T038 Validate the Admin and Owner manual smoke test in `specs/012-responsive-left-menu/quickstart.md`
- [X] T039 [P] Confirm revised labels and IDs are consistent across `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`, `frontend/src/app/shared/navigation/masters-setup-menu.config.spec.ts`, `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts`, and `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts`
- [X] T040 [P] Confirm the responsive menu changes preserve backend authorization boundaries and only route to implemented setup forms in `specs/012-responsive-left-menu/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion; blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Foundational completion and is the MVP.
- **User Story 2 (Phase 4)**: Depends on Foundational completion; final responsive validation depends on US1 rendering.
- **User Story 3 (Phase 5)**: Depends on Foundational completion; final filtering validation depends on US1 catalog IDs.
- **Polish (Phase 6)**: Depends on completed selected user stories.

### User Story Dependencies

- **US1 - Browse Masters Setup Navigation**: Required MVP; establishes the visible hierarchy and revised labels.
- **US2 - Use the Menu Across Screen Sizes**: Can start after Foundational, with final checks after US1 rendering.
- **US3 - Prepare Navigation for Future Role Access**: Can start after Foundational, with final checks after US1 catalog IDs.

### Parallel Opportunities

- T004 and T005 can run in parallel with T001 through T003 because they inspect different files.
- T008, T009, and T010 can run in parallel after T006 and T007 because they update separate spec files.
- T011, T012, T013, and T014 can run in parallel because they target catalog, Admin layout, and Owner layout tests separately.
- T021 and T022 can run in parallel because they target separate layout specs.
- T028, T029, and T030 can run in parallel because they cover separate catalog and layout assertions.
- T036, T037, T039, and T040 can run in parallel during final validation.

### Within Each User Story

- Write or update tests before implementation tasks where possible.
- Complete catalog changes before layout rendering changes that consume them.
- Complete route mapping before active-state assertions.
- Complete layout behavior before responsive visual validation.
- Keep backend authorization and API changes out of this feature unless a later spec explicitly adds role administration.

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 through T020.
3. Validate that Admin and Owner users can browse "Masters / Setup" and see all 24 revised items in the correct sequence.
4. Stop for demo or continue to responsive hardening.

### Incremental Delivery

1. Deliver US1 for the full revised catalog and visible hierarchy.
2. Deliver US2 for responsive behavior and existing color preservation.
3. Deliver US3 for future role access readiness.
4. Run Phase 6 validation before release.

### Notes

- Future/unavailable items must never navigate to broken routes.
- Existing route guards remain the security boundary; menu filtering is only a navigation aid in v1.
- Existing color combination means gray sidebar, navy accents, gold divider/accent, gray labels, teal active/hover states, and legacy icon treatment.
- Avoid unrelated form, booking, payment, inventory, API, database, or backend changes.
