# Data Model: Payment Gateway Module

## PaymentGatewayProvider

- **Purpose**: Provider master record for gateways.
- **Fields**: Id, ProviderCode, ProviderName, SupportsRefund, SupportsWebhook, SupportsPartialPayment, DisplayOrder, Status.
- **Constraints**: ProviderCode unique; Status in Active/Inactive.
- **Seed**: RAZORPAY, STRIPE, CASHFREE, PAYU.

## PaymentGatewaySetting

- **Purpose**: Hotel-specific provider configuration.
- **Fields**: Id, HotelId, ProviderId, Environment, MerchantId, ApiKeyReference, SecretReference, WebhookSecretReference, WebhookUrl, SuccessRedirectUrl, FailureRedirectUrl, IsDefault, IsEnabled, Status, audit fields, RowVersion.
- **Relationships**: HotelId -> Hotels; ProviderId -> PaymentGatewayProviders.
- **Constraints**: Environment Sandbox/Production; one enabled active default setting per hotel.
- **Security**: Stores references only, never actual API secrets.

## PaymentSession

- **Purpose**: Internal payment attempt/order linked to a booking.
- **Fields**: PaymentSessionId, HotelId, BookingId, PaymentGatewaySettingId, ProviderId, SessionNumber, GatewayOrderId, GatewayPaymentId, GatewaySignature, Amount, AmountInSubUnits, CurrencyCode, PaymentPurpose, PaymentSessionStatus, PaymentMethod, customer contact, provider request/response JSON, ReturnUrl, CancelUrl, ExpiresOnUtc, lifecycle timestamps, FailureCode, FailureReason, IdempotencyKey, audit fields, RowVersion.
- **Relationships**: BookingId -> Bookings; ProviderId -> PaymentGatewayProviders; CurrencyCode -> Currencies.
- **Constraints**: Amount > 0; Purpose in BookingAdvance/BookingPayment/BalancePayment/Refund/Deposit; Status in Created/Initiated/Authorized/Captured/Paid/Failed/Cancelled/Expired/Refunded.
- **Indexes**: Unique hotel session number; booking/status; provider/order id; provider/payment id; optional idempotency key.

## PaymentGatewayEvent

- **Purpose**: Audit and processing log for every webhook payload.
- **Fields**: PaymentGatewayEventId, HotelId, ProviderId, EventId, EventType, GatewayOrderId, GatewayPaymentId, PaymentSessionId, BookingId, RawPayload, HeadersJson, SignatureHeader, IsSignatureVerified, ProcessingStatus, ProcessedOnUtc, ErrorMessage, ReceivedOnUtc.
- **Relationships**: ProviderId, PaymentSessionId, BookingId.
- **Constraints**: ProcessingStatus in Received/Verified/Processed/Ignored/Failed/Duplicate.
- **Indexes**: Provider/order, provider/payment, status/date, unique provider/event id when present.

## PaymentGatewayRefund

- **Purpose**: Track online refunds to original gateway payment method.
- **Fields**: PaymentGatewayRefundId, HotelId, BookingId, PaymentSessionId, BookingPaymentId, ProviderId, GatewayPaymentId, GatewayRefundId, RefundAmount, RefundAmountInSubUnits, CurrencyCode, RefundReason, RefundStatus, provider request/response JSON, RequestedBy, timestamps, FailureReason, RowVersion.
- **Relationships**: Booking, PaymentSession, BookingPayments, Provider, Currency, RequestedBy user.
- **Constraints**: Amount > 0; RefundStatus in Requested/Processing/Processed/Failed/Cancelled.

## State Transitions

### Booking

```text
Hold/PendingPayment -- verified payment success --> Confirmed
Hold/PendingPayment -- failed payment + hold valid --> PendingPayment
Hold/PendingPayment -- hold expired unpaid --> Expired
Confirmed -- cancellation/no-show refund due --> Cancelled/NoShow with RefundDue payment status
```

### PaymentSession

```text
Created -> Initiated -> Authorized -> Paid
Created/Initiated/Authorized -> Failed
Created/Initiated/Authorized -> Expired
Paid -> Refunded
```

## Validation Rules

- Payment session amount must match backend booking payable amount.
- AmountInSubUnits for INR equals rounded Amount * 100.
- Webhook amount, currency, order id, and booking notes must match the stored session.
- Duplicate webhook/payment ids must not create duplicate BookingPayments.
- Receipt number generation occurs only inside success transaction.
- Customer APIs must verify booking/session ownership before returning data.
