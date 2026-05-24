# Tasks: Production Readiness + System Hardening Module

**Input**: Design documents from `/specs/036-production-readiness-hardening/`
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/production-readiness-api.md](./contracts/production-readiness-api.md), [quickstart.md](./quickstart.md)

**Tests**: Tests are REQUIRED by the Atithi Suite constitution. Backend changes require unit/integration tests, API changes require OpenAPI tests, Angular changes require service/UI/validation/error-state tests, and go-live readiness requires E2E, performance, deployment, and operational checks.

**Organization**: Tasks are grouped by user story so each security, audit, concurrency, operations, and go-live readiness slice can be implemented and tested independently after foundation is complete.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and has no dependency on incomplete tasks.
- **[Story]**: User story label for implementation phases only.
- Every task includes an exact repository file path.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Create the shared production-readiness file structure and test locations.

- [X] T001 Create the System Administration SQL script scaffold in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T002 [P] Create production-readiness DTO namespace and empty DTO container in src/AtithiSuite.Application/DTOs/SystemAdministration/ProductionReadinessDtos.cs
- [X] T003 [P] Create production-readiness entity definitions scaffold in src/AtithiSuite.Core/Entities/ProductionReadinessEntities.cs
- [X] T004 [P] Create production readiness repository contract in src/AtithiSuite.Core/Interfaces/IProductionReadinessRepository.cs
- [X] T005 [P] Create audit log repository contract in src/AtithiSuite.Core/Interfaces/IAuditLogRepository.cs
- [X] T006 [P] Create background job repository contract in src/AtithiSuite.Core/Interfaces/IBackgroundJobRepository.cs
- [X] T007 [P] Create System Administration Angular route scaffold in frontend/src/app/features/system-administration/system-administration.routes.ts
- [X] T008 [P] Create System Administration Angular shell scaffold in frontend/src/app/features/system-administration/system-administration-shell.component.ts
- [X] T009 [P] Create production-readiness Angular model and service scaffolds in frontend/src/app/core/models/production-readiness.model.ts and frontend/src/app/core/services/production-readiness.service.ts
- [X] T010 [P] Create production-readiness backend test directory marker in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessTestPaths.cs

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Establish shared contracts, middleware, SQL objects, DI, and test harnesses that all user stories depend on.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T011 Define shared production-readiness entities for audit, error logs, jobs, health, idempotency, files, support operations, and checklist records in src/AtithiSuite.Core/Entities/ProductionReadinessEntities.cs
- [X] T012 Define shared DTOs for standard errors, audit logs, error logs, jobs, health checks, support operations, file assets, idempotency, and checklists in src/AtithiSuite.Application/DTOs/SystemAdministration/ProductionReadinessDtos.cs
- [X] T013 Add base tables, compatibility columns, indexes, and seed shells for AuditLogs, ApiErrorLogs, BackgroundJobDefinitions, BackgroundJobRuns, IdempotencyRecords, FileAssets, SupportOperationLogs, ReadinessChecklistRuns, and ReadinessChecklistItems in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T014 Add stored procedure shells for audit, error log, background job, health snapshot, support operation, idempotency, file asset, and checklist operations in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T015 Implement base production-readiness Dapper repository methods for paged queries and command execution in src/AtithiSuite.Infrastructure/Repositories/ProductionReadinessRepository.cs
- [X] T016 [P] Implement audit log Dapper repository scaffold in src/AtithiSuite.Infrastructure/Repositories/AuditLogRepository.cs
- [X] T017 [P] Implement background job Dapper repository scaffold in src/AtithiSuite.Infrastructure/Repositories/BackgroundJobRepository.cs
- [X] T018 Register production-readiness repositories and services in src/AtithiSuite.Infrastructure/DependencyInjection.cs
- [X] T019 Define the shared API error response factory and error-code mapping in src/AtithiSuite.API/Middleware/ApiErrorResponseFactory.cs
- [X] T020 Update global exception handling to route all failures through the standard envelope in src/AtithiSuite.API/Middleware/ExceptionMiddleware.cs
- [X] T021 Update model validation failures to return the standard envelope in src/AtithiSuite.API/Filters/ValidationFilter.cs
- [X] T022 Add request trace, user, hotel, elapsed-time, and safe-log enrichment middleware in src/AtithiSuite.API/Middleware/RequestTelemetryMiddleware.cs
- [X] T023 Register request telemetry, rate limit policy names, standard OpenAPI error metadata, and health services in src/AtithiSuite.API/Program.cs
- [X] T024 Add standard error OpenAPI metadata operation filter in src/AtithiSuite.API/Filters/StandardErrorOpenApiOperationFilter.cs
- [X] T025 Add test auth personas for customer, front desk, housekeeping, accountant, manager, owner, staff, and admin tokens in tests/AtithiSuite.API.Tests/TestSupport/ProductionReadinessAuth.cs
- [X] T026 Add foundational SQL object and stored-procedure existence tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSqlScriptTests.cs

**Checkpoint**: Shared hardening foundation is ready and each user story can now be implemented independently.

---

## Phase 3: User Story 1 - Enforce Production Security Boundaries (Priority: P1)

**Goal**: Ensure customer, staff, front desk, housekeeping, account, manager, owner, admin, public, upload, and webhook access rules are enforced by backend security.

**Independent Test**: Run security-focused API tests with customer, staff, front desk, housekeeping, accountant, manager, owner, and admin tokens and verify every listed allow/deny rule.

### Tests and Contracts for User Story 1

- [X] T027 [P] [US1] Add customer cross-booking access deny tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSecurityTests.cs
- [X] T028 [P] [US1] Add staff hotel assignment deny tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSecurityTests.cs
- [X] T029 [P] [US1] Add front desk, housekeeping, accountant, manager, and refund permission matrix tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSecurityTests.cs
- [X] T030 [P] [US1] Add public, customer, login, upload, and webhook rate-limit tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessRateLimitTests.cs
- [X] T031 [P] [US1] Add upload type, extension, size, and private-scope validation tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessFileSecurityTests.cs
- [X] T032 [P] [US1] Add payment webhook signature, replay, and mismatched-identifier tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessWebhookSecurityTests.cs
- [X] T033 [P] [US1] Add OpenAPI authorization and rate-limit metadata tests for secured endpoints in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessOpenApiTests.cs

### Implementation for User Story 1

- [X] T034 [US1] Seed required production permission catalog entries in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T035 [US1] Add production permission constants and policy helpers in src/AtithiSuite.API/Auth/ProductionPermissionConstants.cs
- [X] T036 [US1] Apply booking permission attributes and ownership checks in src/AtithiSuite.API/Controllers/BookingsController.cs, src/AtithiSuite.API/Controllers/BookingsV1Controller.cs, and src/AtithiSuite.API/Controllers/PublicBookingController.cs
- [X] T037 [US1] Apply booking operation permission attributes in src/AtithiSuite.API/Controllers/BookingPlannerController.cs and src/AtithiSuite.API/Controllers/BookingQuoteController.cs
- [X] T038 [US1] Apply payment, refund, folio, checkout, invoice, print, and download permissions in src/AtithiSuite.API/Controllers/PaymentsController.cs, src/AtithiSuite.API/Controllers/FoliosController.cs, and src/AtithiSuite.API/Controllers/CheckoutController.cs
- [X] T039 [US1] Apply report, housekeeping, maintenance, notification, provider, and admin restrictions in src/AtithiSuite.API/Controllers/ReportsDashboardController.cs, src/AtithiSuite.API/Controllers/HousekeepingController.cs, src/AtithiSuite.API/Controllers/MaintenanceController.cs, src/AtithiSuite.API/Controllers/NotificationsController.cs, src/AtithiSuite.API/Controllers/CommunicationController.cs, and src/AtithiSuite.API/Controllers/SecurityController.cs
- [X] T040 [US1] Harden customer ownership resolution in src/AtithiSuite.Application/Services/CustomerIdentityScopeService.cs
- [X] T041 [US1] Enforce customer ownership checks in src/AtithiSuite.API/Controllers/CustomerBookingsController.cs, src/AtithiSuite.API/Controllers/CustomerDocumentsController.cs, and src/AtithiSuite.API/Controllers/CustomerProfileController.cs
- [X] T042 [US1] Enforce hotel access checks in src/AtithiSuite.API/Controllers/RoomsController.cs, src/AtithiSuite.API/Controllers/RoomSetupController.cs, src/AtithiSuite.API/Controllers/RoomStatusController.cs, src/AtithiSuite.API/Controllers/RateInventoryController.cs, and src/AtithiSuite.API/Controllers/AvailabilityController.cs
- [X] T043 [US1] Enforce refund manager/account permission and audit reason requirements in src/AtithiSuite.Application/Services/BookingPaymentService.cs
- [X] T044 [US1] Configure named rate-limit policies and attach them to auth, public search, public booking, customer, upload, and webhook routes in src/AtithiSuite.API/Program.cs
- [X] T045 [US1] Centralize file upload validation for type, extension, size, signature, and visibility in src/AtithiSuite.Application/Validators/Hotel/HotelMediaUploadValidator.cs and src/AtithiSuite.Application/Services/CustomerDocumentService.cs
- [X] T046 [US1] Implement payment webhook signature and replay validation service in src/AtithiSuite.Application/Services/PaymentWebhookSignatureValidator.cs
- [X] T047 [US1] Update Angular permission guard and menu access expectations for hardened actions in frontend/src/app/core/guards/permission.guard.ts and frontend/src/app/shared/navigation/masters-setup-menu.config.ts

**Checkpoint**: User Story 1 is secure, tested, and independently demonstrable.

---

## Phase 4: User Story 2 - Standardize Audit, Error, and Logging Behavior (Priority: P1)

**Goal**: Produce consistent audit logs, API error envelopes, structured logs, trace IDs, and sensitive-data masking for critical production workflows.

**Independent Test**: Execute representative booking, payment, inventory, room, user-permission, provider-setting, login, export, print, download, and failure workflows and verify audit records, log records, error bodies, and trace IDs.

### Tests and Contracts for User Story 2

- [X] T048 [P] [US2] Add standard error envelope tests for validation, auth, not-found, conflict, payment, room, booking, duplicate, rate, and inventory failures in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessErrorHandlingTests.cs
- [X] T049 [P] [US2] Add audit log coverage tests for business-critical actions in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessAuditTests.cs
- [X] T050 [P] [US2] Add structured logging and trace ID tests for API errors, slow requests, unauthorized attempts, and database timeout paths in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessLoggingTests.cs
- [X] T051 [P] [US2] Add Angular standard error display and masking tests in frontend/src/app/core/services/production-readiness.service.spec.ts

### Implementation for User Story 2

- [X] T052 [US2] Add standard error DTOs, error-code constants, and trace fields in src/AtithiSuite.Application/DTOs/SystemAdministration/ProductionReadinessDtos.cs
- [X] T053 [US2] Implement standard error mapping for domain, validation, auth, not-found, concurrency, duplicate, payment, booking, rate, and inventory exceptions in src/AtithiSuite.API/Middleware/ApiErrorResponseFactory.cs
- [X] T054 [US2] Replace raw ProblemDetails responses with the standard envelope in src/AtithiSuite.API/Middleware/ExceptionMiddleware.cs
- [X] T055 [US2] Replace raw ValidationProblemDetails responses with the standard envelope in src/AtithiSuite.API/Filters/ValidationFilter.cs
- [X] T056 [US2] Persist queryable API error logs from request telemetry in src/AtithiSuite.API/Middleware/RequestTelemetryMiddleware.cs
- [X] T057 [US2] Implement audit log service with safe before/after value masking in src/AtithiSuite.Application/Services/AuditLogService.cs
- [X] T058 [US2] Implement audit log persistence and list/detail methods in src/AtithiSuite.Infrastructure/Repositories/AuditLogRepository.cs
- [X] T059 [US2] Add audit insert/list/detail procedures and masking-compatible fields in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T060 [US2] Emit audit logs for hotel settings, room type, room rate, and inventory changes in src/AtithiSuite.Application/Services/HotelOperationalSettingsService.cs, src/AtithiSuite.Application/Services/RoomSetupService.cs, and src/AtithiSuite.Application/Services/RateInventoryService.cs
- [X] T061 [US2] Emit audit logs for booking creation, modification, cancellation, and no-show actions in src/AtithiSuite.Application/Services/NewReservationService.cs, src/AtithiSuite.Application/Services/BookingOperationsService.cs, and src/AtithiSuite.Application/Services/BookingLifecycleService.cs
- [X] T062 [US2] Emit audit logs for payment collection, refund processing, folio charge posting, folio voiding, checkout, invoice generation, print, and download in src/AtithiSuite.Application/Services/BookingPaymentService.cs, src/AtithiSuite.Application/Services/GuestFolioService.cs, and src/AtithiSuite.Application/Services/CheckoutService.cs
- [X] T063 [US2] Emit audit logs for room assignment, check-in, room move, room status, maintenance blocks, provider settings, and permission changes in src/AtithiSuite.Application/Services/CheckInService.cs, src/AtithiSuite.Application/Services/RoomMoveService.cs, src/AtithiSuite.Application/Services/RoomStatusService.cs, src/AtithiSuite.Application/Services/RoomBlockService.cs, src/AtithiSuite.Application/Services/CommunicationService.cs, and src/AtithiSuite.Application/Services/IdentityAccessService.cs
- [X] T064 [US2] Implement API error log list/detail repository methods in src/AtithiSuite.Infrastructure/Repositories/ProductionReadinessRepository.cs
- [X] T065 [US2] Add Serilog enrichment, safe property names, and Seq configuration guidance in src/AtithiSuite.API/Program.cs and src/AtithiSuite.API/appsettings.json
- [X] T066 [US2] Add Angular error parsing and safe-message helpers in frontend/src/app/core/models/api.model.ts and frontend/src/app/core/services/production-readiness.service.ts

**Checkpoint**: User Story 2 returns standard errors and produces queryable audit/error/log traces.

---

## Phase 5: User Story 3 - Protect Booking, Payment, and Inventory Concurrency (Priority: P1)

**Goal**: Prevent double booking, duplicate room assignment, duplicate financial numbers, duplicate payments, negative inventory, and invalid maintenance blocks under concurrent requests.

**Independent Test**: Run concurrent API and repository tests that attempt conflicting bookings, assignments, invoice generation, receipt creation, payment collection, folio updates, and maintenance blocks.

### Tests and Contracts for User Story 3

- [x] T067 [P] [US3] Add last-room concurrent booking tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessConcurrencyTests.cs
- [x] T068 [P] [US3] Add overlapping room assignment concurrency tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessConcurrencyTests.cs
- [x] T069 [P] [US3] Add invoice, booking number, and receipt uniqueness concurrency tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessConcurrencyTests.cs
- [x] T070 [P] [US3] Add payment idempotency and duplicate webhook tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessIdempotencyTests.cs
- [x] T071 [P] [US3] Add SQL concurrency constraint assertion tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSqlScriptTests.cs

### Implementation for User Story 3

- [x] T072 [US3] Add idempotency record table, stored procedures, and unique indexes in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [x] T073 [US3] Implement idempotency create, complete, conflict, and replay methods in src/AtithiSuite.Infrastructure/Repositories/ProductionReadinessRepository.cs
- [x] T074 [US3] Harden booking confirmation transaction, inventory locking, and negative-inventory prevention in src/AtithiSuite.Infrastructure/Repositories/NewReservationRepository.cs
- [x] T075 [US3] Harden physical room assignment overlap and rowversion checks in src/AtithiSuite.Infrastructure/Repositories/CheckInRepository.cs
- [x] T076 [US3] Harden invoice number generation and checkout rowversion checks in src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs
- [x] T077 [US3] Harden receipt number generation, payment idempotency, refund idempotency, and duplicate provider event handling in src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs
- [x] T078 [US3] Harden active main folio uniqueness, charge rowversion checks, and void-charge conflicts in src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs
- [x] T079 [US3] Harden room maintenance block limits and blocked-room inventory checks in src/AtithiSuite.Infrastructure/Repositories/RoomBlockRepository.cs
- [x] T080 [US3] Map SQL deadlock, timeout, duplicate key, rowversion, and idempotency failures to standard concurrency errors in src/AtithiSuite.API/Middleware/ApiErrorResponseFactory.cs
- [x] T081 [US3] Add required per-hotel unique indexes, filtered unique indexes, overlap guards, and performance indexes in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [x] T082 [US3] Add rowversion and idempotency fields to booking, payment, folio, checkout, room assignment, and maintenance DTOs in src/AtithiSuite.Application/DTOs/Booking/BookingPaymentDtos.cs and src/AtithiSuite.Application/DTOs/SystemAdministration/ProductionReadinessDtos.cs

**Checkpoint**: User Story 3 protects booking, assignment, payment, folio, invoice, and maintenance consistency.

---

## Phase 6: User Story 4 - Operate and Observe Production Background Work (Priority: P2)

**Goal**: Provide System Administration screens, APIs, health checks, background job status, retry/run-now/disable actions, failed notification/payment visibility, and support operations.

**Independent Test**: Run and fail representative background jobs, then verify the admin UI/API shows status, timing, logs, disable/retry/run-now actions, and health details.

### Tests and Contracts for User Story 4

- [X] T083 [P] [US4] Add background job table, seed, status, and run-history SQL tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSqlScriptTests.cs
- [X] T084 [P] [US4] Add background job service tests for run-now, retry, disable, and SkipIfRunning behavior in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessBackgroundJobTests.cs
- [X] T085 [P] [US4] Add liveness, readiness, dependency masking, and admin-detail health endpoint tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessHealthTests.cs
- [X] T086 [P] [US4] Add support operation API tests for resend, retry, recalculate, unlock, reset password, and reopen failed booking in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSupportOperationsTests.cs
- [X] T087 [P] [US4] Add Angular service tests for System Administration APIs in frontend/src/app/core/services/production-readiness.service.spec.ts
- [X] T088 [P] [US4] Add Angular route, table, action, confirmation, and error-state tests in frontend/src/app/features/system-administration/system-administration-shell.component.spec.ts

### Implementation for User Story 4

- [X] T089 [US4] Add background job definition, run-history, heartbeat, and status procedures in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T090 [US4] Add background job DTOs and run-state models in src/AtithiSuite.Application/DTOs/SystemAdministration/ProductionReadinessDtos.cs
- [X] T091 [US4] Implement background job repository list, run, retry, disable, and heartbeat methods in src/AtithiSuite.Infrastructure/Repositories/BackgroundJobRepository.cs
- [X] T092 [US4] Implement background job administration service in src/AtithiSuite.Application/Services/BackgroundJobAdminService.cs
- [X] T093 [US4] Track dispatch runs, duration, errors, and worker heartbeat for the existing notification worker in src/AtithiSuite.Infrastructure/Notifications/NotificationDispatchWorker.cs
- [X] T094 [US4] Add required background job worker stubs and registration hooks in src/AtithiSuite.Infrastructure/BackgroundJobs/ProductionReadinessJobs.cs
- [X] T095 [US4] Implement dependency checks for database, cache placeholder, worker heartbeat, email provider, payment provider, and storage provider in src/AtithiSuite.Application/Services/SystemHealthService.cs
- [X] T096 [US4] Add liveness, readiness, and combined health endpoints in src/AtithiSuite.API/Controllers/SystemHealthController.cs
- [X] T097 [US4] Add System Administration background job, audit log, error log, failed notification, failed payment, support operation, and checklist endpoints in src/AtithiSuite.API/Controllers/SystemAdministrationController.cs
- [X] T098 [US4] Implement failed notification and failed payment query/retry orchestration in src/AtithiSuite.Application/Services/ProductionReadinessService.cs
- [X] T099 [US4] Implement support operations for retry job, resend notification, recalculate inventory, recalculate folio, unlock user, reset password, and reopen failed booking in src/AtithiSuite.Application/Services/ProductionReadinessService.cs
- [X] T100 [US4] Add support operation log procedures and repository methods in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql and src/AtithiSuite.Infrastructure/Repositories/ProductionReadinessRepository.cs
- [X] T101 [US4] Implement Angular production-readiness models and typed API calls in frontend/src/app/core/models/production-readiness.model.ts and frontend/src/app/core/services/production-readiness.service.ts
- [X] T102 [US4] Implement System Administration routes and shell tabs in frontend/src/app/features/system-administration/system-administration.routes.ts and frontend/src/app/features/system-administration/system-administration-shell.component.ts
- [X] T103 [US4] Implement Background Jobs admin page with run-now, retry, disable, and view-log actions in frontend/src/app/features/system-administration/background-jobs-page.component.ts
- [X] T104 [US4] Implement Audit Logs and Error Logs admin pages with filters and detail views in frontend/src/app/features/system-administration/audit-logs-page.component.ts and frontend/src/app/features/system-administration/error-logs-page.component.ts
- [X] T105 [US4] Implement Failed Notifications and Failed Payments admin pages with safe retry actions in frontend/src/app/features/system-administration/failed-notifications-page.component.ts and frontend/src/app/features/system-administration/failed-payments-page.component.ts
- [X] T106 [US4] Implement Inventory Tools and Data Recalculation Tools pages with reason-required confirmations in frontend/src/app/features/system-administration/inventory-tools-page.component.ts and frontend/src/app/features/system-administration/data-recalculation-tools-page.component.ts
- [X] T107 [US4] Implement System Health page and add System Administration navigation entry in frontend/src/app/features/system-administration/system-health-page.component.ts and frontend/src/app/shared/navigation/masters-setup-menu.config.ts

**Checkpoint**: User Story 4 gives support users production visibility and safe operational recovery.

---

## Phase 7: User Story 5 - Prepare Data, API, Deployment, and Test Gates for Go-Live (Priority: P2)

**Goal**: Finalize database constraints, soft-delete rules, file protection, OpenAPI groups, performance checks, E2E/UAT evidence, deployment gates, backups, monitoring, and go-live checklists.

**Independent Test**: Execute the readiness quickstart covering database validation, OpenAPI generation, performance smoke data, E2E scenarios, backup verification, CI/CD, and deployment checklist signoff.

### Tests and Contracts for User Story 5

- [X] T108 [P] [US5] Add OpenAPI audience grouping tests for Admin, Customer, Public, Mobile, Payment Webhook, Notification Webhook, and Reports APIs in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessOpenApiTests.cs
- [X] T109 [P] [US5] Add database constraint and required-index tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSqlScriptTests.cs
- [X] T110 [P] [US5] Add soft-delete and status-transition protection tests for business records in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessDataProtectionTests.cs
- [X] T111 [P] [US5] Add private/public file access tests for hotel images, room images, guest documents, invoices, receipts, registration cards, and payment documents in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessFileSecurityTests.cs
- [X] T112 [P] [US5] Add direct customer booking E2E scenario test in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessE2ETests.cs
- [X] T113 [P] [US5] Add walk-in, cancellation/refund, no-show, and maintenance block E2E scenario tests in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessE2ETests.cs
- [X] T114 [P] [US5] Add performance smoke seed and assertion harness for target data volume in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessPerformanceTests.cs
- [X] T115 [P] [US5] Add readiness checklist API tests for UAT, deployment, go-live, performance, and security checklist runs in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessChecklistTests.cs
- [X] T116 [P] [US5] Add Angular readiness checklist tests in frontend/src/app/features/system-administration/readiness-checklists-page.component.spec.ts

### Implementation for User Story 5

- [X] T117 [US5] Add OpenAPI audience tags, standard error responses, auth metadata, and mobile compatibility notes in src/AtithiSuite.API/Filters/ProductionReadinessOpenApiOperationFilter.cs
- [X] T118 [US5] Register OpenAPI audience grouping and standard response filters in src/AtithiSuite.API/Program.cs
- [X] T119 [US5] Add checkout date, positive payment amount, per-hotel number uniqueness, primary guest, active main folio, room assignment overlap, active default hotel, and room block consistency constraints in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T120 [US5] Add required performance indexes for bookings, room inventories, payments, invoices, folio charges, and notification queue scans in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T121 [US5] Replace hard-delete paths with status-change or void flows for bookings, payments, invoices, folios, charges, assignments, room histories, and booking histories in src/AtithiSuite.Infrastructure/Repositories/BookingRepository.cs, src/AtithiSuite.Infrastructure/Repositories/BookingPaymentRepository.cs, src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs, src/AtithiSuite.Infrastructure/Repositories/GuestFolioRepository.cs, and src/AtithiSuite.Infrastructure/Repositories/RoomStatusRepository.cs
- [X] T122 [US5] Add FileAssets table, policies, allowed-type seeds, and private/public storage procedures in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T123 [US5] Implement file asset storage policy, secure download, and signed URL abstraction in src/AtithiSuite.Application/Services/FileAssetService.cs
- [X] T124 [US5] Add private file download endpoints and public file metadata endpoints in src/AtithiSuite.API/Controllers/FileAssetsController.cs
- [X] T125 [US5] Update guest document, invoice, receipt, registration card, and payment document flows to use FileAsset authorization in src/AtithiSuite.Application/Services/CustomerDocumentService.cs, src/AtithiSuite.Application/Services/CheckoutService.cs, and src/AtithiSuite.Application/Services/BookingPaymentService.cs
- [X] T126 [US5] Add readiness checklist tables, seeded UAT/deployment/go-live checklist items, and approval procedures in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T127 [US5] Implement readiness checklist service and approval rules in src/AtithiSuite.Application/Services/ProductionReadinessService.cs
- [X] T128 [US5] Add readiness checklist endpoints in src/AtithiSuite.API/Controllers/SystemAdministrationController.cs
- [X] T129 [US5] Implement readiness checklist Angular page with evidence, waiver, approval, and status controls in frontend/src/app/features/system-administration/readiness-checklists-page.component.ts
- [X] T130 [US5] Add performance seed SQL for 10 hotels, 1000 rooms, 100000 bookings, 200000 payments, 100000 invoices, 500000 folio charges, and 1000000 notifications in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessPerformanceSeed.sql
- [X] T131 [US5] Add E2E scenario helper fixtures for direct booking, walk-in, cancellation, no-show, and maintenance block flows in tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessE2EFixtures.cs
- [X] T132 [US5] Add database backup and restore validation script for go-live evidence in database/production-backup-restore-validation.sql
- [X] T133 [US5] Add CI/CD production-readiness workflow for backend build/tests, Angular build/tests, SQL validation, Docker build, security scan, deployment, and smoke tests in .github/workflows/production-readiness.yml
- [X] T134 [US5] Update deployment, backup, provider, monitoring, rollback, UAT, and smoke-test instructions in specs/036-production-readiness-hardening/quickstart.md
- [X] T135 [US5] Update API audience contract documentation after implementation in specs/036-production-readiness-hardening/contracts/production-readiness-api.md
- [X] T136 [US5] Document monitoring signals, alert thresholds, and rollback evidence requirements in specs/036-production-readiness-hardening/quickstart.md

**Checkpoint**: User Story 5 provides go-live evidence and validates production data/API/deployment readiness.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Final verification, cleanup, and documentation that spans all user stories.

- [X] T137 [P] Run production-readiness backend tests and record command/results in specs/036-production-readiness-hardening/quickstart.md
- [X] T138 [P] Run focused affected backend module tests and record command/results in specs/036-production-readiness-hardening/quickstart.md
- [X] T139 [P] Run Angular build and System Administration specs and record command/results in specs/036-production-readiness-hardening/quickstart.md
- [X] T140 [P] Review all OpenAPI paths for standard error envelopes and authorization metadata in specs/036-production-readiness-hardening/contracts/production-readiness-api.md
- [X] T141 [P] Review production configuration keys for secrets, CORS, providers, rate limits, storage, health checks, and worker schedules in src/AtithiSuite.API/appsettings.json
- [X] T142 [P] Review SQL rollback safety and additive migration order in src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
- [X] T143 [P] Review Angular responsive behavior for all System Administration pages in frontend/src/app/features/system-administration/system-administration-shell.component.ts
- [X] T144 [P] Remove dead code and align naming after implementation in src/AtithiSuite.Application/DTOs/SystemAdministration/ProductionReadinessDtos.cs
- [X] T145 [P] Update feature documentation with residual risks and deferred provider integrations in specs/036-production-readiness-hardening/plan.md
- [X] T146 Run full go-live quickstart validation and record signoff notes in specs/036-production-readiness-hardening/quickstart.md

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1 - Setup**: No dependencies.
- **Phase 2 - Foundational**: Depends on Phase 1 and blocks all user stories.
- **Phase 3 - US1 Security**: Depends on Phase 2.
- **Phase 4 - US2 Audit/Error/Logging**: Depends on Phase 2 and can run beside US1 after shared error scaffolding exists.
- **Phase 5 - US3 Concurrency**: Depends on Phase 2 and should coordinate with US2 for conflict error mapping.
- **Phase 6 - US4 Operations**: Depends on Phase 2; benefits from US2 logs and US3 idempotency but can build APIs/UI independently.
- **Phase 7 - US5 Go-Live Gates**: Depends on Phase 2 and should be finalized after US1-US4 surfaces stabilize.
- **Phase 8 - Polish**: Depends on all desired user stories.

### User Story Dependencies

- **US1 (P1)**: Security MVP; first deployable slice after foundation.
- **US2 (P1)**: Audit/error/logging; can be implemented in parallel with US1 but should be complete before production go-live.
- **US3 (P1)**: Concurrency protection; can be implemented in parallel with US1/US2 by a database-focused worker.
- **US4 (P2)**: Operational visibility and support tools; can start after foundation and integrate logs/jobs as they become available.
- **US5 (P2)**: Readiness evidence and deployment gates; finalizes after core hardening slices are available.

### Within Each User Story

- Write tests first and confirm they fail or expose missing behavior.
- Add or update SQL/data model contracts before repository implementation.
- Implement Application services before API controllers.
- Expose API contracts before Angular pages consume them.
- Keep backend authorization and business rules authoritative; Angular guards are only usability aids.

## Parallel Execution Examples

### US1 Security

Parallel candidates after Phase 2:

```text
T027, T028, T029, T030, T031, T032, T033
T036 and T037 can run separately from T040 and T041
T045 can run separately from T046
```

### US2 Audit/Error/Logging

Parallel candidates after Phase 2:

```text
T048, T049, T050, T051
T057 and T058 can run separately from T064
T060, T061, T062, and T063 can be split by module ownership
```

### US3 Concurrency

Parallel candidates after Phase 2:

```text
T067, T068, T069, T070, T071
T074, T075, T076, T077, T078, and T079 can be split by repository ownership
```

### US4 Operations

Parallel candidates after Phase 2:

```text
T083, T084, T085, T086, T087, T088
T095 and T096 can run separately from T091 and T092
T103, T104, T105, T106, and T107 can be split by Angular page ownership
```

### US5 Go-Live Gates

Parallel candidates after Phase 2:

```text
T108, T109, T110, T111, T112, T113, T114, T115, T116
T117 and T118 can run separately from T119 and T120
T122, T123, T124, and T125 can be split by storage/API/service ownership
```

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 (US1 security boundaries).
3. Validate the full security regression matrix from [quickstart.md](./quickstart.md).
4. Demo customer isolation, staff hotel isolation, refund restriction, rate limiting, upload rejection, and webhook signature rejection.

### Production Hardening Increment

1. Complete US2 to make errors, audit logs, and production logs trustworthy.
2. Complete US3 to protect booking, payment, inventory, assignment, folio, invoice, and maintenance consistency.
3. Complete US4 to give support users operational visibility and recovery actions.
4. Complete US5 to finalize constraints, OpenAPI, performance, E2E, UAT, deployment, backup, monitoring, and go-live evidence.

### Validation Gates

1. Backend tests: `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter ProductionReadiness`
2. Focused regression tests: `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter "IdentityAccess|NewReservation|Customer|Communication|Reports|Housekeeping|Checkout"`
3. Angular build/tests: `npm run build` and targeted System Administration specs under `frontend/src/app/features/system-administration/`
4. OpenAPI review: `/swagger/v1/swagger.json`
5. Go-live quickstart: [quickstart.md](./quickstart.md)
