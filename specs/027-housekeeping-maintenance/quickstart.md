# Quickstart: Housekeeping + Maintenance Module

## Setup

1. Apply the SQL migration/idempotent DDL that adds:
   - `dbo.HousekeepingTasks`
   - `dbo.MaintenanceRequests`
   - `dbo.RoomMaintenanceBlocks`
   - compatibility columns/indexes for `dbo.RoomStatusHistory` if missing
   - `IX_Rooms_HousekeepingBoard`
   - task/request/block indexes from the data model

2. Confirm existing room and inventory tables have:
   - `dbo.Rooms.RoomId`
   - `OccupancyStatus`, `HousekeepingStatus`, `MaintenanceStatus`, `OperationalStatus`
   - `IsAvailableForBooking`
   - `dbo.RoomInventories.BlockedRooms`
   - `CK_RoomInventories_Counts`

3. Register the new repositories/services in dependency injection and add authorization policies for the permissions in the contract.

## Backend Validation Flow

Run focused tests as implementation lands:

```powershell
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter "Housekeeping"
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter "Maintenance"
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter "RoomBlock"
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter "Checkout"
```

Minimum backend checks:

- Checkout creates one `CheckoutCleaning` task per checked-out room.
- Dirty and in-cleaning rooms are rejected by room assignment/check-in.
- Start, complete, inspect, and fail inspection update room status and history.
- Maintenance start/completion updates maintenance and housekeeping statuses correctly.
- Room block create/release updates `BlockedRooms` for `FromDate <= date < ToDate`.
- Inventory constraints prevent negative availability and over-capacity blocks.

## Frontend Validation Flow

Run Angular checks after screens/services/navigation are added:

```powershell
cd frontend
npm test -- --watch=false
npm run build
```

Minimum UI checks:

- Admin operation menu label is `Housekeeping & Maintenance`.
- Menu entries are exactly Housekeeping Dashboard, Room Cleaning Tasks, Room Status Board, Maintenance Requests, Out of Service, and Room Status History.
- Dashboard filters update summary cards and grid rows.
- Cleaning task actions show only valid transitions.
- Maintenance request form supports optional room block fields.
- Out of Service screen uses exclusive `ToDate` helper text/validation without putting business rules only in Angular.

## Manual Smoke Test

1. Check out a checked-in booking.
2. Verify the booking is `CheckedOut`, the room is `Vacant + Dirty`, and a pending checkout cleaning task exists.
3. Start the cleaning task and verify room housekeeping becomes `InCleaning`.
4. Complete cleaning and verify room housekeeping becomes `Clean` and task becomes `InspectionPending`.
5. Inspect the room and verify room housekeeping becomes `Inspected`.
6. Request assignment/check-in options and verify only `Vacant + Clean/Inspected + None + Active + available` rooms appear.
7. Create a high-priority maintenance request with `createRoomBlock = true`.
8. Verify the room is blocked, inventory `BlockedRooms` increased only for the included dates, and the room cannot be assigned.
9. Complete/release the block and verify inventory is reversed, room maintenance is `None`, housekeeping is `Dirty`, and a cleaning task is created.
10. Open room status history and verify each status-changing action has an entry.

## Rollback Notes

- Before production data exists, rollback can drop new housekeeping, maintenance, and room block tables plus new indexes/nullable history columns.
- After production data exists, rollback should disable routes/features and leave data in place; runtime transactions already roll back partial checkout, cleaning, maintenance, and block operations on failure.
