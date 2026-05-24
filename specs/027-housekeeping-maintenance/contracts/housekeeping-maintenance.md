# API Contract: Housekeeping + Maintenance

All endpoints require authentication, hotel/property scope validation, and the listed permissions. Error responses use the existing validation/problem conventions: `400` validation, `401` unauthenticated, `403` unauthorized, `404` missing resource, and `409` row-version/state conflict.

## Permissions

- `housekeeping.dashboard.view`
- `housekeeping.task.view`
- `housekeeping.task.create`
- `housekeeping.task.assign`
- `housekeeping.task.start`
- `housekeeping.task.complete`
- `housekeeping.task.inspect`
- `housekeeping.task.fail-inspection`
- `maintenance.request.view`
- `maintenance.request.create`
- `maintenance.request.assign`
- `maintenance.request.start`
- `maintenance.request.complete`
- `maintenance.request.reopen`
- `maintenance.request.cancel`
- `room.block.view`
- `room.block.create`
- `room.block.release`
- `room.status.override`
- `room.status.history.view`

## GET `/api/v1/hotels/{hotelId}/housekeeping/dashboard`

Permission: `housekeeping.dashboard.view`

Query: `buildingId`, `floorId`, `roomTypeId`, `occupancyStatus`, `housekeepingStatus`, `maintenanceStatus`, `assignedTo`, `date`

Response `200`:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "date": "2026-05-14",
  "summary": {
    "dirtyRooms": 12,
    "inCleaningRooms": 4,
    "cleanRooms": 18,
    "inspectedRooms": 20,
    "occupiedRooms": 32,
    "outOfServiceRooms": 1,
    "outOfOrderRooms": 2,
    "pendingCleaningTasks": 9
  },
  "items": [
    {
      "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
      "roomNumber": "101",
      "roomTypeName": "Deluxe",
      "floorName": "1st",
      "occupancyStatus": "Vacant",
      "housekeepingStatus": "Dirty",
      "maintenanceStatus": "None",
      "assignedStaffName": "Morning Staff",
      "currentTaskId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
      "currentTaskStatus": "Pending",
      "lastUpdatedOnUtc": "2026-05-14T08:00:00Z",
      "actions": {
        "canStartCleaning": true,
        "canMarkClean": false,
        "canInspect": false,
        "canFailInspection": false,
        "canCreateMaintenanceRequest": true,
        "canBlockRoom": true,
        "canViewHistory": true
      }
    }
  ]
}
```

## GET `/api/v1/hotels/{hotelId}/housekeeping/tasks`

Permission: `housekeeping.task.view`

Query: `taskDate`, `taskType`, `taskStatus`, `priority`, `assignedTo`, `floorId`, `roomTypeId`, `search`, `pageNumber`, `pageSize`

Returns paged tasks with task number, room number, room type, floor, task type, priority, assigned staff, status, scheduled date, started/completed timestamps, row version, and actions.

## POST `/api/v1/housekeeping/tasks`

Permission: `housekeeping.task.create`

Request:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
  "taskType": "DeepCleaning",
  "priority": "High",
  "assignedTo": "22222222-2222-2222-2222-222222222222",
  "scheduledDate": "2026-05-14",
  "remarks": "Deep cleaning before VIP arrival",
  "taskStatus": "Pending"
}
```

Response `201`: `HousekeepingTaskDetail`.

## POST `/api/v1/housekeeping/tasks/{taskId}/assign`

Permission: `housekeeping.task.assign`

Request:

```json
{
  "assignedTo": "22222222-2222-2222-2222-222222222222",
  "taskRowVersion": "AAAAAAAAB9E=",
  "remarks": "Assigned to morning shift"
}
```

Effect: `Pending -> Assigned`, records `AssignedBy` and `AssignedOnUtc`.

## POST `/api/v1/housekeeping/tasks/{taskId}/start`

Permission: `housekeeping.task.start`

Request:

```json
{
  "taskRowVersion": "AAAAAAAAB9E=",
  "remarks": "Cleaning started"
}
```

Effect: `Pending|Assigned -> InProgress`, room housekeeping becomes `InCleaning`, status history inserted.

## POST `/api/v1/housekeeping/tasks/{taskId}/complete`

Permission: `housekeeping.task.complete`

Request:

```json
{
  "taskRowVersion": "AAAAAAAAB9E=",
  "remarks": "Room cleaned"
}
```

Effect: `InProgress -> InspectionPending`, room housekeeping becomes `Clean`, status history inserted.

## POST `/api/v1/housekeeping/tasks/{taskId}/inspect`

Permission: `housekeeping.task.inspect`

Request:

```json
{
  "taskRowVersion": "AAAAAAAAB9E=",
  "remarks": "Room inspected and ready"
}
```

Effect: `InspectionPending -> Inspected`, room housekeeping becomes `Inspected`, status history inserted.

## POST `/api/v1/housekeeping/tasks/{taskId}/fail-inspection`

Permission: `housekeeping.task.fail-inspection`

Request:

```json
{
  "taskRowVersion": "AAAAAAAAB9E=",
  "failureReason": "Bathroom floor needs re-cleaning",
  "createReCleaningTask": true,
  "remarks": "Supervisor failed inspection"
}
```

Effect: `InspectionPending -> FailedInspection`, room housekeeping becomes `Dirty`, optional `ReCleaning` task created.

## POST `/api/v1/housekeeping/tasks/{taskId}/cancel`

Permission: `housekeeping.task.create`

Request:

```json
{
  "taskRowVersion": "AAAAAAAAB9E=",
  "remarks": "Duplicate task"
}
```

Effect: allowed non-closed task moves to `Cancelled`.

## GET `/api/v1/hotels/{hotelId}/housekeeping/room-status-board`

Permission: `housekeeping.dashboard.view`

Query: `buildingId`, `floorId`, `roomTypeId`, `occupancyStatus`, `housekeepingStatus`, `maintenanceStatus`, `operationalStatus`, `pageNumber`, `pageSize`

Returns room rows with status fields, current guest, next arrival, row version, and permitted actions.

## GET `/api/v1/hotels/{hotelId}/maintenance/requests`

Permission: `maintenance.request.view`

Query: `roomNumber`, `issueType`, `priority`, `requestStatus`, `assignedTo`, `reportedFrom`, `reportedTo`, `pageNumber`, `pageSize`

Returns paged maintenance requests.

## POST `/api/v1/maintenance/requests`

Permission: `maintenance.request.create`

Request:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
  "issueType": "AC",
  "priority": "High",
  "description": "AC not cooling properly",
  "assignedTo": "33333333-3333-3333-3333-333333333333",
  "expectedCompletionOnUtc": "2026-05-15T12:00:00Z",
  "createRoomBlock": true,
  "blockType": "OutOfOrder",
  "fromDate": "2026-05-14",
  "toDate": "2026-05-16",
  "remarks": "Guest reported after checkout"
}
```

Response `201`: request detail, and block detail when created.

## POST `/api/v1/maintenance/requests/{requestId}/assign`

Permission: `maintenance.request.assign`

Request: `assignedTo`, `requestRowVersion`, `remarks`.

Effect: `Open|Reopened -> Assigned`.

## POST `/api/v1/maintenance/requests/{requestId}/start`

Permission: `maintenance.request.start`

Request: `requestRowVersion`, `remarks`.

Effect: `Assigned|Open|Reopened -> InProgress`, room maintenance becomes `UnderMaintenance`.

## POST `/api/v1/maintenance/requests/{requestId}/complete`

Permission: `maintenance.request.complete`

Request:

```json
{
  "requestRowVersion": "AAAAAAAAB9E=",
  "resolutionRemarks": "AC compressor replaced"
}
```

Effect: `InProgress -> Completed`, room maintenance becomes `None`, room housekeeping becomes `Dirty`, status history inserted.

## POST `/api/v1/maintenance/requests/{requestId}/reopen`

Permission: `maintenance.request.reopen`

Request: `requestRowVersion`, `remarks`.

Effect: `Completed -> Reopened`.

## POST `/api/v1/maintenance/requests/{requestId}/cancel`

Permission: `maintenance.request.cancel`

Request: `requestRowVersion`, `remarks`.

Effect: allowed non-completed request moves to `Cancelled`.

## GET `/api/v1/hotels/{hotelId}/room-blocks`

Permission: `room.block.view`

Query: `roomNumber`, `blockType`, `blockStatus`, `fromDate`, `toDate`, `maintenanceRequestId`, `pageNumber`, `pageSize`

Returns paged room maintenance blocks.

## POST `/api/v1/rooms/{roomId}/blocks`

Permission: `room.block.create`

Request:

```json
{
  "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "blockType": "OutOfOrder",
  "reason": "AC Repair",
  "fromDate": "2026-05-14",
  "toDate": "2026-05-16",
  "fromDateTime": null,
  "toDateTime": null,
  "description": "Room blocked due to AC maintenance",
  "maintenanceRequestId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "roomRowVersion": "AAAAAAAAB9E="
}
```

Effect: creates active block, increments `RoomInventories.BlockedRooms` for `2026-05-14` and `2026-05-15`, sets room maintenance status, and inserts status history.

## POST `/api/v1/room-blocks/{blockId}/release`

Permission: `room.block.release`

Request:

```json
{
  "blockRowVersion": "AAAAAAAAB9E=",
  "releaseRemarks": "Repair completed and room handed to housekeeping"
}
```

Effect: active block becomes `Released`, blocked inventory is decremented once, room maintenance becomes `None`, room housekeeping becomes `Dirty`, checkout-style cleaning task is created, and status history is inserted.

## POST `/api/v1/room-blocks/{blockId}/cancel`

Permission: `room.block.release`

Request: `blockRowVersion`, `remarks`.

Effect: active future block becomes `Cancelled`; inventory is reversed if it had already been incremented.

## GET `/api/v1/rooms/{roomId}/status-history`

Permission: `room.status.history.view`

Query: `fromDate`, `toDate`, `statusCategory`, `sourceTransactionType`, `pageNumber`, `pageSize`

Response `200`:

```json
{
  "roomId": "aaaaaaaa-0000-0000-0000-000000001101",
  "items": [
    {
      "id": "cccccccc-cccc-cccc-cccc-cccccccccccc",
      "hotelId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      "statusCategory": "Housekeeping",
      "oldStatus": "Dirty",
      "newStatus": "InCleaning",
      "reason": "Cleaning started",
      "remarks": "Started by morning shift",
      "sourceTransactionType": "HousekeepingTask",
      "sourceTransactionId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
      "changedBy": "22222222-2222-2222-2222-222222222222",
      "changedOnUtc": "2026-05-14T09:00:00Z"
    }
  ],
  "totalCount": 1
}
```

## OpenAPI Requirements

- Document all request/response DTOs and action result shapes.
- Document all row-version conflict responses as `409`.
- Document permission requirements per operation.
- Preserve mobile compatibility: no Angular-only payloads or UI-state-only contracts.
- Document that room block `ToDate` is exclusive.
