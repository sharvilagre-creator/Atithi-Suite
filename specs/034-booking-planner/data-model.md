# Data Model: Admin Booking Planner

## PlannerRoom

- `roomId`: Physical room identifier.
- `roomNumber`: Guest-facing room number.
- `roomTypeId`, `roomTypeName`: Room type context.
- `floorId`, `floorName`: Floor filter/display context.
- `occupancyStatus`: Vacant, Occupied, Reserved, Due In, Due Out.
- `housekeepingStatus`: Clean, Dirty, In Cleaning, Inspected.
- `maintenanceStatus`: None, UnderMaintenance, OutOfService, OutOfOrder.
- `operationalStatus`: Active or inactive operational state.
- `isAvailableForBooking`: Backend availability flag.
- `canAssign`: True only when room assignment readiness rules pass.

## PlannerBooking

- `bookingId`, `bookingNumber`: Booking identity.
- `guestName`, `mobileNumber`: Primary contact display.
- `roomId`, `roomNumber`: Assigned physical room if available.
- `roomTypeId`, `roomTypeName`: Room type display and filtering.
- `checkInDate`, `checkoutDate`, `nights`: Stay range.
- `bookingStatus`: Draft, Hold, PendingPayment, Confirmed, CheckedIn, CheckedOut, Cancelled, NoShow, Expired, Failed.
- `paymentStatus`: Unpaid, PartiallyPaid, Paid, RefundDue, Refunded, Failed.
- `grandTotalAmount`, `paidAmount`, `balanceAmount`: Financial summary.
- `bookingSourceId`, `bookingSourceName`: Source filtering.
- `specialRequest`: Quick-view note.

## PlannerBlock

- `id`: Block identifier.
- `roomId`, `roomNumber`: Affected room.
- `blockType`: Maintenance, OutOfService, OutOfOrder, Renovation, DeepCleaning, OwnerBlocked.
- `reason`, `description`: Display label.
- `fromDate`, `toDate`: Blocking range.
- `blockStatus`: Active, Released, Cancelled, Expired.

## DailySummary

- `businessDate`: Date represented by the row/cell.
- `totalBookings`: Bookings touching the date.
- `arrivals`: Bookings checking in.
- `departures`: Bookings checking out.
- `inHouse`: Occupied/in-house stays.
- `availableRooms`: Available room count after occupied and blocked rooms.
- `occupancyPercentage`: Percentage of filtered rooms occupied.
- `revenue`: Room revenue attributed to the date.

## Validation Rules

- `fromDate` and `toDate` are required for planner reads.
- `fromDate <= toDate`.
- Planner date range is capped to 62 days for the operational rack/list read model.
- Month summary requires `year` between 2000 and 2100 and `month` between 1 and 12.
- `view` must be one of `today`, `day`, `week`, `month`, `room-rack`, or `list`.
