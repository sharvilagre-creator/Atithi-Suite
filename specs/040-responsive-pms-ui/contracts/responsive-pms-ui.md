# Contract: Responsive PMS UI Foundation

This feature is frontend-only for the foundation and booking list pilot. It does not introduce backend API endpoints, request/response DTOs, database tables, permissions, or OpenAPI schemas.

## No API Change Contract

- Existing booking list service calls remain unchanged.
- Existing route navigation remains unchanged.
- Existing auth and permission guards remain unchanged.
- Existing notification and filter drawer integrations remain unchanged.
- Any future API change must be specified in a separate contract with OpenAPI schemas, authorization, and error responses.

## CSS Primitive Contract

Shared PMS classes should be stable enough for feature pages to adopt incrementally.

| Class | Responsibility |
| --- | --- |
| `.pms-page` | Page background, typography, min-width safety, scroll containment. |
| `.pms-page-surface` | White operational surface without marketing-card styling. |
| `.pms-command-ribbon` | Dense grouped command area and responsive overflow behavior. |
| `.pms-toast-stack` | Centered shell-level validation, warning, success, and error feedback lane. |
| `.pms-search-toolbar` | Search, filter chips, and clear/search action layout. |
| `.pms-grid-wrap` | Intentional table overflow container. |
| `.pms-table` | Dense bordered table, sticky header, alternating rows, selected state. |
| `.pms-pager` | Compact pagination layout. |
| `.pms-form-grid` | Responsive dense form columns. |
| `.pms-action-menu` | Compact overflow action menu surface. |

## Component Contract

Components may be introduced when behavior is shared enough to justify them.

### PmsCommandRibbonComponent

Inputs:

- `groups: PmsCommandGroup[]`
- `ariaLabel: string`
- `collapsed?: boolean`

Outputs:

- `commandSelected: PmsCommand`

### PmsToastStackComponent

Inputs:

- `items: PmsToastItem[]`
- `placement?: 'top-center'`

Outputs:

- `dismissed: string`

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
