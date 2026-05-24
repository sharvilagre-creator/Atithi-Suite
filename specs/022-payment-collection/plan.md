# Implementation Plan: Payment Collection

**Branch**: `022-payment-collection` | **Date**: 2026-05-13 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/022-payment-collection/spec.md`

## Summary

Build the Billing & Payments Payment Collection module after Booking Cancellation + No-show. The module lets admin, front desk, and accounting staff collect booking advance/balance payments, view payment history, generate payment/refund receipt numbers, print/download simple receipts, process refund due from cancellation/no-show, and keep booking payment totals/status current.

The MVP intentionally uses `BookingPayments` as the single booking-level payment/refund ledger and defers final invoice, tax invoice PDF, guest folio settlement, payment gateway live integration, accounting ledger posting, and notification sending to later modules. Receipt numbers use locked `HotelNumberSequences` rows inside the same transaction as payment/refund inserts.

## Technical Context

**Language/Version**: .NET 10/C# backend, Angular 21 frontend, SQL Server with Dapper transaction patterns  
**Primary Dependencies**: ASP.NET Core Web API, Dapper, Microsoft.Data.SqlClient, Angular standalone components/forms/router/HttpClient, existing booking operations/lifecycle services, payment method master data  
**Storage**: SQL Server shared booking/payment tables: `Bookings`, `BookingPayments`, `PaymentMethods`, `HotelNumberSequences`, `BookingStatusHistories`, `BookingCancellations`, and `BookingNoShows`  
**Testing**: xUnit backend unit/integration/transaction/OpenAPI tests; Angular service/component/route/validation/error tests; targeted `dotnet test`; `npm test -- --watch=false`; Angular build  
**Target Platform**: Authenticated admin/front-office/accounting Angular app and public v1 API usable by future mobile/ops clients  
**Project Type**: Modular monolith web application with backend API and Angular frontend  
**Performance Goals**: Payment summary under 300 ms p95; due/refund/payment history list under 800 ms p95 for bounded hotel/date queries; payment/refund mutation under 1s p95 including sequence lock  
**Constraints**: Backend-owned amount/status calculations; receipt number generation and payment insert in one transaction; no final invoice/tax invoice in this module; successful payments are immutable; all APIs enforce hotel scope and permissions  
**Scale/Scope**: Booking payment summary, booking payment list, collect payment, payment due list, payment history, receipt projection/print/download, refund due list, process refund, Booking View Payments tab, Billing & Payments navigation, tests, operations notes

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular; API remains reusable by future mobile/ops clients.
- Architecture: PASS. API exposes DTO contracts; Application owns use cases/validation/authorization decisions; Infrastructure owns SQL/Dapper transactions; Angular consumes typed services.
- API-first: PASS. [contracts/payment-collection.md](./contracts/payment-collection.md) defines endpoints, schemas, authorization, validation, conflicts, and error responses before implementation.
- System shape: PASS. Modular monolith is preserved; payment collection stays inside the booking/billing module boundary.
- Business rules: PASS. Payment amount validation, refund due rules, receipt number generation, paid/balance/status recalculation, and refund status transitions are backend-owned.
- Booking integrity: PASS. Payment collection does not mutate inventory, but it uses RowVersion and transactional updates to protect booking financial state.
- Identity/security: PASS. Endpoints require authenticated Admin/Manager/Staff plus permissions such as `payment.view`, `payment.collect`, `payment.refund`, and `payment.print-receipt`.
- Auditability: PASS. Successful collection/refund and meaningful payment-status changes are auditable through `BookingPayments`, sequence rows, status history, actor/timestamp fields, and structured logs.
- Quality: PASS. Plan includes backend unit/integration/OpenAPI tests and Angular service/UI/validation/error tests.
- Operations: PASS. Schema/index verification, monitoring signals, rollback notes, and bounded hotel/date query behavior are documented.

## Project Structure

### Documentation (this feature)

```text
specs/022-payment-collection/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- payment-collection.md
`-- tasks.md              # Created by task generation
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       |-- BookingsV1Controller.cs
|       `-- PaymentsController.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Booking/
|   |   |-- BookingOperationsDtos.cs
|   |   `-- BookingPaymentDtos.cs
|   `-- Services/
|       |-- BookingOperationsService.cs
|       `-- BookingPaymentService.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/
|       `-- IBookingPaymentRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Repositories/
    |   `-- BookingPaymentRepository.cs
    `-- Persistence/Sql/Booking/
        `-- company-standard-booking-tables.sql

tests/
`-- AtithiSuite.API.Tests/NewReservation/
    |-- BookingPaymentSummaryTests.cs
    |-- BookingPaymentCollectionTests.cs
    |-- BookingPaymentReceiptTests.cs
    |-- BookingRefundProcessingTests.cs
    |-- BookingPaymentHistoryTests.cs
    `-- BookingPaymentOpenApiTests.cs

frontend/
`-- src/app/
    |-- app.routes.ts
    |-- core/models/
    |   |-- booking-operations.model.ts
    |   `-- booking-payment.model.ts
    |-- core/services/
    |   |-- booking-operations.service.ts
    |   `-- booking-payment.service.ts
    |-- features/
    |   |-- billing-payments/
    |   |   |-- payment-collection-page.component.ts
    |   |   |-- payment-history-page.component.ts
    |   |   |-- refund-due-page.component.ts
    |   |   |-- collect-payment-dialog.component.ts
    |   |   |-- process-refund-dialog.component.ts
    |   |   `-- payment-receipt-dialog.component.ts
    |   `-- booking-operations/
    |       `-- booking-detail-page.component.ts
    `-- shared/navigation/
        `-- masters-setup-menu.config.ts
```

**Structure Decision**: Add a focused `BookingPayment*` service/repository/model set for payment and refund operations while reusing `BookingsV1Controller` for booking-scoped actions and `PaymentsController` for payment/receipt/history endpoints. Angular adds a `billing-payments` feature area and enhances the existing Booking Detail Payments tab.

## Phase 0: Research

Research completed in [research.md](./research.md).

Key decisions:

- Use `BookingPayments` as the MVP ledger for incoming payments and outgoing refunds.
- Generate receipt and refund receipt numbers from `HotelNumberSequences` inside the same transaction as the row insert.
- Recalculate `PaidAmount`, `BalanceAmount`, `RefundDueAmount`, and `PaymentStatus` on the backend after every successful collection/refund.
- Treat payment receipts as receipt projections from `BookingPayments`, not final tax invoices.
- Require transaction references for digital methods and make cash optional.
- Defer final invoice, folio, ledger, gateway reconciliation, and send receipt notifications.

## Phase 1: Design & Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/payment-collection.md](./contracts/payment-collection.md)
- [quickstart.md](./quickstart.md)

### UI Design

Admin navigation:

```text
Billing & Payments
|-- Payment Collection
|-- Payment History
`-- Refund Due
```

Booking View Payments tab:

```text
Grand Total | Paid Amount | Balance Amount | Refund Due | Payment Status
[Collect Payment] [Process Refund]
Receipt No | Type | Method | Direction | Amount | Status | Paid On | Reference | Actions
```

Payment Collection page:

```text
Filters: Hotel | Booking Status | Payment Status | Check-in Date Range | Search
Booking No | Guest | Mobile | Check-in | Checkout | Grand Total | Paid | Balance | Status | Action
```

Collect Payment dialog:

```text
Payment Type | Payment Method | Amount | Payment Date
Transaction Reference | Gateway Transaction Id | Remarks
[Collect Payment] [Cancel]
```

Refund Due page:

```text
Booking No | Guest | Mobile | Booking Status | Paid | Charge | Refund Due | Payment Status | Action
```

Receipt dialog:

```text
Receipt Number | Booking Number | Guest | Amount | Method | Reference | Paid On
[Print Receipt] [Download PDF] [Close]
```

### Backend Transaction Design

Collect payment transaction:

1. Load booking with RowVersion and hotel scope.
2. Validate `payment.collect`, active method, amount, currency, reference rules, allowed status, and balance.
3. Lock `HotelNumberSequences` for sequence type `Receipt`.
4. Generate `RCT-YYYY-NNNNNN`.
5. Insert `BookingPayments` with PaymentDirection `In` and PaymentStatus `Success`.
6. Recalculate paid amount from successful incoming rows.
7. Recalculate balance amount and payment status.
8. Update `Bookings` financial fields and modified actor/timestamp.
9. Insert status history/audit event when payment status changes.
10. Commit or roll back all changes.

Process refund transaction:

1. Load booking with RowVersion and hotel scope.
2. Validate `payment.refund`, refund due, amount, currency, method, and reference rules.
3. Lock `HotelNumberSequences` for sequence type `Refund`.
4. Generate `RF-YYYY-NNNNNN`.
5. Insert `BookingPayments` with PaymentType `Refund`, PaymentDirection `Out`, and PaymentStatus `Success`.
6. Reduce `Bookings.RefundDueAmount`.
7. Update booking payment status to Refunded if no refund due remains.
8. Insert status history/audit event when payment status changes.
9. Commit or roll back all changes.

### API Design

New endpoints:

- `GET /api/v1/hotels/{hotelId}/payments/bookings-due`
- `GET /api/v1/bookings/{bookingId}/payments`
- `POST /api/v1/bookings/{bookingId}/payments`
- `GET /api/v1/bookings/{bookingId}/payment-summary`
- `GET /api/v1/payments/{paymentId}/receipt`
- `POST /api/v1/payments/{paymentId}/send-receipt`
- `GET /api/v1/hotels/{hotelId}/refunds/due`
- `POST /api/v1/bookings/{bookingId}/refunds`
- `GET /api/v1/bookings/{bookingId}/refunds`
- `GET /api/v1/hotels/{hotelId}/payments`

### Post-Design Constitution Check

- PASS. The design keeps API-first contracts, Clean Architecture boundaries, backend-owned payment/refund rules, transactional sequence generation, authorization, RowVersion concurrency, audit/status history, tests, and operational rollback planning.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| None | N/A | N/A |
