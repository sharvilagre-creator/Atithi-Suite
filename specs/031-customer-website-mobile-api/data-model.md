# Data Model: Customer Website / Mobile API Module

## PublicHotel

Customer-safe hotel summary and detail projection.

| Field | Type | Notes |
|-------|------|-------|
| hotelId | guid | Public identifier |
| hotelName | string | Display name |
| slug | string | Optional SEO/mobile friendly identifier |
| starRating | int nullable | Public rating/category |
| propertyType | string nullable | Hotel/resort/etc. |
| city, state, country | string | Public location |
| addressSummary | string nullable | Customer-safe address |
| primaryPhone, primaryEmail | string nullable | Public contact only |
| description | string nullable | Public description |
| checkInTime, checkOutTime | string nullable | Public policy |
| currencyCode | string | ISO code, default INR |
| amenities | list | Public hotel amenities |
| imageUrls | list | Public media URLs |
| policies | list | Public policy summaries |
| lowestPricePerNight | decimal nullable | Optional search projection |
| payAtHotelAvailable | bool | Any active rate allows pay-at-hotel |
| isAvailable | bool | Search availability hint |

Validation/rules:
- Return only active, non-deleted hotels intended for public display.
- Never return owner/staff ids, internal notes, reporting data, audit fields, or inactive configuration.

## PublicRoomType

Customer-safe room category projection.

| Field | Type | Notes |
|-------|------|-------|
| roomTypeId | guid | Public room type id |
| hotelId | guid | Parent hotel |
| roomTypeName | string | Display name |
| description | string nullable | Public description |
| maxAdults, maxChildren, maxOccupancy | int | Capacity |
| baseOccupancy | int | Included occupancy |
| sizeSqFt | decimal nullable | Public room size |
| bedTypeName | string nullable | Public bed summary |
| amenities | list | Customer-facing amenities |
| imageUrls | list | Public media |
| policies | list | Room/rate policy snippets |
| availableRooms | int nullable | Search context only |
| ratePlans | list | Public active rate summaries |

Validation/rules:
- Physical room number, door lock, key card, housekeeping, maintenance, occupancy status, and assignment data are admin-only.

## CustomerAvailabilityOption

Availability and price option returned by public search/quote APIs.

| Field | Type | Notes |
|-------|------|-------|
| optionId | string | Deterministic selection id from availability service |
| hotelId | guid | Hotel |
| roomTypeId | guid | Room type |
| ratePlanId | guid | Rate plan |
| checkInDate, checkoutDate | date | Stay dates |
| nights | int | Calculated nights |
| adults, children, rooms | int | Occupancy |
| availableRooms | int | Lowest date-wise availability |
| currencyCode | string | Currency |
| roomCharges | decimal | Server calculated |
| discountAmount | decimal | Promo discount |
| taxAmount | decimal | Tax |
| grandTotalAmount | decimal | Final total |
| advanceRequiredAmount | decimal | Required online advance |
| payAtHotelAllowed | bool | From hotel/rate plan policy |
| onlinePaymentRequired | bool | From rate plan/hotel policy |
| cancellationPolicy | object nullable | Public policy summary |
| promo | object nullable | Public promo evaluation |
| quoteToken | string | Optional opaque token for stale quote detection |

Validation/rules:
- The client may submit `optionId`/`quoteToken`, but booking creation must re-run quote and availability checks.
- Client-submitted price totals are ignored or rejected.

## CustomerBookingDraft

Customer-safe booking creation request.

| Field | Type | Notes |
|-------|------|-------|
| hotelId | guid | Required |
| roomTypeId | guid | Required |
| ratePlanId | guid | Required |
| availabilityOptionId | string nullable | Optional search selection |
| quoteToken | string nullable | Optional opaque quote token |
| checkInDate, checkoutDate | date | Required |
| adults, children, infants, rooms, extraBeds | int | Required/defaulted |
| promoCode | string nullable | Optional |
| paymentOption | string | `PayNow` or `PayAtHotel` for public flow |
| guest | CustomerGuestInput | Booker/primary guest |
| additionalGuests | list | Optional guests |
| specialRequests | string nullable | Customer visible request |
| idProof | CustomerIdProofInput nullable | Optional metadata |

Validation/rules:
- Allowed payment options for customer API are `PayNow` and `PayAtHotel`.
- Admin fields are prohibited: assigned room id, booking status override, room number, override policy/price, staff remarks, internal source fields, audit fields, VIP/blacklist flags.
- Booking type is forced to `Online`; booking source is a configured public website/mobile source.

## CustomerGuestInput

Customer-facing guest data.

| Field | Type | Notes |
|-------|------|-------|
| firstName, lastName | string | Required first name |
| email | string nullable | Required for online confirmation if hotel policy requires |
| mobileNumber | string | Required |
| country, state, city, postalCode | string nullable | Optional |
| idProofType, idProofNumber | string nullable | Optional; returned masked only |

Validation/rules:
- Document numbers are masked in responses.
- Staff verification fields are never accepted from customer clients.

## CustomerBooking

Self-service booking detail.

| Field | Type | Notes |
|-------|------|-------|
| bookingId | guid | Booking id |
| bookingNumber | string | Public reference |
| hotelId, hotelName | mixed | Hotel summary |
| roomTypeId, roomTypeName | mixed | Room category summary |
| checkInDate, checkoutDate | date | Stay |
| nights, rooms, guests | int | Stay summary |
| bookingStatus, paymentStatus | string | Customer-safe status |
| currencyCode | string | Currency |
| roomCharges, discountAmount, taxAmount, grandTotalAmount | decimal | Totals |
| paidAmount, balanceAmount, refundDueAmount | decimal | Payment summary |
| guestName, guestEmail, guestMobile | string | Masked where needed |
| cancellation | CustomerCancellationEligibility | Action state |
| paymentActions | CustomerPaymentActions | Action state |
| documents | list | Authorized document metadata |
| notifications | list nullable | Customer-safe delivery hints |

Validation/rules:
- Returned only when booking owner scope matches authenticated user/customer/guest identity.
- Excludes staff notes, audit records, full room assignment data, cost/revenue reports, and policy override controls.

## CustomerCancellationEligibility

Policy result visible to customer.

| Field | Type | Notes |
|-------|------|-------|
| canCancel | bool | Current policy/action state |
| message | string | Public explanation |
| cancellationCharge | decimal | Quote result |
| refundDueAmount | decimal | Quote result |
| balanceToCollect | decimal | Quote result |
| policyName, policySummary | string | Public policy |
| rowVersion | string nullable | Conflict token for cancel action |

Rules:
- Staff override and no-show actions are not exposed through customer API.

## CustomerPayment

Payment session, confirmation, and receipt data.

| Field | Type | Notes |
|-------|------|-------|
| paymentSessionId | string | Provider/session token reference |
| bookingId | guid | Booking |
| amountDue | decimal | Server calculated |
| currencyCode | string | Currency |
| providerName | string nullable | Public provider label |
| status | string | Pending/Success/Failed/Cancelled |
| expiresOnUtc | datetime nullable | Session expiry |
| receiptId | guid nullable | Receipt/payment id after success |
| receiptNumber | string nullable | Public receipt |

Rules:
- Card/bank credentials are never accepted by Atithi API.
- Confirmation accepts provider references only and rechecks booking ownership and due amount.

## CustomerDocument

Voucher, invoice, receipt, and ID proof metadata.

| Field | Type | Notes |
|-------|------|-------|
| documentId | guid/string | Document identifier |
| bookingId | guid | Booking owner scope |
| documentType | string | Voucher/Receipt/Invoice/IdProof |
| displayName | string | Public label |
| status | string | Available/PendingVerification/Rejected |
| contentType | string nullable | MIME type |
| fileSizeInBytes | long nullable | Upload metadata |
| uploadedOnUtc | datetime nullable | For ID proof |
| downloadUrl | string nullable | Optional short-lived URL |

Rules:
- Download endpoints authorize by booking owner before returning file/content/URL.
- ID proof files validate extension, content type, size, and storage path; malware scan hook can be added before marking available.

## CustomerProfile

Customer-owned profile.

| Field | Type | Notes |
|-------|------|-------|
| userId | guid | Auth user |
| customerId | guid nullable | Linked customer record |
| firstName, lastName | string | Editable |
| email, mobileNumber | string | Editable with verification strategy |
| preferredCurrency | string nullable | Display preference |
| address | object nullable | Optional billing/address data |

Rules:
- Role, linked customer id, VIP/blacklist, verification status, permissions, and audit fields are not customer-editable.

## State Transitions

Booking:
- `QuoteSelected` -> `PendingPayment` when online payment is required and reservation hold is created.
- `QuoteSelected` -> `Confirmed` when pay-at-hotel is allowed or required advance is satisfied.
- `Confirmed` -> `Cancelled` when customer cancellation succeeds.
- `PendingPayment` -> `Confirmed` when provider confirmation succeeds before expiry.
- `PendingPayment` -> `Cancelled` when payment fails or expires and inventory is released.

Document:
- `Uploaded` -> `PendingVerification` for customer ID proof upload.
- `PendingVerification` -> `Verified` or `Rejected` by staff workflow only.
- Voucher/receipt/invoice documents are `Available` when generated from booking/payment/invoice data.
