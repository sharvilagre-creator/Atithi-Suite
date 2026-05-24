# API Contract: Company-Standard New Reservation / Booking

## Module Flow

The New Reservation screen consumes these backend operations:

1. `POST /api/v1/availability/search` to search room type availability for stayed dates.
2. `POST /api/v1/bookings/quote` to calculate authoritative price, tax, discount, advance requirement, cancellation policy, no-show policy, and daily rate breakdown.
3. `POST /api/v1/bookings` to save draft/hold/confirmed booking data. MVP may use this endpoint for final confirmed bookings.
4. `POST /api/v1/bookings/{bookingId}/confirm` when a saved draft/hold/pending-payment booking is confirmed later.
5. Optional follow-up endpoints for customer search, guest search, payments, and booking detail tabs.

Angular may use local validation for usability, but the backend owns availability, pricing, policy, status, payment, duplicate reference, and inventory decisions.

## Field Semantics

- `bookingType` maps to `Bookings.BookingType` and describes the transaction kind.
- `bookingSourceId` maps to `Bookings.BookingSourceId` and describes where the booking came from.
- `customer.customerTypeId` maps to `Customers.CustomerTypeId` and describes who is booking or paying.
- Normal reservation requests select room type/rate plan only. Physical room assignment is reserved for walk-in/immediate check-in flows.
- Checkout date is excluded from daily rates and inventory updates.

## Source-Specific Required Fields

| Source/Type | Backend-required fields |
|-------------|-------------------------|
| Website / Mobile App | customer email and mobile; online payment if hotel policy requires it |
| Front Desk / Phone | customer mobile; email optional; expected arrival recommended for phone |
| Corporate | `corporateCustomerId`, customer type Corporate, credit/billing policy validation |
| Travel Agent | `travelAgentId`; agent reference recommended |
| OTA | `travelAgentId`, `sourceReferenceNumber`, duplicate hotel/source/reference check |
| Walk-in / Confirm & Check-in | ID proof and physical room assignment according to check-in policy |

## POST `/api/v1/bookings`

Creates a booking from validated stay, customer, guest, room line, quote, source, policy, and optional payment data.

Authorization:

- Authenticated users only.
- Roles: `Admin`, `Manager`, `Staff`.
- Hotel/property scope must be enforced for non-admin users.

Data access rule:

- Create path must use Dapper.
- Create path must call `dbo.sp_CreateBooking`.
- Entity Framework must not be used for create mutations.

Database write target:

- `Customers`, `Guests`, `GuestDocuments`, `Bookings`, `BookingRoomLines`, `BookingDailyRates`, `BookingGuests`, `BookingPayments`, `BookingStatusHistories`.
- Operational updates against `RoomInventories` and `HotelNumberSequences`.

### Request

```json
{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "quoteId": "quote-correlation-from-backend",
  "bookingType": "WalkIn",
  "bookingSourceId": 1,
  "corporateCustomerId": null,
  "travelAgentId": null,
  "sourceReferenceNumber": null,
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "expectedArrivalTime": "15:00:00",
  "adults": 2,
  "children": 1,
  "infants": 0,
  "totalRooms": 1,
  "currencyCode": "INR",
  "promoCodeId": null,
  "promoCode": "SUMMER500",
  "cancellationPolicyId": 1,
  "noShowPolicyId": 1,
  "paymentOption": "PayAtHotel",
  "customer": {
    "customerId": null,
    "customerTypeId": 1,
    "linkedUserId": null,
    "customerCode": null,
    "firstName": "Asha",
    "lastName": "Patel",
    "companyName": null,
    "mobileNumber": "+91-9876543210",
    "email": "asha.patel@example.com",
    "taxRegistrationNumber": null,
    "billingName": "Asha Patel",
    "billingAddress": "Ahmedabad, Gujarat",
    "isVip": false
  },
  "roomLines": [
    {
      "lineNumber": 1,
      "roomTypeId": "22222222-2222-2222-2222-222222222222",
      "ratePlanId": "33333333-3333-3333-3333-333333333333",
      "numberOfRooms": 1,
      "adults": 2,
      "children": 1,
      "extraBedRequired": true,
      "extraBedCount": 1,
      "roomPreference": "High floor"
    }
  ],
  "guests": [
    {
      "guestId": null,
      "guestTypeId": 1,
      "guestCategoryId": 1,
      "roomLineNumber": 1,
      "isPrimaryGuest": true,
      "isBooker": true,
      "isPayer": true,
      "firstName": "Asha",
      "lastName": "Patel",
      "gender": "Female",
      "dateOfBirth": "1992-04-12",
      "mobileNumber": "+91-9876543210",
      "email": "asha.patel@example.com",
      "nationality": "Indian",
      "documents": [
        {
          "documentTypeId": 1,
          "documentNumber": "XXXX-XXXX-1234",
          "issuingCountry": "India",
          "expiryDate": null
        }
      ]
    }
  ],
  "payment": {
    "paymentMethodId": 1,
    "paymentType": "Advance",
    "paymentDirection": "In",
    "paymentAmount": 2000,
    "currencyCode": "INR",
    "paymentStatus": "Success",
    "paymentMode": "Cash",
    "receiptNumber": "RCT-2026-000101",
    "transactionReference": "CASH-ADV-1001",
    "paidOnUtc": "2026-06-01T09:30:00Z",
    "remarks": "Advance at front desk"
  },
  "specialRequest": "Late arrival",
  "remarks": "Front-office reservation",
  "confirmBooking": true,
  "sendEmail": true,
  "sendSms": false,
  "sendWhatsApp": false
}
```

Contract note: Angular and API DTOs may name the selected rooms array `roomLines` to match `BookingRoomLines`; customer-facing examples may call it `rooms`. The server contract must document the actual accepted property name and keep it stable once implemented.

### Success Response `201`

```json
{
  "bookingId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "bookingNumber": "BK-2026-000026",
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "customerId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "primaryGuestId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
  "bookingStatus": "Confirmed",
  "paymentStatus": "PartiallyPaid",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "totalNights": 3,
  "currencyCode": "INR",
  "subTotalAmount": 9000,
  "discountAmount": 500,
  "taxAmount": 1140,
  "grandTotalAmount": 9640,
  "paidAmount": 2000,
  "balanceAmount": 7640,
  "refundDueAmount": 0,
  "roomLines": [
    {
      "id": "dddddddd-dddd-dddd-dddd-dddddddddddd",
      "lineNumber": 1,
      "roomTypeId": "22222222-2222-2222-2222-222222222222",
      "ratePlanId": "33333333-3333-3333-3333-333333333333",
      "numberOfRooms": 1,
      "lineTotalAmount": 9640
    }
  ],
  "message": "Reservation created successfully."
}
```

### Validation Error `400`

```json
{
  "message": "Booking request is invalid.",
  "errors": {
    "checkoutDate": ["Checkout date must be after check-in date."],
    "customer.mobileNumber": ["Customer mobile number is required."],
    "roomLines[0].roomTypeId": ["Room type is required."]
  }
}
```

### Conflict `409`

```json
{
  "message": "Inventory is no longer available for the selected stay.",
  "errors": {}
}
```

## POST `/api/v1/bookings/{bookingId}/confirm`

Confirms a draft/hold/pending-payment booking and records payment/status history transactionally when the create endpoint did not immediately confirm it.

Authorization:

- Authenticated users only.
- Roles: `Admin`, `Manager`, `Staff`.
- Hotel/property scope must be enforced for non-admin users.

Data access rule:

- Confirm path must use Dapper transaction code or a stored procedure.
- Entity Framework must not be used for confirm mutations.

### Request

```json
{
  "payment": {
    "paymentMethodId": 1,
    "paymentType": "BalancePayment",
    "paymentDirection": "In",
    "paymentAmount": 7640,
    "currencyCode": "INR",
    "paymentStatus": "Success",
    "paymentMode": "Cash",
    "receiptNumber": "RCT-2026-000102",
    "transactionReference": "CASH-FULL-1002",
    "paidOnUtc": "2026-06-01T10:00:00Z",
    "remarks": "Balance paid at front desk"
  },
  "remarks": "Confirmed after balance payment",
  "sourceAction": "FrontOfficeConfirm"
}
```

### Success Response `200`

```json
{
  "bookingId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "bookingNumber": "BK-2026-000026",
  "bookingStatus": "Confirmed",
  "paymentStatus": "Paid",
  "paidAmount": 9640,
  "balanceAmount": 0,
  "message": "Reservation confirmed successfully."
}
```

### Not Found `404`

```json
{
  "message": "Booking was not found.",
  "errors": {}
}
```

### Conflict `409`

```json
{
  "message": "Booking cannot be confirmed from the current status.",
  "errors": {}
}
```

## Stored Procedure Contract

`dbo.sp_CreateBooking` should be extended to accept the booking header plus structured customer, guest, document, room line, daily rate, and payment inputs.

Preferred SQL Server shape:

- Scalar parameters for hotel, actor, booking source/type, dates, totals, payment option, policy ids, quote correlation, and request metadata.
- TVP for customer upsert or scalar customer fields when only one customer is accepted.
- TVP for room lines.
- TVP for daily rate snapshots.
- TVP for guests and booking guest mappings.
- TVP for guest documents.
- TVP for optional payment records.
- Output parameters for `bookingId`, `bookingNumber`, `customerId`, `primaryGuestId`, `bookingStatus`, and `paymentStatus`.

The procedure must:

1. Set `XACT_ABORT ON`.
2. Use a transaction with concurrency protection.
3. Validate all referenced master rows and active statuses.
4. Lock and increment `HotelNumberSequences`.
5. Lock stayed-night `RoomInventories` rows.
6. Verify enough available rooms for every stayed night and reject stop-sell/inactive rows.
7. Reject duplicate source references, especially OTA references, for the same hotel/source/reference.
8. Insert or reuse customer/guest rows.
9. Insert optional guest documents.
10. Insert booking, room lines, daily rates, guest mappings, optional payments, and status history.
11. Update `RoomInventories.BookedRooms` for every stayed night when status requires inventory reservation.
12. Commit only after all steps succeed.
13. Roll back every change if any step fails.

## Booking Actions

| Button | Resulting status | Required behavior |
|--------|------------------|-------------------|
| Save as Draft | `Draft` | Save incomplete booking data; do not update inventory |
| Hold Booking | `Hold` | Validate availability and hold inventory until expiry |
| Confirm Booking | `Confirmed` | Generate booking number, update inventory, write status history |
| Confirm & Check-in | `CheckedIn` or confirmed then check-in flow | Require check-in policy fields such as ID proof and physical room assignment |
| Cancel | none or `Cancelled` for existing draft | Return to list or cancel existing draft according to current state |

## Booking Detail Contract

After successful confirmation, the frontend redirects to:

```text
/admin/front-office/bookings/{bookingId}/view
```

The booking detail page should expose tabs:

- Summary
- Stay & Rooms
- Guests
- Room Assignment
- Payments
- Documents
- Status History
- Audit Log

## OpenAPI Requirements

- Include request/response schemas for create and confirm.
- Include `400`, `401`, `403`, `404`, and `409` responses.
- Document roles and hotel-scope authorization.
- Document company-standard enum values for booking type, payment option, booking status, payment status, payment type, payment direction, payment mode, guest status, and document status.
- Keep response DTOs API-friendly; do not expose database rowversion bytes unless explicitly needed for a concurrency contract.
