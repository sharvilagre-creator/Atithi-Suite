# Quickstart: Production Readiness + System Hardening Module

## 1. Database Hardening

Apply the planned additive SQL script:

```powershell
sqlcmd -S <server> -d <database> -i src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql
```

Verify core production-readiness objects:

```sql
SELECT OBJECT_ID(N'dbo.AuditLogs', N'U') AS AuditLogsObjectId;
SELECT OBJECT_ID(N'dbo.ApiErrorLogs', N'U') AS ApiErrorLogsObjectId;
SELECT OBJECT_ID(N'dbo.BackgroundJobDefinitions', N'U') AS BackgroundJobDefinitionsObjectId;
SELECT OBJECT_ID(N'dbo.BackgroundJobRuns', N'U') AS BackgroundJobRunsObjectId;
SELECT OBJECT_ID(N'dbo.IdempotencyRecords', N'U') AS IdempotencyRecordsObjectId;
SELECT OBJECT_ID(N'dbo.FileAssets', N'U') AS FileAssetsObjectId;
```

Verify required permissions:

```sql
SELECT PermissionCode
FROM dbo.Permissions
WHERE PermissionCode IN (
    'booking.view', 'booking.create', 'booking.edit', 'booking.cancel', 'booking.no-show',
    'payment.collect', 'payment.refund',
    'checkin.perform', 'checkout.perform',
    'folio.post-charge', 'folio.void-charge',
    'housekeeping.task.update', 'maintenance.request.update',
    'report.view', 'notification.manage', 'customer.api.access', 'admin.manage'
)
ORDER BY PermissionCode;
```

Verify required indexes and constraints with SQL script tests before running against production data.

Additional go-live constraints to confirm:

```sql
SELECT name FROM sys.check_constraints
WHERE name IN (
    'CK_Bookings_CheckoutAfterCheckin',
    'CK_BookingPayments_AmountPositive',
    'CK_RoomInventories_NonNegative',
    'CK_RoomInventories_Capacity'
);

SELECT name FROM sys.indexes
WHERE name IN (
    'UQ_Bookings_Hotel_BookingNumber',
    'UQ_Invoices_Hotel_InvoiceNumber',
    'UQ_BookingPayments_Hotel_ReceiptNumber',
    'UQ_BookingGuests_PrimaryGuest',
    'UQ_GuestFolios_ActiveMain',
    'UQ_OwnerHotels_ActiveDefault',
    'IX_Bookings_Hotel_CheckInDate',
    'IX_BookingPayments_Hotel_PaidOnUtc',
    'IX_NotificationQueue_Status_ScheduledOnUtc'
);
```

Business records must be status changed or voided instead of hard deleted. Validate booking, payment, invoice, folio, charge, assignment, room-status history, and booking-status history paths before UAT signoff.

## 2. Backend Validation

Build:

```powershell
dotnet build atithi-suite.slnx
```

Run production-readiness tests:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter ProductionReadiness
```

Run focused existing modules most affected by hardening:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter "IdentityAccess|NewReservation|Customer|Communication|Reports|Housekeeping|Checkout"
```

Phase 8 validation evidence captured on 2026-05-22:

```text
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter ProductionReadiness --artifacts-path .artifacts\phase8-production-readiness-final
Result: Passed, 139/139 tests. Warnings only: existing nullable warnings in RoomBlockService.cs lines 106 and 141.

dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter "IdentityAccess|NewReservation|Customer|Communication|Reports|Housekeeping|Checkout"
Result: Passed, 125/125 tests.
```

## 3. API Smoke Tests

Health:

```http
GET /api/health/live
GET /api/health/ready
GET /api/health
```

System Administration:

```http
GET /api/v1/system/audit-logs?page=1&pageSize=20
GET /api/v1/system/error-logs?page=1&pageSize=20
GET /api/v1/system/background-jobs
GET /api/v1/system/background-jobs/NotificationRetryJob/runs?page=1&pageSize=20
POST /api/v1/system/background-jobs/NotificationRetryJob/run-now
GET /api/v1/system/failed-notifications?page=1&pageSize=20
GET /api/v1/system/failed-payments?page=1&pageSize=20
GET /api/v1/system/readiness-checklists?environmentName=UAT&checklistType=GoLive
POST /api/v1/system/readiness-checklists
PATCH /api/v1/system/readiness-checklists/{runId}/items/{itemId}
POST /api/v1/system/readiness-checklists/{runId}/approve
GET /api/v1/public/file-assets?hotelId={hotelId}&fileCategory=RoomPhoto
GET /api/v1/file-assets/{id}/download
POST /api/v1/webhooks/payments/{provider}
POST /api/v1/webhooks/notifications/{provider}
```

Expected failure shape:

```json
{
  "success": false,
  "message": "Forbidden",
  "errors": [
    {
      "code": "FORBIDDEN",
      "field": null
    }
  ],
  "traceId": "present"
}
```

## 4. Security Regression Matrix

Validate these deny paths with API tests:

- Customer cannot view, edit, pay, cancel, download, or infer another customer's booking.
- Staff cannot access hotels they are not assigned to.
- Front desk cannot change financial settings.
- Housekeeping cannot view financial reports.
- Refund requires manager/account permission.
- Admin APIs reject non-admin/support callers.
- Public/customer/login/upload/webhook APIs are rate-limited.
- Payment webhook signature is required and replay-protected.
- Uploaded files are validated by type, extension, size, and access scope.
- API responses do not expose password hashes, OTPs, tokens, secrets, card data, or private document paths.

## 5. Concurrency Regression Matrix

Run concurrent tests for:

- Last-room booking confirmation.
- Physical room assignment overlap.
- Invoice number generation per hotel.
- Receipt number generation per hotel.
- Duplicate payment requests and webhook retries.
- Guest folio charge posting and voiding.
- Maintenance blocks vs available rooms.
- Inventory cannot become negative.

Expected result: one winner, deterministic conflict response for losers, standard `CONCURRENCY_CONFLICT` or domain-specific error code, and no corrupt database state.

## 6. Frontend Validation

Build Angular:

```powershell
cd frontend
npm run build
```

Run targeted specs once created:

```powershell
npm run test -- --watch=false --ts-config tsconfig.system-admin.spec.json --include src/app/core/services/production-readiness.service.spec.ts --include src/app/features/system-administration/system-administration-shell.component.spec.ts --include src/app/features/system-administration/readiness-checklists-page.component.spec.ts
```

Phase 8 frontend evidence captured on 2026-05-22:

```text
npm run build
Result: Passed. Existing Angular budget warnings remain: initial bundle 568.28 kB against 500 kB budget plus pre-existing component stylesheet budget warnings.

npm test -- --watch=false --ts-config tsconfig.system-admin.spec.json --include src/app/core/services/production-readiness.service.spec.ts --include src/app/features/system-administration/system-administration-shell.component.spec.ts --include src/app/features/system-administration/readiness-checklists-page.component.spec.ts
Result: Passed, 3 spec files and 11 tests.
```

Open admin routes:

```text
/admin/system-administration/audit-logs
/admin/system-administration/error-logs
/admin/system-administration/background-jobs
/admin/system-administration/failed-notifications
/admin/system-administration/failed-payments
/admin/system-administration/inventory-tools
/admin/system-administration/data-recalculation-tools
/admin/system-administration/system-health
/admin/system-administration/readiness-checklists
```

Verify:
- Lists are server-paged and filterable.
- Long errors, trace IDs, provider messages, and file names wrap without horizontal overflow.
- Sensitive actions require confirmation and reason text.
- Disabled or unauthorized actions are hidden or disabled by UI but still enforced by API.

## 7. OpenAPI Documentation

Generate and inspect Swagger:

```http
GET /swagger/v1/swagger.json
```

Verify groups/tags exist for:
- Admin APIs
- Customer APIs
- Public APIs
- Mobile APIs
- Payment Webhooks
- Notification Webhooks
- Reports APIs

Audience tags are added by `ProductionReadinessOpenApiOperationFilter`; each operation also carries `x-api-audience`, `x-authorization`, `x-rate-limit-policy`, `x-standard-error-envelope`, and mobile notes for customer/mobile routes.

Verify every changed endpoint documents:
- Auth requirements
- Request/response schemas
- Standard error response
- Rate-limit behavior when applicable

## 8. Performance Smoke Data

Load or seed representative data:

```text
Hotels: 10
Rooms: 1,000
Bookings: 100,000
Payments: 200,000
Invoices: 100,000
Folio charges: 500,000
Notifications: 1,000,000
```

Exercise and capture p95 timings for:
- Booking List
- Booking Planner / Calendar
- Reports
- Dashboard
- Availability Search
- Customer Search
- Guest Search
- Payment History
- Invoice List
- Notification Logs

Use `tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessPerformanceSeed.sql` in QA/UAT to document target counts and p95 evidence. Required targets are p95 under 500 ms for ordinary list/search screens and p95 under 2 s for heavy dashboard/report screens.

## 9. E2E Business Flow Tests

Run automated or UAT-assisted flows:

1. Direct customer booking: search availability, create booking, pay online, confirm, notify, assign room, check in, post charge, collect balance, checkout, invoice, room dirty, housekeeping cleans, room available.
2. Walk-in booking: create walk-in, assign room, collect payment, check in, post folio charge, checkout, invoice, housekeeping.
3. Cancellation: create confirmed booking, collect advance, cancel, calculate charge, release inventory, process refund, notify.
4. No-show: create confirmed booking, mark no-show, apply charge, release inventory, update payment status, notify.
5. Maintenance block: block room, reduce inventory, exclude from availability, release block, create cleaning task, clean, return room to available.

## 10. UAT Signoff

Use [uat-go-live-checklist.md](./uat-go-live-checklist.md) as the operator worksheet for UAT and final go/no-go evidence. The System Administration readiness checklist remains the system of record; this worksheet tells the release team exactly what evidence to attach to each checklist item.

Create UAT checklist run for:

- Owner / Manager
- Front Desk
- Reservation Staff
- Accountant
- Housekeeping Supervisor
- Housekeeping Staff
- Maintenance Staff
- Customer

Create the checklist run from System Administration > Readiness Checklists, attach evidence URLs or notes to every item, and approve only after all items are Passed or Waived.

Required signoff items:
- Rooms and rates can be configured.
- Front desk can create booking.
- Customer can book online.
- Payment can be collected.
- Booking can be cancelled.
- Guest can check in.
- Folio charges can be posted.
- Checkout and invoice can be generated.
- Housekeeping can clean room.
- Manager can view reports.
- Notifications can be sent.

## 11. Deployment and Go-Live

CI/CD must run:

```text
Backend build
Backend tests
Angular build
Angular tests
Database migration validation
Docker build
Security scan
Deployment
Smoke tests
```

The workflow `.github/workflows/production-readiness.yml` captures backend build/tests, Angular build/System Administration specs, SQL validation, Docker build placeholder, dependency vulnerability scan, and smoke endpoint gates.

Production checklist:

- Database backup configured and restore-tested.
- Secrets configured outside source control.
- SSL certificate configured.
- Domain configured.
- Email/SMS/WhatsApp provider configured.
- Payment gateway live keys configured.
- Admin user created.
- Hotel data verified.
- Rooms/rates/inventory verified.
- Notification templates verified.
- Reports verified.
- Monitoring enabled.
- Rollback plan approved.

Provider and secret configuration keys to verify in each environment:

- `ConnectionStrings:Default`
- `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`
- `Cors:AllowedOrigins` (`AllowedOrigins` remains supported as a local/dev compatibility fallback)
- `Payments:<Provider>:WebhookSecret`, `Payments:<Provider>:WebhookToleranceSeconds`
- `Notifications:DispatchEnabled`, `Notifications:BatchSize`, `Notifications:PollIntervalSeconds`
- `RateLimiting:<Policy>:WindowSeconds`, `RateLimiting:<Policy>:PermitLimit`
- `HealthChecks:DatabaseTimeoutSeconds`, `HealthChecks:ProviderTimeoutSeconds`
- `BackgroundJobs:<JobName>:Enabled`, interval, or cron schedule
- Email/SMS/WhatsApp provider credentials in the configured secret store
- Storage provider/container credentials in the configured secret store

Backup evidence:

```powershell
sqlcmd -S <server> -d master -i database/production-backup-restore-validation.sql
```

Record backup file, checksum verification, restore validation database, operator, and timestamp on the readiness checklist.

## 12. Monitoring and Alerts

Minimum monitoring signals:

- API 5xx rate above 1% for 5 minutes: page on-call.
- API p95 above 500 ms for list/search or above 2 s for reports for 10 minutes: investigate.
- Database timeout or deadlock burst above 5 events in 5 minutes: investigate and capture blocking sessions.
- `/api/health/ready` Unhealthy for 2 consecutive probes: stop deployment or roll back.
- Background job failure or stale worker heartbeat above 15 minutes: open support incident.
- Failed notification queue above 100 or oldest failed item older than 30 minutes: provider/support review.
- Payment webhook signature failures above 5 in 10 minutes or reconciliation failures above 0 after deployment: payment incident.

Monitoring dashboards must include trace ID, user ID when known, hotel ID when known, request path, HTTP method, status code, elapsed time, error code, and UTC timestamp.

## 13. Rollback

1. Disable new background jobs by setting their `IsEnabled` flags to false.
2. Leave audit/error/support logs in place for investigation.
3. Revert Angular System Administration routes if frontend rollback is needed.
4. Keep additive SQL columns/tables unless a tested rollback script proves no production data will be lost.
5. If stricter security rules block operations unexpectedly, use feature flags or scoped policy toggles only with an audited emergency exception.

## 14. Phase 8 Signoff Notes

Local automated verification is complete for backend readiness tests, affected backend module tests, Angular production build, and focused System Administration specs. OpenAPI metadata, production configuration keys, additive SQL order, responsive System Administration layout, DTO naming, and support-operation route documentation were reviewed.

Go-live signoff still requires environment evidence in a readiness checklist run for live provider credentials, backup/restore execution against the target database, QA/UAT performance p95 timings, smoke probes against the deployed URL, and business UAT approval by hotel users.

The UAT/go-live worksheet is available at [uat-go-live-checklist.md](./uat-go-live-checklist.md).
