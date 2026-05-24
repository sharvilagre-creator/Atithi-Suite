# Quickstart: Multilingual Localization

## Backend Setup

1. Add/apply the additive localization SQL migration:

```powershell
sqlcmd -S <server> -d <database> -i src/AtithiSuite.Infrastructure/Persistence/Sql/Localization/localization-tables.sql
```

Expected seed data:

```text
en-IN | English India | English | default
mr-IN | Marathi India | मराठी | active
```

2. Add backend resource files:

```text
src/AtithiSuite.API/Resources/
  SharedResource.en-IN.resx
  SharedResource.mr-IN.resx
  ValidationMessages.en-IN.resx
  ValidationMessages.mr-IN.resx
  BookingMessages.en-IN.resx
  BookingMessages.mr-IN.resx
  PaymentMessages.en-IN.resx
  PaymentMessages.mr-IN.resx
  ReportMessages.en-IN.resx
  ReportMessages.mr-IN.resx
```

3. Wire ASP.NET Core localization:

```text
AddLocalization(ResourcesPath = "Resources")
Configure RequestLocalizationOptions for en-IN and mr-IN
UseRequestLocalization before controllers
Return Content-Language in API responses
```

4. Build and run focused tests:

```powershell
dotnet build atithi-suite.slnx
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter Localization
```

## Frontend Setup

1. Add runtime translation files:

```text
frontend/src/assets/i18n/en-IN.json
frontend/src/assets/i18n/mr-IN.json
```

2. Add Angular localization services:

```text
frontend/src/app/core/services/language.service.ts
frontend/src/app/core/services/translation.service.ts
frontend/src/app/core/http/language.interceptor.ts
frontend/src/app/shared/pipes/translate.pipe.ts
frontend/src/app/shared/components/language-selector/
```

3. Verify API requests include:

```http
Accept-Language: mr-IN
```

4. Build and run focused specs:

```powershell
cd frontend
npm run build -- --configuration development
npm run test -- --watch=false --include "src/app/core/services/*language*.spec.ts" --include "src/app/shared/**/*translate*.spec.ts"
```

## API Smoke Tests

1. List supported languages:

```http
GET /api/v1/localization/languages
```

2. Save staff language:

```http
PUT /api/v1/users/me/language
Authorization: Bearer <staff-token>
Content-Type: application/json

{
  "languageCode": "mr-IN"
}
```

3. Save customer language:

```http
PUT /api/v1/customer/me/language
Authorization: Bearer <customer-token>
Content-Type: application/json

{
  "languageCode": "mr-IN"
}
```

4. Request localized public room data:

```http
GET /api/v1/public/hotels/<hotel-id>/rooms
Accept-Language: mr-IN
```

Verify:
- `Content-Language` is `mr-IN` when Marathi is available.
- Room type, amenities, meal plan, rate plan, and policy fields are Marathi where translated.
- Missing Marathi values fall back to English.
- Stable codes/statuses remain unchanged.

5. Trigger a localized validation error:

```http
POST /api/v1/public/availability/search
Accept-Language: mr-IN
Content-Type: application/json

{
  "checkInDate": "2026-06-05",
  "checkoutDate": "2026-06-01",
  "adults": 0,
  "children": 0,
  "rooms": 0
}
```

Verify:
- Error response includes stable `code`.
- Error response includes Marathi `message` when present.

## Data Smoke Tests

1. Add a Marathi room type translation.
2. Add a Marathi amenity translation.
3. Add a Marathi meal plan translation.
4. Add a Marathi rate plan translation.
5. Add a Marathi cancellation policy translation.
6. Add a Marathi notification template for `BOOKING_CONFIRMED`.
7. Generate a booking confirmation notification for a Marathi customer.
8. Generate an invoice/receipt with `LanguageCode = mr-IN`.

Expected:
- Public and customer APIs return localized display fields.
- Notification selection uses Marathi template.
- Invoice/receipt labels render in Marathi and store generation language.
- Transaction status/code columns are unchanged.

## OpenAPI Checks

Swagger must document:
- `Accept-Language` and `Content-Language`
- `/api/v1/localization/languages`
- `/api/v1/users/me/language`
- `/api/v1/customer/me/language`
- menu translation endpoints
- master-data translation endpoints
- generic entity translation endpoints
- missing translation log endpoint
- localized public/customer response examples

## Monitoring

Track:
- Missing translation logs by language/module/resource type.
- Fallback rate for Marathi public/customer API responses.
- Translation cache hit/miss and invalidation count.
- Notification template lookup fallback rate.
- Localized document rendering failures.
- Unsupported language requests.

## Rollback

1. Disable Marathi in `Languages.IsActive` or configuration.
2. Keep `en-IN` resources and base table values active.
3. Leave translation tables in place because they are additive.
4. Disable language selector visibility in Angular if needed.
5. Keep API fallback to `en-IN` so existing English behavior continues.

## Validation Checklist

- Implementation smoke completed on 2026-05-18:
  - SQL script executed against `AtithiSuite_V1` with 2 languages, 13 localization tables, and 11 `sp_Localization_%` stored procedures verified.
  - `dotnet build atithi-suite.slnx --no-restore` passed.
  - `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter Localization` passed: 15 tests.
  - `npm run build -- --configuration development` passed from `frontend/`.
- `en-IN` and `mr-IN` are seeded.
- Language selection persists for staff and customers.
- Angular sends `Accept-Language`.
- API sets request culture and `Content-Language`.
- `.resx` messages localize success, error, and validation text.
- Room types, amenities, meal plans, rate plans, policies, charge types, menus, and hotel content use DB translations.
- Public/customer APIs expose fallback metadata where required.
- Reports/documents localize labels without mutating business snapshots.
- Notifications select template by language and fallback correctly.
- Status/code fields remain internal/stable.
- Missing translations are logged and do not break UI/API flows.
