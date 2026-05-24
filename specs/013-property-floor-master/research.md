# Research: Property Floor Master

## Decision: Place Floor Master Under Property Management

**Rationale**: The requested menu location is Property Setup -> Floors, and Buildings / Wings Master already lives in the Property Management route tree. Placing the new floor screen beside Buildings / Wings gives users a consistent hotel-structure workflow.

**Alternatives considered**:

- Keep Floor Master only under Room Setup: rejected because the user explicitly requested Property Setup placement.
- Move the existing Room Setup shell tab: rejected for this slice because older deep links can remain compatible until a later cleanup.

## Decision: Reuse Existing Room Setup Floor APIs

**Rationale**: The backend already exposes hotel-scoped building and floor endpoints with validation for required fields, hotel/building ownership, duplicate floor code, status normalization, and soft delete. Reusing these endpoints keeps backend business rules authoritative and avoids duplicate API surfaces.

**Alternatives considered**:

- Add Property Management-specific floor endpoints: rejected because this would duplicate existing API behavior without a new business rule.
- Persist floors through the hotel aggregate update API: rejected because floors are already a separate hotel/building-scoped setup resource and may be maintained independently.

## Decision: Use HotelPropertyService for Hotel Context

**Rationale**: Buildings / Wings Master already uses the property hotel list as the top-level selector. Floor Master needs the same hotel name/code context for the grid and filters.

**Alternatives considered**:

- Ask users to type a Hotel ID: rejected because the partial Room Setup floor form does this and it is not consistent with Property Setup UI.

## Decision: Match Buildings / Wings Modal, Grid, Toast, and Filter Patterns

**Rationale**: Consistency with Buildings / Wings Master is explicitly requested. Reusing the same table, modal, empty-state, toolbar, and toast conventions reduces training cost and keeps the Property Setup area coherent.

**Alternatives considered**:

- Build a separate tabbed Room Setup style screen: rejected because this feature belongs under Property Setup and should align with Buildings / Wings Master.

## Decision: No Database Migration

**Rationale**: `dbo.Floors` already includes HotelId, BuildingId, FloorCode, FloorName, FloorNumber, Description, DisplayOrder, Status, IsDeleted, and row version fields needed for the requested form and list.

**Alternatives considered**:

- Add new columns or table: rejected because all requested fields already exist.
