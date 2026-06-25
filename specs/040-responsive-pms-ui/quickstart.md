# Quickstart: Responsive PMS UI Foundation

## Prerequisites

- Node/npm versions compatible with `frontend/package.json`.
- Angular dependencies installed in `frontend/`.
- Access to the static visual reference at `C:\Data\Hotel_ShivSai\audit design\new ui.html` for comparison.

## Setup

```powershell
cd frontend
npm install
```

## Recommended Implementation Order

1. Add PMS tokens and base classes in `frontend/src/styles.css` or importable files under `frontend/src/app/shared/pms-ui/styles/`.
2. Align admin and owner shell styles while preserving the existing layout component logic, including a centered shell toast lane beneath the PMS top header.
3. Restyle `LeftMenuComponent` through existing variables/classes and keep its current drawer/rail behavior.
4. Add shared PMS primitives or components needed by the booking list pilot.
5. Migrate `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
6. Run build/tests and complete viewport verification.

## Validation Commands

```powershell
cd frontend
npm run build
npm test -- --watch=false
```

If the Angular test runner in the local environment does not support `--watch=false`, run the repository's existing frontend test command and record the limitation in the implementation notes.

## Manual Viewport Matrix

Verify admin and owner shells plus the booking list pilot at:

| Viewport | Expected Result |
| --- | --- |
| 1440x900 | Full desktop shell, dense ribbon/grid, no page-level horizontal overflow. |
| 1280x800 | Full desktop behavior remains compact and scannable. |
| 1024x768 | Compact desktop, left rail can collapse, command ribbon/table overflow is contained. |
| 768x1024 | Tablet drawer navigation, compressed actions, grid overflow contained. |
| 390x844 | Mobile topbar, readable booking cards, reachable row actions and pager controls. |
| 360x740 | Small mobile single-column controls, no clipped buttons or overlapping text. |

## Booking List Pilot Checklist

- Search still calls the existing filter behavior.
- Date, hotel, status, source, type, and quick filters still work.
- Sort buttons still update the existing query and reload data.
- Pagination still updates `pageNumber` and `pageSize`.
- Row selection still opens the quick view drawer.
- View, audit, edit, cancel, and no-show entry points still navigate as before.
- Empty, loading, and error states remain visible.
- Screen-level validation, warning, success, and error feedback appears in the shell toast lane instead of expanding the page body.
- Mobile rows show labels and primary booking identifiers first.
- Keyboard focus is visible on filters, sort buttons, row actions, pager controls, drawer close, and account/menu controls.

## Accessibility Checks

- Icon-only buttons have `aria-label` and `title`.
- Tables have meaningful headers.
- Mobile row cards expose visible labels.
- Selected rows expose selected state where rows are interactive.
- Drawers and menus close on Escape where existing behavior supports it.
- Focus is not hidden behind sticky headers, drawers, or overflow containers.
- Shell toasts have accessible dismiss controls, remain readable at the target viewport sizes, and do not cover essential header actions.

## Rollback Guidance

Rollback should be limited to frontend UI files:

- Revert PMS token/style additions.
- Revert admin/owner shell style/template changes.
- Revert shared PMS component additions if unused.
- Revert the booking list template/style migration.

No database rollback, OpenAPI rollback, permission rollback, or backend service rollback should be required for the planned foundation and pilot.

## Implementation Notes

- Implemented the MVP slice with PMS tokens/classes in `frontend/src/styles.css`, shell class wiring for admin/owner layouts, left-menu PMS token restyling, and booking list pilot migration.
- Screen-level PMS feedback should use the centered shell toast lane with severity-coded styling instead of page-stretching inline banners.
- Kept the first pager step on the existing `AmenityPagerComponent`, styled through PMS classes, instead of introducing `PmsPagerComponent` immediately.
- Kept admin/owner topbars in their existing layout components and aligned them with shared PMS classes; extraction to a shared topbar component is deferred until more shell behavior is shared.
- `npm run build` passes. The build still reports existing initial bundle and component style budget warnings for unrelated large chunks.
- Focused specs pass for admin layout, owner layout, booking list, and amenity pager.
- Full `npm test -- --watch=false` still reports unrelated existing failures in booking planner, communication routes, reports dashboard, and hotel wizard specs.
- Visual regression screenshots are deferred; the first pilot uses manual viewport verification plus focused component tests.
