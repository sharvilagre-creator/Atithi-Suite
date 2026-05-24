# API Contract: Guest Folio + Extra Charges

All endpoints require authentication, hotel/property scope authorization, and server-side permission checks. Angular guards are usability aids only.

Common error response:

```json
{
  "message": "Validation failed.",
  "errors": {
    "field": ["Reason"]
  }
}
```

## GET `/api/v1/hotels/{hotelId}/charge-types`

Permission: `charge-type.view`

Query: `status`, `category`, `search`.

Response `200`:

```json
{
  "hotelId": "guid",
  "items": [
    {
      "id": 3,
      "chargeTypeCode": "LAUNDRY",
      "chargeTypeName": "Laundry",
      "chargeCategory": "Laundry",
      "defaultTaxProfileId": 1,
      "defaultTaxProfileName": "GST 12%",
      "defaultRate": 100.00,
      "isTaxable": true,
      "allowManualRate": true,
      "requiresQuantity": true,
      "isRefundable": false,
      "displayOrder": 30,
      "status": "Active",
      "description": "Laundry services"
    }
  ]
}
```

## POST `/api/v1/hotels/{hotelId}/charge-types`

Permission: `charge-type.create`

Request:

```json
{
  "chargeTypeCode": "LAUNDRY",
  "chargeTypeName": "Laundry",
  "chargeCategory": "Laundry",
  "defaultTaxProfileId": 1,
  "defaultRate": 100.00,
  "isTaxable": true,
  "allowManualRate": true,
  "requiresQuantity": true,
  "isRefundable": false,
  "displayOrder": 30,
  "status": "Active",
  "description": "Laundry services"
}
```

Response `201`: created charge type item.

Errors:

- `400` invalid category/status/default amount.
- `409` duplicate charge type code.
- `403` missing permission or hotel scope.

## PUT `/api/v1/charge-types/{chargeTypeId}`

Permission: `charge-type.edit`

Request: same fields as create plus optional `rowVersion`.

Response `200`: updated charge type item.

Errors: `400`, `404`, `409`, `403`.

## DELETE `/api/v1/charge-types/{chargeTypeId}`

Permission: `charge-type.delete`

MVP behavior: deactivate if referenced by charges; hard delete only if never referenced and safe.

Response `200`:

```json
{
  "success": true,
  "message": "Charge type deactivated."
}
```

## GET `/api/v1/hotels/{hotelId}/folios`

Permission: `folio.view`

Query:

- `folioStatus`
- `bookingStatus`
- `checkInFrom`
- `checkInTo`
- `checkoutFrom`
- `checkoutTo`
- `guestName`
- `mobileNumber`
- `roomNumber`
- `bookingNumber`
- `balanceStatus`: `Outstanding`, `Settled`
- `page`
- `pageSize`

Response `200`:

```json
{
  "hotelId": "guid",
  "items": [
    {
      "folioId": "guid",
      "folioNumber": "FOL-2026-000101",
      "bookingId": "guid",
      "bookingNumber": "BK-2026-000101",
      "guestName": "Raj Patel",
      "roomNumber": "101",
      "checkInDate": "2026-05-13",
      "checkoutDate": "2026-05-15",
      "folioStatus": "Open",
      "bookingStatus": "CheckedIn",
      "roomCharges": 10000.00,
      "extraCharges": 2000.00,
      "payments": 5000.00,
      "balance": 7000.00,
      "rowVersion": "AAAAAAAAB9E="
    }
  ],
  "totalCount": 1
}
```

## GET `/api/v1/bookings/{bookingId}/folio`

Permission: `folio.view`

Behavior:

- If booking is `CheckedIn` and no open main folio exists, backend may create one.
- For non-checked-in bookings, posting remains blocked.

Response `200`:

```json
{
  "bookingId": "guid",
  "bookingNumber": "BK-2026-000101",
  "hotelId": "guid",
  "folioId": "guid",
  "folioNumber": "FOL-2026-000101",
  "folioStatus": "Open",
  "guestName": "Raj Patel",
  "mobileNumber": "9999999999",
  "roomNumber": "101",
  "roomTypeName": "Deluxe",
  "checkInDate": "2026-05-13",
  "checkoutDate": "2026-05-15",
  "bookingStatus": "CheckedIn",
  "paymentStatus": "PartiallyPaid",
  "currencyCode": "INR",
  "summary": {
    "roomCharges": 10000.00,
    "extraCharges": 2000.00,
    "taxAmount": 1440.00,
    "discountAmount": 0.00,
    "totalCharges": 12000.00,
    "payments": 5000.00,
    "balance": 7000.00
  },
  "roomCharges": [],
  "charges": [],
  "payments": [],
  "rowVersion": "AAAAAAAAB9E="
}
```

Errors: `404` booking not found; `403` missing hotel scope or permission.

## POST `/api/v1/folios/{folioId}/charges`

Permission: `folio.post-charge`

Request:

```json
{
  "chargeTypeId": 3,
  "roomId": "guid",
  "guestId": "guid",
  "serviceDate": "2026-05-13",
  "description": "Laundry service",
  "quantity": 2,
  "unitAmount": 100.00,
  "discountAmount": 0.00,
  "taxProfileId": 1,
  "chargeSource": "Manual",
  "sourceReferenceNumber": null,
  "remarks": "Laundry bill posted by front desk",
  "folioRowVersion": "AAAAAAAAB9E="
}
```

Backend calculation:

```text
GrossAmount = Quantity * UnitAmount
TaxableAmount = GrossAmount - DiscountAmount
TaxAmount = TaxableAmount * TaxPercentage / 100
NetAmount = TaxableAmount + TaxAmount
```

Response `200`:

```json
{
  "success": true,
  "message": "Charge posted successfully.",
  "data": {
    "chargeId": "guid",
    "grossAmount": 200.00,
    "taxAmount": 24.00,
    "netAmount": 224.00,
    "folioBalance": 7224.00,
    "folioRowVersion": "AAAAAAAAB9F="
  }
}
```

Errors:

- `400` invalid quantity, amount, discount, description, source, inactive charge type, inactive tax profile.
- `403` missing `folio.post-charge`.
- `404` folio not found.
- `409` stale row version, closed folio, or booking no longer `CheckedIn`.

## POST `/api/v1/folio-charges/{chargeId}/void`

Permission: `folio.void-charge`

Request:

```json
{
  "voidReason": "Wrong charge posted",
  "chargeRowVersion": "AAAAAAAAB9E="
}
```

Response `200`:

```json
{
  "success": true,
  "message": "Charge voided successfully.",
  "data": {
    "chargeId": "guid",
    "chargeStatus": "Voided",
    "folioBalance": 7000.00,
    "folioRowVersion": "AAAAAAAAB9G="
  }
}
```

Errors:

- `400` missing void reason.
- `403` missing `folio.void-charge`.
- `404` charge not found.
- `409` stale row version, charge not `Posted`, or folio closed.

## GET `/api/v1/bookings/{bookingId}/folio/statement`

Permission: `folio.print-statement`

Response `200`:

```json
{
  "title": "Folio Statement / Provisional Bill",
  "isFinalInvoice": false,
  "hotel": {
    "hotelName": "Atithi Grand Pune",
    "address": "Hotel address"
  },
  "guest": {
    "guestName": "Raj Patel",
    "bookingNumber": "BK-2026-000101",
    "folioNumber": "FOL-2026-000101",
    "roomNumber": "101",
    "checkInDate": "2026-05-13",
    "checkoutDate": "2026-05-15"
  },
  "lines": [
    {
      "date": "2026-05-13",
      "description": "Laundry service",
      "debit": 224.00,
      "credit": 0.00,
      "balance": 7224.00,
      "source": "Manual"
    }
  ],
  "summary": {
    "totalCharges": 12000.00,
    "totalPayments": 5000.00,
    "balance": 7000.00
  }
}
```

Errors: `404` booking/folio not found; `403` missing permission.

## Authorization Matrix

Front Desk:

- `folio.view`
- `folio.post-charge`
- `folio.print-statement`

Accounts:

- `folio.view`
- `folio.post-charge`
- `folio.void-charge`
- `folio.adjust`

Manager:

- `folio.void-charge`
- `folio.close`
- `folio.adjust`

Charge Type Admin/Manager:

- `charge-type.view`
- `charge-type.create`
- `charge-type.edit`
- `charge-type.delete`

## Mobile Compatibility

The API is booking/hotel scoped and returns DTOs, not database-shaped entities. Future mobile clients can reuse the same folio detail, post charge, void charge, and statement projection endpoints with the same permission model.
