import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { OtaConnection } from '../../core/models/ota-integration.model';
import type { OtaTestScenario, OtaTestScenarioRun } from '../../core/models/ota-go-live-readiness.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';

@Component({
  selector: 'app-ota-test-scenarios-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Test Scenarios</h1>
          <p>{{ scenarios.length }} scenario(s)</p>
        </section>
        <section class="ota-actions">
          <select [(ngModel)]="connectionId" (change)="loadRuns()">
            <option value="">Select connection</option>
            <option *ngFor="let connection of connections" [value]="connection.otaConnectionId">{{ connection.connectionName }}</option>
          </select>
          <button type="button" class="ota-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <section class="ota-grid">
        <section class="ota-panel">
          <h2>Scenarios</h2>
          <article *ngFor="let scenario of scenarios" class="scenario-row">
            <section>
              <strong>{{ scenario.scenarioName }}</strong>
              <span>{{ scenario.category }} / {{ scenario.scenarioCode }}</span>
              <p>{{ scenario.expectedResult }}</p>
            </section>
            <button type="button" class="ota-button primary" (click)="run(scenario)">Run</button>
          </article>
        </section>

        <section class="ota-panel">
          <h2>Runs</h2>
          <div class="ota-table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Scenario</th>
                  <th>Status</th>
                  <th>Started</th>
                  <th>Duration</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let run of runs">
                  <td>{{ run.scenarioName }}</td>
                  <td><span class="ota-badge" [class.pass]="run.runStatus === 'Passed'" [class.fail]="run.runStatus === 'Failed'">{{ run.runStatus }}</span></td>
                  <td>{{ run.startedOnUtc | date: 'short' }}</td>
                  <td>{{ run.durationMs || 0 }} ms</td>
                </tr>
                <tr *ngIf="runs.length === 0"><td colspan="4">No scenario runs found.</td></tr>
              </tbody>
            </table>
          </div>
        </section>
      </section>

      <p *ngIf="message" class="ota-message">{{ message }}</p>
    </section>
  `,
  styles: [`
    .ota-page { display: grid; gap: 16px; padding: 16px; color: #172033; }
    .ota-toolbar, .ota-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .ota-toolbar { display: flex; justify-content: space-between; gap: 12px; align-items: end; flex-wrap: wrap; }
    .ota-actions { display: flex; gap: 8px; align-items: center; flex-wrap: wrap; }
    .ota-grid { display: grid; grid-template-columns: minmax(360px, 0.9fr) minmax(0, 1.1fr); gap: 16px; }
    h1, h2, p { margin: 0; } h1 { font-size: 22px; } h2 { font-size: 16px; margin-bottom: 12px; }
    p, span, td { color: #66768a; font-size: 12px; }
    select, button { min-height: 36px; border: 1px solid #cbd8e6; border-radius: 6px; background: #fff; padding: 0 10px; }
    .ota-button.primary { background: #1458d4; border-color: #1458d4; color: #fff; }
    .scenario-row { display: flex; justify-content: space-between; gap: 12px; border-bottom: 1px solid #edf2f7; padding: 12px 0; align-items: center; }
    .scenario-row section { display: grid; gap: 4px; }
    .ota-table-wrap { overflow-x: auto; } table { width: 100%; border-collapse: collapse; min-width: 520px; }
    th, td { border-bottom: 1px solid #edf2f7; padding: 10px; text-align: left; } th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    .ota-badge { display: inline-flex; border-radius: 999px; padding: 3px 8px; background: #e8f0ff; color: #1458d4; font-weight: 800; }
    .ota-badge.pass { background: #e8f7ee; color: #107a3d; } .ota-badge.fail { background: #ffe8e8; color: #a0272a; }
    .ota-message { color: #1458d4; font-weight: 800; }
    @media (max-width: 900px) { .ota-grid { grid-template-columns: 1fr; } }
  `],
})
export class OtaTestScenariosPageComponent implements OnInit {
  private readonly service = inject(OtaGoLiveReadinessService);
  private readonly ota = inject(OtaIntegrationService);

  connections: OtaConnection[] = [];
  scenarios: OtaTestScenario[] = [];
  runs: OtaTestScenarioRun[] = [];
  connectionId = '';
  message = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.ota.connections({ pageSize: 100 }).subscribe(result => {
      this.connections = result.items;
      this.connectionId ||= this.connections[0]?.otaConnectionId || '';
      this.loadRuns();
    });
    this.service.scenarios().subscribe(result => (this.scenarios = result));
  }

  loadRuns() {
    this.service.scenarioRuns({ connectionId: this.connectionId || null, pageSize: 50 }).subscribe(result => (this.runs = result.items));
  }

  run(scenario: OtaTestScenario) {
    if (!this.connectionId) {
      this.message = 'Select a connection.';
      return;
    }

    this.service.runScenario(scenario.otaTestScenarioId, { otaConnectionId: this.connectionId }).subscribe(result => {
      this.message = result.message;
      this.loadRuns();
    });
  }
}
