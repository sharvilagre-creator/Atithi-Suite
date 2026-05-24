# Quickstart: Availability Search

## Implementation Targets

Backend:

- Add `AvailabilitySearchDtos.cs` under `src/AtithiSuite.Application/DTOs/Availability/`.
- Add `IAvailabilitySearchService` and `AvailabilitySearchService` under `src/AtithiSuite.Application/Services/`.
- Add repository/query support through an availability-focused repository or existing rate/inventory repository interfaces.
- Add `AvailabilityController` under `src/AtithiSuite.API/Controllers/` with `POST /api/v1/availability/search`.
- Update dependency injection and OpenAPI coverage.

Frontend:

- Add availability models under `frontend/src/app/core/models/`.
- Add typed `availability-search.service.ts` under `frontend/src/app/core/services/`.
- Add Front Office route/menu item and `AvailabilitySearch` feature component.
- Result grid columns: Room Type, Rate Plan, Available Rooms, Base Rate, Tax, Discount, Total Amount, Cancellation Policy, Select.

## Database Preparation

Search itself does not require a new persistence table.

Implementation should verify or add migration support for:

- Index on inventory calendar by `HotelId`, `RoomTypeId`, `InventoryDate`, `Status`, `StopSell`.
- Index on rate calendar by `HotelId`, `RoomTypeId`, `RatePlanId`, `RateDate`, `Status`, `StopSell`.
- Index on promo code by `HotelId`, normalized `Code`, validity dates, status, and deleted flag.
- Required foreign keys among room type, rate plan, tax profile, and cancellation policy tables.

If the current physical table name is `RoomInventory` rather than `RoomInventoryCalendar`, implementation should map the module contract to the existing entity/table and avoid duplicate tables.

## Backend Verification

Run targeted backend tests after implementation:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter Availability
```

Run the full backend suite before handoff:

```powershell
dotnet test atithi-suite.slnx
```

Required backend test coverage:

- Checkout date is excluded from stayed-night checks.
- Stop-sell inventory date excludes results.
- Stop-sell rate date excludes results.
- Missing inventory row excludes room type.
- Missing rate row excludes rate plan.
- Minimum available rooms across nights is returned.
- Requested rooms must be available on every night.
- Hotel minimum and maximum stay rules are enforced.
- Rate plan and rate-calendar stay rules are enforced.
- Tax and promo discount are backend-calculated.
- Cancellation policy fallback works.
- Unauthorized and forbidden users cannot access scoped hotel results.

## Frontend Verification

Run Angular tests after implementation:

```powershell
cd frontend
npm test -- --watch=false
npm run build
```

The current build can complete with the existing `hotel-dashboard.component.ts` CSS budget warning; treat new warnings or errors from availability search as blockers.

Required frontend test coverage:

- Required field validation for hotel, check-in, checkout, adults, and rooms.
- Checkout after check-in validation.
- Optional room type/rate plan/promo inputs are sent correctly.
- Results grid renders all required columns.
- Empty result state displays backend message.
- Backend validation errors are shown through the existing error pattern.
- Select action emits or routes with backend-provided option details.

## Manual Smoke Test

1. Seed one hotel with operational and booking policy settings.
2. Seed active room types, rate plans, tax profiles, promo codes, cancellation policies, room rates, and room inventory for at least five consecutive dates.
3. Sign in as an authorized Front Office, Manager, or Admin user.
4. Open Front Office > Availability Search.
5. Search a three-night stay and confirm only stayed nights are evaluated.
6. Enable stop-sell for one stayed date and confirm the option disappears.
7. Restore sellability and lower available rooms below requested rooms for one stayed date; confirm the option disappears.
8. Apply a valid promo code and confirm discount and total amount change.
9. Click Select and verify the booking handoff still requires backend revalidation.

Implementation note: automated backend and frontend coverage now verifies the checkout-exclusive date range, stop-sell exclusions, missing calendar rows, every-night inventory sufficiency, hotel/rate stay rules, backend tax/promo totals, cancellation policy fallback, authorization, OpenAPI exposure, Angular validation, result rendering, and select-to-booking draft handoff. The browser smoke test remains the final human verification step.

## Monitoring

Track structured events or metrics for:

- Search count by hotel and result count bucket.
- Validation failure count by reason.
- Empty-result count by hotel/date range.
- Promo rejected/applied counts.
- Search duration p50/p95/p99.
- Query exceptions and timeout count.

Do not log guest names, contact details, payment details, or sensitive hotel management notes.

## Rollback

- Hide or disable Front Office > Availability Search route/menu item.
- Keep backend endpoint deployable but optionally guarded by a feature flag if introduced.
- No search-result data rollback is required because search is read-only.
- If indexes are added and need rollback, remove only the new indexes after verifying no booking/rate-inventory query depends on them.
