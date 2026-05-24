# Implementation Plan: Property Floor Master

**Branch**: `013-property-floor-master` | **Date**: 2026-05-08 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/013-property-floor-master/spec.md`

## Summary

Add a Property Setup Floor Master screen that lists, adds, edits, and deletes hotel floors using the existing `Floors` table and existing room setup floor API. The screen is exposed from Masters / Setup -> Property Setup -> Floors, visually follows Buildings / Wings Master, and keeps the older Room Setup floor route intact for compatibility.

## Technical Context

**Language/Version**: Angular 21 frontend, TypeScript 5.9; existing ASP.NET Core Web API on .NET 10 backend  
**Primary Dependencies**: Angular standalone components, Angular Forms, RxJS `forkJoin`, existing `HotelPropertyService`, existing `RoomApiService`  
**Storage**: Existing SQL Server `dbo.Floors` table mapped through the current backend floor endpoints  
**Testing**: Angular component/route/menu specs and production build validation; backend floor endpoint tests already exist  
**Target Platform**: Browser-based Admin and Owner property-management UI  
**Project Type**: Web application with Angular frontend and ASP.NET Core API backend  
**Performance Goals**: Normal property setup lists load within existing property-management response expectations; local filters respond immediately for typical hotel setup sizes  
**Constraints**: Match Buildings / Wings Master UI; reuse existing APIs and database schema; do not hard-delete floor data  
**Scale/Scope**: One Angular screen, one Property Management child route, menu route update, layout spec updates, targeted component tests

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Uses Angular frontend and existing ASP.NET Core Web API.
- Architecture: PASS. Angular consumes typed services; no domain/persistence leakage is added.
- API-first: PASS. Existing documented API endpoints are reused; no backend API surface change is required.
- System shape: PASS. Modular monolith remains unchanged.
- Business rules: PASS. Required fields, hotel/building ownership, code normalization, duplicate rejection, and soft delete remain backend-owned.
- Booking integrity: PASS. Feature does not alter booking confirmation, date-wise inventory, pricing, payment, or availability rules.
- Identity/security: PASS. Existing authenticated Admin/Owner route guards and backend setup authorization remain in force.
- Auditability: PASS WITH FOLLOW-UP. Floor setup changes are property configuration changes; full audit logging should be handled by the platform audit feature when available.
- Quality: PASS. Plan includes Angular route/menu/component tests and build verification.
- Operations: PASS. No schema migration; rollback reverts frontend routing/menu/component changes.

## Project Structure

### Documentation

```text
specs/013-property-floor-master/
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   |-- property-floor-master.md
|-- checklists/
|-- spec.md
|-- tasks.md
```

### Source Code

```text
frontend/
|-- src/app/features/property-management/property-management.routes.ts
|-- src/app/features/property-management/property-management.routes.spec.ts
|-- src/app/features/property-management/hotels/
|   |-- floor-list.component.ts
|   |-- floor-list.component.css
|   |-- floor-list.component.spec.ts
|-- src/app/shared/navigation/
|   |-- masters-setup-menu.config.ts
|   |-- masters-setup-menu.config.spec.ts
|-- src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts
|-- src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts
```

Backend source remains unchanged except for any future audit or contract documentation work:

```text
src/AtithiSuite.API/Controllers/RoomSetupController.cs
src/AtithiSuite.Application/Services/RoomSetupService.cs
src/AtithiSuite.Application/DTOs/RoomSetup/FloorDtos.cs
database/hotel_booking_master_tables.sql
```

**Structure Decision**: Build the new screen in Property Management because the user specifically requested Property Setup menu consistency with Buildings / Wings Master.

## Complexity Tracking

No constitution violations require justification.

## Phase 0: Research

Research is captured in [research.md](./research.md). All technical unknowns are resolved.

## Phase 1: Design And Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/property-floor-master.md](./contracts/property-floor-master.md)
- [quickstart.md](./quickstart.md)

## Post-Design Constitution Check

- PASS. Existing backend API and schema own all authoritative validation and persistence.
- PASS. Angular adds only typed UI orchestration through existing services.
- PASS. No database migration is needed because `dbo.Floors` already supports the requested form and grid fields.
- PASS WITH FOLLOW-UP. Audit logging for property setup changes remains a platform-wide concern.
