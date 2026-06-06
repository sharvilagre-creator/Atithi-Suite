import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';
import { OtaMonitoringDashboardPageComponent } from './ota-monitoring-dashboard-page.component';

describe('OtaMonitoringDashboardPageComponent', () => {
  let service: any;

  beforeEach(async () => {
    service = {
      dashboard: vi.fn(() => of({ totalConnections: 4, healthyConnections: 2, degradedConnections: 1, downConnections: 1, openAlerts: 1, criticalAlerts: 1, failedSyncCount: 3, pendingSyncCount: 5 })),
      alerts: vi.fn(() => of({ items: [alert()], totalCount: 1 })),
      acknowledgeAlert: vi.fn(() => of({ success: true, message: 'Acknowledged' })),
      resolveAlert: vi.fn(() => of({ success: true, message: 'Resolved' })),
      ignoreAlert: vi.fn(() => of({ success: true, message: 'Ignored' })),
      escalateAlert: vi.fn(() => of({ success: true, message: 'Escalated' })),
      testConnection: vi.fn(() => of({ success: true, message: 'Tested' })),
      retryFailedSyncs: vi.fn(() => of({ success: true, message: 'Retried' })),
    };

    await TestBed.configureTestingModule({
      imports: [OtaMonitoringDashboardPageComponent],
      providers: [{ provide: OtaGoLiveReadinessService, useValue: service }],
    }).compileComponents();
  });

  it('renders KPI cards, alert panels, and support links', () => {
    const fixture = TestBed.createComponent(OtaMonitoringDashboardPageComponent);
    fixture.detectChanges();
    const root: HTMLElement = fixture.nativeElement;

    expect(root.textContent).toContain('Open Alerts');
    expect(root.textContent).toContain('Failed sync');
    expect(root.textContent).toContain('Escalate');
    expect(root.textContent).toContain('Retry');
    expect(service.alerts).toHaveBeenCalledWith({ pageSize: 100 });
  });

  it('runs alert lifecycle and support actions', () => {
    const fixture = TestBed.createComponent(OtaMonitoringDashboardPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const row = component.alerts[0];

    component.ack(row);
    component.resolve(row);
    component.ignore(row);
    component.escalate(row);
    component.test(row);
    component.retry(row);

    expect(service.acknowledgeAlert).toHaveBeenCalledWith('alert-1');
    expect(service.resolveAlert).toHaveBeenCalledWith('alert-1');
    expect(service.ignoreAlert).toHaveBeenCalledWith('alert-1', expect.objectContaining({ note: expect.any(String) }));
    expect(service.escalateAlert).toHaveBeenCalledWith('alert-1', expect.objectContaining({ note: expect.any(String) }));
    expect(service.testConnection).toHaveBeenCalledWith('connection-1', expect.objectContaining({ reason: expect.any(String) }));
    expect(service.retryFailedSyncs).toHaveBeenCalledWith('connection-1', expect.objectContaining({ reason: expect.any(String) }));
  });

  function alert() {
    return {
      otaOperationalAlertId: 'alert-1',
      otaConnectionId: 'connection-1',
      channelCode: 'BOOKING_COM',
      alertType: 'Sync',
      severity: 'Critical',
      alertStatus: 'Open',
      title: 'Failed sync',
      message: 'Sync failed',
      createdOnUtc: '2026-06-06T00:00:00Z',
    } as any;
  }
});
