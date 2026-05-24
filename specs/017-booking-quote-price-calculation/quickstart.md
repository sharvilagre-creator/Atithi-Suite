# Quickstart: Booking Quote / Price Calculation

## Implementation Targets

Backend:

- Add quote DTOs under `src/AtithiSuite.Application/DTOs/Booking/BookingQuoteDtos.cs`.
- Add `IBookingQuoteService` and `BookingQuoteService` under `src/AtithiSuite.Application/Services/`.
- Add `IBookingQuoteRepository` and EF-backed read repository for quote data.
- Add `POST /api/v1/bookings/quote` to an API controller.
- Register service/repository in dependency injection.
- Update OpenAPI metadata and API tests.

Frontend:

- Add `booking-quote.model.ts`.
- Add `booking-quote.service.ts`.
- Add or replace placeholder route `front-office-booking-quote-price-calculation` with a real quote component.
- Display backend response fields without recalculating totals.

## Database Preparation

No new quote persistence table is expected for v1.

Verify indexes already support:

- `RoomRateCalendar`: `HotelId`, `RoomTypeId`, `RatePlanId`, `RateDate`, `Status`, `StopSell`.
- `TaxProfiles`: effective date range and status.
- `PromoCodes`: hotel/code/status/effective dates and applicability joins.
- `CancellationPolicies`: policy type/status.

## Backend Verification

Run targeted backend tests:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore --filter "BookingQuote|AvailabilitySearchBookingHandoff"
```

Current implementation verification also uses:

```powershell
dotnet build src/AtithiSuite.API/AtithiSuite.API.csproj --no-restore
```

Required backend coverage:

- Checkout date excluded from charged nights.
- Missing rate row rejects quote.
- Stop-sell rate row rejects quote.
- Room charges from date-wise base rates.
- Extra adult, extra child, and extra bed amounts.
- Promo applied, capped, invalid, and non-applicable cases.
- Tax calculated from effective tax profile.
- Grand total, advance required, and balance amount.
- Cancellation policy and no-show policy precedence/fallback.
- Authorization and hotel scope checks.
- OpenAPI schema includes request, response, and errors.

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

- Required field validation.
- Quote request sends hotel, room type, rate plan, dates, guests, rooms, extra beds, promo.
- Response displays room charges, extra charges, discount, tax, grand total, advance, balance.
- Cancellation and no-show policies display from backend.
- Backend validation errors display through existing error pattern.
- Component does not recalculate financial totals.

## Manual Smoke Test

1. Seed a hotel, room type, rate plan, tax profile, promo code, cancellation policy, no-show policy, and room rate calendar for at least three stayed nights.
2. Open Front Office > Availability Search and select an available option.
3. Open Booking Quote / Price Calculation.
4. Enter adults, children, rooms, extra beds, and promo code.
5. Submit quote and verify backend returns all amount buckets.
6. Confirm Angular displays backend values exactly.
7. Change checkout date and confirm checkout date is not charged.
8. Enable stop-sell for one stayed date and confirm quote is rejected.

## Monitoring

Track:

- Quote count by hotel.
- Quote failures by validation/business reason.
- Promo applied/rejected count by reason.
- Quote duration p50/p95/p99.
- Exceptions/timeouts.

Do not log guest names, contact details, payment details, or secrets.

## Rollback

- Hide or disable the quote route/menu item.
- Disable the API endpoint by feature flag if introduced.
- No quote data rollback is required because v1 quote is read-only.
