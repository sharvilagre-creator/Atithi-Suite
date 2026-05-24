# Research: Production Readiness + System Hardening Module

## Decision: Implement as an additive modular-monolith hardening module

**Rationale**: The existing solution already follows API/Application/Core/Infrastructure layering, uses Dapper SQL scripts for complex persistence, and has Angular feature modules. Production readiness is cross-cutting but still belongs inside the current modular monolith so it can enforce shared auth, logging, health, and operations policies without distributed-system cost.

**Alternatives considered**: A separate operations service was rejected because the constitution requires modular monolith first and this module needs direct coordination with existing booking, payment, identity, notification, room, folio, invoice, and maintenance workflows.

## Decision: Reuse dynamic permission policies and seed a canonical permission catalog

**Rationale**: `RequirePermissionAttribute`, `PermissionPolicyProvider`, and `HotelAccessAuthorizationHandler` already exist. The hardening work should seed and test the required permission keys, apply them consistently to controllers, and add explicit customer/hotel ownership checks where route/query claims are not enough.

**Alternatives considered**: Role-only authorization was rejected because the requested matrix requires granular permissions such as refund, report, folio void, notification management, and admin management. Frontend guards alone were rejected because they are not security boundaries.

## Decision: Use a standard Atithi API error envelope, not raw `ProblemDetails`

**Rationale**: Current exception/validation middleware returns `ProblemDetails` and `ValidationProblemDetails`. The user requires a response with `success`, `message`, `errors`, and `traceId`. A shared error factory/middleware should map validation, auth, not-found, conflict, payment, booking, rate, and inventory failures into this envelope while preserving HTTP status codes.

**Alternatives considered**: Keeping only ASP.NET `ProblemDetails` was rejected because it does not match the required client contract and makes Angular/mobile error handling inconsistent.

## Decision: Extend existing `AuditLogs` into the production audit model

**Rationale**: Identity Access already creates `dbo.AuditLogs` and procedures for insert/list. Production hardening should extend or compatibility-map this table to the requested fields: hotel, user/customer actor, entity name/id, action type, safe old/new JSON, IP, user agent, trace/correlation ID, and UTC timestamp.

**Alternatives considered**: Creating an unrelated audit table was rejected because it would split audit history across two concepts. Keeping the current identity-only audit shape was rejected because booking, payment, inventory, provider, file, and support actions need a common audit contract.

## Decision: Use Serilog structured logs with correlation/trace enrichment

**Rationale**: `Program.cs` already configures Serilog and Seq. Production hardening should add request/log enrichment for trace ID, user ID, hotel ID, request path, method, status, elapsed milliseconds, and safe errors, then persist queryable error logs for support screens without exposing secrets.

**Alternatives considered**: File-only logs were rejected because support users need searchable operational screens. Logging full request/response bodies was rejected because of data-protection risk.

## Decision: Add a SQL-backed background job registry and run history

**Rationale**: `NotificationDispatchWorker` demonstrates the existing hosted-worker pattern. The production module needs a dashboard with last run, next run, status, duration, error, logs, run-now, retry, disable, and view-log actions. A SQL registry/run table provides operational visibility without introducing a new scheduler for MVP.

**Alternatives considered**: Hangfire or Quartz could be useful later, but adding a new operational dependency before go-live was rejected. Pure in-memory job status was rejected because it is lost on restart and cannot support audit/support workflows.

## Decision: Health endpoints use readiness/liveness separation

**Rationale**: `/api/health/live` should answer whether the API process is alive. `/api/health/ready` should verify dependencies such as SQL Server, optional cache, background worker heartbeat, email provider, payment provider, and storage provider. `/api/health` can return a combined authenticated or safe summary.

**Alternatives considered**: A single health endpoint was rejected because orchestrators and support users need different signals. Exposing provider secrets or raw connection strings was rejected.

## Decision: Concurrency uses SQL transactions, row versions, unique indexes, and idempotency records

**Rationale**: Booking, assignment, invoice, receipt, payment, folio, and maintenance conflicts are SQL consistency problems under concurrent requests. The system already has rowversion usage in several modules. The plan should combine transactional stored procedures, rowversion checks, per-hotel unique indexes, filtered unique indexes, and idempotency keys/provider event IDs.

**Alternatives considered**: Angular-side locking was rejected because it cannot protect API or webhook concurrency. A global application lock was rejected because it would reduce throughput and still fail across scale-out without a distributed lock.

## Decision: Public/static file serving is limited to public assets; private files go through authorized APIs

**Rationale**: `Program.cs` currently serves theme assets through static files. That is acceptable for public files such as logos/gallery/room photos. Private guest documents, invoices, receipts, registration cards, and payment documents require authenticated API download endpoints, policy checks, storage references, and signed short-lived URLs where storage supports them.

**Alternatives considered**: Serving all uploaded files from static paths was rejected because private hotel/customer documents would be exposed. Storing binary files in main transactional tables was rejected because it hurts performance and backup/restore behavior.

## Decision: OpenAPI remains generated from API code but grouped by audience

**Rationale**: Existing tests fetch `/swagger/v1/swagger.json`. Production readiness should keep OpenAPI generation in Swashbuckle and add tags/docs or multiple Swagger docs for Admin, Customer/Mobile, Public, Webhook, and Reports audiences. Each contract must include authorization and standard error responses.

**Alternatives considered**: Hand-written API docs were rejected because they drift from controllers. A breaking route version split was rejected because it adds risk late in go-live hardening.

## Decision: Production evidence is represented as checklists plus automated tests

**Rationale**: Security, E2E, UAT, deployment, backup, provider, performance, and monitoring readiness need both automated tests and human signoff. The module should store checklist runs and items so release evidence is visible to owners without relying on informal notes.

**Alternatives considered**: A document-only checklist was rejected because it is hard to audit and update. Making everything automated was rejected because UAT and provider/live-key signoff still require human confirmation.
