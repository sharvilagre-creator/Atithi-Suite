# Implementation Plan: Remove RoomAvailability Legacy Calendar

**Branch**: `037-payment-gateway-module` | **Feature Directory**: `041-remove-roomavailability` | **Date**: 2026-06-27 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/041-remove-roomavailability/spec.md`

**Note**: The active git branch did not match the new Spec Kit feature name when `/speckit.plan` setup ran. The plan targets `specs/041-remove-roomavailability`; branch cleanup can be handled before implementation.

## Summary

Remove `RoomAvailability` as a legacy physical-room/date booked calendar. `RoomInventories` becomes the only sellable room-type/date inventory source for availability search, booking, release, rate inventory, reports, and OTA/ARI paths. Physical room planning remains supported through `BookingRoomAssignments`, `RoomMaintenanceBlocks`, and room status fields. The implementation removes old SQL procedures and API/UI/test references, migrates any meaningful legacy booked rows, and drops the table only after reconciliation succeeds.

## Technical Context

**Language/Version**: C# on ASP.NET Core Web API (.NET 10 target per constitution), TypeScript/Angular frontend, T-SQL stored procedures  
**Primary Dependencies**: ASP.NET Core controllers/services, Dapper repositories, SQL Server stored procedures, Angular services/components, xUnit-style backend tests, Angular test runner  
**Storage**: SQL Server `dbo` schema; authoritative tables include `RoomInventories`, `BookingRoomAssignments`, `RoomMaintenanceBlocks`, `Rooms`, `RoomTypes`, `Bookings`, `BookingRoomLines`/legacy `BookingRooms`  
**Testing**: `dotnet test` backend/API suites, SQL convention/readiness tests, Angular service/component tests where touched  
**Target Platform**: Atithi Suite web/API deployment with future mobile clients using the same API  
**Project Type**: Modular monolith web application with ASP.NET Core API and Angular frontend  
**Performance Goals**: Availability search and inventory mutation paths continue to use date-wise indexed inventory lookups; migration dry run must be bounded by hotel/date filters when run in production-sized data  
**Constraints**: No split-brain availability; no booking oversell; checkout date remains exclusive; table drop is gated by reconciliation; no client-owned availability rules  
**Scale/Scope**: Cross-cutting inventory cleanup across SQL, backend domain/application/infrastructure/API, Angular, and tests

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Plan stays within ASP.NET Core/C#, Angular, SQL Server, and existing Dapper repository patterns.
- Architecture: PASS. Domain entities, Application services/interfaces, Infrastructure repositories/SQL, API controllers, and Angular clients are updated within their current boundaries.
- API-first: PASS. Legacy endpoint removal/replacement is documented in [contracts/room-inventory-authority.md](./contracts/room-inventory-authority.md), including replacement room block and inventory surfaces.
- System shape: PASS. No microservice or new project is introduced.
- Business rules: PASS. Sellable availability remains backend-owned through `RoomInventories`; Angular only consumes inventory/block contracts.
- Booking integrity: PASS. The design keeps date-wise inventory and existing `RoomInventories` locking/concurrency patterns as the booking source of truth.
- Identity/security: PASS. Removed/replacement endpoints keep existing authorization policies such as room block permissions and admin/manager inventory permissions.
- Auditability: PASS. Room inventory and room block changes require audit coverage; reconciliation output records migration decisions.
- Quality: PASS. Plan includes backend integration/unit, SQL convention, API/OpenAPI, Angular service/component, migration dry-run, and concurrency tests.
- Operations: PASS. Plan includes migration dry run, unresolved-row stop condition, monitoring, rollback, and table-drop sequencing.

## Project Structure

### Documentation (this feature)

```text
specs/041-remove-roomavailability/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
`-- contracts/
    `-- room-inventory-authority.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.Core/
|   `-- Entities/
|       |-- Room.cs
|       `-- RoomAvailability.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/IRoomRepository.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Room/
|   `-- Services/RoomService.cs
|-- AtithiSuite.API/
|   `-- Controllers/RoomsController.cs
`-- AtithiSuite.Infrastructure/
    |-- Repositories/
    |   |-- RoomRepository.cs
    |   |-- CheckInRepository.cs
    |   |-- RateInventoryRepository.cs
    |   `-- RoomBlockRepository.cs
    `-- Persistence/Sql/
        |-- RoomSetup/
        |-- Booking/
        |-- Payments/
        |-- PropertySetup/
        |-- Reports/
        `-- RateInventory/

frontend/src/app/
|-- core/models/room.model.ts
|-- core/services/hotel.service.ts
|-- core/services/owner.service.ts
|-- core/services/rate-inventory.service.ts
|-- core/services/housekeeping-maintenance.service.ts
`-- shared/components/availability-calendar/

tests/
|-- AtithiSuite.API.Tests/
`-- AtithiSuite.Application.Tests/
```

**Structure Decision**: Use the existing modular monolith and layered folders. No new source project is needed. The feature removes a legacy entity/table and rewires existing inventory/block surfaces.

## Phase 0: Research Decisions

See [research.md](./research.md).

Key outcomes:

- `RoomInventories` is authoritative for sellable availability.
- `BookingRoomAssignments` remains the physical room assignment source.
- `RoomMaintenanceBlocks` plus room status fields replace manual physical room blocking, and existing room block APIs should be reused.
- `sp_RoomSetup_RoomInventory_AdjustFuture` is the preferred room create/deactivate inventory adjustment path instead of generating `RoomAvailability` rows.
- Dropping `RoomAvailability` is gated by a dry-run reconciliation report.

## Phase 1: Design

See [data-model.md](./data-model.md) and [contracts/room-inventory-authority.md](./contracts/room-inventory-authority.md).

### SQL Removal And Replacement

Update or remove these legacy `RoomAvailability` references:

- `src/AtithiSuite.Infrastructure/Persistence/Sql/RoomSetup/room-setup-stored-procedures.sql`
  - Remove `sp_RoomSetup_RoomAvailability_Generate`.
  - Remove `sp_RoomSetup_RoomAvailability_SetBooked`.
  - Use or extend `sp_RoomSetup_RoomInventory_AdjustFuture` from room setup Dapper SQL for future room-type inventory changes.
- `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/booking-stored-procedures.sql`
  - Replace release updates against `dbo.RoomAvailability` in booking status release and pending expiry flows with `RoomInventories.BookedRooms` release logic.
- `src/AtithiSuite.Infrastructure/Persistence/Sql/Payments/payment-persistence-stored-procedures.sql`
  - Replace payment failure availability cleanup with `RoomInventories.BookedRooms` release logic.
- `src/AtithiSuite.Infrastructure/Persistence/Sql/Reports/reports-dashboard-stored-procedures.sql`
  - Replace owner dashboard occupancy join to `RoomAvailability` with `RoomInventories` aggregation.
- `src/AtithiSuite.Infrastructure/Persistence/Sql/PropertySetup/property-setup-stored-procedures.sql`
  - Replace old hotel search `NOT EXISTS dbo.RoomAvailability` logic with inventory availability by room type/date.
- Add migration/reconciliation SQL that:
  - Counts `RoomAvailability.IsBooked = 1` rows.
  - Classifies rows backed by real bookings/assignments.
  - Classifies manual blocks that should become `RoomMaintenanceBlocks` and `RoomInventories.BlockedRooms`.
  - Blocks the final table drop when unresolved rows remain.
  - Drops obsolete indexes/procedures/table only after reconciliation is clean.

### Backend Cleanup

Remove or refactor:

- `src/AtithiSuite.Core/Entities/RoomAvailability.cs`
- `Room.Availability` navigation in `src/AtithiSuite.Core/Entities/Room.cs`
- `IRoomRepository.GenerateAvailabilityAsync`
- `IRoomRepository.BlockDatesAsync`
- `IRoomRepository.UnblockDatesAsync`
- Matching methods in `src/AtithiSuite.Infrastructure/Repositories/RoomRepository.cs`
- `RoomService.CreateRoomAsync` call that generates 365 legacy rows
- `RoomService.BlockDatesAsync`
- `IRoomService.BlockDatesAsync`
- `RoomsController` endpoint `PUT /api/rooms/{roomId}/availability`
- `CheckInRepository.MarkLegacyRoomAvailabilityBookedAsync` and its caller

Replacement behavior:

- Room creation/deactivation adjusts future `RoomInventories.TotalRooms` for the room type, preserving `BookedRooms + BlockedRooms <= TotalRooms`.
- Manual physical room blocking uses existing `RoomBlocksController` endpoints:
  - `GET /api/v1/hotels/{hotelId}/room-blocks`
  - `POST /api/v1/rooms/{roomId}/blocks`
  - `POST /api/v1/room-blocks/{blockId}/release`
  - `POST /api/v1/room-blocks/{blockId}/cancel`
- Booking, payment, cancellation, expiry, and no-show release paths mutate only `RoomInventories`.

### Frontend Cleanup

Remove or refactor:

- `RoomAvailability` and legacy `BlockDatesRequest` from `frontend/src/app/core/models/room.model.ts` if unused after API replacement.
- `HotelService.getRoomAvailability`.
- `OwnerService.blockDates` or route it to the existing housekeeping/maintenance room block service.
- `AvailabilityCalendarComponent` if still tied to room-level `RoomAvailability`; replace consumers with rate inventory or room block views.

Replacement surfaces:

- Use `rate-inventory.service.ts` for room-type inventory calendar views.
- Use `housekeeping-maintenance.service.ts` for physical room block views/actions.

### Tests

Remove or refactor:

- `TestDataStore.RoomAvailability` and the in-memory set enumerator.
- Room repository fake methods for `GenerateAvailabilityAsync`, `BlockDatesAsync`, and `UnblockDatesAsync`.
- Tests asserting SQL contains `RoomAvailability`.

Add or update tests:

- Room create increases future `RoomInventories.TotalRooms`.
- Room deactivate/delete decreases future `RoomInventories.TotalRooms` without violating booked/blocked counts.
- Room block create/release updates `RoomMaintenanceBlocks` and `RoomInventories.BlockedRooms`.
- Booking confirm increments `BookedRooms`; cancel/no-show/expire/payment-fail decrements `BookedRooms`.
- Availability search and public/mobile booking APIs use `RoomInventories` only.
- Owner dashboard and reports use inventory aggregation.
- Migration dry run reports booked legacy rows and refuses drop when unresolved rows remain.
- Repository-wide guard test proves live source has no `RoomAvailability` references after removal.

## Operational Plan

1. Deploy a non-destructive migration that adds reconciliation views/procedures or scripts and reports legacy row classifications.
2. Run dry run by environment and hotel/date batch; export counts for booking-backed, manual-block-backed, duplicate, orphaned, and unresolved rows.
3. Migrate manual blocks to `RoomMaintenanceBlocks` and increment `RoomInventories.BlockedRooms` inside transactions.
4. Verify booking-backed rows already exist in booking/inventory records; do not double-apply `BookedRooms`.
5. Release application code that no longer reads or writes `RoomAvailability`.
6. Run smoke tests and monitor availability search, booking confirmation, cancellation/expiry/payment failure release, room block, and occupancy reports.
7. Drop `RoomAvailability` table, obsolete indexes, and obsolete procedures after unresolved count is zero and code has been deployed.

## Rollback Plan

- Before table drop: rollback application code and leave reconciliation artifacts in place; `RoomAvailability` remains untouched except migrated manual blocks that have audit entries.
- After manual block migration: rollback by releasing created `RoomMaintenanceBlocks` and decrementing `RoomInventories.BlockedRooms` using the reconciliation report, only if the table has not yet been dropped.
- After table drop: restore from database backup or point-in-time restore if emergency requires legacy table recovery. Preferred rollback is application-level: keep using `RoomInventories` and fix forward, because reintroducing dual availability sources reopens consistency risk.

## Post-Design Constitution Check

- Technology: PASS.
- Architecture: PASS.
- API-first: PASS, replacement/removal contract is documented.
- System shape: PASS.
- Business rules: PASS, authoritative inventory remains backend-owned.
- Booking integrity: PASS, date-wise `RoomInventories` remains mandatory.
- Identity/security: PASS, existing room block and inventory permissions are reused.
- Auditability: PASS, room inventory and room block mutations require audit logs.
- Quality: PASS, test matrix covers SQL/backend/frontend/migration/concurrency.
- Operations: PASS, reconciliation, monitoring, and rollback are defined.

## Complexity Tracking

No constitution violations. The cross-cutting migration is required because `RoomAvailability` is referenced by legacy SQL, backend services, frontend models, and tests; the simpler "drop table only" approach is rejected because it would break runtime paths and risk data loss for manual blocks.
