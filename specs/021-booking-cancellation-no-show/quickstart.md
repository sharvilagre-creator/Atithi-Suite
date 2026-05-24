# Quickstart: Booking Cancellation + No-show

## Preconditions

- Phase 4 Booking List + View/Edit is available at `/admin/front-office/bookings`.
- Seed data includes at least one Confirmed booking with `BookingRoomLines`, `BookingDailyRates`, `RoomInventories`, `BookingPayments`, `RatePlans`, `CancellationPolicies`, and `HotelBookingPolicySettings`.
- User has Front Office permissions:
  - `booking.view`
  - `booking.cancel`
  - `booking.no-show`
  - `booking.view-cancelled`
  - `booking.view-no-show`

## Database Verification

1. Verify `Bookings` has cancellation/no-show lifecycle fields:
   - `CancelledOnUtc`
   - `CancellationReason`
   - `NoShowOnUtc`
   - `NoShowReason`
   - `RefundDueAmount`
   - `PaymentStatus`
   - `RowVersion`
2. Verify `BookingRoomLines.LineStatus` supports `Cancelled` and `NoShow`.
3. Add `BookingCancellations` and `BookingNoShows` if missing.
4. Verify indexes:
   - `Bookings(HotelId, BookingStatus, CheckInDate)`
   - `Bookings(HotelId, BookingStatus, CancelledOnUtc)`
   - `Bookings(HotelId, BookingStatus, NoShowOnUtc)`
   - `BookingCancellations(BookingId)`
   - `BookingNoShows(BookingId)`
   - `RoomInventories(HotelId, RoomTypeId, StayDate)`

## Manual Smoke: Cancellation

1. Open `/admin/front-office/bookings`.
2. Open a Confirmed booking detail.
3. Confirm the header shows `Cancel Booking`.
4. Click `Cancel Booking`.
5. Enter reason and preview charges.
6. Verify modal shows:
   - policy name
   - paid amount
   - cancellation charge
   - refund due or balance to collect
   - inventory release flag
7. Confirm cancellation.
8. Verify booking view reloads as Cancelled.
9. Verify Cancel and No-show actions are hidden.
10. Verify status history contains the Cancelled transition.
11. Verify inventory released only stayed dates and not checkout date.

## Manual Smoke: No-show

1. Open Front Office -> No-show Pending.
2. Select hotel and today's hotel-local date.
3. Verify only Confirmed bookings with check-in date today or earlier appear.
4. Click `Mark No-show`.
5. Enter remarks and preview charges.
6. Verify modal shows:
   - no-show policy name
   - paid amount
   - no-show charge
   - refund due or balance to collect
   - inventory release flag
7. Confirm no-show.
8. Verify booking disappears from No-show Pending.
9. Open No-show Bookings preset and verify the booking appears.
10. Verify status history contains the NoShow transition.

## API Smoke

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "BookingCancellation|BookingNoShow|BookingLifecycle"
```

Expected coverage:

- Quote endpoints do not mutate state.
- Cancel transaction commits status, inventory, snapshot, payment status, and history together.
- No-show transaction commits status, inventory, snapshot, payment status, and history together.
- RowVersion conflicts return `409`.
- Future no-show attempts return `400`.
- CheckedIn/CheckedOut/Cancelled/NoShow repeat actions return `400`.

## Angular Smoke

```powershell
Set-Location frontend
npm test -- --watch=false
npm run build
```

Expected coverage:

- Booking detail action visibility by status/date.
- Cancel modal preview/confirm/error behavior.
- No-show modal preview/confirm/error behavior.
- No-show Pending route and service contract.
- Cancelled and No-show menu presets.

## Monitoring

Track:

- cancellation quote failures by reason
- cancel transaction failures and rollback count
- no-show quote failures by reason
- mark no-show transaction failures and rollback count
- inventory release conflict count
- refund due total created per day
- no-show candidate query latency

## Rollback

1. Hide Angular route/menu entries for No-show Pending, Cancelled Bookings, and No-show Bookings presets.
2. Hide Booking View cancel/no-show actions.
3. Disable new API endpoints at controller/route level.
4. Keep snapshot tables in place if already deployed; do not drop production audit data during rollback.
5. If a migration must be reverted before production data exists, reverse only the newly added snapshot/index changes.
