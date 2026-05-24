# Research: Room Move

## Decision: Reuse BookingRoomAssignments for Room Move assignment changes

**Rationale**: The existing check-in work already treats `BookingRoomAssignments` as the physical room assignment table and supports statuses including `CheckedIn`, `Changed`, `Released`, `CheckedOut`, and `Cancelled`. Room Move can mark the current assignment `Changed` and insert a new `CheckedIn` assignment without introducing a duplicate `RoomAssignments` table.

**Alternatives considered**:

- Create a separate `RoomAssignments` table: rejected because it duplicates the existing operational assignment table.
- Update only `BookingRoomLines.RoomId`: rejected because it loses assignment history and does not match the current check-in transaction model.

## Decision: Add RoomMoveHistories

**Rationale**: Assignment status and room status history explain parts of the move, but operations need a single business event showing old room, new room, reason, remarks, actor, timestamps, statuses after move, and pricing impact. A dedicated additive table is the cleanest audit record.

**Alternatives considered**:

- Store move details only in assignment remarks: rejected because remarks are unstructured and hard to report.
- Use only booking status history: rejected because booking status remains CheckedIn and old/new room detail would be awkward.

## Decision: MVP supports same-room-type moves only

**Rationale**: Same-room-type moves solve the most common operational cases such as AC, plumbing, noise, cleaning, or wrong room assignment. Cross-room-type upgrades/downgrades have inventory, pricing, folio, refund, tax, and approval implications that should wait until guest folio and extra charge modules are ready.

**Alternatives considered**:

- Fully implement upgrade/downgrade now: rejected because it risks financial side effects before folio integration exists.
- Block all pricing fields: rejected because staff should be able to record intended charge/refund impact for audit.

## Decision: Use existing RoomStatusHistory for old/new room transitions

**Rationale**: The check-in module already writes `RoomStatusHistory` when room status changes. Room Move should record old room Occupied to Vacant and Clean/Inspected to Dirty, plus new room Vacant to Occupied, using the same table and logging conventions.

**Alternatives considered**:

- Create `RoomStatusHistories`: rejected because the current schema table is singular `RoomStatusHistory`.
- Only update `Rooms` without history: rejected by auditability and operations requirements.

## Decision: Room Move stays under CheckIn/Front Office application boundary

**Rationale**: The workflow starts from In-house Guests and checked-in booking detail, reuses check-in room availability rules, and updates room assignments/status. Extending `CheckInService` or adding a focused `RoomMoveService` beside it preserves the current modular front-office structure.

**Alternatives considered**:

- Add Room Move to generic room setup: rejected because this is a guest stay operation, not a master-data operation.
- Add it to payment/folio: rejected because MVP does not post financial transactions.

## Decision: Validate availability in the same transaction as the move

**Rationale**: A room can become occupied, dirty, or assigned between options load and confirmation. The POST must re-lock booking, current assignment, old room, and new room under a serializable transaction and re-check state before writing.

**Alternatives considered**:

- Trust the options result: rejected because concurrent front-office actions can change room state.
- Use only optimistic UI checks: rejected because business rules must be backend-owned.

## Decision: Keep booking status CheckedIn and write audit/history only

**Rationale**: Room Move changes physical room occupancy, not the booking lifecycle state. The booking remains in-house. Any booking-level event should be audit/status history with `SourceAction = RoomMove` rather than a status transition.

**Alternatives considered**:

- Change booking status to RoomMoved: rejected because it complicates lifecycle filters and in-house logic.
- Re-run check-in: rejected because it would duplicate `CheckInRecords`.

