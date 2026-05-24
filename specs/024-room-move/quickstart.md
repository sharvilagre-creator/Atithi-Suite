# Quickstart: Room Move

## Prerequisites

- Room Assignment + Check-in schema and APIs are available.
- `BookingRoomAssignments` contains at least one active checked-in assignment.
- `Rooms` has operational status columns and room status history support.
- Staff user has hotel scope plus `room.move.view`, `room.move.create`, and `room.move.history.view`.

## Seed Scenario

Create or reuse:

- Booking `BK-2026-000101`
- Booking status `CheckedIn`
- Guest `Raj Patel`
- Current room `101`, Deluxe, assignment status `CheckedIn`
- Replacement room `205`, Deluxe, `OccupancyStatus = Vacant`, `HousekeepingStatus = Clean`, `MaintenanceStatus = None`, `OperationalStatus = Active`

## API Smoke Test

1. Load move options:

```http
GET /api/v1/bookings/{bookingId}/room-move-options
Authorization: Bearer {token}
```

Expected:

- Current room shows 101.
- Available rooms include 205 as eligible.
- Same-room-type-only default is true.
- Move reasons include AC Problem.

2. Confirm move:

```http
POST /api/v1/bookings/{bookingId}/room-move
Authorization: Bearer {token}
Content-Type: application/json

{
  "currentRoomAssignmentId": "{assignmentId}",
  "newRoomId": "{room205Id}",
  "moveReason": "AC Problem",
  "moveRemarks": "Guest shifted due to AC cooling issue",
  "markOldRoomDirty": true,
  "notifyHousekeeping": true,
  "createMaintenanceRequest": true,
  "rateDifferenceAmount": 0,
  "chargeAmount": 0,
  "refundAmount": 0,
  "bookingRowVersion": "{rowVersion}"
}
```

Expected:

- Response says room moved successfully.
- Booking remains CheckedIn.
- Old assignment is Changed.
- New assignment is CheckedIn.
- Room 101 is Vacant/Dirty.
- Room 205 is Occupied.

3. Load history:

```http
GET /api/v1/bookings/{bookingId}/room-move-history
Authorization: Bearer {token}
```

Expected:

- One row shows 101 to 205 with reason AC Problem.

## UI Smoke Test

1. Open `admin/front-office/in-house-guests`.
2. Confirm checked-in rows expose Move Room.
3. Open Move Room for `BK-2026-000101`.
4. Select room 205.
5. Choose AC Problem and enter remarks.
6. Keep Mark old room as Dirty and Notify Housekeeping checked.
7. Confirm move.
8. Verify the In-house Guests row now shows room 205.
9. Open booking detail and verify Room Move history shows the move.

## Validation Checks

- Try moving a Confirmed booking: expect validation failure.
- Try selecting the current room as the new room: expect validation failure.
- Try selecting a dirty or occupied new room: expect conflict/validation failure.
- Try a room from another hotel: expect not found or forbidden.
- Try a different room type during MVP: expect validation failure.
- Repeat the POST with the old row version: expect conflict and no second move.

## Verification Commands

Use targeted tests once implemented:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter RoomMove
cd frontend
npm test -- --watch=false --include "**/*room-move*.spec.ts"
```

Latest local verification:

- 2026-05-13: `dotnet build atithi-suite.slnx --no-restore` passed.
- 2026-05-13: `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-build --filter RoomMove` passed with 4 tests.
- 2026-05-13: `npm run build` compiled TypeScript successfully but failed on an existing Angular CSS budget error in `frontend/src/app/features/new-reservation/new-reservation-page.component.ts` at 8.20 kB versus the 8.00 kB limit.

Run broader checks before merge:

```powershell
dotnet test atithi-suite.slnx
cd frontend
npm test -- --watch=false
npm run build
```

## Rollback Notes

- API and frontend route changes can be hidden by removing the Room Move menu/action.
- `RoomMoveHistories` is additive and can remain unused if the feature is disabled.
- Room move POST should be disabled before rolling back backend logic because partially removing transaction code while the UI remains active can create operational confusion.
