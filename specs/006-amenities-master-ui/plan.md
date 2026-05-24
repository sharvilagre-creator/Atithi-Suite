# Implementation Plan: Amenities Master UI

**Branch**: `006-amenities-master-ui` | **Date**: 2026-05-02 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/006-amenities-master-ui/spec.md`

## Summary

Build an Angular Amenities Master workspace with list, add, and edit flows for Amenity Categories, Amenities, Hotel Amenities, Room Type Amenities, and Room Amenities. Each list will use Angular Material `MatTable` with route query params as the durable list state: `page`, `size`, `sort`, and `search`. Angular services will own all API calls and will pass list state to amenity setup endpoints; backend contracts must support the paged/sorted/searchable list behavior needed by the tables.

## Technical Context

**Language/Version**: TypeScript 5.9, Angular 21  
**Primary Dependencies**: Angular Router, Angular Reactive Forms, Angular HttpClient, Angular Material table/paginator/sort/form/dialog/snackbar modules, RxJS  
**Storage**: No frontend storage; list state is kept in URL query params and persisted amenity data remains in backend services  
**Testing**: Angular/Jest tests for services, route/query-param behavior, table interactions, form validation, and error handling; `npm run build`; `npm test`  
**Target Platform**: Atithi Suite Angular web frontend  
**Project Type**: Web application frontend consuming the Atithi Suite API  
**Performance Goals**: Users see updated table data within 2 seconds after search, sort, page, or save under normal operating conditions  
**Constraints**: Use Angular Material `MatTable`; keep `page`, `size`, `sort`, and `search` in query params; do not store secrets or tokens in frontend code; backend remains authoritative for duplicates, compatibility, and pricing/charge rules  
**Scale/Scope**: Five setup screens, one new navigation menu entry, one shared amenity service/model set, and contract updates for paged amenity list queries

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. The feature uses the existing Angular frontend. Angular Material must be added because it is not currently listed in `frontend/package.json`.
- Architecture: PASS. UI traffic will go through typed Angular services and existing HTTP interceptors; components will not depend on backend domain entities.
- API-first: PASS WITH NOTE. The UI requires paged/sorted/searchable list contracts using `page`, `size`, `sort`, and `search`; contract documentation is included in [contracts/amenities-master-ui.md](./contracts/amenities-master-ui.md).
- System shape: PASS. No microservice split or new deployable is introduced.
- Business rules: PASS. Angular validation is usability-only; duplicate, compatibility, and charge rules remain backend-owned.
- Booking integrity: PASS. The feature does not change booking confirmation, availability, or inventory.
- Identity/security: PASS. Existing route guards and API authorization remain authoritative; Angular menu visibility is a user-experience aid only.
- Auditability: PASS WITH NOTE. Amenity setup is configuration. Assignment changes should be audited where backend audit support exists, but no booking/pricing/payment/inventory rule changes are introduced.
- Quality: PASS. The plan includes Angular service, UI, validation, query-param, and error-handling tests.
- Operations: PASS. Rollback is hiding/removing the menu and routes; no frontend data migration is required.

## Project Structure

### Documentation (this feature)

```text
specs/006-amenities-master-ui/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
`-- contracts/
    `-- amenities-master-ui.md
```

### Source Code (repository root)

```text
frontend/
|-- package.json
|-- angular.json
`-- src/
    |-- app/
    |   |-- app.routes.ts
    |   |-- core/
    |   |   |-- models/
    |   |   |   `-- amenity.model.ts
    |   |   `-- services/
    |   |       `-- amenity-master.service.ts
    |   |-- features/
    |   |   `-- amenities-master/
    |   |       |-- amenities-master.routes.ts
    |   |       |-- amenities-master-shell.component.ts
    |   |       |-- amenity-categories/
    |   |       |-- amenities/
    |   |       |-- hotel-amenities/
    |   |       |-- room-type-amenities/
    |   |       `-- room-amenities/
    |   `-- shared/
    |       `-- layouts/
    |           |-- admin-layout/
    |           `-- owner-layout/
    `-- styles.css
```

**Structure Decision**: Implement the feature as a lazy Angular feature under `frontend/src/app/features/amenities-master`, backed by shared typed models and one `AmenityMasterService` under `frontend/src/app/core`. Add the Amenities Master menu to the existing admin and owner layouts, and route authorized users into the same feature components.

## Phase 0: Research

Research output is captured in [research.md](./research.md). No unresolved technical clarifications remain.

## Phase 1: Design & Contracts

- Data model: [data-model.md](./data-model.md)
- UI/API contract: [contracts/amenities-master-ui.md](./contracts/amenities-master-ui.md)
- Validation quickstart: [quickstart.md](./quickstart.md)
- Agent context updated: [.github/copilot-instructions.md](../../.github/copilot-instructions.md)

## Post-Design Constitution Check

- Technology: PASS. Angular 21 remains the frontend platform; Angular Material is the planned table/form UI dependency.
- Architecture: PASS. Components use route query params, reactive forms, typed models, and service-mediated HTTP calls.
- API-first: PASS WITH NOTE. Contract documents required query params and highlights the existing Room Amenities save dependency.
- System shape: PASS. Existing web frontend and backend API remain the only deployables.
- Business rules: PASS. Backend-owned validation is preserved; frontend validation mirrors constraints only for usability.
- Booking integrity: PASS. No booking or inventory behavior changes.
- Identity/security: PASS. Existing guards and backend authorization remain in force.
- Auditability: PASS WITH NOTE. Backend audit for configuration changes is recommended where available.
- Quality: PASS. Required Angular service/UI/validation/error-handling tests are planned.
- Operations: PASS. Rollback is route/menu removal; no data migration is required for the Angular work.

## Complexity Tracking

No constitution violations or complexity exceptions are introduced by this plan.
