# Research: Booking List and Booking View/Edit

## Decision: Create a dedicated operational booking read/edit module

**Rationale**: The existing customer-facing `BookingService` and older `/api/bookings` model are too small for front-office operations. The new module needs hotel-scoped filters, date-type behavior, financial summaries, room/guest/payment/status read models, and permission-aware edits.

**Alternatives considered**: Extend the existing public/customer booking endpoints. Rejected because it would mix customer ownership semantics with admin/front-desk hotel-scope operations and would not satisfy the shared view redirect from new reservation and walk-in flows.

## Decision: Use `/api/v1/hotels/{hotelId}/bookings` for list search

**Rationale**: Hotel scope is mandatory for performance and authorization. Keeping `hotelId` in the route makes tenant/property scoping explicit while query parameters carry operational filters, pagination, and sorting.

**Alternatives considered**: Use `/api/v1/bookings?hotelId=`. Rejected because hotel scope is too central to hide among optional filters.

## Decision: Use one initial detail endpoint

**Rationale**: Opening a booking should not make ten API calls. `GET /api/v1/bookings/{bookingId}` can return header, room lines, daily rates, customer, guests, payments, notes, documents where available, and status history in a single contract. Later tab refresh APIs can be added if needed.

**Alternatives considered**: Separate endpoint per tab from day one. Rejected because it increases latency and UI coordination before there is evidence that the full response is too heavy.

## Decision: MVP allows only low-risk edits

**Rationale**: Customer, guest, source reference, notes, special request, and expected arrival time corrections are useful and do not directly mutate inventory or financial totals. Date, room type, room count, rate plan, and amount changes require availability checks, price recalculation, payment impact handling, and transaction/audit design.

**Alternatives considered**: Build all edit operations in one phase. Rejected because major modifications carry the highest risk of double booking, incorrect balances, and weak audit trails.

## Decision: Major modifications use quote then transactional apply

**Rationale**: High-risk changes must be previewed before mutation. The quote endpoint computes availability and old/new price impacts without saving. Apply-modification must load the booking with RowVersion, validate status, release/reserve inventory, replace daily rate snapshots, update totals/payment status, and write history in one transaction.

**Alternatives considered**: Directly save changed fields from the edit form. Rejected because it would bypass backend-owned availability, pricing, payment, and inventory rules.

## Decision: Summary totals come from the filtered dataset

**Rationale**: Reception needs the cards to explain the grid they are looking at. Summary cards that ignore filters would mislead users about today, week, month, unpaid, or source-specific views.

**Alternatives considered**: Use dashboard-level cached metrics. Rejected for MVP because the list summary must match the active filters exactly.

## Decision: Add/verify SQL indexes before implementation

**Rationale**: Booking List is a high-use operational screen with multiple date and status filters. Existing booking scripts already include several indexes, but this feature needs an explicit verification task for check-in, checkout, status, source, customer, guest, room line, payment, and search columns.

**Alternatives considered**: Start with no index review and optimize later. Rejected because unbounded operational searches are a predictable performance risk.

## Decision: Angular gets feature-specific typed models and service methods

**Rationale**: The frontend should consume API contracts and keep business rules in the backend. Typed list/detail/edit models make the operational page maintainable without coupling it to database-shaped rows.

**Alternatives considered**: Reuse the existing customer-facing `BookingSummary`/`BookingDetail` interfaces. Rejected because their status, amount, guest, payment, and room shapes are not rich enough for front-office workflows.
