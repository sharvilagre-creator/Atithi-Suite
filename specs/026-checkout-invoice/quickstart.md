# Quickstart: Checkout + Invoice Module

1. Apply database DDL from `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/company-standard-booking-tables.sql`.
2. Ensure each hotel has an active `HotelNumberSequences` row with `SequenceType = 'Invoice'`.
3. Start the API and Angular app.
4. Open `/admin/front-office/departures`.
5. Select hotel/date and open a booking checkout.
6. Review readiness, folio, payments, and billing details.
7. Generate invoice preview.
8. Confirm checkout.
9. Open `/admin/billing/invoices` or the invoice view/print route.

Expected result:

- Invoice is issued.
- Folio becomes `Closed`.
- Booking becomes `CheckedOut`.
- Room assignments become `CheckedOut`.
- Rooms become `Vacant` and `Dirty`.

## Verification Commands

Run these from the repository root after implementation:

```powershell
dotnet build atithi-suite.slnx
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter "Checkout"
```

Run this from `frontend/`:

```powershell
npm run build -- --configuration development
```

The production Angular build should also pass after the component-style budget in `frontend/angular.json` allows existing large operational screens.
