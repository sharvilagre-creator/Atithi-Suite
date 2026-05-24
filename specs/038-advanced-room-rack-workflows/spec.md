# Feature Specification: Advanced Room Rack Operational Workflows

**Feature Branch**: `038-advanced-room-rack-workflows`  
**Created**: 2026-05-23  
**Status**: Draft  
**Input**: User description: "Implement advanced planner features for the already built custom Room Rack UI as controlled operational workflows: drag/drop booking movement, resize booking bar, direct calendar editing, and complex room split/merge. All actions must use backend preview/validation, confirmation, transactional apply, audit, and Room Rack refresh."

## User Scenarios & Testing

### User Story 1 - Controlled Drag Move (Priority: P1)

As front desk staff, I can drag a booking bar to another room and/or stay date, preview the operational and financial impact, and confirm the move only after backend validation.

**Why this priority**: Drag movement is the highest-risk interaction because it can affect room assignment, dates, inventory, rates, totals, payment status, and audit history.

**Independent Test**: Drag a future confirmed booking from Room 101, 2026-05-10 to 2026-05-13, onto Room 205 for 2026-05-12 to 2026-05-15. Verify the frontend calls `move-preview`, shows impact, calls `move` after confirmation, and refreshes the Room Rack without committing any frontend-only move.

**Acceptance Criteria**:

1. Given a draggable planner event, when drag starts, then the UI stores booking id, room assignment id, booking room line id, original room/date/type, row version, and shows a ghost bar.
2. Given a booking is dragged, when the pointer moves across cells, then the frontend calculates target room, target room type, new check-in date, and new checkout date using checkout-exclusive night math.
3. Given a drag target is hovered, when local indicators render, then green means locally available, red means local conflict, and yellow means rate or approval validation is likely, while all final decisions still come from the backend.
4. Given the booking is dropped, when the drop completes, then the frontend calls `POST /api/v1/booking-planner/move-preview` and does not persist the move directly.
5. Given the preview succeeds, when the confirmation modal is shown, then it includes booking, guest, current room/dates, new room/dates, movement type, inventory, rate, payment, warnings, errors, and manager approval state.
6. Given staff confirms the preview, when the apply call succeeds, then the backend transaction applies changes, writes audit/modification history, and the Room Rack refreshes from the backend read model.
7. Given the preview or apply fails, when errors are returned, then the UI snaps the bar back and displays the backend validation message.

### User Story 2 - Controlled Booking Resize (Priority: P1)

As a manager or authorized front office user, I can resize a booking bar edge to change stay dates, preview the night/price/inventory impact, and apply the change transactionally.

**Why this priority**: Stay-date changes affect inventory, pricing, payment balance/refund, and checkout rules; they must not be local UI-only changes.

**Independent Test**: Resize the right edge of a confirmed booking from checkout 2026-05-13 to 2026-05-15. Verify `resize-preview`, confirmation, `resize`, audit, and rack refresh.

**Acceptance Criteria**:

1. Given `canResize` is true, when a booking bar renders, then left and right resize handles are visible with accessible controls.
2. Given the right edge is resized, when the pointer snaps by columns, then only checkout date changes and checkout remains exclusive.
3. Given the left edge is resized, when the pointer snaps by columns, then only check-in date changes and checkout remains greater than check-in.
4. Given resize ends, when the new range is calculated, then the frontend calls `POST /api/v1/booking-planner/resize-preview`.
5. Given preview succeeds, when the confirmation opens, then it shows old/new dates, old/new nights, total difference, inventory status, payment impact, warnings, and errors.
6. Given a checked-in booking is shortened, when preview validates, then the backend blocks the resize and instructs staff to use early checkout.
7. Given apply succeeds, when the rack reloads, then booking dates, assignment dates, daily rates, totals, payment status, inventory, and history reflect the transaction.

### User Story 3 - Direct Calendar Editing (Priority: P2)

As front desk, housekeeping, or maintenance staff, I can use context menus and drawers from Room Rack cells, bookings, rooms, and date headers to launch fast operational actions with backend validation.

**Why this priority**: Direct actions reduce front-desk navigation time while preserving backend-owned validation and permissions.

**Independent Test**: Right-click an empty Room 101 cell on 2026-05-20, choose Block Room, submit a reason, and verify the room block API validates availability, applies the block, audits the action, and refreshes the rack.

**Acceptance Criteria**:

1. Given an empty cell is clicked or right-clicked, when the context menu opens, then it offers New Reservation, Walk-in Booking, Block Room, Maintenance Request, and View Room when allowed by permissions.
2. Given an empty-cell action is chosen, when a drawer opens, then hotel, room, room type, and check-in date are prefilled but availability is still backend-validated on save.
3. Given a booking bar is clicked or right-clicked, when the booking menu opens, then it offers only status- and permission-allowed actions such as Quick View, Edit, Collect Payment, Cancel, No-show, Assign Room, Check-in, Checkout, Print Voucher, Send Confirmation, Split Room Stay, and Merge Segments.
4. Given a room number is clicked, when the room menu or drawer opens, then staff can view room, mark dirty/clean/inspected, block room, create maintenance request, or view status history when permitted.
5. Given a date header is clicked, when the date drawer opens, then arrivals, departures, occupancy, revenue, and create-booking shortcuts are available.
6. Given any direct editing save is submitted, when the backend rejects permission, availability, status, or concurrency, then the UI displays the error and leaves the rack unchanged.

### User Story 4 - Split and Merge Room Stay (Priority: P3)

As a manager, I can split a booking stay across adjacent room assignment segments or merge adjacent split segments, using preview/apply APIs that validate room availability, type compatibility, rate impact, and audit requirements.

**Why this priority**: Split/merge supports real hotel operations such as maintenance disruptions, mid-stay room changes, partial availability, and upgrades, but it has higher data-model complexity.

**Independent Test**: Split booking BK-2026-000101 from Room 101, 2026-05-10 to 2026-05-15, at 2026-05-12 into Room 205 for the second segment. Verify same-room-type validation, preview, confirmation, transaction, segment display, and audit log.

**Acceptance Criteria**:

1. Given a confirmed or checked-in booking, when manager selects Split Room Stay, then the UI opens a modal with current stay, split date, first segment, selectable second-segment room, and required reason.
2. Given a split date is selected, when preview is requested, then the backend validates the split date is greater than check-in and less than checkout.
3. Given same-room-type split is selected, when preview succeeds, then price impact is `NoChange` unless future different-room-type support is explicitly enabled.
4. Given split apply succeeds, when the rack refreshes, then two assignment segments render on their respective room rows with adjacent checkout-exclusive dates.
5. Given split booking segments are selected for merge, when manager opens Merge Room Segments, then the UI displays current adjacent segments and target-room options.
6. Given merge preview runs, when segments are not adjacent or target room is unavailable for the full merged range, then the backend rejects the merge.
7. Given merge apply succeeds, when the rack refreshes, then the selected target assignment covers the full range and the other segment is marked merged/released.

## Edge Cases

- Checkout date is always exclusive; occupied nights are `checkoutDate - checkInDate`.
- Booking bars with zero or negative night spans are invalid and must not render as mutable.
- The frontend may show local conflict hints but must treat backend preview/apply as authoritative.
- Current room occupancy status alone is insufficient for future bookings; target validation uses date-overlap checks.
- Future confirmed bookings may move to rooms currently occupied today if no overlap exists during the target stay dates.
- Checked-in drag to a different room becomes Room Move logic; checked-in date resize is limited to extend stay and must block shorten/prepone cases that should use checkout or full modification workflows.
- Cancelled, NoShow, CheckedOut, Expired, and Failed bookings are readonly for drag/drop and resize.
- Missing rates, stop-sell inventory, dirty rooms, maintenance blocks, stale row versions, and permission failures return backend errors and revert the UI.
- Multi-room bookings can show multiple bars/segments; MVP split/merge uses existing `RoomAssignments` rows as segments and defers `BookingRoomUnits`.
- Different-room-type split, upgrades/downgrades, automatic price overrides, and multi-room split/merge are planned after same-room-type split/merge is stable.

## Requirements

### Functional Requirements

- **FR-001**: Planner read events MUST include `bookingId`, `bookingRoomLineId`, `roomAssignmentId`, `bookingNumber`, `guestName`, `roomId`, `roomNumber`, `roomTypeId`, `roomTypeName`, `checkInDate`, `checkoutDate`, `bookingStatus`, `paymentStatus`, `assignmentStatus`, row version, and `canDrag`, `canResize`, `canSplit`, `canMerge` flags.
- **FR-002**: Room Rack frontend MUST calculate `startColumn = daysBetween(plannerStartDate, checkInDate)` and `spanColumns = daysBetween(checkInDate, checkoutDate)` using checkout-exclusive dates.
- **FR-003**: Drag/drop movement MUST follow: user action, frontend proposed change, backend preview/validation, confirmation with impact, backend apply transaction, rack refresh.
- **FR-004**: Drag/drop MUST support same-date room change, same-room date shift, and room-plus-date shift.
- **FR-005**: Drag/drop preview MUST return movement type, old/new totals, amount difference, payment impact, inventory impact, manager-approval requirement, warnings, and errors.
- **FR-006**: Drag/drop apply MUST run a backend transaction that validates row version, booking status, assignment, target room, date overlap, inventory, room type, rate plan, daily rates, totals, payment status, modification history, room status history for checked-in room moves, and audit log before commit.
- **FR-007**: Resize MUST support left-edge check-in changes and right-edge checkout changes, with checkout always greater than check-in.
- **FR-008**: Resize preview MUST classify resize type as extend stay, shorten stay, earlier check-in, or later check-in.
- **FR-009**: Resize apply MUST update booking dates, booking room line totals, daily rates, room assignment dates, room inventory, payment status, and modification/audit history in one transaction.
- **FR-010**: Direct calendar editing MUST use context menus for empty cells, bookings, room rows, and date headers.
- **FR-011**: Direct editing actions MUST use existing booking, room block, maintenance, room status, payment, check-in, checkout, cancellation, and no-show APIs where those APIs already own the workflow.
- **FR-012**: Direct editing saves MUST be backend-validated and audited; empty cell state never proves availability by itself.
- **FR-013**: Split preview/apply MUST support same-room-type split using existing `RoomAssignments` as adjacent assignment segments for MVP.
- **FR-014**: Merge preview/apply MUST support adjacent same-booking, same-room-type segments and validate target room availability for the full merged range.
- **FR-015**: Planner action permissions MUST include `planner.view`, `planner.drag-move`, `planner.resize-booking`, `planner.direct-create-booking`, `planner.direct-block-room`, `planner.direct-maintenance`, `planner.split-room`, `planner.merge-room`, `planner.override-conflict`, `booking.modify-stay`, `booking.modify-room-type`, `room.assignment.change`, `room.move`, and `room.block.create`.
- **FR-016**: Planner mutation responses MUST include conflict and validation errors suitable for reverting the visual drag/resize state.
- **FR-017**: Room Rack MUST remain responsive for desktop, tablet, and mobile, with scrollable rack/list regions, sticky room/date context where practical, and drawers/menus adapted for touch screens.

### Business Rules

- **BR-001**: Drag/drop is allowed for `Confirmed`, `Hold`, and `PendingPayment`; checked-in booking drag is limited and maps to Room Move when changing room; `Cancelled`, `NoShow`, `CheckedOut`, `Expired`, and `Failed` are not draggable.
- **BR-002**: Resize is allowed for `Draft`, `Hold`, `PendingPayment`, and `Confirmed`; `CheckedIn` resize is limited to extend stay; `CheckedOut`, `Cancelled`, and `NoShow` are readonly.
- **BR-003**: Target room validation requires `OperationalStatus = Active`, `OccupancyStatus = Vacant` when immediate assignment requires readiness, `HousekeepingStatus IN (Clean, Inspected)`, `MaintenanceStatus = None`, and `IsAvailableForBooking = true`.
- **BR-004**: Future-room validation MUST check overlapping assignments for the target stay dates, not only current room status.
- **BR-005**: Assignment overlap uses checkout-exclusive logic: overlap exists when `existingFrom < requestedTo` and `existingTo > requestedFrom`.
- **BR-006**: Date changes that affect room type, rate plan, inventory, totals, balance, or refund require confirmation and, where configured, manager approval.
- **BR-007**: Split date must be greater than check-in and less than checkout.
- **BR-008**: Merge requires segments to belong to the same booking, be adjacent, have compatible room type, and have target-room availability for the full range.
- **BR-009**: Same-room-type split should not change price; different-room-type split requires price preview and manager approval in a later phase.
- **BR-010**: Planner UI is an interaction layer only; backend transactions are the source of truth.

### Operational Requirements

- **OR-001**: Add database migrations/scripts for planner action audit logging and RoomAssignments split-segment fields if the existing schema lacks them.
- **OR-002**: `BookingPlannerActionLogs` MUST record hotel, booking, room, action type, old/new value JSON, reason, actor, performed timestamp, and correlation where supported.
- **OR-003**: All apply endpoints MUST run with transaction boundaries and concurrency protection, including booking row version checks.
- **OR-004**: OpenAPI MUST document every preview/apply endpoint, permission, request/response schema, and 400/401/403/404/409 error.
- **OR-005**: Backend unit and integration tests MUST cover status gates, overlap validation, inventory/rate conflicts, stale row version, audit insertion, and transaction rollback.
- **OR-006**: Angular tests MUST cover drag/resize snapping, no direct save on drop/resize, preview modal confirmation, error reversion, context-menu filtering, and responsive drawer/menu behavior.
- **OR-007**: Rollback MUST be documented for new API endpoints, migrations, SQL procedures, and frontend feature flags.

## Key Entities

- **Planner Event**: Backend read-model booking/assignment/block event rendered as a rack bar.
- **Planner Move Preview**: Proposed movement impact containing allowed state, movement type, totals, inventory, payment, approval, warnings, and errors.
- **Planner Resize Preview**: Proposed stay-date impact containing resize type, nights, totals, inventory, payment, warnings, and errors.
- **Planner Action Log**: Audit record for drag move, resize, direct create/block/maintenance, split, merge, and conflict override.
- **Room Assignment Segment**: Existing room assignment row used as a stay segment, with optional split-group metadata.
- **Direct Editing Context**: Empty-cell, booking-bar, room-row, or date-header action context with allowed commands.

## Success Criteria

- **SC-001**: 100% of drag/drop and resize persistence goes through backend preview and apply endpoints; there is no direct frontend mutation of booking dates or assignment state.
- **SC-002**: Drag/drop and resize conflict scenarios return clear backend errors and the UI restores the original bar position/range.
- **SC-003**: Confirmed booking room changes and checkout extensions can be completed from the rack with audit logs and refreshed backend state.
- **SC-004**: Direct empty-cell booking/block/maintenance actions launch with prefilled context and complete through backend validation.
- **SC-005**: Same-room-type split and adjacent merge work for confirmed bookings without price drift.
- **SC-006**: Responsive Room Rack workflows are usable on desktop, tablet, and mobile widths.

## Assumptions

- The existing basic Booking Planner/Room Rack implementation remains the visual foundation.
- Existing booking, payment, check-in, checkout, room move, room block, maintenance, and room status modules remain authoritative for their own domain actions.
- The first implementation slice should prioritize direct click actions, same-room-type drag room changes, right-edge checkout extension, backend previews, audit log, and conflict validation before broader date changes and advanced split/merge.
- SQL Server remains the persistence target, with Dapper/stored-procedure patterns used where existing booking mutation paths require them.
