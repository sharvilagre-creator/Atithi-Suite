# Research: Payment Collection

## Decision: Use `BookingPayments` As The MVP Ledger

**Rationale**: The company-standard booking schema already includes `BookingPayments` fields for `PaymentType`, `PaymentDirection`, `PaymentAmount`, `CurrencyCode`, `PaymentStatus`, `PaymentMode`, `ReceiptNumber`, `TransactionReference`, `GatewayTransactionId`, actor fields, and `RowVersion`. Using one table for incoming payments and outgoing refunds keeps the first payment module simple and auditable.

**Alternatives considered**: Adding `PaymentReceipts`, `RefundRequests`, `RefundApprovals`, and `PaymentGatewayLogs` now was rejected for MVP because approval workflows, gateway logs, and external settlement are later accounting/payment-gateway concerns.

## Decision: Generate Receipt Numbers In The Payment Transaction

**Rationale**: Receipt numbers must be unique per hotel and must not be generated without a corresponding successful payment/refund row. Locking `HotelNumberSequences` with update/hold semantics and incrementing inside the same transaction as `BookingPayments` insert prevents gaps caused by failed application operations and avoids duplicate numbers under concurrency.

**Alternatives considered**: Application-side sequence generation was rejected because it is not safe under concurrent staff activity. Generating receipt after insert was rejected because it can leave successful rows without receipt numbers if the second step fails.

## Decision: Recalculate Booking Financial State On Backend

**Rationale**: The backend is authoritative for payment state. After every successful incoming payment or outgoing refund, the service recalculates booking paid amount, balance amount, refund due amount, and payment status from persisted rows and booking totals. Angular may show hints but cannot decide final status.

**Alternatives considered**: Trusting client-submitted paid/balance amounts was rejected because it can drift across browser sessions and is bypassable. Incrementing stored paid amount without recalculation was rejected because corrections and failed/cancelled attempts can make stored totals stale.

## Decision: Treat Receipts As Projections, Not Invoices

**Rationale**: The module must produce payment, advance, and refund receipts only. A receipt projection from `BookingPayments` plus booking/hotel/guest details is enough for MVP print/download. Tax invoice, folio settlement, invoice numbering, and charge breakdown belong to Checkout + Invoice.

**Alternatives considered**: Generating invoice PDFs now was rejected because it would require folio, tax invoice, extra-charge, and checkout semantics that are explicitly out of scope.

## Decision: Enforce Payment Method Reference Rules In Backend

**Rationale**: Cash can be accepted without a reference, while Card, UPI, BankTransfer, and PaymentGateway require a transaction reference. CorporateCredit and TravelAgentCredit are optional in MVP but must still be auditable. Backend validation keeps web and future mobile behavior consistent.

**Alternatives considered**: UI-only reference validation was rejected because payment rules are security- and audit-relevant business rules.

## Decision: Allow Payment Collection Only For Financially Eligible Bookings

**Rationale**: Normal collection is allowed for Confirmed, PendingPayment, Hold, and CheckedIn. Cancelled/NoShow/Expired/Failed bookings should not accept normal payments except when cancellation/no-show charges leave a real balance to collect. This preserves lifecycle correctness while supporting balance collection created by the previous module.

**Alternatives considered**: Blocking all Cancelled/NoShow collection was rejected because cancellation/no-show charges can exceed paid amounts. Allowing every booking status was rejected because it would permit payments against failed or expired operational records with no current liability.

## Decision: Defer Send Receipt And Gateway Automation

**Rationale**: MVP needs print/download and a stable `send-receipt` contract placeholder. Email, WhatsApp, live gateway capture, automated bank refunds, settlement reconciliation, and gateway logs should be implemented with Notification, Payment Gateway, and Accounting modules.

**Alternatives considered**: Implementing notification and gateway integration now was rejected because it expands scope and creates external dependency risk before core payment ledger behavior is stable.

