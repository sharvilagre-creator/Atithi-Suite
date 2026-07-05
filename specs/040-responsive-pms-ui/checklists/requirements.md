# Requirements Checklist: Responsive PMS UI Foundation

**Feature**: [Responsive PMS UI Foundation](../spec.md)  
**Created**: 2026-06-19

## Spec Quality

- [x] User scenarios are prioritized.
- [x] Acceptance criteria are independently testable.
- [x] Responsive viewport behavior is explicit.
- [x] Existing behavior to preserve is identified.
- [x] Accessibility requirements are explicit.
- [x] Out-of-scope API/database/business-rule changes are identified.

## Implementation Readiness

- [x] Pilot screen is identified as `frontend/src/app/features/booking-operations/booking-list-page.component.ts`.
- [x] Existing shell files are identified.
- [x] Existing left menu behavior is identified for reuse.
- [x] Shared PMS primitive/component names are identified.
- [x] Shared PMS screen loader placement and scope rules are identified.
- [x] Verification viewport matrix is identified.
- [x] Hotel-context resolution rules are identified for route/query-driven PMS screens.
- [x] Wrapper-route full-height rules are identified for shared PMS page hosts.

## Remaining Review Items

- [x] Confirm whether implementation should extract a shared shell topbar component immediately or first align admin/owner templates with shared classes. Decision: align templates with shared classes first; defer extraction.
- [x] Confirm whether the first pager step should restyle `AmenityPagerComponent` or introduce `PmsPagerComponent` and migrate booking list to it. Decision: restyle/reuse `AmenityPagerComponent` for the pilot.
- [x] Confirm whether visual regression screenshots will be added to CI or kept as manual verification for the first pilot. Decision: manual viewport verification for the first pilot.
- [x] Confirm which loading areas should use the shared PMS loader. Decision: use it for routed-screen and major-section loads; keep compact busy indicators for button, drawer, row, export, and other scoped operations.
- [x] Confirm how hotel-scoped PMS screens should handle stale or invalid route/query hotel ids. Decision: resolve against loaded hotel options before the first data request and fall back to the active/default hotel.
- [x] Confirm how lightweight wrapper routes should avoid shell/ribbon/page gaps. Decision: shared PMS page hosts and wrapper route `:host` elements fill routed-shell height explicitly.
- [x] Confirm how broad PMS-only CSS should avoid public/customer startup growth. Decision: keep `frontend/src/styles.css` lean, load PMS shell CSS from `/assets/hotelerp/css/pms-shell-global.css`, and keep large page-specific styles with routed components.
- [x] Confirm the large PMS page split sequence. Decision: extract screen-specific command ribbons first for Booking Planner, New Reservation, and Walk-in Booking; defer a generic ribbon until APIs converge and split body panels next.
