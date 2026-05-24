# Quickstart: Room Assignment + Check-in

## Preconditions

- Payment Collection module APIs are available for booking payment summary and Collect Payment links.
- Seed data includes at least one Confirmed booking due today with one Deluxe room required.
- Seed data includes clean/vacant rooms, dirty rooms, occupied rooms, and out-of-order rooms for validation tests.
- Required permissions exist: `frontoffice.arrivals.view`, `room.assignment.view`, `room.assignment.create`, `room.assignment.release`, `booking.checkin`, `booking.checkin.early`, `booking.checkin.with-balance`, `booking.checkin.override-id-proof`, `booking.registration-card.print`, and `inhouse.view`.

## Database Verification

1. Verify `Bookings` has `BookingId`, `HotelId`, `BookingNumber`, `BookingStatus`, `PaymentStatus`, `CheckInDate`, `CheckoutDate`, `CheckedInOnUtc`, payment totals, and `RowVersion`.
2. Verify `BookingRoomLines` has booking, hotel, room type, room count, legacy `RoomId`, and active/cancelled line status fields.
3. Verify `BookingRoomAssignments` has booking, room line, hotel, room, guest, assigned date range, assignment status, assignment/release actor fields, remarks, and `RowVersion`.
4. Add `CheckInRecords` if missing.
5. Verify `Rooms` has hotel, room type, occupancy, housekeeping, maintenance, operational, availability, and concurrency fields.
6. Verify existing `RoomStatusHistory` can record check-in occupancy changes.
7. Verify indexes for arrivals, in-house, room assignment search, room assignment overlap, and check-in records.

## Manual Smoke: Arrivals

1. Open `/admin/front-office/arrivals`.
2. Select hotel and today's date.
3. Filter by `Confirmed`.
4. Search by booking number, guest name, and mobile.
5. Verify summary counts show arrivals, assigned rooms, pending assignment, and pending payment.
6. Verify rows show payment, ID proof, room assignment, and action visibility.
7. Include CheckedIn in the filter and verify already checked-in bookings show as checked in.

## Manual Smoke: Room Assignment

1. From Arrivals, open Assign Room for a Confirmed booking.
2. Verify only same-hotel rooms for the booked room type are listed.
3. Try assigning a Dirty room and verify it is blocked.
4. Try assigning an OutOfOrder or maintenance room and verify it is blocked.
5. Assign a Vacant Clean or Inspected room.
6. Verify the assignment appears in Selected Rooms and Arrivals updates to Assigned.
7. Release the assignment and verify it no longer counts as active.

## Manual Smoke: Check-in Readiness

1. Open Check-in for the same booking.
2. Verify checklist shows booking status, guest details, ID proof, room assignment, room cleanliness, maintenance, and payment.
3. Remove or invalidate ID proof and verify readiness blocks check-in when policy requires ID.
4. Set a pending balance and verify readiness shows a warning or issue.
5. Assign all required rooms and verify room assignment item passes.

## Manual Smoke: Confirm Check-in

1. Ensure booking is Confirmed, ID proof is verified, payment rules pass or balance override permission is available, and all rooms are assigned.
2. Submit Confirm Check-in.
3. Verify success response returns CheckedIn status, room number, checked-in UTC time, and updated RowVersion.
4. Refresh booking and verify status is CheckedIn.
5. Verify assigned rooms have `OccupancyStatus = Occupied`.
6. Verify `CheckInRecords`, booking status history, room assignment status, and room status history were written.
7. Attempt check-in again and verify conflict/validation blocks duplicate check-in.

## Manual Smoke: In-house Guests

1. Open `/admin/front-office/in-house`.
2. Select hotel and today's date.
3. Verify the checked-in guest appears with room number, room type, stay, payment, and balance.
4. Filter by room type, floor, payment status, guest name, and mobile.
5. Verify Checkout and Room Move actions are disabled or hidden until later modules.

## Manual Smoke: Registration Card

1. From the checked-in booking, click Print Registration Card.
2. Verify hotel, booking, guest, document, room, stay, payment summary, terms, guest signature, and staff signature fields.
3. Use browser print and verify layout is readable.
4. Verify a non-checked-in booking is blocked unless preview is explicitly implemented.

## API Smoke

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "CheckIn|RoomAssignment|Arrivals|InHouse|RegistrationCard"
```

Expected coverage:

- Arrivals filters, paging, summary, and hotel scope.
- Available room eligibility and blocked reasons.
- Room assignment overlap and room count validation.
- Release assignment status behavior.
- Check-in readiness issues and warnings.
- Confirm check-in transaction and rollback on stale RowVersion.
- In-house guest query by stay date.
- Registration card authorization and projection.
- OpenAPI contains all new/revised endpoints and permissions.

## Angular Smoke

```powershell
Set-Location frontend
npm test -- --watch=false
npm run build
```

Expected coverage:

- Front Office navigation entries for Arrivals, Room Assignment, Check-in, and In-house Guests.
- Arrivals filters, summary counts, row actions, and empty/error states.
- Room assignment available/selected room states and release action.
- Check-in readiness checklist and Confirm Check-in disabled/enabled states.
- Payment and ID proof warnings linking to their flows.
- In-house Guests filters and disabled future actions.
- Registration Card print view/dialog.

## Monitoring

Track arrivals query latency, assignment conflicts, room-not-ready blocks, readiness failures by code, check-in rollback count, stale RowVersion conflicts, check-in-with-balance override count, registration-card print failures, and in-house query latency.

## Rollback

1. Hide Angular Front Office menu entries for Arrivals, Room Assignment, Check-in, and In-house Guests if the rollout must be paused.
2. Disable new API routes or route them to read-only/compatibility endpoints.
3. Keep existing `BookingRoomAssignments`, `Bookings`, `Rooms`, and history records; do not delete successful check-in operational records.
4. If `CheckInRecords` was added and no production check-ins used it, the migration can be reversed; otherwise keep the table for audit continuity.
5. Revert only additive indexes/columns that are not used by earlier booking, room setup, or walk-in modules.

## Validation Run

Not run during planning. Execute the API and Angular smoke commands after implementation tasks are generated and completed.
