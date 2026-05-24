# Contract: Source Channel Masters

## Navigation Contract

Add Source & Channels routes for admin and owner setup navigation.

| Menu Group | Item | Route Suffix | Availability |
| ---------- | ---- | ------------ | ------------ |
| Source & Channels | Booking Sources | `property/source-channels/booking-sources` | Available |
| Source & Channels | Travel Agents / OTA | `property/source-channels/travel-agents-ota` | Available |

Source & Channels tab order:

1. Booking Source Master
2. Travel Agent / OTA Master

The shell should reuse Room Setup tab behavior, title row, panel/body styling, grid style, empty state, pager, modal form, validation display, and row action placement.

## Authorization

- All endpoints require an authenticated setup user with Admin, Owner, or Manager-style setup access.
- Property-scoped travel agent/OTA endpoints must enforce hotel/property access on the backend.
- Angular route guards and menu visibility are usability aids only; backend authorization is authoritative.

## Common Query Shape

```http
GET /api/v1/booking-sources?search=&sourceType=&status=&page=1&pageSize=20&sort=displayOrder
GET /api/v1/hotels/{hotelId}/travel-agents?search=&agentType=&status=&page=1&pageSize=20&sort=agentCode
```

Paged response:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 0
}
```

## Booking Sources

### List

`GET /api/v1/booking-sources`

Filters:

| Query | Description |
| ----- | ----------- |
| `search` | Matches booking source code or name |
| `sourceType` | Direct, OTA, Agent, Corporate, Internal, Mobile, Website |
| `status` | Active or Inactive |
| `page` | 1-based page |
| `pageSize` | Page size |
| `sort` | Supported fields: code, name, sourceType, displayOrder, status |

List item:

```json
{
  "id": 1,
  "bookingSourceCode": "WEBSITE",
  "bookingSourceName": "Website",
  "sourceType": "Website",
  "commissionApplicable": false,
  "defaultCommissionType": "None",
  "defaultCommissionValue": 0,
  "externalSourceCode": "WEB",
  "displayOrder": 1,
  "status": "Active"
}
```

### Create

`POST /api/v1/booking-sources`

```json
{
  "bookingSourceCode": "MOBILE_APP",
  "bookingSourceName": "Mobile App",
  "sourceType": "Mobile",
  "commissionApplicable": false,
  "defaultCommissionType": "None",
  "defaultCommissionValue": 0,
  "externalSourceCode": "MOBILE",
  "displayOrder": 2,
  "status": "Active"
}
```

Success: `201 Created` with the created item.

### Update

`PUT /api/v1/booking-sources/{id}`

Request shape matches create. Success: `204 No Content`.

### Delete

`DELETE /api/v1/booking-sources/{id}`

Success: `204 No Content`. Delete is soft delete and removes the record from active list results.

## Travel Agents / OTA

### List

`GET /api/v1/hotels/{hotelId}/travel-agents`

Filters:

| Query | Description |
| ----- | ----------- |
| `search` | Matches agent code or name |
| `agentType` | TravelAgent, OTA, CorporateAgent, LocalAgent, ChannelManager |
| `status` | Active, Inactive, or Blocked where enabled |
| `page` | 1-based page |
| `pageSize` | Page size |
| `sort` | Supported fields: code, name, agentType, status |

List item:

```json
{
  "id": "0f7f77d6-a43c-4c99-8f74-55d9fcbf1c11",
  "hotelId": "aaaaaaaa-0000-0000-0000-000000000001",
  "agentCode": "OTA-BOOKING",
  "agentName": "Booking.com",
  "agentType": "OTA",
  "contactPersonName": "OTA Connectivity Desk",
  "contactEmail": "hotel.support@booking.example",
  "contactPhone": "+91-80000-20000",
  "commissionType": "Percentage",
  "commissionValue": 15,
  "paymentTermsDays": 15,
  "externalAgentCode": "BOOKING-SUNSHINE-PUNE",
  "status": "Active",
  "remarks": "Preferred OTA"
}
```

### Create

`POST /api/v1/hotels/{hotelId}/travel-agents`

```json
{
  "agentCode": "TA-SKY",
  "agentName": "Skyline Travels",
  "agentType": "TravelAgent",
  "contactPersonName": "Mohan Shah",
  "contactEmail": "ops@skylinetravels.example",
  "contactPhone": "+91-80000-30000",
  "commissionType": "Percentage",
  "commissionValue": 10,
  "paymentTermsDays": 15,
  "externalAgentCode": "SKY-SUN-001",
  "status": "Active",
  "remarks": "Local business travel partner"
}
```

Success: `201 Created` with the created item.

### Update

`PUT /api/v1/hotels/{hotelId}/travel-agents/{id}`

Request shape matches create. Success: `204 No Content`.

### Delete

`DELETE /api/v1/hotels/{hotelId}/travel-agents/{id}`

Success: `204 No Content`. Delete is soft delete and removes the record from active list results.

## Lookup Values

`GET /api/v1/source-channels/lookups`

```json
{
  "sourceTypes": ["Direct", "OTA", "Agent", "Corporate", "Internal", "Mobile", "Website"],
  "agentTypes": ["TravelAgent", "OTA", "CorporateAgent", "LocalAgent", "ChannelManager"],
  "commissionTypes": ["None", "Percentage", "FixedAmount", "PerBooking", "PerNight"],
  "statuses": ["Active", "Inactive"]
}
```

## Error Responses

Validation error: `400 Bad Request`

```json
{
  "message": "Validation failed.",
  "errors": {
    "bookingSourceCode": ["Booking source code is required."]
  }
}
```

Duplicate conflict: `409 Conflict`

```json
{
  "message": "Booking source code 'WEBSITE' already exists.",
  "errors": {
    "bookingSourceCode": ["Booking source code 'WEBSITE' already exists."]
  }
}
```

Other expected responses:

- `401 Unauthorized` when no valid session/token is present.
- `403 Forbidden` when the user lacks setup access or property scope.
- `404 Not Found` when the record is missing, deleted, or outside property scope.

## Angular Contract

Typed model/service additions:

- `frontend/src/app/core/models/source-channel.model.ts`
- `frontend/src/app/core/services/source-channel.service.ts`

Expected service operations:

- `getBookingSources(query)`
- `createBookingSource(request)`
- `updateBookingSource(id, request)`
- `deleteBookingSource(id)`
- `getTravelAgents(hotelId, query)`
- `createTravelAgent(hotelId, request)`
- `updateTravelAgent(hotelId, id, request)`
- `deleteTravelAgent(hotelId, id)`
- `getSourceChannelLookups()`

UI must preserve selected tab, search, filters, paging, and entered form values after validation failures.
