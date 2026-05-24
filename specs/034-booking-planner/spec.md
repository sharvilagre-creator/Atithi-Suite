# Feature Specification: Admin Booking Planner

**Feature Branch**: `034-booking-planner`  
**Created**: 2026-05-20  
**Status**: Draft  
**Input**: User description: "Plan and develop Admin Booking Planner with Day / Week / Month / Room Rack / List views, Dapper stored procedures, responsive company-standard UI."

## User Scenarios & Testing

### User Story 1 - Weekly Room Rack (Priority: P1)

As a front office admin, I can open Front Office -> Booking Planner and see rooms as rows with bookings as timeline bars across selected stay dates.

**Why this priority**: The room rack is the highest-value operational view because it shows availability, occupancy, maintenance, and room assignment conflicts together.

**Independent Test**: Select a hotel and a week; verify rooms, date columns, booking bars, room status, maintenance blocks, and booking quick view are displayed.

**Acceptance Criteria**:

1. **Given** a hotel with rooms and reservations, **When** the admin opens Booking Planner, **Then** the default view shows a 7-day room rack.
2. **Given** a booking occupies a room across multiple nights, **When** the rack loads, **Then** a horizontal booking bar spans the overlapping dates and shows guest, booking number, status, and payment status.
3. **Given** a room has an active maintenance or room block, **When** its date range overlaps the visible dates, **Then** the block is visible and labelled.
4. **Given** many rooms exist, **When** Week or Room Rack view is open, **Then** rack rows are virtualized, grouped by floor and room type, and keep the room column/date header sticky while scrolling.

### User Story 2 - Daily Operations (Priority: P1)

As reception staff, I can switch to Today or Day view and work through arrivals, departures, in-house guests, available rooms, and pending no-shows.

**Why this priority**: Daily check-in/check-out activity is the front desk's primary workflow.

**Independent Test**: Select Day view for a known date; verify summaries, arrival/departure/in-house sections, and action links.

**Acceptance Criteria**:

1. **Given** bookings exist for the selected date, **When** Day view loads, **Then** Arrivals, Departures, In-house, Available Rooms, and Occupancy totals are shown.
2. **Given** a selected arrival has a balance, **When** the booking quick drawer opens, **Then** Collect Payment and Check-in actions are available.

### User Story 3 - Month Management View (Priority: P2)

As a manager, I can switch to Month view and inspect daily booking counts, arrivals, departures, occupancy, revenue, and available rooms.

**Why this priority**: Managers need a compact overview for demand and occupancy planning.

**Independent Test**: Select Month view for May 2026; verify a calendar grid with daily summary values and date drill-down.

**Acceptance Criteria**:

1. **Given** a selected month, **When** Month view loads, **Then** each day cell shows total bookings, arrivals, departures, in-house count, occupancy percentage, revenue, and available rooms.
2. **Given** a day cell is clicked, **When** the click completes, **Then** the planner switches to Day view for that date.

### User Story 4 - Searchable List View (Priority: P2)

As an admin, I can switch to List view and scan bookings in a table with filters and actions.

**Why this priority**: Calendar views are visual; list view supports search, export readiness, and bulk operational review.

**Independent Test**: Apply status/payment/source filters; verify table rows match and each row has View/Edit/Payment/Check-in/Checkout actions.

**Acceptance Criteria**:

1. **Given** filters are selected, **When** the planner reloads, **Then** the booking list respects Hotel, Date Range, Room Type, Floor, Booking Status, Payment Status, Source, and Search filters.
2. **Given** a booking is clicked, **When** the quick drawer opens, **Then** full booking, edit, collect payment, check-in, checkout, cancel, print voucher, and send confirmation commands are visible as appropriate.

## Edge Cases

- Empty hotel/date ranges show a clear empty state without breaking the planner layout.
- Unassigned bookings appear in Day/List views and are marked as "Unassigned" in the quick view.
- Multi-room bookings render one rack segment per assigned room when physical room assignments exist.
- Checkout dates are treated as non-occupied nights but still display departure indicators.
- Active blocks and maintenance ranges are shown even when there is no guest booking.
- Date ranges larger than the planner limit are rejected by the backend.

## Requirements

### Functional Requirements

- **FR-001**: System MUST expose Front Office -> Booking Planner in the admin menu.
- **FR-002**: System MUST support `Today`, `Day`, `Week`, `Month`, `Room Rack`, and `List` planner modes.
- **FR-003**: System MUST default to Week Room Rack for operational booking planning.
- **FR-004**: System MUST show filters for Hotel, Date, Room Type, Floor, Booking Status, Payment Status, Source, and Search where applicable.
- **FR-004a**: System MUST provide Today, Previous, and Next date navigation controls in the planner toolbar.
- **FR-005**: System MUST show summary cards for Arrivals, Departures, In-house, Available Rooms, Occupancy, and Revenue.
- **FR-006**: System MUST render status badges with text for booking and payment status.
- **FR-006a**: System MUST always show a status legend for Confirmed, Checked-in, Checked-out, Hold, Pending Payment, Cancelled, No-show, Maintenance, and Out of Order.
- **FR-007**: System MUST render room operational, occupancy, housekeeping, maintenance, and assignability state.
- **FR-008**: System MUST open a booking quick drawer when a booking bar or list row is selected.
- **FR-009**: System MUST open room details with room type, building, floor, housekeeping, maintenance, occupancy, current guest, and upcoming booking when a room row/number is selected.
- **FR-010**: Empty room/date clicks MUST navigate to New Reservation with hotel, room, room type, and check-in date pre-filled where possible.
- **FR-011**: API reads for the booking planner MUST use Dapper and stored procedures.
- **FR-012**: API changes MUST be OpenAPI-documented through controller response metadata and contract docs.
- **FR-013**: Booking, room readiness, and assignment rules remain backend-owned; the planner only displays authoritative backend read models.
- **FR-014**: Clicking a rack date header MUST open a Date Summary drawer with arrivals, departures, in-house guests, available rooms, blocked rooms, occupancy, and revenue.

### Operational Requirements

- **OR-001**: No new base tables are required for the first planner slice; add stored procedures as SQL deployment artifacts.
- **OR-002**: Planner reads do not mutate booking, payment, room inventory, or permissions, so no new audit events are required for read endpoints.
- **OR-003**: Rollback can remove the new planner controller/service/repository and SQL stored procedures without data migration.

### Key Entities

- **Planner Room**: Physical room row with room type, floor, housekeeping, maintenance, occupancy, operational, and assignability attributes.
- **Planner Booking**: Reservation timeline item with booking, guest, room, stay dates, status, payment, balance, and source data.
- **Room Block**: Active room block or maintenance interval that prevents booking/assignment.
- **Daily Summary**: Date-level arrivals, departures, in-house, available rooms, occupancy, and revenue.

## Success Criteria

- **SC-001**: Admin can identify occupied and available rooms for a 7-day period from one screen.
- **SC-002**: Admin can switch among all requested planner modes without a full page reload.
- **SC-003**: Day and Month summaries load from backend contracts rather than recalculating business-critical values in Angular.
- **SC-004**: Planner UI remains usable at desktop, tablet, and mobile widths with scrollable rack/list regions.

## Assumptions

- Existing booking, room, room assignment, room block, maintenance, and payment tables are the source of truth.
- Existing check-in, checkout, payment, booking view/edit routes remain the action destinations.
- Export/print/send-confirmation buttons can be displayed as disabled/readiness actions unless existing endpoints already exist.
- Floor filter uses the existing numeric `FloorId` from room setup.
