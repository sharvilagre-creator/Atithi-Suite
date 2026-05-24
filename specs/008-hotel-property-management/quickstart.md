# Quickstart: Hotel Property Management

## 1. Verify Feature Context

```powershell
Get-Content .specify/feature.json
Get-Content specs/008-hotel-property-management/spec.md
Get-Content specs/008-hotel-property-management/plan.md
```

Expected feature directory:

```json
{
  "feature_directory": "specs/008-hotel-property-management"
}
```

## 2. Review Existing Schema and Code

Use `database/HotelTables.sql` as the hotel setup schema source.

Important cleanup rules:

- Show `HotelName`, not duplicate `Name`.
- Show `Status`, not duplicate `IsActive`.
- Show Created On from `CreatedOnUtc`, not duplicate `CreatedAt`.
- Show Default Check-in Time and Default Checkout Time from `HotelOperationalSettings`.
- Show "Postal Code / PIN Code" from `PostalCode`, not separate `Pincode`.

Relevant existing files:

```text
src/AtithiSuite.API/Controllers/HotelsController.cs
src/AtithiSuite.Application/DTOs/Hotel/HotelDto.cs
src/AtithiSuite.Application/Services/HotelService.cs
src/AtithiSuite.Core/Entities/Hotel.cs
src/AtithiSuite.Core/Entities/HotelAddress.cs
src/AtithiSuite.Core/Entities/HotelConfiguration.cs
src/AtithiSuite.Infrastructure/Data/AppDbContext.cs
src/AtithiSuite.Infrastructure/Repositories/HotelRepository.cs
frontend/src/app/core/models/hotel.model.ts
frontend/src/app/core/services/hotel.service.ts
frontend/src/app/features/amenities-master/
```

## 3. Backend Implementation Checks

Plan backend work around these outcomes:

- Versioned `/api/v1/property/hotels` endpoints exist and are documented.
- Add Hotel wizard saves as one complete operation.
- Edit Hotel saves sections independently after the hotel exists.
- Backend validation enforces all required, conditional, uniqueness, and range rules.
- Hotel Code uniqueness and number sequence uniqueness are protected in storage.
- Media upload stores references and metadata, not image binary in hotel setup rows.
- Integration settings never expose raw secrets.

Suggested backend validation scenarios:

```text
Create draft hotel with minimum draft fields
Create active hotel with all MVP activation fields
Reject duplicate hotel code
Reject invalid postal/email/url/latitude/longitude/year values
Reject missing tax profile when tax applicable
Reject advance percentage outside 0..100
Reject duplicate number sequence type
Set default hotel and clear previous default in scope
Soft delete/inactivate hotel
Reject raw secret return in integration settings response
```

## 4. Angular Implementation Checks

Plan frontend work around these screens:

```text
/admin/property/hotels
/admin/property/hotels/add
/admin/property/hotels/:id/edit
/admin/property/hotels/:id/view
/admin/property/hotels/:id/media
/admin/property/hotels/:id/amenities
/admin/property/hotels/:id/staff
```

Add Hotel MVP tabs:

```text
Basic Details
Address & Contact
Operations & Policy
Billing & Tax
Number Sequences
Amenities & Media
Review & Save
```

Angular validation should mirror backend rules for usability:

- Disable Child Age Limit when Children Allowed is false.
- Disable ID Proof Required At when ID Proof Required is false.
- Hide/disable Default Tax Profile when Tax Applicable is false.
- Hide/disable Default Advance Percentage when Advance Payment Required is false.
- Disable Charge Amount when amenity is free.
- Update number sequence preview immediately.
- Warn before discarding unsaved wizard or edit-section changes.

## 5. Expected Verification Commands

Backend:

```powershell
dotnet build atithi-suite.slnx
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj
```

Frontend:

```powershell
cd frontend
npm run build
npm test
```

## 6. Acceptance Smoke Test

1. Open Property Management > Hotels / Properties.
2. Confirm grid columns: Hotel Code, Hotel Name, Property Type, Star Rating, City, Primary Phone, Primary Email, Default Currency, Status, Default Hotel, Created On, Actions.
3. Search by Hotel Code and Hotel Name.
4. Filter by Owner, Property Type, City, Status, Is Default Hotel, and Star Rating.
5. Open Add Hotel and confirm the seven MVP wizard tabs.
6. Complete required fields and Save as Draft.
7. Complete activation-required fields and Save & Activate.
8. Confirm Review & Save summary shows Basic, Address, Contacts, Operations, Billing, Amenities, and Status.
9. Confirm post-save next step offers Room Type Master.
10. Open Edit Hotel and verify advanced sections are available.
