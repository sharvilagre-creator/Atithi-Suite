# Data Model: Booking Quote / Price Calculation

## BookingQuoteRequest

Represents quote input from Angular or mobile clients.

Fields:

- `hotelId` (Guid, required)
- `roomTypeId` (Guid, required)
- `ratePlanId` (Guid, required)
- `checkInDate` (DateOnly, required)
- `checkoutDate` (DateOnly, required, must be after check-in)
- `adults` (integer, required, >= 1)
- `children` (integer, optional, >= 0)
- `rooms` (integer, required, >= 1)
- `extraBeds` (integer, optional, >= 0)
- `promoCode` (string, optional)
- `availabilityOptionId` (string, optional, non-authoritative correlation from Availability Search)

Validation:

- Checkout date is excluded from stayed nights.
- Stayed nights count must be positive.
- Room type and rate plan must belong to the hotel and be active.
- Requested occupancy and extra beds must fit room configuration.

## BookingQuoteResponse

Authoritative backend-calculated quote.

Fields:

- `quoteId` (string, stable response correlation, not a booking hold)
- `hotelId`, `roomTypeId`, `ratePlanId`
- `checkInDate`, `checkoutDate`, `nights`
- `rooms`, `adults`, `children`, `extraBeds`
- `currencyCode`
- `roomCharges`
- `extraAdultAmount`
- `extraChildAmount`
- `extraBedAmount`
- `discountAmount`
- `taxAmount`
- `grandTotalAmount`
- `advanceRequiredAmount`
- `balanceAmount`
- `promo`
- `cancellationPolicy`
- `noShowPolicy`
- `nightlyBreakdown`
- `message`

Calculation rules:

- `grossAmount = roomCharges + extraAdultAmount + extraChildAmount + extraBedAmount`
- `discountAmount` cannot exceed gross amount.
- Tax is calculated after discount allocation unless implementation documents a tax-profile-specific pre-discount rule.
- `grandTotalAmount = grossAmount - discountAmount + taxAmount`
- `advanceRequiredAmount` is calculated from hotel booking policy and capped to grand total.
- `balanceAmount = grandTotalAmount - advanceRequiredAmount`

## NightlyQuoteBreakdown

Per-night explanation for auditability and front-office review.

Fields:

- `date`
- `baseRate`
- `rooms`
- `roomCharge`
- `extraAdults`
- `extraAdultRate`
- `extraAdultAmount`
- `extraChildren`
- `extraChildRate`
- `extraChildAmount`
- `extraBeds`
- `extraBedRate`
- `extraBedAmount`
- `discountAmount`
- `taxProfileId`
- `taxAmount`
- `totalAmount`

## PromoEvaluation

Promo decision returned to the client.

Fields:

- `code`
- `applied`
- `discountType`
- `discountValue`
- `discountAmount`
- `message`

Validation:

- Active and not deleted.
- Effective for quote date.
- Usage limit not exhausted.
- Applicable to hotel, room type, and rate plan.
- Minimum booking amount is met.
- Maximum discount is applied.

## QuotePolicySummary

Shared response shape for cancellation and no-show policies.

Fields:

- `id`
- `name`
- `policyType`
- `summary`
- `refundAllowed`
- `freeCancellationBeforeHours`
- `chargeType`
- `chargeValue`

Resolution:

- Cancellation: `RatePlan.CancellationPolicyId` first, then `HotelBookingPolicySettings.DefaultCancellationPolicyId`.
- No-show: `RatePlan.NoShowPolicyId` first, then `HotelBookingPolicySettings.DefaultNoShowPolicyId`.

## Existing Data Sources

- `Hotels`: currency and active hotel validation.
- `RoomTypes`: capacity, occupancy, active status, hotel ownership.
- `RatePlans`: policy references, stay rules, active status, hotel ownership.
- `RoomRateCalendar`: date-wise base and extra charges, stop-sell, tax profile, min/max stay.
- `TaxProfiles`: effective tax percentage and applicability.
- `PromoCodes`: discount rules and applicability.
- `HotelBookingPolicySettings`: advance payment and default policy references.
- `CancellationPolicies`: cancellation and no-show summaries.
