# Data Model: Production Readiness + System Hardening Module

## AuditLog

Canonical immutable audit record. Existing `dbo.AuditLogs` should be extended or mapped to this contract without losing current identity audit history.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key; maps from existing `AuditLogId` if retained |
| HotelId | uniqueidentifier nullable | Hotel/property scope |
| UserId | uniqueidentifier nullable | Staff/admin/owner actor |
| CustomerAccountId | uniqueidentifier nullable | Customer actor when applicable |
| EntityName | nvarchar(100) | Booking, Payment, Invoice, Room, Permission, etc. |
| EntityId | nvarchar(100) nullable | Entity identifier as string |
| ActionType | nvarchar(50) | Create, Update, Delete, StatusChange, Payment, Refund, Login, Logout, Export, Print, Download |
| OldValueJson | nvarchar(max) nullable | Safe before values, masked |
| NewValueJson | nvarchar(max) nullable | Safe after values, masked |
| IpAddress | nvarchar(100) nullable | Caller IP |
| UserAgent | nvarchar(500) nullable | Caller user agent |
| TraceId | nvarchar(100) nullable | ASP.NET trace/correlation ID |
| CreatedOnUtc | datetime2 | Immutable timestamp |

Validation and rules:
- Audit rows are append-only.
- Secrets, raw tokens, OTPs, password hashes, card details, full identity numbers, and private document contents are never stored.
- Indexes: `(HotelId, CreatedOnUtc)`, `(EntityName, EntityId)`, `(UserId, CreatedOnUtc)`, `(ActionType, CreatedOnUtc)`.

## ApiErrorLog

Queryable production error/support record derived from structured logs.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| TraceId | nvarchar(100) | Correlates with API response |
| UserId | uniqueidentifier nullable | Actor when authenticated |
| CustomerAccountId | uniqueidentifier nullable | Customer actor when authenticated |
| HotelId | uniqueidentifier nullable | Hotel scope when resolved |
| RequestPath | nvarchar(500) | Route/path |
| HttpMethod | nvarchar(20) | GET/POST/etc. |
| StatusCode | int | HTTP status |
| ElapsedMs | int | Request duration |
| ErrorCode | nvarchar(100) nullable | Standard error code |
| ErrorMessage | nvarchar(2000) | Safe message |
| ExceptionType | nvarchar(300) nullable | Internal exception type |
| Exception | nvarchar(max) nullable | Internal sink only or masked detail |
| CreatedOnUtc | datetime2 | Timestamp |

Validation and rules:
- Public/admin list APIs mask exception stack details unless the caller has support diagnostics permission.
- Indexes: `(CreatedOnUtc)`, `(StatusCode, CreatedOnUtc)`, `(HotelId, CreatedOnUtc)`, `(TraceId)`.

## BackgroundJobDefinition

Configurable production job metadata.

| Field | Type | Notes |
|-------|------|-------|
| JobName | nvarchar(100) | Primary business key |
| DisplayName | nvarchar(150) | UI label |
| Description | nvarchar(500) nullable | Support description |
| ScheduleExpression | nvarchar(100) nullable | Cron-like or interval metadata |
| NextRunOnUtc | datetime2 nullable | Next scheduled run |
| IsEnabled | bit | Admin disable flag |
| AllowManualRun | bit | Whether Run Now is allowed |
| AllowRetry | bit | Whether failed run retry is allowed |
| ConcurrencyPolicy | nvarchar(30) | SkipIfRunning, Queue, Forbid |
| MaxRetryCount | int | Retry cap |
| CreatedOnUtc | datetime2 | Created timestamp |
| ModifiedOnUtc | datetime2 nullable | Last config update |

Required job names:
- `BookingHoldExpiryJob`
- `NotificationDispatchJob`
- `NotificationRetryJob`
- `CheckInReminderJob`
- `CheckoutReminderJob`
- `PaymentReminderJob`
- `DailyManagerSummaryJob`
- `HousekeepingOverdueTaskJob`
- `MaintenanceOverdueRequestJob`
- `ReportAggregationJob`
- `DatabaseCleanupJob`

## BackgroundJobRun

Execution history for one background job attempt.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| JobName | nvarchar(100) | FK-like reference to definition |
| TriggerType | nvarchar(30) | Scheduled, Manual, Retry |
| TriggeredByUserId | uniqueidentifier nullable | Admin/support actor |
| StartedOnUtc | datetime2 | Start time |
| CompletedOnUtc | datetime2 nullable | Finish time |
| DurationMs | int nullable | Computed/stored duration |
| Status | nvarchar(30) | Queued, Running, Succeeded, Failed, Cancelled, Disabled, Skipped |
| ErrorMessage | nvarchar(2000) nullable | Safe last error |
| TraceId | nvarchar(100) nullable | Correlation for logs |
| ParentRunId | uniqueidentifier nullable | Retry source |

State rules:
- `Queued` -> `Running` -> `Succeeded` or `Failed`.
- `Failed` -> `Queued` for retry when retries remain.
- Disabled jobs cannot enter `Queued` except with explicit admin override.
- A job with `SkipIfRunning` cannot create a second `Running` row.

## HealthCheckSnapshot

Optional persisted status for admin system health and dependency history.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| ComponentName | nvarchar(100) | Database, Cache, Worker, EmailProvider, PaymentProvider, StorageProvider |
| ComponentType | nvarchar(50) | Internal, Database, Provider, Storage, Worker |
| Status | nvarchar(30) | Healthy, Degraded, Unhealthy, Unknown |
| CheckedOnUtc | datetime2 | Timestamp |
| ElapsedMs | int nullable | Check duration |
| Message | nvarchar(1000) nullable | Safe message |
| TraceId | nvarchar(100) nullable | Correlation |

Rules:
- Health responses never expose connection strings, keys, provider secrets, or raw exception details to unauthenticated callers.
- `/api/health/live` may be anonymous and minimal; detailed admin health requires `admin.manage`.

## IdempotencyRecord

Duplicate protection for retryable API calls and provider events.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| Scope | nvarchar(100) | Payment, Refund, BookingConfirmation, Webhook, Invoice, Receipt |
| IdempotencyKey | nvarchar(200) | Client key or provider event ID |
| HotelId | uniqueidentifier nullable | Hotel scope |
| RequestHash | nvarchar(128) nullable | Hash of normalized request |
| ResponseJson | nvarchar(max) nullable | Safe response snapshot |
| Status | nvarchar(30) | Processing, Succeeded, Failed, Expired |
| LockedUntilUtc | datetime2 nullable | Processing lock expiry |
| CreatedOnUtc | datetime2 | Created timestamp |
| CompletedOnUtc | datetime2 nullable | Terminal timestamp |

Rules:
- Unique index on `(Scope, IdempotencyKey)`.
- Same key with different request hash returns conflict.
- Completed keys return the prior result when safe.

## PermissionCatalogEntry

Canonical permission seed and UI reference.

| Field | Type | Notes |
|-------|------|-------|
| PermissionCode | nvarchar(100) | Primary business key |
| PermissionName | nvarchar(150) | Display label |
| ModuleName | nvarchar(100) | Booking, Payment, Folio, Admin, etc. |
| Description | nvarchar(500) nullable | Meaning |
| IsProductionRequired | bit | Required for go-live |
| Status | nvarchar(20) | Active, Inactive |

Required permission codes:
- `booking.view`
- `booking.create`
- `booking.edit`
- `booking.cancel`
- `booking.no-show`
- `payment.collect`
- `payment.refund`
- `checkin.perform`
- `checkout.perform`
- `folio.post-charge`
- `folio.void-charge`
- `housekeeping.task.update`
- `maintenance.request.update`
- `report.view`
- `notification.manage`
- `customer.api.access`
- `admin.manage`

## FileAsset

Metadata for uploaded or generated files.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| HotelId | uniqueidentifier nullable | Hotel scope |
| OwnerUserId | uniqueidentifier nullable | User owner if applicable |
| CustomerAccountId | uniqueidentifier nullable | Customer owner if applicable |
| RelatedEntityName | nvarchar(100) nullable | Booking, Invoice, Payment, Guest, Hotel, Room |
| RelatedEntityId | nvarchar(100) nullable | Related entity ID |
| FileCategory | nvarchar(50) | HotelImage, RoomImage, GuestDocument, Receipt, Invoice, RegistrationCard, Attachment |
| Visibility | nvarchar(20) | Public, Private |
| OriginalFileName | nvarchar(255) | Safe display name |
| ContentType | nvarchar(100) | MIME type |
| Extension | nvarchar(20) | Normalized extension |
| FileSizeBytes | bigint | Size |
| StorageProvider | nvarchar(50) | Local, Blob, S3, etc. |
| StoragePath | nvarchar(1000) | Internal storage reference |
| Sha256Hash | nvarchar(128) nullable | Integrity/deduplication |
| ScanStatus | nvarchar(30) | NotRequired, Pending, Clean, Infected, Failed |
| Status | nvarchar(30) | Active, Quarantined, Deleted |
| CreatedOnUtc | datetime2 | Created timestamp |

Rules:
- Public categories: hotel gallery, room photos, logo.
- Private categories: guest ID proof, invoices, receipts, registration cards, payment documents.
- Private files require authentication and authorization for every download.

## SupportOperationLog

Audit trail for support/admin recovery actions.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| OperationType | nvarchar(100) | RetryJob, ResendNotification, RecalculateInventory, RecalculateFolio, UnlockUser, ResetPassword, ReopenFailedBooking |
| HotelId | uniqueidentifier nullable | Hotel scope |
| EntityName | nvarchar(100) nullable | Target entity |
| EntityId | nvarchar(100) nullable | Target identifier |
| RequestedByUserId | uniqueidentifier | Support/admin actor |
| Reason | nvarchar(1000) nullable | Required for sensitive actions |
| Status | nvarchar(30) | Requested, Succeeded, Failed |
| ResultJson | nvarchar(max) nullable | Safe result |
| TraceId | nvarchar(100) nullable | Correlation |
| CreatedOnUtc | datetime2 | Timestamp |

Rules:
- Refund, password reset, failed booking reopen, and data recalculation require reason text.
- All support operations also emit `AuditLog` rows.

## ReadinessChecklistRun

Release/UAT evidence container.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| EnvironmentName | nvarchar(50) | Development, QA, UAT, Production |
| ChecklistType | nvarchar(50) | UAT, Deployment, GoLive, Performance, Security |
| Status | nvarchar(30) | Draft, InProgress, Passed, Failed, Approved |
| StartedByUserId | uniqueidentifier | Actor |
| StartedOnUtc | datetime2 | Start time |
| CompletedOnUtc | datetime2 nullable | Completion time |
| ApprovedByUserId | uniqueidentifier nullable | Approver |
| ApprovedOnUtc | datetime2 nullable | Approval time |

## ReadinessChecklistItem

One checklist evidence item.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| RunId | uniqueidentifier | Parent run |
| Code | nvarchar(100) | Stable item code |
| Title | nvarchar(200) | Checklist item |
| Category | nvarchar(100) | Backup, Secrets, SSL, Providers, UAT, etc. |
| Status | nvarchar(30) | Pending, Passed, Failed, Waived |
| EvidenceUrl | nvarchar(1000) nullable | Optional evidence reference |
| Notes | nvarchar(max) nullable | Signoff notes |
| UpdatedByUserId | uniqueidentifier nullable | Actor |
| UpdatedOnUtc | datetime2 nullable | Timestamp |

Rules:
- Waived items require notes and approver.
- Production approval requires no failed items.
