# API Contract: Booking List and Booking View/Edit

Base path: `/api/v1`

All endpoints require authentication and hotel/property scope authorization. Permissions are evaluated server-side; Angular guards are usability only.

## GET /hotels/{hotelId}/bookings

Permission: `booking.list`

Returns paged operational bookings and summary cards for the same filtered dataset.

### Query Parameters

| Name | Type | Required | Notes |
|------|------|----------|-------|
| `dateType` | string | yes | `CheckIn`, `Checkout`, `Created`, `Stay`, `Cancelled`, `NoShow` |
| `fromDate` | date | yes | Inclusive |
| `toDate` | date | yes | Inclusive; for Stay range, booking overlaps stay window checkout-exclusively |
| `bookingStatus` | string | no | `Draft`, `PendingPayment`, `Hold`, `Confirmed`, `Cancelled`, `CheckedIn`, `CheckedOut`, `NoShow`, `Failed`, `Expired` |
| `paymentStatus` | string | no | `Unpaid`, `PartiallyPaid`, `Paid`, `RefundDue`, `Refunded`, `Failed` |
| `bookingSourceId` | int | no | Booking source filter |
| `bookingType` | string | no | Phone, Website, WalkIn, OTA, Corporate, etc. |
| `roomTypeId` | guid | no | Matches any active booking room line |
| `customerTypeId` | int | no | Customer/booker type |
| `search` | string | no | Booking number, guest name, mobile, email |
| `pageNumber` | int | no | Default 1 |
| `pageSize` | int | no | Default 25, max 100 |
| `sortBy` | string | no | Allowlisted fields only |
| `sortDirection` | string | no | `asc` or `desc` |

### Example

```http
GET /api/v1/hotels/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/bookings?dateType=CheckIn&fromDate=2026-05-01&toDate=2026-05-31&bookingStatus=Confirmed&paymentStatus=PartiallyPaid&pageNumber=1&pageSize=25
```

### 200 Response

```json
{
  "items": [
    {
      "bookingId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
      "bookingNumber": "BK-2026-000001",
      "primaryGuestName": "Raj Patel",
      "mobileNumber": "+919876543210",
      "email": "raj@example.com",
      "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      "hotelName": "Atithi Grand Pune",
      "checkInDate": "2026-05-10",
      "checkoutDate": "2026-05-12",
      "totalNights": 2,
      "roomSummary": "1 Deluxe Room",
      "roomTypeSummary": "Deluxe",
      "rooms": 1,
      "adults": 2,
      "children": 1,
      "infants": 0,
      "grandTotalAmount": 10640.00,
      "paidAmount": 2000.00,
      "balanceAmount": 8640.00,
      "refundDueAmount": 0.00,
      "bookingSourceId": 2,
      "bookingSourceName": "Front Desk",
      "bookingType": "Phone",
      "bookingStatus": "Confirmed",
      "paymentStatus": "PartiallyPaid",
      "sourceReferenceNumber": "FD-001",
      "specialRequest": "Late arrival",
      "createdOnUtc": "2026-05-01T10:20:00Z",
      "rowVersion": "AAAAAAAAB9E="
    }
  ],
  "summary": {
    "totalBookings": 128,
    "confirmed": 84,
    "checkedIn": 21,
    "cancelled": 7,
    "noShow": 2,
    "unpaid": 15,
    "partiallyPaid": 32,
    "totalRevenue": 1250000.00,
    "totalPaid": 1040000.00,
    "totalBalance": 210000.00
  },
  "pageNumber": 1,
  "pageSize": 25,
  "totalRecords": 128
}
```

### Errors

- `400 Bad Request`: invalid date range, date type, paging, sorting, or filter.
- `401 Unauthorized`: unauthenticated.
- `403 Forbidden`: lacks `booking.list` or hotel scope.

## GET /bookings/{bookingId}

Permission: `booking.view`

Returns the full booking detail for view and edit shells.

### 200 Response

```json
{
  "booking": {
    "bookingId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
    "bookingNumber": "BK-2026-000001",
    "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
    "hotelName": "Atithi Grand Pune",
    "bookingType": "Phone",
    "bookingSourceId": 2,
    "bookingSourceName": "Front Desk",
    "sourceReferenceNumber": "FD-001",
    "bookingStatus": "Confirmed",
    "paymentStatus": "PartiallyPaid",
    "primaryGuestName": "Raj Patel",
    "mobileNumber": "+919876543210",
    "email": "raj@example.com",
    "checkInDate": "2026-05-10",
    "checkoutDate": "2026-05-12",
    "totalNights": 2,
    "roomSummary": "1 Deluxe Room",
    "roomTypeSummary": "Deluxe",
    "roomNumberSummary": "109",
    "bedTypeSummary": "King",
    "rooms": 1,
    "adults": 2,
    "children": 1,
    "infants": 0,
    "subtotalAmount": 9000.00,
    "discountAmount": 0.00,
    "taxAmount": 1640.00,
    "grandTotalAmount": 10640.00,
    "paidAmount": 2000.00,
    "balanceAmount": 8640.00,
    "refundDueAmount": 0.00,
    "currencyCode": "INR",
    "expectedArrivalTime": "18:30",
    "specialRequest": "Late arrival",
    "remarks": "Call before arrival",
    "createdOnUtc": "2026-05-01T10:20:00Z",
    "lastModifiedOnUtc": "2026-05-01T12:30:00Z",
    "createdByName": "Front Desk",
    "folioStatus": "Open",
    "invoiceStatus": null,
    "hasOtaSource": false,
    "rowVersion": "AAAAAAAAB9E="
  },
  "customer": {
    "customerId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
    "customerTypeName": "Individual",
    "customerCode": "CUS-0001",
    "firstName": "Raj",
    "lastName": "Patel",
    "companyName": null,
    "mobileNumber": "+919876543210",
    "email": "raj@example.com",
    "taxRegistrationNumber": null,
    "billingName": "Raj Patel",
    "billingAddress": "Pune",
    "isVip": false,
    "isBlacklisted": false,
    "rowVersion": "AAAAAAAACAA="
  },
  "primaryGuest": {
    "guestId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
    "guestName": "Raj Patel",
    "mobileNumber": "+919876543210",
    "identityVerified": true
  },
  "guests": [],
  "roomLines": [],
  "dailyRates": [],
  "payments": [],
  "documents": [],
  "statusHistory": [],
  "permissions": {
    "canEdit": true,
    "canEditNotes": true,
    "canModifyStay": true,
    "canModifyRate": true,
    "canModifyRoomType": true,
    "canChangeRoom": false,
    "canAssignRoom": true,
    "canModifyGuest": true,
    "canEditGuestIdentity": true,
    "canModifyCustomer": true,
    "canCollectPayment": true,
    "canCheckIn": true,
    "canCheckout": false,
    "canCancel": true,
    "canMarkNoShow": true,
    "canPrintVoucher": false,
    "canSendConfirmation": false,
    "canViewFolio": true,
    "canViewInvoice": false,
    "canAddNote": true,
    "canViewHistory": true
  },
  "actions": [
    {
      "key": "modifyStay",
      "label": "Modify Stay",
      "visible": true,
      "enabled": true,
      "permissionCode": "booking.modify-stay",
      "targetTab": "stay"
    },
    {
      "key": "collectPayment",
      "label": "Collect Payment",
      "visible": true,
      "enabled": true,
      "permissionCode": "payment.collect",
      "targetRoute": "front-office/bookings/{bookingId}/payment"
    },
    {
      "key": "printVoucher",
      "label": "Print Voucher",
      "visible": true,
      "enabled": false,
      "reason": "Voucher printing is not enabled from Booking Edit yet.",
      "permissionCode": "booking.view",
      "targetRoute": "front-office/bookings/{bookingId}/view"
    }
  ]
}
```

### Errors

- `404 Not Found`: booking does not exist or is deleted and not visible.
- `403 Forbidden`: lacks booking scope or permission.

## PUT /bookings/{bookingId}/basic

Permission: `booking.edit`

Updates low-risk booking fields only.

### Request

```json
{
  "rowVersion": "AAAAAAAAB9E=",
  "sourceReferenceNumber": "FD-001",
  "specialRequest": "Late arrival",
  "remarks": "Call before arrival",
  "expectedArrivalTime": "18:30"
}
```

### 200 Response

Returns updated `BookingDetail`.

### Errors

- `400 Bad Request`: invalid fields, source reference duplicate, status disallows edit.
- `403 Forbidden`: lacks `booking.edit`.
- `404 Not Found`: booking not found.
- `409 Conflict`: stale RowVersion.

## PUT /bookings/{bookingId}/customer

Permission: `booking.modify-customer`

Updates customer/booker details allowed by booking status.

### Request

```json
{
  "bookingRowVersion": "AAAAAAAAB9E=",
  "customerRowVersion": "AAAAAAAACAA=",
  "customerTypeId": 1,
  "firstName": "Raj",
  "lastName": "Patel",
  "companyName": null,
  "mobileNumber": "+919876543210",
  "email": "raj@example.com",
  "taxRegistrationNumber": null,
  "billingName": "Raj Patel",
  "billingAddress": "Pune",
  "corporateCustomerId": null,
  "travelAgentId": null,
  "sourceReferenceNumber": "FD-001"
}
```

## PUT /bookings/{bookingId}/guests

Permission: `booking.modify-guest`

Replaces or patches booking guest assignments according to implementation choice, while enforcing primary guest rules.

### Request

```json
{
  "bookingRowVersion": "AAAAAAAAB9E=",
  "guests": [
    {
      "bookingGuestId": "ffffffff-ffff-ffff-ffff-ffffffffffff",
      "guestId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
      "guestTypeId": 1,
      "guestCategoryId": 1,
      "isPrimaryGuest": true,
      "identityVerified": true,
      "status": "Active",
      "firstName": "Raj",
      "lastName": "Patel",
      "gender": "Male",
      "dateOfBirth": "1990-01-01",
      "mobileNumber": "+919876543210",
      "email": "raj@example.com",
      "nationality": "Indian",
      "addressLine": "Pune",
      "preferences": "High floor",
      "remarks": null
    }
  ]
}
```

## POST /bookings/{bookingId}/modification-quote

Permission: `booking.modify-stay` and/or `booking.modify-rate`

MVP status: contract/design only unless explicitly implemented.

Checks availability and recalculates price for high-risk stay/room changes without mutation.

## POST /bookings/{bookingId}/apply-modification

Permission: `booking.modify-stay` and/or `booking.modify-rate`

MVP status: future. Must run in one transaction before enabling.

Required behavior:

1. Load booking with RowVersion.
2. Validate status allows modification.
3. Release old inventory where applicable.
4. Check and reserve new inventory.
5. Recalculate daily rates and totals.
6. Update payment status/refund due.
7. Insert history/audit rows.
8. Commit or rollback all changes.
