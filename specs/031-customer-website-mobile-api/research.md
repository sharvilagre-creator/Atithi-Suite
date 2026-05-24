# Research: Customer Website / Mobile API Module

## Decision: Dedicated public and customer API controllers

**Rationale**: Existing admin controllers expose operational behaviors for staff, including broad booking detail, payment collection, cancellation/no-show operations, checkout, invoices, and reports. The customer website and future mobile app need a smaller surface with anonymous public reads and authenticated owner-only self-service. Dedicated controllers make auth, rate limits, DTO shape, and OpenAPI grouping explicit.

**Alternatives considered**: Reusing admin controllers with looser authorization was rejected because it risks leaking staff fields and bypassing ownership checks. Adding client-side filtering was rejected because the backend must enforce the security boundary.

## Decision: Application facade over existing booking modules

**Rationale**: Availability, quote, reservation, cancellation, payment, invoice, and notification logic already exists. A `CustomerBookingService` should orchestrate those services with customer-safe input/output mapping, quote revalidation, payment-option checks, and ownership enforcement. This avoids duplicating business rules while keeping the public contract stable.

**Alternatives considered**: Copying pricing and cancellation logic into new customer services was rejected because backend business rules would drift. Calling repositories directly for booking mutation was rejected because existing application services already encode validation and transaction behavior.

## Decision: Public DTOs and mobile-safe response shape

**Rationale**: The mobile app later should consume the same API as Angular. Public DTOs should use simple identifiers, ISO date/time values, normalized money fields, policy summaries, image URLs, and action capability flags such as `canCancel`, `canPayOnline`, `payAtHotelAllowed`, and `idProofRequired`. Responses must not expose admin-only records, row-level audit history, override flags, or staff fields.

**Alternatives considered**: Returning existing admin DTOs was rejected because they include operational fields and staff-specific semantics. Angular-only view models were rejected because they are not stable mobile contracts.

## Decision: Ownership scope through linked user/customer/guest identity

**Rationale**: Customer self-service must never trust `bookingId` alone. The backend should derive customer scope from the authenticated user id and linked customer/guest record, then include that scope in every repository query and service operation. Non-owned records should return `404` or `403` without leaking detail.

**Alternatives considered**: Looking up by booking id then checking ownership in memory was rejected because data may already be loaded or logged. Booking-reference plus email lookup without authentication was deferred because it needs separate anti-abuse controls and identity verification.

## Decision: Revalidate quote and payment option on booking creation

**Rationale**: Public clients can be stale or manipulated. Booking creation must recalculate quote, availability, taxes, discounts, advance requirements, pay-at-hotel eligibility, and inventory before mutating state. Client-submitted totals are not authoritative.

**Alternatives considered**: Trusting the selected availability option was rejected because inventory and pricing can change between search and booking. Storing long-lived client quote data was rejected for MVP; deterministic revalidation is simpler.

## Decision: Online payment contracts first, provider integration behind service boundary

**Rationale**: The module must support online payment and pay-at-hotel, but real payment credentials and gateway details belong behind backend configuration. Customer endpoints should initiate a server-calculated payment session and confirm provider references without accepting card data or client-calculated amounts.

**Alternatives considered**: Adding card fields to the public API was rejected for PCI/security reasons. Reusing staff payment collection directly was rejected because customer online payment has different provider/session semantics.

## Decision: Authorized document endpoints for voucher, receipt, invoice, and ID proof

**Rationale**: Customers need downloads, but document access must be gated by booking ownership. Receipts and invoices can reuse existing payment/checkout data; vouchers can be generated from customer booking detail. ID proof upload writes file metadata and pending verification, while staff verification remains admin-side.

**Alternatives considered**: Returning direct public file URLs from booking detail was rejected because links can be shared and cached without owner checks. Storing ID proof as binary in the API database was rejected; file storage paths/URLs are enough.

## Decision: Replace mock public booking service incrementally

**Rationale**: The existing public site already has routes and components for search, detail, booking, confirmation, my bookings, booking detail, and profile. The least disruptive frontend change is to introduce `CustomerBookingApiService` with the same feature boundaries, then adapt components to API states.

**Alternatives considered**: Rebuilding the public site was rejected because the user asked to modify the existing website. Keeping dummy data was rejected because this module requires live public/customer APIs.
