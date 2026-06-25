# Quickstart: Booking List and Booking View/Edit

## Scope

MVP includes:

- Booking List with filters, quick filters, sorting, pagination, summary cards, badges, row actions, and quick-view drawer.
- Booking View with Summary, Stay & Rooms, Customer, Guests, Price Breakdown, Payments, Notes & Requests, Documents where available, and Status History.
- Booking Edit with low-risk fields only: customer details, guest details, special request, expected arrival time, remarks, and source reference number.
- Readonly payment display.

Out of MVP:

- Collect Payment, Cancel Booking, Mark No-show, Assign Room, Check-in, Checkout, Invoice.
- Applying major date/room/rate modifications. Only quote/preview contract is planned unless later enabled.

## Manual Smoke

1. Sign in as an Admin/Manager/Staff user with booking permissions.
2. Open `/admin/front-office/bookings`.
3. Verify default filters are applied and the grid renders with summary cards.
4. Click Today, Arrivals Today, Departures Today, In-house Today, Unpaid, Cancelled, and No-show quick filters.
5. Search by booking number, guest name, mobile number, and email.
6. Change Date Type to Check-in Date for 2026-05-13 and verify arrivals.
7. Change Date Type to Checkout Date for 2026-05-13 and verify departures.
8. Change Date Type to Stay Date for 2026-05-13 and verify checkout-exclusive in-house results.
9. Sort by check-in date, booking status, payment status, and created date.
10. Change pages and verify filters are preserved.
11. Open quick view and confirm booking number, guest, mobile, dates, room summary, statuses, total, paid, balance, and request fields.
12. Click View and verify `/admin/front-office/bookings/{bookingId}/view` opens.
13. Visit every MVP detail tab and verify each loads from the initial detail response.
14. Click Edit and verify `/admin/front-office/bookings/{bookingId}/edit` opens.
15. Edit notes/special request/source reference/expected arrival time and save.
16. Edit customer contact/billing fields and save.
17. Edit guest details and primary guest assignment with valid data and save.
18. Attempt to edit date, room type, room count, rate plan, and amount fields; verify MVP blocks direct save.
19. Open a CheckedOut/Cancelled/NoShow booking and verify edit is readonly for MVP.
20. Open Booking Edit for Draft, Hold, PendingPayment, Confirmed, CheckedIn, CheckedOut, Cancelled, NoShow, and Expired bookings.
21. Verify the permanent command area shows only status-relevant actions and that disabled actions expose a reason in the tooltip.
22. For Confirmed bookings, verify Modify Stay opens the Stay & Rooms tab, Assign Room/Check-in navigate to controlled front-office workflows, Collect Payment opens payment collection when balance is due, and Print Voucher / Send Confirmation remain disabled.
23. For CheckedIn bookings, verify Extend Stay opens Stay & Rooms, Change Room routes to Room Move, Checkout routes to the controlled checkout screen, and Cancel / Mark No-show are not enabled.
24. For CheckedOut bookings, verify edit and collect-payment actions are disabled while Folio, Invoice, Add Note, and History actions remain visible as readonly/controlled links when data exists.

## Future Apply-Modification Transaction Checklist

Before enabling the Apply button for stay, room, or rate modifications:

- Re-read booking, room lines, daily rates, folio, payments, and row versions in one SQL transaction.
- Revalidate inventory and room assignment conflicts for the requested checkout-exclusive stay.
- Reprice the booking server-side and persist the new room lines/daily rates atomically.
- Update balance, refund due, and payment status without mutating successful payment or invoice records.
- Add booking modification history with old/new values, actor, reason, and source action.
- Roll back all booking, inventory, folio, and audit changes on any failure.
- Rebuild folio/invoice impact through controlled billing workflows; do not silently rewrite posted invoices.
- Refresh Booking Edit from the committed detail response and expire the quote after a short TTL.

## API Verification

Run targeted backend tests once implemented:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "BookingList|BookingDetail|BookingEdit|BookingModification"
```

Run Angular tests once implemented:

```powershell
cd frontend
npm test -- --watch=false
npm run build
```

## SQL Verification

Verify these scripts contain required read-side indexes or equivalent names:

- `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`
- `database/AtithiSuite_V1 database entire schema_and_data.sql`

Important filters:

- Hotel + check-in date + booking status + deleted flag
- Hotel + checkout date + booking status + deleted flag
- Hotel + booking/payment status + deleted flag
- Hotel + booking source + booking status
- Booking customer and primary guest joins
- Booking room line by booking/status and hotel/room type/status
- Booking payments by booking/payment status
- Booking guests by booking/status
- Customer/guest owner mobile and email
- Guest first/last name

## Rollback Notes

- Booking List and View are read-heavy and can be rolled back by removing routes/menu access and disabling v1 list/detail endpoints.
- Basic Edit must be guarded by backend permission and status checks. If issues appear, disable edit routes/actions while keeping list/view online.
- Major modifications must remain disabled until transaction, inventory rollback, payment-status impact, and audit/history behavior pass integration tests.

## Monitoring Notes

Track:

- List API p95 latency and timeout count.
- Date range validation failures.
- Forbidden access attempts by hotel scope.
- Edit conflicts caused by stale RowVersion.
- Duplicate source reference validation failures.
- Guest primary-rule validation failures.
- Major modification quote conflicts once enabled.
