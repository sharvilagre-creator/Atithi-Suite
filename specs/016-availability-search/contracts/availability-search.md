# Contract: Availability Search

## Navigation Contract

- Menu group: Front Office
- Menu item: Availability Search
- Route: `/front-office/availability-search`
- Authorized roles: Staff, Manager, Admin for this Front Office module
- Angular must hide the menu for unauthorized users, but backend authorization is authoritative.

## API: POST /api/v1/availability/search

Searches for bookable room type/rate plan options for a hotel and date range.

### Authorization

- Required for Front Office UI.
- Allowed roles: Staff, Manager, Admin.
- Future customer/public booking surfaces may reuse the same application service through a separate policy or endpoint.

### Request

```json
{
  "hotelId": "1f0d9661-2a72-4e0f-b2c0-8b5b5031d5a4",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "adults": 2,
  "children": 1,
  "rooms": 1,
  "roomTypeId": "9b93c041-2c5e-4118-9dd3-65869fb8fb73",
  "ratePlanId": null,
  "promoCode": "SUMMER10"
}
```

### Request Schema

| Field | Type | Required | Notes |
|-------|------|----------|-------|
| hotelId | uuid | Yes | Active hotel in authorized scope |
| checkInDate | date | Yes | Hotel-local date |
| checkoutDate | date | Yes | Must be after check-in; excluded from occupied nights |
| adults | integer | Yes | Minimum 1 |
| children | integer | No | Minimum 0; default 0 |
| rooms | integer | Yes | Minimum 1 |
| roomTypeId | uuid | No | Optional active room type filter |
| ratePlanId | uuid | No | Optional active rate plan filter |
| promoCode | string | No | Trimmed and normalized |

### Success Response: 200 OK

```json
{
  "hotelId": "1f0d9661-2a72-4e0f-b2c0-8b5b5031d5a4",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "nights": 3,
  "roomsRequested": 1,
  "adults": 2,
  "children": 1,
  "currencyCode": "INR",
  "promo": {
    "code": "SUMMER10",
    "applied": true,
    "discountAmount": 900.00,
    "message": "Promo code applied."
  },
  "items": [
    {
      "optionId": "9b93c041-2c5e-4118-9dd3-65869fb8fb73:61b7a5fd-6626-4990-a26f-01bd5eb19b3a:2026-06-01:2026-06-04:1",
      "roomTypeId": "9b93c041-2c5e-4118-9dd3-65869fb8fb73",
      "roomTypeName": "Deluxe Room",
      "ratePlanId": "61b7a5fd-6626-4990-a26f-01bd5eb19b3a",
      "ratePlanName": "Room Only",
      "availableRooms": 4,
      "baseRate": 9000.00,
      "tax": 1080.00,
      "discount": 900.00,
      "totalAmount": 9180.00,
      "cancellationPolicy": {
        "id": 12,
        "name": "Free cancellation up to 24 hours",
        "summary": "Free cancellation before configured cutoff; charges apply after cutoff.",
        "refundAllowed": true
      },
      "nightlyBreakdown": [
        {
          "date": "2026-06-01",
          "availableRooms": 5,
          "baseRate": 3000.00,
          "tax": 360.00
        },
        {
          "date": "2026-06-02",
          "availableRooms": 4,
          "baseRate": 3000.00,
          "tax": 360.00
        },
        {
          "date": "2026-06-03",
          "availableRooms": 4,
          "baseRate": 3000.00,
          "tax": 360.00
        }
      ]
    }
  ],
  "message": "1 available option found."
}
```

### Empty Response: 200 OK

```json
{
  "hotelId": "1f0d9661-2a72-4e0f-b2c0-8b5b5031d5a4",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "nights": 3,
  "roomsRequested": 2,
  "adults": 2,
  "children": 0,
  "currencyCode": "INR",
  "promo": null,
  "items": [],
  "message": "No rooms are available for the selected stay."
}
```

### Validation Error: 400 Bad Request

```json
{
  "message": "Availability search request is invalid.",
  "errors": {
    "checkoutDate": ["Checkout date must be after check-in date."],
    "rooms": ["Rooms must be greater than zero."]
  }
}
```

### Authorization Errors

- `401 Unauthorized`: missing or invalid authentication.
- `403 Forbidden`: authenticated user lacks Front Office availability search access or hotel scope.

### Not Found

`404 Not Found` when the hotel does not exist in the authorized scope.

## Business Rules

- Stayed nights are generated from check-in inclusive through checkout exclusive.
- Every stayed night must have active inventory for the room type.
- Every stayed night must have active rate calendar rows for the room type/rate plan.
- Inventory stop-sell excludes the room type for any stay crossing that date.
- Rate stop-sell excludes the rate plan for any stay crossing that date.
- `Available Rooms` is the minimum available rooms across stayed nights.
- Requested rooms must be less than or equal to available rooms on every stayed night.
- Hotel minimum/maximum stay rules reject the request.
- Rate plan and rate calendar minimum/maximum stay rules exclude affected options.
- Search does not reserve or mutate inventory.
- Booking creation must revalidate availability and pricing before any hold/confirmation.

## Angular Service Contract

```ts
export interface AvailabilitySearchRequest {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children?: number;
  rooms: number;
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  promoCode?: string | null;
}

export interface AvailabilitySearchResponse {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  roomsRequested: number;
  adults: number;
  children: number;
  currencyCode: string;
  promo?: PromoEvaluationSummary | null;
  items: AvailabilitySearchResult[];
  message: string;
}
```

Expected Angular service:

- `search(request: AvailabilitySearchRequest): Observable<AvailabilitySearchResponse>`
- Lookup helpers may reuse existing hotel, room type, and rate plan lookup endpoints.
- UI must display backend validation messages directly through the centralized error pattern.
- UI must not recalculate final totals; it may format amounts only.

## OpenAPI Requirements

The OpenAPI document must include:

- Request schema and sample.
- Success response with result row.
- Empty success response.
- Validation error schema.
- Unauthorized and forbidden responses.
- Role/scope authorization notes.
- Date-wise checkout-exclusive rule description.
