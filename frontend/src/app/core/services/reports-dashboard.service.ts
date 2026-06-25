import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map } from 'rxjs/operators';
import type {
  DashboardDateRangeQuery,
  FrontDeskDashboardQuery,
  FrontDeskDashboardResponse,
  HousekeepingDashboardSummaryResponse,
  MaintenanceDashboardSummaryResponse,
  ManagementDashboardResponse,
  ReportDefinitionsQuery,
  ReportDefinition,
  ReportExportRequest,
  ReportExportResponse,
  ReportQuery,
  ReportResult,
  RevenueDashboardResponse,
} from '../models/reports-dashboard.model';
import { normalizeMojibakePayload } from '../text/mojibake.util';

@Injectable({ providedIn: 'root' })
export class ReportsDashboardService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  managementDashboard(hotelId: string, query: DashboardDateRangeQuery = {}) {
    return this.http
      .get<ManagementDashboardResponse>(`${this.baseUrl}/hotels/${hotelId}/dashboard/management`, {
        params: toParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  frontDeskDashboard(hotelId: string, query: FrontDeskDashboardQuery = {}) {
    return this.http
      .get<FrontDeskDashboardResponse>(`${this.baseUrl}/hotels/${hotelId}/dashboard/front-desk`, {
        params: toParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  revenueDashboard(hotelId: string, query: DashboardDateRangeQuery = {}) {
    return this.http
      .get<RevenueDashboardResponse>(`${this.baseUrl}/hotels/${hotelId}/dashboard/revenue`, {
        params: toParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  housekeepingSummary(hotelId: string, query: FrontDeskDashboardQuery = {}) {
    return this.http
      .get<HousekeepingDashboardSummaryResponse>(`${this.baseUrl}/hotels/${hotelId}/dashboard/housekeeping-summary`, {
        params: toParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  maintenanceSummary(hotelId: string, query: FrontDeskDashboardQuery = {}) {
    return this.http
      .get<MaintenanceDashboardSummaryResponse>(`${this.baseUrl}/hotels/${hotelId}/dashboard/maintenance-summary`, {
        params: toParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  definitions(query: ReportDefinitionsQuery = {}) {
    return this.http
      .get<ReportDefinition[]>(`${this.baseUrl}/reports/definitions`, {
        params: toParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  report(reportCode: string, query: ReportQuery = {}) {
    return this.http
      .get<ReportResult>(`${this.baseUrl}/reports/${reportCode}`, {
        params: toParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  export(reportCode: string, request: ReportExportRequest) {
    return this.http
      .post<ReportExportResponse>(`${this.baseUrl}/reports/${reportCode}/export`, normalizeExport(request))
      .pipe(map(normalizeMojibakePayload));
  }
}

function toParams(query: object) {
  let params = new HttpParams();
  Object.entries(query).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, `${value}`.trim());
    }
  });
  return params;
}

function normalizeExport(request: ReportExportRequest): ReportExportRequest {
  return {
    ...request,
    exportFormat: request.exportFormat,
    filters: request.filters ? normalizeQuery(request.filters) : null,
  };
}

function normalizeQuery(query: ReportQuery): ReportQuery {
  return Object.entries(query).reduce((result, [key, value]) => {
    result[key as keyof ReportQuery] = typeof value === 'string' ? value.trim() as never : value as never;
    return result;
  }, { ...query });
}
