# Data Model: Guest Folio + Extra Charges Module

## ChargeTypes

Master data for extra charge posting.

| Field | Type | Notes |
|-------|------|-------|
| Id | int identity | Primary key |
| ChargeTypeCode | nvarchar(30) | Required, unique |
| ChargeTypeName | nvarchar(100) | Required |
| ChargeCategory | nvarchar(50) | Required enum |
| DefaultTaxProfileId | int null | FK `TaxProfiles(Id)` |
| DefaultRate | decimal(18,2) null | Optional posting default |
| IsTaxable | bit | Default true |
| AllowManualRate | bit | Default true |
| RequiresQuantity | bit | Default true |
| IsRefundable | bit | Default false |
| DisplayOrder | int | Default 0 |
| Status | nvarchar(20) | `Active`, `Inactive` |
| Description | nvarchar(500) null | Optional |
| CreatedBy/CreatedOnUtc | audit | Actor/timestamp |
| ModifiedBy/ModifiedOnUtc | audit | Actor/timestamp |

Valid categories: `Room`, `FoodAndBeverage`, `Laundry`, `MiniBar`, `Transport`, `Spa`, `Parking`, `Damage`, `Service`, `Adjustment`, `Other`.

Seed charge types: `ROOM_SERVICE`, `RESTAURANT`, `LAUNDRY`, `MINIBAR`, `SPA`, `AIRPORT_PICKUP`, `AIRPORT_DROP`, `EXTRA_BED`, `LATE_CHECKOUT`, `EARLY_CHECKIN`, `PARKING`, `ROOM_DAMAGE`, `TELEPHONE`, `MISC`.

Indexes:

- `UX_ChargeTypes_Code` unique on `ChargeTypeCode`
- `IX_ChargeTypes_Category_Status` on `(ChargeCategory, Status)`

## GuestFolios

Running account header for a booking/stay. MVP supports one open main folio per booking.

| Field | Type | Notes |
|-------|------|-------|
| FolioId | uniqueidentifier | PK, default `NEWSEQUENTIALID()` |
| HotelId | uniqueidentifier | FK `Hotels(HotelId)` |
| BookingId | uniqueidentifier | FK `Bookings(BookingId)` |
| PrimaryGuestId | uniqueidentifier null | FK `Guests(GuestId)` |
| FolioNumber | nvarchar(50) | Unique per hotel |
| FolioType | nvarchar(30) | MVP `Main`; future `Guest`, `Company`, `Extras` |
| BillingName | nvarchar(250) null | Statement display name |
| CurrencyCode | char(3) | FK `Currencies(CurrencyCode)` |
| OpenedOnUtc | datetime2 | Default now |
| ClosedOnUtc | datetime2 null | Set by checkout later |
| TotalRoomChargeAmount | decimal(18,2) | From `BookingDailyRates.TotalAmount` |
| TotalExtraChargeAmount | decimal(18,2) | Posted extra charge net amount |
| TotalTaxAmount | decimal(18,2) | Booking tax plus posted charge tax |
| TotalDiscountAmount | decimal(18,2) | Booking/charge discount |
| TotalChargeAmount | decimal(18,2) | Room plus extras total |
| TotalPaymentAmount | decimal(18,2) | Successful incoming minus outgoing payment rows |
| BalanceAmount | decimal(18,2) | Non-negative MVP balance |
| FolioStatus | nvarchar(30) | `Open`, `Closed`, `Voided`, `Transferred` |
| Remarks | nvarchar(1000) null | Optional |
| RowVersion | rowversion | Concurrency |
| Created/Modified fields | audit | Actor/timestamp |

Constraints and indexes:

- `UX_GuestFolios_Hotel_FolioNumber` on `(HotelId, FolioNumber)`
- `UX_GuestFolios_Booking_Main_Open` filtered unique on `(BookingId)` where `FolioType = 'Main' AND FolioStatus = 'Open'`
- `IX_GuestFolios_Hotel_Status` on `(HotelId, FolioStatus)`
- `IX_GuestFolios_BookingId` on `(BookingId)`

State transitions:

- `Open` -> `Closed` during Checkout + Invoice.
- `Open` -> `Voided` only for invalid/cancelled folio scenarios with privileged action.
- `Open` -> `Transferred` later for split/company folio support.

## FolioCharges

Immutable financial line for extra charges posted during stay. Voiding updates status/void metadata; posted amounts are not edited.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | PK, default `NEWSEQUENTIALID()` |
| FolioId | uniqueidentifier | FK `GuestFolios(FolioId)` |
| BookingId | uniqueidentifier | FK `Bookings(BookingId)` |
| HotelId | uniqueidentifier | FK `Hotels(HotelId)` |
| RoomId | uniqueidentifier null | FK `Rooms(Id)` |
| GuestId | uniqueidentifier null | FK `Guests(GuestId)` |
| ChargeTypeId | int | FK `ChargeTypes(Id)` |
| TaxProfileId | int null | FK `TaxProfiles(Id)` |
| ChargeDateUtc | datetime2 | Default now |
| ServiceDate | date null | Hotel service date |
| Description | nvarchar(500) | Required |
| Quantity | decimal(10,2) | Required > 0 |
| UnitAmount | decimal(18,2) | Required >= 0 |
| GrossAmount | decimal(18,2) | `Quantity * UnitAmount` |
| DiscountAmount | decimal(18,2) | Default 0 |
| TaxPercentage | decimal(7,4) | Copied from tax profile |
| TaxAmount | decimal(18,2) | Backend calculated |
| NetAmount | decimal(18,2) | Backend calculated |
| ChargeSource | nvarchar(30) | `Manual`, `POS`, `Laundry`, `MiniBar`, `Restaurant`, `RoomService`, `Spa`, `Transport`, `System`, `NightAudit` |
| SourceReferenceNumber | nvarchar(100) null | Optional external/source bill number |
| ChargeStatus | nvarchar(30) | `Posted`, `Voided`, `Reversed`, `Transferred` |
| ParentChargeId | uniqueidentifier null | Future reversal linkage |
| VoidReason | nvarchar(500) null | Required for void |
| VoidedBy/VoidedOnUtc | audit | Void actor/timestamp |
| PostedBy/PostedOnUtc | audit | Posting actor/timestamp |
| RowVersion | rowversion | Concurrency |
| Created/Modified fields | audit | Actor/timestamp |

Indexes:

- `IX_FolioCharges_FolioId` on `(FolioId, ChargeStatus)`
- `IX_FolioCharges_BookingId` on `(BookingId, ChargeStatus)`
- `IX_FolioCharges_Hotel_Date` on `(HotelId, ChargeDateUtc, ChargeStatus)`
- `IX_FolioCharges_ChargeType` on `(ChargeTypeId, ChargeStatus)`
- `IX_FolioCharges_SourceReference` filtered where `SourceReferenceNumber IS NOT NULL`

## Read Models

### Folio Room Charge Line

Source: `BookingDailyRates`, joined to booking room line, room type/rate plan as available.

Fields: date, description, base amount, discount, tax percentage, tax amount, total amount.

### Folio Payment Line

Source: `BookingPayments`.

Fields: payment id, receipt number, payment type, payment method/mode, direction, amount, payment status, paid/created date, reference, printable receipt availability.

Only `PaymentStatus = 'Success'` rows affect `TotalPaymentAmount`; failed/pending rows remain visible but excluded from balance.

## Calculation Rules

For each extra charge:

```text
GrossAmount = Quantity * UnitAmount
TaxableAmount = GrossAmount - DiscountAmount
TaxAmount = TaxableAmount * TaxPercentage / 100
NetAmount = TaxableAmount + TaxAmount
```

For MVP folio totals:

```text
TotalRoomChargeAmount = SUM(BookingDailyRates.TotalAmount)
TotalExtraChargeAmount = SUM(FolioCharges.NetAmount WHERE ChargeStatus = 'Posted')
TotalPaymentAmount =
  SUM(BookingPayments.PaymentAmount WHERE PaymentDirection = 'In' AND PaymentStatus = 'Success')
  - SUM(BookingPayments.PaymentAmount WHERE PaymentDirection = 'Out' AND PaymentStatus = 'Success')
BalanceAmount = MAX(0, TotalRoomChargeAmount + TotalExtraChargeAmount - TotalPaymentAmount)
```

`TotalTaxAmount` includes booking daily tax plus posted charge tax. `TotalDiscountAmount` includes booking daily discount plus posted charge discounts where represented in source rows.

## Validation Rules

Post charge:

- Folio is required and `Open`.
- Booking must be `CheckedIn`.
- Charge type must exist and be `Active`.
- Quantity must be greater than 0.
- Unit amount must be greater than or equal to 0.
- Discount cannot exceed gross amount.
- Tax profile must be active if selected.
- Currency must match booking/folio currency.
- User must have `folio.post-charge`.

Void charge:

- Charge must exist and be `Posted`.
- Folio must be `Open`.
- Void reason is required.
- User must have `folio.void-charge`.
- Closed folio charges cannot be voided.

Permissions:

- `folio.view`
- `folio.post-charge`
- `folio.void-charge`
- `folio.print-statement`
- `folio.adjust`
- `folio.close`
- `charge-type.view`
- `charge-type.create`
- `charge-type.edit`
- `charge-type.delete`
