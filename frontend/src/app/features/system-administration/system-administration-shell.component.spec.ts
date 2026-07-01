import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { TranslationService } from '../../core/services/translation.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { BackgroundJobsPageComponent } from './background-jobs-page.component';
import { SYSTEM_ADMINISTRATION_ROUTES } from './system-administration.routes';
import { SystemAdministrationShellComponent } from './system-administration-shell.component';

class FakeTranslationService {
  translate(key: string, params?: Record<string, string | number>) {
    return Object.entries(params ?? {}).reduce((message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)), key);
  }

  translateOrDefault(_key: string | undefined, fallback: string, params?: Record<string, string | number>) {
    return Object.entries(params ?? {}).reduce((message, [key, replacement]) => message.replaceAll(`{${key}}`, String(replacement)), fallback);
  }
}

class FakeProductionReadinessService {
  listBackgroundJobs = vi.fn(() => of([
    {
      jobName: 'NotificationDispatchJob',
      displayName: 'Notification Dispatch',
      scheduleExpression: '*/5 * * * *',
      lastRunOnUtc: '2026-05-22T00:00:00Z',
      nextRunOnUtc: '2026-05-22T00:10:00Z',
      status: 'Degraded',
      lastRunStatus: 'Failed',
      lastHeartbeatOnUtc: '2026-05-22T00:05:00Z',
      heartbeatStatus: 'Degraded',
      heartbeatMessage: 'Provider queue is backing up.',
      isEnabled: true,
      canRunNow: true,
      canRetry: true,
      concurrencyPolicy: 'SkipIfRunning',
      maxRetryCount: 3,
      errorMessage: 'Provider timeout',
    },
    {
      jobName: 'HousekeepingOverdueTaskJob',
      displayName: 'Housekeeping Overdue Task',
      scheduleExpression: 'Every 30 minutes',
      status: 'Degraded',
      lastRunStatus: 'Succeeded',
      heartbeatStatus: 'Degraded',
      heartbeatMessage: 'Found 2 overdue housekeeping task(s) across 2 hotel(s).',
      isEnabled: true,
      canRunNow: true,
      canRetry: true,
      concurrencyPolicy: 'SkipIfRunning',
      maxRetryCount: 3,
    },
  ]));
  listBackgroundJobRuns = vi.fn(() => of({
    items: [
      {
        id: 'run-1',
        jobName: 'NotificationDispatchJob',
        triggerType: 'Scheduled',
        startedOnUtc: '2026-05-22T00:00:00Z',
        status: 'Failed',
        errorMessage: 'Provider timeout',
      },
    ],
    totalCount: 1,
    pageNumber: 1,
    pageSize: 10,
  }));
  runBackgroundJobNow = vi.fn(() => of({}));
  retryBackgroundJob = vi.fn(() => of({}));
  setBackgroundJobEnabled = vi.fn(() => of({
    jobName: 'NotificationDispatchJob',
    displayName: 'Notification Dispatch',
    status: 'Disabled',
    isEnabled: false,
    canRunNow: false,
    canRetry: false,
    concurrencyPolicy: 'SkipIfRunning',
    maxRetryCount: 3,
  }));
  standardErrorMessage = vi.fn(() => 'Request failed.');
}

describe('SystemAdministrationShellComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SystemAdministrationShellComponent],
      providers: [
        provideRouter(SYSTEM_ADMINISTRATION_ROUTES),
        { provide: TranslationService, useClass: FakeTranslationService },
      ],
    }).compileComponents();
  });

  it('renders system administration route tabs', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    const fixture = TestBed.createComponent(SystemAdministrationShellComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.room-setup-tabs')).toBeNull();
    expect(shellTabStrip.tabs().map(item => item.label)).toEqual([
      'Audit Logs',
      'Error Logs',
      'Background Jobs',
      'Failed Notifications',
      'Failed Payments',
      'Inventory Tools',
      'Data Recalculation Tools',
      'System Health',
      'Readiness Checklists',
    ]);
  });
});

describe('BackgroundJobsPageComponent', () => {
  let fixture: ComponentFixture<BackgroundJobsPageComponent>;
  let service: FakeProductionReadinessService;

  beforeEach(async () => {
    service = new FakeProductionReadinessService();
    await TestBed.configureTestingModule({
      imports: [BackgroundJobsPageComponent],
      providers: [
        { provide: ProductionReadinessService, useValue: service },
        { provide: TranslationService, useClass: FakeTranslationService },
        provideRouter([]),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BackgroundJobsPageComponent);
    fixture.detectChanges();
  });

  it('renders job table and dispatches run actions', () => {
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
    const runNow = buttons.find(button => button.textContent?.trim() === 'Run now')!;
    const actionMenu = fixture.nativeElement.querySelector('.job-action-menu') as HTMLSelectElement;

    expect(fixture.nativeElement.textContent).toContain('Notification Dispatch');
    expect(fixture.nativeElement.textContent).toContain('Provider queue is backing up.');
    expect(fixture.nativeElement.textContent).toContain('Every 5 minutes');
    expect(fixture.nativeElement.textContent).toContain('Next Run');
    runNow.click();
    actionMenu.value = 'retry';
    actionMenu.dispatchEvent(new Event('change'));

    expect(service.runBackgroundJobNow).toHaveBeenCalledWith('NotificationDispatchJob', { reason: 'Manual admin run' });
    expect(service.retryBackgroundJob).toHaveBeenCalled();
  });

  it('asks for confirmation before disabling a job', () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const actionMenu = fixture.nativeElement.querySelector('.job-action-menu') as HTMLSelectElement;

    actionMenu.value = 'toggle';
    actionMenu.dispatchEvent(new Event('change'));

    expect(confirmSpy).toHaveBeenCalled();
    expect(service.setBackgroundJobEnabled).toHaveBeenCalledWith('NotificationDispatchJob', { isEnabled: false, reason: 'Disabled by admin' });
  });

  it('filters jobs by needs attention summary card and search text', () => {
    const component = fixture.componentInstance;

    component.setFilter('attention');
    component.searchTerm = 'housekeeping';
    fixture.detectChanges();

    expect(component.filteredJobs().map(job => job.jobName)).toEqual(['HousekeepingOverdueTaskJob']);
    expect(fixture.nativeElement.textContent).toContain('Housekeeping Overdue Task');
  });

  it('shows standard error message when load fails', () => {
    service.listBackgroundJobs.mockReturnValue(throwError(() => ({ error: 'boom' })));
    const failedFixture = TestBed.createComponent(BackgroundJobsPageComponent);

    failedFixture.detectChanges();

    expect(failedFixture.nativeElement.textContent).toContain('Request failed.');
  });
});
