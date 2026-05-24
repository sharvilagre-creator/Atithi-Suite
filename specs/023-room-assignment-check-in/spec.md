# Feature Specification: Room Assignment + Check-in

**Feature Branch**: `023-room-assignment-check-in`  
**Created**: 2026-05-13  
**Status**: Draft  
**Input**: User description: "After Payment Collection, build Room Assignment + Check-in. Add Arrivals, In-house Guests, revise existing Room Assignment and Check-in where required, connect confirmed bookings to physical rooms, verify guest/payment/ID readiness, mark bookings CheckedIn, mark rooms Occupied, audit the actor/time, and print registration cards. Room Move is later."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - View Arrivals Queue (Priority: P1)

Front desk staff open Front Office -> Arrivals, filter by hotel/date/status/payment/assignment/search, and see guests expected to arrive with payment, ID proof, room assignment, and action status.

**Why this priority**: Reception needs a single operational queue before assigning rooms or checking guests in.

**Independent Test**: Seed bookings for today, checked-in bookings, pending payment bookings, bookings from another hotel, and missing-ID bookings; call arrivals API and verify filtering, counts, paging, and action flags.

**Acceptance Criteria**:

1. **Given** a Confirmed booking due today, **When** staff opens Arrivals for that hotel and date, **Then** the row shows booking number, primary guest, mobile, stay dates, nights, room type, rooms, ETA, payment, balance, ID proof, assignment, booking status, and actions.
2. **Given** a booking is already CheckedIn, **When** the status filter includes CheckedIn, **Then** the row remains visible with View/In-house style actions and no duplicate check-in action.
3. **Given** a booking belongs to another hotel, **When** arrivals load, **Then** it is excluded even if dates and statuses match.
4. **Given** payment or ID proof is pending, **When** arrivals load, **Then** the row surfaces a warning and Collect Payment or Upload/Verify ID action.

---

### User Story 2 - Assign Physical Rooms (Priority: P1)

Front desk staff open Room Assignment from Arrivals, Booking View, or Check-in and assign actual vacant clean rooms that match booked room types.

**Why this priority**: A reservation at room-type level cannot become an operational stay until physical room numbers are assigned.

**Independent Test**: Seed a Confirmed booking for one and multiple room lines; assign eligible and ineligible rooms; verify overlap, room-type, room-count, status, and date-range validation.

**Acceptance Criteria**:

1. **Given** a Confirmed booking for one Deluxe room, **When** staff assigns vacant clean Deluxe room 101, **Then** the system records the assignment for the booking line and returns room 101 as assigned.
2. **Given** room 101 has an active overlapping assignment, **When** staff tries to assign it to another booking, **Then** the API rejects the request and no assignment changes.
3. **Given** a booking requires two rooms, **When** only one room is assigned, **Then** readiness marks room assignment incomplete and check-in remains blocked.
4. **Given** a room is Dirty, Occupied, inactive, unavailable, under maintenance, or out of order, **When** staff attempts assignment, **Then** the API rejects it.

---

### User Story 3 - Check-in Guest (Priority: P1)

Reception staff review check-in readiness, verify guest identity and payment state, optionally collect deposit/payment through the payment module, and confirm check-in.

**Why this priority**: This is the module's core transaction: booking becomes CheckedIn and assigned rooms become Occupied.

**Independent Test**: Seed Confirmed bookings with complete/incomplete assignment, ID, payment, room status, and RowVersion cases; confirm check-in and verify all updates commit or roll back together.

**Acceptance Criteria**:

1. **Given** a Confirmed booking has all required rooms assigned, ID verified, and payment rules satisfied, **When** staff confirms check-in, **Then** booking status becomes CheckedIn, rooms become Occupied, assignments become CheckedIn, check-in record is inserted, and status histories are written in one transaction.
2. **Given** a stale booking RowVersion, **When** staff confirms check-in, **Then** the API returns conflict and booking/room/assignment/check-in records are unchanged.
3. **Given** balance is pending, **When** staff lacks `booking.checkin.with-balance`, **Then** check-in is blocked with a balance-pending issue.
4. **Given** ID proof is required by hotel policy and not verified, **When** staff confirms check-in without override permission, **Then** check-in is blocked.

---

### User Story 4 - View In-house Guests (Priority: P1)

Staff open Front Office -> In-house Guests and see guests currently staying, with room, booking, payment, balance, stay, and action information.

**Why this priority**: After check-in, operations need a reliable current-stay list for payment collection, checkout preparation, and future room move/extend stay flows.

**Independent Test**: Seed checked-in and non-checked-in bookings across hotels, floors, room types, and dates; query in-house guests and verify only currently active hotel-scoped stays appear.

**Acceptance Criteria**:

1. **Given** a booking is CheckedIn and stay date includes the selected date, **When** staff opens In-house Guests, **Then** the row shows booking number, guest, mobile, room number, room type, check-in, checkout, nights, payment, balance, and allowed actions.
2. **Given** a booking is Confirmed but not CheckedIn, **When** In-house Guests loads, **Then** it is excluded.
3. **Given** checkout and room move modules are not available yet, **When** actions render, **Then** Checkout and Room Move are shown disabled or hidden according to the current UI convention.

---

### User Story 5 - Print Registration Card (Priority: P2)

After check-in, staff print a basic registration card with hotel, booking, guest, document, room, stay, payment, terms, and signature fields.

**Why this priority**: Many hotels require a guest registration card at physical check-in, but it can be a projection and does not block the check-in MVP.

**Independent Test**: Seed a checked-in booking with assigned room and primary guest document; call registration-card API and verify printable fields and authorization.

**Acceptance Criteria**:

1. **Given** a booking is CheckedIn, **When** staff opens registration card, **Then** the card includes hotel name/address, booking number, guest contact, document type/number, room, room type, actual check-in, checkout, occupants, payment summary, terms, and signature labels.
2. **Given** staff lacks `booking.registration-card.print`, **When** they request a card, **Then** the API returns forbidden.
3. **Given** a booking is not CheckedIn, **When** staff requests a registration card, **Then** the API returns a validation response unless the implementation explicitly supports pre-check-in preview.

### Edge Cases

- Guest arrives before the booking date or before standard check-in time.
- Guest arrives late after the check-in date but booking is still Confirmed and not NoShow.
- Booking has multiple room lines or multiple rooms in one line.
- Assigned room was clean during assignment but became Dirty, Occupied, or OutOfOrder before check-in.
- Existing assignment uses legacy `Active` status while new flow uses `Assigned` and `CheckedIn`.
- Same-day checkout/check-in attempts to use the same room before housekeeping marks it Clean or Inspected.
- Pending balance exists and staff has no balance override permission.
- Required advance payment policy is enabled and required advance is not collected.
- Primary guest is missing, blacklisted, or has missing/unchecked ID proof.
- Document upload exists but identity is not verified.
- Room assignment or check-in is attempted with stale RowVersion or concurrent room updates.
- Booking is Draft, Hold, Cancelled, NoShow, Expired, Failed, CheckedIn, or CheckedOut.
- Registration card requested for another hotel or unauthorized hotel scope.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST expose `GET /api/v1/hotels/{hotelId}/arrivals` with filters for `arrivalDate`, `bookingStatus`, `paymentStatus`, `roomAssigned`, `search`, `pageNumber`, and `pageSize`.
- **FR-002**: Arrivals response MUST include booking number, primary guest, mobile, check-in, checkout, nights, room type summary, rooms required/assigned, ETA, payment status, balance amount, ID proof status, room assignment status, booking status, and action flags.
- **FR-003**: System MUST expose available-room search for assignment using booking, room type, stay date, floor, bed type, and view filters.
- **FR-004**: Available rooms MUST return physical room number, room type, floor, building, bed type, view, housekeeping status, maintenance status, operational status, availability flag, eligibility, and blocked reason.
- **FR-005**: System MUST expose `POST /api/v1/bookings/{bookingId}/room-assignments`.
- **FR-006**: Room assignment MUST validate booking status, hotel scope, booking room line ownership, room type match, active/vacant/clean-or-inspected room state, maintenance/out-of-order status, date overlap, and booked room count.
- **FR-007**: Room assignment MUST use `BookingRoomLines.RoomTypeId -> Rooms.RoomTypeId -> BookingRoomAssignments.RoomId` as the authoritative room-type-to-room-number linkage.
- **FR-008**: System MUST expose `POST /api/v1/room-assignments/{assignmentId}/release` for MVP release/unassign behavior.
- **FR-009**: Release assignment MUST mark the assignment Released, clear legacy `BookingRoomLines.RoomId` when appropriate, and preserve assignment history.
- **FR-010**: System MUST expose `GET /api/v1/bookings/{bookingId}/check-in-readiness`.
- **FR-011**: Readiness response MUST include `canCheckIn`, issues, warnings, and checklist statuses for booking status, guest details, ID proof, room assignment, room cleanliness, maintenance, payment, date, and permissions.
- **FR-012**: System MUST expose `POST /api/v1/bookings/{bookingId}/check-in`.
- **FR-013**: Check-in request MUST include booking RowVersion, identity/payment verification flags, balance override fields, optional vehicle number, optional guest signature URL, and remarks.
- **FR-014**: Check-in MUST allow normal transition only from Confirmed to CheckedIn.
- **FR-015**: Check-in MUST require all booked rooms assigned for MVP; partial check-in is out of scope.
- **FR-016**: Check-in MUST insert a `CheckInRecords` row with actor, actual check-in UTC, identity/payment/balance flags, vehicle, signature URL, remarks, and active status.
- **FR-017**: Check-in MUST update active room assignments to CheckedIn.
- **FR-018**: Check-in MUST update `Bookings.BookingStatus` to CheckedIn and `Bookings.CheckedInOnUtc`.
- **FR-019**: Check-in MUST update assigned rooms' `OccupancyStatus` to Occupied without changing `HousekeepingStatus` to Occupied.
- **FR-020**: Check-in MUST insert booking status history for Confirmed -> CheckedIn with reason/source action.
- **FR-021**: Check-in MUST insert room status history for each room occupancy change.
- **FR-022**: Check-in transaction MUST roll back all booking, assignment, room, check-in record, and history changes if any validation or write fails.
- **FR-023**: System MUST expose `GET /api/v1/hotels/{hotelId}/in-house-guests` with filters for date, room type, floor, payment status, and search.
- **FR-024**: In-house list MUST return only CheckedIn hotel-scoped bookings whose stay includes the selected date unless the API is explicitly filtered otherwise.
- **FR-025**: System MUST expose `GET /api/v1/bookings/{bookingId}/registration-card`.
- **FR-026**: Registration card response MUST be a printable projection and not create invoice, folio, checkout, or tax state.
- **FR-027**: Front Office navigation MUST include Arrivals, Room Assignment, Check-in, and In-house Guests; Room Move is deferred.
- **FR-028**: Existing Room Assignment and Check-in screens MUST be revised to use readiness, new assignment status semantics, release action, payment/ID warnings, and registration card actions.
- **FR-029**: Booking View MUST include or enhance Room Assignment and Check-in Details tabs.
- **FR-030**: Booking List and Arrivals action visibility MUST reflect Confirmed/today/assigned/checked-in states.
- **FR-031**: API authorization MUST support `frontoffice.arrivals.view`, `room.assignment.view`, `room.assignment.create`, `room.assignment.release`, `booking.checkin`, `booking.checkin.early`, `booking.checkin.with-balance`, `booking.checkin.override-id-proof`, `booking.registration-card.print`, and `inhouse.view`.
- **FR-032**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, validation, conflict, and error responses.
- **FR-033**: Backend MUST keep authoritative check-in, room assignment, date, payment, ID proof, and room-state business rules; Angular may show hints only.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST add or verify database migration/script support for `CheckInRecords` and required `BookingRoomAssignments`, `Bookings`, `Rooms`, `BookingStatusHistories`, and room status history columns/indexes.
- **OR-002**: Feature MUST avoid duplicate operational tables by mapping the requested `RoomAssignments` concept to existing `BookingRoomAssignments` unless a migration decision explicitly renames it.
- **OR-003**: Feature MUST avoid duplicate room history tables by using existing `RoomStatusHistory` if present and adding missing source/status fields only where needed.
- **OR-004**: Check-in and room assignment changes MUST emit audit/status history and structured logs with actor, booking, room, hotel, correlation id, and reason.
- **OR-005**: Feature MUST document monitoring for assignment conflicts, room-not-ready blocks, check-in rollback failures, stale RowVersion conflicts, pending-balance overrides, and arrivals/in-house query latency.
- **OR-006**: Feature MUST document rollback strategy for Angular routes, API endpoints, and additive schema/index changes.

### Key Entities *(include if feature involves data)*

- **ArrivalBooking**: Hotel-scoped operational row for bookings expected to arrive on a date.
- **BookingRoomAssignment**: Existing physical-room assignment record connecting booking room lines to rooms for stay dates.
- **CheckInReadiness**: Checklist projection of required and warning conditions before check-in.
- **CheckInRecord**: Audit table for actual check-in event, verification flags, actor, and operational details.
- **RoomStatusHistory**: Existing room status history/audit table for occupancy transition to Occupied.
- **InHouseGuest**: Current-stay read model for CheckedIn bookings and assigned rooms.
- **RegistrationCard**: Printable projection for checked-in guest registration.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Front desk can find a today's arrival and see assignment/payment/ID status in under 30 seconds.
- **SC-002**: Room assignment rejects occupied, dirty, out-of-order, mismatched type, and overlapping date cases in integration tests.
- **SC-003**: Confirm check-in updates `Bookings`, `BookingRoomAssignments`, `Rooms`, `CheckInRecords`, `BookingStatusHistories`, and room status history atomically in integration tests.
- **SC-004**: Readiness checklist identifies missing room assignment, ID proof, payment balance, room cleanliness, maintenance, invalid status, and date warnings.
- **SC-005**: In-house Guests shows checked-in stays by selected date and hotel scope with correct room and payment details.
- **SC-006**: Registration card can be printed from a checked-in booking and includes required hotel, guest, document, room, stay, payment, and signature fields.
- **SC-007**: OpenAPI documents all new/revised APIs, permissions, request/response schemas, and error responses.
- **SC-008**: Angular service, route, UI, validation, and error tests cover Arrivals, Room Assignment, Check-in readiness/confirm, In-house Guests, and Registration Card actions.

## Assumptions

- Existing Payment Collection APIs provide collect-payment flows and booking payment summary fields used as warnings/readiness inputs.
- Existing `BookingRoomAssignments` table remains the MVP physical assignment table instead of creating a separate duplicate `RoomAssignments` table.
- Existing `RoomStatusHistory` table remains the MVP room status audit table; the plural `RoomStatusHistories` name in the requirement maps to this existing table.
- `RoomId` in this codebase is `Rooms.RoomId` (`uniqueidentifier`), not `Rooms.Id`.
- Hotel-local dates drive arrival/in-house filtering; mutation timestamps are UTC.
- Primary guest ID is required for MVP when policy requires ID proof; all-adult ID collection is later.
- Security deposit is recorded through `BookingPayments` with `PaymentType = Deposit` when required; advanced deposit workflows are later.
- Room Move, partial check-in, key-card integration, digital ID scanning, advanced signature capture, early check-in charges, and checkout are out of scope for this module.
