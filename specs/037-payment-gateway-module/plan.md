# Implementation Plan: Payment Gateway Module

**Branch**: `037-payment-gateway-module` | **Date**: 2026-05-23 | **Spec**: `specs/037-payment-gateway-module/spec.md`  
**Input**: Feature specification from `/specs/037-payment-gateway-module/spec.md`

## Summary

Implement a provider-neutral online payment gateway module for customer bookings. The MVP uses Razorpay-compatible order/session creation, backend-owned amount calculation, payment holds, verified webhooks as the source of truth, idempotent BookingPayments insertion, admin sessions/events/settings screens, retry, hold expiry, and manual reconciliation. Browser redirects are customer experience only; booking confirmation happens after backend webhook/payment verification.

## Technical Context

**Language/Version**: C#/.NET 10 ASP.NET Core Web API; Angular frontend  
**Primary Dependencies**: ASP.NET Core MVC, Dapper, EF Core SQL Server, FluentValidation, Swagger/OpenAPI, Angular HttpClient, component-level SCSS  
**Storage**: SQL Server tables/scripts under `src/AtithiSuite.Infrastructure/Persistence/Sql`  
**Testing**: xUnit API tests in `tests/AtithiSuite.API.Tests`; Angular unit tests through Angular test builder  
**Target Platform**: Atithi Suite modular-monolith API and Angular web app  
**Project Type**: Web application with backend API, SQL persistence, and Angular admin/customer UI  
**Performance Goals**: Payment session creation under normal API latency; webhook processing idempotent and transactionally safe under retries/concurrent duplicate delivery  
**Constraints**: Backend recalculates payable amount; frontend never controls amount; raw webhook body required; secrets stay outside frontend and out of plain database fields; booking confirmation must be transactional  
**Scale/Scope**: MVP covers one provider (Razorpay-compatible), customer booking payment, retries, event audit, admin sessions/events/settings, hold expiry, and manual reconciliation

## Constitution Check

*GATE: Passed before Phase 0 research. Re-checked after Phase 1 design: Passed.*

- Technology: Uses ASP.NET Core Web API/.NET 10/C# and Angular.
- Architecture: Contracts/DTOs are in Application; API controllers do not expose database entities; provider calls live behind infrastructure/application abstractions.
- API-first: API endpoints are defined in `contracts/payment-gateway.openapi.yaml` and controllers will expose request/response types plus auth/error responses.
- System shape: Stays inside the modular monolith; no microservice split.
- Business rules: Amount, payment state, booking confirmation, retry, and hold expiry rules are backend-owned.
- Booking integrity: Booking confirmation occurs in a serializable DB transaction with session/booking locks and inventory status transition.
- Identity/security: Customer APIs enforce ownership; admin/refund/reconcile APIs enforce permission policies; gateway secrets remain server-side references.
- Auditability: Webhook events, payment sessions, refunds, status history, and BookingPayments provide audit trail.
- Quality: Backend and Angular tests are planned; SQL scripts are repeatable; OpenAPI contract is included.
- Operations: Supports sandbox/live settings, raw event logs, reconciliation, background hold expiry, disabling provider settings for rollback.

## Project Structure

### Documentation

```text
specs/037-payment-gateway-module/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
`-- contracts/
    `-- payment-gateway.openapi.yaml
```

### Source Code

```text
src/
|-- AtithiSuite.API/
|   |-- Controllers/
|   |   |-- CustomerBookingsController.cs
|   |   |-- PaymentGatewayAdminController.cs
|   |   `-- PaymentWebhooksController.cs
|   `-- Auth/
|       `-- ProductionPermissionConstants.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Payments/
|   |-- Services/
|   |   |-- PaymentGatewayService.cs
|   |   `-- PaymentWebhookSignatureValidator.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/
|       `-- IPaymentGatewayRepository.cs
|-- AtithiSuite.Infrastructure/
|   |-- Payments/
|   |   |-- RazorpayPaymentGatewayService.cs
|   |   `-- PaymentGatewayFactory.cs
|   |-- Repositories/
|   |   `-- PaymentGatewayRepository.cs
|   |-- BackgroundJobs/
|   |   `-- ProductionReadinessJobs.cs
|   `-- Persistence/Sql/Payments/
|       `-- payment-gateway-module.sql
frontend/src/app/
|-- core/models/payment-gateway.model.ts
|-- core/services/payment-gateway.service.ts
`-- features/billing-payments/
    |-- online-payment-sessions-page.component.ts
    |-- online-payment-sessions-page.component.scss
    |-- payment-gateway-events-page.component.ts
    |-- payment-gateway-events-page.component.scss
    |-- payment-gateway-settings-page.component.ts
    `-- payment-gateway-settings-page.component.scss
tests/
`-- AtithiSuite.API.Tests/PaymentGateway/
```

**Structure Decision**: Add a Payments/Gateway module within the existing modular monolith. Use Dapper repositories and repeatable SQL scripts like the existing booking/payment modules, with Angular standalone components and services following the current billing-payments pattern.

## Phase 0 Research Decisions

Captured in `research.md`.

## Phase 1 Design Decisions

Captured in `data-model.md`, `contracts/payment-gateway.openapi.yaml`, and `quickstart.md`.

## Complexity Tracking

No constitution violations requiring justification.
