# Quickstart: Property Floor Master

## Prerequisites

- .NET 10 SDK
- Node/npm matching `frontend/package-lock.json`
- Existing Atithi Suite API and Angular environment
- A hotel with at least one building/wing for add-floor testing

## Build Frontend

PowerShell may block `npm.ps1`; use `npm.cmd` from the frontend folder:

```powershell
Set-Location frontend
npm.cmd run build
```

If the default `frontend/dist` output is locked by a running server or Visual Studio, verify with a temporary output path:

```powershell
npm.cmd run build -- --output-path=dist-verify
```

Expected result:

```text
Application bundle generation complete.
```

Remove `frontend/dist-verify` after verification if that temporary path is used.

## Run Frontend Tests

```powershell
Set-Location frontend
npm.cmd test -- --watch=false
```

Expected result:

```text
Test Files 21 passed
Tests 87 passed
```

## Manual Smoke Test

1. Start the Angular app.
2. Sign in as Admin or Owner.
3. Open Masters / Setup -> Property Setup -> Floors.
4. Confirm the route is `/admin/property/hotels/floors` or `/owner/property/hotels/floors`.
5. Confirm the grid columns are Hotel Name, Building Name, Floor Code, Floor Name, Floor Number, Display Order, Status, and Actions.
6. Click Add Floor.
7. Select a Hotel and Building / Wing.
8. Add example values:
   - Floor Code: `G`
   - Floor Name: `Ground Floor`
   - Floor Number: `0`
   - Description: `Lobby level`
   - Display Order: `0`
   - Status: `Active`
9. Save and verify the row appears in the grid.
10. Edit the row and update Description or Display Order.
11. Delete the row and confirm it no longer appears in active listings.

Additional examples:

- `F01` - First Floor
- `F02` - Second Floor
- `PENT` - Penthouse

## Rollback

Revert the Angular floor component, Property Management route, Masters / Setup route, and related specs. Existing backend floor endpoints and `dbo.Floors` data remain compatible.
