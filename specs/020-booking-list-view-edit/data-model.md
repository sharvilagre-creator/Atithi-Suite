# Data Model: Booking List and Booking View/Edit

## BookingListQuery

**Purpose**: Request model for operational booking search.

**Fields**:

- `hotelId` (Guid, route, required)
- `dateType` (enum, required): `CheckIn`, `Checkout`, `Created`, `Stay`, `Cancelled`, `NoShow`
- `fromDate` (date, required)
- `toDate` (date, required)
- `bookingStatus` (enum/string, optional)
- `paymentStatus` (enum/string, optional)
- `bookingSourceId` (int, optional)
- `bookingType` (string enum, optional)
- `roomTypeId` (Guid, optional)
- `customerTypeId` (int, optional)
- `search` (string, optional)
- `pageNumber` (int, required, default 1)
- `pageSize` (int, required, default 25, max 100)
- `sortBy` (string, optional, allowlisted)
- `sortDirection` (enum, default `desc`): `asc`, `desc`

**Validation**:

- `hotelId`, `dateType`, `fromDate`, and `toDate` are required.
- `fromDate <= toDate`.
- Date range cannot exceed one year.
- Sort field must be allowlisted.
- Hotel must be accessible to the current user.

## BookingListRow

**Purpose**: One grid row and quick-view summary.

**Fields**:

- `bookingId`, `bookingNumber`
- `primaryGuestName`, `mobileNumber`, `email`
- `hotelId`, `hotelName`
- `checkInDate`, `checkoutDate`, `totalNights`
- `roomSummary`, `roomTypeSummary`, `rooms`
- `adults`, `children`, `infants`
- `grandTotalAmount`, `paidAmount`, `balanceAmount`, `refundDueAmount`
- `bookingSourceId`, `bookingSourceName`, `bookingType`
- `bookingStatus`, `paymentStatus`
- `sourceReferenceNumber`
- `specialRequest`
- `createdOnUtc`
- `rowVersion`

**Derived rules**:

- `paidAmount` counts successful incoming booking payments only.
- `balanceAmount = max(grandTotalAmount - paidAmount, 0)` unless persisted backend payment state defines a stricter value.
- `totalNights` is checkout-exclusive.

## BookingListSummary

**Purpose**: Summary cards for the active filtered dataset.

**Fields**:

- `totalBookings`
- `confirmed`
- `checkedIn`
- `cancelled`
- `noShow`
- `unpaid`
- `partiallyPaid`
- `totalRevenue`
- `totalPaid`
- `totalBalance`

**Rule**: Must be calculated using the exact filters applied to `BookingListRow`, excluding pagination only.

## BookingDetail

**Purpose**: Full view model for `/admin/front-office/bookings/{bookingId}/view`.

**Sections**:

- `booking`: header, statuses, source, type, stay dates, nights, guest counts, expected arrival time, special request, remarks, totals, currency, created/modified metadata, rowVersion
- `customer`: booker/customer profile, type, contact, billing, company, tax, VIP/blacklist flags
- `primaryGuest`: guest selected as primary
- `guests`: staying guest mappings and details
- `roomLines`: selected room types/rate plans, counts, preferences, line totals, statuses
- `dailyRates`: per-stay-date price snapshots
- `payments`: readonly payment/receipt records
- `documents`: guest documents where available
- `statusHistory`: lifecycle changes from `BookingStatusHistories`
- `permissions`: booleans for view/edit/guest/customer/stay/rate actions

**Relationships**:

- `Bookings` 1 -> many `BookingRoomLines`
- `BookingRoomLines` 1 -> many `BookingDailyRates`
- `Bookings` 1 -> many `BookingGuests`
- `BookingGuests` many -> 1 `Guests`
- `Bookings` many -> 1 `Customers`
- `Bookings` many -> 1 `BookingSources`
- `Bookings` 1 -> many `BookingPayments`
- `Bookings` 1 -> many `BookingStatusHistories`

## BookingBasicEditRequest

**Purpose**: Low-risk booking-level edit.

**Fields**:

- `rowVersion` (required)
- `sourceReferenceNumber`
- `specialRequest`
- `remarks`
- `expectedArrivalTime`

**Editable statuses**:

- Draft, Hold, PendingPayment, Confirmed: allowed.
- CheckedIn: notes/request/arrival remarks only where relevant.
- CheckedOut, Cancelled, NoShow, Expired: readonly for MVP.

## BookingCustomerEditRequest

**Purpose**: Customer/booker correction.

**Fields**:

- `rowVersion` (required)
- `customerTypeId`
- `firstName`, `lastName`, `companyName`
- `mobileNumber`, `email`
- `taxRegistrationNumber`
- `billingName`, `billingAddress`
- `corporateCustomerId`
- `travelAgentId`
- `sourceReferenceNumber`

**Validation**:

- Corporate booking requires `corporateCustomerId`.
- OTA/travel-agent booking requires `travelAgentId` where configured.
- Source reference must be unique for OTA/travel-agent bookings.
- Blacklisted customer blocks save unless backend policy supports and receives an override.

## BookingGuestEditRequest

**Purpose**: Add, update, remove, verify, or mark primary guests.

**Fields**:

- `bookingRowVersion` (required)
- `guests[]`: `bookingGuestId`, `guestId`, `guestTypeId`, `guestCategoryId`, `isPrimaryGuest`, `identityVerified`, `status`, profile/contact/address/preferences/remarks fields

**Validation**:

- At least one active primary adult guest is required.
- Only one active primary guest is allowed.
- Primary guest cannot be removed unless another primary guest is selected.
- Blacklisted guest blocks save unless backend policy supports and receives an override.
- ID proof requirement follows hotel policy.

## BookingModificationQuote

**Purpose**: Future high-risk edit preview with no mutation.

**Fields**:

- `bookingId`
- `oldStay`, `newStay`
- `oldRoomSummary`, `newRoomSummary`
- `oldTotalAmount`, `newTotalAmount`
- `differenceAmount`, `taxDifferenceAmount`
- `balanceDifferenceAmount`, `refundDueAmount`
- `availabilityStatus`
- `warnings`
- `expiresOnUtc`

## State Rules

- Draft: broad editing allowed.
- Hold: dates, rooms, guest, payment option allowed through controlled paths.
- PendingPayment: customer, guest, payment option allowed.
- Confirmed: limited edits; major stay/room changes require quote/apply transaction.
- CheckedIn: very limited edits to guests, documents, notes.
- CheckedOut, Cancelled, NoShow, Expired: readonly for MVP.
- Failed: retry payment/create-new-booking behavior is future.

## Persistence Notes

Main tables:

- `Bookings`
- `Customers`
- `Guests`
- `BookingGuests`
- `BookingRoomLines`
- `BookingDailyRates`
- `BookingPayments`
- `BookingSources`
- `RoomTypes`
- `RatePlans`
- `CustomerTypes`
- `TravelAgents`
- `CorporateCustomers`
- `GuestDocuments`
- `BookingStatusHistories`

Schema/index verification targets:

- `IX_Bookings_Hotel_CheckIn`
- `IX_Bookings_Hotel_Checkout`
- `IX_Bookings_Hotel_Status`
- `IX_Bookings_Source`
- `IX_Bookings_CustomerId`
- `IX_Bookings_PrimaryGuestId`
- `IX_BookingRoomLines_BookingId_Status`
- `IX_BookingPayments_BookingId`
- `IX_BookingGuests_BookingId`
- `IX_Customers_Owner_Mobile`
- `IX_Customers_Owner_Email`
- `IX_Guests_Owner_Mobile`
- `IX_Guests_Name`
