# Contract: Hotel Building Master

## Scope

The Building Master tab is part of the existing property hotel Add/Edit wizard contract.

## Authorization

Existing property-management authorization applies:

- Admin
- Owner
- Manager

Users outside the authorized roles receive the existing unauthorized/forbidden response.

## Request Contract

### Create Hotel

`POST /api/v1/property/hotels`

The existing hotel wizard request includes a `buildings` array.

```json
{
  "saveMode": "Draft",
  "hotel": {
    "hotelCode": "HTL001",
    "hotelName": "Sea View Resort"
  },
  "buildings": [
    {
      "buildingCode": "MAIN",
      "buildingName": "Main Building",
      "description": "Primary guest block",
      "displayOrder": 1,
      "status": "Active"
    },
    {
      "buildingCode": "GW",
      "buildingName": "Garden Wing",
      "description": "Garden-facing wing",
      "displayOrder": 2,
      "status": "Active"
    }
  ]
}
```

### Update Hotel

`PUT /api/v1/property/hotels/{hotelId}`

The existing hotel wizard request includes a `buildings` array. Existing rows include `id`; new rows omit `id` or send zero. Rows omitted from the array are soft-deleted/inactivated for that hotel.

```json
{
  "saveMode": "Activate",
  "hotel": {
    "hotelCode": "HTL001",
    "hotelName": "Sea View Resort"
  },
  "buildings": [
    {
      "id": 101,
      "buildingCode": "MAIN",
      "buildingName": "Main Building",
      "description": "Primary guest block",
      "displayOrder": 1,
      "status": "Active"
    },
    {
      "buildingCode": "TA",
      "buildingName": "Tower A",
      "description": "",
      "displayOrder": 3,
      "status": "Active"
    }
  ]
}
```

## Response Contract

### Get Hotel For Edit

`GET /api/v1/property/hotels/{hotelId}`

The existing hotel wizard response includes active/non-deleted building rows.

```json
{
  "hotel": {
    "hotelCode": "HTL001",
    "hotelName": "Sea View Resort"
  },
  "buildings": [
    {
      "id": 101,
      "buildingCode": "MAIN",
      "buildingName": "Main Building",
      "description": "Primary guest block",
      "displayOrder": 1,
      "status": "Active"
    }
  ]
}
```

## Validation Errors

Invalid building rows return the existing validation error shape.

Examples:

- Missing building code.
- Missing building name.
- Duplicate building code within the same hotel.
- Invalid building code characters.
- Invalid status.

```json
{
  "message": "Building Code must be unique per hotel.",
  "errors": {
    "buildings": ["Building Code must be unique per hotel."]
  }
}
```

## UI Contract

The Building Master tab appears after Amenities & Media.

Form fields:

- Hotel, required, read-only/displayed from current hotel context
- Building Code, required
- Building / Wing Name, required
- Description, optional
- Display Order, optional default 0
- Status, required, Active or Inactive

Grid columns:

- Hotel Name
- Building Code
- Building Name
- Display Order
- Status
- Actions

Actions:

- Add Building
- Edit
- Delete
- Update Building
- Cancel edit
