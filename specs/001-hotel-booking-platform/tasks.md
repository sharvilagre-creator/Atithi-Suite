---
description: "Task list for Atithi Suite – Hotel Booking Platform"
---

# Tasks: Atithi Suite – Hotel Booking Platform

**Input**: Design documents from `specs/001-hotel-booking-platform/`
**Prerequisites**: plan.md ✅, spec.md ✅, quickstart.md ✅
**Branch**: `001-hotel-booking-platform`
**Generated**: 2026-04-26

**Tests**: Not requested — test tasks are omitted. Add `/speckit.tasks --tdd` to generate xUnit/Vitest tasks.

**Organization**: Tasks are grouped by user story phase. Each phase is an independently deployable increment.

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Can run in parallel (different files, no blocking dependencies)
- **[Story]**: User story this task belongs to (US1–US7 from spec.md)
- Setup / Foundational phases carry no story label

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Solution scaffold, NuGet packages, frontend scaffold, database creation.

- [x] T001 Create .NET solution: `dotnet new sln -n atithi-suite` in repo root
- [x] T002 Scaffold `AtithiSuite.Core` classlib: `dotnet new classlib -n AtithiSuite.Core -o src/AtithiSuite.Core`
- [x] T003 [P] Scaffold `AtithiSuite.Application` classlib: `dotnet new classlib -n AtithiSuite.Application -o src/AtithiSuite.Application`
- [x] T004 [P] Scaffold `AtithiSuite.Infrastructure` classlib: `dotnet new classlib -n AtithiSuite.Infrastructure -o src/AtithiSuite.Infrastructure`
- [x] T005 [P] Scaffold `AtithiSuite.API` Web API: `dotnet new webapi -n AtithiSuite.API -o src/AtithiSuite.API`
- [x] T006 Add all 4 projects to solution and wire project references (Core←Application, Core←Infrastructure, Application←Infrastructure, Application←API, Infrastructure←API)
- [x] T007 Add NuGet packages to `AtithiSuite.Infrastructure`: `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Tools`, `Dapper`, `Microsoft.Data.SqlClient`, `BCrypt.Net-Next`, `Polly`, `Polly.Extensions.Http`
- [x] T008 [P] Add NuGet packages to `AtithiSuite.API`: `Microsoft.AspNetCore.Authentication.JwtBearer`, `FluentValidation.AspNetCore`, `Serilog.AspNetCore`, `Serilog.Sinks.Console`, `Serilog.Sinks.Seq`, `Swashbuckle.AspNetCore`
- [x] T009 Scaffold Vue 3 frontend: `npm create vite@latest frontend -- --template vue` then `npm install vue-router@4 pinia axios dayjs` and `npm install -D tailwindcss postcss autoprefixer` in `frontend/`
- [x] T010 Configure Tailwind CSS: run `npx tailwindcss init -p`, update `frontend/tailwind.config.js` content paths, add `@tailwind base/components/utilities` to `frontend/src/style.css`
- [x] T011 Create SQL Server database `AtithiSuite` and run schema DDL for all 15 tables in dependency order (Users, Roles, UserRoles, RefreshTokens, Hotels, HotelAddresses, Amenities, HotelAmenities, RoomTypes, Rooms, RoomAvailability, Bookings, BookingRooms, Payments, Reviews)
- [x] T012 Create all 4 performance indexes: `IX_RoomAvailability_RoomId_Date`, `IX_Hotels_City_IsActive`, `IX_Bookings_CustomerId`, `IX_Bookings_HotelId_Status`
- [x] T013 Seed reference data: INSERT Admin/Owner/Customer roles; INSERT 8 standard amenities (WiFi, Parking, Swimming Pool, Gym, Restaurant, Room Service, AC, Spa)
- [x] T014 Create stored procedures `sp_CheckRoomTypeAvailability` and `sp_CreateBooking` (SERIALIZABLE isolation, overbooking-safe) in `AtithiSuite` database

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core domain layer, EF Core context, Dapper infrastructure, DI registration, and `Program.cs`. No user story can begin until this phase is complete.

**⚠️ CRITICAL**: All tasks in this phase MUST complete before Phase 3 begins.

- [x] T015 Create all 14 domain entities in `src/AtithiSuite.Core/Entities/`: `User.cs`, `Role.cs`, `UserRole.cs`, `Hotel.cs`, `HotelAddress.cs`, `RoomType.cs`, `Room.cs`, `RoomAvailability.cs`, `Booking.cs`, `BookingRoom.cs`, `Payment.cs`, `Review.cs`, `Amenity.cs`, `HotelAmenity.cs`
- [x] T016 [P] Create repository interfaces in `src/AtithiSuite.Core/Interfaces/`: `IUserRepository.cs`, `IHotelRepository.cs`, `IRoomRepository.cs`, `IBookingRepository.cs`, `IRefreshTokenRepository.cs`
- [x] T017 Create `AppDbContext` in `src/AtithiSuite.Infrastructure/Data/AppDbContext.cs` with all 15 DbSets, composite keys (`UserRole`, `HotelAmenity`, `RoomAvailability`), fluent API relationships (Hotel→Owner, BookingRoom→Booking/Room, Review unique index on BookingId)
- [x] T018 [P] Create EF Fluent API configurations in `src/AtithiSuite.Infrastructure/Data/Configurations/`: `UserConfiguration.cs`, `HotelConfiguration.cs`, `BookingConfiguration.cs`
- [x] T019 Create `IDbConnectionFactory` interface and `SqlConnectionFactory` implementation in `src/AtithiSuite.Infrastructure/Persistence/DbConnectionFactory.cs`
- [x] T020 [P] Create `SqlLoader` in `src/AtithiSuite.Infrastructure/Persistence/SqlLoader.cs` — loads embedded `.sql` resources via `Assembly.GetManifestResourceStream`
- [x] T021 Create embedded SQL file directory structure: `src/AtithiSuite.Infrastructure/Persistence/Sql/Hotels/`, `Rooms/`, `Bookings/` — add placeholder `.sql` files with `Build Action = EmbeddedResource` in `.csproj`
- [x] T022 Create `DependencyInjection.cs` in `src/AtithiSuite.Infrastructure/` — register `AppDbContext` (EF Core), `SqlConnectionFactory` (singleton), Polly `WaitAndRetryAsync` policy (3 retries, exponential back-off on `SqlException`+`TimeoutException`), and all repository scoped services
- [x] T023 Configure `src/AtithiSuite.API/appsettings.json` with `ConnectionStrings:Default`, `Jwt` section (Key, Issuer, Audience, AccessTokenMinutes=15, RefreshTokenDays=7), and `Serilog:SeqUrl`
- [x] T024 Wire `Program.cs` in `src/AtithiSuite.API/`: Serilog bootstrap logger → `AddInfrastructure` → JWT bearer auth → `AddAuthorization` → `AddControllers` + `AddEndpointsApiExplorer` + `AddSwaggerGen` → CORS policy `VueDev` (origin `http://localhost:5173`, credentials) → middleware pipeline (`UseSerilogRequestLogging`, `UseCors`, `UseSwagger`, `UseAuthentication`, `UseAuthorization`, `MapControllers`)
- [x] T025 Create `ExceptionMiddleware.cs` in `src/AtithiSuite.API/Middleware/` — catch unhandled exceptions, return RFC 7807 `ProblemDetails` JSON, log via Serilog
- [x] T026 [P] Create `ValidationFilter.cs` in `src/AtithiSuite.API/Filters/` — reject requests with invalid FluentValidation results before controller action executes
- [x] T027 Configure Vite proxy in `frontend/vite.config.js` — proxy `/api` to `http://localhost:5000` for local dev
- [x] T028 Create single Axios instance in `frontend/src/services/api.js` with `baseURL`, `withCredentials: true`, request interceptor (attach Bearer token from auth store), response interceptor (silent refresh on 401 via `/auth/refresh`, logout on refresh failure)
- [x] T029 [P] Create Pinia `auth` store in `frontend/src/stores/auth.js` — state: `token`, `user`, `roles`; getters: `isLoggedIn`, `isOwner`, `isAdmin`, `isCustomer`; actions: `setToken`, `setUser`, `logout`

**Checkpoint**: Foundation ready — user story phases can now begin.

---

## Phase 3: User Story 3 – Authentication (Priority: P3)

**Goal**: Any visitor can register and log in. Sessions persist silently. Logout invalidates the session.

**Independent Test**: Register a new Customer account → login → verify token is in memory → close/reopen browser → make an authenticated request (session auto-renews) → logout → confirm next request returns 401.

- [x] T030 [US3] Create Auth DTOs in `src/AtithiSuite.Application/DTOs/Auth/`: `RegisterRequest.cs`, `LoginRequest.cs`, `AuthResponse.cs` (accessToken + user info), `RefreshTokenResponse.cs`
- [x] T031 [US3] Create `LoginRequestValidator.cs` and `RegisterRequestValidator.cs` in `src/AtithiSuite.Application/Validators/` — email format, password min 8 chars, role enum validation
- [x] T032 [US3] Create `IAuthService` interface and `AuthService.cs` in `src/AtithiSuite.Application/Services/` — methods: `RegisterAsync`, `LoginAsync` (BCrypt verify, issue JWT + refresh token), `RefreshAsync` (validate token, rotate), `RevokeTokenAsync`
- [x] T033 [US3] Create `IJwtService` interface and `JwtService.cs` in `src/AtithiSuite.Infrastructure/Auth/` — `GenerateJwtToken` (15-min HS256 with UserId + Email + Role claims), `GenerateRefreshToken` (64-byte CSPRNG base64)
- [x] T034 [US3] Create `RefreshTokenRepository.cs` in `src/AtithiSuite.Infrastructure/Repositories/` implementing `IRefreshTokenRepository` — EF Core CRUD for `RefreshTokens` table
- [x] T035 [US3] Create `UserRepository.cs` in `src/AtithiSuite.Infrastructure/Repositories/` implementing `IUserRepository` — EF Core: `GetByEmailAsync`, `CreateAsync`, `GetByIdAsync`, `GetRolesAsync`
- [x] T036 [US3] Register `IJwtService`, `IAuthService`, `IUserRepository`, `IRefreshTokenRepository` in `DependencyInjection.cs` in `src/AtithiSuite.Infrastructure/`
- [x] T037 [US3] Create `AuthController.cs` in `src/AtithiSuite.API/Controllers/` — `POST /api/v1/auth/register`, `POST /api/v1/auth/login` (set HttpOnly refresh cookie), `POST /api/v1/auth/refresh` (read cookie, rotate, set new cookie), `POST /api/v1/auth/logout` (`[Authorize]`, revoke token, delete cookie)
- [x] T038 [P] [US3] Create `frontend/src/pages/auth/Register.vue` — form: firstName, lastName, email, password, role selector (Customer/Owner); submit via `authService.register`; on success redirect to login
- [x] T039 [P] [US3] Create `frontend/src/pages/auth/Login.vue` — form: email, password; submit via `authService.login`; on success store token + user in auth store; redirect to role home (`/owner/dashboard` or `/`)
- [x] T040 [US3] Create `frontend/src/services/authService.js` — `register(data)`, `login(data)`, `logout()` calling the Axios instance in `api.js`
- [x] T041 [US3] Create Vue Router in `frontend/src/router/index.js` — define all routes with lazy imports; add `beforeEach` guard: redirect to `/login` if `requiresAuth` and not logged in; redirect to `/` if role mismatch
- [x] T042 [US3] Create layout components `frontend/src/layouts/PublicLayout.vue`, `AuthLayout.vue`, `OwnerLayout.vue`, `AdminLayout.vue` — navigation bars with role-appropriate links and logout button
- [x] T043 [US3] Wire Pinia and Vue Router into `frontend/src/main.js`; mount app with `createPinia()` and router

---

## Phase 4: User Story 2 – Hotel & Room Setup (Priority: P2)

**Goal**: An Owner can create hotels, define room types, add physical rooms, and block dates.

**Independent Test**: Login as Owner → create hotel with address + amenities → add room type (Deluxe Double, 2 guests, ₹4,000/night) → add 3 physical rooms → verify all 3 rooms have 365-day availability rows → block 3 dates on room 1 → confirm those dates are blocked.

- [x] T044 [US2] Create Hotel DTOs in `src/AtithiSuite.Application/DTOs/Hotel/`: `CreateHotelRequest.cs`, `UpdateHotelRequest.cs`, `HotelSummaryDto.cs`, `HotelDetailDto.cs`
- [x] T045 [P] [US2] Create Room DTOs in `src/AtithiSuite.Application/DTOs/Room/`: `CreateRoomTypeRequest.cs`, `CreateRoomRequest.cs`, `RoomTypeDto.cs`, `BlockDatesRequest.cs`
- [x] T046 [US2] Create `IHotelService` interface and `HotelService.cs` in `src/AtithiSuite.Application/Services/` — `CreateAsync`, `UpdateAsync`, `DeactivateAsync`, `GetByIdAsync`, `GetByOwnerAsync`; enforce `OwnerId == currentUserId` on mutations
- [x] T047 [P] [US2] Create `IRoomService` interface and `RoomService.cs` in `src/AtithiSuite.Application/Services/` — `CreateRoomTypeAsync`, `CreateRoomAsync` (triggers availability generation), `BlockDatesAsync`, `GetRoomTypesAsync`
- [x] T048 [US2] Create `HotelRepository.cs` in `src/AtithiSuite.Infrastructure/Repositories/` — EF Core: `CreateAsync`, `UpdateAsync`, `DeleteAsync`, `GetByIdAsync` (with Address include); Dapper `SearchAsync` (delegates to `SearchHotels.sql`)
- [x] T049 [P] [US2] Create `RoomRepository.cs` in `src/AtithiSuite.Infrastructure/Repositories/` — EF Core: `CreateRoomTypeAsync`, `CreateRoomAsync`, `GetRoomTypesByHotelAsync`; Dapper: `GenerateAvailabilityAsync` (bulk 365-row insert via `GenerateAvailability.sql`), `BlockDatesAsync`
- [x] T050 [US2] Create `src/AtithiSuite.Infrastructure/Persistence/Sql/Rooms/GenerateAvailability.sql` — `INSERT INTO RoomAvailability (RoomId, Date, IsAvailable, BlockedByOwner) VALUES (@RoomId, @Date, 1, 0)` — mark as `EmbeddedResource`
- [x] T051 [P] [US2] Create `HotelsController.cs` in `src/AtithiSuite.API/Controllers/` — `POST /api/v1/hotels` `[Authorize(Roles="Owner")]`, `PUT /api/v1/hotels/{id}` (ownership check), `DELETE /api/v1/hotels/{id}` (ownership check), `GET /api/v1/hotels/{id}`, `POST /api/v1/hotels/{id}/rooms` (room type + room creation)
- [x] T052 [P] [US2] Create `RoomsController.cs` in `src/AtithiSuite.API/Controllers/` — `POST /api/v1/rooms/{id}/block` `[Authorize(Roles="Owner")]` (ownership verified via hotel), `GET /api/v1/hotels/{id}/rooms` (public)
- [x] T053 [US2] Create `frontend/src/pages/owner/Hotels.vue` — list owner's hotels; "Add Hotel" form (name, description, star rating, check-in/out time, address fields, amenity checkboxes); edit/deactivate actions
- [x] T054 [P] [US2] Create `frontend/src/pages/owner/Rooms.vue` — list room types for selected hotel; "Add Room Type" form; "Add Physical Room" form; per-room availability calendar (owner mode — click to block/unblock dates)
- [x] T055 [P] [US2] Create `frontend/src/components/AvailabilityCalendar.vue` — month grid with prev/next navigation; color-coded cells (available=green, booked=red, blocked=yellow, selected=blue); owner mode: click toggles blocked; customer mode: emits `date-selected`
- [x] T056 [US2] Create `frontend/src/services/hotelService.js` — `createHotel`, `updateHotel`, `getMyHotels`, `addRoomType`, `addRoom`, `blockDates`

---

## Phase 5: User Story 1 – Search & Booking Flow (Priority: P1)

**Goal**: Customer searches hotels, views details, creates a booking, pays, and sees Confirmed status.

**Independent Test**: Login as Customer → search "Mumbai" 3 nights 2 adults → select a hotel → choose room type → create booking (status=Pending) → hit payment confirm endpoint → verify booking status=Confirmed, room dates IsAvailable=false in DB, booking appears in "My Bookings".

- [x] T057 [US1] Create `src/AtithiSuite.Infrastructure/Persistence/Sql/Hotels/SearchHotels.sql` — multi-table JOIN across Hotels, HotelAddresses, RoomTypes, Rooms, RoomAvailability with `NOT EXISTS` availability filter and `HAVING COUNT >= @RoomCount`; mark as `EmbeddedResource`
- [x] T058 [US1] Create Booking DTOs in `src/AtithiSuite.Application/DTOs/Booking/`: `CreateBookingRequest.cs`, `BookingDto.cs`, `BookingSummaryDto.cs`; create `HotelSearchRequest.cs` in `DTOs/Hotel/`
- [x] T059 [US1] Create `BookingRequestValidator.cs` in `src/AtithiSuite.Application/Validators/` — validate CheckIn < CheckOut, CheckIn ≥ today, Adults ≥ 1, RoomTypeId not empty
- [x] T060 [US1] Add `SearchAsync(HotelSearchRequest)` to `IHotelRepository` and implement in `HotelRepository.cs` using Dapper + Polly retry + `SearchHotels.sql`
- [x] T061 [US1] Create `IAvailabilityService` and `AvailabilityService.cs` in `src/AtithiSuite.Application/Services/` — `GetRoomAvailabilityAsync(roomId, year, month)` delegates to Dapper `GetAvailability.sql`
- [x] T062 [US1] Create `src/AtithiSuite.Infrastructure/Persistence/Sql/Rooms/GetAvailability.sql` — return date + status (available/booked/blocked) for a room in a given month; mark as `EmbeddedResource`
- [x] T063 [US1] Create `IBookingService` and `BookingService.cs` in `src/AtithiSuite.Application/Services/` — `CreateAsync` (GST calculation: 12% if base < ₹7500, else 18%; call `sp_CreateBooking`), `ConfirmAsync` (called after payment webhook), `CancelAsync` (enforce 24-hour policy, free room dates), `GetMyBookingsAsync`, `GetByIdAsync`
- [x] T064 [US1] Create `BookingRepository.cs` in `src/AtithiSuite.Infrastructure/Repositories/` — EF Core: `CreateAsync`, `GetByIdAsync`, `UpdateStatusAsync`; Dapper: `GetByCustomerAsync`, `GetDashboardAsync`
- [x] T065 [P] [US1] Create `HotelsController.cs` search endpoint: `POST /api/v1/hotels/search` (public) calling `HotelService.SearchAsync`; `GET /api/v1/hotels/{id}/rooms` (public)
- [x] T066 [P] [US1] Create `BookingsController.cs` in `src/AtithiSuite.API/Controllers/` — `POST /api/v1/bookings` `[Authorize(Roles="Customer")]`, `GET /api/v1/bookings/my` `[Authorize]`, `GET /api/v1/bookings/{id}` `[Authorize]`, `PATCH /api/v1/bookings/{id}/cancel` `[Authorize]`
- [x] T067 [US1] Create Payment DTOs in `src/AtithiSuite.Application/DTOs/Booking/`: `InitiatePaymentRequest.cs`, `ConfirmPaymentRequest.cs`, `PaymentDto.cs`; create `PaymentsController.cs` in `src/AtithiSuite.API/Controllers/` — `POST /api/v1/payments/initiate` (create gateway order), `POST /api/v1/payments/confirm` (verify webhook signature, update booking status to Confirmed)
- [x] T068 [US1] Create `frontend/src/pages/HotelSearch.vue` — search form (city, check-in, check-out, guests, rooms); trigger `hotelService.search`; render results as `HotelCard` components
- [x] T069 [P] [US1] Create `frontend/src/components/HotelCard.vue` — hotel name, city, star rating, min price, available room type count; click navigates to `/hotels/:id`
- [x] T070 [P] [US1] Create `frontend/src/pages/HotelDetails.vue` — hotel info, address, amenities, room type listing with `RoomCard` components; display reviews + average rating at bottom
- [x] T071 [P] [US1] Create `frontend/src/components/RoomCard.vue` — room type name, max guests, base price + GST breakdown; "Book" button; embed `AvailabilityCalendar` in customer mode
- [x] T072 [US1] Create `frontend/src/pages/Booking.vue` (route: `/booking`, `requiresAuth`) — booking summary (`BookingSummary` component), date range, GST breakdown, total amount, "Proceed to Payment" button; poll or redirect for payment confirmation
- [x] T073 [P] [US1] Create `frontend/src/components/BookingSummary.vue` — hotel name, room type, dates, base amount, GST rate, GST amount, total amount
- [x] T074 [US1] Create Pinia `booking` store in `frontend/src/stores/booking.js` — state: `selectedRoom`, `checkIn`, `checkOut`, `currentBooking`; actions: `createBooking`, `confirmPayment`, `cancelBooking`
- [x] T075 [P] [US1] Create `frontend/src/services/bookingService.js` — `searchHotels`, `createBooking`, `initiatePayment`, `confirmPayment`, `cancelBooking`
- [x] T076 [US1] Create `frontend/src/pages/Home.vue` — hero section with search form; featured hotel cards; links to register/login for unauthenticated visitors

---

## Phase 6: User Story 4 – Customer Booking Management (Priority: P4)

**Goal**: Customer views all their bookings and can cancel eligible ones.

**Independent Test**: Login as Customer with ≥1 confirmed booking → navigate to My Bookings → verify booking shown with correct hotel, dates, amount, status → cancel a booking 24+ hours before check-in → verify status=Cancelled → attempt to cancel a booking <24 hours before check-in → verify rejection message.

- [x] T077 [US4] Create `frontend/src/pages/Booking.vue` "My Bookings" tab (or separate route `/bookings/my`) — list all customer bookings from `bookingService.getMyBookings`; show hotel name, dates, rooms, status badge, total amount
- [x] T078 [US4] Add booking detail view within the Bookings page — expandable row or modal showing full `BookingDto` including room type, GST breakdown, payment status
- [x] T079 [US4] Add "Cancel Booking" button on eligible bookings (status=Confirmed, checkIn > 24h from now) — call `bookingService.cancelBooking`; update store and list on success; show policy message on rejection
- [x] T080 [US4] Add `GET /api/v1/hotels/{hotelId}/bookings` endpoint to `HotelsController.cs` `[Authorize(Roles="Owner")]` — returns bookings for a hotel the owner owns (for owner bookings list page)

---

## Phase 7: User Story 5 – Post-Stay Reviews (Priority: P5)

**Goal**: Customer with completed confirmed stay submits a 1–5 star review; reviews appear on hotel page.

**Independent Test**: Seed a completed confirmed booking → login as Customer → submit 4-star review with comment → verify review appears on `/hotels/:id` page with correct rating → attempt second review on same booking → verify rejection.

- [x] T081 [US5] Create Review DTOs in `src/AtithiSuite.Application/DTOs/Review/`: `CreateReviewRequest.cs` (bookingId, rating 1–5, optional comment ≤1000 chars), `ReviewDto.cs`
- [x] T082 [US5] Create `IReviewService` and `ReviewService.cs` in `src/AtithiSuite.Application/Services/` — `CreateAsync`: verify booking is Confirmed + check-out date in past + no existing review; save review; `GetByHotelAsync`: return reviews + average rating
- [x] T083 [US5] Create `ReviewsController.cs` in `src/AtithiSuite.API/Controllers/` — `POST /api/v1/reviews` `[Authorize(Roles="Customer")]`; `GET /api/v1/hotels/{id}/reviews` (public, returns reviews list + average rating)
- [x] T084 [US5] Add reviews section to `frontend/src/pages/HotelDetails.vue` — display average star rating (e.g. ★ 4.2 / 5), list of individual reviews (reviewer first name, rating, comment, date); for eligible customers show "Write a Review" form inline
- [x] T085 [P] [US5] Add review form component — star rating selector (1–5 click), text area for comment, submit button; handle success (review appears immediately) and duplicate error

---

## Phase 8: User Story 6 – Owner Dashboard (Priority: P6)

**Goal**: Owner sees per-hotel revenue, booking counts, and occupancy for the last 30 days.

**Independent Test**: Login as Owner with ≥1 confirmed booking → open `/owner/dashboard` → verify hotel card shows correct TotalBookings, TotalRevenue, OccupancyLast30Days figures → open `/owner/bookings` → verify upcoming bookings listed.

- [x] T086 [US6] Create `src/AtithiSuite.Infrastructure/Persistence/Sql/Bookings/GetOwnerDashboard.sql` — aggregate per-hotel: `COUNT(DISTINCT BookingId)`, `SUM(TotalAmount WHERE Status=Confirmed)`, `AVG(IsAvailable)` for rooms in last 30 days; mark as `EmbeddedResource`
- [x] T087 [US6] Add `GetDashboardAsync(ownerId)` to `BookingRepository.cs` — Dapper + Polly via `GetOwnerDashboard.sql`; return `List<HotelStatsDto>`
- [x] T088 [US6] Create `OwnerDashboardDto.cs` and `HotelStatsDto.cs` in `src/AtithiSuite.Application/DTOs/Booking/`; add `GetOwnerDashboardAsync` to `IBookingService` / `BookingService.cs`
- [x] T089 [US6] Add `GET /api/v1/owner/dashboard` endpoint — `[Authorize(Roles="Owner")]` returns `OwnerDashboardDto`
- [x] T090 [US6] Create `frontend/src/pages/owner/Dashboard.vue` — for each hotel: card with hotel name, total bookings badge, total revenue (₹), occupancy % bar; refresh button; link to bookings list
- [x] T091 [P] [US6] Create `frontend/src/pages/owner/Bookings.vue` — list all bookings across owner's hotels; columns: booking ID, guest name, hotel, room, check-in, check-out, status; filter by status; paginated

---

## Phase 9: User Story 7 – Admin Panel (Priority: P7)

**Goal**: Admin views platform stats and can deactivate users or hotels.

**Independent Test**: Login as Admin → open `/admin/overview` → verify platform stats (total users, hotels, bookings, revenue) → deactivate a test hotel → confirm it disappears from customer search → deactivate a test user → confirm that user cannot log in.

- [x] T092 [US7] Create `src/AtithiSuite.Infrastructure/Persistence/Sql/Bookings/GetAdminStats.sql` — platform totals: total users, total active hotels, total bookings, total confirmed revenue; mark as `EmbeddedResource`
- [x] T093 [US7] Add `GetAdminStatsAsync` to `BookingRepository.cs` using Dapper + `GetAdminStats.sql`; create `AdminStatsDto.cs` in `src/AtithiSuite.Application/DTOs/`
- [x] T094 [US7] Create `AdminController.cs` in `src/AtithiSuite.API/Controllers/` — all endpoints `[Authorize(Roles="Admin")]`: `GET /api/v1/admin/stats`, `GET /api/v1/admin/users` (paged), `PATCH /api/v1/admin/hotels/{id}/deactivate`, `PATCH /api/v1/admin/users/{id}/deactivate`
- [x] T095 [US7] Add `DeactivateHotelAsync(hotelId)` to `HotelService` and `DeactivateUserAsync(userId)` to `UserRepository` — set `IsActive = false` via EF Core
- [x] T096 [US7] Create `frontend/src/pages/admin/PlatformOverview.vue` — stat cards (total users, hotels, bookings, revenue); hotel list table with deactivate button; user list table with deactivate button; confirmation modal before each deactivation

---

## Phase 10: Polish & Cross-Cutting Concerns

**Purpose**: Rate limiting, CORS hardening, error pages, env config for production.

- [x] T097 Add rate limiting middleware to `Program.cs` — limit `/api/v1/auth/login` to 10 requests/minute per IP; `/api/v1/hotels/search` to 60/minute; `/api/v1/bookings` POST to 20/minute (use `Microsoft.AspNetCore.RateLimiting`)
- [x] T098 Update CORS in `Program.cs` for production — restrict `AllowedOrigins` to `VITE_API_URL` value; remove wildcard; read from `appsettings.Production.json`
- [x] T099 [P] Add `appsettings.Production.json` to `src/AtithiSuite.API/` — override `ConnectionStrings:Default` and `Jwt:Key` placeholders; document Azure App Service env var override pattern
- [x] T100 [P] Create `.env.production` in `frontend/` — set `VITE_API_URL=https://api.atithisuite.com/api/v1`
- [x] T101 Create Swagger configuration with JWT bearer scheme in `Program.cs` (`AddSecurityDefinition` + `AddSecurityRequirement`) so protected endpoints can be tested from Swagger UI
- [x] T102 [P] Add `frontend/src/pages/NotFound.vue` (404) and wire `{ path: '/:pathMatch(.*)*', component: NotFound }` in router
- [x] T103 Validate all `.sql` files have `<EmbeddedResource>` build action in `AtithiSuite.Infrastructure.csproj` — run a smoke test of `SqlLoader.Load` for each file name at startup or in a unit test
- [x] T104 [P] Run `dotnet publish src/AtithiSuite.API -c Release -o ./publish` and verify clean build with no warnings
- [x] T105 [P] Run `npm run build` in `frontend/` and verify `dist/` output is clean

---

## Dependencies

```
Phase 1 (Setup)
  └→ Phase 2 (Foundation)
        └→ Phase 3 (US3 – Auth)      [can start as soon as Phase 2 completes]
        └→ Phase 4 (US2 – Hotels)    [can start as soon as Phase 2 completes; runs in parallel with Phase 3]
              └→ Phase 5 (US1 – Booking)   [requires Phase 3 auth + Phase 4 hotels/rooms]
                    └→ Phase 6 (US4 – My Bookings)  [requires Phase 5 bookings to exist]
                    └→ Phase 7 (US5 – Reviews)      [requires Phase 5 completed bookings]
                    └→ Phase 8 (US6 – Dashboard)    [requires Phase 5 bookings + Phase 4 hotels]
                    └→ Phase 9 (US7 – Admin)        [requires Phase 5 bookings + Phase 4 hotels]
Phases 6–9 can run in parallel once Phase 5 is complete.
Phase 10 (Polish) runs last.
```

## Parallel Execution Examples

**Per Story Parallelism:**

| Phase | Tasks that can run in parallel |
|-------|-------------------------------|
| Phase 2 Foundation | T015+T016 (entities + interfaces), T019+T020 (DbConnectionFactory + SqlLoader), T025+T026 (ExceptionMiddleware + ValidationFilter), T028+T029 (api.js + auth store) |
| Phase 3 Auth | T030+T031 (DTOs + validators), T038+T039 (Register.vue + Login.vue) |
| Phase 4 Hotels | T044+T045 (Hotel DTOs + Room DTOs), T046+T047 (HotelService + RoomService), T048+T049 (HotelRepo + RoomRepo), T051+T052 (HotelsController + RoomsController), T053+T054 (Hotels.vue + Rooms.vue) |
| Phase 5 Booking | T065+T066+T067 (search endpoint + BookingsController + PaymentsController), T068+T069+T070+T071 (Search page + HotelCard + HotelDetails + RoomCard) |
| Phases 6-9 | All four phases can execute in parallel once Phase 5 is complete |

## Implementation Strategy

**MVP Scope (Phase 1 → 5 only)**:
Delivering Phases 1–5 produces a fully functional hotel booking platform:
- Owners can create hotels and rooms ✅
- Customers can register, search, book, and pay ✅
- Zero double-bookings guaranteed ✅

**Incremental Delivery**:
1. Phases 1–2: Infrastructure only (no visible features)
2. +Phase 3: Working login/logout flow
3. +Phase 4: Owners can manage hotels and rooms
4. +Phase 5: End-to-end booking journey ← **MVP complete**
5. +Phase 6: Customer booking history
6. +Phase 7: Post-stay reviews
7. +Phase 8: Owner revenue dashboard
8. +Phase 9: Admin controls
9. +Phase 10: Production-ready hardening
