# Implementation Plan: Admin Booking Planner

**Branch**: `034-booking-planner` | **Date**: 2026-05-20 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/034-booking-planner/spec.md`

## Summary

Build a responsive Admin Booking Planner under Front Office with Day, Week, Month, Room Rack, and List modes. Add backend read endpoints backed by Dapper stored procedures, then wire an Angular planner workspace that consumes typed services and reuses existing booking/check-in/payment routes for actions.

## Technical Context

**Language/Version**: C# on .NET 10 backend; Angular/TypeScript frontend  
**Primary Dependencies**: ASP.NET Core Web API, Dapper, SQL Server, Angular standalone components, Angular CDK virtual scroll, RxJS  
**Storage**: Existing SQL Server booking, room, assignment, block, and maintenance tables  
**Testing**: `dotnet test`; Angular build/specs where available  
**Target Platform**: Admin web application and API  
**Project Type**: Modular monolith web API plus Angular frontend  
**Performance Goals**: Planner endpoint supports month-size date ranges with server-side summaries, precomputed rack bar positions, and virtualized room-row rendering  
**Constraints**: Stored procedures for new planner data reads; backend-owned booking/room rules; responsive legacy-admin visual language  
**Scale/Scope**: Admin operational planner for one selected hotel/date range at a time

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: .NET 10 API and Angular frontend are preserved.
- Architecture: DTOs, services, repository contracts, infrastructure, and API controller stay in existing layers.
- API-first: controller response metadata and contract docs cover new endpoints.
- System shape: no microservice split.
- Business rules: planner displays backend-computed read models and delegates mutations to existing workflows.
- Booking integrity: no new booking mutation path is introduced.
- Identity/security: endpoints are restricted to Admin, Manager, and Staff roles.
- Auditability: read-only planner endpoints do not require new audit events; existing action flows keep their audit behavior.
- Quality: service validation, OpenAPI response metadata, build checks, and focused UI verification are planned.
- Operations: no base table migration; SQL stored procedures are additive and removable for rollback.

**Gate Result**: PASS.

## Project Structure

### Documentation

```text
specs/034-booking-planner/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── contracts/booking-planner-api.md
```

### Source Code

```text
src/
├── AtithiSuite.API/Controllers/BookingPlannerController.cs
├── AtithiSuite.Application/DTOs/Booking/BookingPlannerDtos.cs
├── AtithiSuite.Application/Services/BookingPlannerService.cs
├── AtithiSuite.Core/Interfaces/IBookingPlannerRepository.cs
└── AtithiSuite.Infrastructure/
    ├── Repositories/BookingPlannerRepository.cs
    └── Persistence/Sql/BookingPlanner/booking-planner-stored-procedures.sql

frontend/src/app/
├── core/models/booking-planner.model.ts
├── core/services/booking-planner.service.ts
├── features/booking-planner/booking-planner-page.component.ts
├── app.routes.ts
└── shared/navigation/masters-setup-menu.config.ts
```

**Structure Decision**: Use the existing modular monolith layout with a standalone Angular feature. The planner is a read-focused workspace that launches existing booking/check-in/payment workflows for mutations.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | N/A |
