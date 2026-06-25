# Data Model: Responsive PMS UI Foundation

This feature has no persistent database model. The model below defines frontend UI primitives, component contracts, and responsive state used by the Angular PMS interface.

## PMS Design Tokens

Represents the shared visual language used by shell, grids, forms, and controls.

| Token | Purpose |
| --- | --- |
| `--pms-header-blue` | Active tab, primary shell accent, and selected command color. |
| `--pms-header-dark` | Dark tab strip or dark shell accent. |
| `--pms-selected-blue` | Selected data-grid row color. |
| `--pms-border` | General shell/control border. |
| `--pms-grid-border` | Table and dense grid border. |
| `--pms-grid-stripe` | Alternating row background. |
| `--pms-surface` | White surface background. |
| `--pms-page-bg` | Light gray PMS application background. |
| `--pms-text` | Primary text. |
| `--pms-muted` | Secondary text. |
| `--pms-radius-sm` | Low-radius controls, normally 2px to 4px. |
| `--pms-topbar-height` | Compact topbar height. |
| `--pms-tabbar-height` | Dark tab strip height. |
| `--pms-ribbon-height` | Desktop ribbon height. |

## Breakpoint Profile

Defines layout behavior for shell and shared primitives.

```ts
type PmsViewport = 'small-mobile' | 'mobile' | 'tablet' | 'compact-desktop' | 'desktop';

interface PmsBreakpointProfile {
  viewport: PmsViewport;
  minWidth: number;
  maxWidth?: number;
  navigationMode: 'sidebar' | 'rail' | 'drawer';
  ribbonMode: 'full' | 'scroll' | 'collapsed';
  gridMode: 'table' | 'scroll-table' | 'cards';
  formColumns: 1 | 2 | 3 | 4;
}
```

## PMS Shell

Shared shell state for admin and owner layouts.

```ts
interface PmsShellState {
  portal: 'admin' | 'owner';
  navOpen: boolean;
  navExpanded: boolean;
  navRailHidden: boolean;
  filterDrawerOpen: boolean;
  accountMenuOpen: boolean;
  viewport: PmsViewport;
}
```

Rules:

- Existing auth, menu permissions, route navigation, notification, and filter drawer behavior remain the source of truth.
- Shell state must not contain business rules or backend authorization decisions.
- Owner/admin differences should be inputs or configuration, not duplicated markup where extraction is practical.

## Command Ribbon

Used for dense page or workflow command groups.

```ts
interface PmsCommandGroup {
  id: string;
  label: string;
  commands: PmsCommand[];
}

interface PmsCommand {
  id: string;
  label: string;
  icon?: string;
  title?: string;
  disabled?: boolean;
  primary?: boolean;
}
```

Rules:

- Desktop shows grouped compact icon/label commands.
- Tablet allows horizontal ribbon overflow.
- Mobile exposes primary action directly and secondary commands through an accessible overflow menu or drawer.

## Search Toolbar

Used by list pages for search, filters, chips, and clear/search actions.

```ts
interface PmsSearchToolbarState {
  query: string;
  placeholder: string;
  filterChips: PmsFilterChip[];
  busy?: boolean;
}

interface PmsFilterChip {
  id: string;
  label: string;
  valueLabel: string;
  removable: boolean;
}
```

Rules:

- Desktop uses compact inline controls.
- Mobile search becomes full width and filters move to drawer/overflow where needed.
- Clear buttons require accessible names.

## Data Grid

Shared model for operational tables and mobile row-card behavior.

```ts
interface PmsDataGridColumn {
  id: string;
  label: string;
  sortable?: boolean;
  priority: 'primary' | 'secondary' | 'detail' | 'action';
  align?: 'start' | 'end' | 'center';
  width?: string;
}

interface PmsDataGridState {
  selectedRowId?: string | number;
  sortColumn?: string;
  sortDirection?: 'asc' | 'desc';
  loading?: boolean;
  emptyMessage?: string;
}
```

Rules:

- Desktop/tablet table cells use strict borders, alternating rows, sticky header, and ellipsis where appropriate.
- Mobile row cards show primary identifiers first and include visible field labels.
- Interactive selected rows should expose `aria-selected` where a row is selectable.
- Wide tables must scroll inside `.pms-grid-wrap`, not force page-level overflow.

## Pager

Shared pagination state.

```ts
interface PmsPagerState {
  pageIndex: number;
  pageSize: number;
  totalRecords: number;
  pageSizeOptions: number[];
}
```

Rules:

- Desktop shows range summary, page-size selector, first/previous/next/last, and optional direct page input.
- Mobile keeps previous/next obvious and can hide non-critical range detail when space is tight.
- Buttons must have accessible names and disabled state.

## Form Grid

Shared responsive form layout model.

```ts
interface PmsFormGridConfig {
  density: 'compact' | 'comfortable';
  desktopColumns: 2 | 3 | 4;
  tabletColumns: 1 | 2;
  mobileColumns: 1;
}
```

Rules:

- Labels remain associated with controls.
- Mobile labels appear above controls.
- Buttons become full width only when the action group needs it for touch usability.

## Action Menu

Shared row/page action overflow behavior.

```ts
interface PmsActionMenuItem {
  id: string;
  label: string;
  icon?: string;
  disabled?: boolean;
  destructive?: boolean;
}
```

Rules:

- Icon-only triggers require `aria-label` and `title`.
- Menus close on Escape and outside click where appropriate.
- Row actions should remain reachable on mobile without overcrowding the row.

## Booking List Pilot Mapping

Existing booking list state remains unchanged:

- `BookingOperationsListQuery`
- `BookingOperationsListRow`
- `BookingOperationsPagedResponse`
- Existing route actions for view, audit, edit, cancel/no-show entry points
- Existing lookup loading for booking sources and customer types

The pilot maps current markup to PMS primitives:

- Page wrapper: `.ops-page` becomes or composes `.pms-page`.
- Filter/search area: current filters adopt `.pms-search-toolbar` and form-grid primitives.
- Table wrapper: current `.table-wrap` adopts `.pms-grid-wrap`.
- Table: current table adopts `.pms-table` and mobile card rules using existing `data-label` attributes.
- Pager: current `AmenityPagerComponent` is restyled or replaced after parity is confirmed.
