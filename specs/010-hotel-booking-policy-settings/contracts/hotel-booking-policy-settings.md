# Contract: Hotel Booking Policy Settings

## API Surface

Base route: `/api/v1/property`

Authorization: authenticated users in `Admin`, `Owner`, or `Manager` roles. Admin can manage all hotels; non-admin users are limited to hotels in their property scope.

## Endpoints

### List booking policy settings

`GET /api/v1/property/hotel-booking-policy-settings`

Query parameters:

| Name | Type | Required | Notes |
|------|------|----------|-------|
| page | integer | No | Defaults to 1 |
| size | integer | No | Defaults to 20; clamped to 1-100 |
| search | string | No | Matches hotel code or hotel name |
| hotelId | guid | No | Filters to one hotel |
| status | string | No | Active or Inactive |
| sort | string | No | Examples: hotelName:asc, status:desc |

Response `200`:

```json
{
  "items": [
    {
      "id": "55555555-5555-5555-5555-555555555555",
      "hotelId": "11111111-1111-1111-1111-111111111111",
      "hotelCode": "HTL-TEST",
      "hotelName": "Test Hotel",
      "idProofRequired": true,
      "idProofRequiredAt": "Both",
      "minimumGuestAge": 18,
      "childrenAllowed": true,
      "childAgeLimit": 12,
      "petsAllowed": false,
      "smokingAllowed": false,
      "unmarriedCouplesAllowed": true,
      "localIdAllowed": true,
      "defaultCancellationPolicyId": 101,
      "defaultCancellationPolicyName": "Flexible 24 Hours",
      "defaultNoShowPolicyId": 102,
      "defaultNoShowPolicyName": "One Night No-show",
      "termsAndConditions": "Standard terms",
      "privacyPolicyText": "Privacy text",
      "status": "Active",
      "createdOnUtc": "2026-05-05T00:00:00Z",
      "modifiedOnUtc": null
    }
  ],
  "totalCount": 1,
  "page": 1,
  "size": 20,
  "pageSize": 20
}
```

### Get one booking policy setting

`GET /api/v1/property/hotel-booking-policy-settings/{id}`

Responses:

- `200` with a booking policy settings row
- `404` when the row does not exist or is outside scope

### Create booking policy setting

`POST /api/v1/property/hotel-booking-policy-settings`

Request:

```json
{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "idProofRequired": true,
  "idProofRequiredAt": "CheckIn",
  "minimumGuestAge": 18,
  "childrenAllowed": true,
  "childAgeLimit": 12,
  "petsAllowed": false,
  "smokingAllowed": false,
  "unmarriedCouplesAllowed": true,
  "localIdAllowed": true,
  "defaultCancellationPolicyId": 101,
  "defaultNoShowPolicyId": 102,
  "termsAndConditions": "Standard terms",
  "privacyPolicyText": "Privacy text",
  "status": "Active"
}
```

Responses:

- `201` with created row
- `400` for validation errors
- `404` when hotel is not found or outside scope
- `409` when the hotel already has booking policy settings or selected policies are inactive

### Update booking policy setting

`PUT /api/v1/property/hotel-booking-policy-settings/{id}`

Request body is the same as create.

Responses:

- `200` with updated row
- `400` for validation errors
- `404` when setting or hotel is not found/outside scope
- `409` when moving to a hotel that already has settings or selected policies are inactive

### Delete booking policy setting

`DELETE /api/v1/property/hotel-booking-policy-settings/{id}`

Behavior: inactivates the row.

Responses:

- `204` when inactivated
- `404` when setting does not exist or is outside scope

### List cancellation policy lookup values

`GET /api/v1/property/lookups/cancellation-policies`

Response `200`:

```json
[
  {
    "id": "101",
    "code": "FLEX_24H",
    "name": "Flexible 24 Hours",
    "status": "Active"
  }
]
```

## Angular Contract

### Route

- Admin: `/admin/property/hotels/booking-policy-settings`
- Owner: `/owner/property/hotels/booking-policy-settings`
- Child route under property management shell: `booking-policy-settings`

### List Columns

- Hotel Name
- ID Proof Required
- ID Proof Required At
- Minimum Guest Age
- Children Allowed
- Pets Allowed
- Smoking Allowed
- Default Cancellation Policy
- Default No-show Policy
- Status
- Actions

### Form Fields

- Hotel
- ID Proof Required
- ID Proof Required At
- Minimum Guest Age
- Children Allowed
- Child Age Limit
- Pets Allowed
- Smoking Allowed
- Unmarried Couples Allowed
- Local ID Allowed
- Default Cancellation Policy
- Default No-show Policy
- Terms and Conditions
- Privacy Policy Text
- Status

### Error Handling

Angular should show API validation/conflict errors through the same toast/error helper pattern used by Amenities Master. Unsaved modal changes should prompt before closing. Delete should require confirmation.
