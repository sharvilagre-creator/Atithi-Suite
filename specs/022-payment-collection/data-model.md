# Data Model: Payment Collection

## PaymentSummary

- `bookingId` (guid)
- `bookingNumber` (string)
- `hotelId` (guid)
- `hotelName` (string)
- `guestName` (string)
- `mobileNumber` (string, nullable)
- `checkInDate` (date)
- `checkoutDate` (date)
- `bookingStatus` (string)
- `paymentStatus` (string)
- `currencyCode` (char(3))
- `grandTotalAmount` (decimal)
- `paidAmount` (decimal)
- `balanceAmount` (decimal)
- `refundDueAmount` (decimal)
- `rowVersion` (string/base64)

## CollectPaymentRequest

- `paymentType` (string, required): `Advance`, `BookingPayment`, `BalancePayment`, `Deposit`, `Adjustment`
- `paymentMethodId` (int, required)
- `paymentMode` (string, required): `Cash`, `Card`, `UPI`, `BankTransfer`, `PaymentGateway`, `PayAtHotel`, `CorporateCredit`, `TravelAgentCredit`
- `paymentAmount` (decimal, required, greater than 0)
- `currencyCode` (char(3), required, matches booking)
- `transactionReference` (string, required for digital methods)
- `gatewayTransactionId` (string, nullable)
- `paidOnUtc` (datetime UTC, required)
- `remarks` (string, nullable, max 500)
- `bookingRowVersion` (string/base64, required)

## CollectPaymentResponse

- `paymentId` (guid)
- `receiptNumber` (string)
- `bookingNumber` (string)
- `paidAmount` (decimal)
- `balanceAmount` (decimal)
- `refundDueAmount` (decimal)
- `paymentStatus` (string)
- `rowVersion` (string/base64)

## ProcessRefundRequest

- `refundMethodId` (int, required)
- `paymentMode` (string, required)
- `refundAmount` (decimal, required, greater than 0)
- `currencyCode` (char(3), required, matches booking)
- `transactionReference` (string, required for digital/bank/gateway refund)
- `gatewayTransactionId` (string, nullable)
- `remarks` (string, nullable, max 500)
- `bookingRowVersion` (string/base64, required)

## ProcessRefundResponse

- `paymentId` (guid)
- `refundReceiptNumber` (string)
- `bookingNumber` (string)
- `refundDueAmount` (decimal)
- `paymentStatus` (string)
- `rowVersion` (string/base64)

## BookingPayment

Recommended MVP fields, matching or extending the existing company-standard table:

| Field | Type | Notes |
|-------|------|-------|
| `Id` | uniqueidentifier | Primary identifier; legacy `BookingPaymentId` may exist and should be mapped carefully |
| `BookingId` | uniqueidentifier | FK/logical link to `Bookings` |
| `HotelId` | uniqueidentifier | Hotel scope for history and receipt uniqueness |
| `PaymentMethodId` | int null | FK/logical link to `PaymentMethods` |
| `PaymentType` | nvarchar(30) | `Advance`, `BookingPayment`, `BalancePayment`, `Refund`, `Deposit`, `Adjustment` |
| `PaymentDirection` | nvarchar(10) | `In` or `Out` |
| `PaymentAmount` | decimal(18,2) | Positive amount |
| `CurrencyCode` | char(3) | Booking currency |
| `PaymentStatus` | nvarchar(30) | `Pending`, `Success`, `Failed`, `Cancelled`, `Refunded` |
| `PaymentMode` | nvarchar(30) | Cash/card/UPI/bank/gateway/credit mode |
| `ReceiptNumber` | nvarchar(50) null | `RCT-YYYY-NNNNNN` or `RF-YYYY-NNNNNN` for successful rows |
| `TransactionReference` | nvarchar(150) null | Required for digital modes |
| `GatewayTransactionId` | nvarchar(150) null | Optional gateway id |
| `PaidOnUtc` | datetime2 null | Payment/refund timestamp |
| `Remarks` | nvarchar(500) null | Staff remarks |
| `CreatedBy` | uniqueidentifier null | Actor |
| `CreatedOnUtc` | datetime2 | Insert timestamp |
| `ModifiedBy` | uniqueidentifier null | Only for pending/cancelled attempts in future |
| `ModifiedOnUtc` | datetime2 null | Only for pending/cancelled attempts in future |
| `RowVersion` | rowversion | Concurrency token |

Indexes to verify:

- `IX_BookingPayments_BookingId (BookingId, PaymentStatus)`
- `IX_BookingPayments_Hotel_Date (HotelId, CreatedOnUtc, PaymentStatus)`
- `IX_BookingPayments_Method (PaymentMethodId, PaymentStatus)`
- `UX_BookingPayments_Hotel_ReceiptNumber (HotelId, ReceiptNumber) WHERE ReceiptNumber IS NOT NULL`
- `IX_BookingPayments_TransactionReference (TransactionReference) WHERE TransactionReference IS NOT NULL`

## PaymentMethod

- `Id` (int)
- `PaymentMethodCode` (string)
- `PaymentMethodName` (string)
- `Status`/active flag
- `DisplayOrder`

Validation behavior:

- Cash: transaction reference optional.
- Card, UPI, BankTransfer, PaymentGateway: transaction reference required.
- CorporateCredit, TravelAgentCredit: transaction reference optional for MVP.

## HotelNumberSequence

Required sequence types:

- `Receipt` -> `RCT-YYYY-NNNNNN`
- `Refund` -> `RF-YYYY-NNNNNN`

Rules:

- Sequence row must be hotel-scoped and active.
- Sequence row is locked and incremented inside the payment/refund transaction.
- Receipt number must be unique per hotel.
- Missing sequence row returns validation/configuration error and no payment/refund row is inserted.

## RefundDueBooking

- `bookingId` (guid)
- `bookingNumber` (string)
- `guestName` (string)
- `mobileNumber` (string, nullable)
- `bookingStatus` (string, usually `Cancelled` or `NoShow`)
- `paidAmount` (decimal)
- `chargeAmount` (decimal, cancellation/no-show charge when available)
- `refundDueAmount` (decimal)
- `paymentStatus` (string, `RefundDue`)
- `rowVersion` (string/base64)

## PaymentReceipt

- `paymentId` (guid)
- `bookingId` (guid)
- `hotelId` (guid)
- `receiptNumber` (string)
- `receiptType` (string): `PaymentReceipt`, `AdvanceReceipt`, `RefundReceipt`
- `bookingNumber` (string)
- `guestName` (string)
- `hotelName` (string)
- `amount` (decimal)
- `currencyCode` (char(3))
- `paymentType` (string)
- `paymentDirection` (string)
- `paymentMode` (string)
- `paymentMethodName` (string)
- `transactionReference` (string, nullable)
- `gatewayTransactionId` (string, nullable)
- `paidOnUtc` (datetime)
- `remarks` (string, nullable)

## Relationships

- `Bookings` 1 -> many `BookingPayments`
- `PaymentMethods` 1 -> many `BookingPayments`
- `Hotels` 1 -> many `BookingPayments`
- `Hotels` 1 -> many `HotelNumberSequences`
- `Bookings` 1 -> many `BookingStatusHistories`
- `BookingCancellations`/`BookingNoShows` provide charge snapshots used by refund due and collectible balance screens.

## Validation Rules

Collect payment:

- Booking must exist and be hotel-scoped for the actor.
- Permission `payment.collect` is required.
- Booking status must be Confirmed, PendingPayment, Hold, or CheckedIn.
- Cancelled/NoShow bookings are allowed only when cancellation/no-show charge leaves balance to collect.
- Payment amount must be greater than zero.
- Payment amount must not exceed balance amount unless overpayment is explicitly enabled later.
- Currency must match booking currency.
- Payment method must be active.
- Transaction reference is required for Card, UPI, BankTransfer, and PaymentGateway.
- RowVersion must match.

Refund:

- Booking must exist and be hotel-scoped for the actor.
- Permission `payment.refund` is required.
- `RefundDueAmount` must be greater than zero.
- Refund amount must be greater than zero and less than or equal to refund due.
- Currency must match booking currency.
- Refund method must be active.
- Transaction reference is required for Card, UPI, BankTransfer, and PaymentGateway refund.
- RowVersion must match.

Payment status:

- `PaidAmount = 0` and `RefundDueAmount = 0` -> `Unpaid`
- `PaidAmount > 0` and `PaidAmount < GrandTotalAmount` -> `PartiallyPaid`
- `PaidAmount >= GrandTotalAmount` -> `Paid`
- `RefundDueAmount > 0` -> `RefundDue`
- `RefundDueAmount = 0` after refund completion -> `Refunded`

Calculation rules:

- Paid amount includes only successful incoming payment records.
- Refund rows use PaymentDirection `Out` and do not count as paid amount.
- Failed, Pending, Cancelled, and Refunded statuses do not count toward paid amount.
- Successful rows are immutable for MVP; corrections use future adjustment/reversal workflow.

## State Transitions

Payment status transitions from collection:

- `Unpaid -> PartiallyPaid`
- `Unpaid -> Paid`
- `PartiallyPaid -> Paid`
- `RefundDue -> Paid` only when incoming collection resolves collectible balance and no refund due remains

Payment status transitions from refund:

- `RefundDue -> Refunded` when refund due reaches zero
- `RefundDue -> RefundDue` for partial refunds

Future transitions outside this module:

- `Paid -> Settled` through Checkout + Invoice/Folio
- `Pending -> Cancelled` through payment attempt cancellation
- Adjustment/reversal states through payment correction workflow

