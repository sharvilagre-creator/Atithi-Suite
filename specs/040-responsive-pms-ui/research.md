# Research: Responsive PMS UI Foundation

## Decision 1: Treat The Static HTML As A Visual Reference

**Decision**: Use `C:\Data\Hotel_ShivSai\audit design\new ui.html` for visual language only: compact Arial-like typography, white topbar, dark tab strip, blue active states, dense command ribbon, strict grid borders, alternating rows, selected row highlight, compact search, compact pager, and low-radius controls.

**Rationale**: The mockup is static HTML with `min-width: 1024px`, `min-width: 980px` on the table, fixed search/ribbon/pager dimensions, and one breakpoint at `max-width: 1100px`. Copying it would create a desktop-only shell.

**Rejected Alternative**: Port the static HTML directly into Angular. Rejected because it would bypass existing auth/navigation/filter logic and fail tablet/mobile requirements.

## Decision 2: Add PMS Tokens Beside Existing Theme Variables

**Decision**: Add PMS-specific CSS tokens, then map existing Atithi list/sidebar variables to or from those tokens where safe.

**Rationale**: `frontend/src/styles.css` already contains extensive `--atithi-*` theme and table variables. A parallel PMS token layer allows incremental migration and reduces the risk of breaking current pages.

**Rejected Alternative**: Replace existing theme variables globally in one change. Rejected because the stylesheet is broad and many current screens still depend on existing variable names.

## Decision 3: Reuse Existing Left Menu Behavior

**Decision**: Keep `LeftMenuComponent` as the behavioral foundation for desktop rail, expanded mode, tablet/mobile drawer, backdrop, open/close events, viewport tracking, roving focus, and Escape handling.

**Rationale**: The component already supports the needed responsive navigation behavior. The UI migration only needs visual alignment and shell coordination.

**Rejected Alternative**: Build a new menu component for the PMS shell. Rejected because it would duplicate permission filtering, active route tracking, drawer behavior, and keyboard logic.

## Decision 4: Extract Shared PMS Primitives Before Broad Migration

**Decision**: Create shared PMS components and/or global primitives for shell topbar, command ribbon, search toolbar, data grid, pager, page surface, form grid, and action menu.

**Rationale**: Current feature pages contain local table and layout styling. Shared primitives are required to avoid inconsistent responsive behavior and duplicate CSS during module migration.

**Rejected Alternative**: Restyle each page independently. Rejected because list pages and forms would drift quickly across front office, billing, masters, housekeeping, reports, and settings.

## Decision 5: Use Booking List As The Pilot

**Decision**: Migrate `frontend/src/app/features/booking-operations/booking-list-page.component.ts` first.

**Rationale**: It already exercises filters, summary counters, search, sorting, paging through `AmenityPagerComponent`, dense table columns, row selection, route actions, and quick view drawer behavior. It also already has `data-label` attributes that can support mobile row-card rendering.

**Rejected Alternative**: Start with a simple master page. Rejected because a simple list would not prove enough of the PMS shell/grid/pager/action behavior.

## Decision 6: Prefer CSS Primitives First, Components Where Behavior Is Shared

**Decision**: Use CSS primitives for simple visual patterns and Angular components where there is shared behavior or repeated inputs/outputs.

**Rationale**: Tables often have page-specific columns and actions, so a full data-grid component may be premature for every screen. A class-based `.pms-table` and `.pms-grid-wrap` can migrate pages faster, while pager, ribbon, and action menu behavior may benefit from components.

**Rejected Alternative**: Build a large all-purpose data grid immediately. Rejected because it risks blocking the pilot on a generic abstraction before the real page needs are fully known.

## Decision 7: Responsive Breakpoints

**Decision**: Use these consistent breakpoints:

| Viewport | Behavior |
| --- | --- |
| `>= 1280px` | Full desktop shell, left rail/sidebar, full ribbon, dense grid. |
| `1024px - 1279px` | Compact desktop, collapsed left rail where appropriate, horizontally scrollable ribbon. |
| `768px - 1023px` | Tablet, left menu drawer, compressed topbar actions, adaptive grids. |
| `481px - 767px` | Mobile, icon-first topbar, grouped actions, row-card grids where useful. |
| `<= 480px` | Small mobile, single-column forms, full-width search/actions, simplified pager. |

**Rationale**: These match the requested design direction and align with the existing left menu tablet/mobile cutoff at 1024px and 768px.

## Decision 8: No API Or Database Contract Change For Foundation

**Decision**: Keep the first implementation slice frontend-only.

**Rationale**: The request is a UI migration. Existing booking list data, filters, route actions, permissions, and services should remain stable.

**Rejected Alternative**: Add persisted UI preferences or backend layout metadata now. Rejected because it expands scope and would require API/OpenAPI, authorization, and persistence planning.

## Decision 9: Isolate Broad PMS CSS From Public Startup Styling

**Decision**: Keep `frontend/src/styles.css` as the compatibility and token entry point, but move broad PMS-only shell/list styling into a PMS shell-loaded asset and keep page-specific styles with the owning routed component.

**Rationale**: The PMS rollout touched large operational pages and could otherwise make global CSS and component style budgets noisy. Loading `/assets/hotelerp/css/pms-shell-global.css` from the admin/owner shell and splitting oversized page styles keeps the production build warning-free while preserving the current UI behavior.

**Rejected Alternative**: Raise the component style warning budget around the oversized pages without reducing global CSS scope. Rejected because it would hide real style growth and keep unrelated public/customer screens paying for PMS-only CSS.
