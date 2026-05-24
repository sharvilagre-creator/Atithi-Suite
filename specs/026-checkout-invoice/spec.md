# Feature Specification: Checkout + Invoice Module

**Feature Branch**: `026-checkout-invoice`
**Created**: 2026-05-14
**Status**: Draft
**Input**: Operational specification supplied for checkout, departures, invoice generation, folio close, booking checkout, and room release.

## User Scenarios & Testing

### Scenario 1 - View Departures

Front desk staff can open a departures list for a selected hotel/date and see checked-in bookings due or overdue for checkout with folio totals, payments, balance, room details, and quick actions.

**Acceptance Criteria**

1. Given a hotel and departure date, when staff opens departures, then checked-in bookings with `CheckoutDate <= selected date` are shown.
2. Given a booking has balance due, when departures loads, then the row clearly shows payment status and balance.
3. Given a checked-out booking, when invoice list is opened, then issued invoice and checked-out state are available from invoice screens.

### Scenario 2 - Review Checkout Readiness

Staff can open checkout for a booking and review booking summary, room assignment, folio, payments, billing details, and readiness checks before finalizing.

**Acceptance Criteria**

1. Given booking status is not `CheckedIn`, when readiness is requested, then checkout is blocked with an issue.
2. Given the folio is not `Open`, when readiness is requested, then checkout is blocked.
3. Given balance is greater than zero, when no override is requested, then checkout is blocked and staff is guided to collect payment.

### Scenario 3 - Generate Invoice Preview

Staff can generate an invoice preview from current folio data without consuming an invoice number.

**Acceptance Criteria**

1. Given valid billing details, when preview is requested, then room charges and posted folio charges are returned as invoice lines.
2. Given voided charges exist, when preview is requested, then voided charges are excluded.
3. Given preview is requested multiple times, then no invoice number is consumed or persisted.

### Scenario 4 - Confirm Checkout

Staff can confirm checkout in one transaction that issues the invoice, closes folio, marks booking checked out, and releases rooms as vacant/dirty.

**Acceptance Criteria**

1. Given a checked-in booking with open folio and zero balance, when checkout is confirmed, then an invoice is issued and booking becomes `CheckedOut`.
2. Given assigned rooms, when checkout succeeds, then assignments become `CheckedOut`, rooms become `Vacant` + `Dirty`, and room status history is inserted.
3. Given any validation or persistence step fails, when checkout is confirmed, then no partial invoice/status/room changes remain committed.

### Scenario 5 - View and Print Invoices

Accounts/front desk staff can list, open, print, and browser-download issued invoices.

**Acceptance Criteria**

1. Given issued invoices exist for a hotel/date range, when invoice list is opened, then invoice number, booking, billing name, totals, paid, balance, and status are shown.
2. Given an invoice is opened, when staff prints, then invoice header, billing, line items, tax breakdown, payment summary, and authorized signature area are visible.

## Requirements

### Functional Requirements

- **FR-001**: The system MUST expose a departures list API scoped by hotel and date.
- **FR-002**: The system MUST expose checkout readiness for a booking.
- **FR-003**: The system MUST expose invoice preview without generating an invoice number.
- **FR-004**: The system MUST confirm checkout only for `CheckedIn` bookings.
- **FR-005**: The system MUST require an open main guest folio before checkout.
- **FR-006**: The system MUST recalculate folio totals on the backend before preview and confirm.
- **FR-007**: The system MUST require zero balance unless balance override is requested and permitted.
- **FR-008**: The system MUST generate invoice numbers only during final checkout confirmation.
- **FR-009**: The system MUST persist invoice header, invoice lines, and tax breakdown snapshots.
- **FR-010**: The system MUST close the folio after checkout.
- **FR-011**: The system MUST update booking status to `CheckedOut` and set `CheckedOutOnUtc`.
- **FR-012**: The system MUST update active room assignments to `CheckedOut`.
- **FR-013**: The system MUST update rooms to `Vacant` occupancy and `Dirty` housekeeping.
- **FR-014**: The system MUST insert booking status and room status history.
- **FR-015**: The system MUST expose invoice detail and invoice list APIs.
- **FR-016**: The Angular UI MUST include departures, checkout screen, invoice preview/confirm, invoice view/print, and invoice list MVP screens.

### Non-Functional Requirements

- Checkout confirmation MUST use a serializable transaction and row-version checks where supplied.
- Backend business rules MUST be authoritative; Angular may only present hints and client-side affordances.
- APIs MUST be role/policy protected for staff, manager, accounts, and admin workflows.
- Invoice data MUST remain a snapshot and not depend on later changes to rates, tax profiles, or charge types.

## Entities

- `CheckOutRecord`: Audit record for checkout action and balance/operational checklist decisions.
- `Invoice`: Final invoice header snapshot.
- `InvoiceLine`: Room/extra charge line snapshot.
- `InvoiceTaxBreakdown`: Tax grouping snapshot by profile/rate.
- Existing entities: `Bookings`, `BookingRoomAssignments`, `BookingDailyRates`, `BookingPayments`, `GuestFolios`, `FolioCharges`, `Rooms`, `RoomStatusHistory`, `BookingStatusHistories`, `HotelNumberSequences`.

## Edge Cases

- Early checkout: show warning in readiness; MVP does not recalculate charges automatically.
- Late checkout: show warning; staff can post a folio charge before checkout.
- Multi-room booking: MVP checks out all active rooms together.
- Existing invoice: checkout is blocked if an issued invoice already exists for the booking/folio.
- Overpayment/refund due: readiness warns and invoice shows balance as zero.

## Success Metrics

- Staff can complete the checkout workflow for a fully paid checked-in booking end-to-end.
- Invoice list/view/print is available immediately after checkout.
- Folio closes and room status changes happen transactionally with invoice issuance.
