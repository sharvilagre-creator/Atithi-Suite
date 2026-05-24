# Feature Specification: Payment Collection

**Feature Branch**: `022-payment-collection`  
**Created**: 2026-05-13  
**Status**: Draft  
**Input**: User description: "Build the Payment Collection module after Booking Cancellation + No-show. Manage advance payment, balance payment, booking payment history, receipt generation, refund due handling, refund processing, payment status updates, and payment receipts. Do not generate final tax invoices in this module."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Collect Booking Payment From Booking View (Priority: P1)

Front desk, admin, or accounting staff open a booking payment tab, review booking totals, collect advance or balance payment, and receive a payment receipt number.

**Why this priority**: Check-in and front desk operations need a reliable way to collect advance and balance amounts before room assignment, check-in, or checkout.

**Independent Test**: Seed confirmed, pending-payment, hold, and checked-in bookings with balances; post valid and invalid payment requests and verify `BookingPayments`, `Bookings.PaidAmount`, `Bookings.BalanceAmount`, `Bookings.PaymentStatus`, and receipt number commit atomically.

**Acceptance Criteria**:

1. **Given** a Confirmed booking with INR 8,640 balance, **When** staff collects a successful UPI balance payment for INR 8,640, **Then** the system inserts a `BookingPayments` row, generates a `RCT-YYYY-NNNNNN` receipt, sets balance to zero, and marks payment status Paid.
2. **Given** payment method is Cash, **When** staff submits payment without transaction reference, **Then** the payment is accepted.
3. **Given** payment method is UPI, Card, BankTransfer, or PaymentGateway, **When** staff submits payment without transaction reference, **Then** the API rejects the request.
4. **Given** a stale booking RowVersion, **When** staff submits payment, **Then** the API returns conflict and no payment row or sequence increment is committed.

---

### User Story 2 - View Booking Payment History And Receipts (Priority: P1)

Staff view all successful, pending, failed, cancelled, and refunded booking-level payment records and print or download receipts for successful payments and refunds.

**Why this priority**: Operations and accounting need traceability for every payment attempt, payment receipt, and refund receipt without waiting for final invoice work.

**Independent Test**: Seed booking payments with multiple types, directions, statuses, methods, and references; call history and receipt endpoints and verify filtering, ordering, totals, and receipt payloads.

**Acceptance Criteria**:

1. **Given** a booking has advance and balance payments, **When** staff opens the Payments tab, **Then** the grid shows receipt number, type, method, direction, amount, status, paid date, reference, and print action.
2. **Given** a successful payment exists, **When** staff opens the receipt, **Then** the receipt displays hotel, booking, guest, amount, method, reference, paid date, and receipt number.
3. **Given** a failed or cancelled payment attempt exists, **When** staff views history, **Then** it appears in history but does not contribute to paid amount.
4. **Given** this module is used, **When** a receipt is generated, **Then** it is a payment, advance, or refund receipt and not a final tax invoice.

---

### User Story 3 - Payment Collection List For Balance Due Bookings (Priority: P1)

Staff open Billing & Payments -> Payment Collection to search bookings and collect payment for bookings with unpaid or partially paid balances.

**Why this priority**: Staff need a central queue for outstanding payments instead of opening each booking manually.

**Independent Test**: Seed hotel bookings across statuses, payment statuses, dates, guest names, and mobile numbers; query due bookings and verify only eligible hotel-scoped records with balances appear.

**Acceptance Criteria**:

1. **Given** a hotel has Unpaid and PartiallyPaid Confirmed bookings, **When** staff opens Payment Collection, **Then** the grid shows booking number, guest, mobile, check-in, checkout, total, paid, balance, status, and Collect action.
2. **Given** a booking is Cancelled, NoShow, Expired, or Failed with no balance to collect, **When** due bookings are loaded, **Then** it is excluded.
3. **Given** a Cancelled or NoShow booking has cancellation/no-show charge greater than paid amount, **When** due bookings are loaded, **Then** it may appear as balance collectible.

---

### User Story 4 - Process Refund Due (Priority: P1)

Accounting or authorized staff open Refund Due, select a cancelled or no-show booking with refund liability, process a refund, and receive a refund receipt number.

**Why this priority**: Cancellation/no-show modules create refund due amounts; the platform needs to close those liabilities before check-in and invoice modules expand.

**Independent Test**: Seed cancelled/no-show bookings with `RefundDueAmount`; process partial and full refunds and verify outgoing `BookingPayments` rows, refund receipt numbers, reduced refund due amount, and payment status transitions.

**Acceptance Criteria**:

1. **Given** a Cancelled booking has INR 4,000 refund due, **When** staff processes a successful UPI refund for INR 4,000, **Then** the system inserts an outgoing Refund payment, generates an `RF-YYYY-NNNNNN` receipt, sets refund due to zero, and marks payment status Refunded.
2. **Given** staff attempts refund greater than refund due, **When** the request is submitted, **Then** the API rejects it.
3. **Given** payment method is UPI, Card, BankTransfer, or PaymentGateway, **When** staff processes refund without transaction reference, **Then** the API rejects it.
4. **Given** user lacks refund permission, **When** they submit refund, **Then** the API returns forbidden.

---

### User Story 5 - Payment History Screen (Priority: P2)

Accounting staff open Billing & Payments -> Payment History and filter payment records by hotel, date range, type, method, status, direction, booking, guest, mobile, receipt number, and transaction reference.

**Why this priority**: Accounting users need a hotel-level payment audit surface independent of a single booking.

**Independent Test**: Seed payments across hotels, dates, methods, statuses, and guests; verify filters and paging return only authorized hotel-scoped rows.

**Acceptance Criteria**:

1. **Given** staff has `payment.view`, **When** they filter by receipt number, **Then** matching payment rows are returned.
2. **Given** staff filters by payment direction Out, **When** history loads, **Then** only refund/outgoing records are shown.
3. **Given** staff belongs to one hotel scope, **When** history loads, **Then** other hotels' records are not returned.

### Edge Cases

- Booking does not exist or belongs to another hotel.
- Payment method is inactive or mismatched with submitted payment mode.
- Payment amount is zero, negative, or exceeds balance when overpayment is disabled.
- Refund amount is zero, negative, or exceeds refund due.
- Currency does not match booking currency.
- Digital payment or refund is missing transaction reference.
- Duplicate transaction reference is submitted for the same hotel and method.
- Receipt sequence row is missing, inactive, or concurrently used.
- Sequence increment succeeds but payment insert fails; transaction must roll back both.
- Payment is submitted for Cancelled, NoShow, Expired, or Failed booking without collectible balance.
- Failed or cancelled attempts must not count toward paid amount.
- Successful payment correction must use reversal/adjustment rather than physical delete.
- Booking has existing refund due and new incoming balance collection attempt.
- Booking RowVersion changed since the UI loaded.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST expose `GET /api/v1/bookings/{bookingId}/payment-summary`.
- **FR-002**: Payment summary MUST return booking number, hotel, primary guest, mobile, check-in, checkout, booking status, payment status, grand total, paid amount, balance amount, refund due amount, currency, and RowVersion.
- **FR-003**: System MUST expose `GET /api/v1/bookings/{bookingId}/payments`.
- **FR-004**: Booking payments list MUST include payment type, direction, method, mode, amount, status, receipt number, paid date, transaction reference, gateway transaction id, remarks, and created-by information.
- **FR-005**: System MUST expose `POST /api/v1/bookings/{bookingId}/payments`.
- **FR-006**: Collect payment MUST validate booking scope, allowed booking status, payment amount, currency, active method, transaction reference rules, permission, and RowVersion.
- **FR-007**: Collect payment MUST generate receipt number and insert `BookingPayments` inside the same database transaction.
- **FR-008**: Collect payment MUST recalculate paid amount from successful incoming records and update `Bookings.PaidAmount`, `Bookings.BalanceAmount`, and `Bookings.PaymentStatus`.
- **FR-009**: Collect payment MUST allow PaymentType values `Advance`, `BookingPayment`, `BalancePayment`, `Deposit`, and `Adjustment`; Refund is used only by refund processing.
- **FR-010**: Collect payment MUST set PaymentDirection `In`.
- **FR-011**: System MUST expose `GET /api/v1/hotels/{hotelId}/payments/bookings-due`.
- **FR-012**: Due bookings list MUST return hotel-scoped bookings with balance due and allowed collection status, including cancelled/no-show exception cases when charge balance remains collectible.
- **FR-013**: System MUST expose `GET /api/v1/hotels/{hotelId}/payments`.
- **FR-014**: Payment history MUST support filters for hotel, date range, payment type, payment method, status, direction, booking number, guest name, mobile number, receipt number, and transaction reference.
- **FR-015**: System MUST expose `GET /api/v1/payments/{paymentId}/receipt`.
- **FR-016**: Receipt endpoint MUST return payment, booking, guest, hotel, amount, method, reference, paid date, receipt type, and print/download-friendly fields.
- **FR-017**: System SHOULD expose `POST /api/v1/payments/{paymentId}/send-receipt` as a placeholder contract for later notification integration.
- **FR-018**: System MUST expose `GET /api/v1/hotels/{hotelId}/refunds/due`.
- **FR-019**: Refund due list MUST include cancelled/no-show bookings with `RefundDueAmount > 0`.
- **FR-020**: System MUST expose `POST /api/v1/bookings/{bookingId}/refunds`.
- **FR-021**: Process refund MUST validate refund due amount, refund amount, method, transaction reference, permission, currency, and RowVersion.
- **FR-022**: Process refund MUST generate refund receipt number and insert a `BookingPayments` row with PaymentType `Refund`, PaymentDirection `Out`, PaymentStatus `Success`, and the refund amount.
- **FR-023**: Process refund MUST reduce `Bookings.RefundDueAmount` and update `Bookings.PaymentStatus` to Refunded when no refund due remains.
- **FR-024**: System MUST expose `GET /api/v1/bookings/{bookingId}/refunds`.
- **FR-025**: Successful payment rows MUST NOT be physically deleted or directly edited; corrections require adjustment or reversal workflow in a later/privileged flow.
- **FR-026**: Payment Collection MUST NOT generate final invoice, tax invoice PDF, guest folio settlement, OTA settlement, restaurant/laundry/minibar charges, or accounting ledger postings.
- **FR-027**: Admin navigation MUST include Billing & Payments with MVP entries Payment Collection, Payment History, and Refund Due.
- **FR-028**: Booking View MUST include or enhance a Payments tab with summary, Collect Payment, Process Refund, and payment history.
- **FR-029**: API authorization MUST support `payment.view`, `payment.collect`, `payment.refund`, `payment.print-receipt`, `payment.send-receipt`, `payment.cancel-pending`, `payment.adjust`, and `payment.export`.
- **FR-030**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, validation, conflict, and error responses.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST verify or add company-standard `BookingPayments` columns, constraints, and indexes, including receipt number uniqueness per hotel.
- **OR-002**: Feature MUST verify `HotelNumberSequences` supports active `Receipt` and `Refund` sequence types per hotel.
- **OR-003**: Payment and refund transactions MUST emit audit/status history entries when booking payment status changes or refund liability is closed.
- **OR-004**: Feature MUST document monitoring signals for payment collection failures, refund processing failures, receipt sequence conflicts, refund due aging, and payment history query latency.
- **OR-005**: Feature MUST document rollback strategy for Angular routes, API routes, and additive schema/index changes.

### Key Entities *(include if feature involves data)*

- **PaymentSummary**: Read model for booking totals and payment status shown in Booking View and collection screens.
- **BookingPayment**: Booking-level incoming or outgoing payment/refund record with receipt number, method, status, direction, and reference.
- **PaymentMethod**: Active master record for cash/card/UPI/bank/gateway/credit methods and transaction-reference behavior.
- **PaymentReceipt**: API/UI receipt projection generated from `BookingPayments`, not a separate MVP table.
- **RefundDueBooking**: Read model of cancelled/no-show bookings with refund liability.
- **HotelNumberSequence**: Hotel-scoped locked sequence source for receipt and refund receipt numbers.
- **BookingStatusHistory**: Audit/history entry for meaningful payment status changes.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Staff can collect a balance payment from Booking View in under 45 seconds for a normal booking.
- **SC-002**: Collect payment transaction updates `BookingPayments`, receipt sequence, booking paid/balance/payment status, and audit/history atomically in integration tests.
- **SC-003**: Refund processing closes refund due liabilities atomically and generates refund receipt numbers in integration tests.
- **SC-004**: Payment summary and history ignore Failed, Cancelled, Pending, and outgoing Refund records when calculating paid amount.
- **SC-005**: Receipt view can be printed or downloaded for successful payment and refund records.
- **SC-006**: OpenAPI documents all new request/response/error contracts and permission requirements.
- **SC-007**: Payment Collection, Payment History, Refund Due, and Booking View Payments tab render with typed Angular services and validation/error tests.

## Assumptions

- Existing company-standard schema already includes most `BookingPayments` MVP fields; implementation verifies and adds only missing columns/indexes.
- Paid amount is the sum of successful incoming payment rows minus approved adjustment/reversal logic only when such adjustment types are explicitly implemented.
- Refund due comes from cancellation/no-show processing and is stored in `Bookings.RefundDueAmount`.
- Hotel-local dates are used for UI filters; mutation timestamps are stored in UTC.
- Receipt PDF download may use a simple browser-print/download implementation for MVP; final tax invoice PDF remains a later Checkout + Invoice module.
- Live payment gateway capture/refund, gateway reconciliation, email, WhatsApp, ledger posting, split folio, and tax invoice generation are out of scope.
