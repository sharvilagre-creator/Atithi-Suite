# Implementation Plan: Hotel Property Management

**Branch**: `008-hotel-property-management` | **Date**: 2026-05-03 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/008-hotel-property-management/spec.md`

## Summary

Build Property Management > Hotels / Properties as the company-standard hotel setup module. The implementation expands the existing hotel API and Angular hotel models into a versioned, DTO-based `/api/v1/property/hotels` surface; maps the existing `HotelTables.sql` tables without exposing duplicate legacy fields; adds backend-owned validation for hotel code, address, contact, operational settings, booking policy, billing, tax, number sequences, amenities, media, notifications, integrations, departments, and staff access; and adds a lazy Angular property-management feature that follows the Amenities Master/Room Setup setup-screen conventions.

## Technical Context

**Language/Version**: C# on .NET 10; TypeScript 5.9 with Angular 21  
**Primary Dependencies**: ASP.NET Core Web API, EF Core SQL Server, Dapper where list/search queries benefit from SQL projections, Swashbuckle/OpenAPI, FluentValidation, Serilog, Angular Router, Angular Reactive Forms, Angular HttpClient, RxJS, existing amenities-master shared UI patterns  
**Storage**: SQL Server hotel setup tables from `database/HotelTables.sql`: `Hotels`, `HotelAddresses`, `HotelContacts`, `HotelOperationalSettings`, `HotelBookingPolicySettings`, `HotelBillingSettings`, `HotelTaxRegistrations`, `HotelNumberSequences`, `HotelAmenities`, `HotelMediaAssets`, `HotelNotificationSettings`, `HotelIntegrationSettings`, `HotelDepartments`, and `HotelStaffAssignments`; planning should verify missing indexes/constraints and lookup seed data before implementation  
**Testing**: `dotnet build`; backend integration tests under `tests/AtithiSuite.API.Tests`; FluentValidation/unit tests for create/update commands; Angular service, route, wizard, list/filter, conditional validation, unsaved-change, upload/error tests; `npm run build`; `npm test`  
**Target Platform**: Atithi Suite API and Angular admin/owner web frontend, with mobile-compatible API contracts  
**Project Type**: Web application plus versioned API in the existing modular monolith  
**Performance Goals**: Hotel list search and filters return results or a clear empty state within 2 seconds under normal operating conditions; administrators can create a draft hotel in under 5 minutes and activate a valid hotel in under 8 minutes during acceptance testing  
**Constraints**: Backend is authoritative for duplicate hotel code validation, required fields, conditional rules, soft delete, default-hotel changes, number sequence uniqueness, media validation, secret-reference safety, and tab-wise edit saves; Angular validation mirrors backend rules only for usability; no microservice split; no raw integration secrets in UI or persisted plain text  
**Scale/Scope**: Hotel list, MVP Add Hotel six-tab wizard, advanced edit sections, review/save, amenities/media management, post-create departments/staff access/integrations, versioned contracts, model/service/controller/repository/validator updates, and tests for core validation and persistence behavior

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C# and frontend remains Angular 21.
- Architecture: PASS. Domain entities stay in Core, orchestration and validation stay in Application, persistence stays in Infrastructure, and controllers expose DTOs.
- API-first: PASS. Contract documentation is included in [contracts/hotel-property-management.md](./contracts/hotel-property-management.md), including auth, validation, errors, and mobile compatibility notes.
- System shape: PASS. The feature stays inside the modular monolith and Angular app.
- Business rules: PASS. Duplicate checks, conditional validation, activation eligibility, number sequences, soft delete, default hotel behavior, and secret handling are backend-owned.
- Booking integrity: PASS. This feature prepares hotel setup used by booking but does not change booking confirmation or date-wise inventory rules.
- Identity/security: PASS. Backend policies enforce Admin/Owner/Manager access and property scope; menu visibility and route guards are UX aids only.
- Auditability: PASS. Default hotel changes, activation/inactivation, soft delete, staff access, integration settings, media, and number sequence changes require audit planning.
- Quality: PASS. Backend tests, OpenAPI contract coverage, Angular service/UI/validation/error tests, and build checks are planned.
- Operations: PASS. Constraint/seed verification, logging, media upload failure behavior, secret-reference handling, and rollback are addressed.

## Project Structure

### Documentation (this feature)

```text
specs/008-hotel-property-management/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- hotel-property-management.md
`-- checklists/
    `-- requirements.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       |-- HotelsController.cs
|       `-- PropertyHotelsController.cs
|-- AtithiSuite.Application/
|   |-- DTOs/
|   |   `-- Hotel/
|   |       |-- HotelPropertyDtos.cs
|   |       `-- HotelPropertyLookupDtos.cs
|   |-- Services/
|   |   |-- HotelService.cs
|   |   `-- HotelPropertyManagementService.cs
|   `-- Validators/
|       `-- Hotel/
|           |-- CreateHotelWizardRequestValidator.cs
|           |-- UpdateHotelSectionRequestValidator.cs
|           `-- HotelMediaUploadValidator.cs
|-- AtithiSuite.Core/
|   |-- Entities/
|   |   |-- Hotel.cs
|   |   |-- HotelAddress.cs
|   |   |-- HotelAmenity.cs
|   |   `-- HotelConfiguration.cs
|   `-- Interfaces/
|       |-- IHotelRepository.cs
|       `-- IHotelPropertyManagementRepository.cs
|-- AtithiSuite.Infrastructure/
|   |-- Data/
|   |   `-- AppDbContext.cs
|   |-- Persistence/
|   |   `-- Sql/
|   |       `-- Hotels/
|   |           `-- SearchPropertyHotels.sql
|   `-- Repositories/
|       |-- HotelRepository.cs
|       `-- HotelPropertyManagementRepository.cs
tests/
`-- AtithiSuite.API.Tests/
    `-- Hotels/
        |-- HotelPropertyEndpointsTests.cs
        |-- HotelPropertyValidationTests.cs
        `-- HotelPropertyTestData.cs

frontend/
`-- src/
    `-- app/
        |-- app.routes.ts
        |-- core/
        |   |-- models/
        |   |   `-- hotel-property.model.ts
        |   `-- services/
        |       |-- hotel-property.service.ts
        |       |-- hotel-media.service.ts
        |       `-- hotel-lookup.service.ts
        `-- features/
            `-- property-management/
                |-- property-management.routes.ts
                |-- property-management-shell.component.ts
                |-- hotels/
                |   |-- hotel-list.component.ts
                |   |-- hotel-wizard.component.ts
                |   |-- hotel-view.component.ts
                |   |-- hotel-edit-shell.component.ts
                |   |-- hotel-review.component.ts
                |   `-- hotel-form-sections/
                |-- media/
                |-- amenities/
                `-- staff-access/
```

```text
database/
|-- HotelTables.sql
`-- 12_HotelPropertyManagement_Constraints_And_SeedData.sql
```

**Structure Decision**: Keep existing `HotelsController` compatibility endpoints where needed, add versioned property-management endpoints for the new module, and use DTOs shaped for UI workflows rather than database-shaped payloads. Place Angular screens in a lazy `property-management` feature and reuse amenities-master list, pager, toast, empty-state, and unsaved-change patterns where practical. Add an idempotent database support script only for missing constraints, indexes, and lookup seed data discovered during implementation.

## Phase 0: Research

Research output is captured in [research.md](./research.md). No unresolved technical clarifications remain.

## Phase 1: Design & Contracts

- Data model: [data-model.md](./data-model.md)
- API and Angular contract: [contracts/hotel-property-management.md](./contracts/hotel-property-management.md)
- Validation quickstart: [quickstart.md](./quickstart.md)
- Agent context updated: [.github/copilot-instructions.md](../../.github/copilot-instructions.md)

## Post-Design Constitution Check

- Technology: PASS. Design stays within .NET 10/C# and Angular 21.
- Architecture: PASS. Controllers remain thin; application services enforce business rules; infrastructure owns persistence; Angular uses typed services and models.
- API-first: PASS. Contracts document endpoint shape, request/response fields, authorization, validation, error responses, and mobile compatibility before tasks are generated.
- System shape: PASS. No new deployable or microservice is introduced.
- Business rules: PASS. Angular validation is non-authoritative; hotel setup validation, default-hotel behavior, activation eligibility, sequence uniqueness, and secret handling are backend-owned.
- Booking integrity: PASS. No booking confirmation, pricing, availability, or inventory mutation is introduced by this plan.
- Identity/security: PASS. Admin/Owner/Manager access and property scope checks are planned on the API; raw secrets are excluded from UI and contracts.
- Auditability: PASS. Activation, inactivation, soft delete, default-hotel changes, staff access, integration, media, and numbering changes include audit planning.
- Quality: PASS. Backend and Angular tests are planned for success, validation, duplicate, authorization, conditional fields, media errors, and save consistency.
- Operations: PASS. Constraint/seed script, logging, media failure handling, secret-reference behavior, and rollback by route/menu/API disablement are documented.

## Complexity Tracking

No constitution violations or complexity exceptions are introduced by this plan.
