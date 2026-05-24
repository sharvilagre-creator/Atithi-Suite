# Data Model — Angular 21 Frontend Migration

**Plan**: [plan.md](plan.md) | **Date**: 2026-05-01

> The SQL Server database schema is **unchanged** from the original platform design
> (see `specs/001-hotel-booking-platform/data-model.md`).  
> This file defines the **TypeScript interface layer** used exclusively by the Angular frontend
> to type all `HttpClient` calls, component inputs, and signal stores.

---

## TypeScript Interface Definitions

### 1. Auth

```typescript
// core/models/auth.model.ts

export interface AuthState {
  userId: string;
  email: string;
  name: string;
  role: 'Customer' | 'Owner' | 'Admin';
  accessToken: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  name: string;
  email: string;
  password: string;
  role: 'Customer' | 'Owner';
}

export interface AuthResponse {
  accessToken: string;
  userId: string;
  email: string;
  name: string;
  role: 'Customer' | 'Owner' | 'Admin';
  expiresIn: number; // seconds
}

export interface RefreshTokenResponse {
  accessToken: string;
  expiresIn: number;
}
```

### 2. Hotel

```typescript
// core/models/hotel.model.ts

export interface HotelAddress {
  addressLine1: string;
  addressLine2?: string;
  city: string;
  state: string;
  pinCode: string;
  country: string;
}

export interface HotelSummary {
  hotelId: string;
  name: string;
  city: string;
  state: string;
  starRating: 1 | 2 | 3 | 4 | 5;
  lowestPricePerNight: number;   // INR
  thumbnailUrl: string;
  amenities: string[];
  isAvailable: boolean;
}

export interface HotelDetail {
  hotelId: string;
  name: string;
  description: string;
  starRating: 1 | 2 | 3 | 4 | 5;
  checkInTime: string;           // HH:mm
  checkOutTime: string;
  address: HotelAddress;
  amenities: string[];
  roomTypes: RoomType[];
  reviews: Review[];             // loaded via @defer
  isActive: boolean;
  ownerId: string;
}

export interface CreateHotelRequest {
  name: string;
  description: string;
  starRating: number;
  checkInTime: string;
  checkOutTime: string;
  address: Omit<HotelAddress, 'country'> & { country?: string };
  amenityIds: string[];
}

export interface UpdateHotelRequest extends Partial<CreateHotelRequest> {}

export interface HotelSearchQuery {
  city: string;
  checkIn: string;               // ISO 8601 date (YYYY-MM-DD)
  checkOut: string;
  guestCount: number;
}

export interface HotelSearchResult {
  hotels: HotelSummary[];
  totalCount: number;
}
```

### 3. Room

```typescript
// core/models/room.model.ts

export interface RoomType {
  roomTypeId: string;
  hotelId: string;
  name: string;
  description: string;
  maxGuests: number;
  basePricePerNight: number;     // INR
  imageUrls: string[];
  isActive: boolean;
}

export interface RoomAvailability {
  date: string;                  // ISO 8601 date
  isAvailable: boolean;
  blockedByOwner: boolean;
}

export interface CreateRoomTypeRequest {
  hotelId: string;
  name: string;
  description: string;
  maxGuests: number;
  basePricePerNight: number;
  imageUrls?: string[];
}

export interface BlockDatesRequest {
  roomTypeId: string;
  dates: string[];               // ISO 8601 date array
}
```

### 4. Booking

```typescript
// core/models/booking.model.ts

export type BookingStatus = 'Pending' | 'Confirmed' | 'Cancelled' | 'Refunded';

export interface CreateBookingRequest {
  roomTypeId: string;
  checkIn: string;               // ISO 8601 date
  checkOut: string;
  guestCount: number;
}

export interface BookingDraft {
  hotelId: string;
  hotelName: string;
  roomTypeId: string;
  roomTypeName: string;
  checkIn: string;
  checkOut: string;
  guestCount: number;
  basePricePerNight: number;
}

export interface BookingSummary {
  bookingId: string;
  bookingReference: string;
  hotelName: string;
  roomTypeName: string;
  checkIn: string;
  checkOut: string;
  totalNights: number;
  baseAmount: number;
  gstRate: number;               // 0.12 or 0.18
  gstAmount: number;
  totalAmount: number;           // INR
  status: BookingStatus;
  createdAt: string;
}

export interface BookingDetail extends BookingSummary {
  guestCount: number;
  hotelId: string;
  customerId: string;
  payment?: PaymentInfo;
}

export interface PaymentInfo {
  paymentId: string;
  provider: string;
  transactionRef: string;
  amount: number;
  status: 'Pending' | 'Success' | 'Failed' | 'Refunded';
  paidAt?: string;
}
```

### 5. Review

```typescript
// core/models/review.model.ts

export type Rating = 1 | 2 | 3 | 4 | 5;

export interface Review {
  reviewId: string;
  bookingId: string;
  customerId: string;
  customerName: string;
  rating: Rating;
  comment: string;
  createdAt: string;
}

export interface CreateReviewRequest {
  bookingId: string;
  hotelId: string;
  rating: Rating;
  comment: string;
}
```

### 6. Shared / API Wrappers

```typescript
// core/models/api.model.ts

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface ApiError {
  statusCode: number;
  message: string;
  errors?: Record<string, string[]>;
}
```

---

## Signal Store Shape

```typescript
// core/auth/auth.service.ts (injectable signal store)

@Injectable({ providedIn: 'root' })
export class AuthService {
  readonly currentUser   = signal<AuthState | null>(null);
  readonly isAuthenticated = computed(() => this.currentUser() !== null);
  readonly isOwner         = computed(() => this.currentUser()?.role === 'Owner');
  readonly isAdmin         = computed(() => this.currentUser()?.role === 'Admin');
  readonly isCustomer      = computed(() => this.currentUser()?.role === 'Customer');
  readonly accessToken     = computed(() => this.currentUser()?.accessToken ?? null);
}
```

```typescript
// core/hotel-search/hotel-search.service.ts (injectable signal store)

@Injectable({ providedIn: 'root' })
export class HotelSearchService {
  readonly query   = signal<HotelSearchQuery | null>(null);
  readonly results = signal<HotelSummary[]>([]);
  readonly loading = signal(false);
  readonly error   = signal<string | null>(null);
}
```

```typescript
// core/booking/booking-draft.service.ts (injectable signal store)

@Injectable({ providedIn: 'root' })
export class BookingDraftService {
  readonly draft = signal<BookingDraft | null>(null);
}
```

---

## Entity Relationship (Frontend View)

```
AuthState (Signal)
  └── role → controls canActivate guards

HotelSearchQuery (Signal)
  └── triggers → HotelSummary[] results (Signal)

HotelDetail
  ├── roomTypes: RoomType[]   → @defer on idle
  └── reviews: Review[]       → @defer on viewport

BookingDraft (Signal)
  ├── links to RoomType
  └── resolves to CreateBookingRequest → POST /api/bookings

BookingSummary[]              → GET /api/bookings/my
BookingDetail                 → GET /api/bookings/:id
  └── payment: PaymentInfo
  └── eligibleForReview → CreateReviewRequest
```

---

## GST Calculation Rule (Frontend Display)

The Angular frontend mirrors the backend GST calculation for display purposes only.
Authoritative calculation is performed server-side.

```typescript
// shared/pipes/gst.pipe.ts
function computeGst(basePricePerNight: number): { rate: number; amount: number; total: number } {
  const rate = basePricePerNight < 7500 ? 0.12 : 0.18;
  const amount = basePricePerNight * rate;
  return { rate, amount, total: basePricePerNight + amount };
}
```
