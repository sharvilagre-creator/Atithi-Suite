# Quickstart: Notification Module

## Database

1. Apply the notification database script:

```powershell
sqlcmd -S <server> -d <database> -i src/AtithiSuite.Infrastructure/Persistence/Sql/Communication/notification-module-stored-procedures.sql
```

2. Confirm core tables and stored procedures exist:

```sql
SELECT OBJECT_ID(N'dbo.NotificationQueue', N'U') AS NotificationQueueObjectId;
SELECT OBJECT_ID(N'dbo.NotificationLogs', N'U') AS NotificationLogsObjectId;
SELECT OBJECT_ID(N'dbo.sp_NotificationQueue_Enqueue', N'P') AS EnqueueProcedureObjectId;
```

3. Seed or verify MVP templates:

```sql
SELECT TemplateCode, Channel, LanguageCode, Status, HotelId
FROM dbo.NotificationTemplates
WHERE TemplateCode IN ('BOOKING_CONFIRMED','BOOKING_CANCELLED','PAYMENT_RECEIVED','REFUND_PROCESSED','INVOICE_GENERATED')
ORDER BY TemplateCode, Channel;
```

## Backend

1. Build the solution:

```powershell
dotnet build atithi-suite.slnx
```

2. Run notification tests:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter Notification
```

3. Smoke-test template and queue endpoints:

```http
GET /api/v1/notification-templates?channel=Email&status=Active
POST /api/v1/notification-templates/{id}/preview
GET /api/v1/notifications/queue?queueStatus=Pending&page=1&pageSize=20
GET /api/v1/notifications/logs?deliveryStatus=Failed&page=1&pageSize=20
POST /api/v1/notifications/queue/{id}/retry
```

4. Verify the dispatcher is registered and configured:

```json
{
  "Notifications": {
    "DispatchEnabled": true,
    "BatchSize": 25,
    "PollIntervalSeconds": 60,
    "ProcessingTimeoutMinutes": 10
  }
}
```

## Frontend

1. Build Angular:

```powershell
cd frontend
npm run build -- --configuration development
```

2. Run targeted specs:

```powershell
npm run test -- --watch=false --include "src/app/core/services/communication.service.spec.ts" --include "src/app/features/communication/communication.routes.spec.ts"
```

3. Open routes:

```text
/admin/property/communication/notification-templates
/admin/property/communication/notification-queue
/admin/property/communication/notification-logs
/owner/property/communication/notification-templates
/owner/property/communication/notification-queue
/owner/property/communication/notification-logs
```

4. Verify:
- Template filters, edit form, preview, clone, activate/inactivate, and test-send controls fit on mobile, tablet, and desktop.
- Queue grid is server-paged and supports retry/cancel/mark skipped actions.
- Logs grid is server-paged and supports view message/resend actions.
- Long template codes, recipient addresses, provider errors, and message previews wrap without page-level horizontal overflow.

## Expanded Communication Module Smoke Test

1. Open these Communication routes for both admin and owner layouts:

```text
/admin/property/communication/dashboard
/admin/property/communication/provider-settings
/admin/property/communication/templates
/admin/property/communication/queue
/admin/property/communication/logs
/admin/property/communication/in-app-notifications
/admin/property/communication/reminders
/admin/property/communication/manual-send
/admin/property/communication/rules
```

2. Verify Provider Settings saves only provider metadata and secret references for Email, SMS, WhatsApp, and Push.
3. Verify Templates expose Email, SMS, WhatsApp, and In-app tabs.
4. Verify Queue exposes Pending, Failed, and Retry tabs and supports retry, cancel, and skip actions.
5. Verify Logs expose All, Email, SMS, WhatsApp, and In-app tabs and support resend.
6. Verify In-app Notifications supports Inbox, Staff Notifications, Broadcast Message, and mark-read behavior.
7. Verify Reminders supports check-in, checkout, payment due, hold expiry, no-show, housekeeping, maintenance, and daily manager summary schedules.
8. Verify Manual Send supports Email, SMS, WhatsApp, and In-app send forms.
9. Verify Rules supports event, channel, recipient, housekeeping alert, and maintenance alert rules.
10. Verify Dashboard metrics load from `/api/v1/notifications/dashboard`.

Deferred items for later production rollout:
- Reports menu pages for delivery, failed notification, and channel-wise reporting.
- Real SMS, WhatsApp, Push, FCM, APNs, and provider webhook integrations.
- Mobile-device registration flows that populate `UserNotificationDevices`.
- SignalR real-time notification updates; MVP can poll.

## Event Smoke Test

1. Complete a booking confirmation through the existing booking flow.
2. Confirm the booking transaction commits successfully.
3. Query the queue:

```sql
SELECT EventCode, Channel, RecipientAddress, QueueStatus, IdempotencyKey
FROM dbo.NotificationQueue
WHERE EventCode = 'BOOKING_CONFIRMED'
ORDER BY CreatedOnUtc DESC;
```

4. Wait for the dispatcher or trigger it in test mode.
5. Confirm a log row exists:

```sql
SELECT EventCode, Channel, RecipientAddress, DeliveryStatus, ProviderName, ErrorMessage
FROM dbo.NotificationLogs
WHERE EventCode = 'BOOKING_CONFIRMED'
ORDER BY CreatedOnUtc DESC;
```

## Rollback

1. Disable dispatch first by setting `Notifications:DispatchEnabled` to `false`.
2. Revert Angular route/menu additions if the frontend release is rolled back.
3. Keep `NotificationQueue` and `NotificationLogs` for audit unless a retention policy authorizes removal.
4. Drop new stored procedures and compatibility columns only after confirming no pending queue rows are needed.

## Validation Checklist

- Stored procedure usage test proves every notification repository data operation uses `CommandType.StoredProcedure`.
- OpenAPI tests cover template, queue, log, preview, retry, cancel, and resend endpoints.
- Rendering tests cover successful replacement, missing variables, and preview warnings.
- Dispatcher tests cover success, retry, failed after max attempts, cancelled rows, and skipped provider configuration.
- Angular tests cover responsive route registration and service request parameters.
