# Implementation Plan: Reports + Dashboard Module

**Branch**: `028-reports-dashboard` | **Date**: 2026-05-15 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/028-reports-dashboard/spec.md`

## Summary

Implement the reporting and dashboard management layer for Atithi Suite as a read-only, stored-procedure-backed module. The MVP delivers front desk, management, revenue, housekeeping, and maintenance dashboard APIs plus company-standard report metadata, report execution, export history tracking, responsive Angular dashboard/report screens, OpenAPI coverage, and focused tests. The full long-tail report catalog is represented in metadata and contracts, while detailed implementation starts with the MVP reports called out in the spec.

## Technical Context

**Language/Version**: C# on .NET 10; Angular standalone components and typed services
**Primary Dependencies**: ASP.NET Core Web API, Dapper, SQL Server stored procedures, existing JWT authorization policies, Angular HttpClient/Forms
**Storage**: SQL Server `dbo` schema with existing booking, room inventory, invoice, payment, housekeeping, and maintenance tables; new reporting metadata/export tables
**Testing**: xUnit API/OpenAPI tests; Angular service/component/navigation build validation
**Target Platform**: Web API plus Angular admin/staff UI; mobile-ready API contracts for future app
**Project Type**: Modular monolith web application
**Performance Goals**: Dashboard summary procedures stay hotel/date scoped; report detail procedures use server-side pagination; dashboard values are safe to cache later for 1-15 minutes by dashboard type
**Constraints**: Reports are read-only against operational data; data retrieval uses stored procedures; financial reports use invoice snapshots; date filters use hotel business date semantics; Angular is not authoritative for report formulas
**Scale/Scope**: MVP includes dashboards for front desk, management, revenue, housekeeping, and maintenance; reports for booking, arrival, departure, in-house, cancellation, no-show, daily occupancy, payment collection, balance due, invoice, tax, housekeeping task, and maintenance request; export history is tracked but binary Excel/PDF rendering can be expanded later

## Constitution Check

GATE: PASS before Phase 0 research. Re-check after Phase 1 design: PASS.

- Technology: PASS - .NET 10 API and Angular admin UI remain the implementation targets.
- Architecture: PASS - API controllers expose DTO contracts, Application services own validation/mapping, Core defines repository contracts, Infrastructure owns Dapper/stored procedure calls.
- API-first: PASS - dashboard/report endpoints are documented in [contracts/reports-dashboard.md](./contracts/reports-dashboard.md) with roles and error behavior.
- System shape: PASS - implemented inside the existing modular monolith; no microservice split.
- Business rules: PASS - KPI, revenue, occupancy, collection, and export tracking rules are backend owned.
- Booking integrity: PASS - reports do not mutate inventory or bookings; occupancy uses existing date-wise inventory.
- Identity/security: PASS - endpoints use admin/manager/staff/accounts roles and new dashboard/report/export policies; no new secrets.
- Auditability: PASS - operational data is read-only; report export history captures requested report, filters, format, requester, and status.
- Quality: PASS - plan includes acceptance criteria, OpenAPI tests, service/repository tests where practical, Angular service/UI validation, and build checks.
- Operations: PASS - database script covers metadata/export tables, optional summary table, stored procedures, indexes, monitoring notes, and rollback.

## Project Structure

### Documentation

```text
specs/028-reports-dashboard/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   |-- reports-dashboard.md
|-- tasks.md
```

### Source Code

```text
src/
|-- AtithiSuite.API/
|   |-- Controllers/ReportsDashboardController.cs
|   |-- Program.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Reports/ReportsDashboardDtos.cs
|   |-- Services/ReportsDashboardService.cs
|-- AtithiSuite.Core/
|   |-- Interfaces/IReportsDashboardRepository.cs
|-- AtithiSuite.Infrastructure/
|   |-- DependencyInjection.cs
|   |-- Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql
|   |-- Repositories/ReportsDashboardRepository.cs

frontend/src/app/
|-- core/models/reports-dashboard.model.ts
|-- core/services/reports-dashboard.service.ts
|-- features/reports-dashboard/
|   |-- dashboard-page.component.ts
|   |-- report-workbench-page.component.ts
|-- app.routes.ts
|-- shared/navigation/masters-setup-menu.config.ts
|-- features/admin/admin-feature.config.ts

tests/
|-- AtithiSuite.API.Tests/Reports/ReportsDashboardOpenApiTests.cs
```

**Structure Decision**: Use a dedicated Reports Dashboard module across API/Application/Core/Infrastructure and a single Angular feature area. Keep dashboard/report retrieval stored-procedure-backed while preserving existing checkout, payment, housekeeping, and maintenance services unchanged.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | N/A |
