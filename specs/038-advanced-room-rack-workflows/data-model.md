# Data Model: Advanced Room Rack Operational Workflows

## PlannerEvent

Read model returned by the Booking Planner API and rendered as a Room Rack bar.

- `bookingId`: Booking identifier.
- `bookingRoomLineId`: Booking room line represented by this bar.
- `roomAssignmentId`: Assignment/segment identifier represented by this bar.
- `bookingNumber`: Staff-facing booking number.
- `guestName`: Primary guest display name.
- `roomId`, `roomNumber`: Assigned room.
- `roomTypeId`, `roomTypeName`: Assigned room type.
- `checkInDate`: Inclusive stay start.
- `checkoutDate`: Exclusive stay end.
- `bookingStatus`: Draft, Hold, PendingPayment, Confirmed, CheckedIn, CheckedOut, Cancelled, NoShow, Expired, Failed.
- `paymentStatus`: Unpaid, PartiallyPaid, Paid, RefundDue, Refunded, Failed.
- `assignmentStatus`: Assigned, Active, CheckedIn, Changed, Released, Merged, Cancelled.
- `bookingRowVersion`: Base64 booking row version for concurrency.
- `canDrag`, `canResize`, `canSplit`, `canMerge`: Backend-computed action flags.

Validation rules:

- `checkoutDate > checkInDate`.
- `spanColumns = daysBetween(checkInDate, checkoutDate)`.
- Checkout date is not occupied and is not rendered as a stayed night.
- Action flags are computed from status, permissions, assignment state, room type, and feature availability.

## PlannerMovePreview

Backend response for a proposed drag/drop movement.

- `canMove`: Whether apply can proceed.
- `requiresConfirmation`: Always true for high-risk changes.
- `requiresManagerApproval`: True when policy, price, room type, or conflict override requires it.
- `movementType`: RoomChange, DateChange, RoomAndDateChange, CheckedInRoomMove.
- `oldTotalAmount`, `newTotalAmount`, `differenceAmount`: Authoritative financial impact.
- `paymentImpact`: NoChange, BalanceIncreased, BalanceReduced, RefundDue, RequiresCollection.
- `inventoryImpact`: Available, Unavailable, StopSell, RateMissing, RoomConflict, RoomNotReady.
- `warnings`: Non-blocking impact messages.
- `errors`: Blocking validation messages.
- `previewToken` optional: Server-issued preview correlation when apply must match the preview.

Validation rules:

- Booking row version must match current booking state.
- Booking status must allow the requested movement.
- Target room must belong to the same hotel and satisfy room readiness/availability rules.
- Assignment overlap must use checkout-exclusive date ranges.
- Date or room-type changes must validate inventory and rates.

## PlannerResizePreview

Backend response for a proposed stay-date resize.

- `canResize`: Whether apply can proceed.
- `resizeType`: ExtendStay, ShortenStay, EarlierCheckIn, LaterCheckIn.
- `oldNights`, `newNights`: Checkout-exclusive night counts.
- `oldTotalAmount`, `newTotalAmount`, `differenceAmount`: Authoritative financial impact.
- `inventoryAvailable`: Whether added dates have inventory.
- `paymentImpact`: NoChange, BalanceIncreased, BalanceReduced, RefundDue.
- `warnings`: Non-blocking messages.
- `errors`: Blocking messages.
- `previewToken` optional.

Validation rules:

- New checkout must be greater than new check-in.
- Hotel minimum and maximum stay rules apply.
- Checked-in shorten stay is blocked and routed to early checkout.
- Added dates validate inventory and rates; removed dates release inventory only during apply.

## DirectEditingContext

Frontend state used to open context menus and quick drawers.

- `contextType`: EmptyCell, BookingBar, RoomRow, DateHeader.
- `hotelId`: Current hotel.
- `roomId`, `roomNumber`, `roomTypeId`, `roomTypeName`: Present for cell and room contexts.
- `date`: Present for cell/date contexts.
- `bookingId`, `roomAssignmentId`: Present for booking contexts.
- `allowedActions`: Backend/permission-filtered or client-filtered action list for display only.

Validation rules:

- Context menu visibility improves usability only; backend permissions remain authoritative.
- Empty cell availability is provisional until the target API validates.

## RoomAssignmentSegment

Existing room assignment row used as a split/merge segment.

- `roomAssignmentId`: Segment identifier.
- `bookingId`: Parent booking.
- `bookingRoomLineId`: Parent booking room line.
- `roomId`: Assigned room for the segment.
- `assignedFromDate`: Inclusive segment start.
- `assignedToDate`: Exclusive segment end.
- `assignmentStatus`: Assigned, CheckedIn, Changed, Released, Merged, Cancelled.
- `parentAssignmentId`: Original assignment when split.
- `splitGroupId`: Shared identifier for segments created from one split operation.
- `segmentNumber`: Display/order number within split group.
- `isSplitSegment`: True when row is part of a split group.

Validation rules:

- Segment range must have at least one night.
- Segments in a merge must be adjacent: `segment1.assignedToDate == segment2.assignedFromDate`.
- Same-room-type MVP requires the new room type to match the original booking room line room type.

## BookingPlannerActionLog

Audit table for planner-originated mutations.

- `id`: Audit identifier.
- `hotelId`: Required hotel scope.
- `bookingId`: Optional affected booking.
- `roomId`: Optional affected room.
- `actionType`: DragMove, Resize, DirectCreateBooking, DirectBlockRoom, DirectMaintenanceRequest, SplitRoom, MergeRoom, ConflictOverride.
- `oldValueJson`: Safe before snapshot.
- `newValueJson`: Safe after snapshot.
- `reason`: Staff-entered reason where required.
- `performedBy`: Actor user id.
- `performedOnUtc`: UTC timestamp.
- `correlationId`: Optional request correlation id when infrastructure exposes one.

Validation rules:

- No secrets or unnecessary personal data are stored.
- All apply endpoints insert one log row after successful validation and before commit.

## State Transitions

### Drag Movement

1. Proposed.
2. Previewed.
3. Confirmed.
4. Applied or Rejected.
5. Rack Refreshed.

### Resize

1. Proposed by left or right handle.
2. Previewed.
3. Confirmed.
4. Applied or Rejected.
5. Rack Refreshed.

### Split

1. Single assignment.
2. Split Previewed.
3. Old assignment shortened.
4. New assignment segment created.
5. Both assignments marked split segments.

### Merge

1. Adjacent split assignments.
2. Merge Previewed.
3. Target assignment expanded.
4. Other segment marked Merged/Released.
5. Split metadata retained for auditability.
