# Implementation Plan: Source Channel Masters

**Branch**: `014-source-channel-masters` | **Date**: 2026-05-08 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/014-source-channel-masters/spec.md`

## Summary

Build a Source & Channels setup workspace with two Room Setup-style tabs for Booking Source Master and Travel Agent / OTA Master. The implementation adds backend-owned validation and soft-delete behavior for `BookingSources` and `TravelAgents`, expands the existing SQL value checks and missing optional fields required by the spec, exposes mobile-compatible `/api/v1` contracts, and adds a lazy Angular feature using the existing setup shell, list, modal, filter, pager, and error-state patterns.

## Technical Context

**Language/Version**: C# on .NET 10; TypeScript 5.9 with Angular 21  
**Primary Dependencies**: ASP.NET Core Web API, EF Core SQL Server, Swashbuckle/OpenAPI, Angular Router, Angular template forms or reactive forms consistent with nearby setup pages, Angular HttpClient, RxJS, existing Room Setup/Amenities Master UI styles and pager/empty-state components  
**Storage**: SQL Server `BookingSources` and `TravelAgents`; planned idempotent support script for requested value sets, `TravelAgents.Remarks`, commission constraints, and seed data updates where the existing schema is narrower than the spec  
**Testing**: `dotnet build`; backend integration tests under `tests/AtithiSuite.API.Tests`; OpenAPI contract tests; Angular service, route, shell, list, form validation, delete, empty/error state tests; `npm run build`; `npm test`  
**Target Platform**: Atithi Suite API and Angular admin/owner web frontend, with mobile-compatible API contracts  
**Project Type**: Web application plus versioned API in the existing modular monolith  
**Performance Goals**: List search/filter/paging returns results or an empty state within 2 seconds under normal setup data volumes; add/edit/delete operations complete with clear feedback without losing entered form data  
**Constraints**: Backend is authoritative for required fields, duplicate code checks, value sets, commission/payment validation, property scope, and soft-delete rules; Angular validation mirrors backend rules only for usability; no microservice split; no hard delete for records with historical references; OpenAPI must document new `/api/v1` source/channel contracts  
**Scale/Scope**: Two setup tabs, booking source and travel agent/OTA list/add/edit/delete flows, value-set lookup support, schema support script, navigation activation, API contracts, backend tests, and Angular tests

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C# and frontend remains Angular.
- Architecture: PASS. Source/channel business rules live in application services; API controllers expose DTOs and do not return domain entities.
- API-first: PASS. Contract documentation is included in [contracts/source-channel-masters.md](./contracts/source-channel-masters.md), including auth, validation, errors, and mobile compatibility notes.
- System shape: PASS. The feature stays inside the modular monolith and Angular app.
- Business rules: PASS. Duplicate validation, value-set enforcement, commission rules, property scoping, and soft delete are backend-owned.
- Booking integrity: PASS. This feature classifies bookings and channel partners but does not mutate booking confirmation, pricing, availability, or date-wise inventory.
- Identity/security: PASS. Backend policies enforce setup access and property scope; menu visibility and route guards are UX aids only.
- Auditability: PASS. Source/channel mutations that can affect booking classification, commission defaults, external mappings, or settlement handling require audit logging.
- Quality: PASS. Backend integration tests, OpenAPI contract coverage, Angular service/UI/validation/error tests, and build checks are planned.
- Operations: PASS. Database support script, rollback strategy, logging, and failure consistency are addressed.

## Project Structure

### Documentation (this feature)

```text
specs/014-source-channel-masters/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- source-channel-masters.md
`-- checklists/
    `-- requirements.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       `-- SourceChannelsController.cs
|-- AtithiSuite.Application/
|   |-- DTOs/
|   |   `-- SourceChannels/
|   |-- Services/
|   |   `-- SourceChannelService.cs
|   `-- Validators/
|       `-- SourceChannels/
|-- AtithiSuite.Core/
|   |-- Entities/
|   |   `-- SourceChannelEntities.cs
|   `-- Interfaces/
|       `-- ISourceChannelRepository.cs
|-- AtithiSuite.Infrastructure/
|   |-- Data/
|   |   `-- AppDbContext.cs
|   `-- Repositories/
|       `-- SourceChannelRepository.cs
tests/
`-- AtithiSuite.API.Tests/
    `-- SourceChannels/

frontend/
`-- src/
    `-- app/
        |-- app.routes.ts
        |-- core/
        |   |-- models/
        |   |   `-- source-channel.model.ts
        |   `-- services/
        |       `-- source-channel.service.ts
        |-- features/
        |   `-- source-channels/
        |       |-- source-channels.routes.ts
        |       |-- source-channels-shell.component.ts
        |       |-- booking-source-page.component.ts
        |       `-- travel-agent-page.component.ts
        `-- shared/
            `-- navigation/
                `-- masters-setup-menu.config.ts
```

```text
database/
|-- hotel_booking_master_tables.sql
|-- hotel_booking_master_tables_seedData.sql
|-- booking_sources_optional_fields.sql
`-- source_channels_master_support.sql
```

**Structure Decision**: Implement backend rules in a dedicated source/channel application service and repository, expose versioned DTO-based API endpoints, and place Angular screens in a lazy `source-channels` feature that reuses Room Setup/Amenities Master visual conventions. Add an idempotent database support script rather than relying on the historical schema file alone, because current SQL checks do not cover all requested values.

## Phase 0: Research

Research output is captured in [research.md](./research.md). No unresolved technical clarifications remain.

## Phase 1: Design & Contracts

- Data model: [data-model.md](./data-model.md)
- API and Angular contract: [contracts/source-channel-masters.md](./contracts/source-channel-masters.md)
- Validation quickstart: [quickstart.md](./quickstart.md)
- Agent context updated: [.github/copilot-instructions.md](../../.github/copilot-instructions.md)

## Post-Design Constitution Check

- Technology: PASS. Design stays within .NET 10/C# and Angular 21.
- Architecture: PASS. Controllers remain thin; application services enforce source/channel rules; infrastructure owns persistence; Angular uses typed services and models.
- API-first: PASS. Contracts document endpoint shape, request/response fields, authorization, validation, and errors before tasks are generated.
- System shape: PASS. No new deployable or microservice is introduced.
- Business rules: PASS. Angular-side validation is non-authoritative; duplicate, commission, value-set, property-scope, and delete rules are backend-owned.
- Booking integrity: PASS. No booking confirmation, inventory, availability, payment, or pricing mutation is introduced.
- Identity/security: PASS. Admin/Owner/Manager setup access and property scope checks are planned on the API.
- Auditability: PASS. Master changes with booking classification, commission, external mapping, or settlement impact include audit planning.
- Quality: PASS. Backend and Angular tests are planned for success, validation, duplicate, authorization, paging/filtering, error handling, and soft-delete flows.
- Operations: PASS. Migration/support script, rollback, logging, and consistency behavior are documented.

## Complexity Tracking

No constitution violations or complexity exceptions are introduced by this plan.
