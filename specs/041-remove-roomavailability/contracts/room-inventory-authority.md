# Contract: Room Inventory Authority

This feature removes legacy `RoomAvailability` contracts and standardizes callers on existing inventory and room block surfaces.

## Removed Legacy Contract

### `PUT /api/rooms/{roomId}/availability`

Status: remove.

Previous request:

```json
{
  "roomTypeId": "guid",
  "dates": ["2026-07-01"],
  "block": true
}
```

Reason:

- The route mutates physical-room date flags in `RoomAvailability`.
- It does not express maintenance/housekeeping reason, block status, audit fields, or room-type inventory impact.
- It conflicts with `RoomInventories` as the sellable availability source.

OpenAPI impact:

- Remove the operation from generated OpenAPI.
- Remove any request/response schemas used only by this operation.
- API clients should receive compile-time failures rather than a compatibility shim.
- Mobile clients must move manual room block flows to the room block APIs; sellable availability calendars should use rate inventory/availability search data rather than physical room date flags.

## Replacement: Physical Room Blocks

Use existing room block APIs for physical room out-of-service or manual blocks.

### `GET /api/v1/hotels/{hotelId}/room-blocks`

Purpose: list physical room blocks for hotel/date/status filters.

Authorization: existing `RoomBlockPermissions.View` policy.

Response: `RoomBlockListResponse` with `RoomMaintenanceBlockDto` items.

### `POST /api/v1/rooms/{roomId}/blocks`

Purpose: create a physical room maintenance/manual block.

Authorization: existing `RoomBlockPermissions.Create` policy.

Required behavior:

- Create `RoomMaintenanceBlocks` row.
- Increment `RoomInventories.BlockedRooms` for `FromDate <= InventoryDate < ToDate`.
- Reject when the block would make `BookedRooms + BlockedRooms > TotalRooms`.
- Write room block/inventory audit events.
- Queue OTA/rate inventory sync where existing block service already does so.

### `POST /api/v1/room-blocks/{blockId}/release`

Purpose: release an active block.

Authorization: existing `RoomBlockPermissions.Release` policy.

Required behavior:

- Mark block released.
- Decrement `RoomInventories.BlockedRooms` for affected stayed dates.
- Write audit event.

### `POST /api/v1/room-blocks/{blockId}/cancel`

Purpose: cancel a block that should no longer affect operations.

Authorization: existing `RoomBlockPermissions.Release` policy.

Required behavior:

- Mark block cancelled.
- Remove inventory blocked impact when previously active.
- Write audit event.

## Replacement: Sellable Inventory Calendar

Use existing rate inventory APIs/services for room-type availability calendar views.

Primary Angular surface:

- `frontend/src/app/core/services/rate-inventory.service.ts`
- `listRoomInventories(query)`

Required data displayed by clients:

- `InventoryDate`
- `TotalRooms`
- `BookedRooms`
- `BlockedRooms`
- `AvailableRooms`
- `StopSell`
- `Status`

Client rule:

- Angular may render availability and validation hints.
- Angular must not calculate authoritative inventory mutations.

## Search And Booking Contracts

Availability search, public booking, walk-in booking, cancellation/no-show, payment failure, and pending expiry contracts remain externally stable where possible.

Required internal behavior:

- Search checks `RoomInventories` for every stayed date.
- Booking confirmation increments `RoomInventories.BookedRooms`.
- Cancellation/no-show/expiry/payment failure decrements `RoomInventories.BookedRooms`.
- No API response requires `RoomAvailability` fields.

## Migration Contract

Migration scripts must support a dry-run mode that returns:

```json
{
  "runId": "guid",
  "legacyBookedRows": 0,
  "bookingBackedRows": 0,
  "manualBlockCandidates": 0,
  "duplicates": 0,
  "orphanedRows": 0,
  "unresolvedRows": 0,
  "canDropRoomAvailability": true
}
```

Drop rules:

- `canDropRoomAvailability` must be false when `unresolvedRows > 0`.
- Manual block candidates must be migrated or explicitly waived with an audit note before table drop.
