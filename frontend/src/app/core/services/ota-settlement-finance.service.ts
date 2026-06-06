import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  OtaSettlementAcceptDifferenceRequest,
  OtaSettlementAccountingPosting,
  OtaSettlementActionRequest,
  OtaSettlementApiResponse,
  OtaSettlementAutoMatchResult,
  OtaSettlementBankMatch,
  OtaSettlementBankMatchRequest,
  OtaSettlementBatch,
  OtaSettlementBatchDetail,
  OtaSettlementBatchRequest,
  OtaSettlementDashboard,
  OtaSettlementDispute,
  OtaSettlementDisputeRequest,
  OtaSettlementDisputeUpdateRequest,
  OtaSettlementImportResult,
  OtaSettlementLine,
  OtaSettlementLineDetail,
  OtaSettlementListQuery,
  OtaSettlementManualBankMatchRequest,
  OtaSettlementManualMatchRequest,
  OtaSettlementPagedResult,
  OtaSettlementPostAccountingRequest,
  OtaSettlementSummaryReport,
  OtaSettlementUnmatchRequest,
  OtaSettlementValidationResult,
} from '../models/ota-settlement-finance.model';

@Injectable({ providedIn: 'root' })
export class OtaSettlementFinanceService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/admin/ota/settlements';

  dashboard(query: OtaSettlementListQuery = {}) {
    return this.http.get<OtaSettlementDashboard>(`${this.baseUrl}/dashboard`, { params: toParams(query) });
  }

  batches(query: OtaSettlementListQuery = {}) {
    return this.http.get<OtaSettlementPagedResult<OtaSettlementBatch>>(`${this.baseUrl}/batches`, {
      params: toParams(query),
    });
  }

  batch(batchId: string) {
    return this.http.get<OtaSettlementBatchDetail>(`${this.baseUrl}/batches/${batchId}`);
  }

  createBatch(request: OtaSettlementBatchRequest) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementBatchDetail>>(
      `${this.baseUrl}/batches`,
      normalize(request)
    );
  }

  updateBatch(batchId: string, request: OtaSettlementBatchRequest) {
    return this.http.put<OtaSettlementApiResponse<OtaSettlementBatchDetail>>(
      `${this.baseUrl}/batches/${batchId}`,
      normalize(request)
    );
  }

  validateBatch(batchId: string) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementValidationResult>>(
      `${this.baseUrl}/batches/${batchId}/validate`,
      {}
    );
  }

  autoMatch(batchId: string, request: OtaSettlementActionRequest = {}) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementAutoMatchResult>>(
      `${this.baseUrl}/batches/${batchId}/auto-match`,
      normalize(request)
    );
  }

  markReady(batchId: string, request: OtaSettlementActionRequest = {}) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementBatchDetail>>(
      `${this.baseUrl}/batches/${batchId}/mark-ready`,
      normalize(request)
    );
  }

  bankMatch(batchId: string, request: OtaSettlementBankMatchRequest) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementBankMatch>>(
      `${this.baseUrl}/batches/${batchId}/bank-match`,
      normalize(request)
    );
  }

  manualBankMatch(batchId: string, request: OtaSettlementManualBankMatchRequest) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementBankMatch>>(
      `${this.baseUrl}/batches/${batchId}/manual-bank-match`,
      normalize(request)
    );
  }

  postAccounting(batchId: string, request: OtaSettlementPostAccountingRequest) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementAccountingPosting>>(
      `${this.baseUrl}/batches/${batchId}/post-accounting`,
      normalize(request)
    );
  }

  closeBatch(batchId: string, request: OtaSettlementActionRequest = {}) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementBatchDetail>>(
      `${this.baseUrl}/batches/${batchId}/close`,
      normalize(request)
    );
  }

  importFile(request: OtaSettlementBatchRequest & { file: File; fileHash?: string | null; hasHeaderRow?: boolean }) {
    const form = new FormData();
    appendForm(form, normalize(request));
    form.set('file', request.file);
    return this.http.post<OtaSettlementApiResponse<OtaSettlementImportResult>>(`${this.baseUrl}/import-file`, form);
  }

  lines(query: OtaSettlementListQuery = {}) {
    return this.http.get<OtaSettlementPagedResult<OtaSettlementLine>>(`${this.baseUrl}/lines`, {
      params: toParams(query),
    });
  }

  line(lineId: string, includeRawPayload = false) {
    return this.http.get<OtaSettlementLineDetail>(`${this.baseUrl}/lines/${lineId}`, {
      params: toParams({ includeRawPayload }),
    });
  }

  matchLine(lineId: string, request: OtaSettlementManualMatchRequest) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementLineDetail>>(
      `${this.baseUrl}/lines/${lineId}/match`,
      normalize(request)
    );
  }

  unmatchLine(lineId: string, request: OtaSettlementUnmatchRequest) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementLineDetail>>(
      `${this.baseUrl}/lines/${lineId}/unmatch`,
      normalize(request)
    );
  }

  acceptDifference(lineId: string, request: OtaSettlementAcceptDifferenceRequest) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementLineDetail>>(
      `${this.baseUrl}/lines/${lineId}/accept-difference`,
      normalize(request)
    );
  }

  disputes(query: OtaSettlementListQuery = {}) {
    return this.http.get<OtaSettlementPagedResult<OtaSettlementDispute>>(`${this.baseUrl}/disputes`, {
      params: toParams(query),
    });
  }

  createDispute(request: OtaSettlementDisputeRequest) {
    return this.http.post<OtaSettlementApiResponse<OtaSettlementDispute>>(`${this.baseUrl}/disputes`, normalize(request));
  }

  updateDispute(disputeId: string, request: OtaSettlementDisputeUpdateRequest) {
    return this.http.put<OtaSettlementApiResponse<OtaSettlementDispute>>(
      `${this.baseUrl}/disputes/${disputeId}`,
      normalize(request)
    );
  }

  summaryReport(query: OtaSettlementListQuery = {}) {
    return this.http.get<OtaSettlementSummaryReport>(`${this.baseUrl}/reports/summary`, {
      params: toParams(query),
    });
  }

  unmatchedReport(query: OtaSettlementListQuery = {}) {
    return this.http.get<OtaSettlementPagedResult<OtaSettlementLine>>(`${this.baseUrl}/reports/unmatched`, {
      params: toParams(query),
    });
  }
}

function toParams(query: object): HttpParams {
  let params = new HttpParams();
  Object.entries(query).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, String(value));
    }
  });
  return params;
}

function normalize<T extends object>(value: T): T {
  return Object.fromEntries(
    Object.entries(value).filter(([, item]) => item !== undefined && item !== null && item !== '')
  ) as T;
}

function appendForm(form: FormData, value: object) {
  Object.entries(value).forEach(([key, item]) => {
    if (key === 'file' || item === undefined || item === null || item === '') {
      return;
    }

    form.set(key, String(item));
  });
}
