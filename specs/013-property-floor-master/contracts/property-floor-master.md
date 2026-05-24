# Contract: Property Floor Master

## Scope

Property Floor Master is an Angular screen under Property Setup. It consumes existing hotel, building, and floor API contracts.

## Authorization

Existing Admin and Owner route guards apply in Angular. Existing backend room setup authorization applies to floor and building endpoints.

## UI Route Contract

Admin:

```text
/admin/property/hotels/floors
```

Owner:

```text
/owner/property/hotels/floors
```

The Masters / Setup menu item `Property Setup -> Floors` points to the route above for each prefix.

## API Contracts Used

### List Hotels

`GET /api/v1/property/hotels?page=1&size=100`

Used to populate hotel filters, form selections, and `Hotel Name` grid values.

Expected item fields:

```json
{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "hotelCode": "HTL001",
  "hotelName": "Atithi Grand",
  "status": "Active"
}
```

### List Buildings For Hotel

`GET /api/v1/hotels/{hotelId}/buildings`

Used to populate Building / Wing filters and form selections.

Expected item fields:

```json
{
  "id": 7,
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "buildingCode": "MAIN",
  "buildingName": "Main Tower",
  "status": "Active"
}
```

### List Floors For Hotel

`GET /api/v1/hotels/{hotelId}/floors?page=1&size=500&sort=displayOrder:asc`

Expected item fields:

```json
{
  "id": 40,
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "buildingId": 7,
  "buildingName": "Main Tower",
  "floorCode": "F01",
  "floorName": "First Floor",
  "floorNumber": 1,
  "description": "Guest rooms",
  "displayOrder": 1,
  "status": "Active"
}
```

### Create Floor

`POST /api/v1/hotels/{hotelId}/floors`

```json
{
  "buildingId": 7,
  "floorCode": "G",
  "floorName": "Ground Floor",
  "floorNumber": 0,
  "description": "Lobby level",
  "displayOrder": 0,
  "status": "Active"
}
```

### Update Floor

`PUT /api/v1/hotels/{hotelId}/floors/{id}`

Uses the same request body as Create Floor.

### Delete Floor

`DELETE /api/v1/hotels/{hotelId}/floors/{id}`

The backend performs soft delete or inactive transition according to existing floor service behavior.

## UI Form Contract

Fields:

- Hotel, required
- Building / Wing, required
- Floor Code, required
- Floor Name, required
- Floor Number, optional
- Description, optional
- Display Order, optional default 0
- Status, required, Active or Inactive

Grid columns:

- Hotel Name
- Building Name
- Floor Code
- Floor Name
- Floor Number
- Display Order
- Status
- Actions

Actions:

- Add Floor
- Edit
- Delete
- Save
- Cancel

## Validation Errors

Backend validation uses the existing room setup error response shape.

Example duplicate code response:

```json
{
  "message": "Floor code 'F01' already exists for this hotel.",
  "errors": {
    "floorCode": ["Floor code 'F01' already exists for this hotel."]
  }
}
```
