# Data Model: Hotel Property Management

## Hotel

Represents one hotel or property.

Fields:

- `hotelId`: system identifier; not shown on Add Hotel.
- `ownerId`: assigned by backend from current user or admin-selected owner.
- `hotelCode`: required, unique, max 30, uppercase letters/numbers/hyphen/underscore.
- `hotelName`: required, max 200; user-facing hotel name.
- `legalName`: optional, max 250.
- `propertyTypeId`: required lookup.
- `starRating`: optional, 1 through 5.
- `establishedYear`: optional, 1800 through current year.
- `description`: optional long text.
- `defaultCurrencyCode`: required, exactly 3 characters.
- `timeZoneId`: required lookup resolved from time zone code.
- `defaultLanguageCode`: required, max 10.
- `status`: `Draft`, `Active`, `Inactive`, or `Suspended`.
- `isDefaultHotel`: optional flag, only one default per applicable owner/scope.
- `displayOrder`: optional numeric order.
- `remarks`: optional internal text.
- Audit, delete, and row-version fields are system-managed.

Relationships:

- Has many addresses, contacts, tax registrations, number sequences, media assets, integration settings, departments, staff assignments, room types, bookings, and hotel amenities.
- Has one operational settings row, booking policy row, billing settings row, and notification settings row.

Validation:

- UI must not show legacy duplicates `Name`, `IsActive`, or `CreatedAt`.
- Add Hotel must use operational settings for default check-in and checkout times.
- Activation requires the MVP required fields from the spec.

## HotelAddress

Represents a physical, billing, corporate, or mailing address.

Fields:

- `id`: system identifier.
- `hotelId`: required.
- `addressType`: required; `Physical`, `Billing`, `Corporate`, or `Mailing`.
- `addressLine1`: required, max 300.
- `addressLine2`: optional, max 300.
- `landmark`: optional, max 200.
- `city`: required, max 100.
- `state`: required, max 100.
- `country`: required, max 100; default India.
- `postalCode`: required, max 20; user-facing label "Postal Code / PIN Code".
- `latitude`: optional, -90 through 90.
- `longitude`: optional, -180 through 180.
- `mapUrl`: optional URL/text, max 1000.
- `isPrimary`: required boolean.
- `status`: required status.

Relationships:

- Belongs to Hotel.

Validation:

- Add Hotel captures one physical primary address.
- Edit Hotel supports repeatable address rows.
- `Pincode` is compatibility-only and should not appear in new contracts.

## HotelContact

Represents a typed contact method.

Fields:

- `id`: system identifier.
- `hotelId`: required.
- `contactType`: required; `PrimaryPhone`, `AlternatePhone`, `WhatsApp`, `PrimaryEmail`, `ReservationEmail`, `SupportEmail`, `Website`, or `ManagerMobile`.
- `contactValue`: required, max 300.
- `contactPersonName`: optional, max 150.
- `department`: optional, max 100.
- `isPrimary`: boolean.
- `isVerified`: boolean.
- `displayOrder`: numeric.
- `status`: required status.

Relationships:

- Belongs to Hotel.

Validation:

- Add Hotel simplified fields map to contact rows.
- Primary Phone is required and max 30.
- Primary Email is required, valid email, max 254.
- Website must be a valid URL when entered.

## HotelOperationalSettings

Represents operational defaults for bookings and room state.

Fields:

- `defaultCheckInTime`: required, default 14:00.
- `defaultCheckoutTime`: required, default 11:00.
- `earlyCheckInAllowed`, `lateCheckoutAllowed`: booleans.
- `minimumBookingNights`: required, at least 1.
- `maximumBookingNights`: optional, at least minimum when entered.
- `advanceBookingDays`: optional, at least 0.
- `sameDayBookingAllowed`: required, default true.
- `autoRoomAssignment`: required boolean.
- `overbookingAllowed`: required, default false.
- `housekeepingRequiredBeforeCheckIn`: required, default true.
- `defaultRoomStatusOnCheckout`: required, default `Dirty`.
- `status`: required, default `Active`.
- `rowVersion`: concurrency token.

Relationships:

- One-to-one with Hotel.

Validation:

- UI shows Default Check-in Time and Default Checkout Time from this entity only.

## HotelBookingPolicySettings

Represents guest eligibility and policy defaults.

Fields:

- `idProofRequired`: required boolean, default true.
- `idProofRequiredAt`: `Booking`, `CheckIn`, or `Both`; required only when ID proof is required.
- `minimumGuestAge`: required, default 18.
- `childrenAllowed`: required boolean.
- `childAgeLimit`: optional/conditional.
- `petsAllowed`, `smokingAllowed`, `unmarriedCouplesAllowed`, `localIdAllowed`: booleans.
- `defaultCancellationPolicyId`, `defaultNoShowPolicyId`: optional lookups.
- `termsAndConditions`, `privacyPolicyText`: optional long text.
- `status`: required.

Relationships:

- One-to-one with Hotel.

Validation:

- Disable `childAgeLimit` when children are not allowed.
- Disable `idProofRequiredAt` when ID proof is not required.

## HotelBillingSettings

Represents payment, tax, and receipt defaults.

Fields:

- `defaultPaymentMethodId`: optional lookup.
- `taxApplicable`: required boolean.
- `defaultTaxProfileId`: required only when tax is applicable.
- `advancePaymentRequired`: required boolean.
- `defaultAdvancePercentage`: required only when advance payment is required; 0 through 100.
- `allowPayAtHotel`, `allowOnlinePayment`, `allowPartialPayment`: required booleans.
- `invoiceFooterText`, `receiptFooterText`: optional, max 1000.
- `status`: required.

Relationships:

- One-to-one with Hotel.

Validation:

- Hide or disable tax profile when tax is not applicable.
- Hide or disable advance percentage when advance payment is not required.

## HotelTaxRegistration

Represents a hotel tax or business registration.

Fields:

- `taxRegistrationType`: required for a row; `GST`, `VAT`, `SalesTax`, `TourismTax`, `ServiceTax`, `PAN`, `FSSAI`, or `TradeLicense`.
- `taxRegistrationNumber`: required for a saved registration row but not required for MVP hotel activation.
- `businessIdType`, `businessIdNumber`: optional.
- `legalBillingName`: optional.
- `placeOfSupply`: optional.
- `stateCode`: optional.
- `effectiveFrom`, `effectiveTo`: optional dates.
- `isDefault`: required boolean.
- `status`: required.

Relationships:

- Many registrations belong to one Hotel.

Validation:

- `effectiveTo` must be greater than or equal to `effectiveFrom`.

## HotelNumberSequence

Represents hotel-specific numbering for business documents.

Fields:

- `sequenceType`: required; `Booking`, `Invoice`, `Receipt`, `Refund`, `CreditNote`, `Guest`, or `Payment`.
- `prefix`, `suffix`: optional.
- `startingNumber`: required, at least 1.
- `currentNumber`: required, at least 0.
- `numberLength`: required, 3 through 10.
- `resetFrequency`: `Never`, `Yearly`, `Monthly`, or `Daily`.
- `lastResetDate`: optional.
- `formatPreview`: readonly preview.
- `status`: required.
- `rowVersion`: concurrency token.

Relationships:

- Many sequences belong to one Hotel.

Validation:

- One unique sequence type per hotel.
- Booking and Invoice sequences are required in MVP.
- Defaults: Booking `BK`, Invoice `INV`, Receipt `RCT`, Refund `RF`, length 6, reset yearly.

## HotelAmenity

Represents an amenity selected for a hotel.

Fields:

- `amenityId`: required lookup.
- `isAvailable`: required, default true.
- `isFree`: required, default true.
- `chargeAmount`: required when not free; zero/disabled when free.
- `description`: optional, max 500.
- `displayOrder`: numeric.
- `status`: required.

Relationships:

- Belongs to Hotel and Amenity.

Validation:

- Amenities are grouped by category in UI.
- Incompatible or inactive amenities are not selectable.

## HotelMediaAsset

Represents hotel logo, invoice logo, favicon, header image, gallery image, or property photo.

Fields:

- `assetType`: required; `HotelLogo`, `InvoiceLogo`, `Favicon`, `HeaderImage`, `GalleryImage`, `ExteriorPhoto`, `ReceptionPhoto`, `RestaurantPhoto`, or `PoolPhoto`.
- `fileName`, `fileUrl`, `fileStoragePath`, `contentType`, `fileSizeInBytes`: media metadata/reference fields.
- `altText`: optional, max 250.
- `displayOrder`: numeric.
- `isPrimary`: boolean.
- `status`: required.
- `isDeleted`: soft-delete flag.

Relationships:

- Many media assets belong to one Hotel.

Validation:

- Allowed extensions: jpg, jpeg, png, webp.
- Logo max 2 MB; gallery image max 5 MB each.
- Gallery limit: 20 images.
- Binary content is not stored in hotel setup rows.

## HotelNotificationSettings

Represents guest notification defaults.

Fields:

- Booking confirmation email/SMS/WhatsApp flags.
- Check-in reminder, checkout reminder, and cancellation notification flags.
- `senderEmailName`, `replyToEmail`, `smsSenderId`, `whatsAppBusinessNumber`.
- `status`: required.

Relationships:

- One-to-one with Hotel.

Validation:

- Reply-to email must be valid when entered.
- MVP treats this as advanced/post-create setup.

## HotelIntegrationSettings

Represents external provider configuration.

Fields:

- `integrationType`: required; payment, maps, channel manager, OTA, email, SMS, or WhatsApp provider.
- `providerName`: required.
- `externalHotelCode`, `apiBaseUrl`, `apiKeyReference`, `secretReference`, `webhookUrl`: optional references/configuration.
- `environment`: `Sandbox` or production-like environment value.
- `isEnabled`: boolean.
- `status`: required.

Relationships:

- Many integration rows belong to one Hotel.

Validation:

- Raw secrets are never returned or shown; only references or masked indicators are allowed.

## HotelDepartment

Represents a hotel-specific department.

Fields:

- `departmentCode`: required, unique per hotel, max 30.
- `departmentName`: required, max 100.
- `description`: optional, max 500.
- `status`: required.
- `isDeleted`: soft-delete flag.

Relationships:

- Belongs to Hotel.
- Referenced by staff assignments.

Validation:

- Default departments should be seedable after hotel creation.

## HotelStaffAssignment

Represents staff access to a hotel.

Fields:

- `userId`: required.
- `employeeId`: optional, max 50.
- `departmentId`: optional.
- `designation`: optional, max 100.
- `canAccessHotel`: required boolean.
- `isPrimaryHotel`: required boolean.
- `status`: required.

Relationships:

- Belongs to Hotel and User.
- Optionally references HotelDepartment.

Validation:

- Not required during Add Hotel.
- User and department must be active/selectable.

## State Transitions

Hotel status:

```text
Draft -> Active
Active -> Inactive
Inactive -> Active
Active -> Suspended
Suspended -> Active
Draft -> Deleted
Inactive -> Deleted
```

Rules:

- Activation requires MVP activation fields.
- Soft delete marks records inactive/deleted rather than hard deleting operational history.
- Default-hotel action must ensure one default per applicable owner/scope.
- Number sequence and operational settings updates use concurrency tokens where available.
