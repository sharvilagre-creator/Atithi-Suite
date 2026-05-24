# Data Model: Amenity Management Endpoints

## AmenityCategory

Represents a grouping for master amenities.

| Field | Rule |
|-------|------|
| `Id` | Integer identity primary key |
| `CategoryCode` | Required, unique, normalized uppercase |
| `CategoryName` | Required display name |
| `Description` | Optional |
| `DisplayOrder` | Non-negative integer |
| `Status` | `Active` or `Inactive` |
| `IsDeleted` | Soft-delete marker |

Relationships:

- One category can contain many amenities.

## Amenity

Represents a reusable amenity master record.

| Field | Rule |
|-------|------|
| `AmenityId` | API-facing identifier mapped to table `Amenities.Id` |
| `AmenityCode` | Required, unique, normalized uppercase |
| `Name` | Required display name mapped to table `Amenities.AmenityName` |
| `AmenityCategoryId` | Optional active category reference |
| `AmenityLevel` | `Hotel`, `RoomType`, or `Both` |
| `Icon` | Optional icon class/name |
| `Description` | Optional |
| `IsChargeable` | Whether a default charge can apply |
| `DefaultChargeAmount` | Optional non-negative charge amount; cleared when not chargeable |
| `DisplayOrder` | Non-negative integer |
| `Status` | `Active` or `Inactive` |
| `IsDeleted` | Soft-delete marker |

Relationships:

- One amenity can be assigned to many hotels.
- One amenity can be assigned to many room types.
- One amenity can be assigned to many rooms.

## HotelAmenity

Represents an amenity assignment for a hotel.

| Field | Rule |
|-------|------|
| `Id` | Unique assignment identifier |
| `HotelId` | Required existing hotel reference |
| `AmenityId` | Required active amenity reference with level `Hotel` or `Both` |
| `IsAvailable` | Defaults to true |
| `IsFree` | Defaults to true |
| `ChargeAmount` | Optional non-negative amount; omitted for free amenities |
| `Description` | Optional assignment-specific note |
| `DisplayOrder` | Non-negative integer |
| `Status` | `Active` or `Inactive` |
| `IsDeleted` | Soft-delete marker |

State:

- Replacement PUT soft-deletes previous active rows and inserts the submitted active assignment set.

## RoomTypeAmenity

Represents an amenity assignment for a room type.

| Field | Rule |
|-------|------|
| `Id` | Unique assignment identifier |
| `RoomTypeId` | Required existing room type reference |
| `AmenityId` | Required active amenity reference with level `RoomType` or `Both` |
| `IsAvailable` | Defaults to true |
| `IsFree` | Defaults to true |
| `ChargeAmount` | Optional non-negative amount; omitted for free amenities |
| `Description` | Optional assignment-specific note |
| `DisplayOrder` | Non-negative integer |
| `Status` | `Active` or `Inactive` |
| `IsDeleted` | Soft-delete marker |

State:

- Replacement PUT soft-deletes previous active rows and inserts the submitted active assignment set.
