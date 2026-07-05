# Contract: Responsive PMS UI Foundation

This feature is frontend-only for the responsive shell foundation and migrated PMS workflow screens. It does not introduce backend API endpoints, request/response DTOs, database tables, permissions, or OpenAPI schemas.

## No API Change Contract

- Existing booking list and migrated-screen service calls remain unchanged.
- Existing route navigation remains unchanged.
- Existing auth and permission guards remain unchanged.
- Existing notification and filter drawer integrations remain unchanged.
- Any future API change must be specified in a separate contract with OpenAPI schemas, authorization, and error responses.

## CSS Primitive Contract

Shared PMS classes should be stable enough for feature pages to adopt incrementally.

PMS-only global classes may live in a shell-loaded stylesheet such as `/assets/hotelerp/css/pms-shell-global.css` when they are broad enough to be shared across admin/owner PMS screens but should not inflate public/customer startup styling. Page-specific styles should remain with the owning routed component and may be split into multiple external style files to stay under Angular component style budgets.

| Class | Responsibility |
| --- | --- |
| `.pms-page` | Page background, typography, min-width safety, scroll containment. |
| `.pms-shell-tab-strip` | Shell-level module/context tab row for routed PMS workflows. |
| `.pms-page-surface` | White operational surface without marketing-card styling. |
| `.pms-command-ribbon` | Dense grouped command area and responsive overflow behavior. |
| `.pms-toast-stack` | Centered shell-level validation, warning, success, and error feedback lane. |
| `.pms-screen-loader` | Shared centered loading treatment for active routed screens and large async sections. |
| `.pms-search-toolbar` | Search, filter chips, and clear/search action layout. |
| `.pms-grid-wrap` | Intentional table overflow container. |
| `.pms-table` | Dense bordered table, sticky header, alternating rows, selected state. |
| `.pms-pager` | Compact pagination layout. |
| `.pms-form-grid` | Responsive dense form columns. |
| `.pms-action-menu` | Compact overflow action menu surface. |

## Component Contract

Components may be introduced when behavior is shared enough to justify them.

### PmsCommandRibbonComponent

The generic ribbon component remains optional until repeated command APIs converge. Current screen-specific child ribbons, such as Booking Planner, New Reservation, and Walk-in Booking ribbons, must still follow the same accessibility, collapse, tooltip, and parent-action preservation expectations.

Inputs:

- `groups: PmsCommandGroup[]`
- `ariaLabel: string`
- `collapsed?: boolean`

Outputs:

- `commandSelected: PmsCommand`

Behavior:

- Supports collapsed and expanded states without losing command accessible names.
- Commands may display small badge counts for contextual filter or attention states.

### PmsToastStackComponent

Inputs:

- `items: PmsToastItem[]`
- `placement?: 'top-center'`

Outputs:

- `dismissed: string`

### PmsScreenLoaderComponent

Inputs:

- `message: string`
- `subtext?: string`
- `ariaLabel?: string`
- `mode?: 'overlay' | 'inline'`

Behavior:

- `overlay` mode is used for routed-screen transitions, initial page loads, booking-list-to-planner loading, planner workspace reloads, and other full-screen PMS waits.
- `inline` mode is used for major content sections such as lists, dashboards, forms, and settings panels that load independently within an already visible screen.
- The host screen or workspace using `overlay` mode must provide a stable positioned container so the loader centers within the screen currently in use.
- Circular one-off spinner loaders are not used for full-screen or major-section PMS waits; compact action busy indicators can remain for button, drawer, row, or export operations.

## Shell Hotel And Filter Context Contract

- The PMS topbar displays the current hotel name from the resolved shell hotel context.
- Shell-level filter triggers may display an active-count badge and changed accent color when filters are applied.
- Screens using hotel-scoped filters must resolve an invalid requested `hotelId` to a valid active/default hotel before the first data request, without requiring backend changes.

### PmsSearchToolbarComponent

Inputs:

- `query: string`
- `placeholder: string`
- `filterChips?: PmsFilterChip[]`
- `busy?: boolean`

Outputs:

- `queryChange: string`
- `search: string`
- `clear: void`
- `filterRemoved: string`

### PmsPagerComponent

Inputs:

- `pageIndex: number`
- `pageSize: number`
- `totalRecords: number`
- `pageSizeOptions: number[]`

Outputs:

- `page: { pageIndex: number; pageSize: number }`

### PmsActionMenuComponent

Inputs:

- `items: PmsActionMenuItem[]`
- `ariaLabel: string`

Outputs:

- `actionSelected: PmsActionMenuItem`

## Accessibility Contract

- Every interactive control has an accessible name.
- Icon-only buttons include `aria-label` and `title`.
- Menus and drawers expose expanded/open state where applicable.
- Keyboard focus is visible.
- Toast dismiss buttons have accessible names, and auto-dismiss behavior does not prevent keyboard users from reaching the message while it is visible.
- Screen loaders expose a status label through text or `ariaLabel` and do not trap focus.
- Data-grid selected rows expose selected state when rows are interactive.
- Mobile row-card labels are visible text, not only generated decoration.

## Responsive Contract

| Viewport | Required Behavior |
| --- | --- |
| `>= 1280px` | Full desktop shell, full ribbon, dense table grid. |
| `1024px - 1279px` | Compact desktop, contained ribbon/table overflow. |
| `768px - 1023px` | Drawer navigation, compressed actions, scroll-table grids. |
| `481px - 767px` | Icon-first topbar, primary action plus overflow, mobile row cards where useful. |
| `<= 480px` | Single-column controls/forms, simplified pager, no clipped actions. |

Across all breakpoints, shell toasts should remain centered beneath the top header, fit within the viewport, avoid covering critical header controls, and never cause page-content reflow.

Screen loaders should remain centered inside the active routed page, planner workspace, or large async section at every supported breakpoint. Overlay loaders should not cause routed content reflow; inline loaders should reserve enough height to avoid layout jumps while data is loading.

Migrated routed pages and lightweight wrapper routes must fill the available shell height so shell tab strips, ribbons, and page headers align without dead vertical gaps.

## Build Budget Contract

- Public/global `frontend/src/styles.css` should remain lean, with broad PMS-only CSS loaded by the PMS shell or kept with routed components where practical.
- Production builds should remain warning-free against the current PMS cleanup baseline: initial bundle warning threshold `560 kB` and `anyComponentStyle` warning threshold `16 kB`.
- Warning thresholds may align to the measured application baseline, but hard error budgets must continue to protect against larger regressions.
