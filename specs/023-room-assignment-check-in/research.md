# Research: Room Assignment + Check-in

## Decision: Reuse `BookingRoomAssignments` For Physical Room Assignment

**Rationale**: The repository already has `BookingRoomAssignments` with booking, booking room line, hotel, room, guest, date, status, actor, release, remarks, and RowVersion fields. Creating a second `RoomAssignments` table would split operational truth and complicate existing CheckInRepository logic. The plan treats `BookingRoomAssignments` as the implementation table for the Room Assignments concept and hardens its required columns, constraints, indexes, and status semantics.

**Alternatives considered**: Adding a new `RoomAssignments` table was rejected for MVP because it duplicates the existing table. A future migration can rename or create a compatibility view if product naming must change.

## Decision: Move Assignment Status From Legacy `Active` To Operational States

**Rationale**: Current code uses `Active` while the requirement uses `Assigned`, `CheckedIn`, `Released`, `Changed`, `CheckedOut`, and `Cancelled`. For MVP, new writes should use `Assigned` before check-in and `CheckedIn` after check-in, while reads should treat existing `Active` rows as active assignments during migration.

**Alternatives considered**: Keeping `Active` forever was rejected because it is less expressive for check-in and checkout workflows. A hard one-time migration with no compatibility was rejected because existing seed/test data may still rely on `Active`.

## Decision: Add `CheckInRecords`

**Rationale**: The existing check-in flow updates booking and room state but does not have a dedicated check-in audit record for actual check-in time, checked-in-by, identity verification, payment verification, balance override, vehicle number, signature URL, remarks, and record status. A dedicated table satisfies audit and operations needs without overloading booking status history.

**Alternatives considered**: Storing all check-in metadata only in `Bookings` was rejected because one booking row cannot capture full audit detail, balance override reason, or future cancellation of a check-in record.

## Decision: Reuse Existing `RoomStatusHistory`

**Rationale**: The database already contains `RoomStatusHistory` with previous/new occupancy, housekeeping, maintenance, operational, availability, effective dates, reason, override, actor, created timestamp, and correlation id fields. The requested `RoomStatusHistories` table maps to this existing audit table for MVP; implementation should add missing source transaction columns only if needed.

**Alternatives considered**: Adding a plural `RoomStatusHistories` table was rejected because it would fragment room audit history.

## Decision: Add Readiness API Before Check-in Mutation

**Rationale**: Check-in readiness lets Angular show a clear checklist while keeping authoritative validation in the backend. The same service rules can be reused by the final `POST /check-in` transaction so UI hints do not drift from enforcement.

**Alternatives considered**: Encoding all readiness logic only in Angular was rejected by the constitution. Validating only after Submit was rejected because front desk staff need actionable warnings before they block the guest.

## Decision: Require All Rooms Assigned For MVP Check-in

**Rationale**: Multi-room partial check-in requires per-guest/per-room occupancy state, split registration cards, and later checkout semantics. Requiring all booked room count to be assigned before check-in is simpler, auditable, and matches the requested MVP.

**Alternatives considered**: Partial check-in was rejected for the first version and can be added later with `BookingGuestCheckIns` or equivalent.

## Decision: Payment Collection Remains Separate But Integrated

**Rationale**: The Payment Collection module owns payment mutation. This module reads payment summary/readiness and links Collect Payment actions to the existing payment flow. Check-in with balance requires explicit permission and records `BalanceAllowed` metadata in `CheckInRecords`.

**Alternatives considered**: Re-implementing payment collection inside check-in was rejected because it duplicates payment validation, receipt sequence, and ledger behavior.

## Decision: Registration Card Is A Projection

**Rationale**: Registration cards are printable operational documents and do not create tax invoices, checkout, folio, or ledger entries. A read-only projection from booking, hotel, guest, document, assignment, check-in, and payment summary data is sufficient for MVP.

**Alternatives considered**: Persisting generated registration-card documents was rejected until digital signatures, retention policies, and document storage rules are specified.

## Decision: Use Hotel-local Dates And UTC Mutation Timestamps

**Rationale**: Arrival and in-house filters are operational hotel-local date concepts, while audit/mutation timestamps must be UTC for consistent server-side ordering and logs.

**Alternatives considered**: Using UTC dates for arrival filtering was rejected because it can move local arrivals across date boundaries.
