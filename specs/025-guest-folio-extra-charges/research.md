# Research: Guest Folio + Extra Charges Module

## Decision: One Main Folio Per Checked-in Booking For MVP

**Rationale**: The requested first version needs a running bill for the stay, not split billing. A unique open main folio per booking keeps checkout simple and prevents multiple balances competing as the source of truth.

**Alternatives considered**:

- Split folios now: rejected because it adds allocation, transfer, statement, and checkout settlement complexity before the core folio is proven.
- No persisted folio header: rejected because folio number/status/closure and checkout readiness need durable state.

## Decision: Create Or Ensure Folio During Check-in

**Rationale**: Check-in is the lifecycle point where a guest becomes in-house and can receive stay charges. Creating the folio there makes In-house Guests, Booking View, and Post Extra Charge workflows consistent.

**Alternatives considered**:

- Create folio at reservation confirmation: rejected because non-arriving bookings should not have active in-house folios.
- Create only on first charge: rejected because staff need to view a running room/payment balance before extras are posted.

## Decision: Use BookingDailyRates For Room Charges

**Rationale**: The existing booking pipeline already creates stayed-date room rate rows. Reading room charges from `BookingDailyRates` avoids duplicate room-charge accounting until a future Night Audit module intentionally posts daily room charges into the folio ledger.

**Alternatives considered**:

- Duplicate booking room charges into `FolioCharges` at check-in: rejected because it risks drift between booking totals and folio totals.
- Night audit now: rejected because it is explicitly out of MVP scope.

## Decision: Use FolioCharges Only For Extra Charges In MVP

**Rationale**: Extra charges need immutable financial rows, status, tax calculation, source reference, and void metadata. `FolioCharges` provides that without changing existing booking rate rows.

**Alternatives considered**:

- Store extras directly on `Bookings`: rejected because extras are many line items with audit and source references.
- Reuse `BookingPayments`: rejected because payments are money received/refunded, not charges.

## Decision: Read Payments From BookingPayments

**Rationale**: Payment Collection already uses `BookingPayments` as the booking-level payment/refund ledger. The folio can project successful incoming payments as credits and successful outgoing refunds as reduced paid amount without creating another payment table.

**Alternatives considered**:

- Add `FolioPayments`: rejected for MVP because it duplicates payment state and reconciliation.
- Copy payments into folio lines: rejected because source-of-truth drift would be easy.

## Decision: Store Recalculated Folio Totals

**Rationale**: Persisted totals make folio lists and in-house balance views fast, while source rows remain authoritative for recalculation. Totals should be recalculated after charge posting, charge voiding, payment collection, refund processing, and booking modification.

**Alternatives considered**:

- Calculate every total only on reads: rejected for folio list and in-house queries where many rows need balance.
- Trust frontend totals: rejected by constitution because backend owns financial calculations.

## Decision: Backend Calculates Tax And Net Amounts

**Rationale**: Angular can preview values, but tax and net amounts affect checkout/invoice preparation and must be backend-authoritative. Active `TaxProfiles` supply tax percentage at posting time; the resulting percentage and amount are copied to the charge row for audit stability.

**Alternatives considered**:

- Let users edit final net amount: rejected for MVP except a future controlled adjustment permission.
- Recalculate historical charge tax from current tax profile on every read: rejected because tax profiles may change over time.

## Decision: Void Instead Of Delete

**Rationale**: Financial charge history must be traceable. Voiding preserves the original row, actor, timestamp, reason, and source reference while excluding the line from totals.

**Alternatives considered**:

- Delete wrong charges: rejected because it breaks auditability.
- Reverse-only entries: deferred because the MVP void model is enough for wrong manual charges; reversal entries can be added later for accounting-ledger style flows.

## Decision: Folio Statement Is Provisional, Not Invoice

**Rationale**: The next Checkout + Invoice module will generate final official invoices. This module prepares totals and provides a guest preview labeled `Folio Statement / Provisional Bill`.

**Alternatives considered**:

- Generate final invoice from folio detail: rejected because checkout state transitions, settlement, invoice numbers, and room checkout belong to the next module.
