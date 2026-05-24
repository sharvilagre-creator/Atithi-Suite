# Feature Specification: Payment Gateway Module

**Feature Branch**: `037-payment-gateway-module`  
**Created**: 2026-05-23  
**Status**: Draft  
**Input**: User description: "Plan and implement payment gateway module for online customer bookings. Cover numbered points 2 through 42 as requirements. Include SCSS breakpoints for mobile, tablet, desktop, and large screens. Backend webhook/payment verification is the source of truth."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Customer Pays For Online Booking (Priority: P1)

A customer searches availability, selects a room, gets a backend quote, enters guest details, creates a temporary booking hold, pays through the provider checkout, returns to a verification page, and receives confirmation only after backend webhook verification.

**Why this priority**: This is the core revenue path and the safest MVP slice.

**Independent Test**: Create a PayNow customer booking, receive a backend-created payment session/order, simulate a verified successful webhook, and confirm the booking plus BookingPayments row.

**Acceptance Criteria**:

1. **Given** a customer selects a room and PayNow, **When** the frontend submits the online booking request, **Then** the backend recalculates the amount and creates a Hold or PendingPayment booking plus a PaymentSession.
2. **Given** the gateway redirects the browser to success, **When** no webhook has been verified yet, **Then** the customer sees payment verification pending and the booking is not confirmed.
3. **Given** a valid paid webhook with matching amount, currency, booking, order, and signature, **When** the backend processes it, **Then** the payment session is Paid, BookingPayments has one success row, receipt number is generated once, and the booking becomes Confirmed in one transaction.

---

### User Story 2 - Payment Failure, Retry, And Hold Expiry (Priority: P1)

A customer whose payment fails can retry while the hold is valid. If the hold expires before successful payment, inventory is released and the booking/session is expired.

**Why this priority**: Prevents lost revenue, stranded holds, and unsafe double booking.

**Independent Test**: Simulate failed payment, create a retry session before hold expiry, then run hold expiry processing after expiry and verify inventory/status changes.

**Acceptance Criteria**:

1. **Given** a payment fails before hold expiry, **When** the failure event is processed, **Then** the booking remains PendingPayment and the customer can create a new payment session.
2. **Given** the hold has expired and no paid session exists, **When** hold expiry processing runs, **Then** BookingStatus becomes Expired, PaymentSessionStatus becomes Expired, and inventory is released.
3. **Given** only one active session is allowed per booking, **When** a retry session is created, **Then** any previous active unpaid session is no longer the active payable session.

---

### User Story 3 - Admin Operates Gateway Records (Priority: P2)

Admin, manager, and accountant users can view online payment sessions, gateway webhook events, gateway settings, and reconcile a session without exposing secrets.

**Why this priority**: Hotel operations need audit, support, and reconciliation workflows when gateway or webhook delivery fails.

**Independent Test**: As a permitted admin user, list sessions and events, save settings with secret references only, and run a manual reconcile action.

**Acceptance Criteria**:

1. **Given** a hotel has payment gateway settings, **When** an admin opens Payment Gateway Settings, **Then** they see provider/environment/reference fields but never actual gateway secrets.
2. **Given** webhook events exist, **When** an admin filters by provider/status/order/payment id, **Then** the system returns raw payload audit metadata and processing status.
3. **Given** a payment session is out of sync, **When** an admin clicks Reconcile, **Then** the backend calls the provider status API, compares amount/status, and applies only safe corrections.

---

### User Story 4 - Refund Processing (Priority: P3)

After cancellation/no-show creates refund due, an admin/accountant can request an online refund to the original gateway payment method and track asynchronous provider status.

**Why this priority**: Refunds are important, but can follow initial payment acceptance once the incoming path is safe.

**Independent Test**: Create a refund request for a paid gateway payment with accountant permission and verify PaymentGatewayRefunds plus outgoing BookingPayments behavior.

**Acceptance Criteria**:

1. **Given** a booking has RefundDueAmount, **When** an accountant requests a gateway refund, **Then** a PaymentGatewayRefund row is created and the provider refund call is invoked.
2. **Given** refund provider status is asynchronous, **When** refund is accepted but not settled, **Then** the system records Processing and waits for confirmation or reconciliation.

## Edge Cases

- Browser success callback arrives before the webhook: show pending verification and poll backend status.
- Browser never returns but gateway webhook succeeds: confirm from webhook and let customer see Confirmed later.
- Webhook arrives twice: record duplicate/ignored and do not insert duplicate BookingPayments.
- Signature verification fails: store failed event, do not process payment, and return a provider-appropriate failure response.
- Gateway amount, currency, booking id, or order id mismatch: mark event failed/suspicious and do not confirm.
- Payment succeeds after hold expiry: confirm only if inventory is still available; otherwise flag for manual reconciliation/refund.
- Customer attempts to access another customer's payment session: deny from backend ownership checks.
- Gateway secret/reference is missing: fail provider operation without exposing secret values in logs or responses.
- Refund provider accepts but later fails: keep refund request auditable and surface in reconciliation.

## Requirements *(mandatory)*

### Numbered Requirements Coverage

- **REQ-02**: System MUST implement the recommended online booking payment flow: customer selection, backend quote recalculation, booking hold/PendingPayment creation, gateway session/order creation, customer checkout, redirect page for UX, gateway webhook, backend signature/amount verification, payment success processing, booking confirmation, and notification.
- **REQ-03**: System MUST support BookingStatus values Hold, PendingPayment, Confirmed, Failed, Expired, and Cancelled, and PaymentStatus values Unpaid, Pending, Paid, Failed, RefundDue, and Refunded for online payment behavior.
- **REQ-04**: System MUST create a temporary inventory hold before payment, defaulting to a 10-15 minute expiry, and release the hold when payment fails permanently or expires.
- **REQ-05**: System MUST use a provider-neutral gateway abstraction with CreateOrderAsync, VerifyPaymentAsync, VerifyWebhookAsync, CreateRefundAsync, and GetPaymentStatusAsync, with Razorpay as the MVP provider and extension points for Stripe, PayU, and Cashfree.
- **REQ-06**: Frontend navigation MUST add Billing & Payments entries for Online Payment Sessions, Payment Gateway Events, and Payment Gateway Settings for MVP, with later room for collection/history/refund/reconciliation screens.
- **REQ-07**: Database design MUST retain existing Bookings, BookingPayments, PaymentMethods, HotelNumberSequences, HotelBillingSettings, and HotelIntegrationSettings integration and add PaymentGatewayProviders, PaymentGatewaySettings, PaymentSessions, PaymentGatewayEvents, and PaymentGatewayRefunds.
- **REQ-08**: PaymentGatewayProviders MUST store provider code/name, support flags, display order, active/inactive status, constraints, and seed RAZORPAY, STRIPE, CASHFREE, and PAYU.
- **REQ-09**: PaymentGatewaySettings MUST store hotel-wise provider configuration, environment, merchant id, public redirect URLs, default/enabled flags, and secret references only, never plain API secrets.
- **REQ-10**: PaymentSessions MUST link hotel, booking, gateway settings, provider, internal session number, gateway order/payment/signature, amount decimal and subunits, currency, purpose, status, customer contact, provider request/response JSON, URLs, expiry timestamps, failure reason, and idempotency key.
- **REQ-11**: PaymentGatewayEvents MUST store every webhook raw payload, headers, event id/type, provider, related order/payment/session/booking, signature metadata, processing status, errors, and duplicate protection.
- **REQ-12**: PaymentGatewayRefunds MUST store online refund requests, provider payment/refund ids, amount decimal/subunits, currency, status, request/response JSON, requested actor, and failure details.
- **REQ-13**: Customer flow MUST expose quote, online booking/hold/session creation, frontend checkout options containing only public checkout data, redirect UX, polling status endpoint, and webhook endpoint.
- **REQ-14**: PaymentSessionStatus MUST map gateway lifecycle to Created, Initiated, Authorized, Paid/Captured, Failed, Cancelled, Expired, and Refunded; booking status MUST derive only from backend payment processing.
- **REQ-15**: Successful payment confirmation MUST update PaymentSession, BookingPayments, booking financial fields, booking status, inventory state, status history, receipt number, and notifications in one database transaction.
- **REQ-16**: Successful gateway payment MUST insert BookingPayments using PaymentMode PaymentGateway and gateway transaction references so online and manual payments share reporting.
- **REQ-17**: API surface MUST include customer online booking, create/retry payment session, get session, get booking payment status, public gateway webhooks, admin session/event lists, event details, and reconciliation action.
- **REQ-18**: Create Online Booking request MUST support hotel/stay/guest/room/payment option/provider/terms/idempotency fields and MUST reject client-controlled payable totals.
- **REQ-19**: Create Online Booking response MUST include booking state and a backend-created paymentSession with provider, gatewayOrderId, decimal/subunit amount, currency, expiry, and checkoutOptions with public key only.
- **REQ-20**: Webhook processing MUST read raw body, capture headers, identify provider, verify signature, store event, check duplicate id, parse event, find session, validate amount/currency/status, process idempotently, update session, insert BookingPayments, confirm booking/release inventory, write history, queue notification, and return success only after safe record/process.
- **REQ-21**: Webhook idempotency MUST use ProviderId+EventId, GatewayPaymentId lookup, and BookingPayments transaction/idempotency checks to prevent duplicate payment rows.
- **REQ-22**: Webhook security MUST use HTTPS in production, raw-body signature verification, no trust in browser callback parameters, amount/currency/order/payment uniqueness checks, race handling, no secret logging, and idempotent processing.
- **REQ-23**: Payment success transaction MUST lock PaymentSession, load Booking, validate not already Paid, validate amount/currency, generate receipt once, insert payment, update session/booking/status history, commit, then queue notifications.
- **REQ-24**: Payment failure MUST mark session failed with code/reason, keep booking PendingPayment until hold expiry, allow retry until hold expiry, expire/release after hold expiry, and optionally notify the customer.
- **REQ-25**: Hold expiry processing MUST run as a background job, find Hold/PendingPayment bookings past HoldExpiresOnUtc, expire unpaid bookings/sessions, release inventory, and insert status history.
- **REQ-26**: Retry payment MUST create a new PaymentSession for the same BookingId while hold is valid, keep old sessions for audit, enforce one active session at a time, and recalculate/validate amount before creating the new gateway order.
- **REQ-27**: Pay Balance Online MUST create PaymentSession with purpose BalancePayment for confirmed bookings with balance due, then insert BookingPayments and update PaymentStatus after verified success.
- **REQ-28**: Online refund MUST require admin/accountant permission, create PaymentGatewayRefunds, call provider refund API, insert outgoing BookingPayments only when safely accepted/confirmed, update RefundDueAmount, and support async refund events.
- **REQ-29**: Online Payment Sessions admin screen MUST provide hotel/date/provider/status/booking/order/payment/mobile filters, required grid columns, and View/Reconcile/Retry Webhook/Open Booking actions.
- **REQ-30**: Payment Gateway Events admin screen MUST provide provider/event/status/date/order/payment/booking filters, required grid columns, and View Payload/Retry Processing/Mark Ignored/Open Session/Open Booking actions.
- **REQ-31**: Payment Gateway Settings admin screen MUST provide hotel/provider/environment/merchant id/key reference/secret reference/webhook secret reference/webhook URL/success URL/failure URL/default/enabled/status fields plus Save/Test Connection/Set Default/Disable actions.
- **REQ-32**: Reconciliation MVP MUST support manual reconciliation of one payment session by calling provider status, comparing gateway amount/status to internal state, and applying safe corrections.
- **REQ-33**: Application contracts MUST include IPaymentGatewayService and IPaymentGatewayFactory with provider-specific implementations behind the abstraction.
- **REQ-34**: Amount handling MUST store decimal money in DB and send integer subunits to gateways; INR MVP MUST convert Amount * 100.
- **REQ-35**: Business rules MUST enforce backend quote recalculation, no frontend-decided payable amount, session amount matching booking payable amount, no browser-only confirmation, verified signatures, idempotent webhooks, success BookingPayments insert, one-time receipt generation, retry until hold expiry, inventory release on expiry, customer session ownership, no frontend secrets, and refund permission.
- **REQ-36**: Common failure cases MUST be handled: closed payment window, no browser return, duplicate webhook, paid after hold expiry, amount mismatch, and signature failure.
- **REQ-37**: Notifications MUST be queued for BOOKING_CONFIRMED, PAYMENT_RECEIVED, PAYMENT_FAILED, BOOKING_HOLD_EXPIRED, and REFUND_PROCESSED.
- **REQ-38**: Permissions MUST include payment-gateway.settings.view/manage, payment-gateway.session.view/reconcile, payment-gateway.event.view/retry, payment-gateway.refund.create/view, mapped to Super Admin, Hotel Admin, Accountant, Manager, and Front Desk responsibilities.
- **REQ-39**: Security checklist MUST be implemented or documented: HTTPS, externalized/encrypted secrets, separate sandbox/live, signature verification, raw body, idempotency, amount/currency validation, ownership checks, rate limiting, no secret logs, no frontend secrets, no redirect trust, and permission-protected reconciliation.
- **REQ-40**: Development sequence MUST prioritize provider/settings schema, settings screen, sessions, create session API, customer online booking hold, Razorpay provider, frontend checkout integration, events/webhook, success/failure transactions, hold expiry, retry, admin screens, refunds, reconciliation, notifications, and dashboard integration.
- **REQ-41**: MVP MUST implement Razorpay-compatible order/session creation, sandbox/live settings, customer checkout payload, webhook verification, payment success and booking confirmation, failure handling, hold expiry job, session list, event log, and retry; multi-provider, automatic settlement, saved cards, recurring payments, disputes, and chargebacks are later.
- **REQ-42**: Final production flow MUST confirm bookings only after verified webhook/payment processing, insert BookingPayments, keep inventory booked after confirmation, send receipt/booking notifications, and release inventory when payment expires.

### Functional Requirements

- **FR-001**: Frontend MUST never send or decide payable amount for payment session creation; it may display backend amounts only.
- **FR-002**: Backend MUST recalculate or re-read authoritative booking balance before every session/order creation and verify session amount equals payable amount.
- **FR-003**: Webhook handler MUST use the raw request body for provider signature verification and persist raw payload for audit before/while processing.
- **FR-004**: Browser callback/redirect endpoints MUST be UX-only and MUST not confirm bookings.
- **FR-005**: Customer payment-session APIs MUST enforce booking ownership.
- **FR-006**: Admin/refund/reconciliation APIs MUST enforce permission policies and hotel access.
- **FR-007**: API changes MUST be documented in OpenAPI with schemas, authorization, and error responses.
- **FR-008**: Angular admin screens MUST include SCSS with breakpoints for mobile, tablet, desktop, and large screen layouts.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST add repeatable SQL migration scripts for gateway tables, indexes, constraints, provider seed data, permissions, and background job definition.
- **OR-002**: Feature MUST avoid storing gateway secrets in plain text; only secret references are persisted.
- **OR-003**: Feature MUST emit structured logs without secrets and store gateway events for audit/reconciliation.
- **OR-004**: Feature MUST document rollback: disabling settings/provider stops new sessions while retaining historical sessions/events/payments.
- **OR-005**: Feature MUST include backend unit/integration tests for amount conversion, session creation, webhook signature/idempotency, success transaction, failure handling, ownership, and permissions; Angular service/UI tests for admin screens and checkout status.

### Key Entities *(include if feature involves data)*

- **PaymentGatewayProvider**: Provider master for Razorpay, Stripe, Cashfree, PayU with capability flags and status.
- **PaymentGatewaySetting**: Hotel-specific enabled/default provider configuration, environment, merchant id, URLs, and secret references.
- **PaymentSession**: Customer/admin-visible payment attempt linked to a booking, gateway setting/provider, order/payment ids, amount, currency, lifecycle status, expiry, and provider JSON.
- **PaymentGatewayEvent**: Immutable-ish audit log of webhook payloads and processing results with duplicate detection.
- **PaymentGatewayRefund**: Online refund request/tracking row linked to booking/session/payment with provider refund status.
- **BookingPayment**: Existing payment ledger row inserted after verified gateway success/refund so reports stay unified.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A PayNow customer booking can be created and confirmed through a verified webhook without relying on browser callback.
- **SC-002**: Duplicate successful webhooks for the same event/payment produce exactly one BookingPayments row and one receipt number.
- **SC-003**: A failed payment can be retried while the hold is valid; expired holds release inventory and cannot create new payment sessions.
- **SC-004**: No API response or Angular bundle contains provider API secret or webhook secret values.
- **SC-005**: Admin users can filter sessions/events and save gateway settings with responsive layouts at mobile, tablet, desktop, and large breakpoints.

## Assumptions

- Razorpay is the MVP provider, but provider-neutral interfaces and database provider master are implemented now.
- Secret references resolve through environment/secret-manager naming in MVP; the real Key Vault/Secret Manager integration can be swapped behind the resolver.
- Existing customer identity, booking quote, reservation, booking payment, notification, and permission modules are reused.
- Existing date-wise inventory and booking stored procedures remain the authoritative inventory mutation path.
- The current Angular app supports component-level SCSS through `styleUrl`/`styleUrls` when SCSS dependency is available; otherwise CSS-compatible SCSS files are still valid.
