# Research: Company-Standard New Reservation / Booking Module

## Decision: Preserve `dbo.sp_CreateBooking` and expand it to the company-standard booking schema

**Rationale**: The existing feature already routes reservation creation through Dapper and `dbo.sp_CreateBooking`. The company-standard design adds a broader transactional write set: `Customers`, `Guests`, `GuestDocuments`, `Bookings`, `BookingRoomLines`, `BookingDailyRates`, `BookingGuests`, `BookingPayments`, `BookingStatusHistories`, `RoomInventories`, and `HotelNumberSequences`. Keeping the procedure name avoids breaking the Dapper entry point while allowing the SQL contract to become the booking module's atomic boundary.

**Alternatives considered**:

- Create `sp_CreateBookingV2`: rejected because the request explicitly keeps the existing stored procedure name.
- Keep the current narrow procedure: rejected because it cannot satisfy the required customer/guest split, daily rate snapshots, payments, status history, booking number sequence, or inventory mutation rules.

## Decision: Use physical `dbo.RoomInventories` for new reservation inventory writes

**Rationale**: The supplied standard names `RoomInventories` as the room inventory calendar table. It is an operational table used during booking confirmation/creation, not a child of `Bookings`. New booking writes should lock and update `RoomInventories` directly with `UPDLOCK, HOLDLOCK` or equivalent transaction protection. Compatibility views such as `RoomInventoryCalendar` may remain for older read/query modules, but they must not be the authoritative write target for the new booking flow.

**Alternatives considered**:

- Continue writing through `RoomInventoryCalendar`: rejected because the company standard names `RoomInventories` as the critical table and because SQL Server views can obscure locking/update expectations.
- Keep inventory outside the booking transaction: rejected because it allows partial booking records or double-booking under concurrency.

## Decision: Use `HotelNumberSequences` inside the same transaction as booking creation

**Rationale**: Booking numbers are per hotel and must remain unique. The sequence row for `(HotelId, SequenceType = 'Booking')` should be locked, incremented, and used to form a number such as `BK-2026-000026` before the booking header is inserted. This guarantees booking number generation rolls back with the booking if later steps fail.

**Alternatives considered**:

- Generate booking numbers in application memory: rejected because concurrent API instances could collide.
- Use a global SQL identity only: rejected because the business requirement is hotel-scoped formatted numbers.

## Decision: Model `Customers` and `Guests` as separate concepts

**Rationale**: `Customers` represent the booker, payer, corporate contact, or billing party. `Guests` represent actual staying people. The same individual can exist as both, but the booking model must not collapse these concepts because payment, billing, identity proof, stay history, and blacklist/VIP flags can differ.

**Alternatives considered**:

- Single `Guests` table for both bookers and stayers: rejected because it mixes billing/customer concerns with stay/person concerns.
- Customer-only bookings with guest names embedded on the booking: rejected because it prevents guest reuse, guest documents, and many-to-many booking guest mappings.

## Decision: Add `GuestDocuments` as the ID-proof table

**Rationale**: The supplied standard includes `GuestDocuments` for document type, document number, issuing country, expiry, file metadata, verification status, and verifier user. Keeping documents separate from `Guests` supports multiple documents per guest and avoids overwriting historical identity proof data.

**Alternatives considered**:

- Keep ID proof fields directly on `Guests`: rejected because it only supports one document and conflicts with verification/file metadata needs.
- Store document files only in external storage: rejected because the booking system still needs metadata, verification state, and document type references.

## Decision: Use TVPs for complex `sp_CreateBooking` inputs

**Rationale**: Room lines, daily rate snapshots, guests/mappings, guest documents, and payments are structured sets. SQL Server table-valued parameters are typed, efficient with Dapper, and easier to validate than JSON strings or CSV-like payloads. TVPs also keep the stored procedure deterministic and readable for transaction flow.

**Alternatives considered**:

- JSON input: acceptable as a fallback if SQL Server type changes are blocked, but it weakens compile-time shape validation.
- One stored procedure call per row: rejected because it spreads the transaction across many calls and complicates rollback.
- CSV/string encoded rows: rejected as brittle and hard to validate.

## Decision: Company-standard statuses replace legacy `Pending`/`Reserved` terminology

**Rationale**: The standard defines `BookingStatus` values `Draft`, `PendingPayment`, `Hold`, `Confirmed`, `Cancelled`, `CheckedIn`, `CheckedOut`, `NoShow`, `Failed`, and `Expired`; and `PaymentStatus` values `Unpaid`, `PartiallyPaid`, `Paid`, `RefundDue`, `Refunded`, and `Failed`. New reservation APIs should map UI language to these database statuses and keep history in `BookingStatusHistories`.

**Alternatives considered**:

- Preserve legacy `Status = Pending/Reserved`: rejected because it diverges from the company-standard check constraints and status lifecycle.
- Free-text status fields: rejected because lifecycle reporting, audits, and filters need constrained values.

## Decision: Treat booking type, booking source, and customer type as separate concepts

**Rationale**: The expanded reservation flow must distinguish what kind of transaction is being made, where it came from, and who is booking or paying. `Bookings.BookingType` stores values such as `Online`, `WalkIn`, `Phone`, `Corporate`, `TravelAgent`, `OTA`, and `StaffBooking`. `Bookings.BookingSourceId` links to source masters such as Website, Mobile App, Front Desk, Phone, Walk-in, OTA, Travel Agent, and Corporate. `Customers.CustomerTypeId` describes the payer/booker classification such as Individual, Corporate, Travel Agent, OTA, Walk-in, or Staff Booking. Keeping these separate supports accurate reporting, validation, billing, credit rules, and duplicate source-reference checks.

**Alternatives considered**:

- Infer booking source from booking type: rejected because `Phone` and `StaffBooking` can both originate at Front Desk, and OTA/corporate bookings can be manually entered by staff.
- Infer customer type from source: rejected because an OTA booking can still have an individual guest/customer while the source remains OTA.

## Decision: Use source-specific backend validation with UI field visibility as a usability layer

**Rationale**: The UI should show only relevant fields for Website, Mobile App, Front Desk, Phone, Walk-in, OTA, Travel Agent, and Corporate scenarios, but the backend remains authoritative. Corporate bookings require `CorporateCustomerId`; Travel Agent and OTA bookings require `TravelAgentId`; OTA requires `SourceReferenceNumber`; Website/Mobile App require contact details and payment rules according to billing policy.

**Alternatives considered**:

- Rely on Angular-only conditional validation: rejected because customer website/mobile/API clients can bypass Angular and because backend/mobile parity is constitutionally required.
- Create separate API endpoints per source: rejected for MVP because the same booking transaction and tables can support all sources with a clear source rule matrix.

## Decision: Normal reservations book room type and rate plan, not physical rooms

**Rationale**: Standard reservation flow sells inventory at the room type/rate plan level and assigns a physical room later during check-in or room assignment. This avoids premature room allocation and supports operational changes before arrival. Walk-in and Confirm & Check-in flows may require physical room assignment because the guest is immediately occupying a room.

**Alternatives considered**:

- Always assign physical rooms during booking: rejected because it reduces operational flexibility and conflicts with the specified normal flow.
- Never assign physical rooms in the reservation module: rejected because walk-in/immediate check-in requires a room number.

## Decision: Implement draft, hold, confirm, and confirm-and-check-in as explicit actions

**Rationale**: The review screen must support Save Draft, Hold Booking, Confirm Booking, and Confirm & Check-in. Draft stores incomplete work without inventory mutation. Hold temporarily reserves availability until expiry. Confirm generates the booking number and updates inventory. Confirm & Check-in confirms and then moves into check-in behavior with physical-room and ID requirements.

**Alternatives considered**:

- Single create endpoint that always confirms: rejected because phone/front-desk workflows need draft and hold states.
- Store draft only in browser state: rejected because staff may need to recover or resume incomplete bookings.
