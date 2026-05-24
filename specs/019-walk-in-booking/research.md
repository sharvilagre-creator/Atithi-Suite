# Research: Walk-in Booking Front-Desk Screen

## Decision: Treat walk-in as a use-case/UI variant over shared booking persistence

**Rationale**: The user explicitly requires "Walk-in Booking = quick creation screen" and "Saved data = same booking tables." Existing reservation DTOs already include `BookingType = WalkIn`, `BookingAction = ConfirmAndCheckIn`, payment fields, guest documents, and `AssignedRoomId`. Keeping one booking model preserves reporting, booking detail, payments, guest history, and future mobile compatibility.

**Alternatives considered**:

- Separate `WalkInBookings` table: rejected because it would duplicate booking lifecycle and split reporting/detail pages.
- Reusing only the full New Reservation wizard: rejected because reception flow needs immediate room number, ID proof, payment, and check-in speed.

## Decision: Add a compact endpoint boundary, preferably `POST /api/v1/bookings/walk-in`

**Rationale**: The backend can still reuse `NewReservationService`, `sp_CreateBooking`, and check-in assignment logic internally, but the API contract should match the compact front-desk form. A dedicated boundary avoids forcing Angular to construct wizard-specific fields that do not matter for a true walk-in.

**Alternatives considered**:

- Only `POST /api/v1/bookings` with `bookingType = WalkIn`: viable internally, but less clear for OpenAPI and front-office clients.
- `POST /api/v1/walk-in-bookings/confirm`: clear but creates a module naming pattern that may imply separate persistence.

## Decision: Backend owns physical room assignability

**Rationale**: A room can appear in Angular as selectable and become occupied/dirty before submit. Final confirm must lock and validate the room row and inventory rows. Assignable means active operational status, vacant occupancy, clean or inspected housekeeping, no maintenance, and `IsAvailableForBooking = true`.

**Alternatives considered**:

- Client-side filtering only: rejected because it is bypassable and stale under concurrent reception operations.
- Inventory-only validation: rejected because walk-in needs an actual room number and physical room state.

## Decision: Reuse or upgrade existing `BookingRoomAssignments`

**Rationale**: The current codebase already has check-in assignment services and a `BookingRoomAssignments` table. The user asked for a `RoomAssignments` concept with statuses including `CheckedIn`. Rather than introducing a parallel table, the plan should extend the existing assignment table if needed: add from/to dates, guest id, remarks/audit fields, rowversion, and richer status values.

**Alternatives considered**:

- New `RoomAssignments` table: useful if existing table is incompatible, but risky because current check-in flows already read `BookingRoomAssignments`.
- Only `Bookings.AssignedRoomId`: rejected because it cannot model assignment lifecycle, room changes, multiple rooms, or assignment history.

## Decision: Keep housekeeping status unchanged on check-in

**Rationale**: Existing allowed housekeeping values are `Clean`, `Dirty`, `InCleaning`, `Inspected`, and `Blocked`; `Occupied` is an occupancy status, not a housekeeping status. Confirm & Check-in should set `Rooms.OccupancyStatus = Occupied` and preserve `Clean`/`Inspected`, then checkout sets occupancy to `Vacant` and housekeeping to `Dirty`.

**Alternatives considered**:

- Set housekeeping to `Occupied`: rejected unless the housekeeping enum is intentionally expanded, because it would violate current constraints.

## Decision: Price is always backend-calculated

**Rationale**: The constitution requires backend-owned pricing. The walk-in screen can show a summary, but final room charges, extra bed charges, tax, discount, grand total, paid amount, and balance must come from quote/confirm responses.

**Alternatives considered**:

- Angular local total calculation: rejected because it drifts from rate calendar/tax/billing settings and is bypassable.

## Decision: Confirm & Check-in is one database transaction

**Rationale**: Walk-in completion touches sequence generation, booking header, daily rates, guest/document records, payment/receipt, inventory, assignment, room occupancy, booking status history, and room status history. Partial persistence would be operationally dangerous at reception.

**Alternatives considered**:

- Create booking first, then assign/check-in in a second API call: acceptable for non-walk-in flows, but rejected as the primary walk-in action because failure between calls creates stranded bookings or rooms.
