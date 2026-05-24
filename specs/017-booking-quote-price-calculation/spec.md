# Feature Specification: Booking Quote / Price Calculation

**Feature Branch**: `017-booking-quote-price-calculation`  
**Created**: 2026-05-10  
**Status**: Draft  
**Input**: User description: "After availability search, build the quote engine. Before creating booking, system should calculate final price. Calculate room charges, extra adult charges, extra child charges, extra bed charges, discount, promo code, tax, grand total, advance required, balance amount, cancellation policy, and no-show policy through POST /api/v1/bookings/quote. Angular displays price; .NET backend calculates final price."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Generate Backend Quote (Priority: P1)

A front-office user selects an available room type/rate plan and requests a quote for stay dates, guests, rooms, extra beds, and optional promo code. The backend returns the authoritative final quote.

**Why this priority**: This is the foundation for booking creation. Bookings must not depend on Angular-calculated totals.

**Independent Test**: Submit a valid quote request after availability search and verify room charges, extra guest charges, tax, discount, grand total, advance required, and balance are calculated by the API.

**Acceptance Criteria**:

1. **Given** active rate calendar rows for every stayed night, **When** a quote is requested, **Then** the API returns calculated room charges and totals.
2. **Given** checkout date is provided, **When** the quote is calculated, **Then** checkout date is not charged as an occupied night.
3. **Given** a valid promo code, **When** the quote is calculated, **Then** the discount is calculated and capped by backend rules.
4. **Given** invalid or non-applicable promo code, **When** the quote is calculated, **Then** the quote still returns with promo status explaining why it was not applied.

---

### User Story 2 - Price Extra Occupancy And Beds (Priority: P1)

A front-office user can quote stays where guests exceed base occupancy or request extra beds, and the backend includes extra adult, child, and bed charges.

**Why this priority**: Hotels need accurate pre-booking pricing before reservation creation.

**Independent Test**: Quote a stay with additional adults, children, and extra beds and verify each charge bucket is returned separately.

**Acceptance Criteria**:

1. **Given** adults exceed the room type base occupancy, **When** quote is requested, **Then** extra adult charges are included from `RoomRateCalendar`.
2. **Given** chargeable children are provided, **When** quote is requested, **Then** extra child charges are included from `RoomRateCalendar`.
3. **Given** extra beds are requested, **When** quote is requested, **Then** extra bed charges are included and do not exceed the room configuration limit.

---

### User Story 3 - Return Payment And Policy Details (Priority: P2)

A front-office user reviews advance payment, balance amount, cancellation policy, and no-show policy before creating the reservation.

**Why this priority**: Quote review must explain payment obligation and operational policy before booking.

**Independent Test**: Quote a stay for a hotel/rate plan with configured booking policies and verify advance, balance, cancellation policy, and no-show policy in the response.

**Acceptance Criteria**:

1. **Given** hotel booking policy requires advance payment, **When** quote is requested, **Then** advance required amount and balance amount are returned.
2. **Given** rate plan has cancellation and no-show policies, **When** quote is requested, **Then** rate-plan policies take precedence over hotel defaults.
3. **Given** rate plan policies are absent, **When** quote is requested, **Then** hotel default cancellation and no-show policies are returned.

---

### User Story 4 - Display Backend Quote In Angular (Priority: P2)

Angular presents the backend quote without recalculating financial totals.

**Why this priority**: Front office needs a usable quote screen, but pricing authority remains in the API.

**Independent Test**: Fill the quote form, submit to API, and verify Angular displays returned amounts and policies exactly from the response.

**Acceptance Criteria**:

1. **Given** the API returns a quote, **When** Angular receives it, **Then** it displays all returned amount fields and policy summaries.
2. **Given** backend validation fails, **When** Angular receives validation errors, **Then** it displays the backend messages.

### Edge Cases

- Checkout date must never be charged as a stayed night.
- Missing rate calendar row for any stayed night makes quote invalid.
- Stop-sell or inactive rate calendar row makes quote invalid.
- Requested guests or extra beds beyond room capacity are rejected.
- Promo code can be invalid, expired, exhausted, not applicable to room type/rate plan, or below minimum booking amount.
- Tax profile may be missing or not effective for a night; tax should be zero for that row unless policy requires validation failure.
- Advance percentage may be absent or zero; advance required should then be zero unless online payment policy requires a configured minimum.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST expose `POST /api/v1/bookings/quote`.
- **FR-002**: System MUST calculate all final quote totals in the backend.
- **FR-003**: Angular MUST display quote values returned by the backend and MUST NOT authoritatively calculate room charges, tax, discounts, advance, or balance.
- **FR-004**: Quote request MUST include hotel, room type, rate plan, check-in date, checkout date, adults, children, rooms, optional extra beds, and optional promo code.
- **FR-005**: Quote calculation MUST charge stayed nights only; checkout date is excluded.
- **FR-006**: Quote calculation MUST use date-wise `RoomRateCalendar` rows for base rate, extra adult rate, extra child rate, extra bed rate, stop-sell, active status, and tax profile.
- **FR-007**: System MUST reject quote requests when any stayed night has missing, inactive, or stop-sell rate rows.
- **FR-008**: System MUST validate room type capacity, base occupancy, max adults, max children, max occupancy, and extra bed limits.
- **FR-009**: System MUST calculate and return `roomCharges`, `extraAdultAmount`, `extraChildAmount`, `extraBedAmount`, `discountAmount`, `taxAmount`, `grandTotalAmount`, `advanceRequiredAmount`, and `balanceAmount`.
- **FR-010**: System MUST evaluate promo code validity, applicability, usage limits, minimum booking amount, discount type, and maximum discount.
- **FR-011**: System MUST calculate tax from effective tax profiles on the backend.
- **FR-012**: System MUST resolve cancellation policy and no-show policy using rate plan policy first, then hotel booking policy defaults.
- **FR-013**: System MUST return a nightly breakdown with charge and tax components for auditability and front-office explanation.
- **FR-014**: System MUST return validation errors in the existing API error shape.
- **FR-015**: API OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-016**: If booking creation consumes quote values, booking creation MUST recalculate or verify quote server-side before inventory mutation.

### Operational Requirements

- **OR-001**: No new persistent quote table is required for read-only quote calculation unless implementation introduces quote reservation/locking.
- **OR-002**: Quote calculations MUST emit structured logs without guest PII.
- **OR-003**: Quote calculation failures and promo rejections SHOULD be measurable by reason.
- **OR-004**: Rollback can hide the Angular quote route and keep the endpoint disabled by feature flag if introduced.

### Key Entities

- **BookingQuoteRequest**: Input criteria for a backend quote.
- **BookingQuoteResponse**: Authoritative calculated quote returned to clients.
- **NightlyQuoteBreakdown**: Per-stayed-night base, extra, discount, tax, and total details.
- **RateCalendarQuoteRow**: Existing rate calendar data used for nightly charges.
- **QuotePolicySummary**: Cancellation and no-show policy details shown before booking.
- **PromoEvaluation**: Promo validation and applied discount result.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of quote financial totals are produced by backend tests and API responses, with no Angular authoritative recalculation.
- **SC-002**: Quote API returns all required output fields for valid requests in under 500 ms p95 for typical 1-14 night stays in seeded test data.
- **SC-003**: Backend tests cover checkout-exclusive nights, missing rates, stop-sell, extra adult/child/bed charges, promo discount, tax, advance, balance, cancellation policy, and no-show policy.
- **SC-004**: Angular quote screen displays a valid backend quote and backend validation errors in automated tests.

## Assumptions

- Booking quote is read-only and does not hold inventory.
- Availability Search remains the preferred first step, but quote API still validates rate/rule inputs independently.
- Existing `RoomRateCalendar`, `RatePlans`, `TaxProfiles`, `PromoCodes`, `HotelBookingPolicySettings`, and `CancellationPolicies` are reused.
- If hotel advance rules are absent, advance required defaults to zero.
- Children are chargeable when they exceed included child/base occupancy rules available in room/rate configuration; implementation may use existing room type and rate calendar fields first.
