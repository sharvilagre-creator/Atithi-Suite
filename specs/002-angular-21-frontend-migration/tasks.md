# Tasks: Angular 21 Frontend Migration

**Input**: Design documents from `/specs/002-angular-21-frontend-migration/`  
**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [data-model.md](data-model.md), [contracts/api-contracts.md](contracts/api-contracts.md), [research.md](research.md), [quickstart.md](quickstart.md)  
**Branch**: `002-angular-21-frontend-migration`  
**Date**: 2026-05-01

---

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Can run in parallel with other [P] tasks in the same phase (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1–US5)
- All paths are relative to `frontend/`

---

## Phase 1: Setup — Angular CLI Workspace

**Purpose**: Tear down the Vue 3 project and scaffold a clean Angular 21 workspace with all
tooling configured. No user story work begins until Phase 2.

- [x] T001 Remove the existing Vue 3 project files from `frontend/` (delete `src/`, `vite.config.js`, `postcss.config.js`, `tailwind.config.js`, `package.json`, `index.html`; keep the directory)
- [x] T002 Scaffold a new Angular 21 CLI workspace into `frontend/` using `ng new atithi-suite-frontend --directory . --style css --standalone --routing false --skip-git --package-manager npm`
- [x] T003 Install Tailwind CSS and PostCSS: run `npm install -D tailwindcss postcss autoprefixer` then `npx tailwindcss init` inside `frontend/`
- [x] T004 Configure `tailwind.config.js` with `content: ['./src/**/*.{html,ts}']` and add brand colours `primary: '#1E3A5F'` and `accent: '#D4A853'` in `frontend/tailwind.config.js`
- [x] T005 Add Tailwind directives (`@tailwind base/components/utilities`) to `frontend/src/styles.css`
- [x] T006 Create `frontend/postcss.config.js` with `tailwindcss` and `autoprefixer` plugins so the Angular CLI esbuild pipeline picks up PostCSS
- [x] T007 [P] Install `date-fns`: run `npm install date-fns` inside `frontend/`
- [x] T008 [P] Install Jest toolchain: run `npm install -D jest jest-environment-jsdom jest-preset-angular @types/jest` inside `frontend/`
- [x] T009 Create `frontend/jest.config.js` with `preset: 'jest-preset-angular'`, jsdom test environment, TypeScript transform, and path aliases `@core`, `@features`, `@shared`
- [x] T010 Create `frontend/setup-jest.ts` with `import 'jest-preset-angular/setup-jest'`
- [x] T011 Update `frontend/tsconfig.spec.json` to use `types: ["jest"]` and include `setup-jest.ts`
- [x] T012 Update `frontend/package.json` scripts: set `"test": "jest"`, `"test:watch": "jest --watch"`, `"test:coverage": "jest --coverage"`
- [x] T013 Create `frontend/proxy.conf.json` to proxy `/api` to `http://localhost:5000` for local development and reference it in `frontend/angular.json` under `architect.serve.options.proxyConfig`
- [x] T014 Create `frontend/src/environments/environment.ts` with `apiBaseUrl: 'http://localhost:5000'` and `frontend/src/environments/environment.production.ts` with production URL; configure file replacement in `angular.json`
- [x] T015 Create `frontend/public/staticwebapp.config.json` with `navigationFallback` rewriting all non-asset routes to `/index.html` for Azure Static Web Apps deployment

**Checkpoint**: `ng serve` starts without errors; `npm test` reports 0 tests / 0 failures; Tailwind classes render in browser.

---

## Phase 2: Foundational — Core Architecture

**Purpose**: Bootstrap entry point, routing, HTTP client, auth signal store, interceptors, and
functional guards. Every user story depends on this phase being complete.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [x] T016 Create `frontend/src/app/core/models/auth.model.ts` with `AuthState`, `LoginRequest`, `RegisterRequest`, `AuthResponse`, `RefreshTokenResponse` TypeScript interfaces (from data-model.md)
- [x] T017 [P] Create `frontend/src/app/core/models/hotel.model.ts` with `HotelAddress`, `HotelSummary`, `HotelDetail`, `CreateHotelRequest`, `UpdateHotelRequest`, `HotelSearchQuery`, `HotelSearchResult` interfaces
- [x] T018 [P] Create `frontend/src/app/core/models/room.model.ts` with `RoomType`, `RoomAvailability`, `CreateRoomTypeRequest`, `BlockDatesRequest` interfaces
- [x] T019 [P] Create `frontend/src/app/core/models/booking.model.ts` with `BookingStatus`, `CreateBookingRequest`, `BookingDraft`, `BookingSummary`, `BookingDetail`, `PaymentInfo` interfaces
- [x] T020 [P] Create `frontend/src/app/core/models/review.model.ts` with `Rating`, `Review`, `CreateReviewRequest` interfaces
- [x] T021 [P] Create `frontend/src/app/core/models/api.model.ts` with `PagedResult<T>` and `ApiError` interfaces
- [x] T022 Create `frontend/src/app/core/auth/auth.service.ts` as `@Injectable({ providedIn: 'root' })` with `currentUser = signal<AuthState | null>(null)`, `isAuthenticated`, `isOwner`, `isAdmin`, `isCustomer`, `accessToken` computed signals, and `login()`, `register()`, `refresh()`, `logout()` methods using `HttpClient`
- [x] T023 Create `frontend/src/app/core/auth/auth.interceptor.ts` as a functional `HttpInterceptorFn` that reads `AuthService.accessToken()` signal and attaches `Authorization: Bearer` header, skipping `/api/auth/login`, `/api/auth/register`, `/api/auth/refresh`
- [x] T024 Create `frontend/src/app/core/http/refresh.interceptor.ts` as a functional `HttpInterceptorFn` that catches 401 errors, uses a `BehaviorSubject<boolean>` `isRefreshing$` to serialise concurrent refreshes, calls `AuthService.refresh()`, retries the original request on success, and redirects to `/auth/login?returnUrl=...` on failure
- [x] T025 Create `frontend/src/app/core/guards/auth.guard.ts` as a `CanActivateFn` that returns `true` when `AuthService.isAuthenticated()` is true, otherwise returns `router.createUrlTree(['/auth/login'], { queryParams: { returnUrl: state.url } })`
- [x] T026 Create `frontend/src/app/core/guards/role.guard.ts` as a factory function `roleGuard(role: 'Owner' | 'Admin'): CanActivateFn` that checks `AuthService.currentUser()?.role`; returns `router.createUrlTree(['/'])` on mismatch
- [x] T027 Create `frontend/src/app/core/guards/guest.guard.ts` as a `CanActivateFn` that redirects already-authenticated users away from `/auth/*` pages to `/`
- [x] T028 Create `frontend/src/app/app.routes.ts` with all 14 routes (from FR-005 / quickstart.md §7) using `loadComponent()` for leaf routes and children arrays for `/bookings`, `/owner`, `/admin`; apply `authGuard`, `roleGuard`, `guestGuard` as appropriate
- [x] T029 Create `frontend/src/app/app.config.ts` calling `provideRouter(routes, withViewTransitions(), withComponentInputBinding())`, `provideHttpClient(withInterceptors([authInterceptor, refreshInterceptor]))`, and `provideAnimationsAsync()`
- [x] T030 Update `frontend/src/main.ts` to call `bootstrapApplication(AppComponent, appConfig)`
- [x] T031 Create minimal `frontend/src/app/app.component.ts` as a standalone component with just `<router-outlet>` in its template

**Checkpoint**: `ng serve` loads the app; navigating to `/` renders without error; navigating to `/owner/dashboard` while logged out redirects to `/auth/login`.

---

## Phase 3: User Story 3 — User Authentication (Priority: P2, treated as P1 gate)

**Goal**: Login, Register, and Logout pages work end-to-end so all subsequent stories can be
tested with real sessions.

> Authentication is listed P2 in spec.md but is the practical gate for all transactional flows.
> Implemented before US1 (booking flow) so that booking tests can use real auth sessions.

**Independent Test**: Navigate to `/auth/register`, create an account, get redirected home as a
logged-in user. Then log out and confirm `/bookings/my` redirects to `/auth/login`.

### Implementation for User Story 3

- [x] T032 Create `frontend/src/app/shared/layouts/auth-layout/auth-layout.component.ts` as a standalone component with a centred card wrapper template and `<router-outlet>`
- [x] T033 Create `frontend/src/app/features/auth/register.component.ts` as a standalone component with a Reactive Form (`FormGroup`) containing `name`, `email`, `password`, `role` (`FormControl`s), inline validation messages, and a submit handler calling `AuthService.register()` then navigating to `/`
- [x] T034 Create `frontend/src/app/features/auth/login.component.ts` as a standalone component with a Reactive Form for `email` + `password`, inline error display on invalid credentials, and a submit handler calling `AuthService.login()` then navigating to `returnUrl` query param or `/`
- [x] T035 Add a Logout button to `frontend/src/app/shared/layouts/public-layout/public-layout.component.ts` (create the component) that calls `AuthService.logout()` and is shown only when `isAuthenticated()` is true (using `@if`)

**Checkpoint**: Register → auto-login → home; Login with wrong password shows inline error; Logout clears session and redirects.

---

## Phase 4: User Story 1 — Customer Books a Room (Priority: P1)

**Goal**: Guest searches hotels, views details, and completes a booking with a confirmation screen.

**Independent Test**: Open the app, enter city + dates on the home search form, select a room on
the hotel details page, complete the booking form while logged in as a Customer, and see a
confirmation screen with a booking reference (e.g., `ATTH-20260601-00142`).

### Implementation for User Story 1

- [x] T036 Create `frontend/src/app/shared/layouts/public-layout/public-layout.component.ts` as a standalone component with nav bar (logo, nav links, login/logout based on `isAuthenticated()`) and `<router-outlet>`
- [x] T037 Create `frontend/src/app/shared/components/hotel-card/hotel-card.component.ts` as a standalone component accepting `@Input() hotel: HotelSummary` and rendering name, city, star rating (`star-rating` component), thumbnail, and lowest price per night in INR
- [x] T038 [P] Create `frontend/src/app/shared/components/star-rating/star-rating.component.ts` as a standalone component accepting `@Input() rating: number` and rendering filled/empty stars using `@for`
- [x] T039 [P] Create `frontend/src/app/shared/pipes/inr-currency.pipe.ts` as a standalone pipe that formats a number as `₹X,XX,XXX` using Indian number formatting
- [x] T040 Create `frontend/src/app/features/home/home.component.ts` as a standalone component with a hero section and a search `FormGroup` (city, checkIn, checkOut, guestCount); on submit, navigate to `/hotels/search` with query params
- [x] T041 Create `frontend/src/app/features/hotel-search/hotel-search.component.ts` as a standalone component that reads query params via `ActivatedRoute` (or `input()` signal via `withComponentInputBinding`), calls `GET /api/hotels/search`, stores results in a `signal<HotelSummary[]>`, and renders them using `@for` / `@empty`; include loading state with `@if`
- [x] T042 [P] Create `frontend/src/app/core/services/hotel.service.ts` as `@Injectable({ providedIn: 'root' })` wrapping `HttpClient` calls for `GET /api/hotels/search`, `GET /api/hotels/:id`, `GET /api/hotels/:id/reviews`, and `GET /api/rooms/:id/availability`
- [x] T043 Create `frontend/src/app/shared/components/room-card/room-card.component.ts` as a standalone component accepting `@Input() room: RoomType` and emitting `(bookNow)` event; shows name, capacity, price, and a "Book Now" button
- [x] T044 Create `frontend/src/app/features/hotel-details/hotel-details.component.ts` as a standalone component that loads `HotelDetail` from `GET /api/hotels/:id`; renders hotel info eagerly; wraps the amenity grid in `@defer (on idle)`, the image gallery in `@defer (on interaction)`, and the reviews list in `@defer (on viewport)` each with `@placeholder` skeletons and `@error` retry links
- [x] T045 [P] Create `frontend/src/app/core/services/booking-draft.service.ts` as `@Injectable({ providedIn: 'root' })` holding a `draft = signal<BookingDraft | null>(null)` to pass selected room + dates to the booking page
- [x] T046 Create `frontend/src/app/shared/components/booking-summary/booking-summary.component.ts` as a standalone component accepting `@Input() draft: BookingDraft` and computing + displaying nights, base amount, GST (12% if `basePricePerNight < 7500`, else 18%), and total in INR using the `InrCurrencyPipe`
- [x] T047 Create `frontend/src/app/features/booking/booking.component.ts` as a standalone component (route: `/bookings/new`) that reads `BookingDraftService.draft()`, displays `BookingSummaryComponent`, accepts guest count in a Reactive Form, and calls `POST /api/bookings` on submit; on success, shows a confirmation section with `bookingReference` and a link to "My Bookings"; on 409 conflict shows an inline "room no longer available" error
- [x] T048 Create `frontend/src/app/features/booking/my-bookings.component.ts` as a standalone component (route: `/bookings/my`) that calls `GET /api/bookings/my` and renders bookings in a list using `@for`; each row shows status badge, hotel name, room type, dates, and total amount; empty state handled with `@empty`

**Checkpoint**: Full booking flow works end-to-end; confirmation screen shows booking reference; "My Bookings" lists the new booking.

---

## Phase 5: User Story 2 — Hotel Owner Manages Property (Priority: P2)

**Goal**: Owner dashboard, hotels CRUD, rooms management, and booking list are all functional
behind the owner role guard.

**Independent Test**: Log in as an Owner, navigate to `/owner/dashboard`, create a new hotel,
add a room, and verify both appear in the hotel and room lists.

### Implementation for User Story 2

- [x] T049 Create `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts` as a standalone component with a sidebar nav (Dashboard, Hotels, Rooms, Bookings links) and `<router-outlet>`
- [x] T050 [P] Create `frontend/src/app/core/services/owner.service.ts` as `@Injectable({ providedIn: 'root' })` wrapping `HttpClient` calls for owner endpoints: `POST /api/hotels`, `PUT /api/hotels/:id`, `DELETE /api/hotels/:id`, `POST /api/hotels/:id/room-types`, `POST /api/rooms/:id/block`, `GET /api/hotels/:id/bookings`
- [x] T051 Create `frontend/src/app/features/owner/dashboard.component.ts` as a standalone component that calls `GET /api/admin/stats` (filtered for the owner's hotels via `ownerId`) and renders summary metrics (total hotels, rooms, bookings, recent activity) using signals; skeleton loading state with `@if`
- [x] T052 Create `frontend/src/app/features/owner/hotels.component.ts` as a standalone component with a list of the owner's hotels (from `GET /api/hotels?ownerId=...`), an "Add Hotel" Reactive Form in a modal/panel, edit and soft-delete actions per hotel; each action calls the appropriate `OwnerService` method and updates the local `signal<HotelSummary[]>` without a full page reload
- [x] T053 Create `frontend/src/app/features/owner/rooms.component.ts` as a standalone component that shows a hotel selector dropdown (populated from the owner's hotels), then lists room types for the selected hotel; includes an "Add Room" Reactive Form and a date-blocking section that calls `POST /api/rooms/:id/block`
- [x] T054 Create `frontend/src/app/features/owner/bookings.component.ts` as a standalone component that calls `GET /api/hotels/:id/bookings` with status and date-range filters (Reactive Form); renders results in a table using `@for` with `@empty` empty state

**Checkpoint**: Owner dashboard shows metrics; hotel and room CRUD work; owner bookings filter correctly.

---

## Phase 6: User Story 4 — Admin Platform Overview (Priority: P3)

**Goal**: Admin-only overview page showing platform-wide statistics.

**Independent Test**: Log in as an Admin, navigate to `/admin/overview`, confirm platform statistics
(total users, hotels, bookings, revenue) render; then log in as a Customer and confirm navigating to
`/admin/overview` redirects to `/`.

### Implementation for User Story 4

- [x] T055 Create `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts` as a standalone component with an admin sidebar (Overview link) and `<router-outlet>`
- [x] T056 [P] Create `frontend/src/app/core/services/admin.service.ts` as `@Injectable({ providedIn: 'root' })` wrapping `GET /api/admin/stats`
- [x] T057 Create `frontend/src/app/features/admin/platform-overview.component.ts` as a standalone component that calls `AdminService.getStats()` and displays total users, hotels, bookings, active bookings, total revenue, and revenue this month in stat cards; uses `@if` for loading state and `@defer (on idle)` for secondary metric charts placeholder

**Checkpoint**: Admin stats page renders all 6 metrics; non-admin users are redirected to `/` by `roleGuard('Admin')`.

---

## Phase 7: User Story 5 — Customer Reviews Hotel (Priority: P3)

**Goal**: Customers with a completed booking can submit a star rating and review on the hotel
details page; the review appears immediately in the reviews list.

**Independent Test**: Log in as a Customer with status `Confirmed` booking, navigate to the hotel
details page, submit a review with rating 4 and a comment, and verify the review appears in the
reviews section without a page reload.

### Implementation for User Story 5

- [x] T058 [P] Create `frontend/src/app/core/services/review.service.ts` as `@Injectable({ providedIn: 'root' })` wrapping `POST /api/reviews` and `GET /api/hotels/:id/reviews`
- [x] T059 Create `frontend/src/app/shared/components/star-rating/star-rating-input.component.ts` as a standalone interactive component (extends the display-only `star-rating` component) implementing `ControlValueAccessor` so it can be used inside a Reactive Form `FormControl`
- [ ] T060 Update `frontend/src/app/features/hotel-details/hotel-details.component.ts` to include a review submission Reactive Form (`rating` FormControl using `StarRatingInputComponent`, `comment` textarea) inside the `@defer (on viewport)` reviews block; show the form only when `isAuthenticated()` is true and the customer has an eligible completed booking (checked via `BookingDraftService` or a dedicated `hasStayed` signal); on submit call `ReviewService.createReview()` and prepend the new review to the local reviews signal

**Checkpoint**: Review form visible only for eligible logged-in customers; review submission updates the list without reload; form hidden with eligibility note for ineligible users.

---

## Phase 8: Shared UI Components & Polish

**Purpose**: Cross-cutting improvements, missing shared components, and deployment readiness.

- [x] T061 [P] Create `frontend/src/app/shared/components/not-found/not-found.component.ts` as a standalone component with a "404 Page Not Found" message and a "Go Home" link; used by the `**` catch-all route
- [x] T062 [P] Create `frontend/src/app/shared/components/availability-calendar/availability-calendar.component.ts` as a standalone component accepting `@Input() availability: RoomAvailability[]` and rendering a 30-day grid highlighting available / blocked / unavailable dates; used on `hotel-details` and owner `rooms` pages
- [x] T063 [P] Create `frontend/src/app/shared/pipes/gst.pipe.ts` as a standalone pipe accepting `basePricePerNight: number` and returning `{ rate, amount, total }` using the 12% / 18% slab rule (< ₹7,500 → 12%, else 18%)
- [x] T064 Add a global `ErrorHandler` in `frontend/src/app/core/error-handler.ts` extending Angular's `ErrorHandler` to log uncaught errors and display a toast notification; register it in `app.config.ts` via `{ provide: ErrorHandler, useClass: GlobalErrorHandler }`
- [x] T065 [P] Add `<meta name="viewport">`, page `<title>` tags, and Open Graph meta tags to `frontend/src/index.html` for SEO and mobile rendering
- [ ] T066 Verify `frontend/angular.json` esbuild production configuration has `optimization: true`, `sourceMap: false`, and `budgets` set (initial bundle < 500 KB, lazy chunks < 150 KB) matching SC-006
- [x] T067 Run `ng build --configuration production` and confirm the build succeeds with no budget violations; fix any bundle size issues by splitting large components or adding additional `@defer` blocks
- [ ] T068 [P] Write unit tests for `AuthService` signal logic (login sets signal, logout clears signal, refresh updates token) in `frontend/src/app/core/auth/auth.service.spec.ts` using Jest + `TestBed`
- [ ] T069 [P] Write unit tests for `authInterceptor` and `refreshInterceptor` in `frontend/src/app/core/auth/auth.interceptor.spec.ts` and `frontend/src/app/core/http/refresh.interceptor.spec.ts` using `HttpClientTestingModule`
- [ ] T070 Validate the full local setup following `quickstart.md` steps: scaffold → install → `ng serve` → login → book a room → verify booking in "My Bookings"

**Checkpoint**: Production build succeeds within budget; all unit tests pass; local end-to-end validation passes per quickstart.md.

---

## Dependencies

```
Phase 1 (Setup) → Phase 2 (Foundation) → Phase 3 (Auth) → Phase 4 (Booking - US1)
                                        → Phase 3 (Auth) → Phase 5 (Owner - US2)
                                        → Phase 3 (Auth) → Phase 6 (Admin - US4)
                                        → Phase 3 (Auth) → Phase 7 (Reviews - US5)
Phase 4, 5, 6, 7 are independent of each other after Phase 3.
Phase 8 (Polish) can begin after Phase 3; individual tasks are independent.
```

### User Story Completion Order

```
US3 (Auth) ──────────────────────────────────────────────── Gate for all stories
  └── US1 (Booking)  → T036–T048  [Customer revenue flow - MVP]
  └── US2 (Owner)    → T049–T054  [Supply-side management]
  └── US4 (Admin)    → T055–T057  [Platform oversight]
  └── US5 (Reviews)  → T058–T060  [Trust signals]
```

### Parallel Execution Examples

Within each phase, tasks marked **[P]** can be worked in parallel:

**Phase 2 (Foundation) — parallelise T017, T018, T019, T020, T021** (all model files; no
cross-dependencies; single-file each):

```bash
# Worker A          # Worker B          # Worker C
T016 (auth model)   T017 (hotel model)  T018 (room model)
T019 (booking)      T020 (review)       T021 (api model)
T022 (AuthService)  T023 (auth intcpt)  T024 (refresh intcpt)
```

**Phase 4 (US1) — parallelise T037, T038, T039, T042, T045**:

```bash
# Worker A                # Worker B                # Worker C
T036 (PublicLayout)       T037 (HotelCard)          T038 (StarRating)
T040 (HomeComponent)      T042 (HotelService)        T039 (InrPipe)
T041 (HotelSearch)        T045 (BookingDraftService) T043 (RoomCard)
T044 (HotelDetails)       T046 (BookingSummary)      T047 (BookingComponent)
                          T048 (MyBookings)
```

---

## Implementation Strategy

### MVP Scope (Deliverable after Phase 4)

Complete **Phases 1–4** to deliver a fully functional customer-facing booking flow:
- Angular 21 app scaffolded with Tailwind, Jest, proxy
- Auth (login / register / logout / silent refresh)
- Hotel search and details page with `@defer` sections
- Booking creation and confirmation screen
- "My Bookings" page

This is a shippable, revenue-generating increment. US2 (Owner), US4 (Admin), and US5 (Reviews)
add operational depth but are not required for the first customer transactions.

### Incremental Delivery

| Increment | Phases | Deliverable |
|-----------|--------|-------------|
| v0.1 MVP | 1–4 | Customer booking flow (search → book → confirm) |
| v0.2 | +5 | Owner hotel + room management |
| v0.3 | +6 | Admin platform overview |
| v0.4 | +7 | Customer reviews |
| v1.0 | +8 | Polish, production build, deployment |

---

## Task Count Summary

| Phase | Tasks | Parallelisable |
|-------|-------|---------------|
| Phase 1: Setup | T001–T015 (15) | T007, T008 (2) |
| Phase 2: Foundation | T016–T031 (16) | T017–T021, T023 (6) |
| Phase 3: Auth (US3) | T032–T035 (4) | — |
| Phase 4: Booking (US1) | T036–T048 (13) | T038, T039, T042, T045 (4) |
| Phase 5: Owner (US2) | T049–T054 (6) | T050 (1) |
| Phase 6: Admin (US4) | T055–T057 (3) | T056 (1) |
| Phase 7: Reviews (US5) | T058–T060 (3) | T058 (1) |
| Phase 8: Polish | T061–T070 (10) | T061–T063, T065, T068, T069 (6) |
| **Total** | **70 tasks** | **21 parallelisable** |
