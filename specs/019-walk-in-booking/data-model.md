# Data Model: Walk-in Booking

## Relationship Overview

```text
Hotels
`-- Bookings (BookingType = WalkIn)
    |-- BookingRoomLines
    |   `-- BookingDailyRates
    |-- BookingGuests
    |-- BookingPayments
    |-- BookingStatusHistories
    `-- BookingRoomAssignments / RoomAssignments
        `-- Rooms

Customers
`-- Bookings

Guests
|-- GuestDocuments
`-- BookingGuests

Rooms
`-- RoomStatusHistory

RoomInventories controls date-wise availability for each RoomType.
```

## Shared Booking Fields

Walk-in persists through the same booking records used by New Reservation:

- `Bookings.HotelId`
- `Bookings.BookingType = WalkIn`
- `Bookings.BookingSourceId` defaults to Walk-in or Front Desk source
- `Bookings.CustomerId`
- `Bookings.PrimaryGuestId`
- `Bookings.CheckInDate`
- `Bookings.CheckoutDate`
- `Bookings.Adults`, `Children`, `Infants`, `TotalRooms`
- `Bookings.PaymentOption`
- `Bookings.BookingStatus`: `Draft`, `Confirmed`, or `CheckedIn` depending on action
- `Bookings.PaymentStatus`: `Unpaid`, `PartiallyPaid`, or `Paid`
- amount fields returned from backend quote/final calculation

Rules:

- Checkout date must be greater than check-in date.
- Checkout date is excluded from `BookingDailyRates` and `RoomInventories` updates.
- Confirm & Check-in requires exactly one selected physical room for v1 one-room flow.

## WalkInBookingRequest

Compact API command for the front-desk screen.

Required fields:

- `hotelId`
- `checkInDate`
- `checkoutDate`
- `adults`
- `roomTypeId`
- `ratePlanId`
- `roomId` for Confirm & Check-in
- `guest.firstName`
- `guest.mobileNumber`
- `guest.documentTypeId` when hotel policy requires ID proof
- `guest.documentNumber` when hotel policy requires ID proof
- `payment.paymentOption`
- `action`

Optional fields:

- `checkInTime`
- `children`, `infants`
- `extraBedRequired`, `extraBedCount`
- `specialRequest`
- `vehicleNumber`
- customer/guest existing ids
- document upload metadata
- payment method, amount, transaction reference, receipt number, remarks

## Physical Room Assignment

Preferred implementation: upgrade existing `BookingRoomAssignments` to satisfy the `RoomAssignments` concept.

Required logical fields:

- `Id`
- `BookingId`
- `BookingRoomLineId`
- `HotelId`
- `RoomId`
- `GuestId`
- `AssignedFromDate`
- `AssignedToDate`
- `AssignedOnUtc`
- `AssignedBy`
- `AssignmentStatus`: `Assigned`, `CheckedIn`, `Changed`, `Released`, `CheckedOut`, `Cancelled`
- `Remarks`
- audit fields and `RowVersion`

Walk-in Confirm & Check-in uses:

- `AssignmentStatus = CheckedIn`
- `AssignedFromDate = CheckInDate`
- `AssignedToDate = CheckoutDate`

If the existing table remains named `BookingRoomAssignments`, contracts and code should document that it is the implementation table for the RoomAssignments concept.

## Room Assignability Rules

A room can be selected for walk-in check-in only when all are true:

- `Rooms.OperationalStatus = Active`
- `Rooms.OccupancyStatus = Vacant`
- `Rooms.HousekeepingStatus IN ('Clean', 'Inspected')`
- `Rooms.MaintenanceStatus = None`
- `Rooms.IsAvailableForBooking = true`
- `Rooms.IsDeleted = false`
- Room belongs to the selected hotel and room type
- No active overlapping assignment exists for the selected stay

Rejected room states:

- Dirty
- Occupied
- Out of order
- Under maintenance
- Inactive
- Not available for booking

## Status Transitions

Walk-in actions:

| Action | Booking Status | Room Status |
|--------|----------------|-------------|
| Check Availability | no save | no change |
| Save as Reservation | `Confirmed` or `Hold` by policy | no occupancy change |
| Confirm Booking | `Confirmed` | no occupancy change unless assignment policy reserves room |
| Confirm & Check-in | `CheckedIn` | selected room occupancy becomes `Occupied` |
| Cancel | no save or cancel draft | no change |

Confirm & Check-in side effects:

- `Bookings.CheckedInOnUtc = SYSUTCDATETIME()`
- `Rooms.OccupancyStatus = Occupied`
- `Rooms.HousekeepingStatus` remains `Clean` or `Inspected`
- `RoomStatusHistory` records previous and new occupancy values
- `BookingStatusHistories` records status transition and action source

## Guest and ID Proof

Walk-in defaults:

- Customer and primary guest are usually the same person.
- Customer type defaults to Walk-in or Individual.
- Guest type defaults to Primary Adult.
- Guest category defaults to Regular.

Validation:

- First name and mobile are required.
- Primary guest must be adult according to hotel policy.
- Document type/number are required when ID proof is required.
- Date of birth cannot be future date.
- Blacklisted guest/customer blocks check-in or requires manager override.

## Payment

Payment option values:

- `PayNow`
- `PayAtHotel`
- `NoPayment`

Payment modes:

- `Cash`
- `Card`
- `UPI`
- `BankTransfer`
- `PaymentGateway`

Rules:

- Payment option required.
- Payment method required when payment amount > 0.
- Payment amount cannot be negative.
- Payment amount cannot exceed grand total unless overpayment is enabled.
- Transaction reference required for UPI, Card, Bank Transfer, and Payment Gateway.
- Full payment sets booking payment status to `Paid`.
- Partial payment sets booking payment status to `PartiallyPaid`.
- No payment sets booking payment status to `Unpaid`.
