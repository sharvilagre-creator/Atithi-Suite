# Theme Master Full Coverage Implementation Requirements

## Goal

Expand Theme Master from a small set of admin shell colors into a full application theming system that can style the common controls, menu screens, dashboards, workflows, and domain-specific statuses without changing the existing Default theme behavior.

The Default theme must remain visually identical unless the user explicitly edits or switches themes. Creating a new active theme must not automatically make it current.

## Current State

Theme Master currently persists rows in `Themes`, `ThemeSettings`, `ThemeVisualAssets`, and `CurrentThemeSelections`.

The backend setting catalog is in `src/AtithiSuite.Application/Services/ThemeMasterService.cs`. It currently exposes 32 settings:

- Site background color/image, logo, favicon, browser title.
- Header, menu, submenu background/font settings.
- Dashboard tile backgrounds.
- Form header/label/control font, control background, control border.
- Grid header/footer/row/alternate-row colors.

The frontend applies current theme CSS variables in `frontend/src/app/core/services/theme-master.service.ts`.

Current CSS variable coverage is partial. `frontend/src/styles.css` defines many useful defaults, but `BuildCssVariables` only returns a subset. Several important variables exist in CSS but are not controlled by Theme Master yet:

- `--atithi-screen-background-color`
- `--atithi-panel-background-color`
- `--atithi-grid-header-alt-background-color`
- `--atithi-grid-header-font-color`
- `--atithi-grid-border-color`
- `--atithi-grid-row-hover-background-color`
- `--atithi-primary-action-color`
- `--atithi-primary-action-dark-color`
- `--atithi-gold`
- `--atithi-gold-dark`

Many feature screens still use hard-coded colors inside component styles. These screens will not fully react to Theme Master until those colors are replaced by semantic CSS variables.

## Menu Screen Inventory

Theme Master must cover all admin/owner left-menu screens, not only Theme Master itself.

### Masters / Setup

- Property Setup: Hotels / Properties, Hotel Settings, Buildings / Wings, Floors.
- Room Setup: Room Types, Bed Types, Room View Types, Rooms.
- Rate & Inventory: Meal Plans, Cancellation / No-show Policies, Rate Plans, Tax Profiles, Room Rate Calendar, Room Inventory Calendar.
- Guest & Customer: Customer Types, Guest Types, Guest Categories, Document Types, Corporate Customers.
- Source & Channels: Booking Sources, Travel Agents / OTA.
- Billing & Promotions: Payment Methods, Promo Codes / Discounts.

These mostly use the `room-setup-surface`, `amenity-*`, and shared grid/dialog classes. They are the first and safest rollout target.

### Settings

- Theme Master.

This screen needs the richest editor and preview because it becomes the source of truth for all tokens.

### Communication

- Dashboard, Templates, Reminders, In-app Notifications, Queue, Logs, Manual Send, Provider Settings, Rules.

These use a separate `communication-*` palette in `room-setup-shell.component.css` and page-level component styles. They need conversion to shared semantic variables.

### Dashboards / Reports

- Analytical Dashboard.
- Management, Front Desk, Revenue, Housekeeping, Maintenance dashboards.
- Report workbench pages for booking, arrival, departure, cancellation, no-show, occupancy, invoice/revenue, payment, tax, balance due, housekeeping task, and maintenance request reports.

These use dashboard-specific cards, KPI tiles, chart bars, report tables, filters, and export buttons. They need a dashboard/report token group instead of hard-coded `rd-*` colors.

### Front Office

- Availability Search, Booking Quote / Price Calculation, New Reservation, Walk-in Booking.
- Booking Planner, Booking List, Cancelled Bookings, No-show Bookings, No-show Pending.
- Check-in, Room Assignment, Room Move, In-house Guests, Departures & Checkout.

These screens have the widest control surface: date/time controls, large forms, drawers, action bars, booking status chips, payment status chips, calendar/rack views, month cells, modals, and tables.

### Billing & Payments

- Payment Collection, Guest Folio, Post Extra Charges, Charge Type Master.
- Folio Statement, Invoices, Folio Adjustments, Payment History, Refund Due.

Several pages redefine old navy/grid values locally. Those overrides should be replaced by shared billing/table tokens.

### Housekeeping & Maintenance

- Housekeeping Dashboard, Room Cleaning Tasks, Room Status Board.
- Maintenance Requests, Out of Service, Room Status History.

These need status token coverage for clean, dirty, inspected, blocked, out of service, maintenance, urgent, assigned, started, completed, reopened, and cancelled states.

## Required Theme Token Groups

Use semantic tokens rather than screen-specific colors wherever possible. The exact setting names can follow the current dotted setting-key pattern.

### 1. Application Frame

Required settings:

- `app.screen.background.color`
- `app.panel.background.color`
- `app.panel.border.color`
- `app.panel.shadow.color`
- `app.text.color`
- `app.mutedText.color`
- `app.link.color`
- `app.focusRing.color`
- `app.divider.color`

Frontend variables:

- `--atithi-screen-background-color`
- `--atithi-panel-background-color`
- `--atithi-panel-border-color`
- `--atithi-panel-shadow-color`
- `--atithi-text-color`
- `--atithi-muted-text-color`
- `--atithi-link-color`
- `--atithi-focus-ring-color`
- `--atithi-divider-color`

### 2. Header and Top Bar

Required settings:

- Header background, top gradient start/end, text color, border/accent color.
- User chip text/icon color.
- Logout/settings hover background.
- Compact brand text/icon colors.

Keep current `header.background.color` and `header.font`, but add:

- `header.background.start.color`
- `header.background.end.color`
- `header.border.color`
- `header.action.hover.background.color`
- `header.action.text.color`

### 3. Left Menu and Navigation

Required settings:

- Left menu root background.
- Left menu nested background.
- Left menu rail background.
- Menu text, hover text, active text.
- Menu hover background and active background.
- Menu accent/active indicator.
- Menu border color.
- Badge background/text.
- Tab bar background, active tab background/text, tab border, tab top accent.

Frontend variables:

- `--atithi-sidebar-background-color`
- `--atithi-sidebar-rail-background-color`
- `--atithi-sidebar-nested-background-color`
- `--atithi-sidebar-text-color`
- `--atithi-sidebar-hover-background-color`
- `--atithi-sidebar-hover-text-color`
- `--atithi-sidebar-active-background-color`
- `--atithi-sidebar-active-text-color`
- `--atithi-sidebar-accent-color`
- `--atithi-sidebar-border-color`
- `--atithi-tab-background-color`
- `--atithi-tab-active-background-color`
- `--atithi-tab-text-color`
- `--atithi-tab-active-text-color`
- `--atithi-tab-border-color`
- `--atithi-tab-accent-color`

### 4. Typography

Keep current font groups, then add coverage for:

- Page title font.
- Section title font.
- Body/content font.
- Toolbar label font.
- Table cell font.
- Button font.
- Badge/chip font.

Required settings:

- `page.title.font`
- `section.title.font`
- `body.font`
- `toolbar.label.font`
- `grid.cell.font`
- `button.font`
- `badge.font`

### 5. Form Controls

Current form settings need expansion to support states.

Required settings:

- `form.control.background.color`
- `form.control.text.color`
- `form.control.placeholder.color`
- `form.control.border.color`
- `form.control.focus.border.color`
- `form.control.focus.ring.color`
- `form.control.disabled.background.color`
- `form.control.disabled.text.color`
- `form.control.invalid.border.color`
- `form.control.invalid.background.color`
- `form.control.invalid.text.color`
- `form.required.color`
- `checkbox.accent.color`

Controls covered:

- Input, select, textarea, date, time, number, search, file input, readonly input, disabled select, checkbox, radio, switch/toggle.

### 6. Buttons and Actions

Required settings:

- `button.primary.background.color`
- `button.primary.text.color`
- `button.primary.border.color`
- `button.primary.hover.background.color`
- `button.secondary.background.color`
- `button.secondary.text.color`
- `button.secondary.border.color`
- `button.ghost.background.color`
- `button.ghost.text.color`
- `button.danger.background.color`
- `button.danger.text.color`
- `button.link.text.color`
- `button.disabled.background.color`
- `button.disabled.text.color`
- `button.bottomAccent.color`

Controls covered:

- Primary, secondary, cancel, ghost, danger, link action, row action, icon button, disabled button, export/print/download buttons.

### 7. Tables and Grids

Current grid settings need state and border expansion.

Required settings:

- `grid.header.background.color`
- `grid.headerAlternate.background.color`
- `grid.header.text.color`
- `grid.footer.background.color`
- `grid.footer.text.color`
- `grid.row.background.color`
- `grid.rowAlternate.background.color`
- `grid.rowHover.background.color`
- `grid.rowSelected.background.color`
- `grid.cell.text.color`
- `grid.border.color`
- `grid.sortIcon.color`
- `grid.action.text.color`
- `grid.action.danger.text.color`

Controls covered:

- Amenity grids, report tables, mini tables, invoice tables, responsive stacked mobile tables, sticky headers, sort buttons, row action links.

### 8. Cards, Panels, Drawers, and Modals

Required settings:

- `card.background.color`
- `card.border.color`
- `card.text.color`
- `card.mutedText.color`
- `card.header.background.color`
- `card.header.text.color`
- `modal.backdrop.color`
- `modal.background.color`
- `modal.border.color`
- `modal.header.background.color`
- `modal.header.text.color`
- `modal.footer.background.color`
- `drawer.background.color`
- `drawer.header.background.color`
- `drawer.header.text.color`
- `actionBar.background.color`
- `actionBar.border.color`

Controls covered:

- Dialogs, edit modals, confirmation dialogs, payment dialogs, receipt dialogs, registration card modal, invoice preview, side drawers, sticky action bars.

### 9. Alerts, Toasts, Empty, Loading

Required settings:

- `alert.info.background.color`
- `alert.info.text.color`
- `alert.info.border.color`
- `alert.success.background.color`
- `alert.success.text.color`
- `alert.success.border.color`
- `alert.warning.background.color`
- `alert.warning.text.color`
- `alert.warning.border.color`
- `alert.error.background.color`
- `alert.error.text.color`
- `alert.error.border.color`
- `toast.background.color`
- `toast.text.color`
- `toast.border.color`
- `emptyState.background.color`
- `emptyState.text.color`
- `loading.spinner.color`
- `skeleton.background.color`

### 10. Status Badges and Domain States

Required settings should be grouped by reusable semantic status first:

- `status.active.*`
- `status.inactive.*`
- `status.success.*`
- `status.warning.*`
- `status.danger.*`
- `status.info.*`
- `status.neutral.*`

Each status should expose background, text, and border.

Domain-specific mappings should consume those or define extra tokens:

- Booking: confirmed, tentative, checked-in, checked-out, cancelled, no-show.
- Payment: paid, partial, pending, refunded, failed.
- Housekeeping: clean, dirty, inspected, cleaning, maintenance.
- Room occupancy: available, occupied, blocked, out-of-service.
- Maintenance request: open, assigned, in-progress, completed, reopened, cancelled, urgent.
- Notification delivery: queued, sent, failed, read, unread.

### 11. Dashboards, Reports, and Charts

Required settings:

- `dashboard.kpi.background.color`
- `dashboard.kpi.border.color`
- `dashboard.kpi.text.color`
- `dashboard.kpi.mutedText.color`
- `dashboard.kpi.accent.color`
- `dashboard.chart.primary.color`
- `dashboard.chart.secondary.color`
- `dashboard.chart.success.color`
- `dashboard.chart.warning.color`
- `dashboard.chart.danger.color`
- `dashboard.chart.track.color`
- `report.toolbar.background.color`
- `report.table.header.background.color`

Controls covered:

- KPI cards, chart bars, dashboard panels, report filters, report export actions, report tables.

### 12. Booking Planner and Calendars

Required settings:

- `planner.toolbar.background.color`
- `planner.calendar.header.background.color`
- `planner.calendar.cell.background.color`
- `planner.calendar.cellMuted.background.color`
- `planner.calendar.cellToday.border.color`
- `planner.booking.confirmed.color`
- `planner.booking.tentative.color`
- `planner.booking.checkedIn.color`
- `planner.booking.cancelled.color`
- `planner.block.maintenance.color`
- `planner.block.outOfService.color`
- `planner.room.available.color`
- `planner.room.occupied.color`
- `planner.room.dirty.color`
- `planner.room.clean.color`

Controls covered:

- Today/day/week/month/list views, rack rows, booking bars, room rows, month cells, legend pills, side drawers.

### 13. Assets

Keep existing asset settings, then consider these additional optional asset slots:

- `brand.logo.compact`
- `brand.logo.login`
- `brand.logo.print`
- `site.background.image`
- `login.background.image`
- `app.favicon`

Dashboard tile background image/color support can remain as-is, but the Theme Master UI should make it clear that each tile supports either color or image.

## Backend Requirements

1. Expand `ThemeSettingDefinition` with the new semantic settings.
2. Keep all existing setting keys valid for backward compatibility.
3. Map old keys to new variables where possible.
4. Update `BuildCssVariables` so every setting produces a CSS variable used by the frontend.
5. Add defaults matching the current hard-coded UI colors to preserve the Default theme.
6. Add validation for contrast-sensitive settings:
   - Header background vs header text.
   - Button background vs button text.
   - Grid header background vs header text.
   - Alert/status background vs text.
7. Return validation warnings separately from blocking errors if a theme is usable but low contrast.
8. Add a settings version or schema version to help future migrations.
9. Add a migration/backfill path for existing custom themes so missing settings receive defaults.
10. Preserve current-theme protections:
    - Current theme cannot be deleted.
    - Current theme cannot be deactivated.
    - Creating a theme must not select it automatically.

## Frontend Requirements

1. Update `ThemeMasterService.applyTheme` to apply the full CSS variable map and remove stale variables when a theme does not provide optional assets.
2. Refactor shared admin styles in `frontend/src/styles.css` to use semantic variables consistently.
3. Replace hard-coded colors in high-traffic component styles with variables.
4. Consolidate repeated local palette definitions in billing, communication, reports, and front-office components.
5. Keep default fallbacks in CSS equal to the current UI values.
6. Update Theme Master dialog layout:
   - Use tabs/sections instead of one long scroll.
   - Add search within settings.
   - Add grouped color swatches.
   - Add live preview covering header, left menu, tabs, form, table, modal, alert, status chips, dashboard card, and planner/calendar cell.
   - Show contrast warnings inline.
7. Update Theme Preview to render representative controls, not only a simple card/table.
8. Add a duplicate/copy theme action so users can safely start from Default or an existing theme.
9. Change Create Theme UI behavior so save does not automatically set current.
10. Add explicit Set Current confirmation and refresh current theme only after that action.

## Rollout Order

### Phase 1: Token Foundation

- Add full setting definitions and defaults.
- Add full CSS variable output.
- Update Theme Master dialog grouping and preview.
- Stop auto-selecting newly created active themes.
- Tests: backend setting count/defaults, create theme, current theme unchanged, CSS variables applied.

### Phase 2: Shared Admin Controls

- Convert `styles.css`, left menu SCSS, room/property/amenity shells, tabs, toolbar, grids, pager, modal, toast, empty/loading states.
- This covers most Masters / Setup screens quickly.

### Phase 3: Operational Screens

- Convert front-office forms, booking planner, availability search, new reservation, walk-in, booking list/details, check-in/checkout, billing/payment pages.
- Add status/domain token mapping.

### Phase 4: Dashboards, Reports, Communication

- Convert `rd-*`, `communication-*`, KPI, chart, report table, notification card, and provider settings styles.

### Phase 5: Verification and Polish

- Visual smoke test all left-menu routes in Default theme and at least two custom themes.
- Run unit/API tests.
- Add screenshot regression coverage for representative routes.

## Acceptance Criteria

- Default theme appearance remains unchanged.
- New themes do not become current unless Set Current is clicked.
- At least these controls respond to Theme Master:
  - Header/topbar, left menu, nested menu, tabs.
  - Page background, panels, cards, dividers.
  - Inputs, selects, textareas, checkboxes, file inputs.
  - Buttons: primary, secondary, cancel, ghost, danger, link, row action.
  - Tables/grids: header, body, alternate row, hover, selected, footer, pager.
  - Modals, drawers, sticky action bars.
  - Alerts, toasts, empty states, loading spinners.
  - Status chips and badges.
  - Dashboard KPI cards and chart bars.
  - Booking planner calendar/rack status colors.
- Theme Preview shows enough UI to validate readability before setting a theme current.
- All theme colors have stable defaults and safe fallbacks.
- Low-contrast choices are warned before save.
- Existing custom themes still load after new settings are introduced.

## Representative Test Matrix

Use these routes to validate broad coverage:

- `/admin/property/theme-master/themes`
- `/admin/property/hotels`
- `/admin/property/rooms/rooms`
- `/admin/property/rate-inventory/room-rate-calendar`
- `/admin/property/guest-customer/corporate-customers`
- `/admin/property/source-channels/booking-sources`
- `/admin/property/communication/templates`
- `/admin/dashboards/management`
- `/admin/reports/booking-report`
- `/admin/availability-search`
- `/admin/front-office/bookings/planner`
- `/admin/front-office/walk-in`
- `/admin/front-office/bookings`
- `/admin/front-office/departures`
- `/admin/billing/payments`
- `/admin/billing/folios`
- `/admin/billing/invoices`
- `/admin/housekeeping-maintenance/room-status-board`
- `/admin/housekeeping-maintenance/maintenance-requests`

Each route should be checked in:

- Default theme.
- A light custom theme.
- A darker header/sidebar custom theme.
- Narrow viewport around 390px wide.
- Desktop viewport around 1366px wide.
