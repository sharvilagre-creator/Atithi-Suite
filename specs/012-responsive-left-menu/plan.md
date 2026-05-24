# Implementation Plan: Responsive Left Menu

**Branch**: `012-responsive-left-menu` | **Date**: 2026-05-06 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/012-responsive-left-menu/spec.md`

## Summary

Refresh the responsive left pane "Masters / Setup" navigation for Admin and Owner hotel management layouts to match the revised 7-group, 24-item sequence. The implementation will use a shared typed menu catalog, preserve the current Atithi Suite / HotelERP color combination, support active route highlighting, prevent navigation to unavailable future forms, and retain stable menu identities for future role based access filtering.

The revised catalog replaces the earlier naming with shorter operational labels such as "Hotels / Properties", "Hotel Settings", "Buildings / Wings", "Rate & Inventory", "Billing & Promotions", and "Notification Templates". This release remains navigation-only; it does not add backend APIs, database storage, role administration screens, booking workflows, or new master form implementations.

## Technical Context

**Language/Version**: Angular 21 frontend, TypeScript 5.9  
**Primary Dependencies**: Angular Router, Angular standalone components, signals, existing AuthService/role guards, existing global `styles.css` legacy layout styles  
**Storage**: N/A for v1; menu catalog is application-managed typed configuration. Future role access may persist menu permission rules.  
**Testing**: Angular component tests and route/menu configuration tests; `npm run build` for frontend validation  
**Target Platform**: Browser-based Angular Admin and Owner hotel management layouts  
**Project Type**: Web application frontend feature within existing API-backed platform  
**Performance Goals**: Menu expands/collapses instantly for the 24-item revised setup catalog and keeps page navigation responsive on desktop, tablet, and mobile widths  
**Constraints**: Keep existing color combination and legacy HotelERP styling; do not redesign the broader layout; do not navigate to broken forms; preserve current role guard entry points; keep future RBAC identities stable; align all labels exactly to the revised catalog  
**Scale/Scope**: One shared menu catalog, AdminLayout and OwnerLayout consumption, responsive left pane styling, active route behavior, unavailable-item handling, targeted tests and documentation

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Feature uses the existing Angular frontend and does not require backend changes.
- Architecture: PASS. Navigation catalog and layout behavior stay in the Angular client; no domain entities or API responses are exposed.
- API-first: PASS. No API contract change is planned for v1. Future role permission APIs will require OpenAPI documentation in their own feature.
- System shape: PASS. Modular monolith remains unchanged.
- Business rules: PASS. Feature does not implement booking, pricing, cancellation, payment, inventory, or availability rules.
- Booking integrity: PASS. Feature does not change booking confirmation or date-wise inventory.
- Identity/security: PASS. Existing route guards remain the security boundary; menu visibility is a usability/navigation aid only until backend permission enforcement exists.
- Auditability: PASS WITH FOLLOW-UP. Future permission changes will require audit logs; v1 has no permission mutation workflow.
- Quality: PASS. Plan includes Angular catalog/component tests plus build verification.
- Operations: PASS. No database migration or deployment configuration change is required; rollback is reverting the Angular menu catalog/layout change.

## Project Structure

### Documentation (this feature)

```text
specs/012-responsive-left-menu/
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   |-- responsive-left-menu.md
|-- checklists/
|   |-- requirements.md
|-- spec.md
|-- tasks.md
```

### Source Code (repository root)

```text
frontend/
|-- src/app/shared/layouts/
|   |-- admin-layout/
|   |   |-- admin-layout.component.ts
|   |   |-- admin-layout.component.spec.ts
|   |-- owner-layout/
|       |-- owner-layout.component.ts
|       |-- owner-layout.component.spec.ts
|-- src/app/shared/navigation/
|   |-- masters-setup-menu.config.ts
|   |-- masters-setup-menu.config.spec.ts
|-- src/styles.css
|-- package.json

specs/
|-- 012-responsive-left-menu/
```

**Structure Decision**: Use the existing Angular web application structure and keep one shared navigation catalog consumed by both Admin and Owner layouts. This avoids label/sequence drift and keeps future role filtering in one place.

## Complexity Tracking

No constitution violations require justification.

## Phase 0: Research

Research is captured in [research.md](./research.md). All technical unknowns are resolved.

## Phase 1: Design And Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/responsive-left-menu.md](./contracts/responsive-left-menu.md)
- [quickstart.md](./quickstart.md)

## Post-Design Constitution Check

- PASS. The revised design stays in Angular and preserves existing backend/API boundaries.
- PASS. The menu catalog is typed, reusable, and contains stable identities for future role based access.
- PASS. Existing colors are retained through the current `hotel-erp-page` palette and legacy navigation selectors.
- PASS. The catalog now contains exactly 24 revised items in the user-provided sequence.
- PASS WITH FOLLOW-UP. Role permission persistence, backend enforcement, and audit logging remain future work and must be planned with API/OpenAPI and backend authorization.
