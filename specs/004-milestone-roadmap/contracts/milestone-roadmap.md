# Contract: Milestone Roadmap

This contract defines the expected shape of the milestone roadmap as a planning artifact. It is not a
runtime API contract, but future API features derived from this roadmap must update OpenAPI
contracts according to the constitution.

## Roadmap Shape

```json
{
  "version": "1.0",
  "milestones": [
    {
      "number": 0,
      "name": "Architecture and Governance",
      "featureSlices": ["001-platform-foundation"],
      "outcome": "The platform foundation, governance, architecture, API standards, and delivery baseline are ready.",
      "gate": {
        "scopeComplete": true,
        "dependencyOrderValid": true,
        "stakeholderOutcomeDefined": true,
        "constitutionChecksPassed": true
      }
    }
  ],
  "approvedFeatureSliceCount": 14
}
```

## Required Milestone Membership

| Milestone | Required Feature Slices |
|-----------|-------------------------|
| 0 | `001-platform-foundation` |
| 1 | `002-identity-access`, `003-property-room-management`, `011-angular-admin-portal` |
| 2 | `004-rate-pricing-inventory`, `005-availability-search`, `006-booking-lifecycle`, `012-angular-customer-booking` |
| 3 | `007-payment-invoice-refund`, `008-checkin-checkout-housekeeping`, `009-notifications` |
| 4 | `010-reporting-audit`, `013-mobile-api-readiness`, `014-production-hardening` |

## Contract Rules

- The roadmap MUST contain exactly five milestones.
- The roadmap MUST contain exactly 14 approved feature slices.
- Each approved feature slice MUST appear exactly once.
- Milestone numbers MUST be sequential from 0 to 4.
- Milestone 4 MUST include `014-production-hardening`.
- No production launch is allowed until Milestone 4 production readiness is validated.

## Validation Checklist

- Count milestones: expected `5`.
- Count unique feature slices: expected `14`.
- Check duplicate feature slices: expected `0`.
- Check missing feature slices from `001` through `014`: expected `0`.
- Confirm milestone outcome text is present for every milestone.
- Confirm each milestone gate can be evaluated.
