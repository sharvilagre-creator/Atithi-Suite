# Contract: Room Setup Master

## Navigation and Angular Routes

Add Room Setup under Property Setup for authorized Admin, Owner, and Manager users when backend authorization allows property setup access.

Admin routes:

```text
/admin/property/rooms
/admin/property/rooms/add
/admin/property/rooms/:id/edit
/admin/property/rooms/:id/view
/admin/property/rooms/:id/photos
/admin/property/rooms/:id/amenities
/admin/property/rooms/:id/status-history
```

Owner routes may reuse the same feature under owner scope:

```text
/owner/property/rooms
/owner/property/rooms/add
/owner/property/rooms/:id/edit
/owner/property/rooms/:id/view
/owner/property/rooms/:id/photos
/owner/property/rooms/:id/amenities
/owner/property/rooms/:id/status-history
```

Property Setup menu entries:

```text
Admin: /admin/property/rooms
Owner: /owner/property/rooms
```

Room Setup tab order:

1. Bed Type Master
2. Room View Type Master
3. Floor Master
4. Room Type Master
5. Room Master
6. Bulk Room Creation
7. Room Status Update
8. Room Photo Upload

Angular components:

```text
room-list.component
room-form.component
room-view.component
room-status-dialog.component
room-photo-upload.component
room-amenity-mapping.component
room-filter.component
```

Angular services:

```text
room-api.service
room-status.service
room-media.service
room-amenity.service
```

The Room Setup shell should reuse the Amenities Master interaction pattern: shell title, tab navigation, list filters, pager, empty state, toast feedback, and unsaved changes guard.

## Common List Query Params

| Query param | Required | Rule |
|-------------|----------|------|
| `page` | No | One-based page number; default `1` |
| `size` | No | Page size; default `8`; backend may cap large values |
| `sort` | No | `field:asc` or `field:desc` |
| `search` | No | Trimmed free-text search |
| `status` | No | Active/inactive or status-specific filter where applicable |

Paged response:

```json
{
  "items": [],
  "totalCount": 0,
  "page": 1,
  "size": 8,
  "pageSize": 8
}
```

Error response:

```json
{
  "message": "Room number '101' already exists for this hotel.",
  "errors": {
    "roomNumber": ["Room number must be unique within the selected hotel."]
  }
}
```

## API Authorization

- Admin may manage all setup data.
- Owner may manage setup data for owned hotels only.
- Manager may manage assigned hotels when policy allows.
- Dirty-room assignment override requires Manager or Admin permission and must be recorded.
- Angular guards and menu visibility are not security boundaries; backend authorization is authoritative.

## Master Endpoints

Bed types:

```text
GET    /api/v1/bed-types?page={page}&size={size}&sort={sort}&search={search}&status={status}
GET    /api/v1/bed-types/{id}
POST   /api/v1/bed-types
PUT    /api/v1/bed-types/{id}
DELETE /api/v1/bed-types/{id}
```

Room view types:

```text
GET    /api/v1/room-view-types?page={page}&size={size}&sort={sort}&search={search}&status={status}
GET    /api/v1/room-view-types/{id}
POST   /api/v1/room-view-types
PUT    /api/v1/room-view-types/{id}
DELETE /api/v1/room-view-types/{id}
```

Buildings and floors:

```text
GET    /api/v1/hotels/{hotelId}/buildings?status={status}&search={search}
GET    /api/v1/hotels/{hotelId}/floors?page={page}&size={size}&sort={sort}&search={search}&buildingId={buildingId}&status={status}
GET    /api/v1/floors/{id}
POST   /api/v1/floors
PUT    /api/v1/floors/{id}
DELETE /api/v1/floors/{id}
```

Room types:

```text
GET    /api/v1/hotels/{hotelId}/room-types?page={page}&size={size}&sort={sort}&search={search}&status={status}
GET    /api/v1/room-types/{roomTypeId}
POST   /api/v1/room-types
PUT    /api/v1/room-types/{roomTypeId}
DELETE /api/v1/room-types/{roomTypeId}
```

Delete operations are soft deletes or status changes. Hard delete is not exposed for setup records with history.

## Room Master Endpoints

Requested primary room endpoints:

```text
GET    /api/v1/hotels/{hotelId}/rooms
GET    /api/v1/rooms/{roomId}
POST   /api/v1/rooms
PUT    /api/v1/rooms/{roomId}
DELETE /api/v1/rooms/{roomId}
```

Room list query params:

| Query param | Rule |
|-------------|------|
| `buildingId` | Optional building filter |
| `floorId` | Optional floor filter |
| `roomTypeId` | Optional room type filter |
| `occupancyStatus` | Optional occupancy status filter |
| `housekeepingStatus` | Optional housekeeping status filter |
| `maintenanceStatus` | Optional maintenance status filter |
| `operationalStatus` | Optional operational status filter |
| `isAvailableForBooking` | Optional boolean filter |
| `search` | Searches room number and room name |

Room list row:

```json
{
  "roomId": "00000000-0000-0000-0000-000000000000",
  "roomNumber": "101",
  "roomName": "Deluxe 101",
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "hotelName": "Atithi Hotel",
  "buildingId": 1,
  "buildingName": "Main Building",
  "floorId": 1,
  "floorName": "First Floor",
  "roomTypeId": "00000000-0000-0000-0000-000000000000",
  "roomTypeName": "Deluxe",
  "bedTypeId": 1,
  "bedTypeName": "King",
  "roomViewTypeId": 1,
  "roomViewTypeName": "City View",
  "occupancyStatus": "Vacant",
  "housekeepingStatus": "Clean",
  "maintenanceStatus": "None",
  "operationalStatus": "Active",
  "isAvailableForBooking": true
}
```

Create/update room request:

```json
{
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "buildingId": 1,
  "floorId": 1,
  "roomTypeId": "00000000-0000-0000-0000-000000000000",
  "roomNumber": "101",
  "roomName": "Deluxe 101",
  "bedTypeId": 1,
  "roomViewTypeId": 1,
  "phoneExtension": "2101",
  "smokingAllowed": false,
  "extraBedAllowed": true,
  "occupancyStatus": "Vacant",
  "housekeepingStatus": "Clean",
  "maintenanceStatus": "None",
  "operationalStatus": "Active",
  "isAvailableForBooking": true,
  "remarks": "Near elevator"
}
```

Room defaults:

```text
occupancyStatus = Vacant
housekeepingStatus = Clean
maintenanceStatus = None
operationalStatus = Active
isAvailableForBooking = true
```

Validation:

- `roomNumber`, `hotelId`, `floorId`, `roomTypeId`, `occupancyStatus`, `housekeepingStatus`, `maintenanceStatus`, `operationalStatus`, and `isAvailableForBooking` are required.
- `roomNumber` must be unique within the same hotel for active/non-deleted rooms.
- `roomTypeId`, `floorId`, and `buildingId` must belong to `hotelId`.
- `roomTypeId` cannot change when the room has future assignments.
- DELETE performs soft delete/deactivation and returns conflict when booking history prevents removal.

## Room Status Endpoints

```text
POST /api/v1/rooms/{roomId}/status
GET  /api/v1/rooms/{roomId}/status-history?page={page}&size={size}
POST /api/v1/rooms/{roomId}/assignment-eligibility
```

Status update request:

```json
{
  "occupancyStatus": "Vacant",
  "housekeepingStatus": "Dirty",
  "maintenanceStatus": "None",
  "operationalStatus": "Active",
  "isAvailableForBooking": true,
  "effectiveFrom": "2026-05-05",
  "effectiveTo": "2026-05-07",
  "reason": "Deep cleaning",
  "allowDirtyOverride": false
}
```

Assignment eligibility response:

```json
{
  "canAssign": false,
  "reason": "Dirty rooms require manager override.",
  "requiresManagerOverride": true
}
```

Assignment rules:

| Condition | Can assign |
|-----------|------------|
| Active + Vacant + Clean + No Maintenance | Yes |
| Active + Vacant + Dirty | No, unless override |
| Active + Occupied | No |
| Active + OutOfService | No |
| Active + OutOfOrder | No |
| Inactive | No |

## Bulk Room Creation

Preview:

```text
POST /api/v1/rooms/bulk-preview
```

Save:

```text
POST /api/v1/rooms/bulk-create
```

Request:

```json
{
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "buildingId": 1,
  "floorId": 1,
  "roomTypeId": "00000000-0000-0000-0000-000000000000",
  "roomNumberPrefix": "A",
  "startNumber": 101,
  "endNumber": 120,
  "bedTypeId": 1,
  "roomViewTypeId": 1,
  "defaultStatus": "Active"
}
```

Preview/save response:

```json
{
  "batchId": "00000000-0000-0000-0000-000000000000",
  "successCount": 19,
  "failedCount": 1,
  "rows": [
    {
      "rowNumber": 1,
      "roomNumber": "A101",
      "status": "Valid",
      "message": null,
      "roomId": null
    }
  ]
}
```

Rules:

- Preview is required before save.
- Duplicate generated room numbers are marked invalid or skipped according to save mode.
- Accepted rows are created in a transaction.
- Result includes success and failed rows.

## Room Import

```text
GET  /api/v1/rooms/import-template
POST /api/v1/rooms/import/validate
POST /api/v1/rooms/import/{batchId}/commit
```

Template columns:

```text
HotelCode, BuildingCode, FloorCode, RoomTypeCode, RoomNumber, RoomName,
BedTypeCode, RoomViewTypeCode, PhoneExtension, SmokingAllowed,
ExtraBedAllowed, OccupancyStatus, HousekeepingStatus, MaintenanceStatus,
OperationalStatus, IsAvailableForBooking, Remarks
```

The backend validates imports with the same rules used by individual and bulk room creation.

## Room Photos

```text
GET    /api/v1/rooms/{roomId}/photos
POST   /api/v1/rooms/{roomId}/photos
PUT    /api/v1/rooms/{roomId}/photos/{photoId}
DELETE /api/v1/rooms/{roomId}/photos/{photoId}
POST   /api/v1/rooms/{roomId}/photos/{photoId}/primary
```

Upload uses multipart form data:

| Field | Rule |
|-------|------|
| `file` | Required image file |
| `altText` | Optional |
| `displayOrder` | Optional; defaults after current max |
| `status` | Optional; defaults `Active` |

Only one active primary photo is allowed per room.

## Room Amenities

Use the existing amenity contract shape where possible:

```text
GET /api/v1/rooms/{roomId}/amenities?page={page}&size={size}&sort={sort}&search={search}
PUT /api/v1/rooms/{roomId}/amenities
```

Room-level assignments must not change room type amenity defaults.

## Reports

```text
GET /api/v1/room-reports/room-list
GET /api/v1/room-reports/status
GET /api/v1/room-reports/floor-wise
GET /api/v1/room-reports/room-type-wise
GET /api/v1/room-reports/housekeeping-status
GET /api/v1/room-reports/out-of-order
GET /api/v1/room-reports/out-of-service
GET /api/v1/room-reports/maintenance-history
GET /api/v1/room-reports/assignment-history
```

Common report filters:

```text
hotelId, buildingId, floorId, roomTypeId, fromDate, toDate,
occupancyStatus, housekeepingStatus, maintenanceStatus, operationalStatus,
page, size, sort, search
```

## OpenAPI Requirements

Swagger/OpenAPI must include:

- Request and response schemas for all endpoints.
- `400`, `401`, `403`, `404`, `409`, and `422` error responses where applicable.
- Bearer authentication requirement.
- Notes that mobile clients may consume the same contracts.
- Multipart schema for photo upload.

## Contract Examples

Master-data list example:

```text
GET /api/v1/bed-types?page=1&size=8&sort=displayOrder:asc&search=king&status=Active
```

Expected master-data response shape:

```json
{
  "items": [
    {
      "id": 1,
      "code": "KING",
      "name": "King Bed",
      "description": "King size bed",
      "displayOrder": 1,
      "status": "Active"
    }
  ],
  "totalCount": 1,
  "page": 1,
  "size": 8,
  "pageSize": 8
}
```

Duplicate validation example:

```json
{
  "message": "Room number '101' already exists for this hotel.",
  "errors": {
    "roomNumber": ["Room number must be unique within the selected hotel."]
  }
}
```
