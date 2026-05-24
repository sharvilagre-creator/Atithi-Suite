# Quickstart: Guest Folio + Extra Charges Module

## Prerequisites

1. Apply schema changes for `ChargeTypes`, `GuestFolios`, and `FolioCharges`.
2. Seed common charge types: `ROOM_SERVICE`, `RESTAURANT`, `LAUNDRY`, `MINIBAR`, `SPA`, `AIRPORT_PICKUP`, `AIRPORT_DROP`, `EXTRA_BED`, `LATE_CHECKOUT`, `EARLY_CHECKIN`, `PARKING`, `ROOM_DAMAGE`, `TELEPHONE`, `MISC`.
3. Ensure `TaxProfiles`, `Currencies`, `Hotels`, `Bookings`, `BookingDailyRates`, `BookingPayments`, `Rooms`, `Guests`, and `Users` are present.
4. Ensure at least one checked-in booking exists with a physical room assignment.
5. Grant test user permissions: `folio.view`, `folio.post-charge`, `folio.void-charge`, `folio.print-statement`, `charge-type.view`, `charge-type.create`, `charge-type.edit`.

## Backend Smoke

Run targeted tests:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "GuestFolio|FolioCharge|ChargeType"
```

Manual API sequence:

1. `GET /api/v1/bookings/{bookingId}/folio`
2. Verify an open main folio exists for a checked-in booking.
3. `GET /api/v1/hotels/{hotelId}/charge-types?status=Active`
4. `POST /api/v1/folios/{folioId}/charges` with Laundry quantity 2, unit amount 100, GST 12%.
5. Verify response returns gross 200, tax 24, net 224.
6. Re-open `GET /api/v1/bookings/{bookingId}/folio` and verify the balance increased by 224.
7. `POST /api/v1/folio-charges/{chargeId}/void` with a reason.
8. Re-open folio and verify the charge is visible as `Voided` and excluded from totals.
9. `GET /api/v1/bookings/{bookingId}/folio/statement` and verify title is `Folio Statement / Provisional Bill`.

## Angular Smoke

Run frontend tests and build:

```powershell
cd frontend
npm test -- --watch=false
npm run build
```

Manual UI sequence:

1. Open `/admin/billing/charge-types`.
2. Confirm active seeded charge types are listed.
3. Open `/admin/front-office/in-house-guests`.
4. Click `View Folio` for a checked-in booking.
5. Verify folio summary cards show room charges, extra charges, tax, payments, and balance.
6. Click `Post Charge`.
7. Post a Laundry charge and verify summary/grid refresh.
8. Void the charge with a reason using a user that has permission.
9. Click `Collect Payment` and verify the existing Payment Collection dialog/page opens.
10. Click `Print Statement` and verify the preview is provisional, not an invoice.

## Verification Notes

- Backend totals must be source-row reproducible:
  - Room charges from `BookingDailyRates`.
  - Extra charges from posted `FolioCharges`.
  - Payments from successful `BookingPayments`.
- Failed/pending payments may be displayed but must not reduce balance.
- Outgoing successful refunds reduce total paid amount and increase balance.
- Angular may preview charge calculations but the backend response must replace the preview values.
- Closed folios must reject new charges and void attempts.

## Monitoring

Track these signals:

- Folio detail latency by hotel and booking.
- Folio list latency by hotel/date filters.
- Charge post success/failure count by source and charge type.
- Void success/failure count and stale row version conflicts.
- Recalculation mismatch count when persisted totals differ from source-row recalculation.
- Statement print/projection failures.
- Attempts to post to closed folios or non-checked-in bookings.

## Rollback

Schema rollback:

- Stop writes to folio endpoints first.
- Preserve `GuestFolios` and `FolioCharges` rows for audit if any production writes occurred.
- Remove routes/menu entries and disable API actions before dropping tables.
- If no production writes occurred, drop new indexes, `FolioCharges`, `GuestFolios`, and `ChargeTypes` in FK order.

Application rollback:

- Hide Billing & Payments folio menu entries.
- Remove In-house Guests and Booking View folio shortcuts.
- Keep Payment Collection unchanged because `BookingPayments` remains the source payment ledger.
