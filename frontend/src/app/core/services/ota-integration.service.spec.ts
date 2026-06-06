import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { OtaIntegrationService } from './ota-integration.service';

describe('OtaIntegrationService', () => {
  let service: OtaIntegrationService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [OtaIntegrationService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(OtaIntegrationService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('gets and updates ARI settings', () => {
    service.ariSettings('connection-1').subscribe(result => {
      expect(result.connectionId).toBe('connection-1');
      expect(result.autoSyncAvailability).toBe(true);
    });

    const getReq = http.expectOne('/api/v1/admin/ota/connections/connection-1/ari-settings');
    expect(getReq.request.method).toBe('GET');
    getReq.flush({ connectionId: 'connection-1', autoSyncAvailability: true });

    service
      .updateAriSettings('connection-1', {
        autoSyncAvailability: true,
        autoSyncRates: false,
        autoSyncRestrictions: true,
        syncDelaySeconds: 30,
        syncHorizonDays: 120,
        retryMaxAttempts: 4,
        rateSyncMode: ' SellRate ',
        restrictionSyncMode: 'ProviderSupportedOnly',
        skipSourceOtaAfterOtaBookingImport: true,
        emergencyDisableAriSync: false,
      })
      .subscribe(result => expect(result.success).toBe(true));

    const putReq = http.expectOne('/api/v1/admin/ota/connections/connection-1/ari-settings');
    expect(putReq.request.method).toBe('PUT');
    expect(putReq.request.body.rateSyncMode).toBe('SellRate');
    expect(putReq.request.body.skipSourceOtaAfterOtaBookingImport).toBe(true);
    putReq.flush({ success: true, data: { connectionId: 'connection-1' } });
  });

  it('gets and updates modification settings with normalized row version payload', () => {
    service.modificationSettings('connection-1').subscribe(result => {
      expect(result.connectionId).toBe('connection-1');
      expect(result.autoApplyLowRiskModifications).toBe(true);
    });

    const getReq = http.expectOne('/api/v1/admin/ota/connections/connection-1/modification-settings');
    expect(getReq.request.method).toBe('GET');
    getReq.flush({ connectionId: 'connection-1', autoApplyLowRiskModifications: true, rowVersion: 'rv-1' });

    service
      .updateModificationSettings('connection-1', {
        autoApplyLowRiskModifications: true,
        autoApplyMediumRiskModifications: false,
        autoApplyHighRiskModifications: false,
        modificationPriceToleranceAmount: 0,
        modificationPriceTolerancePercentage: 0,
        requireApprovalForDateChange: true,
        requireApprovalForRoomTypeChange: true,
        requireApprovalForPriceChange: true,
        requireApprovalForCheckedInBooking: true,
        rowVersion: ' rv-1 ',
      })
      .subscribe(result => expect(result.success).toBe(true));

    const putReq = http.expectOne('/api/v1/admin/ota/connections/connection-1/modification-settings');
    expect(putReq.request.method).toBe('PUT');
    expect(putReq.request.body.rowVersion).toBe('rv-1');
    putReq.flush({ success: true, data: { connectionId: 'connection-1' } });
  });

  it('calls modification review and report endpoints', () => {
    service.modifications({ reviewStatus: 'NeedsReview', riskLevel: 'High' }).subscribe(result => expect(result.totalCount).toBe(1));
    const listReq = http.expectOne('/api/v1/admin/ota/modifications?reviewStatus=NeedsReview&riskLevel=High');
    expect(listReq.request.method).toBe('GET');
    listReq.flush({ items: [{ otaModificationReviewId: 'review-1' }], totalCount: 1 });

    service.modification('review-1', true).subscribe(result => expect(result.rawPayloadJson).toContain('***'));
    const detailReq = http.expectOne('/api/v1/admin/ota/modifications/review-1?includeRawPayload=true');
    expect(detailReq.request.method).toBe('GET');
    detailReq.flush({ otaModificationReviewId: 'review-1', rawPayloadJson: '{"card_number":"***"}' });

    service.validateModification('review-1').subscribe(result => expect(result.success).toBe(true));
    const validateReq = http.expectOne('/api/v1/admin/ota/modifications/review-1/validate');
    expect(validateReq.request.method).toBe('POST');
    validateReq.flush({ success: true });

    service.approveModification('review-1', { remarks: 'ok', rowVersion: ' rv ' }).subscribe(result => expect(result.success).toBe(true));
    const approveReq = http.expectOne('/api/v1/admin/ota/modifications/review-1/approve');
    expect(approveReq.request.method).toBe('POST');
    expect(approveReq.request.body.rowVersion).toBe('rv');
    approveReq.flush({ success: true });

    service.applyModification('review-1', { remarks: 'apply' }).subscribe(result => expect(result.success).toBe(true));
    const applyReq = http.expectOne('/api/v1/admin/ota/modifications/review-1/apply');
    expect(applyReq.request.method).toBe('POST');
    applyReq.flush({ success: true });

    service.rejectModification('review-1', { remarks: 'reject' }).subscribe(result => expect(result.success).toBe(true));
    const rejectReq = http.expectOne('/api/v1/admin/ota/modifications/review-1/reject');
    expect(rejectReq.request.method).toBe('POST');
    rejectReq.flush({ success: true });

    service.retryModification('review-1').subscribe(result => expect(result.success).toBe(true));
    const retryReq = http.expectOne('/api/v1/admin/ota/modifications/review-1/retry');
    expect(retryReq.request.method).toBe('POST');
    retryReq.flush({ success: true });

    service.modificationReport({ reviewStatus: 'Applied', riskLevel: 'Low' }).subscribe(result => expect(result.items.length).toBe(1));
    const reportReq = http.expectOne('/api/v1/admin/ota/reports/ota-modifications?reviewStatus=Applied&riskLevel=Low');
    expect(reportReq.request.method).toBe('GET');
    reportReq.flush({ items: [{ externalReservationId: 'res-1' }], totalCount: 1 });
  });

  it('calls ARI monitor, validation, full refresh, matrix, and reconciliation endpoints', () => {
    service.ariSyncQueue({ status: 'Pending', page: 2 }).subscribe(result => expect(result.totalCount).toBe(1));
    const queueReq = http.expectOne('/api/v1/admin/ota/ari-sync/queue?status=Pending&page=2');
    expect(queueReq.request.method).toBe('GET');
    queueReq.flush({ items: [{}], totalCount: 1 });

    service.retryAriSync('queue-1', { reason: 'retry now' }).subscribe(result => expect(result.success).toBe(true));
    const retryReq = http.expectOne('/api/v1/admin/ota/ari-sync/queue/queue-1/retry');
    expect(retryReq.request.method).toBe('POST');
    expect(retryReq.request.body.reason).toBe('retry now');
    retryReq.flush({ success: true });

    service.cancelAriSync('queue-1').subscribe(result => expect(result.success).toBe(true));
    const cancelReq = http.expectOne('/api/v1/admin/ota/ari-sync/queue/queue-1/cancel');
    expect(cancelReq.request.method).toBe('POST');
    cancelReq.flush({ success: true });

    service.ariValidationErrors({ status: 'Open' }).subscribe(result => expect(result.items.length).toBe(1));
    const validationReq = http.expectOne('/api/v1/admin/ota/ari-sync/validation-errors?status=Open');
    expect(validationReq.request.method).toBe('GET');
    validationReq.flush({ items: [{ errorCode: 'OTA_ARI_RATE_MISSING' }], totalCount: 1 });

    service.resolveAriValidationError('error-1', { resolutionStatus: 'Resolved' }).subscribe(result => {
      expect(result.resolutionStatus).toBe('Resolved');
    });
    const resolveReq = http.expectOne('/api/v1/admin/ota/ari-sync/validation-errors/error-1/resolve');
    expect(resolveReq.request.method).toBe('POST');
    resolveReq.flush({ resolutionStatus: 'Resolved' });

    service
      .queueAriFullRefresh('connection-1', {
        hotelId: 'hotel-1',
        syncTypes: ['Availability'],
        fromDate: '2026-06-01',
        toDate: '2026-06-30',
      })
      .subscribe(result => expect(result.success).toBe(true));
    const fullReq = http.expectOne('/api/v1/admin/ota/connections/connection-1/sync/full-refresh');
    expect(fullReq.request.method).toBe('POST');
    fullReq.flush({ success: true });

    service
      .ariMatrix({ hotelId: 'hotel-1', connectionId: 'connection-1', fromDate: '2026-06-01', toDate: '2026-06-01', mismatchOnly: true })
      .subscribe(result => expect(result[0].hasMismatch).toBe(true));
    const matrixReq = http.expectOne(
      '/api/v1/admin/ota/ari-sync/matrix?hotelId=hotel-1&connectionId=connection-1&fromDate=2026-06-01&toDate=2026-06-01&mismatchOnly=true'
    );
    expect(matrixReq.request.method).toBe('GET');
    matrixReq.flush([{ hasMismatch: true }]);

    service
      .createAriReconciliationRun({
        hotelId: 'hotel-1',
        connectionId: 'connection-1',
        fromDate: '2026-06-01',
        toDate: '2026-06-01',
        mismatchOnly: true,
        autoQueueFixes: false,
      })
      .subscribe(result => expect(result.success).toBe(true));
    const reconcileReq = http.expectOne('/api/v1/admin/ota/ari-sync/reconciliation-runs');
    expect(reconcileReq.request.method).toBe('POST');
    reconcileReq.flush({ success: true });
  });

  it('calls Agoda settings, token, product, booking, and health endpoints', () => {
    service.agodaSettings('agoda-1').subscribe(result => expect(result.providerMode).toBe('YCS'));
    const settingsGet = http.expectOne('/api/v1/admin/ota/connections/agoda-1/agoda-settings');
    expect(settingsGet.request.method).toBe('GET');
    settingsGet.flush({ providerMode: 'YCS', tokenStatus: { status: 'Active', reusedExistingToken: true } });

    service
      .updateAgodaSettings('agoda-1', {
        providerMode: 'YCS',
        agodaApiVersion: 'YCS5',
        externalHotelCode: ' AGH100 ',
        oauthClientIdReference: ' vault://id ',
        oauthClientSecretReference: ' vault://secret ',
        availabilitySyncEnabled: true,
        rateSyncEnabled: true,
        restrictionSyncEnabled: false,
        bookingImportEnabled: true,
        cancellationImportEnabled: true,
        modificationImportEnabled: false,
        autoConfirmAgodaBookings: false,
        autoCancelOnAgodaCancellation: true,
        autoApplyAgodaModifications: false,
        bookingPollingIntervalMinutes: 5,
      })
      .subscribe(result => expect(result.success).toBe(true));
    const settingsPut = http.expectOne('/api/v1/admin/ota/connections/agoda-1/agoda-settings');
    expect(settingsPut.request.method).toBe('PUT');
    expect(settingsPut.request.body.externalHotelCode).toBe('AGH100');
    expect(settingsPut.request.body.oauthClientSecretReference).toBe('vault://secret');
    settingsPut.flush({ success: true, data: { providerMode: 'YCS' } });

    service.refreshAgodaToken('agoda-1', { forceRefresh: true, reason: ' manual ' }).subscribe(result => expect(result.success).toBe(true));
    const tokenReq = http.expectOne('/api/v1/admin/ota/connections/agoda-1/agoda-token/refresh');
    expect(tokenReq.request.method).toBe('POST');
    expect(tokenReq.request.body.reason).toBe('manual');
    tokenReq.flush({ success: true, data: { status: 'Active' } });

    service.fetchAgodaProducts('agoda-1', { refreshFromProvider: true }).subscribe(result => expect(result.data?.items.length).toBe(1));
    const productReq = http.expectOne('/api/v1/admin/ota/connections/agoda-1/agoda-products/fetch');
    expect(productReq.request.method).toBe('POST');
    productReq.flush({ success: true, data: { items: [{ externalProductCode: 'AGH100-DLX-BAR' }] } });

    service
      .pullAgodaBookings('agoda-1', {
        fromUtc: '2026-06-02T00:00:00Z',
        toUtc: '2026-06-02T00:05:00Z',
        includeDetails: true,
      })
      .subscribe(result => expect(result.data?.fetchedCount).toBe(1));
    const bookingReq = http.expectOne('/api/v1/admin/ota/connections/agoda-1/agoda-bookings/pull');
    expect(bookingReq.request.method).toBe('POST');
    bookingReq.flush({ success: true, data: { fetchedCount: 1, importIds: [] } });

    service.agodaHealth({ status: 'Active', pageSize: 5 }).subscribe(result => expect(result.totalCount).toBe(1));
    const healthReq = http.expectOne('/api/v1/admin/ota/agoda/health?status=Active&pageSize=5');
    expect(healthReq.request.method).toBe('GET');
    healthReq.flush({ items: [{ tokenStatus: 'Active' }], totalCount: 1 });
  });

  it('calls Expedia settings, product, reservation, confirmation, and health endpoints', () => {
    service.expediaSettings('expedia-1').subscribe(result => expect(result.providerMode).toBe('EXPEDIA_CONNECT'));
    const settingsGet = http.expectOne('/api/v1/admin/ota/connections/expedia-1/expedia-settings');
    expect(settingsGet.request.method).toBe('GET');
    settingsGet.flush({ providerMode: 'EXPEDIA_CONNECT', credentialStatus: { status: 'Configured' } });

    service
      .updateExpediaSettings('expedia-1', {
        providerMode: 'EXPEDIA_CONNECT',
        reservationManagementMode: 'BookingNotification',
        externalHotelCode: ' EXP100 ',
        credentialReference: ' vault://expedia/credentials ',
        productApiEnabled: true,
        availabilitySyncEnabled: true,
        rateSyncEnabled: true,
        restrictionSyncEnabled: false,
        bookingImportEnabled: true,
        cancellationImportEnabled: true,
        modificationImportEnabled: true,
        autoConfirmExpediaBookings: false,
        autoCancelOnExpediaCancellation: true,
        autoApplyExpediaModifications: false,
        rateTransmissionType: 'SellRate',
        bookingPollingIntervalMinutes: 5,
      })
      .subscribe(result => expect(result.success).toBe(true));
    const settingsPut = http.expectOne('/api/v1/admin/ota/connections/expedia-1/expedia-settings');
    expect(settingsPut.request.method).toBe('PUT');
    expect(settingsPut.request.body.externalHotelCode).toBe('EXP100');
    expect(settingsPut.request.body.credentialReference).toBe('vault://expedia/credentials');
    settingsPut.flush({ success: true, data: { providerMode: 'EXPEDIA_CONNECT' } });

    service.fetchExpediaProducts('expedia-1', { refreshFromProvider: true }).subscribe(result => expect(result.data?.items.length).toBe(1));
    const productReq = http.expectOne('/api/v1/admin/ota/connections/expedia-1/expedia-products/fetch');
    expect(productReq.request.method).toBe('POST');
    productReq.flush({ success: true, data: { items: [{ externalProductCode: 'EXP100-DLX-BAR' }] } });

    service
      .pullExpediaReservations('expedia-1', {
        fromUtc: '2026-06-02T00:00:00Z',
        toUtc: '2026-06-02T00:05:00Z',
        includeDetails: true,
      })
      .subscribe(result => expect(result.data?.fetchedCount).toBe(1));
    const pullReq = http.expectOne('/api/v1/admin/ota/connections/expedia-1/expedia-reservations/pull');
    expect(pullReq.request.method).toBe('POST');
    pullReq.flush({ success: true, data: { fetchedCount: 1, importIds: [] } });

    service.confirmExpediaReservation('import-1', { confirmationStatus: 'Confirmed', reason: ' manual ' }).subscribe(result => {
      expect(result.data?.providerConfirmationStatus).toBe('Confirmed');
    });
    const confirmReq = http.expectOne('/api/v1/admin/ota/reservation-imports/import-1/expedia-confirmation');
    expect(confirmReq.request.method).toBe('POST');
    expect(confirmReq.request.body.reason).toBe('manual');
    confirmReq.flush({ success: true, data: { providerConfirmationStatus: 'Confirmed' } });

    service.expediaHealth({ status: 'Active', pageSize: 5 }).subscribe(result => expect(result.totalCount).toBe(1));
    const healthReq = http.expectOne('/api/v1/admin/ota/expedia/health?status=Active&pageSize=5');
    expect(healthReq.request.method).toBe('GET');
    healthReq.flush({ items: [{ credentialStatus: 'Configured' }], totalCount: 1 });
  });

  it('calls Go-MMT settings, token, product, sync, pull, health, settlement, and invoice endpoints', () => {
    service.goMmtSettings('go-mmt-1').subscribe(result => expect(result.providerMode).toBe('Hybrid'));
    const settingsGet = http.expectOne('/api/v1/admin/ota/connections/go-mmt-1/go-mmt-settings');
    expect(settingsGet.request.method).toBe('GET');
    settingsGet.flush({ providerMode: 'Hybrid', tokenValidationStatus: { status: 'Configured' } });

    service
      .updateGoMmtSettings('go-mmt-1', {
        providerMode: 'Hybrid',
        brandMappingMode: 'PayloadBrand',
        externalHotelCode: ' GOMMT100 ',
        accessTokenReference: ' vault://go-mmt/token ',
        enableMakeMyTrip: true,
        enableGoibibo: true,
        pushAvailabilityEnabled: true,
        pushRatesEnabled: true,
        pushRestrictionsEnabled: false,
        bookingImportEnabled: true,
        cancellationImportEnabled: true,
        modificationImportEnabled: true,
        paymentStatusImportEnabled: true,
        settlementImportEnabled: true,
        gstInvoiceUploadEnabled: false,
        manualGstTrackingEnabled: true,
        autoCancelOnOtaCancellation: true,
        autoApplyOtaModifications: false,
        bookingPollingIntervalMinutes: 5,
      })
      .subscribe(result => expect(result.success).toBe(true));
    const settingsPut = http.expectOne('/api/v1/admin/ota/connections/go-mmt-1/go-mmt-settings');
    expect(settingsPut.request.method).toBe('PUT');
    expect(settingsPut.request.body.externalHotelCode).toBe('GOMMT100');
    expect(settingsPut.request.body.accessTokenReference).toBe('vault://go-mmt/token');
    settingsPut.flush({ success: true, data: { tokenValidationStatus: { status: 'Configured' } } });

    service.validateGoMmtToken('go-mmt-1', { forceRefresh: true, reason: ' manual ' }).subscribe(result => expect(result.success).toBe(true));
    const tokenReq = http.expectOne('/api/v1/admin/ota/connections/go-mmt-1/go-mmt-token/validate');
    expect(tokenReq.request.method).toBe('POST');
    expect(tokenReq.request.body.reason).toBe('manual');
    tokenReq.flush({ success: true, data: { status: 'Valid' } });

    service.fetchGoMmtProducts('go-mmt-1', { refreshFromProvider: true, includePackages: true }).subscribe(result => {
      expect(result.data?.packages.length).toBe(1);
    });
    const productsReq = http.expectOne('/api/v1/admin/ota/connections/go-mmt-1/go-mmt-products/fetch');
    expect(productsReq.request.method).toBe('POST');
    productsReq.flush({ success: true, data: { rooms: [], ratePlans: [], packages: [{ externalPackageCode: 'PKG1' }] } });

    service
      .syncGoMmtAri('go-mmt-1', {
        fromDate: '2026-06-02',
        toDate: '2026-06-03',
        syncTypes: ['Availability'],
      })
      .subscribe(result => expect(result.success).toBe(true));
    const ariReq = http.expectOne('/api/v1/admin/ota/connections/go-mmt-1/go-mmt-ari/sync');
    expect(ariReq.request.method).toBe('POST');
    ariReq.flush({ success: true, data: { queuedCount: 1, syncQueueIds: ['queue-1'] } });

    service
      .pullGoMmtBookings('go-mmt-1', {
        fromUtc: '2026-06-02T00:00:00Z',
        toUtc: '2026-06-02T01:00:00Z',
        brand: 'MAKEMYTRIP',
        includeCancellations: true,
        includeModifications: true,
      })
      .subscribe(result => expect(result.data?.processedCount).toBe(1));
    const bookingsReq = http.expectOne('/api/v1/admin/ota/connections/go-mmt-1/go-mmt-bookings/pull');
    expect(bookingsReq.request.method).toBe('POST');
    bookingsReq.flush({ success: true, data: { processedCount: 1, importIds: [] } });

    service
      .pullGoMmtPayments('go-mmt-1', {
        fromDate: '2026-06-01',
        toDate: '2026-06-02',
        externalReservationId: ' RES-1 ',
      })
      .subscribe(result => expect(result.data?.paymentRecordsUpdated).toBe(1));
    const paymentsReq = http.expectOne('/api/v1/admin/ota/connections/go-mmt-1/go-mmt-payments/pull');
    expect(paymentsReq.request.method).toBe('POST');
    expect(paymentsReq.request.body.externalReservationId).toBe('RES-1');
    paymentsReq.flush({ success: true, data: { paymentRecordsUpdated: 1 } });

    service.goMmtHealth({ pageSize: 10 }).subscribe(result => expect(result.totalCount).toBe(1));
    const healthReq = http.expectOne('/api/v1/admin/ota/go-mmt/health?pageSize=10');
    expect(healthReq.request.method).toBe('GET');
    healthReq.flush({ items: [{ connectionStatus: 'Active' }], totalCount: 1 });

    service.goMmtSettlements({ status: 'Pending' }).subscribe(result => expect(result.items.length).toBe(1));
    const settlementListReq = http.expectOne('/api/v1/admin/ota/go-mmt/settlements?status=Pending');
    expect(settlementListReq.request.method).toBe('GET');
    settlementListReq.flush({ items: [{ settlementRecordId: 'settlement-1' }], totalCount: 1 });

    service
      .reconcileGoMmtSettlement('settlement-1', {
        action: 'MarkReconciled',
        bankReferenceNumber: ' UTR1 ',
      })
      .subscribe(result => expect(result.success).toBe(true));
    const reconcileReq = http.expectOne('/api/v1/admin/ota/go-mmt/settlements/settlement-1/reconcile');
    expect(reconcileReq.request.method).toBe('POST');
    expect(reconcileReq.request.body.bankReferenceNumber).toBe('UTR1');
    reconcileReq.flush({ success: true, data: { settlementRecordId: 'settlement-1' } });

    service.goMmtInvoiceUploads({ status: 'Pending' }).subscribe(result => expect(result.items.length).toBe(1));
    const invoiceListReq = http.expectOne('/api/v1/admin/ota/go-mmt/invoice-uploads?status=Pending');
    expect(invoiceListReq.request.method).toBe('GET');
    invoiceListReq.flush({ items: [{ invoiceUploadRecordId: 'invoice-upload-1' }], totalCount: 1 });

    service
      .uploadGoMmtInvoice('invoice-upload-1', {
        action: 'MarkManual',
        providerReferenceNumber: ' REF1 ',
      })
      .subscribe(result => expect(result.success).toBe(true));
    const invoiceReq = http.expectOne('/api/v1/admin/ota/go-mmt/invoice-uploads/invoice-upload-1/upload');
    expect(invoiceReq.request.method).toBe('POST');
    expect(invoiceReq.request.body.providerReferenceNumber).toBe('REF1');
    invoiceReq.flush({ success: true, data: { invoiceUploadRecordId: 'invoice-upload-1' } });
  });
});
