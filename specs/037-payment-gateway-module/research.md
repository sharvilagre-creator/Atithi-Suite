# Research: Payment Gateway Module

## Decision: Webhook/payment verification is source of truth

**Rationale**: Browser callbacks are vulnerable to user interruption and cannot be trusted as final payment authority. The backend must process provider webhooks or provider status verification, validate signature, amount, currency, order id, and idempotency, then confirm bookings.

**Alternatives considered**: Browser callback confirmation was rejected because it violates backend-owned payment rules and fails when the customer never returns after payment.

## Decision: Provider-neutral gateway interface with Razorpay MVP

**Rationale**: The business flow should not depend on one gateway. Razorpay is a common India-first MVP provider and its Orders API supports amount, currency, receipt, and notes for internal correlation. Razorpay docs state order amounts are integer currency subunits and checkout signature verification uses HMAC SHA256 over order id and payment id.

**Sources**: Razorpay Orders API (`https://razorpay.com/docs/api/orders/`), Razorpay checkout integration/signature verification (`https://razorpay.com/docs/payments/payment-gateway/quick-integration/integration-steps/`), Razorpay webhook setup/security (`https://razorpay.com/docs/payments/dashboard/account-settings/webhooks/`).

**Alternatives considered**: Direct Razorpay-only service was rejected because requirements include Stripe, Cashfree, and PayU extension points.

## Decision: Store secret references, not secrets

**Rationale**: PaymentGatewaySettings stores ApiKeyReference, SecretReference, and WebhookSecretReference. Runtime resolution can map references to environment variables or a future secret manager. Frontend gets public checkout key only.

**Alternatives considered**: Storing encrypted secrets in SQL was deferred. It is possible later, but secret references keep MVP safer and aligned with the constitution.

## Decision: Repeatable SQL script for schema

**Rationale**: Existing Atithi Suite persistence uses repeatable SQL scripts for module tables/procedures. The module will add `payment-gateway-module.sql` with guarded `IF OBJECT_ID` table creation, indexes, constraints, seeds, permissions, and background job definition.

**Alternatives considered**: EF migrations were not chosen for this slice because the surrounding booking/payment module relies heavily on Dapper and SQL scripts.

## Decision: Serializable payment success transaction

**Rationale**: Payment success updates session, booking financials/status, receipt sequence, BookingPayments, and status history. A single serializable transaction with update locks prevents duplicate receipt/payment insertion under webhook retries.

**Alternatives considered**: Eventually-consistent confirmation was rejected because confirmation, payment ledger, and inventory state must not diverge.

## Decision: Hold expiry via existing background job surface

**Rationale**: The repository already has `BookingHoldExpiryJob` registered as a production-readiness background job stub. Implementing payment hold expiry there keeps operational screens consistent while allowing future Hangfire scheduling.

**Alternatives considered**: New scheduler infrastructure was rejected for MVP to avoid adding operational complexity.

## Decision: Angular admin MVP screens

**Rationale**: The current billing-payments UI uses standalone Angular components, typed services, and table/filter screens. New screens will follow that pattern and use `.scss` files with explicit mobile, tablet, desktop, and large breakpoints.

**Alternatives considered**: A single generic admin page was rejected because sessions, events, and settings have different operational workflows and permissions.
