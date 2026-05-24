# Research: Room Setup Master

## Decision: Build a dedicated Room Setup API surface under `/api/v1`

**Rationale**: The existing `RoomsController` uses `/api/rooms` for a small owner room creation flow. The requested feature needs master lists, filters, room status changes, bulk create/import, photos, reports, and business-rule-rich validation. A versioned `/api/v1` surface keeps the contract mobile-ready and consistent with the existing amenities master API.

**Alternatives considered**:

- Extend only `RoomsController`: rejected because it would mix legacy owner room endpoints with broader setup and reporting contracts.
- Frontend-only room setup: rejected because uniqueness, assignment eligibility, inventory, and soft delete rules must be backend-owned.

## Decision: Enforce room rules in an application service

**Rationale**: Room number uniqueness, hotel ownership, cross-hotel room type/floor/building validation, soft delete, future assignment restrictions, status assignment eligibility, and inventory updates are business rules. Keeping them in `RoomSetupService` gives controllers a thin API boundary and prevents Angular/mobile drift.

**Alternatives considered**:

- Controller-level validation: rejected because it would violate clean architecture and make reuse by import/bulk/status flows harder.
- Database-only enforcement: rejected because the UI needs friendly validation messages and some rules require booking/future assignment context.

## Decision: Map the existing schema and add support only where absent

**Rationale**: `09_AtithiSuite Schema.sql` already contains core room setup tables: `BedTypes`, `RoomViewTypes`, `Buildings`, `Floors`, `RoomTypes`, `Rooms`, `RoomAvailability`, `RoomAmenities`, and `BookingRooms`. The implementation should map those tables into EF Core entities and preserve existing data. Planning found that the historical schema does not obviously include all support needed for room photo ownership, status history, import batches/rows, audit history, and the recommended filtered unique room number index; an idempotent migration/check script should add missing support.

**Alternatives considered**:

- Recreate all room tables: rejected because the user explicitly stated the tables already exist.
- Use `HotelMediaAssets` for room photos: rejected for room-specific photo management because that table is hotel-scoped and lacks a direct room link.

## Decision: Use a filtered unique index for active room numbers per hotel

**Rationale**: The feature requires room number uniqueness within a hotel while also supporting soft delete. A filtered unique index on `(HotelId, RoomNumber)` where `IsDeleted = 0` protects the system of record and allows old soft-deleted numbers to be handled intentionally.

**Alternatives considered**:

- Application-only duplicate check: rejected because concurrent requests could create duplicates.
- Global room number uniqueness: rejected because different hotels may share the same room number.

## Decision: Treat room status as structured status fields plus history

**Rationale**: The `Rooms` table has occupancy, housekeeping, maintenance, operational, and available-for-booking status fields. Those fields should remain the current state, while a history table records previous values, new values, reason, actor, and timestamp. Assignment eligibility is derived from the current state.

**Alternatives considered**:

- One combined status string: rejected because the assignment matrix depends on separate operational, occupancy, housekeeping, and maintenance states.
- Delete/recreate rooms for housekeeping or maintenance changes: rejected by business rules.

## Decision: Inventory-affecting operations run transactionally

**Rationale**: Adding an active room, deactivating a room, and marking a room out of order affect date-wise inventory. Each operation must leave room state, history, audit, and inventory consistent. Use a database transaction in the repository/application layer and row locks or optimistic concurrency where the date-wise records are mutated.

**Alternatives considered**:

- Update inventory asynchronously after saving room state: rejected because failure would leave inconsistent availability.
- Let Angular calculate inventory deltas: rejected by backend-owned business rules.

## Decision: Bulk create uses preview plus transactional save of accepted rows

**Rationale**: The user requested duplicate handling, preview before save, transaction, and success/failed rows. Preview returns generated rows with validation status. Save accepts preview rows and creates all valid rows atomically for the selected save set; invalid rows are returned with reasons.

**Alternatives considered**:

- Save immediately after range entry: rejected because users need preview.
- Partial save without transaction: rejected because users need reliable summary and consistent inventory.

## Decision: Import is staged as validate, preview, import

**Rationale**: Excel import can contain duplicate, missing, cross-hotel, inactive, and malformed data. Staging gives administrators a predictable review step and makes support easier through import batches and row-level messages.

**Alternatives considered**:

- Parse and save uploaded file in one request: rejected because it obscures invalid rows and increases risk of accidental imports.
- Client-only import validation: rejected because backend validation must be authoritative.

## Decision: Reuse Amenities Master UI conventions

**Rationale**: The request explicitly asks to follow Amenities Master for constant design, look and feel, and tab information. The new Angular feature should mirror the shell, tabs, list query pattern, empty states, toast feedback, pager, unsaved changes guard, and typed service style.

**Alternatives considered**:

- Build a new visual design system: rejected because consistency is more important and would increase scope.

## Decision: Plan tests across backend and Angular

**Rationale**: The feature touches data integrity, inventory, upload, import, and multiple UI workflows. Backend tests must cover authoritative rules and transactions; Angular tests must cover route/query-param state, form validation, error display, and user interaction.

**Alternatives considered**:

- Manual-only testing: rejected because duplicate, assignment, and inventory regressions are high-risk.
