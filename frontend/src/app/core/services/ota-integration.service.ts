import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  AgodaBookingPullRequest,
  AgodaBookingPullResponse,
  AgodaConnectionSettingsRequest,
  AgodaConnectionSettingsResponse,
  AgodaHealthPage,
  AgodaProductFetchRequest,
  AgodaProductFetchResponse,
  AgodaTokenRefreshRequest,
  AgodaTokenStatusResponse,
  ExpediaConnectionSettingsRequest,
  ExpediaConnectionSettingsResponse,
  ExpediaHealthPage,
  ExpediaProductFetchRequest,
  ExpediaProductFetchResponse,
  ExpediaReservationConfirmationRequest,
  ExpediaReservationConfirmationResponse,
  ExpediaReservationPullRequest,
  ExpediaReservationPullResponse,
  GoMmtAriSyncRequest,
  GoMmtAriSyncResponse,
  GoMmtBookingPullRequest,
  GoMmtBookingPullResponse,
  GoMmtConnectionSettingsRequest,
  GoMmtConnectionSettingsResponse,
  GoMmtHealthPage,
  GoMmtInvoiceUploadPage,
  GoMmtInvoiceUploadRecord,
  GoMmtInvoiceUploadRequest,
  GoMmtPaymentPullRequest,
  GoMmtPaymentPullResponse,
  GoMmtProductFetchRequest,
  GoMmtProductFetchResponse,
  GoMmtSettlementPage,
  GoMmtSettlementReconcileRequest,
  GoMmtSettlementRecord,
  GoMmtTokenValidationRequest,
  GoMmtTokenValidationResponse,
  OtaApiResponse,
  OtaAriFullRefreshRequest,
  OtaAriMatrixQuery,
  OtaAriMatrixRow,
  OtaAriReconciliationRequest,
  OtaAriRetryRequest,
  OtaAriSettingsRequest,
  OtaAriSettingsResponse,
  OtaAriSyncQueued,
  OtaAriSyncRequest,
  OtaAriValidationError,
  OtaAriValidationResolutionRequest,
  OtaChannel,
  OtaConnection,
  OtaConnectionSaveRequest,
  OtaDashboardSummary,
  OtaErrorLog,
  OtaErrorResolutionRequest,
  OtaListQuery,
  OtaModificationApplyRequest,
  OtaModificationApplyResult,
  OtaModificationDecisionRequest,
  OtaModificationQuery,
  OtaModificationReportRow,
  OtaModificationReviewDetail,
  OtaModificationReviewSummary,
  OtaModificationSettingsRequest,
  OtaModificationSettingsResponse,
  OtaModificationValidationResult,
  OtaNeedsReviewResolutionRequest,
  OtaNeedsReviewItem,
  OtaPagedResult,
  OtaProviderTestConnectionResult,
  OtaRateMappingBatchRequest,
  OtaRatePlanMapping,
  OtaReconciliationRun,
  OtaReconciliationRunRequest,
  OtaReservationImport,
  OtaRoomMappingBatchRequest,
  OtaRoomTypeMapping,
  OtaSyncLog,
  OtaSyncQueueItem,
} from '../models/ota-integration.model';

@Injectable({ providedIn: 'root' })
export class OtaIntegrationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/admin/ota';
  private readonly ariUrl = `${this.baseUrl}/ari-sync`;

  channels() {
    return this.http.get<OtaChannel[]>(`${this.baseUrl}/channels`);
  }

  connections(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaConnection>>(`${this.baseUrl}/connections`, {
      params: toParams(filter),
    });
  }

  createConnection(request: OtaConnectionSaveRequest) {
    return this.http.post<OtaApiResponse<OtaConnection>>(`${this.baseUrl}/connections`, normalize(request));
  }

  connection(connectionId: string) {
    return this.http.get<OtaConnection>(`${this.baseUrl}/connections/${connectionId}`);
  }

  updateConnection(connectionId: string, request: OtaConnectionSaveRequest) {
    return this.http.put<OtaApiResponse<OtaConnection>>(
      `${this.baseUrl}/connections/${connectionId}`,
      normalize(request)
    );
  }

  testConnection(connectionId: string) {
    return this.http.post<OtaProviderTestConnectionResult>(`${this.baseUrl}/connections/${connectionId}/test`, {});
  }

  agodaSettings(connectionId: string) {
    return this.http.get<AgodaConnectionSettingsResponse>(`${this.baseUrl}/connections/${connectionId}/agoda-settings`);
  }

  updateAgodaSettings(connectionId: string, request: AgodaConnectionSettingsRequest) {
    return this.http.put<OtaApiResponse<AgodaConnectionSettingsResponse>>(
      `${this.baseUrl}/connections/${connectionId}/agoda-settings`,
      normalize(request)
    );
  }

  refreshAgodaToken(connectionId: string, request: AgodaTokenRefreshRequest = {}) {
    return this.http.post<OtaApiResponse<AgodaTokenStatusResponse>>(
      `${this.baseUrl}/connections/${connectionId}/agoda-token/refresh`,
      normalize(request)
    );
  }

  fetchAgodaProducts(connectionId: string, request: AgodaProductFetchRequest = { refreshFromProvider: true }) {
    return this.http.post<OtaApiResponse<AgodaProductFetchResponse>>(
      `${this.baseUrl}/connections/${connectionId}/agoda-products/fetch`,
      normalize(request)
    );
  }

  pullAgodaBookings(connectionId: string, request: AgodaBookingPullRequest) {
    return this.http.post<OtaApiResponse<AgodaBookingPullResponse>>(
      `${this.baseUrl}/connections/${connectionId}/agoda-bookings/pull`,
      normalize(request)
    );
  }

  expediaSettings(connectionId: string) {
    return this.http.get<ExpediaConnectionSettingsResponse>(`${this.baseUrl}/connections/${connectionId}/expedia-settings`);
  }

  updateExpediaSettings(connectionId: string, request: ExpediaConnectionSettingsRequest) {
    return this.http.put<OtaApiResponse<ExpediaConnectionSettingsResponse>>(
      `${this.baseUrl}/connections/${connectionId}/expedia-settings`,
      normalize(request)
    );
  }

  fetchExpediaProducts(connectionId: string, request: ExpediaProductFetchRequest = { refreshFromProvider: true }) {
    return this.http.post<OtaApiResponse<ExpediaProductFetchResponse>>(
      `${this.baseUrl}/connections/${connectionId}/expedia-products/fetch`,
      normalize(request)
    );
  }

  pullExpediaReservations(connectionId: string, request: ExpediaReservationPullRequest) {
    return this.http.post<OtaApiResponse<ExpediaReservationPullResponse>>(
      `${this.baseUrl}/connections/${connectionId}/expedia-reservations/pull`,
      normalize(request)
    );
  }

  confirmExpediaReservation(importId: string, request: ExpediaReservationConfirmationRequest = { confirmationStatus: 'Confirmed' }) {
    return this.http.post<OtaApiResponse<ExpediaReservationConfirmationResponse>>(
      `${this.baseUrl}/reservation-imports/${importId}/expedia-confirmation`,
      normalize(request)
    );
  }

  goMmtSettings(connectionId: string) {
    return this.http.get<GoMmtConnectionSettingsResponse>(`${this.baseUrl}/connections/${connectionId}/go-mmt-settings`);
  }

  updateGoMmtSettings(connectionId: string, request: GoMmtConnectionSettingsRequest) {
    return this.http.put<OtaApiResponse<GoMmtConnectionSettingsResponse>>(
      `${this.baseUrl}/connections/${connectionId}/go-mmt-settings`,
      normalize(request)
    );
  }

  validateGoMmtToken(connectionId: string, request: GoMmtTokenValidationRequest = {}) {
    return this.http.post<OtaApiResponse<GoMmtTokenValidationResponse>>(
      `${this.baseUrl}/connections/${connectionId}/go-mmt-token/validate`,
      normalize(request)
    );
  }

  fetchGoMmtProducts(connectionId: string, request: GoMmtProductFetchRequest = { refreshFromProvider: true }) {
    return this.http.post<OtaApiResponse<GoMmtProductFetchResponse>>(
      `${this.baseUrl}/connections/${connectionId}/go-mmt-products/fetch`,
      normalize(request)
    );
  }

  syncGoMmtAri(connectionId: string, request: GoMmtAriSyncRequest) {
    return this.http.post<OtaApiResponse<GoMmtAriSyncResponse>>(
      `${this.baseUrl}/connections/${connectionId}/go-mmt-ari/sync`,
      normalize(request)
    );
  }

  pullGoMmtBookings(connectionId: string, request: GoMmtBookingPullRequest) {
    return this.http.post<OtaApiResponse<GoMmtBookingPullResponse>>(
      `${this.baseUrl}/connections/${connectionId}/go-mmt-bookings/pull`,
      normalize(request)
    );
  }

  pullGoMmtPayments(connectionId: string, request: GoMmtPaymentPullRequest) {
    return this.http.post<OtaApiResponse<GoMmtPaymentPullResponse>>(
      `${this.baseUrl}/connections/${connectionId}/go-mmt-payments/pull`,
      normalize(request)
    );
  }

  ariSettings(connectionId: string) {
    return this.http.get<OtaAriSettingsResponse>(`${this.baseUrl}/connections/${connectionId}/ari-settings`);
  }

  updateAriSettings(connectionId: string, request: OtaAriSettingsRequest) {
    return this.http.put<OtaApiResponse<OtaAriSettingsResponse>>(
      `${this.baseUrl}/connections/${connectionId}/ari-settings`,
      normalize(request)
    );
  }

  modificationSettings(connectionId: string) {
    return this.http.get<OtaModificationSettingsResponse>(`${this.baseUrl}/connections/${connectionId}/modification-settings`);
  }

  updateModificationSettings(connectionId: string, request: OtaModificationSettingsRequest) {
    return this.http.put<OtaApiResponse<OtaModificationSettingsResponse>>(
      `${this.baseUrl}/connections/${connectionId}/modification-settings`,
      normalize(request)
    );
  }

  roomMappings(connectionId: string) {
    return this.http.get<OtaRoomTypeMapping[]>(`${this.baseUrl}/connections/${connectionId}/room-mappings`);
  }

  saveRoomMappings(connectionId: string, request: OtaRoomMappingBatchRequest) {
    return this.http.put<OtaApiResponse<OtaRoomTypeMapping[]>>(
      `${this.baseUrl}/connections/${connectionId}/room-mappings`,
      normalize(request)
    );
  }

  rateMappings(connectionId: string) {
    return this.http.get<OtaRatePlanMapping[]>(`${this.baseUrl}/connections/${connectionId}/rate-mappings`);
  }

  saveRateMappings(connectionId: string, request: OtaRateMappingBatchRequest) {
    return this.http.put<OtaApiResponse<OtaRatePlanMapping[]>>(
      `${this.baseUrl}/connections/${connectionId}/rate-mappings`,
      normalize(request)
    );
  }

  queueAriSync(connectionId: string, request: OtaAriSyncRequest) {
    return this.http.post<OtaApiResponse<OtaAriSyncQueued>>(
      `${this.baseUrl}/connections/${connectionId}/sync/ari`,
      normalize(request)
    );
  }

  queueAriFullRefresh(connectionId: string, request: OtaAriFullRefreshRequest) {
    return this.http.post<OtaApiResponse<OtaAriSyncQueued>>(
      `${this.baseUrl}/connections/${connectionId}/sync/full-refresh`,
      normalize(request)
    );
  }

  ariSyncQueue(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaSyncQueueItem>>(`${this.ariUrl}/queue`, {
      params: toParams(filter),
    });
  }

  ariSyncQueueItem(queueId: string) {
    return this.http.get<OtaSyncQueueItem>(`${this.ariUrl}/queue/${queueId}`);
  }

  retryAriSync(queueId: string, request: OtaAriRetryRequest = {}) {
    return this.http.post<OtaApiResponse<OtaSyncQueueItem>>(`${this.ariUrl}/queue/${queueId}/retry`, normalize(request));
  }

  cancelAriSync(queueId: string) {
    return this.http.post<OtaApiResponse<OtaSyncQueueItem>>(`${this.ariUrl}/queue/${queueId}/cancel`, {});
  }

  ariSyncLogs(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaSyncLog>>(`${this.ariUrl}/logs`, {
      params: toParams(filter),
    });
  }

  ariValidationErrors(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaAriValidationError>>(`${this.ariUrl}/validation-errors`, {
      params: toParams(filter),
    });
  }

  resolveAriValidationError(validationErrorId: string, request: OtaAriValidationResolutionRequest) {
    return this.http.post<OtaAriValidationError>(
      `${this.ariUrl}/validation-errors/${validationErrorId}/resolve`,
      normalize(request)
    );
  }

  ariMatrix(query: OtaAriMatrixQuery) {
    return this.http.get<OtaAriMatrixRow[]>(`${this.ariUrl}/matrix`, {
      params: toParams(query),
    });
  }

  createAriReconciliationRun(request: OtaAriReconciliationRequest) {
    return this.http.post<OtaApiResponse<OtaReconciliationRun>>(`${this.ariUrl}/reconciliation-runs`, normalize(request));
  }

  syncQueue(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaSyncQueueItem>>(`${this.baseUrl}/sync-queue`, {
      params: toParams(filter),
    });
  }

  retrySync(queueId: string) {
    return this.http.post<OtaApiResponse<OtaSyncQueueItem>>(`${this.baseUrl}/sync-queue/${queueId}/retry`, {});
  }

  syncLogs(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaSyncLog>>(`${this.baseUrl}/sync-logs`, {
      params: toParams(filter),
    });
  }

  reservationImports(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaReservationImport>>(`${this.baseUrl}/reservation-imports`, {
      params: toParams(filter),
    });
  }

  reservationImport(importId: string) {
    return this.http.get<OtaReservationImport>(`${this.baseUrl}/reservation-imports/${importId}`);
  }

  retryReservationImport(importId: string) {
    return this.http.post<OtaApiResponse<OtaReservationImport>>(`${this.baseUrl}/reservation-imports/${importId}/retry`, {});
  }

  resolveReservationImport(importId: string, request: OtaNeedsReviewResolutionRequest) {
    return this.http.post<OtaApiResponse<OtaReservationImport>>(
      `${this.baseUrl}/reservation-imports/${importId}/resolve`,
      normalize(request)
    );
  }

  modifications(filter: OtaModificationQuery = {}) {
    return this.http.get<OtaPagedResult<OtaModificationReviewSummary>>(`${this.baseUrl}/modifications`, {
      params: toParams(filter),
    });
  }

  modification(reviewId: string, includeRawPayload = false) {
    return this.http.get<OtaModificationReviewDetail>(`${this.baseUrl}/modifications/${reviewId}`, {
      params: toParams({ includeRawPayload }),
    });
  }

  validateModification(reviewId: string) {
    return this.http.post<OtaApiResponse<OtaModificationValidationResult>>(
      `${this.baseUrl}/modifications/${reviewId}/validate`,
      {}
    );
  }

  approveModification(reviewId: string, request: OtaModificationDecisionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaModificationReviewDetail>>(
      `${this.baseUrl}/modifications/${reviewId}/approve`,
      normalize(request)
    );
  }

  applyModification(reviewId: string, request: OtaModificationApplyRequest = {}) {
    return this.http.post<OtaApiResponse<OtaModificationApplyResult>>(
      `${this.baseUrl}/modifications/${reviewId}/apply`,
      normalize(request)
    );
  }

  rejectModification(reviewId: string, request: OtaModificationDecisionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaModificationReviewDetail>>(
      `${this.baseUrl}/modifications/${reviewId}/reject`,
      normalize(request)
    );
  }

  ignoreModification(reviewId: string, request: OtaModificationDecisionRequest = {}) {
    return this.http.post<OtaApiResponse<OtaModificationReviewDetail>>(
      `${this.baseUrl}/modifications/${reviewId}/ignore`,
      normalize(request)
    );
  }

  retryModification(reviewId: string) {
    return this.http.post<OtaApiResponse<OtaModificationReviewDetail>>(`${this.baseUrl}/modifications/${reviewId}/retry`, {});
  }

  needsReview(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaNeedsReviewItem>>(`${this.baseUrl}/needs-review`, {
      params: toParams(filter),
    });
  }

  resolveNeedsReview(needsReviewItemId: string, request: OtaNeedsReviewResolutionRequest) {
    return this.http.post<OtaApiResponse<OtaNeedsReviewItem>>(
      `${this.baseUrl}/needs-review/${needsReviewItemId}/resolve`,
      normalize(request)
    );
  }

  dashboard(hotelId?: string | null) {
    return this.http.get<OtaDashboardSummary>(`${this.baseUrl}/dashboard`, {
      params: toParams({ hotelId }),
    });
  }

  agodaHealth(filter: OtaListQuery = {}) {
    return this.http.get<AgodaHealthPage>(`${this.baseUrl}/agoda/health`, {
      params: toParams(filter),
    });
  }

  expediaHealth(filter: OtaListQuery = {}) {
    return this.http.get<ExpediaHealthPage>(`${this.baseUrl}/expedia/health`, {
      params: toParams(filter),
    });
  }

  goMmtHealth(filter: OtaListQuery = {}) {
    return this.http.get<GoMmtHealthPage>(`${this.baseUrl}/go-mmt/health`, {
      params: toParams(filter),
    });
  }

  goMmtSettlements(filter: OtaListQuery = {}) {
    return this.http.get<GoMmtSettlementPage>(`${this.baseUrl}/go-mmt/settlements`, {
      params: toParams(filter),
    });
  }

  reconcileGoMmtSettlement(settlementRecordId: string, request: GoMmtSettlementReconcileRequest) {
    return this.http.post<OtaApiResponse<GoMmtSettlementRecord>>(
      `${this.baseUrl}/go-mmt/settlements/${settlementRecordId}/reconcile`,
      normalize(request)
    );
  }

  goMmtInvoiceUploads(filter: OtaListQuery = {}) {
    return this.http.get<GoMmtInvoiceUploadPage>(`${this.baseUrl}/go-mmt/invoice-uploads`, {
      params: toParams(filter),
    });
  }

  uploadGoMmtInvoice(invoiceUploadRecordId: string, request: GoMmtInvoiceUploadRequest) {
    return this.http.post<OtaApiResponse<GoMmtInvoiceUploadRecord>>(
      `${this.baseUrl}/go-mmt/invoice-uploads/${invoiceUploadRecordId}/upload`,
      normalize(request)
    );
  }

  errorCenter(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaErrorLog>>(`${this.baseUrl}/error-center`, {
      params: toParams(filter),
    });
  }

  modificationReport(filter: OtaModificationQuery = {}) {
    return this.http.get<OtaPagedResult<OtaModificationReportRow>>(`${this.baseUrl}/reports/ota-modifications`, {
      params: toParams(filter),
    });
  }

  error(errorId: string) {
    return this.http.get<OtaErrorLog>(`${this.baseUrl}/errors/${errorId}`);
  }

  resolveError(errorId: string, request: OtaErrorResolutionRequest) {
    return this.http.post<OtaApiResponse<OtaErrorLog>>(`${this.baseUrl}/errors/${errorId}/resolve`, normalize(request));
  }

  reconciliationRuns(filter: OtaListQuery = {}) {
    return this.http.get<OtaPagedResult<OtaReconciliationRun>>(`${this.baseUrl}/reconciliation-runs`, {
      params: toParams(filter),
    });
  }

  createReconciliationRun(request: OtaReconciliationRunRequest) {
    return this.http.post<OtaApiResponse<OtaReconciliationRun>>(`${this.baseUrl}/reconciliation-runs`, normalize(request));
  }
}

function toParams(filter: object) {
  let params = new HttpParams();
  Object.entries(filter).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, `${value}`.trim());
    }
  });
  return params;
}

function normalize<T extends object>(payload: T): T {
  return Object.fromEntries(
    Object.entries(payload).map(([key, value]) => [key, typeof value === 'string' ? value.trim() : value])
  ) as T;
}
