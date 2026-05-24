# Feature Specification: Booking List and Booking View/Edit

**Feature Branch**: `020-booking-list-view-edit`  
**Created**: 2026-05-13  
**Status**: Draft  
**Input**: User description: "Let admin/front desk users search all bookings, filter bookings by day/week/month/status, open booking details, edit allowed booking information, view guests, rooms, payments, daily rates, status history, and perform safe booking modifications."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Search and Filter Bookings (Priority: P1)

Admin and front desk users open Front Office -> Booking List and search operational bookings by hotel, date type, date range, status, payment status, source, room type, customer type, booking type, and free text.

**Why this priority**: This is the main daily operations screen. Reception needs arrivals, departures, in-house guests, unpaid bookings, and confirmed/cancelled/no-show views before any detail or edit workflow is useful.

**Independent Test**: Seed bookings across multiple dates, statuses, sources, room types, customers, and payment states; call the list API and use the Angular page filters to verify the same paged rows and summary totals are returned.

**Acceptance Criteria**:

1. **Given** a user with `booking.list`, **When** they open `/admin/front-office/bookings`, **Then** the page loads bookings for the selected hotel using a default date filter suitable for front desk operations.
2. **Given** Date Type is Check-in Date and From/To are 2026-05-13, **When** Search is run, **Then** all arrivals on 2026-05-13 are returned.
3. **Given** Date Type is Checkout Date and From/To are 2026-05-13, **When** Search is run, **Then** all departures on 2026-05-13 are returned.
4. **Given** Date Type is Stay Date and From/To are 2026-05-13, **When** Search is run, **Then** confirmed or checked-in bookings with `CheckInDate <= 2026-05-13` and `CheckoutDate > 2026-05-13` are returned.
5. **Given** a search term matching booking number, guest name, mobile, or email, **When** Search is run, **Then** matching bookings are returned within the selected hotel and date constraints.
6. **Given** the filtered result has more than one page, **When** the user changes page or sort order, **Then** the grid updates without losing filters.

---

### User Story 2 - Review Booking Details (Priority: P1)

Admin and front desk users open a booking to see a complete readonly profile: summary, stay and rooms, customer, guests, price breakdown, payments, notes/requests, documents where available, and status history.

**Why this priority**: Walk-in and new-reservation flows already redirect to `/admin/front-office/bookings/{bookingId}/view`; the detail page is the shared operational destination.

**Independent Test**: Open a seeded booking detail and verify one API response supplies the header and all MVP tabs without requiring separate tab loads.

**Acceptance Criteria**:

1. **Given** a user with `booking.view`, **When** they open `/admin/front-office/bookings/{bookingId}/view`, **Then** the header shows booking number, booking status, payment status, primary guest, hotel, dates, nights, total, paid, and balance.
2. **Given** a booking has room lines and daily rates, **When** the Stay & Rooms tab is opened, **Then** room type, rate plan, room counts, guest counts, line status, and daily rate snapshots are visible.
3. **Given** a booking has customer, guest, payment, and status history records, **When** the relevant tabs are opened, **Then** those records are displayed with clear status text.
4. **Given** no audit log infrastructure exists for a field-level audit tab, **When** the page renders, **Then** lifecycle history uses `BookingStatusHistories` and the audit tab is either omitted or marked future without blocking the MVP.

---

### User Story 3 - Quick View and Row Actions (Priority: P2)

Front desk users can inspect a booking from the list without leaving the page and access safe current actions or disabled future actions.

**Why this priority**: Reception often needs a fast answer before deciding whether to open the full page.

**Independent Test**: Click a grid row or quick-view action and verify the drawer presents booking number, guest, mobile, stay dates, room summary, statuses, amounts, and navigation actions.

**Acceptance Criteria**:

1. **Given** a booking row, **When** the user opens quick view, **Then** a side drawer displays the operational summary and safe actions.
2. **Given** current MVP actions are View and Edit, **When** the action menu is opened, **Then** future actions such as collect payment, cancel, no-show, assign room, check-in, checkout, and invoice are hidden or disabled.
3. **Given** a booking number is visible in the grid, **When** it is clicked, **Then** the user navigates to the booking view page.

---

### User Story 4 - Basic Safe Edit (Priority: P2)

Admin and front desk users edit low-risk booking data based on booking status: customer details, guest details, notes, special request, source reference number, and expected arrival time.

**Why this priority**: The first edit slice helps correct operational data without touching inventory, pricing, or payments directly.

**Independent Test**: Open an editable booking, update allowed fields, save, and verify only allowed fields changed, RowVersion was checked, and status/payment totals were not directly modified.

**Acceptance Criteria**:

1. **Given** a booking in Draft, Hold, PendingPayment, Confirmed, or CheckedIn status, **When** edit opens, **Then** only fields allowed for that status are enabled.
2. **Given** a booking in CheckedOut, Cancelled, NoShow, or Expired status, **When** edit opens, **Then** the record is readonly except future notes/documents behavior if explicitly allowed.
3. **Given** a user edits customer details, **When** Save is clicked, **Then** backend validates customer rules and persists the change with actor and timestamp.
4. **Given** a user edits guests, **When** Save is clicked, **Then** backend enforces exactly one primary guest and at least one primary adult guest.
5. **Given** a stale RowVersion, **When** Save is attempted, **Then** the API returns a conflict and the UI asks the user to refresh.

---

### User Story 5 - Prepare Major Modification Flow (Priority: P3)

Admin and front desk users can preview high-risk stay/room changes through backend quote and availability checks before apply-modification is implemented.

**Why this priority**: Changing dates, room type, room count, or rate plan affects inventory and price, so it must be designed as a backend transaction and can follow the MVP.

**Independent Test**: Request a modification quote for a confirmed booking and verify old/new dates, room summary, totals, difference, and availability are returned without mutating the booking.

**Acceptance Criteria**:

1. **Given** a user changes dates, room type, room count, or rate plan, **When** they request a modification quote, **Then** backend checks availability and recalculates price without saving.
2. **Given** a quote increases price, **When** preview is shown, **Then** the additional balance and expected payment status impact are shown.
3. **Given** a quote decreases price, **When** preview is shown, **Then** refund due is shown without processing a refund.
4. **Given** apply-modification is not in MVP, **When** the UI renders, **Then** apply can remain disabled or hidden until the transactional backend endpoint is built.

### Edge Cases

- Date range is missing, From Date is after To Date, or date range exceeds one year.
- Hotel filter is missing for users without global access.
- Stay Date range overlaps checkout-exclusive nights and excludes checkout date.
- Search text contains whitespace, mixed case, mobile punctuation, or partial booking number.
- Booking belongs to another hotel or tenant scope.
- Booking was deleted or archived.
- Payment rows contain failed/refunded records and must not inflate paid amount.
- Booking has no payments, no documents, no status history, or multiple room lines.
- Customer or guest is blacklisted.
- OTA/source reference would duplicate another booking.
- RowVersion conflict occurs during edit.
- Future action is visible but module is not implemented.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST expose `GET /api/v1/hotels/{hotelId}/bookings` for paged booking search with filters, sorting, and summary totals.
- **FR-002**: Booking list filters MUST include hotel, date type, from date, to date, booking status, payment status, booking source, room type, customer type, booking type, and search text.
- **FR-003**: Date Type MUST support Check-in Date, Checkout Date, Created Date, Stay Date/In-house Date, Cancelled Date, and No-show Date.
- **FR-004**: Stay Date filtering MUST use checkout-exclusive logic: `CheckInDate <= stayDate` and `CheckoutDate > stayDate`; for in-house quick filters it MUST limit to active operational statuses such as Confirmed and CheckedIn.
- **FR-005**: Booking List MUST provide quick filters for Today, Tomorrow, This Week, This Month, Arrivals Today, Departures Today, In-house Today, Unpaid, Hold Bookings, Pending Payment, Cancelled, and No-show.
- **FR-006**: Booking List summary cards MUST be calculated from the same filtered dataset as the grid and include total bookings, confirmed, checked-in, cancelled, no-show, unpaid, partially paid, total revenue, total paid, and total balance.
- **FR-007**: Booking List grid MUST show booking number, primary guest, mobile, hotel, check-in, checkout, nights, room summary/type, rooms, adults/children, grand total, paid amount, balance amount, booking source, booking type, booking status, payment status, created on, and actions.
- **FR-008**: Status badges MUST display readable status text and MUST NOT rely only on color.
- **FR-009**: Row actions MUST include View and Edit for MVP; Print Voucher, Send Confirmation, View Payments, View Guests, and View Status History may be shown only if implemented or disabled clearly.
- **FR-010**: Booking List MUST support quick-view drawer content and actions for view/edit navigation.
- **FR-011**: System MUST expose `GET /api/v1/bookings/{bookingId}` returning booking, customer, primary guest, guests, room lines, daily rates, payments, notes/requests, documents where available, and status history in one response.
- **FR-012**: Booking View MUST include MVP tabs for Summary, Stay & Rooms, Customer, Guests, Price Breakdown, Payments, Notes & Requests, Documents where available, and Status History.
- **FR-013**: Booking Edit MUST use a tab-based edit page at `/admin/front-office/bookings/{bookingId}/edit`; it MUST NOT reuse the New Reservation wizard.
- **FR-014**: Basic Edit MUST allow only customer details, guest details, special request, expected arrival time, remarks, and source reference number in MVP.
- **FR-015**: Booking Edit MUST enforce status-based field permissions in the backend and reflect disabled fields in Angular.
- **FR-016**: System MUST expose low-risk edit endpoints for basic booking fields, customer update, and guest update.
- **FR-017**: Backend MUST validate RowVersion or equivalent concurrency token for editable booking/customer/guest updates.
- **FR-018**: Backend MUST validate OTA/source reference uniqueness where source reference is provided.
- **FR-019**: Backend MUST enforce at least one primary adult guest and only one primary guest.
- **FR-020**: Backend MUST block or require approved override for blacklisted customer/guest changes according to existing policy.
- **FR-021**: Direct editing of financial totals, paid amount, balance, booking dates, room type, room count, and rate plan MUST NOT be allowed through basic edit.
- **FR-022**: System MUST define future `POST /api/v1/bookings/{bookingId}/modification-quote` and `POST /api/v1/bookings/{bookingId}/apply-modification` contracts; apply-modification may remain outside MVP.
- **FR-023**: Major modifications MUST be backend-owned, availability-checked, price-recalculated, audited, and transactionally applied before they can mutate confirmed bookings.
- **FR-024**: API authorization MUST support `booking.list`, `booking.view`, `booking.edit`, `booking.modify-stay`, `booking.modify-rate`, `booking.modify-guest`, `booking.modify-customer`, `booking.print-voucher`, `booking.send-confirmation`, and `booking.export`.
- **FR-025**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-026**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST verify or add read-side indexes needed for booking list filters and search in `company-standard-booking-tables.sql` and the database baseline script.
- **OR-002**: Basic edit changes MUST create audit/status/history entries where applicable without exposing sensitive guest document data.
- **OR-003**: Major booking modification design MUST document transaction, rollback, and monitoring before apply-modification is enabled.
- **OR-004**: Booking list APIs MUST use pagination and bounded date ranges for performance.

### Key Entities *(include if feature involves data)*

- **BookingListQuery**: Filter, pagination, sort, and date-type request for operational booking search.
- **BookingListRow**: Read model for one booking row and quick-view summary.
- **BookingListSummary**: Aggregated metrics calculated from filtered bookings.
- **BookingDetail**: Full booking profile including header, summary, rooms, guests, payments, notes, and status history.
- **BookingBasicEdit**: Low-risk editable fields such as special request, remarks, expected arrival time, and source reference number.
- **BookingCustomerEdit**: Editable customer/booker fields with status and blacklist validation.
- **BookingGuestEdit**: Guest add/edit/remove/primary guest operations with identity and primary-adult validation.
- **BookingModificationQuote**: Future preview of old/new stay, room, inventory, price, tax, balance, and refund due impact.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Front desk can load arrivals today, departures today, in-house today, and unpaid bookings in two clicks or fewer from Booking List.
- **SC-002**: Booking List API returns a 25-row page with summary totals in under 800 ms p95 in seeded integration tests.
- **SC-003**: Opening a booking detail uses one initial API call and renders all MVP tabs from that response.
- **SC-004**: Basic edit rejects unauthorized fields, stale RowVersion, invalid primary guest state, and duplicate OTA/source reference in automated tests.
- **SC-005**: New Reservation and Walk-in successful redirects land on a functional booking view page.
- **SC-006**: No MVP edit path can directly mutate booking financial totals or date/room inventory fields.

## Assumptions

- Existing Admin/Manager/Staff authentication and hotel/property scope checks will be reused.
- MVP focuses on Booking List, Booking View, Quick View, Basic Edit, Guest Edit, Status History, and readonly Payments.
- Collect Payment, Cancel Booking, Mark No-show, Assign Room, Check-in, Checkout, Invoice, Print Voucher, and Send Confirmation can remain disabled or future routes unless already available.
- Audit Log tab is future unless field-level audit infrastructure already exists during implementation.
- Payment paid totals use successful incoming booking payments only; failed/cancelled/refunded records remain visible in the Payments tab but do not count as paid.
- Major stay/date/room modification apply flow is designed now but implemented after MVP because it affects inventory and payment.
