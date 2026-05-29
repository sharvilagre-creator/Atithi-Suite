import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  AssignHousekeepingTaskRequest,
  AssignMaintenanceRequest,
  CreateHousekeepingTaskRequest,
  CreateMaintenanceRequest,
  CreateRoomBlockRequest,
  FailInspectionRequest,
  HousekeepingApiResponse,
  HousekeepingDashboardQuery,
  HousekeepingDashboardResponse,
  HousekeepingTask,
  HousekeepingTaskActionRequest,
  HousekeepingTaskListQuery,
  HousekeepingTaskListResponse,
  HousekeepingStaffWorkloadQuery,
  HousekeepingStaffWorkloadResponse,
  MaintenanceActionRequest,
  MaintenanceRequest,
  MaintenanceRequestListQuery,
  MaintenanceRequestListResponse,
  ReleaseRoomBlockRequest,
  RoomBlockListQuery,
  RoomBlockListResponse,
  RoomMaintenanceBlock,
  RoomStatusBoardQuery,
  RoomStatusBoardResponse,
  RoomStatusHistoryQuery,
  RoomStatusHistoryResponse,
} from '../models/housekeeping-maintenance.model';

@Injectable({ providedIn: 'root' })
export class HousekeepingMaintenanceService {
  private readonly http = inject(HttpClient);

  dashboard(hotelId: string, query: HousekeepingDashboardQuery = {}) {
    return this.http.get<HousekeepingDashboardResponse>(`/api/v1/hotels/${hotelId}/housekeeping/dashboard`, {
      params: toParams(query),
    });
  }

  tasks(hotelId: string, query: HousekeepingTaskListQuery = {}) {
    return this.http.get<HousekeepingTaskListResponse>(`/api/v1/hotels/${hotelId}/housekeeping/tasks`, {
      params: toParams(query),
    });
  }

  staffWorkload(hotelId: string, query: HousekeepingStaffWorkloadQuery = {}) {
    return this.http.get<HousekeepingStaffWorkloadResponse>(`/api/v1/hotels/${hotelId}/housekeeping/staff-workload`, {
      params: toParams(query),
    });
  }

  createTask(request: CreateHousekeepingTaskRequest) {
    return this.http.post<HousekeepingApiResponse<HousekeepingTask>>('/api/v1/housekeeping/tasks', normalizeTask(request));
  }

  assignTask(taskId: string, request: AssignHousekeepingTaskRequest) {
    return this.http.post<HousekeepingApiResponse<HousekeepingTask>>(
      `/api/v1/housekeeping/tasks/${taskId}/assign`,
      normalizeAction(request)
    );
  }

  startTask(taskId: string, request: HousekeepingTaskActionRequest = {}) {
    return this.taskAction(taskId, 'start', request);
  }

  completeTask(taskId: string, request: HousekeepingTaskActionRequest = {}) {
    return this.taskAction(taskId, 'complete', request);
  }

  inspectTask(taskId: string, request: HousekeepingTaskActionRequest = {}) {
    return this.taskAction(taskId, 'inspect', request);
  }

  failInspection(taskId: string, request: FailInspectionRequest) {
    return this.http.post<HousekeepingApiResponse<HousekeepingTask>>(
      `/api/v1/housekeeping/tasks/${taskId}/fail-inspection`,
      {
        taskRowVersion: request.taskRowVersion || null,
        failureReason: request.failureReason.trim(),
        createReCleaningTask: !!request.createReCleaningTask,
        reCleaningAssignedTo: request.reCleaningAssignedTo || null,
        remarks: request.remarks?.trim() || null,
      }
    );
  }

  cancelTask(taskId: string, request: HousekeepingTaskActionRequest = {}) {
    return this.taskAction(taskId, 'cancel', request);
  }

  maintenanceRequests(hotelId: string, query: MaintenanceRequestListQuery = {}) {
    return this.http.get<MaintenanceRequestListResponse>(`/api/v1/hotels/${hotelId}/maintenance/requests`, {
      params: toParams(query),
    });
  }

  createMaintenanceRequest(request: CreateMaintenanceRequest) {
    return this.http.post<HousekeepingApiResponse<MaintenanceRequest>>('/api/v1/maintenance/requests', {
      ...request,
      issueType: request.issueType.trim(),
      priority: request.priority.trim(),
      description: request.description.trim(),
      assignedTo: request.assignedTo || null,
      expectedCompletionOnUtc: request.expectedCompletionOnUtc || null,
      createRoomBlock: !!request.createRoomBlock,
      blockType: request.blockType?.trim() || null,
      fromDate: request.fromDate || null,
      toDate: request.toDate || null,
      remarks: request.remarks?.trim() || null,
    });
  }

  assignMaintenanceRequest(requestId: string, request: AssignMaintenanceRequest) {
    return this.http.post<HousekeepingApiResponse<MaintenanceRequest>>(
      `/api/v1/maintenance/requests/${requestId}/assign`,
      normalizeAction(request)
    );
  }

  startMaintenanceRequest(requestId: string, request: MaintenanceActionRequest = {}) {
    return this.maintenanceAction(requestId, 'start', request);
  }

  completeMaintenanceRequest(requestId: string, request: MaintenanceActionRequest = {}) {
    return this.maintenanceAction(requestId, 'complete', request);
  }

  reopenMaintenanceRequest(requestId: string, request: MaintenanceActionRequest = {}) {
    return this.maintenanceAction(requestId, 'reopen', request);
  }

  cancelMaintenanceRequest(requestId: string, request: MaintenanceActionRequest = {}) {
    return this.maintenanceAction(requestId, 'cancel', request);
  }

  roomBlocks(hotelId: string, query: RoomBlockListQuery = {}) {
    return this.http.get<RoomBlockListResponse>(`/api/v1/hotels/${hotelId}/room-blocks`, {
      params: toParams(query),
    });
  }

  createRoomBlock(roomId: string, request: CreateRoomBlockRequest) {
    return this.http.post<HousekeepingApiResponse<RoomMaintenanceBlock>>(
      `/api/v1/rooms/${roomId}/blocks`,
      {
        ...request,
        blockType: request.blockType.trim(),
        reason: request.reason.trim(),
        description: request.description?.trim() || null,
        maintenanceRequestId: request.maintenanceRequestId || null,
        roomRowVersion: request.roomRowVersion || null,
      }
    );
  }

  releaseRoomBlock(blockId: string, request: ReleaseRoomBlockRequest = {}) {
    return this.roomBlockAction(blockId, 'release', request);
  }

  cancelRoomBlock(blockId: string, request: ReleaseRoomBlockRequest = {}) {
    return this.roomBlockAction(blockId, 'cancel', request);
  }

  roomStatusBoard(hotelId: string, query: RoomStatusBoardQuery = {}) {
    return this.http.get<RoomStatusBoardResponse>(`/api/v1/hotels/${hotelId}/housekeeping/room-status-board`, {
      params: toParams(query),
    });
  }

  roomStatusHistory(roomId: string, query: RoomStatusHistoryQuery = {}) {
    return this.http.get<RoomStatusHistoryResponse>(`/api/v1/rooms/${roomId}/status-history`, {
      params: toParams(query),
    });
  }

  private taskAction(taskId: string, action: string, request: HousekeepingTaskActionRequest) {
    return this.http.post<HousekeepingApiResponse<HousekeepingTask>>(
      `/api/v1/housekeeping/tasks/${taskId}/${action}`,
      normalizeAction(request)
    );
  }

  private maintenanceAction(requestId: string, action: string, request: MaintenanceActionRequest) {
    return this.http.post<HousekeepingApiResponse<MaintenanceRequest>>(
      `/api/v1/maintenance/requests/${requestId}/${action}`,
      {
        requestRowVersion: request.requestRowVersion || null,
        remarks: request.remarks?.trim() || null,
        resolutionRemarks: request.resolutionRemarks?.trim() || null,
      }
    );
  }

  private roomBlockAction(blockId: string, action: string, request: ReleaseRoomBlockRequest) {
    return this.http.post<HousekeepingApiResponse<RoomMaintenanceBlock>>(
      `/api/v1/room-blocks/${blockId}/${action}`,
      {
        blockRowVersion: request.blockRowVersion || null,
        releaseRemarks: request.releaseRemarks?.trim() || null,
        remarks: request.remarks?.trim() || null,
      }
    );
  }
}

function toParams(query: object) {
  let params = new HttpParams();
  Object.entries(query).forEach(([key, value]) => {
    if (typeof value === 'string' && value.trim()) params = params.set(key, value.trim());
    if (typeof value === 'number') params = params.set(key, String(value));
    if (typeof value === 'boolean' && value) params = params.set(key, 'true');
  });
  return params;
}

function normalizeTask(request: CreateHousekeepingTaskRequest): CreateHousekeepingTaskRequest {
  return {
    ...request,
    taskType: request.taskType.trim(),
    priority: request.priority.trim(),
    assignedTo: request.assignedTo || null,
    scheduledDate: request.scheduledDate || null,
    remarks: request.remarks?.trim() || null,
    taskStatus: request.taskStatus || request.status || 'Pending',
  };
}

function normalizeAction<T extends { remarks?: string | null; taskRowVersion?: string | null; requestRowVersion?: string | null }>(request: T): T {
  return {
    ...request,
    taskRowVersion: request.taskRowVersion || null,
    requestRowVersion: request.requestRowVersion || null,
    remarks: request.remarks?.trim() || null,
  };
}
