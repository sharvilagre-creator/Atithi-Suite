# Data Model: Property Floor Master

## Entity: Hotel

Represents the property context for buildings and floors.

Relevant fields:

- `HotelId`: Stable hotel identifier used in existing floor API routes.
- `HotelCode`: Human-friendly code displayed in form options.
- `HotelName`: Name displayed in filters and listing grid.

Relationships:

- One Hotel has many Buildings.
- One Hotel has many Floors through hotel-scoped floor records.

## Entity: Building

Represents a hotel building or wing used to organize floors.

Relevant fields:

- `Id`: Existing building identifier used as `BuildingId` on floors.
- `HotelId`: Parent hotel identifier.
- `BuildingCode`: Human-friendly building code.
- `BuildingName`: Name displayed in Floor Master selectors and grid.
- `Status`: Active or Inactive.

Relationships:

- Many Buildings belong to one Hotel.
- One Building has many Floors.

Validation:

- A selected Building must belong to the selected Hotel.
- Active buildings are preferred as the default selection for new floor rows.

## Entity: Floor

Represents a hotel-specific floor linked to a building.

Fields:

- `Id`: Existing floor identifier.
- `HotelId`: Parent hotel identifier.
- `BuildingId`: Required building or wing identifier.
- `BuildingName`: Derived display value returned by floor list API.
- `FloorCode`: Required hotel-scoped code, normalized to uppercase.
- `FloorName`: Required user-facing floor name.
- `FloorNumber`: Optional numeric floor value.
- `Description`: Optional notes.
- `DisplayOrder`: Non-negative display sequence.
- `Status`: Active or Inactive.
- `IsDeleted`: Soft-delete flag used by existing backend behavior.

Relationships:

- Many Floors belong to one Hotel.
- Many Floors belong to one Building.
- Rooms can reference a Floor.

Validation:

- `HotelId` is required by the route/request context.
- `BuildingId` is required and must belong to `HotelId`.
- `FloorCode` is required and unique among non-deleted floors for the hotel.
- `FloorName` is required.
- `Status` is Active or Inactive.

State transitions:

- New form row -> Active or Inactive saved floor.
- Existing row -> Updated saved floor.
- Existing row -> Soft-deleted and Inactive when deleted.

## Derived UI Row

The Property Floor Master listing displays:

- Hotel Name
- Building Name
- Floor Code
- Floor Name
- Floor Number
- Display Order
- Status
- Actions
