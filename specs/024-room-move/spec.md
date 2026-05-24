# Feature Specification: Room Move

**Feature Branch**: `024-room-move`  
**Created**: 2026-05-13  
**Status**: Draft  
**Input**: User description: "Develop Room Move module for checked-in guests. Room Move changes a guest from one physical room to another after check-in, validates the new room, updates old/new room statuses, updates assignment history, records move history and audit/status history, and keeps booking status CheckedIn. MVP should allow only same-room-type moves first; upgrade/downgrade pricing can be recorded for later folio integration."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Move Checked-in Guest to Same Room Type (Priority: P1)

Front desk staff open a checked-in booking or In-house Guests row, select Move Room, choose another vacant clean room of the same room type, enter a required reason, and confirm the move.

**Why this priority**: This is the core operational need when a guest is already occupying a room and must be moved because of room defects, complaints, or service decisions.

**Independent Test**: Seed a CheckedIn booking with a CheckedIn assignment for Deluxe room 101 and a vacant clean Deluxe room 205; post a room move and verify assignment, old room, new room, room status history, and move history all update atomically.

**Acceptance Criteria**:

1. **Given** booking BK-2026-000101 is CheckedIn in room 101, **When** staff moves the guest to vacant clean room 205 with reason "AC Problem", **Then** room 101 becomes Vacant/Dirty, room 205 becomes Occupied, the old assignment becomes Changed, a new CheckedIn assignment is created, and the booking remains CheckedIn.
2. **Given** the selected new room belongs to a different room type, **When** MVP same-room-type mode is active, **Then** the API rejects the move with a validation error and no data changes.
3. **Given** a stale booking row version is submitted, **When** staff confirms the move, **Then** the API returns conflict and no room, assignment, or history records are changed.

---

### User Story 2 - Find Eligible New Rooms (Priority: P1)

Staff open Room Move options for a checked-in booking and see current room details plus eligible replacement rooms filtered by room type, floor, status, and search.

**Why this priority**: Staff must not move a guest into an occupied, dirty, inactive, maintenance, out-of-order, or overlapping room.

**Independent Test**: Seed rooms across the same hotel with clean, inspected, dirty, occupied, maintenance, inactive, and overlapping assignment states; verify options mark only eligible rooms selectable with blocked reasons for the rest.

**Acceptance Criteria**:

1. **Given** a checked-in booking has a current assignment, **When** room move options load, **Then** the response includes booking number, guest, current room, room type, floor, rate plan, row version, allowed reasons, defaults, and available replacement rooms.
2. **Given** a room is dirty, occupied, inactive, unavailable, under maintenance, out of order, or overlapping with another active assignment, **When** options load, **Then** the room is either excluded or returned as ineligible with a blocked reason.
3. **Given** no current CheckedIn assignment exists, **When** room move options are requested, **Then** the API returns a validation or not-found response explaining that Room Move requires an active checked-in assignment.

---

### User Story 3 - Preserve Move, Assignment, and Room Status History (Priority: P1)

The system stores a complete RoomMoveHistories row and room status history entries for both the old and new room.

**Why this priority**: Room moves are operationally sensitive and must be traceable for guest service, housekeeping, maintenance, and audit review.

**Independent Test**: Execute a successful room move and verify `RoomMoveHistories`, `BookingRoomAssignments`, and `RoomStatusHistory` contain the expected old/new room, reason, actor, timestamps, and statuses.

**Acceptance Criteria**:

1. **Given** a successful move, **When** staff opens move history, **Then** the history shows old room, new room, reason, remarks, moved by, moved on, old/new status after move, and pricing placeholders.
2. **Given** the old room is marked dirty, **When** history is written, **Then** old room status history records Occupied to Vacant and Clean/Inspected to Dirty as applicable.
3. **Given** the new room is occupied, **When** history is written, **Then** new room status history records Vacant to Occupied with reason "Guest moved from room 101" or equivalent.

---

### User Story 4 - Expose Room Move from Front Office UI (Priority: P1)

Staff can access Room Move from Front Office navigation, In-house Guests, and checked-in booking detail. The action is visible only for CheckedIn bookings.

**Why this priority**: Room Move is a front-office workflow, not a setup screen. Staff need it where checked-in guests are already managed.

**Independent Test**: Render In-house Guests and booking detail for Confirmed, CheckedIn, Cancelled, NoShow, and CheckedOut bookings; verify Move Room is only available for CheckedIn and calls the Room Move form.

**Acceptance Criteria**:

1. **Given** a booking is CheckedIn, **When** In-house Guests renders, **Then** the row exposes Move Room.
2. **Given** a booking is Confirmed but not CheckedIn, **When** booking detail renders, **Then** the UI shows room assignment/change assignment actions, not Room Move.
3. **Given** a booking is Cancelled, NoShow, or CheckedOut, **When** actions render, **Then** Room Move is hidden or disabled according to the existing action convention.

---

### User Story 5 - Record Pricing Impact Without Posting Folio Entries (Priority: P2)

Staff can see and capture rate difference, charge amount, and refund amount fields, but MVP does not post folio charges or refunds.

**Why this priority**: Upgrade/downgrade impact must not be lost, but folio and extra-charge integration is a later module.

**Independent Test**: Submit optional pricing fields on a same-room-type move and verify they are stored on move history without modifying payments, folio, or booking totals.

**Acceptance Criteria**:

1. **Given** staff enters charge/refund fields, **When** the move succeeds, **Then** the amounts are stored in RoomMoveHistories and no BookingPayments, GuestFolios, BookingCharges, or booking totals are changed.
2. **Given** a future configuration enables cross-room-type moves, **When** the selected new room type differs, **Then** the API requires explicit pricing impact handling before confirming.

### Edge Cases

- Booking is Confirmed, Cancelled, NoShow, CheckedOut, Hold, Draft, or PendingPayment instead of CheckedIn.
- Current assignment status is legacy Active rather than CheckedIn after prior migrations.
- Booking has multiple checked-in room assignments and staff must choose which assignment to move.
- New room is the same physical room as the old room.
- New room belongs to another hotel.
- New room is occupied, dirty, inactive, unavailable, under maintenance, out of order, or has an overlapping active assignment.
- Old room status update fails after new assignment creation.
- Move reason is missing, invalid, or "Other" without remarks.
- Two staff attempt to move the same guest/assignment concurrently.
- Housekeeping notification or maintenance request integration is unavailable.
- Different room type upgrade/downgrade is requested before folio integration is ready.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST expose `GET /api/v1/bookings/{bookingId}/room-move-options`.
- **FR-002**: Room move options MUST require the booking to be CheckedIn and hotel-scoped to the authenticated staff member.
- **FR-003**: Room move options MUST include booking number, guest name, current assignment id, current room, current room type, current floor, current rate plan, booking row version, move reasons, default flags, pricing placeholders, and eligible new rooms.
- **FR-004**: New room options MUST validate same hotel, active operational status, available-for-booking flag, vacant occupancy, clean or inspected housekeeping, no maintenance/out-of-order state, and no overlapping active assignment.
- **FR-005**: System MUST expose `POST /api/v1/bookings/{bookingId}/room-move`.
- **FR-006**: Room move request MUST include current room assignment id, new room id, required move reason, optional remarks, mark-old-room-dirty flag, notify-housekeeping flag, create-maintenance-request flag, optional pricing impact fields, and booking row version.
- **FR-007**: Room move MUST allow only bookings whose `BookingStatus` is CheckedIn.
- **FR-008**: Room move MUST validate that the current assignment belongs to the booking and is active for the stay.
- **FR-009**: MVP room move MUST allow same-room-type moves only; cross-room-type upgrade/downgrade MUST be rejected or guarded behind a future explicit configuration.
- **FR-010**: Room move MUST validate the new room is not the old room.
- **FR-011**: Room move MUST update the old `BookingRoomAssignments` row to `Changed` with remarks indicating the new room.
- **FR-012**: Room move MUST create a new `BookingRoomAssignments` row with `AssignmentStatus = CheckedIn`, `AssignedFromDate` equal to the move date, and `AssignedToDate` equal to the booking checkout date.
- **FR-013**: Room move MUST keep `Bookings.BookingStatus` as CheckedIn.
- **FR-014**: Room move MUST update the old room occupancy to Vacant and housekeeping to Dirty when `markOldRoomDirty = true`.
- **FR-015**: Room move MUST update the new room occupancy to Occupied without changing its clean/inspected housekeeping status.
- **FR-016**: Room move MUST insert one `RoomMoveHistories` row with old/new assignment, room, room type, reason, remarks, actor, status-after-move, and pricing fields.
- **FR-017**: Room move MUST insert `RoomStatusHistory` entries for old room and new room.
- **FR-018**: Room move MUST add booking/audit history using the existing history/audit pattern without changing booking status.
- **FR-019**: Room move MUST run in one database transaction and roll back all updates if any validation or write fails.
- **FR-020**: System MUST expose `GET /api/v1/bookings/{bookingId}/room-move-history`.
- **FR-021**: Room move history response MUST include old room, new room, reason, remarks, moved on, moved by, status-after-move, and pricing impact fields.
- **FR-022**: In-house Guests response MUST set `canRoomMove = true` for eligible CheckedIn stays.
- **FR-023**: Front Office navigation MUST include Room Move below Room Assignment.
- **FR-024**: Booking View Room Assignment tab MUST show current room, assignment history, room move history, and a Move Room action only when booking status is CheckedIn.
- **FR-025**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, validation, conflict, and error responses.
- **FR-026**: Backend MUST own all room move validation and transaction rules; Angular may show hints only.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST add database migration/script support for `RoomMoveHistories` and any missing indexes on `BookingRoomAssignments`, `Rooms`, and `RoomStatusHistory`.
- **OR-002**: Feature MUST reuse existing `BookingRoomAssignments` and `RoomStatusHistory` instead of creating duplicate assignment or room status tables.
- **OR-003**: Feature MUST emit structured logs with booking id, hotel id, old room id, new room id, actor id, move reason, correlation id, and result.
- **OR-004**: Feature MUST document monitoring for room-move validation failures, stale row-version conflicts, transaction rollbacks, dirty-room updates, and room move latency.
- **OR-005**: Feature MUST document rollback strategy for Angular route/menu changes, API endpoints, and additive schema changes.

### Key Entities *(include if feature involves data)*

- **RoomMoveOptions**: Projection used by the UI to render current room, eligible new rooms, reasons, defaults, and pricing placeholders.
- **RoomMoveCommand**: Backend command that validates and performs one room move transaction.
- **RoomMoveHistory**: New persistent audit table for old/new room assignment, reason, actor, statuses, and pricing impact.
- **BookingRoomAssignment**: Existing physical room assignment table; old row becomes Changed and new row becomes CheckedIn.
- **RoomStatusHistory**: Existing room status audit table recording old room vacancy/dirty transition and new room occupancy transition.
- **InHouseGuest**: Existing checked-in guest projection, extended to enable Move Room.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Staff can move a checked-in guest from one same-type room to another in under 60 seconds using the UI.
- **SC-002**: Integration tests prove a successful move updates old assignment, new assignment, old room, new room, room move history, and room status history atomically.
- **SC-003**: Integration tests prove occupied, dirty, inactive, maintenance, out-of-order, other-hotel, same-room, overlapping, missing-reason, non-CheckedIn, and stale-row-version moves are rejected with no partial writes.
- **SC-004**: In-house Guests and Booking View expose Move Room only for CheckedIn bookings.
- **SC-005**: Room Move history is retrievable for a booking and shows old/new room, reason, actor, timestamps, statuses, and optional pricing impact.
- **SC-006**: OpenAPI documents all Room Move endpoints, permissions, schemas, validation errors, and conflict responses.
- **SC-007**: Angular service, route, form validation, action visibility, error, and success-state tests cover the Room Move workflow.

## Assumptions

- Existing Room Assignment + Check-in work has created or will create `BookingRoomAssignments`, `CheckInRecords`, In-house Guests, and `RoomStatusHistory`.
- `BookingRoomAssignments` is the authoritative physical-room assignment table for MVP.
- `RoomStatusHistory` is the authoritative room status audit table; the plural `RoomStatusHistories` requirement maps to the current table name.
- Room status values follow current conventions: OccupancyStatus `Vacant`/`Occupied`, HousekeepingStatus `Clean`/`Inspected`/`Dirty`, MaintenanceStatus `None` or maintenance/out-of-order values, OperationalStatus `Active`.
- Hotel-local operational dates drive assignment dates; mutation/audit timestamps are UTC.
- MVP allows same-room-type moves only. Upgrade/downgrade pricing is recorded as history data but not posted to folio, charges, refunds, payments, taxes, or booking totals.
- Housekeeping notification and maintenance request creation can be emitted as flags/audit in MVP if those modules are not ready.
