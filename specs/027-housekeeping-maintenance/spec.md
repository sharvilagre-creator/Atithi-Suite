# Feature Specification: Housekeeping + Maintenance Module

**Feature Branch**: `027-housekeeping-maintenance`
**Created**: 2026-05-14
**Status**: Draft
**Input**: Operational specification supplied for housekeeping, room cleaning, inspection, maintenance requests, room blocks, status history, checkout integration, room assignment eligibility, and inventory impact.

## User Scenarios & Testing

### Scenario 1 - Monitor Housekeeping Dashboard (Priority: P1)

Housekeeping supervisors, front desk staff, and managers can open a live dashboard for a selected hotel and see room cleaning, occupancy, and maintenance status at a glance.

**Why this priority**: This is the primary operating view that makes dirty, in-cleaning, clean, inspected, occupied, out-of-service, out-of-order, and pending-task counts visible before action.

**Independent Test**: Can be tested by seeding rooms/tasks in several statuses and verifying dashboard cards, filters, rows, and available actions.

**Acceptance Criteria**

1. Given a hotel with rooms in mixed occupancy, housekeeping, and maintenance statuses, when staff opens the dashboard, then summary cards show correct counts for dirty, in-cleaning, clean, inspected, occupied, out-of-service, out-of-order, and pending cleaning tasks.
2. Given dashboard filters for building/wing, floor, room type, occupancy status, housekeeping status, maintenance status, assigned staff, and task date, when staff applies filters, then both summary cards and grid rows reflect the filtered data.
3. Given a room row, when staff has permission, then actions are available for start cleaning, mark clean, inspect room, fail inspection, create maintenance request, block room, and view history.

### Scenario 2 - Checkout Creates Cleaning Work (Priority: P1)

When checkout is completed, the room becomes vacant and dirty, and a checkout cleaning task is automatically created.

**Why this priority**: This is the key integration point that prevents checked-out rooms from becoming assignable before cleaning.

**Independent Test**: Can be tested by completing checkout for an assigned room and verifying booking, room, task, and room status history updates in one transaction.

**Acceptance Criteria**

1. Given checkout completes successfully, when room assignments are released, then each room becomes `OccupancyStatus = Vacant` and `HousekeepingStatus = Dirty`.
2. Given checkout completes successfully, when the transaction commits, then a `CheckoutCleaning` housekeeping task is created with `TaskStatus = Pending`.
3. Given checkout fails after any validation or persistence step, when the transaction rolls back, then no partial room status or housekeeping task changes remain.

### Scenario 3 - Manage Room Cleaning Tasks (Priority: P1)

Housekeeping supervisors and staff can assign, start, complete, inspect, fail, cancel, and report maintenance from cleaning tasks.

**Why this priority**: It implements the normal dirty-to-inspected flow that makes rooms assignable again.

**Independent Test**: Can be tested by creating a cleaning task and driving it through assign, start, complete, inspection pass, and inspection fail flows.

**Acceptance Criteria**

1. Given a pending task, when a supervisor assigns staff, then `TaskStatus` changes to `Assigned` and assignment audit fields are recorded.
2. Given a pending or assigned task, when staff starts cleaning, then `TaskStatus` changes to `InProgress`, the room becomes `HousekeepingStatus = InCleaning`, and a room status history entry is inserted.
3. Given an in-progress task, when staff completes cleaning, then `TaskStatus` changes to `InspectionPending`, the room becomes `HousekeepingStatus = Clean`, and completion time is recorded.
4. Given an inspection-pending task, when a supervisor marks inspected, then `TaskStatus` changes to `Inspected`, the room becomes `HousekeepingStatus = Inspected`, and inspection audit fields are recorded.
5. Given an inspection-pending task, when a supervisor fails inspection with a reason, then `TaskStatus` changes to `FailedInspection`, the room becomes `HousekeepingStatus = Dirty`, and an optional `ReCleaning` task is created.

### Scenario 4 - Enforce Room Assignment Eligibility (Priority: P1)

Room assignment and check-in only offer rooms that are active, vacant, clean or inspected, free of maintenance status, and available for booking.

**Why this priority**: Housekeeping and maintenance statuses directly control guest assignment safety.

**Independent Test**: Can be tested by setting all disallowed status combinations and verifying room assignment/check-in APIs exclude or reject those rooms.

**Acceptance Criteria**

1. Given a room is `Vacant + Clean + None + Active` and `IsAvailableForBooking = true`, when assignment options are requested, then the room is eligible.
2. Given a room is `Vacant + Inspected + None + Active` and `IsAvailableForBooking = true`, when assignment options are requested, then the room is eligible.
3. Given a room is dirty, in cleaning, under maintenance, out of service, out of order, occupied, inactive, or unavailable for booking, when assignment is requested, then the room is not assignable and backend validation rejects direct assignment attempts.

### Scenario 5 - Manage Maintenance Requests (Priority: P2)

Housekeeping, maintenance staff, supervisors, and managers can create and track repair issues for rooms and update maintenance work status.

**Why this priority**: Maintenance issues need an auditable lifecycle and can affect whether a room is sellable.

**Independent Test**: Can be tested by creating a request, assigning a technician, starting work, completing work, reopening, and cancelling.

**Acceptance Criteria**

1. Given staff reports an issue, when a maintenance request is created, then it records room, issue type, priority, description, reporter, expected completion, optional assignee, and status `Open`.
2. Given an open request, when a technician is assigned, then `RequestStatus` changes to `Assigned` and assignment audit fields are recorded.
3. Given an assigned or reopened request, when work starts, then `RequestStatus` changes to `InProgress`, the room becomes `MaintenanceStatus = UnderMaintenance`, and room status history is inserted.
4. Given work is completed, when staff marks completed, then `RequestStatus` changes to `Completed`, the room becomes `MaintenanceStatus = None`, the room becomes `HousekeepingStatus = Dirty`, and cleaning is required before assignment.

### Scenario 6 - Block and Release Rooms (Priority: P2)

Managers and authorized staff can block rooms as out of service or out of order, update date-wise inventory, and release blocks when resolved.

**Why this priority**: Room blocks prevent unavailable rooms from being sold, assigned, or checked in.

**Independent Test**: Can be tested by blocking a room for a date range, verifying blocked inventory for each included date, then releasing and verifying inventory reversal and cleaning task creation.

**Acceptance Criteria**

1. Given a room block is created for `FromDate = 2026-05-10` and `ToDate = 2026-05-13`, when inventory is updated, then blocked room count is increased for 2026-05-10, 2026-05-11, and 2026-05-12 only.
2. Given a room is blocked as `OutOfService` or `OutOfOrder`, when availability, assignment, or check-in queries run, then the room is not offered or accepted.
3. Given a block release succeeds, when the transaction commits, then blocked inventory is decreased, the room maintenance status becomes `None`, housekeeping status becomes `Dirty`, a cleaning task is created, and room status history is inserted.
4. Given block creation or release would make inventory invalid, when validation runs, then the operation is rejected and no partial changes are committed.

### Scenario 7 - Review Room Status Board and History (Priority: P3)

Front desk staff, supervisors, and managers can review a room-wise operational status board and inspect historical status changes.

**Why this priority**: This supports operational troubleshooting and auditability across housekeeping, maintenance, checkout, check-in, room moves, and blocks.

**Independent Test**: Can be tested by performing status-changing actions and verifying board filters and history entries.

**Acceptance Criteria**

1. Given rooms exist with varied statuses, when staff opens the room status board, then each row shows room number, room type, floor, occupancy, housekeeping, maintenance, operational status, current guest, and next arrival.
2. Given status changes occurred, when room status history is opened, then entries show category, old status, new status, reason, remarks, source transaction, actor, and timestamp.
3. Given staff uses quick status actions, when mark dirty, mark clean, mark inspected, create cleaning task, create maintenance request, block room, or release room succeeds, then the change is logged.

## Requirements

### Functional Requirements

- **FR-001**: The system MUST retain separate room status fields: `OccupancyStatus`, `HousekeepingStatus`, `MaintenanceStatus`, and `OperationalStatus`; it MUST NOT collapse them into a single `RoomStatus`.
- **FR-002**: `OccupancyStatus` MUST support `Vacant`, `Occupied`, `Reserved`, `DueIn`, `DueOut`, and `CheckedOut`.
- **FR-003**: `HousekeepingStatus` MUST support `Clean`, `Dirty`, `InCleaning`, `Inspected`, and `Blocked`.
- **FR-004**: `MaintenanceStatus` MUST support `None`, `UnderMaintenance`, `OutOfService`, and `OutOfOrder`.
- **FR-005**: `OperationalStatus` MUST support `Active` and `Inactive`.
- **FR-006**: A room MUST be assignable only when `OperationalStatus = Active`, `OccupancyStatus = Vacant`, `HousekeepingStatus IN (Clean, Inspected)`, `MaintenanceStatus = None`, and `IsAvailableForBooking = true`.
- **FR-007**: The system MUST prevent assignment/check-in for dirty, in-cleaning, under-maintenance, out-of-service, out-of-order, occupied, inactive, or unavailable rooms.
- **FR-008**: Checkout completion MUST mark the booking checked out, mark rooms vacant and dirty, and create pending checkout cleaning tasks.
- **FR-009**: The system MUST expose a Housekeeping Dashboard with hotel, building/wing, floor, room type, occupancy status, housekeeping status, maintenance status, assigned staff, and task date filters.
- **FR-010**: The Housekeeping Dashboard MUST provide summary cards for dirty rooms, in cleaning, clean rooms, inspected rooms, occupied rooms, out of service, out of order, and pending cleaning tasks.
- **FR-011**: The Housekeeping Dashboard grid MUST show room number, room type, floor, occupancy status, housekeeping status, maintenance status, assigned staff, current task status, last updated, and permitted actions.
- **FR-012**: The system MUST expose housekeeping task list, create/edit, assign, start, complete, inspect, fail inspection, cancel, and report maintenance flows.
- **FR-013**: Housekeeping task types MUST include `CheckoutCleaning`, `StayoverCleaning`, `DeepCleaning`, `Inspection`, `ReCleaning`, and `ManualCleaning`.
- **FR-014**: Housekeeping task statuses MUST include `Pending`, `Assigned`, `InProgress`, `Completed`, `InspectionPending`, `Inspected`, `FailedInspection`, and `Cancelled`.
- **FR-015**: Housekeeping task priorities MUST include `Low`, `Normal`, `High`, and `Urgent`.
- **FR-016**: Starting cleaning MUST move a task to `InProgress`, set room housekeeping status to `InCleaning`, and record `StartedOnUtc`.
- **FR-017**: Completing cleaning MUST move a task to `InspectionPending`, set room housekeeping status to `Clean`, and record `CompletedOnUtc`.
- **FR-018**: Passing inspection MUST move a task to `Inspected`, set room housekeeping status to `Inspected`, and record inspection audit fields.
- **FR-019**: Failing inspection MUST require a failure reason, move a task to `FailedInspection`, set room housekeeping status to `Dirty`, and support creating a pending `ReCleaning` task.
- **FR-020**: Closed/checked-out bookings MUST NOT be modified by housekeeping task actions.
- **FR-021**: Closed housekeeping tasks MUST be read-only except for explicitly supported audit/history reads.
- **FR-022**: The system MUST expose a Room Status Board with hotel, building, floor, room type, occupancy status, housekeeping status, maintenance status, and operational status filters.
- **FR-023**: The Room Status Board MUST support mark dirty, mark clean, mark inspected, create cleaning task, create maintenance request, block room, release room, and view status history actions where permitted.
- **FR-024**: The system MUST expose maintenance request list, create, assign technician, start work, mark completed, reopen, cancel, and block room flows.
- **FR-025**: Maintenance request statuses MUST include `Open`, `Assigned`, `InProgress`, `Completed`, `Cancelled`, and `Reopened`.
- **FR-026**: Starting maintenance work MUST set the request to `InProgress` and room maintenance status to `UnderMaintenance`.
- **FR-027**: Completing maintenance work MUST set the request to `Completed`, room maintenance status to `None`, and room housekeeping status to `Dirty`.
- **FR-028**: Maintenance request creation MUST optionally create a room block in the same transaction when requested.
- **FR-029**: The system MUST support room maintenance blocks for `OutOfService`, `OutOfOrder`, `Maintenance`, `Renovation`, `DeepCleaning`, and `OwnerBlocked`.
- **FR-030**: Active out-of-service and out-of-order blocks MUST prevent availability, room assignment, and check-in.
- **FR-031**: Room block dates MUST use booking-style ranges where `FromDate` is inclusive and `ToDate` is exclusive.
- **FR-032**: Creating an active room block MUST update `RoomInventories.BlockedRooms` for each blocked date and must not allow `BookedRooms + BlockedRooms > TotalRooms`, negative blocked rooms, or negative available rooms.
- **FR-033**: Releasing a room block MUST decrease blocked inventory for each active blocked date, set room maintenance status to `None`, set housekeeping status to `Dirty`, create a cleaning task, and log status changes.
- **FR-034**: Room block creation MUST validate hotel scope, row version, occupied-room restrictions unless manager override is allowed, active assignment overlap, future assignment/booking conflicts, and inventory capacity before commit.
- **FR-035**: All room status changes MUST be written to the existing `RoomStatusHistory` table, extended as needed with category, old status, new status, reason, remarks, source transaction type/id, actor, and timestamp.
- **FR-036**: The system MUST expose room status history by room.
- **FR-037**: The Angular admin UI MUST rename the existing Housekeeping menu to `Housekeeping & Maintenance`, remove the old submenu structure, and add Housekeeping Dashboard, Room Cleaning Tasks, Room Status Board, Maintenance Requests, Out of Service, and Room Status History entries.
- **FR-038**: The system MUST expose API endpoints for housekeeping dashboard, housekeeping tasks/actions, maintenance requests/actions, room blocks/actions, and room status history.
- **FR-039**: The system MUST enforce permissions for housekeeping dashboard, tasks, maintenance requests, room blocks, status overrides, and status history according to the feature permission set.
- **FR-040**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-041**: All authoritative housekeeping, maintenance, inventory, availability, and assignment eligibility rules MUST be implemented in the backend.

### Operational Requirements

- **OR-001**: The feature MUST define database migration impact for `HousekeepingTasks`, `MaintenanceRequests`, `RoomMaintenanceBlocks`, `RoomStatusHistory` reuse/extension, room status constraints/indexes, and room inventory updates.
- **OR-002**: The feature MUST define audit/status history events for checkout-created dirty status, cleaning transitions, inspection outcomes, maintenance transitions, room block create/release/cancel, and inventory impact.
- **OR-003**: The feature MUST run block create/release, checkout task creation, cleaning transitions, and maintenance completion in database transactions where multiple records change together.
- **OR-004**: The feature MUST use optimistic concurrency through row versions for room, housekeeping task, maintenance request, and room block mutations where applicable.
- **OR-005**: The feature MUST define monitoring signals for failed status transitions, failed room block inventory updates, maintenance completion volume, overdue cleaning tasks, and out-of-order room counts.
- **OR-006**: The feature MUST define rollback strategy for schema migration and data changes, including safe removal of new feature tables before production data exists and transactional rollback for failed runtime operations.

### Key Entities

- **Room**: Existing physical room record with independent occupancy, housekeeping, maintenance, operational, and booking availability fields.
- **HousekeepingTask**: Cleaning/inspection work item for a room, optionally linked to booking and checkout record.
- **MaintenanceRequest**: Repair/maintenance issue reported for a room with technician assignment and work lifecycle.
- **RoomMaintenanceBlock**: Date-range block that removes a room from sale/assignment and updates date-wise inventory.
- **RoomStatusHistory**: Audit history for every room status change across housekeeping, maintenance, checkout, check-in, room move, and room block sources.
- **RoomInventory**: Existing date-wise room type inventory updated when room blocks are created or released.

## Edge Cases

- Checkout for a booking with multiple assigned rooms creates one checkout cleaning task per room.
- Same-day checkout/check-in is allowed only after the room is vacant and clean or inspected.
- Failing inspection after a room was marked clean must make the room dirty and ineligible immediately.
- Maintenance completion never makes a room inspected; it makes the room dirty so housekeeping can clean and inspect it.
- Releasing an out-of-service or out-of-order block must not make the room assignable until cleaning and inspection rules pass.
- Blocking a room with an active checked-in guest is rejected unless a manager override flow is explicitly enabled.
- Room block `ToDate` equal to `FromDate` is invalid because the exclusive range would block no dates.
- Inventory updates must remain valid if multiple blocks or releases run concurrently for the same room type/date.
- Cancelling a cleaning task while a room is in cleaning requires a backend decision to leave it dirty or require supervisor override.
- Reopened maintenance requests must not silently clear existing room blocks; block lifecycle remains explicit.
- Existing checkout, check-in, and room assignment modules may have legacy status values and must be migrated or handled compatibly.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Completing checkout for an assigned room creates a pending checkout cleaning task and makes the room non-assignable within the same committed transaction.
- **SC-002**: Staff can move a dirty room through start cleaning, complete cleaning, and inspect room so it becomes assignable only after the final valid status combination.
- **SC-003**: Assignment/check-in APIs reject every disallowed room status combination listed in this specification.
- **SC-004**: Creating and releasing a room block updates date-wise blocked inventory for the correct inclusive/exclusive date range with no negative or over-capacity inventory.
- **SC-005**: Every housekeeping, maintenance, checkout, and room block status mutation produces a room status history entry visible from the history API/UI.
- **SC-006**: The Housekeeping & Maintenance menu exposes the six specified screens and removes the old housekeeping submenu behavior.

## Assumptions

- Existing authentication, user, hotel, room, booking, checkout, check-in, assignment, and room inventory infrastructure will be reused.
- `Rooms.RoomId`, `Bookings.BookingId`, `Hotels.HotelId`, and `Users.UserId` are `uniqueidentifier` values unless the implementation discovers an existing mismatch and adapts the migration.
- Existing `RoomStatusHistory` from room assignment/check-in will be reused and extended if needed.
- `RoomInventories` already models date-wise inventory and can be updated by room type/date.
- Room block manager override for occupied rooms is out of MVP unless an existing permission and workflow already exists.
- Mobile housekeeping, staff shift scheduling, lost and found, photo proof, QR scanning, technician routing, SLA escalation, and detailed productivity analytics are out of MVP.
