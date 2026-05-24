# Implementation Plan: Angular 21 Frontend Migration

**Branch**: `002-angular-21-frontend-migration` | **Date**: 2026-05-01 | **Spec**: [spec.md](spec.md)  
**Input**: Feature specification from `/specs/002-angular-21-frontend-migration/spec.md`

---

## Summary

Replace the existing Vue 3 / Pinia / Axios / Vite SPA with an Angular 21 (standalone-component)
SPA that implements every screen and user flow in the original application. The backend API
(ASP.NET Core, .NET 8) and database (SQL Server) are **unchanged**. The migration adopts all
Angular 17+ stable features: Signals for reactive state, new `@if`/`@for`/`@defer` control-flow
syntax, functional HTTP interceptors for auth + silent token refresh, functional route guards,
`provideRouter()` with `withViewTransitions()`, and Tailwind CSS via the Angular CLI build
pipeline (replacing Vite).

---

## Technical Context

**Language/Version**: TypeScript 5.4 / Angular 21 (targeting ES2022)  
**Primary Dependencies**:
- `@angular/core`, `@angular/common`, `@angular/router`, `@angular/forms`,
  `@angular/common/http` — Angular 21 platform
- `tailwindcss`, `postcss`, `autoprefixer` — utility-first styling
- `@angular/material` (optional) — form controls and modals
- `date-fns` — date formatting (replaces Day.js)
- `jest`, `jest-preset-angular` — unit testing

**Storage**: N/A (browser — no persistent client-side storage for tokens; see Security)  
**Testing**: Jest via `jest-preset-angular`; Angular Testing Library for component tests  
**Target Platform**: Web (browser) — CSR SPA deployed to Azure Static Web Apps  
**Project Type**: web-app (frontend-only migration)  
**Performance Goals**:
- Largest Contentful Paint < 2.5 s on mid-range mobile (SC-003)
- Hotel search results appear < 2 s after form submission (SC-002)
- Initial main bundle < 150 KB gzipped; each lazy route chunk < 150 KB gzipped (SC-006)

**Constraints**:
- Access tokens stored in Angular `signal` (in-memory) **only** — never `localStorage` /
  `sessionStorage` (FR-002 / Constitution Principle III)
- All HTTP through a single `HttpClient` instance with functional interceptors (FR-026)
- Standalone components only — no `NgModule` (FR-021)
- Reactive Forms only — no template-driven forms (FR-028)
- Functional route guards only — no class-based guards (FR-029)
- `@defer` for non-critical UI (reviews, gallery, amenity lists) (FR-024)
- `@if`/`@for`/`@switch` template control-flow, no `*ngIf` / `*ngFor` (FR-023)
- SSR / hydration out of scope for v1

**Scale/Scope**: 14 routes, 4 layout contexts (public, auth, owner, admin), ~20 page/feature
components, ~10 shared UI components; Indian market (INR, GST display)

---

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-evaluated after Phase 1 design.*

This feature is a **frontend-only migration**. Principles I–V govern the backend (unchanged).
Principle VI governs the frontend and is being **superseded** by this migration.

| # | Principle | Status | Evidence |
|---|-----------|--------|----------|
| I | **Clean Architecture** — 4-layer backend | ✅ PASS (unchanged) | Backend projects untouched; migration is frontend-only. |
| II | **Hybrid Data Access** — EF Core + Dapper | ✅ PASS (unchanged) | No backend data access changes. |
| III | **Security-First** — JWT ≤15 min, HttpOnly cookie, BCrypt ≥12, SERIALIZABLE | ✅ PASS | Access tokens stored in Angular `signal` (in-memory only); refresh token arrives via HttpOnly cookie, never read by JS; 401 interceptor triggers silent refresh before propagating; all backend security controls unchanged. |
| IV | **Observability & Resilience** — Serilog, Polly | ✅ PASS (unchanged) | Backend observability unchanged; frontend adds `ErrorHandler` for uncaught exceptions. |
| V | **Role-Based Authorization & Ownership** | ✅ PASS | Functional `canActivate` guards enforce `isAuthenticated`, `isOwner`, `isAdmin`; Angular Router redirects unauthorised requests to `/auth/login` with `returnUrl`; backend ownership checks unchanged. |
| VI | **Frontend Architecture** — *SUPERSEDED* | ⚠️ SUPERSEDED | Principle VI mandates Vue 3 + Pinia + Axios. This migration intentionally replaces that stack with Angular 21 + Signals + Angular HttpClient. All security and routing guarantees of Principle VI are preserved; only the technology is changed. **Constitution amendment required post-migration** (MINOR version bump: replace Principle VI wording with Angular equivalents). |

**Gate Result**: ✅ PRINCIPLES I–V SATISFIED. Principle VI is intentionally superseded by this
migration; the amendment is tracked in the Complexity section below. Proceed to Phase 0.

---

## Project Structure

### Documentation (this feature)

```text
specs/002-angular-21-frontend-migration/
├── plan.md              ← This file
├── research.md          ← Phase 0 output
├── data-model.md        ← Phase 1 output
├── quickstart.md        ← Phase 1 output
├── contracts/
│   └── api-contracts.md ← Phase 1 output (references existing backend contract)
└── tasks.md             ← Phase 2 output (/speckit.tasks — NOT created by /speckit.plan)
```

### Source Code (repository root)

The Vue 3 project at `frontend/` is replaced in-place by a new Angular CLI workspace.

```text
frontend/                              ← Angular CLI workspace root
├── angular.json                       ← CLI workspace configuration
├── package.json
├── tsconfig.json
├── tsconfig.app.json
├── tsconfig.spec.json
├── tailwind.config.js
├── postcss.config.js
├── jest.config.js
├── src/
│   ├── main.ts                        ← bootstrapApplication() entry point
│   ├── app.config.ts                  ← provideRouter, provideHttpClient, provideAnimations
│   ├── app.routes.ts                  ← top-level lazy route definitions
│   ├── app.component.ts / .html / .scss
│   │
│   ├── core/
│   │   ├── auth/
│   │   │   ├── auth.service.ts        ← signal-based auth state + login/logout/refresh
│   │   │   └── auth.interceptor.ts    ← functional interceptor: attach Bearer token
│   │   ├── http/
│   │   │   └── refresh.interceptor.ts ← functional interceptor: 401 → refresh → retry
│   │   ├── guards/
│   │   │   ├── auth.guard.ts          ← canActivate: isAuthenticated
│   │   │   ├── role.guard.ts          ← canActivate: role check (owner/admin)
│   │   │   └── guest.guard.ts         ← canActivate: redirect logged-in users away from auth pages
│   │   └── models/
│   │       ├── auth.model.ts
│   │       ├── hotel.model.ts
│   │       ├── room.model.ts
│   │       ├── booking.model.ts
│   │       └── review.model.ts
│   │
│   ├── features/
│   │   ├── home/
│   │   │   ├── home.component.ts / .html / .scss
│   │   │   └── home.routes.ts
│   │   ├── hotel-search/
│   │   │   ├── hotel-search.component.ts / .html / .scss
│   │   │   └── hotel-search.routes.ts
│   │   ├── hotel-details/
│   │   │   ├── hotel-details.component.ts / .html / .scss
│   │   │   └── hotel-details.routes.ts
│   │   ├── booking/
│   │   │   ├── booking.component.ts / .html / .scss
│   │   │   ├── my-bookings.component.ts / .html / .scss
│   │   │   └── booking.routes.ts
│   │   ├── auth/
│   │   │   ├── login.component.ts / .html / .scss
│   │   │   ├── register.component.ts / .html / .scss
│   │   │   └── auth.routes.ts
│   │   ├── owner/
│   │   │   ├── dashboard.component.ts / .html / .scss
│   │   │   ├── hotels.component.ts / .html / .scss
│   │   │   ├── rooms.component.ts / .html / .scss
│   │   │   ├── bookings.component.ts / .html / .scss
│   │   │   └── owner.routes.ts
│   │   └── admin/
│   │       ├── platform-overview.component.ts / .html / .scss
│   │       └── admin.routes.ts
│   │
│   ├── shared/
│   │   ├── components/
│   │   │   ├── hotel-card/
│   │   │   ├── room-card/
│   │   │   ├── booking-summary/
│   │   │   ├── availability-calendar/
│   │   │   ├── star-rating/
│   │   │   └── not-found/
│   │   ├── layouts/
│   │   │   ├── public-layout/
│   │   │   ├── auth-layout/
│   │   │   ├── owner-layout/
│   │   │   └── admin-layout/
│   │   └── pipes/
│   │       ├── inr-currency.pipe.ts
│   │       └── gst.pipe.ts
│   │
│   └── environments/
│       ├── environment.ts
│       └── environment.production.ts
│
└── public/
    └── favicon.ico
```

**Structure Decision**: Frontend-only replacement under `frontend/`. Angular CLI workspace with
feature-based folder organisation (one directory per route group). All components are standalone.
Backend 4-layer structure is unchanged.

---

## Complexity Tracking

| Item | Why Needed | Simpler Alternative Rejected Because |
|------|------------|-------------------------------------|
| Constitution VI superseded | User explicitly requests Angular 21 migration; all security guarantees preserved via Angular equivalents | Keeping Vue 3 — contradicts the user requirement |
| `refresh.interceptor.ts` separate from `auth.interceptor.ts` | Refresh interceptor must skip adding auth header to `/auth/refresh` itself (circular 401 loop) | Single interceptor — cannot easily exclude `/auth/refresh` from token attachment without flag anti-patterns |
| `jest-preset-angular` over Karma/Jasmine | Jest is faster, CI-friendly, no browser dependency; aligns with modern Angular community direction | Angular default Karma — slower, being deprecated in Angular ecosystem |

---

## Phase 0: Research

> All NEEDS CLARIFICATION items resolved before Phase 1 design.

See [research.md](research.md) for full citations and rationale.

### Decision Log

| Decision | Chosen | Rationale | Alternatives Considered |
|----------|--------|-----------|------------------------|
| Angular version | Angular 21 (latest stable at implementation time; >= Angular 17 API surface) | User requirement; all target features (Signals, `@if`/`@for`/`@defer`, functional interceptors) are stable since Angular 17 | Angular 16 — no stable Signals or new control-flow |
| State management | Angular Signals (`signal`, `computed`, `effect`) | FR-022; built-in, no extra bundle; replaces Pinia 1:1 for auth/hotel/booking state | NgRx — overkill for this scale; Akita/NGXS — additional dependencies |
| HTTP client | Angular `HttpClient` with `provideHttpClient(withInterceptors([...]))` | FR-026/027; replaces Axios; functional interceptors are first-class in Angular 15+ | Axios — works but bypasses Angular change detection; fetch API — no interceptor pipeline |
| Token refresh strategy | Functional `refresh.interceptor.ts` that catches 401, calls `/auth/refresh`, then retries original request with new token using `switchMap` | FR-003; mirrors Axios response-interceptor pattern; avoids retry storms via `filter(isRefreshing$)` | Class-based `HttpInterceptor` — deprecated pattern; manual 401 handling per service — inconsistent |
| Routing | `provideRouter(routes, withViewTransitions(), withComponentInputBinding())` | FR-029/030; `withViewTransitions()` uses View Transitions API for smooth navigation; `withComponentInputBinding()` eliminates manual `ActivatedRoute` injection for route params | Class-based `RouterModule.forRoot()` — old pattern; no transitions |
| Styling | Tailwind CSS via PostCSS in `angular.json` styles pipeline | FR-031; consistent with existing design; no Angular Material theming conflicts | Angular Material only — loses utility-first approach; Bootstrap — not in existing design |
| Forms | Angular Reactive Forms (`FormGroup`, `FormControl`) | FR-028; type-safe, unit-testable without DOM; aligns with constitution security posture | Template-driven forms — prohibited by FR-028 |
| Build tooling | Angular CLI (esbuild builder, `@angular-devkit/build-angular`) | Standard Angular tooling; esbuild builder in Angular 17+ is default and very fast | Vite + analog — non-standard; Webpack builder — slower, legacy |
| Testing | `jest-preset-angular` + Jest | Fast, CI-friendly, no browser dependency | Karma/Jasmine — being deprecated in Angular ecosystem; Vitest — limited Angular integration |
| Date handling | Angular `DatePipe` for display; `date-fns` for computation | Angular `DatePipe` is zero-cost (built-in); `date-fns` is tree-shakeable; replaces Day.js | Day.js — works, but `date-fns` has better TypeScript types; Luxon — heavier |
| Lazy loading | `loadComponent()` for single-component routes; `loadChildren()` for feature route groups | FR-008; reduces initial bundle; aligns with Angular 14+ standalone patterns | Eager loading — larger initial bundle; module-based lazy loading — requires NgModule, prohibited |
| SSR / Hydration | Out of scope (assumption in spec) | Scope boundary; CSR SPA to Azure Static Web Apps is sufficient for v1 | `@angular/ssr` — adds complexity without clear v1 requirement |

---

## Phase 1: Data Model

See [data-model.md](data-model.md) for full TypeScript interface definitions and signal shape.

### Angular Client-Side Data Model

The database schema is unchanged (defined in `specs/001-hotel-booking-platform/plan.md`).
This section defines the **TypeScript interface contracts** used in the Angular frontend.

#### Auth State (Signal)

```typescript
interface AuthState {
  userId: string;
  email: string;
  name: string;
  role: 'Customer' | 'Owner' | 'Admin';
  accessToken: string;
}
// AuthService exposes: Signal<AuthState | null>
```

#### Hotel

```typescript
interface HotelSummary {
  hotelId: string;
  name: string;
  city: string;
  starRating: number;          // 1–5
  lowestPricePerNight: number; // INR
  thumbnailUrl: string;
  isAvailable: boolean;
}

interface HotelDetail extends HotelSummary {
  description: string;
  checkInTime: string;
  checkOutTime: string;
  amenities: string[];
  address: HotelAddress;
  roomTypes: RoomType[];
  reviews: Review[];           // @defer loaded
}

interface HotelAddress {
  addressLine1: string;
  addressLine2?: string;
  city: string;
  state: string;
  pinCode: string;
}
```

#### Room

```typescript
interface RoomType {
  roomTypeId: string;
  hotelId: string;
  name: string;
  description: string;
  maxGuests: number;
  basePricePerNight: number;   // INR
  isActive: boolean;
}

interface RoomAvailability {
  date: string;                // ISO 8601
  isAvailable: boolean;
  blockedByOwner: boolean;
}
```

#### Booking

```typescript
interface CreateBookingRequest {
  roomTypeId: string;
  checkIn: string;             // ISO 8601 date
  checkOut: string;
  guestCount: number;
}

interface BookingSummary {
  bookingId: string;
  bookingReference: string;
  hotelName: string;
  roomTypeName: string;
  checkIn: string;
  checkOut: string;
  totalNights: number;
  baseAmount: number;
  gstRate: number;             // 0.12 or 0.18
  gstAmount: number;
  totalAmount: number;
  status: 'Pending' | 'Confirmed' | 'Cancelled' | 'Refunded';
  createdAt: string;
}
```

#### Review

```typescript
interface Review {
  reviewId: string;
  customerId: string;
  customerName: string;
  rating: 1 | 2 | 3 | 4 | 5;
  comment: string;
  createdAt: string;
}

interface CreateReviewRequest {
  hotelId: string;
  rating: number;
  comment: string;
}
```

#### Search Query

```typescript
interface HotelSearchQuery {
  city: string;
  checkIn: string;
  checkOut: string;
  guestCount: number;
}
```

### Signal Store Shape (AuthService)

```typescript
// core/auth/auth.service.ts
readonly currentUser = signal<AuthState | null>(null);
readonly isAuthenticated = computed(() => this.currentUser() !== null);
readonly isOwner = computed(() => this.currentUser()?.role === 'Owner');
readonly isAdmin = computed(() => this.currentUser()?.role === 'Admin');
```

---

## Phase 1: API Contracts

See [contracts/api-contracts.md](contracts/api-contracts.md).

The backend REST API contract is **unchanged** from `specs/001-hotel-booking-platform`. The
Angular frontend consumes the same endpoints. The contracts file documents the full request /
response shapes as TypeScript interfaces for use in `HttpClient` typed calls.

### Endpoint Summary

| Group | Base Path | Auth |
|-------|-----------|------|
| Auth | `POST /api/auth/login`, `POST /api/auth/register`, `POST /api/auth/refresh`, `POST /api/auth/logout` | Public / Cookie / Bearer |
| Hotels | `GET/POST /api/hotels`, `GET/PUT/DELETE /api/hotels/:id`, `POST /api/hotels/search` | Public / Owner |
| Rooms | `GET /api/rooms/:id/availability`, `POST /api/rooms/:id/block` | Public / Owner |
| Bookings | `POST /api/bookings`, `GET /api/bookings/my`, `GET/PATCH /api/bookings/:id` | Customer |
| Reviews | `POST /api/reviews`, `GET /api/hotels/:id/reviews` | Customer / Public |
| Admin | `GET /api/admin/stats` | Admin |

---

## Phase 1: Quickstart

See [quickstart.md](quickstart.md) for step-by-step local development setup.

### Key Commands

```bash
# Install dependencies
cd frontend && npm install

# Development server (http://localhost:4200)
ng serve

# Production build
ng build --configuration production

# Run unit tests (Jest)
npm test

# Lint
ng lint
```
