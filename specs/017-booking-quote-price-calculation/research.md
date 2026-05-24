# Research: Booking Quote / Price Calculation

## Decision: Quote endpoint is read-only and does not reserve inventory

**Rationale**: Availability Search already identifies bookable options, while booking creation is the inventory mutation boundary. A quote should explain price and policy without holding rooms or changing inventory.

**Alternatives considered**: Persist quote snapshots or lock inventory during quote. Rejected for v1 because it introduces expiration, concurrency, and cleanup concerns better handled by booking hold/creation.

## Decision: Backend recalculates all quote totals from rate calendar rows

**Rationale**: The constitution requires backend-owned pricing. `RoomRateCalendar` already contains base rate, extra adult rate, extra child rate, extra bed rate, stop-sell, status, and tax profile references.

**Alternatives considered**: Reusing Angular availability result totals or client-side recalculation. Rejected because client totals can drift or be manipulated.

## Decision: Checkout date is excluded from quote nights

**Rationale**: The booking domain rule already established by Availability Search is checkout-exclusive occupancy. Quote and booking must use the same stayed-night expansion.

**Alternatives considered**: Charging checkout date for day-use. Rejected for this module; day-use needs a separate future rule.

## Decision: Policy precedence is rate plan first, hotel default second

**Rationale**: Rate plans can define offer-specific cancellation/no-show rules. Hotel booking policy settings provide default fallback when rate plan policies are absent.

**Alternatives considered**: Hotel policy always wins. Rejected because it prevents rate-plan-specific packages and refund rules.

## Decision: Advance required uses hotel booking policy defaults

**Rationale**: Existing hotel setup includes advance payment flags/percentage. Quote should surface expected payment before reservation creation.

**Alternatives considered**: Fixed advance amount in the quote request. Rejected because clients must not authoritatively define payment obligations.

## Decision: Promo evaluation mirrors Availability Search behavior

**Rationale**: Promo code validity, applicability, usage limits, minimum booking amount, discount type, and maximum discount should remain consistent across search and quote.

**Alternatives considered**: Treat invalid promo as request failure. Rejected because a front-office quote can still be useful with an explicit "promo not applied" status.
