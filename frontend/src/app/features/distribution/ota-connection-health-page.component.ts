import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import type { OtaConnectionHealthSnapshot } from '../../core/models/ota-go-live-readiness.model';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';

@Component({
  selector: 'app-ota-connection-health-page',
  standalone: true,
  imports: [CommonModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Connection Health</h1>
          <p>{{ totalCount }} connection(s)</p>
        </section>
        <button type="button" class="ota-button" (click)="load()">Refresh</button>
      </header>

      <section class="ota-panel">
        <div class="ota-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Connection</th>
                <th>Channel</th>
                <th>Health</th>
                <th>Credentials</th>
                <th>Mappings</th>
                <th>Queue</th>
                <th>Latest Error</th>
                <th>Captured</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of rows">
                <td>{{ row.connectionName }}</td>
                <td>{{ row.channelName }}</td>
                <td><span class="ota-badge" [class.pass]="row.healthStatus === 'Healthy'" [class.fail]="row.healthStatus === 'Down'">{{ row.healthStatus }}</span></td>
                <td>{{ row.credentialStatus }}</td>
                <td>{{ row.mappingStatus }}</td>
                <td>{{ row.pendingSyncCount }} pending / {{ row.failedSyncCount }} failed</td>
                <td>{{ row.latestErrorMessage || row.latestErrorCode || '-' }}</td>
                <td>{{ row.capturedOnUtc | date: 'short' }}</td>
                <td class="ota-actions">
                  <button type="button" class="ota-row-button" (click)="capture(row)">Capture</button>
                  <button type="button" class="ota-row-button" (click)="test(row)">Test</button>
                  <button type="button" class="ota-row-button" (click)="retry(row)">Retry</button>
                  <button type="button" class="ota-row-button" (click)="refresh(row)">Full ARI</button>
                </td>
              </tr>
              <tr *ngIf="rows.length === 0"><td colspan="9">No connection health snapshots found.</td></tr>
            </tbody>
          </table>
        </div>
      </section>

      <p *ngIf="message" class="ota-message">{{ message }}</p>
    </section>
  `,
  styles: [`
    .ota-page { display: grid; gap: 16px; padding: 16px; color: #172033; }
    .ota-toolbar, .ota-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .ota-toolbar { display: flex; justify-content: space-between; gap: 12px; align-items: center; }
    h1, p { margin: 0; } h1 { font-size: 22px; } p, td { color: #66768a; font-size: 12px; }
    button { min-height: 34px; border: 1px solid #cbd8e6; border-radius: 6px; background: #fff; padding: 0 9px; }
    .ota-table-wrap { overflow-x: auto; } table { width: 100%; border-collapse: collapse; min-width: 1040px; }
    th, td { border-bottom: 1px solid #edf2f7; padding: 10px; text-align: left; } th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    .ota-actions { display: flex; gap: 6px; flex-wrap: wrap; }
    .ota-row-button { font-size: 12px; min-height: 30px; }
    .ota-badge { display: inline-flex; border-radius: 999px; padding: 3px 8px; background: #e8f0ff; color: #1458d4; font-weight: 800; }
    .ota-badge.pass { background: #e8f7ee; color: #107a3d; } .ota-badge.fail { background: #ffe8e8; color: #a0272a; }
    .ota-message { color: #1458d4; font-weight: 800; }
  `],
})
export class OtaConnectionHealthPageComponent implements OnInit {
  private readonly service = inject(OtaGoLiveReadinessService);

  rows: OtaConnectionHealthSnapshot[] = [];
  totalCount = 0;
  message = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.service.health({ pageSize: 100 }).subscribe(result => {
      this.rows = result.items;
      this.totalCount = result.totalCount;
    });
  }

  capture(row: OtaConnectionHealthSnapshot) {
    this.service.captureHealth(row.otaConnectionId).subscribe(result => {
      this.message = `${result.connectionName} captured.`;
      this.load();
    });
  }

  test(row: OtaConnectionHealthSnapshot) {
    this.service.testConnection(row.otaConnectionId).subscribe(result => (this.message = result.message));
  }

  retry(row: OtaConnectionHealthSnapshot) {
    this.service.retryFailedSyncs(row.otaConnectionId).subscribe(result => {
      this.message = result.message;
      this.load();
    });
  }

  refresh(row: OtaConnectionHealthSnapshot) {
    this.service.fullAriRefresh(row.otaConnectionId, { syncTypes: ['FullAri'] }).subscribe(result => (this.message = result.message));
  }
}
