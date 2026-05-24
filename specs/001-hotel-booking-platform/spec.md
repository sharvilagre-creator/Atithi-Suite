# Feature Specification: Atithi Suite – Hotel Booking Platform

**Feature Branch**: `001-hotel-booking-platform`
**Created**: 2026-04-26
**Status**: Draft

## User Scenarios & Testing *(mandatory)*

### User Story 1 – Customer Searches and Books a Room (Priority: P1)

A customer visits the platform, searches for available hotels in a city for specific dates and guest
count, browses room options, selects a room type, and completes a booking with payment. After check-out
they receive confirmation and their booking appears in their booking history.

**Why this priority**: This is the primary revenue-generating flow of the platform. Without a working
end-to-end booking journey there is no business value. All other stories serve or support this story.

**Independent Test**: A test customer account can search for a hotel in a city, view available room
types for chosen dates, complete a booking and see it listed in "My Bookings" with status Confirmed.

**Acceptance Scenarios**:

1. **Given** a customer is logged in, **When** they search for hotels in a city with check-in date,
   check-out date, and number of guests, **Then** only hotels with rooms available for the entire
   requested date range and sufficient guest capacity are shown.
2. **Given** search results are displayed, **When** the customer selects a room type and submits a
   booking, **Then** a booking record is created with status Pending and the customer is directed
   to complete payment.
3. **Given** a booking is Pending, **When** the customer completes payment via the payment gateway,
   **Then** the booking status changes to Confirmed, the room is marked unavailable for those dates,
   and the customer cannot double-book the same room.
4. **Given** two customers attempt to book the same room for overlapping dates simultaneously,
   **When** both submit at the same moment, **Then** only one booking succeeds; the other receives
   a clear "room no longer available" error.
5. **Given** a confirmed booking is 24+ hours before check-in, **When** the customer cancels,
   **Then** the booking status changes to Cancelled and the room dates are freed for future bookings.
6. **Given** a confirmed booking is less than 24 hours before check-in, **When** the customer
   attempts to cancel, **Then** cancellation is rejected with a clear policy message.

---

### User Story 2 – Hotel Owner Sets Up and Manages a Hotel (Priority: P2)

A hotel owner registers on the platform, creates one or more hotels with address details, star rating,
check-in/check-out times, and amenities. They define room types with pricing and add individual
physical rooms. They can update hotel details, activate/deactivate rooms, and block specific dates
from being bookable.

**Why this priority**: Without hotels and rooms on the platform, customers have nothing to search or
book. The owner supply-side must be functional before any customer journey is meaningful.

**Independent Test**: A test owner account can create a hotel, add a room type, add a physical room,
and the room appears as available when searched from a customer session.

**Acceptance Scenarios**:

1. **Given** a logged-in hotel owner, **When** they create a hotel with name, address, star rating,
   check-in/check-out times, and at least one amenity, **Then** the hotel is saved and visible to
   customers in search results once active.
2. **Given** an active hotel, **When** the owner adds a room type (name, max guests, base price)
   and then adds physical rooms under that type, **Then** those rooms are immediately bookable for
   the next 365 days.
3. **Given** a hotel owned by Owner A, **When** Owner B attempts to edit or delete it, **Then** the
   request is rejected with an access-denied response.
4. **Given** an active room, **When** the owner blocks specific dates via the availability calendar,
   **Then** those dates appear as unavailable in customer searches.
5. **Given** a hotel is deactivated by the owner, **When** a customer searches, **Then** that hotel
   does not appear in results.

---

### User Story 3 – User Account Registration and Authentication (Priority: P3)

Any visitor can register as a customer or hotel owner, log in securely, and maintain a persistent
authenticated session. Sessions are automatically renewed without requiring re-login during normal
use. Users can log out, invalidating their session across all devices.

**Why this priority**: Authentication gates all personalised actions (booking, hotel management).
It is foundational but testable in isolation — a working login/logout cycle delivers standalone value.

**Independent Test**: A new user registers, logs in, and verifies their account details are
accessible. Closing and reopening the browser retains the session. Logging out prevents further
access to protected pages.

**Acceptance Scenarios**:

1. **Given** a visitor provides a unique email, name, password, and role (Customer or Owner),
   **When** they register, **Then** an account is created and they are logged in.
2. **Given** an existing account, **When** the user logs in with correct credentials, **Then** they
   receive an active session and are redirected to their role-appropriate home page.
3. **Given** an active session has been idle, **When** the user makes a request, **Then** the
   session is silently renewed without interrupting the user's workflow.
4. **Given** an authenticated user, **When** they log out, **Then** the session is invalidated and
   any attempt to use the old session is rejected.
5. **Given** a login attempt with incorrect credentials, **When** submitted, **Then** an error is
   shown and the account is not locked after fewer than 5 attempts.

---

### User Story 4 – Customer Views and Manages Bookings (Priority: P4)

A logged-in customer can view all their current and past bookings, see booking details (hotel, room
type, dates, amounts, status), and manage eligible bookings (cancel within policy window).

**Why this priority**: Post-booking visibility is essential for customer trust and repeat usage.
It depends on Story 1 (bookings must exist) but delivers independent value as a read/manage flow.

**Independent Test**: A customer with at least one existing booking can navigate to "My Bookings",
see the booking with correct details, and cancel an eligible booking.

**Acceptance Scenarios**:

1. **Given** a logged-in customer, **When** they navigate to My Bookings, **Then** all their
   bookings are listed with hotel name, dates, total amount, and current status.
2. **Given** a confirmed booking that is 24+ hours before check-in, **When** the customer cancels
   it, **Then** the status updates to Cancelled immediately.
3. **Given** a completed (past) booking, **When** the customer views it, **Then** it remains
   visible in their history with a Confirmed or Cancelled status.

---

### User Story 5 – Customer Submits a Post-Stay Review (Priority: P5)

After completing a stay (check-out date has passed and booking is Confirmed), a customer can leave
a 1–5 star rating and optional written comment for the hotel. One review per booking is permitted.
Reviews are visible to all visitors on the hotel details page.

**Why this priority**: Reviews build platform trust and help future customers make decisions. Depends
on completed bookings (Story 1 + 4) but is independently deliverable as a post-stay action.

**Independent Test**: A customer with a completed confirmed booking can submit a review with a star
rating and comment. The review appears on the hotel's public page immediately. A second review
attempt on the same booking is rejected.

**Acceptance Scenarios**:

1. **Given** a customer has a completed, confirmed booking, **When** they submit a rating (1–5)
   and optional comment, **Then** the review is saved and visible on the hotel's public page.
2. **Given** a customer attempts to review the same booking twice, **When** they submit the second
   review, **Then** it is rejected with a clear "already reviewed" message.
3. **Given** a booking that is still Pending or Cancelled, **When** the customer attempts to review,
   **Then** the review option is not available.
4. **Given** reviews exist for a hotel, **When** any visitor views the hotel page, **Then** the
   average star rating and individual reviews are displayed.

---

### User Story 6 – Hotel Owner Views Revenue and Occupancy Dashboard (Priority: P6)

A logged-in hotel owner can view an aggregated dashboard showing, for each of their hotels: total
bookings in the last 30 days, confirmed revenue, and occupancy rate. They can also see a list of
current and upcoming bookings across all their properties.

**Why this priority**: Owner retention depends on actionable business insights. This story depends
on hotels, rooms, and bookings (Stories 2 + 1) being in place.

**Independent Test**: An owner with at least one hotel and one confirmed booking can view their
dashboard and see correct revenue and booking count figures.

**Acceptance Scenarios**:

1. **Given** a logged-in owner, **When** they open the dashboard, **Then** each of their hotels
   shows total bookings count, confirmed revenue total, and occupancy percentage for the last
   30 days.
2. **Given** a new confirmed booking arrives for one of the owner's hotels, **When** the owner
   refreshes the dashboard, **Then** the updated figures reflect the new booking.
3. **Given** the owner navigates to the bookings list, **When** viewed, **Then** all current and
   upcoming bookings across their hotels are listed with guest name, dates, room, and status.

---

### User Story 7 – Admin Manages Platform Users and Hotels (Priority: P7)

A platform administrator can view all registered users and all hotels on the platform. They can
deactivate a hotel (removing it from search results without deleting data) or deactivate a user
account. They can view platform-wide booking and revenue statistics.

**Why this priority**: Admin controls are operational safeguards. They are lowest priority because
the platform can launch and operate without admin tooling in the very earliest stages.

**Independent Test**: An admin account can view the full user list, view all hotels, deactivate a
test hotel, and confirm it no longer appears in customer searches.

**Acceptance Scenarios**:

1. **Given** a logged-in admin, **When** they navigate to the platform overview, **Then** they see
   total registered users, total active hotels, total bookings, and total confirmed revenue.
2. **Given** the admin views the hotel list, **When** they deactivate a hotel, **Then** the hotel
   no longer appears in customer search results but all booking history is preserved.
3. **Given** the admin views the user list, **When** they deactivate a user account, **Then** that
   user can no longer log in until reactivated.
4. **Given** an admin attempts to access owner-only or customer-only sections, **When** viewing,
   **Then** admin-specific controls are visible; owner/customer controls are not mixed in.

---

### Edge Cases

- What happens when a customer tries to book for check-in = check-out (zero nights)?
  → Booking is rejected with a "minimum one night stay" validation error.
- What happens when all rooms of a type become booked mid-search?
  → The booking submission fails with "room no longer available"; the customer is prompted to search again.
- What happens when a payment gateway call times out?
  → The booking remains in Pending status; the customer can retry payment or cancel the pending booking.
- What happens when an owner deletes a room type that has future confirmed bookings?
  → Deletion is blocked until all future confirmed bookings are resolved (cancelled or completed).
- What happens when a customer searches with check-out before check-in?
  → Search is rejected immediately with a date validation error before any hotel lookup occurs.

---

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The platform MUST support three distinct user roles: Admin, Hotel Owner, and Customer.
- **FR-002**: Any visitor MUST be able to register an account by providing name, unique email,
  password, and role (Customer or Owner).
- **FR-003**: Registered users MUST be able to log in with email and password and maintain a
  persistent authenticated session without needing to re-enter credentials during normal use.
- **FR-004**: Sessions MUST be silently renewed in the background without interrupting the user.
- **FR-005**: Users MUST be able to log out, which invalidates their current session on all devices.
- **FR-006**: Hotel owners MUST be able to create, update, and deactivate hotels they own. They MUST
  NOT be able to modify hotels owned by other users.
- **FR-007**: Hotel owners MUST be able to define room types (name, guest capacity, base price) and
  add individual physical rooms under each type.
- **FR-008**: When a physical room is added, the system MUST automatically make it bookable for the
  next 365 days.
- **FR-009**: Hotel owners MUST be able to block specific dates on a room's availability calendar,
  making those dates unavailable for customer booking.
- **FR-010**: Customers MUST be able to search for available hotels by city, check-in date,
  check-out date, and number of guests. Results MUST only include hotels with sufficient available
  rooms for the full requested date range.
- **FR-011**: Customers MUST be able to view a hotel's details including description, star rating,
  amenities, address, check-in/check-out times, available room types, pricing, and reviews.
- **FR-012**: Customers MUST be able to create a booking for a selected room type and date range.
  The system MUST prevent double-booking even under simultaneous concurrent requests.
- **FR-013**: Customers MUST be directed to an external payment gateway to complete payment for a
  booking. Booking status MUST change to Confirmed only after payment is verified.
- **FR-014**: Customers MUST be able to view all their bookings (current and historical) with full
  details and current status.
- **FR-015**: Customers MUST be able to cancel a confirmed booking at least 24 hours before check-in.
  Cancellations within 24 hours of check-in MUST be rejected.
- **FR-016**: Customers who have completed a confirmed stay MUST be able to submit a 1–5 star rating
  and optional comment for the hotel. Each booking MUST allow at most one review.
- **FR-017**: Hotel owners MUST have access to a dashboard showing per-hotel booking counts,
  confirmed revenue, and room occupancy rate for the last 30 days.
- **FR-018**: Admins MUST be able to view all users, all hotels, and platform-wide statistics
  (total bookings, total revenue).
- **FR-019**: Admins MUST be able to deactivate any hotel or user account. Deactivated hotels MUST
  not appear in search results. Deactivated users MUST not be able to log in.
- **FR-020**: GST MUST be calculated and displayed separately from base room price in all booking
  summaries and confirmations (12% for stays under ₹7,500/night; 18% for ₹7,500 and above).

### Key Entities

- **User**: A registered person with a role (Admin, Owner, Customer), credentials, and contact info.
- **Hotel**: A property owned by a User (Owner), with a location, description, star rating, and
  operational times. Can have multiple room types and amenities.
- **Room Type**: A category of room within a hotel (e.g., Deluxe Double), with guest capacity and
  base nightly price. Contains one or more physical rooms.
- **Room**: A single physical room belonging to a room type. Has a room number and availability
  calendar for each day.
- **Booking**: A reservation linking a customer, hotel, one or more rooms, and a date range. Has a
  status (Pending → Confirmed / Cancelled / Refunded) and financial totals.
- **Payment**: A financial transaction record associated with a booking, recording the gateway
  provider, transaction reference, amount, and status.
- **Review**: A post-stay rating and comment left by a customer for a hotel, linked to exactly one
  completed booking.
- **Amenity**: A named hotel feature (e.g., WiFi, Pool) assignable to multiple hotels.

---

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A customer can complete the full journey from search to confirmed booking in under
  5 minutes under normal conditions.
- **SC-002**: Search results for a given city and date range are returned in under 2 seconds for
  typical query volumes.
- **SC-003**: Zero double-bookings occur under concurrent booking attempts for the same room and
  dates (enforced by transactional locking).
- **SC-004**: A hotel owner can set up a new hotel with at least one room type and two physical
  rooms within 10 minutes of first login.
- **SC-005**: 100% of booking cancellation requests outside the 24-hour window succeed; 100% of
  requests within the 24-hour window are rejected with a clear message.
- **SC-006**: Post-stay review submission succeeds on the first attempt for 99% of eligible
  bookings.
- **SC-007**: Platform supports a minimum of 3 simultaneous hotel owners each managing up to 10
  hotels with 50 rooms each without performance degradation.
- **SC-008**: All admin deactivation actions (hotel or user) take effect immediately — deactivated
  hotels MUST disappear from search results within one page refresh.

---

## Assumptions

- The platform targets the Indian market; INR (₹) is the primary currency and Indian GST rates apply.
- Payment processing is handled by an external gateway (Razorpay or Stripe); the platform stores
  only the transaction reference and status, not card details.
- Image upload for hotels is out of scope for the initial release; hotels can be described by text
  and amenity tags only.
- Email notification (booking confirmations, cancellations) is out of scope for v1 but the
  data model must not preclude adding it later.
- A "completed stay" is defined as a booking with status Confirmed whose check-out date is in the
  past; there is no separate "Checked Out" status in v1.
- Mobile-responsive web is the target; native mobile apps are out of scope for v1.
- Multi-language support is out of scope for v1; the platform operates in English only.
- The 365-day advance booking window is fixed for v1; per-hotel configurable windows are future work.
