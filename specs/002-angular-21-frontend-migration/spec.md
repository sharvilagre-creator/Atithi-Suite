# Feature Specification: Angular 21 Frontend Migration

**Feature Branch**: `002-angular-21-frontend-migration`  
**Created**: 2026-05-01  
**Status**: Draft  
**Input**: User description: "My existing frontend made in Vue.Js I wanted to replaced with angular 21 all angular latest feature"

---

## User Scenarios & Testing *(mandatory)*

### User Story 1 – Customer Books a Room (Priority: P1)

A customer visits the platform, searches for available hotels by location and date, views hotel
details and room options, and completes a booking with payment.

**Why this priority**: The booking flow is the core revenue-generating journey. All other features
support or wrap around it.

**Independent Test**: Can be verified end-to-end by opening the app, entering a city and dates on
the search page, selecting a room, completing the booking form, and confirming the booking
confirmation screen appears with a booking reference.

**Acceptance Scenarios**:

1. **Given** a guest lands on the home page, **When** they enter a city and check-in / check-out
   dates and submit, **Then** they are taken to a search results page listing matching hotels with
   availability indicators.
2. **Given** a customer views a hotel details page, **When** they click "Book Now" on a room,
   **Then** they are taken to the booking page pre-filled with selected room and dates.
3. **Given** a logged-in customer is on the booking page, **When** they submit the booking form,
   **Then** a confirmation screen appears with a unique booking reference, and the booking appears
   in their "My Bookings" page.
4. **Given** the user is not logged in and tries to book, **When** they click "Book Now", **Then**
   they are redirected to the login page with a return URL, and after login they are sent back to
   the booking page.

---

### User Story 2 – Hotel Owner Manages Property (Priority: P2)

A hotel owner logs in, creates or updates their hotel listing, adds/modifies rooms with pricing,
and reviews incoming bookings from their dashboard.

**Why this priority**: Owners supply the inventory. Without active owner management the platform
has no bookable properties.

**Independent Test**: Log in as an owner, navigate to the owner dashboard, create a new hotel,
add a room, and verify both appear in the owner's hotel list.

**Acceptance Scenarios**:

1. **Given** an owner is logged in, **When** they navigate to their dashboard, **Then** they see
   an overview of their hotels, total bookings, and recent activity.
2. **Given** an owner is on the Hotels management page, **When** they fill in the "Add Hotel" form
   and submit, **Then** the new hotel appears in their list.
3. **Given** an owner is on the Rooms management page for a hotel, **When** they add a room with
   price and capacity, **Then** the room is immediately visible in the room list.
4. **Given** an owner views the bookings page, **When** they filter by date or status, **Then**
   only matching bookings are shown.

---

### User Story 3 – User Authentication (Priority: P2)

A new user registers an account, and an existing user logs in and logs out securely.

**Why this priority**: Authentication gates all personalized features (bookings, owner tools). The
app must be functional for unauthenticated users browsing, but all transactional flows require
login.

**Independent Test**: Navigate to /auth/register, create an account, be redirected to the home
page as a logged-in user, then log out and confirm the protected routes are no longer accessible.

**Acceptance Scenarios**:

1. **Given** a new visitor opens the Register page, **When** they fill in a valid name, email, and
   password and submit, **Then** their account is created and they are redirected to the home page
   as an authenticated customer.
2. **Given** a registered user opens the Login page, **When** they provide correct credentials,
   **Then** they are authenticated and redirected to the page they originally tried to visit (or
   home by default).
3. **Given** a logged-in user clicks "Logout", **When** the action completes, **Then** their
   session is cleared and they are redirected to the home page as a guest, with all protected
   routes inaccessible.
4. **Given** a user submits the login form with wrong credentials, **When** the server returns an
   error, **Then** a clear, inline error message is displayed without page reload.

---

### User Story 4 – Admin Platform Overview (Priority: P3)

An admin user logs in and views a platform-wide dashboard showing registered users, hotels,
bookings, and revenue metrics.

**Why this priority**: Admin oversight is operationally important but does not block customer or
owner value delivery.

**Independent Test**: Log in as an admin, navigate to /admin/overview, and confirm aggregate
statistics (user count, hotel count, booking count) are displayed.

**Acceptance Scenarios**:

1. **Given** an admin is authenticated, **When** they navigate to the Admin area, **Then** they
   see platform-wide statistics including total users, hotels, active bookings, and revenue.
2. **Given** a non-admin user attempts to access /admin, **When** the route is resolved, **Then**
   they are redirected to the home page with an "unauthorised" message.

---

### User Story 5 – Customer Reviews Hotel (Priority: P3)

A customer who has completed a stay submits a star rating and written review for the hotel.

**Why this priority**: Reviews improve listing quality and build trust, but are supplementary to
the core booking loop.

**Independent Test**: Log in as a customer with a past booking, navigate to the hotel page, submit
a review, and verify it appears in the reviews section.

**Acceptance Scenarios**:

1. **Given** a logged-in customer with a completed booking, **When** they open the hotel page and
   submit a review with a rating (1–5) and comment, **Then** the review appears in the hotel's
   review list.
2. **Given** a user without a completed booking, **When** they try to access the review form,
   **Then** the form is hidden and a note indicates "Only guests who have stayed here can review."

---

### Edge Cases

- What happens when a search returns zero results? A friendly "no hotels found" state with a
  suggestion to adjust dates or location is shown.
- How does the system handle a network timeout on booking submission? An inline error message is
  shown; the form remains filled so the user can retry without re-entering data.
- What happens if the access token expires mid-session? A silent refresh is attempted; if refresh
  fails, the user is redirected to login with a "session expired" message.
- What if an owner tries to access another owner's hotel via URL manipulation? The server returns
  403 and the frontend displays an "Access Denied" page.
- What happens when the user navigates directly to a lazy-loaded route before the bundle is
  fetched? A route-level loading indicator (skeleton or spinner) is shown until the route
  component is ready.

---

## Requirements *(mandatory)*

### Functional Requirements

#### Authentication & Session

- **FR-001**: The application MUST provide a Login page (`/auth/login`) and a Registration page
  (`/auth/register`) for credential-based authentication.
- **FR-002**: Access tokens MUST be stored in memory (application state) only — never in
  `localStorage` or `sessionStorage`.
- **FR-003**: The application MUST silently refresh the access token using an HttpOnly refresh
  cookie when a 401 response is received, then automatically retry the original request once.
- **FR-004**: On logout or token refresh failure, all in-memory auth state MUST be cleared and
  the user MUST be redirected to the login page.

#### Routing & Navigation

- **FR-005**: The application MUST implement client-side routing with the following pages:
  - `/` — Home
  - `/hotels/search` — Hotel Search Results
  - `/hotels/:id` — Hotel Details
  - `/bookings/new` — New Booking
  - `/bookings/my` — My Bookings (customer, protected)
  - `/auth/login` — Login
  - `/auth/register` — Register
  - `/owner/dashboard` — Owner Dashboard (owner role, protected)
  - `/owner/hotels` — Owner Hotels Management (owner role, protected)
  - `/owner/rooms` — Owner Rooms Management (owner role, protected)
  - `/owner/bookings` — Owner Booking List (owner role, protected)
  - `/admin/overview` — Admin Platform Overview (admin role, protected)
  - `**` — 404 Not Found
- **FR-006**: Route guards MUST prevent unauthenticated users from accessing protected routes and
  redirect them to `/auth/login` with a `returnUrl` query parameter.
- **FR-007**: Role-based route guards MUST prevent customers from accessing owner/admin routes and
  vice-versa, redirecting to the home page with an "unauthorised" toast notification.
- **FR-008**: Page-level route components MUST be lazy-loaded (code-split) to minimise initial
  bundle size.

#### Hotel Search & Discovery

- **FR-009**: The Home page MUST provide a search form with fields for: destination (city/name),
  check-in date, check-out date, and number of guests.
- **FR-010**: The Hotel Search page MUST display a list of hotels matching the search criteria,
  each showing name, location, star rating, thumbnail image, and lowest room price per night.
- **FR-011**: Users MUST be able to view a Hotel Details page showing description, amenities,
  gallery images, available rooms with prices, and submitted reviews.

#### Booking Flow

- **FR-012**: The Booking page MUST display a booking summary (hotel name, room type, dates,
  guest count, total price including GST) before the user confirms.
- **FR-013**: After successful booking submission, the application MUST display a confirmation
  screen with the booking reference number.
- **FR-014**: The "My Bookings" page MUST list all bookings for the logged-in customer, showing
  status (pending, confirmed, cancelled), dates, and hotel/room name.

#### Owner Management

- **FR-015**: The Owner Dashboard MUST display summary metrics: total hotels, total rooms, total
  bookings, and recent booking activity.
- **FR-016**: Owners MUST be able to create, edit, and (soft-)delete hotels from the Hotels
  Management page.
- **FR-017**: Owners MUST be able to add and manage rooms (price, capacity, description, images)
  per hotel from the Rooms Management page.
- **FR-018**: Owners MUST be able to view incoming bookings filtered by hotel, date range, and
  status.

#### Admin

- **FR-019**: The Admin Overview page MUST display platform-wide statistics: total registered
  users, total hotels, total bookings, and total revenue.
- **FR-020**: Admin routes MUST only be accessible to users with the `Admin` role.

#### Angular-Specific Architecture Requirements

- **FR-021**: All components MUST be standalone components (no `NgModule` declarations).
- **FR-022**: State management MUST use Angular Signals (`signal()`, `computed()`, `effect()`) for
  reactive state; no third-party state library is required.
- **FR-023**: The application MUST use the new Angular template control-flow syntax
  (`@if`, `@else`, `@for`, `@empty`, `@switch`, `@case`, `@default`) introduced in Angular 17,
  replacing `*ngIf` and `*ngFor` structural directives.
- **FR-024**: `@defer` blocks MUST be used for non-critical UI sections (e.g., hotel reviews,
  amenity lists, image galleries) to improve initial load performance.
- **FR-025**: Dependency injection MUST use the `inject()` function inside constructors or
  initialisation contexts; constructor parameter injection MUST NOT be used in new code.
- **FR-026**: All HTTP communication MUST go through a single Angular `HttpClient` service
  instance provided via `provideHttpClient(withInterceptors([...]))` functional interceptors.
- **FR-027**: The HTTP interceptor pipeline MUST include:
  - An auth interceptor that attaches the in-memory access token as a `Bearer` header.
  - A refresh interceptor that handles 401 responses with token refresh and request retry.
- **FR-028**: Forms MUST use Angular Reactive Forms (`FormGroup`, `FormControl`, validators);
  template-driven forms MUST NOT be used.
- **FR-029**: Route configuration MUST use functional route guards (`canActivate`, `canMatch`)
  instead of class-based guards.
- **FR-030**: The application MUST use the `provideRouter()` bootstrap API with `withViewTransitions()` for animated route transitions.
- **FR-031**: Styling MUST use Tailwind CSS (utility-first) consistent with the existing design
  language; Angular Material components MAY be used for form controls and modals.

### Key Entities

- **AuthState**: In-memory signal holding `{ userId, email, role, accessToken }` or `null`.
- **Hotel**: Represents a hotel listing with id, name, location, star rating, amenities, images,
  and owner reference.
- **Room**: Belongs to a hotel; has type, description, capacity, price per night, and images.
- **Booking**: Links a customer to a room and date range; has status, booking reference, and
  computed total price including GST.
- **Review**: Submitted by a customer against a hotel; has rating (1–5), comment, and timestamp.
- **SearchQuery**: Transient value object holding destination, check-in/out dates, and guest count
  used to drive search results.

---

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A first-time visitor can discover a hotel and complete a booking in under 5 minutes.
- **SC-002**: Hotel search results appear within 2 seconds of form submission on a standard
  broadband connection.
- **SC-003**: Initial page load (Largest Contentful Paint) is under 2.5 seconds on a mid-range
  mobile device.
- **SC-004**: The application ships zero runtime errors on initial load across the three most
  recent versions of Chrome, Firefox, and Safari.
- **SC-005**: All 14 defined routes resolve to the correct page without a full browser reload,
  and all protected routes correctly redirect unauthorised users.
- **SC-006**: Lazy-loaded route bundles each weigh less than 150 KB (gzipped), keeping the
  initial bundle small.
- **SC-007**: 100% of forms provide inline validation feedback before submission, reducing
  server-round-trips for invalid inputs.

---

## Assumptions

- Angular 21 (or the latest stable Angular release available at the time of implementation) will
  be used; all features described here align with the Angular 17+ stable API surface.
- The existing ASP.NET Core backend API contract is unchanged; this migration is frontend-only.
- Tailwind CSS will be configured through the Angular CLI build pipeline; no separate Vite config
  is required.
- `@angular/ssr` (Server-Side Rendering) and full hydration are out of scope for the initial
  migration; the app will be a client-side rendered SPA deployed to Azure Static Web Apps.
- The existing SQL Server database and all backend services remain untouched.
- The existing colour palette, spacing, and typography from the Vue frontend's Tailwind
  configuration will be carried forward into the Angular project.
- Node.js ≥ 20 LTS is available in the development environment.
- A single Angular workspace will be created under `frontend/` replacing the existing Vue project;
  the old Vue source files will be archived or deleted as part of the task execution.
- `date-fns` or the built-in Angular date pipe will replace `Day.js` for date formatting.
- Unit tests will use Jest (via `jest-preset-angular`) aligned with the Angular CLI testing setup.
