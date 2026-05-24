# Data Model: Availability Search

Availability Search is primarily a read model over existing hotel, policy, rate, inventory, tax, promo, and cancellation tables. Search results are not persisted.

## Entity: AvailabilitySearchRequest

Non-persisted API request DTO.

| Field | Type | Required | Rules |
|-------|------|----------|-------|
| hotelId | Guid | Yes | Must reference an active hotel in the requester's authorized scope |
| checkInDate | DateOnly | Yes | Hotel-local date; must be before `checkoutDate` |
| checkoutDate | DateOnly | Yes | Hotel-local date; excluded from occupied nights |
| adults | int | Yes | Must be greater than zero |
| children | int | No | Defaults to zero; cannot be negative |
| rooms | int | Yes | Must be greater than zero |
| roomTypeId | Guid? | No | If provided, must belong to the hotel and be active |
| ratePlanId | Guid? | No | If provided, must belong to the hotel and be active |
| promoCode | string? | No | Trimmed, case-normalized for lookup; maximum length follows promo master rules |

## Entity: StayedNight

Derived value object used during search.

| Field | Type | Rules |
|-------|------|-------|
| date | DateOnly | Generated for every date from `checkInDate` inclusive to `checkoutDate` exclusive |
| sequence | int | 1-based order for pricing summaries and diagnostics |

Validation:

- At least one stayed night must exist.
- The number of stayed nights must satisfy hotel minimum and maximum booking nights.

## Entity: AvailabilitySearchResult

Non-persisted API response DTO representing one bookable room type/rate plan option.

| Field | Type | Rules |
|-------|------|-------|
| optionId | string | Opaque deterministic token or composed key for UI selection; not a reservation |
| hotelId | Guid | Echoes searched hotel |
| roomTypeId | Guid | Returned room type |
| roomTypeName | string | Display name |
| ratePlanId | Guid | Returned rate plan |
| ratePlanName | string | Display name |
| availableRooms | int | Minimum available rooms across all stayed nights |
| baseRate | decimal | Sum of nightly room rates multiplied by requested rooms, before tax/discount |
| tax | decimal | Backend-calculated tax amount |
| discount | decimal | Backend-calculated promo discount amount |
| totalAmount | decimal | `baseRate + tax - discount`, not below zero |
| currencyCode | string | Hotel currency when available; default from hotel configuration |
| cancellationPolicy | CancellationPolicySummary | Rate-plan policy first, hotel default fallback |
| promo | PromoEvaluationSummary? | Included when a promo code was submitted |
| nightlyBreakdown | IReadOnlyList<NightlyAvailabilityPrice> | Optional but recommended for diagnostics and future booking handoff |

## Entity: NightlyAvailabilityPrice

Non-persisted per-night breakdown for a returned option.

| Field | Type | Rules |
|-------|------|-------|
| date | DateOnly | One stayed night only |
| availableRooms | int | Inventory availability for the room type on the date |
| baseRate | decimal | Date-wise base rate from `RoomRateCalendar` |
| taxProfileId | int? | Source tax profile used for calculation |
| tax | decimal | Date-wise tax amount |
| stopSell | bool | Always false for returned options; useful in diagnostics/tests |

## Entity: PromoEvaluationSummary

Non-persisted explanation of promo handling.

| Field | Type | Rules |
|-------|------|-------|
| code | string | Normalized submitted code |
| applied | bool | True only when all promo rules pass |
| discountType | string? | Percentage or Flat when applied |
| discountValue | decimal? | Promo master value when applied |
| discountAmount | decimal | Applied amount, capped by maximum discount where configured |
| message | string | Safe user-facing status |

## Existing Entity Usage

### Hotels

- Source of active hotel, display name, currency, and ownership/scope validation.
- Search excludes inactive or unauthorized hotels.

### HotelOperationalSettings

- Source of `MinimumBookingNights`, `MaximumBookingNights`, `AdvanceBookingDays`, `SameDayBookingAllowed`, and `OverbookingAllowed`.
- Minimum/maximum stay failures reject the search.
- Advance and same-day rules should be enforced if configured.

### HotelBookingPolicySettings

- Source of default cancellation policy fallback and booking restrictions that can affect search display or validation.
- Children policy should be considered when children are requested.

### RoomTypes

- Source of active room type options, occupancy constraints, and display fields.
- Optional room type filter restricts candidates.

### RatePlans

- Source of active rate plan options, meal/cancellation relationships, payment flags, and rate-plan stay limits.
- Optional rate plan filter restricts candidates.

### RoomRateCalendar

- Source of nightly base rate, extra-person rates, stop-sell, tax profile, and rate-calendar stay limits.
- A missing active row for any stayed night excludes that rate plan option.

### RoomInventoryCalendar / RoomInventory

- Source of nightly `TotalRooms`, `BookedRooms`, `BlockedRooms`, `AvailableRooms`, and stop-sell.
- A missing active row for any stayed night makes the room type unavailable.
- Returned `availableRooms` is the minimum across stayed nights.

### TaxProfiles

- Source of active tax percentage and applicability by effective date.
- If a rate row has `TaxProfileId`, it has precedence for that night's tax.

### PromoCodes

- Source of discount rules, effective period, usage limits, public status, and room type/rate plan applicability.
- Promo evaluation never mutates `UsedCount` during search.

### CancellationPolicies

- Source of policy display summary.
- Rate plan cancellation policy has precedence; hotel booking policy default is fallback.

## Relationships

- Hotel 1..* RoomTypes
- Hotel 1..* RatePlans
- Hotel 1..* RoomRateCalendar
- Hotel 1..* RoomInventoryCalendar
- RoomType 1..* RoomRateCalendar
- RoomType 1..* RoomInventoryCalendar
- RatePlan 1..* RoomRateCalendar
- RatePlan 0..1 CancellationPolicy
- HotelBookingPolicySettings 0..1 default CancellationPolicy
- RoomRateCalendar 0..1 TaxProfile
- PromoCode *..* RoomTypes through PromoCodeRoomType
- PromoCode *..* RatePlans through PromoCodeRatePlan

## State Transitions

Availability Search has no persisted lifecycle. UI states are:

1. Empty form
2. Searching
3. Results returned
4. No results
5. Validation error
6. Option selected for booking handoff

Inventory state is not changed by search. Booking hold/confirmation remains responsible for transactional inventory mutation and concurrency protection.
