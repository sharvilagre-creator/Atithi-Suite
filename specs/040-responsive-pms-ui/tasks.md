# Tasks: Responsive PMS UI Foundation

**Input**: Design documents from `/specs/040-responsive-pms-ui/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/responsive-pms-ui.md](./contracts/responsive-pms-ui.md)

**Tests**: Angular UI and accessibility-oriented component tests are required where behavior changes. This feature is frontend-only; backend tests, database migrations, and OpenAPI changes are not expected unless implementation scope changes.

**Organization**: Tasks are grouped by user story to allow independent implementation and verification.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files or does not depend on another task.
- **[Story]**: User story from [spec.md](./spec.md), such as US1, US2, US3, or US4.
- Paths are repository-relative unless otherwise noted.

---

## Phase 1: Setup

**Purpose**: Prepare shared frontend structure and preserve the no-backend-change boundary.

- [x] T001 Create `frontend/src/app/shared/pms-ui/components/` and `frontend/src/app/shared/pms-ui/styles/` directories for shared PMS UI assets.
- [x] T002 Create `frontend/src/app/shared/pms-ui/models/pms-ui.model.ts` with interfaces from `specs/040-responsive-pms-ui/data-model.md` that are needed by shared components.
- [x] T003 Create `frontend/src/app/shared/pms-ui/index.ts` to export PMS models and shared components as they are added.
- [x] T004 [P] Add an implementation note to `specs/040-responsive-pms-ui/quickstart.md` if the local test command differs from `npm test -- --watch=false`.
- [x] T005 [P] Confirm `specs/040-responsive-pms-ui/contracts/responsive-pms-ui.md` still documents no API, database, permission, or backend behavior changes before implementation begins.

---

## Phase 2: Foundational PMS Styling

**Purpose**: Add the shared visual and responsive primitives that block all PMS shell/list work.

**CRITICAL**: No user story implementation should start until the foundation classes and tokens exist.

- [x] T006 Add PMS token variables to `frontend/src/styles.css` for header blue, header dark, selected blue, borders, grid stripe, surfaces, page background, text, muted text, radius, topbar height, tabbar height, and ribbon height.
- [x] T007 Map existing `--atithi-*` table/sidebar/theme variables to PMS tokens where safe in `frontend/src/styles.css` without breaking current theme master behavior.
- [x] T008 Add base `.pms-page`, `.pms-page-surface`, `.pms-grid-wrap`, `.pms-table`, `.pms-pager`, `.pms-form-grid`, `.pms-command-ribbon`, and `.pms-action-menu` primitives in `frontend/src/styles.css` or imported files under `frontend/src/app/shared/pms-ui/styles/`.
- [x] T009 Add responsive breakpoint sections for `>=1280px`, `1024px-1279px`, `768px-1023px`, `481px-767px`, and `<=480px` in `frontend/src/styles.css` or the PMS style files.
- [x] T010 Ensure PMS table/card primitives support sticky headers, internal horizontal scroll, alternating rows, selected state, ellipsis, mobile labels, and visible focus states in `frontend/src/styles.css`.
- [x] T011 Ensure PMS form and toolbar primitives support desktop multi-column, tablet two-column, and mobile single-column behavior in `frontend/src/styles.css`.
- [x] T012 [P] Add style documentation comments only where needed in `frontend/src/styles.css` to mark the PMS foundation section and avoid future duplicate one-off CSS.
- [x] T013 Run a search in `frontend/src/styles.css` for accidental fixed PMS shell/table `min-width: 1024px` or static mockup-only values and remove any new desktop-only constraints.

**Checkpoint**: PMS tokens and class primitives exist and can be applied by shell and page migrations.

---

## Phase 3: User Story 1 - Shared Responsive PMS Shell (Priority: P1)

**Goal**: Admin and owner shells use one responsive PMS visual system while preserving existing auth, route, permission, notification, account, filter drawer, and left-menu behavior.

**Independent Test**: Open admin and owner layouts at the target viewport matrix and verify topbar, left menu, filter drawer, account menu, help, notifications, and routed content remain reachable without clipped controls.

### Tests for User Story 1

- [x] T014 [P] [US1] Update `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts` to assert PMS shell/topbar classes, accessible help/account controls, and unchanged account/help navigation behavior.
- [x] T015 [P] [US1] Update `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts` to assert PMS shell/topbar classes, accessible help/account controls, and unchanged account/help navigation behavior.
- [ ] T016 [P] [US1] Add or update `frontend/src/app/shared/components/shell-top-filter-drawer/shell-top-filter-drawer.component.spec.ts` coverage for drawer open/close accessibility if shell markup changes its trigger or placement.

### Implementation for User Story 1

- [x] T017 [US1] Apply PMS shell wrapper classes and CSS variables in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts` while preserving current signals, `AuthService`, `TranslationService`, and router logic.
- [x] T018 [US1] Apply the same PMS shell wrapper classes and CSS variables in `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts` while preserving current owner-specific routes and defaults.
- [x] T019 [US1] Align duplicated admin/owner topbar markup to the PMS structure in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts` and `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`.
- [x] T020 [US1] Add responsive header behavior in `frontend/src/styles.css` for brand shortening, icon-first actions, account menu positioning, and reachable notification/help/account actions.
- [x] T021 [US1] Restyle `frontend/src/app/shared/left-menu/components/left-menu/left-menu.component.scss` to match PMS tokens while preserving rail, expanded, drawer, backdrop, hover, Escape, and roving-focus behavior.
- [x] T022 [US1] Adjust `frontend/src/app/shared/left-menu/components/left-menu/left-menu.component.html` only if needed for accessible labels or PMS classes; do not rebuild menu behavior. No HTML change was required for this slice.
- [x] T023 [US1] Verify `frontend/src/app/shared/left-menu/components/left-menu/left-menu.component.ts` behavior remains unchanged except for any strictly necessary class/state wiring. No TypeScript behavior change was required.
- [x] T024 [US1] Run the admin and owner layout specs after shell changes and fix regressions without changing menu permissions or route definitions.

**Checkpoint**: Admin and owner shells are visually aligned to the PMS direction and remain independently testable.

---

## Phase 4: User Story 2 - Booking List Pilot Migration (Priority: P1)

**Goal**: Booking list becomes the pilot dense PMS screen while preserving filters, sorting, pagination, row selection, quick view, route actions, and service integration.

**Independent Test**: Use booking list with real or mocked data at the target viewport matrix; verify desktop dense grid, tablet contained table overflow, and mobile readable row-card behavior.

### Tests for User Story 2

- [x] T025 [P] [US2] Create `frontend/src/app/features/booking-operations/booking-list-page.component.spec.ts` with service stubs for successful list loading, lookup loading, empty state, and error state.
- [x] T026 [P] [US2] Add tests in `frontend/src/app/features/booking-operations/booking-list-page.component.spec.ts` for search/filter submission, quick filters, sort updates, pagination updates, and existing route navigation actions.
- [x] T027 [P] [US2] Add accessibility-oriented tests in `frontend/src/app/features/booking-operations/booking-list-page.component.spec.ts` for table headers, `data-label` mobile labels, selected row state, and accessible row actions.
- [x] T028 [P] [US2] Update `frontend/src/app/features/amenities-master/shared/amenity-pager.component.spec.ts` if shared PMS pager styling or behavior changes the existing pager DOM contract.

### Implementation for User Story 2

- [x] T029 [US2] Refactor the booking list template in `frontend/src/app/features/booking-operations/booking-list-page.component.ts` to apply `.pms-page`, `.pms-search-toolbar`, `.pms-grid-wrap`, `.pms-table`, and `.pms-pager` primitives.
- [x] T030 [US2] Replace booking list local table/search/pager CSS in `frontend/src/app/features/booking-operations/booking-list-page.component.ts` with shared PMS classes wherever the behavior is generic.
- [x] T031 [US2] Keep page-specific booking list layout CSS in `frontend/src/app/features/booking-operations/booking-list-page.component.ts` only for booking-specific summary, quick filters, drawer, and highlight behavior.
- [x] T032 [US2] Ensure booking list desktop grid uses sticky headers, strict borders, alternating rows, selected highlight, compact row height, and contained horizontal scroll in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
- [x] T033 [US2] Ensure booking list tablet behavior keeps the table scannable with internal horizontal scroll and no page-level overflow in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
- [x] T034 [US2] Ensure booking list mobile behavior converts rows to readable card-like rows using existing `data-label` attributes in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
- [x] T035 [US2] Convert crowded booking row actions to compact responsive actions or a PMS action-menu pattern in `frontend/src/app/features/booking-operations/booking-list-page.component.ts` without changing view/audit/edit/cancel/no-show behavior.
- [x] T036 [US2] Add `aria-selected` or equivalent selected-state semantics for interactive booking rows in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
- [x] T037 [US2] Preserve `BookingOperationsService` calls, lookup loading, query fields, sort keys, pagination state, quick view state, and router navigation in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
- [x] T038 [US2] Verify empty, loading, error, and highlighted-created booking states still render correctly after the PMS class migration.

**Checkpoint**: Booking list is the first complete PMS screen and can be demonstrated independently.

---

## Phase 5: User Story 3 - Shared PMS UI Primitives (Priority: P2)

**Goal**: Developers can migrate future PMS screens with shared shell, ribbon, toolbar, grid, pager, form-grid, and action-menu primitives instead of duplicating page CSS.

**Independent Test**: Build or exercise shared primitives through component tests and the booking list pilot; verify local page CSS only covers page-specific differences.

### Tests for User Story 3

- [ ] T039 [P] [US3] Create `frontend/src/app/shared/pms-ui/components/pms-command-ribbon/pms-command-ribbon.component.spec.ts` for grouped commands, disabled commands, accessible names, and command selection output.
- [ ] T040 [P] [US3] Create `frontend/src/app/shared/pms-ui/components/pms-search-toolbar/pms-search-toolbar.component.spec.ts` for query changes, search, clear, filter chip removal, and accessible controls.
- [ ] T041 [P] [US3] Create `frontend/src/app/shared/pms-ui/components/pms-pager/pms-pager.component.spec.ts` if a new pager component replaces or wraps `AmenityPagerComponent`.
- [ ] T042 [P] [US3] Create `frontend/src/app/shared/pms-ui/components/pms-action-menu/pms-action-menu.component.spec.ts` for trigger accessibility, Escape close, disabled items, and action selection output.

### Implementation for User Story 3

- [ ] T043 [P] [US3] Implement `frontend/src/app/shared/pms-ui/components/pms-command-ribbon/pms-command-ribbon.component.ts` using standalone Angular inputs/outputs from `contracts/responsive-pms-ui.md`.
- [ ] T044 [P] [US3] Implement `frontend/src/app/shared/pms-ui/components/pms-search-toolbar/pms-search-toolbar.component.ts` for compact search, clear action, and filter chips.
- [ ] T045 [P] [US3] Implement `frontend/src/app/shared/pms-ui/components/pms-action-menu/pms-action-menu.component.ts` for compact row/page overflow actions.
- [x] T046 [US3] Decide whether to implement `frontend/src/app/shared/pms-ui/components/pms-pager/pms-pager.component.ts` or restyle `frontend/src/app/features/amenities-master/shared/amenity-pager.component.ts`; document the decision in `specs/040-responsive-pms-ui/quickstart.md`.
- [x] T047 [US3] Implement the chosen pager path and keep page-size, first/previous/next/last, range summary, and mobile compression behavior.
- [x] T048 [P] [US3] Decide the CSS split path: keep compatibility tokens in `frontend/src/styles.css`, move broad PMS shell CSS to `frontend/public/assets/hotelerp/css/pms-shell-global.css`, and keep component style chunks with owning pages instead of adding shared `pms-ui/styles` imports immediately.
- [x] T049 [US3] Export all currently implemented PMS models/components from `frontend/src/app/shared/pms-ui/index.ts`.
- [ ] T050 [US3] Replace booking list ad hoc toolbar/pager/action markup with PMS components where the components have reached parity and do not obscure booking-specific behavior.

**Checkpoint**: Shared PMS primitives are ready for other modules and have focused component coverage.

---

## Phase 6: User Story 4 - Batch Migration Across PMS Workflows (Priority: P3)

**Goal**: Front office, billing, masters, housekeeping, reports, and settings screens converge on the same PMS primitives after the pilot proves the pattern.

**Independent Test**: Migrate one list or form in each workflow group and verify shared grid, toolbar, pager, action, and form-grid behavior at the target viewport matrix.

### Tests for User Story 4

- [x] T051 [P] [US4] Add or update one front office screen spec for PMS primitive usage after selecting the next front office migration path under `frontend/src/app/features/`.
- [ ] T052 [P] [US4] Add or update one billing/payments screen spec for PMS primitive usage under `frontend/src/app/features/`.
- [ ] T053 [P] [US4] Add or update one masters screen spec for PMS primitive usage under `frontend/src/app/features/`.
- [ ] T054 [P] [US4] Add or update one housekeeping or reports screen spec for PMS primitive usage under `frontend/src/app/features/`.

### Implementation for User Story 4

- [x] T055 [US4] Migrate the next front office list page after booking list to PMS primitives in its file under `frontend/src/app/features/`.
- [x] T056 [US4] Migrate a billing/payments list page to PMS primitives in its file under `frontend/src/app/features/`.
- [x] T057 [US4] Migrate a masters list page to PMS primitives in its file under `frontend/src/app/features/`.
- [x] T058 [US4] Migrate a housekeeping or reports list page to PMS primitives in its file under `frontend/src/app/features/`.
- [ ] T059 [US4] Migrate one high-traffic detail/edit form to `.pms-form-grid` behavior in its file under `frontend/src/app/features/`.
- [ ] T060 [US4] Remove duplicate local table, toolbar, pager, and form CSS from migrated pages when shared PMS primitives cover the behavior.
- [x] T061 [US4] Update `specs/040-responsive-pms-ui/quickstart.md` with the migrated workflow screens and any module-specific viewport notes discovered during migration.

**Checkpoint**: At least one screen in each major workflow group demonstrates the shared PMS system.

---

## Phase 7: Polish & Cross-Cutting Verification

**Purpose**: Final quality checks for the foundation, shell, pilot, and migrated workflow screens.

- [x] T062 [P] Run `npm run build` from `frontend/` and fix TypeScript, template, or style build errors.
- [ ] T063 [P] Run Angular tests from `frontend/` and fix regressions in layout, pager, booking list, and PMS component specs.
- [ ] T064 Manually verify admin shell, owner shell, and booking list at 1440x900, 1280x800, 1024x768, 768x1024, 390x844, and 360x740.
- [ ] T065 Verify keyboard focus and Escape behavior for left menu, filter drawer, account menu, action menus, pagers, and quick view drawer.
- [ ] T066 Verify there is no page-level horizontal overflow except intentional grid wrappers on desktop/tablet and no clipped controls on mobile.
- [ ] T067 Verify no route guard, permission, API service, booking query, or booking navigation behavior changed during the UI migration.
- [x] T068 Update `specs/040-responsive-pms-ui/checklists/requirements.md` remaining review items based on implementation decisions.
- [x] T069 Record any deferred module migrations or visual-regression automation follow-ups in `specs/040-responsive-pms-ui/quickstart.md`.

---

## Phase 8: PMS Loader Standardization

**Purpose**: Replace screen-level and major-section circular spinner loaders with one shared PMS loader that centers inside the active screen or section.

- [x] T070 [US3] Implement `frontend/src/app/shared/pms-ui/components/pms-screen-loader.component.ts` with `overlay` and `inline` modes, accessible status text, and no circular spinner.
- [x] T071 [US3] Export `PmsScreenLoaderComponent` from `frontend/src/app/shared/pms-ui/index.ts`.
- [x] T072 [US2] Replace the booking list loading and booking-list-to-planner transition loader in `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
- [x] T073 [US3] Replace Booking Planner workspace loading in `frontend/src/app/features/booking-planner/booking-planner-page.component.ts` so the loader centers in the planner page instead of nested planner content.
- [x] T074 [US4] Apply shared inline PMS loaders to recommended screen and major-section loads across front office, billing, masters/setup, communication, room setup, source channels, identity/access, rate/inventory, availability, quote, and theme pages.
- [x] T075 [US4] Preserve compact action-level busy indicators for button exports, row history, room assignment, and other scoped micro-loads.
- [x] T076 [P] Search migrated PMS feature files for legacy screen-level spinner classes and confirm remaining loaders are scoped action-level states.
- [x] T077 Run `npm run build -- --configuration development` from `frontend/` after the loader migration.
- [x] T078 [US4] Harden shared Front Office arrival/check-in screens so route-provided hotel context is resolved against loaded hotel options before the first data request.
- [x] T079 [US4] Ensure shared Front Office wrapper routes and page hosts fill PMS shell height to eliminate ribbon/header gaps on arrivals, room assignment, and check-in routes.
- [x] T080 [P] Add focused regression coverage for invalid route `hotelId` fallback on the shared Front Office arrivals screen.

---

## Phase 9: Build Budget And Large PMS Page Refactor

**Purpose**: Remove production warning noise, keep public/global CSS lean, and begin splitting the largest PMS page files without changing workflow behavior.

- [x] T081 [US1] Move PMS-wide shell/list CSS from `frontend/src/styles.css` into `frontend/public/assets/hotelerp/css/pms-shell-global.css` and load it from admin/owner layouts through `PmsShellStylesService`.
- [x] T082 [US3] Keep `frontend/src/styles.css` lean with Tailwind import, public hotel site styling, and shared token compatibility instead of broad PMS-only page rules.
- [x] T083 [US3] Externalize oversized PMS page styles for booking planner, new reservation, walk-in booking, booking list, in-house guests, and hotel dashboard into component style chunks under the `anyComponentStyle` warning threshold.
- [x] T084 [US3] Split Booking Planner command ribbon into `BookingPlannerRibbonComponent` with dedicated template and styles.
- [x] T085 [US4] Split New Reservation command ribbon into `NewReservationRibbonComponent` while preserving parent action/state wiring.
- [x] T086 [US4] Split Walk-in Booking command ribbon into `WalkInBookingRibbonComponent` while preserving parent action/state wiring.
- [x] T087 [P] Verify production build with `npm run build -- --progress=false`; result is warning-free with initial bundle `551.87 kB` under the `560 kB` warning baseline and component styles under `16 kB`.
- [ ] T088 [US3] Add Angular test-runner setup or focused specs for the extracted ribbon components before the next large body-panel split.
- [ ] T089 [US4] Continue splitting remaining large body panels in Booking Planner, New Reservation, and Walk-in Booking, such as planner grid/summary, room selection, guest details, payment, and stay-summary sections.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational PMS Styling (Phase 2)**: Depends on Setup and blocks all user stories.
- **US1 Shared Shell (Phase 3)**: Depends on Phase 2.
- **US2 Booking List Pilot (Phase 4)**: Depends on Phase 2 and can run alongside US1 after shell collision risks are coordinated.
- **US3 Shared PMS UI Primitives (Phase 5)**: Depends on Phase 2 and should absorb lessons from US2 before replacing pilot markup with components.
- **US4 Batch Migration (Phase 6)**: Depends on US2 and the relevant US3 primitives.
- **Polish (Phase 7)**: Depends on the selected implementation phases being complete.
- **Build Budget And Large PMS Page Refactor (Phase 9)**: Depends on migrated PMS pages existing, and can continue incrementally after loader standardization.

### User Story Dependencies

- **US1 (P1)**: Can be delivered independently after foundation.
- **US2 (P1)**: Can be delivered independently after foundation, even if only CSS primitives exist and optional PMS components come later.
- **US3 (P2)**: Builds reusable components for broader migration and may refine US2 once components reach parity.
- **US4 (P3)**: Should not start broadly until the booking list pilot is accepted, except the shared loader standard can be applied broadly because it is presentation-only and does not change workflow behavior.

### Parallel Opportunities

- T014-T016 can run in parallel after Phase 2.
- T025-T028 can run in parallel after Phase 2.
- T039-T042 can run in parallel because they create separate component specs.
- T043-T045 can run in parallel after corresponding specs exist.
- T051-T054 can run in parallel once target screens are selected.
- T062 and T063 can run in parallel after implementation if local resources allow.
- T083-T086 can run in parallel when each page's parent action/state contract is understood.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 shell alignment.
3. Complete US2 booking list pilot.
4. Run Phase 7 checks for shell and booking list only.
5. Review before building optional PMS components and broader module migration.

### Incremental Delivery

1. Foundation tokens/classes.
2. Admin/owner shell.
3. Booking list pilot.
4. Shared PMS components where duplication is proven.
5. Workflow-by-workflow migration.

## Notes

- Keep implementation frontend-only unless a later explicit requirement changes scope.
- Do not introduce database migrations, OpenAPI changes, backend permissions, or booking service changes for the planned foundation/pilot.
- Preserve existing user changes in the worktree.
- Prefer shared PMS classes before creating larger abstractions; add components only when behavior is repeated and stable.
- Keep PMS-only global CSS out of public/customer startup CSS when it can be loaded by the PMS shell or owned by a routed component.
