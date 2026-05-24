# Research: Amenity Management Endpoints

## Decision: Reuse Existing Normalized Amenity Schema

**Rationale**: `09_AtithiSuite Schema.sql` already defines the required tables: `AmenityCategories`, `Amenities`, `HotelAmenities`, and `RoomTypeAmenities`. The existing Core entities and `AppDbContext` already map these tables.

**Alternatives considered**: Creating new tables or migration scripts. Rejected because the schema already supports the requested endpoints.

## Decision: Use Versioned Controller Routes Under `/api/v1`

**Rationale**: The requested endpoint list uses `/api/v1/...`, while the existing public amenities controller uses `/api/amenities`. A new controller avoids breaking existing clients and makes the new master/assignment API clearly versioned.

**Alternatives considered**: Extending the existing `/api/amenities` controller. Rejected because it would mix public read-only listing behavior with administrative master and assignment operations.

## Decision: Use Replace-Style PUT for Assignments

**Rationale**: `PUT /hotels/{id}/amenities` and `PUT /room-types/{id}/amenities` naturally represent replacing the full assignment set for that target. This also matches setup-screen save behavior.

**Alternatives considered**: Add/remove patch endpoints. Rejected for v1 because it increases API surface and client state complexity.

## Decision: Validate Amenity Level Compatibility in Backend

**Rationale**: Seed data and schema intent use `Hotel`, `RoomType`, and `Both`. The backend must reject incompatible assignments so clients cannot accidentally attach hotel-only amenities to room types or room-only amenities to hotels.

**Alternatives considered**: Let clients filter only compatible amenities. Rejected because frontend filtering is not an authoritative business rule.

## Decision: Soft Delete Amenities and Assignments

**Rationale**: Schema includes `IsDeleted`, `Status`, modified actor, and modified timestamp columns. Soft delete preserves historical and operational traceability.

**Alternatives considered**: Physical delete. Rejected because it risks breaking existing assignment history and conflicts with existing schema fields.
