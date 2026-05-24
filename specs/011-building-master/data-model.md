# Data Model: Building Master in Hotel Wizard

## Entity: Hotel

Represents the hotel being created or edited.

Relevant fields:

- `HotelId`: Stable hotel identifier after persistence.
- `HotelCode`: Human-friendly hotel code.
- `HotelName`: Display name shown in the Building Master grid.
- `Buildings`: Hotel-owned collection of building rows.

Relationships:

- One Hotel has many Buildings.

Validation:

- Existing hotel wizard validation remains unchanged.

## Entity: Building

Represents a building, wing, tower, or block within a hotel.

Fields:

- `Id`: Existing building identifier for edit scenarios; omitted or zero for new wizard rows.
- `HotelId`: Parent hotel identifier.
- `BuildingCode`: Required hotel-scoped code, normalized to uppercase.
- `BuildingName`: Required user-facing building or wing name.
- `Description`: Optional descriptive notes.
- `DisplayOrder`: Non-negative display sequence.
- `Status`: Required status, either Active or Inactive.
- `IsDeleted`: Soft-delete flag for removed rows.
- `CreatedOnUtc`, `CreatedBy`, `ModifiedOnUtc`, `ModifiedBy`, `DeletedOnUtc`, `DeletedBy`: Audit metadata where supported by the existing entity.

Relationships:

- Many Buildings belong to one Hotel.
- Buildings can be referenced by Floors and Rooms.

Validation:

- `BuildingCode` is required.
- `BuildingCode` length is at most 30 characters.
- `BuildingCode` contains uppercase letters, numbers, hyphen, and underscore.
- `BuildingCode` is unique among non-deleted buildings for the same hotel.
- `BuildingName` is required and at most 150 characters.
- `Description` is at most 500 characters.
- `DisplayOrder` is greater than or equal to 0.
- `Status` is Active or Inactive.

State transitions:

- New row -> Active or Inactive saved building.
- Existing row -> Updated saved building.
- Existing row -> Soft-deleted and Inactive when removed from the wizard payload.

## Derived UI Row

The Building Master grid row displays:

- Hotel Name
- Building Code
- Building Name
- Display Order
- Status
- Actions
