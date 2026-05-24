# Quickstart: Validate Amenity Endpoints

## 1. Start the API

```powershell
dotnet run --project src\AtithiSuite.API\AtithiSuite.API.csproj --launch-profile http
```

Swagger:

```text
http://localhost:5011/swagger
```

HTTPS profile also exposes:

```text
https://localhost:7274/swagger
```

## 2. Verify Swagger Endpoint Groups

Confirm these routes are visible:

```text
GET    /api/v1/amenity-categories
POST   /api/v1/amenity-categories
GET    /api/v1/amenities
POST   /api/v1/amenities
PUT    /api/v1/amenities/{id}
DELETE /api/v1/amenities/{id}
GET    /api/v1/hotels/{hotelId}/amenities
PUT    /api/v1/hotels/{hotelId}/amenities
GET    /api/v1/room-types/{roomTypeId}/amenities
PUT    /api/v1/room-types/{roomTypeId}/amenities
```

## 3. Validate Master Data Flow

1. Create an amenity category with `POST /api/v1/amenity-categories`.
2. Confirm it appears in `GET /api/v1/amenity-categories`.
3. Create an amenity with `POST /api/v1/amenities`.
4. Confirm it appears in `GET /api/v1/amenities`.
5. Update it with `PUT /api/v1/amenities/{id}`.
6. Soft-delete it with `DELETE /api/v1/amenities/{id}`.

## 4. Validate Hotel Assignment Flow

Use an existing hotel ID and hotel-compatible amenity IDs:

```json
{
  "amenityIds": [1, 2, 3]
}
```

Send to:

```text
PUT /api/v1/hotels/{hotelId}/amenities
```

Then confirm:

```text
GET /api/v1/hotels/{hotelId}/amenities
```

## 5. Validate Room Type Assignment Flow

Use an existing room type ID and room-type-compatible amenity IDs:

```json
{
  "amenityIds": [8, 9, 10]
}
```

Send to:

```text
PUT /api/v1/room-types/{roomTypeId}/amenities
```

Then confirm:

```text
GET /api/v1/room-types/{roomTypeId}/amenities
```

## 6. Build Verification

If the normal API output folder is locked by a running API process, build to a temporary output:

```powershell
dotnet build src\AtithiSuite.API\AtithiSuite.API.csproj --no-restore -p:OutDir=artifacts\verify-api\
```

## 7. Validation Results

Last validated on 2026-05-02:

- Backend integration tests: `25` passed, `0` failed.
- Build/test output used `artifacts/test-build/` to avoid the running API process locking `src/AtithiSuite.API/bin/Debug/net10.0`.
- Swagger JSON check confirmed the amenity category, amenity, hotel amenity, and room-type amenity paths are exposed.
