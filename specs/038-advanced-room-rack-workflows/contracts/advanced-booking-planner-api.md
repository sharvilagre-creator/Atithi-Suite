# API Contract: Advanced Booking Planner Workflows

Base path: `/api/v1`

All endpoints require authentication, hotel/property scope authorization, permission checks, OpenAPI metadata, and standard validation/problem responses. Angular and future mobile clients must consume the same API contracts.

Implementation note: mutation endpoints keep the user-requested route shape (`/booking-planner/...` and `/bookings/{bookingId}/...`). To let the existing hotel-access authorization policy resolve scope on those non-hotel routes, clients include `hotelId` as an optional body field on POST workflow requests and as a query parameter on quick-view reads. The backend still reloads the booking/assignment and treats the database transaction as the source of truth.

## Planner Event Read Model

Existing planner reads should add these fields to booking events:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "bookingRoomLineId": "11111111-1111-1111-1111-111111111111",
  "roomAssignmentId": "22222222-2222-2222-2222-222222222222",
  "bookingNumber": "BK-2026-000101",
  "guestName": "Raj Patel",
  "roomId": "33333333-3333-3333-3333-333333333333",
  "roomNumber": "101",
  "roomTypeId": "44444444-4444-4444-4444-444444444444",
  "roomTypeName": "Deluxe Room",
  "checkInDate": "2026-05-10",
  "checkoutDate": "2026-05-13",
  "bookingStatus": "Confirmed",
  "paymentStatus": "Paid",
  "assignmentStatus": "Assigned",
  "bookingRowVersion": "AAAAAAAAB9E=",
  "canDrag": true,
  "canResize": true,
  "canSplit": true,
  "canMerge": true
}
```

Checkout date is exclusive for all planner calculations.

## POST `/booking-planner/move-preview`

Permission: `planner.drag-move` plus `booking.modify-stay` when dates change, `room.assignment.change` when room changes, and `room.move` for checked-in room moves.

Request:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "roomAssignmentId": "22222222-2222-2222-2222-222222222222",
  "fromRoomId": "33333333-3333-3333-3333-333333333333",
  "toRoomId": "55555555-5555-5555-5555-555555555555",
  "oldCheckInDate": "2026-05-10",
  "oldCheckoutDate": "2026-05-13",
  "newCheckInDate": "2026-05-12",
  "newCheckoutDate": "2026-05-15",
  "bookingRowVersion": "AAAAAAAAB9E="
}
```

Response `200`:

```json
{
  "canMove": true,
  "requiresConfirmation": true,
  "requiresManagerApproval": false,
  "movementType": "RoomAndDateChange",
  "oldTotalAmount": 10000,
  "newTotalAmount": 12000,
  "differenceAmount": 2000,
  "paymentImpact": "BalanceIncreased",
  "inventoryImpact": "Available",
  "warnings": [
    "Price will increase by INR 2,000."
  ],
  "errors": []
}
```

Errors:

- `400`: invalid date range, missing identifiers, unsupported movement.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking, assignment, or room not found.
- `409`: stale row version, room conflict, inventory unavailable, rate missing, room not ready.

## POST `/booking-planner/move`

Permission: same as preview; `planner.override-conflict` if preview required override.

Request:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "roomAssignmentId": "22222222-2222-2222-2222-222222222222",
  "toRoomId": "55555555-5555-5555-5555-555555555555",
  "newCheckInDate": "2026-05-12",
  "newCheckoutDate": "2026-05-15",
  "reason": "Guest requested date change",
  "bookingRowVersion": "AAAAAAAAB9E=",
  "previewToken": null
}
```

Response `200`:

```json
{
  "success": true,
  "message": "Booking moved successfully.",
  "data": {
    "bookingId": "00000000-0000-0000-0000-000000000000",
    "bookingNumber": "BK-2026-000101",
    "newRoomNumber": "205",
    "newCheckInDate": "2026-05-12",
    "newCheckoutDate": "2026-05-15",
    "newGrandTotal": 12000,
    "paymentStatus": "PartiallyPaid",
    "bookingRowVersion": "AAAAAAAAB9F="
  }
}
```

Transactional requirements:

1. Load booking with row version.
2. Validate booking status and permissions.
3. Load assignment and target room.
4. Validate room readiness and assignment overlap.
5. Validate inventory and rates when dates or room type change.
6. Recalculate daily rates, totals, and payment status.
7. Update booking, room lines, daily rates, room inventories, and assignments.
8. Insert booking modification history, room status history for checked-in room move, and planner action log.
9. Commit or roll back the whole operation.

## POST `/booking-planner/resize-preview`

Permission: `planner.resize-booking` and `booking.modify-stay`.

Request:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "roomAssignmentId": "22222222-2222-2222-2222-222222222222",
  "oldCheckInDate": "2026-05-10",
  "oldCheckoutDate": "2026-05-13",
  "newCheckInDate": "2026-05-10",
  "newCheckoutDate": "2026-05-15",
  "bookingRowVersion": "AAAAAAAAB9E="
}
```

Response `200`:

```json
{
  "canResize": true,
  "resizeType": "ExtendStay",
  "oldNights": 3,
  "newNights": 5,
  "oldTotalAmount": 12000,
  "newTotalAmount": 20000,
  "differenceAmount": 8000,
  "inventoryAvailable": true,
  "paymentImpact": "BalanceIncreased",
  "warnings": [
    "Balance amount will increase by INR 8,000."
  ],
  "errors": []
}
```

## POST `/booking-planner/resize`

Permission: `planner.resize-booking` and `booking.modify-stay`.

Request:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "roomAssignmentId": "22222222-2222-2222-2222-222222222222",
  "newCheckInDate": "2026-05-10",
  "newCheckoutDate": "2026-05-15",
  "reason": "Guest extended stay",
  "bookingRowVersion": "AAAAAAAAB9E=",
  "previewToken": null
}
```

Response `200`:

```json
{
  "success": true,
  "message": "Booking dates updated successfully.",
  "data": {
    "bookingId": "00000000-0000-0000-0000-000000000000",
    "bookingNumber": "BK-2026-000101",
    "newCheckInDate": "2026-05-10",
    "newCheckoutDate": "2026-05-15",
    "newNights": 5,
    "newGrandTotal": 20000,
    "paymentStatus": "PartiallyPaid",
    "bookingRowVersion": "AAAAAAAAB9F="
  }
}
```

## Direct Calendar Editing Contracts

### Create Booking From Rack

Reuse `POST /api/v1/bookings` with prefilled request context from the Room Rack. The backend must revalidate availability, quote, policies, customer/guest, source reference, and inventory.

### Block Room

Endpoint: `POST /api/v1/rooms/{roomId}/blocks`

Permission: `planner.direct-block-room` and `room.block.create`.

Request:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "fromDate": "2026-05-20",
  "toDate": "2026-05-21",
  "blockType": "OwnerBlocked",
  "reason": "VIP hold",
  "description": "Held by front desk from Room Rack"
}
```

### Maintenance Request

Endpoint: `POST /api/v1/maintenance/requests`

Permission: `planner.direct-maintenance`.

### Room Status Update

Endpoint: `POST /api/v1/rooms/{roomId}/status`

Permission: module-specific room status permission.

### Quick Booking Drawer

Endpoint: `GET /api/v1/bookings/{bookingId}/quick-view?hotelId={hotelId}`

Permission: `planner.view`.

Response includes booking header, guest, stay, assignment, balance, status, and allowed action flags for planner menus.

## POST `/bookings/{bookingId}/room-split-preview`

Permission: `planner.split-room`.

Request:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "currentRoomAssignmentId": "22222222-2222-2222-2222-222222222222",
  "splitDate": "2026-05-12",
  "newRoomId": "55555555-5555-5555-5555-555555555555",
  "reason": "Room maintenance required",
  "bookingRowVersion": "AAAAAAAAB9E="
}
```

Response `200`:

```json
{
  "canSplit": true,
  "splitDate": "2026-05-12",
  "segments": [
    {
      "roomNumber": "101",
      "fromDate": "2026-05-10",
      "toDate": "2026-05-12"
    },
    {
      "roomNumber": "205",
      "fromDate": "2026-05-12",
      "toDate": "2026-05-15"
    }
  ],
  "priceImpact": "NoChange",
  "warnings": [],
  "errors": []
}
```

## POST `/bookings/{bookingId}/room-split`

Permission: `planner.split-room`.

Apply behavior:

1. Load booking and current assignment.
2. Validate status is Confirmed or CheckedIn.
3. Validate split date is inside stay range.
4. Validate new room is active, same room type for MVP, and has no overlapping assignment.
5. Shorten old assignment to split date.
6. Create second assignment from split date to original checkout.
7. Mark both assignments with split metadata.
8. Insert room move history for checked-in booking when applicable.
9. Insert planner action log.
10. Commit transaction.

## POST `/bookings/{bookingId}/room-merge-preview`

Permission: `planner.merge-room`.

Request:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "assignmentIds": [
    "22222222-2222-2222-2222-222222222222",
    "66666666-6666-6666-6666-666666666666"
  ],
  "targetRoomId": "55555555-5555-5555-5555-555555555555",
  "reason": "Same room available for full stay",
  "bookingRowVersion": "AAAAAAAAB9E="
}
```

Response `200`:

```json
{
  "canMerge": true,
  "mergedFromDate": "2026-05-10",
  "mergedToDate": "2026-05-15",
  "targetRoomNumber": "205",
  "availabilityImpact": "Available",
  "priceImpact": "NoChange",
  "warnings": [],
  "errors": []
}
```

## POST `/bookings/{bookingId}/room-merge`

Permission: `planner.merge-room`.

Apply behavior:

1. Load selected assignment segments.
2. Validate same booking and row version.
3. Validate adjacent date ranges and compatible room type.
4. Validate target room availability for the full merged date range.
5. Expand target assignment date range.
6. Mark other assignment as Merged or Released.
7. Insert planner action log.
8. Commit transaction.

## Database Contract

Add split metadata to `RoomAssignments` or the currently authoritative assignment table if not already present:

```sql
ALTER TABLE dbo.RoomAssignments
ADD ParentAssignmentId UNIQUEIDENTIFIER NULL,
    SplitGroupId UNIQUEIDENTIFIER NULL,
    SegmentNumber INT NULL,
    IsSplitSegment BIT NOT NULL CONSTRAINT DF_RoomAssignments_IsSplitSegment DEFAULT 0;
```

Add `BookingPlannerActionLogs` with action types:

- DragMove
- Resize
- DirectCreateBooking
- DirectBlockRoom
- DirectMaintenanceRequest
- SplitRoom
- MergeRoom
- ConflictOverride

## Frontend Service Contract

Add typed Angular service methods:

```ts
movePreview(request: PlannerMovePreviewRequest): Observable<PlannerMovePreviewResponse>;
move(request: PlannerMoveRequest): Observable<PlannerMoveResponse>;
resizePreview(request: PlannerResizePreviewRequest): Observable<PlannerResizePreviewResponse>;
resize(request: PlannerResizeRequest): Observable<PlannerResizeResponse>;
quickView(bookingId: string, hotelId?: string | null): Observable<PlannerQuickBookingView>;
splitPreview(bookingId: string, request: PlannerSplitPreviewRequest): Observable<PlannerSplitPreviewResponse>;
split(bookingId: string, request: PlannerSplitRequest): Observable<PlannerSplitResponse>;
mergePreview(bookingId: string, request: PlannerMergePreviewRequest): Observable<PlannerMergePreviewResponse>;
merge(bookingId: string, request: PlannerMergeRequest): Observable<PlannerMergeResponse>;
```

## OpenAPI Requirements

- Document all enum values, request/response schemas, and validation/conflict examples.
- Include permissions on every operation.
- Include `400`, `401`, `403`, `404`, and `409` responses where applicable.
- Document checkout-exclusive date behavior and stale row-version conflicts.
- Document that frontend previews are advisory and apply endpoints revalidate everything.

## Implementation Notes And Deviations

- MVP split/merge uses the current authoritative assignment table, `dbo.BookingRoomAssignments`, with `ParentAssignmentId`, `SplitGroupId`, `SegmentNumber`, and `IsSplitSegment`.
- Same-room-type split/merge is implemented first. Different-room-type split remains manager-approval territory and is rejected by the current SQL preview/apply path.
- Move and resize SQL procedures include transactional row-version checks, room readiness/overlap checks, stay-policy checks, and planner audit insertion. Rate/inventory recalculation hooks are represented in the transaction contract and should be aligned with the live rate/folio implementation before broad rollout.
- Apply endpoints revalidate after preview and convert planner SQL conflict numbers (`51000`-`51399`) into HTTP `409`.
- Direct empty-cell booking creation still reuses the existing booking module route/API; the Room Rack only sends prefilled context and does not treat an empty cell as guaranteed availability.
