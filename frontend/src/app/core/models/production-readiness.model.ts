export interface ApiErrorDetail {
  code: string;
  field?: string | null;
}

export interface StandardApiErrorResponse {
  success: false;
  message: string;
  errors: ApiErrorDetail[];
  traceId: string;
}

export interface ProductionPagedResponse<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface ProductionPagedQuery {
  page?: number;
  pageSize?: number;
}

export interface AuditLogListQuery extends ProductionPagedQuery {
  hotelId?: string;
  userId?: string;
  customerAccountId?: string;
  entityName?: string;
  entityId?: string;
  actionType?: string;
  fromUtc?: string;
  toUtc?: string;
  search?: string;
}

export interface AuditLog {
  id: string;
  hotelId?: string | null;
  hotelName?: string | null;
  userId?: string | null;
  actorName?: string | null;
  customerAccountId?: string | null;
  entityName: string;
  entityId?: string | null;
  actionType: string;
  oldValueJson?: string | null;
  newValueJson?: string | null;
  ipAddress?: string | null;
  userAgent?: string | null;
  traceId?: string | null;
  createdOnUtc: string;
}

export interface ApiErrorLogListQuery extends ProductionPagedQuery {
  hotelId?: string;
  statusCode?: number;
  errorCode?: string;
  traceId?: string;
  fromUtc?: string;
  toUtc?: string;
  path?: string;
}

export interface ApiErrorLog {
  id: string;
  traceId: string;
  userId?: string | null;
  customerAccountId?: string | null;
  hotelId?: string | null;
  requestPath: string;
  httpMethod: string;
  statusCode: number;
  elapsedMs: number;
  errorCode?: string | null;
  errorMessage: string;
  exceptionType?: string | null;
  createdOnUtc: string;
}

export interface BackgroundJob {
  jobName: string;
  displayName: string;
  description?: string | null;
  scheduleExpression?: string | null;
  lastRunOnUtc?: string | null;
  nextRunOnUtc?: string | null;
  status: string;
  lastRunStatus?: string | null;
  lastHeartbeatOnUtc?: string | null;
  heartbeatStatus?: string | null;
  heartbeatMessage?: string | null;
  durationMs?: number | null;
  errorMessage?: string | null;
  isEnabled: boolean;
  canRunNow: boolean;
  canRetry: boolean;
  concurrencyPolicy: string;
  maxRetryCount: number;
}

export interface BackgroundJobRun {
  id: string;
  jobName: string;
  triggerType: string;
  triggeredByUserId?: string | null;
  startedOnUtc: string;
  completedOnUtc?: string | null;
  durationMs?: number | null;
  status: string;
  errorMessage?: string | null;
  traceId?: string | null;
  parentRunId?: string | null;
}

export interface BackgroundJobRunQuery extends ProductionPagedQuery {
  status?: string;
  fromUtc?: string;
  toUtc?: string;
}

export interface BackgroundJobActionRequest {
  reason?: string;
  failedRunId?: string;
}

export interface BackgroundJobEnabledRequest {
  isEnabled: boolean;
  reason?: string;
}

export interface HealthCheckComponent {
  name: string;
  status: string;
  elapsedMs?: number | null;
  message?: string | null;
}

export interface HealthCheckResponse {
  status: string;
  components: HealthCheckComponent[];
  checkedOnUtc: string;
  traceId?: string | null;
}

export interface FailedNotificationQuery extends ProductionPagedQuery {
  hotelId?: string;
  channel?: string;
  recipient?: string;
}

export interface FailedNotification {
  id: string;
  hotelId?: string | null;
  eventCode: string;
  channel: string;
  recipientAddress: string;
  queueStatus: string;
  attemptCount: number;
  maxAttempts: number;
  lastError?: string | null;
  scheduledOnUtc: string;
  lastAttemptOnUtc?: string | null;
}

export interface FailedPaymentQuery extends ProductionPagedQuery {
  hotelId?: string;
  dateFrom?: string;
  dateTo?: string;
}

export interface FailedPayment {
  paymentId: string;
  receiptNumber?: string | null;
  bookingNumber: string;
  guestName: string;
  paymentType: string;
  paymentDirection: string;
  paymentAmount: number;
  currencyCode: string;
  paymentStatus: string;
  paidOnUtc?: string | null;
  transactionReference?: string | null;
}

export interface SupportOperationRequest {
  hotelId?: string;
  entityName?: string;
  entityId?: string;
  reason?: string;
  idempotencyKey?: string;
}

export interface SupportOperationResponse {
  operationLogId: string;
  operationType: string;
  status: string;
  message?: string | null;
}

export interface SupportOperationLog {
  id: string;
  operationType: string;
  hotelId?: string | null;
  entityName?: string | null;
  entityId?: string | null;
  requestedByUserId: string;
  reason?: string | null;
  status: string;
  resultJson?: string | null;
  traceId?: string | null;
  createdOnUtc: string;
}

export interface ReadinessChecklistRunQuery {
  environmentName?: string;
  checklistType?: string;
  status?: string;
}

export interface ReadinessChecklistCreateRequest {
  environmentName: string;
  checklistType: string;
}

export interface ReadinessChecklistItemUpdateRequest {
  status: string;
  evidenceUrl?: string;
  notes?: string;
}

export interface ReadinessChecklistApprovalRequest {
  notes?: string;
}

export interface ReadinessChecklistRun {
  id: string;
  environmentName: string;
  checklistType: string;
  status: string;
  startedByUserId: string;
  startedOnUtc: string;
  completedOnUtc?: string | null;
  approvedByUserId?: string | null;
  approvedOnUtc?: string | null;
}

export interface ReadinessChecklistItem {
  id: string;
  runId: string;
  code: string;
  title: string;
  category: string;
  status: string;
  evidenceUrl?: string | null;
  notes?: string | null;
  updatedOnUtc?: string | null;
}
