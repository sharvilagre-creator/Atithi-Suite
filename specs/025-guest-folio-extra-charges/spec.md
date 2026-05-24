# Feature Specification: Guest Folio + Extra Charges Module

**Feature Branch**: `025-guest-folio-extra-charges`  
**Created**: 2026-05-13  
**Status**: Draft  
**Input**: User description: "Develop Guest Folio + Extra Charges module covering screens, database tables, posting flows, validations, permissions, and checkout/invoice preparation."

## User Scenarios & Testing

### User Story 1 - View Running Guest Folio (Priority: P1)

Front desk and accounts staff can open a checked-in booking folio and see a reliable running bill: room charges, extra charges, taxes, discounts, successful payments, refunds, and balance.

**Why this priority**: This is the core operational value of the module and prepares the next Checkout + Invoice module.

**Independent Test**: Seed a checked-in booking with `BookingDailyRates`, posted `FolioCharges`, and `BookingPayments`; open the folio endpoint and screen and verify the calculated balance is correct.

**Acceptance Criteria**:

1. **Given** a checked-in booking has room charges of INR 10000, extra charges of INR 2000, and successful incoming payments of INR 5000, **When** staff opens the folio, **Then** the summary shows INR 7000 balance plus the correct tax/discount breakdown from source rows.
2. **Given** a booking is not checked in, **When** staff requests its folio for charge posting, **Then** the system blocks posting and returns a validation error.
3. **Given** a checked-in booking has no folio, **When** staff opens or posts to the folio, **Then** the backend creates one open main folio if one does not already exist.

---

### User Story 2 - Post Extra Charge (Priority: P1)

Front desk, laundry, restaurant, spa, or housekeeping staff can post an extra charge to an open folio using an active charge type. The backend calculates gross, tax, and net amounts.

**Why this priority**: Extra charges are the main new mutation in this module and must be available before checkout.

**Independent Test**: Post a Laundry charge with quantity 2, unit amount 100, discount 0, and GST 12%; verify a `FolioCharges` row with gross 200, tax 24, net 224 and updated folio balance.

**Acceptance Criteria**:

1. **Given** a booking is `CheckedIn` and its folio is `Open`, **When** staff posts an active charge type with valid quantity and amount, **Then** the charge is stored as `Posted` and folio totals are recalculated.
2. **Given** Angular calculates a different net amount than the backend, **When** the charge is posted, **Then** the backend amount wins and the response returns backend-calculated values.
3. **Given** a charge type is inactive, **When** staff attempts to use it, **Then** the backend rejects the posting.

---

### User Story 3 - Manage Charge Type Master (Priority: P1)

Admin or manager users can maintain active/inactive charge types such as Laundry, Restaurant, Mini Bar, Room Service, Parking, and Room Damage.

**Why this priority**: Charge posting depends on controlled, taxable, categorized charge types.

**Independent Test**: Create, edit, list, and deactivate charge types; verify code uniqueness, category/status validation, default tax profile, and posting only allows active charge types.

**Acceptance Criteria**:

1. **Given** a user creates `LAUNDRY`, **When** the code already exists, **Then** the system rejects the duplicate.
2. **Given** a charge type is inactive, **When** the post-charge screen loads charge types, **Then** inactive types are excluded from selectable posting values.

---

### User Story 4 - Void Posted Charge (Priority: P2)

Authorized users can void a wrong posted charge with a required reason. The charge remains visible and audit-safe; no financial charge row is deleted.

**Why this priority**: Hotels need corrections before checkout without destroying financial history.

**Independent Test**: Void a posted charge with a row version and reason; verify status becomes `Voided`, void metadata is set, the row remains visible, and totals exclude it.

**Acceptance Criteria**:

1. **Given** a charge is `Posted`, **When** an authorized user voids it with a reason, **Then** the charge status changes to `Voided` and the folio balance decreases accordingly.
2. **Given** a charge is already voided or the folio is closed, **When** a user tries to void it, **Then** the backend rejects the request.

---

### User Story 5 - Print Provisional Folio Statement (Priority: P2)

Staff can print a provisional folio statement showing the guest, stay, charge/payment lines, running balance, and clear labeling that it is not the final tax invoice.

**Why this priority**: Guests often ask for a bill preview before checkout.

**Independent Test**: Generate a statement projection for a folio and verify charges are debit lines, payments/refunds are credit/debit according to direction, and the title is `Folio Statement / Provisional Bill`.

**Acceptance Criteria**:

1. **Given** a folio has charges and payments, **When** staff prints the statement, **Then** it includes hotel, guest, booking, room, dates, folio number, lines, totals, payments, and balance.
2. **Given** staff prints a folio statement, **When** the document is rendered, **Then** it is not labeled as an invoice.

### Edge Cases

- A charge post is submitted twice with the same source reference number from POS or Laundry.
- A payment has status `Failed`; it must be visible in payments but must not reduce balance.
- A refund is stored as `PaymentDirection = Out` and successful; it must increase the balance by reducing paid amount.
- A charge discount exceeds gross amount.
- A selected tax profile is inactive, expired, or missing.
- A stale `RowVersion` is submitted while another staff member posted or voided a charge.
- A checkout module attempts to close a folio while another charge post is in progress.

## Requirements

### Functional Requirements

- **FR-001**: System MUST maintain a Charge Type Master with code, name, category, default tax profile, default rate, taxability, manual rate flag, quantity requirement, refundability, display order, status, and description.
- **FR-002**: System MUST create one open main `GuestFolios` row for a booking when check-in succeeds or when a checked-in booking folio is first opened and no open main folio exists.
- **FR-003**: System MUST enforce one open main folio per booking for MVP.
- **FR-004**: System MUST display folio header details: booking number, folio number, guest, room, room type, check-in, checkout, booking status, folio status, and payment status.
- **FR-005**: System MUST calculate room charges from `BookingDailyRates` for MVP and MUST NOT duplicate room charges into `FolioCharges`.
- **FR-006**: System MUST store extra charges in `FolioCharges`.
- **FR-007**: System MUST display payments from existing `BookingPayments` and MUST NOT create a separate folio payment table for MVP.
- **FR-008**: System MUST calculate gross, taxable, tax, and net charge amounts in the backend.
- **FR-009**: System MUST reject charge posting unless booking status is `CheckedIn`, folio status is `Open`, charge type is active, quantity is greater than 0, unit amount is non-negative, discount does not exceed gross, and selected tax profile is active.
- **FR-010**: System MUST recalculate folio totals after charge posting, charge voiding, payment collection, refund processing, and booking modification.
- **FR-011**: System MUST keep posted charge rows immutable for amount fields after posting except status/void metadata; wrong charges MUST be voided or reversed instead of deleted.
- **FR-012**: System MUST allow only authorized users to void charges and require a void reason.
- **FR-013**: System MUST show voided charges in the folio grid while excluding them from payable totals.
- **FR-014**: System MUST expose a folio detail API including booking summary, folio summary, room charges, extra charges, payments, and balance.
- **FR-015**: System MUST expose APIs for charge type CRUD, folio list, charge posting, charge voiding, and provisional statement projection.
- **FR-016**: System MUST add Billing & Payments navigation entries for Guest Folio, Post Extra Charges, Charge Type Master, Folio Statement, and Folio Adjustments, with MVP screens for the first three and statement print from detail.
- **FR-017**: System MUST add shortcuts from In-house Guests and Booking View to View Folio and Post Charge.
- **FR-018**: System MUST integrate Collect Payment actions with the existing Payment Collection module.
- **FR-019**: System MUST keep the final tax invoice out of this module; Checkout + Invoice will generate the official invoice later from the folio.
- **FR-020**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-021**: If the feature changes booking, pricing, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend.

### Operational Requirements

- **OR-001**: Feature MUST add schema/migration support for `ChargeTypes`, `GuestFolios`, and `FolioCharges` plus required indexes and seed charge types.
- **OR-002**: Feature MUST define audit events for folio creation, charge posting, charge voiding, statement printing, and folio close preparation.
- **OR-003**: Feature MUST define monitoring for charge posting failures, void conflicts, stale row versions, folio recalculation mismatches, statement print failures, and folio query latency.
- **OR-004**: Feature MUST document rollback for schema deployment, seed data, routes, and API endpoints without changing existing payment rows.

### Key Entities

- **ChargeType**: Master record for selectable extra charge types and defaults.
- **GuestFolio**: Running account for one booking/stay; MVP uses one open main folio per checked-in booking.
- **FolioCharge**: Posted/voided extra charge line stored against a folio.
- **FolioPaymentLine**: Read-only projection from `BookingPayments`.
- **FolioStatement**: Printable provisional projection from folio, charges, room rates, and payments.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Staff can open a checked-in guest folio from In-house Guests or Booking View in two clicks or fewer.
- **SC-002**: Staff can post a common extra charge in under 45 seconds after selecting the booking.
- **SC-003**: Backend recalculation produces the expected balance for seeded room charges, extra charges, incoming payments, and outgoing refunds in integration tests.
- **SC-004**: No charge post, void, or payment integration test leaves folio totals inconsistent with source rows.
- **SC-005**: Provisional folio statement prints with no final invoice wording.

## Assumptions

- Existing authentication, hotel scope, role/permission infrastructure, and Angular guards are reused.
- Existing `BookingPayments` remains the source for payment/refund lines in MVP.
- Existing `TaxProfiles`, `Currencies`, `Hotels`, `Bookings`, `Guests`, `Rooms`, `Users`, and `BookingDailyRates` tables are available.
- `Rooms.Id` is `UNIQUEIDENTIFIER`, matching `FolioCharges.RoomId`.
- Advanced split folio, company folio, night audit, POS integrations, accounting ledger posting, and final invoice generation are deferred.
