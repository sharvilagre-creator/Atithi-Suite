# Implementation Plan: Notification Module

**Branch**: `029-notification-module` | **Date**: 2026-05-15 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/029-notification-module/spec.md`

## Summary

Implement an event-driven, queue-backed Notification Module under Communication. The MVP makes the existing Notification Template Master functional, adds Email template preview, creates stored-procedure-backed queue/log operations, publishes booking/payment/refund/invoice events after commit, sends Email through a hosted dispatcher, records delivery history, and provides responsive Angular pages for templates, queue, and logs. SMS, WhatsApp, Push, In-app, rules UI, dashboards, and scheduled reminders are modeled for later expansion without redesign.

## Technical Context

**Language/Version**: C# on .NET 10; Angular standalone components and typed services
**Primary Dependencies**: ASP.NET Core Web API, Dapper, SQL Server stored procedures, hosted `BackgroundService`, existing JWT authorization policies, Angular HttpClient/Forms, provider adapters for Email and later SMS/WhatsApp
**Storage**: SQL Server `dbo` schema; existing `NotificationTemplates`, `HotelNotificationSettings`, and `HotelIntegrationSettings`; new or upgraded `NotificationTemplateVariables`, `NotificationRules`, `NotificationQueue`, `NotificationLogs`, and `NotificationAttachments`
**Testing**: xUnit API/OpenAPI/service/repository tests; stored-procedure usage tests; Angular service/component/navigation specs; dispatcher unit tests with fake provider
**Target Platform**: Web API plus Angular admin/owner UI; mobile-ready API contracts for future app
**Project Type**: Modular monolith web application
**Performance Goals**: Queue and log screens use server-side paging; dispatcher claims small batches every 1-5 minutes; idempotent enqueue completes within normal post-commit workflow latency; queue status indexes support pending scans by status/scheduled time
**Constraints**: All notification data operations use stored procedures; sends occur only after business transaction commit; providers use secret references, not stored secrets; Angular is not authoritative for event/rule decisions; guest messages exclude sensitive identity/payment/internal-note data
**Scale/Scope**: MVP includes templates, preview, Email channel, five guest events, queue, logs, retry, manual resend, and responsive UI. Later slices add SMS, WhatsApp, scheduled reminders, housekeeping/maintenance/staff notifications, rules UI, provider dashboard, Push, In-app, and manager digest.

## Constitution Check

GATE: PASS before Phase 0 research. Re-check after Phase 1 design: PASS.

- Technology: PASS - .NET 10 API and Angular remain the implementation targets.
- Architecture: PASS - API controllers expose DTOs, Application services own event orchestration/rendering/validation, Core defines repository/provider contracts, Infrastructure owns Dapper stored-procedure calls and provider integrations.
- API-first: PASS - notification template, queue, log, send, preview, retry, cancel, and resend contracts are documented in [contracts/notification-module.md](./contracts/notification-module.md).
- System shape: PASS - implemented inside the existing modular monolith; no service split or broker required for MVP.
- Business rules: PASS - event/channel/template/recipient/retry/idempotency decisions are backend owned and not duplicated in Angular.
- Booking integrity: PASS - notifications are queued after commit and do not mutate inventory; no notification is sent inside booking/payment/checkout transactions.
- Identity/security: PASS - endpoints use existing JWT auth plus notification policies; provider secrets remain external secret references.
- Auditability: PASS - queue transitions and delivery outcomes are logged; skipped/cancelled notifications remain auditable.
- Quality: PASS - plan includes acceptance criteria, OpenAPI coverage, stored-procedure usage tests, dispatcher tests, and Angular service/UI responsiveness checks.
- Operations: PASS - SQL migration/script, worker configuration, monitoring signals, health/queue-age checks, and rollback strategy are documented.

## Project Structure

### Documentation

```text
specs/029-notification-module/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   |-- notification-module.md
```

### Source Code

```text
src/
|-- AtithiSuite.API/
|   |-- Controllers/CommunicationController.cs
|   |-- Controllers/NotificationsController.cs
|   |-- Program.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Communication/NotificationDtos.cs
|   |-- Services/NotificationService.cs
|   |-- Services/NotificationRenderingService.cs
|   |-- Services/NotificationEventPublisher.cs
|-- AtithiSuite.Core/
|   |-- Entities/CommunicationEntities.cs
|   |-- Interfaces/INotificationRepository.cs
|   |-- Interfaces/INotificationProvider.cs
|-- AtithiSuite.Infrastructure/
|   |-- DependencyInjection.cs
|   |-- Notifications/EmailNotificationSender.cs
|   |-- Notifications/NotificationDispatchWorker.cs
|   |-- Persistence/Sql/Communication/notification-module-stored-procedures.sql
|   |-- Repositories/NotificationRepository.cs

frontend/src/app/
|-- core/models/communication.model.ts
|-- core/services/communication.service.ts
|-- features/communication/
|   |-- communication.routes.ts
|   |-- communication-shell.component.ts
|   |-- notification-template-page.component.ts
|   |-- notification-queue-page.component.ts
|   |-- notification-logs-page.component.ts
|-- shared/navigation/masters-setup-menu.config.ts

tests/
|-- AtithiSuite.API.Tests/Communication/NotificationOpenApiTests.cs
|-- AtithiSuite.API.Tests/Communication/NotificationRepositoryStoredProcedureTests.cs
|-- AtithiSuite.API.Tests/Communication/NotificationRenderingServiceTests.cs
|-- AtithiSuite.API.Tests/Communication/NotificationDispatchWorkerTests.cs
```

**Structure Decision**: Keep user-facing navigation under the existing Communication feature and preserve existing template routes where possible. Add a dedicated stored-procedure-backed Notification repository/service for queue, logs, rendering, publisher, dispatcher, and provider integration. Refactor the current EF-based template CRUD path into the new repository to satisfy the stored procedure requirement.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | N/A |
