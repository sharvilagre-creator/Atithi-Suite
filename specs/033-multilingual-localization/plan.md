# Implementation Plan: Multilingual Localization

**Branch**: `033-multilingual-localization` | **Date**: 2026-05-18 | **Spec**: `specs/033-multilingual-localization/spec.md`  
**Input**: Feature specification from `/specs/033-multilingual-localization/spec.md`

## Summary

Implement English and Marathi localization through a hybrid architecture: Angular runtime translation resources for static UI text, ASP.NET Core `.resx` resources for API/system/validation messages, SQL Server translation tables for hotel content and master-data display values, and language-aware templates for notifications, reports, invoices, receipts, and vouchers. `en-IN` is the default/fallback culture and `mr-IN` is the initial additional supported culture.

## Technical Context

**Language/Version**: C# on .NET 10; Angular 21 with TypeScript 5.9; SQL Server T-SQL  
**Primary Dependencies**: ASP.NET Core localization middleware, `IStringLocalizer`, FluentValidation, Swashbuckle/OpenAPI, Dapper repositories/stored procedures, EF Core mappings where already used, Angular standalone services/interceptors/pipes, JSON translation assets  
**Storage**: SQL Server `AtithiSuite_V1` additive localization tables; backend `.resx` files; Angular `src/assets/i18n/*.json` files; generated document/report label resources  
**Testing**: xUnit backend tests; stored-procedure/repository tests; Angular Jest/Karma-style component/service tests; OpenAPI route/header assertions; build verification with `dotnet test` and Angular build/test  
**Target Platform**: ASP.NET Core API, Angular browser admin/customer website, future mobile clients using the same API  
**Project Type**: Web application with API, frontend, documents, reports, and notifications  
**Performance Goals**: Localized master/menu lookups use indexed joins and cache keys by language/scope; missing translation logging does not block user responses; no N+1 translation lookup in public search/list APIs  
**Constraints**: Default/fallback `en-IN`; supported `en-IN` and `mr-IN`; all translated DB text uses Unicode SQL types; transaction status/code values remain stable/internal; frontend cannot own booking/pricing/payment rules; Marathi labels must not break responsive layouts or PDFs  
**Scale/Scope**: Cross-cutting localization across master/setup modules, booking/payment/check-in/checkout/folio/housekeeping/maintenance transactions, reports, notifications, customer website, and mobile-ready APIs

## Constitution Check

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular; mobile consumes the same API.
- Architecture: PASS. API culture resolution and controllers stay in API; application services orchestrate localized DTOs; infrastructure owns SQL/resource lookups; contracts expose DTOs, not domain entities.
- API-first: PASS. Language headers, localized responses, admin translation endpoints, and fallback behavior are documented in OpenAPI contracts.
- System shape: PASS. Modular monolith remains; no microservices.
- Business rules: PASS. Booking, pricing, cancellation, payment, inventory, and availability rules remain backend-owned. Localization only changes display text/content.
- Booking integrity: PASS. No change to date-wise inventory or booking concurrency; localized booking flows reuse existing backend rules.
- Identity/security: PASS. Language preference updates are scoped to authenticated user/customer; public localization endpoints reveal only active supported languages and public content.
- Auditability: PASS. Translation management changes for public/master/template/document labels are auditable with actor, target, language, and before/after values where safe.
- Quality: PASS. Backend, OpenAPI, Angular, fallback, missing translation, document/report, and notification tests are planned.
- Operations: PASS. Additive SQL migration, cache invalidation, monitoring, and rollback by disabling Marathi selection are planned.

## Project Structure

```text
src/
  AtithiSuite.API/
    Controllers/
    Filters/
    Middleware/
    Resources/
  AtithiSuite.Application/
    DTOs/Localization/
    Services/
    Validators/
  AtithiSuite.Core/
    Interfaces/
  AtithiSuite.Infrastructure/
    Persistence/Sql/Localization/
    Repositories/

frontend/
  src/
    assets/i18n/
    app/
      core/http/
      core/services/
      shared/pipes/
      shared/components/
      features/localization/

tests/
  AtithiSuite.API.Tests/
    Localization/

specs/033-multilingual-localization/
  plan.md
  research.md
  data-model.md
  quickstart.md
  contracts/
    multilingual-localization-api.md
  tasks.md
```

**Structure Decision**: Use the existing Clean Architecture/API/Application/Core/Infrastructure/Angular layout. Localization is a cross-cutting module with additive API endpoints, application DTOs/services, infrastructure SQL/repositories, frontend runtime translation services, and focused tests.

## Phase 0 Research Decisions

See `specs/033-multilingual-localization/research.md`.

## Phase 1 Design Outputs

- Data model: `specs/033-multilingual-localization/data-model.md`
- API contracts: `specs/033-multilingual-localization/contracts/multilingual-localization-api.md`
- Quickstart: `specs/033-multilingual-localization/quickstart.md`
- Agent context: `.github/copilot-instructions.md` updated to reference this plan

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | N/A |

## Post-Design Constitution Check

- Technology: PASS. Design uses the existing .NET 10, Angular 21, SQL Server stack.
- Architecture: PASS. Resource lookup, translation repositories, DTO mapping, and frontend services stay within existing boundaries.
- API-first: PASS. Contracts define language headers, endpoints, schemas, fallback fields, auth, and errors.
- System shape: PASS. No service split.
- Business rules: PASS. Localization decorates display content only; core transaction rules stay backend-owned.
- Booking integrity: PASS. Inventory/concurrency behavior is unchanged.
- Identity/security: PASS. Preference endpoints require user/customer identity; translation admin APIs require admin/manager authorization.
- Auditability: PASS. Translation writes and language preference changes are auditable where business-relevant.
- Quality: PASS. Test and verification coverage is documented in quickstart and future tasks.
- Operations: PASS. Migration, monitoring, cache invalidation, and rollback are documented.
