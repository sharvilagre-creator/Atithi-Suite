# Data Model: Company-Standard New Reservation / Booking Module

## Relationship Overview

```text
Hotels
`-- Bookings
    |-- BookingRoomLines
    |   `-- BookingDailyRates
    |-- BookingGuests
    |-- BookingPayments
    `-- BookingStatusHistories

Customers
`-- Bookings

Guests
|-- GuestDocuments
`-- BookingGuests

RoomTypes
`-- BookingRoomLines

RatePlans
`-- BookingRoomLines

BookingSources
`-- Bookings

PaymentMethods
`-- BookingPayments
```

`RoomInventories` and `HotelNumberSequences` are operational tables used during booking creation/confirmation. They are not child tables of `Bookings` and must not cascade delete from booking records.

## Required Master Tables

- `Hotels.HotelId` uniqueidentifier
- `RoomTypes.Id` uniqueidentifier, scoped by `HotelId`
- `RatePlans.Id` uniqueidentifier, scoped by `HotelId`
- `Users.UserId` uniqueidentifier
- `PaymentMethods.Id` int
- `BookingSources.Id` int
- `CustomerTypes.Id` int
- `GuestTypes.Id` int
- `GuestCategories.Id` int
- `DocumentTypes.Id` int
- `CancellationPolicies.Id` int
- `Currencies.CurrencyCode` char(3)
- `TaxProfiles.Id` int
- `PromoCodes.Id` uniqueidentifier, scoped by `HotelId`
- `CorporateCustomers.Id` uniqueidentifier
- `TravelAgents.Id` uniqueidentifier
- `RoomInventories`
- `HotelNumberSequences`

## Concept Separation

The booking module must not collapse these fields:

- **Booking Type**: `Bookings.BookingType`. Describes the transaction kind: `Online`, `WalkIn`, `Phone`, `Corporate`, `TravelAgent`, `OTA`, `StaffBooking`.
- **Booking Source**: `Bookings.BookingSourceId -> BookingSources.Id`. Describes origin: Website, Mobile App, Front Desk, Phone, Walk-in, OTA, Travel Agent, Corporate.
- **Customer Type**: `Customers.CustomerTypeId -> CustomerTypes.Id`. Describes who is booking/paying: Individual, Corporate, Travel Agent, OTA, Walk-in, Staff Booking.

Source-specific required fields are enforced by backend validation and reflected by Angular field visibility.

## Customers

Booker, payer, billing party, corporate contact, or customer profile.

Key fields:

- `CustomerId` uniqueidentifier, PK, default `NEWSEQUENTIALID()`
- `OwnerId` uniqueidentifier, FK `Users(UserId)`
- `CustomerTypeId` int, FK `CustomerTypes(Id)`
- `LinkedUserId` uniqueidentifier null, FK `Users(UserId)`
- `CustomerCode`, `FirstName`, `LastName`, `CompanyName`
- `MobileNumber` required, `Email`
- billing/tax fields: `TaxRegistrationNumber`, `BillingName`, `BillingAddress`
- flags: `IsVip`, `IsBlacklisted`, `BlacklistReason`
- `Status`: `Active`, `Inactive`, `Blocked`
- audit/soft delete: `CreatedBy`, `CreatedOnUtc`, `ModifiedBy`, `ModifiedOnUtc`, `IsDeleted`, `DeletedBy`, `DeletedOnUtc`, `RowVersion`

Rules/indexes:

- Unique active `OwnerId + CustomerCode` when code is present.
- Search indexes on owner/mobile, owner/email, owner/type/status.

## Guests

People who actually stay in the hotel.

Key fields:

- `GuestId` uniqueidentifier, PK, default `NEWSEQUENTIALID()`
- `OwnerId` uniqueidentifier, FK `Users(UserId)`
- `GuestCode`, `GuestCategoryId`
- `FirstName` required, `LastName`
- `Gender`: `Male`, `Female`, `Other`, `PreferNotToSay`
- `DateOfBirth`, mobile/email, nationality, address fields
- flags/preferences: `IsVip`, `IsBlacklisted`, `BlacklistReason`, `Preferences`, `Remarks`
- `Status`: `Active`, `Inactive`, `Blocked`
- audit/soft delete fields and `RowVersion`

Rules/indexes:

- Unique active `OwnerId + GuestCode` when code is present.
- Search indexes on owner/mobile, owner/email, guest name, category/status.

## GuestDocuments

Guest identity proof and verification records.

Key fields:

- `Id` uniqueidentifier, PK
- `GuestId` FK `Guests(GuestId)`
- `DocumentTypeId` FK `DocumentTypes(Id)`
- `DocumentNumber`, `IssuingCountry`, `IssueDate`, `ExpiryDate`
- file metadata: `FileName`, `FileUrl`, `FileStoragePath`
- verification: `IsVerified`, `VerifiedBy`, `VerifiedOnUtc`
- `Status`: `Active`, `Inactive`, `Expired`
- audit fields and soft delete flag

Rules/indexes:

- Index by `GuestId, IsDeleted`, `DocumentNumber`, and `DocumentTypeId, Status`.
- Do not log full document numbers or file URLs in routine application logs.

## Bookings

Main reservation header.

Key fields:

- `BookingId` uniqueidentifier, PK
- `HotelId` FK `Hotels(HotelId)`
- `CustomerId` nullable FK `Customers(CustomerId)`
- `PrimaryGuestId` nullable FK `Guests(GuestId)`
- `BookingNumber` required, unique per active hotel booking
- `BookingType`: `Online`, `WalkIn`, `Phone`, `Corporate`, `TravelAgent`, `OTA`, `StaffBooking`
- `BookingSourceId` FK `BookingSources(Id)`
- optional commercial references: `CorporateCustomerId`, `TravelAgentId`, `SourceReferenceNumber`
- stay fields: `CheckInDate`, `CheckoutDate`, computed `TotalNights`
- party/room fields: `Adults`, `Children`, `Infants`, computed `TotalGuests`, `TotalRooms`
- amounts: `CurrencyCode`, `SubTotalAmount`, `DiscountAmount`, `TaxAmount`, `GrandTotalAmount`, `PaidAmount`, `BalanceAmount`, `RefundDueAmount`
- promo/policy fields: `PromoCodeId`, `PromoCode`, `CancellationPolicyId`, `NoShowPolicyId`
- operational fields: `ExpectedArrivalTime`, `SpecialRequest`, `Remarks`
- `PaymentOption`: `PayNow`, `PayAtHotel`, `Hold`, `CorporateCredit`, `TravelAgentCredit`, `NoPayment`
- `BookingStatus`: `Draft`, `PendingPayment`, `Hold`, `Confirmed`, `Cancelled`, `CheckedIn`, `CheckedOut`, `NoShow`, `Failed`, `Expired`
- `PaymentStatus`: `Unpaid`, `PartiallyPaid`, `Paid`, `RefundDue`, `Refunded`, `Failed`
- lifecycle timestamps, cancellation/no-show reasons, audit/soft delete fields, `RowVersion`

Rules/indexes:

- `CheckoutDate > CheckInDate`.
- `Adults >= 1`, non-negative children/infants, `TotalRooms >= 1`.
- Amounts must be non-negative.
- Unique active `(HotelId, BookingNumber)`.
- Unique active `(HotelId, BookingSourceId, SourceReferenceNumber)` when `SourceReferenceNumber` is not null to prevent duplicate OTA/source bookings.
- List/planner indexes: hotel/check-in/status, hotel/check-out/status, hotel/status/payment, source, customer, primary guest, overlap planner.

Source/type validation:

- `Corporate` booking type requires `CorporateCustomerId`.
- `TravelAgent` and `OTA` booking types require `TravelAgentId`.
- OTA booking source requires `SourceReferenceNumber`.
- Website/Mobile App source requires email and mobile through customer validation.
- Physical room assignment is not part of normal reservation booking; it is deferred to check-in unless the action is walk-in/immediate check-in.

## BookingRoomLines

Selected room type/rate plan quantity lines.

Key fields:

- `Id` uniqueidentifier, PK
- `BookingId` FK `Bookings(BookingId)` with cascade delete
- `HotelId` FK `Hotels(HotelId)`
- `LineNumber`
- `RoomTypeId` FK `(HotelId, RoomTypes.Id)`
- `RatePlanId` FK `(HotelId, RatePlans.Id)`
- snapshots: `RoomTypeNameSnapshot`, `RatePlanNameSnapshot`
- quantity/occupancy: `NumberOfRooms`, `Adults`, `Children`, `ExtraBedRequired`, `ExtraBedCount`, `RoomPreference`
- amounts: `BaseAmount`, `ExtraAdultAmount`, `ExtraChildAmount`, `ExtraBedAmount`, `DiscountAmount`, `TaxAmount`, `LineTotalAmount`
- `LineStatus`: `Active`, `Cancelled`
- audit fields and `RowVersion`

Rules/indexes:

- Positive rooms/adults, non-negative children/extra beds/amounts.
- Indexes by booking/status, hotel/room type/status, hotel/rate plan/status.

## BookingDailyRates

Immutable per-stayed-date price snapshot.

Key fields:

- `Id` uniqueidentifier, PK
- `BookingId` FK `Bookings(BookingId)`
- `BookingRoomLineId` FK `BookingRoomLines(Id)` with cascade delete
- `StayDate`
- `RoomRate`, `ExtraAdultRate`, `ExtraChildRate`, `ExtraBedRate`
- `DiscountAmount`, `TaxProfileId`, `TaxPercentage`, `TaxAmount`, `TotalAmount`
- `CreatedOnUtc`

Rules/indexes:

- One row per `BookingRoomLineId + StayDate`.
- Checkout date is never inserted.
- Amounts and tax percentage must be non-negative.

## BookingGuests

Many-to-many booking-to-guest mapping.

Key fields:

- `Id` uniqueidentifier, PK
- `BookingId` FK `Bookings(BookingId)` with cascade delete
- `BookingRoomLineId` nullable FK `BookingRoomLines(Id)`
- `GuestId` FK `Guests(GuestId)`
- `GuestTypeId` FK `GuestTypes(Id)`
- flags: `IsPrimaryGuest`, `IsBooker`, `IsPayer`, `IdentityVerified`
- `AgeAtCheckIn`
- `Status`: `Active`, `Cancelled`, `CheckedIn`, `CheckedOut`, `NoShow`
- audit fields

Rules/indexes:

- One non-cancelled primary guest per booking.
- Index by booking/status, guest/status, room line.

## BookingPayments

Booking-level payments, advances, refunds, deposits, and failed attempts.

Key fields:

- `Id` uniqueidentifier, PK
- `BookingId` FK `Bookings(BookingId)` with cascade delete
- `HotelId` FK `Hotels(HotelId)`
- `PaymentMethodId` nullable FK `PaymentMethods(Id)`
- `PaymentType`: `Advance`, `BookingPayment`, `BalancePayment`, `Refund`, `Deposit`, `Adjustment`
- `PaymentDirection`: `In`, `Out`
- `PaymentAmount` > 0
- `CurrencyCode` FK `Currencies(CurrencyCode)`
- `PaymentStatus`: `Pending`, `Success`, `Failed`, `Cancelled`, `Refunded`
- `PaymentMode`: `Cash`, `Card`, `UPI`, `BankTransfer`, `PaymentGateway`, `PayAtHotel`, `CorporateCredit`, `TravelAgentCredit`
- receipt/transaction/gateway references, `PaidOnUtc`, `Remarks`
- audit fields and `RowVersion`

Rules/indexes:

- Unique hotel receipt number when present.
- Indexes by booking/status, hotel/date/status, method/status, transaction reference.

Payment status derivation:

- `PaidAmount = 0` -> booking `PaymentStatus = Unpaid`.
- `PaidAmount > 0` and `< GrandTotalAmount` -> `PartiallyPaid`.
- `PaidAmount >= GrandTotalAmount` -> `Paid`, unless overpayment rules produce a separate refund/adjustment state.
- Cancellation with refund required -> `RefundDue`; completed refund -> `Refunded`.

## BookingStatusHistories

Lifecycle audit trail.

Key fields:

- `Id` uniqueidentifier, PK
- `BookingId` FK `Bookings(BookingId)` with cascade delete
- `OldStatus`, `NewStatus`
- `Reason`, `Remarks`
- `ChangedBy` nullable FK `Users(UserId)`
- `ChangedOnUtc`
- `SourceAction`

Rules/indexes:

- `NewStatus` constrained to booking status lifecycle values.
- Index by booking/date and status/date.

Allowed status transitions:

- `Draft -> Confirmed`, `Draft -> Hold`, `Draft -> PendingPayment`
- `PendingPayment -> Confirmed`
- `Hold -> Confirmed`, `Hold -> Expired`
- `Confirmed -> CheckedIn`, `Confirmed -> Cancelled`, `Confirmed -> NoShow`
- `CheckedIn -> CheckedOut`

Invalid examples:

- `CheckedOut -> Cancelled`
- `Cancelled -> CheckedIn`
- `NoShow -> CheckedIn`

## RoomInventories

Date-wise availability control used during booking confirmation/creation.

Key fields:

- `Id` uniqueidentifier, PK
- `HotelId` FK `Hotels(HotelId)`
- `RoomTypeId` FK `(HotelId, RoomTypes.Id)`
- `InventoryDate`
- `TotalRooms`, `BookedRooms`, `BlockedRooms`
- computed `AvailableRooms = TotalRooms - BookedRooms - BlockedRooms`
- `StopSell`, `Status`
- audit fields and `RowVersion`

Rules/indexes:

- Unique `(HotelId, RoomTypeId, InventoryDate)`.
- `(BookedRooms + BlockedRooms) <= TotalRooms`.
- Availability search index on hotel, room type, date, stop-sell, status.
- Booking transaction locks stayed dates and increments `BookedRooms`; checkout date is excluded.

## HotelNumberSequences

Per-hotel sequence generator.

Key fields:

- `Id` uniqueidentifier, PK
- `HotelId` FK `Hotels(HotelId)`
- `SequenceType`: `Booking`, `Invoice`, `Receipt`, `Refund`, `CreditNote`, `Guest`, `Customer`, `Payment`
- `Prefix`, `Suffix`, `StartingNumber`, `CurrentNumber`, `NumberLength`
- `ResetFrequency`: `Never`, `Yearly`, `Monthly`, `Daily`
- `LastResetDate`, `FormatPreview`, `Status`
- audit fields and `RowVersion`

Rules/indexes:

- Unique `(HotelId, SequenceType)`.
- Booking number generation locks the `Booking` row and updates `CurrentNumber` in the same transaction as booking creation.

## CreateBookingRequest

API payload for `POST /api/v1/bookings`.

Required business fields:

- hotel/source/type: `hotelId`, `bookingType`, `bookingSourceId`, optional corporate/travel-agent/source-reference fields
- stay: `checkInDate`, `checkoutDate`, optional `expectedArrivalTime`
- party/rooms: `adults`, `children`, `infants`, `totalRooms`, one or more room lines
- money: backend quote correlation, `currencyCode`, optional promo/policy ids
- customer: existing `customerId` or customer create/update payload
- guests: at least one guest payload, exactly one primary guest mapping
- payment: optional payment record when amount is collected/attempted
- notes: `specialRequest`, `remarks`
- action flags: `confirmBooking`, notification flags (`sendEmail`, `sendSms`, `sendWhatsApp`) when supported by the endpoint

Validation:

- Backend revalidates hotel, dates, quote totals, room type, rate plan, source, policies, customer/guest types, payment method, and inventory.
- Checkout date is excluded from stayed-night daily rates and inventory updates.
- Payment amount cannot exceed allowed business rules for the selected payment option.
- Exactly one primary guest is required and primary guest must satisfy adult/minimum-age policy.
- Document type/number are required when hotel policy requires ID proof at booking.
- Blacklisted customers or guests block booking or require a manager override.
- Draft saves incomplete booking without inventory update; Hold/Confirmed/CheckedIn actions validate and reserve inventory according to status rules.

## ConfirmBookingRequest

API payload for `POST /api/v1/bookings/{bookingId}/confirm`.

Fields:

- optional payment details using `BookingPayments` shape
- `remarks`
- optional `sourceAction`

Validation:

- Booking must exist and belong to authorized hotel scope.
- Booking status must allow confirmation (`Draft`, `PendingPayment`, or `Hold`, depending on payment policy).
- Confirmation must be idempotent for already-confirmed bookings or return `409 Conflict` with a safe message.
