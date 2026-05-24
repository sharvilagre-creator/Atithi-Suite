# Research: Housekeeping + Maintenance Module

## Decision: Reuse Separate Room Status Columns

**Rationale**: The current schema already has `Rooms.OccupancyStatus`, `Rooms.HousekeepingStatus`, `Rooms.MaintenanceStatus`, `Rooms.OperationalStatus`, and `IsAvailableForBooking`. Existing assignment and walk-in code already filters active, vacant, clean/inspected, no-maintenance, available rooms. Keeping separate status dimensions matches the business rule that a room can be `Vacant + Dirty + None + Active` or `Vacant + Clean + OutOfOrder + Active`.

**Alternatives considered**: A single `RoomStatus` field was rejected because it would lose independent occupancy, housekeeping, maintenance, and operational meanings and would make assignment eligibility harder to validate.

## Decision: Use `Rooms.RoomId` as the Room Foreign Key

**Rationale**: The live schema and repositories use `dbo.Rooms.RoomId`, not `Rooms.Id`. New `HousekeepingTasks`, `MaintenanceRequests`, and `RoomMaintenanceBlocks` must use `RoomId UNIQUEIDENTIFIER` with foreign keys to `dbo.Rooms(RoomId)`.

**Alternatives considered**: Copying the prompt's `Rooms(Id)` foreign key was rejected because it would not match this repository's schema.

## Decision: Add Dapper Repositories with Transactional Mutations

**Rationale**: Existing operational modules use Application services plus Infrastructure Dapper repositories for transaction-heavy booking/checkout work. Housekeeping and maintenance actions must update tasks/requests, rooms, status history, and sometimes inventory in the same transaction, so they fit this pattern.

**Alternatives considered**: EF-only changes were rejected because existing checkout/inventory flows are already Dapper/SQL transaction based. Stored procedures for every action were rejected for MVP because action-specific repository methods can keep tests and API behavior closer to current code.

## Decision: Reuse and Extend `RoomStatusHistory`

**Rationale**: The database currently has singular `dbo.RoomStatusHistory` with previous/new occupancy, housekeeping, maintenance, operational, availability fields, reason, actor, timestamp, and correlation id. MVP should reuse it and add nullable source metadata only if needed: `HotelId`, `StatusCategory`, `Remarks`, `SourceTransactionType`, and `SourceTransactionId`.

**Alternatives considered**: Creating a brand-new `RoomStatusHistories` table was rejected because the project already stores room status history and checkout writes to it.

## Decision: Create Housekeeping Tasks Inside Checkout Transaction

**Rationale**: `CheckoutRepository.ConfirmCheckoutAsync` already marks assignments checked out, rooms vacant/dirty, and inserts room status history in a serializable transaction. Adding one pending `CheckoutCleaning` task per checked-out room in that same transaction ensures there is no state where a room is dirty but no cleaning work exists.

**Alternatives considered**: An async background event was rejected for MVP because it could leave operational gaps if the worker failed. A later domain-event/outbox approach can be introduced when the platform adds messaging.

## Decision: Use Inclusive/Exclusive Room Block Dates

**Rationale**: Booking and checkout date logic treats the start date as inclusive and the checkout/end date as exclusive. Room blocks should update `RoomInventories.BlockedRooms` for `FromDate <= InventoryDate < ToDate` to match availability math.

**Alternatives considered**: Inclusive end dates were rejected because they would conflict with checkout-date semantics and over-block the release date.

## Decision: Lock Affected Inventory Rows for Blocks

**Rationale**: Room block create/release must preserve `BookedRooms + BlockedRooms <= TotalRooms` and prevent negative blocked counts. Dapper transactions should use `UPDLOCK, HOLDLOCK` on affected `RoomInventories` rows and update all dates atomically.

**Alternatives considered**: Updating counts without locks was rejected because concurrent block/release operations could overbook inventory or produce negative availability.

## Decision: Frontend Uses Real Feature Screens plus Existing Admin Feature Fallbacks

**Rationale**: The current admin navigation has operation menus in `masters-setup-menu.config.ts` and fallback feature-card pages in `admin-feature.config.ts`. MVP should add real Angular screens under `features/housekeeping-maintenance` while keeping admin-feature metadata for menu cards and inactive routes.

**Alternatives considered**: Only changing menu labels was rejected because staff need usable dashboard, task, request, block, board, and history screens.
