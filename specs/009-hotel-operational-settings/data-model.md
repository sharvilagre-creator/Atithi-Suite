# Data Model: Hotel Operational Settings

## Hotel

Represents a property that can have one operational settings record.

### Relevant Fields

- `hotelId`: Unique hotel identifier.
- `hotelCode`: Short property code used in selectors.
- `hotelName`: Display name shown in the settings grid and form.
- `ownerId`: Used for owner/property scope checks.
- `status`: Used to limit selectors to active/manageable hotels where appropriate.
- `isDeleted`: Excludes removed hotels from selectors and CRUD scope.

### Relationships

- Has zero or one `HotelOperationalSettings`.

## HotelOperationalSettings

Represents hotel-specific defaults for check-in, checkout, booking limits, automation, overbooking, housekeeping, checkout room status, and lifecycle status.

### Fields

- `id`: Unique settings identifier.
- `hotelId`: Required hotel reference.
- `hotelName`: Response/display-only value joined from Hotel.
- `hotelCode`: Response/display-only value joined from Hotel.
- `defaultCheckInTime`: Required time. Default `14:00`.
- `defaultCheckoutTime`: Required time. Default `11:00`.
- `earlyCheckInAllowed`: Required boolean. Default `false`.
- `lateCheckoutAllowed`: Required boolean. Default `false`.
- `minimumBookingNights`: Required integer. Default `1`.
- `maximumBookingNights`: Optional integer.
- `advanceBookingDays`: Optional integer.
- `sameDayBookingAllowed`: Required boolean. Default `true`.
- `autoRoomAssignment`: Required boolean. Default `true`.
- `overbookingAllowed`: Required boolean. Default `false`.
- `housekeepingRequiredBeforeCheckIn`: Required boolean. Default `true`.
- `defaultRoomStatusOnCheckout`: Required string, maximum 30 characters. Default `Dirty`.
- `status`: Required lifecycle value, `Active` or `Inactive`. Default `Active`.
- `createdBy`: Actor who created the setting.
- `createdOnUtc`: Creation timestamp.
- `modifiedBy`: Actor who last modified the setting.
- `modifiedOnUtc`: Last modification timestamp.
- `rowVersion`: Concurrency token, used where API update/delete concurrency support is implemented.

### Validation Rules

- `hotelId` is required and must reference a manageable, non-deleted hotel.
- A hotel can have only one operational settings record.
- `defaultCheckInTime` and `defaultCheckoutTime` are required valid time values.
- `minimumBookingNights` must be at least `1`.
- `maximumBookingNights` may be blank; when provided it must be greater than or equal to `minimumBookingNights`.
- `advanceBookingDays` may be blank; when provided it must be `0` or greater.
- `defaultRoomStatusOnCheckout` is required and must be no more than 30 characters.
- `status` must be `Active` or `Inactive`.

### State Transitions

- Missing: A hotel has no settings record and may receive one through add.
- Active: Settings are visible and considered the current operational defaults for the hotel.
- Inactive: Settings are preserved but not treated as active in master-data filters or future operational rule selection.
- Deleted/Inactivated: Delete action should transition to `Inactive` unless implementation confirms hard delete is consistent with audit/history needs.

## RoomStatus

Represents the allowed vocabulary for the room state applied after checkout.

### Initial Values

- `Dirty`
- `Clean`
- `Inspection`
- `Maintenance`

### Validation Rules

- The first implementation may treat this as a bounded UI option list while the backend validates non-empty and maximum length.
- If a formal room-status lookup exists during implementation, the backend should validate against active lookup values.

## API Shapes

### HotelOperationalSettingsListQuery

- `page`: Page number, default `1`.
- `size`: Page size, default `20`, capped by the API.
- `search`: Optional hotel code/name search.
- `hotelId`: Optional hotel filter.
- `status`: Optional `Active` or `Inactive` filter.
- `sort`: Optional sort key, initially supporting hotel name, check-in time, checkout time, minimum nights, maximum nights, status.

### HotelOperationalSettingsRequest

Fields mirror `HotelOperationalSettings` editable fields except system/audit fields and display-only hotel values.

### HotelOperationalSettingsDto

Fields include editable settings plus `hotelName`, `hotelCode`, timestamps, and row version when concurrency is exposed.
