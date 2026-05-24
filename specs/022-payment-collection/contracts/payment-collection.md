# Contract: Payment Collection

All endpoints require authenticated Admin/Manager/Staff access, hotel/property scope validation, and the listed permissions. Error responses use the existing validation/problem response conventions. Payloads are API-first and must remain usable by Angular and future mobile clients.

## GET `/api/v1/bookings/{bookingId}/payment-summary`

Permission: `payment.view`

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "bookingNumber": "BK-2026-000001",
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "hotelName": "Atithi Grand Pune",
  "guestName": "Raj Patel",
  "mobileNumber": "+91 9876543210",
  "checkInDate": "2026-05-20",
  "checkoutDate": "2026-05-22",
  "bookingStatus": "Confirmed",
  "paymentStatus": "PartiallyPaid",
  "currencyCode": "INR",
  "grandTotalAmount": 10640.00,
  "paidAmount": 2000.00,
  "balanceAmount": 8640.00,
  "refundDueAmount": 0.00,
  "rowVersion": "AAAAAAAAB9E="
}
```

Errors:

- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking not found.

## GET `/api/v1/bookings/{bookingId}/payments`

Permission: `payment.view`

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "items": [
    {
      "paymentId": "11111111-1111-1111-1111-111111111111",
      "receiptNumber": "RCT-2026-000001",
      "paymentType": "Advance",
      "paymentDirection": "In",
      "paymentMethodId": 1,
      "paymentMethodName": "Cash",
      "paymentMode": "Cash",
      "paymentAmount": 2000.00,
      "currencyCode": "INR",
      "paymentStatus": "Success",
      "paidOnUtc": "2026-05-13T10:30:00Z",
      "transactionReference": null,
      "gatewayTransactionId": null,
      "remarks": "Advance collected at front desk",
      "createdByName": "Front Desk"
    }
  ]
}
```

Errors:

- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking not found.

## POST `/api/v1/bookings/{bookingId}/payments`

Permission: `payment.collect`

Request:

```json
{
  "paymentType": "BalancePayment",
  "paymentMethodId": 3,
  "paymentMode": "UPI",
  "paymentAmount": 8640.00,
  "currencyCode": "INR",
  "transactionReference": "UPI123456789",
  "gatewayTransactionId": null,
  "paidOnUtc": "2026-05-13T10:30:00Z",
  "remarks": "Balance collected at front desk",
  "bookingRowVersion": "AAAAAAAAB9E="
}
```

Response `200`:

```json
{
  "success": true,
  "message": "Payment collected successfully.",
  "data": {
    "paymentId": "11111111-1111-1111-1111-111111111111",
    "receiptNumber": "RCT-2026-000001",
    "bookingNumber": "BK-2026-000001",
    "paidAmount": 10640.00,
    "balanceAmount": 0.00,
    "refundDueAmount": 0.00,
    "paymentStatus": "Paid",
    "rowVersion": "AAAAAAAAB9F="
  }
}
```

Errors:

- `400`: invalid amount, invalid status, invalid currency, inactive method, missing required reference, amount exceeds balance.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking not found.
- `409`: stale RowVersion or concurrent financial update.

## GET `/api/v1/hotels/{hotelId}/payments/bookings-due`

Permission: `payment.view`

Query parameters:

- `bookingStatus`
- `paymentStatus`
- `checkInFrom`
- `checkInTo`
- `search`
- `page`
- `pageSize`

Response `200`:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "items": [
    {
      "bookingId": "00000000-0000-0000-0000-000000000000",
      "bookingNumber": "BK-2026-000001",
      "guestName": "Raj Patel",
      "mobileNumber": "9876543210",
      "checkInDate": "2026-05-20",
      "checkoutDate": "2026-05-22",
      "grandTotalAmount": 10640.00,
      "paidAmount": 2000.00,
      "balanceAmount": 8640.00,
      "bookingStatus": "Confirmed",
      "paymentStatus": "PartiallyPaid",
      "rowVersion": "AAAAAAAAB9E="
    }
  ],
  "totalCount": 1
}
```

Errors:

- `401`: unauthenticated.
- `403`: missing permission or hotel scope.

## GET `/api/v1/hotels/{hotelId}/payments`

Permission: `payment.view`

Query parameters:

- `dateFrom`
- `dateTo`
- `paymentType`
- `paymentMethodId`
- `paymentStatus`
- `paymentDirection`
- `bookingNumber`
- `guestName`
- `mobileNumber`
- `receiptNumber`
- `transactionReference`
- `page`
- `pageSize`

Response `200`:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "items": [
    {
      "paymentId": "11111111-1111-1111-1111-111111111111",
      "receiptNumber": "RCT-2026-000001",
      "bookingNumber": "BK-2026-000001",
      "guestName": "Raj Patel",
      "paymentType": "BalancePayment",
      "paymentDirection": "In",
      "paymentMethodName": "UPI",
      "paymentAmount": 8640.00,
      "currencyCode": "INR",
      "paymentStatus": "Success",
      "paidOnUtc": "2026-05-13T10:30:00Z",
      "transactionReference": "UPI123456789",
      "createdByName": "Front Desk"
    }
  ],
  "totalCount": 1
}
```

Errors:

- `401`: unauthenticated.
- `403`: missing permission or hotel scope.

## GET `/api/v1/payments/{paymentId}/receipt`

Permission: `payment.print-receipt`

Response `200`:

```json
{
  "paymentId": "11111111-1111-1111-1111-111111111111",
  "receiptNumber": "RCT-2026-000001",
  "receiptType": "PaymentReceipt",
  "bookingNumber": "BK-2026-000001",
  "guestName": "Raj Patel",
  "hotelName": "Atithi Grand Pune",
  "amount": 8640.00,
  "currencyCode": "INR",
  "paymentType": "BalancePayment",
  "paymentDirection": "In",
  "paymentMode": "UPI",
  "paymentMethodName": "UPI",
  "transactionReference": "UPI123456789",
  "gatewayTransactionId": null,
  "paidOnUtc": "2026-05-13T10:30:00Z",
  "remarks": "Balance collected at front desk",
  "isTaxInvoice": false
}
```

Errors:

- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: payment not found.

## POST `/api/v1/payments/{paymentId}/send-receipt`

Permission: `payment.send-receipt`

MVP behavior: define the contract and return a controlled not-implemented or queued placeholder until Notification Module integration is available.

Request:

```json
{
  "channel": "Email",
  "recipient": "guest@example.com"
}
```

Response `202`:

```json
{
  "success": true,
  "message": "Receipt send request accepted."
}
```

Errors:

- `400`: invalid channel or recipient.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: payment not found.

## GET `/api/v1/hotels/{hotelId}/refunds/due`

Permission: `payment.view`

Query parameters:

- `cancellationFrom`
- `cancellationTo`
- `noShowFrom`
- `noShowTo`
- `bookingStatus`
- `search`
- `page`
- `pageSize`

Response `200`:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "items": [
    {
      "bookingId": "00000000-0000-0000-0000-000000000000",
      "bookingNumber": "BK-2026-000001",
      "guestName": "Raj Patel",
      "mobileNumber": "9876543210",
      "bookingStatus": "Cancelled",
      "paidAmount": 5000.00,
      "chargeAmount": 1000.00,
      "refundDueAmount": 4000.00,
      "paymentStatus": "RefundDue",
      "rowVersion": "AAAAAAAAB9E="
    }
  ],
  "totalCount": 1
}
```

Errors:

- `401`: unauthenticated.
- `403`: missing permission or hotel scope.

## POST `/api/v1/bookings/{bookingId}/refunds`

Permission: `payment.refund`

Request:

```json
{
  "refundMethodId": 3,
  "paymentMode": "UPI",
  "refundAmount": 4000.00,
  "currencyCode": "INR",
  "transactionReference": "REF-UPI-123456",
  "gatewayTransactionId": null,
  "remarks": "Refund processed to guest UPI account",
  "bookingRowVersion": "AAAAAAAAB9E="
}
```

Response `200`:

```json
{
  "success": true,
  "message": "Refund processed successfully.",
  "data": {
    "paymentId": "11111111-1111-1111-1111-111111111111",
    "refundReceiptNumber": "RF-2026-000001",
    "bookingNumber": "BK-2026-000001",
    "refundDueAmount": 0.00,
    "paymentStatus": "Refunded",
    "rowVersion": "AAAAAAAAB9F="
  }
}
```

Errors:

- `400`: no refund due, invalid amount, amount exceeds refund due, invalid currency, inactive method, missing required reference.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking not found.
- `409`: stale RowVersion or concurrent financial update.

## GET `/api/v1/bookings/{bookingId}/refunds`

Permission: `payment.view`

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "items": [
    {
      "paymentId": "11111111-1111-1111-1111-111111111111",
      "refundReceiptNumber": "RF-2026-000001",
      "paymentMode": "UPI",
      "refundAmount": 4000.00,
      "currencyCode": "INR",
      "paymentStatus": "Success",
      "paidOnUtc": "2026-05-13T11:30:00Z",
      "transactionReference": "REF-UPI-123456",
      "remarks": "Refund processed to guest UPI account"
    }
  ]
}
```

Errors:

- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking not found.

## OpenAPI Requirements

- Document all request/response DTOs.
- Document `400`, `401`, `403`, `404`, and `409` schemas.
- Document permissions per operation.
- Mark receipt payloads with `isTaxInvoice: false`.
- Preserve mobile compatibility: no Angular-specific payload shapes or route-only behavior.

