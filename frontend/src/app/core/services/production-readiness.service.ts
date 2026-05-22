import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  ApiErrorLog,
  ApiErrorLogListQuery,
  AuditLog,
  AuditLogListQuery,
  BackgroundJob,
  BackgroundJobActionRequest,
  BackgroundJobEnabledRequest,
  BackgroundJobRun,
  BackgroundJobRunQuery,
  FailedNotification,
  FailedNotificationQuery,
  FailedPayment,
  FailedPaymentQuery,
  HealthCheckResponse,
  ProductionPagedQuery,
  ProductionPagedResponse,
  ReadinessChecklistApprovalRequest,
  ReadinessChecklistCreateRequest,
  ReadinessChecklistItem,
  ReadinessChecklistItemUpdateRequest,
  ReadinessChecklistRun,
  ReadinessChecklistRunQuery,
  StandardApiErrorResponse,
  SupportOperationLog,
  SupportOperationRequest,
  SupportOperationResponse,
} from '../models/production-readiness.model';

@Injectable({ providedIn: 'root' })
export class ProductionReadinessService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  listAuditLogs(query: Partial<AuditLogListQuery> = {}) {
    return this.http.get<ProductionPagedResponse<AuditLog>>(`${this.baseUrl}/system/audit-logs`, {
      params: toParams(query),
    });
  }

  getAuditLog(id: string) {
    return this.http.get<AuditLog>(`${this.baseUrl}/system/audit-logs/${id}`);
  }

  listErrorLogs(query: Partial<ApiErrorLogListQuery> = {}) {
    return this.http.get<ProductionPagedResponse<ApiErrorLog>>(`${this.baseUrl}/system/error-logs`, {
      params: toParams(query),
    });
  }

  getErrorLog(id: string) {
    return this.http.get<ApiErrorLog>(`${this.baseUrl}/system/error-logs/${id}`);
  }

  listBackgroundJobs() {
    return this.http.get<BackgroundJob[]>(`${this.baseUrl}/system/background-jobs`);
  }

  listBackgroundJobRuns(jobName: string, query: Partial<BackgroundJobRunQuery> = {}) {
    return this.http.get<ProductionPagedResponse<BackgroundJobRun>>(`${this.baseUrl}/system/background-jobs/${encodeURIComponent(jobName)}/runs`, {
      params: toParams(query),
    });
  }

  runBackgroundJobNow(jobName: string, request: BackgroundJobActionRequest = {}) {
    return this.http.post<BackgroundJobRun>(`${this.baseUrl}/system/background-jobs/${encodeURIComponent(jobName)}/run-now`, request);
  }

  retryBackgroundJob(jobName: string, request: BackgroundJobActionRequest = {}) {
    return this.http.post<BackgroundJobRun>(`${this.baseUrl}/system/background-jobs/${encodeURIComponent(jobName)}/retry`, request);
  }

  setBackgroundJobEnabled(jobName: string, request: BackgroundJobEnabledRequest) {
    return this.http.patch<BackgroundJob>(`${this.baseUrl}/system/background-jobs/${encodeURIComponent(jobName)}/enabled`, request);
  }

  getHealth() {
    return this.http.get<HealthCheckResponse>(`${this.baseUrl}/health`);
  }

  getReadiness() {
    return this.http.get<HealthCheckResponse>(`${this.baseUrl}/health/ready`);
  }

  getLiveness() {
    return this.http.get<HealthCheckResponse>(`${this.baseUrl}/health/live`);
  }

  getSystemHealth() {
    return this.http.get<HealthCheckResponse>(`${this.baseUrl}/system/health`);
  }

  listFailedNotifications(query: Partial<FailedNotificationQuery> = {}) {
    return this.http.get<ProductionPagedResponse<FailedNotification>>(`${this.baseUrl}/system/failed-notifications`, {
      params: toParams(query),
    });
  }

  retryFailedNotification(id: string, request: SupportOperationRequest = {}) {
    return this.http.post<SupportOperationResponse>(`${this.baseUrl}/system/failed-notifications/${id}/retry`, request);
  }

  listFailedPayments(query: Partial<FailedPaymentQuery> = {}) {
    return this.http.get<ProductionPagedResponse<FailedPayment>>(`${this.baseUrl}/system/failed-payments`, {
      params: toParams(query),
    });
  }

  retryFailedPayment(id: string, request: SupportOperationRequest = {}) {
    return this.http.post<SupportOperationResponse>(`${this.baseUrl}/system/failed-payments/${id}/retry`, request);
  }

  recordSupportOperation(operationType: string, request: SupportOperationRequest) {
    return this.http.post<SupportOperationResponse>(`${this.baseUrl}/system/support-operations/${encodeURIComponent(operationType)}`, request);
  }

  listSupportOperations(query: ProductionPagedQuery = {}) {
    return this.http.get<ProductionPagedResponse<SupportOperationLog>>(`${this.baseUrl}/system/support-operations`, {
      params: toParams(query),
    });
  }

  listReadinessChecklistRuns(query: Partial<ReadinessChecklistRunQuery> = {}) {
    return this.http.get<ReadinessChecklistRun[]>(`${this.baseUrl}/system/readiness-checklists`, {
      params: toParams(query),
    });
  }

  createReadinessChecklistRun(request: ReadinessChecklistCreateRequest) {
    return this.http.post<ReadinessChecklistRun>(`${this.baseUrl}/system/readiness-checklists`, request);
  }

  listReadinessChecklistItems(runId: string) {
    return this.http.get<ReadinessChecklistItem[]>(`${this.baseUrl}/system/readiness-checklists/${runId}/items`);
  }

  updateReadinessChecklistItem(runId: string, itemId: string, request: ReadinessChecklistItemUpdateRequest) {
    return this.http.patch<ReadinessChecklistItem>(`${this.baseUrl}/system/readiness-checklists/${runId}/items/${itemId}`, request);
  }

  approveReadinessChecklistRun(runId: string, request: ReadinessChecklistApprovalRequest = {}) {
    return this.http.post<ReadinessChecklistRun>(`${this.baseUrl}/system/readiness-checklists/${runId}/approve`, request);
  }

  parseStandardError(error: unknown): StandardApiErrorResponse | null {
    if (!error || typeof error !== 'object') return null;
    const candidate = 'error' in error ? (error as { error?: unknown }).error : error;
    if (!candidate || typeof candidate !== 'object') return null;
    const body = candidate as Partial<StandardApiErrorResponse>;
    return body.success === false && typeof body.message === 'string' && typeof body.traceId === 'string'
      ? (body as StandardApiErrorResponse)
      : null;
  }

  standardErrorMessage(error: unknown, fallback = 'Request failed.'): string {
    const standard = this.parseStandardError(error);
    if (!standard) return fallback;

    const message = redactSensitiveText(standard.message.trim() || fallback);
    const traceId = redactSensitiveText(standard.traceId.trim());
    return traceId ? `${message} Trace ID: ${traceId}` : message;
  }
}

function toParams(query: object) {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(query)) {
    if (value === undefined || value === null || value === '') continue;
    params = params.set(key, String(typeof value === 'string' ? value.trim() : value));
  }
  return params;
}

function redactSensitiveText(value: string) {
  return value
    .replace(/\b(Bearer\s+)[A-Za-z0-9._~+/=-]+/gi, '$1[redacted]')
    .replace(/\b(password|token|secret|otp|api[-_]?key|authorization)=([^&\s]+)/gi, '$1=[redacted]');
}
