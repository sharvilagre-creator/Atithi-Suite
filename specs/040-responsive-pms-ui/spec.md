# Feature Specification: Responsive PMS UI Foundation

**Feature Branch**: `040-responsive-pms-ui`  
**Created**: 2026-06-19  
**Status**: In Progress
**Input**: User description: "Implement the UI direction from `C:\Data\Hotel_ShivSai\audit design\new ui.html` throughout the PMS while making the application fully responsive across desktop, tablet, and mobile."

## User Scenarios & Testing

### User Story 1 - Shared Responsive PMS Shell (Priority: P1)

As hotel staff or owner users, I can use the admin and owner portal shells across desktop, tablet, and mobile without clipped navigation, unreachable header actions, or desktop-only minimum widths.

**Why this priority**: The shell wraps every PMS workflow. If the shell is not responsive and predictable, every feature page inherits usability problems.

**Independent Test**: Open admin and owner layouts at 1440x900, 1280x800, 1024x768, 768x1024, 390x844, and 360x740; verify the topbar, left menu, filter drawer, account actions, and routed content remain reachable.

**Acceptance Criteria**:

1. **Given** a desktop viewport at least 1280px wide, **When** a staff user opens the PMS, **Then** the shell shows a dense topbar, left rail/sidebar behavior, and routed content without page-level horizontal overflow except inside intentional data grids.
2. **Given** a tablet viewport from 768px to 1023px wide, **When** the user opens navigation or filters, **Then** the left menu and filter UI behave as drawers without hiding routed content permanently.
3. **Given** a mobile viewport at or below 767px wide, **When** the user uses header actions, **Then** primary actions remain icon-first and reachable through visible buttons or overflow menus.
4. **Given** validation, warning, success, or system-error feedback is triggered, **When** the shell shows a screen-level message, **Then** it appears in a centered toast lane beneath the PMS top header without pushing routed content downward or obscuring critical header actions.

---

### User Story 2 - Booking List Pilot Migration (Priority: P1)

As front office staff, I can scan, search, sort, page, select, and act on bookings in a dense PMS-style list that remains usable on desktop, tablet, and mobile.

**Why this priority**: The booking list exercises the core responsive patterns: filters, summary data, dense tables, row selection, actions, quick view drawer, and pagination.

**Independent Test**: Use `frontend/src/app/features/booking-operations/booking-list-page.component.ts` with real or mocked booking data; verify search, sorting, paging, row selection, quick view, and row actions across the target viewport matrix.

**Acceptance Criteria**:

1. **Given** a desktop viewport, **When** bookings load, **Then** the list uses strict grid borders, sticky headers, alternating rows, selected-row highlight, compact controls, and horizontal scrolling only inside the grid area when needed.
2. **Given** a tablet viewport, **When** bookings load with many columns, **Then** the table remains scannable through controlled horizontal scroll and no page-level overflow bugs.
3. **Given** a mobile viewport, **When** bookings load, **Then** each row is readable as a card-like responsive row with visible field labels and compact row actions.
4. **Given** existing booking list filters, sorting, pagination, quick view, and navigation actions, **When** the UI is migrated, **Then** route behavior, service calls, and permissions remain unchanged.

---

### User Story 3 - Shared PMS UI Primitives (Priority: P2)

As a frontend developer, I can migrate PMS screens using shared shell, ribbon, toolbar, grid, pager, page surface, form grid, screen loader, and action-menu primitives instead of duplicating per-page CSS.

**Why this priority**: A responsive system cannot scale if every feature page reimplements tables, pagers, filters, and form layout independently.

**Independent Test**: Build a pilot screen using shared PMS primitives and verify local component CSS contains only page-specific layout differences.

**Acceptance Criteria**:

1. **Given** PMS design tokens exist, **When** a shared component is styled, **Then** it uses token variables for color, borders, radius, spacing, and typography instead of hard-coded one-off values.
2. **Given** a list page needs search, filters, table rows, and pagination, **When** it adopts the PMS primitives, **Then** controls align with the same desktop, tablet, and mobile behavior as the booking list pilot.
3. **Given** an icon-only action is displayed, **When** a keyboard or screen-reader user reaches it, **Then** the action has an accessible name and visible focus state.
4. **Given** a feature page needs screen-level feedback, **When** it adopts the shared PMS primitives, **Then** validation, warning, success, and error states use the same shell-centered severity toast pattern instead of bespoke inline banners.
5. **Given** a feature page is waiting on a full-screen or large-section data load, **When** it adopts the shared PMS loader, **Then** the loader appears centered within the current screen or section instead of jumping between nested containers.
6. **Given** PMS-only global styling is required, **When** it is added after the foundation slice, **Then** it is isolated to PMS shell loading or route/component-scoped styles instead of growing public/customer global CSS.

---

### User Story 4 - Batch Migration Across PMS Workflows (Priority: P3)

As hotel staff, I can move between front office, billing, masters, housekeeping, reports, and settings pages without the UI changing visual systems or breaking responsive behavior.

**Why this priority**: The pilot proves the pattern, but the product value comes from consistent operational workflows across modules.

**Independent Test**: Migrate one list or form screen in each workflow group and verify they share the same tokens, grid behavior, pager behavior, and responsive form grids.

**Acceptance Criteria**:

1. **Given** each workflow group has at least one migrated list page, **When** a user scans tables in those pages, **Then** borders, row striping, selected states, search controls, and pagination feel consistent.
2. **Given** high-traffic forms are migrated, **When** the viewport narrows, **Then** form grids reduce from dense multi-column layouts to single-column mobile layouts without clipped labels or controls.
3. **Given** a page has many row actions, **When** the viewport is mobile-sized, **Then** row actions move into a compact accessible action menu.
4. **Given** a user moves between Front Office screens such as Bookings, Planner, Arrivals, Check-in, Room Assignment, In-house, Departures, and Walk-in, **When** each screen loads, **Then** the shared tab strip, ribbon collapse behavior, hotel context, and routed page height remain consistent with no dead space between shell chrome and page content.
5. **Given** a high-traffic PMS page has repeated command-ribbon markup, **When** the page is refactored, **Then** the ribbon can move into a screen-specific child component while preserving the parent workflow handlers and accessibility behavior until a generic ribbon component reaches parity.

### Edge Cases

- The static mockup uses `min-width: 1024px` and fixed table/search/ribbon dimensions; production CSS must not copy those desktop-only constraints.
- Very wide tables must scroll within the grid wrapper on desktop and tablet, not force the entire page wider than the viewport.
- Mobile row cards must keep labels visible and not rely on color alone for status meaning.
- Long guest names, hotel names, booking numbers, and translated labels must ellipsize, wrap, or stack without overlapping nearby controls.
- Existing theme master variables must continue to affect current screens while PMS tokens are introduced incrementally.
- The left menu already supports rail, expanded, drawer, backdrop, open/close events, and keyboard navigation; restyling must not regress these behaviors.
- Filter drawers, account menus, row action menus, and quick view drawers must remain keyboard accessible and close with Escape where applicable.
- Shell-centered toasts must not overlap the hamburger, filter trigger, or account actions at supported viewport sizes, and long feedback text must wrap within the toast width without causing page overflow.
- Screen-level validation or quote-policy feedback must not expand routed content vertically; field-level inline errors remain in the form where correction happens.
- Screen loaders must center within the active routed page, planner workspace, or major content section in use; they must not appear in different locations one after another during a single route transition.
- Full-screen and major-section loading states must use the shared PMS screen loader instead of one-off circular spinner loaders; compact action-level loaders may remain inside buttons, drawers, or row-level actions where they communicate a scoped operation.
- Screens that accept `hotelId` from route state or the shell filter drawer must validate that value against currently loaded hotels before the first data request; stale or invalid ids should fall back to the active/default hotel instead of loading an empty invalid context.
- Lightweight wrapper routes that only host a shared PMS page component must still fill the routed shell height so the tab strip, ribbon, and page header do not separate with a blank vertical gap.
- PMS-only global CSS must not inflate public/customer startup styling where it can be loaded by the PMS shell or kept with the owning component.
- Pages not yet migrated must keep working while global tokens and base CSS are added.

## Requirements

### Functional Requirements

- **FR-001**: System MUST introduce PMS design tokens for header colors, dark shell accent, selected state, grid borders, row stripe, page background, text, muted text, compact radius, topbar height, tabbar height, and ribbon height.
- **FR-002**: System MUST map or coexist with existing Atithi theme variables so theme master behavior is not broken.
- **FR-003**: System MUST update admin and owner shell styling to the same responsive visual system while preserving auth, route, permission, notification, account, filter drawer, and left-menu logic.
- **FR-004**: System MUST preserve existing `LeftMenuComponent` navigation behavior and only restyle or lightly adapt it unless a missing requirement is identified.
- **FR-005**: System MUST define shared PMS primitives for page surface, shell topbar, command ribbon, shell toast stack, search toolbar, data grid, pager, form grid, and action menu.
- **FR-006**: PMS list screens MUST use compact Arial-like typography, light gray page background, white surfaces, low-radius controls, strict grid borders, alternating rows, and selected-row highlight.
- **FR-007**: Desktop layouts at 1280px and wider MUST show the full operational shell, left rail/sidebar behavior, dense command surfaces, and dense data grids.
- **FR-008**: Compact desktop layouts from 1024px to 1279px MUST allow collapsed left rail by default where appropriate and horizontally scrollable command ribbons.
- **FR-009**: Tablet layouts from 768px to 1023px MUST use drawer navigation, compressed topbar actions, adaptive grid/form layouts, and controlled table overflow.
- **FR-010**: Mobile layouts from 481px to 767px MUST use icon-first topbar actions, collapsed grouped actions, and table-to-card behavior where wide tables are not useful.
- **FR-011**: Small mobile layouts at or below 480px MUST use single-column forms, full-width search/action controls where needed, and simplified pagination.
- **FR-012**: Data grids MUST support sticky headers on desktop/tablet, horizontal scroll for many columns, alternating rows, selected state, ellipsis for dense text, sortable headers where supported, and meaningful headers.
- **FR-013**: Wide mobile tables MUST transform to readable row cards using `data-label` or equivalent visible labels, with primary identifiers first and row actions in a compact action menu.
- **FR-014**: Pagers MUST support range summary, page size selector, first/previous/next/last controls, and mobile compression without hiding previous/next navigation.
- **FR-015**: Form grids MUST support dense two, three, or four-column desktop layouts, two-column tablet layouts, and single-column mobile layouts.
- **FR-016**: The booking list page MUST be migrated first as the pilot and MUST retain search, filters, sorting, paging, row selection, action buttons, summary data, quick view drawer, route behavior, and service integration.
- **FR-017**: Feature page styles SHOULD remove duplicate table, toolbar, pager, and form CSS as screens are migrated to shared PMS primitives, and oversized page-specific CSS SHOULD live in component-scoped style files or PMS-only shell-loaded assets instead of expanding public global styles.
- **FR-018**: Buttons MUST have accessible names, icon-only controls MUST have `aria-label` and `title`, and interactive selected rows MUST expose selected state where applicable.
- **FR-019**: Drawer navigation, action menus, filters, ribbons, and pagers MUST be usable by keyboard users with visible focus states.
- **FR-020**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses. This feature is expected to avoid API changes.
- **FR-021**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend. This feature is expected to avoid business-rule changes.
- **FR-022**: System MUST provide a centered PMS shell toast stack anchored beneath the top header for screen-level validation, warning, success, and system-error feedback.
- **FR-023**: Shell toasts MUST support severity-coded styling, auto-dismiss timers, manual dismiss actions, keyboard focus visibility, and enter/exit motion without moving routed page content.
- **FR-024**: Feature pages SHOULD use shell toasts for screen-level summaries while preserving inline field-level validation at the point of correction.
- **FR-025**: System MUST provide a shared `PmsScreenLoaderComponent` for full-screen, routed-screen, and major-section loading states.
- **FR-026**: Shared screen loaders MUST support an overlay mode that centers the loader within the current routed page or workspace and an inline mode that centers the loader within the current content section.
- **FR-027**: PMS screens SHOULD replace bespoke spinner loaders with the shared PMS screen loader for screen and large-section loads while keeping small action-level busy indicators scoped to their buttons, drawers, or row actions.
- **FR-028**: Migrated PMS command ribbons MUST support collapse/expand behavior while preserving accessible names and hover/focus tooltip discoverability when labels are hidden.
- **FR-029**: PMS shell topbars MUST display the current hotel context using the assigned/default hotel and update that display when the active hotel selection changes through shell-level filters.
- **FR-030**: PMS operational screens that accept `hotelId` through router query state or shell-filter context MUST validate that id against loaded hotel options before the first screen data request and fall back to the active/default hotel when the id is missing or invalid.
- **FR-031**: Wrapper routes and shared PMS page hosts MUST fill the available routed-shell height so shell tab strips, ribbons, and page headers stack without blank vertical gaps.
- **FR-032**: PMS-only global CSS MUST remain isolated from public/customer startup styling where practical, using shell-scoped lazy loading or route/component-scoped style files so production style and bundle budgets stay meaningful.
- **FR-033**: Large migrated PMS pages SHOULD extract repeated command ribbons and body sections into child components when that reduces file size and duplication without changing workflow behavior.

### Operational Requirements

- **OR-001**: Feature MUST state that no database migration is required unless a later implementation task adds persisted user UI preferences.
- **OR-002**: Feature MUST include rollback guidance: retain old routes and services, and revert the shared PMS CSS/components and migrated page templates if the visual migration must be backed out.
- **OR-003**: Feature MUST include Angular build/test validation and manual viewport verification at 1440x900, 1280x800, 1024x768, 768x1024, 390x844, and 360x740.
- **OR-004**: Feature MUST avoid changing production permissions, auth policies, booking service contracts, or API behavior during the UI migration.

### Key UI Entities

- **PMS Shell**: The shared admin/owner layout surface containing topbar, navigation, filter drawer trigger, account actions, optional ribbon area, and routed content.
- **PMS Shell Topbar**: Compact header area for brand, navigation toggle, filter trigger, notifications, help, recent/account actions, and responsive overflow behavior.
- **PMS Shell Hotel Context**: The topbar-level display of the active hotel, synchronized from the assigned/default hotel and shell-level hotel filter selection.
- **PMS Command Ribbon**: Dense grouped command surface for desktop and tablet, collapsing to primary action plus overflow on mobile.
- **PMS Search Toolbar**: Compact search, filter chips, clear/search actions, and mobile full-width behavior.
- **PMS Toast Stack**: Shared centered notification lane beneath the shell topbar for validation summaries, quote or policy warnings, save success, and system errors.
- **PMS Screen Loader**: Shared loading indicator for route transitions, initial screen loads, planner/list reloads, and large async sections, centered in the screen or section currently in use.
- **PMS Data Grid**: Shared table/card responsive pattern for operational lists.
- **PMS Pager**: Shared pagination controls with desktop range/page-size details and mobile compression.
- **PMS Page Surface**: Shared page wrapper that controls background, content width, scrolling, spacing, and responsive behavior.
- **PMS Form Grid**: Shared responsive form layout for dense operational forms.
- **PMS Action Menu**: Compact accessible menu for row/page actions when space is limited.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Admin and owner shell layouts remain usable with no overlapping text or clipped header/navigation controls at all six target viewport sizes.
- **SC-002**: Booking list desktop view presents a dense PMS data grid with recognizable mockup visual language while preserving existing search, sort, pagination, row selection, drawer, and route actions.
- **SC-003**: Booking list mobile view displays readable booking rows without requiring page-level horizontal scrolling.
- **SC-004**: At least the booking list pilot uses shared PMS tokens/primitives instead of fully bespoke local table, toolbar, and pager styling.
- **SC-005**: Angular build and relevant component tests pass after the foundation and pilot migration.
- **SC-006**: No API, database, route guard, permission, or booking service behavior changes are required for the foundation and pilot.
- **SC-007**: Screen-level feedback appears in a centered shell toast lane with clear severity styling and no routed-content reflow at the target viewport matrix.
- **SC-008**: Shell toasts remain readable and dismissible without covering critical topbar controls at desktop, tablet, and mobile sizes.
- **SC-009**: Screen and large-section loading states use a centered PMS loader with no circular spinner on migrated PMS pages, and the loader remains visually centered inside the active screen across the target viewport matrix.
- **SC-010**: Migrated operational screens preserve the selected/default hotel context across shell-tab navigation and do not make their first data request against an invalid `hotelId`.
- **SC-011**: Shared Front Office routed pages and wrapper routes show no dead vertical gap between shell tab strips, command ribbons, and page headers across the target viewport matrix.
- **SC-012**: Production Angular build completes without PMS-introduced budget warnings, with initial bundle size under the configured warning baseline and migrated component styles under the `anyComponentStyle` warning threshold.

## Assumptions

- The static `new ui.html` file is a visual reference, not production code to be copied directly.
- The first implementation slice is frontend-only and focuses on shell foundation plus booking list pilot.
- Existing Angular standalone component patterns, signals, `AuthService`, `TranslationService`, `LeftMenuComponent`, `NotificationBellComponent`, and `ShellTopFilterDrawerComponent` remain in use.
- Existing global `frontend/src/styles.css` remains the compatibility entry point for tokens and public/global basics; after the foundation slice, PMS-only global rules should move to PMS shell-loaded assets or route/component-scoped styles when that keeps public/customer CSS lean and build budgets clean.
- The original booking-list pilot has expanded into a broader rollout covering the shared shell, major Front Office operational screens, and selected list/dashboard screens in billing, setup, housekeeping, reports, and related PMS modules; remaining screens continue incrementally from the same primitives.
