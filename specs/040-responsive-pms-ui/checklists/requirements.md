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
- [x] Verification viewport matrix is identified.

## Remaining Review Items

- [x] Confirm whether implementation should extract a shared shell topbar component immediately or first align admin/owner templates with shared classes. Decision: align templates with shared classes first; defer extraction.
- [x] Confirm whether the first pager step should restyle `AmenityPagerComponent` or introduce `PmsPagerComponent` and migrate booking list to it. Decision: restyle/reuse `AmenityPagerComponent` for the pilot.
- [x] Confirm whether visual regression screenshots will be added to CI or kept as manual verification for the first pilot. Decision: manual viewport verification for the first pilot.
