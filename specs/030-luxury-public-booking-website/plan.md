# Implementation Plan: Luxury Public Hotel Booking Website

**Branch**: `030-luxury-public-booking-website` | **Date**: 2026-05-16 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/030-luxury-public-booking-website/spec.md`

## Summary

Revise the customer-facing Angular public booking website into a premium single-hotel experience inspired by Sun-n-Sand Hotel. The slice uses standalone Angular components, Angular Router, reactive forms, typed static models/services, Unsplash image placeholders, responsive utility styling, loading skeletons, empty states, and an end-to-end dummy booking flow with no backend integration.

## Technical Context

**Language/Version**: TypeScript with Angular 21 standalone components
**Primary Dependencies**: Angular Router, Angular Reactive Forms, RxJS, Tailwind CSS utility classes through existing `src/styles.css`
**Storage**: In-memory/static dummy data in Angular services only
**Testing**: Angular production build; Angular service/component specs for route pages, forms, validation, and error/empty states where applicable
**Target Platform**: Browser-based public customer website for desktop, tablet, and mobile
**Project Type**: Angular frontend inside existing Atithi Suite modular monolith repository
**Performance Goals**: Lazy public routes compile cleanly; images use remote optimized query params; no backend requests for public demo
**Constraints**: No backend integration; no real payment processing; original copy/assets while matching luxury layout feel; avoid disturbing owner/admin modules
**Scale/Scope**: Home, booking search, accommodation listing, room details, checkout, confirmation, gallery, contact, shared public components, and dummy data service.

## Constitution Check

GATE: PASS with documented scope boundaries.

- Technology: PASS - Uses Angular for frontend.
- Architecture: PASS - Static public website logic is isolated in typed models, services, and feature components under `frontend/src/app/`.
- API-first: N/A for this slice - No backend API is introduced; future backend integration must add OpenAPI contracts before use.
- System shape: PASS - Remains inside existing monolith frontend.
- Business rules: PASS for demo - Pricing/discount logic is non-authoritative dummy UI logic; future real pricing must move to backend.
- Booking integrity: N/A for static demo - No inventory mutation or real booking confirmation occurs.
- Identity/security: PASS - No secrets, tokens, or real payment credentials are introduced.
- Auditability/operations: PASS for demo - Build/run validation is documented; no production backend operations are changed.
- Quality: PASS - Tasks require Angular build and targeted public UI/service tests.
- Client architecture: PASS - Uses Angular Router, standalone components, reactive forms, typed services, and validation.

## Project Structure

### Documentation

```text
specs/030-luxury-public-booking-website/
|-- plan.md
|-- spec.md
|-- data-model.md
|-- quickstart.md
|-- tasks.md
|-- contracts/
|   |-- public-booking-ui.md
```

### Source Code

```text
frontend/src/app/
|-- app.routes.ts
|-- core/models/customer-hotel.model.ts
|-- core/services/luxury-hotel.service.ts
|-- features/home/home.component.ts
|-- features/booking-search/booking-search-page.component.ts
|-- features/accommodation/accommodation-page.component.ts
|-- features/room-details/room-details.component.ts
|-- features/booking/booking.component.ts
|-- features/booking/booking-confirmation.component.ts
|-- features/gallery/gallery-page.component.ts
|-- features/contact/contact-page.component.ts
|-- shared/components/header/header.component.ts
|-- shared/components/footer/footer.component.ts
|-- shared/components/hero-banner/hero-banner.component.ts
|-- shared/components/location-selector/location-selector.component.ts
|-- shared/components/booking-search/booking-search.component.ts
|-- shared/components/welcome-section/welcome-section.component.ts
|-- shared/components/room-card/room-card.component.ts
|-- shared/components/dining-section/dining-section.component.ts
|-- shared/components/gallery-grid/gallery-grid.component.ts
|-- shared/components/testimonial-card/testimonial-card.component.ts
|-- shared/components/contact-form/contact-form.component.ts
|-- shared/components/booking-summary/booking-summary.component.ts
|-- shared/components/price-breakdown/price-breakdown.component.ts
|-- shared/layouts/public-layout/public-layout.component.ts
```

**Structure Decision**: Keep the new public hotel website in the existing public layout and route tree, while leaving admin/owner routes untouched. Add a separate static `LuxuryHotelService` so future backend integration can replace data access without rewriting visual components.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Static client-side booking totals | Required by no-backend demo scope | Real pricing/booking APIs are explicitly out of scope for this slice |
