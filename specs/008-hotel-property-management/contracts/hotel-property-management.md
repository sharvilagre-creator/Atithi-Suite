# Contract: Hotel Property Management

## Navigation and Angular Routes

Add Property Management > Hotels / Properties for authorized Admin, Owner, and Manager users when backend authorization allows property setup access.

Admin routes:

```text
/admin/property/hotels
/admin/property/hotels/add
/admin/property/hotels/:id/edit
/admin/property/hotels/:id/view
/admin/property/hotels/:id/media
/admin/property/hotels/:id/amenities
/admin/property/hotels/:id/staff
```

Owner routes may reuse the same feature under owner scope:

```text
/owner/property/hotels
/owner/property/hotels/add
/owner/property/hotels/:id/edit
/owner/property/hotels/:id/view
/owner/property/hotels/:id/media
/owner/property/hotels/:id/amenities
/owner/property/hotels/:id/staff
```

Add Hotel MVP tab order:

1. Basic Details
2. Address & Contact
3. Operations & Policy
4. Billing & Tax
5. Number Sequences
6. Amenities & Media
7. Review & Save

Edit Hotel section order:

1. Basic Details
2. Addresses
3. Contacts
4. Operations
5. Booking Policy
6. Billing Settings
7. Tax Registrations
8. Number Sequences
9. Amenities
10. Media
11. Notifications
12. Integrations
13. Departments
14. Staff Access

The shell should reuse the Amenities Master/Room Setup interaction pattern: setup navigation, dense filterable lists, pager, empty state, toast feedback, and unsaved changes guard.

## Common API Rules

Base route:

```text
/api/v1/property/hotels
```

Authorization:

- Admin may manage all hotels.
- Owner may manage owned hotels.
- Manager may manage assigned hotels when policy allows.
- Staff access changes require Admin, Owner, or Manager permission with property scope.
- Angular guards and menu visibility are not security boundaries; backend authorization is authoritative.

Paged response:

```json
{
  "items": [],
  "totalCount": 0,
  "page": 1,
  "size": 20,
  "pageSize": 20
}
```

Validation error response:

```json
{
  "message": "Hotel code 'HTL001' already exists.",
  "errors": {
    "hotelCode": ["Hotel Code must be unique."]
  }
}
```

## Hotel List

```text
GET /api/v1/property/hotels?page={page}&size={size}&search={search}&ownerId={ownerId}&propertyTypeId={propertyTypeId}&city={city}&status={status}&isDefaultHotel={isDefaultHotel}&starRating={starRating}&sort={sort}
```

List row:

```json
{
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "hotelCode": "HTL001",
  "hotelName": "Sunshine Grand",
  "propertyType": "Hotel",
  "starRating": 4,
  "city": "Pune",
  "primaryPhone": "+91 9876543210",
  "primaryEmail": "reservations@example.com",
  "defaultCurrencyCode": "INR",
  "status": "Active",
  "isDefaultHotel": true,
  "createdOnUtc": "2026-05-03T12:30:00Z"
}
```

Rules:

- Search covers hotel code and hotel name.
- Do not return duplicate user-facing fields such as `name`, `isActive`, or `createdAt` in this contract.

## Add Hotel Wizard

```text
POST /api/v1/property/hotels
```

Request shape:

```json
{
  "saveMode": "Draft",
  "hotel": {
    "hotelCode": "HTL001",
    "hotelName": "Sunshine Grand",
    "legalName": "Sunshine Hotels Pvt Ltd",
    "propertyTypeId": 1,
    "starRating": 4,
    "establishedYear": 2015,
    "description": "Business hotel near city center",
    "defaultCurrencyCode": "INR",
    "timeZoneCode": "Asia/Kolkata",
    "defaultLanguageCode": "en-IN",
    "isDefaultHotel": false,
    "displayOrder": 0,
    "status": "Draft",
    "remarks": "Internal setup notes"
  },
  "address": {
    "addressType": "Physical",
    "addressLine1": "Street / Building",
    "addressLine2": "Area / Locality",
    "landmark": "Near Railway Station",
    "city": "Pune",
    "state": "Maharashtra",
    "country": "India",
    "postalCode": "411001",
    "latitude": 18.52043,
    "longitude": 73.856743,
    "mapUrl": "https://maps.example.com",
    "isPrimary": true,
    "status": "Active"
  },
  "contacts": {
    "primaryPhone": "+91 9876543210",
    "primaryEmail": "reservations@example.com",
    "reservationEmail": "bookings@example.com",
    "whatsAppNumber": "+91 9876543210",
    "websiteUrl": "https://hotel.example.com",
    "contactPersonName": "Front Desk Manager"
  },
  "operationalSettings": {
    "defaultCheckInTime": "14:00",
    "defaultCheckoutTime": "11:00",
    "minimumBookingNights": 1,
    "maximumBookingNights": 30,
    "advanceBookingDays": 365,
    "sameDayBookingAllowed": true,
    "autoRoomAssignment": true,
    "overbookingAllowed": false,
    "housekeepingRequiredBeforeCheckIn": true,
    "defaultRoomStatusOnCheckout": "Dirty"
  },
  "bookingPolicy": {
    "idProofRequired": true,
    "idProofRequiredAt": "CheckIn",
    "minimumGuestAge": 18,
    "childrenAllowed": true,
    "childAgeLimit": 12,
    "petsAllowed": false,
    "smokingAllowed": false,
    "unmarriedCouplesAllowed": true,
    "localIdAllowed": true
  },
  "billingSettings": {
    "defaultPaymentMethodId": 1,
    "taxApplicable": true,
    "defaultTaxProfileId": 1,
    "advancePaymentRequired": false,
    "defaultAdvancePercentage": null,
    "allowPayAtHotel": true,
    "allowOnlinePayment": true,
    "allowPartialPayment": false,
    "invoiceFooterText": "Thank you for staying with us",
    "receiptFooterText": "Payment received with thanks"
  },
  "taxRegistrations": [
    {
      "taxRegistrationType": "GST",
      "taxRegistrationNumber": "27ABCDE1234F1Z5",
      "legalBillingName": "Sunshine Hotels Pvt Ltd",
      "placeOfSupply": "Maharashtra",
      "stateCode": "27",
      "isDefault": true,
      "status": "Active"
    }
  ],
  "numberSequences": [
    {
      "sequenceType": "Booking",
      "prefix": "BK",
      "startingNumber": 1,
      "currentNumber": 0,
      "numberLength": 6,
      "resetFrequency": "Yearly"
    },
    {
      "sequenceType": "Invoice",
      "prefix": "INV",
      "startingNumber": 1,
      "currentNumber": 0,
      "numberLength": 6,
      "resetFrequency": "Yearly"
    }
  ],
  "amenityIds": [1, 2, 3]
}
```

Response:

```json
{
  "hotelId": "00000000-0000-0000-0000-000000000000",
  "hotelCode": "HTL001",
  "status": "Draft",
  "recommendedNextStep": {
    "label": "Room Type Master",
    "route": "/admin/property/room-types?hotelId=00000000-0000-0000-0000-000000000000"
  }
}
```

Save modes:

```text
Draft
Activate
AddRooms
AddRoomTypes
```

Validation:

- `hotelCode`, `hotelName`, `propertyTypeId`, `defaultCurrencyCode`, `timeZoneCode`, `defaultLanguageCode`, `status`, address line 1, city, state, country, postal code, primary phone, primary email, default check-in/out, minimum booking nights, same-day booking allowed, overbooking allowed, housekeeping required, ID proof required, minimum guest age, tax applicable, payment flags, Booking sequence, and Invoice sequence follow spec required rules.
- `hotelCode` conflict returns `409`.
- Invalid payload returns `400` or `422` with field errors.

## View and Edit Hotel

```text
GET /api/v1/property/hotels/{hotelId}
PUT /api/v1/property/hotels/{hotelId}/basic-details
PUT /api/v1/property/hotels/{hotelId}/addresses
PUT /api/v1/property/hotels/{hotelId}/contacts
PUT /api/v1/property/hotels/{hotelId}/operational-settings
PUT /api/v1/property/hotels/{hotelId}/booking-policy
PUT /api/v1/property/hotels/{hotelId}/billing-settings
PUT /api/v1/property/hotels/{hotelId}/tax-registrations
PUT /api/v1/property/hotels/{hotelId}/number-sequences
PUT /api/v1/property/hotels/{hotelId}/amenities
PUT /api/v1/property/hotels/{hotelId}/notification-settings
PUT /api/v1/property/hotels/{hotelId}/integration-settings
PUT /api/v1/property/hotels/{hotelId}/departments
PUT /api/v1/property/hotels/{hotelId}/staff-access
```

Rules:

- Section saves validate only the target section plus cross-section rules needed for consistency.
- Audit/system fields may be included in View Hotel but not in Add Hotel request fields.
- Raw integration secrets are never returned.

## Hotel Actions

```text
POST   /api/v1/property/hotels/{hotelId}/activate
POST   /api/v1/property/hotels/{hotelId}/inactivate
POST   /api/v1/property/hotels/{hotelId}/set-default
DELETE /api/v1/property/hotels/{hotelId}
```

Rules:

- Activate requires MVP activation fields.
- Inactivate and delete are soft state changes unless a later administrative process defines archival behavior.
- Set default clears the previous default in the same applicable owner/scope.

## Media

```text
GET    /api/v1/property/hotels/{hotelId}/media
POST   /api/v1/property/hotels/{hotelId}/media
PUT    /api/v1/property/hotels/{hotelId}/media/{assetId}
DELETE /api/v1/property/hotels/{hotelId}/media/{assetId}
POST   /api/v1/property/hotels/{hotelId}/media/{assetId}/primary
```

Upload uses multipart form data:

| Field | Rule |
|-------|------|
| `file` | Required jpg, jpeg, png, or webp |
| `assetType` | Required |
| `altText` | Optional |
| `displayOrder` | Optional |
| `isPrimary` | Optional |
| `status` | Optional; defaults Active |

Limits:

- Logo files: 2 MB.
- Gallery images: 5 MB each.
- Gallery limit: 20.

## Lookups

```text
GET /api/v1/property/lookups/property-types
GET /api/v1/property/lookups/currencies
GET /api/v1/property/lookups/time-zones
GET /api/v1/property/lookups/languages
GET /api/v1/property/lookups/payment-methods
GET /api/v1/property/lookups/tax-profiles
GET /api/v1/property/lookups/cancellation-policies
GET /api/v1/property/lookups/no-show-policies
GET /api/v1/property/lookups/amenities?level=Hotel
GET /api/v1/property/hotels/{hotelId}/departments/options
GET /api/v1/property/users/options?hotelId={hotelId}
```

Lookup item:

```json
{
  "id": "1",
  "code": "HOTEL",
  "name": "Hotel",
  "status": "Active"
}
```

## OpenAPI Requirements

Swagger/OpenAPI must include:

- Request and response schemas for all endpoints.
- Bearer authentication requirement.
- `400`, `401`, `403`, `404`, `409`, and `422` responses where applicable.
- Multipart schema for media upload.
- Notes that mobile clients may consume the same contracts.
- No raw secret fields in response examples.
