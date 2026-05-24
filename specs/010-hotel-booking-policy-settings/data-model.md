# Data Model: Hotel Booking Policy Settings

## Entity: HotelBookingPolicySettings

Represents the booking-policy configuration for a single hotel.

### Fields

| Field | Type | Required | Validation / Notes |
|-------|------|----------|--------------------|
| Id | Guid | Yes | Primary identifier |
| HotelId | Guid | Yes | References Hotel; one settings row per hotel |
| IdProofRequired | Boolean | Yes | Displayed as Yes/No |
| IdProofRequiredAt | String | Yes | Allowed values: Booking, CheckIn, Both |
| MinimumGuestAge | Integer | Yes | Must be non-negative |
| ChildrenAllowed | Boolean | Yes | Controls whether ChildAgeLimit applies |
| ChildAgeLimit | Integer? | No | Must be non-negative when provided; cleared/ignored when ChildrenAllowed is false |
| PetsAllowed | Boolean | Yes | Displayed as Yes/No |
| SmokingAllowed | Boolean | Yes | Displayed as Yes/No |
| UnmarriedCouplesAllowed | Boolean | Yes | Displayed as Yes/No |
| LocalIdAllowed | Boolean | Yes | Displayed as Yes/No |
| DefaultCancellationPolicyId | Integer? | No | Must reference an active CancellationPolicy when provided |
| DefaultNoShowPolicyId | Integer? | No | Must reference an active CancellationPolicy when provided |
| TermsAndConditions | String? | No | Max 4000 characters |
| PrivacyPolicyText | String? | No | Max 4000 characters |
| Status | String | Yes | Active or Inactive |
| CreatedBy | Guid? | No | Actor metadata |
| CreatedOnUtc | DateTime | Yes | Creation timestamp |
| ModifiedBy | Guid? | No | Last actor metadata |
| ModifiedOnUtc | DateTime? | No | Last modification timestamp |

### Relationships

- `HotelBookingPolicySettings.HotelId` -> `Hotel.HotelId`
- `HotelBookingPolicySettings.DefaultCancellationPolicyId` -> `CancellationPolicy.Id`
- `HotelBookingPolicySettings.DefaultNoShowPolicyId` -> `CancellationPolicy.Id`

### State Transitions

| Action | From | To | Notes |
|--------|------|----|-------|
| Create | None | Active or Inactive | Usually Active |
| Update | Active/Inactive | Active/Inactive | Updates modified actor/time |
| Delete | Active | Inactive | Delete is implemented as inactivation |

## Entity: Hotel

Represents a property managed by the current user or platform admin.

### Feature-Relevant Fields

| Field | Type | Notes |
|-------|------|-------|
| HotelId | Guid | Selected in form and used for ownership/scope checks |
| HotelCode | String | Displayed beneath hotel name in grid |
| HotelName | String | Primary grid column and search target |
| OwnerId | Guid | Used for owner/manager scope checks |
| Status | String | Active hotels are selectable for new policy settings |
| IsDeleted | Boolean | Deleted hotels cannot be managed |

## Entity: CancellationPolicy

Represents reusable cancellation and no-show policy master data.

### Feature-Relevant Fields

| Field | Type | Notes |
|-------|------|-------|
| Id | Integer | Stored as default cancellation/no-show policy reference |
| PolicyCode | String | Lookup code |
| PolicyName | String | Displayed in list and dropdown |
| Status | String | Only active policies are valid for new saves |

## Validation Summary

- Hotel is required and must be in the user's allowed scope.
- ID Proof Required At must be Booking, CheckIn, or Both.
- Minimum Guest Age must be zero or greater.
- Child Age Limit must be zero or greater when provided.
- Child Age Limit is ignored/cleared when Children Allowed is false.
- Status must be Active or Inactive.
- Default Cancellation Policy and Default No-show Policy must reference active cancellation policies when provided.
- A hotel can have only one booking policy settings row.
