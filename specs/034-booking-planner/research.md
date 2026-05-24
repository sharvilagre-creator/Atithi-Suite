# Research: Admin Booking Planner

## Decision: Backend Read Model Via Stored Procedures

**Rationale**: The planner needs multi-result read models: rooms, bookings, room blocks, maintenance blocks, and date summaries. Dapper `QueryMultipleAsync` against stored procedures matches existing dashboard patterns and satisfies the stored-procedure requirement.

**Alternatives considered**: EF Core projections would be easier to compose but would violate the explicit stored-procedure requirement for planner data operations.

## Decision: Week Room Rack As Default View

**Rationale**: Week rack balances operational density and readability: admins see rooms, guests, arrivals, departures, availability, and blocks without month-level horizontal sprawl.

**Alternatives considered**: Month calendar is better for managers, but it does not show per-room conflicts. Day view is excellent for reception but too narrow as the default.

## Decision: Angular Standalone Planner Workspace

**Rationale**: The frontend already uses standalone Angular components with inline templates/styles for admin operational pages. A self-contained planner component keeps the slice cohesive while using existing typed services for hotels, room types, and booking actions.

**Alternatives considered**: Splitting Day/Week/Month/List into separate routes would reduce component size but make switching modes slower and less workspace-like.

## Decision: Actions Navigate To Existing Workflows

**Rationale**: Existing booking view/edit, payment, check-in, checkout, and new reservation flows already own their mutations and validations. The planner should inspect and launch those flows rather than duplicate business behavior.

**Alternatives considered**: Inline mutations from the planner were rejected for v1 because they would broaden scope and increase the risk of duplicating backend-owned booking rules.
