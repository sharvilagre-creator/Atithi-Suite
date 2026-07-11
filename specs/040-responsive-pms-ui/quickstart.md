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

1. Add PMS tokens and base classes in `frontend/src/styles.css` or importable files under `frontend/src/app/shared/pms-ui/styles/`; after foundation, keep broad PMS-only rules in PMS shell-loaded CSS or route/component styles.
2. Align admin and owner shell styles while preserving the existing layout component logic, including a centered shell toast lane beneath the PMS top header.
3. Restyle `LeftMenuComponent` through existing variables/classes and keep its current drawer/rail behavior.
4. Add shared PMS primitives or components needed by the booking list pilot.
5. Add the shared PMS screen loader before broad screen migration so loading states follow one placement rule.
6. Migrate `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
7. Run build/tests and complete viewport verification.

## Current Migrated Screens

The responsive PMS shell/pattern now covers more than the initial pilot. Current migrated coverage includes:

- Shared shell: admin layout, owner layout, top shell tab strip, shell top-filter drawer trigger behavior, current hotel display, and centered toast lane expectations.
- Front Office: booking list, booking planner, new reservation, walk-in booking, arrivals/check-in, room assignment, in-house guests, departures, and checkout. Booking Planner, New Reservation, and Walk-in Booking now use screen-specific ribbon child components.
- Billing and payments: invoice-style list/report surfaces using PMS page, grid, pager, and loader patterns.
- Masters/setup and room/property management: amenities, building, floor, room, room-type, and source-channel list-style screens that use PMS list or page primitives.
- Reports, housekeeping, distribution, dashboard, communication, identity/access, rate/inventory, and related operational pages that now use PMS page, pager, loader, or shell filter patterns.

## Validation Commands

```powershell
cd frontend
npm run build -- --progress=false
npm test -- --watch=false
```

If the Angular test runner in the local environment does not support `--watch=false`, run the repository's existing frontend test command and record the limitation in the implementation notes.

The current production build is expected to pass without budget warnings. The budget cleanup baseline is an initial bundle of about `551.87 kB` under the configured `560 kB` warning threshold, with component styles below the `16 kB` `anyComponentStyle` warning threshold.

Direct `npx vitest run ...` commands are not a substitute for the repository Angular test command unless the Angular/Vitest globals and JIT compiler setup are supplied; otherwise focused runs can fail before executing assertions.

Focused regression checks used during the expanded Front Office rollout:

```powershell
cd frontend
npm test -- --watch=false --include=src/app/features/check-in/front-office-arrivals-page.component.spec.ts
```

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

Also spot-check migrated Front Office operational screens at the same matrix:

- `Bookings`
- `Booking Planner`
- `Arrivals / Check-in`
- `Room Assignment`
- `In-house Guests`
- `Departures`
- `Walk-in Booking`
- `New Reservation`

## Booking List Pilot Checklist

- Search still calls the existing filter behavior.
- Date, hotel, status, source, type, and quick filters still work.
- Sort buttons still update the existing query and reload data.
- Pagination still updates `pageNumber` and `pageSize`.
- Row selection still opens the quick view drawer.
- View, audit, edit, cancel, and no-show entry points still navigate as before.
- Empty, shared PMS loading, and error states remain visible.
- Screen-level validation, warning, success, and error feedback appears in the shell toast lane instead of expanding the page body.
- Mobile rows show labels and primary booking identifiers first.
- Keyboard focus is visible on filters, sort buttons, row actions, pager controls, drawer close, and account/menu controls.

## PMS Loader Standard

Use `PmsScreenLoaderComponent` for loading states that visually represent a whole screen, route, or large page section.

| Area | Loader Mode | Expected Placement |
| --- | --- | --- |
| Booking list initial data load | `overlay` | Centered in the booking list page. |
| Booking list to Booking Planner transition | `overlay` | Centered in the currently active booking screen while navigation/data loading completes. |
| Booking Planner initial load and planner reloads | `overlay` | Centered in the planner page/workspace, not inside a nested rack/table container. |
| Front office, check-in, checkout, no-show, and guest stay lists | `inline` or `overlay` by screen shape | Centered in the active list or page body. |
| Billing, invoices, promotions, and payment methods | `inline` | Centered in the large loading section. |
| Masters and setup pages, including amenities, property settings, building, floor, source channels, room setup, and theme master | `inline` | Centered in the list, form, assignment, or settings section that is loading. |
| Communication, identity/access, rate/inventory, availability, and quote pages | `inline` | Centered in the major async page section. |

Keep compact local busy indicators for scoped operations such as button submit, invoice export/PDF, row history drawers, room assignment actions, and other micro-loads where replacing the control with a full PMS loader would obscure context.

## Implementation Notes Discovered During Rollout

- When a screen accepts `hotelId` from query params or shell-filter values, validate it against loaded hotels before the first screen data request and fall back to the active/default hotel when invalid.
- Wrapper routes that only render a shared PMS child component should still declare full-height `:host` sizing so shell tabs, ribbons, and page headers stay flush with no blank gap.
- Front Office tab-to-tab navigation should preserve hotel context in query params where the destination screen supports hotel-scoped filtering.

## Deferred Follow-Ups

- Extract a generic reusable command-ribbon component only after the current `BookingPlannerRibbonComponent`, `NewReservationRibbonComponent`, and `WalkInBookingRibbonComponent` APIs converge enough to avoid an over-generic abstraction.
- Continue splitting large Booking Planner, New Reservation, and Walk-in Booking body panels after ribbon extraction, starting with planner grid/summary, room selection, guest details, payment, and stay-summary sections.
- Run a broader Angular test sweep and manual viewport matrix pass across every migrated module, not just focused regression specs and build checks.
- Continue converging local form-grid variants toward shared `.pms-form-grid` primitives where that reduces duplication without obscuring workflow-specific layout needs.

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
- Revert migrated PMS screen template/style changes for booking list and any later shell-migrated workflow pages.

No database rollback, OpenAPI rollback, permission rollback, or backend service rollback should be required for the planned foundation and pilot.

## Implementation Notes

- Implemented the responsive PMS shell foundation with PMS tokens/classes in `frontend/src/styles.css`, shell class wiring for admin/owner layouts, left-menu PMS token restyling, booking list pilot migration, and expanded Front Office workflow rollout.
- Moved broad PMS-only shell/list CSS into `frontend/public/assets/hotelerp/css/pms-shell-global.css`, loaded by `PmsShellStylesService` from admin and owner layouts so public/customer global CSS stays lean.
- Split oversized page styles into external component style chunks for Booking Planner, New Reservation, Walk-in Booking, Booking List, In-house Guests, and Hotel Dashboard.
- Extracted screen-specific command ribbons for Booking Planner, New Reservation, and Walk-in Booking while keeping parent workflow handlers and state ownership unchanged.
- Screen-level PMS feedback should use the centered shell toast lane with severity-coded styling instead of page-stretching inline banners.
- Kept the first pager step on the existing `AmenityPagerComponent`, styled through PMS classes, instead of introducing `PmsPagerComponent` immediately.
- Kept admin/owner topbars in their existing layout components and aligned them with shared PMS classes; extraction to a shared topbar component is deferred until more shell behavior is shared.
- `npm run build -- --progress=false` passes without budget warnings after aligning the warning baseline and splitting the oversized PMS styles.
- Focused specs pass for admin layout, owner layout, booking list, and amenity pager.
- Full `npm test -- --watch=false` still reports unrelated existing failures in booking planner, communication routes, reports dashboard, and hotel wizard specs.
- Visual regression screenshots are deferred; the first pilot uses manual viewport verification plus focused component tests.
- Added `PmsScreenLoaderComponent` under `frontend/src/app/shared/pms-ui/components/` with `overlay` and `inline` modes.
- Replaced screen-level and major-section circular spinners across the recommended PMS areas with the shared PMS loader, while preserving compact action-level busy indicators.
- `npm run build -- --configuration development` passes after the loader migration; production build also passes after the style budget cleanup.
