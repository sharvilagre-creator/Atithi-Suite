# UAT Go-Live Checklist: Production Readiness + System Hardening

Use this checklist during UAT and production go-live approval. The readiness checklist in System Administration is the system of record; this document is the operator worksheet for collecting the evidence before each item is marked `Passed` or `Waived`.

## Release Metadata

| Field | Value |
|-------|-------|
| Environment | UAT / Production |
| API base URL | |
| Frontend URL | |
| Database/server | |
| Release/version/build | |
| Migration/script version | `src/AtithiSuite.Infrastructure/Persistence/Sql/SystemAdministration/production-readiness-hardening.sql` |
| Readiness checklist run ID | |
| Release owner | |
| Technical owner | |
| Hotel/business owner | |
| Planned deployment window | |
| Actual start/end | |

## How to Run

1. Open System Administration > Readiness Checklists.
2. Create a run with `environmentName = UAT` and `checklistType = GoLive`.
3. Complete each gate below and attach evidence URL or notes to the matching checklist item.
4. Mark an item `Passed` only when evidence is present and reviewed.
5. Mark an item `Waived` only with owner, reason, risk, expiry date, and follow-up ticket.
6. Approve the checklist only after every item is `Passed` or `Waived`.

## Gate 0: Entry Criteria

| Check | Owner | Evidence | Result |
|-------|-------|----------|--------|
| Code branch/build selected for UAT | Release owner | | |
| Backend production-readiness tests passed | Technical owner | `quickstart.md` Phase 8 evidence | |
| Affected backend module tests passed | Technical owner | `quickstart.md` Phase 8 evidence | |
| Angular build passed | Frontend owner | `quickstart.md` Phase 8 evidence | |
| Focused System Administration specs passed | Frontend owner | `quickstart.md` Phase 8 evidence | |
| Known residual risks reviewed | Release owner | `plan.md` Phase 8 residual risks | |

## Gate 1: Environment and Configuration

| Check | Owner | Evidence | Result |
|-------|-------|----------|--------|
| `ConnectionStrings:Default` points to correct target database | DevOps | | |
| JWT key, issuer, audience, access expiry, and refresh expiry configured outside source control | DevOps | | |
| `Cors:AllowedOrigins` restricted to approved frontend domains | DevOps | | |
| Rate limits configured for login, search, booking, public, customer, upload, and webhook policies | DevOps | | |
| Email provider credentials configured in secret store | DevOps | | |
| SMS provider credentials configured in secret store or waived | DevOps | | |
| WhatsApp provider credentials configured in secret store or waived | DevOps | | |
| Payment gateway live/test-mode setting confirmed for environment | Accounts/DevOps | | |
| Payment webhook secret and tolerance configured | Accounts/DevOps | | |
| Storage provider/container credentials configured | DevOps | | |
| Private file signed URL expiry configured | DevOps | | |
| Health check provider requirements configured | DevOps | | |
| Background job schedules and enabled flags reviewed | Support/DevOps | | |

## Gate 2: Database Migration, Backup, and Restore

| Check | Owner | Evidence | Result |
|-------|-------|----------|--------|
| Database backup taken before migration | DBA/DevOps | Backup file, checksum, timestamp | |
| Restore validation completed | DBA/DevOps | `database/production-backup-restore-validation.sql` output | |
| Production-readiness SQL applied successfully | DBA/DevOps | Deployment logs | |
| Audit/error/job/idempotency/file/readiness tables exist | DBA/DevOps | SQL verification output | |
| Required permissions seeded | DBA/DevOps | Permission query output | |
| Required constraints created or intentionally waived | DBA/DevOps | Constraint query output | |
| Required indexes created or intentionally waived | DBA/DevOps | Index query output | |
| Additive migration order reviewed | DBA/DevOps | Script review notes | |
| Rollback approach approved | Release owner | Rollback notes | |

## Gate 3: API and UI Smoke Tests

| Area | Smoke | Expected | Evidence | Result |
|------|-------|----------|----------|--------|
| Health | `GET /api/health/live` | Healthy liveness response | | |
| Health | `GET /api/health/ready` | Ready or known degraded provider with waiver | | |
| Health | `GET /api/health` | Safe health summary | | |
| OpenAPI | `GET /swagger/v1/swagger.json` | Generated successfully | | |
| System Admin | Audit logs route opens | Paged list or empty state | | |
| System Admin | Error logs route opens | Paged list or empty state | | |
| System Admin | Background jobs route opens | Jobs visible with status/actions | | |
| System Admin | Failed notifications route opens | Paged list or empty state | | |
| System Admin | Failed payments route opens | Paged list or empty state | | |
| System Admin | Readiness checklists route opens | Current run visible | | |
| File assets | Public room/hotel file metadata endpoint | Public metadata only | | |
| File assets | Private file download endpoint | Auth required, signed URL returned | | |
| Webhook | Payment webhook with invalid signature | Rejected with standard error | | |
| Webhook | Notification webhook endpoint | Accepted or provider-compatible response | | |

## Gate 4: Role-Based UAT

| Role | Required UAT Actions | Owner/User | Evidence | Result |
|------|----------------------|------------|----------|--------|
| Owner / Manager | Create rooms/rates, review dashboards/reports, approve go-live readiness | | | |
| Front Desk | Create booking, assign room, check in guest, checkout guest | | | |
| Reservation Staff | Search availability, create booking, cancel/no-show flow | | | |
| Accountant | Collect payment, process allowed refund, view invoices/payment history | | | |
| Housekeeping Supervisor | View tasks, update/assign cleaning workflow, verify dirty-to-available flow | | | |
| Housekeeping Staff | Update own cleaning task status only | | | |
| Maintenance Staff | Update maintenance requests/blocks only | | | |
| Customer | Search availability, create booking, pay online/pay-at-hotel as configured, view own booking/documents only | | | |

## Gate 5: End-to-End Business Flows

### Direct Customer Booking

| Step | Expected Result | Evidence | Result |
|------|-----------------|----------|--------|
| Search availability | Matching room/rate returned | | |
| Create booking | Booking created for selected hotel/customer | | |
| Pay online or record configured payment | Payment captured or expected test-mode response recorded | | |
| Confirm booking | Booking status confirmed, inventory held/booked | | |
| Notification sent | Queue/log shows sent or provider accepted | | |
| Admin sees booking | Booking list/detail visible to authorized staff | | |
| Assign room | One physical room assigned, no overlap | | |
| Check in | Booking status checked in | | |
| Post extra charge | Folio charge created | | |
| Collect balance | Payment total/balance updated | | |
| Checkout | Booking checked out, folio closed | | |
| Invoice generated | Unique per-hotel invoice number | | |
| Room dirty | Housekeeping status dirty | | |
| Housekeeping cleans | Task completed | | |
| Room available again | Availability includes room again | | |

### Walk-In Booking

| Step | Expected Result | Evidence | Result |
|------|-----------------|----------|--------|
| Create walk-in booking | Booking created without public customer flow | | |
| Assign room | Available room assigned | | |
| Collect payment | Receipt number unique per hotel | | |
| Check in immediately | Booking status checked in | | |
| Post folio charge | Folio totals updated | | |
| Checkout and invoice | Invoice issued and room marked dirty | | |
| Housekeeping completes cleaning | Room returns to available | | |

### Cancellation and Refund

| Step | Expected Result | Evidence | Result |
|------|-----------------|----------|--------|
| Create confirmed booking | Booking confirmed | | |
| Collect advance | Payment captured/recorded | | |
| Cancel booking | Cancellation policy applied | | |
| Release inventory | Availability restored | | |
| Calculate refund due | Refund amount correct | | |
| Process refund with authorized user | Refund succeeds or provider test response recorded | | |
| Send notification | Cancellation/refund notification visible | | |

### No-Show

| Step | Expected Result | Evidence | Result |
|------|-----------------|----------|--------|
| Create confirmed booking | Booking confirmed | | |
| Mark no-show | Authorized user only, status updated | | |
| Apply no-show charge | Folio/payment status updated | | |
| Release inventory | Availability restored as configured | | |
| Send notification | No-show notification visible | | |

### Maintenance Block

| Step | Expected Result | Evidence | Result |
|------|-----------------|----------|--------|
| Block room | Inventory reduced, no over-blocking | | |
| Search availability | Blocked room excluded | | |
| Release block | Inventory restored | | |
| Create housekeeping task | Cleaning task generated if required | | |
| Clean room | Room available again | | |

## Gate 6: Security Regression Signoff

| Check | Evidence | Result |
|-------|----------|--------|
| Customer cannot view or mutate another customer's booking | | |
| Staff cannot access hotels they are not assigned to | | |
| Front desk cannot change financial settings | | |
| Housekeeping cannot view financial reports | | |
| Refund requires manager/account permission | | |
| Admin APIs reject public/customer callers | | |
| Public/customer/login/upload/webhook APIs are rate-limited | | |
| Payment webhook signature is verified before processing | | |
| Uploads validate type, extension, size, and visibility | | |
| Sensitive data is absent from API responses and logs | | |

## Gate 7: Monitoring and Operations

| Check | Owner | Evidence | Result |
|-------|-------|----------|--------|
| API 5xx alert configured | DevOps | | |
| API p95 latency alert configured | DevOps | | |
| Database timeout/deadlock alert configured | DBA/DevOps | | |
| `/api/health/ready` deployment gate configured | DevOps | | |
| Background worker stale heartbeat alert configured | Support/DevOps | | |
| Failed notification queue alert configured | Support | | |
| Payment webhook signature/reconciliation alert configured | Accounts/DevOps | | |
| Dashboard includes trace ID, user ID, hotel ID, path, method, status, elapsed time, error code, UTC timestamp | DevOps | | |
| Support users can retry failed jobs/notifications/payments where allowed | Support | | |

## Gate 8: Performance Evidence

Target data volume:

| Entity | Target Count | Actual Count |
|--------|--------------|--------------|
| Hotels | 10 | |
| Rooms | 1,000 | |
| Bookings | 100,000 | |
| Payments | 200,000 | |
| Invoices | 100,000 | |
| Folio charges | 500,000 | |
| Notifications | 1,000,000 | |

Response targets: p95 under 500 ms for list/search screens and p95 under 2 s for heavy dashboard/report screens.

| Screen/API | p95 Target | Actual p95 | Evidence | Result |
|------------|------------|------------|----------|--------|
| Booking List | < 500 ms | | | |
| Booking Planner / Calendar | < 500 ms | | | |
| Reports | < 2 s | | | |
| Dashboard | < 2 s | | | |
| Availability Search | < 500 ms | | | |
| Customer Search | < 500 ms | | | |
| Guest Search | < 500 ms | | | |
| Payment History | < 500 ms | | | |
| Invoice List | < 500 ms | | | |
| Notification Logs | < 500 ms | | | |

## Gate 9: Readiness Checklist Mapping

| Checklist Code | Required Evidence Before Pass/Waive | Result |
|----------------|--------------------------------------|--------|
| `SECURITY-PERMISSIONS` | Security regression table completed; deny paths verified | |
| `OPENAPI-AUDIENCES` | Swagger generated; audience tags and auth/error metadata reviewed | |
| `DB-CONSTRAINTS` | Migration, permission, constraint, and index evidence captured | |
| `BACKUP-RESTORE` | Backup and restore validation evidence captured | |
| `PROVIDER-LIVE-KEYS` | Provider credentials configured or waived with risk/expiry | |
| `PERFORMANCE-SMOKE` | Target counts and p95 timings recorded | |
| `E2E-FLOWS` | Five business flows completed | |
| `UAT-SIGNOFF` | All role-based UAT rows signed | |
| `MONITORING-ALERTS` | Monitoring/alert table completed | |
| `ROLLBACK-PLAN` | Rollback owner, steps, and smoke tests approved | |

## Gate 10: Final Go/No-Go

| Decision Item | Owner | Result |
|---------------|-------|--------|
| No open P0 defects | Release owner | |
| No open P1 defects without approved waiver | Release owner | |
| All readiness checklist items Passed or Waived | Release owner | |
| Production backup completed | DBA/DevOps | |
| Rollback owner available during deployment | Release owner | |
| Support/on-call coverage confirmed | Support lead | |
| Hotel users notified of deployment window | Business owner | |
| Payment/provider contacts available | Accounts/DevOps | |
| Final go/no-go decision | Release owner | |

## Signoff

| Name | Role | Decision | Timestamp | Notes |
|------|------|----------|-----------|-------|
| | Release owner | Go / No-Go | | |
| | Technical owner | Go / No-Go | | |
| | DevOps/DBA | Go / No-Go | | |
| | Business/hotel owner | Go / No-Go | | |
| | Support lead | Go / No-Go | | |

