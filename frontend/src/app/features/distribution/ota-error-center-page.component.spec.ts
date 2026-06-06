import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaErrorCenterPageComponent } from './ota-error-center-page.component';

describe('OtaErrorCenterPageComponent', () => {
  let ota: any;

  beforeEach(async () => {
    ota = {
      connections: vi.fn(),
      errorCenter: vi.fn(),
      agodaHealth: vi.fn(),
      expediaHealth: vi.fn(),
      reconciliationRuns: vi.fn(),
      modificationReport: vi.fn(),
      resolveError: vi.fn(),
      createReconciliationRun: vi.fn(),
    };
    ota.connections.mockReturnValue(of({ items: [{ otaConnectionId: 'go-mmt-conn', hotelId: 'hotel-1', channelCode: 'GO_MMT', channelName: 'MakeMyTrip / Goibibo', connectionName: 'Go-MMT' }] }));
    ota.errorCenter.mockReturnValue(of({
      items: [
        {
          otaErrorLogId: 'err-1',
          channelCode: 'GO_MMT',
          errorSource: 'Cancellation',
          severity: 'Warning',
          errorCategory: 'GoMmtCancellation',
          errorCode: 'GO_MMT_CANCELLATION_BOOKING_NOT_FOUND',
          errorMessage: 'Go-MMT cancellation could not be matched.',
          relatedLink: '/admin/distribution/ota-imports?importId=import-1',
          relatedActionLabel: 'Open Go-MMT cancellation review',
          suggestedRetryAction: 'OpenCancellationReview',
          isResolved: false,
          createdOnUtc: '2026-06-02T10:00:00Z',
        },
        {
          otaErrorLogId: 'err-2',
          channelCode: 'EXPEDIA',
          errorSource: 'Import',
          severity: 'Error',
          errorCode: 'EXPEDIA_IMPORT_FAILED',
          errorMessage: 'Expedia import failed.',
          suggestedRetryAction: 'RetryReservationImport',
          isResolved: false,
          createdOnUtc: '2026-06-02T10:00:00Z',
        },
      ],
    }));
    ota.agodaHealth.mockReturnValue(of({ items: [] }));
    ota.expediaHealth.mockReturnValue(of({ items: [] }));
    ota.reconciliationRuns.mockReturnValue(of({ items: [] }));
    ota.modificationReport.mockReturnValue(of({ items: [{ externalReservationId: 'MMT-MOD-1', channelCode: 'GO_MMT', reviewStatus: 'NeedsReview', riskLevel: 'High', createdOnUtc: '2026-06-02T10:00:00Z' }] }));
    ota.resolveError.mockReturnValue(of({ success: true, message: 'Go-MMT action recorded.' }));
    ota.createReconciliationRun.mockReturnValue(of({ success: true, message: 'Queued' }));

    await TestBed.configureTestingModule({
      imports: [OtaErrorCenterPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: ota }, provideRouter([])],
    }).compileComponents();
  });

  it('filters Go-MMT errors and displays provider-specific actions', () => {
    const fixture = TestBed.createComponent(OtaErrorCenterPageComponent);
    fixture.componentInstance.providerFilter = 'GO_MMT';
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(root.textContent).toContain('GO_MMT_CANCELLATION_BOOKING_NOT_FOUND');
    expect(root.textContent).toContain('Open Go-MMT cancellation review');
    expect(root.textContent).toContain('OpenCancellationReview');
    expect(root.textContent).not.toContain('EXPEDIA_IMPORT_FAILED');
    expect(root.querySelector('.ota-badge.go-mmt')).toBeTruthy();
    expect(ota.errorCenter).toHaveBeenCalledWith(expect.objectContaining({ channelCode: 'GO_MMT' }));
  });

  it('opens related workflows, retries retry actions, and chooses Go-MMT reconciliation run type', () => {
    const fixture = TestBed.createComponent(OtaErrorCenterPageComponent);
    const router = TestBed.inject(Router);
    const navigateByUrl = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    fixture.detectChanges();

    const openRow = fixture.componentInstance.errors[0];
    const retryRow = fixture.componentInstance.errors[1];
    fixture.componentInstance.handleAction(openRow);
    fixture.componentInstance.handleAction(retryRow);
    fixture.componentInstance.createRun();

    expect(navigateByUrl).toHaveBeenCalledWith('/admin/distribution/ota-imports?importId=import-1');
    expect(ota.resolveError).toHaveBeenCalledWith('err-2', expect.objectContaining({ resolutionAction: 'RetryReservationImport' }));
    expect(ota.createReconciliationRun).toHaveBeenCalledWith(expect.objectContaining({ runType: 'GoMmtOperational' }));
  });
});
