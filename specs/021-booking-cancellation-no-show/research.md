# Research: Booking Cancellation + No-show

## Decision: Use Quote-Then-Confirm For Lifecycle Mutations

**Rationale**: Cancellation and no-show actions affect booking status, payment liability, and room inventory. A quote endpoint gives staff a non-mutating preview, while the confirm endpoint recalculates inside the transaction to prevent stale charge or payment results.

**Alternatives considered**: Single confirm-only action was rejected because staff would not see refund/balance impact before committing. Client-side charge calculation was rejected because cancellation/no-show rules are backend-owned.

## Decision: Add Snapshot Tables

**Rationale**: `BookingCancellations` and `BookingNoShows` preserve the policy, amounts, actor, reason/remarks, and inventory release result at the time of action. This is required because cancellation policies, payment rows, and even booking totals can change later.

**Alternatives considered**: Minimal fields only on `Bookings` was considered for MVP speed, but it does not give production-grade audit and financial traceability.

## Decision: Reuse Existing Policy Sources

**Rationale**: Existing booking quote logic already uses `RatePlans.CancellationPolicyId`, `RatePlans.NoShowPolicyId`, `HotelBookingPolicySettings.DefaultCancellationPolicyId`, and `HotelBookingPolicySettings.DefaultNoShowPolicyId`. The lifecycle module should use the same lookup order to avoid policy drift.

**Alternatives considered**: Separate no-show policy table was rejected because `CancellationPolicies` already includes no-show fields and rate plans already reference no-show policy ids.

## Decision: Release Stayed-Date Inventory Only

**Rationale**: Booking inventory is date-wise and checkout is not a stayed date. Cancellation and no-show release should decrement `RoomInventories.BookedRooms` for check-in through checkout minus one day, for each booked room line.

**Alternatives considered**: Releasing checkout date was rejected because checkout date was never occupied by the stay. Leaving first no-show night blocked was deferred as a future configurable hotel policy.

## Decision: Record Refund Due, Defer Refund Processing

**Rationale**: This module needs to identify refund due and balance to collect, but actual refund processing belongs to Payment Collection or a future refund approval/processing module.

**Alternatives considered**: Processing refunds immediately was rejected because it expands scope into payment gateway, receipts, approval, and accounting behavior.

## Decision: No-show Candidates Are Confirmed-Only For V1

**Rationale**: The company-standard rule is that a no-show is a confirmed booking whose guest did not arrive. Hold and pending-payment bookings can expire or fail through separate lifecycle rules.

**Alternatives considered**: Including Hold/PendingPayment was rejected for v1 because it can confuse operational no-show reports and should be handled by hold-expiry/payment-failure flows.

## Decision: Reuse Booking List For Cancelled/NoShow Lists

**Rationale**: The Booking List module already supports `BookingStatus = Cancelled` and `BookingStatus = NoShow` filters. Navigation presets keep the UI simple while avoiding duplicate list components.

**Alternatives considered**: Separate Cancelled Bookings and No-show Bookings pages were rejected because they would duplicate filters, grid behavior, summary cards, quick view, and detail navigation.
