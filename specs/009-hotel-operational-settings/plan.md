# Implementation Plan: Hotel Operational Settings

**Branch**: `009-hotel-operational-settings` | **Date**: 2026-05-05 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/009-hotel-operational-settings/spec.md`

## Summary

Build Hotel Master > Hotel Operational Settings as a full master-data CRUD feature for hotel check-in, checkout, booking-night, assignment, overbooking, housekeeping, and checkout-room-status defaults. The implementation will add a dedicated DTO/API surface over the existing `HotelOperationalSettings` entity and `dbo.HotelOperationalSettings` table, keep validation and duplicate-per-hotel rules in the backend, document the OpenAPI-facing contract, and upgrade the existing Angular list-only operational settings component into an Amenity Master-consistent list/add/edit/delete experience.

## Technical Context

**Language/Version**: C# on .NET 10; TypeScript 5.9 with Angular 21  
**Primary Dependencies**: ASP.NET Core Web API, EF Core SQL Server/InMemory tests, Swashbuckle/OpenAPI, FluentValidation, Serilog, Angular Router, Angular forms, Angular HttpClient, RxJS, existing amenities-master UI classes/shared patterns  
**Storage**: Existing SQL Server table `dbo.HotelOperationalSettings`, existing Core entity `HotelOperationalSettings`, and existing EF mapping in `AppDbContext`; planning confirms the requested table already has all required fields, defaults, row version, status check, night-range check, FK to `Hotels`, and unique hotel index  
**Testing**: `dotnet build`; backend integration tests under `tests/AtithiSuite.API.Tests`; OpenAPI path tests; Angular service/component/validation/error tests through the existing frontend test runner; `npm run build`  
**Target Platform**: Atithi Suite API and Angular admin/owner web frontend, with API contracts kept compatible for a future mobile client  
**Project Type**: Web application plus versioned API in the existing modular monolith  
**Performance Goals**: Operational settings list returns visible results or a clear empty state within 2 seconds under normal operating conditions; add/edit/delete list refresh completes within 2 seconds after the API succeeds  
**Constraints**: Backend owns required-field validation, valid status values, valid time values, booking-night range, non-negative advance booking days, property scope, one setting per hotel, soft-delete or inactivation behavior, and any future booking/room-assignment enforcement; Angular validation mirrors backend constraints only for usability  
**Scale/Scope**: Dedicated operational-settings API/service/repository support, DTOs, validators, OpenAPI contract coverage, integration tests, Angular model/service updates, list/add/edit/delete UI, unsaved-change and confirmation behavior, and route/menu integration under Hotel Master/Property Management

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C# and frontend remains Angular 21.
- Architecture: PASS. Domain entities stay in Core, DTOs and validators stay in Application, persistence stays in Infrastructure, and controllers expose DTOs instead of entities.
- API-first: PASS. Contract documentation is included in [contracts/hotel-operational-settings.md](./contracts/hotel-operational-settings.md), including auth, request/response schemas, validation, and error responses.
- System shape: PASS. The feature stays inside the modular monolith and Angular app; no microservice or new deployable is introduced.
- Business rules: PASS. Validation, duplicate-per-hotel rule, property scope, and any operational behavior that affects booking/room workflows are backend-owned.
- Booking integrity: PASS. This feature maintains hotel configuration but does not change booking confirmation, pricing, date-wise inventory, or double-booking protection.
- Identity/security: PASS. API authorization remains Admin/Owner/Manager scoped, with Angular route/menu visibility only as a UX aid.
- Auditability: PASS. Add, edit, delete, activate, and inactivate of hotel operational settings require actor/timestamp/before-after audit planning where the existing audit model supports it.
- Quality: PASS. Backend integration tests, OpenAPI tests, Angular service/UI/validation/error tests, and build checks are planned.
- Operations: PASS. Existing schema support is documented, rollback can disable the tab/API route, and monitoring should use normal request/error logging.

## Project Structure

### Documentation (this feature)

```text
specs/009-hotel-operational-settings/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- hotel-operational-settings.md
`-- checklists/
    `-- requirements.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       `-- PropertyHotelsController.cs
|-- AtithiSuite.Application/
|   |-- DTOs/
|   |   `-- Hotel/
|   |       `-- HotelOperationalSettingsDtos.cs
|   |-- Services/
|   |   `-- HotelOperationalSettingsService.cs
|   `-- Validators/
|       `-- Hotel/
|           `-- HotelOperationalSettingsRequestValidator.cs
|-- AtithiSuite.Core/
|   |-- Entities/
|   |   `-- HotelConfiguration.cs
|   `-- Interfaces/
|       |-- IHotelOperationalSettingsService.cs
|       `-- IHotelPropertyManagementRepository.cs
|-- AtithiSuite.Infrastructure/
|   |-- Data/
|   |   `-- AppDbContext.cs
|   `-- Repositories/
|       `-- HotelPropertyManagementRepository.cs
tests/
`-- AtithiSuite.API.Tests/
    `-- Hotels/
        |-- HotelOperationalSettingsEndpointsTests.cs
        |-- HotelOperationalSettingsOpenApiTests.cs
        `-- HotelOperationalSettingsTestData.cs

frontend/
`-- src/
    `-- app/
        |-- core/
        |   |-- models/
        |   |   `-- hotel-operational-settings.model.ts
        |   `-- services/
        |       `-- hotel-operational-settings.service.ts
        `-- features/
            `-- property-management/
                |-- property-management.routes.ts
                |-- property-management-shell.component.ts
                `-- hotels/
                    |-- operational-settings.component.ts
                    |-- operational-settings-dialog.component.ts
                    `-- operational-settings.component.spec.ts
```

```text
database/
|-- hotel_booking_master_tables.sql
`-- hotel_booking_master_tables_seedData.sql
```

**Structure Decision**: Keep the feature in the existing property-management/hotel module and expose dedicated operational-settings endpoints from the existing property API area. Reuse the existing `HotelOperationalSettings` entity/table and add DTO/service/validator surfaces specifically shaped for CRUD. Upgrade the existing Angular operational settings screen instead of adding a parallel page.

## Phase 0: Research

Research output is captured in [research.md](./research.md). No unresolved technical clarifications remain.

## Phase 1: Design & Contracts

- Data model: [data-model.md](./data-model.md)
- API and Angular contract: [contracts/hotel-operational-settings.md](./contracts/hotel-operational-settings.md)
- Validation quickstart: [quickstart.md](./quickstart.md)
- Agent context updated: [.github/copilot-instructions.md](../../.github/copilot-instructions.md)

## Post-Design Constitution Check

- Technology: PASS. Design stays within .NET 10/C# and Angular 21.
- Architecture: PASS. Controllers remain thin; application services enforce operational-setting rules; infrastructure owns EF persistence; Angular uses typed services and models.
- API-first: PASS. Contracts document endpoints, request/response fields, auth, validation, errors, and mobile compatibility before task generation.
- System shape: PASS. No new deployable or microservice is introduced.
- Business rules: PASS. Angular validation is non-authoritative; backend enforces duplicate hotel settings, scope, validation, and delete/inactivate behavior.
- Booking integrity: PASS. The plan does not alter booking confirmation, inventory mutation, or availability calculation.
- Identity/security: PASS. Admin/Owner/Manager authorization and owner/property scope checks are planned on the API.
- Auditability: PASS. Operational-setting configuration changes include audit planning and already include actor/timestamp fields on the storage record.
- Quality: PASS. Backend API/OpenAPI tests and Angular service/component/validation/error tests are planned.
- Operations: PASS. Schema readiness, rollback by disabling the tab/API, and standard logging/monitoring are addressed.

## Complexity Tracking

No constitution violations or complexity exceptions are introduced by this plan.
