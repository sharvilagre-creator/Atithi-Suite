# Feature Specification: Booking Cancellation + No-show

**Feature Branch**: `021-booking-cancellation-no-show`  
**Created**: 2026-05-13  
**Status**: Draft  
**Input**: User description: "Build the next Front Office module after Booking List + View/Edit: Booking Cancellation + No-show. Add cancellation quote, cancel booking, no-show candidate list, no-show quote, mark no-show, cancelled/no-show filters, inventory release, refund due/balance to collect calculation, status history, and audit snapshots."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Preview Cancellation Charges (Priority: P1)

Front office users open a cancellable booking and preview cancellation charges, refund due, balance to collect, and inventory release before making an irreversible lifecycle change.

**Why this priority**: Staff must know the financial and inventory impact before confirming a cancellation.

**Independent Test**: Seed confirmed, hold, and pending-payment bookings with different paid amounts and cancellation policies; call cancellation quote and verify policy, charge, refund due, balance to collect, and release flag without mutating data.

**Acceptance Criteria**:

1. **Given** a user with `booking.cancel` opens a Confirmed booking, **When** they request cancellation quote with a reason and cancellation time, **Then** the API returns grand total, paid amount, cancellation charge, refund due, balance to collect, inventory release flag, and policy name.
2. **Given** paid amount is greater than the cancellation charge, **When** quote is calculated, **Then** refund due equals `paid amount - cancellation charge`.
3. **Given** paid amount is less than the cancellation charge, **When** quote is calculated, **Then** balance to collect equals `cancellation charge - paid amount`.
4. **Given** the booking status is CheckedIn, CheckedOut, Cancelled, NoShow, Expired, or Failed, **When** quote is requested, **Then** the API rejects normal cancellation.

---

### User Story 2 - Cancel a Booking Transactionally (Priority: P1)

Admin or front office users confirm cancellation after preview, and the backend releases inventory, updates status/payment fields, stores a cancellation snapshot, and writes status history in one transaction.

**Why this priority**: Cancellation is a common booking lifecycle action and directly affects sellable inventory and refund liability.

**Independent Test**: Cancel a seeded confirmed booking and verify `Bookings`, `BookingRoomLines`, `RoomInventories`, `BookingCancellations`, and `BookingStatusHistories` are updated atomically; simulated failure leaves all rows unchanged.

**Acceptance Criteria**:

1. **Given** a cancellable booking with blocked inventory, **When** cancellation is confirmed, **Then** booking status becomes Cancelled and inventory is released for stayed dates excluding checkout date.
2. **Given** the cancellation creates refund due, **When** cancellation commits, **Then** `RefundDueAmount` is set and `PaymentStatus` becomes `RefundDue`.
3. **Given** the cancellation creates balance to collect, **When** cancellation commits, **Then** the response exposes balance to collect without processing payment.
4. **Given** a stale RowVersion, **When** cancellation is confirmed, **Then** the API returns conflict and no inventory or status mutation occurs.

---

### User Story 3 - Review No-show Pending Bookings (Priority: P1)

Front office users open Front Office -> No-show Pending and see confirmed bookings whose check-in date is today or earlier and that have not checked in, been cancelled, or already marked no-show.

**Why this priority**: Staff need an operational queue to handle guests who did not arrive before moving into check-in, checkout, folio, and invoice flows.

**Independent Test**: Seed bookings across past/today/future check-in dates and statuses; query candidates for a selected date and verify only eligible confirmed bookings are returned.

**Acceptance Criteria**:

1. **Given** selected date is 2026-05-13, **When** candidates are loaded, **Then** confirmed bookings with `CheckInDate <= 2026-05-13` and no check-in are listed.
2. **Given** a booking is Cancelled, CheckedIn, CheckedOut, NoShow, Draft, Hold, PendingPayment, Expired, or Failed, **When** candidates are loaded, **Then** it is not listed for the company-standard first version.
3. **Given** the user chooses a hotel, **When** candidates are loaded, **Then** only bookings in that hotel scope are returned.

---

### User Story 4 - Mark Booking as No-show Transactionally (Priority: P1)

Front office users preview and confirm a no-show, and the backend applies the no-show policy, releases inventory, updates payment/refund fields, stores a no-show snapshot, and writes status history in one transaction.

**Why this priority**: No-show handling completes the pre-arrival lifecycle and prevents blocked inventory from remaining unavailable.

**Independent Test**: Mark a confirmed past/today arrival as no-show and verify status, no-show snapshot, refund/balance values, inventory release, room line status, and history commit together.

**Acceptance Criteria**:

1. **Given** a confirmed booking with check-in date today or past, **When** no-show quote is requested, **Then** the API returns paid amount, no-show charge, refund due, balance to collect, inventory release flag, and policy name.
2. **Given** the user confirms no-show with remarks, **When** the transaction commits, **Then** booking status becomes NoShow and inventory is released for all stayed dates excluding checkout date.
3. **Given** the booking check-in date is in the future, **When** no-show quote or confirm is attempted, **Then** the API rejects the request.
4. **Given** the booking is not Confirmed, **When** no-show confirm is attempted, **Then** the API rejects the transition.

---

### User Story 5 - Filter Cancelled and No-show Bookings (Priority: P2)

Front office users can view Cancelled Bookings and No-show Bookings from navigation or Booking List quick filters and inspect the recorded cancellation/no-show details on the booking view page.

**Why this priority**: Operations needs follow-up queues for refunds, payment collection, and audit review.

**Independent Test**: Cancel and no-show seeded bookings, then filter Booking List by status/date type and open detail to verify lifecycle details and readonly actions.

**Acceptance Criteria**:

1. **Given** Front Office navigation is open, **When** the user selects Cancelled Bookings, **Then** Booking List opens filtered to `BookingStatus = Cancelled`.
2. **Given** Front Office navigation is open, **When** the user selects No-show Bookings, **Then** Booking List opens filtered to `BookingStatus = NoShow`.
3. **Given** a Cancelled or NoShow booking is opened, **When** the view renders, **Then** cancel/no-show actions are hidden and status history is visible.

### Edge Cases

- Cancellation reason is blank, too long, or contains only whitespace.
- No-show remarks are blank, too long, or entered for a future check-in.
- Booking belongs to another hotel or tenant scope.
- Booking has no policy on rate plan and must fall back to hotel default policy.
- Policy is inactive or missing.
- Booking has multiple room lines and inventory must release all stayed dates for each line.
- BookedRooms would become negative during release due to data drift.
- Payment rows include failed, cancelled, or refunded records that must not count as paid.
- Cancellation/no-show quote is stale because booking totals, payments, or RowVersion changed.
- Concurrent cancellation/no-show attempts race on the same booking.
- Booking is already CheckedIn and should use early checkout later.
- Checkout date must not be released or considered a stayed date.
- Refund processing is out of scope; only refund due state is recorded.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST expose `POST /api/v1/bookings/{bookingId}/cancellation-quote`.
- **FR-002**: Cancellation quote MUST calculate cancellation policy, grand total, paid amount, cancellation charge, refund due amount, balance to collect, and inventory release flag without mutating booking data.
- **FR-003**: System MUST expose `POST /api/v1/bookings/{bookingId}/cancel`.
- **FR-004**: Cancel booking MUST run in one database transaction that validates status and RowVersion, recalculates charges, releases inventory, updates booking and room line statuses, records refund/balance values, inserts `BookingCancellations`, and inserts `BookingStatusHistories`.
- **FR-005**: Cancellation MUST be allowed only for Draft, Hold, PendingPayment, and Confirmed bookings.
- **FR-006**: Cancellation MUST be rejected for CheckedIn, CheckedOut, Cancelled, NoShow, Expired, and Failed bookings.
- **FR-007**: Cancellation MUST release inventory for stayed dates from check-in through the day before checkout when inventory was blocked, and MUST never reduce `BookedRooms` below zero.
- **FR-008**: System MUST expose `GET /api/v1/hotels/{hotelId}/bookings/no-show-candidates?date=YYYY-MM-DD`.
- **FR-009**: No-show candidates MUST include only hotel-scoped Confirmed bookings with `CheckInDate <= selectedDate`, no check-in, not cancelled, and not already no-show.
- **FR-010**: System MUST expose `POST /api/v1/bookings/{bookingId}/no-show-quote`.
- **FR-011**: No-show quote MUST calculate no-show policy, paid amount, no-show charge, refund due amount, balance to collect, and inventory release flag without mutating booking data.
- **FR-012**: System MUST expose `POST /api/v1/bookings/{bookingId}/mark-no-show`.
- **FR-013**: Mark no-show MUST run in one database transaction that validates Confirmed status, validates check-in date today or past, recalculates charges, releases inventory, updates booking and room line statuses, inserts `BookingNoShows`, and inserts `BookingStatusHistories`.
- **FR-014**: Mark no-show MUST be allowed only for Confirmed bookings in the first company-standard version.
- **FR-015**: Payment impact MUST set `RefundDueAmount` and `PaymentStatus = RefundDue` when paid amount exceeds cancellation/no-show charge; otherwise it MUST expose balance to collect without collecting payment.
- **FR-016**: Actual refund processing MUST remain out of scope for this module and be handled by Payment Collection or a later refund module.
- **FR-017**: Booking View MUST show conditional Cancel Booking and Mark No-show actions.
- **FR-018**: Cancel Booking action MUST show only when status is Draft, Hold, PendingPayment, or Confirmed.
- **FR-019**: Mark No-show action MUST show only when status is Confirmed and check-in date is today or past.
- **FR-020**: Front Office navigation MUST include Booking List, Cancelled Bookings, No-show Bookings, and No-show Pending.
- **FR-021**: Booking List MUST support Cancelled and NoShow filters, including route presets for cancelled and no-show queues.
- **FR-022**: API authorization MUST support `booking.cancel`, `booking.cancel.override-charge`, `booking.no-show`, `booking.no-show.override-charge`, `booking.view-cancelled`, and `booking.view-no-show`.
- **FR-023**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-024**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST add or verify schema support for `BookingCancellations`, `BookingNoShows`, cancellation/no-show fields on `Bookings`, relevant `BookingRoomLines` statuses, and indexes for no-show candidate search.
- **OR-002**: Cancellation and no-show transactions MUST emit lifecycle history/audit entries with actor, timestamp, source action, reason/remarks, and safe before/after status values.
- **OR-003**: Feature MUST document monitoring signals for cancellation/no-show failures, inventory release conflicts, refund-due totals, and no-show candidate query latency.
- **OR-004**: Feature MUST document rollback strategy for API routes, Angular routes, and database changes.

### Key Entities *(include if feature involves data)*

- **BookingCancellationQuote**: Non-mutating preview of cancellation financial and inventory impact.
- **BookingCancellation**: Snapshot row recording policy, amounts, reason/remarks, inventory release result, actor, and timestamp at cancellation time.
- **NoShowCandidate**: Operational read model for a confirmed booking eligible to be marked no-show.
- **BookingNoShowQuote**: Non-mutating preview of no-show financial and inventory impact.
- **BookingNoShow**: Snapshot row recording policy, amounts, remarks, inventory release result, actor, and timestamp at no-show time.
- **BookingStatusHistory**: Lifecycle transition audit row from current status to Cancelled or NoShow.
- **RoomInventory**: Date-wise inventory rows whose `BookedRooms` count is decremented for stayed dates only.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Staff can preview and confirm cancellation from Booking View in under 60 seconds for a normal confirmed booking.
- **SC-002**: Cancellation and no-show transactions update status, inventory, financial fields, snapshot table, and history atomically in integration tests.
- **SC-003**: No-show Pending returns only eligible confirmed bookings for a selected date and hotel in seeded tests.
- **SC-004**: Automated tests prove checkout date is excluded from inventory release and `BookedRooms` never goes below zero.
- **SC-005**: Cancelled and NoShow bookings are visible through Booking List filters and are readonly for cancel/no-show repeat actions.
- **SC-006**: OpenAPI documents all new request/response/error contracts and permission requirements.

## Assumptions

- Existing `CancellationPolicies`, `HotelBookingPolicySettings`, and rate plan policy references are reused.
- Cancellation/no-show charge types initially use existing policy fields: `None`, `Flat`, `Percentage`, and any already-supported one-night policy representation from booking quote logic.
- Paid amount is derived from successful incoming booking payments and/or the authoritative booking paid amount already maintained by reservation/payment flows.
- Refund processing, refund approval, payment collection for balance, early checkout, and invoice generation are out of scope for this module.
- If existing schema already includes cancellation/no-show fields, implementation verifies them and adds only missing snapshot/index support.
- The selected date for no-show candidates is hotel-local business date from the UI, while mutation timestamps are stored in UTC.
