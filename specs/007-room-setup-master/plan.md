# Implementation Plan: Room Setup Master

**Branch**: `007-room-setup-master` | **Date**: 2026-05-03 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/007-room-setup-master/spec.md`

## Summary

Build a Property Setup > Room Setup workspace that mirrors the existing Amenities Master look and interaction model while adding backend-owned room master rules for setup masters, physical rooms, bulk room creation/import, status updates, photo upload, room amenity mapping, and room reports. The implementation expands the existing ASP.NET Core room API into `/api/v1` contracts, maps the existing room setup schema into EF Core entities, adds missing constraints/support tables through database migration scripts where needed, and adds a lazy Angular feature under the admin and owner property setup navigation.

## Technical Context

**Language/Version**: C# on .NET 10; TypeScript 5.9 with Angular 21  
**Primary Dependencies**: ASP.NET Core Web API, EF Core SQL Server, Dapper for bulk/date-wise inventory operations where useful, Swashbuckle/OpenAPI, FluentValidation, Angular Router, Angular Reactive Forms, Angular HttpClient, RxJS, existing legacy hotel ERP styles and amenities-master shared UI patterns  
**Storage**: SQL Server room setup tables from `database/09_AtithiSuite Schema.sql`: `BedTypes`, `RoomViewTypes`, `Buildings`, `Floors`, `RoomTypes`, `Rooms`, `RoomAvailability`, `RoomAmenities`, `BookingRooms`; planned migration/check script for missing unique indexes and support tables for room media, status history, import batches/rows, and audit/history if absent  
**Testing**: `dotnet build`; backend integration tests under `tests/AtithiSuite.API.Tests`; Angular service, route, form validation, list/filter, bulk preview, upload/error tests; `npm run build`; `npm test`  
**Target Platform**: Atithi Suite API and Angular admin/owner web frontend, with mobile-compatible API contracts  
**Project Type**: Web application plus versioned API in the existing modular monolith  
**Performance Goals**: Room list filters/search return results or a clear empty state within 2 seconds under normal operating conditions; bulk preview handles practical hotel onboarding ranges without blocking the UI; status/inventory mutations complete atomically  
**Constraints**: Backend is authoritative for duplicate checks, hotel-scope validation, soft delete, assignment eligibility, room type change restriction, and inventory updates; Angular validation mirrors backend rules only for usability; no microservice split; no hard delete for rooms with booking history; OpenAPI must document all new `/api/v1` contracts  
**Scale/Scope**: Eight Room Setup tabs, room list/form/view/status/photos/amenities/history routes, master-data endpoints, bulk create/import endpoints, report endpoints, expanded room setup data model, and tests for core room validation and inventory-impacting behavior

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C# and frontend remains Angular.
- Architecture: PASS. Business rules live in application services; API controllers expose DTOs and do not return domain entities.
- API-first: PASS. Contract documentation is included in [contracts/room-setup-master.md](./contracts/room-setup-master.md), including auth, validation, errors, and mobile compatibility notes.
- System shape: PASS. The feature stays inside the modular monolith and Angular app.
- Business rules: PASS. Assignment eligibility, duplicate validation, hotel ownership checks, soft delete, future-assignment checks, and inventory mutations are backend-owned.
- Booking integrity: PASS. Date-wise inventory is preserved; room create/deactivate/out-of-order changes are planned as transactional updates with integration tests.
- Identity/security: PASS. Backend policies enforce Admin/Owner/Manager access and property scope; menu visibility and route guards are UX aids only.
- Auditability: PASS. Room inventory, assignment eligibility overrides, status updates, and setup changes require audit/history entries.
- Quality: PASS. Backend integration tests, OpenAPI contract coverage, Angular service/UI/validation/error tests, and build checks are planned.
- Operations: PASS. Database migration/check script, rollback strategy, logging, and failure consistency are addressed.

## Project Structure

### Documentation (this feature)

```text
specs/007-room-setup-master/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- room-setup-master.md
`-- checklists/
    `-- requirements.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       |-- RoomSetupController.cs
|       `-- RoomsController.cs
|-- AtithiSuite.Application/
|   |-- DTOs/
|   |   `-- RoomSetup/
|   |-- Services/
|   |   `-- RoomSetupService.cs
|   `-- Validators/
|       `-- RoomSetup/
|-- AtithiSuite.Core/
|   |-- Entities/
|   |   |-- BedType.cs
|   |   |-- Building.cs
|   |   |-- Floor.cs
|   |   |-- Room.cs
|   |   |-- RoomType.cs
|   |   |-- RoomViewType.cs
|   |   |-- RoomMediaAsset.cs
|   |   |-- RoomStatusHistory.cs
|   |   |-- RoomImportBatch.cs
|   |   `-- RoomImportRow.cs
|   `-- Interfaces/
|       `-- IRoomSetupRepository.cs
|-- AtithiSuite.Infrastructure/
|   |-- Data/
|   |   `-- AppDbContext.cs
|   `-- Repositories/
|       `-- RoomSetupRepository.cs
tests/
`-- AtithiSuite.API.Tests/
    `-- RoomSetup/

frontend/
`-- src/
    `-- app/
        |-- app.routes.ts
        |-- core/
        |   |-- models/
        |   |   `-- room-setup.model.ts
        |   `-- services/
        |       |-- room-api.service.ts
        |       |-- room-status.service.ts
        |       |-- room-media.service.ts
        |       `-- room-amenity.service.ts
        |-- features/
        |   `-- room-setup/
        |       |-- room-setup.routes.ts
        |       |-- room-setup-shell.component.ts
        |       |-- bed-types/
        |       |-- room-view-types/
        |       |-- floors/
        |       |-- room-types/
        |       |-- rooms/
        |       |-- bulk-room-creation/
        |       |-- room-status/
        |       |-- room-photo-upload/
        |       |-- room-amenities/
        |       `-- reports/
        `-- shared/
            `-- layouts/
```

```text
database/
|-- 09_AtithiSuite Schema.sql
|-- create_hotel_room_master_tables.sql
`-- 11_RoomSetup_Master_Constraints_And_Support.sql
```

**Structure Decision**: Implement backend rules in an application-level room setup service and repository, expose versioned DTO-based API endpoints, and place Angular screens in a lazy `room-setup` feature that reuses amenities-master visual conventions. Add an idempotent database migration/check script for constraints and missing support tables rather than modifying historical schema scripts as the primary rollout mechanism.

## Phase 0: Research

Research output is captured in [research.md](./research.md). No unresolved technical clarifications remain.

## Phase 1: Design & Contracts

- Data model: [data-model.md](./data-model.md)
- API and Angular contract: [contracts/room-setup-master.md](./contracts/room-setup-master.md)
- Validation quickstart: [quickstart.md](./quickstart.md)
- Agent context updated: [.github/copilot-instructions.md](../../.github/copilot-instructions.md)

## Post-Design Constitution Check

- Technology: PASS. Design stays within .NET 10/C# and Angular 21.
- Architecture: PASS. Controllers remain thin; application services enforce business rules; infrastructure owns persistence; Angular uses typed services and models.
- API-first: PASS. Contracts document endpoint shape, request/response fields, authorization, validation, and errors before tasks are generated.
- System shape: PASS. No new deployable or microservice is introduced.
- Business rules: PASS. Angular-side validation is non-authoritative; room validation, assignment, inventory, and deletion rules are backend-owned.
- Booking integrity: PASS. Inventory-affecting operations are planned as transactional backend operations with concurrency/integration tests.
- Identity/security: PASS. Admin/Owner/Manager access and property scope checks are planned on the API.
- Auditability: PASS. Status changes, manager dirty-room override, inventory-impacting changes, and room setup mutations include audit/history planning.
- Quality: PASS. Backend and Angular tests are planned for success, validation, duplicate, authorization, error handling, and rollback-sensitive flows.
- Operations: PASS. Migration/check script, logging, upload failure handling, and rollback by route/menu/API disablement are documented.

## Complexity Tracking

No constitution violations or complexity exceptions are introduced by this plan.
