# Contract: Amenities Master UI

## Navigation

Add an "Amenities Master" entry to authorized setup navigation.

Primary routes:

```text
/admin/amenities-master/categories
/admin/amenities-master/amenities
/admin/amenities-master/hotel-amenities
/admin/amenities-master/room-type-amenities
/admin/amenities-master/room-amenities
```

Owner-scoped routes may reuse the same feature when role and property scope allow:

```text
/owner/amenities-master/categories
/owner/amenities-master/amenities
/owner/amenities-master/hotel-amenities
/owner/amenities-master/room-type-amenities
/owner/amenities-master/room-amenities
```

## List Query Params

Every list route keeps table state in URL query params.

| Query param | Required | Rule |
|-------------|----------|------|
| `page` | No | One-based page number; default `1` |
| `size` | No | Page size; default `8` |
| `sort` | No | `field:direction`, where direction is `asc` or `desc` |
| `search` | No | Trimmed free-text search |

Examples:

```text
/admin/amenities-master/categories?page=1&size=8&sort=displayOrder:asc&search=internet
/admin/amenities-master/amenities?page=1&size=50&sort=name:asc&search=wifi
```

When the UI sends any list query parameter, the backend returns a paged response. The Angular service still adapts legacy array responses so older list calls without query params continue to render safely.

Target-specific screens add selection params:

| Screen | Additional query param |
|--------|------------------------|
| Hotel Amenities | `hotelId` |
| Room Type Amenities | `roomTypeId` |
| Room Amenities | `roomId` |

## Table Behavior

- `MatTable` displays rows from the current query result.
- `MatPaginator` updates `page` and `size`.
- `MatSort` updates `sort` and resets `page` to `1`.
- Search input updates `search` and resets `page` to `1`.
- Add/edit success reloads the current query without dropping existing query params.

## Service Calls

Angular service calls send the current list query to the backend-facing endpoint.

Amenity Categories:

```text
GET /api/v1/amenity-categories?page={page}&size={size}&sort={sort}&search={search}
POST /api/v1/amenity-categories
PUT /api/v1/amenity-categories/{id}
```

Amenities:

```text
GET /api/v1/amenities?page={page}&size={size}&sort={sort}&search={search}&categoryId={categoryId}&level={level}&status={status}
POST /api/v1/amenities
PUT /api/v1/amenities/{id}
DELETE /api/v1/amenities/{id}
```

Target selectors:

```text
GET /api/v1/amenity-targets/hotels?search={search}
GET /api/v1/amenity-targets/room-types?hotelId={hotelId}&search={search}
GET /api/v1/amenity-targets/rooms?hotelId={hotelId}&roomTypeId={roomTypeId}&search={search}
```

Hotel Amenities:

```text
GET /api/v1/hotels/{hotelId}/amenities?page={page}&size={size}&sort={sort}&search={search}
PUT /api/v1/hotels/{hotelId}/amenities
```

Room Type Amenities:

```text
GET /api/v1/room-types/{roomTypeId}/amenities?page={page}&size={size}&sort={sort}&search={search}
PUT /api/v1/room-types/{roomTypeId}/amenities
```

Room Amenities:

```text
GET /api/v1/rooms/{roomId}/amenities?page={page}&size={size}&sort={sort}&search={search}
PUT /api/v1/rooms/{roomId}/amenities
```

This implementation exposes room-level read and save endpoints. If a deployment rolls back or hides the room-level API, the Room Amenities UI should keep the screen discoverable and show the backend save failure as a recoverable dependency message.

## Expected Paged Response Shape

```json
{
  "items": [],
  "totalCount": 0,
  "page": 1,
  "size": 8,
  "pageSize": 8
}
```

If an existing backend returns `pageSize` instead of `size`, the Angular service may adapt that field internally while preserving `size` in route query params.

## Form Validation Contract

- Category create/edit requires code, name, display order, and status.
- Amenity create/edit requires code, name, level, charge default consistency, display order, and status.
- Assignment save requires a selected target, no duplicate amenity rows, compatible amenity level, and valid charge amount when the row is paid.
- Backend errors must surface as field-level errors when the response identifies fields, otherwise as a screen-level error.

## Authorization Contract

- Admin users may access all Amenities Master screens.
- Owner/manager users may access property-scoped assignment screens when backend authorization allows it.
- Menu visibility and route guards improve UX only; backend authorization remains authoritative.
