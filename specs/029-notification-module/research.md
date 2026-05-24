# Research: Notification Module

## Decision: Stored-procedure-backed notification repository

**Rationale**: The user explicitly requires stored procedures for data operations. The existing Communication template CRUD path uses EF-style repository access today, so the notification module should refactor template CRUD and add queue/log operations through Dapper `CommandType.StoredProcedure` calls. This matches the recent Reports module pattern and gives deterministic idempotency, claiming, retry, and status updates in SQL Server.

**Alternatives considered**: Continuing EF Core for templates was rejected because the module requirement covers data operations broadly. Inline Dapper SQL was rejected because it weakens the stored-procedure guarantee and makes queue claim/retry consistency harder to test.

## Decision: NotificationQueue as outbox, hosted dispatcher as MVP worker

**Rationale**: Queue rows represent durable work created after business transactions commit. A hosted `BackgroundService` can claim due rows, call providers, update status, and write logs without adding broker infrastructure. The database queue remains compatible with a future separate worker service or message broker.

**Alternatives considered**: Sending directly from booking/payment services was rejected because it can send messages for rolled-back transactions. Adding RabbitMQ/Azure Service Bus now was rejected because the existing system is a modular monolith and SQL outbox is enough for the MVP.

## Decision: Application event publisher after commit

**Rationale**: Business modules should emit events after their own transaction completes, then the notification module handles recipient, template, channel, retry, log, and provider behavior. This keeps booking/payment/check-in/checkout code focused on domain state and prevents duplicated send logic.

**Alternatives considered**: Domain events raised inside transactions were considered, but MVP services and repositories currently own transaction boundaries inconsistently. A post-commit application publisher is clearer for the current codebase; deeper domain events can be introduced later.

## Decision: Email dispatch first, channels modeled for SMS and WhatsApp

**Rationale**: MVP events all have strong Email use cases and Email supports invoice/receipt attachments. Channel values still include `SMS`, `WhatsApp`, `Push`, and `InApp` so templates, rules, queue rows, and logs do not need schema changes later.

**Alternatives considered**: Implementing SMS and WhatsApp providers immediately was rejected because provider credentials, sandbox accounts, webhook formats, and message limits require separate operational decisions.

## Decision: Fail production rendering on missing variables

**Rationale**: A notification with unresolved placeholders looks unprofessional and can expose implementation details to guests. Failing rendering creates a clear queue/log error that staff can fix by updating template variables or event payloads.

**Alternatives considered**: Replacing missing values with blank is acceptable in preview mode but was rejected for production sends because it hides bad template configuration.

## Decision: Reuse HotelNotificationSettings and HotelIntegrationSettings

**Rationale**: The database already contains hotel notification enablement and integration provider metadata. Reusing these tables avoids duplicate settings and aligns with the requirement to avoid storing actual secrets. `HotelIntegrationSettings` can hold provider name, API base URL, and secret references.

**Alternatives considered**: Creating a dedicated `NotificationProviderSettings` table is useful long-term but unnecessary for MVP unless current integration settings cannot represent a provider channel.

## Decision: Preserve Communication navigation, add Queue and Logs tabs

**Rationale**: The existing Angular feature path is `property/communication` with a Notification Template Master tab. Extending this shell with Queue and Logs gives staff a predictable menu without a new top-level route. The UI must be responsive and server-paged.

**Alternatives considered**: Adding a separate Notifications feature area was rejected because the current menu already groups templates under Communication and user requirements list "Communication / Notifications".

## Decision: Notification logs as operational audit

**Rationale**: The module must answer whether a guest or staff member was notified. Logs keep sent, failed, skipped, and cancelled outcomes, including provider message ids and errors, while avoiding sensitive payloads and secrets.

**Alternatives considered**: Keeping only queue state was rejected because queue rows can be retried or cancelled and do not provide a stable delivery history.
