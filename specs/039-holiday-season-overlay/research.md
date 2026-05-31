# Research: Holiday / Season Demand Calendar Overlay

## Decision: Use a separate Demand Calendar model

**Decision**: Store holiday calendars, holiday items, hotel mappings, seasons, season date ranges, and optional season rate rules as separate concepts.

**Rationale**: Not every planner highlight is a holiday. Diwali may be a holiday/festival, a December peak period is a season, a trade fair is a local event, and a Friday-to-Sunday demand spike may be a long weekend. Keeping these concepts separate makes planner display, imports, reporting filters, and future rate workflows easier to reason about.

**Alternatives considered**:

- Single `PlannerOverlays` table: simpler initially, but it mixes official holidays, hotel events, long-weekend computed rows, and seasons into one mutable bucket.
- Extend existing booking planner read models only: avoids new setup tables, but cannot support yearly imports, review, hotel mapping, reporting filters, or manager-owned maintenance.

## Decision: Add a dedicated planner overlay API

**Decision**: Add `GET /api/v1/hotels/{hotelId}/planner-overlays` rather than changing the existing booking planner response as the first integration.

**Rationale**: The current planner API already powers room, booking, block, maintenance, summary, day, month, and workflow behavior. A separate overlay endpoint lets Angular load demand context alongside existing reads without destabilizing the built planner contract. The endpoint can later be composed into planner responses if needed.

**Alternatives considered**:

- Embed overlays inside `BookingPlannerResponse`: fewer requests, but higher regression risk and larger response payloads for list/day flows that may not need overlays.
- Fetch overlays per date header: simpler UI code, but creates many network calls and poor mobile behavior.

## Decision: Display-first rate impact

**Decision**: Holiday and season overlays show rate-impact guidance only. Applying rate rules to `RoomRateCalendars` requires a manager approval workflow and explicit action.

**Rationale**: The constitution keeps pricing rules backend-owned and auditable. The user's business rule also states that holiday highlights should not automatically change rates and season rate rules require approval. A display-first MVP gives staff context without risking silent revenue or customer price changes.

**Alternatives considered**:

- Automatic rate adjustment when a holiday is active: rejected because it can surprise staff and customers and bypass approval.
- Manual rates only with no stored suggestions: safe, but loses the manager decision support requested for peak seasons and minimum stays.

## Decision: Resolve custom hotel overrides before generic calendars

**Decision**: Resolve active hotel custom events first, then city, state, national, bank, and other generic calendars; planner primary highlight uses explicit overlay priority.

**Rationale**: Hotel custom events often drive demand more accurately than official holidays. A nearby concert or trade fair should be visible even when a generic calendar has a lower-priority label for the same date.

**Alternatives considered**:

- Sort only by holiday type: misses property-specific demand knowledge.
- Last-created event wins: easy to implement but not predictable or explainable to staff.

## Decision: Long weekends are computed and optional

**Decision**: Detect long weekends from active mapped holidays and weekends at overlay-query time, controlled by request/hotel settings.

**Rationale**: Long weekends are derived from calendar context rather than official holidays. Computing them avoids storing many generated rows and lets hotels disable the layer when it creates noise.

**Alternatives considered**:

- Persist detected long weekends yearly: faster to query, but adds lifecycle work whenever calendars are corrected.
- Frontend-only detection: easy for display, but violates backend-owned business rules for planner guidance and report filters.

## Decision: Store season date ranges as start-inclusive, end-exclusive

**Decision**: `SeasonDateRanges.FromDate` is inclusive and `ToDate` is exclusive.

**Rationale**: This matches hotel stay conventions and avoids ambiguity when seasons meet at midnight boundaries. Planner display can still map ranges onto the visible inclusive date headers.

**Alternatives considered**:

- Inclusive end date in storage: familiar to users but more error-prone for overlap checks and adjacent seasons.

## Decision: Spreadsheet import for MVP

**Decision**: Support manual spreadsheet-compatible import with row-level validation before activating imported holidays.

**Rationale**: Official holiday provider integrations vary by source, licensing, and state coverage. A reviewed import flow gives hotel admins control and supports lunar festival corrections.

**Alternatives considered**:

- Automatic government/API sync in MVP: valuable later, but external dependencies and review rules add avoidable risk.
- Manual entry only: works for custom events, but yearly national/state calendars become tedious.
