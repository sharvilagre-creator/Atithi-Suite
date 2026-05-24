# API Contracts: Customer Website / Mobile API Module

Base route: `/api/v1`

Route groups:
- Public anonymous customer-safe reads: `/api/v1/public/*`
- Authenticated customer self-service: `/api/v1/customer/*`

Auth:
- Public endpoints are anonymous and rate-limited.
- Customer endpoints require JWT authentication and `Customer` role or `customer.self-service` policy.
- Every customer endpoint derives customer scope from the token and linked customer/guest identity. A supplied `bookingId` or `bookingNumber` is never sufficient by itself.

Common errors:
- `400` validation error with `{ message, errors }`
- `401` unauthenticated
- `403` authenticated but not allowed
- `404` not found or not owned
- `409` stale quote, row-version conflict, sold-out inventory, invalid state transition, duplicate payment/session conflict
- `413` upload too large
- `415` unsupported file type
- `429` rate limited

## Public Discovery

### GET `/public/hotels`

Query:
- `destination`
- `checkInDate`, `checkoutDate`
- `adults`, `children`, `rooms`
- `minPrice`, `maxPrice`
- `amenities`
- `propertyTypes`
- `sort`
- `page`, `pageSize`

Returns paged `PublicHotel` summaries.

Example response:

```json
{
  "items": [
    {
      "hotelId": "11111111-1111-1111-1111-111111111111",
      "hotelName": "Atithi Bayfront Mumbai",
      "city": "Mumbai",
      "state": "Maharashtra",
      "starRating": 5,
      "currencyCode": "INR",
      "lowestPricePerNight": 9200,
      "imageUrls": ["/media/hotels/atithi-bayfront/hero.jpg"],
      "amenities": ["Free WiFi", "Pool", "Spa"],
      "payAtHotelAvailable": true
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 20
}
```

### GET `/public/hotels/{hotelId}`

Returns `PublicHotel` detail with public room categories, amenities, policies, and media.

### GET `/public/hotels/{hotelId}/rooms/{roomTypeId}`

Returns `PublicRoomType` detail and customer-safe rate plan summaries.

## Public Availability and Quote

### POST `/public/availability/search`

Body:

```json
{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "adults": 2,
  "children": 1,
  "rooms": 1,
  "roomTypeId": null,
  "ratePlanId": null,
  "promoCode": "SUMMER10"
}
```

Returns:
- stay summary
- list of `CustomerAvailabilityOption`
- customer-safe promo/cancellation/payment option summaries

### POST `/public/bookings/quote`

Body:

```json
{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "roomTypeId": "22222222-2222-2222-2222-222222222222",
  "ratePlanId": "33333333-3333-3333-3333-333333333333",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "adults": 2,
  "children": 1,
  "rooms": 1,
  "extraBeds": 0,
  "promoCode": "SUMMER10",
  "availabilityOptionId": "22222222-2222-2222-2222-222222222222:33333333-3333-3333-3333-333333333333:2026-06-01:2026-06-04:1"
}
```

Returns one `CustomerAvailabilityOption` quote. The `quoteToken` is optional; booking creation still revalidates.

## Customer Booking Creation

### POST `/customer/bookings`

Requires Customer auth.

Body:

```json
{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "roomTypeId": "22222222-2222-2222-2222-222222222222",
  "ratePlanId": "33333333-3333-3333-3333-333333333333",
  "availabilityOptionId": "option-id",
  "quoteToken": "opaque-token",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "adults": 2,
  "children": 1,
  "infants": 0,
  "rooms": 1,
  "extraBeds": 0,
  "promoCode": "SUMMER10",
  "paymentOption": "PayAtHotel",
  "guest": {
    "firstName": "Asha",
    "lastName": "Patel",
    "email": "asha@example.com",
    "mobileNumber": "+919876543210"
  },
  "additionalGuests": [],
  "specialRequests": "Late arrival around 9 PM"
}
```

Response `201 Created`:

```json
{
  "bookingId": "55555555-5555-5555-5555-555555555555",
  "bookingNumber": "BK-000123",
  "bookingStatus": "Confirmed",
  "paymentStatus": "Unpaid",
  "hotelName": "Atithi Bayfront Mumbai",
  "roomTypeName": "Deluxe Sea View",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "currencyCode": "INR",
  "grandTotalAmount": 32568,
  "paidAmount": 0,
  "balanceAmount": 32568,
  "documents": [
    { "documentType": "Voucher", "displayName": "Booking voucher", "status": "Available" }
  ]
}
```

Rules:
- Server forces booking type/source to public online channel.
- Server recalculates quote and rejects stale options with `409`.
- Server rejects admin fields if present.
- `PayAtHotel` is accepted only if hotel/rate plan policy allows it.

## Customer Booking Self-Service

### GET `/customer/bookings`

Query:
- `status`
- `fromDate`, `toDate`
- `page`, `pageSize`

Returns owned bookings only.

### GET `/customer/bookings/{bookingId}`

Returns one owned `CustomerBooking`.

### GET `/customer/bookings/by-reference/{bookingNumber}`

Returns one owned booking by public reference. Non-owned or unknown references return `404`.

### POST `/customer/bookings/{bookingId}/cancellation-quote`

Body:

```json
{
  "cancellationReason": "Travel plans changed"
}
```

Returns `CustomerCancellationEligibility`.

### POST `/customer/bookings/{bookingId}/cancel`

Body:

```json
{
  "rowVersion": "base64-row-version",
  "cancellationReason": "Travel plans changed"
}
```

Returns updated `CustomerBooking` cancellation/payment summary.

Rules:
- No staff override flags.
- Cancellation policy is recalculated on the server.
- Inventory release occurs only through existing transactional cancellation path.

## Customer Payments

### POST `/customer/bookings/{bookingId}/payments/initiate`

Body:

```json
{
  "paymentPurpose": "BookingAdvance",
  "returnUrl": "http://localhost:4200/bookings/payment-return",
  "cancelUrl": "http://localhost:4200/bookings/payment-cancel"
}
```

Returns payment session metadata:

```json
{
  "paymentSessionId": "pay_sess_123",
  "bookingId": "55555555-5555-5555-5555-555555555555",
  "amountDue": 10000,
  "currencyCode": "INR",
  "providerName": "ConfiguredGateway",
  "status": "Pending",
  "expiresOnUtc": "2026-06-01T10:30:00Z"
}
```

### POST `/customer/bookings/{bookingId}/payments/confirm`

Body:

```json
{
  "paymentSessionId": "pay_sess_123",
  "providerPaymentId": "pay_456",
  "providerOrderId": "order_789",
  "providerSignature": "provider-signature-or-token"
}
```

Returns updated payment status and receipt metadata.

### GET `/customer/bookings/{bookingId}/payments`

Returns owned booking payment history with masked/safe provider references.

### GET `/customer/payments/{paymentId}/receipt`

Returns owned receipt detail. Non-owned payment ids return `404`.

## Customer Documents

### GET `/customer/bookings/{bookingId}/voucher`

Returns booking voucher metadata or file response after ownership check.

### GET `/customer/bookings/{bookingId}/invoices`

Returns owned invoice list for the booking.

### GET `/customer/invoices/{invoiceId}`

Returns owned invoice detail.

### GET `/customer/invoices/{invoiceId}/download`

Returns invoice file or short-lived authorized URL.

### GET `/customer/payments/{paymentId}/receipt/download`

Returns receipt file or short-lived authorized URL.

### POST `/customer/bookings/{bookingId}/id-proof`

Multipart form data:
- `documentTypeId`
- `documentNumber`
- `issuingCountry`
- `file`

Response:

```json
{
  "documentId": "77777777-7777-7777-7777-777777777777",
  "bookingId": "55555555-5555-5555-5555-555555555555",
  "documentType": "IdProof",
  "displayName": "Passport ending 1234",
  "status": "PendingVerification",
  "uploadedOnUtc": "2026-05-17T10:00:00Z"
}
```

Rules:
- Allowed content types: PDF, JPEG, PNG.
- Default max size: 5 MB unless configured.
- Document number is stored according to existing guest document rules and returned masked.
- Staff verification fields are not accepted.

## Customer Profile

### GET `/customer/profile`

Returns customer-owned profile.

### PUT `/customer/profile`

Body:

```json
{
  "firstName": "Asha",
  "lastName": "Patel",
  "email": "asha@example.com",
  "mobileNumber": "+919876543210",
  "preferredCurrency": "INR",
  "address": {
    "city": "Mumbai",
    "state": "Maharashtra",
    "country": "India",
    "postalCode": "400001"
  }
}
```

Response: updated profile.

Rules:
- Role, permissions, linked customer id, VIP/blacklist flags, identity verification status, and audit fields are not editable.

## OpenAPI Expectations

Swagger must expose:
- `/api/v1/public/hotels`
- `/api/v1/public/hotels/{hotelId}`
- `/api/v1/public/hotels/{hotelId}/rooms/{roomTypeId}`
- `/api/v1/public/availability/search`
- `/api/v1/public/bookings/quote`
- `/api/v1/customer/bookings`
- `/api/v1/customer/bookings/{bookingId}`
- `/api/v1/customer/bookings/{bookingId}/cancellation-quote`
- `/api/v1/customer/bookings/{bookingId}/cancel`
- `/api/v1/customer/bookings/{bookingId}/payments/initiate`
- `/api/v1/customer/bookings/{bookingId}/payments/confirm`
- `/api/v1/customer/bookings/{bookingId}/voucher`
- `/api/v1/customer/bookings/{bookingId}/id-proof`
- `/api/v1/customer/invoices/{invoiceId}`
- `/api/v1/customer/invoices/{invoiceId}/download`
- `/api/v1/customer/payments/{paymentId}/receipt`
- `/api/v1/customer/profile`
