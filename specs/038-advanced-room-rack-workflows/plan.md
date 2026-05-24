# Implementation Plan: Advanced Room Rack Operational Workflows

**Branch**: `038-advanced-room-rack-workflows` | **Date**: 2026-05-23 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/038-advanced-room-rack-workflows/spec.md`

## Summary

Add controlled operational workflows on top of the already implemented custom Room Rack UI: drag/drop booking movement, booking-bar resize, direct calendar editing, and room split/merge. Every mutation follows the safe planner pattern: frontend calculates a proposal, backend preview validates and returns impact, staff confirms, backend apply runs a transaction and audit, then the rack refreshes from the authoritative read model.

## Technical Context

**Language/Version**: C# on .NET 10 backend; Angular/TypeScript frontend  
**Primary Dependencies**: ASP.NET Core Web API, Dapper where existing booking mutation paths require it, SQL Server transactions/migrations, Angular standalone components, Angular CDK scrolling, RxJS, existing auth/permission filters  
**Storage**: Existing SQL Server booking, booking room line, booking daily rate, room inventory, room assignment, room, room block, maintenance, payment, and user tables; new planner action audit table; optional split metadata columns on room assignments  
**Testing**: `dotnet test` for API/application/integration coverage; Angular unit tests and production build  
**Target Platform**: Admin web application and shared API for future mobile compatibility  
**Project Type**: Modular monolith web API plus Angular frontend  
**Performance Goals**: Drag/resize proposal calculation stays client-local; preview/apply APIs respond with concise impact DTOs; rack refresh reuses existing planner reads and remains usable across 62-day max ranges  
**Constraints**: Backend-owned booking, pricing, payment, inventory, and availability rules; checkout-exclusive stay math; no frontend direct persistence; transaction and row-version protection for apply endpoints; responsive desktop/tablet/mobile UI  
**Scale/Scope**: Advanced operational workflows for one selected hotel/date range at a time, phased from direct actions and same-room-type changes to advanced split/merge

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: .NET 10 API and Angular frontend are preserved.
- Architecture: DTOs, services, repository contracts, infrastructure, SQL artifacts, and API controllers stay in existing layers; API responses expose contracts, not domain entities.
- API-first: preview/apply endpoints, direct editing contracts, split/merge contracts, auth requirements, and error responses are documented in [contracts/advanced-booking-planner-api.md](./contracts/advanced-booking-planner-api.md).
- System shape: modular monolith remains the deployment shape; no microservice split is introduced.
- Business rules: booking, pricing, payment, inventory, availability, room readiness, split, and merge decisions live in backend validation/apply services; Angular only calculates proposals and display hints.
- Booking integrity: date-wise inventory and checkout-exclusive overlap rules are required; apply endpoints use transactions and row-version checks to prevent conflicting assignment/inventory writes.
- Identity/security: backend permission checks cover planner and existing module permissions; Angular menus are usability aids only.
- Auditability: every successful planner apply writes booking modification history where applicable and `BookingPlannerActionLogs`; checked-in room moves write room status/move history.
- Quality: acceptance criteria, backend unit/integration tests, API OpenAPI updates, Angular service/UI/validation/error-handling tests, and responsive verification are planned.
- Operations: database migrations/scripts, rollback guidance, structured errors, correlation-friendly audit, and feature flag rollout are addressed.

**Gate Result**: PASS.

## Project Structure

### Documentation

```text
specs/038-advanced-room-rack-workflows/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
`-- contracts/
    `-- advanced-booking-planner-api.md
```

### Source Code

```text
src/
|-- AtithiSuite.API/
|   |-- Controllers/BookingPlannerController.cs
|   `-- Auth/ProductionPermissionConstants.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Booking/BookingPlannerDtos.cs
|   `-- Services/BookingPlannerService.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/IBookingPlannerRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Repositories/BookingPlannerRepository.cs
    `-- Persistence/Sql/BookingPlanner/
        |-- booking-planner-stored-procedures.sql
        `-- advanced-booking-planner-mutations.sql

frontend/src/app/
|-- core/models/booking-planner.model.ts
|-- core/services/booking-planner.service.ts
`-- features/booking-planner/booking-planner-page.component.ts

tests/
|-- AtithiSuite.API.Tests/BookingPlanner/
`-- AtithiSuite.Application.Tests/BookingPlanner/
```

**Structure Decision**: Extend the existing Booking Planner feature in place. The Room Rack remains a custom Angular component, while backend preview/apply workflows are added through versioned API contracts, application services, infrastructure transaction code or stored procedures, SQL migrations, and focused tests.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | N/A |

## Phase Plan

1. **Read model and permissions**: Add planner event fields and planner permissions before enabling UI actions.
2. **Direct actions**: Add context menus/drawers that route to existing backend-owned modules.
3. **Safe movement MVP**: Same-date, same-room-type, future confirmed room move with preview/apply/audit.
4. **Safe resize MVP**: Right-edge checkout extension with preview/apply/audit.
5. **Date changes**: Add drag date shifts and full inventory/rate recalculation.
6. **Operational blocks and checked-in movement**: Add direct room block and checked-in room move integration.
7. **Split/merge MVP**: Same-room-type split and adjacent merge using assignment segments.
8. **Advanced later phase**: Different-room-type split/upgrade/downgrade and multi-room split/merge.

## Post-Design Constitution Check

- API contracts are documented for all new mutation workflows.
- Backend remains the source of truth for validation, pricing, inventory, payment impact, and audit.
- Transaction and row-version requirements are explicit.
- Angular behavior is limited to proposal calculation, confirmation UX, and rack refresh.
- Database migration and rollback requirements are included.

**Gate Result**: PASS.
