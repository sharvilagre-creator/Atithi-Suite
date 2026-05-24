# Research: Multilingual Localization

## Decision: Use Hybrid Localization

**Rationale**: Static UI labels and backend system messages change with deployments and belong in resource files. Hotel descriptions, room type names, amenities, policies, rate plans, charge types, and other business-visible content are operational data and need database translation tables. This split keeps frontend/API resources lightweight while giving hotel staff a path to manage public and master-data translations.

**Alternatives considered**: Storing all strings in one generic database table was rejected because it weakens foreign keys, slows important public queries, and makes admin editing unclear. Keeping all translations in Angular JSON was rejected because APIs, reports, notifications, documents, and mobile clients also need localized content.

## Decision: Use `en-IN` and `mr-IN`

**Rationale**: `en-IN` fits the Indian hotel context for currency, date, address, and phone formatting while allowing English UI text. `mr-IN` covers Marathi with the correct regional culture. `en-IN` is the safest default and fallback.

**Alternatives considered**: `en-US` was rejected because it produces less appropriate regional defaults. Neutral `en`/`mr` codes were rejected for persisted preferences because regional formatting matters.

## Decision: Resolve Language by Explicit Preference First

**Rationale**: Persisted staff/customer preference should win because it reflects the user's chosen operating language. UI selection and cookies/local storage make guest flows responsive. `Accept-Language` supports mobile/API clients. Hotel/system defaults cover anonymous and incomplete requests.

**Alternatives considered**: Header-only localization was rejected because browsers may send unwanted language order and staff often need a deliberate operational language.

## Decision: Use Entity-Specific Tables for High-Value Data

**Rationale**: Room types, amenities, meal plans, rate plans, cancellation policies, charge types, menus, and hotel public content are high-volume or business-critical data. Entity-specific tables allow clear foreign keys, unique indexes, validation, admin screens, and optimized joins with `COALESCE` fallback.

**Alternatives considered**: A universal translation table for all masters was rejected for these entities because it makes validation and performance worse. Duplicating full master rows per language was rejected because it risks divergent business settings.

## Decision: Use Generic `EntityTranslations` for Low-Priority Lookups

**Rationale**: Small lookup masters such as customer types, guest types, document types, payment methods, booking sources, bed types, room view types, buildings, floors, maintenance issue types, and housekeeping task types do not justify separate tables at MVP scale.

**Alternatives considered**: Creating a table for every lookup was rejected because it adds schema/UI overhead without proportional value. Leaving them English-only was rejected because reports and operational screens need Marathi display labels.

## Decision: Keep Internal Codes and Statuses Stable

**Rationale**: Transactional business columns must remain consistent for logic, reporting, integrations, and audit. Display labels for `Confirmed`, `Cancelled`, `CheckedIn`, `Paid`, `Dirty`, and similar values are translated through resources or translation rows.

**Alternatives considered**: Storing Marathi statuses in transaction tables was rejected because it would break business rules, filters, integrations, and future languages.

## Decision: Runtime JSON Translation for Angular Admin

**Rationale**: The admin portal needs language switching without rebuilding or redeploying. A local `TranslationService`, `LanguageService`, interceptor, pipe, and selector match the current Angular service/component structure.

**Alternatives considered**: Angular built-in localized builds were deferred for the admin portal because separate builds are less ergonomic for operations. Built-in i18n remains an option for future SEO-heavy customer routes.

## Decision: `.resx` and `IStringLocalizer` for API Messages

**Rationale**: ASP.NET Core request localization and `IStringLocalizer` provide standard culture-aware backend messages, validation text, and resource fallback. The API can return both `messageCode` and localized `message` for frontend display and automated testing.

**Alternatives considered**: Returning only message codes was rejected because mobile/public clients should be able to display server-authoritative validation messages. Hardcoded English messages were rejected because they would fragment localization.

## Decision: Localize Documents and Reports with Labels, Not Transaction Mutation

**Rationale**: Invoices, receipts, vouchers, folios, registration cards, and reports need localized labels and status display text, but the stored business data must remain the original audited snapshot. Generated invoice/receipt records store `LanguageCode` for reproducibility.

**Alternatives considered**: Regenerating historic documents in the current UI language was rejected because it can change the visible artifact after issuance. Translating stored transaction fields was rejected for audit and consistency reasons.

## Decision: Language-Aware Notification Templates

**Rationale**: Notification content is user-facing and channel-specific. Template selection by hotel, template code, channel, and language supports hotel customization and clean fallback.

**Alternatives considered**: Translating rendered notification text at send time was rejected because template variables, channel length, and compliance wording differ by language.

## Decision: Cache Translations with Language in the Key

**Rationale**: Menus, master data, notification templates, and public hotel content are read often. Cache keys such as `menu:{roleId}:{languageCode}` and `roomtypes:{hotelId}:{languageCode}` prevent cross-language leakage and keep public APIs fast.

**Alternatives considered**: No caching was rejected because localization joins will be used across high-traffic search and admin navigation. A language-agnostic cache was rejected because it can return the wrong language.
