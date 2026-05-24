# Feature Specification: Notification Module

**Feature Branch**: `029-notification-module`
**Created**: 2026-05-15
**Status**: Draft
**Input**: Notification module requirements for Email, SMS, WhatsApp, future Push/In-app, template management, queueing, retry, logs, responsive UI, and stored-procedure-backed data operations.

## User Scenarios & Testing

### Scenario 1 - Manage Notification Templates (Priority: P1)

Admin and manager users can create, edit, preview, clone, activate, and inactivate notification templates for hotel-specific and global defaults.

**Why this priority**: Templates are the source of every automated and manual notification, and the existing template master must become operational before events can safely queue messages.

**Independent Test**: Create an Email template for `BOOKING_CONFIRMED`, preview it with sample variables, verify the rendered subject/body, and confirm the list remains usable on mobile and desktop widths.

**Acceptance Criteria**

1. Given a global default template and no hotel-specific override, when a booking confirmation notification is rendered, then the global active template is used.
2. Given a hotel-specific active template exists for the same template code, channel, and language, when the same event is rendered, then the hotel-specific template is used.
3. Given an Email template is saved without a subject, when validation runs, then the API rejects the request.
4. Given a template body contains `{{GuestName}}`, when preview sample data provides `GuestName`, then the preview replaces the token with the supplied value.
5. Given a template body contains a missing required variable, when production rendering runs, then rendering fails and the notification is not sent.

### Scenario 2 - Queue Event-Driven Email Notifications (Priority: P1)

Booking, payment, refund, and invoice flows raise notification events after their database transactions commit. The notification module resolves recipients, templates, variables, settings, and channel enablement, then inserts messages into the queue.

**Why this priority**: The most important architectural rule is that business modules raise events and never send Email/SMS/WhatsApp directly inside transactional methods.

**Independent Test**: Complete a booking confirmation flow, verify the booking transaction commits, then verify one guest Email queue item is inserted with an idempotency key.

**Acceptance Criteria**

1. Given a booking transaction fails and rolls back, when the business method exits, then no notification queue item is created.
2. Given a booking is confirmed successfully, when the event publisher runs after commit, then a `BOOKING_CONFIRMED` Email is queued for the guest if email is enabled and a guest email exists.
3. Given the same event is published twice with the same entity, channel, and recipient, when the queue stored procedure runs, then only one active queue item is created.
4. Given hotel notification settings disable booking confirmation email, when the event is published, then the message is skipped and an auditable skip log is written.

### Scenario 3 - Dispatch, Retry, and Log Notifications (Priority: P1)

Operations users can monitor pending, sent, failed, cancelled, and skipped notifications. A background worker sends due messages, retries failed provider calls, and writes immutable delivery logs.

**Why this priority**: Hotel support needs reliable, retryable, and auditable notification delivery rather than fire-and-forget sends.

**Independent Test**: Queue a pending Email, run the dispatch worker against a sandbox provider, and verify queue status, attempt count, sent timestamp, provider fields, and log entry.

**Acceptance Criteria**

1. Given a pending queue item is due, when the dispatcher claims it, then the status becomes `Processing` before the provider call.
2. Given the provider accepts the message, when the dispatcher completes, then the queue status becomes `Sent` and a `Sent` log exists.
3. Given the provider fails and attempts remain, when the dispatcher completes, then the queue returns to `Pending`, attempt count increments, and next schedule follows retry policy.
4. Given maximum attempts are exhausted, when the provider fails again, then the queue status becomes `Failed` and a failed log exists.
5. Given a failed notification is retried manually, when the user selects Retry, then the queue item becomes pending and is eligible for dispatch.

### Scenario 4 - Review Queue and Delivery History (Priority: P1)

Admin, manager, front desk, and accounts users can filter notification queue and logs by hotel, event, channel, recipient, status, date, and related booking/payment/invoice.

**Why this priority**: Support staff must be able to answer "was the guest informed?" from a central screen and from related booking views.

**Independent Test**: Open the queue and logs pages on desktop and mobile, apply filters, view a message, retry a failed item, cancel a pending item, and open related booking context when available.

**Acceptance Criteria**

1. Given many queue rows exist, when the queue screen opens, then rows are server-paged and filterable without horizontal page overflow.
2. Given a log row relates to a booking, when the user views details, then event, channel, recipient, provider status, error, related entity, and timestamps are visible.
3. Given a pending queue item is cancelled, when cancellation succeeds, then it no longer dispatches and a cancelled log remains.

### Scenario 5 - Prepare SMS, WhatsApp, Push, In-app, and Reminders (Priority: P2)

The module models channel, provider, rule, and scheduled reminder behavior so SMS and WhatsApp can be enabled after Email MVP without redesign.

**Why this priority**: The requested module must include Email, SMS, WhatsApp, future Push, future In-app, and scheduled reminder paths, even if only Email dispatch is implemented first.

**Independent Test**: Configure SMS and WhatsApp templates/settings as inactive or provider-disabled, publish supported events, and verify the module records skipped decisions without provider calls.

**Acceptance Criteria**

1. Given a supported event has Email, SMS, and WhatsApp channels configured, when channel settings are enabled later, then the same queue/event flow can queue each channel independently.
2. Given check-in reminder scheduling is enabled in a later slice, when the job finds tomorrow's confirmed bookings, then it queues `CHECKIN_REMINDER` notifications through the same queue stored procedure.
3. Given Push and In-app are not implemented in MVP, when templates are listed, then those channels are modeled but not dispatched until provider implementations exist.

## Edge Cases

- Duplicate event publication must not create duplicate messages for the same hotel, event code, channel, related entity, and recipient address.
- Business transactions that roll back must not queue or send notifications.
- Missing recipient address, missing active template, disabled settings, disabled provider, or disabled rule must create a skipped decision instead of throwing in the business module.
- Email requires subject; SMS/WhatsApp must use plain text and should be length-aware.
- Missing required variables must fail rendering for production sends.
- Template preview may replace missing sample variables with blank and show warnings.
- Queue rows stuck in `Processing` beyond a timeout must be recoverable by retry logic.
- Provider secrets must never be stored in UI, source code, or database plaintext.
- Guest messages must not include full ID proof numbers, card details, secrets, or internal staff remarks.
- Attachments must be linked by URL/storage path, not stored as binary in queue rows.

## Requirements

### Functional Requirements

- **FR-001**: System MUST expose notification template list, detail, create, update, soft delete/inactivate, clone, preview, and test-send operations.
- **FR-002**: System MUST use stored procedures for notification template, variable, rule, queue, log, attachment, preview-supporting lookup, retry, cancel, resend, and manual-send data operations.
- **FR-003**: System MUST support channel values `Email`, `SMS`, `WhatsApp`, `Push`, and `InApp`; MVP dispatches Email and prepares data/rules for SMS and WhatsApp.
- **FR-004**: System MUST use stable event/template codes such as `BOOKING_CONFIRMED`, `BOOKING_CANCELLED`, `PAYMENT_RECEIVED`, `REFUND_PROCESSED`, and `INVOICE_GENERATED`.
- **FR-005**: System MUST implement MVP events for `BOOKING_CONFIRMED`, `BOOKING_CANCELLED`, `PAYMENT_RECEIVED`, `REFUND_PROCESSED`, and `INVOICE_GENERATED`.
- **FR-006**: System MUST model later events for check-in reminders, checkout reminders, no-show, housekeeping task assignment, maintenance request assignment, and daily manager summary.
- **FR-007**: Business modules MUST raise notification events after commit and MUST NOT directly send Email/SMS/WhatsApp inside booking, payment, check-in, checkout, housekeeping, or maintenance methods.
- **FR-008**: Notification event handling MUST resolve recipient, channel enablement, template, variables, schedule, priority, idempotency key, and attachments before inserting queue rows.
- **FR-009**: Template lookup MUST prefer hotel-specific active templates and fall back to global active/default templates.
- **FR-010**: Template rendering MUST use `{{VariableName}}` placeholders and fail production rendering when a required variable is missing.
- **FR-011**: Queue insertion MUST enforce idempotency using a deterministic key based on hotel, event code, channel, related entity, and recipient address.
- **FR-012**: Dispatcher MUST process `Pending` queue rows where scheduled time is due, update attempts, status, provider fields, errors, and delivery logs.
- **FR-013**: Retry MUST support at least three attempts with delayed retry after failures.
- **FR-014**: Users with permission MUST be able to retry failed queue items, cancel pending items, mark items skipped, and resend from logs.
- **FR-015**: Queue and logs APIs MUST be filterable by hotel, event code, channel, status, recipient, date range, related entity type, and related entity id.
- **FR-016**: Angular Communication UI MUST provide responsive pages for Notification Templates, Notification Queue, and Notification Logs.
- **FR-017**: Existing `HotelNotificationSettings` MUST be reused for common enablement flags and sender display values.
- **FR-018**: Existing `HotelIntegrationSettings` MUST be reused for provider metadata and secret references unless a later provider-settings table is explicitly required.
- **FR-019**: Provider secrets MUST be represented only as secret references, never raw values.
- **FR-020**: OpenAPI contracts MUST document schemas, authorization, request/response examples, and error responses for all public notification endpoints.

### Operational Requirements

- **OR-001**: Add a database script for notification tables, compatibility changes to existing template storage, indexes, and stored procedures.
- **OR-002**: Add monitoring signals for pending queue age, failed notifications, retry exhaustion, dispatcher errors, and provider configuration status.
- **OR-003**: Delivery logs are operational audit records and MUST retain skipped, cancelled, sent, and failed outcomes.
- **OR-004**: Rollback MUST stop the dispatcher first, then leave logs/queue rows available for audit unless an approved data retention policy allows removal.
- **OR-005**: Background worker configuration MUST be environment-based and Docker-ready.

### Key Entities

- **NotificationTemplate**: Hotel-specific or global template for event/template code, channel, language, subject, body, HTML flag, default flag, and status.
- **NotificationTemplateVariable**: Allowed variables per template type with descriptions and examples.
- **NotificationRule**: Hotel event/channel/recipient enablement, optional template override, schedule behavior, and status.
- **NotificationQueueItem**: Outbox row waiting for dispatch, including recipient, rendered content, template, related entity, priority, status, schedule, attempts, provider fields, idempotency key, and row version.
- **NotificationLog**: Immutable delivery or skipped/cancelled history row linked to a queue item where applicable.
- **NotificationAttachment**: Linked file metadata for voucher, receipt, invoice, or registration card attachments.
- **NotificationEventPayload**: Internal application event containing event code, hotel, related entity, recipient hints, variables, and attachments.
- **NotificationProviderConfiguration**: Provider metadata and secret references sourced from hotel integration settings.

## Success Criteria

- **SC-001**: Admin/manager users can create and preview the five MVP Email templates without API validation errors.
- **SC-002**: Booking confirmation, booking cancellation, payment received, refund processed, and invoice generated events each queue exactly one guest Email when enabled and recipient data exists.
- **SC-003**: Duplicate publication of the same MVP event does not create duplicate active queue rows.
- **SC-004**: Failed Email sends retry automatically and become `Failed` after configured attempts with visible error details.
- **SC-005**: Queue and logs pages remain usable with no page-level horizontal overflow on mobile, tablet, and desktop viewports.
- **SC-006**: OpenAPI and backend tests prove notification data operations call stored procedures rather than inline repository CRUD for the module.

## Assumptions

- Email is the MVP provider channel; SMS, WhatsApp, Push, and In-app are modeled and can be enabled in later slices.
- Existing authentication roles are reused with new notification permission policies.
- Existing `NotificationTemplates`, `HotelNotificationSettings`, and `HotelIntegrationSettings` tables may need compatibility migrations rather than destructive replacement.
- The first dispatcher can be an ASP.NET Core hosted background service; a separate worker service or broker can be introduced later without changing queue semantics.
- Attachments are represented as file URLs or storage paths produced by invoice/receipt/voucher modules.
