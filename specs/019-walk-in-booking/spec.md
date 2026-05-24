# Feature Specification: Walk-in Booking Front-Desk Screen

**Feature Branch**: `019-walk-in-booking`  
**Created**: 2026-05-12  
**Status**: Draft  
**Input**: User description: "Develop a practical Walk-in Booking front-desk screen, not a full reservation wizard. Use the same booking tables/model, immediate room assignment, ID proof, payment/deposit, and redirect to booking detail after save."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Confirm and Check In a Walk-in Guest (Priority: P1)

A front-office staff member creates a walk-in booking for a guest already at reception, assigns a physically available room, collects required ID proof and payment/deposit, and completes check-in from one compact screen.

**Why this priority**: This is the core front-desk flow. It delivers the business value of Walk-in Booking and proves the shared booking tables can support immediate check-in without a separate backend model.

**Independent Test**: Submit a valid walk-in request for a clean vacant room and verify the booking, room line, daily rates, guest/document mapping, payment, room assignment, inventory, room occupancy status, and status histories commit in one transaction, then redirect to `/admin/front-office/bookings/{bookingId}/view`.

**Acceptance Criteria**:

1. **Given** an active hotel, valid rate plan, available inventory, and a clean vacant physical room, **When** staff clicks Confirm & Check-in, **Then** the system creates a `WalkIn` booking with status `CheckedIn`, assigns the selected room, marks room occupancy `Occupied`, records payment state, and opens the booking detail route.
2. **Given** payment amount equals or exceeds the grand total within policy, **When** the booking is confirmed and checked in, **Then** the payment status is `Paid` and the success dialog shows booking number, guest, room, dates, payment status, and booking status.
3. **Given** payment is below the grand total but allowed by billing policy, **When** staff confirms and checks in, **Then** the payment status is `PartiallyPaid` and the summary displays the balance.

---

### User Story 2 - Check Availability and Pick a Physical Room (Priority: P1)

A front-office staff member quickly selects hotel, stay dates, room type, and rate plan, checks available rooms, and chooses a room number that is physically assignable now.

**Why this priority**: Walk-in check-in requires more than room-type availability; the selected room must be operationally safe to occupy.

**Independent Test**: Run the availability/room endpoint for a room type and stay dates and verify only rooms with `OperationalStatus = Active`, `OccupancyStatus = Vacant`, `HousekeepingStatus in (Clean, Inspected)`, `MaintenanceStatus = None`, and `IsAvailableForBooking = true` are returned.

**Acceptance Criteria**:

1. **Given** dirty, occupied, inactive, out-of-order, or under-maintenance rooms exist, **When** staff checks walk-in availability, **Then** those rooms are not selectable.
2. **Given** checkout is one day after check-in, **When** the backend calculates inventory and daily rates, **Then** only the check-in date is treated as an occupied/stayed night.

---

### User Story 3 - Search or Reuse Existing Guest (Priority: P2)

A front-office staff member searches by mobile number or document number, reuses an existing guest/customer when found, and still captures or confirms current ID proof details.

**Why this priority**: Returning guests should be fast to check in, but identity and blacklist checks must still be backend-controlled.

**Independent Test**: Search by mobile/document number, select an existing guest, submit a walk-in, and verify existing `CustomerId`/`GuestId` reuse plus new booking guest mapping.

**Acceptance Criteria**:

1. **Given** a matching non-blacklisted guest exists, **When** staff selects the guest, **Then** the form populates guest/customer fields and submits using the existing identifiers.
2. **Given** a guest or customer is blacklisted, **When** staff attempts Confirm & Check-in, **Then** the backend blocks the action or requires a documented manager override.

---

### User Story 4 - Save Walk-in as Reservation or Confirm Without Check-in (Priority: P2)

A front-office staff member can use the same compact screen to save a guest as a future reservation or confirm without starting occupancy when the guest will return later.

**Why this priority**: The walk-in screen is optimized for immediate check-in, but front-desk staff need controlled secondary actions without switching to the full wizard.

**Independent Test**: Submit the same compact form using Save as Reservation and Confirm Booking actions and verify booking status, inventory behavior, room assignment behavior, and navigation.

**Acceptance Criteria**:

1. **Given** staff clicks Save as Reservation, **When** the backend accepts the request, **Then** a booking is created using shared booking tables and the room is not marked occupied.
2. **Given** staff clicks Confirm Booking, **When** the backend accepts the request, **Then** the booking status is `Confirmed`; room occupancy changes only when policy/action explicitly requires immediate check-in.

### Edge Cases

- Checkout date equal to or earlier than check-in date is rejected.
- Stayed-night inventory excludes checkout date.
- Selected physical room becomes occupied or dirty after availability check but before confirm; backend returns `409 Conflict` and no rows are partially saved.
- Payment amount exceeds grand total and hotel policy does not allow overpayment; backend rejects the request.
- UPI, card, bank transfer, or payment gateway amount is entered without transaction reference; request is rejected.
- ID proof is missing while hotel policy requires ID proof at check-in; request is rejected.
- Existing guest/customer is blacklisted; request is blocked or requires manager override according to policy.
- Booking number or receipt number generation fails; the full transaction rolls back.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST expose a Front Office route `/admin/front-office/walk-in` for a single compact Walk-in Booking screen.
- **FR-002**: System MUST use the existing/shared booking persistence structure (`Bookings`, `BookingRoomLines`, `BookingDailyRates`, `BookingGuests`, `BookingPayments`, `BookingStatusHistories`) rather than creating a separate walk-in booking model.
- **FR-003**: System MUST redirect successful saves to `/admin/front-office/bookings/{bookingId}/view`.
- **FR-004**: Screen MUST default booking type to `WalkIn`, booking source to Walk-in/Front Desk, customer type to Walk-in/Individual, check-in date to hotel-local today, arrival time to current hotel-local time, payment option to `PayAtHotel` or `PayNow`, and booking status to draft before final action.
- **FR-005**: Screen MUST use compact sections: Guest Search, Stay & Room, Guest & ID Proof, Payment/Price Summary, and Actions. It MUST NOT use the seven-step New Reservation wizard.
- **FR-006**: Stay & Room MUST collect hotel, check-in date/time, checkout date, nights, adults, children, infants, room type, rate plan, available physical room number, extra bed fields, and special request.
- **FR-007**: Guest & ID Proof MUST collect or reuse customer/primary guest fields, mobile number, nationality/address fields, document type, document number, optional upload metadata, vehicle number, and remarks.
- **FR-008**: Payment MUST collect payment option, payment method, amount, transaction reference, receipt/deposit fields where supported, and remarks.
- **FR-009**: Backend MUST provide authoritative quote/price calculation. Angular MUST display returned totals and MUST NOT decide final room charges, tax, discounts, advance requirement, paid amount, or balance.
- **FR-010**: Backend MUST validate hotel, operational settings, booking policy, billing settings, dates, room type, rate plan, room availability, physical room status, ID proof, blacklist status, quote totals, and payment rules before mutation.
- **FR-011**: Physical room assignment MUST be required for Confirm & Check-in.
- **FR-012**: Confirm & Check-in MUST perform create booking, guest/customer reuse or creation, ID proof creation, daily rate snapshot creation, payment creation if collected, inventory update, room assignment, room occupancy update, booking status history, and room status history in one transaction.
- **FR-013**: If any Confirm & Check-in step fails, the transaction MUST roll back all mutations.
- **FR-014**: Room selection MUST only allow rooms with active operational status, vacant occupancy, clean or inspected housekeeping, no maintenance, and available-for-booking flag.
- **FR-015**: System MUST prevent dirty, occupied, inactive, under-maintenance, out-of-order, or unavailable rooms from being selected for walk-in check-in.
- **FR-016**: Payment option MUST be required. Payment method MUST be required when payment amount is greater than zero. Payment amount MUST be non-negative and must not exceed grand total unless hotel policy allows overpayment.
- **FR-017**: Transaction reference MUST be required for Card, UPI, Bank Transfer, and Payment Gateway payments.
- **FR-018**: System MUST generate booking numbers and successful payment receipt numbers through existing hotel number sequence rules.
- **FR-019**: System MUST create a `RoomAssignments` record for Confirm & Check-in with `AssignmentStatus = CheckedIn`.
- **FR-020**: System MUST update `Rooms.OccupancyStatus = Occupied` after successful Confirm & Check-in and MUST NOT set housekeeping status to `Occupied` unless that is an allowed housekeeping value.
- **FR-021**: Success dialog MUST show booking number, guest, room, check-in, checkout, payment status, booking status, and actions for View Booking, Print Registration Card, Print Receipt, and Create Another Walk-in.
- **FR-022**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-023**: Booking, pricing, payment, availability, room assignment, inventory, room status, and check-in rules MUST be enforced by backend services and transactions.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST define database migration impact for `RoomAssignments`, room status history support, and any missing walk-in-specific fields while keeping existing booking tables as the source of truth.
- **OR-002**: Feature MUST audit booking creation/status, payment capture, room assignment, room occupancy status change, and room inventory mutation with actor, timestamp, and correlation id.
- **OR-003**: Feature MUST define monitoring and rollback behavior for failed walk-in confirmations, payment capture failures, room assignment conflicts, and sequence generation failures.
- **OR-004**: Feature MUST preserve API-first/mobile-ready contracts even though the first UI is Angular front-office.

### Key Entities *(include if feature involves data)*

- **Walk-in Booking Request**: API command representing hotel, stay, selected room type/rate plan, physical room, primary guest/customer, ID document, payment, vehicle, special request, and final action.
- **Booking**: Shared booking header with `BookingType = WalkIn`, source/customer type mappings, dates, totals, payment status, and booking status.
- **BookingRoomLine / BookingDailyRate**: Shared selected room type/rate plan and immutable stayed-night price snapshots.
- **Customer / Guest / GuestDocument / BookingGuest**: Shared customer and primary guest identity records and booking guest mapping.
- **BookingPayment**: Shared payment/deposit/receipt record used when front desk collects money.
- **RoomAssignment**: Actual physical room assignment for the walk-in stay, status `CheckedIn` for Confirm & Check-in.
- **Room / RoomInventory / RoomStatusHistory**: Physical room and date-wise inventory state that enforce availability and occupancy integrity.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A trained front-desk user can complete a valid one-room walk-in Confirm & Check-in flow in under 2 minutes after room type/rate plan data is loaded.
- **SC-002**: 100% of backend Confirm & Check-in failures leave no partial booking/payment/assignment/inventory/room-status mutations in integration tests.
- **SC-003**: 100% of dirty, occupied, inactive, maintenance, or unavailable rooms are excluded from selectable walk-in rooms in automated tests.
- **SC-004**: Angular validation displays required-field and backend conflict errors without navigating away from the walk-in screen.
- **SC-005**: Successful Confirm & Check-in navigates to `/admin/front-office/bookings/{bookingId}/view` and preserves the booking detail experience shared with New Reservation.

## Assumptions

- Staff authentication, hotel/property authorization, and front-office navigation already exist and will be reused.
- Hotel-local date/time comes from backend hotel settings when available; Angular may show local defaults for usability before backend validation.
- Document file upload storage may use existing file metadata fields in v1; binary upload implementation can be separated if no shared upload service exists.
- Print Registration Card and Print Receipt actions may initially route to existing/placeholder print endpoints, but the success dialog must expose the actions.
- Mobile app is not part of the first UI delivery, but the API contract remains mobile-compatible.
