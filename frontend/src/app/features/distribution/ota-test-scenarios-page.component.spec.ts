import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';
import { OtaTestScenariosPageComponent } from './ota-test-scenarios-page.component';

describe('OtaTestScenariosPageComponent', () => {
  let readiness: any;
  let ota: any;

  beforeEach(async () => {
    readiness = {
      scenarios: vi.fn(() => of([{ otaTestScenarioId: 'scenario-1', scenarioName: 'Connection test', scenarioCode: 'CONFIG_CONNECTION_TEST', category: 'Configuration', expectedResult: 'Pass' }])),
      scenarioRuns: vi.fn(() => of({ items: [{ scenarioName: 'Connection test', runStatus: 'Failed', startedOnUtc: '2026-06-06T00:00:00Z', durationMs: 5 }], totalCount: 1 })),
      runScenario: vi.fn(() => of({ success: true, message: 'Passed' })),
    };
    ota = {
      connections: vi.fn(() => of({ items: [{ otaConnectionId: 'connection-1', connectionName: 'Booking' }], totalCount: 1 })),
    };

    await TestBed.configureTestingModule({
      imports: [OtaTestScenariosPageComponent],
      providers: [
        { provide: OtaGoLiveReadinessService, useValue: readiness },
        { provide: OtaIntegrationService, useValue: ota },
      ],
    }).compileComponents();
  });

  it('loads scenarios, run history, and failure display', () => {
    const fixture = TestBed.createComponent(OtaTestScenariosPageComponent);
    fixture.detectChanges();
    const root: HTMLElement = fixture.nativeElement;

    expect(root.textContent).toContain('Connection test');
    expect(root.textContent).toContain('Failed');
    expect(readiness.scenarioRuns).toHaveBeenCalledWith(expect.objectContaining({ connectionId: 'connection-1', pageSize: 50 }));
  });

  it('runs a scenario for the selected connection and reloads history', () => {
    const fixture = TestBed.createComponent(OtaTestScenariosPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.run(component.scenarios[0]);

    expect(readiness.runScenario).toHaveBeenCalledWith('scenario-1', { otaConnectionId: 'connection-1' });
    expect(readiness.scenarioRuns).toHaveBeenCalledTimes(2);
  });
});
