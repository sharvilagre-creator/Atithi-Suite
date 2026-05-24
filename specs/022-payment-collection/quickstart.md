# Quickstart: Payment Collection

## Preconditions

- Booking Cancellation + No-show is available and can create `RefundDueAmount`.
- Seed data includes at least one Confirmed or CheckedIn booking with balance due.
- Seed data includes at least one Cancelled or NoShow booking with refund due.
- Required permissions exist:
  - `payment.view`
  - `payment.collect`
  - `payment.refund`
  - `payment.print-receipt`
  - `payment.send-receipt`
  - `payment.cancel-pending`
  - `payment.adjust`
  - `payment.export`

## Database Verification

1. Verify `BookingPayments` has MVP columns:
   - `Id` or compatible payment id
   - `BookingId`
   - `HotelId`
   - `PaymentMethodId`
   - `PaymentType`
   - `PaymentDirection`
   - `PaymentAmount`
   - `CurrencyCode`
   - `PaymentStatus`
   - `PaymentMode`
   - `ReceiptNumber`
   - `TransactionReference`
   - `GatewayTransactionId`
   - `PaidOnUtc`
   - `Remarks`
   - `CreatedBy`
   - `CreatedOnUtc`
   - `ModifiedBy`
   - `ModifiedOnUtc`
   - `RowVersion`
2. Verify `Bookings` has:
   - `GrandTotalAmount`
   - `PaidAmount`
   - `BalanceAmount`
   - `RefundDueAmount`
   - `PaymentStatus`
   - `BookingStatus`
   - `CurrencyCode`
   - `RowVersion`
3. Verify `PaymentMethods` contains active Cash, Card, UPI, BankTransfer, PaymentGateway, CorporateCredit, and TravelAgentCredit values as needed.
4. Verify `HotelNumberSequences` has active rows for:
   - `Receipt`
   - `Refund`
5. Verify indexes:
   - `BookingPayments(BookingId, PaymentStatus)`
   - `BookingPayments(HotelId, CreatedOnUtc, PaymentStatus)`
   - `BookingPayments(PaymentMethodId, PaymentStatus)`
   - unique `BookingPayments(HotelId, ReceiptNumber)` where receipt number is not null
   - `BookingPayments(TransactionReference)` where reference is not null
   - `Bookings(HotelId, PaymentStatus, BookingStatus, IsDeleted)`
   - `Bookings(HotelId, BalanceAmount, PaymentStatus)` where not deleted
   - `Bookings(HotelId, RefundDueAmount, PaymentStatus)` where not deleted

## Manual Smoke: Collect Payment From Booking View

1. Open `/admin/front-office/bookings`.
2. Open a Confirmed booking with balance due.
3. Open the Payments tab.
4. Verify the summary shows grand total, paid amount, balance amount, refund due, and payment status.
5. Click `Collect Payment`.
6. Select `BalancePayment` and `UPI`.
7. Enter amount equal to the balance.
8. Submit without transaction reference and verify validation blocks the request.
9. Enter a transaction reference and submit.
10. Verify the receipt modal shows receipt number, booking number, guest, amount, method, reference, and paid date.
11. Print the receipt.
12. Verify booking summary updates to Paid and balance zero.
13. Verify payment history includes the new receipt row.

## Manual Smoke: Payment Collection Queue

1. Open Billing & Payments -> Payment Collection.
2. Filter by hotel and payment status `PartiallyPaid`.
3. Search by booking number, guest name, and mobile.
4. Verify due bookings show booking number, guest, mobile, check-in, checkout, grand total, paid, balance, status, and Collect action.
5. Click Collect and complete a Cash payment.
6. Verify transaction reference is optional for Cash.
7. Verify the row disappears or updates when balance reaches zero.

## Manual Smoke: Payment History

1. Open Billing & Payments -> Payment History.
2. Filter by today's date range.
3. Filter by payment direction `In`.
4. Filter by receipt number from the collection smoke test.
5. Open receipt and verify `isTaxInvoice` is false.
6. Confirm failed/cancelled attempts appear in history but do not affect paid amount.

## Manual Smoke: Refund Due And Refund Processing

1. Open Billing & Payments -> Refund Due.
2. Select a Cancelled or NoShow booking with refund due.
3. Click `Process Refund`.
4. Select `UPI`.
5. Enter refund amount greater than refund due and verify validation blocks the request.
6. Enter refund amount equal to refund due.
7. Submit without transaction reference and verify validation blocks the request.
8. Enter reference and submit.
9. Verify refund receipt number starts with `RF-`.
10. Verify refund due becomes zero and payment status becomes Refunded.
11. Open booking Payments tab and verify an outgoing Refund row appears.

## API Smoke

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "BookingPayment|PaymentCollection|BookingRefund"
```

Expected coverage:

- Payment summary returns booking financial fields and RowVersion.
- Collect payment rejects missing digital references and stale RowVersion.
- Collect payment commits receipt sequence, `BookingPayments`, booking totals, and history together.
- Failed/cancelled attempts do not count toward paid amount.
- Payment receipt returns print/download-friendly projection and `isTaxInvoice = false`.
- Refund due list returns only bookings with refund due.
- Process refund rejects excessive amounts and commits outgoing refund plus sequence update atomically.

## Angular Smoke

```powershell
Set-Location frontend
npm test -- --watch=false
npm run build
```

Expected coverage:

- Booking View Payments tab summary/history/action visibility.
- Collect Payment dialog reference validation by payment mode.
- Payment Collection list filters and Collect action.
- Payment History filters and receipt action.
- Refund Due list and Process Refund dialog validation.
- Receipt dialog print/download actions.

## Monitoring

Track:

- payment collection validation failures by reason
- payment collection transaction rollback count
- receipt sequence lock/configuration failures
- duplicate receipt/transaction reference failures
- refund due total and aging by hotel
- refund processing failures and rollback count
- payment history query latency
- receipt print/download errors

## Rollback

1. Hide Angular Billing & Payments menu entries for Payment Collection, Payment History, and Refund Due.
2. Hide Booking View payment action buttons while keeping read-only existing payment display if safe.
3. Disable new API endpoints at controller/route level.
4. Keep `BookingPayments` rows and receipt numbers already created; do not delete successful payment/refund records.
5. If a migration must be reverted before production data exists, reverse only newly added indexes/columns that are not used by previous booking modules.
6. Leave final invoice and folio modules untouched because this module does not create invoice state.

## Validation Run: 13-May-2026

```powershell
dotnet build atithi-suite.slnx --no-restore
```

Result: passed with 0 warnings and 0 errors.

```powershell
Set-Location frontend
npm run build
```

Result: Angular compilation completed, but production bundle generation failed on the existing component style budget for `frontend/src/app/features/new-reservation/new-reservation-page.component.ts` by 198 bytes.
