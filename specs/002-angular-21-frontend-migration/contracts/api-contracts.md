# API Contracts — Angular 21 Frontend Migration

**Plan**: [plan.md](plan.md) | **Date**: 2026-05-01  
**Backend**: ASP.NET Core Web API (unchanged from `specs/001-hotel-booking-platform`)  
**Base URL**: `http://localhost:5000` (dev) / `https://api.atithisuite.com` (prod)  
**Content-Type**: `application/json`  
**Authentication**: `Authorization: Bearer <accessToken>` (attached by `auth.interceptor.ts`)

---

## Auth — `/api/auth`

### POST `/api/auth/register`

**Auth**: Public

**Request**:
```json
{
  "name": "Rahul Sharma",
  "email": "rahul@example.com",
  "password": "SecurePass@123",
  "role": "Customer"
}
```

**Response 201**:
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR...",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "email": "rahul@example.com",
  "name": "Rahul Sharma",
  "role": "Customer",
  "expiresIn": 900
}
```
*Sets `HttpOnly` refresh token cookie on response.*

**Response 400** (validation error):
```json
{
  "statusCode": 400,
  "message": "Validation failed",
  "errors": { "email": ["Email is already in use"] }
}
```

---

### POST `/api/auth/login`

**Auth**: Public

**Request**:
```json
{ "email": "rahul@example.com", "password": "SecurePass@123" }
```

**Response 200**:
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR...",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "email": "rahul@example.com",
  "name": "Rahul Sharma",
  "role": "Customer",
  "expiresIn": 900
}
```

**Response 401**: `{ "statusCode": 401, "message": "Invalid credentials" }`

---

### POST `/api/auth/refresh`

**Auth**: HttpOnly cookie (`refreshToken`)

**Request**: empty body (cookie sent automatically by browser)

**Response 200**:
```json
{ "accessToken": "eyJhbGciOiJIUzI1NiIsInR...", "expiresIn": 900 }
```
*Rotates refresh token cookie.*

**Response 401**: `{ "statusCode": 401, "message": "Refresh token invalid or expired" }`

---

### POST `/api/auth/logout`

**Auth**: Bearer

**Request**: empty body

**Response 204**: No content. Clears refresh token cookie.

---

## Hotels — `/api/hotels`

### GET `/api/hotels`

**Auth**: Public | **Query**: `?page=1&pageSize=20`

**Response 200**:
```json
{
  "items": [
    {
      "hotelId": "...",
      "name": "The Grand Mumbai",
      "city": "Mumbai",
      "state": "Maharashtra",
      "starRating": 4,
      "lowestPricePerNight": 4500.00,
      "thumbnailUrl": "https://...",
      "amenities": ["WiFi", "Pool", "Parking"],
      "isAvailable": true
    }
  ],
  "totalCount": 42,
  "page": 1,
  "pageSize": 20
}
```

---

### GET `/api/hotels/:id`

**Auth**: Public

**Response 200**:
```json
{
  "hotelId": "...",
  "name": "The Grand Mumbai",
  "description": "A luxury hotel in the heart of Mumbai.",
  "starRating": 4,
  "checkInTime": "14:00",
  "checkOutTime": "11:00",
  "address": {
    "addressLine1": "123 Marine Drive",
    "city": "Mumbai",
    "state": "Maharashtra",
    "pinCode": "400001",
    "country": "India"
  },
  "amenities": ["WiFi", "Pool", "Parking", "Gym"],
  "roomTypes": [ /* RoomType[] */ ],
  "reviews": [ /* Review[] */ ],
  "isActive": true,
  "ownerId": "..."
}
```

---

### POST `/api/hotels/search`

**Auth**: Public

**Request**:
```json
{
  "city": "Mumbai",
  "checkIn": "2026-06-01",
  "checkOut": "2026-06-05",
  "guestCount": 2
}
```

**Response 200**: Same shape as `GET /api/hotels` but filtered by availability. Executed via
Dapper `SearchHotels.sql`.

---

### POST `/api/hotels`

**Auth**: Owner

**Request**:
```json
{
  "name": "Sunset Retreat",
  "description": "Peaceful hotel near the beach.",
  "starRating": 3,
  "checkInTime": "13:00",
  "checkOutTime": "10:00",
  "address": {
    "addressLine1": "45 Beach Road",
    "city": "Goa",
    "state": "Goa",
    "pinCode": "403001"
  },
  "amenityIds": ["amenity-uuid-1", "amenity-uuid-2"]
}
```

**Response 201**: Created hotel object.

---

### PUT `/api/hotels/:id`

**Auth**: Owner (OwnerId check server-side)

**Request**: Same as POST with partial fields.

**Response 200**: Updated hotel object. **Response 403**: Not the owner.

---

### DELETE `/api/hotels/:id`

**Auth**: Owner (OwnerId check) | **Effect**: Soft-delete (`isActive = false`)

**Response 204**: No content. **Response 403**: Not the owner.

---

### GET `/api/hotels/:id/reviews`

**Auth**: Public | **Query**: `?page=1&pageSize=10`

**Response 200**:
```json
{
  "items": [
    {
      "reviewId": "...",
      "bookingId": "...",
      "customerId": "...",
      "customerName": "Priya Patel",
      "rating": 4,
      "comment": "Excellent stay, very clean rooms.",
      "createdAt": "2026-04-15T10:30:00Z"
    }
  ],
  "totalCount": 23,
  "page": 1,
  "pageSize": 10
}
```

---

### GET `/api/hotels/:id/bookings`

**Auth**: Owner (OwnerId check) | **Query**: `?status=Confirmed&from=2026-06-01&to=2026-06-30`

**Response 200**: `PagedResult<BookingSummary>`

---

## Rooms — `/api/rooms`

### GET `/api/rooms/:id/availability`

**Auth**: Public | **Query**: `?from=2026-06-01&days=30`

**Response 200**:
```json
[
  { "date": "2026-06-01", "isAvailable": true, "blockedByOwner": false },
  { "date": "2026-06-02", "isAvailable": false, "blockedByOwner": false }
]
```

---

### POST `/api/rooms/:id/block`

**Auth**: Owner (OwnerId check)

**Request**:
```json
{ "dates": ["2026-06-10", "2026-06-11"] }
```

**Response 204**: No content.

---

### POST `/api/hotels/:id/room-types`

**Auth**: Owner (OwnerId check)

**Request**:
```json
{
  "name": "Deluxe Sea View",
  "description": "King bed, sea-facing balcony.",
  "maxGuests": 2,
  "basePricePerNight": 8500.00,
  "imageUrls": ["https://cdn.example.com/room1.jpg"]
}
```

**Response 201**: Created `RoomType` object.

---

## Bookings — `/api/bookings`

### POST `/api/bookings`

**Auth**: Customer  
*Server calls `sp_CreateBooking` with `SERIALIZABLE` isolation.*

**Request**:
```json
{
  "roomTypeId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "checkIn": "2026-06-01",
  "checkOut": "2026-06-05",
  "guestCount": 2
}
```

**Response 201**:
```json
{
  "bookingId": "...",
  "bookingReference": "ATTH-20260601-00142",
  "hotelName": "The Grand Mumbai",
  "roomTypeName": "Deluxe Sea View",
  "checkIn": "2026-06-01",
  "checkOut": "2026-06-05",
  "totalNights": 4,
  "baseAmount": 34000.00,
  "gstRate": 0.18,
  "gstAmount": 6120.00,
  "totalAmount": 40120.00,
  "status": "Pending",
  "createdAt": "2026-05-01T08:00:00Z"
}
```

**Response 409**: `{ "statusCode": 409, "message": "Selected room is no longer available" }`

---

### GET `/api/bookings/my`

**Auth**: Customer | **Query**: `?page=1&pageSize=10&status=Confirmed`

**Response 200**: `PagedResult<BookingSummary>`

---

### GET `/api/bookings/:id`

**Auth**: Customer (ownership check)

**Response 200**: `BookingDetail` (includes `payment` field).

---

### PATCH `/api/bookings/:id/cancel`

**Auth**: Customer (ownership check)  
*24-hour cancellation policy enforced server-side.*

**Request**: empty body

**Response 200**: Updated `BookingDetail` with `status: "Cancelled"`.

**Response 400**: `{ "statusCode": 400, "message": "Cannot cancel within 24 hours of check-in" }`

---

## Reviews — `/api/reviews`

### POST `/api/reviews`

**Auth**: Customer (must have a completed booking at the hotel)

**Request**:
```json
{
  "bookingId": "...",
  "hotelId": "...",
  "rating": 5,
  "comment": "Wonderful experience, will visit again."
}
```

**Response 201**: Created `Review` object.

**Response 403**: `{ "statusCode": 403, "message": "Only guests who have stayed here can review" }`

---

## Admin — `/api/admin`

### GET `/api/admin/stats`

**Auth**: Admin

**Response 200**:
```json
{
  "totalUsers": 1250,
  "totalHotels": 47,
  "totalBookings": 3820,
  "activeBookings": 214,
  "totalRevenue": 18500000.00,
  "revenueThisMonth": 1200000.00
}
```

---

## Amenities — `/api/amenities`

### GET `/api/amenities`

**Auth**: Public

**Response 200**:
```json
[
  { "amenityId": "...", "name": "WiFi" },
  { "amenityId": "...", "name": "Pool" },
  { "amenityId": "...", "name": "Parking" }
]
```

---

## Error Response Shape

All error responses follow the same envelope:

```json
{
  "statusCode": 400,
  "message": "Human-readable summary",
  "errors": {
    "fieldName": ["Validation error detail"]
  }
}
```

The `errors` map is only present on 400 validation errors.

---

## Angular `HttpClient` Typed Call Examples

```typescript
// GET typed response
this.http.get<PagedResult<HotelSummary>>('/api/hotels', { params: { page: 1, pageSize: 20 } })

// POST typed response
this.http.post<BookingSummary>('/api/bookings', createRequest)

// PATCH with empty body
this.http.patch<BookingDetail>(`/api/bookings/${id}/cancel`, {})

// DELETE (no body, no response)
this.http.delete<void>(`/api/hotels/${id}`)
```
