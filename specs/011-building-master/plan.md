# Implementation Plan: Building Master in Hotel Wizard

**Branch**: `009-hotel-operational-settings` | **Date**: 2026-05-06 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/011-building-master/spec.md`

## Summary

Add a Building Master tab to the Add/Edit Hotel wizard after Amenities & Media. The tab lets Admin/Owner/Manager users add, edit, delete, list, validate, and persist hotel building/wing rows using the existing `Buildings` data store so downstream floor and room setup can reference structured building records.

The implementation extends the existing hotel wizard aggregate payload rather than introducing a separate top-level menu for this release. Backend validation remains authoritative, Angular mirrors validation for usability, and deleted rows are soft-deleted/inactivated to preserve dependent setup data.

## Technical Context

**Language/Version**: C#/.NET 10 backend, Angular 21 frontend, TypeScript 5.9  
**Primary Dependencies**: ASP.NET Core Web API, EF Core, FluentValidation, Angular Forms, RxJS, existing Atithi Suite services/components  
**Storage**: Existing SQL Server/InMemory-test mapped `Buildings` table through EF Core; no new table required  
**Testing**: xUnit API integration tests, Angular build and component/service tests where applicable  
**Target Platform**: Browser-based Angular property-management UI backed by ASP.NET Core API  
**Project Type**: Web application with API backend and Angular frontend  
**Performance Goals**: Building tab interactions complete immediately for normal hotel setup sizes; hotel save remains within existing property-management response expectations  
**Constraints**: Reuse existing Add/Edit Hotel wizard styling and payload shape; preserve Clean Architecture boundaries; do not hard-delete building data that may be referenced by floors/rooms  
**Scale/Scope**: One wizard tab, one existing entity/table, hotel-scoped create/update/delete/list behavior, API contract/model/validation updates, targeted tests

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Plan uses ASP.NET Core Web API on .NET 10/C# and Angular.
- Architecture: PASS. Domain entity remains in Core, orchestration/DTOs/validation in Application, persistence mapping in Infrastructure, API serialization in API, UI in Angular.
- API-first: PASS WITH ACTION. The hotel wizard API contract changes to include `buildings`; OpenAPI schemas are generated from controller models and the contract artifact documents request/response/error expectations.
- System shape: PASS. Modular monolith remains unchanged.
- Business rules: PASS. Building code uniqueness, normalization, required fields, and soft-delete behavior are enforced in the backend.
- Booking integrity: PASS. Feature does not change booking confirmation, availability, pricing, payment, or inventory reservation logic.
- Identity/security: PASS. Existing property-management authorization roles apply; no secrets or auth storage changes.
- Auditability: PASS WITH FOLLOW-UP. Building changes are property inventory setup changes and should be included in future audit-log work; no audit subsystem exists in this slice.
- Quality: PASS. Plan includes backend integration tests, Angular build validation, and targeted UI/model validation coverage.
- Operations: PASS. No schema migration is required for the table; rollback is reverting payload/UI handling while leaving existing Buildings rows intact.

## Project Structure

### Documentation (this feature)

```text
specs/011-building-master/
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   |-- hotel-building-master.md
|-- checklists/
|   |-- requirements.md
|-- spec.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.Core/
|   |-- Entities/
|       |-- Hotel.cs
|       |-- RoomSetupEntities.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Hotel/HotelPropertyDtos.cs
|   |-- Services/HotelPropertyManagementService.cs
|   |-- Validators/Hotel/CreateHotelWizardRequestValidator.cs
|-- AtithiSuite.Infrastructure/
|   |-- Data/AppDbContext.cs
|-- AtithiSuite.API/
|   |-- Program.cs

frontend/
|-- src/app/core/models/hotel-property.model.ts
|-- src/app/features/property-management/hotels/
|   |-- hotel-wizard.component.ts
|   |-- hotel-wizard.component.css

tests/
|-- AtithiSuite.API.Tests/Hotels/
|   |-- HotelPropertyBuildingEndpointsTests.cs
```

**Structure Decision**: Use the existing web application structure and the current Hotel Property Management aggregate because Building Master is a tab in the Add/Edit Hotel wizard, not a separate bounded module for this release.

## Complexity Tracking

No constitution violations require justification.

## Phase 0: Research

Research is captured in [research.md](./research.md). All technical unknowns are resolved.

## Phase 1: Design And Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/hotel-building-master.md](./contracts/hotel-building-master.md)
- [quickstart.md](./quickstart.md)

## Post-Design Constitution Check

- PASS. The selected design uses existing architecture layers and the existing `Buildings` data store.
- PASS. API contract is documented and mobile-compatible because the hotel wizard payload is explicit and typed.
- PASS. Backend validation remains authoritative; Angular validation is a usability mirror only.
- PASS WITH FOLLOW-UP. Audit logging for property setup changes should be added when the platform audit subsystem is implemented.
