# Feature Specification: New Reservation / Booking Module

**Feature Branch**: `018-new-reservation-booking`  
**Created**: 2026-05-10  
**Status**: Draft  
**Input**: User description: "Develop New Reservation / Booking Module after availability and quote. Use Dapper, do not use Entity Framework for create/confirm. Existing stored procedure `dbo.sp_CreateBooking` is present and must be used. UI menu: Front Office > New Reservation. Use stepper layout: Stay Details, Room Selection, Customer Details, Guest Details, Price Summary, Payment, Review & Confirm. Main tables: Customers, Guests, GuestDocuments, Bookings, BookingRoomLines, BookingDailyRates, BookingGuests, BookingPayments, BookingStatusHistories, RoomInventories, HotelNumberSequences. APIs: POST /api/v1/bookings and POST /api/v1/bookings/{bookingId}/confirm. Booking creation/confirmation must run inside a database transaction. If any step fails, rollback everything."  
**Updated**: 2026-05-11 with expanded functional design for front desk, phone, corporate, travel agent, OTA manual entry, customer website backend-equivalent, and walk-in-compatible booking behavior. Updated again on 2026-06-25 to align the UI flow with the PMS shell, explicit quote triggering, and shell-centered severity toasts for validation, quote, success, and action errors.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Create Reservation From Quote (Priority: P1)

A front-office user completes stay details, selects an available quoted room option, enters customer and guest details, and creates a reservation through the backend.

**Why this priority**: This is the first complete booking engine write path after availability and quote. It must atomically persist the reservation and prevent double booking.

**Independent Test**: Submit a valid `POST /api/v1/bookings` request using seeded availability/quote data and verify the database creates/reuses customer and guest profiles, optional guest documents, booking header, booking number, room lines, daily rates, guest mapping, payment rows, status history, and `RoomInventories` updates in one transaction.

**Acceptance Criteria**:

1. **Given** valid quote and availability data, **When** a reservation is created, **Then** the API returns booking id, booking number, status, totals, selected rooms, guests, and payment summary.
2. **Given** checkout date is provided, **When** reservation daily rates and inventory rows are created/updated, **Then** checkout date is excluded.
3. **Given** any required insert/update step fails, **When** reservation creation runs, **Then** all booking, payment, guest, daily-rate, status, and inventory changes are rolled back.
4. **Given** another request has already taken inventory for a stayed night, **When** reservation creation runs, **Then** the API rejects the request and does not create partial booking data.

---

### User Story 2 - Capture Customer And Guest Details (Priority: P1)

A front-office user can select or create a customer, enter guest details, and assign guests to the reservation.

**Why this priority**: Hotels need customer and guest identity captured before a reservation can be operationally useful.

**Independent Test**: Create a reservation request containing a primary customer, multiple guests, and optional guest documents, then verify customer reuse/create behavior, guest reuse/create behavior, `GuestDocuments`, and `BookingGuests` mappings.

**Acceptance Criteria**:

1. **Given** an existing customer is selected, **When** reservation is created, **Then** the booking links to that customer without duplicating the customer.
2. **Given** a new customer is entered, **When** reservation is created, **Then** the customer is created once and linked to the booking.
3. **Given** guest details are entered, **When** reservation is created, **Then** guests are created/reused and mapped to the correct booking and room line.
4. **Given** guest document details are entered, **When** reservation is created, **Then** document metadata is stored in `GuestDocuments` and linked to the correct guest.

---

### User Story 3 - Confirm Reservation And Payment (Priority: P1)

A front-office user confirms a pending reservation and optionally records payment details.

**Why this priority**: Confirmation is the inventory mutation boundary and must be transactional and auditable.

**Independent Test**: Call `POST /api/v1/bookings/{bookingId}/confirm` for a pending reservation and verify status, payment, inventory, and status history changes commit together.

**Acceptance Criteria**:

1. **Given** a pending booking, **When** confirmation succeeds, **Then** booking status changes to Confirmed and status history records the transition.
2. **Given** payment is provided, **When** confirmation succeeds, **Then** payment entry is created or updated in `BookingPayments`.
3. **Given** any confirmation step fails, **When** the endpoint returns an error, **Then** booking status, payment, inventory, and status history remain unchanged.

---

### User Story 4 - Stepper UI For New Reservation (Priority: P2)

A front-office user completes a guided New Reservation flow using a seven-step Angular stepper.

**Why this priority**: The stepper makes a complex booking flow usable while keeping authoritative validation and pricing in the backend.

**Independent Test**: Complete the UI flow from Stay Details through Review & Confirm and verify Angular calls quote and booking APIs without calculating final totals itself.

**Acceptance Criteria**:

1. **Given** a user opens Front Office > New Reservation, **When** the page loads, **Then** the seven-step layout is shown.
2. **Given** stay details are valid, **When** the user moves to Room Selection, **Then** availability results can prefill the selected room and rate-plan choices without forcing an immediate quote on every select or add action.
3. **Given** room selection or occupancy details change, **When** the user selects rooms, adds room lines, or edits occupancy and extra-bed values, **Then** the entered room lines remain visible and Angular waits for explicit `Get Quote` or guarded forward navigation before requesting a new backend quote.
4. **Given** backend validation, policy, or quote errors occur, **When** Angular receives the response, **Then** the relevant step preserves entered data, keeps field-level messages in place, and shows a shell-centered summary toast instead of stretching the form vertically.
5. **Given** the booking is saved or confirmed, **When** the API returns success, **Then** Angular displays booking number/status feedback through the PMS shell toast lane and keeps the step content layout stable.

---

### User Story 5 - Source-Specific Reservation Behavior (Priority: P1)

A staff user can create reservations for different channels without mixing booking type, booking source, and customer type.

**Why this priority**: The same booking module must support direct, phone, staff, corporate, travel agent, OTA, and website-equivalent bookings while keeping reporting, billing, source references, and customer classification correct.

**Independent Test**: Submit booking requests for Website, Front Desk, Phone, Corporate, Travel Agent, and OTA scenarios and verify required fields, hidden/optional fields, database mappings, and conflicts are enforced by the backend.

**Acceptance Criteria**:

1. **Given** booking type, booking source, and customer type are supplied, **When** a booking is saved, **Then** `Bookings.BookingType`, `Bookings.BookingSourceId`, and `Customers.CustomerTypeId` are stored separately.
2. **Given** a Corporate booking, **When** `CorporateCustomerId` is missing, **Then** the backend rejects the request.
3. **Given** a Travel Agent or OTA booking, **When** `TravelAgentId` is missing, **Then** the backend rejects the request.
4. **Given** an OTA booking, **When** `SourceReferenceNumber` is missing or already used for the same hotel/source, **Then** the backend rejects the request.
5. **Given** a Website or Mobile App source, **When** email/mobile or required online payment rules are not satisfied, **Then** the backend rejects the request.

---

### User Story 6 - Draft, Hold, Confirm, And Immediate Check-In Actions (Priority: P1)

A staff user can save incomplete bookings as draft, temporarily hold inventory, confirm a booking, or confirm and start check-in from the review screen.

**Why this priority**: Front-office workflows need clear status transitions and must avoid mutating inventory for incomplete drafts while allowing holds and confirmed bookings to reserve availability.

**Independent Test**: Exercise Save Draft, Hold Booking, Confirm Booking, and Confirm & Check-in actions and verify status, inventory, payment, and history behavior.

**Acceptance Criteria**:

1. **Given** Save Draft is selected, **When** required draft fields are valid, **Then** the booking is saved with `Draft` status and inventory is not updated.
2. **Given** Hold Booking is selected, **When** availability exists, **Then** the booking is saved with `Hold` status and inventory is held until expiry according to hotel policy.
3. **Given** Confirm Booking is selected, **When** all validations pass, **Then** the booking number is generated, inventory is updated, status history is written, and status is `Confirmed`.
4. **Given** Confirm & Check-in is selected, **When** walk-in/immediate check-in requirements are met, **Then** the booking is confirmed and moved to `CheckedIn` or the check-in flow is started.

### Edge Cases

- Checkout date is never stored as an occupied/charged night.
- Quote amount changed between Price Summary and creation; backend must recalculate or reject with a conflict.
- Room selection should not automatically re-run quote on every room add/select or occupancy blur; quote must be explicit or step-guarded so users can finish selection before policy/pricing feedback appears.
- Validation, quote-policy, success, and action-error summaries should appear in the shell-centered toast lane and must not push the reservation step content downward.
- Stop-sell, inactive rate, insufficient inventory, or closed hotel rules block creation.
- Duplicate customer data should reuse existing customer where a reliable identifier is provided.
- Payment may be unpaid, partial, or paid; confirmation must respect backend payment rules.
- Multiple rooms and multiple guests must create correct room-line and guest mappings.
- Stored procedure failure must surface a safe API error without leaking SQL internals.
- Repeated confirm request for an already confirmed booking must be idempotent or return a clear conflict.
- Booking type, booking source, and customer type are separate concepts and must not be inferred from one another unless the backend explicitly maps a default.
- Normal reservations book room type/rate plan only; physical room assignment is deferred until check-in. Walk-in/immediate check-in may require physical room assignment.
- Website/customer-facing bookings cannot book past dates; admin/staff past-date booking requires special permission.
- Children/infants/child guest types must respect hotel booking policy and age limits.
- If ID proof is required at booking, document type and number are required for the primary guest.
- Duplicate OTA references are blocked by hotel/source/reference.
- Blacklisted customers or guests are blocked or require manager override.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST expose `POST /api/v1/bookings` to create a new reservation.
- **FR-002**: System MUST expose `POST /api/v1/bookings/{bookingId}/confirm` to confirm a reservation.
- **FR-003**: Booking create/confirm write paths MUST use Dapper and MUST NOT use Entity Framework.
- **FR-004**: Booking creation MUST call stored procedure `dbo.sp_CreateBooking`; the procedure may be extended but the booking module must continue using that procedure name.
- **FR-005**: Booking creation/confirmation MUST run inside a database transaction with rollback on any failure.
- **FR-006**: System MUST generate a booking number using `HotelNumberSequences` inside the transaction.
- **FR-007**: System MUST create booking header, room lines, daily rate snapshots, guest mappings, optional payment entry, inventory update, and status history atomically.
- **FR-008**: System MUST update date-wise `RoomInventories` for every stayed night and exclude checkout date.
- **FR-009**: System MUST persist daily rate snapshots in `BookingDailyRates` from backend quote/rate calendar data so future rate changes do not alter the booking.
- **FR-010**: System MUST create or reuse `Customers` and `Guests` according to reliable identifiers supplied in the request.
- **FR-010a**: System MUST store supplied guest ID proof metadata in `GuestDocuments` without logging full document numbers.
- **FR-011**: System MUST validate hotel, room type, rate plan, stay dates, customer, guest count, inventory, quote totals, and payment fields in the backend.
- **FR-012**: System MUST return structured validation, conflict, not-found, unauthorized, and forbidden errors.
- **FR-013**: API OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-014**: Angular MUST use a seven-step New Reservation UI and typed Angular services for availability, quote, booking creation, and confirmation.
- **FR-015**: Angular MUST display backend quote and booking values and MUST NOT authoritatively calculate booking totals or inventory.
- **FR-015a**: Angular MUST request backend quote only on explicit quote actions or guarded step progression, and MUST NOT automatically re-run quote simply because a room option was selected, added, or an occupancy field lost focus.
- **FR-015b**: Angular MUST show step-validation summaries, quote or policy warnings, save success, and screen-level failures in a centered PMS shell toast lane beneath the top header while preserving inline field-level messages.
- **FR-015c**: Validation and quote-policy shell toasts MUST auto-dismiss, support manual dismiss, and MUST NOT shift the stepper or form content vertically.
- **FR-015d**: Angular SHOULD prefer specific actionable backend quote or policy messages over generic fallback text such as request-invalid summaries when both are available.
- **FR-016**: System MUST keep booking type, booking source, and customer type as distinct fields: `Bookings.BookingType`, `Bookings.BookingSourceId`, and `Customers.CustomerTypeId`.
- **FR-017**: System MUST support source-specific required fields and defaults for Website, Mobile App, Front Desk, Phone, Walk-in, OTA, Travel Agent, and Corporate scenarios.
- **FR-018**: System MUST require `CorporateCustomerId` for Corporate bookings and `TravelAgentId` for Travel Agent or OTA bookings.
- **FR-019**: System MUST require and uniqueness-check `SourceReferenceNumber` for OTA bookings using hotel + booking source + reference when the reference is present.
- **FR-020**: System MUST support Save Draft, Hold Booking, Confirm Booking, and Confirm & Check-in actions with valid booking status transitions.
- **FR-021**: System MUST defer physical room assignment for normal reservations and require room assignment only for walk-in/immediate check-in flows.
- **FR-022**: System MUST apply hotel operational, booking policy, billing, child/infant, ID proof, credit, advance payment, pay-at-hotel, and partial-payment rules in the backend.
- **FR-023**: System MUST generate `BookingDailyRates` only for stayed dates and MUST NOT create a daily rate row for checkout date.
- **FR-024**: System MUST send or enqueue confirmation notifications according to request flags and configured notification channels after a successful transaction.

### Operational Requirements

- **OR-001**: Database migration impact MUST be documented for any missing tables, table columns, table-valued types, and stored procedure changes.
- **OR-002**: Booking create/confirm MUST emit audit/status history for booking, inventory, payment, and status changes without exposing sensitive payment data.
- **OR-003**: Logs MUST include correlation id, hotel id, booking id when available, and safe failure reason.
- **OR-004**: Monitoring SHOULD track booking create/confirm success count, rollback count, inventory conflict count, payment failure count, and stored procedure duration.
- **OR-005**: Rollback strategy MUST include disabling the New Reservation route and reverting the stored procedure/migration if needed.

### Key Entities

- **Customer**: Primary booker/contact attached to a booking.
- **Guest**: Person staying in one or more rooms.
- **GuestDocument**: Guest ID proof metadata and verification state.
- **Booking**: Header containing hotel, customer, dates, status, totals, and booking number.
- **BookingRoomLine**: Selected room type/rate plan/room assignment and quantity details.
- **BookingDailyRate**: Per-night immutable rate/tax/discount snapshot.
- **BookingGuest**: Mapping between booking, room line, and guest.
- **BookingPayment**: Payment/advance record for a booking.
- **BookingStatusHistory**: Auditable booking status transition.
- **RoomInventory**: Date-wise room inventory updated during reservation/confirmation through the physical `RoomInventories` table.
- **HotelNumberSequence**: Per-hotel sequence source for booking number generation.
- **BookingSource**: Master record describing where the booking came from, such as Website, Mobile App, Front Desk, Phone, Walk-in, OTA, Travel Agent, or Corporate.
- **CustomerType**: Master record describing who is booking or paying, such as Individual, Corporate, Travel Agent, OTA, Walk-in, or Staff Booking.

## Required Wizard Steps

1. Stay Details: hotel, booking type, source, corporate/agent/OTA reference, stay dates, party counts, rooms, promo, arrival time, special request.
2. Room Selection: search availability, select room type, rate plan, room count, occupancy, extra bed, room preference. Quote is requested explicitly by `Get Quote` or by guarded forward navigation when a fresh backend quote is required.
3. Customer / Booker Details: customer type, search by mobile/email, contact, billing, tax, VIP, blacklist warning.
4. Guest Details: same as customer, primary guest, additional guests, ID proof metadata when required.
5. Price Summary: readonly backend-calculated room charges, extra charges, discounts, tax, total, advance required, paid, balance, refund due, cancellation/no-show policy, daily breakdown.
6. Payment: payment option, method, amount, currency, transaction/gateway/reference/receipt/remarks.
7. Review & Confirm: review all booking details, notification flags, Save Draft, Hold Booking, Confirm Booking, Confirm & Check-in, Cancel.

## Status Rules

Valid booking statuses: `Draft`, `PendingPayment`, `Hold`, `Confirmed`, `Cancelled`, `CheckedIn`, `CheckedOut`, `NoShow`, `Failed`, `Expired`.

Allowed flows:

- `Draft -> Confirmed`
- `Draft -> Hold`
- `Draft -> PendingPayment`
- `PendingPayment -> Confirmed`
- `Hold -> Confirmed`
- `Hold -> Expired`
- `Confirmed -> CheckedIn`
- `Confirmed -> Cancelled`
- `Confirmed -> NoShow`
- `CheckedIn -> CheckedOut`

Invalid flows include `CheckedOut -> Cancelled`, `Cancelled -> CheckedIn`, and `NoShow -> CheckedIn`.

Payment status values: `Unpaid`, `PartiallyPaid`, `Paid`, `RefundDue`, `Refunded`, `Failed`.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of booking create/confirm database mutations happen through Dapper/stored procedure or Dapper transaction code, with no EF usage on those write paths.
- **SC-002**: Integration tests prove rollback leaves zero partial booking, payment, guest mapping, daily-rate, status-history, and inventory mutations after simulated stored procedure failure.
- **SC-003**: Concurrent booking tests prevent double booking for the same room type/date inventory.
- **SC-004**: Front-office users can complete the New Reservation stepper and receive a booking number on successful confirmation.
- **SC-005**: API returns safe structured errors for validation and inventory conflicts.
- **SC-006**: Front-office users can adjust room selection and occupancy without repeated blocking quote requests on every click or blur.
- **SC-007**: Validation, quote-policy, success, and action-error feedback appears in a centered shell toast lane without causing step-content reflow.

## Assumptions

- Availability Search and Booking Quote APIs from features 016 and 017 are available and are reused by the New Reservation flow.
- `dbo.sp_CreateBooking` will be altered in a migration to support the new reservation tables and transaction requirements while preserving the procedure name.
- `RoomInventories` is the target date-wise inventory table for this module; older `RoomAvailability` behavior and any `RoomInventoryCalendar` compatibility view are legacy/non-authoritative for new reservation creation.
- Payment provider capture/settlement is out of scope for v1; this module records payment metadata/status supplied by the front-office workflow.
- Mobile will later consume the same v1 booking APIs.
