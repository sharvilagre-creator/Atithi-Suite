# API Contracts: Production Readiness + System Hardening Module

Base API route: `/api/v1` unless noted.

Standard response failures use:

```json
{
  "success": false,
  "message": "Selected room type is no longer available.",
  "errors": [
    {
      "code": "ROOM_NOT_AVAILABLE",
      "field": "roomTypeId"
    }
  ],
  "traceId": "00-abcd1234"
}
```

Standard error codes:
- `VALIDATION_ERROR`
- `UNAUTHORIZED`
- `FORBIDDEN`
- `NOT_FOUND`
- `CONCURRENCY_CONFLICT`
- `ROOM_NOT_AVAILABLE`
- `PAYMENT_FAILED`
- `BOOKING_NOT_CANCELLABLE`
- `INVALID_STATUS_TRANSITION`
- `DUPLICATE_RECORD`
- `RATE_NOT_CONFIGURED`
- `INVENTORY_NOT_CONFIGURED`

## Authorization

System Administration endpoints require authentication plus `admin.manage` unless a narrower permission is listed.

Permission policies:
- `booking.view`, `booking.create`, `booking.edit`, `booking.cancel`, `booking.no-show`
- `payment.collect`, `payment.refund`
- `checkin.perform`, `checkout.perform`
- `folio.post-charge`, `folio.void-charge`
- `housekeeping.task.update`, `maintenance.request.update`
- `report.view`, `notification.manage`, `customer.api.access`, `admin.manage`

Ownership rules:
- Customer APIs require `customer.api.access` and customer ownership of the booking/profile/document/payment/invoice.
- Staff APIs require hotel assignment through backend hotel-access checks.
- Admin/support operations require explicit permission and audit reason for sensitive actions.

## Health Endpoints

### GET `/api/health/live`

Anonymous liveness endpoint.

Response:

```json
{
  "status": "Healthy",
  "checkedOnUtc": "2026-05-22T10:00:00Z"
}
```

### GET `/api/health/ready`

Readiness endpoint for deployment probes. Safe summary only unless authenticated as admin.

Response:

```json
{
  "status": "Healthy",
  "components": [
    { "name": "Database", "status": "Healthy", "elapsedMs": 18 },
    { "name": "BackgroundWorker", "status": "Healthy", "elapsedMs": 1 },
    { "name": "EmailProvider", "status": "Healthy", "elapsedMs": 42 },
    { "name": "PaymentProvider", "status": "Degraded", "elapsedMs": 300 },
    { "name": "StorageProvider", "status": "Healthy", "elapsedMs": 9 }
  ],
  "checkedOnUtc": "2026-05-22T10:00:00Z",
  "traceId": "00-abcd1234"
}
```

### GET `/api/health`

Combined operational health summary. Anonymous response is safe/minimal; authenticated admin response includes component detail and last worker heartbeat.

## Audit Logs

### GET `/system/audit-logs`

Permission: `admin.manage` or `report.view` for audit-report role.

Query:
- `page`, `pageSize`
- `hotelId`
- `userId`
- `customerAccountId`
- `entityName`
- `entityId`
- `actionType`
- `fromUtc`, `toUtc`
- `search`

Returns paged audit rows:
- `id`, `hotelId`, `hotelName`, `userId`, `actorName`, `customerAccountId`
- `entityName`, `entityId`, `actionType`
- `oldValueJson`, `newValueJson`
- `ipAddress`, `userAgent`, `traceId`, `createdOnUtc`

### GET `/system/audit-logs/{id}`

Returns one audit row. Before/after values are masked according to caller permission.

## Error Logs

### GET `/system/error-logs`

Permission: `admin.manage`.

Query:
- `page`, `pageSize`
- `hotelId`
- `statusCode`
- `errorCode`
- `traceId`
- `fromUtc`, `toUtc`
- `path`

Returns paged error log rows:
- `id`, `traceId`, `userId`, `customerAccountId`, `hotelId`
- `requestPath`, `httpMethod`, `statusCode`, `elapsedMs`
- `errorCode`, `errorMessage`, `exceptionType`, `createdOnUtc`

### GET `/system/error-logs/{id}`

Returns error detail. Stack/exception details require support diagnostics permission.

## Background Jobs

### GET `/system/background-jobs`

Permission: `admin.manage`.

Returns:
- `jobName`, `displayName`, `lastRunOnUtc`, `nextRunOnUtc`, `status`, `durationMs`, `errorMessage`, `isEnabled`, `canRunNow`, `canRetry`

### GET `/system/background-jobs/{jobName}/runs`

Query:
- `page`, `pageSize`
- `status`
- `fromUtc`, `toUtc`

Returns paged run history.

### POST `/system/background-jobs/{jobName}/run-now`

Body:

```json
{
  "reason": "Manual catch-up after provider outage"
}
```

Response: created `BackgroundJobRun` with status `Queued`.

### POST `/system/background-jobs/{jobName}/retry`

Body:

```json
{
  "failedRunId": "00000000-0000-0000-0000-000000000000",
  "reason": "Retry after transient timeout"
}
```

Response: retry `BackgroundJobRun`.

### PATCH `/system/background-jobs/{jobName}/enabled`

Body:

```json
{
  "isEnabled": false,
  "reason": "Temporarily disabled during provider maintenance"
}
```

Response: updated job definition.

## Failed Notifications and Failed Payments

### GET `/system/failed-notifications`

Permission: `notification.manage`.

Query: `page`, `pageSize`, `hotelId`, `fromUtc`, `toUtc`, `recipient`, `eventCode`.

Returns failed queue/log rows and safe retry metadata.

### POST `/system/failed-notifications/{id}/retry`

Body:

```json
{
  "reason": "Guest requested resend after email outage"
}
```

Response: new queue ID and status.

### GET `/system/failed-payments`

Permission: `payment.collect` or `payment.refund` for allowed actions, `admin.manage` for full list.

Query: `page`, `pageSize`, `hotelId`, `fromUtc`, `toUtc`, `status`, `providerReference`, `bookingId`.

Returns failed/unknown payment attempts and webhook failures.

### POST `/system/failed-payments/{id}/retry`

Permission: `admin.manage` or account manager permission.

Body:

```json
{
  "reason": "Reconcile provider success after webhook timeout"
}
```

Response: reconciliation result and support operation log ID.

## Support Operation Tools

Sensitive repair actions are recorded through the generic support operation endpoint:

### POST `/system/support-operations/{operationType}`

Permission: `admin.manage`.

Common `operationType` values:
- `inventory.recalculate`
- `folio.recalculate`
- `user.unlock`
- `user.reset-password`
- `booking.reopen-failed`

Body:

```json
{
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "entityName": "Booking",
  "entityId": "00000000-0000-0000-0000-000000000000",
  "reason": "Repair failed checkout calculation",
  "idempotencyKey": "support-operation-20260522-001"
}
```

Response includes support operation log ID, operation type, status, and safe message.

### GET `/system/support-operations`

Returns paged support operation log rows.

## Inventory and Folio Tools

The dedicated UI actions map to `POST /system/support-operations/inventory.recalculate` and `POST /system/support-operations/folio.recalculate` in the implemented API.

### POST `/system/support-operations/inventory.recalculate`

Permission: `admin.manage`.

Body:

```json
{
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "fromDate": "2026-05-22",
  "toDate": "2026-06-22",
  "roomTypeId": null,
  "reason": "Post-migration inventory verification"
}
```

Response includes changed dates, conflict count, and support operation log ID.

### POST `/system/support-operations/folio.recalculate`

Permission: `admin.manage`.

Body:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "reason": "Repair failed checkout calculation"
}
```

Response includes recalculated totals and support operation log ID.

## User and Booking Recovery

### POST `/system/support-operations/user.unlock`

Permission: `admin.manage`.

Body:

```json
{
  "reason": "Verified manager identity after lockout"
}
```

Response: user status summary.

### POST `/system/support-operations/user.reset-password`

Permission: `admin.manage`.

Body:

```json
{
  "reason": "Manager requested password reset",
  "deliveryChannel": "Email"
}
```

Response: reset initiation summary. Raw reset token is not returned.

### POST `/system/support-operations/booking.reopen-failed`

Permission: `admin.manage` plus hotel access.

Body:

```json
{
  "reason": "Booking confirmation failed after payment success",
  "idempotencyKey": "support-reopen-20260522-001"
}
```

Response: booking status summary, inventory result, and support operation log ID.

## Readiness Checklists

### GET `/system/readiness-checklists`

Permission: `admin.manage`.

Query: `environmentName`, `checklistType`, `status`.

Returns checklist runs.

### POST `/system/readiness-checklists`

Body:

```json
{
  "environmentName": "UAT",
  "checklistType": "GoLive"
}
```

Response: created checklist run with seeded items.

### GET `/system/readiness-checklists/{runId}/items`

Returns seeded checklist items for a run.

### PATCH `/system/readiness-checklists/{runId}/items/{itemId}`

Body:

```json
{
  "status": "Passed",
  "notes": "Backup and restore validation completed.",
  "evidenceUrl": "sharepoint-or-internal-reference"
}
```

Response: updated item.

### POST `/system/readiness-checklists/{runId}/approve`

Body:

```json
{
  "notes": "Approved for production deployment."
}
```

Response: approved checklist run.

Implemented System Administration routes:

- `GET /system/readiness-checklists`
- `POST /system/readiness-checklists`
- `GET /system/readiness-checklists/{runId}/items`
- `PATCH /system/readiness-checklists/{runId}/items/{itemId}`
- `POST /system/readiness-checklists/{runId}/approve`

Approval rule: every item must be `Passed` or `Waived`, and passed/waived items must include evidence URL or notes.

## File Assets

### GET `/public/file-assets`

Audience: Public APIs. Returns only public file metadata for hotel gallery, room photos, and logos.

Query: `hotelId`, `fileCategory`, `page`, `pageSize`.

### GET `/system/file-assets`

Audience: Admin APIs. Permission: `admin.manage`. Returns private file metadata without storage paths or secrets.

Query: `hotelId`, `fileCategory`, `page`, `pageSize`.

### GET `/file-assets/{id}/download`

Audience: Customer APIs / Admin APIs depending caller. Requires authentication for private files. Private guest ID proof, invoices, receipts, registration cards, and payment documents require caller authorization and return a short-lived secure download URL instead of a raw storage path.

File policies:

- Public: `HotelGallery`, `RoomPhoto`, `Logo`
- Private: `GuestIdProof`, `Invoice`, `Receipt`, `RegistrationCard`, `PaymentDocument`
- Enforcement: extension, content type, max size, scan status, active status, visibility, authentication, and hotel/customer authorization where applicable.

## Webhook Contract Requirements

Payment webhook endpoints must:
- Verify provider signature before reading business payload as trusted.
- Enforce timestamp/replay tolerance.
- Use provider event ID as idempotency key.
- Reject events whose hotel/payment/booking identifiers do not match persisted records.
- Return standard error envelopes for invalid signatures in non-provider-facing diagnostics while preserving provider-compatible status codes where necessary.

Notification webhook endpoints must:
- Verify provider signature when available.
- Update delivery status idempotently.
- Avoid exposing recipient/private payload details in logs.

Implemented webhook documentation routes:

- `POST /webhooks/payments/{provider}`
- `POST /webhooks/notifications/{provider}`

## OpenAPI Grouping

The generated OpenAPI surface must expose audience tags or docs for:
- Admin APIs
- Customer APIs
- Public APIs
- Mobile APIs
- Payment Webhooks
- Notification Webhooks
- Reports APIs

Every operation must include:
- Authentication/authorization policy
- Standard error envelope
- Rate limit note where applicable
- Request/response schemas
- Mobile compatibility note for customer/mobile-facing APIs

The Swagger operation filter emits:

- `x-api-audience`
- `x-authorization`
- `x-rate-limit-policy`
- `x-standard-error-envelope`
- `x-mobile-compatible` and `x-mobile-note` where applicable

Phase 8 review result: the implemented System Administration, file asset, payment webhook, notification webhook, health, customer, public, reports, and mobile-compatible customer routes are covered by the operation filter metadata. Planned support actions are exposed through the generic `/system/support-operations/{operationType}` route and must be documented by operation type in UAT/go-live evidence.

## Deployment Evidence APIs

Readiness checklist runs are the canonical place to attach evidence for:

- Security and permission regression
- OpenAPI audience review
- Database constraints and indexes
- Backup and restore validation
- Provider live keys
- Performance smoke results
- E2E flow results
- UAT signoff
- Monitoring and alert setup
- Rollback approval
