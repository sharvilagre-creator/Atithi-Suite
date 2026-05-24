# UI Contract: Luxury Public Hotel Booking Website

No backend API contract is introduced in this slice. The contract below defines public route behavior and component data expectations for the static Angular demo.

## Routes

| Route | Purpose | Required Behavior |
|-------|---------|-------------------|
| `/` | Home page | Full luxury hero, booking CTA, welcome, rooms, dining, events, gallery preview, testimonials, footer |
| `/booking-search` | Search availability | Reads optional query params and displays matching room cards or empty state |
| `/accommodation` | Rooms listing | Lists all static room categories with View Details and Book Now actions |
| `/accommodation/:roomId` | Room details | Displays selected room gallery, metadata, policies, calendar UI, price summary, and Book Now |
| `/bookings/new` | Checkout | Requires draft for full flow; otherwise shows choose-room empty state |
| `/bookings/confirmation/:bookingId` | Confirmation | Displays stored in-memory dummy booking or not-found state |
| `/gallery` | Gallery | Category filters and lightbox preview |
| `/contact` | Contact | Address/contact information, map placeholder, reactive enquiry form |

## Query Parameters

`/booking-search` and `/accommodation/:roomId` may accept:

```text
destination= Mumbai | Shirdi
checkIn=YYYY-MM-DD
checkOut=YYYY-MM-DD
guests=number
rooms=number
promoCode=string
```

## Component Contracts

- `HeroBannerComponent` requires a `Hotel` and emits selected location changes.
- `BookingSearchComponent` accepts partial `BookingSearchQuery` and emits valid complete search data.
- `RoomCardComponent` accepts a `RoomType` compatible room and emits `viewDetails` or `bookNow`.
- `GalleryGridComponent` accepts `GalleryImage[]`, optional filters, optional limit, and manages lightbox state.
- `ContactFormComponent` owns a reactive form and emits no backend request.
- `BookingSummaryComponent` and `PriceBreakdownComponent` accept a `BookingDraft` and display calculated static totals.

## Error and Empty States

- Search results empty state for no matching rooms.
- Checkout empty state for missing draft.
- Confirmation not-found state for unknown booking IDs.
- Gallery empty state for zero images.
- Reactive form validation states for booking and contact forms.
