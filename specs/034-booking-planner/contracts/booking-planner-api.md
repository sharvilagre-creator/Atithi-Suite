# Booking Planner API Contract

## GET `/api/v1/hotels/{hotelId}/booking-planner`

Authorization: `Admin`, `Manager`, or `Staff`.

Query:

- `fromDate` `date` required
- `toDate` `date` required
- `view` optional: `today`, `day`, `week`, `month`, `room-rack`, `list`
- `roomTypeId` optional `guid`
- `floorId` optional `integer`
- `bookingStatus` optional `string`
- `paymentStatus` optional `string`
- `bookingSourceId` optional `integer`
- `search` optional `string`

Response includes `rooms`, `bookings`, `roomBlocks`, `maintenanceBlocks`, `dailySummaries`, and `summary`.

Example response fragment:

```json
{
  "hotelId": "11111111-1111-1111-1111-111111111111",
  "fromDate": "2026-05-10",
  "toDate": "2026-05-16",
  "view": "week",
  "rooms": [
    {
      "roomId": "33333333-3333-3333-3333-333333333333",
      "roomNumber": "101",
      "roomTypeId": "44444444-4444-4444-4444-444444444444",
      "roomTypeName": "Deluxe",
      "buildingId": 10,
      "buildingName": "A Wing",
      "floorId": 1,
      "floorName": "First Floor",
      "occupancyStatus": "Vacant",
      "housekeepingStatus": "Clean",
      "maintenanceStatus": "None",
      "operationalStatus": "Active",
      "isAvailableForBooking": true,
      "canAssign": true
    }
  ],
  "bookings": [
    {
      "bookingId": "55555555-5555-5555-5555-555555555555",
      "bookingNumber": "BK-2026-000001",
      "guestName": "Raj Patel",
      "roomId": "33333333-3333-3333-3333-333333333333",
      "roomNumber": "101",
      "roomTypeName": "Deluxe",
      "checkInDate": "2026-05-10",
      "checkoutDate": "2026-05-12",
      "bookingStatus": "Confirmed",
      "paymentStatus": "Paid",
      "grandTotalAmount": 10640,
      "paidAmount": 10640,
      "balanceAmount": 0
    }
  ],
  "summary": {
    "arrivals": 8,
    "departures": 5,
    "inHouse": 42,
    "availableRooms": 14,
    "blockedRooms": 1,
    "maintenanceRooms": 1,
    "occupancyPercentage": 78,
    "revenue": 125000
  }
}
```

Planner clients must show text badges for booking and payment states. Color legend mappings are: Confirmed blue, Checked-in green, Checked-out gray, Hold yellow, Pending Payment orange, Cancelled red, No-show dark red, Maintenance purple, and Out of Order black.

## GET `/api/v1/hotels/{hotelId}/booking-summary/day`

Authorization: `Admin`, `Manager`, or `Staff`.

Query:

- `date` `date` required
- same optional filters as planner where applicable

Response includes summary, arrivals, departures, in-house guests, and room statuses.

Room status rows include `buildingName`, `floorName`, current guest fields, upcoming booking fields, and `canAssign`.

## GET `/api/v1/hotels/{hotelId}/booking-summary/month`

Authorization: `Admin`, `Manager`, or `Staff`.

Query:

- `year` integer required
- `month` integer required
- same optional filters as planner where applicable

Response includes month summary and daily summaries for every date in the month.
