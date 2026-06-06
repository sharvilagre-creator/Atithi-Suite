import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaSyncMonitorPageComponent } from './ota-sync-monitor-page.component';

describe('OtaSyncMonitorPageComponent', () => {
  let ota: any;

  beforeEach(async () => {
    ota = {
      connections: vi.fn(),
      ariSyncQueue: vi.fn(),
      ariSyncLogs: vi.fn(),
      ariValidationErrors: vi.fn(),
      retryAriSync: vi.fn(),
      cancelAriSync: vi.fn(),
      resolveAriValidationError: vi.fn(),
    } as unknown as any;
    ota.connections.mockReturnValue(of({ items: [{ otaConnectionId: 'connection-1', hotelId: 'hotel-1', connectionName: 'Booking' }], totalCount: 1 } as any));
    ota.ariSyncQueue.mockReturnValue(
      of({ items: [{ otaSyncQueueId: 'queue-1', syncType: 'Availability', queueStatus: 'Failed', scheduledOnUtc: '2026-06-01T00:00:00Z' }], totalCount: 1 } as any)
    );
    ota.ariSyncLogs.mockReturnValue(of({ items: [{ otaSyncLogId: 'log-1', syncStatus: 'Failed', requestPayload: '<xml />' }], totalCount: 1 } as any));
    ota.ariValidationErrors.mockReturnValue(
      of({ items: [{ validationErrorId: 'error-1', errorCode: 'OTA_ARI_RATE_MISSING', resolutionStatus: 'Open' }], totalCount: 1 } as any)
    );
    ota.retryAriSync.mockReturnValue(of({ success: true, message: 'Retry queued.' } as any));
    ota.cancelAriSync.mockReturnValue(of({ success: true, message: 'Queue item cancelled.' } as any));
    ota.resolveAriValidationError.mockReturnValue(of({ validationErrorId: 'error-1', resolutionStatus: 'Resolved' } as any));

    await TestBed.configureTestingModule({
      imports: [OtaSyncMonitorPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: ota }, provideRouter([])],
    }).compileComponents();
  });

  it('loads filters, queue rows, logs, payloads, validation errors, and empty states', () => {
    const fixture = TestBed.createComponent(OtaSyncMonitorPageComponent);
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(ota.ariSyncQueue).toHaveBeenCalledWith(expect.objectContaining({ pageSize: 50 }));
    expect(root.textContent).toContain('Retry');
    expect(root.textContent).toContain('Cancel');
    expect(root.textContent).toContain('OTA_ARI_RATE_MISSING');
    expect(root.textContent).toContain('<xml />');
    expect(root.querySelectorAll('select').length).toBeGreaterThanOrEqual(3);
    expect(root.textContent).toContain('GO_MMT');
  });

  it('retries, cancels, and resolves validation errors through monitor actions', () => {
    const fixture = TestBed.createComponent(OtaSyncMonitorPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.retry(component.queueRows[0]);
    component.cancel(component.queueRows[0]);
    component.resolve(component.validationErrors[0]);

    expect(ota.retryAriSync).toHaveBeenCalledWith('queue-1');
    expect(ota.cancelAriSync).toHaveBeenCalledWith('queue-1');
    expect(ota.resolveAriValidationError).toHaveBeenCalledWith('error-1', {
      resolutionStatus: 'Resolved',
      remarks: 'Resolved from monitor',
    });
  });

  it('treats Go-MMT queue rows as mapping-related for navigation actions', () => {
    const fixture = TestBed.createComponent(OtaSyncMonitorPageComponent);
    fixture.detectChanges();

    expect(
      fixture.componentInstance.isMappingRelated({
        otaSyncQueueId: 'queue-go-mmt',
        otaConnectionId: 'go-mmt-1',
        hotelId: 'hotel-1',
        otaChannelId: 4,
        channelCode: 'GO_MMT',
        syncType: 'Rate',
        queueStatus: 'Failed',
        attemptCount: 1,
        maxAttempts: 3,
        scheduledOnUtc: '2026-06-02T00:00:00Z',
      } as any)
    ).toBe(true);
  });
});
