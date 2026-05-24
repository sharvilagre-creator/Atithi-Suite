# Implementation Plan: Booking Quote / Price Calculation

**Branch**: `017-booking-quote-price-calculation` | **Date**: 2026-05-10 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/017-booking-quote-price-calculation/spec.md`

## Summary

Build the backend-owned booking quote engine after Availability Search. The API exposes `POST /api/v1/bookings/quote`, calculates room charges, extra adult/child/bed charges, discount, promo, tax, grand total, advance required, balance, cancellation policy, and no-show policy. Angular displays returned values and does not authoritatively calculate final price.

## Technical Context

**Language/Version**: .NET 10/C# backend, Angular 21 frontend  
**Primary Dependencies**: ASP.NET Core Web API, EF Core read repositories for quote data, Angular HttpClient/forms  
**Storage**: SQL Server data through existing hotel, room type, rate plan, rate calendar, tax, promo, billing, and policy tables  
**Testing**: xUnit API tests and Angular build/tests  
**Target Platform**: Web app and API, mobile-ready v1 HTTP contract  
**Project Type**: Modular monolith web application  
**Performance Goals**: Quote typical 1-14 night stay under 500 ms p95 in seeded test data  
**Constraints**: Backend owns price calculation; checkout date excluded; stop-sell/missing rate rows rejected; no quote persistence table for v1  
**Scale/Scope**: One quote API, Angular quote screen, availability handoff, booking summary display integration

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular.
- Architecture: PASS. DTOs/API/Application/Infrastructure boundaries are preserved.
- API-first: PASS. Contract in `contracts/bookings-quote.md` documents request, response, auth, and errors.
- System shape: PASS. Modular monolith; no microservices introduced.
- Business rules: PASS. Quote calculation is backend-owned; Angular displays values only.
- Booking integrity: PASS. Quote is read-only and booking creation revalidates backend-side before inventory mutation.
- Identity/security: PASS. Endpoint requires authenticated Admin/Manager/Staff and future hotel-scope checks.
- Auditability: PASS. Structured quote logging avoids guest PII.
- Quality: PASS. Backend pricing/endpoint/auth tests and Angular build/tests are planned.
- Operations: PASS. No quote persistence migration; index notes and rollback route/API disablement documented.

## Project Structure

```text
specs/017-booking-quote-price-calculation/
├── plan.md
├── spec.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── bookings-quote.md
└── tasks.md

src/
├── AtithiSuite.API/Controllers/BookingQuoteController.cs
├── AtithiSuite.Application/DTOs/Booking/BookingQuoteDtos.cs
├── AtithiSuite.Application/Services/BookingQuoteService.cs
├── AtithiSuite.Core/Interfaces/IBookingQuoteRepository.cs
└── AtithiSuite.Infrastructure/Repositories/BookingQuoteRepository.cs

frontend/src/app/
├── core/models/booking-quote.model.ts
├── core/services/booking-quote.service.ts
└── features/booking-quote/booking-quote-page.component.ts
```

**Structure Decision**: Use existing Clean Architecture projects and a standalone Angular feature page. Keep quote calculation read-only and separate from booking inventory mutation.

## Phase 0: Research

Research completed in [research.md](./research.md).

Key decisions:

- Quote endpoint recalculates from backend rate, tax, promo, billing, and policy data.
- Checkout date is excluded from all nightly calculations.
- Discount cannot exceed gross charges and tax is calculated after discount allocation unless a tax-profile rule says otherwise.
- Angular may format/display amounts but must not authoritatively calculate totals.

## Phase 1: Design & Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/bookings-quote.md](./contracts/bookings-quote.md)
- [quickstart.md](./quickstart.md)

### Backend Design

- DTOs define quote request, response, nightly breakdown, promo summary, policy summary, and error shape.
- Repository loads hotel, room type, rate plan, rate calendar rows, tax profiles, promo, billing settings, booking policy settings, and cancellation/no-show policies.
- Service validates request, stayed nights, capacity, stop-sell/missing rates, promo, taxes, advance, and policy resolution.
- Controller exposes `POST /api/v1/bookings/quote` with role authorization and structured error handling.

### Angular Design

- Quote page loads hotel/room/rate lookups, prefills from Availability Search draft, submits to quote API, displays amount buckets, policies, nightly breakdown, and backend errors.
- Booking summary prefers backend quote values when available.

## Post-Design Constitution Check

- PASS. The design keeps pricing backend-owned, contracts documented, Angular display-only, no quote persistence for v1, and booking creation server-side revalidation.

## Complexity Tracking

No constitution violations requiring justification.
