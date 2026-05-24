# Feature Specification: Availability Search

**Feature Branch**: `016-availability-search`  
**Created**: 2026-05-10  
**Status**: Draft  
**Input**: User description: "Develop Availability Search under Front Office. Check available room types, stayed dates, rates, rate plans, available room count, tax, discount, total amount, cancellation policy, and selection using POST /api/v1/availability/search. Use Hotels, HotelOperationalSettings, HotelBookingPolicySettings, RoomTypes, RatePlans, RoomRateCalendar, RoomInventoryCalendar, TaxProfiles, PromoCodes, and CancellationPolicies. Checkout date is not counted as occupied night; availability must be checked date-wise; stop-sell dates are not bookable; available rooms must be enough for every stayed night; hotel minimum and maximum stay rules must be applied."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Search Available Inventory (Priority: P1)

A front-office user can search a hotel and stay date range to see which room type and rate plan combinations are bookable for the requested party and room count.

**Why this priority**: Availability Search is the foundation of the booking engine; booking cannot proceed until the system can prove inventory is available for every stayed night.

**Independent Test**: Can be fully tested by creating date-wise inventory and rates, opening Front Office > Availability Search, entering required search fields, and confirming only bookable options are returned.

**Acceptance Criteria**:

1. **Given** a hotel has inventory for each night from check-in through the night before checkout, **When** the user searches for those dates, **Then** the result grid shows room type and rate plan options whose available room count is at least the requested room count for every stayed night.
2. **Given** checkout is 2026-06-04, **When** availability is checked for a stay beginning 2026-06-01, **Then** inventory is checked for 2026-06-01, 2026-06-02, and 2026-06-03 only.
3. **Given** any stayed date has stop-sell enabled for inventory or rate, **When** the user searches across that date, **Then** the affected room type/rate plan combination is excluded.
4. **Given** any stayed date has fewer available rooms than requested, **When** the user searches, **Then** the affected room type/rate plan combination is excluded.

---

### User Story 2 - Calculate Rates, Tax, Discounts, And Totals (Priority: P1)

A front-office user can see the base rate, tax, promo discount, and total amount for each available room type and rate plan.

**Why this priority**: The search result must be financially meaningful before a booking selection can be trusted.

**Independent Test**: Can be tested with seeded rate calendar, tax profile, and promo code data by verifying calculated totals in the result grid.

**Acceptance Criteria**:

1. **Given** a room type/rate plan has date-wise rates for all stayed nights, **When** availability is searched, **Then** base rate is calculated from the stayed nights only.
2. **Given** applicable tax profiles exist for searched dates, **When** results are returned, **Then** tax is calculated by the backend and included in each result.
3. **Given** a valid promo code applies to the selected hotel, room type, rate plan, dates, and amount, **When** the user searches with that promo code, **Then** discount and total amount reflect the backend-calculated promotion.
4. **Given** an invalid or inapplicable promo code is submitted, **When** the user searches, **Then** the system returns a validation response or returns results with no discount and a clear promo status, as documented by the API contract.

---

### User Story 3 - Enforce Stay Rules And Policies (Priority: P1)

The backend applies hotel and rate-plan stay-length rules and returns the cancellation policy with each available option.

**Why this priority**: Stay rules and cancellation terms are booking-critical business rules and cannot be left to the client.

**Independent Test**: Can be tested by varying minimum/maximum stay settings and cancellation policy mappings, then confirming results and validation messages.

**Acceptance Criteria**:

1. **Given** the requested nights are below the hotel's minimum stay, **When** the user searches, **Then** the backend rejects the request with a clear validation error.
2. **Given** the requested nights exceed the hotel's maximum stay, **When** the user searches, **Then** the backend rejects the request with a clear validation error.
3. **Given** a rate plan or rate calendar defines stricter stay limits than the hotel, **When** the user searches, **Then** only rate plans satisfying those limits are returned.
4. **Given** a rate plan has a cancellation policy, **When** the option is returned, **Then** the result includes cancellation policy name and summary.

---

### User Story 4 - Filter By Optional Room Type And Rate Plan (Priority: P2)

A front-office user can narrow search results by room type and rate plan when the guest requests a specific product.

**Why this priority**: Filters improve operational speed, but the core availability and pricing rules remain the foundation.

**Independent Test**: Can be tested by searching with and without room type/rate plan filters and comparing returned options.

**Acceptance Criteria**:

1. **Given** room type is selected, **When** the user searches, **Then** only that room type is evaluated and returned if bookable.
2. **Given** rate plan is selected, **When** the user searches, **Then** only that rate plan is evaluated and returned if bookable.
3. **Given** selected filters do not match active hotel products, **When** the user searches, **Then** the backend returns a validation error or an empty result with a clear message.

---

### User Story 5 - Select An Available Option For Booking (Priority: P2)

A front-office user can select a returned availability option to continue into booking creation using backend-generated option details.

**Why this priority**: Search should hand off a trustworthy selection to the booking engine without recalculating business rules in Angular.

**Independent Test**: Can be tested by clicking Select in a result row and verifying the selected room type, rate plan, dates, rooms, and priced totals are passed to the next booking step.

**Acceptance Criteria**:

1. **Given** availability results are displayed, **When** the user selects an option, **Then** the selected room type, rate plan, stay dates, guest counts, rooms, and priced amount are available to the booking workflow.
2. **Given** time passes after search results are displayed, **When** the user proceeds to booking, **Then** booking confirmation still rechecks availability before inventory is held or confirmed.

### Edge Cases

- Check-out date equal to or before check-in date is rejected.
- Children count is optional and defaults to zero; negative adults, children, or rooms are rejected.
- Adults and children must fit the selected room type occupancy rules where those rules exist.
- If a required `RoomInventoryCalendar` row is missing for any stayed night, that room type is treated as unavailable for that night.
- If a required `RoomRateCalendar` row is missing for any stayed night/rate plan, that rate plan is excluded.
- If hotel-level overbooking is disabled, returned availability cannot exceed physical available inventory; if overbooking is later supported, the backend must document and own that rule.
- If multiple tax profiles could apply, deterministic backend precedence must be used and covered by tests.
- If the promo code is expired, inactive, usage-limited, not public/applicable, or below minimum amount, discount is not applied and the response explains the promo outcome.
- Time zone differences do not change stayed date evaluation; submitted dates are hotel-local calendar dates.
- The API must not expose internal cost, margin, or sensitive inventory-management notes.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide a Front Office > Availability Search menu item for authorized front-office, manager, and admin users.
- **FR-002**: System MUST provide an Availability Search form with Hotel, Check-in Date, Checkout Date, Adults, Children, Rooms, Room Type, Rate Plan, and Promo Code fields.
- **FR-003**: Hotel, Check-in Date, Checkout Date, Adults, and Rooms MUST be required.
- **FR-004**: System MUST expose `POST /api/v1/availability/search` with documented request, response, authorization, and error schemas.
- **FR-005**: Backend MUST validate check-out date is after check-in date and calculate nights as check-in inclusive through checkout exclusive.
- **FR-006**: Backend MUST evaluate availability date-wise for every stayed night.
- **FR-007**: Backend MUST exclude any room type/rate plan combination with inventory stop-sell on any stayed night.
- **FR-008**: Backend MUST exclude any room type/rate plan combination with rate stop-sell on any stayed night.
- **FR-009**: Backend MUST require available rooms to be at least requested rooms for every stayed night.
- **FR-010**: Backend MUST apply hotel minimum and maximum stay rules from operational settings before returning results.
- **FR-011**: Backend MUST apply active rate plan and date-wise rate calendar minimum/maximum stay rules when determining eligible rate plans.
- **FR-012**: Backend MUST only return active hotels, room types, rate plans, rate calendar rows, inventory rows, tax profiles, promo codes, and cancellation policies unless an explicit inactive state is needed for validation messaging.
- **FR-013**: Backend MUST calculate base rate, tax, discount, and total amount; Angular MUST NOT authoritatively calculate final totals.
- **FR-014**: Backend MUST apply promo codes only when active, valid for the search date/time, applicable to the hotel/room type/rate plan, within usage limits, and satisfying amount constraints.
- **FR-015**: Backend MUST return cancellation policy details for each result using rate-plan policy first and hotel default policy as fallback.
- **FR-016**: Result grid MUST display Room Type, Rate Plan, Available Rooms, Base Rate, Tax, Discount, Total Amount, Cancellation Policy, and Select.
- **FR-017**: The Select action MUST carry a backend-derived availability option payload into the booking workflow and booking creation MUST revalidate availability before inventory mutation.
- **FR-018**: API implementation MUST use contract DTOs and must not expose domain entities directly.
- **FR-019**: OpenAPI documentation MUST include success, validation, unauthorized/forbidden, and no-results examples.
- **FR-020**: Angular API traffic MUST go through a typed availability service and centralized HTTP error handling.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST define database migration impact or state that no new persistence table is required for search itself.
- **OR-002**: Feature MUST define indexing/query support for hotel/date/room type/rate plan filtering over rate and inventory calendar tables.
- **OR-003**: Feature MUST emit audit or structured operational events for front-office availability searches and promo validation outcomes without logging guest PII beyond counts.
- **OR-004**: Feature MUST define monitoring signals for validation failures, empty searches, slow searches, and promo-code rejection rates.
- **OR-005**: Feature MUST define rollback behavior so the UI/menu can be disabled without breaking existing booking or rate inventory modules.

### Key Entities *(include if feature involves data)*

- **Availability Search Request**: Non-persisted command containing hotel, dates, adults, children, rooms, optional room type, optional rate plan, and optional promo code.
- **Availability Search Result**: Non-persisted priced option containing room type, rate plan, minimum available rooms across stayed nights, base rate, tax, discount, total amount, cancellation policy, and selection payload.
- **Stayed Night**: A hotel-local date from check-in inclusive through checkout exclusive used for inventory and rate evaluation.
- **Room Inventory Calendar**: Date-wise room type inventory used to determine available rooms and stop-sell status.
- **Room Rate Calendar**: Date-wise room type/rate plan price and sellability used to calculate base rate and enforce rate-level stop-sell.
- **Rate Plan**: Sellable pricing product associated with a hotel, room rates, stay limits, meal plan, and cancellation policy.
- **Promo Code Evaluation**: Backend decision explaining whether a submitted promo code applied and how much discount it produced.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of accepted availability results have sufficient available rooms for every stayed night.
- **SC-002**: 100% of checkout-exclusive date range tests exclude checkout-date inventory from occupancy calculations.
- **SC-003**: 100% of stop-sell test cases prevent affected dates from being returned as bookable.
- **SC-004**: 95% of availability searches over a 30-night range return within 2 seconds in the test environment with representative seed data.
- **SC-005**: 100% of result rows show backend-calculated base rate, tax, discount, total amount, and cancellation policy.
- **SC-006**: 100% of booking handoff tests revalidate availability before inventory is held or confirmed.

## Assumptions

- Availability Search is a Front Office module for authenticated staff, manager, and admin users in this first implementation.
- A future public/customer booking flow may reuse the same backend service through a channel-appropriate endpoint or authorization policy.
- Dates are submitted and evaluated as hotel-local `DateOnly` values.
- Existing rate/inventory master data screens are responsible for maintaining room inventory, room rates, taxes, promo codes, and cancellation policies.
- Search itself does not reserve or mutate inventory; inventory mutation remains part of booking hold/confirmation.
- Missing inventory or missing rate calendar data means unavailable rather than assuming default inventory or price.
