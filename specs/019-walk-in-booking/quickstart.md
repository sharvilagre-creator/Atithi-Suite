# Quickstart: Walk-in Booking

## Preconditions

- Staff user is authenticated with `Admin`, `Manager`, or `Staff` role.
- User has access to the selected hotel.
- Hotel has active operational, booking policy, billing, number sequence, room type, rate plan, room rate calendar, room inventory, payment method, document type, and room setup data.
- At least one room is `Vacant`, `Clean` or `Inspected`, `OperationalStatus = Active`, `MaintenanceStatus = None`, and `IsAvailableForBooking = true`.

## Manual Smoke Flow

1. Open `/admin/front-office/walk-in`.
2. Verify defaults:
   - Booking Type: `WalkIn`
   - Booking Source: Walk-in or Front Desk
   - Customer Type: Walk-in or Individual
   - Check-in Date: today in hotel-local date
   - Check-in Time: current hotel-local time
   - Checkout Date: tomorrow
   - Adults: `1`
   - Payment Option: `PayAtHotel` or `PayNow`
3. Search guest by mobile/document number. Continue with new guest if none is found.
4. Select hotel, room type, and rate plan.
5. Click Check Availability.
6. Select an available room number such as `101 - Deluxe - Clean`.
7. Enter guest first name, mobile, document type, document number, and optional address/vehicle/remarks.
8. Click or trigger quote calculation and verify Price Summary uses backend totals.
9. Enter payment:
   - Cash: payment method cash and amount.
   - UPI/Card/Bank Transfer/Payment Gateway: method, amount, and transaction reference.
10. Click Confirm & Check-in.
11. Verify success dialog and click View Booking.
12. Confirm browser navigates to `/admin/front-office/bookings/{bookingId}/view`.

## Backend Verification

Run targeted tests after implementation:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "WalkInBooking|RoomAssignment|CheckIn"
```

Expected persisted state for Confirm & Check-in:

- `Bookings.BookingType = WalkIn`
- `Bookings.BookingStatus = CheckedIn`
- `Bookings.CheckedInOnUtc` populated
- `BookingRoomLines` contains selected room type/rate plan
- `BookingDailyRates` excludes checkout date
- `BookingGuests` maps primary guest
- `GuestDocuments` contains ID proof metadata when required
- `BookingPayments` contains payment/deposit when collected
- `RoomInventories.BookedRooms` increments for stayed dates only
- `BookingRoomAssignments` or equivalent assignment table contains selected room with checked-in assignment status
- `Rooms.OccupancyStatus = Occupied`
- `Rooms.HousekeepingStatus` remains `Clean` or `Inspected`
- `BookingStatusHistories` and `RoomStatusHistory` contain audit rows

## Angular Verification

Run targeted frontend checks after implementation:

```powershell
cd frontend
npm test -- --watch=false
npm run build
```

UI expectations:

- The first screen is the actual compact booking form, not a landing page and not the seven-step New Reservation wizard.
- Summary panel updates hotel, room, guest, dates, nights, total, paid, and balance.
- Required validation appears before submit.
- Backend `409` room conflicts keep the user on the form and show a clear message.
- Successful Confirm & Check-in shows the success dialog and navigates to booking detail.

## Rollback and Operations

- Feature route can be hidden from Front Office navigation if backend deployment is rolled back.
- API should log correlation id, hotel id, actor id, action, selected room id, booking id when available, and safe error category.
- Do not log full document numbers or payment credentials.
- Monitor:
  - Walk-in confirm success/failure count
  - Room assignment conflicts
  - Payment validation failures
  - SQL rollback/error count
  - Booking number/receipt sequence failures
- If transaction fails, no manual cleanup should be required; integration tests must prove rollback.
