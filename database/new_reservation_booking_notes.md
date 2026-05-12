# New Reservation Booking Database Notes

`dbo.sp_CreateBooking` existed before this feature, but its earlier shape only supported a smaller legacy booking flow.

The New Reservation module preserves the stored procedure name and expands the contract for the company-standard booking schema:

- `Customers`
- `Guests`
- `GuestDocuments`
- `Bookings`
- `BookingRoomLines`
- `BookingDailyRates`
- `BookingGuests`
- `BookingPayments`
- `BookingStatusHistories`
- `RoomInventories`
- `HotelNumberSequences`

## Table Roles

`RoomInventories` and `HotelNumberSequences` are operational tables used during booking creation/confirmation. They are not booking child tables and should not have booking foreign keys.

Booking child rows may cascade from `Bookings` where appropriate:

- `Bookings` to `BookingRoomLines`
- `Bookings` to `BookingGuests`
- `Bookings` to `BookingPayments`
- `Bookings` to `BookingStatusHistories`
- `BookingRoomLines` to `BookingDailyRates`

Do not cascade-delete booking history from `Hotels`, `Customers`, or `Guests`. Use status/soft-delete behavior instead.

## Creation Order

Create or migrate booking transaction tables in this order:

1. `Customers`
2. `Guests`
3. `GuestDocuments`
4. `Bookings`
5. `BookingRoomLines`
6. `BookingDailyRates`
7. `BookingGuests`
8. `BookingPayments`
9. `BookingStatusHistories`

Required master/operational tables must exist before the booking script:

- `Hotels`, `Users`, `CustomerTypes`, `GuestTypes`, `GuestCategories`, `DocumentTypes`
- `BookingSources`, `PaymentMethods`, `RoomTypes`, `RatePlans`
- `CancellationPolicies`, `PromoCodes`, `CorporateCustomers`, `TravelAgents`
- `Currencies`, `TaxProfiles`, `RoomInventories`, `HotelNumberSequences`

## Dapper/Procedure Inputs

The Dapper create path should send scalar booking/customer fields plus table-valued parameters:

- `dbo.BookingRoomLineInput`
- `dbo.BookingDailyRateInput`
- `dbo.BookingGuestInput`
- `dbo.GuestDocumentInput`
- `dbo.BookingPaymentInput`

The procedure must keep `SET XACT_ABORT ON`, run with serializable or equivalent transaction semantics, lock the hotel booking number sequence, lock stayed-night `RoomInventories` rows, exclude checkout date, and rollback if any insert/update fails.

## Booking Transaction Flow

When admin/front office confirms or creates a confirmed booking, the backend should perform these actions in one transaction:

1. Validate active hotel.
2. Validate check-in/checkout dates.
3. Validate hotel operational and booking policy settings.
4. Validate guest and payment policy.
5. Check `RoomInventories` for every stayed date and room line.
6. Recalculate final price on the backend.
7. Generate booking number from `HotelNumberSequences`.
8. Insert or update customer.
9. Insert or update guests.
10. Insert guest documents when supplied.
11. Insert `Bookings`.
12. Insert `BookingRoomLines`.
13. Insert `BookingDailyRates`.
14. Insert `BookingGuests`.
15. Insert `BookingPayments` when payment is collected or attempted.
16. Update `RoomInventories.BookedRooms`.
17. Insert `BookingStatusHistories`.
18. Commit.

If any step fails, rollback everything.

No Entity Framework write path should create or confirm reservations for this module.

## AtithiSuite_V1 Gap Analysis

The current `AtithiSuite_V1 database entire schema_and_data.sql` already contains these table names, but several are legacy-shaped and need additive migration before the company-standard procedure can rely on them:

- `Customers` currently uses `HotelId`, `Phone`, and inline ID proof fields. It needs owner/customer type, mobile/billing/tax, VIP/blacklist, audit, soft-delete, and rowversion fields.
- `Guests` currently uses `HotelId`, `Age`, `Phone`, and inline ID proof fields. It needs owner, guest code/category, date of birth, nationality/address, VIP/blacklist, preferences, audit, soft-delete, and rowversion fields.
- `GuestDocuments` is missing and must be created before guest document TVP inserts are enabled.
- `Bookings` currently uses legacy `Status`, `BaseAmount`, `GstAmount`, `TotalAmount`, and `AmountPaid`. It needs source/type, primary guest, policy, lifecycle timestamps, `BookingStatus`, `PaymentStatus`, `PaidAmount`, `RefundDueAmount`, audit, soft-delete, and planner/list indexes.
- `BookingRoomLines`, `BookingDailyRates`, `BookingGuests`, `BookingPayments`, and `BookingStatusHistories` currently use legacy key/column names. The migration script adds standard columns without dropping legacy columns so existing code can be moved in phases.
- `RoomInventories` and `HotelNumberSequences` already exist and should remain operational tables, but booking writes must lock/update `RoomInventories` directly and lock/increment `HotelNumberSequences` inside the same transaction.

## Rollback Notes

For a pre-production rollback with no created bookings, drop newly added standard indexes/types/columns and restore the previous `dbo.sp_CreateBooking` script.

For any environment where bookings may have been created, do not drop booking history or cascade-delete hotel/customer/guest records. Use a forward-fix migration instead:

1. Disable the Front Office > New Reservation route or feature flag.
2. Disable `POST /api/v1/bookings` and confirm writes by authorization or configuration.
3. Preserve `Bookings`, booking child rows, customer/guest rows, payments, and status histories.
4. Apply a corrected procedure/schema migration that keeps existing booking numbers and audit data intact.
