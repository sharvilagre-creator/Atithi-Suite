# Data Model: Source Channel Masters

## BookingSource

Represents a booking origin used to classify reservations and apply default commission handling.

| Field | Requirement |
| ----- | ----------- |
| `id` | System identity |
| `bookingSourceCode` | Required, trimmed, normalized for uniqueness, unique among active records |
| `bookingSourceName` | Required, trimmed |
| `sourceType` | Required; Direct, OTA, Agent, Corporate, Internal, Mobile, or Website |
| `commissionApplicable` | Required boolean |
| `defaultCommissionType` | Optional; None, Percentage, FixedAmount, PerBooking, or PerNight |
| `defaultCommissionValue` | Optional decimal; non-negative when provided; required when commission is applicable and selected type needs an amount |
| `externalSourceCode` | Optional external mapping code, trimmed |
| `displayOrder` | Optional integer, defaults to 0, non-negative |
| `status` | Required; Active or Inactive |
| `isDeleted` | Soft-delete marker; deleted records are excluded from active lists |
| `createdOnUtc` / `modifiedOnUtc` | Audit metadata where available |

### Validation Rules

- Required fields: `bookingSourceCode`, `bookingSourceName`, `sourceType`, `commissionApplicable`, `status`.
- Codes are compared after trimming and normalization so casing or whitespace differences cannot bypass uniqueness.
- `sourceType` must match the requested value set.
- `defaultCommissionValue` cannot be negative.
- Percentage commission values must be within the accepted percentage range.
- Commission type `None` or disabled commission applicability allows blank or zero commission value.
- Delete sets soft-delete state and inactive status rather than removing historical references.

### Seed Examples

| Code | Name | Source Type |
| ---- | ---- | ----------- |
| WEBSITE | Website | Website |
| MOBILE_APP | Mobile App | Mobile |
| FRONT_DESK | Front Desk | Direct |
| PHONE | Phone Booking | Direct |
| WALK_IN | Walk-in | Direct |
| OTA | OTA | OTA |
| TRAVEL_AGENT | Travel Agent | Agent |
| CORPORATE | Corporate | Corporate |

## TravelAgentOrOTA

Represents a property-scoped channel partner such as a travel agent, OTA, corporate agent, local agent, or channel manager.

| Field | Requirement |
| ----- | ----------- |
| `id` | System identity |
| `hotelId` | Required property scope |
| `agentCode` | Required, trimmed, normalized for uniqueness per property, unique among active records |
| `agentName` | Required, trimmed |
| `agentType` | Required; TravelAgent, OTA, CorporateAgent, LocalAgent, or ChannelManager |
| `contactPersonName` | Optional, trimmed |
| `contactEmail` | Optional valid email, trimmed |
| `contactPhone` | Optional, trimmed |
| `commissionType` | Optional; None, Percentage, FixedAmount, PerBooking, or PerNight |
| `commissionValue` | Optional decimal; non-negative when provided; required for commission types that need an amount |
| `paymentTermsDays` | Optional integer, zero or greater |
| `externalAgentCode` | Optional external mapping code, trimmed |
| `remarks` | Optional notes, trimmed |
| `status` | Required; Active, Inactive, and existing Blocked support where allowed |
| `isDeleted` | Soft-delete marker; deleted records are excluded from active lists |
| `rowVersion` | Concurrency token where available |
| `createdBy` / `createdOnUtc` / `modifiedBy` / `modifiedOnUtc` | Audit metadata where available |

### Validation Rules

- Required fields: `hotelId`, `agentCode`, `agentName`, `agentType`, `status`.
- Codes are unique per property among not-deleted records.
- `agentType` must match the requested value set.
- `contactEmail` must be valid when provided.
- `paymentTermsDays` must be zero or greater when provided.
- `commissionValue` cannot be negative.
- Percentage commission values must be within the accepted percentage range.
- Commission type `None` allows blank or zero commission value.
- Delete sets soft-delete state and inactive status rather than removing historical references.

## Value Sets

### SourceType

`Direct`, `OTA`, `Agent`, `Corporate`, `Internal`, `Mobile`, `Website`

### AgentType

`TravelAgent`, `OTA`, `CorporateAgent`, `LocalAgent`, `ChannelManager`

### CommissionType

`None`, `Percentage`, `FixedAmount`, `PerBooking`, `PerNight`

### Status

Booking sources require `Active` and `Inactive`. Travel agents require `Active` and `Inactive`; existing `Blocked` support can remain available if it does not conflict with the requested UI.

## Relationships

- `TravelAgentOrOTA` belongs to one property/hotel.
- `BookingSource` can be referenced by booking classification and reporting flows.
- `TravelAgentOrOTA` can be referenced by booking, commission, external mapping, reporting, and settlement flows.

## State Transitions

| Entity | From | To | Trigger |
| ------ | ---- | -- | ------- |
| BookingSource | Active | Inactive | User changes status |
| BookingSource | Active/Inactive | Deleted from active use | User deletes record |
| TravelAgentOrOTA | Active | Inactive | User changes status |
| TravelAgentOrOTA | Active/Inactive | Deleted from active use | User deletes record |
| TravelAgentOrOTA | Active/Inactive | Blocked | Existing blocked-status use where enabled |
