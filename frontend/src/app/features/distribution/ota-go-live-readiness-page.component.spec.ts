import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';
import { OtaGoLiveReadinessPageComponent } from './ota-go-live-readiness-page.component';

describe('OtaGoLiveReadinessPageComponent', () => {
  let readiness: any;
  let ota: any;

  beforeEach(async () => {
    readiness = {
      checklists: vi.fn(() => of({ items: [row()], totalCount: 1 })),
      createChecklist: vi.fn(() => of({ success: true, message: 'Created' })),
      runValidation: vi.fn(() => of({ success: true, message: 'Validated' })),
      approve: vi.fn(() => of({ success: true, message: 'Approved' })),
      markLive: vi.fn(() => of({ success: true, message: 'Live' })),
      suspend: vi.fn(() => of({ success: true, message: 'Suspended' })),
      disable: vi.fn(() => of({ success: true, message: 'Disabled' })),
      testConnection: vi.fn(() => of({ success: true, message: 'Tested' })),
      retryFailedSyncs: vi.fn(() => of({ success: true, message: 'Retried' })),
    };
    ota = {
      connections: vi.fn(() => of({ items: [{ otaConnectionId: 'connection-1', connectionName: 'Booking Sandbox' }], totalCount: 1 })),
    };

    await TestBed.configureTestingModule({
      imports: [OtaGoLiveReadinessPageComponent],
      providers: [
        { provide: OtaGoLiveReadinessService, useValue: readiness },
        { provide: OtaIntegrationService, useValue: ota },
        provideRouter([]),
      ],
    }).compileComponents();
  });

  it('renders readiness rows, blockers, and responsive action buttons', () => {
    const fixture = TestBed.createComponent(OtaGoLiveReadinessPageComponent);
    fixture.detectChanges();
    const root: HTMLElement = fixture.nativeElement;

    expect(root.textContent).toContain('Booking Sandbox');
    expect(root.textContent).toContain('Warning');
    expect(root.textContent).toContain('2 blocker(s)');
    expect(root.textContent).toContain('Validate');
    expect(root.textContent).toContain('Retry');
    expect(readiness.checklists).toHaveBeenCalledWith({ pageSize: 50 });
  });

  it('runs go-live and support actions from the row controls', () => {
    const fixture = TestBed.createComponent(OtaGoLiveReadinessPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const checklist = component.checklists[0];

    component.validate(checklist);
    component.approve(checklist);
    component.markLive(checklist);
    component.suspend(checklist);
    component.disable(checklist);
    component.test(checklist);
    component.retry(checklist);

    expect(readiness.runValidation).toHaveBeenCalledWith('checklist-1');
    expect(readiness.approve).toHaveBeenCalledWith('checklist-1');
    expect(readiness.markLive).toHaveBeenCalledWith('checklist-1');
    expect(readiness.suspend).toHaveBeenCalledWith('checklist-1', expect.objectContaining({ note: expect.any(String) }));
    expect(readiness.disable).toHaveBeenCalledWith('checklist-1', expect.objectContaining({ note: expect.any(String) }));
    expect(readiness.testConnection).toHaveBeenCalledWith('connection-1', expect.objectContaining({ reason: expect.any(String) }));
    expect(readiness.retryFailedSyncs).toHaveBeenCalledWith('connection-1', expect.objectContaining({ reason: expect.any(String) }));
  });

  it('creates a checklist and surfaces HTTP conflict messages', () => {
    readiness.checklists.mockReturnValueOnce(throwError(() => ({ error: { message: 'Conflict from API' } })));
    const fixture = TestBed.createComponent(OtaGoLiveReadinessPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    expect(component.message).toBe('Conflict from API');
    expect(component.messageType).toBe('error');

    component.connectionId = 'connection-1';
    component.create();
    expect(readiness.createChecklist).toHaveBeenCalledWith({ otaConnectionId: 'connection-1' });
  });

  function row() {
    return {
      checklistId: 'checklist-1',
      otaConnectionId: 'connection-1',
      hotelId: 'hotel-1',
      otaChannelId: 1,
      channelCode: 'BOOKING_COM',
      channelName: 'Booking.com',
      connectionName: 'Booking Sandbox',
      externalHotelCode: 'H100',
      environment: 'Sandbox',
      checklistStatus: 'ReadyForApproval',
      readinessStatus: 'Warning',
      readinessScore: 85,
      totalItems: 8,
      passedItems: 6,
      failedItems: 1,
      blockedItems: 1,
      requiredItems: 7,
      requiredPassedItems: 6,
      createdOnUtc: '2026-06-06T00:00:00Z',
    } as any;
  }
});
