# Implementation Plan: Holiday / Season Demand Calendar Overlay

**Branch**: `039-holiday-season-overlay` | **Date**: 2026-05-29 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/039-holiday-season-overlay/spec.md`

## Summary

Add a Demand Calendar layer for the Booking Planner so staff can see holidays, festivals, seasons, local events, weekends, long weekends, and optional rate-rule guidance directly in planner date headers, columns, tooltips, legends, reports, and dashboards. The first implementation keeps overlays display-first: holiday and season highlights never mutate `RoomRateCalendar` unless a configured season rate rule is explicitly approved by a manager.

## Technical Context

**Language/Version**: C# on .NET 10 backend; Angular 21 / TypeScript 5.9 frontend
**Primary Dependencies**: ASP.NET Core Web API, Dapper for planner overlay reads, EF Core/SQL Server for rate-inventory master persistence where aligned with existing services, Swashbuckle/OpenAPI, Angular standalone components, RxJS, date-fns, existing auth/permission filters
**Storage**: SQL Server tables for holiday calendars, holiday items, hotel calendar mappings, seasons, season date ranges, season rate rules, import batches, and audit records; existing `Hotels`, `RoomTypes`, `RatePlans`, and `RoomRateCalendars` remain integration points
**Testing**: `dotnet test` for API/application coverage; focused SQL contract checks where existing planner tests do that; Angular service/component tests; Angular production build
**Target Platform**: Admin web application and shared API compatible with future mobile clients
**Project Type**: Modular monolith web API plus Angular frontend
**Performance Goals**: Overlay retrieval remains responsive for the existing planner limit of 62 displayed dates; indexed date/scope queries avoid scanning all yearly calendars; UI overlay mapping runs from preloaded date keys rather than per-cell network calls
**Constraints**: Existing Booking Planner behavior must not regress; booking/pricing/inventory rules remain backend-owned; rate-rule application requires manager approval; planner ranges use current planner request conventions while season storage uses inclusive `FromDate` and exclusive `ToDate`; overlay meaning cannot depend on color alone
**Scale/Scope**: One selected hotel/date range at a time, India-first national/state/city/religious/school/local-event support, manual spreadsheet import for MVP, optional long-weekend detection

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: .NET 10 API and Angular frontend are preserved.
- Architecture: Demand calendar DTOs, services, repository contracts, SQL artifacts, and API controllers remain in existing layers; API responses expose contracts rather than domain entities.
- API-first: overlay, calendar master, season, mapping, import, and approval contracts are documented in [contracts/demand-calendar-api.md](./contracts/demand-calendar-api.md).
- System shape: modular monolith remains the deployment shape; no microservice split is introduced.
- Business rules: overlay resolution, custom override priority, long-weekend detection, and rate-rule approval are backend-owned; Angular only renders toggles, labels, tooltips, and non-authoritative display state.
- Booking integrity: no booking confirmation or date-wise inventory mutation is introduced in the display-first phase; any later rate application must use existing backend rate-inventory paths and audit.
- Identity/security: new permissions cover holiday calendar, season, planner overlay, and rate-rule approval actions; frontend guards are usability aids only.
- Auditability: calendar, date, mapping, season, import, and rate-rule approval/application changes must emit audit entries.
- Quality: acceptance criteria, backend unit/integration tests, API OpenAPI updates, Angular service/UI/error-handling tests, and responsive checks are planned.
- Operations: database deployment scripts, rollback guidance, import monitoring, overlay retrieval monitoring, and feature disablement are planned.

**Gate Result**: PASS.

## Project Structure

### Documentation

```text
specs/039-holiday-season-overlay/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- checklists/
|   `-- requirements.md
`-- contracts/
    `-- demand-calendar-api.md
```

### Source Code

```text
src/
|-- AtithiSuite.API/
|   |-- Controllers/DemandCalendarController.cs
|   |-- Controllers/BookingPlannerController.cs
|   `-- Auth/ProductionPermissionConstants.cs
|-- AtithiSuite.Application/
|   |-- DTOs/RateInventory/DemandCalendarDtos.cs
|   `-- Services/DemandCalendarService.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/IDemandCalendarRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Repositories/DemandCalendarRepository.cs
    `-- Persistence/Sql/
        |-- BookingPlanner/holiday-season-overlays.sql
        `-- IdentityAccess/identity-access-module.sql

frontend/src/app/
|-- core/models/demand-calendar.model.ts
|-- core/services/demand-calendar.service.ts
|-- features/rate-inventory/rate-inventory-page.component.ts
|-- features/rate-inventory/rate-inventory.routes.ts
|-- features/booking-planner/booking-planner-page.component.ts
`-- shared/navigation/masters-setup-menu.config.ts

tests/
|-- AtithiSuite.API.Tests/BookingPlanner/
|-- AtithiSuite.API.Tests/RateInventory/
`-- AtithiSuite.Application.Tests/BookingPlanner/
```

**Structure Decision**: Add Demand Calendar as a rate-inventory/planner integration rather than folding it into booking mutation workflows. Master data lives with Rate & Inventory setup; resolved overlays are consumed by the existing Booking Planner page through a dedicated service and endpoint so existing planner reads remain stable.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | N/A |

## Phase Plan

1. **Calendar foundation**: Add SQL tables, validation enums, indexes, permissions, audit events, backend DTOs, repository/service seams, and management contracts for holiday calendars, items, hotel mappings, seasons, ranges, and import batches.
2. **Planner overlay MVP**: Add `GET /api/v1/hotels/{hotelId}/planner-overlays`, resolve mapped calendars/seasons/long weekends by date, add Angular models/service, and render date-header badges, full-column highlights, legend, toggles, tooltip/drawer details, and graceful empty states.
3. **Season and rate guidance**: Add season rate-rule records, manager approval state, planner tooltip guidance, and strict separation from automatic `RoomRateCalendar` mutation.
4. **Imports and review**: Add spreadsheet import validation, row-level errors, yearly review/activation flow, and lunar festival manual-confirmation metadata.
5. **Reports/dashboard filters**: Add overlay filters to occupancy/revenue/report queries and dashboard warning widgets for upcoming high-demand periods.

## Post-Design Constitution Check

- API contracts are documented for all new overlay and setup surfaces.
- Backend remains the source of truth for overlay resolution, custom override priority, long-weekend detection, and rate-rule approval.
- Display-first planner behavior avoids inventory, booking, or pricing mutation in the MVP.
- Database migration, audit, rollback, monitoring, and test requirements are explicit.
- Angular changes are limited to services, typed models, planner rendering, rate-inventory setup screens, and responsive UI tests.

**Gate Result**: PASS.
