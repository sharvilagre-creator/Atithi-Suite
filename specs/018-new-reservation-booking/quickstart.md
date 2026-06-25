# Quickstart: Company-Standard New Reservation / Booking Module

## Implementation Targets

Backend:

- Add or extend v1 booking create/confirm DTOs under `src/AtithiSuite.Application/DTOs/Booking/`.
- Replace legacy `Status`/`AmountPaid` response language in the new reservation flow with company-standard `BookingStatus`, `PaymentStatus`, `PaidAmount`, `BalanceAmount`, and `RefundDueAmount`.
- Add Dapper-focused booking creation/confirmation service and repository boundaries.
- Update the Dapper create path so `POST /api/v1/bookings` calls `dbo.sp_CreateBooking`.
- Keep `POST /api/v1/bookings/{bookingId}/confirm` EF-free; use Dapper transaction code or a stored procedure.
- Update OpenAPI metadata for create, confirm, validation, conflict, auth, forbidden, and not-found responses.

Database:

- Create or migrate booking transaction tables in this order:
  1. `Customers`
  2. `Guests`
  3. `GuestDocuments`
  4. `Bookings`
  5. `BookingRoomLines`
  6. `BookingDailyRates`
  7. `BookingGuests`
  8. `BookingPayments`
  9. `BookingStatusHistories`
- Ensure required master tables already exist: `Hotels`, `Users`, `CustomerTypes`, `GuestTypes`, `GuestCategories`, `DocumentTypes`, `BookingSources`, `PaymentMethods`, `RoomTypes`, `RatePlans`, `CancellationPolicies`, `PromoCodes`, `CorporateCustomers`, `TravelAgents`, `Currencies`, `TaxProfiles`.
- Ensure operational tables already exist and are used directly by booking writes: `RoomInventories`, `HotelNumberSequences`.
- Alter `dbo.sp_CreateBooking` to support the company-standard schema while preserving the procedure name.

Frontend:

- Add/keep `frontend/src/app/features/new-reservation/`.
- Add typed booking create/confirm models and services aligned to the API contract.
- Add Front Office > New Reservation route/menu entry.
- Align the screen to the PMS shell tab/ribbon pattern while keeping the metro progress bar as the primary step indicator instead of duplicating step tabs inside the ribbon.
- Build seven-step Angular stepper with a right-side booking summary that updates after each step:
  1. Stay Details
  2. Room Selection
  3. Customer Details
  4. Guest Details
  5. Price Summary
  6. Payment
  7. Review & Confirm
- Keep normal reservation room selection at room type/rate plan level; physical room assignment belongs to walk-in/immediate check-in or later check-in flow.
- Use the shared PMS shell toast lane for validation summaries, quote or policy warnings, success feedback, and action errors so screen-level feedback does not expand the step content vertically.

## Source Scenario Checklist

Validate these scenarios before marking the module complete:

- Direct Website: `BookingType = Online`, source Website, customer type Individual, email/mobile required, online payment rules applied.
- Front Desk Reservation: `BookingType = Phone` or `StaffBooking`, source Front Desk, customer type Individual, mobile required, pay-at-hotel/advance allowed by policy.
- Walk-in: `BookingType = WalkIn`, source Walk-in or Front Desk, physical room and ID proof required for immediate check-in.
- Corporate: `BookingType = Corporate`, source Corporate or Front Desk, customer type Corporate, `CorporateCustomerId` required, credit/payment terms checked.
- Travel Agent: `BookingType = TravelAgent`, source Travel Agent, customer type Travel Agent, `TravelAgentId` required, agent reference/voucher/commission captured when available.
- OTA: `BookingType = OTA`, source OTA, customer type OTA or Individual, OTA partner required, OTA reference required and duplicate-protected.

## Stored Procedure Checklist

`dbo.sp_CreateBooking` must:

- Set `XACT_ABORT ON`.
- Open one transaction and rollback on any failure.
- Validate `CheckoutDate > CheckInDate`.
- Validate hotel, booking source, room types, rate plans, customer/guest/document/payment references, policies, promo, tax/currency, and quote totals.
- Validate booking type vs booking source vs customer type rules without conflating those fields.
- Validate corporate, travel agent, OTA, website/mobile, walk-in, ID proof, child/infant, advance payment, partial payment, and pay-at-hotel rules.
- Reject duplicate `HotelId + BookingSourceId + SourceReferenceNumber` where source reference is present.
- Lock `HotelNumberSequences` for `(HotelId, SequenceType = 'Booking')`, increment `CurrentNumber`, and generate booking number in the same transaction.
- Lock all required `RoomInventories` rows for every stayed date and room line.
- Exclude checkout date from daily rates and inventory updates.
- Reject missing inventory rows, stop-sell, inactive inventory, or insufficient available rooms.
- Insert/reuse `Customers` and `Guests`.
- Insert `GuestDocuments` when provided.
- Insert `Bookings`, `BookingRoomLines`, `BookingDailyRates`, `BookingGuests`, `BookingPayments`, and `BookingStatusHistories`.
- Update `RoomInventories.BookedRooms`.
- Verify affected inventory row counts equal expected stayed dates per room line.

## Preferred TVPs

Use SQL Server table-valued parameters for:

- `BookingRoomLineInput`
- `BookingDailyRateInput`
- `BookingGuestInput`
- `GuestDocumentInput`
- `BookingPaymentInput`

The TVP columns should mirror the company-standard table fields closely enough to avoid lossy mapping. Keep stable line identifiers such as `LineNumber` in TVPs so guest and daily-rate rows can map to inserted `BookingRoomLines.Id`.

## Backend Verification

Run targeted tests:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "NewReservation|BookingCreate|BookingConfirm"
```

Build:

```powershell
dotnet build src/AtithiSuite.API/AtithiSuite.API.csproj --no-restore
```

Required backend coverage:

- Dapper is used for booking create and confirm write paths.
- `sp_CreateBooking` is called for reservation creation.
- Booking number generated from `HotelNumberSequences`.
- Booking type/source/customer type are stored separately.
- Corporate, travel agent, OTA, website/mobile, phone, front-desk, and walk-in validation rules.
- Duplicate OTA/source reference conflict.
- `RoomInventories` is locked and updated directly.
- Checkout-exclusive daily rates and inventory updates.
- Customer create/reuse behavior.
- Guest create/reuse behavior.
- Guest document insert behavior.
- Booking guest mapping and exactly one active primary guest.
- Room line and daily rate snapshot creation.
- Optional payment creation and payment status mapping.
- Booking status history creation.
- Transaction rollback on simulated insert/update failure.
- Concurrent requests do not double book inventory.
- Confirm endpoint valid transition, invalid transition, idempotency/conflict.
- Draft saves without inventory update; Hold/Confirm reserve inventory; Confirm & Check-in enforces immediate check-in requirements.
- Authorization and hotel scope checks.
- OpenAPI includes request, response, auth, validation, conflict, and not-found schemas.

## Frontend Verification

Run Angular tests:

```powershell
cd frontend
npm test -- --watch=false
```

Run Angular build:

```powershell
cd frontend
npm run build
```

Required frontend coverage:

- Stepper renders all seven steps.
- Right-side booking summary updates after stay, room, customer, guest, price, payment, and review changes.
- Stay details validation and backend error display.
- Source-specific field visibility and required markers for Website, Front Desk, Phone, Walk-in, OTA, Travel Agent, and Corporate.
- Room selection consumes availability/quote data.
- Room selection does not auto-run quote on every select, add, or occupancy blur; quoting happens through explicit `Get Quote` actions or guarded forward navigation.
- Customer details create/select behavior.
- Guest detail and document metadata validation.
- Price summary displays backend quote values only.
- Payment step sends payment metadata using company-standard payment fields.
- Review & Confirm calls create and confirm endpoints.
- Validation, quote-policy, success, and action-error feedback render in the centered PMS shell toast lane with severity styling, auto-dismiss, and manual dismiss behavior.
- Successful confirmation displays booking number, booking status, and payment status.
- Success redirects or offers navigation to `/admin/front-office/bookings/{bookingId}/view`.

## Manual Smoke Test

1. Seed hotel, users, customer/guest/document/source/payment masters, room type, rate plan, cancellation/no-show policies, currency, tax profile, promo code, `RoomInventories`, and `HotelNumberSequences`.
2. Open Front Office > New Reservation.
3. Complete Stay Details for one direct/phone booking.
4. Confirm booking type, booking source, and customer type are distinct in the payload.
5. Select room/rate plan from availability results.
6. Generate or review backend quote through the explicit `Get Quote` flow before continuing to the later steps.
7. Enter customer details.
8. Enter guest details and optional document metadata.
9. Enter unpaid, partial, paid, corporate credit, or travel-agent credit payment option as applicable.
10. Review and create reservation.
11. Confirm reservation if the create flow left it in `Draft`, `Hold`, or `PendingPayment`.
12. Verify booking number, booking rows, room lines, daily rates, guests, documents, payments, inventory, and status history in the database.
13. Repeat with Corporate, Travel Agent, and OTA scenarios; verify required fields and duplicate OTA reference checks.
14. Force an inventory conflict or stored procedure error and verify rollback leaves no partial booking data.

## Monitoring

Track:

- Booking create count and failure count.
- Booking confirm count and failure count.
- Stored procedure duration p50/p95/p99.
- Inventory conflict count.
- Rollback/error count by safe reason.
- Payment status distribution.
- Status transition count by old/new status.
- Safe structured logs with correlation id, hotel id, booking id when available, and non-PII failure reason.

Do not log full document numbers, document file URLs, payment secrets, raw tokens, or unnecessary guest PII.

## Rollback

- Hide or disable the Front Office > New Reservation route/menu entry.
- Disable v1 create/confirm endpoints by authorization or feature flag if introduced.
- If no new bookings were created after deployment, revert the company-standard schema/procedure migration.
- If bookings were created, use a forward fix that preserves booking audit data; do not cascade delete hotel/customer/guest booking history.
- Keep legacy read modules behind compatibility views only if needed, but do not let compatibility views remain the authoritative write path for new reservation inventory updates.
