# Implementation Plan: Housekeeping + Maintenance Module

**Branch**: `027-housekeeping-maintenance` | **Date**: 2026-05-14 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/027-housekeeping-maintenance/spec.md`

## Summary

Implement the staff operations module that controls room readiness after checkout, room cleaning and inspection, maintenance requests, out-of-service/out-of-order blocks, date-wise inventory impact, room status history, and the Housekeeping & Maintenance admin menu. The implementation follows the existing Atithi Suite modular monolith pattern: ASP.NET Core controllers, Application DTOs/services, Core repository contracts, Infrastructure Dapper repositories with SQL Server transactions, OpenAPI-covered endpoints, Angular standalone screens/services, and focused backend/frontend tests.

## Technical Context

**Language/Version**: C# on .NET 10; Angular standalone components and typed services
**Primary Dependencies**: ASP.NET Core Web API, Dapper, SQL Server, existing authorization policies, Angular HttpClient/Forms
**Storage**: SQL Server `dbo` schema; existing `Rooms`, `RoomInventories`, `BookingRoomAssignments`, `CheckOutRecords`, and singular `RoomStatusHistory`
**Testing**: xUnit API/integration tests; Angular service/component/navigation specs
**Target Platform**: Web API plus Angular admin/staff UI; mobile-ready API contracts for future app
**Project Type**: Modular monolith web application
**Performance Goals**: Dashboard/status-board queries are hotel-scoped and filterable; room block inventory updates lock only affected room-type/date rows; task/request lists are paged
**Constraints**: Backend-owned room assignment eligibility, serializable/transactional checkout and block mutations, row-version conflict handling, audit/status-history coverage, no single collapsed room status field
**Scale/Scope**: MVP includes dashboard, checkout task auto-create, cleaning task actions, inspection/fail inspection, maintenance request creation/status updates, room blocks with inventory updates, status board, room status history, and admin menu updates; excludes mobile app, shift scheduling, photo proof, QR scanning, technician routing, SLA escalation, and productivity analytics

## Constitution Check

GATE: PASS before Phase 0 research. Re-check after Phase 1 design: PASS.

- Technology: PASS - .NET 10 API and Angular admin UI remain the implementation targets.
- Architecture: PASS - API controllers expose DTO contracts, Application services own orchestration/validation, Core defines repository contracts, Infrastructure owns Dapper/SQL Server persistence.
- API-first: PASS - all new housekeeping, maintenance, room block, and status-history endpoints are documented in [contracts/housekeeping-maintenance.md](./contracts/housekeeping-maintenance.md) with auth/error behavior.
- System shape: PASS - implemented inside the existing modular monolith; no microservice split.
- Business rules: PASS - room assignment eligibility, cleaning transitions, maintenance transitions, inventory blocking, and checkout task creation are backend enforced.
- Booking integrity: PASS - room blocks mutate existing date-wise `RoomInventories` in transactions and preserve `BookedRooms + BlockedRooms <= TotalRooms`.
- Identity/security: PASS - endpoints use staff/manager/admin roles plus explicit housekeeping, maintenance, room block, and history permissions; no new secrets.
- Auditability: PASS - room status changes are written to existing `RoomStatusHistory`, with compatibility extensions planned for source transaction metadata.
- Quality: PASS - plan includes acceptance criteria, backend API/transaction tests, OpenAPI assertions, Angular service/UI/navigation tests, and focused inventory/status rule tests.
- Operations: PASS - SQL migration impact, indexes, monitoring signals, and rollback/transaction behavior are documented.

## Project Structure

### Documentation

```text
specs/027-housekeeping-maintenance/
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   |-- housekeeping-maintenance.md
```

### Source Code

```text
src/
|-- AtithiSuite.API/
|   |-- Controllers/HousekeepingController.cs
|   |-- Controllers/MaintenanceController.cs
|   |-- Controllers/RoomBlocksController.cs
|   |-- Controllers/RoomStatusController.cs
|   |-- Program.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Housekeeping/HousekeepingDtos.cs
|   |-- Services/HousekeepingService.cs
|   |-- Services/MaintenanceService.cs
|   |-- Services/RoomBlockService.cs
|   |-- Services/RoomStatusService.cs
|-- AtithiSuite.Core/
|   |-- Interfaces/IHousekeepingRepository.cs
|   |-- Interfaces/IMaintenanceRepository.cs
|   |-- Interfaces/IRoomBlockRepository.cs
|   |-- Interfaces/IRoomStatusRepository.cs
|-- AtithiSuite.Infrastructure/
|   |-- DependencyInjection.cs
|   |-- Persistence/Sql/Booking/company-standard-booking-tables.sql
|   |-- Repositories/HousekeepingRepository.cs
|   |-- Repositories/MaintenanceRepository.cs
|   |-- Repositories/RoomBlockRepository.cs
|   |-- Repositories/RoomStatusRepository.cs

frontend/src/app/
|-- core/models/housekeeping-maintenance.model.ts
|-- core/services/housekeeping-maintenance.service.ts
|-- features/housekeeping-maintenance/
|   |-- housekeeping-dashboard-page.component.ts
|   |-- room-cleaning-tasks-page.component.ts
|   |-- room-status-board-page.component.ts
|   |-- maintenance-requests-page.component.ts
|   |-- out-of-service-page.component.ts
|   |-- room-status-history-page.component.ts
|-- shared/navigation/masters-setup-menu.config.ts

tests/
|-- AtithiSuite.API.Tests/Housekeeping/HousekeepingOpenApiTests.cs
|-- AtithiSuite.API.Tests/Housekeeping/HousekeepingTaskEndpointsTests.cs
|-- AtithiSuite.API.Tests/Housekeeping/MaintenanceRequestEndpointsTests.cs
|-- AtithiSuite.API.Tests/Housekeeping/RoomBlockInventoryTests.cs
|-- AtithiSuite.API.Tests/NewReservation/CheckoutControllerEndpointsTests.cs
```

**Structure Decision**: Use the existing feature-layer pattern and keep housekeeping, maintenance, room blocks, and status history as separate services/controllers while sharing one Angular feature area and one DTO/model file for the module.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | N/A |
