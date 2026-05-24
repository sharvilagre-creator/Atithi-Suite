# Implementation Plan: Production Readiness + System Hardening Module

**Branch**: `036-production-readiness-hardening` | **Date**: 2026-05-22 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/036-production-readiness-hardening/spec.md`

## Summary

Harden Atithi Suite for go-live by adding a production-readiness module that standardizes authorization coverage, audit logging, API error envelopes, structured logging, concurrency protection, background job operations, health checks, OpenAPI grouping, database constraints/indexes, file protection, end-to-end validation, UAT/deployment checklists, and support administration tools. The implementation stays inside the existing ASP.NET Core/Angular modular monolith, reuses current permission/JWT/OpenAPI/Serilog/Dapper patterns, and adds additive SQL, API, Angular, and test coverage rather than replacing working business modules.

## Technical Context

**Language/Version**: C# on .NET 10 for backend; Angular 21 with TypeScript 5.9 for frontend  
**Primary Dependencies**: ASP.NET Core Web API, JWT bearer auth, dynamic permission policies, FluentValidation, Swashbuckle/OpenAPI, Serilog/Seq, Dapper, EF Core mappings where already used, SQL Server, hosted `BackgroundService`, Angular standalone components, Angular guards/interceptors/services, RxJS  
**Storage**: SQL Server `AtithiSuite_V1` with additive hardening script under `src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/`; existing `AuditLogs`, permissions, notification, identity, booking, payment, folio, invoice, room, and maintenance tables are extended or constrained without destructive replacement  
**Testing**: xUnit API/integration/OpenAPI/repository/security/concurrency tests; SQL script assertion tests; Angular service/route/component/error-state specs; CI commands `dotnet test`, `npm run build`, `npm run test`, database migration validation, security scan, and smoke tests  
**Target Platform**: Production-ready ASP.NET Core API plus Angular admin/owner/support UI; future mobile clients consume the same OpenAPI-documented API  
**Project Type**: Modular monolith web application with API, Angular frontend, SQL Server database, and hosted background workers  
**Performance Goals**: Server-paged operational screens; p95 under 500 ms for standard list/search pages at target seed volume; p95 under 2 s for heavy dashboards/reports; background job dashboard under 1 s for current status; no full-table scans on required high-volume filters  
**Constraints**: No microservice split; no domain entities in API responses; backend owns booking/payment/inventory/business rules; public/customer/webhook endpoints are rate-limited; private files are never served through unauthenticated static paths; production secrets remain environment/secret-store configured; changes are additive and rollback-safe  
**Scale/Scope**: Production hardening for at least 10 hotels, 1,000 rooms, 100,000 bookings, 200,000 payments, 100,000 invoices, 500,000 folio charges, and 1,000,000 notifications, including full support/admin operations and go-live checklists

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C# and frontend remains Angular 21.
- Architecture: PASS. API controllers expose DTOs; Application services own orchestration, validation, and authorization decisions; Core defines interfaces/entities; Infrastructure owns SQL Server/Dapper/worker/provider implementations.
- API-first: PASS. New health, audit, error-log, background-job, support operation, and readiness endpoints are documented in [contracts/production-readiness-api.md](./contracts/production-readiness-api.md), including auth and standard errors.
- System shape: PASS. The feature extends the modular monolith; no microservices, external job server, or broker are required for MVP.
- Business rules: PASS. Booking, pricing, cancellation, payment, inventory, status, refund, and file-access decisions remain backend-owned.
- Booking integrity: PASS. The plan explicitly requires SQL transactions, row versions, unique indexes, and idempotency for booking, inventory, assignment, invoice, receipt, payment, folio, and maintenance conflicts.
- Identity/security: PASS. Uses existing JWT and dynamic permission-policy foundation, adds explicit permission catalog coverage, hotel/customer ownership checks, production CORS, rate limiting, webhook validation, token/OTP/password hardening, and private-file authorization.
- Auditability: PASS. The plan expands audit coverage for booking, pricing, inventory, payment, permission, provider, file, login/logout, export, print, download, and support actions.
- Quality: PASS. Acceptance criteria, backend tests, SQL tests, OpenAPI tests, Angular tests, security/concurrency tests, performance smoke tests, E2E scenarios, UAT checklists, and CI/CD gates are planned.
- Operations: PASS. Includes centralized structured logging, health/readiness/liveness endpoints, background job registry/dashboard, deployment readiness, backups, monitoring, rollback, and support operations.

**Gate Result**: PASS before Phase 0 research and PASS after Phase 1 design.

## Project Structure

### Documentation

```text
specs/036-production-readiness-hardening/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- uat-go-live-checklist.md
|-- contracts/
|   |-- production-readiness-api.md
```

### Source Code

```text
src/
|-- AtithiSuite.API/
|   |-- Auth/PermissionAuthorization.cs
|   |-- Controllers/SystemAdministrationController.cs
|   |-- Controllers/SystemHealthController.cs
|   |-- Filters/ValidationFilter.cs
|   |-- Middleware/ExceptionMiddleware.cs
|   |-- Program.cs
|-- AtithiSuite.Application/
|   |-- DTOs/SystemAdministration/ProductionReadinessDtos.cs
|   |-- Services/ProductionReadinessService.cs
|   |-- Services/AuditLogService.cs
|   |-- Services/SystemHealthService.cs
|   |-- Services/BackgroundJobAdminService.cs
|-- AtithiSuite.Core/
|   |-- Entities/ProductionReadinessEntities.cs
|   |-- Interfaces/IProductionReadinessRepository.cs
|   |-- Interfaces/IAuditLogRepository.cs
|   |-- Interfaces/IBackgroundJobRepository.cs
|-- AtithiSuite.Infrastructure/
|   |-- BackgroundJobs/
|   |-- Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
|   |-- Repositories/ProductionReadinessRepository.cs
|   |-- Repositories/AuditLogRepository.cs
|   |-- Repositories/BackgroundJobRepository.cs

frontend/src/app/
|-- core/models/production-readiness.model.ts
|-- core/services/production-readiness.service.ts
|-- features/system-administration/
|   |-- system-administration.routes.ts
|   |-- system-administration-shell.component.ts
|   |-- audit-logs-page.component.ts
|   |-- error-logs-page.component.ts
|   |-- background-jobs-page.component.ts
|   |-- failed-notifications-page.component.ts
|   |-- failed-payments-page.component.ts
|   |-- inventory-tools-page.component.ts
|   |-- data-recalculation-tools-page.component.ts
|   |-- system-health-page.component.ts
|-- shared/navigation/masters-setup-menu.config.ts

tests/
|-- AtithiSuite.API.Tests/ProductionReadiness/
|   |-- ProductionReadinessOpenApiTests.cs
|   |-- ProductionReadinessSecurityTests.cs
|   |-- ProductionReadinessSqlScriptTests.cs
|   |-- ProductionReadinessConcurrencyTests.cs
|   |-- ProductionReadinessHealthTests.cs
|   |-- ProductionReadinessSupportOperationsTests.cs
|   |-- ProductionReadinessE2ETests.cs
```

**Structure Decision**: Add a `System Administration` feature area and backend module while keeping the current API/Application/Core/Infrastructure layering. Cross-cutting middleware changes stay in API, hardening data access stays in Infrastructure with Dapper/stored procedures, and Angular receives typed services plus a feature route group under admin-only navigation.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | N/A |

## Phase 8 Residual Risks and Deferred Integrations

- Live email, SMS, WhatsApp, payment, and storage provider credentials are intentionally configuration-driven. Production values must come from the environment secret store; `appsettings.json` only carries placeholders and local defaults.
- Payment and notification webhook routes plus signature-validation abstractions are in place, but final provider-specific headers, timestamp skew rules, and reconciliation behavior must be verified with each live provider during UAT.
- File policy enforcement covers visibility, extension, content type, size, and secure-download abstraction. Antivirus/malware scanning remains a provider integration point and must be enabled or explicitly waived before private document uploads go live.
- The CI/CD readiness workflow includes Docker, dependency security, SQL, and smoke-test gates, but Docker build and deployed smoke checks depend on the final hosting target and may require checklist evidence or a waiver if infrastructure is not yet available.
- Performance smoke coverage documents target volumes and required indexes. Real p95 timings still need to be captured in QA/UAT with representative data and recorded on the readiness checklist.
- Angular build succeeds with existing budget warnings for initial bundle size and several pre-existing component stylesheets. These are not functional blockers for Phase 8, but should be tracked as a separate frontend optimization item.
- The default full Angular spec configuration still includes unrelated legacy specs outside System Administration. Phase 8 uses `tsconfig.system-admin.spec.json` for the affected production-readiness lane until those unrelated specs are repaired.
- UAT/go-live approval is tracked in [uat-go-live-checklist.md](./uat-go-live-checklist.md) and must be mirrored into a System Administration readiness checklist run before production approval.
