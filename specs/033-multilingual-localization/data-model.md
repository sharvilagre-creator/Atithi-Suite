# Data Model: Multilingual Localization

## Language

Supported culture row.

| Field | Type | Notes |
|-------|------|-------|
| LanguageCode | nvarchar(10) | Primary key, e.g. `en-IN`, `mr-IN` |
| LanguageName | nvarchar(100) | English display name |
| NativeName | nvarchar(100) | Native display name, e.g. `मराठी` |
| IsDefault | bit | Exactly one active default expected |
| IsActive | bit | Selectable when true |
| DisplayOrder | int | UI ordering |
| CreatedOnUtc | datetime2 | UTC creation |

Seed rows:
- `en-IN`, English India, English, default active
- `mr-IN`, Marathi India, Marathi native name, active

## UserLanguagePreference

Staff/admin preferred language.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| UserId | uniqueidentifier | FK to users |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `UserId`.
- Language must be active.
- Updates should be audited for staff/admin users.

## CustomerLanguagePreference

Customer account preferred language.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| CustomerAccountId | uniqueidentifier | FK to customer account |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `CustomerAccountId`.
- Used for notifications, customer website, mobile APIs, invoices, receipts, and vouchers.

## MenuTranslation

Localized menu label.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| MenuId | uniqueidentifier | FK to menus |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| MenuName | nvarchar(150) | Localized label |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `(MenuId, LanguageCode)`.
- Cache key includes role/scope and language.

## RoomTypeTranslation

Localized room type public/business content.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| RoomTypeId | uniqueidentifier | FK to room type |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| RoomTypeName | nvarchar(150) | Localized room category name |
| Description | nvarchar(2000) nullable | Public description |
| SeoTitle | nvarchar(250) nullable | Public website metadata |
| SeoDescription | nvarchar(500) nullable | Public website metadata |
| CreatedBy, CreatedOnUtc | mixed | Audit fields |
| ModifiedBy, ModifiedOnUtc | mixed nullable | Audit fields |

Rules:
- Unique by `(RoomTypeId, LanguageCode)`.
- Public APIs use `COALESCE(translation, base)` fallback.

## AmenityTranslation

Localized amenity name/description.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| AmenityId | int | FK to amenity |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| AmenityName | nvarchar(150) | Localized name |
| Description | nvarchar(1000) nullable | Localized description |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `(AmenityId, LanguageCode)`.

## MealPlanTranslation

Localized meal plan.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| MealPlanId | int | FK to meal plan |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| MealPlanName | nvarchar(150) | Localized name |
| Description | nvarchar(1000) nullable | Localized description |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `(MealPlanId, LanguageCode)`.

## RatePlanTranslation

Localized rate plan used by public booking, quotes, invoices, and reports.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| RatePlanId | uniqueidentifier | FK to rate plan |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| RatePlanName | nvarchar(150) | Localized name |
| Description | nvarchar(2000) nullable | Localized description |
| TermsText | nvarchar(max) nullable | Public terms |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `(RatePlanId, LanguageCode)`.

## CancellationPolicyTranslation

Localized cancellation/no-show policy content.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| PolicyId | int | FK to cancellation/no-show policy |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| PolicyName | nvarchar(150) | Localized policy name |
| Description | nvarchar(2000) nullable | Localized summary |
| TermsText | nvarchar(max) nullable | Full localized policy |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `(PolicyId, LanguageCode)`.

## ChargeTypeTranslation

Localized extra charge type name.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| ChargeTypeId | int | FK to charge type |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| ChargeTypeName | nvarchar(150) | Localized name |
| Description | nvarchar(1000) nullable | Localized description |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `(ChargeTypeId, LanguageCode)`.

## HotelContentTranslation

Localized hotel public website/mobile content.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| HotelId | uniqueidentifier | FK to hotel |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| DisplayName | nvarchar(200) nullable | Optional localized public name |
| ShortDescription | nvarchar(1000) nullable | Public summary |
| LongDescription | nvarchar(max) nullable | Public detail |
| TermsAndConditions | nvarchar(max) nullable | Public terms |
| PrivacyPolicyText | nvarchar(max) nullable | Privacy copy |
| HouseRulesText | nvarchar(max) nullable | Guest house rules |
| SeoTitle | nvarchar(250) nullable | SEO title |
| SeoDescription | nvarchar(500) nullable | SEO description |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `(HotelId, LanguageCode)`.
- Public APIs return requested language fields with English fallback.

## EntityTranslation

Generic localized field for smaller lookup masters.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| EntityType | nvarchar(100) | Stable table/domain name |
| EntityId | nvarchar(100) | Entity key as string |
| FieldName | nvarchar(100) | Display field name |
| LanguageCode | nvarchar(10) | FK to `Languages` |
| TranslatedValue | nvarchar(max) | Localized value |
| CreatedOnUtc | datetime2 | UTC creation |
| ModifiedOnUtc | datetime2 nullable | Last update |

Rules:
- Unique by `(EntityType, EntityId, FieldName, LanguageCode)`.
- Used for payment methods, booking sources, customer/guest types, document types, bed types, view types, building/floor labels, housekeeping task types, and maintenance issue types.

## MissingTranslationLog

Operational record for fallback usage.

| Field | Type | Notes |
|-------|------|-------|
| Id | uniqueidentifier | Primary key |
| LanguageCode | nvarchar(10) | Requested language |
| ResourceType | nvarchar(50) | `Angular`, `Resx`, `Database`, `Report`, `Document`, `Notification` |
| ResourceKey | nvarchar(300) | Key/entity/field identifier |
| ModuleName | nvarchar(100) nullable | Module context |
| RequestedOnUtc | datetime2 | UTC request time |

Rules:
- Index by `(LanguageCode, ResourceType, ResourceKey)`.
- Logging should be deduplicated or rate-limited to avoid noisy writes.

## NotificationTemplate Localization

Existing notification templates become language-aware.

Key fields:
- `HotelId`
- `TemplateCode`
- `Channel`
- `LanguageCode`
- `SubjectTemplate`
- `BodyTemplate`
- status/audit fields

Rules:
- Active templates are unique by `(HotelId, TemplateCode, Channel, LanguageCode)`.
- Selection order: recipient language, hotel default language, `en-IN`.

## LocalizedDocument

Invoice, receipt, voucher, folio statement, registration card, and report outputs keep business snapshots and store/render localized labels.

Fields added where applicable:
- `LanguageCode nvarchar(10) nullable` FK to `Languages`
- Optional `LabelSetVersion` or template version for future reproducibility

Rules:
- Document language defaults to customer preference, then hotel default, then `en-IN`.
- Bilingual labels may be used for invoices when hotel/legal policy requires it.

## State and Fallback Rules

Language resolution:
- User/customer preference -> explicit UI selection -> cookie/local storage -> `Accept-Language` -> hotel default -> `en-IN`.

Translation fallback:
- Requested language row/resource -> `en-IN` row/resource -> base table value or stable code -> missing translation log.

Status display:
- Store `Confirmed`, `Cancelled`, `CheckedIn`, `CheckedOut`, `Paid`, `Unpaid`, `Dirty`, `Clean`, etc.
- Display via keys such as `status.booking.confirmed` and `status.payment.paid`.
