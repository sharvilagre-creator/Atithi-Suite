# Data Model: Room Assignment + Check-in

## ArrivalBooking

- `bookingId` (guid)
- `bookingNumber` (string)
- `hotelId` (guid)
- `hotelName` (string)
- `bookingStatus` (string): usually `Confirmed` or `CheckedIn`
- `paymentStatus` (string)
- `checkInDate` (date)
- `checkoutDate` (date)
- `nights` (int)
- `roomTypeNames` (string)
- `requiredRooms` (int)
- `assignedRooms` (int)
- `assignedRoomNumbers` (string)
- `expectedArrivalTime` (time/string, nullable)
- `primaryGuestId` (guid, nullable)
- `primaryGuestName` (string)
- `primaryGuestMobile` (string, nullable)
- `balanceAmount` (decimal)
- `idProofStatus` (string): `Missing`, `Uploaded`, `Verified`, `NotRequired`
- `roomAssignmentStatus` (string): `NotAssigned`, `PartiallyAssigned`, `Assigned`, `CheckedIn`
- `canAssignRoom` (bool)
- `canCheckIn` (bool)
- `canCollectPayment` (bool)
- `canPrintRegistrationCard` (bool)
- `rowVersion` (string/base64)

## BookingRoomAssignment

Existing implementation table for the requested Room Assignment concept.

| Field | Type | Notes |
|-------|------|-------|
| `Id` | uniqueidentifier | Assignment id |
| `BookingId` | uniqueidentifier | Booking being assigned |
| `BookingRoomLineId` | uniqueidentifier | Booked room-type line |
| `HotelId` | uniqueidentifier | Hotel scope |
| `RoomId` | uniqueidentifier | Physical `Rooms.RoomId` |
| `GuestId` | uniqueidentifier null | Assigned guest for later multi-guest flows |
| `AssignedFromDate` | date | Defaults to booking check-in date |
| `AssignedToDate` | date | Defaults to booking checkout date, exclusive |
| `AssignmentStatus` | nvarchar(30) | `Assigned`, `CheckedIn`, `Changed`, `Released`, `CheckedOut`, `Cancelled`; legacy `Active` is read as active during migration |
| `AssignedOnUtc` | datetime2 | Assignment timestamp |
| `AssignedBy` | uniqueidentifier null | Staff actor |
| `ReleasedOnUtc` | datetime2 null | Release timestamp |
| `ReleasedBy` | uniqueidentifier null | Release actor |
| `ReleaseReason` | nvarchar(250) null | Release reason |
| `Remarks` | nvarchar(500) null | Staff remarks |
| `CreatedBy` | uniqueidentifier null | Creator |
| `CreatedOnUtc` | datetime2 | Creation timestamp |
| `ModifiedBy` | uniqueidentifier null | Last modifier |
| `ModifiedOnUtc` | datetime2 null | Last modified timestamp |
| `RowVersion` | rowversion | Concurrency token |

Indexes to verify:

- `IX_BookingRoomAssignments_Booking_Line (BookingId, BookingRoomLineId, AssignmentStatus)`
- `IX_BookingRoomAssignments_Room_Dates (RoomId, AssignedFromDate, AssignedToDate, AssignmentStatus)`
- `IX_BookingRoomAssignments_Hotel_Dates (HotelId, AssignedFromDate, AssignedToDate, AssignmentStatus)`

Active assignment statuses:

- `Assigned`
- `CheckedIn`
- legacy `Active` while old data exists

Overlap rule:

```sql
WHERE RoomId = @RoomId
  AND AssignmentStatus IN ('Active', 'Assigned', 'CheckedIn')
  AND AssignedFromDate < @NewAssignedToDate
  AND AssignedToDate > @NewAssignedFromDate
```

## AvailableRoom

- `roomId` (guid)
- `roomNumber` (string)
- `hotelId` (guid)
- `roomTypeId` (guid)
- `roomTypeName` (string)
- `floorId` (int/guid nullable, per existing schema)
- `floorName` (string, nullable)
- `buildingId` (int/guid nullable, per existing schema)
- `buildingName` (string, nullable)
- `bedTypeId` (int nullable)
- `bedTypeName` (string, nullable)
- `roomViewTypeId` (int nullable)
- `roomViewTypeName` (string, nullable)
- `occupancyStatus` (string): must be `Vacant`
- `housekeepingStatus` (string): must be `Clean` or `Inspected`
- `maintenanceStatus` (string): must be `None`
- `operationalStatus` (string): must be `Active`
- `isAvailableForBooking` (bool)
- `isEligible` (bool)
- `blockedReason` (string, nullable)

## CheckInReadiness

- `bookingId` (guid)
- `bookingNumber` (string)
- `canCheckIn` (bool)
- `rowVersion` (string/base64)
- `issues` (array of readiness issue)
- `warnings` (array of readiness issue)
- `checklist` (array of checklist item)

Readiness issue:

- `code` (string): `ROOM_NOT_ASSIGNED`, `ID_PROOF_NOT_VERIFIED`, `BALANCE_PENDING`, `ROOM_DIRTY`, etc.
- `message` (string)
- `severity` (string): `Error` or `Warning`
- `canOverride` (bool)
- `requiredPermission` (string, nullable)

Checklist item:

- `code` (string)
- `label` (string)
- `status` (string): `Passed`, `Warning`, `Failed`, `NotApplicable`
- `message` (string, nullable)

## CheckInRecord

New table.

| Field | Type | Notes |
|-------|------|-------|
| `Id` | uniqueidentifier | Primary id |
| `BookingId` | uniqueidentifier | Checked-in booking |
| `HotelId` | uniqueidentifier | Hotel scope |
| `PrimaryGuestId` | uniqueidentifier | Primary guest checked in |
| `ActualCheckInOnUtc` | datetime2 | Actual check-in timestamp |
| `CheckedInBy` | uniqueidentifier null | Staff actor |
| `IdentityVerified` | bit | Whether identity was verified |
| `PaymentVerified` | bit | Whether payment condition was verified |
| `BalanceAllowed` | bit | Whether check-in with balance was allowed |
| `BalanceAllowedBy` | uniqueidentifier null | Actor approving balance |
| `BalanceAllowedReason` | nvarchar(500) null | Reason for balance override |
| `VehicleNumber` | nvarchar(50) null | Vehicle number |
| `GuestSignatureUrl` | nvarchar(1000) null | Optional signature file URL |
| `Remarks` | nvarchar(1000) null | Staff remarks |
| `Status` | nvarchar(20) | `Active` or `Cancelled` |
| `CreatedBy` | uniqueidentifier null | Creator |
| `CreatedOnUtc` | datetime2 | Creation timestamp |
| `ModifiedBy` | uniqueidentifier null | Last modifier |
| `ModifiedOnUtc` | datetime2 null | Last modified timestamp |
| `RowVersion` | rowversion | Concurrency token |

Indexes:

- `UX_CheckInRecords_BookingId_Active (BookingId) WHERE Status = 'Active'`
- `IX_CheckInRecords_Hotel_Date (HotelId, ActualCheckInOnUtc)`

## InHouseGuest

- `bookingId` (guid)
- `bookingNumber` (string)
- `hotelId` (guid)
- `primaryGuestName` (string)
- `mobileNumber` (string, nullable)
- `roomNumbers` (string)
- `roomTypeNames` (string)
- `floorNames` (string)
- `actualCheckInOnUtc` (datetime, nullable)
- `checkInDate` (date)
- `checkoutDate` (date)
- `nights` (int)
- `paymentStatus` (string)
- `balanceAmount` (decimal)
- `canCollectPayment` (bool)
- `canRoomMove` (bool, false/disabled for MVP)
- `canExtendStay` (bool, false/disabled for MVP unless existing module supports it)
- `canCheckout` (bool, false/disabled until checkout module)

## RegistrationCard

- `hotelName` (string)
- `hotelAddress` (string)
- `bookingNumber` (string)
- `guestName` (string)
- `mobileNumber` (string, nullable)
- `email` (string, nullable)
- `documentType` (string, nullable)
- `documentNumber` (string, nullable/masked where policy requires)
- `roomNumbers` (string)
- `roomTypeNames` (string)
- `actualCheckInOnUtc` (datetime)
- `checkoutDate` (date)
- `adults` (int)
- `children` (int)
- `grandTotalAmount` (decimal)
- `paidAmount` (decimal)
- `balanceAmount` (decimal)
- `paymentStatus` (string)
- `termsAndConditions` (string)
- `guestSignatureLabel` (string)
- `staffSignatureLabel` (string)

## Validation Rules

Room assignment:

- Booking must exist, be hotel-scoped, and be assignable.
- MVP assignment is for Confirmed bookings; legacy Hold/PendingPayment assignment can be retained only if an existing flow requires it and readiness still blocks check-in.
- Booking room line must belong to the booking and be active.
- Room must belong to the same hotel.
- Room type must match booking room line room type.
- Assigned date range must equal the booking stay for normal bookings.
- Room must be active, vacant, available for booking, clean/inspected, not under maintenance, and not out of order.
- Active overlapping assignment is blocked.
- Assigned room count cannot exceed booked room count.
- Same-day checkout/check-in is allowed only after room is Vacant and Clean/Inspected.

Check-in:

- Booking must exist, be hotel-scoped, and have matching RowVersion.
- Booking status must be `Confirmed`.
- Actual check-in date/time must satisfy hotel operational settings or require early/late warning/permission.
- Primary guest must exist and must not be blacklisted.
- ID proof is required when hotel booking policy says `IdProofRequired` at CheckIn or Both.
- All required rooms must be assigned.
- Assigned rooms must still be Active, Vacant, Clean/Inspected, available, not under maintenance, and not out of order.
- Payment rules from billing settings must pass, or balance override requires `booking.checkin.with-balance`.
- User must have `booking.checkin` plus any required override permissions.

## State Transitions

Booking:

- `Confirmed -> CheckedIn`
- Disallowed for MVP: `Draft`, `Hold`, `Cancelled`, `NoShow`, `Expired`, `Failed`, `CheckedIn`, `CheckedOut`

Room assignment:

- `Assigned -> CheckedIn`
- `Assigned -> Released`
- legacy `Active -> CheckedIn` or `Active -> Released` during migration

Room occupancy:

- Before check-in: `Vacant`
- After check-in: `Occupied`
- Checkout later: `Vacant` and housekeeping `Dirty`
