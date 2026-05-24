# Quickstart: Customer Website / Mobile API Module

## Backend

1. Apply any additive customer API SQL support script if introduced:

```powershell
sqlcmd -S <server> -d <database> -i src/AtithiSuite.Infrastructure/Persistence/Sql/Customer/customer-booking-api.sql
```

2. Build the solution:

```powershell
dotnet build atithi-suite.slnx
```

3. Run focused customer API tests:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter Customer
```

4. Verify OpenAPI paths:

```http
GET /swagger/v1/swagger.json
```

Expected route groups:

```text
/api/v1/public/hotels
/api/v1/public/availability/search
/api/v1/public/bookings/quote
/api/v1/customer/bookings
/api/v1/customer/bookings/{bookingId}/cancel
/api/v1/customer/bookings/{bookingId}/payments/initiate
/api/v1/customer/invoices/{invoiceId}/download
/api/v1/customer/profile
```

## Public API Smoke Test

1. Search public hotels:

```http
GET /api/v1/public/hotels?destination=Mumbai&page=1&pageSize=20
```

2. Search availability:

```http
POST /api/v1/public/availability/search
Content-Type: application/json

{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "adults": 2,
  "children": 0,
  "rooms": 1
}
```

3. Request a quote:

```http
POST /api/v1/public/bookings/quote
Content-Type: application/json

{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "roomTypeId": "22222222-2222-2222-2222-222222222222",
  "ratePlanId": "33333333-3333-3333-3333-333333333333",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "adults": 2,
  "children": 0,
  "rooms": 1
}
```

Verify:
- Responses include only public hotel/room/rate/policy data.
- No room numbers, staff notes, internal rates, reports, audit fields, or override flags appear.
- Invalid dates and unsupported occupancy return public-safe validation errors.

## Customer API Smoke Test

1. Authenticate as a `Customer` user and use the access token.

2. Create a booking:

```http
POST /api/v1/customer/bookings
Authorization: Bearer <customer-token>
Content-Type: application/json

{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "roomTypeId": "22222222-2222-2222-2222-222222222222",
  "ratePlanId": "33333333-3333-3333-3333-333333333333",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "adults": 2,
  "children": 0,
  "rooms": 1,
  "paymentOption": "PayAtHotel",
  "guest": {
    "firstName": "Asha",
    "lastName": "Patel",
    "email": "asha@example.com",
    "mobileNumber": "+919876543210"
  }
}
```

3. List owned bookings:

```http
GET /api/v1/customer/bookings
Authorization: Bearer <customer-token>
```

4. Attempt to request a booking owned by another customer:

```http
GET /api/v1/customer/bookings/<other-booking-id>
Authorization: Bearer <customer-token>
```

Expected: `404` or `403` with no leaked booking data.

5. Quote and cancel an owned booking:

```http
POST /api/v1/customer/bookings/<booking-id>/cancellation-quote
Authorization: Bearer <customer-token>
Content-Type: application/json

{ "cancellationReason": "Travel plans changed" }
```

```http
POST /api/v1/customer/bookings/<booking-id>/cancel
Authorization: Bearer <customer-token>
Content-Type: application/json

{
  "rowVersion": "base64-row-version",
  "cancellationReason": "Travel plans changed"
}
```

6. Upload ID proof:

```http
POST /api/v1/customer/bookings/<booking-id>/id-proof
Authorization: Bearer <customer-token>
Content-Type: multipart/form-data

documentTypeId=1
documentNumber=A1234567
issuingCountry=IN
file=@id-proof.pdf
```

Verify:
- Non-owned booking ids are denied.
- Cancellation charges and refunds are server calculated.
- Uploaded document response masks the document number and remains pending staff verification.

## Frontend

1. Install/build from the existing Angular app:

```powershell
cd frontend
npm install
npm run build -- --configuration development
```

2. Start the API and Angular dev servers using the repo's usual local settings. The customer website should be available at:

```text
http://localhost:4200/
```

3. Verify public routes:

```text
/
/booking-search
/accommodation
/accommodation/:roomId
/bookings/new
/bookings/confirmation/:bookingId
/bookings/my
/bookings/:bookingId
/account/profile
```

4. Replace and validate mock-backed flows:
- Hotel/search data loads from `/api/v1/public/*`.
- Booking creation posts to `/api/v1/customer/bookings`.
- My bookings and booking detail load from `/api/v1/customer/bookings`.
- Cancellation calls customer quote/cancel endpoints.
- Receipt, voucher, invoice, and ID proof actions call customer document endpoints.
- Loading, empty, stale quote, payment failed, cancellation denied, upload failed, unauthorized, and mobile responsive states render cleanly.

5. Run focused public/customer specs:

```powershell
npm run test -- --watch=false --include "src/app/core/services/customer-booking-api.service.spec.ts" --include "src/app/features/booking/*.spec.ts" --include "src/app/features/booking-search/*.spec.ts"
```

## Monitoring and Operations

Track:
- Public search volume and validation failures.
- Availability zero-result rate.
- Quote to booking conversion.
- Stale quote conflicts.
- Booking creation conflicts and inventory failures.
- Payment initiation/confirmation failure rate.
- Customer cancellation denied/success counts.
- Unauthorized booking/document access attempts.
- ID proof upload failures by reason.
- Notification queue entries for customer booking/payment/cancellation/invoice events.

## Rollback

1. Disable public booking creation/payment with configuration flags while keeping public hotel search active.
2. Keep admin APIs unchanged; customer controllers are additive.
3. Revert Angular public-site API service wiring to the previous mock service only for demo fallback if needed.
4. Leave booking, payment, invoice, notification, and document audit data intact.

## Validation Checklist

- OpenAPI contains public and customer route groups with auth/error response documentation.
- Public endpoints return only public data.
- Customer endpoints enforce owner scope on every booking/payment/document/profile operation.
- Booking creation revalidates quote and inventory.
- Payment initiation uses server-calculated amount and never accepts card credentials.
- Cancellation uses backend policy and inventory release path with no override controls.
- Voucher, receipt, invoice, and ID proof endpoints authorize before returning data.
- Angular public website no longer depends on dummy booking data for the module flows.

## Current Implementation Smoke Notes

Verified on 2026-05-17:

```powershell
dotnet build atithi-suite.slnx
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter FullyQualifiedName~Customer --no-build
cd frontend
npm run build
npx ng test --watch=false --include src/app/core/services/customer-booking-api.service.spec.ts --include src/app/core/services/customer-document.service.spec.ts --include src/app/core/services/customer-profile.service.spec.ts
```

Local dev smoke:
- Angular dev server was already listening on `http://localhost:4200/`.
- API was started on `http://localhost:5011/`.
- Customer website root returned `200` from `http://localhost:4200/`.
- Swagger returned `200` and exposed `/api/v1/public/hotels`.
