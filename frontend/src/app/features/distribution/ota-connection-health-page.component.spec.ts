import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';
import { OtaConnectionHealthPageComponent } from './ota-connection-health-page.component';

describe('OtaConnectionHealthPageComponent', () => {
  let service: any;

  beforeEach(async () => {
    service = {
      health: vi.fn(() => of({ items: [row()], totalCount: 1 })),
      captureHealth: vi.fn(() => of({ ...row(), connectionName: 'Booking' })),
      testConnection: vi.fn(() => of({ success: true, message: 'Tested' })),
      retryFailedSyncs: vi.fn(() => of({ success: true, message: 'Retried' })),
      fullAriRefresh: vi.fn(() => of({ success: true, message: 'Queued' })),
    };

    await TestBed.configureTestingModule({
      imports: [OtaConnectionHealthPageComponent],
      providers: [{ provide: OtaGoLiveReadinessService, useValue: service }],
    }).compileComponents();
  });

  it('renders status, filters through service query, failed counts, and stale capture states', () => {
    const fixture = TestBed.createComponent(OtaConnectionHealthPageComponent);
    fixture.detectChanges();
    const root: HTMLElement = fixture.nativeElement;

    expect(service.health).toHaveBeenCalledWith({ pageSize: 100 });
    expect(root.textContent).toContain('Warning');
    expect(root.textContent).toContain('2 pending / 1 failed');
    expect(root.textContent).toContain('Old snapshot');
  });

  it('runs capture and support actions', () => {
    const fixture = TestBed.createComponent(OtaConnectionHealthPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.capture(component.rows[0]);
    component.test(component.rows[0]);
    component.retry(component.rows[0]);
    component.refresh(component.rows[0]);

    expect(service.captureHealth).toHaveBeenCalledWith('connection-1');
    expect(service.testConnection).toHaveBeenCalledWith('connection-1');
    expect(service.retryFailedSyncs).toHaveBeenCalledWith('connection-1');
    expect(service.fullAriRefresh).toHaveBeenCalledWith('connection-1', { syncTypes: ['FullAri'] });
  });

  function row() {
    return {
      otaConnectionHealthSnapshotId: 'health-1',
      otaConnectionId: 'connection-1',
      hotelId: 'hotel-1',
      otaChannelId: 1,
      channelCode: 'BOOKING_COM',
      channelName: 'Booking.com',
      connectionName: 'Booking',
      healthStatus: 'Warning',
      credentialStatus: 'Configured',
      mappingStatus: 'Complete',
      ariStatus: 'Enabled',
      bookingImportStatus: 'Enabled',
      alertCount: 1,
      failedSyncCount: 1,
      pendingSyncCount: 2,
      needsReviewCount: 0,
      latestErrorMessage: 'Old snapshot',
      capturedOnUtc: '2026-05-01T00:00:00Z',
    } as any;
  }
});
