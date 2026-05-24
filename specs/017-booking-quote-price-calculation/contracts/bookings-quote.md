# API Contract: Booking Quote / Price Calculation

## POST `/api/v1/bookings/quote`

Calculates an authoritative pre-booking quote. The endpoint is read-only and does not reserve inventory.

Authorization:

- Authenticated users only.
- Roles: `Admin`, `Manager`, `Staff`.
- Hotel/property scope must be enforced for non-admin users.

### Request

```json
{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "roomTypeId": "22222222-2222-2222-2222-222222222222",
  "ratePlanId": "33333333-3333-3333-3333-333333333333",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "adults": 2,
  "children": 1,
  "rooms": 1,
  "extraBeds": 1,
  "promoCode": "SUMMER500",
  "availabilityOptionId": "optional-correlation-id"
}
```

### Success Response `200`

```json
{
  "quoteId": "22222222-3333-4444-5555-666666666666:2026-06-01:2026-06-04",
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "roomTypeId": "22222222-2222-2222-2222-222222222222",
  "ratePlanId": "33333333-3333-3333-3333-333333333333",
  "checkInDate": "2026-06-01",
  "checkoutDate": "2026-06-04",
  "nights": 3,
  "rooms": 1,
  "adults": 2,
  "children": 1,
  "extraBeds": 1,
  "currencyCode": "INR",
  "roomCharges": 9000,
  "extraAdultAmount": 0,
  "extraChildAmount": 0,
  "extraBedAmount": 1000,
  "discountAmount": 500,
  "taxAmount": 1140,
  "grandTotalAmount": 10640,
  "advanceRequiredAmount": 2000,
  "balanceAmount": 8640,
  "promo": {
    "code": "SUMMER500",
    "applied": true,
    "discountType": "Flat",
    "discountValue": 500,
    "discountAmount": 500,
    "message": "Promo code applied."
  },
  "cancellationPolicy": {
    "id": 24,
    "name": "Flexible",
    "policyType": "Cancellation",
    "summary": "Free cancellation before 24 hour(s).",
    "refundAllowed": true,
    "freeCancellationBeforeHours": 24,
    "chargeType": "None",
    "chargeValue": 0
  },
  "noShowPolicy": {
    "id": 25,
    "name": "Standard No Show",
    "policyType": "NoShow",
    "summary": "Flat no-show charge applies.",
    "refundAllowed": false,
    "freeCancellationBeforeHours": 0,
    "chargeType": "Flat",
    "chargeValue": 1000
  },
  "nightlyBreakdown": [
    {
      "date": "2026-06-01",
      "baseRate": 3000,
      "rooms": 1,
      "roomCharge": 3000,
      "extraAdults": 0,
      "extraAdultRate": 0,
      "extraAdultAmount": 0,
      "extraChildren": 0,
      "extraChildRate": 0,
      "extraChildAmount": 0,
      "extraBeds": 1,
      "extraBedRate": 333.33,
      "extraBedAmount": 333.33,
      "discountAmount": 166.67,
      "taxProfileId": 12,
      "taxAmount": 380,
      "totalAmount": 3546.66
    }
  ],
  "message": "Quote calculated successfully."
}
```

### Validation Error `400`

```json
{
  "message": "Booking quote request is invalid.",
  "errors": {
    "checkoutDate": ["Checkout date must be after check-in date."],
    "extraBeds": ["Requested extra beds exceed the room limit."]
  }
}
```

### Not Found `404`

```json
{
  "message": "Hotel, room type, or rate plan was not found.",
  "errors": {}
}
```

### Forbidden `403`

Returned when authenticated user is not allowed to quote the requested hotel.

### Business Rules

- Checkout date is excluded from charged nights.
- Every stayed night must have an active, non-stop-sell `RoomRateCalendar` row.
- Backend calculates final price; clients display only.
- Discount cannot exceed gross room/extra charges.
- Advance required cannot exceed grand total.
- Booking creation must revalidate quote/availability server-side before inventory mutation.
