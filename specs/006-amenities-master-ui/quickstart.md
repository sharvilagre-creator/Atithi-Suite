# Quickstart: Validate Amenities Master UI

## 1. Install Frontend Dependencies

Angular Material is required for `MatTable`, paginator, sort, dialogs, form controls, icons, and snackbars.

```powershell
cd frontend
npm install @angular/material@21.2.9 @angular/cdk@21.2.9
```

## 2. Start The API

```powershell
dotnet run --project src\AtithiSuite.API\AtithiSuite.API.csproj --launch-profile http
```

Swagger:

```text
http://localhost:5011/swagger
```

Confirm the existing amenity endpoints are visible:

```text
GET    /api/v1/amenity-categories
POST   /api/v1/amenity-categories
PUT    /api/v1/amenity-categories/{id}
GET    /api/v1/amenities
POST   /api/v1/amenities
PUT    /api/v1/amenities/{id}
DELETE /api/v1/amenities/{id}
GET    /api/v1/hotels/{hotelId}/amenities
PUT    /api/v1/hotels/{hotelId}/amenities
GET    /api/v1/room-types/{roomTypeId}/amenities
PUT    /api/v1/room-types/{roomTypeId}/amenities
GET    /api/v1/rooms/{roomId}/amenities
PUT    /api/v1/rooms/{roomId}/amenities
GET    /api/v1/amenity-targets/hotels
GET    /api/v1/amenity-targets/room-types
GET    /api/v1/amenity-targets/rooms
```

## 3. Verify Query Contract Readiness

The UI sends list endpoints:

```text
page
size
sort
search
```

Category and amenity lists also support master filters where applicable:

```text
categoryId
level
status
```

Calls without list query params keep the original array response. Calls with list query params return `{ items, totalCount, page, size, pageSize }`.

## 4. Start The Frontend

```powershell
cd frontend
npm start
```

Expected local URL:

```text
http://localhost:4200
```

If `5011` is already running an older API build, start the verified API output on `5012` and run a second Angular server with the local proxy:

```powershell
cd artifacts\verify-api
dotnet .\AtithiSuite.API.dll --urls http://localhost:5012

cd ..\..\frontend
npx ng serve --port 4201 --proxy-config proxy.local-5012.conf.json
```

Alternate URLs:

```text
http://localhost:5012/swagger
http://localhost:4201
```

## 5. Manual UI Checks

1. Sign in as Admin.
2. Confirm the "Amenities Master" menu is visible.
3. Open each screen:
   - Amenity Categories
   - Amenities
   - Hotel Amenities
   - Room Type Amenities
   - Room Amenities
4. Confirm every list uses `MatTable` with paginator, sort, and search.
5. Change page, size, sort, and search, then refresh the browser and confirm the same list state is restored from query params.
6. Add and edit an amenity category.
7. Add and edit an amenity.
8. Select a hotel and save amenity assignments.
9. Select a room type and save amenity assignments.
10. Select a room and save room-level amenity assignments.

## 6. Automated Verification

```powershell
cd frontend
npm run build
npm test

cd ..
dotnet build src\AtithiSuite.API\AtithiSuite.API.csproj --no-restore -p:UseSharedCompilation=false -p:OutDir=artifacts\verify-api\
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --no-restore -p:UseSharedCompilation=false -p:OutDir=artifacts\test-build\
```

Required test coverage:

- Amenity service builds query params using `page`, `size`, `sort`, and `search`.
- Table paginator/sort/search update route query params.
- Query params initialize table state after navigation or refresh.
- Add/edit forms block invalid category and amenity data.
- Assignment forms block duplicate rows and invalid paid charge rows.
- Backend validation errors render as field or screen errors.

Validated on 2026-05-02:

- `npm run build`: passed.
- `npm test`: passed, 3 spec files and 10 tests.
- `dotnet build src\AtithiSuite.API\AtithiSuite.API.csproj`: passed.
- `dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj`: passed, 34 tests.

Note: `npm test -- --runInBand` is not valid for this Angular/Vitest builder; use `npm test`.

## 7. Rollback

To hide the UI without changing amenity data, remove or disable the `amenities-master` child routes from `frontend/src/app/app.routes.ts` and remove the "Amenities Master" menu entries from both admin and owner layouts. Existing backend amenity data remains untouched.
