# API Contracts: Notification Module

Base route: `/api/v1`

All endpoints require authentication. Role mapping:
- Admin and Manager: all notification template, queue, log, manual send, test-send, and provider-setting operations.
- Front Desk and Accounts: view logs and resend related guest notifications.
- Staff: view assigned operational notification history where authorized.
- IT/Super Admin equivalent: provider settings and integration diagnostics.

Permission policies:
- `notification.template.view`
- `notification.template.create`
- `notification.template.edit`
- `notification.template.delete`
- `notification.template.test`
- `notification.queue.view`
- `notification.queue.retry`
- `notification.queue.cancel`
- `notification.log.view`
- `notification.log.resend`
- `notification.manual-send`
- `notification.provider-settings.manage`

## Template Endpoints

### GET `/notification-templates`

Query:
- `page`, `pageSize`
- `hotelId`
- `templateCode`
- `templateType`
- `channel`
- `languageCode`
- `status`
- `search`
- `sort`

Returns paged template rows:
- `id`, `hotelId`, `hotelName`
- `templateCode`, `templateName`, `templateType`
- `channel`, `languageCode`
- `subjectTemplate`, `bodyTemplate`
- `isHtml`, `isDefault`, `status`
- `rowVersion`

### GET `/notification-templates/{id}`

Returns one template with available variables and row version.

### POST `/notification-templates`

Body:

```json
{
  "hotelId": null,
  "templateCode": "BOOKING_CONFIRMED",
  "templateName": "Booking Confirmation Email",
  "templateType": "BookingConfirmation",
  "channel": "Email",
  "languageCode": "en",
  "subjectTemplate": "Booking Confirmed - {{BookingNumber}}",
  "bodyTemplate": "Dear {{GuestName}}, your booking {{BookingNumber}} is confirmed.",
  "isHtml": false,
  "isDefault": true,
  "status": "Active"
}
```

Response: `201 Created` with created template.

### PUT `/notification-templates/{id}`

Body matches create request plus optional `rowVersion`.

Response: `204 No Content`.

### DELETE `/notification-templates/{id}`

Soft deletes or inactivates the template.

Response: `204 No Content`.

### POST `/notification-templates/{id}/preview`

Body:

```json
{
  "variables": {
    "GuestName": "Raj Patel",
    "BookingNumber": "BK-2026-000101",
    "HotelName": "Atithi Grand Pune",
    "CheckInDate": "20-May-2026",
    "CheckoutDate": "22-May-2026"
  }
}
```

Response:

```json
{
  "subject": "Booking Confirmed - BK-2026-000101",
  "body": "Dear Raj Patel, your booking BK-2026-000101 is confirmed.",
  "missingVariables": [],
  "warnings": []
}
```

### POST `/notification-templates/{id}/test-send`

Sends a test message to the supplied address through the queue/dispatcher path.

Body:

```json
{
  "recipientAddress": "guest@example.com",
  "recipientName": "Raj Patel",
  "variables": {
    "GuestName": "Raj Patel",
    "BookingNumber": "BK-2026-000101"
  }
}
```

Response includes `queueId` and current `queueStatus`.

## Queue Endpoints

### GET `/notifications/queue`

Query:
- `page`, `pageSize`
- `hotelId`
- `eventCode`
- `channel`
- `queueStatus`
- `recipient`
- `scheduledFromUtc`
- `scheduledToUtc`
- `relatedEntityType`
- `relatedEntityId`

Returns:
- `items`, `totalCount`, `page`, `pageSize`
- item fields: `id`, `createdOnUtc`, `scheduledOnUtc`, `eventCode`, `channel`, `recipientName`, `recipientAddress`, `relatedEntityType`, `relatedEntityId`, `queueStatus`, `attemptCount`, `maxAttempts`, `lastError`, `priority`

### GET `/notifications/queue/{id}`

Returns queue detail including rendered subject/body and attachments.

### POST `/notifications/queue/{id}/retry`

Body:

```json
{
  "reason": "Retry after provider timeout"
}
```

Response: updated queue item.

### POST `/notifications/queue/{id}/cancel`

Body:

```json
{
  "reason": "Guest requested no further notification"
}
```

Response: updated queue item and cancelled log entry.

### POST `/notifications/queue/{id}/mark-skipped`

Body:

```json
{
  "reason": "Duplicate manual communication already sent"
}
```

Response: updated queue/log state.

## Log Endpoints

### GET `/notifications/logs`

Query:
- `page`, `pageSize`
- `hotelId`
- `fromUtc`, `toUtc`
- `eventCode`
- `channel`
- `deliveryStatus`
- `recipient`
- `relatedEntityType`
- `relatedEntityId`

Returns paged log rows:
- `id`, `queueId`, `createdOnUtc`, `eventCode`, `channel`, `recipientName`, `recipientAddress`, `deliveryStatus`, `providerName`, `providerMessageId`, `relatedEntityType`, `relatedEntityId`, `errorMessage`

### GET `/notifications/logs/{id}`

Returns log detail and message metadata. The body may be returned only to users with log view permission.

### POST `/notifications/logs/{id}/resend`

Creates a new queue row from the prior log where allowed.

Body:

```json
{
  "reason": "Guest requested another copy"
}
```

Response includes new `queueId`.

## Manual Send Endpoint

### POST `/notifications/send`

Body:

```json
{
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "channel": "Email",
  "recipientType": "Guest",
  "recipientName": "Raj Patel",
  "recipientAddress": "guest@example.com",
  "templateId": "00000000-0000-0000-0000-000000000000",
  "subject": null,
  "message": null,
  "relatedEntityType": "Booking",
  "relatedEntityId": "00000000-0000-0000-0000-000000000000",
  "variables": {
    "GuestName": "Raj Patel"
  }
}
```

Response includes `queueId` and `queueStatus`.

MVP can defer this screen, but the service contract remains compatible with later UI.

## Internal Event Publisher Contract

Application service interface, not a public API:

```csharp
public interface INotificationEventPublisher
{
    Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default);
}
```

Payload fields:
- `EventCode`
- `HotelId`
- `RelatedEntityType`
- `RelatedEntityId`
- `RecipientHints`
- `Variables`
- `Attachments`
- `Priority`
- `ScheduledOnUtc`
- `ActorId`

Example:

```json
{
  "eventCode": "BOOKING_CONFIRMED",
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "relatedEntityType": "Booking",
  "relatedEntityId": "00000000-0000-0000-0000-000000000000",
  "variables": {
    "GuestName": "Raj Patel",
    "BookingNumber": "BK-2026-000101",
    "HotelName": "Atithi Grand Pune",
    "CheckInDate": "20-May-2026",
    "CheckoutDate": "22-May-2026",
    "GrandTotalAmount": "INR 10640.00"
  }
}
```

## Dispatcher Stored Procedure Contracts

Repository methods call stored procedures such as:
- `dbo.sp_NotificationTemplate_List`
- `dbo.sp_NotificationTemplate_Get`
- `dbo.sp_NotificationTemplate_Save`
- `dbo.sp_NotificationTemplate_Delete`
- `dbo.sp_NotificationTemplateVariables_List`
- `dbo.sp_NotificationQueue_Enqueue`
- `dbo.sp_NotificationQueue_List`
- `dbo.sp_NotificationQueue_Get`
- `dbo.sp_NotificationQueue_ClaimDue`
- `dbo.sp_NotificationQueue_MarkSent`
- `dbo.sp_NotificationQueue_MarkFailed`
- `dbo.sp_NotificationQueue_Retry`
- `dbo.sp_NotificationQueue_Cancel`
- `dbo.sp_NotificationLogs_List`
- `dbo.sp_NotificationLogs_Get`
- `dbo.sp_NotificationLogs_Create`
- `dbo.sp_NotificationLogs_Resend`

## Errors

- `400` validation error for invalid channel/status/date/recipient/template/variables.
- `401` unauthenticated.
- `403` authenticated but not authorized.
- `404` template, queue row, log row, or related entity not found.
- `409` row-version conflict, duplicate active template, invalid queue transition, or duplicate idempotency key with incompatible payload.
- `429` rate limited for test-send/manual-send if configured.
- `500` unexpected server error handled by global exception middleware.
