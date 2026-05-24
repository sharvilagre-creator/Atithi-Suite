# Quickstart: Luxury Public Hotel Booking Website

## Run Locally

```powershell
cd frontend
npm install
npm run start
```

Open the Angular dev server URL, usually `http://127.0.0.1:4200/` or the next available port.

## Validate Build

```powershell
cd frontend
npm run build
```

Expected result: Angular build completes. Existing unrelated style-budget warnings may appear from older admin/operations chunks.

## Manual Demo Path

1. Open `/` and verify the luxury hero, centered Sai Dwarka Ashirwad branding, transparent header, Mumbai/Shirdi selector, Book Online CTA, and scroll indicator.
2. Click Book Online and search Mumbai dates with 2 guests and 1 room.
3. Open a room detail page from View Details.
4. Click Book Now to open checkout.
5. Fill guest details, select an add-on, use promo code `SUNSET10`, select a payment method, and confirm.
6. Verify confirmation displays booking ID/reference, hotel, room, dates, guest details, total, and Download Invoice.
7. Open `/gallery`, filter categories, and open/close a lightbox.
8. Open `/contact`, submit invalid data to see validation, then submit valid data to see success.

## Responsive Checks

Verify `/`, `/booking-search`, `/accommodation`, `/accommodation/deluxe-room`, `/gallery`, and `/contact` at:

- Desktop: 1440px wide
- Tablet: 768px wide
- Mobile: 390px wide

Confirm no page-level horizontal overflow, forms stack cleanly, and text does not overlap controls.

## Validation Notes

- 2026-05-16: Targeted public-site Angular specs passed: 19 spec files, 37 tests.
- 2026-05-16: `npm run build` passed. Existing unrelated style-budget warnings remain in older admin/operations chunks, including reports dashboard, housekeeping/maintenance, check-in, booking operations, new reservation, hotel dashboard, walk-in booking, and booking lifecycle components.
- 2026-05-16: Quickstart booking flow passed in a real browser: `/` -> `/booking-search` -> `/accommodation/deluxe-room` -> `/bookings/new` -> `/bookings/confirmation/:bookingId`.
- 2026-05-16: Responsive screenshot review completed at 1440px, 768px, and 390px for `/`, `/booking-search`, `/accommodation`, `/accommodation/deluxe-room`, `/gallery`, and `/contact`. No obvious text overlap or broken stacking was observed; the hero image overlay was adjusted so the resort visual remains visible.
