# Contract: Hotel Operational Settings

## Authorization

All endpoints require an authenticated user with one of `Admin`, `Owner`, or `Manager` roles. `Admin` can manage all hotels. `Owner` and `Manager` are limited to hotels in their allowed property scope. Angular route guards and menu visibility are usability aids only; API authorization is authoritative.

## Endpoints

### List Operational Settings

`GET /api/v1/property/hotel-operational-settings`

Query:

| Name | Type | Required | Notes |
|------|------|----------|-------|
| `page` | integer | no | Defaults to `1`. |
| `size` | integer | no | Defaults to `20`; API caps large values. |
| `search` | string | no | Matches hotel code or hotel name. |
| `hotelId` | guid | no | Filters to a selected hotel. |
| `status` | string | no | `Active` or `Inactive`. |
| `sort` | string | no | Supports keys such as `hotelName`, `defaultCheckInTime`, `defaultCheckoutTime`, `minimumBookingNights`, `maximumBookingNights`, and `status`. |

Response `200`:

```json
{
  "items": [
    {
      "id": "1d3b3b4e-4ef6-42d1-9a94-93575e6dd6af",
      "hotelId": "90242b6f-694f-48f2-bc53-8c8e7013310f",
      "hotelCode": "HTL001",
      "hotelName": "Atithi Grand",
      "defaultCheckInTime": "14:00",
      "defaultCheckoutTime": "11:00",
      "earlyCheckInAllowed": false,
      "lateCheckoutAllowed": false,
      "minimumBookingNights": 1,
      "maximumBookingNights": 30,
      "advanceBookingDays": 365,
      "sameDayBookingAllowed": true,
      "autoRoomAssignment": true,
      "overbookingAllowed": false,
      "housekeepingRequiredBeforeCheckIn": true,
      "defaultRoomStatusOnCheckout": "Dirty",
      "status": "Active",
      "createdOnUtc": "2026-05-05T12:00:00Z",
      "modifiedOnUtc": null
    }
  ],
  "totalCount": 1,
  "page": 1,
  "size": 20,
  "pageSize": 20
}
```

### Get Operational Setting

`GET /api/v1/property/hotel-operational-settings/{id}`

Responses:

- `200` with `HotelOperationalSettingsDto`
- `404` when the setting is missing or outside property scope
- `401` or `403` when unauthenticated or unauthorized

### Create Operational Setting

`POST /api/v1/property/hotel-operational-settings`

Request:

```json
{
  "hotelId": "90242b6f-694f-48f2-bc53-8c8e7013310f",
  "defaultCheckInTime": "14:00",
  "defaultCheckoutTime": "11:00",
  "earlyCheckInAllowed": false,
  "lateCheckoutAllowed": false,
  "minimumBookingNights": 1,
  "maximumBookingNights": 30,
  "advanceBookingDays": 365,
  "sameDayBookingAllowed": true,
  "autoRoomAssignment": true,
  "overbookingAllowed": false,
  "housekeepingRequiredBeforeCheckIn": true,
  "defaultRoomStatusOnCheckout": "Dirty",
  "status": "Active"
}
```

Responses:

- `201` with created `HotelOperationalSettingsDto`
- `400` for validation errors
- `404` when the selected hotel is missing or outside property scope
- `409` when the hotel already has an operational settings record

### Update Operational Setting

`PUT /api/v1/property/hotel-operational-settings/{id}`

Request body matches create request. Hotel changes are allowed only when the target hotel is manageable and does not already have another settings record.

Responses:

- `200` with updated `HotelOperationalSettingsDto`
- `400` for validation errors
- `404` when the setting or selected hotel is missing or outside property scope
- `409` when the target hotel already has another settings record or a concurrency conflict is detected

### Delete Operational Setting

`DELETE /api/v1/property/hotel-operational-settings/{id}`

Behavior:

- Preferred implementation sets `status` to `Inactive` and stamps modified audit fields.
- If implementation chooses hard delete, it must confirm this matches the existing master-data deletion pattern and audit requirements.

Responses:

- `204` when delete/inactivate succeeds
- `404` when the setting is missing or outside property scope
- `409` when deletion is blocked by operational use or concurrency

## Validation Errors

Validation responses should use the existing property-management error shape:

```json
{
  "message": "Validation failed.",
  "errors": {
    "minimumBookingNights": ["Minimum Booking Nights must be at least 1."]
  }
}
```

Required/validated fields:

- `hotelId`
- `defaultCheckInTime`
- `defaultCheckoutTime`
- `minimumBookingNights >= 1`
- `maximumBookingNights >= minimumBookingNights` when provided
- `advanceBookingDays >= 0` when provided
- `sameDayBookingAllowed`
- `autoRoomAssignment`
- `overbookingAllowed`
- `housekeepingRequiredBeforeCheckIn`
- `defaultRoomStatusOnCheckout`
- `status in Active, Inactive`

## Angular Service Contract

Add a typed service, for example `HotelOperationalSettingsService`, with:

- `listSettings(query)`
- `getSetting(id)`
- `createSetting(request)`
- `updateSetting(id, request)`
- `deleteSetting(id)`

The Angular model should keep times as `"HH:mm"` strings and booleans as booleans. Defaults should match the backend contract so the add form opens with the expected values before any API round trip.

## OpenAPI Requirements

Swagger output must include all operational settings paths, request/response schemas, bearer security, and `400`, `401`, `403`, `404`, and `409` responses where applicable.

## Mobile Compatibility

The endpoints are general authenticated API contracts, not Angular-specific contracts. A future mobile client can use the same paths and DTOs for hotel operations administration if the role/scope permits it.
