# Feature Specification: Holiday / Season Demand Calendar Overlay

**Feature Branch**: `039-holiday-season-overlay`
**Created**: 2026-05-29
**Status**: Draft
**Input**: User description: "Booking Planner enhancement: add a Holiday / Season Overlay to highlight festivals, long weekends, school vacations, and local events. Treat it as a Demand Calendar layer connected to the planner, rates, and dashboard, with India-specific support for state, city, religious, school, and long-weekend calendars."

## User Scenarios & Testing

### User Story 1 - Planner Demand Overlay (Priority: P1)

As front office staff, I can turn on Holiday, Season, Local Event, Weekend, and Long Weekend overlays in the Booking Planner so high-demand dates are visible while I work in Room Rack, Week, Day, and Month views.

**Why this priority**: The planner is where staff make day-to-day inventory, booking, and staffing decisions, so visible demand context is the minimum valuable slice.

**Independent Test**: Select a hotel and date range that includes a national holiday, a weekend, and a season range; verify highlighted date headers, badges, tooltip details, and legend appear without changing existing bookings or room availability behavior.

**Acceptance Criteria**:

1. **Given** holiday or season data exists for the selected hotel and date range, **When** staff opens the Booking Planner with overlays enabled, **Then** affected dates show non-color-only labels or badges, visual highlighting, and a tooltip or drawer with the overlay details.
2. **Given** multiple overlays apply to the same date, **When** the date is displayed, **Then** the highest-priority overlay controls the main highlight while all applicable overlays remain visible in badges or details.
3. **Given** staff disables an overlay type, **When** the planner refreshes, **Then** that overlay type is hidden without hiding unrelated booking, room, block, or maintenance information.
4. **Given** no holiday or season data exists for a hotel/date range, **When** the planner loads, **Then** the planner falls back gracefully and existing planner functionality continues to work.

---

### User Story 2 - Manage Holiday Calendars And Events (Priority: P1)

As a manager or admin, I can create and maintain hotel-specific holiday calendars, imported official calendars, and custom hotel events so the planner reflects the property's real demand drivers.

**Why this priority**: Overlay accuracy depends on hotel/state/location-specific calendars and custom events that can override generic calendars.

**Independent Test**: Create a national calendar, a state calendar, and a custom hotel event; map them to a hotel; verify the planner shows the mapped events and the hotel custom event takes precedence when dates overlap.

**Acceptance Criteria**:

1. **Given** a manager has calendar management permission, **When** they create a holiday calendar, **Then** they can specify calendar name, country, optional state/city, scope, year, status, and whether it is system-provided or hotel-managed.
2. **Given** a calendar exists, **When** a manager adds holiday dates, **Then** each date records name, optional local name, type, demand level, public-holiday flag, rate-impact flag, display hint, notes, and status.
3. **Given** a hotel has multiple mapped calendars, **When** overlays are resolved, **Then** active hotel custom events override generic calendar entries for display priority on overlapping dates.
4. **Given** official holiday data is imported yearly, **When** the import completes, **Then** imported dates remain reviewable before they are trusted for planner or rate-rule use.

---

### User Story 3 - Manage Seasons And Rate Suggestions (Priority: P2)

As a manager, I can define peak, shoulder, low, festival, wedding, school vacation, weekend, and custom seasons so staff can plan pricing and restrictions without automatically changing rates.

**Why this priority**: Seasons are broader demand periods than single holidays and must be visible before rate-impact workflows are introduced.

**Independent Test**: Create a Diwali peak season with a date range and suggested minimum stay; verify the planner highlights the range and shows the suggestion, but no room rate calendar entry changes without approval.

**Acceptance Criteria**:

1. **Given** a manager creates a season, **When** they define one or more date ranges, **Then** each range uses inclusive start and exclusive end dates and can specify whether weekdays, weekends, or both apply.
2. **Given** a season has rate-impact suggestions, **When** staff opens the planner, **Then** the tooltip or drawer shows suggested adjustment and stay restrictions as guidance only.
3. **Given** a rate-impact season exists, **When** a manager chooses to apply rate rules, **Then** manager approval is required before any rate calendar changes are made.
4. **Given** a date falls inside both a holiday and a season, **When** the planner displays the date, **Then** both are available in the overlay details and the configured priority determines the primary highlight.

---

### User Story 4 - Demand Calendar Reporting And Alerts (Priority: P3)

As a manager, I can filter reports and dashboard widgets by holiday, season, event, and long-weekend overlays so demand periods can be reviewed against occupancy and revenue outcomes.

**Why this priority**: Reports and alerts are valuable after planner visibility and calendar maintenance are reliable.

**Independent Test**: Filter a revenue or occupancy report to a holiday range and verify results show the selected demand context without exposing internal revenue notes to customers.

**Acceptance Criteria**:

1. **Given** reports include date filters, **When** a manager filters by overlay type or demand level, **Then** occupancy, ADR, RevPAR, revenue, cancellation, and booking-source metrics can be reviewed for those dates.
2. **Given** a high-demand holiday or season is upcoming, **When** inventory or rates appear unprepared, **Then** managers can receive actionable warnings such as missing rate rule, low inventory, or staffing reminder.
3. **Given** customer-facing booking flows use demand context later, **When** a customer views availability, **Then** only customer-friendly labels and restrictions are shown, not internal revenue notes.

### Edge Cases

- Lunar festival dates can be manually confirmed or updated when official dates change.
- Long-weekend detection can be disabled per hotel or excluded from a planner request.
- Partial-day local events display clear start and end time context without blocking the full date by default.
- Inactive calendars, inactive dates, and inactive seasons do not appear in planner overlays.
- Overlapping overlays use a documented priority order and still expose all details to staff.
- Existing planner booking bars, room blocks, maintenance blocks, drawers, and actions remain usable on desktop, tablet, and mobile widths.
- Date ranges that exceed the existing planner limit are rejected consistently with existing planner behavior.
- Import failures show row-level errors and do not partially trust invalid holiday rows.

## Requirements

### Functional Requirements

- **FR-001**: System MUST add a Holiday / Season Calendar setup area under Masters / Setup -> Rate & Inventory Setup.
- **FR-002**: System MUST allow authorized users to manage holiday calendars by country, state, city, hotel, bank, or custom scope for a specific year.
- **FR-003**: System MUST allow a hotel to map multiple active holiday calendars and choose whether each mapping applies to planner overlays and rate-rule workflows.
- **FR-004**: System MUST allow authorized users to manage holiday dates with type, demand level, display hint, public-holiday flag, rate-impact flag, notes, and status.
- **FR-005**: System MUST support at least these holiday and event types: NationalHoliday, StateHoliday, BankHoliday, ReligiousFestival, LocalFestival, SchoolVacation, WeddingSeason, LongWeekend, LocalEvent, CustomHotelEvent.
- **FR-006**: System MUST allow hotel custom events to override generic calendars for primary planner display when they overlap.
- **FR-007**: System MUST allow authorized users to manage seasons with type, demand level, display hint, rate-impact flag, and status.
- **FR-008**: System MUST allow a season to have multiple active date ranges using inclusive start and exclusive end dates.
- **FR-009**: System MUST support at least these season types: PeakSeason, ShoulderSeason, LowSeason, FestivalSeason, WeddingSeason, SchoolVacation, WeekendSeason, CustomSeason.
- **FR-010**: System MUST provide Booking Planner overlay controls for Holidays, Seasons, Local Events, Weekends, Rate Rules, and Long Weekends.
- **FR-011**: System MUST show planner overlay indicators in date headers and date columns using text, badges, icons, tooltips, or drawers so meaning is not dependent on color alone.
- **FR-012**: System MUST apply a deterministic priority when multiple overlays exist on the same date: Blackout or stop-sell, Peak Season, National Holiday, State Holiday, Local Event, Long Weekend, Weekend, then Low Season.
- **FR-013**: System MUST ensure holiday highlights do not automatically change rates unless a configured rate rule is explicitly approved by an authorized manager.
- **FR-014**: System MUST support yearly official holiday import with review before planner or rate-rule activation.
- **FR-015**: System MUST support manual spreadsheet import for hotel calendars with date, name, local name, type, demand level, public-holiday flag, rate-impact flag, display hint, and notes.
- **FR-016**: System MUST support optional long-weekend detection for Friday-holiday/weekend, weekend/Monday-holiday, and potential extended-weekend patterns.
- **FR-017**: System MUST allow reports to filter by holiday, season, local event, long weekend, and demand level.
- **FR-018**: System MUST preserve all existing Booking Planner behavior when overlays are disabled or unavailable.
- **FR-019**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-020**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend.

### Operational Requirements

- **OR-001**: Feature MUST add database migration or deployment scripts for demand-calendar storage, hotel mappings, season ranges, optional rate rules, and permission seeds.
- **OR-002**: Feature MUST audit calendar, holiday-date, season, mapping, import, and rate-rule approval changes with actor, target, timestamp, and before/after values where safe.
- **OR-003**: Feature MUST include rollback instructions that remove overlay UI/API behavior without damaging existing booking planner read models.
- **OR-004**: Feature MUST define monitoring for import failures, overlay retrieval failures, and rate-rule approval/application failures.
- **OR-005**: Feature MUST keep customer-facing output separate from internal manager notes and revenue guidance.

### Key Entities

- **Holiday Calendar**: A named yearly calendar scoped to national, state, city, hotel, bank, or custom use.
- **Holiday Calendar Item**: A dated holiday, festival, vacation, local event, or custom hotel event with demand and display metadata.
- **Hotel Holiday Calendar Mapping**: A hotel-to-calendar relationship controlling whether the calendar affects planner overlays or rate-rule workflows.
- **Season**: A hotel-specific demand period such as peak, low, wedding, festival, school vacation, or custom season.
- **Season Date Range**: A date interval for a season, including weekday/weekend applicability and notes.
- **Season Rate Rule**: An optional manager-approved pricing or restriction suggestion associated with a season.
- **Planner Overlay**: A resolved date-level or range-level demand marker shown in planner, dashboard, and reports.
- **Holiday Import Batch**: A yearly import operation with review status, row-level validation results, and activation state.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Staff can identify a holiday, season, event, weekend, or long-weekend date in the planner within 5 seconds of opening a matching date range.
- **SC-002**: Creating and mapping a hotel custom event takes less than 3 minutes for a trained manager.
- **SC-003**: Planner overlays load without breaking existing planner views for date ranges up to the existing planner limit.
- **SC-004**: 100% of rate-impact changes require manager approval before any room rate calendar update occurs.
- **SC-005**: Spreadsheet import reports row-level validation results and prevents invalid rows from becoming active planner overlays.
- **SC-006**: The overlay experience remains usable on desktop, tablet, and mobile with no loss of essential booking planner actions.

## Assumptions

- The first release includes planner display, calendar/season setup, hotel mapping, spreadsheet import, tooltip/legend support, and optional long-weekend badges.
- Automatic official holiday provider synchronization, automated revenue optimization, automated school-vacation import, and customer-facing demand messaging are later phases unless explicitly prioritized.
- Existing Booking Planner, Room Rack, dashboard, reporting, rate calendar, room inventory, and identity modules remain the integration points.
- India is the initial localization target, with country/state/city fields kept flexible enough for future non-India calendars.
- Color values and icon names are display hints only; accessibility requires text labels, badges, or tooltips.
- Long-weekend detection is advisory and does not create leave recommendations unless configured by the hotel.
