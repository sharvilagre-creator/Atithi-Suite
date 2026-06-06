import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  CreateOtaGoLiveChecklistRequest,
  OtaApiResponse,
  OtaConnectionHealthSnapshot,
  OtaGoLiveChecklist,
  OtaGoLiveChecklistDetail,
  OtaListQuery,
  OtaMonitoringDashboard,
  OtaOperationalAlert,
  OtaPagedResult,
  OtaReadinessActionRequest,
  OtaReadinessValidationResult,
  OtaSupportActionRequest,
  OtaSupportActionResult,
  OtaTestScenario,
  OtaTestScenarioRun,
  RunOtaTestScenarioRequest,
} from '../models/ota-go-live-readiness.model';

@Injectable({ providedIn: 'root' })
export class OtaGoLiveReadinessService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/admin/ota';

  checklists(query: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaGoLiveChecklist>>(`${this.baseUrl}/go-live/checklists`, {
      params: toParams(query),
    });
  }

  checklist(checklistId: string) {
    return this.http.get<OtaGoLiveChecklistDetail>(`${this.baseUrl}/go-live/checklists/${checklistId}`);
  }

  createChecklist(request: CreateOtaGoLiveChecklistRequest) {
    return this.http.post<OtaApiResponse<OtaGoLiveChecklistDetail>>(
      `${this.baseUrl}/go-live/checklists`,
      normalize(request)
    );
  }

  runValidation(checklistId: string, request: OtaReadinessActionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaReadinessValidationResult>>(
      `${this.baseUrl}/go-live/checklists/${checklistId}/run-validation`,
      normalize(request)
    );
  }

  approve(checklistId: string, request: OtaReadinessActionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaGoLiveChecklistDetail>>(
      `${this.baseUrl}/go-live/checklists/${checklistId}/approve`,
      normalize(request)
    );
  }

  markLive(checklistId: string, request: OtaReadinessActionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaGoLiveChecklistDetail>>(
      `${this.baseUrl}/go-live/checklists/${checklistId}/mark-live`,
      normalize(request)
    );
  }

  suspend(checklistId: string, request: OtaReadinessActionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaGoLiveChecklistDetail>>(
      `${this.baseUrl}/go-live/checklists/${checklistId}/suspend`,
      normalize(request)
    );
  }

  disable(checklistId: string, request: OtaReadinessActionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaGoLiveChecklistDetail>>(
      `${this.baseUrl}/go-live/checklists/${checklistId}/disable`,
      normalize(request)
    );
  }

  scenarios(channelCode?: string | null, category?: string | null) {
    return this.http.get<OtaTestScenario[]>(`${this.baseUrl}/test-scenarios`, {
      params: toParams({ channelCode, category }),
    });
  }

  scenarioRuns(query: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaTestScenarioRun>>(`${this.baseUrl}/test-scenario-runs`, {
      params: toParams(query),
    });
  }

  runScenario(scenarioId: string, request: RunOtaTestScenarioRequest) {
    return this.http.post<OtaApiResponse<OtaTestScenarioRun>>(
      `${this.baseUrl}/test-scenarios/${scenarioId}/run`,
      normalize(request)
    );
  }

  health(query: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaConnectionHealthSnapshot>>(`${this.baseUrl}/health`, {
      params: toParams(query),
    });
  }

  healthDetail(connectionId: string) {
    return this.http.get<OtaConnectionHealthSnapshot>(`${this.baseUrl}/health/${connectionId}`);
  }

  captureHealth(connectionId: string) {
    return this.http.post<OtaConnectionHealthSnapshot>(`${this.baseUrl}/health/${connectionId}/capture`, {});
  }

  dashboard(hotelId?: string | null) {
    return this.http.get<OtaMonitoringDashboard>(`${this.baseUrl}/monitoring/dashboard`, {
      params: toParams({ hotelId }),
    });
  }

  alerts(query: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaOperationalAlert>>(`${this.baseUrl}/operational-alerts`, {
      params: toParams(query),
    });
  }

  acknowledgeAlert(alertId: string, request: OtaReadinessActionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaOperationalAlert>>(
      `${this.baseUrl}/operational-alerts/${alertId}/acknowledge`,
      normalize(request)
    );
  }

  resolveAlert(alertId: string, request: OtaReadinessActionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaOperationalAlert>>(
      `${this.baseUrl}/operational-alerts/${alertId}/resolve`,
      normalize(request)
    );
  }

  ignoreAlert(alertId: string, request: OtaReadinessActionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaOperationalAlert>>(
      `${this.baseUrl}/operational-alerts/${alertId}/ignore`,
      normalize(request)
    );
  }

  escalateAlert(alertId: string, request: OtaReadinessActionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaOperationalAlert>>(
      `${this.baseUrl}/operational-alerts/${alertId}/escalate`,
      normalize(request)
    );
  }

  testConnection(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'test-connection', request);
  }

  fullAriRefresh(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'full-ari-refresh', request);
  }

  retryFailedSyncs(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'retry-failed-syncs', request);
  }

  runReconciliation(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'run-reconciliation', request);
  }

  refreshToken(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'refresh-token', request);
  }

  retryBookingImport(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'retry-booking-import', request);
  }

  retryCancellationImport(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'retry-cancellation-import', request);
  }

  retryModification(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'retry-modification', request);
  }

  linkBooking(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'link-booking', request);
  }

  markIssueResolved(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'mark-issue-resolved', request);
  }

  ignoreIssue(connectionId: string, request: OtaSupportActionRequest = {}) {
    return this.support(connectionId, 'ignore-issue', request);
  }

  private support(connectionId: string, action: string, request: OtaSupportActionRequest) {
    return this.http.post<OtaApiResponse<OtaSupportActionResult>>(
      `${this.baseUrl}/support/${connectionId}/${action}`,
      normalize(request)
    );
  }
}

function toParams(query: object): HttpParams {
  let params = new HttpParams();
  Object.entries(query).forEach(([key, value]) => {
    if (value === undefined || value === null || value === '') {
      return;
    }

    params = params.set(key, String(value));
  });
  return params;
}

function normalize<T extends object>(value: T): T {
  return Object.fromEntries(Object.entries(value).filter(([, item]) => item !== undefined && item !== null && item !== '')) as T;
}
