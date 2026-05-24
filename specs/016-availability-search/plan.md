# Implementation Plan: Availability Search

**Branch**: `016-availability-search` | **Date**: 2026-05-10 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `specs/016-availability-search/spec.md`

## Summary

Implement the Front Office Availability Search foundation for the booking engine. The module exposes `POST /api/v1/availability/search`, checks date-wise room type/rate plan availability, excludes checkout date, rejects stop-sell or missing calendar rows, enforces hotel stay rules, calculates backend-owned pricing/tax/promo totals, returns cancellation policy details, and hands selected options to the booking flow while booking creation revalidates availability.

## Technical Context

**Language/Version**: C# on .NET 10 for backend; Angular 21/TypeScript for frontend  
**Primary Dependencies**: ASP.NET Core Web API, EF Core/Dapper repository patterns, Angular standalone components/services  
**Storage**: Existing tables/entities: Hotels, HotelOperationalSettings, HotelBookingPolicySettings, RoomTypes, RatePlans, RoomRateCalendar, RoomInventory, TaxProfiles, PromoCodes, CancellationPolicies  
**Testing**: xUnit via `dotnet test`; Angular tests via `npm test -- --watch=false`  
**Target Platform**: Web API consumed by Angular now and mobile later  
**Project Type**: Modular monolith web application  
**Performance Goals**: Typical availability searches return under 500 ms p95 for seeded 1-14 night stays  
**Constraints**: Checkout date excluded; availability checked date-wise; Angular displays backend-calculated values only; search is read-only  
**Scale/Scope**: One backend search endpoint, Angular search screen, selection handoff to booking draft, booking revalidation hook

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS - uses ASP.NET Core Web API on .NET 10/C# and Angular.
- Architecture: PASS - DTOs/Application service/Core repository interface/Infrastructure repository/API controller preserve boundaries.
- API-first: PASS - endpoint contract documented with request/response/error shapes and authorization.
- System shape: PASS - remains modular monolith.
- Business rules: PASS - availability, pricing, tax, discount, and policy resolution live in backend.
- Booking integrity: PASS - search is read-only; booking creation revalidates before inventory mutation.
- Identity/security: PASS - endpoint uses role authorization and hotel-scope tests.
- Auditability: PASS - structured non-PII search logging planned.
- Quality: PASS - backend integration/unit/OpenAPI/authorization tests and Angular service/component tests planned.
- Operations: PASS - query indexes, monitoring, and rollback documented.

## Project Structure

### Documentation (this feature)

```text
specs/016-availability-search/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── availability-search.md
└── tasks.md
```

### Source Code (repository root)

```text
src/
├── AtithiSuite.API/Controllers/AvailabilityController.cs
├── AtithiSuite.Application/DTOs/Availability/AvailabilitySearchDtos.cs
├── AtithiSuite.Application/Services/AvailabilitySearchService.cs
├── AtithiSuite.Core/Interfaces/IAvailabilitySearchRepository.cs
└── AtithiSuite.Infrastructure/Repositories/AvailabilitySearchRepository.cs

tests/
└── AtithiSuite.API.Tests/Availability/

frontend/
└── src/app/
    ├── core/models/availability-search.model.ts
    ├── core/services/availability-search.service.ts
    └── features/availability-search/
```

**Structure Decision**: Use the existing clean-architecture backend and Angular feature/service model. Availability Search remains read-only; booking remains the inventory mutation boundary.

## Complexity Tracking

No constitution violations.

## Phase 0: Research

Completed in [research.md](./research.md).

## Phase 1: Design & Contracts

Completed:

- [data-model.md](./data-model.md)
- [contracts/availability-search.md](./contracts/availability-search.md)
- [quickstart.md](./quickstart.md)

## Post-Design Constitution Check

- Backend-owned business rules: PASS.
- API-first contract and OpenAPI coverage: PASS.
- Date-wise inventory and booking revalidation: PASS.
- Angular display-only pricing behavior: PASS.
