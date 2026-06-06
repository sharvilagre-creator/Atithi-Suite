export interface OtaPagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface OtaApiResponse<T> {
  success: boolean;
  message: string;
  data?: T | null;
}

export interface OtaListQuery {
  hotelId?: string | null;
  connectionId?: string | null;
  otaChannelId?: number | null;
  channelCode?: string | null;
  brandCode?: string | null;
  status?: string | null;
  search?: string | null;
  paymentCollectType?: string | null;
  paymentStatus?: string | null;
  invoiceStatus?: string | null;
  dateFrom?: string | null;
  dateTo?: string | null;
  page?: number;
  pageSize?: number;
}

export interface OtaChannel {
  otaChannelId: number;
  channelCode: string;
  channelName: string;
  providerType: string;
  supportsAriSync: boolean;
  supportsReservationImport: boolean;
  supportsWebhook: boolean;
  supportsContentSync: boolean;
  certificationStatus: string;
  displayOrder: number;
  status: string;
}

export interface OtaConnection {
  otaConnectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  channelName: string;
  externalHotelCode: string;
  environment: 'Sandbox' | 'Production' | string;
  connectionName: string;
  credentialReference?: string | null;
  webhookSecretReference?: string | null;
  certificateReference?: string | null;
  providerMode?: AgodaProviderMode | string | null;
  apiBaseUrl?: string | null;
  oauthClientIdReference?: string | null;
  oauthClientSecretReference?: string | null;
  accessTokenCacheKey?: string | null;
  accessTokenExpiresOnUtc?: string | null;
  agodaApiVersion?: AgodaApiVersion | string | null;
  whitelistedIpNotes?: string | null;
  maxRequestsPerHour?: number | null;
  maxRequestsPerDay?: number | null;
  bookingPollingIntervalMinutes?: number | null;
  ariBatchSizeLimitBytes?: number | null;
  autoConfirmOtaBookings: boolean;
  autoApplyOtaModifications: boolean;
  autoCancelOnOtaCancellation: boolean;
  isAriSyncEnabled: boolean;
  isReservationImportEnabled: boolean;
  autoApplyLowRiskModifications: boolean;
  autoApplyMediumRiskModifications: boolean;
  autoApplyHighRiskModifications: boolean;
  modificationPriceToleranceAmount?: number | null;
  modificationPriceTolerancePercentage?: number | null;
  requireApprovalForDateChange: boolean;
  requireApprovalForRoomTypeChange: boolean;
  requireApprovalForPriceChange: boolean;
  requireApprovalForCheckedInBooking: boolean;
  retryMaxAttempts: number;
  status: string;
  lastSuccessfulSyncOnUtc?: string | null;
  lastSuccessfulImportOnUtc?: string | null;
  createdOnUtc: string;
  modifiedOnUtc?: string | null;
}

export interface OtaConnectionSaveRequest {
  hotelId: string;
  otaChannelId: number;
  externalHotelCode: string;
  environment: 'Sandbox' | 'Production' | string;
  connectionName?: string | null;
  credentialReference: string;
  webhookSecretReference?: string | null;
  certificateReference?: string | null;
  autoConfirmOtaBookings: boolean;
  autoApplyOtaModifications: boolean;
  autoCancelOnOtaCancellation: boolean;
  isAriSyncEnabled: boolean;
  isReservationImportEnabled: boolean;
  autoApplyLowRiskModifications: boolean;
  autoApplyMediumRiskModifications: boolean;
  autoApplyHighRiskModifications: boolean;
  modificationPriceToleranceAmount?: number | null;
  modificationPriceTolerancePercentage?: number | null;
  requireApprovalForDateChange: boolean;
  requireApprovalForRoomTypeChange: boolean;
  requireApprovalForPriceChange: boolean;
  requireApprovalForCheckedInBooking: boolean;
  retryMaxAttempts?: number;
  status: string;
  rowVersion?: string | null;
}

export interface OtaProviderTestConnectionResult {
  success: boolean;
  status: string;
  message: string;
  providerCorrelationId?: string | null;
  errorCode?: string | null;
}

export type AgodaProviderMode = 'YCS' | 'OTA_DIRECT';
export type AgodaApiVersion = 'YCS5' | 'OTA2014B';

export interface AgodaConnectionSettingsRequest {
  providerMode: AgodaProviderMode | string;
  agodaApiVersion: AgodaApiVersion | string;
  externalHotelCode: string;
  apiBaseUrl?: string | null;
  oauthClientIdReference: string;
  oauthClientSecretReference: string;
  accessTokenCacheKey?: string | null;
  whitelistedIpNotes?: string | null;
  availabilitySyncEnabled: boolean;
  rateSyncEnabled: boolean;
  restrictionSyncEnabled: boolean;
  bookingImportEnabled: boolean;
  cancellationImportEnabled: boolean;
  modificationImportEnabled: boolean;
  autoConfirmAgodaBookings: boolean;
  autoCancelOnAgodaCancellation: boolean;
  autoApplyAgodaModifications: boolean;
  bookingPollingIntervalMinutes: number;
  maxRequestsPerHour?: number | null;
  maxRequestsPerDay?: number | null;
  ariBatchSizeLimitBytes?: number | null;
  rowVersion?: string | null;
}

export interface AgodaConnectionSettingsResponse extends AgodaConnectionSettingsRequest {
  connectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  connectionStatus: string;
  environment: string;
  tokenStatus: AgodaTokenStatusResponse;
  lastSuccessfulSyncOnUtc?: string | null;
  lastSuccessfulImportOnUtc?: string | null;
}

export interface AgodaTokenRefreshRequest {
  forceRefresh?: boolean;
  reason?: string | null;
}

export interface AgodaTokenStatusResponse {
  status: string;
  tokenType?: string | null;
  expiresOnUtc?: string | null;
  lastRefreshedOnUtc?: string | null;
  lastError?: string | null;
  reusedExistingToken: boolean;
}

export interface AgodaProductFetchRequest {
  refreshFromProvider?: boolean;
  includeInactive?: boolean;
}

export interface AgodaProductFetchResponse {
  providerMode: string;
  providerCorrelationId?: string | null;
  items: AgodaProductCandidate[];
}

export interface AgodaProductCandidate {
  externalHotelCode?: string | null;
  externalRoomTypeCode?: string | null;
  externalRatePlanCode?: string | null;
  externalProductCode: string;
  externalProductName?: string | null;
  sellable: boolean;
  status?: string | null;
  suggestedRoomTypeId?: string | null;
  suggestedRatePlanId?: string | null;
}

export interface AgodaBookingPullRequest {
  fromUtc: string;
  toUtc: string;
  includeDetails?: boolean;
  reason?: string | null;
}

export interface AgodaBookingPullResponse {
  queued: boolean;
  pullWindowFromUtc: string;
  pullWindowToUtc: string;
  fetchedCount: number;
  importIds: string[];
  duplicateCount: number;
  needsReviewCount: number;
  errorCount: number;
  providerCorrelationId?: string | null;
}

export interface AgodaHealthPage {
  items: AgodaHealthSummary[];
  totalCount: number;
}

export interface AgodaHealthSummary {
  connectionId: string;
  hotelId: string;
  hotelName?: string | null;
  connectionStatus: string;
  providerMode: string;
  tokenStatus: string;
  tokenExpiresOnUtc?: string | null;
  ipWhitelistStatus?: string | null;
  lastAriSyncOnUtc?: string | null;
  lastBookingPollOnUtc?: string | null;
  pendingSyncCount: number;
  failedSyncCount: number;
  bookingsImportedToday: number;
  needsReviewCount: number;
}

export type ExpediaProviderMode = 'EXPEDIA_CONNECT' | 'QUICKCONNECT' | 'GRAPHQL';
export type ExpediaReservationManagementMode = 'BookingNotification' | 'BookingRetrieval' | 'ConfirmationRequired';
export type ExpediaRateTransmissionType = 'SellRate' | 'NetRate' | 'LowestAvailableRate';

export interface ExpediaConnectionSettingsRequest {
  providerMode: ExpediaProviderMode | string;
  reservationManagementMode: ExpediaReservationManagementMode | string;
  externalHotelCode: string;
  apiBaseUrl?: string | null;
  credentialReference: string;
  webhookSecretReference?: string | null;
  productApiEnabled: boolean;
  availabilitySyncEnabled: boolean;
  rateSyncEnabled: boolean;
  restrictionSyncEnabled: boolean;
  bookingImportEnabled: boolean;
  cancellationImportEnabled: boolean;
  modificationImportEnabled: boolean;
  autoConfirmExpediaBookings: boolean;
  autoCancelOnExpediaCancellation: boolean;
  autoApplyExpediaModifications: boolean;
  rateTransmissionType: ExpediaRateTransmissionType | string;
  bookingPollingIntervalMinutes: number;
  maxRequestsPerHour?: number | null;
  maxRequestsPerDay?: number | null;
  ariBatchSizeLimitBytes?: number | null;
  rowVersion?: string | null;
}

export interface ExpediaConnectionSettingsResponse extends ExpediaConnectionSettingsRequest {
  connectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  connectionStatus: string;
  environment: string;
  credentialStatus: ExpediaCredentialStatusResponse;
  lastSuccessfulSyncOnUtc?: string | null;
  lastSuccessfulImportOnUtc?: string | null;
}

export interface ExpediaCredentialStatusResponse {
  status: string;
  credentialReferenceConfigured: boolean;
  webhookSecretConfigured: boolean;
  lastError?: string | null;
}

export interface ExpediaProductFetchRequest {
  refreshFromProvider?: boolean;
  includeInactive?: boolean;
}

export interface ExpediaProductFetchResponse {
  providerMode: string;
  reservationManagementMode: string;
  providerCorrelationId?: string | null;
  items: ExpediaProductCandidate[];
}

export interface ExpediaProductCandidate {
  externalHotelCode?: string | null;
  externalRoomTypeCode?: string | null;
  externalRatePlanCode?: string | null;
  externalProductCode: string;
  externalProductName?: string | null;
  rateTransmissionType: ExpediaRateTransmissionType | string;
  sellable: boolean;
  status?: string | null;
  suggestedRoomTypeId?: string | null;
  suggestedRatePlanId?: string | null;
}

export interface ExpediaReservationPullRequest {
  fromUtc: string;
  toUtc: string;
  includeDetails?: boolean;
  reason?: string | null;
}

export interface ExpediaReservationPullResponse {
  queued: boolean;
  pullWindowFromUtc: string;
  pullWindowToUtc: string;
  fetchedCount: number;
  importIds: string[];
  duplicateCount: number;
  needsReviewCount: number;
  confirmationRequiredCount: number;
  errorCount: number;
  providerCorrelationId?: string | null;
}

export interface ExpediaReservationConfirmationRequest {
  confirmationStatus: 'Confirmed' | 'Failed' | 'Retrying' | 'NotRequired' | string;
  providerConfirmationNumber?: string | null;
  reason?: string | null;
}

export interface ExpediaReservationConfirmationResponse {
  reservationImportId: string;
  providerConfirmationStatus?: string | null;
  providerConfirmationNumber?: string | null;
  providerConfirmedOnUtc?: string | null;
  providerConfirmationError?: string | null;
  providerCorrelationId?: string | null;
}

export interface ExpediaHealthPage {
  items: ExpediaHealthSummary[];
  totalCount: number;
}

export interface ExpediaHealthSummary {
  connectionId: string;
  hotelId: string;
  hotelName?: string | null;
  connectionStatus: string;
  providerMode: string;
  reservationManagementMode: string;
  credentialStatus: string;
  mappingStatus: string;
  lastAriSyncOnUtc?: string | null;
  lastReservationPullOnUtc?: string | null;
  pendingSyncCount: number;
  failedSyncCount: number;
  reservationsImportedToday: number;
  confirmationFailureCount: number;
  needsReviewCount: number;
}

export type GoMmtProviderMode = 'Manual' | 'ApiPull' | 'Webhook' | 'Hybrid';
export type GoMmtBrandMappingMode = 'PayloadBrand' | 'VoucherBrand' | 'DefaultBrand' | 'ManualReview';
export type GoMmtBrandCode = 'MAKEMYTRIP' | 'GOIBIBO' | 'UNKNOWN';

export interface GoMmtConnectionSettingsRequest {
  providerMode: GoMmtProviderMode | string;
  brandMappingMode: GoMmtBrandMappingMode | string;
  externalHotelCode: string;
  externalHotelName?: string | null;
  apiBaseUrl?: string | null;
  accessTokenReference: string;
  webhookSecretReference?: string | null;
  approvedApiContractVersion?: string | null;
  enableMakeMyTrip: boolean;
  enableGoibibo: boolean;
  pushAvailabilityEnabled: boolean;
  pushRatesEnabled: boolean;
  pushRestrictionsEnabled: boolean;
  bookingImportEnabled: boolean;
  cancellationImportEnabled: boolean;
  modificationImportEnabled: boolean;
  paymentStatusImportEnabled: boolean;
  settlementImportEnabled: boolean;
  gstInvoiceUploadEnabled: boolean;
  manualGstTrackingEnabled: boolean;
  autoCancelOnOtaCancellation: boolean;
  autoApplyOtaModifications: boolean;
  bookingPollingIntervalMinutes: number;
  ariBatchSizeLimitBytes?: number | null;
  rowVersion?: string | null;
}

export interface GoMmtConnectionSettingsResponse extends GoMmtConnectionSettingsRequest {
  connectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  connectionStatus: string;
  environment: string;
  tokenValidationStatus: GoMmtTokenValidationResponse;
  lastSuccessfulSyncOnUtc?: string | null;
  lastSuccessfulImportOnUtc?: string | null;
  lastPaymentStatusPullOnUtc?: string | null;
  lastInvoiceUploadOnUtc?: string | null;
}

export interface GoMmtTokenValidationRequest {
  forceRefresh?: boolean;
  reason?: string | null;
}

export interface GoMmtTokenValidationResponse {
  status: string;
  externalHotelCode?: string | null;
  accessTokenReference?: string | null;
  validatedOnUtc?: string | null;
  errorCode?: string | null;
  message?: string | null;
}

export interface GoMmtProductFetchRequest {
  includeRooms?: boolean;
  includeRatePlans?: boolean;
  includePackages?: boolean;
  refreshFromProvider?: boolean;
}

export interface GoMmtProductFetchResponse {
  status: string;
  providerCorrelationId?: string | null;
  rooms: GoMmtRoomCandidate[];
  ratePlans: GoMmtRatePlanCandidate[];
  packages: GoMmtPackageCandidate[];
  errorCode?: string | null;
}

export interface GoMmtRoomCandidate {
  externalRoomTypeCode: string;
  externalRoomTypeName?: string | null;
  sellable: boolean;
  suggestedRoomTypeId?: string | null;
}

export interface GoMmtRatePlanCandidate {
  externalRoomTypeCode?: string | null;
  externalRatePlanCode: string;
  externalRatePlanName?: string | null;
  pricingMode: string;
  suggestedRatePlanId?: string | null;
}

export interface GoMmtPackageCandidate {
  externalPackageCode: string;
  externalPackageName?: string | null;
  externalRatePlanCode?: string | null;
  externalMealPlanCode?: string | null;
  externalInclusionCode?: string | null;
  linkedRate: boolean;
}

export interface GoMmtAriSyncRequest {
  fromDate: string;
  toDate: string;
  syncTypes: string[];
  roomTypeIds?: string[];
  ratePlanIds?: string[];
  sendImmediately?: boolean;
}

export interface GoMmtAriSyncResponse {
  queuedCount: number;
  skippedCount: number;
  validationErrorCount: number;
  syncQueueIds: string[];
  errorCodes: string[];
}

export interface GoMmtBookingPullRequest {
  fromUtc: string;
  toUtc: string;
  brand?: GoMmtBrandCode | string | null;
  includeCancellations?: boolean;
  includeModifications?: boolean;
  reason?: string | null;
}

export interface GoMmtBookingPullResponse {
  status: string;
  receivedCount: number;
  processedCount: number;
  duplicateCount: number;
  needsReviewCount: number;
  importIds: string[];
}

export interface GoMmtPaymentPullRequest {
  fromDate: string;
  toDate: string;
  brand?: GoMmtBrandCode | string | null;
  externalReservationId?: string | null;
}

export interface GoMmtPaymentPullResponse {
  status: string;
  paymentRecordsUpdated: number;
  settlementRecordsUpdated: number;
  mismatchCount: number;
  errorCode?: string | null;
}

export interface GoMmtHealthPage {
  items: GoMmtHealthSummary[];
  totalCount: number;
}

export interface GoMmtHealthSummary {
  connectionId: string;
  hotelId: string;
  hotelName?: string | null;
  connectionStatus: string;
  makeMyTripEnabled: boolean;
  goibiboEnabled: boolean;
  ariPending: number;
  ariFailed: number;
  bookingsToday: number;
  makeMyTripBookingsToday: number;
  goibiboBookingsToday: number;
  paymentPendingAmount: number;
  gstInvoicePending: number;
  needsReview: number;
  lastSuccessOnUtc?: string | null;
  lastFailureOnUtc?: string | null;
  latestErrorCode?: string | null;
}

export interface GoMmtSettlementPage {
  items: GoMmtSettlementRecord[];
  totalCount: number;
}

export interface GoMmtSettlementRecord {
  settlementRecordId: string;
  hotelId: string;
  otaConnectionId: string;
  otaChannelId: number;
  otaBookingBrandId?: number | null;
  brandCode?: string | null;
  bookingId?: string | null;
  externalReservationId: string;
  paymentCollectType?: string | null;
  grossAmount?: number | null;
  commissionAmount?: number | null;
  tdsAmount?: number | null;
  gstOnCommissionAmount?: number | null;
  netSettlementAmount?: number | null;
  settlementStatus: string;
  bankReferenceNumber?: string | null;
  settlementDate?: string | null;
  rowVersion?: string | null;
}

export interface GoMmtSettlementReconcileRequest {
  action: 'MarkReconciled' | 'MarkDisputed' | 'MarkProcessed' | 'MarkFailed' | string;
  settledAmount?: number | null;
  bankReferenceNumber?: string | null;
  settlementDate?: string | null;
  note?: string | null;
  rowVersion?: string | null;
}

export interface GoMmtInvoiceUploadPage {
  items: GoMmtInvoiceUploadRecord[];
  totalCount: number;
}

export interface GoMmtInvoiceUploadRecord {
  invoiceUploadRecordId: string;
  hotelId: string;
  otaConnectionId: string;
  otaChannelId: number;
  otaBookingBrandId?: number | null;
  brandCode?: string | null;
  bookingId: string;
  invoiceId?: string | null;
  externalReservationId: string;
  uploadStatus: string;
  uploadedOnUtc?: string | null;
  providerReferenceNumber?: string | null;
  errorMessage?: string | null;
  manualTracking: boolean;
  createdOnUtc: string;
}

export interface GoMmtInvoiceUploadRequest {
  action: 'Upload' | 'MarkUploaded' | 'MarkManual' | 'MarkNotRequired' | 'Retry' | string;
  invoiceId?: string | null;
  invoiceFileReference?: string | null;
  providerReferenceNumber?: string | null;
  note?: string | null;
}

export interface OtaRoomTypeMapping {
  otaRoomTypeMappingId: string;
  otaConnectionId: string;
  hotelId: string;
  externalRoomTypeCode: string;
  externalRoomTypeName?: string | null;
  externalProductCode?: string | null;
  externalProductName?: string | null;
  roomTypeId: string;
  roomTypeName?: string | null;
  isActive: boolean;
  lastVerifiedOnUtc?: string | null;
}

export interface OtaRoomMappingBatchRequest {
  mappings: Array<{
    externalRoomTypeCode: string;
    externalRoomTypeName?: string | null;
    externalProductCode?: string | null;
    externalProductName?: string | null;
    roomTypeId: string;
    isActive: boolean;
  }>;
}

export interface OtaRatePlanMapping {
  otaRatePlanMappingId: string;
  otaConnectionId: string;
  otaRoomTypeMappingId?: string | null;
  hotelId: string;
  externalRoomTypeCode?: string | null;
  externalRatePlanCode: string;
  externalRatePlanName?: string | null;
  externalProductCode?: string | null;
  externalProductName?: string | null;
  externalPackageCode?: string | null;
  externalPackageName?: string | null;
  externalMealPlanCode?: string | null;
  externalInclusionCode?: string | null;
  isLinkedRate: boolean;
  linkedRateRuleJson?: string | null;
  ratePlanId: string;
  ratePlanName?: string | null;
  occupancyCode?: string | null;
  pricingMode: string;
  isActive: boolean;
  lastVerifiedOnUtc?: string | null;
}

export interface OtaRateMappingBatchRequest {
  mappings: Array<{
    externalRoomTypeCode?: string | null;
    externalRatePlanCode: string;
    externalRatePlanName?: string | null;
    externalProductCode?: string | null;
    externalProductName?: string | null;
    externalPackageCode?: string | null;
    externalPackageName?: string | null;
    externalMealPlanCode?: string | null;
    externalInclusionCode?: string | null;
    isLinkedRate?: boolean;
    linkedRateRuleJson?: string | null;
    ratePlanId: string;
    occupancyCode?: string | null;
    pricingMode?: string | null;
    isActive: boolean;
  }>;
}

export interface OtaAriSyncRequest {
  syncTypes: string[];
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  fromDate: string;
  toDate: string;
  reason?: string | null;
}

export interface OtaAriSettingsRequest {
  autoSyncAvailability: boolean;
  autoSyncRates: boolean;
  autoSyncRestrictions: boolean;
  syncDelaySeconds: number;
  syncHorizonDays: number;
  fullRefreshSchedule?: string | null;
  retryMaxAttempts: number;
  rateSyncMode: string;
  restrictionSyncMode: string;
  skipSourceOtaAfterOtaBookingImport: boolean;
  emergencyDisableAriSync: boolean;
  rowVersion?: string | null;
}

export interface OtaAriSettingsResponse extends OtaAriSettingsRequest {
  connectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  status: string;
  lastSuccessfulSyncOnUtc?: string | null;
}

export interface OtaModificationSettingsRequest {
  autoApplyLowRiskModifications: boolean;
  autoApplyMediumRiskModifications: boolean;
  autoApplyHighRiskModifications: boolean;
  modificationPriceToleranceAmount?: number | null;
  modificationPriceTolerancePercentage?: number | null;
  requireApprovalForDateChange: boolean;
  requireApprovalForRoomTypeChange: boolean;
  requireApprovalForPriceChange: boolean;
  requireApprovalForCheckedInBooking: boolean;
  rowVersion?: string | null;
}

export interface OtaModificationSettingsResponse extends OtaModificationSettingsRequest {
  connectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  status: string;
}

export interface OtaAriFullRefreshRequest {
  hotelId: string;
  syncTypes: string[];
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  fromDate: string;
  toDate: string;
  reason?: string | null;
}

export interface OtaAriRetryRequest {
  reason?: string | null;
}

export interface OtaAriSyncQueued {
  items: OtaSyncQueueItem[];
  queuedCount: number;
  wasDuplicate: boolean;
}

export interface OtaSyncQueueItem {
  otaSyncQueueId: string;
  otaConnectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  syncType: string;
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  queueStatus: string;
  attemptCount: number;
  maxAttempts: number;
  scheduledOnUtc: string;
  completedOnUtc?: string | null;
  lastErrorCode?: string | null;
  lastErrorMessage?: string | null;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
  entityType?: string | null;
  entityId?: string | null;
  idempotencyKey?: string | null;
  payloadScope?: string | null;
  lastProviderCorrelationId?: string | null;
}

export interface OtaAriValidationError {
  validationErrorId: string;
  connectionId: string;
  hotelId: string;
  otaChannelId: number;
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  errorCode: string;
  errorMessage: string;
  resolutionStatus: string;
  createdOnUtc: string;
}

export interface OtaAriValidationResolutionRequest {
  resolutionStatus: 'Open' | 'Resolved' | 'Ignored' | string;
  remarks?: string | null;
}

export interface OtaAriMatrixQuery {
  hotelId: string;
  connectionId: string;
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  fromDate: string;
  toDate: string;
  mismatchOnly?: boolean;
}

export interface OtaAriMatrixRow {
  date: string;
  roomTypeId: string;
  roomTypeName: string;
  ratePlanId?: string | null;
  ratePlanName?: string | null;
  pmsRoomsToSell?: number | null;
  lastPushedRoomsToSell?: number | null;
  pmsRateAmount?: number | null;
  lastPushedRateAmount?: number | null;
  stopSell?: boolean | null;
  lastPushedStopSell?: boolean | null;
  lastSyncStatus?: string | null;
  lastSyncTimeUtc?: string | null;
  hasMismatch: boolean;
}

export interface OtaAriReconciliationRequest {
  hotelId: string;
  connectionId: string;
  fromDate: string;
  toDate: string;
  mismatchOnly: boolean;
  autoQueueFixes: boolean;
}

export interface OtaSyncLog {
  otaSyncLogId: string;
  otaSyncQueueId?: string | null;
  otaConnectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  attemptNumber: number;
  requestPayload?: string | null;
  responsePayload?: string | null;
  httpStatusCode?: number | null;
  providerErrorCode?: string | null;
  providerErrorMessage?: string | null;
  syncStatus: string;
  startedOnUtc: string;
  completedOnUtc?: string | null;
  durationMs?: number | null;
  correlationId?: string | null;
}

export interface OtaReservationImport {
  otaReservationImportId: string;
  otaWebhookEventId?: string | null;
  otaConnectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode: string;
  reservationAction: string;
  externalReservationId: string;
  externalReservationCode?: string | null;
  externalRoomTypeCode?: string | null;
  externalRatePlanCode?: string | null;
  checkInDate?: string | null;
  checkoutDate?: string | null;
  guestName?: string | null;
  guestEmail?: string | null;
  guestMobile?: string | null;
  adults?: number | null;
  children?: number | null;
  totalAmount?: number | null;
  commissionAmount?: number | null;
  referenceSellAmount?: number | null;
  netInclusiveAmount?: number | null;
  agodaPriceJson?: string | null;
  grossAmount?: number | null;
  netAmount?: number | null;
  taxOnCommissionAmount?: number | null;
  expediaBusinessModel?: string | null;
  virtualCardStatus?: string | null;
  virtualCardTokenReference?: string | null;
  maskedCardNumber?: string | null;
  virtualCardActivationDate?: string | null;
  virtualCardExpiryDate?: string | null;
  otaBookingBrandId?: number | null;
  otaBookingBrandCode?: string | null;
  otaBookingBrandName?: string | null;
  goMmtBookingVoucherUrl?: string | null;
  goMmtPaymentStatus?: string | null;
  goMmtCustomerPaymentStatus?: string | null;
  goMmtInvoiceStatus?: string | null;
  isMyBizBooking?: boolean | null;
  isMyPartnerBooking?: boolean | null;
  goMmtRawPaymentJson?: string | null;
  providerConfirmationStatus: string;
  providerConfirmationNumber?: string | null;
  providerConfirmedOnUtc?: string | null;
  providerConfirmationError?: string | null;
  currencyCode: string;
  paymentCollectType?: string | null;
  importStatus: string;
  needsReviewReason?: string | null;
  linkedBookingId?: string | null;
  processedOnUtc?: string | null;
  rawPayloadJson?: string | null;
  normalizedPayloadJson?: string | null;
  errorMessage?: string | null;
  createdOnUtc: string;
}

export interface OtaModificationQuery extends OtaListQuery {
  riskLevel?: string | null;
  reviewStatus?: string | null;
  checkInDate?: string | null;
  externalReservationId?: string | null;
  guestName?: string | null;
}

export interface OtaModificationReviewSummary {
  otaModificationReviewId: string;
  otaReservationImportId: string;
  otaConnectionId: string;
  hotelId: string;
  otaChannelId: number;
  channelCode?: string | null;
  otaChannelName?: string | null;
  bookingId?: string | null;
  bookingNumber?: string | null;
  externalReservationId: string;
  externalReservationCode?: string | null;
  guestName?: string | null;
  checkInDate?: string | null;
  checkoutDate?: string | null;
  modificationType: string;
  riskLevel: string;
  reviewStatus: string;
  validationStatus?: string | null;
  externalModifiedOnUtc?: string | null;
  paymentCollectType?: string | null;
  expediaBusinessModel?: string | null;
  virtualCardStatus?: string | null;
  providerConfirmationStatus?: string | null;
  goMmtPaymentStatus?: string | null;
  goMmtInvoiceStatus?: string | null;
  isMyBizBooking?: boolean | null;
  isMyPartnerBooking?: boolean | null;
  createdOnUtc: string;
}

export interface OtaModificationReviewDetail extends OtaModificationReviewSummary {
  externalMessageId?: string | null;
  externalModifiedOnUtc?: string | null;
  canAutoApply: boolean;
  requiresApproval: boolean;
  currentBookingSnapshot?: OtaModificationBookingSnapshot | null;
  otaModifiedSnapshot?: OtaModificationBookingSnapshot | null;
  impactSummary?: OtaModificationImpactSummary | null;
  validationErrors: OtaModificationValidationError[];
  changes: OtaModificationChange[];
  statusHistory: OtaModificationStatusHistory[];
  rowVersion?: string | null;
  rawPayloadJson?: string | null;
}

export interface OtaModificationBookingSnapshot {
  checkInDate?: string | null;
  checkoutDate?: string | null;
  roomTypeId?: string | null;
  roomTypeName?: string | null;
  ratePlanId?: string | null;
  ratePlanName?: string | null;
  externalRoomTypeCode?: string | null;
  externalRatePlanCode?: string | null;
  externalPackageCode?: string | null;
  adults?: number | null;
  children?: number | null;
  guestName?: string | null;
  guestEmail?: string | null;
  guestMobile?: string | null;
  totalAmount?: number | null;
  taxAmount?: number | null;
  commissionAmount?: number | null;
  currencyCode?: string | null;
  paymentCollectType?: string | null;
  expediaBusinessModel?: string | null;
  virtualCardStatus?: string | null;
  providerConfirmationStatus?: string | null;
  goMmtPaymentStatus?: string | null;
  goMmtInvoiceStatus?: string | null;
  isMyBizBooking?: boolean | null;
  isMyPartnerBooking?: boolean | null;
  specialRequest?: string | null;
  cancellationPolicyCode?: string | null;
  bookingStatus?: string | null;
}

export interface OtaModificationImpactSummary {
  inventoryImpact: boolean;
  rateImpact: boolean;
  paymentImpact: boolean;
  ariImpact: boolean;
  oldRoomTypeId?: string | null;
  newRoomTypeId?: string | null;
  oldFromDate?: string | null;
  oldToDate?: string | null;
  newFromDate?: string | null;
  newToDate?: string | null;
  amountDifference?: number | null;
  summaryText?: string | null;
}

export interface OtaModificationChange {
  otaModificationChangeId: string;
  otaModificationReviewId: string;
  changeGroup: string;
  fieldName: string;
  oldValue?: string | null;
  newValue?: string | null;
  changeSeverity: string;
  requiresInventoryRecheck: boolean;
  requiresRateRecalculation: boolean;
  requiresPaymentUpdate: boolean;
  requiresGuestReview: boolean;
  applyStatus: string;
  applyMessage?: string | null;
  createdOnUtc: string;
}

export interface OtaModificationValidationError {
  code: string;
  message: string;
  severity: string;
  fieldName?: string | null;
}

export interface OtaModificationValidationResult {
  reviewId: string;
  validationStatus: string;
  errors: OtaModificationValidationError[];
}

export interface OtaModificationStatusHistory {
  oldStatus?: string | null;
  newStatus: string;
  reason?: string | null;
  remarks?: string | null;
  changedBy?: string | null;
  changedOnUtc: string;
}

export interface OtaModificationDecisionRequest {
  remarks?: string | null;
  rowVersion?: string | null;
}

export interface OtaModificationApplyRequest {
  remarks?: string | null;
  rowVersion?: string | null;
}

export interface OtaModificationApplyResult {
  reviewId: string;
  bookingId?: string | null;
  reviewStatus: string;
  appliedOnUtc?: string | null;
  ariQueued: boolean;
  ariQueueIds: string[];
  message?: string | null;
}

export interface OtaNeedsReviewItem {
  needsReviewItemId: string;
  hotelId: string;
  otaConnectionId: string;
  otaReservationImportId: string;
  reviewReason: string;
  suggestedAction?: string | null;
  reviewStatus: string;
  assignedToUserId?: string | null;
  resolutionAction?: string | null;
  resolutionNote?: string | null;
  resolvedBy?: string | null;
  resolvedOnUtc?: string | null;
  ariQueueMessage?: string | null;
  createdOnUtc: string;
}

export interface OtaDashboardSummary {
  activeConnections: number;
  pendingSyncCount: number;
  failedSyncCount: number;
  needsReviewCount: number;
  duplicateEventCount: number;
  openErrorCount: number;
  modificationNeedsReviewCount: number;
  modificationFailedCount: number;
  modificationAutoAppliedCount: number;
  latestSyncOnUtc?: string | null;
  latestImportOnUtc?: string | null;
  latestModificationOnUtc?: string | null;
}

export interface OtaErrorLog {
  otaErrorLogId: string;
  hotelId?: string | null;
  otaConnectionId?: string | null;
  otaChannelId?: number | null;
  channelCode?: string | null;
  errorSource: string;
  severity: string;
  errorCode?: string | null;
  errorMessage: string;
  errorCategory?: string | null;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
  relatedLink?: string | null;
  relatedActionLabel?: string | null;
  suggestedRetryAction?: string | null;
  isResolved: boolean;
  resolvedBy?: string | null;
  resolvedOnUtc?: string | null;
  resolutionNote?: string | null;
  createdOnUtc: string;
}

export interface OtaReconciliationRun {
  otaReconciliationRunId: string;
  hotelId: string;
  otaConnectionId: string;
  runType: string;
  fromDate?: string | null;
  toDate?: string | null;
  runStatus: string;
  startedOnUtc?: string | null;
  completedOnUtc?: string | null;
  summaryJson?: string | null;
  createdBy?: string | null;
  createdOnUtc: string;
}

export interface OtaReconciliationRunRequest {
  hotelId: string;
  otaConnectionId: string;
  runType: string;
  fromDate?: string | null;
  toDate?: string | null;
}

export interface OtaModificationReportRow {
  otaModificationReviewId: string;
  otaReservationImportId: string;
  hotelId: string;
  otaConnectionId: string;
  otaChannelId: number;
  otaChannelName?: string | null;
  bookingId?: string | null;
  bookingNumber?: string | null;
  externalReservationId: string;
  externalReservationCode?: string | null;
  modificationType: string;
  riskLevel: string;
  reviewStatus: string;
  validationStatus?: string | null;
  channelCode?: string | null;
  guestName?: string | null;
  checkInDate?: string | null;
  checkoutDate?: string | null;
  financialImpactAmount?: number | null;
  paymentCollectType?: string | null;
  expediaBusinessModel?: string | null;
  commissionAmount?: number | null;
  cancellationOutcome?: string | null;
  modificationOutcome?: string | null;
  needsReviewReason?: string | null;
  impactSummary?: string | null;
  appliedBy?: string | null;
  appliedOnUtc?: string | null;
  createdOnUtc: string;
}

export interface OtaNeedsReviewResolutionRequest {
  resolutionAction: string;
  bookingId?: string | null;
  note?: string | null;
}

export interface OtaErrorResolutionRequest {
  resolutionAction: string;
  note?: string | null;
}
