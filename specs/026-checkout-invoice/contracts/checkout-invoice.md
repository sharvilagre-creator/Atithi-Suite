# API Contract: Checkout + Invoice

## GET `/api/v1/hotels/{hotelId}/departures`

Query: `departureDate`, `bookingStatus`, `paymentStatus`, `folioStatus`, `balanceStatus`, `roomTypeId`, `floorId`, `search`, `pageNumber`, `pageSize`

Returns `DepartureListResponse` with `items`, `totalCount`, `hotelId`, `departureDate`.

## GET `/api/v1/bookings/{bookingId}/checkout-readiness`

Returns `CheckoutReadinessDto` with `canCheckout`, issues, warnings, checklist, summary, booking row version, and folio row version.

## POST `/api/v1/bookings/{bookingId}/invoice-preview`

Request: billing details (`invoiceType`, `billingTo`, `billingName`, email/phone/address, tax number, place of supply, notes/footer).

Returns `InvoicePreviewResponse`. No invoice number is generated.

## POST `/api/v1/bookings/{bookingId}/checkout`

Request includes booking/folio row versions, billing details, room key/mini-bar/housekeeping confirmations, balance override flag/reason, and remarks.

Response: `CheckoutApiResponse<CheckoutConfirmationDto>` with booking status, invoice id/number, folio status, room and housekeeping status.

## GET `/api/v1/invoices/{invoiceId}`

Returns `InvoiceDetailDto` with hotel, booking, billing, lines, tax breakdowns, and payments.

## GET `/api/v1/hotels/{hotelId}/invoices`

Query: `fromDate`, `toDate`, `invoiceStatus`, `billingTo`, `search`, `pageNumber`, `pageSize`

Returns `InvoiceListResponse`.

## Error and Authorization Contract

- All endpoints require authenticated admin/staff/accounts roles as appropriate.
- Checkout execution requires `checkout.perform`; balance override requires manager/admin or `checkout.with-balance`.
- Validation failures return `400` with `NewReservationErrorResponse`.
- Missing bookings or invoices return `404`.
- Row-version conflicts, duplicate issued invoices, non-open folios, non-checked-in bookings, and blocked checkout states return `409`.

## Snapshot Contract

- `invoice-preview` must not return or reserve `invoiceNumber`.
- `checkout` must generate `invoiceNumber` and persist invoice lines/tax breakdowns in the same transaction.
- `invoices/{invoiceId}` must read the persisted invoice snapshot, not mutable current folio or tax master values.
