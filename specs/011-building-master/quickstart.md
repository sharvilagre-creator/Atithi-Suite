# Quickstart: Building Master in Hotel Wizard

## Prerequisites

- .NET 10 SDK
- Node/npm matching the frontend package lock
- Existing Atithi Suite database or test in-memory database

## Run Backend Tests

The API output can be locked when a local API process or Visual Studio is running. If that happens, use an isolated output directory:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore -p:OutDir=C:\Data\GitRepos\Atithi-Suite\.test-out\ --logger "console;verbosity=minimal"
```

Expected result:

```text
Passed! - Failed: 0
```

## Build Frontend

```powershell
Set-Location frontend
npm run build
```

Expected result:

```text
Application bundle generation complete.
```

## Manual Smoke Test

1. Open the Angular app.
2. Navigate to Property Management -> Hotel Master -> Add Hotel.
3. Complete required hotel fields through the wizard.
4. Open the Buildings tab after Amenities & Media.
5. Add:
   - Building Code: MAIN
   - Building / Wing Name: Main Building
   - Description: Primary guest block
   - Display Order: 1
   - Status: Active
6. Save as Draft.
7. Reopen the hotel for edit.
8. Verify the Buildings tab lists MAIN - Main Building.
9. Edit the row to Garden Wing / GW or add additional examples such as TA - Tower A and SB - Sea View Block.
10. Delete a row and save; reopen the hotel and verify the row is no longer listed.

## Rollback

Revert the Building Master wizard/API changes. Existing `Buildings` rows remain compatible with floor and room setup because the feature uses the current table.
