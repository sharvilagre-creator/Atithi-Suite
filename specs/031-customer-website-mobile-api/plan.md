# Implementation Plan: Customer Website / Mobile API Module

**Branch**: `031-customer-website-mobile-api` | **Date**: 2026-05-17 | **Spec**: `specs/031-customer-website-mobile-api/spec.md`  
**Input**: Feature specification from `/specs/031-customer-website-mobile-api/spec.md`

## Summary

Expose customer-safe public discovery, availability, quote, booking, self-service, cancellation, payment, document, ID proof, and profile APIs for the Angular customer website and future mobile app. The implementation adds dedicated public/customer controllers and DTOs over existing backend booking, quote, payment, invoice, notification, and ownership services so customer clients never consume admin-shaped data or own business rules.

## Technical Context

**Language/Version**: C# on .NET 10; Angular 21 with TypeScript 5.9  
**Primary Dependencies**: ASP.NET Core Web API, JWT auth/customer self-service policy, rate limiting, Swashbuckle/OpenAPI, FluentValidation, Dapper repositories/stored procedures, Angular standalone services/components/forms/http  
**Storage**: SQL Server `AtithiSuite_V1` with additive customer API stored procedures and existing booking/payment/invoice/notification tables  
**Testing**: xUnit backend tests; Angular customer/public service and UI specs; OpenAPI route assertions; build verification with `dotnet test` and Angular build/test  
**Target Platform**: ASP.NET Core API, Angular customer website at `http://localhost:4200/`, future mobile app using the same API contracts  
**Project Type**: Web application with API and frontend  
**Performance Goals**: Public search and availability endpoints use indexed/paged queries and configured rate limits; customer booking/document lookups include owner scope in the query path  
**Constraints**: Public endpoints expose only active customer-safe data; customer endpoints derive ownership from authenticated identity; client-submitted prices/statuses/overrides are ignored or rejected; payment APIs never accept raw card credentials  
**Scale/Scope**: Customer-facing MVP covering public discovery, quote, booking creation, self-service booking lookup, cancellation, payment sessions, voucher/receipt/invoice access, ID proof upload, profile, and public Angular wiring

## Constitution Check

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular.
- Architecture: PASS. API controllers expose DTO contracts; application services orchestrate existing modules; infrastructure owns SQL/repositories.
- API-first: PASS. Public and customer route groups are documented with auth, rate limits, schemas, examples, and errors.
- System shape: PASS. Modular monolith remains; no microservices.
- Business rules: PASS. Availability, quote, booking, cancellation, payment, invoice, and notification rules remain backend-owned.
- Booking integrity: PASS. Booking creation reuses existing transactional inventory/confirmation paths and rejects stale quotes.
- Identity/security: PASS. Customer endpoints require `Customer` role/self-service policy and owner-scope checks; public endpoints are rate-limited and customer-safe.
- Auditability: PASS. Booking, payment, cancellation, invoice/document, upload, and unauthorized access attempts remain auditable.
- Quality: PASS. Backend, OpenAPI, Angular service/UI/error-state tests are planned.
- Operations: PASS. Monitoring and rollback can disable booking/payment while leaving public search and admin APIs available.

## Project Structure

```text
src/
  AtithiSuite.API/
    Controllers/
  AtithiSuite.Application/
    DTOs/Customer/
    Services/
  AtithiSuite.Core/
    Interfaces/
  AtithiSuite.Infrastructure/
    Persistence/Sql/Customer/
    Repositories/

frontend/
  src/app/
    core/models/
    core/services/
    features/booking/
    features/booking-search/
    features/hotel-details/
    features/account/

tests/
  AtithiSuite.API.Tests/
    Customer/

specs/031-customer-website-mobile-api/
  plan.md
  research.md
  data-model.md
  quickstart.md
  contracts/customer-website-mobile-api.md
```

**Structure Decision**: Use the existing API/Application/Core/Infrastructure and Angular layout. Add customer-safe controllers/services/DTOs and wire the public website to those services instead of dummy data.

## Phase 0 Research Decisions

See `specs/031-customer-website-mobile-api/research.md`.

## Phase 1 Design Outputs

- Data model: `specs/031-customer-website-mobile-api/data-model.md`
- API contracts: `specs/031-customer-website-mobile-api/contracts/customer-website-mobile-api.md`
- Quickstart: `specs/031-customer-website-mobile-api/quickstart.md`

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Dedicated public/customer controllers | Public and customer clients need a smaller safe surface than admin controllers | Reusing admin controllers risks leaking staff fields and weakening ownership checks |

## Post-Design Constitution Check

- Technology: PASS. Design uses existing .NET 10, Angular 21, SQL Server stack.
- Architecture: PASS. Customer contracts stay separate from domain/database shape.
- API-first: PASS. Contract file defines route groups, auth, schemas, examples, and error behavior.
- System shape: PASS. No service split.
- Business rules: PASS. Existing backend services remain authoritative.
- Booking integrity: PASS. Booking confirmation/revalidation paths remain transactional.
- Identity/security: PASS. Owner-scope enforcement is central to every customer operation.
- Auditability: PASS. Customer-sensitive operations are logged without leaking secrets or unnecessary personal data.
- Quality: PASS. Test and smoke verification are documented in quickstart.
- Operations: PASS. Monitoring and rollback are documented.
