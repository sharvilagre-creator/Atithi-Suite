# Feature Specification: Remove RoomAvailability Legacy Calendar

**Feature Branch**: `041-remove-roomavailability`  
**Created**: 2026-06-27  
**Status**: Draft  
**Input**: User description: "Remove RoomAvailability, make RoomInventories the only sellable availability source, and use BookingRoomAssignments plus RoomMaintenanceBlocks for physical room planning."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Inventory Remains Authoritative (Priority: P1)

Reservation, public booking, OTA/rate inventory, and owner reporting flows use `RoomInventories` as the only sellable date-wise availability source after `RoomAvailability` is removed.

**Why this priority**: Availability correctness is the highest-risk PMS behavior. Removing the legacy table must not create split-brain availability or double-booking risk.

**Independent Test**: Run availability search, booking confirmation, cancellation/no-show/expiry/payment-failure release, and daily occupancy tests against seeded `RoomInventories` without any `RoomAvailability` table or rows.

**Acceptance Criteria**:

1. **Given** a hotel has room type inventory for stayed dates, **When** a customer or staff member searches availability, **Then** available rooms are calculated from `RoomInventories.TotalRooms - BookedRooms - BlockedRooms`.
2. **Given** a confirmed booking is cancelled, expires, no-shows, or fails payment before confirmation is finalized, **When** inventory is released, **Then** only `RoomInventories.BookedRooms` is decremented for stayed dates and no `RoomAvailability` update is attempted.
3. **Given** concurrent booking attempts target the same room type and dates, **When** inventory is checked and mutated, **Then** the existing `RoomInventories` locking/concurrency strategy prevents oversell.

---

### User Story 2 - Physical Room Planning Uses Assignment And Blocks (Priority: P2)

Front desk and housekeeping screens rely on physical room assignments and maintenance blocks instead of a per-room `RoomAvailability` calendar.

**Why this priority**: Staff still need room-number planning, but that concern must not decide sellable inventory independently.

**Independent Test**: Create room assignments, check in, create/release maintenance blocks, and verify physical-room views use `BookingRoomAssignments`, `RoomMaintenanceBlocks`, and room status fields while `RoomInventories.BlockedRooms` reflects active sellable blocks.

**Acceptance Criteria**:

1. **Given** a room is assigned to a booking, **When** check-in or room-rack views display occupancy, **Then** the physical-room state comes from `BookingRoomAssignments` and room status history rather than `RoomAvailability.IsBooked`.
2. **Given** a room is blocked for maintenance, **When** the block is active for stayed dates, **Then** `RoomMaintenanceBlocks` stores the physical block and `RoomInventories.BlockedRooms` is updated for the affected room type/date range.
3. **Given** a physical room is out of service but no sellable inventory block exists, **When** availability is calculated, **Then** the system does not infer sellable inventory changes from deleted `RoomAvailability` rows.

---

### User Story 3 - Legacy API And UI Paths Are Removed Or Replaced (Priority: P3)

Backend contracts, Angular services/components, test fakes, and SQL scripts no longer expose or reference `RoomAvailability`.

**Why this priority**: Dead legacy paths should fail fast during build/test instead of remaining as hidden production divergence.

**Independent Test**: Build backend and frontend, run SQL convention tests, and run affected API/Angular tests with a text search proving no live source or test assertion references `RoomAvailability` except historical specs or migration notes.

**Acceptance Criteria**:

1. **Given** the `PUT /api/rooms/{roomId}/availability` endpoint is removed or replaced, **When** OpenAPI is generated, **Then** no legacy `RoomAvailability` request/response contract remains.
2. **Given** Angular is built, **When** room availability calendar paths are compiled, **Then** they consume rate/inventory or room-block contracts, not `RoomAvailability`.
3. **Given** test data stores are initialized, **When** tests run, **Then** no in-memory `RoomAvailability` dataset or seed is required.

---

### Edge Cases

- Existing `RoomAvailability.IsBooked = 1` rows may represent either real bookings or manual room blocks; migration must classify and reconcile them before dropping the table.
- Legacy `BookingRooms` rows may exist alongside newer `BookingRoomLines` and `BookingRoomAssignments`; release scripts must use the booking inventory model that is authoritative for the affected booking path.
- Room creation, deletion, deactivation, and room-type changes must keep future `RoomInventories.TotalRooms` correct without generating 365 physical-room calendar rows.
- Checkout-exclusive date semantics must be preserved for bookings and room blocks.
- Reports must handle hotels with no inventory rows for a date range by returning zero-safe metrics rather than failing joins.
- Frontend routes that previously showed room-level green/red calendars must either be removed or re-pointed to room-type inventory and physical-room block views.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST remove `RoomAvailability` as a persisted source of availability from live schema, SQL procedures, repositories, domain entities, DTOs, API endpoints, Angular models/services/components, test fakes, and seed data.
- **FR-002**: System MUST use `RoomInventories` as the sole sellable room-type/date inventory source for booking search, quote validation, booking confirmation, cancellation/no-show/expiry/payment-failure release, rate inventory, OTA/ARI, blocks, reports, and overbooking control.
- **FR-003**: System MUST use `BookingRoomAssignments` for assigned physical rooms and must not use physical room assignment state to replace date-wise sellable inventory.
- **FR-004**: System MUST use `RoomMaintenanceBlocks` plus room housekeeping/maintenance/operational status fields for physical room blocks and must update `RoomInventories.BlockedRooms` for sellable capacity impact.
- **FR-005**: System MUST replace `sp_RoomSetup_RoomAvailability_Generate` and the room creation call that generated 365 rows with logic that creates or adjusts future `RoomInventories` rows for the affected hotel/room type when physical rooms are added.
- **FR-006**: System MUST remove or replace `sp_RoomSetup_RoomAvailability_SetBooked`, `IRoomRepository.BlockDatesAsync`, `IRoomRepository.UnblockDatesAsync`, `RoomService.BlockDatesAsync`, and `PUT /api/rooms/{roomId}/availability` with a room block workflow based on `RoomMaintenanceBlocks` when manual physical room blocking is still needed.
- **FR-007**: System MUST update booking status release, pending expiry, payment failure, check-in, owner dashboard, and legacy hotel search SQL so none reads or writes `dbo.RoomAvailability`.
- **FR-008**: System MUST update frontend `RoomAvailability` model, `HotelService.getRoomAvailability`, `OwnerService.blockDates`, and `AvailabilityCalendarComponent` consumers to use `RoomInventories`/rate inventory or room block contracts.
- **FR-009**: System MUST remove `RoomAvailability` from test data stores and replace assertions with inventory behavior tests covering room create, room deactivate/delete, room block, booking confirm, cancel, expire, no-show, and payment-failure release.
- **FR-010**: System MUST include a data migration/reconciliation step that reports existing `RoomAvailability.IsBooked = 1` rows, maps rows backed by bookings to existing booking data, maps manual blocks to `RoomMaintenanceBlocks`/`RoomInventories.BlockedRooms`, and blocks table drop if unresolved rows remain.
- **FR-011**: System MUST preserve existing `RoomInventories` concurrency protections using transactions and appropriate locks for all inventory mutations.
- **FR-012**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-013**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST define database migration impact for migration/reconciliation, procedure updates, constraints/index cleanup, and final `RoomAvailability` table drop.
- **OR-002**: Feature MUST audit room inventory and room block mutations with actor, action, target, correlation ID, and before/after safe values.
- **OR-003**: Feature MUST define monitoring and rollback for inventory reconciliation, table drop, booking release paths, and report/search regressions.

### Key Entities *(include if feature involves data)*

- **RoomInventory**: Date-wise sellable room-type inventory with total, booked, blocked, available, status, and concurrency constraints.
- **BookingRoomAssignment**: Physical room assignment for bookings, check-in, room rack, room move, and operational occupancy.
- **RoomMaintenanceBlock**: Physical room block for maintenance/housekeeping/out-of-service windows that can affect sellable blocked inventory.
- **Room**: Physical room master whose creation/deactivation affects room-type inventory capacity but does not own sellable availability by date.
- **InventoryReconciliationReport**: Migration output that classifies legacy booked rows as booking-backed, manual-block-backed, duplicate, orphaned, or unresolved.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A repository-wide search of live source, SQL, frontend, and tests returns no `RoomAvailability` references outside historical specs, migration notes, or explicit drop/reconciliation scripts.
- **SC-002**: Availability search, booking confirmation, cancellation/no-show/expiry/payment-failure release, rate inventory, and owner/report dashboard tests pass using only `RoomInventories`.
- **SC-003**: Migration dry run reports counts for all legacy `RoomAvailability.IsBooked = 1` rows and refuses destructive drop when unresolved rows remain.
- **SC-004**: Room block create/release tests prove `RoomMaintenanceBlocks` and `RoomInventories.BlockedRooms` stay consistent across stayed dates with checkout-exclusive semantics.
- **SC-005**: Backend and Angular builds pass after removing the legacy API/model/component references.

## Assumptions

- Existing booking data in `Bookings`, `BookingRoomLines`/`BookingRooms`, `BookingDailyRates`, and `BookingRoomAssignments` is sufficient to reconstruct booking-backed legacy booked dates.
- `RoomInventories` already exists for active hotels and room types and remains mandatory for new hotel setup.
- `RoomMaintenanceBlocks` is available from the housekeeping/maintenance module and is the preferred replacement for manual physical room blocks.
- Historical specs may continue to mention `RoomAvailability`; the removal criterion applies to live implementation and current tests.
- This feature is a planned migration/removal effort, not an immediate production code change in this turn.
