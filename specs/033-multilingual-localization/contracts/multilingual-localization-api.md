# API Contracts: Multilingual Localization

Base route: `/api/v1`

Supported cultures:
- `en-IN`
- `mr-IN`

Default and fallback culture: `en-IN`

Request header:

```http
Accept-Language: mr-IN
```

Response header:

```http
Content-Language: mr-IN
```

Language resolution priority:
1. Persisted user/customer preference
2. Explicit language selection from UI request/cookie
3. Language cookie/local storage bridged by Angular
4. `Accept-Language`
5. Hotel default language
6. System default `en-IN`

Common response envelope for localized messages:

```json
{
  "success": true,
  "messageCode": "BOOKING_CREATED",
  "message": "Booking created successfully.",
  "data": {}
}
```

Common error item:

```json
{
  "code": "ROOM_NOT_AVAILABLE",
  "field": "roomTypeId",
  "message": "Selected room type is not available."
}
```

Rules:
- Clients should rely on `messageCode`/`code` for logic and tests.
- `message` is display text in the resolved response language.
- Unsupported languages fall back to `en-IN`.

## Supported Languages

### GET `/localization/languages`

Auth: anonymous allowed for active public languages; admin may see inactive languages through a future admin flag.

Response:

```json
[
  {
    "languageCode": "en-IN",
    "languageName": "English India",
    "nativeName": "English",
    "isDefault": true,
    "isActive": true,
    "displayOrder": 1
  },
  {
    "languageCode": "mr-IN",
    "languageName": "Marathi India",
    "nativeName": "मराठी",
    "isDefault": false,
    "isActive": true,
    "displayOrder": 2
  }
]
```

## Language Preference

### PUT `/users/me/language`

Auth: staff/manager/admin user.

Request:

```json
{
  "languageCode": "mr-IN"
}
```

Response:

```json
{
  "languageCode": "mr-IN",
  "contentLanguage": "mr-IN",
  "messageCode": "USER_LANGUAGE_UPDATED",
  "message": "Language preference updated."
}
```

### PUT `/customer/me/language`

Auth: customer self-service policy.

Request:

```json
{
  "languageCode": "mr-IN"
}
```

Rules:
- The authenticated customer scope is derived from the token.
- Invalid or inactive language codes return `400`.

## Menu Translations

### GET `/localization/menus?languageCode=mr-IN`

Auth: staff/manager/admin according to menu visibility rules.

Response item:

```json
{
  "menuId": "11111111-1111-1111-1111-111111111111",
  "menuKey": "bookings",
  "defaultName": "Bookings",
  "translatedName": "बुकिंग",
  "languageCode": "mr-IN",
  "translationFallbackUsed": false
}
```

### PUT `/localization/menus`

Auth: admin/manager with localization permission.

Request:

```json
{
  "languageCode": "mr-IN",
  "items": [
    {
      "menuId": "11111111-1111-1111-1111-111111111111",
      "menuName": "बुकिंग"
    }
  ]
}
```

## Entity-Specific Translation Endpoints

The following endpoints share the same shape:

```text
GET /room-types/{id}/translations
PUT /room-types/{id}/translations

GET /amenities/{id}/translations
PUT /amenities/{id}/translations

GET /meal-plans/{id}/translations
PUT /meal-plans/{id}/translations

GET /rate-plans/{id}/translations
PUT /rate-plans/{id}/translations

GET /cancellation-policies/{id}/translations
PUT /cancellation-policies/{id}/translations

GET /charge-types/{id}/translations
PUT /charge-types/{id}/translations

GET /hotels/{hotelId}/content-translations
PUT /hotels/{hotelId}/content-translations
```

Auth:
- Read: staff/manager/admin for admin routes; public APIs use localized projections instead.
- Write: admin/manager with module permission and hotel scope where applicable.

Room type response item:

```json
{
  "roomTypeId": "22222222-2222-2222-2222-222222222222",
  "languageCode": "mr-IN",
  "roomTypeName": "डिलक्स रूम",
  "description": "आरामदायक आणि प्रशस्त खोली.",
  "seoTitle": "डिलक्स रूम",
  "seoDescription": "आरामदायक मुक्कामासाठी डिलक्स रूम."
}
```

Rate plan request item:

```json
{
  "languageCode": "mr-IN",
  "ratePlanName": "नाश्त्यासह दर",
  "description": "दरामध्ये नाश्ता समाविष्ट आहे.",
  "termsText": "हॉटेल धोरणानुसार रद्दीकरण लागू."
}
```

Hotel content request item:

```json
{
  "languageCode": "mr-IN",
  "displayName": "अतिथी ग्रँड पुणे",
  "shortDescription": "शहराच्या मध्यभागी आरामदायक हॉटेल.",
  "longDescription": "हॉटेलचे संपूर्ण सार्वजनिक वर्णन.",
  "termsAndConditions": "अटी व शर्ती...",
  "privacyPolicyText": "गोपनीयता धोरण...",
  "houseRulesText": "घर नियम...",
  "seoTitle": "अतिथी ग्रँड पुणे",
  "seoDescription": "पुण्यातील आरामदायक मुक्काम."
}
```

Rules:
- PUT is upsert by entity and `languageCode`.
- Duplicate entity/language rows return `409` if caused by race.
- Writes invalidate relevant cache keys.
- Writes emit audit events where public/business data changes.

## Generic Entity Translations

### GET `/localization/entity-translations`

Query:
- `entityType`
- `entityId`
- `fieldName`
- `languageCode`

Response item:

```json
{
  "entityType": "PaymentMethods",
  "entityId": "1",
  "fieldName": "PaymentMethodName",
  "languageCode": "mr-IN",
  "translatedValue": "रोख"
}
```

### PUT `/localization/entity-translations`

Request:

```json
{
  "translations": [
    {
      "entityType": "PaymentMethods",
      "entityId": "1",
      "fieldName": "PaymentMethodName",
      "languageCode": "mr-IN",
      "translatedValue": "रोख"
    }
  ]
}
```

Allowed entity types for MVP:
- `CustomerTypes`
- `GuestTypes`
- `DocumentTypes`
- `PaymentMethods`
- `BookingSources`
- `BedTypes`
- `RoomViewTypes`
- `Buildings`
- `Floors`
- `MaintenanceIssueTypes`
- `HousekeepingTaskTypes`

## Localized Public API Behavior

Existing public/customer endpoints must respect `Accept-Language`.

Example:

```http
GET /api/v1/public/hotels/{hotelId}/rooms
Accept-Language: mr-IN
```

Response item:

```json
{
  "roomTypeId": "22222222-2222-2222-2222-222222222222",
  "roomTypeCode": "DLX",
  "roomTypeName": "डिलक्स रूम",
  "description": "आरामदायक आणि प्रशस्त खोली.",
  "languageCode": "mr-IN",
  "translationFallbackUsed": false,
  "amenities": [
    {
      "amenityId": 1,
      "amenityName": "वाय-फाय",
      "translationFallbackUsed": false
    }
  ]
}
```

Fallback response example:

```json
{
  "roomTypeId": "22222222-2222-2222-2222-222222222222",
  "roomTypeCode": "DLX",
  "roomTypeName": "Deluxe Room",
  "description": "Comfortable spacious room.",
  "languageCode": "en-IN",
  "translationFallbackUsed": true
}
```

Rules:
- `roomTypeCode`, rate codes, booking numbers, room numbers, invoice numbers, and transaction references are never translated.
- Public SEO fields come from `HotelContentTranslations` and `RoomTypeTranslations`.

## Missing Translation Logs

### GET `/localization/missing-translations`

Auth: admin/manager with localization permission.

Query:
- `languageCode`
- `resourceType`
- `moduleName`
- `fromUtc`
- `toUtc`
- `page`
- `pageSize`

Response item:

```json
{
  "id": "33333333-3333-3333-3333-333333333333",
  "languageCode": "mr-IN",
  "resourceType": "Database",
  "resourceKey": "RoomType:22222222-2222-2222-2222-222222222222:RoomTypeName",
  "moduleName": "PublicBooking",
  "requestedOnUtc": "2026-05-18T12:30:00Z"
}
```

## Notifications

Template uniqueness:

```text
HotelId + TemplateCode + Channel + LanguageCode
```

Selection order:
1. Recipient preferred language template
2. Hotel default language template
3. `en-IN` template

Required OpenAPI behavior:
- Notification template admin APIs expose `LanguageCode`.
- Notification logs show the language/template used.
- Send/preview APIs can accept a preview `languageCode`.

## Documents and Reports

Rules:
- Invoice/receipt/voucher generation accepts or resolves `languageCode`.
- Generated invoice/receipt records store `LanguageCode`.
- Report export language is the selected UI/request language.
- Business snapshots, totals, tax values, booking status values, and payment status values are not translated in storage.
- Display labels and status labels are localized at render/export time.
