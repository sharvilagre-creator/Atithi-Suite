# Implementation Plan: Atithi Suite – Hotel Booking Platform

**Branch**: `001-hotel-booking-platform` | **Date**: 2026-04-26 | **Spec**: [spec.md](spec.md)  
**Input**: Feature specification from `/specs/001-hotel-booking-platform/spec.md`

---

## Summary

Full-stack hotel booking platform for the Indian market, supporting Hotel Owners, Customers, and
Admins. Owners create and manage hotels/rooms; customers search availability, book rooms, pay via
external gateway, and submit reviews; admins oversee the platform. Backend: ASP.NET Core Web API
(.NET 8) following Clean Architecture with an EF Core + Dapper hybrid; Frontend: Vue 3 + Pinia SPA.
SERIALIZABLE transactions prevent double-bookings; JWT + HttpOnly refresh-cookie rotation secures
sessions; Serilog + Polly provide observability and resilience.

---

## Technical Context

**Language/Version**: C# / .NET 8 (backend), JavaScript / Vue 3 (frontend)  
**Primary Dependencies**:
- Backend: ASP.NET Core Web API, Entity Framework Core, Dapper, SQL Server provider,
  JWT Bearer, BCrypt.Net-Next, Serilog, FluentValidation, Polly
- Frontend: Vue 3, Vue Router 4, Pinia, Tailwind CSS, Axios, Day.js, Vite

**Storage**: SQL Server (local dev) / Azure SQL (production)  
**Testing**: xUnit (backend), Vitest (frontend)  
**Target Platform**: Web (browser + Azure App Service + Azure Static Web Apps)  
**Project Type**: web-service + web-app (full-stack)  
**Performance Goals**:
- Search results < 2 seconds (SC-002)
- Booking completion < 5 minutes end-to-end (SC-001)
- Zero double-bookings under concurrent requests (SC-003)

**Constraints**:
- SERIALIZABLE isolation for all booking transactions
- HttpOnly, Secure, SameSite=Strict cookies for refresh tokens (no localStorage)
- BCrypt work factor ≥ 12
- JWT access token expiry ≤ 15 minutes
- All request DTOs validated via FluentValidation before service layer
- No inline SQL string interpolation — all Dapper SQL in embedded `.sql` files

**Scale/Scope**: 3+ concurrent owners, up to 10 hotels each, up to 50 rooms per hotel; Indian
market (INR, GST at 12% / 18% per FR-020)

---

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-evaluated after Phase 1 design.*

| # | Principle | Status | Evidence |
|---|-----------|--------|----------|
| I | **Clean Architecture** — 4-layer: Core, Application, Infrastructure, API | ✅ PASS | Four separate projects defined; entities in Core, services in Application, repositories in Infrastructure, controllers in API. EF entities never exposed in API responses — DTOs mandated. |
| II | **Hybrid Data Access** — EF Core for CRUD/GetById; Dapper for search, aggregations, stored procs; SQL in embedded `.sql` files via `SqlLoader`; `IDbConnectionFactory` for all Dapper connections | ✅ PASS | EF Core used for User/Hotel/Room/Booking mutations; Dapper used for `SearchHotels.sql`, `GetAvailability.sql`, `GetOwnerDashboard.sql`, `GetAdminStats.sql`, and `sp_CreateBooking`. `SqlLoader.Load(name)` pattern mandated; inline SQL prohibited. |
| III | **Security-First** — 15-min JWT, HttpOnly cookie, BCrypt ≥12, FluentValidation, SERIALIZABLE, CORS, HTTPS, rate limiting on auth/search/bookings | ✅ PASS | JWT expiry set to 15 min; refresh token cookie configured HttpOnly+Secure+SameSite=Strict with rotation; BCrypt work factor 12 in `JwtService`; `LoginRequestValidator`, `RegisterRequestValidator`, `BookingRequestValidator` defined; `sp_CreateBooking` uses SERIALIZABLE; CORS restricted to known origins; rate limiting applied to `/auth/login`, `/hotels/search`, `/bookings`. |
| IV | **Observability & Resilience** — Serilog + Seq, `UseSerilogRequestLogging()`, Polly WaitAndRetryAsync (3 retries, exponential back-off) on Dapper queries for `SqlException` + `TimeoutException` | ✅ PASS | Serilog configured in `Program.cs` with Console + Seq sinks; all Dapper repository methods wrapped in Polly retry policy registered in DI; request logging middleware enabled. |
| V | **Role-Based Authorization & Ownership** — `[Authorize(Roles="Owner/Admin/Customer")]`; OwnerId check on all owner mutations; Vue Router guards for `isOwner`/`isAdmin` | ✅ PASS | All owner endpoints carry `[Authorize(Roles = "Owner")]` with explicit `hotel.OwnerId == currentUserId` guard returning 403 on mismatch; admin endpoints carry `[Authorize(Roles = "Admin")]`; Vue Router `beforeEach` guard checks role from auth store. |
| VI | **Frontend Architecture** — Vue 3 Composition API, Pinia, single Axios instance in `api.js`, access token in Pinia memory only, `401` interceptor for silent refresh, lazy-loaded page routes | ✅ PASS | `src/services/api.js` is the only HTTP client; access token stored in `auth` store only; response interceptor retries on 401 via `/auth/refresh`; all page components loaded via `() => import(...)` in `router/index.js`. |

**Gate Result**: ✅ ALL PRINCIPLES SATISFIED — proceed to Phase 0.

---

## Project Structure

### Documentation (this feature)

```text
specs/001-hotel-booking-platform/
├── plan.md              ← This file
├── research.md          ← Phase 0 output
├── data-model.md        ← Phase 1 output
├── quickstart.md        ← Phase 1 output
├── contracts/
│   └── api-contracts.md ← Phase 1 output
└── tasks.md             ← Phase 2 output (/speckit.tasks — NOT created by /speckit.plan)
```

### Backend — Clean Architecture (4 projects)

```text
AtithiSuite.Core/
├── Entities/
│   ├── User.cs
│   ├── Role.cs
│   ├── UserRole.cs
│   ├── Hotel.cs
│   ├── HotelAddress.cs
│   ├── RoomType.cs
│   ├── Room.cs
│   ├── RoomAvailability.cs
│   ├── Booking.cs
│   ├── BookingRoom.cs
│   ├── Payment.cs
│   ├── Review.cs
│   ├── Amenity.cs
│   └── HotelAmenity.cs
└── Interfaces/
    ├── IUserRepository.cs
    ├── IHotelRepository.cs
    ├── IRoomRepository.cs
    ├── IBookingRepository.cs
    └── IRefreshTokenRepository.cs

AtithiSuite.Application/
├── DTOs/
│   ├── Auth/        (LoginRequest, RegisterRequest, AuthResponse, RefreshTokenResponse)
│   ├── Hotel/       (CreateHotelRequest, UpdateHotelRequest, HotelSummaryDto, HotelDetailDto, HotelSearchRequest)
│   ├── Room/        (CreateRoomTypeRequest, CreateRoomRequest, RoomTypeDto, RoomAvailabilityDto, BlockDatesRequest)
│   ├── Booking/     (CreateBookingRequest, BookingDto, BookingSummaryDto, CancelBookingRequest)
│   └── Review/      (CreateReviewRequest, ReviewDto)
├── Services/
│   ├── AuthService.cs
│   ├── HotelService.cs
│   ├── RoomService.cs
│   ├── BookingService.cs
│   ├── AvailabilityService.cs
│   └── ReviewService.cs
└── Validators/
    ├── LoginRequestValidator.cs
    ├── RegisterRequestValidator.cs
    └── BookingRequestValidator.cs

AtithiSuite.Infrastructure/
├── Data/
│   ├── AppDbContext.cs
│   └── Configurations/   (IEntityTypeConfiguration<T> per entity)
├── Persistence/
│   ├── DbConnectionFactory.cs
│   ├── SqlLoader.cs
│   └── Sql/
│       ├── Hotels/
│       │   └── SearchHotels.sql               (Build Action: EmbeddedResource)
│       ├── Rooms/
│       │   ├── GetAvailability.sql            (Build Action: EmbeddedResource)
│       │   └── GenerateAvailability.sql       (Build Action: EmbeddedResource)
│       └── Bookings/
│           ├── GetOwnerDashboard.sql          (Build Action: EmbeddedResource)
│           └── GetAdminStats.sql             (Build Action: EmbeddedResource)
├── Repositories/
│   ├── UserRepository.cs
│   ├── HotelRepository.cs
│   ├── RoomRepository.cs
│   └── BookingRepository.cs
├── Auth/
│   └── JwtService.cs
└── DependencyInjection.cs

AtithiSuite.API/
├── Controllers/
│   ├── AuthController.cs
│   ├── HotelsController.cs
│   ├── RoomsController.cs
│   ├── BookingsController.cs
│   ├── PaymentsController.cs
│   ├── ReviewsController.cs
│   └── AdminController.cs
├── Middleware/
│   └── ExceptionMiddleware.cs
├── Filters/
│   └── ValidationFilter.cs
├── Program.cs
└── appsettings.json
```

### Frontend — Vue 3

```text
frontend/
├── src/
│   ├── layouts/
│   │   ├── PublicLayout.vue
│   │   ├── AuthLayout.vue
│   │   ├── OwnerLayout.vue
│   │   └── AdminLayout.vue
│   ├── pages/
│   │   ├── Home.vue
│   │   ├── HotelSearch.vue
│   │   ├── HotelDetails.vue
│   │   ├── Booking.vue
│   │   ├── auth/
│   │   │   ├── Login.vue
│   │   │   └── Register.vue
│   │   ├── owner/
│   │   │   ├── Dashboard.vue
│   │   │   ├── Hotels.vue
│   │   │   ├── Rooms.vue
│   │   │   └── Bookings.vue
│   │   └── admin/
│   │       └── PlatformOverview.vue
│   ├── components/
│   │   ├── AvailabilityCalendar.vue
│   │   ├── HotelCard.vue
│   │   ├── RoomCard.vue
│   │   └── BookingSummary.vue
│   ├── stores/
│   │   ├── auth.js
│   │   ├── hotel.js
│   │   └── booking.js
│   ├── services/
│   │   ├── api.js            ← Single Axios instance; 401 interceptor for silent refresh
│   │   ├── authService.js
│   │   ├── hotelService.js
│   │   └── bookingService.js
│   └── router/
│       └── index.js          ← Lazy-loaded routes + role guards
├── index.html
├── vite.config.js
├── tailwind.config.js
└── package.json
```

**Structure Decision**: Full-stack split (Option 2). Backend follows mandatory 4-layer Clean
Architecture per Constitution Principle I. Frontend is a separate Vite/Vue 3 SPA per Principle VI.

---

## Phase 0: Research

> All NEEDS CLARIFICATION items resolved before Phase 1 design.

See [research.md](research.md) for full citations.

### Decision Log

| Decision | Chosen | Rationale | Alternatives Considered |
|----------|--------|-----------|------------------------|
| ORM strategy | EF Core (CRUD) + Dapper (reads) | Constitution II is non-negotiable; EF safety for mutations, Dapper performance for complex queries | Pure EF Core — LINQ translation limitations on multi-table availability queries; Pure Dapper — loses change-tracking safety for mutations |
| SQL file loading | `SqlLoader` with `EmbeddedResource` | Prevents inline SQL injection risk; keeps SQL version-controlled alongside C#; Constitution II mandates this | Inline strings — prohibited by Constitution; external files copied to output — fragile in publish |
| Booking concurrency | `sp_CreateBooking` stored proc with `SERIALIZABLE` isolation + row-level locking | Only mechanism that prevents phantom reads and overbooking under concurrent transactions per Constitution III | Optimistic concurrency — insufficient for booking (read-modify-write requires pessimistic locking at SERIALIZABLE) |
| Refresh token storage | HttpOnly, Secure, SameSite=Strict cookie; rotated on every use | Constitution III non-negotiable; XSS-proof, CSRF-mitigated by SameSite=Strict | localStorage/sessionStorage — prohibited by Constitution |
| Resilience | Polly `WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)))` | Constitution IV mandated; handles transient SQL errors without cascading failures | No retry — single SQL timeout drops the request; custom retry loop — reinvents Polly |
| Frontend routing | Vue Router 4 lazy-loaded pages + `beforeEach` role guard | Constitution VI mandated; reduces initial bundle; prevents unauthorised navigation | Eager loading — larger initial bundle; per-component guards — inconsistent enforcement |
| GST calculation | 12% for base price < ₹7,500/night; 18% for ≥ ₹7,500/night | FR-020 explicit requirement; Indian GST slab rules | Single flat rate — non-compliant |
| Availability pre-generation | Bulk Dapper insert of 365 `RoomAvailability` rows on room creation | Constitution workflow rule 5; ensures availability data exists for search from day zero | On-demand generation — requires complex calendar UI logic and increases search query complexity |

---

## Phase 1: Data Model

See [data-model.md](data-model.md) for the full ERD and field-level details.

### SQL Server Schema — 15 Tables

```sql
-- Core identity
Users         (UserId PK, Name, Email UNIQUE, PasswordHash, IsActive, CreatedAt)
Roles         (RoleId PK, RoleName UNIQUE)
UserRoles     (UserId FK, RoleId FK, PK composite)
RefreshTokens (TokenId PK, UserId FK, Token, ExpiresAt, Revoked, CreatedAt)

-- Hotel supply
Hotels        (HotelId PK, OwnerId FK→Users, Name, Description, StarRating, CheckInTime,
               CheckOutTime, IsActive, CreatedAt)
HotelAddresses(AddressId PK, HotelId FK UNIQUE, AddressLine1, AddressLine2, City,
               State, PinCode, Country, Latitude, Longitude)
Amenities     (AmenityId PK, Name UNIQUE)
HotelAmenities(HotelId FK, AmenityId FK, PK composite)

-- Room supply
RoomTypes     (RoomTypeId PK, HotelId FK, Name, Description, MaxGuests, BasePricePerNight,
               IsActive)
Rooms         (RoomId PK, RoomTypeId FK, RoomNumber, IsActive)
RoomAvailability (AvailabilityId PK, RoomId FK, Date, IsAvailable, BlockedByOwner)
  INDEX: IX_RoomAvailability_RoomId_Date (RoomId, Date) UNIQUE

-- Booking flow
Bookings      (BookingId PK, CustomerId FK→Users, HotelId FK, CheckIn, CheckOut,
               TotalNights, BaseAmount, GstRate, GstAmount, TotalAmount,
               Status [Pending|Confirmed|Cancelled|Refunded], CreatedAt)
BookingRooms  (BookingRoomId PK, BookingId FK, RoomId FK, RoomTypeId FK)
Payments      (PaymentId PK, BookingId FK UNIQUE, Provider, TransactionRef, Amount,
               Status [Pending|Success|Failed|Refunded], PaidAt)

-- Post-stay
Reviews       (ReviewId PK, BookingId FK UNIQUE, CustomerId FK→Users, HotelId FK,
               Rating TINYINT CHECK(1..5), Comment NVARCHAR(1000), CreatedAt)
```

### Key Relationships

- `Users` 1→N `Hotels` (via `OwnerId`)
- `Hotels` 1→1 `HotelAddresses`
- `Hotels` N→N `Amenities` (via `HotelAmenities`)
- `Hotels` 1→N `RoomTypes` 1→N `Rooms` 1→N `RoomAvailability`
- `Users` 1→N `Bookings` (CustomerID); `Hotels` 1→N `Bookings`
- `Bookings` 1→N `BookingRooms` N→1 `Rooms`
- `Bookings` 1→1 `Payments`
- `Bookings` 1→0..1 `Reviews`

### Performance Indexes

```sql
IX_RoomAvailability_RoomId_Date  ON RoomAvailability (RoomId, Date)          -- UNIQUE; availability lookup
IX_Hotels_City_IsActive          ON HotelAddresses (City) INCLUDE (HotelId)  -- city search filter
IX_Bookings_CustomerId           ON Bookings (CustomerId)                     -- "My Bookings"
IX_Bookings_HotelId_Status       ON Bookings (HotelId, Status)               -- owner dashboard aggregation
```

---

## Phase 1: API Contracts

See [contracts/api-contracts.md](contracts/api-contracts.md) for full request/response schemas.

### REST Endpoints

#### Auth — `/api/auth`

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| POST | `/register` | Public | Register new user (Customer or Owner) |
| POST | `/login` | Public | Authenticate; returns JWT + sets refresh cookie |
| POST | `/refresh` | Cookie | Rotate refresh token; returns new JWT |
| POST | `/logout` | Bearer | Revoke refresh token; clear cookie |

#### Hotels — `/api/hotels`

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| GET | `/` | Public | List active hotels (paginated) |
| GET | `/{id}` | Public | Hotel details with amenities, room types, reviews |
| POST | `/` | Owner | Create hotel |
| PUT | `/{id}` | Owner | Update hotel (OwnerId check) |
| DELETE | `/{id}` | Owner | Deactivate hotel (OwnerId check) |
| POST | `/search` | Public | Search by city, dates, guests (Dapper) |
| GET | `/{id}/rooms` | Owner | List all rooms for hotel (OwnerId check) |
| GET | `/{id}/reviews` | Public | Paginated reviews for hotel |
| GET | `/{id}/bookings` | Owner | Upcoming bookings for hotel (OwnerId check) |

#### Rooms — `/api/rooms`

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| GET | `/{id}/availability` | Public | 30-day availability calendar for a room |
| POST | `/{id}/block` | Owner | Block specific dates (OwnerId check) |

#### Bookings — `/api/bookings`

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| POST | `/` | Customer | Create booking (calls sp_CreateBooking, SERIALIZABLE) |
| GET | `/my` | Customer | List customer's own bookings |
| GET | `/{id}` | Customer | Booking detail (ownership check) |
| PATCH | `/{id}/cancel` | Customer | Cancel booking (24h policy enforced) |

#### Payments — `/api/payments`

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| POST | `/initiate` | Customer | Initiate payment session with gateway |
| POST | `/confirm` | Customer | Confirm payment webhook; update booking status |

#### Reviews — `/api/reviews`

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| POST | `/` | Customer | Submit post-stay review (one per booking; booking must be Confirmed + past check-out) |

#### Admin — `/api/admin`

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| GET | `/stats` | Admin | Platform-wide totals (users, hotels, bookings, revenue) |
| GET | `/users` | Admin | All registered users (paginated) |
| PATCH | `/hotels/{id}/deactivate` | Admin | Deactivate any hotel |
| PATCH | `/users/{id}/deactivate` | Admin | Deactivate any user account |

---

## Development Phases

Phases follow the mandatory dependency order from Constitution Development Workflow.

### Phase 1 — Database Setup
**Scope**: Schema, indexes, stored procedures, seed data  
**Stories**: Prerequisite for all  
**Deliverables**:
- `CREATE TABLE` scripts for all 15 tables
- 4 performance indexes
- `sp_CreateBooking` stored procedure (SERIALIZABLE isolation, row-level locking, overbooking check)
- Seed data: 3 roles (Admin, Owner, Customer), 1 admin user, sample amenities

### Phase 2 — Backend Solution Setup
**Scope**: .NET 8 solution structure, project references, NuGet packages  
**Stories**: Prerequisite for all backend phases  
**Deliverables**:
- `AtithiSuite.sln` with 4 projects + correct references (Core ← Application ← Infrastructure ← API)
- NuGet packages: EF Core, Dapper, SqlClient, JWT Bearer, BCrypt.Net-Next, Serilog, FluentValidation, Polly
- `AppDbContext` with all entity configurations
- `DependencyInjection.cs` registrations in Infrastructure
- `Program.cs` composition root (Serilog, CORS, JWT, rate limiting, FluentValidation, Polly)

### Phase 3 — Authentication (US3)
**Scope**: Registration, login, JWT issuance, refresh token rotation, logout  
**Stories**: US3  
**Deliverables**:
- `AuthService` with BCrypt (factor 12) + JWT (15-min expiry) + refresh token rotation
- `JwtService` (sign/validate/extract claims)
- `IRefreshTokenRepository` + `UserRepository` (EF Core)
- `AuthController` (POST /register, /login, /refresh, /logout)
- `LoginRequestValidator`, `RegisterRequestValidator` (FluentValidation)
- HttpOnly cookie middleware configuration

### Phase 4 — Hotel & Room CRUD (US2)
**Scope**: Owner creates/updates hotels, defines room types, adds rooms, triggers 365-day availability pre-generation  
**Stories**: US2  
**Deliverables**:
- `HotelService`, `RoomService` with OwnerId ownership guard
- `IHotelRepository` (EF Core CRUD), `IRoomRepository` (EF Core mutations + Dapper availability)
- `HotelsController` (POST /, PUT /{id}, DELETE /{id}, GET /{id}/rooms, GET /{id}/bookings)
- `GenerateAvailability.sql` — bulk Dapper insert of 365 rows on room creation
- `RoomsController` (POST /{id}/block)
- DTO validators for hotel/room create/update

### Phase 5 — Search & Availability (US1 partial)
**Scope**: Hotel search by city/dates/guests, availability calendar  
**Stories**: US1 (partial — search and browse)  
**Deliverables**:
- `SearchHotels.sql` — multi-table join filtered by city, date range, guest capacity, IsActive
- `GetAvailability.sql` — 30-day calendar for a room
- `AvailabilityService` wrapping both queries with Polly retry
- `HotelsController` GET / (list), GET /{id} (detail), POST /search
- `RoomsController` GET /{id}/availability

### Phase 6 — Booking Flow (US1 complete)
**Scope**: Create booking, GST calculation, payment initiation/confirmation, cancellation (24h policy)  
**Stories**: US1, US4  
**Deliverables**:
- `sp_CreateBooking` invocation via Dapper with SERIALIZABLE isolation
- `BookingService` with GST logic (12% / 18% per FR-020) and 24h cancellation guard
- `IBookingRepository` (EF Core for status updates; Dapper for `sp_CreateBooking`)
- `BookingsController` (POST /, GET /my, GET /{id}, PATCH /{id}/cancel)
- `PaymentsController` (POST /initiate, POST /confirm)
- `BookingRequestValidator`

### Phase 7 — Reviews (US5)
**Scope**: Post-stay review submission, one-per-booking guard, public display  
**Stories**: US5  
**Deliverables**:
- `ReviewService` with eligibility check (booking Confirmed + CheckOut in past + no prior review)
- `ReviewsController` (POST /)
- `HotelsController` GET /{id}/reviews (paginated Dapper query)

### Phase 8 — Dashboards (US6, US7)
**Scope**: Owner revenue/occupancy dashboard; admin platform overview and user/hotel management  
**Stories**: US6, US7  
**Deliverables**:
- `GetOwnerDashboard.sql` — per-hotel last-30-days bookings count, revenue, occupancy
- `GetAdminStats.sql` — platform-wide aggregations
- `AdminController` (GET /stats, GET /users, PATCH /hotels/{id}/deactivate, PATCH /users/{id}/deactivate)

### Phase 9 — Frontend (All US)
**Scope**: Vue 3 SPA with all pages, Pinia stores, Axios service layer, Vue Router with role guards  
**Stories**: All  
**Deliverables**:
- Vite project setup with Tailwind CSS, Vue Router 4, Pinia, Axios, Day.js
- `api.js` Axios instance with Bearer header injection + 401 silent-refresh interceptor
- Auth store (`auth.js`) holding access token in memory only
- All page components (lazy-loaded): Home, HotelSearch, HotelDetails, Booking, Login, Register,
  owner/Dashboard, owner/Hotels, owner/Rooms, owner/Bookings, admin/PlatformOverview
- `AvailabilityCalendar.vue` component (Day.js rendering)
- `BookingSummary.vue` with GST breakdown
- Vue Router guards: `isOwner`, `isAdmin`

### Phase 10 — Deployment
**Scope**: Azure App Service (API) + Azure Static Web Apps (frontend) + Azure SQL  
**Stories**: N/A — operational  
**Deliverables**:
- `appsettings.Production.json` with Azure SQL connection string + Seq endpoint
- GitHub Actions workflow: build → test → publish → deploy
- Azure App Service deployment slot
- Azure Static Web Apps configuration (`staticwebapp.config.json`)
- CORS production origins locked down

---

## Complexity Tracking

> No Constitution Check violations. No additional complexity entries required.

All four architectural layers are mandated by Constitution Principle I and are necessary for
the multi-role, multi-tenant, transactional nature of a hotel booking platform. The Repository
pattern is required by Principle II (Dapper/EF Core split with interface in Core).
