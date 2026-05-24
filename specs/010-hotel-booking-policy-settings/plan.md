# Implementation Plan: Hotel Booking Policy Settings

**Branch**: `009-hotel-operational-settings` | **Date**: 2026-05-05 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/010-hotel-booking-policy-settings/spec.md`

## Summary

Build Hotel Master > Hotel Booking Policy Settings as a full master-data CRUD feature for hotel ID-proof, guest-age, children, pets, smoking, couple, local-ID, cancellation/no-show default, terms, privacy, and status settings. The implementation will add a dedicated DTO/API surface over the existing `HotelBookingPolicySettings` entity and `dbo.HotelBookingPolicySettings` table, keep validation and duplicate-per-hotel rules in the backend, document the OpenAPI-facing contract, and add an Amenity Master-consistent Angular list/add/edit/delete experience under Hotel Master.

## Technical Context

**Language/Version**: C# on .NET 10; TypeScript 5.9 with Angular 21  
**Primary Dependencies**: ASP.NET Core Web API, EF Core SQL Server/InMemory tests, Swashbuckle/OpenAPI, FluentValidation, Serilog, Angular Router, Angular reactive/template forms, Angular HttpClient, RxJS, existing amenities-master UI classes/shared components  
**Storage**: Existing SQL Server table `dbo.HotelBookingPolicySettings`, existing Core entity `HotelBookingPolicySettings`, existing EF mapping in `AppDbContext`, existing `dbo.CancellationPolicies` for default cancellation and no-show policy lookups  
**Testing**: `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore`; backend integration tests under `tests/AtithiSuite.API.Tests`; OpenAPI path tests; Angular route/layout/service/component tests through `npm test -- --watch=false`; `npm run build -- --configuration development`  
**Target Platform**: Atithi Suite API and Angular admin/owner web frontend, with API contracts kept compatible for a future mobile client  
**Project Type**: Web application plus authenticated API in the existing modular monolith  
**Performance Goals**: Booking policy list returns visible results or a clear empty state within 2 seconds under normal operating conditions; add/edit/delete list refresh completes within 2 seconds after the API succeeds  
**Constraints**: Backend owns required-field validation, valid status values, valid ID Proof Required At values, non-negative ages, child-age clearing when children are not allowed, active cancellation/no-show policy references, property scope, one setting per hotel, and inactivate-on-delete behavior; Angular validation mirrors backend constraints only for usability  
**Scale/Scope**: Dedicated booking-policy-settings API/service/repository support, DTOs, validators, OpenAPI contract coverage, integration tests, Angular model/service, list/add/edit/delete UI, unsaved-change and delete-confirmation behavior, route/menu integration under Hotel Master/Property Management, and active cancellation-policy lookup support

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C# and frontend remains Angular 21.
- Architecture: PASS. Domain entities stay in Core, DTOs and validators stay in Application, persistence stays in Infrastructure, and controllers expose DTOs instead of domain entities.
- API-first: PASS. Contract documentation is included in [contracts/hotel-booking-policy-settings.md](./contracts/hotel-booking-policy-settings.md), including auth, request/response schemas, validation, and error responses.
- System shape: PASS. The feature stays inside the modular monolith and Angular app; no microservice or new deployable is introduced.
- Business rules: PASS. Validation, duplicate-per-hotel rule, active policy reference checks, property scope, and future booking-policy enforcement are backend-owned.
- Booking integrity: PASS. This feature maintains hotel policy configuration but does not change booking confirmation, pricing, date-wise inventory, or double-booking protection.
- Identity/security: PASS. API authorization remains Admin/Owner/Manager scoped, with Angular route/menu visibility only as a UX aid.
- Auditability: PASS. Create, edit, and delete/inactivate require actor/timestamp metadata and are planned for audit logging where the audit model supports it.
- Quality: PASS. Backend integration tests, OpenAPI tests, Angular service/UI/validation/error tests, and build checks are planned.
- Operations: PASS. Existing schema support is documented, rollback can disable the tab/API route, and monitoring uses normal request/error logging.

## Project Structure

### Documentation (this feature)

```text
specs/010-hotel-booking-policy-settings/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
`-- contracts/
    `-- hotel-booking-policy-settings.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   |-- Controllers/
|   |   `-- PropertyHotelsController.cs
|   `-- Program.cs
|-- AtithiSuite.Application/
|   |-- DTOs/
|   |   `-- Hotel/
|   |       `-- HotelBookingPolicySettingsDtos.cs
|   |-- Services/
|   |   |-- HotelBookingPolicySettingsService.cs
|   |   `-- HotelPropertyManagementService.cs
|   `-- Validators/
|       `-- Hotel/
|           `-- HotelBookingPolicySettingsRequestValidator.cs
|-- AtithiSuite.Core/
|   |-- Entities/
|   |   `-- HotelConfiguration.cs
|   `-- Interfaces/
|       `-- IHotelPropertyManagementRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Data/
    |   `-- AppDbContext.cs
    `-- Repositories/
        `-- HotelPropertyManagementRepository.cs

tests/
`-- AtithiSuite.API.Tests/
    `-- Hotels/
        |-- HotelBookingPolicySettingsEndpointsTests.cs
        |-- HotelBookingPolicySettingsTestData.cs
        `-- HotelOperationalSettingsOpenApiTests.cs

frontend/
`-- src/
    `-- app/
        |-- core/
        |   |-- models/
        |   |   `-- hotel-booking-policy-settings.model.ts
        |   `-- services/
        |       |-- hotel-booking-policy-settings.service.ts
        |       `-- hotel-property.service.ts
        |-- features/
        |   `-- property-management/
        |       |-- property-management.routes.ts
        |       |-- property-management-shell.component.ts
        |       `-- hotels/
        |           |-- booking-policy-settings.component.ts
        |           `-- booking-policy-settings-dialog.component.ts
        `-- shared/
            `-- layouts/
                |-- admin-layout/
                `-- owner-layout/
```

```text
database/
|-- hotel_booking_master_tables.sql
`-- hotel_booking_master_tables_seedData.sql
```

**Structure Decision**: Keep the feature in the existing property-management/hotel module and expose dedicated booking-policy-settings endpoints from the existing property API area. Reuse the existing `HotelBookingPolicySettings` entity/table and existing `CancellationPolicy` master data. Add DTO/service/validator surfaces specifically shaped for CRUD and use the established Amenity Master UI conventions for Angular.

## Phase 0: Research

Research output is captured in [research.md](./research.md). No unresolved technical clarifications remain.

## Phase 1: Design & Contracts

- Data model: [data-model.md](./data-model.md)
- API and Angular contract: [contracts/hotel-booking-policy-settings.md](./contracts/hotel-booking-policy-settings.md)
- Validation quickstart: [quickstart.md](./quickstart.md)
- Agent context updated: [.github/copilot-instructions.md](../../.github/copilot-instructions.md)

## Post-Design Constitution Check

- Technology: PASS. Design stays within .NET 10/C# and Angular 21.
- Architecture: PASS. Controllers remain thin; application services enforce booking-policy rules; infrastructure owns EF persistence; Angular uses typed services and models.
- API-first: PASS. Contracts document endpoints, request/response fields, auth, validation, errors, and mobile compatibility before task generation.
- System shape: PASS. No new deployable or microservice is introduced.
- Business rules: PASS. Angular validation is non-authoritative; backend enforces duplicate hotel settings, scope, policy reference validation, and delete/inactivate behavior.
- Booking integrity: PASS. The plan does not alter booking confirmation, inventory mutation, or availability calculation.
- Identity/security: PASS. Admin/Owner/Manager authorization and owner/property scope checks are planned on the API.
- Auditability: PASS. Booking-policy configuration changes include actor/timestamp metadata and audit planning.
- Quality: PASS. Backend API/OpenAPI tests and Angular service/component/validation/error tests are planned.
- Operations: PASS. Schema readiness, rollback by disabling the tab/API, and standard logging/monitoring are addressed.

## Complexity Tracking

No constitution violations or complexity exceptions are introduced by this plan.
