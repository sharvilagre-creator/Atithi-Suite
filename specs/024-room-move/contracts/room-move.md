# Contract: Room Move

All endpoints require authenticated Admin/Manager/Staff access, hotel/property scope validation, and the listed permissions. Error responses use the existing validation/problem response conventions. Payloads are API-first and must remain usable by Angular and future mobile clients.

## GET `/api/v1/bookings/{bookingId}/room-move-options`

Permission: `room.move.view`

Query parameters:

- `currentRoomAssignmentId` optional when a booking has multiple active checked-in assignments.
- `roomTypeId` optional, defaults to current room type for MVP.
- `floorId` optional.
- `search` optional room number/search text.

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "bookingNumber": "BK-2026-000101",
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "guestId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
  "guestName": "Raj Patel",
  "bookingStatus": "CheckedIn",
  "rowVersion": "AAAAAAAAB9E=",
  "currentAssignment": {
    "assignmentId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
    "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
    "roomNumber": "101",
    "roomTypeId": "aaaaaaaa-0000-0000-0000-000000000101",
    "roomTypeName": "Deluxe Room",
    "floorName": "1st",
    "ratePlanId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
    "ratePlanName": "Standard",
    "assignmentStatus": "CheckedIn"
  },
  "allowedReasons": [
    "Guest Request",
    "AC Problem",
    "Plumbing Issue",
    "Electrical Issue",
    "Noise Complaint",
    "Cleaning Issue",
    "Wrong Room Assigned",
    "Maintenance Required",
    "Manager Decision",
    "Other"
  ],
  "defaults": {
    "moveDateTimeUtc": "2026-05-13T13:00:00Z",
    "markOldRoomDirty": true,
    "notifyHousekeeping": true,
    "createMaintenanceRequest": false,
    "sameRoomTypeOnly": true
  },
  "pricingImpact": {
    "rateDifferenceAmount": 0.0,
    "chargeAmount": 0.0,
    "refundAmount": 0.0,
    "currencyCode": "INR",
    "postingMode": "RecordOnly"
  },
  "availableRooms": [
    {
      "roomId": "aaaaaaaa-0000-0000-0000-000000001205",
      "roomNumber": "205",
      "roomTypeId": "aaaaaaaa-0000-0000-0000-000000000101",
      "roomTypeName": "Deluxe Room",
      "floorName": "2nd",
      "buildingName": "Main Building",
      "bedTypeName": "King",
      "viewTypeName": "City",
      "occupancyStatus": "Vacant",
      "housekeepingStatus": "Clean",
      "maintenanceStatus": "None",
      "operationalStatus": "Active",
      "isEligible": true,
      "blockedReason": null
    }
  ]
}
```

Errors: `400`, `401`, `403`, `404`, `409`.

## POST `/api/v1/bookings/{bookingId}/room-move`

Permission: `room.move.create`; future cross-room-type moves may require `room.move.override-room-type` or `room.move.approve-price-impact`.

Request:

```json
{
  "currentRoomAssignmentId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
  "newRoomId": "aaaaaaaa-0000-0000-0000-000000001205",
  "moveReason": "AC Problem",
  "moveRemarks": "Guest shifted due to AC cooling issue",
  "moveDateTimeUtc": "2026-05-13T13:00:00Z",
  "markOldRoomDirty": true,
  "notifyHousekeeping": true,
  "createMaintenanceRequest": true,
  "rateDifferenceAmount": 0.0,
  "chargeAmount": 0.0,
  "refundAmount": 0.0,
  "bookingRowVersion": "AAAAAAAAB9E="
}
```

Response `200`:

```json
{
  "success": true,
  "message": "Room moved successfully.",
  "data": {
    "roomMoveHistoryId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
    "bookingId": "00000000-0000-0000-0000-000000000000",
    "bookingNumber": "BK-2026-000101",
    "bookingStatus": "CheckedIn",
    "oldRoomNumber": "101",
    "newRoomNumber": "205",
    "oldAssignmentStatus": "Changed",
    "newAssignmentStatus": "CheckedIn",
    "oldRoomStatusAfterMove": "Vacant/Dirty",
    "newRoomStatusAfterMove": "Occupied/Clean",
    "movedOnUtc": "2026-05-13T13:00:00Z",
    "rowVersion": "AAAAAAAAB9F="
  }
}
```

Errors:

- `400`: invalid request, missing reason, booking not CheckedIn, same room selected, cross-room-type move blocked.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking, current assignment, or new room not found.
- `409`: stale row version, room no longer eligible, assignment conflict, transaction conflict.

## GET `/api/v1/bookings/{bookingId}/room-move-history`

Permission: `room.move.history.view`

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "bookingNumber": "BK-2026-000101",
  "items": [
    {
      "roomMoveHistoryId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
      "oldRoomNumber": "101",
      "newRoomNumber": "205",
      "oldRoomTypeName": "Deluxe Room",
      "newRoomTypeName": "Deluxe Room",
      "moveReason": "AC Problem",
      "moveRemarks": "Guest shifted due to AC cooling issue",
      "movedOnUtc": "2026-05-13T13:00:00Z",
      "movedByUserName": "Front Desk User",
      "oldRoomStatusAfterMove": "Vacant/Dirty",
      "newRoomStatusAfterMove": "Occupied/Clean",
      "rateDifferenceAmount": 0.0,
      "chargeAmount": 0.0,
      "refundAmount": 0.0,
      "currencyCode": "INR"
    }
  ]
}
```

Errors: `401`, `403`, `404`.

## Frontend Service Contract

Add typed methods to the Angular front-office/check-in service area:

```ts
roomMoveOptions(bookingId: string, query?: RoomMoveOptionsQuery): Observable<RoomMoveOptions>;
moveRoom(bookingId: string, request: RoomMoveRequest): Observable<RoomMoveResponse>;
roomMoveHistory(bookingId: string): Observable<RoomMoveHistoryResponse>;
```

## OpenAPI Requirements

- Document all DTO schemas and enum values.
- Document permissions per operation.
- Document validation and conflict examples for non-CheckedIn bookings, ineligible new rooms, stale row versions, and cross-room-type MVP blocks.
- Mark pricing impact as `RecordOnly` in MVP; no invoice, folio, tax, payment, charge, or refund side effects.

