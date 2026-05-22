import { HttpErrorResponse } from '@angular/common/http';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProductionReadinessService } from './production-readiness.service';

describe('ProductionReadinessService', () => {
  let service: ProductionReadinessService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [ProductionReadinessService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ProductionReadinessService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('uses system administration endpoints for audit and error logs', () => {
    service.listAuditLogs({ hotelId: 'hotel-1', entityName: 'Booking', page: 2, pageSize: 20 }).subscribe(result => {
      expect(result.totalCount).toBe(1);
    });

    const auditReq = http.expectOne('/api/v1/system/audit-logs?hotelId=hotel-1&entityName=Booking&page=2&pageSize=20');
    expect(auditReq.request.method).toBe('GET');
    auditReq.flush({ items: [], totalCount: 1, pageNumber: 2, pageSize: 20 });

    service.listErrorLogs({ statusCode: 500, errorCode: 'UNEXPECTED_ERROR' }).subscribe();
    const errorReq = http.expectOne('/api/v1/system/error-logs?statusCode=500&errorCode=UNEXPECTED_ERROR');
    expect(errorReq.request.method).toBe('GET');
    errorReq.flush({ items: [], totalCount: 0, pageNumber: 1, pageSize: 25 });
  });

  it('uses background job, failure, health, and support operation endpoints', () => {
    service.listBackgroundJobs().subscribe();
    const jobsReq = http.expectOne('/api/v1/system/background-jobs');
    expect(jobsReq.request.method).toBe('GET');
    jobsReq.flush([]);

    service.runBackgroundJobNow('NotificationDispatchJob', { reason: 'manual' }).subscribe();
    const runReq = http.expectOne('/api/v1/system/background-jobs/NotificationDispatchJob/run-now');
    expect(runReq.request.method).toBe('POST');
    expect(runReq.request.body.reason).toBe('manual');
    runReq.flush({ id: 'run-1', jobName: 'NotificationDispatchJob', triggerType: 'Manual', startedOnUtc: '2026-05-22T00:00:00Z', status: 'Queued' });

    service.retryBackgroundJob('NotificationDispatchJob', { failedRunId: 'run-1' }).subscribe();
    const retryReq = http.expectOne('/api/v1/system/background-jobs/NotificationDispatchJob/retry');
    expect(retryReq.request.method).toBe('POST');
    retryReq.flush({ id: 'run-2', jobName: 'NotificationDispatchJob', triggerType: 'Retry', startedOnUtc: '2026-05-22T00:00:00Z', status: 'Queued' });

    service.setBackgroundJobEnabled('NotificationDispatchJob', { isEnabled: false, reason: 'pause' }).subscribe();
    const enabledReq = http.expectOne('/api/v1/system/background-jobs/NotificationDispatchJob/enabled');
    expect(enabledReq.request.method).toBe('PATCH');
    enabledReq.flush({ jobName: 'NotificationDispatchJob', displayName: 'Notification Dispatch', status: 'Disabled', isEnabled: false, canRunNow: false, canRetry: false, concurrencyPolicy: 'SkipIfRunning', maxRetryCount: 3 });

    service.listFailedNotifications({ recipient: 'guest@example.test' }).subscribe();
    const failedNotificationsReq = http.expectOne('/api/v1/system/failed-notifications?recipient=guest@example.test');
    expect(failedNotificationsReq.request.method).toBe('GET');
    failedNotificationsReq.flush({ items: [], totalCount: 0, pageNumber: 1, pageSize: 25 });

    service.retryFailedNotification('notification-1', { reason: 'retry' }).subscribe();
    const retryNotificationReq = http.expectOne('/api/v1/system/failed-notifications/notification-1/retry');
    expect(retryNotificationReq.request.method).toBe('POST');
    retryNotificationReq.flush({ operationLogId: 'op-1', operationType: 'retry-failed-notification', status: 'Succeeded' });

    service.listFailedPayments({ hotelId: 'hotel-1' }).subscribe();
    const failedPaymentsReq = http.expectOne('/api/v1/system/failed-payments?hotelId=hotel-1');
    expect(failedPaymentsReq.request.method).toBe('GET');
    failedPaymentsReq.flush({ items: [], totalCount: 0, pageNumber: 1, pageSize: 25 });

    service.retryFailedPayment('payment-1', { hotelId: 'hotel-1', reason: 'gateway recovered' }).subscribe();
    const retryPaymentReq = http.expectOne('/api/v1/system/failed-payments/payment-1/retry');
    expect(retryPaymentReq.request.method).toBe('POST');
    retryPaymentReq.flush({ operationLogId: 'op-2', operationType: 'retry-failed-payment', status: 'Succeeded' });

    service.getSystemHealth().subscribe();
    const healthReq = http.expectOne('/api/v1/system/health');
    expect(healthReq.request.method).toBe('GET');
    healthReq.flush({ status: 'Healthy', checkedOnUtc: '2026-05-22T00:00:00Z', components: [] });

    service.recordSupportOperation('recalculate-inventory', { reason: 'mismatch' }).subscribe();
    const supportReq = http.expectOne('/api/v1/system/support-operations/recalculate-inventory');
    expect(supportReq.request.method).toBe('POST');
    supportReq.flush({ operationLogId: 'op-3', operationType: 'recalculate-inventory', status: 'Requested' });

    service.listSupportOperations({ page: 1, pageSize: 10 }).subscribe();
    const supportListReq = http.expectOne('/api/v1/system/support-operations?page=1&pageSize=10');
    expect(supportListReq.request.method).toBe('GET');
    supportListReq.flush({ items: [], totalCount: 0, pageNumber: 1, pageSize: 10 });

    service.listReadinessChecklistRuns({ environmentName: 'UAT' }).subscribe();
    const readinessReq = http.expectOne('/api/v1/system/readiness-checklists?environmentName=UAT');
    expect(readinessReq.request.method).toBe('GET');
    readinessReq.flush([]);

    service.listReadinessChecklistItems('run-1').subscribe();
    const readinessItemsReq = http.expectOne('/api/v1/system/readiness-checklists/run-1/items');
    expect(readinessItemsReq.request.method).toBe('GET');
    readinessItemsReq.flush([]);

    service.createReadinessChecklistRun({ environmentName: 'UAT', checklistType: 'GoLive' }).subscribe();
    const readinessCreateReq = http.expectOne('/api/v1/system/readiness-checklists');
    expect(readinessCreateReq.request.method).toBe('POST');
    readinessCreateReq.flush({ id: 'run-2', environmentName: 'UAT', checklistType: 'GoLive', status: 'InProgress', startedByUserId: 'user-1', startedOnUtc: '2026-05-22T00:00:00Z' });

    service.updateReadinessChecklistItem('run-1', 'item-1', { status: 'Passed', evidenceUrl: 'evidence' }).subscribe();
    const readinessUpdateReq = http.expectOne('/api/v1/system/readiness-checklists/run-1/items/item-1');
    expect(readinessUpdateReq.request.method).toBe('PATCH');
    readinessUpdateReq.flush({ id: 'item-1', runId: 'run-1', code: 'BACKUP', title: 'Backup', category: 'Deployment', status: 'Passed' });

    service.approveReadinessChecklistRun('run-1', { notes: 'approved' }).subscribe();
    const readinessApproveReq = http.expectOne('/api/v1/system/readiness-checklists/run-1/approve');
    expect(readinessApproveReq.request.method).toBe('POST');
    readinessApproveReq.flush({ id: 'run-1', environmentName: 'UAT', checklistType: 'GoLive', status: 'Approved', startedByUserId: 'user-1', startedOnUtc: '2026-05-22T00:00:00Z' });
  });

  it('parses standard API error envelopes from HttpErrorResponse', () => {
    const response = new HttpErrorResponse({
      status: 409,
      error: {
        success: false,
        message: 'Selected room type is no longer available.',
        errors: [{ code: 'ROOM_NOT_AVAILABLE', field: 'roomTypeId' }],
        traceId: 'trace-409',
      },
    });

    const parsed = service.parseStandardError(response);

    expect(parsed?.message).toBe('Selected room type is no longer available.');
    expect(parsed?.traceId).toBe('trace-409');
    expect(parsed?.errors[0].code).toBe('ROOM_NOT_AVAILABLE');
  });

  it('builds safe standard error messages without leaking tokens', () => {
    const message = service.standardErrorMessage({
      success: false,
      message: 'Payment failed token=abc123 password=open-sesame Bearer eyJ.mock',
      errors: [{ code: 'PAYMENT_FAILED' }],
      traceId: 'trace-token=raw-secret',
    });

    expect(message).toContain('Payment failed token=[redacted] password=[redacted] Bearer [redacted]');
    expect(message).toContain('Trace ID: trace-token=[redacted]');
    expect(message).not.toContain('abc123');
    expect(message).not.toContain('open-sesame');
    expect(message).not.toContain('eyJ.mock');
    expect(service.standardErrorMessage(null, 'Fallback')).toBe('Fallback');
  });
});
