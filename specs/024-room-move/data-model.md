# Data Model: Room Move

## RoomMoveHistory

Persistent record of a completed room move event.

| Field | Type | Required | Notes |
|-------|------|----------|-------|
| Id | uniqueidentifier | Yes | Primary key, `NEWSEQUENTIALID()` preferred |
| BookingId | uniqueidentifier | Yes | Booking that remains CheckedIn |
| HotelId | uniqueidentifier | Yes | Hotel scope for authorization and reporting |
| GuestId | uniqueidentifier | No | Primary or assigned guest moved, when known |
| OldRoomAssignmentId | uniqueidentifier | Yes | Previous `BookingRoomAssignments.Id` |
| NewRoomAssignmentId | uniqueidentifier | Yes | New `BookingRoomAssignments.Id` |
| OldRoomId | uniqueidentifier | Yes | Physical room moved from |
| NewRoomId | uniqueidentifier | Yes | Physical room moved to |
| OldRoomTypeId | uniqueidentifier | Yes | Old room type |
| NewRoomTypeId | uniqueidentifier | Yes | New room type |
| MoveReason | nvarchar(100) | Yes | Enum/master value such as `AC Problem` |
| MoveRemarks | nvarchar(1000) | No | Staff-entered note |
| MovedOnUtc | datetime2(7) | Yes | UTC move timestamp |
| MovedBy | uniqueidentifier | Yes | Acting staff user id |
| OldRoomStatusAfterMove | nvarchar(100) | Yes | Example: `Vacant/Dirty` |
| NewRoomStatusAfterMove | nvarchar(100) | Yes | Example: `Occupied/Clean` |
| RateDifferenceAmount | decimal(18,2) | No | Stored only; no folio posting in MVP |
| ChargeAmount | decimal(18,2) | No | Stored only; no payment mutation in MVP |
| RefundAmount | decimal(18,2) | No | Stored only; no refund mutation in MVP |
| NotifyHousekeeping | bit | Yes | Defaults true |
| MarkOldRoomDirty | bit | Yes | Defaults true |
| CreateMaintenanceRequest | bit | Yes | Defaults false |
| CreatedBy | uniqueidentifier | No | Audit actor |
| CreatedOnUtc | datetime2(7) | Yes | UTC creation time |
| RowVersion | rowversion | Yes | Concurrency token |

### Indexes

- `IX_RoomMoveHistories_Booking_MovedOn` on `(BookingId, MovedOnUtc DESC)`
- `IX_RoomMoveHistories_Hotel_MovedOn` on `(HotelId, MovedOnUtc DESC)`
- `IX_RoomMoveHistories_OldRoom` on `(OldRoomId, MovedOnUtc DESC)`
- `IX_RoomMoveHistories_NewRoom` on `(NewRoomId, MovedOnUtc DESC)`

## RoomMoveReason

MVP can use an enum/list returned by the API. A master table can be added later if managers need property-specific reasons.

Allowed MVP values:

- Guest Request
- Room Upgrade
- Room Downgrade
- AC Problem
- Plumbing Issue
- Electrical Issue
- Noise Complaint
- Cleaning Issue
- Wrong Room Assigned
- Maintenance Required
- VIP Upgrade
- Manager Decision
- Other

Validation:

- Reason is required.
- `Other` should require non-empty remarks.
- Cross-room-type reasons such as Room Upgrade, Room Downgrade, and VIP Upgrade are recordable only when cross-room-type move support is enabled in a later feature.

## BookingRoomAssignment

Existing table reused for physical room assignment.

### State Transitions

Current checked-in assignment:

```text
CheckedIn or legacy Active
    -> Changed
```

New assignment:

```text
created as CheckedIn
```

Rules:

- Old assignment keeps its original dates but gets `AssignmentStatus = Changed`, `ReleasedOnUtc` or `ModifiedOnUtc`, `ModifiedBy`, and remarks such as `Moved to Room 205`.
- New assignment uses the same `BookingId`, `BookingRoomLineId`, `HotelId`, `GuestId`, and new `RoomId`.
- New assignment `AssignedFromDate` is the hotel-local move date; `AssignedToDate` is booking checkout date.
- If datetime-level assignment fields are later added, set from/to datetimes from actual move time and checkout time.

## Rooms

Existing table updated for old and new room status.

Old room after move:

- `OccupancyStatus = Vacant`
- `HousekeepingStatus = Dirty` when requested
- `MaintenanceStatus` remains unchanged unless maintenance request/out-of-order module explicitly changes it later

New room after move:

- `OccupancyStatus = Occupied`
- `HousekeepingStatus` remains Clean or Inspected
- `MaintenanceStatus = None`
- `OperationalStatus = Active`

## RoomStatusHistory

Existing table records old and new room status changes.

Old room history:

- Previous occupancy: Occupied
- New occupancy: Vacant
- Previous housekeeping: previous value
- New housekeeping: Dirty when `markOldRoomDirty = true`
- Reason: `Room moved to {newRoomNumber}: {moveReason}`

New room history:

- Previous occupancy: Vacant
- New occupancy: Occupied
- Housekeeping unchanged
- Reason: `Guest moved from {oldRoomNumber}: {moveReason}`

## BookingStatusHistories / Audit

Booking status remains CheckedIn. Insert history/audit using current pattern with:

- `SourceAction = RoomMove`
- Old status and new status both CheckedIn, or a non-status audit entry if the implementation has a better audit table
- Reason and remarks from the room move command

