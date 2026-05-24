# Quickstart: Source Channel Masters

## 1. Confirm Active Feature

```powershell
Get-Content .specify/feature.json
git branch --show-current
```

Expected feature directory: `specs/014-source-channel-masters`  
Expected branch: `014-source-channel-masters`

## 2. Validate Current Schema Support

```powershell
rg -n "CREATE TABLE dbo\\.BookingSources|CREATE TABLE dbo\\.TravelAgents|CK_BookingSources_SourceType|CK_TravelAgents_AgentType" database
```

Planning expectation:

- `BookingSources` exists.
- `TravelAgents` exists.
- A support script is needed if source type values do not include `Mobile` and `Website`.
- A support script is needed if agent type values do not include `CorporateAgent`, `LocalAgent`, and `ChannelManager`.
- A support script is needed if `TravelAgents.Remarks` is absent.

## 3. Apply Database Support Script

When implemented, apply the idempotent support script in the target environment:

```powershell
sqlcmd -S "(localdb)\mssqllocaldb" -d AtithiSuite -i database/source_channels_master_support.sql
```

The script should be safe to rerun and should not destroy existing booking source or travel agent data.

## 4. Backend Verification

```powershell
dotnet build atithi-suite.slnx
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter SourceChannels
```

Acceptance checks:

- Booking source list, create, update, delete endpoints work.
- Travel agent list, create, update, delete endpoints work per property.
- Duplicate active booking source codes return a field-level conflict.
- Duplicate active agent codes return a field-level conflict within the same property.
- Requested source type, agent type, and commission type values are accepted.
- Invalid commission, payment terms, email, and status values are rejected.
- OpenAPI includes the new source/channel endpoints and schemas.

## 5. Angular Verification

```powershell
cd frontend
npm test -- --include "src/app/features/source-channels/**/*.spec.ts"
npm test -- --include "src/app/core/services/source-channel.service.spec.ts"
npm run build
```

Acceptance checks:

- Source & Channels menu items route to available pages.
- Tab order is Booking Source Master, then Travel Agent / OTA Master.
- Lists show the requested columns.
- Forms show the requested fields and required indicators.
- Search, type/status filters, paging, edit, delete, empty state, loading state, and error state work.
- Validation failures keep entered values visible.
- The UI matches Room Setup spacing, tab behavior, table pattern, modal pattern, and feedback style.

## 6. Manual Smoke Test

1. Sign in as an authorized setup user.
2. Open Masters / Setup > Source & Channels > Booking Sources.
3. Add `MOBILE_APP - Mobile App` with source type `Mobile` and status `Active`.
4. Search for `MOBILE_APP`, edit the display order, and save.
5. Attempt to add another active `MOBILE_APP` and confirm a duplicate-code message.
6. Delete the record and confirm it disappears from active list results.
7. Open Travel Agents / OTA.
8. Select a hotel and add an OTA with percentage commission and payment terms.
9. Search and filter by `OTA`, edit contact details, and save.
10. Attempt a duplicate agent code in the same hotel and confirm a duplicate-code message.

## 7. Rollback

- Hide or mark Source & Channels menu entries as unavailable.
- Remove or disable the Angular lazy route.
- Disable the source/channel API endpoints if needed.
- Do not hard-delete existing `BookingSources` or `TravelAgents` data during rollback.
- If the support script widened check constraints or added `Remarks`, leave compatible schema changes in place unless a database-owner-approved rollback script is available.

## 8. Implementation Notes

- Source & Channels uses the Room Setup tab shell styling through the shared room setup shell stylesheet.
- Booking Source Master and Travel Agent / OTA Master keep list filters, search text, page, and page size in route query params so tab navigation can restore list context.
- Modal forms publish dirty state to the shell; switching Source & Channels tabs prompts before discarding edited form values.
- Backend validation remains authoritative for duplicate codes, value sets, commission values, payment terms, email format, and soft-delete behavior.
- Angular validation and field-level messages mirror backend responses for faster correction without clearing the draft form.

## 9. Verification Log

- `dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --no-restore`
- `npm run build`
- `npm test -- --watch=false`
