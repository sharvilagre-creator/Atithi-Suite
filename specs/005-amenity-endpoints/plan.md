# Implementation Plan: Amenity Management Endpoints

**Branch**: `005-amenity-endpoints` | **Date**: 2026-05-02 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/005-amenity-endpoints/spec.md`

## Summary

Add versioned API endpoints for amenity category master data, amenity master data, hotel amenity assignments, and room-type amenity assignments. The implementation uses the existing ASP.NET Core Web API and EF Core `AppDbContext` over the normalized amenity tables already present in `09_AtithiSuite Schema.sql`.

## Technical Context

**Language/Version**: C# on .NET 10  
**Primary Dependencies**: ASP.NET Core Web API, Entity Framework Core, Swashbuckle/OpenAPI  
**Storage**: Existing SQL Server tables: `AmenityCategories`, `Amenities`, `HotelAmenities`, `RoomTypeAmenities`, plus existing hotel and room type tables  
**Testing**: `dotnet build`; planned controller/integration tests for success, validation, duplicate, and replace flows  
**Target Platform**: Atithi Suite backend API  
**Project Type**: Web service in a modular monolith  
**Performance Goals**: Standard master-data operations return promptly for hotel setup screens; list responses are ordered and filterable  
**Constraints**: No schema migration; preserve soft-delete behavior; do not introduce microservices; keep mobile-compatible API paths under `/api/v1`  
**Scale/Scope**: 10 endpoints across amenity master, hotel amenity assignment, and room-type amenity assignment

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend uses ASP.NET Core Web API on .NET 10/C#.
- Architecture: PASS WITH NOTE. The implementation follows current repository convention by placing DTOs beside the controller; a later Contracts layer refactor can move them without changing behavior.
- API-first: PASS. Endpoints are exposed through Swagger/OpenAPI and documented in [contracts/amenity-api.md](./contracts/amenity-api.md).
- System shape: PASS. Modular monolith remains unchanged.
- Business rules: PASS. Amenity assignment compatibility is enforced in the backend.
- Booking integrity: PASS. Feature does not change booking, availability, or date-wise inventory.
- Identity/security: PASS WITH NOTE. Existing API auth conventions are preserved; role-based hardening should be added before production exposure.
- Auditability: PASS WITH NOTE. Amenity configuration is not booking/pricing/payment/inventory, but assignment changes should receive audit logging in production hardening.
- Quality: PASS WITH NOTE. Build verification passes; automated backend tests are planned.
- Operations: PASS. No database migration is required; rollback is controller removal.

## Project Structure

### Documentation (this feature)

```text
specs/005-amenity-endpoints/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
`-- contracts/
    `-- amenity-api.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       `-- AmenityMasterController.cs
|-- AtithiSuite.Core/
|   `-- Entities/
|       |-- Amenity.cs
|       |-- AmenityConfiguration.cs
|       `-- HotelAmenity.cs
`-- AtithiSuite.Infrastructure/
    `-- Data/
        `-- AppDbContext.cs

database/
`-- 09_AtithiSuite Schema.sql
```

**Structure Decision**: Implement the feature as a versioned API controller in the existing API project, using the existing EF Core context and normalized amenity entities. No new project, module, database table, or migration is introduced.

## Phase 0: Research

Research output is captured in [research.md](./research.md). No unresolved technical clarifications remain.

## Phase 1: Design & Contracts

- Data model: [data-model.md](./data-model.md)
- API contract: [contracts/amenity-api.md](./contracts/amenity-api.md)
- Validation quickstart: [quickstart.md](./quickstart.md)
- Agent context updated: [.github/copilot-instructions.md](../../.github/copilot-instructions.md)

## Post-Design Constitution Check

- Technology: PASS. Plan stays within ASP.NET Core Web API on .NET 10/C#.
- Architecture: PASS WITH NOTE. Current implementation keeps API DTOs local to the controller; future cleanup can promote shared DTOs to a Contracts/Application namespace.
- API-first: PASS. Contract document names paths, payloads, responses, validation, and Swagger locations.
- System shape: PASS. Modular monolith is preserved.
- Business rules: PASS. Backend validates amenity level compatibility for assignment targets.
- Booking integrity: PASS. No booking behavior is changed.
- Identity/security: PASS WITH NOTE. Authorization hardening remains a follow-up before production use.
- Auditability: PASS WITH NOTE. No required audit category is changed; production audit for configuration changes is recommended.
- Quality: PASS WITH NOTE. Build passes; tests should be added in the tasks phase.
- Operations: PASS. No migration; simple rollback.

## Complexity Tracking

No constitution violations or complexity exceptions are introduced by this plan.
