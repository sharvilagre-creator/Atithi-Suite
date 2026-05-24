# Feature Specification: Customer Website / Mobile API Module

**Feature Branch**: `031-customer-website-mobile-api`
**Created**: 2026-05-17
**Status**: Draft
**Input**: Customer Website / Mobile API module requirements for exposing the hotel booking system to the public website, future mobile app, and guest self-service flows while keeping admin APIs private.

## User Scenarios & Testing

### Scenario 1 - Public Hotel and Room Discovery (Priority: P1)

External customers can search hotels or rooms, check availability, and review customer-safe room details, amenities, photos, rate plans, and policies without seeing admin-only fields.

**Why this priority**: Search and discovery are the top of the guest conversion funnel and must be safe for anonymous public use.

**Independent Test**: Open the existing customer website at `/`, search a valid destination/date/guest combination, and verify results are returned through `/api/v1/public/*` endpoints with no admin-only fields such as room numbers, internal notes, staff assignments, cost data, or reports.

**Acceptance Criteria**

1. Given an anonymous customer searches for hotels, when criteria are valid, then only active public hotels and public metadata are returned.
2. Given an anonymous customer searches availability, when dates and occupancy are valid, then available room/rate options are returned using backend availability and pricing logic.
3. Given a room detail page opens, then customer-safe amenities, photos, capacity, rate plan rules, cancellation policy summary, and pay-at-hotel availability are visible.
4. Given invalid dates, unsupported capacity, inactive hotel, or unavailable inventory, then the API returns validation-safe errors or an empty result without exposing internal data.

### Scenario 2 - Customer Booking Creation (Priority: P1)

Customers can create a booking from a selected availability option, provide guest details, choose online payment or pay-at-hotel when allowed, and receive a booking confirmation response.

**Why this priority**: Public booking creation is the core module value and must reuse backend quote, reservation, inventory, notification, and payment rules.

**Independent Test**: Complete a booking from the public website using a public quote, verify the backend recalculates price/availability, creates a reservation using customer-safe DTOs, and returns a confirmation with booking reference and payment state.

**Acceptance Criteria**

1. Given a customer submits a booking request, when the selected quote is stale or unavailable, then the API rejects it and asks the website to refresh availability.
2. Given pay-at-hotel is not allowed for the selected rate plan, when the customer chooses pay-at-hotel, then the API rejects the request.
3. Given valid guest details and policy-compliant payment option, when booking is confirmed, then inventory is reserved transactionally and a customer-safe confirmation is returned.
4. Given notification templates are enabled, when booking is confirmed, then customer confirmation notification is queued after commit.

### Scenario 3 - Guest Self-Service Booking Lookup (Priority: P1)

Authenticated customers can view their own bookings, booking details, payment status, cancellation eligibility, receipts, vouchers, and invoices.

**Why this priority**: Self-service reduces staff work and is required for the mobile app later.

**Independent Test**: Log in as a customer and request a booking by id/reference; verify the API filters by customer identity and cannot return another guest's booking even with a valid booking id.

**Acceptance Criteria**

1. Given a customer is logged in, when they list bookings, then only bookings owned by their linked customer/guest identity are returned.
2. Given a customer requests a booking id that belongs to another customer, then the API returns not found or forbidden without leaking booking existence.
3. Given a customer opens booking details, then the response excludes admin-only data such as assigned room number before check-in policy allows, internal notes, staff actions, audit logs, reports, and override fields.
4. Given a booking has documents available, then voucher, receipt, and invoice download links or download endpoints are available only to the booking owner.

### Scenario 4 - Customer Cancellation and Payment (Priority: P1)

Customers can request a cancellation quote, cancel if policy allows, initiate/confirm online payment, choose pay-at-hotel when allowed, and view payment receipts.

**Why this priority**: Cancellation and payment are high-risk financial operations that must enforce backend-owned policy and ownership checks.

**Independent Test**: Log in as a customer, request cancellation quote for an owned booking, cancel an eligible booking, attempt to cancel a non-owned booking, and confirm policy/payment outcomes.

**Acceptance Criteria**

1. Given cancellation is allowed by policy, when the booking owner cancels, then the API applies the calculated charge/refund rules and releases inventory.
2. Given cancellation is no longer allowed, when the customer requests cancellation, then the API returns a policy message and no inventory mutation occurs.
3. Given online payment is initiated, then payment amount is server-calculated and client-submitted amount is not trusted.
4. Given a payment or cancellation completes, then customer notification events are queued after commit.

### Scenario 5 - ID Proof Upload and Customer Profile (Priority: P2)

Customers can upload required ID proof and maintain basic profile data for their own account without staff-only verification controls.

**Why this priority**: Many hotels need ID proof before arrival, but verification remains an operations task.

**Independent Test**: Upload an allowed ID proof file for an owned booking, verify file validation and masked document response, then confirm staff verification fields are not client-controlled.

**Acceptance Criteria**

1. Given a booking owner uploads ID proof, when the file type and size are valid, then the document is attached as pending verification.
2. Given an invalid file type, oversized file, or non-owned booking, then upload is rejected.
3. Given customer profile is updated, then only customer-owned profile fields can be changed.

## Edge Cases

- Customer APIs must never trust only `bookingId`; they must filter by the authenticated customer's linked identity.
- Public endpoints must not require authentication, but must be rate-limited and must return only active customer-safe data.
- Customer endpoints must require authentication with `Customer` role or equivalent customer policy.
- Mobile app later must use the same API contracts; avoid web-only response shapes.
- Availability, quote, booking, cancellation, payment, invoice, and notification rules remain backend-owned.
- Client-provided prices, totals, discount amounts, cancellation charges, refund amounts, payment status, room assignment, or policy override flags must be ignored or rejected.
- Stale quotes, sold-out inventory, stop-sell dates, inactive rate plans, unsupported occupancy, and invalid promo codes must return public-safe errors.
- Pay-at-hotel must be allowed only when the selected rate plan and hotel policy allow it.
- Guest messages, logs, receipts, and invoices must mask sensitive identity and payment data.
- Voucher, invoice, and receipt downloads must be authorized by booking ownership and should be cache-safe.
- ID proof uploads must validate file type, size, storage path, malware scan hook readiness, and document-number masking.

## Requirements

### Functional Requirements

- **FR-001**: System MUST expose public hotel search, hotel detail, room detail, availability search, and booking quote endpoints under a customer-safe public route group.
- **FR-002**: Public endpoints MUST expose only active public hotels, active room types, customer-facing amenities, images, rate plan names, public policies, availability, and calculated prices.
- **FR-003**: Customer booking creation MUST reuse backend quote/revalidation, reservation creation, payment option validation, inventory transaction, and notification event publishing.
- **FR-004**: Customer booking creation MUST accept customer-safe guest DTOs and MUST NOT accept admin fields such as assigned room id, room number, price override, policy override, staff remarks, booking status override, or audit fields.
- **FR-005**: Customer APIs MUST filter all booking lookup, detail, cancellation, payment, upload, receipt, voucher, and invoice operations by authenticated customer identity.
- **FR-006**: System MUST support customer booking lookup by booking id or booking reference only after ownership verification.
- **FR-007**: System MUST expose customer cancellation quote and cancel endpoints that enforce cancellation policy and inventory release rules without staff override.
- **FR-008**: System MUST expose payment initiation/confirmation contracts that use server-calculated amount and provider metadata only; no raw payment credentials are accepted or stored.
- **FR-009**: System MUST support pay-at-hotel only when hotel/rate plan policy allows it.
- **FR-010**: System MUST expose customer-safe payment receipt, booking voucher, and invoice detail/download endpoints.
- **FR-011**: System MUST expose an ID proof upload endpoint for owned bookings with file type, file size, document metadata, and masking validation.
- **FR-012**: System MUST expose customer profile read/update endpoints limited to customer-owned fields.
- **FR-013**: The existing Angular customer-facing website at `http://localhost:4200/` MUST consume the new public/customer API services instead of dummy booking data for search, detail, booking, self-service, cancellation, payment, and document flows in this module slice.
- **FR-014**: Angular public pages MUST keep responsive customer UX while handling loading, validation, empty, stale quote, payment pending, cancellation denied, upload failed, and authorization states.
- **FR-015**: Customer API contracts MUST be mobile-safe and documented with request/response schemas, authorization requirements, validation errors, and examples.
- **FR-016**: Public endpoints MUST use rate limiting for search, quote, booking creation, booking lookup, payment initiation, cancellation, and upload flows.

### Operational Requirements

- **OR-001**: Backend build and customer API tests must pass before release.
- **OR-002**: Angular build and focused public/customer website specs must pass before release.
- **OR-003**: OpenAPI must document public and customer route groups, auth, rate limits, and error responses.
- **OR-004**: Monitoring signals must cover public search volume, booking conversion failures, stale quote conflicts, payment initiation/confirmation failures, cancellation failures, upload failures, and unauthorized booking access attempts.
- **OR-005**: Rollback must allow disabling public booking creation/payment while keeping public hotel search and existing admin operations available.

### Key Entities

- **PublicHotel**: Customer-safe hotel summary/detail data, address area, amenities, media, policies, and public contact info.
- **PublicRoomType**: Customer-safe room category data, capacity, amenities, photos, rate plan summaries, and policy snippets.
- **CustomerAvailabilityOption**: Search result option with selected hotel, room type, rate plan, dates, occupancy, availability, price, tax, discount, cancellation summary, payment options, and quote token.
- **CustomerBookingDraft**: Customer booking input built from selected quote, guest details, payment option, and special request.
- **CustomerBooking**: Customer-owned booking detail, status, stay, guest summary, payment status, cancellation eligibility, documents, and totals.
- **CustomerPayment**: Payment initiation, confirmation, receipt, status, and provider reference metadata.
- **CustomerDocument**: Voucher, invoice, receipt, and ID proof metadata with authorized download behavior.
- **CustomerProfile**: Customer account profile fields linked to application user and guest/customer record.

## Success Criteria

- **SC-001**: A customer can search availability, view room detail, create a booking, and see a confirmation using backend APIs from the public website.
- **SC-002**: Customer booking lookup and cancellation endpoints cannot access bookings owned by another customer even when supplied a valid id or reference.
- **SC-003**: Booking creation and cancellation revalidate availability/policy/price on the backend and reject stale or invalid client state.
- **SC-004**: Customer voucher, receipt, and invoice downloads are available only to the booking owner.
- **SC-005**: Angular customer website pages remain usable on desktop, tablet, and mobile without page-level horizontal overflow.
- **SC-006**: API and Angular tests cover happy paths, validation failures, ownership enforcement, stale quote/conflict behavior, and download authorization.

## Assumptions

- Existing admin modules for availability search, booking quote, reservation, payment collection, cancellation, notifications, and invoice are the source of backend rules.
- Existing authentication already supports a `Customer` role or can be extended with a customer policy in this feature.
- Payment provider integration can be represented by initiation/confirmation contracts and simulated provider references until real gateway credentials are configured.
- Invoice/voucher/receipt document rendering can reuse the checkout/invoice module; this feature adds customer ownership checks and customer-safe DTOs.
- ID proof upload stores metadata and file references; staff verification remains admin-side.
