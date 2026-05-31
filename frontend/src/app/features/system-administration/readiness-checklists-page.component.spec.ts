import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { TranslationService } from '../../core/services/translation.service';
import { ReadinessChecklistsPageComponent } from './readiness-checklists-page.component';

class FakeProductionReadinessService {
  readonly run = {
    id: 'run-1',
    environmentName: 'UAT',
    checklistType: 'GoLive',
    status: 'Passed',
    startedByUserId: 'user-1',
    startedOnUtc: '2026-05-22T00:00:00Z',
  };

  readonly item = {
    id: 'item-1',
    runId: 'run-1',
    code: 'BACKUP-RESTORE',
    title: 'Database backup and restore validation completed',
    category: 'Deployment',
    status: 'Pending',
  };

  listReadinessChecklistRuns = vi.fn(() => of([this.run]));
  createReadinessChecklistRun = vi.fn(() => of({ ...this.run, id: 'run-2', status: 'InProgress' }));
  listReadinessChecklistItems = vi.fn(() => of([this.item]));
  updateReadinessChecklistItem = vi.fn(() => of({ ...this.item, status: 'Passed', evidenceUrl: 'evidence' }));
  approveReadinessChecklistRun = vi.fn(() => of({ ...this.run, status: 'Approved', approvedOnUtc: '2026-05-22T01:00:00Z' }));
  standardErrorMessage = vi.fn(() => 'Request failed.');
}

describe('ReadinessChecklistsPageComponent', () => {
  let fixture: ComponentFixture<ReadinessChecklistsPageComponent>;
  let service: FakeProductionReadinessService;

  beforeEach(async () => {
    service = new FakeProductionReadinessService();
    await TestBed.configureTestingModule({
      imports: [ReadinessChecklistsPageComponent],
      providers: [
        { provide: ProductionReadinessService, useValue: service },
        { provide: TranslationService, useValue: translationService() },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ReadinessChecklistsPageComponent);
    fixture.detectChanges();
  });

  it('renders checklist runs and loads selected items', () => {
    expect(fixture.nativeElement.textContent).toContain('Readiness Checklists');
    expect(fixture.nativeElement.textContent).toContain('GoLive');
    expect(fixture.nativeElement.textContent).toContain('Database backup and restore validation completed');
    expect(service.listReadinessChecklistItems).toHaveBeenCalledWith('run-1');
  });

  it('creates, saves, and approves checklist evidence', () => {
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
    buttons.find(button => button.textContent?.trim() === 'Save')!.click();
    buttons.find(button => button.textContent?.trim() === 'Approve')!.click();
    buttons.find(button => button.textContent?.trim() === 'New Run')!.click();

    expect(service.createReadinessChecklistRun).toHaveBeenCalledWith({ environmentName: 'UAT', checklistType: 'GoLive' });
    expect(service.updateReadinessChecklistItem).toHaveBeenCalledWith('run-1', 'item-1', { status: 'Pending', evidenceUrl: undefined, notes: undefined });
    expect(service.approveReadinessChecklistRun).toHaveBeenCalledWith('run-1', { notes: 'Approved from System Administration' });
  });

  it('shows standard error messages', () => {
    service.listReadinessChecklistRuns.mockReturnValue(throwError(() => ({ error: 'boom' })));
    const failedFixture = TestBed.createComponent(ReadinessChecklistsPageComponent);

    failedFixture.detectChanges();

    expect(failedFixture.nativeElement.textContent).toContain('Request failed.');
  });
});

function translationService() {
  return {
    translate: (key: string, params?: Record<string, string | number>) =>
      Object.entries(params ?? {}).reduce((message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)), key),
    translateOrDefault: (_key: string | undefined, fallback: string, params?: Record<string, string | number>) =>
      Object.entries(params ?? {}).reduce((message, [key, replacement]) => message.replaceAll(`{${key}}`, String(replacement)), fallback),
  };
}
