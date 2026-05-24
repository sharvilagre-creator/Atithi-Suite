# Research: Availability Search

## Decision: Implement Availability Search As A Backend-Owned Application Service

**Rationale**: The constitution requires availability, pricing, taxes, discounts, and cancellation rules to live in the backend. A dedicated `AvailabilitySearchService` can coordinate validation, date-wise inventory, rate calendar, tax, promo, and cancellation policy rules while returning stable DTOs to Angular and future clients.

**Alternatives considered**:

- Angular-calculated pricing and filtering: Rejected because it violates backend-owned business rules and would drift from mobile/API consumers.
- Direct controller query composition: Rejected because the same search logic must be reusable by booking flows and future customer channels.

## Decision: Use Checkout-Exclusive Stayed Night Expansion

**Rationale**: The business rule states checkout date is not counted as an occupied night. The backend will expand nights as `[checkInDate, checkoutDate)` and evaluate each date in that set for inventory, stop-sell, rate, tax, and stay constraints.

**Alternatives considered**:

- Inclusive checkout checks: Rejected because it would incorrectly require inventory and rates for the departure date.
- DateTime-based evaluation: Rejected for search inputs because hotel-local `DateOnly` values match room-night business semantics.

## Decision: Treat Missing Calendar Rows As Unavailable

**Rationale**: Availability must be checked date-wise. If a room type lacks inventory or a rate plan lacks a rate row for any stayed night, the system cannot prove the option is sellable and should exclude it.

**Alternatives considered**:

- Fallback to room type base price or room count: Rejected because it bypasses explicit date-wise inventory and rate calendar controls.
- Return partial availability: Rejected for this module because the result grid represents bookable options for the requested stay.

## Decision: Return Minimum Available Rooms Across Stayed Nights

**Rationale**: The result grid has one `Available Rooms` column. For multi-night stays, the meaningful available count is the minimum available rooms among all stayed nights after stop-sell and status filters.

**Alternatives considered**:

- Return first-night availability: Rejected because it can overstate inventory.
- Return per-date breakdown in the primary grid: Deferred. It may be useful in an advanced drill-down, but the requested grid is option-level.

## Decision: Apply Stay Rules From Hotel, Rate Plan, And Rate Calendar

**Rationale**: Hotel operational settings define broad minimum/maximum booking nights. Rate plans and date-wise rate calendar rows can define stricter product-level controls. The backend should reject hotel-level violations and exclude rate-plan options that violate product-level rules.

**Alternatives considered**:

- Apply only hotel settings: Rejected because rate calendars include minimum/maximum stay fields.
- Apply only rate-plan settings: Rejected because hotel policy must be authoritative for all products.

## Decision: Calculate Pricing From Date-Wise RoomRateCalendar Rows

**Rationale**: Availability Search needs a priced result by room type and rate plan. Date-wise `RoomRateCalendar` rows are the authoritative nightly price source and carry rate stop-sell and tax profile references.

**Alternatives considered**:

- Use `RoomType.BasePrice`: Rejected for this module because it ignores rate plan and date-wise pricing.
- Use a new pricing table: Rejected because the existing rate calendar already models the required business surface.

## Decision: Use Existing TaxProfiles And PromoCodes For Search-Time Quote

**Rationale**: The result grid includes tax, discount, and total amount. The backend should evaluate active tax profiles from rate calendar references or hotel defaults and active promo codes with applicability to hotel, room type, and rate plan.

**Alternatives considered**:

- Delay tax and discount until booking: Rejected because front office needs quote totals in the search grid.
- Persist quote rows during search: Rejected for v1 because search does not reserve inventory; booking confirmation must revalidate and recalculate.

## Decision: No New Persistence Tables For Search Results

**Rationale**: Availability search is a read-only query/quote workflow. It uses existing master and calendar tables. Implementation may add indexes, SQL views, or a query/stored procedure, but not a new result table.

**Alternatives considered**:

- Persist every search: Rejected due to storage churn and privacy concerns. Structured logs/metrics are enough for operations.
- Hold inventory on search: Rejected because the user requested search, and booking hold/confirmation must be the inventory mutation boundary.

## Decision: Front Office Menu With Reusable API Contract

**Rationale**: The requested UI location is Front Office > Availability Search. The API contract remains versioned and channel-safe so the same application logic can later support customer booking or mobile flows.

**Alternatives considered**:

- Customer-only public search endpoint: Deferred because the requested module is Front Office.
- Internal-only service with no API: Rejected because Angular and future clients need an API-first contract.

No clarification items remain.
