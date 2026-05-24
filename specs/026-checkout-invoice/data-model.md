# Data Model: Checkout + Invoice Module

## CheckOutRecords

Stores checkout audit details for exactly one active checkout per booking.

- `Id`: uniqueidentifier primary key
- `BookingId`, `HotelId`, `FolioId`, `InvoiceId`, `PrimaryGuestId`
- `ActualCheckoutOnUtc`, `CheckedOutBy`
- `BalanceSettled`, `BalanceAllowed`, `BalanceAllowedBy`, `BalanceAllowedReason`
- `RoomKeysReturned`, `MiniBarChecked`, `HousekeepingNotified`
- `Remarks`, `Status`, audit fields, `RowVersion`

Rules:

- One active record per booking.
- `Status` is `Active` or `Cancelled`.

## Invoices

Final invoice header snapshot.

- `InvoiceId`: uniqueidentifier primary key
- `HotelId`, `BookingId`, `FolioId`
- `InvoiceNumber`: unique per hotel
- `InvoiceType`: `TaxInvoice`, `BillOfSupply`, `Proforma`
- `BillingTo`: `Guest`, `Corporate`, `TravelAgent`, `OTA`, `Company`
- Billing name/email/phone/address, tax registration, place of supply
- Currency and amount totals
- `InvoiceStatus`: `Draft`, `Issued`, `Paid`, `PartiallyPaid`, `Cancelled`, `Voided`
- Notes/footer/audit fields/row version

Rules:

- Issued invoice is immutable except later void/credit-note workflows.
- One issued checkout invoice per booking/folio for MVP.

## InvoiceLines

Line snapshot generated from room rates and posted folio charges.

- `Id`, `InvoiceId`, `HotelId`, `BookingId`
- Optional `BookingDailyRateId`, `FolioChargeId`
- `LineType`: `RoomCharge`, `ExtraCharge`, `Discount`, `Adjustment`, `RoundOff`
- Service date, description, quantity, unit/gross/discount/tax/net amounts
- Optional `TaxProfileId`, tax percentage, display order

Rules:

- Lines are never recomputed after invoice issue.
- MVP includes only `RoomCharge` and `ExtraCharge`.

## InvoiceTaxBreakdowns

Groups invoice tax by tax profile/rate.

- `Id`, `InvoiceId`
- Optional `TaxProfileId`
- `TaxName`, `TaxPercentage`, `TaxableAmount`, `TaxAmount`

Rules:

- Built from invoice lines, not from mutable tax profile records at view time.

## State Transitions

- Booking: `CheckedIn` -> `CheckedOut`
- GuestFolio: `Open` -> `Closed`
- BookingRoomAssignments: `Active`/`Assigned`/`CheckedIn` -> `CheckedOut`
- Rooms: `Occupied` -> `Vacant`, housekeeping -> `Dirty`
- Invoice: none -> `Issued` / `Paid` / `PartiallyPaid`

## Validation Summary

- Booking must belong to selected hotel and be non-deleted.
- Booking status must be `CheckedIn`.
- Main folio must be `Open`.
- Invoice billing name is required.
- Invoice lines cannot be empty.
- Balance must be zero unless override is allowed.
- Row versions must match when provided.
