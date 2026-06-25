# Implementation Plan: Responsive PMS UI Foundation

**Branch**: `040-responsive-pms-ui` | **Date**: 2026-06-19 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/040-responsive-pms-ui/spec.md`

## Summary

Implement a responsive PMS visual foundation inspired by `C:\Data\Hotel_ShivSai\audit design\new ui.html` without copying its fixed desktop layout. The implementation introduces shared PMS tokens and primitives, aligns admin and owner shells to the same dense operational style, preserves the existing left-menu and auth behavior, and migrates `booking-list-page.component.ts` first as the pilot for search, filters, dense grid, sorting, pagination, row selection, quick view, and mobile row-card behavior.

## Technical Context

**Language/Version**: Angular 21, TypeScript 5.9, CSS/SCSS-compatible styling  
**Primary Dependencies**: Angular standalone components, Angular Router, Angular forms, signals, existing `AuthService`, `TranslationService`, `LeftMenuComponent`, `NotificationBellComponent`, `ShellTopFilterDrawerComponent`, current global `frontend/src/styles.css` theme variables  
**Storage**: N/A. No persisted data or database migration for the foundation/pilot.  
**Testing**: Angular component tests where changed; `npm run build`; manual viewport verification; optional Playwright or browser screenshots if available in the implementation environment  
**Target Platform**: Browser-based Angular admin and owner PMS portals  
**Project Type**: Frontend web application UI system and page migration  
**Performance Goals**: Shell and list pages render without layout thrash; data grids scroll inside their own wrappers; mobile row-card conversion does not duplicate service calls or expensive client-side processing  
**Constraints**: Preserve existing routes, services, auth, permissions, notifications, filter drawer, left-menu behavior, booking list service calls, sorting, pagination, and quick-view actions; avoid desktop-only `min-width: 1024px` shell constraints; avoid one-off per-page CSS duplication  
**Scale/Scope**: Foundation tokens and shell styling, shared PMS primitives, booking list pilot, and migration plan for front office, billing, masters, housekeeping, reports, settings, and high-traffic forms

## Constitution Check

*GATE: Passed before Phase 0 research. Re-check after Phase 1 design: Passed.*

- Technology: PASS. Uses the existing Angular frontend.
- Architecture: PASS. No backend/domain/persistence boundary changes; UI primitives stay in the Angular client.
- API-first: PASS. No API contract change is planned. Any later API change requires OpenAPI updates in its own task.
- System shape: PASS. Modular monolith remains unchanged.
- Business rules: PASS. Feature changes presentation only and does not move booking, pricing, cancellation, payment, inventory, or availability rules into Angular.
- Booking integrity: PASS. Booking confirmation, availability, and inventory behavior are untouched.
- Identity/security: PASS. Existing guards and backend authorization remain the security boundary; menu and action visibility stay presentation concerns.
- Auditability: PASS. No audited business mutation behavior changes.
- Quality: PASS. Plan includes Angular build/tests plus viewport verification and accessibility checks.
- Operations: PASS. No database migration or environment configuration change. Rollback is reverting the UI foundation and migrated templates/styles.

## Project Structure

### Documentation

```text
specs/040-responsive-pms-ui/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- responsive-pms-ui.md
`-- checklists/
    `-- requirements.md
```

### Source Code

```text
frontend/
|-- src/styles.css
|-- src/app/shared/layouts/
|   |-- admin-layout/
|   |   |-- admin-layout.component.ts
|   |   `-- admin-layout.component.spec.ts
|   `-- owner-layout/
|       |-- owner-layout.component.ts
|       `-- owner-layout.component.spec.ts
|-- src/app/shared/left-menu/
|   `-- components/left-menu/
|       |-- left-menu.component.html
|       |-- left-menu.component.scss
|       `-- left-menu.component.ts
|-- src/app/shared/pms-ui/
|   |-- components/
|   |   |-- pms-shell-topbar/
|   |   |-- pms-command-ribbon/
|   |   |-- pms-search-toolbar/
|   |   |-- pms-data-grid/
|   |   |-- pms-pager/
|   |   |-- pms-page-surface/
|   |   |-- pms-form-grid/
|   |   `-- pms-action-menu/
|   `-- styles/
|       |-- pms-tokens.css
|       |-- pms-layout.css
|       `-- pms-grid.css
`-- src/app/features/booking-operations/
    `-- booking-list-page.component.ts
```

**Structure Decision**: Add a shared `pms-ui` frontend area for reusable standalone components and PMS styles, while keeping initial token compatibility in `frontend/src/styles.css` so existing theme variables and current screens remain stable during migration.

## Complexity Tracking

No constitution violations require justification.

## Phase 0: Research

Research is captured in [research.md](./research.md). Key decisions:

- Treat the static HTML as visual reference only.
- Introduce PMS tokens that coexist with current Atithi theme variables.
- Reuse the existing left-menu drawer/rail behavior.
- Extract shared PMS primitives before broad page migration.
- Use booking list as the pilot screen.
- Apply table-to-card behavior selectively on mobile for wide operational grids.

## Phase 1: Design And Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/responsive-pms-ui.md](./contracts/responsive-pms-ui.md)
- [quickstart.md](./quickstart.md)

## Implementation Phases

### Phase 1 - Foundation

- Add PMS token layer for colors, border, stripe, selected state, page background, type, radius, and shell heights.
- Add base layout classes for `.pms-page`, `.pms-page-surface`, `.pms-grid-wrap`, `.pms-table`, responsive form grids, and compact action surfaces.
- Restyle admin and owner shells to the shared PMS direction while preserving existing logic.
- Restyle the left menu through existing variables/classes and keep current rail/drawer behavior.

### Phase 2 - Shared Components

- Build `PmsShellTopbarComponent` only if extracting duplicated admin/owner topbar markup reduces drift.
- Build `PmsCommandRibbonComponent` for desktop grouped commands and mobile overflow behavior.
- Build `PmsSearchToolbarComponent` for compact search, filter chips, clear/search actions, and mobile stacking.
- Build `PmsDataGridComponent` or shared data-grid classes first, depending on how much table markup varies across pages.
- Build `PmsPagerComponent` or adapt the existing `AmenityPagerComponent` styling if reuse is cheaper and clearer.
- Build `PmsFormGridComponent` or form-grid classes for dense responsive forms.
- Build `PmsActionMenuComponent` for compact row actions on narrow screens.

### Phase 3 - Pilot Migration

- Migrate `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
- Keep existing `BookingOperationsService` calls, filters, sorting, pagination, quick view drawer, and route navigation.
- Convert local table/search/pager styling to shared PMS primitives where practical.
- Add responsive card behavior for mobile rows using visible labels from existing `data-label` attributes.

### Phase 4 - Module Migration

Migrate screens by workflow group after the pilot:

1. Front office, including walk-in booking and related booking lists.
2. Billing and payments list pages.
3. Masters list pages.
4. Housekeeping and reports.
5. Detail/edit forms and remaining admin/owner settings pages.

Each migration should remove duplicate local table, toolbar, pager, and form styles when shared primitives cover the behavior.

### Phase 5 - Verification

Verify at these viewport sizes:

- 1440x900
- 1280x800
- 1024x768
- 768x1024
- 390x844
- 360x740

Check for no overlapping text, no clipped buttons, intentional table scroll or mobile cards, reachable header actions, drawer behavior, visible keyboard focus, and readable forms.

## Post-Design Constitution Check

- PASS. The design remains frontend-only for foundation/pilot work.
- PASS. No API, persistence, authorization, booking, payment, inventory, or availability logic changes are introduced.
- PASS. Accessibility and viewport checks are explicit acceptance gates.
- PASS. Rollout is incremental, with shared primitives introduced before broad module migration.
