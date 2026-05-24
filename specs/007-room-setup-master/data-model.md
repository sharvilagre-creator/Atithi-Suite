# Data Model: Room Setup Master

## BedType

Represents a reusable bed setup option.

Fields:

- `id`: numeric identifier.
- `bedTypeCode`: required, trimmed, normalized code, unique among active/non-deleted bed types.
- `bedTypeName`: required display name.
- `description`: optional.
- `displayOrder`: required, defaults to `0`.
- `status`: `Active` or `Inactive`.
- `isDeleted`: soft-delete flag.
- `createdBy`, `createdOnUtc`, `modifiedBy`, `modifiedOnUtc`, `deletedBy`, `deletedOnUtc`, `rowVersion`: audit/concurrency fields.

Relationships:

- Referenced by `Room.bedTypeId`.

Validation:

- Code and name are required.
- Inactive or deleted bed types are not selectable for new rooms.

## RoomViewType

Represents a reusable room view classification.

Fields:

- `id`: numeric identifier.
- `viewTypeCode`: required, trimmed, normalized code, unique among active/non-deleted view types.
- `viewTypeName`: required display name.
- `description`: optional.
- `displayOrder`: required, defaults to `0`.
- `status`: `Active` or `Inactive`.
- `isDeleted`: soft-delete flag.
- Audit/concurrency fields.

Relationships:

- Referenced by `Room.roomViewTypeId`.

Validation:

- Code and name are required.
- Inactive or deleted view types are not selectable for new rooms.

## Building

Represents a hotel-specific physical building.

Fields:

- `id`: numeric identifier.
- `hotelId`: required hotel owner.
- `buildingCode`: required, unique within active/non-deleted records for the same hotel.
- `buildingName`: required.
- `description`: optional.
- `displayOrder`: required.
- `status`: `Active` or `Inactive`.
- `isDeleted`: soft-delete flag.
- Audit/concurrency fields.

Relationships:

- Belongs to `Hotel`.
- Has many `Floor`.
- Referenced by `Room.buildingId`.

Validation:

- Building must belong to the selected hotel.
- Inactive or deleted buildings are not selectable for new rooms.

## Floor

Represents a hotel-specific floor inside a building.

Fields:

- `id`: numeric identifier.
- `hotelId`: required hotel owner.
- `buildingId`: required building.
- `floorCode`: required, unique within active/non-deleted records for the same hotel and building.
- `floorName`: required.
- `floorNumber`: optional numeric sequence.
- `description`: optional.
- `displayOrder`: required.
- `status`: `Active` or `Inactive`.
- `isDeleted`: soft-delete flag.
- Audit/concurrency fields.

Relationships:

- Belongs to `Hotel`.
- Belongs to `Building`.
- Has many `Room`.

Validation:

- Floor must belong to the selected hotel.
- Floor building must belong to the selected hotel.
- Inactive or deleted floors are not selectable for new rooms.

## RoomType

Represents a hotel-specific room category that controls pricing and online availability.

Fields:

- `roomTypeId`: GUID identifier.
- `hotelId`: required hotel owner.
- `roomTypeCode`: required, unique within active/non-deleted records for the same hotel.
- `roomTypeName` / `name`: required display name.
- `description`: optional.
- `baseOccupancy`: required, minimum `1`.
- `maxOccupancy`: required, greater than or equal to base occupancy.
- `maxAdults`: required.
- `maxChildren`: required.
- `baseRate` / `basePrice`: required for pricing setup.
- `displayOrder`: required.
- `status`: `Active` or `Inactive`.
- `isActive`: operational active flag.
- `isDeleted`: soft-delete flag.
- Audit/concurrency fields.

Relationships:

- Belongs to `Hotel`.
- Has many `Room`.
- Has many `RoomTypeAmenity`.

Validation:

- Room type must belong to the selected hotel.
- Inactive or deleted room types are not selectable for new active rooms.
- Room type changes on a room are blocked when the room has future assignments.

## Room

Represents a physical room.

Fields:

- `roomId`: GUID identifier.
- `hotelId`: required.
- `buildingId`: optional only when floor/hotel validation remains unambiguous.
- `floorId`: required.
- `roomTypeId`: required.
- `roomNumber`: required, trimmed, unique within active/non-deleted rooms for the same hotel.
- `roomName`: optional.
- `roomDisplayName`: optional derived display name.
- `roomDescription`: optional.
- `bedTypeId`: optional.
- `roomViewTypeId`: optional.
- `phoneExtension`: optional.
- `keyCardNumber`, `doorLockReference`: optional operational fields.
- `smokingAllowed`: boolean, default `false`.
- `extraBedAllowed`: boolean, default `false`.
- `maxExtraBeds`: numeric, default `0`.
- `occupancyStatus`: required; default `Vacant`.
- `housekeepingStatus`: required; default `Clean`.
- `maintenanceStatus`: required; default `None`.
- `operationalStatus`: required; default `Active`.
- `isAvailableForBooking`: required; default `true`.
- `isActive`: boolean derived from operational usage.
- `isFeatured`, `displayOrder`, `remarks`: optional/support fields.
- `isDeleted`: soft-delete flag.
- Audit/concurrency fields.

Relationships:

- Belongs to `Hotel`.
- Belongs to `Building`.
- Belongs to `Floor`.
- Belongs to `RoomType`.
- Optionally references `BedType` and `RoomViewType`.
- Has many `RoomAvailability` rows.
- Has many `BookingRoom` history rows.
- Has many `RoomAmenity` rows.
- Has many `RoomStatusHistory` rows.
- Has many `RoomMediaAsset` rows.

Validation:

- Hotel, floor, room type, room number, occupancy status, housekeeping status, maintenance status, operational status, and booking availability are required.
- Room type, floor, and building must belong to the selected hotel.
- Room number must be unique within the same hotel.
- Soft delete is required; hard delete is blocked when booking history exists.
- Room type cannot change when future assignments exist.

Assignment eligibility:

- `Active + Vacant + Clean + None` can be assigned.
- `Active + Vacant + Dirty` cannot be assigned unless a manager override is recorded.
- `Occupied`, `OutOfService`, `OutOfOrder`, or `Inactive` cannot be assigned.

## RoomAvailability

Represents date-wise inventory for an individual physical room.

Fields:

- `roomId`: room identifier.
- `date`: inventory date.
- `isBooked`: current booked/blocked flag in existing schema.
- `priceOverride`: optional override.
- Planned support may distinguish booking blocks from operational blocks if needed by reports.

Relationships:

- Belongs to `Room`.

Validation and behavior:

- New active rooms generate future availability rows.
- Deactivated rooms reduce future sellable inventory if no future assignment exists.
- Out-of-order date ranges increase blocked count or mark room dates unavailable.
- Inventory mutations happen in the same transaction as the room state change.

## RoomAssignment

Represents the link between a booking and an assigned room number.

Fields:

- `bookingRoomId`: GUID identifier.
- `bookingId`: required booking.
- `roomId`: required physical room.
- `pricePerNight`: assigned nightly price.

Relationships:

- Belongs to `Booking`.
- Belongs to `Room`.

Validation:

- Assignment must check current room eligibility.
- Future assignments block room type changes and may block deactivation.

## RoomStatusHistory

Represents status changes for operational, housekeeping, maintenance, occupancy, and availability fields.

Fields:

- `id`: GUID identifier.
- `roomId`: required.
- `previousOccupancyStatus`, `newOccupancyStatus`.
- `previousHousekeepingStatus`, `newHousekeepingStatus`.
- `previousMaintenanceStatus`, `newMaintenanceStatus`.
- `previousOperationalStatus`, `newOperationalStatus`.
- `previousIsAvailableForBooking`, `newIsAvailableForBooking`.
- `effectiveFrom`, `effectiveTo`: optional date range for out-of-order/service status.
- `reason`: optional.
- `overrideAllowed`: boolean for manager dirty-room override cases.
- `createdBy`, `createdOnUtc`, `correlationId`: audit fields.

Relationships:

- Belongs to `Room`.

Validation:

- Status changes that affect assignment or inventory must be recorded.
- Dirty-room override requires manager authorization and history/audit record.

## RoomMediaAsset

Represents a photo or media asset for a room.

Fields:

- `id`: GUID identifier.
- `roomId`: required.
- `hotelId`: required for property-scope filtering.
- `assetType`: `Photo`.
- `fileName`, `fileUrl`, `fileStoragePath`, `contentType`, `fileSizeInBytes`.
- `altText`: optional.
- `displayOrder`: required.
- `isPrimary`: boolean.
- `status`: `Active` or `Inactive`.
- `isDeleted`: soft-delete flag.
- Audit fields.

Relationships:

- Belongs to `Room`.
- Belongs to `Hotel`.

Validation:

- Only supported image types and configured file sizes are accepted.
- Only one active primary photo is allowed per room.
- Upload failure must not modify existing room setup data.

## RoomAmenityMapping

Represents room-specific amenity exceptions.

Fields:

- Existing `RoomAmenities` fields: `id`, `roomId`, `amenityId`, `isAvailable`, `isFree`, `chargeAmount`, `description`, `status`, audit and soft-delete fields.

Relationships:

- Belongs to `Room`.
- Belongs to `Amenity`.

Validation:

- Amenity must be compatible with room-level assignment.
- Paid rows require a charge amount or amenity default charge.
- Room-level mapping does not change room type defaults.

## RoomImportBatch

Represents a generated or uploaded import operation.

Fields:

- `id`: GUID identifier.
- `hotelId`: required.
- `sourceType`: `BulkCreate` or `ExcelImport`.
- `fileName`: optional for uploads.
- `status`: `Draft`, `Validated`, `Imported`, `Failed`, or `Cancelled`.
- `totalRows`, `validRows`, `failedRows`.
- `createdBy`, `createdOnUtc`, `completedOnUtc`.

Relationships:

- Belongs to `Hotel`.
- Has many `RoomImportRow`.

## RoomImportRow

Represents one generated or imported room row and its validation result.

Fields:

- `id`: GUID identifier.
- `batchId`: required.
- `rowNumber`: required.
- Room fields from the import template.
- `validationStatus`: `Valid`, `Warning`, or `Error`.
- `message`: row-level validation details.
- `createdRoomId`: set after successful import.

Validation:

- Required room fields are validated with the same backend rules as individual room save.
- Duplicate room numbers within the file or hotel are marked before import.

## State Transitions

Room operational status:

```text
Active -> Inactive
Active -> OutOfOrder
Active -> OutOfService
OutOfOrder -> Active
OutOfService -> Active
Inactive -> Active
```

Room occupancy status:

```text
Vacant -> Occupied
Occupied -> Vacant
Reserved -> Occupied
```

Housekeeping status:

```text
Clean -> Dirty
Dirty -> Cleaning
Cleaning -> Clean
Clean -> Inspected
```

Maintenance status:

```text
None -> MaintenanceRequired
MaintenanceRequired -> InProgress
InProgress -> None
None -> OutOfService
OutOfService -> None
```

Status transitions must record history when they affect room availability, assignment eligibility, or inventory.
