# Data Model: Amenities Master UI

## ListQuery

Represents durable table state shared by all Amenities Master lists.

| Field | Rule |
|-------|------|
| `page` | One-based page number in URL and service calls; defaults to `1` |
| `size` | Page size; defaults to `20`; supported values should include `10`, `20`, `50`, and `100` |
| `sort` | Sort expression in `field:direction` format, such as `displayOrder:asc` |
| `search` | Optional trimmed search text |

Relationships:

- Used by all list screens.
- Target-specific screens may add `hotelId`, `roomTypeId`, or `roomId` as additional selection state.

## PagedList<T>

Represents table results consumed by `MatTable` and `MatPaginator`.

| Field | Rule |
|-------|------|
| `items` | Current page rows |
| `totalCount` | Total rows matching filters |
| `page` | One-based current page |
| `size` | Current page size |

## AmenityCategoryRow

Represents a category row in the Amenity Categories list.

| Field | Rule |
|-------|------|
| `id` | Required category identifier |
| `categoryCode` | Required, unique active code |
| `categoryName` | Required display name |
| `description` | Optional text |
| `displayOrder` | Non-negative number |
| `status` | `Active` or `Inactive` |

## AmenityCategoryForm

Represents add/edit form values for amenity categories.

| Field | Rule |
|-------|------|
| `categoryCode` | Required; normalized by the backend |
| `categoryName` | Required |
| `description` | Optional |
| `displayOrder` | Required non-negative number |
| `status` | Required status |

## AmenityRow

Represents an amenity row in the Amenities list.

| Field | Rule |
|-------|------|
| `amenityId` | Required amenity identifier |
| `amenityCode` | Required, unique active code |
| `name` | Required display name |
| `amenityCategoryId` | Optional category reference |
| `amenityCategoryName` | Optional category display text |
| `amenityLevel` | `Hotel`, `RoomType`, or `Both` |
| `icon` | Optional icon name/class |
| `description` | Optional text |
| `isChargeable` | Indicates whether a default charge applies |
| `defaultChargeAmount` | Non-negative amount when chargeable; blank when not chargeable |
| `displayOrder` | Non-negative number |
| `status` | `Active` or `Inactive` |

## AmenityForm

Represents add/edit form values for amenities.

| Field | Rule |
|-------|------|
| `amenityCode` | Required for create; existing code is read-only or validated during edit depending on backend contract |
| `name` | Required |
| `amenityCategoryId` | Optional active category |
| `amenityLevel` | Required compatibility level |
| `icon` | Optional |
| `description` | Optional |
| `isChargeable` | Required boolean |
| `defaultChargeAmount` | Required non-negative amount when chargeable; cleared when not chargeable |
| `displayOrder` | Required non-negative number |
| `status` | Required status |

## AmenityAssignmentRow

Represents an assigned amenity for hotel, room type, and room assignment screens.

| Field | Rule |
|-------|------|
| `id` | Optional assignment identifier when returned by the backend |
| `targetId` | Hotel, room type, or room identifier depending on screen |
| `amenityId` | Required active amenity reference |
| `amenityName` | Display name for the selected amenity |
| `isAvailable` | Defaults to true |
| `isFree` | Defaults to true |
| `chargeAmount` | Required non-negative amount when not free |
| `description` | Optional assignment-specific note |
| `displayOrder` | Non-negative number where supported |
| `status` | `Active` or `Inactive` |

Relationships:

- Hotel assignment rows accept amenities with level `Hotel` or `Both`.
- Room type assignment rows accept amenities with level `RoomType` or `Both`.
- Room assignment rows accept room-compatible amenities and apply only to the selected individual room.

## TargetSelector

Represents selectable assignment targets.

| Field | Rule |
|-------|------|
| `id` | Required target identifier |
| `label` | Human-readable target name |
| `status` | Active/inactive status when available |
| `parentLabel` | Optional hotel or room type context for room and room-type selection |

State transitions:

- Changing the selected target reloads assignments and resets page to `1`.
- If unsaved changes exist, changing the target first requires discard confirmation.
