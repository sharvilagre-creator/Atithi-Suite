import type { OtaApiResponse, OtaListQuery, OtaPagedResult } from './ota-integration.model';

export type { OtaApiResponse, OtaListQuery, OtaPagedResult };

export interface OtaGoLiveChecklist {
  checklistId: string;
  otaConnectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  channelName: string;
  connectionName: string;
  externalHotelCode: string;
  environment: string;
  checklistStatus: string;
  readinessStatus: string;
  readinessScore: number;
  totalItems: number;
  passedItems: number;
  failedItems: number;
  blockedItems: number;
  requiredItems: number;
  requiredPassedItems: number;
  lastValidatedOnUtc?: string | null;
  approvedBy?: string | null;
  approvedOnUtc?: string | null;
  liveOnUtc?: string | null;
  suspendedOnUtc?: string | null;
  disabledOnUtc?: string | null;
  notes?: string | null;
  createdOnUtc: string;
  modifiedOnUtc?: string | null;
}

export interface OtaGoLiveChecklistItem {
  checklistItemId: string;
  checklistId: string;
  itemCode: string;
  category: string;
  requirement: string;
  isRequired: boolean;
  itemStatus: string;
  evidence?: string | null;
  lastCheckedOnUtc?: string | null;
  failureReason?: string | null;
  sortOrder: number;
}

export interface OtaGoLiveHistory {
  otaGoLiveHistoryId: string;
  checklistId: string;
  otaConnectionId: string;
  action: string;
  fromStatus?: string | null;
  toStatus?: string | null;
  note?: string | null;
  actorId: string;
  createdOnUtc: string;
}

export interface OtaGoLiveChecklistDetail extends OtaGoLiveChecklist {
  items: OtaGoLiveChecklistItem[];
  history: OtaGoLiveHistory[];
}

export interface CreateOtaGoLiveChecklistRequest {
  otaConnectionId: string;
  notes?: string | null;
}

export interface OtaReadinessActionRequest {
  note?: string | null;
}

export interface OtaReadinessStatusRow {
  itemCode: string;
  category: string;
  requirement: string;
  isRequired: boolean;
  status: string;
  evidence: string;
  failureReason?: string | null;
}

export interface OtaReadinessValidationResult {
  checklistId: string;
  otaConnectionId: string;
  checklistStatus: string;
  readinessStatus: string;
  readinessScore: number;
  canGoLive: boolean;
  checks: OtaReadinessStatusRow[];
}

export interface OtaTestScenario {
  otaTestScenarioId: string;
  scenarioCode: string;
  scenarioName: string;
  channelCode?: string | null;
  category: string;
  isRequired: boolean;
  expectedResult: string;
  sortOrder: number;
  status: string;
}

export interface RunOtaTestScenarioRequest {
  otaConnectionId: string;
  requestPayload?: string | null;
  note?: string | null;
}

export interface OtaTestScenarioRun {
  otaTestScenarioRunId: string;
  otaTestScenarioId: string;
  scenarioCode: string;
  scenarioName: string;
  otaConnectionId: string;
  hotelId: string;
  runStatus: string;
  startedOnUtc: string;
  completedOnUtc?: string | null;
  durationMs?: number | null;
  requestPayload?: string | null;
  responsePayload?: string | null;
  errorMessage?: string | null;
  providerCorrelationId?: string | null;
  executedBy: string;
}

export interface OtaConnectionHealthSnapshot {
  otaConnectionHealthSnapshotId: string;
  otaConnectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  channelName: string;
  connectionName: string;
  healthStatus: string;
  credentialStatus: string;
  mappingStatus: string;
  ariStatus: string;
  bookingImportStatus: string;
  alertCount: number;
  failedSyncCount: number;
  pendingSyncCount: number;
  needsReviewCount: number;
  lastSuccessfulSyncOnUtc?: string | null;
  lastSuccessfulImportOnUtc?: string | null;
  lastFailureOnUtc?: string | null;
  latestErrorCode?: string | null;
  latestErrorMessage?: string | null;
  capturedOnUtc: string;
}

export interface OtaMonitoringDashboard {
  totalConnections: number;
  healthyConnections: number;
  degradedConnections: number;
  downConnections: number;
  openAlerts: number;
  criticalAlerts: number;
  failedSyncCount: number;
  pendingSyncCount: number;
  lastCapturedOnUtc?: string | null;
}

export interface OtaOperationalAlert {
  otaOperationalAlertId: string;
  otaConnectionId?: string | null;
  hotelId?: string | null;
  otaChannelId?: number | null;
  channelCode?: string | null;
  alertType: string;
  severity: string;
  alertStatus: string;
  title: string;
  message: string;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
  createdOnUtc: string;
  acknowledgedBy?: string | null;
  acknowledgedOnUtc?: string | null;
  resolvedBy?: string | null;
  resolvedOnUtc?: string | null;
  resolutionNote?: string | null;
}

export interface OtaSupportActionRequest {
  reason?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  syncTypes?: string[];
  relatedEntityId?: string | null;
  reservationImportId?: string | null;
  bookingId?: string | null;
  externalReservationId?: string | null;
  credentialReference?: string | null;
}

export interface OtaSupportActionResult {
  otaSupportActionId: string;
  otaConnectionId: string;
  hotelId: string;
  actionType: string;
  actionStatus: string;
  message: string;
  resultJson?: string | null;
  createdOnUtc: string;
  completedOnUtc?: string | null;
}
