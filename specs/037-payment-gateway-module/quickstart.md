# Quickstart: Payment Gateway Module

## 1. Apply Database Script

Run the repeatable SQL script after existing booking/payment scripts:

```powershell
sqlcmd -S <server> -d <database> -i src/AtithiSuite.Infrastructure/Persistence/Sql/Payments/payment-gateway-module.sql
```

## 2. Configure Secrets

Store gateway settings with references only:

```text
ApiKeyReference = Env:Payments__Razorpay__KeyId
SecretReference = Env:Payments__Razorpay__KeySecret
WebhookSecretReference = Env:Payments__Razorpay__WebhookSecret
```

Set matching environment variables for local sandbox.

## 3. Create Gateway Setting

Use admin API or UI:

```http
POST /api/v1/admin/payment-gateway-settings
Authorization: Bearer <admin-token>
```

The response returns secret references, not secret values.

## 4. Create PayNow Booking

Customer creates an online booking with `paymentOption = "PayNow"` and optional `gatewayProviderCode = "RAZORPAY"`.

The backend recalculates quote, creates a booking hold, creates a PaymentSession, creates a provider order, and returns checkout options with public key only.

## 5. Process Webhook

Provider calls:

```http
POST /api/v1/public/payments/webhooks/razorpay
```

Backend reads raw body, verifies signature, records the event, validates amount/currency/order/session, inserts BookingPayments once, confirms booking, and queues notifications.

## 6. Verify Admin Screens

Navigate to:

- Billing & Payments -> Online Payment Sessions
- Billing & Payments -> Payment Gateway Events
- Billing & Payments -> Payment Gateway Settings

Resize to mobile, tablet, desktop, and large widths to verify SCSS breakpoints.

## 7. Retry And Expire

- Failed sessions can be retried while `HoldExpiresOnUtc` is in the future.
- `BookingHoldExpiryJob` expires unpaid holds and sessions after expiry.

## 8. Rollback

Disable the hotel PaymentGatewaySetting or provider status to stop new sessions. Historical PaymentSessions, PaymentGatewayEvents, PaymentGatewayRefunds, and BookingPayments remain for audit.
