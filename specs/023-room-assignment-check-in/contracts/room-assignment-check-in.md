# Contract: Room Assignment + Check-in

All endpoints require authenticated Admin/Manager/Staff access, hotel/property scope validation, and the listed permissions. Error responses use the existing validation/problem response conventions. Payloads are API-first and must remain usable by Angular and future mobile clients.

## GET `/api/v1/hotels/{hotelId}/arrivals`

Permission: `frontoffice.arrivals.view`

Query parameters: `arrivalDate`, `bookingStatus`, `paymentStatus`, `roomAssigned`, `search`, `pageNumber`, `pageSize`.

Response `200`:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "arrivalDate": "2026-05-13",
  "summary": {
    "arrivals": 18,
    "roomAssigned": 10,
    "pendingAssignment": 8,
    "pendingPayment": 5
  },
  "items": [
    {
      "bookingId": "00000000-0000-0000-0000-000000000000",
      "bookingNumber": "BK-2026-000101",
      "primaryGuestName": "Raj Patel",
      "mobileNumber": "9876543210",
      "checkInDate": "2026-05-13",
      "checkoutDate": "2026-05-15",
      "nights": 2,
      "roomTypeNames": "Deluxe",
      "requiredRooms": 1,
      "assignedRooms": 0,
      "expectedArrivalTime": "14:00",
      "paymentStatus": "Paid",
      "balanceAmount": 0.0,
      "idProofStatus": "Verified",
      "roomAssignmentStatus": "NotAssigned",
      "assignedRoomNumbers": "",
      "bookingStatus": "Confirmed",
      "canAssignRoom": true,
      "canCheckIn": false,
      "canCollectPayment": false,
      "canPrintRegistrationCard": false,
      "rowVersion": "AAAAAAAAB9E="
    }
  ],
  "totalCount": 18
}
```

Errors: `401`, `403`.

## GET `/api/v1/bookings/{bookingId}/available-rooms`

Permission: `room.assignment.view`

Query parameters: `roomTypeId`, `checkInDate`, `checkoutDate`, `floorId`, `bedTypeId`, `viewTypeId`.

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "items": [
    {
      "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
      "roomNumber": "101",
      "roomTypeId": "aaaaaaaa-0000-0000-0000-000000000101",
      "roomTypeName": "Deluxe",
      "floorName": "1st",
      "buildingName": "Main Building",
      "bedTypeName": "King",
      "viewTypeName": "City",
      "occupancyStatus": "Vacant",
      "housekeepingStatus": "Clean",
      "maintenanceStatus": "None",
      "operationalStatus": "Active",
      "isAvailableForBooking": true,
      "isEligible": true,
      "blockedReason": null
    }
  ]
}
```

Errors: `400`, `401`, `403`, `404`.

## POST `/api/v1/bookings/{bookingId}/room-assignments`

Permission: `room.assignment.create`

Request:

```json
{
  "bookingRoomLineId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
  "guestId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
  "assignedFromDate": "2026-05-13",
  "assignedToDate": "2026-05-15",
  "remarks": "Assigned during arrival"
}
```

Response `200`:

```json
{
  "success": true,
  "message": "Room assigned successfully.",
  "data": {
    "assignmentId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
    "roomNumber": "101",
    "assignmentStatus": "Assigned",
    "assignedRooms": 1,
    "requiredRooms": 1
  }
}
```

Errors: `400`, `401`, `403`, `404`, `409`.

## POST `/api/v1/room-assignments/{assignmentId}/release`

Permission: `room.assignment.release`

Request:

```json
{
  "reason": "Guest requested a different floor",
  "remarks": "Released before check-in"
}
```

Response `200`:

```json
{
  "success": true,
  "message": "Room assignment released successfully."
}
```

Errors: `400`, `401`, `403`, `404`, `409`.

## GET `/api/v1/bookings/{bookingId}/check-in-readiness`

Permission: `booking.checkin`

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "bookingNumber": "BK-2026-000101",
  "canCheckIn": false,
  "rowVersion": "AAAAAAAAB9E=",
  "issues": [
    {
      "code": "ROOM_NOT_ASSIGNED",
      "message": "No room has been assigned.",
      "severity": "Error",
      "canOverride": false,
      "requiredPermission": null
    }
  ],
  "warnings": [
    {
      "code": "BALANCE_PENDING",
      "message": "Balance amount is pending.",
      "severity": "Warning",
      "canOverride": true,
      "requiredPermission": "booking.checkin.with-balance"
    }
  ],
  "checklist": [
    {
      "code": "BOOKING_CONFIRMED",
      "label": "Booking is confirmed",
      "status": "Passed",
      "message": null
    }
  ]
}
```

Errors: `401`, `403`, `404`.

## POST `/api/v1/bookings/{bookingId}/check-in`

Permission: `booking.checkin`; may also require `booking.checkin.early`, `booking.checkin.with-balance`, or `booking.checkin.override-id-proof`.

Request:

```json
{
  "bookingRowVersion": "AAAAAAAAB9E=",
  "identityVerified": true,
  "paymentVerified": true,
  "balanceAllowed": false,
  "balanceAllowedReason": null,
  "vehicleNumber": "MH12AB1234",
  "guestSignatureUrl": "/uploads/signatures/signature-001.png",
  "remarks": "Guest checked in with Aadhaar verification"
}
```

Response `200`:

```json
{
  "success": true,
  "message": "Guest checked in successfully.",
  "data": {
    "bookingId": "00000000-0000-0000-0000-000000000000",
    "bookingNumber": "BK-2026-000101",
    "bookingStatus": "CheckedIn",
    "roomNumbers": "101",
    "checkedInOnUtc": "2026-05-13T10:30:00Z",
    "registrationCardAvailable": true,
    "rowVersion": "AAAAAAAAB9F="
  }
}
```

Errors: `400`, `401`, `403`, `404`, `409`.

## GET `/api/v1/hotels/{hotelId}/in-house-guests`

Permission: `inhouse.view`

Query parameters: `date`, `roomTypeId`, `floorId`, `paymentStatus`, `search`, `pageNumber`, `pageSize`.

Response `200`:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "date": "2026-05-13",
  "items": [
    {
      "bookingId": "00000000-0000-0000-0000-000000000000",
      "bookingNumber": "BK-2026-000101",
      "guestName": "Raj Patel",
      "mobileNumber": "9876543210",
      "roomNumbers": "101",
      "roomTypeNames": "Deluxe",
      "floorNames": "1st",
      "actualCheckInOnUtc": "2026-05-13T10:30:00Z",
      "checkInDate": "2026-05-13",
      "checkoutDate": "2026-05-15",
      "nights": 2,
      "paymentStatus": "Paid",
      "balanceAmount": 0.0,
      "canCollectPayment": false,
      "canRoomMove": false,
      "canExtendStay": false,
      "canCheckout": false
    }
  ],
  "totalCount": 1
}
```

Errors: `401`, `403`.

## GET `/api/v1/bookings/{bookingId}/registration-card`

Permission: `booking.registration-card.print`

Response `200`:

```json
{
  "hotelName": "Atithi Grand Pune",
  "hotelAddress": "Pune, Maharashtra",
  "bookingNumber": "BK-2026-000101",
  "guestName": "Raj Patel",
  "mobileNumber": "9876543210",
  "email": "raj@example.com",
  "documentType": "Aadhaar",
  "documentNumber": "XXXX-XXXX-1234",
  "roomNumbers": "101",
  "roomTypeNames": "Deluxe",
  "actualCheckInOnUtc": "2026-05-13T10:30:00Z",
  "checkoutDate": "2026-05-15",
  "adults": 2,
  "children": 0,
  "paymentSummary": {
    "grandTotalAmount": 8640.0,
    "paidAmount": 8640.0,
    "balanceAmount": 0.0,
    "paymentStatus": "Paid",
    "currencyCode": "INR"
  },
  "termsAndConditions": "Standard hotel registration terms apply.",
  "guestSignatureLabel": "Guest Signature",
  "staffSignatureLabel": "Staff Signature"
}
```

Errors: `400`, `401`, `403`, `404`.

## Compatibility Notes

- Existing endpoints such as `/api/v1/check-in/arrivals`, `/api/v1/bookings/{bookingId}/room-assignment-options`, and `/api/v1/bookings/{bookingId}/assign-room` may remain as compatibility aliases during migration.
- New Angular work should target the hotel-scoped and action-specific contracts above.

## OpenAPI Requirements

- Document all request/response DTOs.
- Document `400`, `401`, `403`, `404`, and `409` schemas.
- Document permissions per operation.
- Mark registration card payload as operational registration output, not invoice/tax output.
- Preserve mobile compatibility: no Angular-only payloads or UI-state-only behavior.
