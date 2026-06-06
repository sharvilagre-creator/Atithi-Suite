import { convertToParamMap, ActivatedRoute } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';
import { OtaCertificationChecklistPageComponent } from './ota-certification-checklist-page.component';

describe('OtaCertificationChecklistPageComponent', () => {
  let service: any;

  beforeEach(async () => {
    service = {
      checklists: vi.fn(() => of({ items: [{ checklistId: 'checklist-1', connectionName: 'Booking', checklistStatus: 'ReadyForApproval' }], totalCount: 1 })),
      checklist: vi.fn(() => of(detail())),
      runValidation: vi.fn(() => of({ success: true, message: 'Validated' })),
      approve: vi.fn(() => of({ success: true, message: 'Approved' })),
      markLive: vi.fn(() => of({ success: true, message: 'Live' })),
      suspend: vi.fn(() => of({ success: true, message: 'Suspended' })),
    };

    await TestBed.configureTestingModule({
      imports: [OtaCertificationChecklistPageComponent],
      providers: [
        { provide: OtaGoLiveReadinessService, useValue: service },
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap({ checklistId: 'checklist-1' }) } } },
      ],
    }).compileComponents();
  });

  it('renders item statuses, failed evidence, and history', () => {
    const fixture = TestBed.createComponent(OtaCertificationChecklistPageComponent);
    fixture.detectChanges();
    const root: HTMLElement = fixture.nativeElement;

    expect(root.textContent).toContain('Mapping failed');
    expect(root.textContent).toContain('RunValidation');
    expect(root.textContent).toContain('Failed');
    expect(service.checklist).toHaveBeenCalledWith('checklist-1');
  });

  it('runs validation and transition actions then refreshes detail', () => {
    const fixture = TestBed.createComponent(OtaCertificationChecklistPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.validate();
    component.approve();
    component.markLive();
    component.suspend();

    expect(service.runValidation).toHaveBeenCalledWith('checklist-1');
    expect(service.approve).toHaveBeenCalledWith('checklist-1');
    expect(service.markLive).toHaveBeenCalledWith('checklist-1');
    expect(service.suspend).toHaveBeenCalledWith('checklist-1');
    expect(service.checklist).toHaveBeenCalledTimes(5);
  });

  function detail() {
    return {
      checklistId: 'checklist-1',
      otaConnectionId: 'connection-1',
      connectionName: 'Booking',
      checklistStatus: 'ReadyForApproval',
      readinessScore: 70,
      requiredPassedItems: 1,
      requiredItems: 2,
      failedItems: 1,
      blockedItems: 0,
      items: [
        { requirement: 'Connection active', category: 'Connection', isRequired: true, itemStatus: 'Passed', evidence: 'Active' },
        { requirement: 'Mappings complete', category: 'Mapping', isRequired: true, itemStatus: 'Failed', failureReason: 'Mapping failed' },
      ],
      history: [{ action: 'RunValidation', fromStatus: 'Draft', toStatus: 'ReadyForApproval', createdOnUtc: '2026-06-06T00:00:00Z' }],
    } as any;
  }
});
