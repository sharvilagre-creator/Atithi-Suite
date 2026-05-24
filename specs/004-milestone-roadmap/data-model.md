# Data Model: Hotel Booking System Milestone Roadmap

## Milestone

Represents a delivery grouping with a clear stakeholder outcome.

| Field | Type | Required | Rules |
|-------|------|----------|-------|
| number | integer | Yes | Must be unique; valid values are 0 through 4 |
| name | string | Yes | Human-readable milestone theme |
| outcome | string | Yes | Describes the stakeholder-verifiable result |
| featureSlices | FeatureSlice[] | Yes | Must contain at least one feature slice |
| gate | MilestoneGate | Yes | Defines readiness checks for the milestone |

### Validation Rules

- Milestone numbers must be sequential from 0 to 4.
- Each milestone must have a unique name.
- Each milestone must include only approved feature slices.
- Milestone 4 must include production hardening before production release can be considered.

## FeatureSlice

Represents one approved feature specification/branch item.

| Field | Type | Required | Rules |
|-------|------|----------|-------|
| id | string | Yes | Three-digit prefix plus slug, e.g. `006-booking-lifecycle` |
| title | string | Yes | Short business capability title |
| milestoneNumber | integer | Yes | Must reference one existing milestone |
| dependencyNotes | string[] | No | Notes about prerequisite capabilities |
| releaseCriticality | string | Yes | `must-have`, `should-have`, or `production-gate` |

### Validation Rules

- Every approved feature slice from `001` through `014` must appear exactly once.
- A feature slice cannot belong to more than one milestone.
- Feature slices with dependency requirements must not be release-ready before prerequisite
  milestones pass their gates.

## MilestoneGate

Represents the checks required before a milestone can be considered planned or release-ready.

| Field | Type | Required | Rules |
|-------|------|----------|-------|
| scopeComplete | boolean | Yes | True when all milestone feature specs are created or linked |
| dependencyOrderValid | boolean | Yes | True when dependencies point only to current or earlier milestones |
| stakeholderOutcomeDefined | boolean | Yes | True when milestone outcome is clear and testable |
| constitutionChecksPassed | boolean | Yes | True when v2 constitution checks pass |
| productionReady | boolean | Conditional | Required for Milestone 4 |

### Validation Rules

- Milestone 0 gate must pass before later milestones can be treated as release-ready.
- Milestone 1 gate must validate identity/access before admin portal release readiness.
- Milestone 2 gate must validate rate/pricing/inventory and search before booking lifecycle and
  customer booking UI release readiness.
- Milestone 4 gate must validate monitoring, health checks, performance, deployment hardening, and
  rollback planning before production launch.

## Roadmap

Represents the complete milestone plan.

| Field | Type | Required | Rules |
|-------|------|----------|-------|
| version | string | Yes | Roadmap planning version |
| milestones | Milestone[] | Yes | Must contain exactly five milestones |
| approvedFeatureSliceCount | integer | Yes | Must equal 14 |

### Relationships

- Roadmap has many Milestones.
- Milestone has many FeatureSlices.
- Milestone has one MilestoneGate.
- FeatureSlice belongs to one Milestone.

## State Transitions

```text
Draft -> Planned -> Ready For Detailed Specs -> Ready For Implementation -> Release Ready
```

- `Draft`: milestone grouping exists but has not been checked.
- `Planned`: feature membership and dependency order are validated.
- `Ready For Detailed Specs`: each feature slice can be specified independently.
- `Ready For Implementation`: individual feature specs, plans, contracts, and tasks exist.
- `Release Ready`: milestone gates pass and stakeholder outcome is validated.
