# Contract: Booking Cancellation + No-show

All endpoints require authenticated Admin/Manager/Staff access, hotel/property scope validation, and the listed permissions. Error responses use the existing validation/problem response conventions.

## POST `/api/v1/bookings/{bookingId}/cancellation-quote`

Permission: `booking.cancel`

Request:

```json
{
  "cancellationReason": "Guest requested cancellation",
  "cancelledOnUtc": "2026-05-13T10:30:00Z"
}
```

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "bookingNumber": "BK-2026-000001",
  "guestName": "Raj Patel",
  "checkInDate": "2026-05-20",
  "checkoutDate": "2026-05-22",
  "bookingStatus": "Confirmed",
  "paymentStatus": "PartiallyPaid",
  "grandTotalAmount": 10640.00,
  "paidAmount": 2000.00,
  "cancellationCharge": 0.00,
  "refundDueAmount": 2000.00,
  "balanceToCollect": 0.00,
  "inventoryWillBeReleased": true,
  "policyId": 1,
  "policyName": "Free cancellation before 24 hours",
  "rowVersion": "AAAAAAAAB9E=",
  "warnings": []
}
```

Errors:

- `400`: missing reason, invalid status, missing policy, invalid date.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking not found.

## POST `/api/v1/bookings/{bookingId}/cancel`

Permission: `booking.cancel`

Request:

```json
{
  "rowVersion": "AAAAAAAAB9E=",
  "cancellationReason": "Guest requested cancellation",
  "cancellationRemarks": "Called front desk at 16:30."
}
```

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "bookingNumber": "BK-2026-000001",
  "bookingStatus": "Cancelled",
  "paymentStatus": "RefundDue",
  "grandTotalAmount": 10640.00,
  "paidAmount": 2000.00,
  "cancellationCharge": 0.00,
  "refundDueAmount": 2000.00,
  "balanceToCollect": 0.00,
  "inventoryReleased": true,
  "cancelledOnUtc": "2026-05-13T10:35:00Z",
  "statusHistoryId": "11111111-1111-1111-1111-111111111111",
  "snapshotId": "22222222-2222-2222-2222-222222222222",
  "rowVersion": "AAAAAAAAB9F="
}
```

Errors:

- `400`: missing reason, invalid status, inactive/missing policy, inventory release validation failure.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking not found.
- `409`: stale RowVersion or concurrent lifecycle mutation.

## GET `/api/v1/hotels/{hotelId}/bookings/no-show-candidates?date=2026-05-13`

Permission: `booking.no-show`

Response `200`:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "selectedDate": "2026-05-13",
  "items": [
    {
      "bookingId": "00000000-0000-0000-0000-000000000001",
      "bookingNumber": "BK-2026-000001",
      "guestName": "Raj Patel",
      "mobileNumber": "9876543210",
      "checkInDate": "2026-05-13",
      "checkoutDate": "2026-05-15",
      "expectedArrivalTime": "18:00:00",
      "paymentStatus": "Paid",
      "bookingStatus": "Confirmed",
      "paidAmount": 2000.00,
      "balanceAmount": 0.00,
      "rowVersion": "AAAAAAAAB9E="
    }
  ]
}
```

Candidate logic:

```sql
WHERE HotelId = @HotelId
  AND BookingStatus = 'Confirmed'
  AND CheckInDate <= @SelectedDate
  AND IsDeleted = 0
```

Implementation must also exclude bookings that have already checked in through assignment/check-in data when that data exists.

Errors:

- `400`: missing/invalid date.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.

## POST `/api/v1/bookings/{bookingId}/no-show-quote`

Permission: `booking.no-show`

Request:

```json
{
  "markedOnUtc": "2026-05-13T18:30:00Z",
  "remarks": "Guest did not arrive by cutoff."
}
```

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "bookingNumber": "BK-2026-000001",
  "guestName": "Raj Patel",
  "checkInDate": "2026-05-13",
  "checkoutDate": "2026-05-15",
  "bookingStatus": "Confirmed",
  "paymentStatus": "PartiallyPaid",
  "grandTotalAmount": 10000.00,
  "paidAmount": 2000.00,
  "noShowCharge": 5000.00,
  "refundDueAmount": 0.00,
  "balanceToCollect": 3000.00,
  "inventoryWillBeReleased": true,
  "policyId": 3,
  "policyName": "One night no-show charge",
  "rowVersion": "AAAAAAAAB9E=",
  "warnings": []
}
```

Errors:

- `400`: future check-in date, invalid status, missing/inactive policy.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking not found.

## POST `/api/v1/bookings/{bookingId}/mark-no-show`

Permission: `booking.no-show`

Request:

```json
{
  "rowVersion": "AAAAAAAAB9E=",
  "noShowReason": "Guest did not arrive",
  "noShowRemarks": "No answer on registered mobile."
}
```

Response `200`:

```json
{
  "bookingId": "00000000-0000-0000-0000-000000000000",
  "bookingNumber": "BK-2026-000001",
  "bookingStatus": "NoShow",
  "paymentStatus": "PartiallyPaid",
  "grandTotalAmount": 10000.00,
  "paidAmount": 2000.00,
  "noShowCharge": 5000.00,
  "refundDueAmount": 0.00,
  "balanceToCollect": 3000.00,
  "inventoryReleased": true,
  "markedOnUtc": "2026-05-13T18:35:00Z",
  "statusHistoryId": "11111111-1111-1111-1111-111111111111",
  "snapshotId": "22222222-2222-2222-2222-222222222222",
  "rowVersion": "AAAAAAAAB9F="
}
```

Errors:

- `400`: missing remarks/reason, future check-in date, invalid status, inventory release validation failure.
- `401`: unauthenticated.
- `403`: missing permission or hotel scope.
- `404`: booking not found.
- `409`: stale RowVersion or concurrent lifecycle mutation.

## Existing Booking List Presets

Cancelled:

```text
GET /api/v1/hotels/{hotelId}/bookings?dateType=Cancelled&bookingStatus=Cancelled&fromDate=2026-05-01&toDate=2026-05-31
```

No-show:

```text
GET /api/v1/hotels/{hotelId}/bookings?dateType=NoShow&bookingStatus=NoShow&fromDate=2026-05-01&toDate=2026-05-31
```

## OpenAPI Requirements

- Document all request/response DTOs.
- Document `400`, `401`, `403`, `404`, and `409` schemas.
- Document permissions per operation.
- Preserve mobile compatibility: no Angular-specific payload shapes or route-only behavior.
