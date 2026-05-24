# Implementation Plan: Checkout + Invoice Module

**Branch**: `026-checkout-invoice` | **Date**: 2026-05-14 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/026-checkout-invoice/spec.md`

## Summary

Implement the final hotel stay lifecycle step: departures, checkout readiness, invoice preview, transactional checkout, invoice persistence/view/print, and invoice list. The technical approach follows the existing modular monolith: ASP.NET Core API controller, Application DTO/service, Core repository contract, Infrastructure Dapper repository/transaction, SQL DDL, and Angular standalone screens/services.

## Technical Context

**Language/Version**: C# on .NET 10; Angular standalone components
**Primary Dependencies**: ASP.NET Core Web API, Dapper, EF Core registration, FluentValidation/OpenAPI stack, Angular HttpClient/Forms
**Storage**: SQL Server tables in `dbo` schema
**Testing**: xUnit backend API tests; Angular TypeScript build/tests where practical
**Target Platform**: Web API plus Angular admin UI
**Project Type**: Modular monolith web application
**Performance Goals**: Departure/invoice list pagination; checkout transaction should perform bounded queries by booking/hotel ids
**Constraints**: Backend-owned financial/status rules, invoice snapshot immutability, serializable checkout transaction, hotel-scoped invoice uniqueness
**Scale/Scope**: MVP includes departures, checkout, invoice preview/confirm, invoice list/view/print; excludes partial checkout, split invoice, credit notes, e-invoice, automated late/early calculations

## Constitution Check

GATE: PASS before Phase 0 research. Re-check after Phase 1 design: PASS.

- Technology: PASS - .NET 10 API and Angular admin UI.
- Architecture: PASS - Contracts/DTOs, Application service, Core interface, Infrastructure repository, API controller.
- API-first: PASS - controller attributes expose OpenAPI schemas; contracts documented in `contracts/checkout-invoice.md`.
- System shape: PASS - no microservice split.
- Business rules: PASS - checkout, balance, invoice, folio, and room updates are backend enforced.
- Booking integrity: PASS - checkout does not alter booking confirmation inventory; room state changes are transactional and audited.
- Identity/security: PASS - staff/manager/accounts/admin policies are added; no new secrets.
- Auditability: PASS - checkout record, booking status history, room status history, and invoice snapshots are planned.
- Quality: PASS - spec acceptance criteria, backend API tests, OpenAPI smoke tests, and Angular typed services/screens are planned.
- Operations: PASS - SQL DDL/indexes and rollback-by-transaction behavior are documented.

## Project Structure

### Documentation

```text
specs/026-checkout-invoice/
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/checkout-invoice.md
```

### Source Code

```text
src/
|-- AtithiSuite.API/Controllers/CheckoutController.cs
|-- AtithiSuite.Application/DTOs/Booking/CheckoutInvoiceDtos.cs
|-- AtithiSuite.Application/Services/CheckoutService.cs
|-- AtithiSuite.Core/Interfaces/ICheckoutRepository.cs
|-- AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs
|-- AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql

frontend/src/app/
|-- core/models/checkout-invoice.model.ts
|-- core/services/checkout-invoice.service.ts
|-- features/check-in/departures-page.component.ts
|-- features/check-in/checkout-page.component.ts
|-- features/billing-payments/invoice-list-page.component.ts
|-- features/billing-payments/invoice-view-page.component.ts

tests/
|-- AtithiSuite.API.Tests/NewReservation/CheckoutInvoiceOpenApiTests.cs
|-- AtithiSuite.API.Tests/NewReservation/CheckoutControllerEndpointsTests.cs
```

**Structure Decision**: Use the existing web application layout and module patterns. Checkout lives beside check-in operational code, while invoice list/view lives under billing payments.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | N/A |
