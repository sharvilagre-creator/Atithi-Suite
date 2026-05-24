# Feature Specification: Production Readiness + System Hardening Module

**Feature Branch**: `036-production-readiness-hardening`  
**Created**: 2026-05-22  
**Status**: Draft  
**Input**: User description: "Production Readiness + System Hardening Module covering security, permissions, audit logs, standardized errors, concurrency, background jobs, API documentation, database backups, monitoring, logging, deployment, testing, data protection, and support/admin operations before go-live."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Enforce Production Security Boundaries (Priority: P1)

As a hotel owner or platform administrator, I need every sensitive API and workflow to enforce role, hotel, customer, and ownership checks so that customers, staff, and public callers can only access data and actions they are allowed to use.

**Why this priority**: Security and tenant isolation are go-live blockers; the system cannot be considered production ready if customer booking data, hotel financial actions, or admin APIs can be reached by the wrong actor.

**Independent Test**: Run security-focused API tests with customer, staff, front desk, housekeeping, accountant, manager, owner, and admin tokens and verify every listed allow/deny rule.

**Acceptance Criteria**:

1. **Given** two customers with separate bookings, **When** one customer requests or mutates the other customer's booking, **Then** the API returns a standardized forbidden or not-found response and no booking data is leaked.
2. **Given** staff assigned to Hotel A only, **When** they call APIs for Hotel B, **Then** the request is denied by backend authorization or ownership scope checks.
3. **Given** a front desk user, **When** they attempt to change financial settings, process refunds, or view restricted financial reports, **Then** the request is denied unless they also have the required permission.
4. **Given** a housekeeping user, **When** they request financial reports, payment history, folio financial details, or refund operations, **Then** the request is denied.
5. **Given** a refund request, **When** the caller lacks manager or accountant refund permission, **Then** the refund is blocked and audited.
6. **Given** a public API request, **When** the caller exceeds configured request limits, **Then** rate limiting rejects further requests with a documented response.
7. **Given** an uploaded file, **When** its type, extension, size, content signature, or access scope is invalid, **Then** the upload is rejected and no file is stored as trusted content.
8. **Given** a payment webhook, **When** the signature is missing or invalid, **Then** the event is rejected, logged, and excluded from payment state changes.

---

### User Story 2 - Standardize Audit, Error, and Logging Behavior (Priority: P1)

As an operations manager, I need security-sensitive and business-critical changes to produce structured audit logs, API errors, and operational logs so that production incidents can be investigated without exposing sensitive data.

**Why this priority**: Traceability, compliance, and support diagnostics are required before go-live, especially around booking, payment, inventory, permissions, and provider settings.

**Independent Test**: Execute representative booking, payment, inventory, room, user-permission, provider-setting, login, export, print, download, and failure workflows and verify audit records, log records, error bodies, and trace IDs.

**Acceptance Criteria**:

1. **Given** a hotel setting, room type, room rate, inventory, booking, payment, refund, room assignment, check-in, room move, checkout, invoice, folio charge, room status, maintenance block, permission, or provider setting is changed, **When** the request succeeds, **Then** an audit log records actor, hotel, entity, action, safe before/after values, IP address, user agent, trace/correlation context, and UTC timestamp.
2. **Given** an API request fails validation, authorization, concurrency, payment processing, availability, status transition, duplicate detection, or missing configuration checks, **When** the response is returned, **Then** it follows the standard error envelope with `success`, `message`, `errors`, and `traceId`.
3. **Given** an API error, payment webhook failure, booking confirmation failure, inventory conflict, notification failure, background job failure, login failure, unauthorized access attempt, slow request, or database timeout occurs, **When** structured logs are emitted, **Then** logs include trace ID, user ID when known, hotel ID when known, request path, HTTP method, status code, elapsed time, safe error details, exception details for internal sinks, and UTC timestamp.
4. **Given** sensitive records are returned from any API, **When** the response is serialized, **Then** secrets, payment credentials, full OTPs, password hashes, private documents, and unnecessary personally sensitive data are not exposed.

---

### User Story 3 - Protect Booking, Payment, and Inventory Concurrency (Priority: P1)

As a reservation manager, I need booking, room assignment, payment, folio, invoice, and maintenance operations to be concurrency safe so that production users cannot overbook rooms, duplicate numbers, or corrupt financial records.

**Why this priority**: Hotel availability and financial correctness depend on transactional consistency under simultaneous customer and staff activity.

**Independent Test**: Run concurrent API and repository tests that attempt conflicting bookings, assignments, invoice generation, receipt creation, payment collection, folio updates, and maintenance blocks.

**Acceptance Criteria**:

1. **Given** only one room remains available for a date range, **When** two customers attempt to book it at the same time, **Then** at most one booking is confirmed and inventory never becomes negative.
2. **Given** one physical room is assignable, **When** two staff assign it to overlapping bookings at the same time, **Then** at most one assignment succeeds.
3. **Given** invoice, booking, and receipt numbers are generated per hotel, **When** concurrent requests generate numbers, **Then** every number remains unique per hotel.
4. **Given** duplicate payment webhook or payment collection retries occur, **When** an idempotency key or provider event ID has already been processed, **Then** the system returns the existing result without creating duplicate payment or receipt records.
5. **Given** maintenance blocks or manual inventory changes are created, **When** concurrent requests exceed available room counts, **Then** the system rejects the excess change and records the conflict.

---

### User Story 4 - Operate and Observe Production Background Work (Priority: P2)

As a system administrator, I need a System Administration area to view health, background jobs, logs, failures, and retry actions so that production support can diagnose and recover operational failures without database access.

**Why this priority**: Background jobs and operational tooling are required for reminders, cleanup, support recovery, and production monitoring after go-live.

**Independent Test**: Run and fail representative background jobs, then verify the admin UI/API shows status, timing, logs, disable/retry/run-now actions, and health details.

**Acceptance Criteria**:

1. **Given** required jobs exist, **When** an admin opens System Administration > Background Jobs, **Then** they can see job name, last run, next run, status, duration, error message, and actions for run now, retry, disable, and view logs.
2. **Given** notification, payment, booking, housekeeping, maintenance, cleanup, or aggregation jobs fail, **When** support users open the admin operations screens, **Then** failures are visible with traceable logs and retry or recovery actions when safe.
3. **Given** health endpoints are called, **When** `/api/health`, `/api/health/ready`, and `/api/health/live` respond, **Then** readiness verifies database connection, cache if configured, background worker state, email provider, payment provider, and storage provider while liveness verifies the API process is responsive.
4. **Given** production monitoring is configured, **When** critical signals degrade, **Then** operators have logs and health status sufficient to detect API errors, slow requests, database timeouts, failed jobs, failed notifications, and payment webhook failures.

---

### User Story 5 - Prepare Data, API, Deployment, and Test Gates for Go-Live (Priority: P2)

As the go-live owner, I need database constraints, backups, API documentation, performance validation, deployment checks, and end-to-end business-flow tests completed so that UAT and production release can proceed with evidence.

**Why this priority**: Security alone is not enough; go-live requires repeatable validation, documented APIs, protected data, and deployable environments.

**Independent Test**: Execute the readiness quickstart covering database validation, OpenAPI generation, performance smoke data, E2E scenarios, backup verification, CI/CD, and deployment checklist signoff.

**Acceptance Criteria**:

1. **Given** the API surface is finalized, **When** OpenAPI documentation is generated, **Then** Admin, Customer, Public, Mobile, Payment Webhook, Notification Webhook, and Reports API groups include schemas, auth rules, rate limits where applicable, and standard error responses.
2. **Given** database constraints are applied, **When** invalid checkout dates, non-positive payment amounts, duplicate per-hotel numbers, duplicate primary guests, duplicate active main folios, overlapping room assignments, duplicate active default hotels, or inconsistent room blocks are attempted, **Then** the database or service layer rejects them safely.
3. **Given** business records such as bookings, payments, invoices, folios, folio charges, assignments, room-status histories, and booking-status histories, **When** users remove or reverse actions, **Then** records are status changed or voided instead of hard deleted.
4. **Given** realistic data volumes are loaded, **When** booking list, booking planner/calendar, reports, dashboard, availability search, customer search, guest search, payment history, invoice list, and notification logs are exercised, **Then** indexes and server-side paging/filtering keep response times within documented performance targets.
5. **Given** public and private files exist, **When** users view or download files, **Then** public files are accessible as intended while private guest documents, invoices, receipts, registration cards, and payment documents require authentication and authorization.
6. **Given** end-to-end scenarios are executed, **When** direct booking, walk-in, cancellation, no-show, and maintenance block flows complete, **Then** inventory, booking status, payments, refunds, folios, invoices, notifications, housekeeping, and room availability end in the expected states.
7. **Given** UAT and production deployment checklists are run, **When** release is approved, **Then** database backup, secrets, SSL, domain, providers, live payment keys, admin user, hotel data, rooms, rates, inventory, templates, reports, monitoring, and smoke tests are verified.

### Edge Cases

- Invalid, expired, revoked, or mismatched JWT/refresh tokens are used during privileged actions.
- Customers attempt to infer another booking via sequential IDs, search filters, exported files, or error messages.
- Staff have overlapping role assignments or are removed from a hotel while an API request is in flight.
- Admin-only APIs are accidentally routed through public or customer route groups.
- Payment webhooks arrive out of order, duplicated, replayed, unsigned, or with mismatched hotel/payment identifiers.
- File uploads have valid extensions but invalid MIME types or dangerous content signatures.
- Concurrent updates collide on row versions, unique indexes, number sequences, or idempotency keys.
- Background jobs overlap, time out, fail mid-batch, or retry after partial success.
- Health checks must avoid exposing secrets or provider credentials while still reporting actionable status.
- Database backups succeed but restore validation fails.
- Logs and audit records contain sensitive values that must be masked or omitted.
- Production deployment succeeds but smoke tests detect migration, provider, or configuration failure.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST define and enforce permissions for `booking.view`, `booking.create`, `booking.edit`, `booking.cancel`, `booking.no-show`, `payment.collect`, `payment.refund`, `checkin.perform`, `checkout.perform`, `folio.post-charge`, `folio.void-charge`, `housekeeping.task.update`, `maintenance.request.update`, `report.view`, `notification.manage`, `customer.api.access`, and `admin.manage`.
- **FR-002**: System MUST enforce customer ownership checks on customer booking, payment, profile, document, invoice, and notification-related APIs.
- **FR-003**: System MUST enforce hotel assignment or hotel scope checks on staff, front desk, housekeeping, maintenance, manager, accountant, owner, and admin APIs.
- **FR-004**: System MUST restrict admin APIs, financial settings, financial reports, refund processing, provider settings, user permissions, and support operations to roles and permissions explicitly allowed for each action.
- **FR-005**: System MUST configure JWT expiry, refresh-token rotation/revocation, password/OTP hashing, OTP expiration, login lockout or throttling, and safe session audit tracking.
- **FR-006**: System MUST apply rate limiting to public APIs, customer APIs, login/OTP APIs, upload APIs, and webhook endpoints according to endpoint risk.
- **FR-007**: System MUST configure production CORS to approved origins only and document environment-specific origin configuration.
- **FR-008**: System MUST validate all API inputs with consistent validation errors and backend-owned business rules for booking, pricing, cancellation, payment, inventory, availability, and status transitions.
- **FR-009**: System MUST validate file upload type, extension, content signature where practical, size, storage scope, and authorization before accepting or serving files.
- **FR-010**: System MUST verify payment webhook signatures before processing any payment, refund, or booking-status change from provider events.
- **FR-011**: System MUST add or confirm audit logging for hotel settings, room types, room rates, inventory, bookings, cancellations, no-shows, payments, refunds, assignments, check-ins, room moves, checkouts, invoices, folio charges, room status, maintenance blocks, user permissions, provider settings, login, logout, export, print, and download actions.
- **FR-012**: System MUST use a standard API error response envelope with `success`, `message`, `errors`, and `traceId`.
- **FR-013**: System MUST standardize error codes including `VALIDATION_ERROR`, `UNAUTHORIZED`, `FORBIDDEN`, `NOT_FOUND`, `CONCURRENCY_CONFLICT`, `ROOM_NOT_AVAILABLE`, `PAYMENT_FAILED`, `BOOKING_NOT_CANCELLABLE`, `INVALID_STATUS_TRANSITION`, `DUPLICATE_RECORD`, `RATE_NOT_CONFIGURED`, and `INVENTORY_NOT_CONFIGURED`.
- **FR-014**: System MUST protect concurrency on room inventories, hotel number sequences, bookings, booking payments, guest folios, folio charges, invoices, rooms, room assignments, and room maintenance blocks with transactions, row versions, unique indexes, and idempotency keys as appropriate.
- **FR-015**: System MUST provide required background jobs for booking hold expiry, notification dispatch, notification retry, check-in reminders, checkout reminders, payment reminders, daily manager summary, housekeeping overdue tasks, maintenance overdue requests, report aggregation, and database cleanup.
- **FR-016**: System MUST provide System Administration screens for audit logs, error logs, background jobs, failed notifications, failed payments, inventory tools, data recalculation tools, and system health.
- **FR-017**: System MUST support admin operations to resend notifications, retry failed jobs, recalculate inventory, recalculate folio, unlock user, reset user password, and reopen a failed booking when policy permits.
- **FR-018**: System MUST provide structured centralized logging for API errors, webhook failures, booking confirmation failures, inventory conflicts, notification failures, job failures, login failures, unauthorized access, slow requests, and database timeout errors.
- **FR-019**: System MUST provide `/api/health`, `/api/health/ready`, and `/api/health/live` endpoints with safe status information.
- **FR-020**: System MUST finalize OpenAPI documentation by audience for Admin APIs, Customer APIs, Public APIs, Mobile APIs, Payment Webhooks, Notification Webhooks, and Reports APIs.
- **FR-021**: System MUST enforce or document database consistency constraints for dates, positive amounts, per-hotel number uniqueness, primary guest uniqueness, active main folio uniqueness, room-assignment date overlap prevention, one active default hotel per owner, and maintenance/inventory consistency.
- **FR-022**: System MUST prevent hard deletion of business records for bookings, payments, invoices, guest folios, folio charges, room assignments, room status histories, and booking status histories unless a documented retention or legal purge process applies.
- **FR-023**: System MUST add or verify required indexes for bookings by hotel/date/status, room inventories by hotel/type/date, payments by hotel/paid date, invoices by hotel/invoice date, folio charges by hotel/charge date, and notification queue by queue status/scheduled time.
- **FR-024**: System MUST classify file storage into public and private files and require authorization for private guest documents, invoices, receipts, registration cards, and payment documents.
- **FR-025**: System MUST include full end-to-end test scenarios for direct customer booking, walk-in booking, cancellation/refund, no-show, and maintenance block flows.
- **FR-026**: System MUST include UAT checklists for owner/manager, front desk, reservation staff, accountant, housekeeping supervisor, housekeeping staff, maintenance staff, and customer roles.
- **FR-027**: System MUST define Development, QA, UAT, and Production deployment readiness gates including backend build/tests, Angular build/tests, database migration validation, Docker build, security scan, deployment, and smoke tests.
- **FR-028**: System MUST define production go-live checklist items for database backup, secrets, SSL, domain, email/SMS/WhatsApp providers, live payment keys, admin user, hotel data, rooms/rates/inventory, notification templates, reports, monitoring, and rollback.
- **FR-029**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-030**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST define additive database migration impact for audit logs, operational logs, job status, health/provider status, idempotency, indexes, constraints, and support-admin data.
- **OR-002**: Feature MUST define audit retention, log retention, masking, and access permissions for audit and error logs.
- **OR-003**: Feature MUST define monitoring signals, alert thresholds, health probes, deployment rollback strategy, and database restore validation.
- **OR-004**: Feature MUST define production configuration keys without storing secrets in source-controlled files or frontend code.
- **OR-005**: Feature MUST define safe rollout order so database additions, API middleware, background workers, admin UI, and stricter security checks can be deployed without interrupting active hotel operations.

### Key Entities *(include if feature involves data)*

- **AuditLog**: Immutable record of a user or system action against an entity, including hotel, actor, action type, safe before/after JSON, request metadata, trace/correlation context, and UTC timestamp.
- **ApiErrorLog**: Structured internal log record for API failures, slow requests, unauthorized attempts, timeout errors, and exception details with trace context.
- **BackgroundJobDefinition**: Configurable job metadata such as job name, schedule, enabled state, concurrency policy, retry policy, and admin visibility.
- **BackgroundJobRun**: Execution record for a job run, including status, timing, duration, error message, trace ID, and retry/run-now relationship.
- **HealthCheckStatus**: Read model exposing readiness/liveness status for database, cache, background worker, email provider, payment provider, and storage provider.
- **IdempotencyRecord**: Record of externally retryable or provider-driven requests keyed by scope and idempotency key/provider event ID.
- **PermissionCatalogEntry**: Canonical permission key, display name, category, and default role assignment guidance.
- **FileAssetPolicy**: Classification and access policy for public and private uploaded/generated files, including allowed types, size limits, and storage container/scope.
- **SupportOperationLog**: Audit trail for support/admin recovery actions such as retry job, resend notification, recalculate inventory, recalculate folio, unlock user, reset password, and reopen failed booking.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of listed security checks have automated API tests proving allow and deny paths for customer, staff, front desk, housekeeping, accountant, manager, owner, and admin access.
- **SC-002**: 100% of listed audit actions produce audit records with hotel, actor, entity, action, timestamp, request metadata, and safe before/after values where applicable.
- **SC-003**: 100% of API failures covered by validation, auth, not-found, concurrency, payment, booking, duplicate, status, rate, and inventory checks return the standard error envelope with trace ID.
- **SC-004**: Concurrent booking, assignment, invoice, receipt, payment, folio, inventory, and maintenance-block tests prove no negative inventory, duplicate numbers, duplicate receipts, duplicate active folios, or overlapping room assignments.
- **SC-005**: Health endpoints and admin background job screens expose current status for database, worker, email provider, payment provider, storage provider, job history, retries, and last error without exposing secrets.
- **SC-006**: OpenAPI documentation is generated and reviewed for Admin, Customer, Public, Mobile, Payment Webhook, Notification Webhook, and Reports API audiences.
- **SC-007**: Performance smoke tests against at least 10 hotels, 1,000 rooms, 100,000 bookings, 200,000 payments, 100,000 invoices, 500,000 folio charges, and 1,000,000 notifications meet documented page/search/report response targets.
- **SC-008**: Go-live checklist has signoff evidence for backups, secrets, SSL, domain, provider configuration, payment live keys, admin user, hotel data, inventory/rates, templates, reports, monitoring, deployment, rollback, and smoke tests.

## Assumptions

- The existing ASP.NET Core API, Angular app, JWT authentication, permission model, SQL Server database, Dapper repositories, and OpenAPI setup will be extended rather than replaced.
- The production-readiness module is a hardening and operations layer over existing modules; it does not create a separate microservice.
- Existing payment, email/SMS/WhatsApp, cache, and storage providers may be represented by configurable adapters or mocked health checks until live provider credentials are available.
- Background jobs can use the existing hosted-worker pattern for MVP; an external scheduler can be introduced later only with a future operational justification.
- Production performance targets will be validated with representative seed/load scripts and can be tuned per endpoint, but server-side paging and indexed queries are mandatory.
- Virus scanning is included as a pluggable policy where infrastructure is available; file type, size, scope, and authorization checks are required in the MVP.
- UAT signoff and deployment evidence may be stored as documentation/checklists under the feature spec before implementation tasks are generated.
