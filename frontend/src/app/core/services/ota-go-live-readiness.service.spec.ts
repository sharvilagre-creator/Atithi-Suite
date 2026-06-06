import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { OtaGoLiveReadinessService } from './ota-go-live-readiness.service';

describe('OtaGoLiveReadinessService', () => {
  let service: OtaGoLiveReadinessService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [OtaGoLiveReadinessService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(OtaGoLiveReadinessService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('calls go-live checklist endpoints', () => {
    service.checklists({ status: 'ReadyForApproval' }).subscribe(result => expect(result.totalCount).toBe(1));
    const listReq = http.expectOne('/api/v1/admin/ota/go-live/checklists?status=ReadyForApproval');
    expect(listReq.request.method).toBe('GET');
    listReq.flush({ items: [{ checklistId: 'checklist-1' }], totalCount: 1 });

    service.runValidation('checklist-1', { note: 'validate' }).subscribe(result => expect(result.success).toBe(true));
    const validateReq = http.expectOne('/api/v1/admin/ota/go-live/checklists/checklist-1/run-validation');
    expect(validateReq.request.method).toBe('POST');
    expect(validateReq.request.body.note).toBe('validate');
    validateReq.flush({ success: true, data: { checklistId: 'checklist-1' } });
  });

  it('calls monitoring and support endpoints', () => {
    service.dashboard('hotel-1').subscribe(result => expect(result.totalConnections).toBe(2));
    const dashboardReq = http.expectOne('/api/v1/admin/ota/monitoring/dashboard?hotelId=hotel-1');
    expect(dashboardReq.request.method).toBe('GET');
    dashboardReq.flush({ totalConnections: 2 });

    service.retryFailedSyncs('connection-1', { reason: 'retry' }).subscribe(result => expect(result.success).toBe(true));
    const retryReq = http.expectOne('/api/v1/admin/ota/support/connection-1/retry-failed-syncs');
    expect(retryReq.request.method).toBe('POST');
    expect(retryReq.request.body.reason).toBe('retry');
    retryReq.flush({ success: true, data: { actionStatus: 'Completed' } });
  });

  it('calls checklist detail, create, transitions, scenarios, health, alerts, and issue support endpoints', () => {
    service.checklist('checklist-1').subscribe(result => expect(result.checklistId).toBe('checklist-1'));
    const detailReq = http.expectOne('/api/v1/admin/ota/go-live/checklists/checklist-1');
    expect(detailReq.request.method).toBe('GET');
    detailReq.flush({ checklistId: 'checklist-1' });

    service.createChecklist({ otaConnectionId: 'connection-1' }).subscribe(result => expect(result.success).toBe(true));
    const createReq = http.expectOne('/api/v1/admin/ota/go-live/checklists');
    expect(createReq.request.method).toBe('POST');
    createReq.flush({ success: true });

    service.approve('checklist-1').subscribe();
    http.expectOne('/api/v1/admin/ota/go-live/checklists/checklist-1/approve').flush({ success: true });
    service.markLive('checklist-1').subscribe();
    http.expectOne('/api/v1/admin/ota/go-live/checklists/checklist-1/mark-live').flush({ success: true });
    service.suspend('checklist-1').subscribe();
    http.expectOne('/api/v1/admin/ota/go-live/checklists/checklist-1/suspend').flush({ success: true });
    service.disable('checklist-1').subscribe();
    http.expectOne('/api/v1/admin/ota/go-live/checklists/checklist-1/disable').flush({ success: true });

    service.scenarios('BOOKING_COM', 'ARI').subscribe(result => expect(result.length).toBe(0));
    const scenariosReq = http.expectOne('/api/v1/admin/ota/test-scenarios?channelCode=BOOKING_COM&category=ARI');
    expect(scenariosReq.request.method).toBe('GET');
    scenariosReq.flush([]);

    service.scenarioRuns({ connectionId: 'connection-1' }).subscribe();
    http.expectOne('/api/v1/admin/ota/test-scenario-runs?connectionId=connection-1').flush({ items: [] });
    service.runScenario('scenario-1', { otaConnectionId: 'connection-1', requestPayload: '{"token":"x"}' }).subscribe();
    http.expectOne('/api/v1/admin/ota/test-scenarios/scenario-1/run').flush({ success: true });

    service.health({ status: 'Warning' }).subscribe();
    http.expectOne('/api/v1/admin/ota/health?status=Warning').flush({ items: [] });
    service.healthDetail('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/health/connection-1').flush({});
    service.captureHealth('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/health/connection-1/capture').flush({});

    service.acknowledgeAlert('alert-1').subscribe();
    http.expectOne('/api/v1/admin/ota/operational-alerts/alert-1/acknowledge').flush({ success: true });
    service.resolveAlert('alert-1').subscribe();
    http.expectOne('/api/v1/admin/ota/operational-alerts/alert-1/resolve').flush({ success: true });
    service.ignoreAlert('alert-1').subscribe();
    http.expectOne('/api/v1/admin/ota/operational-alerts/alert-1/ignore').flush({ success: true });
    service.escalateAlert('alert-1').subscribe();
    http.expectOne('/api/v1/admin/ota/operational-alerts/alert-1/escalate').flush({ success: true });

    service.testConnection('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/support/connection-1/test-connection').flush({ success: true });
    service.fullAriRefresh('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/support/connection-1/full-ari-refresh').flush({ success: true });
    service.runReconciliation('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/support/connection-1/run-reconciliation').flush({ success: true });
    service.refreshToken('connection-1', { credentialReference: 'vault://token' }).subscribe();
    const tokenReq = http.expectOne('/api/v1/admin/ota/support/connection-1/refresh-token');
    expect(tokenReq.request.body.credentialReference).toBe('vault://token');
    tokenReq.flush({ success: true });
    service.retryBookingImport('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/support/connection-1/retry-booking-import').flush({ success: true });
    service.retryCancellationImport('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/support/connection-1/retry-cancellation-import').flush({ success: true });
    service.retryModification('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/support/connection-1/retry-modification').flush({ success: true });
    service.linkBooking('connection-1', { reservationImportId: 'import-1', bookingId: 'booking-1' }).subscribe();
    http.expectOne('/api/v1/admin/ota/support/connection-1/link-booking').flush({ success: true });
    service.markIssueResolved('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/support/connection-1/mark-issue-resolved').flush({ success: true });
    service.ignoreIssue('connection-1').subscribe();
    http.expectOne('/api/v1/admin/ota/support/connection-1/ignore-issue').flush({ success: true });
  });
});
