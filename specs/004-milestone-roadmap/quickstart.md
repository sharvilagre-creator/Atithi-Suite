# Quickstart: Validate the Milestone Roadmap

Use this quickstart to validate the milestone roadmap before creating detailed plans for individual
feature slices.

## 1. Confirm Active Feature

Check that Speckit points to this feature:

```powershell
Get-Content .specify\feature.json
```

Expected feature directory:

```json
{
  "feature_directory": "specs/004-milestone-roadmap"
}
```

## 2. Review Required Artifacts

Confirm these files exist:

```text
specs/004-milestone-roadmap/spec.md
specs/004-milestone-roadmap/plan.md
specs/004-milestone-roadmap/research.md
specs/004-milestone-roadmap/data-model.md
specs/004-milestone-roadmap/contracts/milestone-roadmap.md
specs/004-milestone-roadmap/quickstart.md
specs/004-milestone-roadmap/checklists/requirements.md
```

## 3. Validate Milestone Membership

Confirm the roadmap has:

- 5 milestones
- 14 unique feature slices
- No feature slice assigned to more than one milestone
- `001-platform-foundation` in Milestone 0
- `014-production-hardening` in Milestone 4

## 4. Validate Dependency Order

Review these dependency checks:

- Foundation before all other milestones
- Identity/access before admin portal release readiness
- Property/room management before inventory, search, and booking release readiness
- Rate/pricing/inventory before availability search
- Availability search before customer booking validation
- Production hardening before production launch

## 5. Validate Stakeholder Outcomes

Each milestone must have a business-readable outcome:

- Milestone 0: Architecture and governance baseline
- Milestone 1: Admin MVP
- Milestone 2: Booking Engine MVP
- Milestone 3: Hotel Operations
- Milestone 4: Management and Production readiness

## 6. Next Step

Create detailed feature specs for individual roadmap slices, starting with:

```text
001-platform-foundation
```

Each detailed feature must include its own spec, plan, OpenAPI impact, tests, operations impact, and
constitution checks.
