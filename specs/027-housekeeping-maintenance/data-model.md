# Data Model: Housekeeping + Maintenance Module

## Existing Room Status Model

`Rooms` already stores separate status dimensions and must continue to do so.

- `RoomId` (uniqueidentifier): primary room key used by this repository.
- `HotelId`, `RoomTypeId`, `BuildingId`, `FloorId`.
- `RoomNumber`, `RoomName`, display fields.
- `OccupancyStatus`: `Vacant`, `Occupied`, `Reserved`, `DueIn`, `DueOut`, `CheckedOut`.
- `HousekeepingStatus`: `Clean`, `Dirty`, `InCleaning`, `Inspected`, `Blocked`.
- `MaintenanceStatus`: `None`, `UnderMaintenance`, `OutOfService`, `OutOfOrder`.
- `OperationalStatus`: `Active`, `Inactive`.
- `IsAvailableForBooking` (bit).
- Audit fields and row version where present.

Assignment rule:

```sql
OperationalStatus = 'Active'
AND OccupancyStatus = 'Vacant'
AND HousekeepingStatus IN ('Clean', 'Inspected')
AND MaintenanceStatus = 'None'
AND IsAvailableForBooking = 1
```

The backend must enforce this in room assignment, check-in, walk-in booking, and any direct assignment mutation.

## HousekeepingTasks

Cleaning and inspection work for one physical room.

| Field | Type | Notes |
|-------|------|-------|
| `Id` | uniqueidentifier | Primary key, `NEWSEQUENTIALID()` |
| `HotelId` | uniqueidentifier | FK `Hotels(HotelId)` |
| `RoomId` | uniqueidentifier | FK `Rooms(RoomId)` |
| `BookingId` | uniqueidentifier null | FK `Bookings(BookingId)` for checkout/stayover tasks |
| `CheckOutRecordId` | uniqueidentifier null | FK `CheckOutRecords(Id)` |
| `TaskNumber` | nvarchar(50) | Unique per hotel |
| `TaskType` | nvarchar(30) | `CheckoutCleaning`, `StayoverCleaning`, `DeepCleaning`, `Inspection`, `ReCleaning`, `ManualCleaning` |
| `Priority` | nvarchar(20) | `Low`, `Normal`, `High`, `Urgent`; default `Normal` |
| `TaskStatus` | nvarchar(30) | `Pending`, `Assigned`, `InProgress`, `Completed`, `InspectionPending`, `Inspected`, `FailedInspection`, `Cancelled`; default `Pending` |
| `AssignedTo` | uniqueidentifier null | FK `Users(UserId)` |
| `AssignedBy` | uniqueidentifier null | FK `Users(UserId)` |
| `AssignedOnUtc` | datetime2 null | Set on assignment |
| `ScheduledDate` | date null | Work date |
| `StartedOnUtc` | datetime2 null | Set on start |
| `CompletedOnUtc` | datetime2 null | Set on complete |
| `InspectedBy` | uniqueidentifier null | FK `Users(UserId)` |
| `InspectedOnUtc` | datetime2 null | Set on pass/fail inspection |
| `FailureReason` | nvarchar(500) null | Required for failed inspection |
| `Remarks` | nvarchar(1000) null | Staff notes |
| `CreatedBy`, `CreatedOnUtc`, `ModifiedBy`, `ModifiedOnUtc`, `RowVersion` | audit/concurrency | Standard audit fields |

Indexes:

- `UX_HousekeepingTasks_Hotel_TaskNumber (HotelId, TaskNumber)`.
- `IX_HousekeepingTasks_Hotel_Status (HotelId, TaskStatus, ScheduledDate)`.
- `IX_HousekeepingTasks_Room (RoomId, TaskStatus)`.
- `IX_HousekeepingTasks_AssignedTo (AssignedTo, TaskStatus, ScheduledDate)`.

State transitions:

- `Pending -> Assigned`
- `Pending|Assigned -> InProgress`
- `InProgress -> InspectionPending`
- `InspectionPending -> Inspected`
- `InspectionPending -> FailedInspection`
- non-closed statuses -> `Cancelled` when permitted

Room effects:

- Start cleaning: room housekeeping `Dirty|Clean|Inspected -> InCleaning`.
- Complete cleaning: room housekeeping `InCleaning -> Clean`.
- Inspect pass: room housekeeping `Clean -> Inspected`.
- Inspect fail: room housekeeping `Clean -> Dirty` and optional `ReCleaning` task.

## MaintenanceRequests

Repair or maintenance issue for a physical room.

| Field | Type | Notes |
|-------|------|-------|
| `Id` | uniqueidentifier | Primary key |
| `HotelId` | uniqueidentifier | FK `Hotels(HotelId)` |
| `RoomId` | uniqueidentifier | FK `Rooms(RoomId)` |
| `RequestNumber` | nvarchar(50) | Unique per hotel |
| `IssueType` | nvarchar(50) | Examples: AC, TV, Plumbing, Electrical, DoorLock, WiFi, Furniture, Leakage, PestControl, Renovation |
| `Priority` | nvarchar(20) | `Low`, `Normal`, `High`, `Urgent` |
| `Description` | nvarchar(1000) | Required |
| `ReportedBy`, `ReportedOnUtc` | actor/time | Reporter |
| `AssignedTo`, `AssignedBy`, `AssignedOnUtc` | actor/time | Technician assignment |
| `StartedOnUtc`, `CompletedOnUtc`, `ExpectedCompletionOnUtc` | datetime2 null | Lifecycle dates |
| `ResolutionRemarks` | nvarchar(1000) null | Completion/reopen notes |
| `RequestStatus` | nvarchar(30) | `Open`, `Assigned`, `InProgress`, `Completed`, `Cancelled`, `Reopened` |
| `CreatedBy`, `CreatedOnUtc`, `ModifiedBy`, `ModifiedOnUtc`, `RowVersion` | audit/concurrency | Standard audit fields |

Indexes:

- `UX_MaintenanceRequests_Hotel_RequestNumber (HotelId, RequestNumber)`.
- `IX_MaintenanceRequests_Hotel_Status (HotelId, RequestStatus, Priority)`.
- `IX_MaintenanceRequests_Room (RoomId, RequestStatus)`.
- `IX_MaintenanceRequests_AssignedTo (AssignedTo, RequestStatus)`.

State transitions:

- `Open -> Assigned -> InProgress -> Completed`
- `Open -> Cancelled`
- `Completed -> Reopened -> Assigned`

Room effects:

- Start work: room maintenance `None|OutOfService|OutOfOrder -> UnderMaintenance` unless a stronger active block remains.
- Complete work: room maintenance `UnderMaintenance -> None`, housekeeping becomes `Dirty`.

## RoomMaintenanceBlocks

Date-range operational block that removes a physical room from sale/assignment.

| Field | Type | Notes |
|-------|------|-------|
| `Id` | uniqueidentifier | Primary key |
| `HotelId` | uniqueidentifier | FK `Hotels(HotelId)` |
| `RoomId` | uniqueidentifier | FK `Rooms(RoomId)` |
| `MaintenanceRequestId` | uniqueidentifier null | FK `MaintenanceRequests(Id)` |
| `BlockType` | nvarchar(30) | `OutOfService`, `OutOfOrder`, `Maintenance`, `Renovation`, `DeepCleaning`, `OwnerBlocked` |
| `Reason` | nvarchar(250) | Required |
| `FromDate` | date | Inclusive |
| `ToDate` | date | Exclusive; must be greater than `FromDate` |
| `FromDateTime`, `ToDateTime` | datetime2 null | Optional precise window |
| `Description` | nvarchar(1000) null | Staff notes |
| `BlockStatus` | nvarchar(30) | `Active`, `Released`, `Cancelled`, `Expired` |
| `ReleasedOnUtc`, `ReleasedBy`, `ReleaseRemarks` | release audit | Release details |
| `CreatedBy`, `CreatedOnUtc`, `ModifiedBy`, `ModifiedOnUtc`, `RowVersion` | audit/concurrency | Standard audit fields |

Indexes:

- `IX_RoomMaintenanceBlocks_Hotel_Status (HotelId, BlockStatus, FromDate, ToDate)`.
- `IX_RoomMaintenanceBlocks_Room_Dates (RoomId, FromDate, ToDate, BlockStatus)`.
- `IX_RoomMaintenanceBlocks_MaintenanceRequest (MaintenanceRequestId)`.

Date rule:

- A block from 2026-05-10 to 2026-05-13 affects 2026-05-10, 2026-05-11, and 2026-05-12 only.

Inventory rule:

- On create, increment `RoomInventories.BlockedRooms` for each `InventoryDate >= FromDate AND InventoryDate < ToDate`.
- On release/cancel, decrement the same dates once.
- `BookedRooms + BlockedRooms <= TotalRooms`, `BlockedRooms >= 0`, and computed `AvailableRooms >= 0` must always hold.

## RoomStatusHistory

Existing singular history table that records status changes. MVP reuses it and may add nullable metadata columns if missing.

Existing fields used:

- `Id`, `RoomId`.
- `PreviousOccupancyStatus`, `NewOccupancyStatus`.
- `PreviousHousekeepingStatus`, `NewHousekeepingStatus`.
- `PreviousMaintenanceStatus`, `NewMaintenanceStatus`.
- `PreviousOperationalStatus`, `NewOperationalStatus`.
- `PreviousIsAvailableForBooking`, `NewIsAvailableForBooking`.
- `EffectiveFrom`, `EffectiveTo`, `Reason`, `OverrideAllowed`.
- `CreatedBy`, `CreatedOnUtc`, `CorrelationId`.

Compatibility extensions:

- `HotelId` nullable, derived from room for faster filtering.
- `StatusCategory` nullable: `Occupancy`, `Housekeeping`, `Maintenance`, `Operational`, `Availability`.
- `Remarks` nullable.
- `SourceTransactionType` nullable: `HousekeepingTask`, `MaintenanceRequest`, `RoomBlock`, `Checkout`, `CheckIn`, `RoomMove`.
- `SourceTransactionId` nullable.

## Dashboard and Board Read Models

`HousekeepingDashboardSummary`:

- `dirtyRooms`, `inCleaningRooms`, `cleanRooms`, `inspectedRooms`, `occupiedRooms`, `outOfServiceRooms`, `outOfOrderRooms`, `pendingCleaningTasks`.

`HousekeepingDashboardRoom`:

- `roomId`, `roomNumber`, `roomTypeId`, `roomTypeName`, `buildingId`, `buildingName`, `floorId`, `floorName`.
- `occupancyStatus`, `housekeepingStatus`, `maintenanceStatus`, `operationalStatus`.
- `assignedStaffId`, `assignedStaffName`, `currentTaskId`, `currentTaskStatus`, `lastUpdatedOnUtc`.
- action booleans for start, mark clean, inspect, fail inspection, maintenance request, block, history.

`RoomStatusBoardRow`:

- room identity/status fields.
- `currentGuest`, `currentBookingId`, `nextArrivalDate`, `nextArrivalGuest`.
- action booleans for manual status override and block/release.

## Validation Summary

- Hotel scope must match room, task, request, block, booking, and inventory records.
- Mutations that receive row versions must reject stale row versions with `409 Conflict`.
- Closed housekeeping tasks and completed/cancelled maintenance requests are read-only except explicit reopen/cancel paths.
- Housekeeping actions cannot mutate closed/checked-out booking records; they only mutate task, room, and status history.
- Maintenance completion and block release must make rooms dirty, not inspected.
- Active out-of-service/out-of-order blocks prevent availability, assignment, and check-in.
