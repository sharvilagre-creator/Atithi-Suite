# Quickstart: Advanced Room Rack Operational Workflows

## Prerequisites

- Basic Booking Planner/Room Rack feature is present.
- SQL Server schema includes bookings, booking room lines, daily rates, room inventories, room assignments, rooms, room blocks, maintenance, payments, and users.
- Test data includes at least one hotel, two clean active rooms of the same type, one future confirmed booking, one checked-in booking, and one room block conflict.

## Implementation Order

1. Extend planner read events with assignment ids, booking room line ids, row version, assignment status, and action flags.
2. Add direct click/context-menu actions for booking, empty cell, room row, and date header using existing modules.
3. Add drag room-change preview/apply for same dates, same room type, future confirmed bookings.
4. Add resize right-edge checkout extension for confirmed bookings.
5. Add date-shift drag with inventory and price recalculation.
6. Add direct room block from an empty cell.
7. Add checked-in room movement through existing Room Move logic.
8. Add same-room-type room split.
9. Add adjacent same-room-type room merge.
10. Add different-room-type split/upgrade/downgrade and multi-room split/merge after MVP stability.

## Backend Verification

Run focused tests after implementing each slice:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter BookingPlanner
dotnet test tests/AtithiSuite.Application.Tests/AtithiSuite.Application.Tests.csproj --filter BookingPlanner
```

Required backend checks:

- `move-preview` does not mutate booking, assignment, inventory, daily rates, or audit tables.
- `move` rejects stale `bookingRowVersion`.
- `move` rejects overlaps using checkout-exclusive dates.
- `move` permits future movement to a room currently occupied today when the target stay does not overlap.
- `resize-preview` blocks checkout date less than or equal to check-in date.
- `resize` updates inventory and daily rates transactionally.
- checked-in shorten stay is rejected and routed to checkout flow.
- split rejects split date equal to check-in or checkout.
- merge rejects non-adjacent segments.
- every apply endpoint writes `BookingPlannerActionLogs`.

## Frontend Verification

Run Angular tests and build:

```powershell
cd frontend
npm test -- --watch=false
npm run build
```

Required UI checks:

- Drag drop calls preview first and does not call apply until staff confirms.
- Failed preview/apply restores original bar position.
- Resize handles show only for `canResize`.
- Resize end calls preview and displays old/new nights and financial impact.
- Context menus show actions allowed by status and permissions.
- Empty-cell booking/block/maintenance actions prefill hotel, room, room type, and date.
- Desktop, tablet, and mobile layouts keep rack rows, date headers, drawers, menus, and confirmation dialogs usable without overlapping text.

## Manual Smoke Test

1. Open Booking Planner in Room Rack view.
2. Drag a future confirmed booking from Room 101 to Room 205 for the same dates.
3. Confirm the move preview and verify the rack refreshes with the booking on Room 205.
4. Resize the right edge by two nights.
5. Confirm the resize preview and verify amount, payment status, and nights update.
6. Right-click an empty room/date cell and create a room block.
7. Verify the blocked date displays on the rack and prevents conflicting move preview.
8. Split a five-night same-room-type booking into two adjacent segments.
9. Merge the two adjacent segments back into one target room assignment.

## Validation Results

- 2026-05-23: `dotnet test atithi-suite.slnx --filter BookingPlanner --no-restore` passed: 58 planner-focused backend tests across API/Application projects.
- 2026-05-23: `npm test -- --watch=false --include src/app/core/services/booking-planner.service.spec.ts` passed: 4 Angular service tests.
- 2026-05-23: `npm test -- --watch=false --include src/app/features/booking-planner/booking-planner-page.component.spec.ts` passed: 11 Angular component tests.
- 2026-05-23: `npm run build` passed. Existing budget warnings remain for the initial bundle and several component styles, including the Booking Planner component warning below the configured error threshold.

Remaining gaps before production rollout:

- Review the SQL mutation procedures against the live booking, inventory, daily-rate, and folio schemas before running them outside a test database.
- Add permission-aware UI filtering once the frontend has access to the current user's full permission set; current filtering uses planner event action flags and booking status.
- Run a database smoke test with representative hotel data before enabling drag/resize/split/merge for front-desk users.

## Rollback

- Disable frontend feature flags for drag/resize/split/merge actions.
- Remove or hide new context-menu actions.
- Roll back API route registration for planner mutation endpoints.
- Revert database migrations for `BookingPlannerActionLogs` and split metadata only after confirming no production data depends on them.
- Preserve audit rows when rollback occurs after production use unless the owner explicitly approves archival migration.
