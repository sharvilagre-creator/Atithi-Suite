# Research: Advanced Room Rack Operational Workflows

## Decision: Use Preview/Apply Commands For Every Planner Mutation

**Rationale**: Drag/drop, resize, split, and merge can mutate assignments, booking dates, inventories, daily rates, totals, payment status, and audit history. A preview/apply command pair lets the backend remain authoritative while the UI stays fast and transparent.

**Alternatives considered**: Frontend-only drag persistence was rejected because it can bypass availability, rate, payment, and concurrency rules. A single apply endpoint without preview was rejected because staff need to see operational and financial impact before committing.

## Decision: Extend Existing Booking Planner Read Model With Mutable Event Metadata

**Rationale**: The current planner read model already provides rooms, bookings, blocks, and summaries. Adding `bookingRoomLineId`, `roomAssignmentId`, `assignmentStatus`, row version, and action flags allows the Angular Room Rack to calculate proposals while leaving final validation to backend endpoints.

**Alternatives considered**: Creating a separate planner-event read endpoint was rejected for the first implementation because it would duplicate the current planner payload and require parallel client state.

## Decision: Backend Transactions Own Inventory, Rates, Totals, And Audit

**Rationale**: The constitution requires booking, pricing, inventory, and payment rules to live in the backend. Apply endpoints will load current booking state by row version, validate room/date/rate conflicts, update related tables, insert modification history and `BookingPlannerActionLogs`, and commit as a unit.

**Alternatives considered**: Splitting movement into several existing APIs was rejected for drag/date changes because partial success could leave booking, assignment, inventory, and totals out of sync.

## Decision: Reuse Existing Domain Workflows For Direct Calendar Editing

**Rationale**: Empty-cell booking creation, room block, maintenance request, room status changes, payment, check-in, checkout, cancellation, and no-show already belong to existing modules. The Room Rack should prefill context and launch or call those APIs instead of reimplementing their business rules.

**Alternatives considered**: Building all direct edits as planner-specific endpoints was rejected because it would duplicate permission, validation, and audit behavior across modules.

## Decision: MVP Split/Merge Uses Existing RoomAssignments As Segments

**Rationale**: Same-room-type split can be represented by multiple room assignment rows linked to the same booking room line. Adding split metadata to `RoomAssignments` gives the planner enough traceability without introducing a larger `BookingRoomUnits` model immediately.

**Alternatives considered**: Adding `BookingRoomUnits` and `RoomAssignmentSegments` is cleaner for multi-room bookings, but it expands migration and service scope. It remains the recommended advanced path after same-room-type split/merge is stable.

## Decision: Phased Delivery With Feature Flags

**Rationale**: The requested features touch high-risk hotel operations. Delivering direct actions, room-only drag, checkout extension, date drag, room block, checked-in room move, split, merge, different-room-type split, and multi-room split in sequence reduces regression risk and matches the provided implementation order.

**Alternatives considered**: Implementing all advanced features in a single release was rejected because pricing, inventory, and checked-in room movement require separate validation depth and operational training.
