# Data Model: Notification Module

## NotificationTemplate

Stores reusable message templates. Existing `NotificationTemplates` data should be migrated or mapped through stored procedures without destructive replacement.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key, new sequential preferred |
| HotelId | uniqueidentifier nullable | Null means global/default template |
| TemplateCode | nvarchar(50) | Stable code, e.g. `BOOKING_CONFIRMED` |
| TemplateName | nvarchar(150) | Display name |
| TemplateType | nvarchar(50) | Event/category type, e.g. `BookingConfirmation` |
| Channel | nvarchar(20) | Email/SMS/WhatsApp/Push/InApp |
| LanguageCode | nvarchar(10) | Default `en` |
| SubjectTemplate | nvarchar(300) nullable | Required for Email; existing `Subject` can map here |
| BodyTemplate | nvarchar(max) | Existing `Body` can map here |
| IsHtml | bit | Email HTML support |
| IsDefault | bit | Default template within scope/type/channel/language |
| Status | nvarchar(20) | Active/Inactive |
| CreatedBy, CreatedOnUtc | audit fields | Creator and UTC timestamp |
| ModifiedBy, ModifiedOnUtc | audit fields nullable | Last update metadata |
| RowVersion | rowversion | Optimistic concurrency |

Validation:
- `TemplateCode`, `TemplateName`, `TemplateType`, `Channel`, and body are required.
- Email templates require a subject.
- Channel is one of `Email`, `SMS`, `WhatsApp`, `Push`, `InApp`.
- Status is `Active` or `Inactive`.
- Active templates are unique by `(HotelId, TemplateCode, Channel, LanguageCode)`.
- Lookup priority is hotel-specific active template, then global active default.

## NotificationTemplateVariable

Defines allowed variables for each template type.

| Field | Type | Notes |
|-------|------|-------|
| Id | int identity | Primary key |
| TemplateType | nvarchar(50) | Template category |
| VariableName | nvarchar(100) | Variable without braces, e.g. `GuestName` |
| Description | nvarchar(500) nullable | Meaning of variable |
| ExampleValue | nvarchar(500) nullable | Preview/sample value |
| Status | nvarchar(20) | Active/Inactive |

Validation:
- Unique `(TemplateType, VariableName)`.
- Rendering tokens use `{{VariableName}}`.
- Production rendering fails when a required variable in the template has no payload value.

## NotificationRule

Controls event/channel/recipient behavior per hotel. MVP may seed defaults and defer full rules UI, but the data model supports future configuration.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| HotelId | uniqueidentifier | Hotel scope |
| EventCode | nvarchar(50) | Stable event code |
| Channel | nvarchar(20) | Email/SMS/WhatsApp/Push/InApp |
| RecipientType | nvarchar(30) | Guest/Customer/Staff/Manager/Department/User |
| TemplateId | uniqueidentifier nullable | Optional template override |
| IsEnabled | bit | Whether this route is active |
| SendImmediately | bit | Immediate vs delayed |
| DelayMinutes | int nullable | Delay when not immediate |
| Status | nvarchar(20) | Active/Inactive |
| CreatedBy, CreatedOnUtc | audit fields | Creator and UTC timestamp |
| ModifiedBy, ModifiedOnUtc | audit fields nullable | Last update metadata |

Validation:
- Unique active `(HotelId, EventCode, Channel, RecipientType)`.
- Recipient type is one of `Guest`, `Customer`, `Staff`, `Manager`, `Department`, `User`.
- Rules are evaluated with `HotelNotificationSettings`, provider status, template status, and recipient availability.

## NotificationQueueItem

Durable outbox row waiting for dispatch.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| HotelId | uniqueidentifier nullable | Hotel scope |
| EventCode | nvarchar(50) | Stable event code |
| Channel | nvarchar(20) | Email/SMS/WhatsApp/Push/InApp |
| RecipientType | nvarchar(30) | Guest/Customer/Staff/Manager/Department/User |
| RecipientName | nvarchar(150) nullable | Display recipient |
| RecipientAddress | nvarchar(300) | Email address or phone/device/in-app target |
| Subject | nvarchar(300) nullable | Rendered subject |
| Body | nvarchar(max) | Rendered body |
| TemplateId | uniqueidentifier nullable | Template used |
| RelatedEntityType | nvarchar(50) nullable | Booking/Payment/Invoice/etc. |
| RelatedEntityId | uniqueidentifier nullable | Related row id |
| Priority | nvarchar(20) | Low/Normal/High/Urgent |
| QueueStatus | nvarchar(30) | Pending/Processing/Sent/Failed/Cancelled/Skipped |
| ScheduledOnUtc | datetime2 | Due time |
| SentOnUtc | datetime2 nullable | Provider accepted time |
| AttemptCount | int | Attempts made |
| MaxAttempts | int | Default 3 |
| LastAttemptOnUtc | datetime2 nullable | Last provider attempt |
| LastError | nvarchar(2000) nullable | Last failure |
| ProviderName | nvarchar(100) nullable | Provider adapter |
| ProviderMessageId | nvarchar(200) nullable | Provider response id |
| IdempotencyKey | nvarchar(150) nullable | Duplicate prevention key |
| CreatedBy, CreatedOnUtc | audit fields | Creator and UTC timestamp |
| RowVersion | rowversion | Claim/update concurrency |

Validation and state rules:
- `RecipientAddress` is required for queued sends.
- Email address must be valid for Email; phone-like address required for SMS/WhatsApp.
- Unique filtered index on non-null `IdempotencyKey`.
- Dispatcher claims only `Pending` rows due at or before current UTC.
- Retry moves `Processing` back to `Pending` when attempts remain, else `Failed`.
- Manual cancel applies only to `Pending` or recoverable `Processing` rows.

## NotificationLog

Delivery and decision history.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| QueueId | uniqueidentifier nullable | Source queue item |
| HotelId | uniqueidentifier nullable | Hotel scope |
| EventCode | nvarchar(50) | Stable event code |
| Channel | nvarchar(20) | Channel |
| RecipientType | nvarchar(30) | Recipient category |
| RecipientName | nvarchar(150) nullable | Display recipient |
| RecipientAddress | nvarchar(300) | Address or masked target |
| Subject | nvarchar(300) nullable | Rendered subject |
| RelatedEntityType | nvarchar(50) nullable | Booking/Payment/Invoice/etc. |
| RelatedEntityId | uniqueidentifier nullable | Related row id |
| DeliveryStatus | nvarchar(30) | Sent/Delivered/Failed/Skipped/Cancelled |
| ProviderName | nvarchar(100) nullable | Provider adapter |
| ProviderMessageId | nvarchar(200) nullable | Provider response id |
| ErrorMessage | nvarchar(2000) nullable | Error or skip reason |
| SentOnUtc | datetime2 nullable | Provider accepted time |
| DeliveredOnUtc | datetime2 nullable | Future webhook delivery time |
| FailedOnUtc | datetime2 nullable | Failure time |
| CreatedOnUtc | datetime2 | Log timestamp |

Validation:
- Status is one of `Sent`, `Delivered`, `Failed`, `Skipped`, `Cancelled`.
- Logs retain skipped and cancelled outcomes for audit.
- Logs should not store raw provider secrets, full ID numbers, card details, or internal remarks sent to guests.

## NotificationAttachment

Linked metadata for files sent or referenced by a notification.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| QueueId | uniqueidentifier | Parent queue item |
| FileName | nvarchar(255) | Display file name |
| FileUrl | nvarchar(1000) nullable | Download URL |
| FileStoragePath | nvarchar(1000) nullable | Storage reference |
| ContentType | nvarchar(100) nullable | MIME type |
| FileSizeInBytes | bigint nullable | File size |
| CreatedOnUtc | datetime2 | Created timestamp |

Rules:
- Attachments are links or storage references, not binary content in queue/log rows.
- Deleting a queue row in cleanup may cascade attachments only after audit retention requirements are satisfied.

## NotificationEventPayload

Application-layer object published after business transactions commit.

Fields:
- EventCode
- HotelId
- RelatedEntityType and RelatedEntityId
- Recipient hints, when available
- Variables dictionary
- Attachments
- Priority
- Optional scheduled time
- Actor/user id

MVP event codes:
- `BOOKING_CONFIRMED`
- `BOOKING_CANCELLED`
- `PAYMENT_RECEIVED`
- `REFUND_PROCESSED`
- `INVOICE_GENERATED`

Later event codes:
- `CHECKIN_REMINDER`
- `CHECKOUT_REMINDER`
- `NO_SHOW_MARKED`
- `HOUSEKEEPING_TASK_ASSIGNED`
- `MAINTENANCE_REQUEST_ASSIGNED`
- `DAILY_MANAGER_SUMMARY`

## State Transitions

Queue status:
- `Pending` -> `Processing` when dispatcher claims a row.
- `Processing` -> `Sent` when provider accepts the message.
- `Processing` -> `Pending` when provider fails and attempts remain.
- `Processing` -> `Failed` when attempts are exhausted.
- `Pending` -> `Cancelled` when a user cancels.
- Any resolved skip decision is written as `Skipped` log and may create a skipped queue row only if operational visibility requires it.

Delivery status:
- `Sent` means provider accepted the message.
- `Delivered` is future webhook-confirmed delivery.
- `Failed`, `Skipped`, and `Cancelled` are terminal for that delivery attempt.
