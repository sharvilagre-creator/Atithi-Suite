# Quickstart: Hotel Booking Policy Settings

## Prerequisites

- Database contains `dbo.HotelBookingPolicySettings`, `dbo.Hotels`, and `dbo.CancellationPolicies`.
- API runs on `http://localhost:5011`.
- Angular dev server runs on `http://localhost:4200` with proxy to the API.
- Sign in as Admin, Owner, or Manager.

## Manual Validation

1. Open `/admin/property/hotels/booking-policy-settings` or `/owner/property/hotels/booking-policy-settings`.
2. Confirm the Hotel Master shell shows a Hotel Booking Policy Settings tab.
3. Confirm the list has search, status filter, Add Policy, table, actions, empty state, and pagination consistent with Amenities Master.
4. Click Add Policy.
5. Select an active hotel.
6. Set:
   - ID Proof Required: checked
   - ID Proof Required At: CheckIn
   - Minimum Guest Age: 18
   - Children Allowed: checked
   - Child Age Limit: 12
   - Pets Allowed: unchecked
   - Smoking Allowed: unchecked
   - Unmarried Couples Allowed: checked
   - Local ID Allowed: checked
   - Status: Active
7. Optionally select Default Cancellation Policy and Default No-show Policy.
8. Save and confirm the row appears in the grid.
9. Edit the row, change Minimum Guest Age to 21 and Pets Allowed to Yes, save, and confirm the grid updates.
10. Delete the row and confirm it disappears from the default Active list.

## API Smoke Checks

```powershell
# List
Invoke-RestMethod -Uri "http://localhost:5011/api/v1/property/hotel-booking-policy-settings?page=1&size=8" -Headers @{ Authorization = "Bearer <token>" }

# Lookup cancellation policies
Invoke-RestMethod -Uri "http://localhost:5011/api/v1/property/lookups/cancellation-policies" -Headers @{ Authorization = "Bearer <token>" }
```

## Automated Verification

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --no-restore
```

```powershell
Set-Location frontend
npm run build -- --configuration development
npm test -- --watch=false
```

## Rollback

1. Hide the Hotel Booking Policy Settings route/menu/tab.
2. Disable or remove `/api/v1/property/hotel-booking-policy-settings` endpoints.
3. Preserve existing `HotelBookingPolicySettings` data; no destructive data rollback is required.
