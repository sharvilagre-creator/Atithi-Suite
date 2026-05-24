# Data Model: Booking Cancellation + No-show

## BookingLifecycleQuoteRequest

- `bookingId` (guid, route, required)
- `rowVersion` (string/base64, optional for preview, required for confirm)
- `cancellationReason` (string, required for cancellation)
- `cancelledOnUtc` (datetime UTC, optional preview timestamp)
- `noShowReason` or `remarks` (string, required for no-show confirm)
- `markedOnUtc` (datetime UTC, optional preview timestamp)

## BookingLifecycleQuoteResponse

- `bookingId` (guid)
- `bookingNumber` (string)
- `guestName` (string)
- `checkInDate` (date)
- `checkoutDate` (date)
- `bookingStatus` (string)
- `paymentStatus` (string)
- `grandTotalAmount` (decimal)
- `paidAmount` (decimal)
- `chargeAmount` (decimal)
- `refundDueAmount` (decimal)
- `balanceToCollect` (decimal)
- `inventoryWillBeReleased` (boolean)
- `policyId` (int, nullable)
- `policyName` (string)
- `rowVersion` (string/base64)
- `warnings` (string[])

## NoShowCandidate

- `bookingId` (guid)
- `bookingNumber` (string)
- `guestName` (string)
- `mobileNumber` (string, nullable)
- `checkInDate` (date)
- `checkoutDate` (date)
- `expectedArrivalTime` (time, nullable)
- `paymentStatus` (string)
- `bookingStatus` (string, always `Confirmed`)
- `paidAmount` (decimal)
- `balanceAmount` (decimal)
- `rowVersion` (string/base64)

## BookingCancellations

Recommended table:

| Field | Type | Notes |
|-------|------|-------|
| `Id` | uniqueidentifier | PK, sequential/default generated |
| `BookingId` | uniqueidentifier | FK to `Bookings` |
| `HotelId` | uniqueidentifier | Hotel scope snapshot |
| `CancellationPolicyId` | int null | Policy used for calculation |
| `CancelledBy` | uniqueidentifier | Actor id |
| `CancelledOnUtc` | datetime2 | Mutation timestamp |
| `CancellationReason` | nvarchar(500) | Required reason |
| `CancellationRemarks` | nvarchar(1000) null | Optional remarks |
| `GrandTotalAmount` | decimal(18,2) | Snapshot |
| `PaidAmount` | decimal(18,2) | Snapshot of successful paid amount |
| `CancellationCharge` | decimal(18,2) | Snapshot |
| `RefundDueAmount` | decimal(18,2) | Snapshot |
| `BalanceToCollect` | decimal(18,2) | Snapshot |
| `InventoryReleased` | bit | Whether release was applied |
| `Status` | nvarchar(30) | `Active`, `Voided` for future correction workflows |
| `CreatedBy` | uniqueidentifier | Actor id |
| `CreatedOnUtc` | datetime2 | Created timestamp |
| `RowVersion` | rowversion | Concurrency/audit token |

Indexes:

- `IX_BookingCancellations_BookingId`
- `IX_BookingCancellations_HotelId_CancelledOnUtc`

## BookingNoShows

Recommended table:

| Field | Type | Notes |
|-------|------|-------|
| `Id` | uniqueidentifier | PK, sequential/default generated |
| `BookingId` | uniqueidentifier | FK to `Bookings` |
| `HotelId` | uniqueidentifier | Hotel scope snapshot |
| `NoShowPolicyId` | int null | Policy used for calculation |
| `MarkedBy` | uniqueidentifier | Actor id |
| `MarkedOnUtc` | datetime2 | Mutation timestamp |
| `NoShowReason` | nvarchar(500) | Required reason or remarks summary |
| `NoShowRemarks` | nvarchar(1000) null | Optional remarks |
| `GrandTotalAmount` | decimal(18,2) | Snapshot |
| `PaidAmount` | decimal(18,2) | Snapshot of successful paid amount |
| `NoShowCharge` | decimal(18,2) | Snapshot |
| `RefundDueAmount` | decimal(18,2) | Snapshot |
| `BalanceToCollect` | decimal(18,2) | Snapshot |
| `InventoryReleased` | bit | Whether release was applied |
| `Status` | nvarchar(30) | `Active`, `Voided` for future correction workflows |
| `CreatedBy` | uniqueidentifier | Actor id |
| `CreatedOnUtc` | datetime2 | Created timestamp |
| `RowVersion` | rowversion | Concurrency/audit token |

Indexes:

- `IX_BookingNoShows_BookingId`
- `IX_BookingNoShows_HotelId_MarkedOnUtc`

## Existing Booking Fields To Verify

- `Bookings.BookingStatus`
- `Bookings.PaymentStatus`
- `Bookings.CancelledOnUtc`
- `Bookings.CancellationReason`
- `Bookings.NoShowOnUtc`
- `Bookings.NoShowReason`
- `Bookings.RefundDueAmount`
- `Bookings.ModifiedBy`
- `Bookings.ModifiedOnUtc`
- `Bookings.RowVersion`

If any field is absent in implementation DB, add it through the booking schema migration and baseline script.

## Relationships

- `Bookings` 1 -> many `BookingRoomLines`
- `Bookings` 1 -> many `BookingDailyRates` through room lines
- `Bookings` 1 -> many `BookingPayments`
- `Bookings` 1 -> many `BookingStatusHistories`
- `Bookings` 1 -> zero/one active `BookingCancellations`
- `Bookings` 1 -> zero/one active `BookingNoShows`
- `RoomTypes` + `RoomInventories` release by hotel, room type, and stayed date
- `RatePlans` -> `CancellationPolicies` for cancellation/no-show policy ids
- `HotelBookingPolicySettings` -> default cancellation/no-show policies

## Validation Rules

Cancellation:

- Booking must exist and be hotel-scoped for the actor.
- Permission `booking.cancel` is required.
- Reason is required.
- RowVersion is required for confirm and must match.
- Allowed statuses: Draft, Hold, PendingPayment, Confirmed.
- Rejected statuses: CheckedIn, CheckedOut, Cancelled, NoShow, Expired, Failed.
- Policy must resolve from rate plan or hotel default.
- Inventory release must not reduce booked rooms below zero.

No-show:

- Booking must exist and be hotel-scoped for the actor.
- Permission `booking.no-show` is required.
- Remarks/reason is required.
- RowVersion is required for confirm and must match.
- Status must be Confirmed.
- Check-in date must be today or past.
- Booking must not already be checked in, cancelled, no-show, expired, failed, or checked out.
- Policy must resolve from rate plan or hotel default.
- Inventory release must not reduce booked rooms below zero.

Payment impact:

- `paidAmount == 0`: no refund.
- `paidAmount < charge`: `balanceToCollect = charge - paidAmount`.
- `paidAmount == charge`: no refund or balance.
- `paidAmount > charge`: `refundDueAmount = paidAmount - charge`, `PaymentStatus = RefundDue`.

## State Transitions

Allowed cancellation transitions:

- `Draft -> Cancelled`
- `Hold -> Cancelled`
- `PendingPayment -> Cancelled`
- `Confirmed -> Cancelled`

Allowed no-show transitions:

- `Confirmed -> NoShow`

Future transitions outside this module:

- `Hold -> Expired`
- `PendingPayment -> Failed`
- `Confirmed -> CheckedIn`
- `CheckedIn -> CheckedOut`
- `CheckedIn -> EarlyCheckout`
