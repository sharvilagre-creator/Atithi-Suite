# Feature Specification: Amenity Management Endpoints

**Feature Branch**: `005-amenity-endpoints`  
**Created**: 2026-05-02  
**Status**: Draft  
**Input**: User description: "Amenity Master, Hotel Amenities, and Room Type Amenities endpoints using a new API controller, using 09_AtithiSuite Schema.sql for schema understanding."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Maintain Amenity Master Data (Priority: P1)

An administrator manages amenity categories and amenities so hotel and room setup screens can present consistent selectable amenity lists.

**Why this priority**: Hotel and room amenity assignment depends on a clean master list.

**Independent Test**: Create a category, create an amenity under that category, list amenities, update the amenity, and soft-delete it.

**Acceptance Criteria**:

1. **Given** an administrator submits a valid amenity category, **When** the category is created, **Then** it appears in category list responses.
2. **Given** an administrator submits a valid amenity, **When** the amenity is created, **Then** it appears in amenity list responses with category, level, charge, display order, and status details.
3. **Given** an existing amenity, **When** it is updated or deleted, **Then** later list responses reflect the latest active state.

---

### User Story 2 - Configure Hotel Amenities (Priority: P2)

A hotel owner or manager assigns active hotel-level amenities to a hotel so public and operational screens can show what the property offers.

**Why this priority**: Property amenity availability is part of hotel configuration and search/detail presentation.

**Independent Test**: Replace a hotel's amenity list and confirm only hotel-compatible amenities remain assigned.

**Acceptance Criteria**:

1. **Given** a hotel exists and active hotel-compatible amenities exist, **When** assignments are saved, **Then** the hotel amenity list returns those assignments in display order.
2. **Given** a room-type-only amenity is submitted for a hotel, **When** the assignment is saved, **Then** the system rejects the request with a clear validation error.

---

### User Story 3 - Configure Room Type Amenities (Priority: P3)

A hotel owner or manager assigns active room-type amenities to each room type so guests and staff can see facilities attached to that room category.

**Why this priority**: Room-type amenities complete the room catalog, but depend on the amenity master and room types already existing.

**Independent Test**: Replace a room type's amenity list and confirm only room-type-compatible amenities remain assigned.

**Acceptance Criteria**:

1. **Given** a room type exists and active room-compatible amenities exist, **When** assignments are saved, **Then** the room-type amenity list returns those assignments in display order.
2. **Given** a hotel-only amenity is submitted for a room type, **When** the assignment is saved, **Then** the system rejects the request with a clear validation error.

### Edge Cases

- Duplicate amenity codes or category codes are rejected.
- Assignment requests containing duplicate amenity IDs are rejected.
- Assignment requests containing deleted, inactive, or missing amenities are rejected.
- Deleting an amenity soft-deletes related hotel, room type, and room assignment rows.
- Empty assignment payloads replace the target's amenity list with no active assignments.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide an endpoint to list non-deleted amenity categories ordered by display order and category name.
- **FR-002**: System MUST provide an endpoint to create amenity categories with unique category codes.
- **FR-003**: System MUST provide endpoints to list, create, update, and delete amenities.
- **FR-004**: System MUST support filtering amenity list results by category and amenity level.
- **FR-005**: System MUST enforce unique amenity codes for active and historical amenity records.
- **FR-006**: System MUST soft-delete amenities instead of physically deleting records.
- **FR-007**: System MUST provide endpoints to list and replace hotel amenity assignments.
- **FR-008**: System MUST provide endpoints to list and replace room-type amenity assignments.
- **FR-009**: System MUST reject hotel assignment of amenities whose level is not `Hotel` or `Both`.
- **FR-010**: System MUST reject room-type assignment of amenities whose level is not `RoomType` or `Both`.
- **FR-011**: System MUST preserve assignment metadata including availability, free/chargeable state, charge amount, description, display order, and status.
- **FR-012**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-013**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: No schema change is required because `09_AtithiSuite Schema.sql` already contains `AmenityCategories`, `Amenities`, `HotelAmenities`, and `RoomTypeAmenities`.
- **OR-002**: Amenity assignment changes are configuration changes; future production hardening SHOULD add audit entries with actor, target, timestamp, and before/after values.
- **OR-003**: Rollback is disabling/removing the new API controller and leaving existing persisted amenity data intact.

### Key Entities *(include if feature involves data)*

- **AmenityCategory**: Groups amenities by category code, category name, description, display order, status, and soft-delete state.
- **Amenity**: Master amenity record with code, name, category, level, icon, description, charge defaults, display order, status, and soft-delete state.
- **HotelAmenity**: Assignment of an amenity to a hotel with availability, charge, description, display order, status, and soft-delete state.
- **RoomTypeAmenity**: Assignment of an amenity to a room type with availability, charge, description, display order, status, and soft-delete state.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Administrators can create and update amenity master records in under 2 minutes per record.
- **SC-002**: Hotel and room-type amenity assignments can be replaced with a single save action.
- **SC-003**: 100% of invalid amenity-level assignments are rejected before data is persisted.
- **SC-004**: Existing schema is reused with no new database migration required.

## Assumptions

- Existing authentication and role policies will be tightened in a later security pass; initial endpoints follow current API conventions.
- Assignment PUT operations are replace-style updates for the target hotel or room type.
- Amenity levels are limited to `Hotel`, `RoomType`, and `Both`, matching seed data and schema intent.
- Existing Swagger/OpenAPI generation from ASP.NET controllers will expose the new endpoints.
