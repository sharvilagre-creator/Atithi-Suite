# Research: Remove RoomAvailability Legacy Calendar

## Decision: Make RoomInventories The Only Sellable Availability Source

**Rationale**: The current platform already has `RoomInventories` with `TotalRooms`, `BookedRooms`, `BlockedRooms`, `AvailableRooms`, status, and rate inventory integration. The constitution requires date-wise inventory and backend-owned availability rules. Keeping `RoomAvailability` as a parallel physical-room calendar lets screens disagree about whether a room type can be sold.

**Alternatives considered**:

- Keep both tables and sync them bidirectionally. Rejected because two writable availability sources create split-brain behavior and hard-to-debug race conditions.
- Keep `RoomAvailability` as the public booking source. Rejected because it is room-level and cannot represent room-type inventory, rate inventory, OTA ARI, or overbooking controls cleanly.
- Drop `RoomAvailability` immediately. Rejected because legacy SQL/backend/frontend/test paths still reference it and because booked rows may encode manual blocks.

## Decision: Use BookingRoomAssignments For Physical Room Assignment

**Rationale**: Existing check-in and room move features already treat `BookingRoomAssignments` as the physical room assignment table with date ranges and statuses. It is the correct source for room rack/check-in/occupancy assignment views.

**Alternatives considered**:

- Infer physical occupancy from `RoomInventories.BookedRooms`. Rejected because inventory is room-type/date capacity, not a room-number assignment table.
- Introduce a new `RoomAssignments` table. Rejected because existing specs and repositories already use `BookingRoomAssignments`.

## Decision: Use RoomMaintenanceBlocks For Manual Physical Blocks

**Rationale**: `RoomBlocksController`, `RoomBlockService`, `RoomBlockRepository`, and Angular `housekeeping-maintenance.service.ts` already provide room block list/create/release/cancel endpoints. `RoomBlockRepository` updates `RoomInventories.BlockedRooms`, which is the correct sellable inventory impact.

**Alternatives considered**:

- Reuse old `PUT /api/rooms/{roomId}/availability`. Rejected because it writes `RoomAvailability` and hides whether the block is maintenance, housekeeping, out-of-service, or owner/manual.
- Add another blocking endpoint. Rejected because the housekeeping/maintenance room block API already exists.

## Decision: Adjust Future RoomInventories On Room Master Changes

**Rationale**: Room creation previously generated 365 `RoomAvailability` rows. The replacement behavior is to adjust future `RoomInventories.TotalRooms` for the room's hotel and room type. The repo already contains `sp_RoomSetup_RoomInventory_AdjustFuture`, which is a better fit for room master capacity changes.

**Alternatives considered**:

- Do nothing on room create. Rejected because new physical rooms would not increase future sellable capacity.
- Generate room-level rows in another table. Rejected because it recreates the removed legacy model.

## Decision: Gate Table Drop With Reconciliation

**Rationale**: Existing `RoomAvailability.IsBooked = 1` rows may be historical booking state or manual blocks. The table should be dropped only after a dry run classifies rows and migrates any manual block meaning into `RoomMaintenanceBlocks`/`RoomInventories.BlockedRooms`.

**Alternatives considered**:

- Trust bookings and discard all rows. Rejected because manual blocks would be lost.
- Keep the table as archive. Rejected for live schema because any remaining table invites accidental reads/writes. A migration export/report is enough for audit.

**Implementation assumption**: The removal migration defaults to dry-run mode, writes `RoomAvailabilityRemovalAudit`, optionally migrates unknown booked rows to `RoomMaintenanceBlocks`, updates `RoomInventories.BlockedRooms`, and only drops the table when `@CanDropRoomAvailability = 1` and unresolved rows are zero.

## Decision: Remove Legacy API And UI Contracts

**Rationale**: The API endpoint `PUT /api/rooms/{roomId}/availability`, Angular `RoomAvailability` model, `HotelService.getRoomAvailability`, `OwnerService.blockDates`, and the room-level calendar component are tied to the legacy table. Replacement UI should consume rate inventory for sellable availability and room block APIs for physical blocks.

**Alternatives considered**:

- Keep the endpoint but back it with `RoomMaintenanceBlocks`. Rejected because the route name and request shape are ambiguous and room-level availability is no longer the sellable concept.
- Keep a derived compatibility API. Rejected unless a specific old screen still requires it; no new work should depend on it.

## Decision: Use RoomInventories For Owner Dashboard Occupancy

**Rationale**: Existing reports already calculate daily occupancy from `RoomInventories` in other sections. Owner dashboard should use the same formula: `BookedRooms / NULLIF(TotalRooms - BlockedRooms, 0)`.

**Alternatives considered**:

- Calculate occupancy from `RoomAvailability.IsBooked`. Rejected because it counts physical room rows and ignores room-type inventory blocks.
