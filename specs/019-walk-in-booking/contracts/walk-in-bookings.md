# API/UI Contract: Walk-in Booking

## Routes

Angular:

```text
/admin/front-office/walk-in
/admin/front-office/bookings/{bookingId}/view
```

API:

```text
POST /api/v1/bookings/walk-in/quote
POST /api/v1/bookings/walk-in/check-availability
POST /api/v1/bookings/walk-in
GET  /api/v1/guests/search?mobileNumber=&documentNumber=
```

Authorization:

- Authenticated users only.
- Roles: `Admin`, `Manager`, `Staff`.
- Non-admin users must be scoped to the requested hotel/property.

## POST `/api/v1/bookings/walk-in/check-availability`

Returns room type/rate plan availability plus physically assignable room numbers for a walk-in stay.

### Request

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "checkInDate": "2026-05-12",
  "checkoutDate": "2026-05-13",
  "adults": 1,
  "children": 0,
  "infants": 0,
  "roomTypeId": "aaaaaaaa-0000-0000-0000-000000000101",
  "ratePlanId": "bbbbbbbb-0000-0000-0000-000000000101"
}
```

### Success `200`

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "checkInDate": "2026-05-12",
  "checkoutDate": "2026-05-13",
  "nights": 1,
  "roomTypeId": "aaaaaaaa-0000-0000-0000-000000000101",
  "ratePlanId": "bbbbbbbb-0000-0000-0000-000000000101",
  "availableRooms": [
    {
      "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
      "roomNumber": "101",
      "roomDisplayName": "Deluxe Room 101",
      "roomTypeName": "Deluxe Room",
      "occupancyStatus": "Vacant",
      "housekeepingStatus": "Clean",
      "maintenanceStatus": "None",
      "operationalStatus": "Active"
    }
  ]
}
```

### Conflict `409`

```json
{
  "message": "No assignable clean vacant rooms are available for the selected stay.",
  "errors": {}
}
```

## POST `/api/v1/bookings/walk-in/quote`

Calculates authoritative price after hotel, dates, room type, rate plan, extra bed, and party counts are selected.

### Request

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "checkInDate": "2026-05-12",
  "checkoutDate": "2026-05-13",
  "adults": 1,
  "children": 0,
  "infants": 0,
  "roomTypeId": "aaaaaaaa-0000-0000-0000-000000000101",
  "ratePlanId": "bbbbbbbb-0000-0000-0000-000000000101",
  "extraBedRequired": false,
  "extraBedCount": 0,
  "paymentOption": "PayNow"
}
```

### Success `200`

```json
{
  "quoteId": "walkin-quote-20260512-0001",
  "currencyCode": "INR",
  "roomCharges": 4500,
  "extraAdultCharge": 0,
  "extraChildCharge": 0,
  "extraBedCharge": 0,
  "discount": 0,
  "tax": 540,
  "grandTotal": 5040,
  "advanceRequired": 0,
  "paidAmount": 0,
  "balanceAmount": 5040,
  "dailyRates": [
    {
      "stayDate": "2026-05-12",
      "roomRate": 4500,
      "taxAmount": 540,
      "totalAmount": 5040
    }
  ]
}
```

## POST `/api/v1/bookings/walk-in`

Creates a walk-in booking using shared booking tables. The `action` controls whether the request saves as a reservation, confirms booking, or confirms and checks in.

### Request

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "quoteId": "walkin-quote-20260512-0001",
  "bookingType": "WalkIn",
  "bookingSourceId": 5,
  "checkInDate": "2026-05-12",
  "checkInTime": "19:00",
  "checkoutDate": "2026-05-13",
  "adults": 1,
  "children": 0,
  "infants": 0,
  "roomTypeId": "aaaaaaaa-0000-0000-0000-000000000101",
  "ratePlanId": "bbbbbbbb-0000-0000-0000-000000000101",
  "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
  "extraBedRequired": false,
  "extraBedCount": 0,
  "guest": {
    "customerId": null,
    "guestId": null,
    "firstName": "Raj",
    "lastName": "Patel",
    "mobileNumber": "+919876543210",
    "email": "raj@email.com",
    "gender": "Male",
    "dateOfBirth": "1990-08-15",
    "nationality": "Indian",
    "addressLine": "Guest address",
    "city": "Pune",
    "state": "Maharashtra",
    "country": "India",
    "postalCode": "411001",
    "documentTypeId": 1,
    "documentNumber": "XXXX-XXXX-1234",
    "documentFileName": "raj-aadhaar.jpg",
    "documentFileUrl": "/files/guest-documents/raj-aadhaar.jpg"
  },
  "payment": {
    "paymentOption": "PayNow",
    "paymentMethodId": 1,
    "paymentMode": "Cash",
    "paymentAmount": 5040,
    "depositAmount": 0,
    "transactionReference": null,
    "remarks": "Cash collected at reception"
  },
  "vehicleNumber": "MH12AB1234",
  "specialRequest": "Quiet room preferred",
  "action": "ConfirmAndCheckIn"
}
```

### Success `201`

```json
{
  "bookingId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
  "bookingNumber": "BK-2026-000125",
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "guestId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
  "customerId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
  "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
  "roomNumber": "101",
  "guestName": "Raj Patel",
  "checkInDate": "2026-05-12",
  "checkoutDate": "2026-05-13",
  "nights": 1,
  "currencyCode": "INR",
  "grandTotal": 5040,
  "paidAmount": 5040,
  "balanceAmount": 0,
  "paymentStatus": "Paid",
  "bookingStatus": "CheckedIn",
  "viewUrl": "/admin/front-office/bookings/cccccccc-cccc-cccc-cccc-cccccccccccc/view",
  "message": "Walk-in check-in completed."
}
```

### Validation Error `400`

```json
{
  "message": "Walk-in booking request is invalid.",
  "errors": {
    "roomId": ["Room number is required for Confirm & Check-in."],
    "guest.documentNumber": ["Document number is required by hotel policy."]
  }
}
```

### Conflict `409`

```json
{
  "message": "Selected room is no longer available for check-in.",
  "errors": {}
}
```

## UI Contract

The page has these visible sections:

- Guest Search
- Stay & Room
- Guest & ID Proof
- Price Summary
- Payment
- Booking Summary side panel
- Actions

Primary action:

- `Confirm & Check-in`

Secondary actions:

- `Check Availability`
- `Refresh Rooms`
- `Save as Reservation`
- `Confirm Booking`
- `Cancel`

After success, show dialog:

```text
Walk-in Check-in Completed
Booking Number: BK-2026-000125
Guest: Raj Patel
Room: 101
Check-in: 12-May-2026
Checkout: 13-May-2026
Payment Status: Paid
Booking Status: Checked In
```

Dialog actions:

- View Booking
- Print Registration Card
- Print Receipt
- Create Another Walk-in

## OpenAPI Requirements

- Document request/response schemas for quote, check-availability, and create/confirm.
- Document `400`, `401`, `403`, `404`, and `409`.
- Document authorization roles and hotel scope.
- Document enum values for action, payment option, payment mode, booking status, payment status, and assignment status.
- Document that backend recalculates final price and revalidates room status at submit time.
