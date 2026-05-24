# Contract: Amenity Management API

Swagger UI:

- `http://localhost:5011/swagger`
- `https://localhost:7274/swagger`

Base path: `/api/v1`

## Paged List Query

List endpoints remain backward compatible. Calls without `page`, `size`, `sort`, or `search` return the original array shape. Calls with any list query parameter return a paged response.

Common query parameters:

- `page`: one-based page number; default `1`
- `size` or `pageSize`: page size; default `8`
- `sort`: `field:asc` or `field:desc`
- `search`: trimmed free-text search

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

## Amenity Categories

### `GET /amenity-categories`

Returns non-deleted amenity categories ordered by display order and category name.

Optional list query parameters:

- `page`
- `size` or `pageSize`
- `sort`: `categoryCode`, `categoryName`, `displayOrder`, or `status`
- `search`: category code, category name, or description

Success: `200 OK`

```json
[
  {
    "id": 1,
    "categoryCode": "INTERNET",
    "categoryName": "Internet",
    "description": "Connectivity amenities",
    "displayOrder": 2,
    "status": "Active"
  }
]
```

### `POST /amenity-categories`

Creates a category.

Request:

```json
{
  "categoryCode": "PARKING",
  "categoryName": "Parking",
  "description": "Parking and vehicle services",
  "displayOrder": 7,
  "status": "Active"
}
```

Responses:

- `201 Created`
- `400 Bad Request` for missing/invalid fields
- `409 Conflict` for duplicate category code

### `PUT /amenity-categories/{id}`

Updates a category by integer ID.

Request:

```json
{
  "categoryCode": "PARKING",
  "categoryName": "Parking",
  "description": "Parking and vehicle services",
  "displayOrder": 8,
  "status": "Active"
}
```

Responses:

- `204 No Content`
- `400 Bad Request` for missing/invalid fields
- `404 Not Found`
- `409 Conflict` for duplicate category code

## Amenities

### `GET /amenities`

Optional query parameters:

- `categoryId`
- `level`: `Hotel`, `RoomType`, or `Both`
- `status`: `Active` or `Inactive`
- `page`
- `size` or `pageSize`
- `sort`: `amenityCode`, `name`, `category`, `level`, `displayOrder`, or `status`
- `search`: amenity code, name, category name, icon, or description

Success: `200 OK`

```json
[
  {
    "amenityId": 1,
    "amenityCode": "WIFI",
    "name": "Free Wi-Fi",
    "amenityCategoryId": 2,
    "amenityCategoryName": "Internet",
    "amenityLevel": "Both",
    "icon": "fa-wifi",
    "description": "Complimentary wireless internet access",
    "isChargeable": false,
    "defaultChargeAmount": null,
    "displayOrder": 1,
    "status": "Active"
  }
]
```

### `POST /amenities`

Creates an amenity.

Request:

```json
{
  "amenityCode": "GYM",
  "name": "Gym",
  "amenityCategoryId": 4,
  "amenityLevel": "Hotel",
  "icon": "fa-dumbbell",
  "description": "Fitness center access",
  "isChargeable": false,
  "defaultChargeAmount": null,
  "displayOrder": 4,
  "status": "Active"
}
```

Responses:

- `201 Created`
- `400 Bad Request` for invalid fields or inactive category
- `409 Conflict` for duplicate amenity code

### `PUT /amenities/{id}`

Updates an amenity by integer ID.

Request:

```json
{
  "name": "Premium Wi-Fi",
  "description": "High-speed wireless internet",
  "isChargeable": true,
  "defaultChargeAmount": 199,
  "status": "Active"
}
```

Responses:

- `204 No Content`
- `400 Bad Request`
- `404 Not Found`

### `DELETE /amenities/{id}`

Soft-deletes an amenity and related active assignments.

Responses:

- `204 No Content`
- `404 Not Found`

## Hotel Amenities

### `GET /hotels/{hotelId}/amenities`

Returns active assignments for a hotel.

Optional list query parameters:

- `page`
- `size` or `pageSize`
- `sort`: `amenityCode`, `amenityName`, `availability`, `chargeAmount`, `displayOrder`, or `status`
- `search`: amenity code, amenity name, category name, or description

Success: `200 OK`

### `PUT /hotels/{hotelId}/amenities`

Replaces active hotel amenity assignments.

Simple request:

```json
{
  "amenityIds": [1, 2, 3]
}
```

Detailed request:

```json
{
  "amenities": [
    {
      "amenityId": 1,
      "isAvailable": true,
      "isFree": true,
      "chargeAmount": null,
      "description": "Available throughout the property",
      "displayOrder": 1,
      "status": "Active"
    }
  ]
}
```

Responses:

- `204 No Content`
- `400 Bad Request` for duplicate, missing, inactive, or room-type-only amenities
- `404 Not Found` when hotel does not exist

## Room Type Amenities

### `GET /room-types/{roomTypeId}/amenities`

Returns active assignments for a room type.

Optional list query parameters:

- `page`
- `size` or `pageSize`
- `sort`: `amenityCode`, `amenityName`, `availability`, `chargeAmount`, `displayOrder`, or `status`
- `search`: amenity code, amenity name, category name, or description

Success: `200 OK`

### `PUT /room-types/{roomTypeId}/amenities`

Replaces active room-type amenity assignments.

Simple request:

```json
{
  "amenityIds": [8, 9, 10]
}
```

Detailed request:

```json
{
  "amenities": [
    {
      "amenityId": 8,
      "isAvailable": true,
      "isFree": true,
      "chargeAmount": null,
      "description": "Included in all rooms of this type",
      "displayOrder": 1,
      "status": "Active"
    }
  ]
}
```

Responses:

- `204 No Content`
- `400 Bad Request` for duplicate, missing, inactive, or hotel-only amenities
- `404 Not Found` when room type does not exist

## Room Amenities

### `GET /rooms/{roomId}/amenities`

Returns active assignments for an individual room.

Optional list query parameters:

- `page`
- `size` or `pageSize`
- `sort`: `amenityCode`, `amenityName`, `availability`, `chargeAmount`, `displayOrder`, or `status`
- `search`: amenity code, amenity name, category name, or description

Success: `200 OK`

Responses:

- `200 OK`
- `404 Not Found` when room does not exist

### `PUT /rooms/{roomId}/amenities`

Replaces active room amenity assignments.

Simple request:

```json
{
  "amenityIds": [8, 9, 10]
}
```

Detailed request:

```json
{
  "amenities": [
    {
      "amenityId": 8,
      "isAvailable": true,
      "isFree": true,
      "chargeAmount": null,
      "description": "Included in this room",
      "displayOrder": 1,
      "status": "Active"
    }
  ]
}
```

Responses:

- `204 No Content`
- `400 Bad Request` for duplicate, missing, inactive, hotel-only, or invalid paid-charge amenities
- `404 Not Found` when room does not exist

## Amenity Targets

Target selector endpoints support the frontend assignment screens.

```text
GET /amenity-targets/hotels?search={search}
GET /amenity-targets/room-types?hotelId={hotelId}&search={search}
GET /amenity-targets/rooms?hotelId={hotelId}&roomTypeId={roomTypeId}&search={search}
```

Success response:

```json
[
  {
    "id": "11111111-1111-1111-1111-111111111111",
    "code": "H001",
    "name": "Atithi Suites",
    "description": "Active"
  }
]
```

## Authorization

Current implementation follows existing API conventions. Production hardening should require:

- Admin for master category and amenity changes.
- Owner, Manager, or Admin scoped to the hotel for hotel and room-type assignment changes.
