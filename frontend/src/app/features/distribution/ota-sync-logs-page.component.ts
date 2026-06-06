import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { OtaAriSyncRequest, OtaConnection, OtaSyncLog, OtaSyncQueueItem } from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-ota-sync-logs-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Sync Queue</h1>
          <p>Queue manual ARI sync, retry failed work, and inspect provider request logs.</p>
        </section>
        <button type="button" class="ota-button" (click)="load()">Refresh</button>
      </header>

      <section class="ota-panel">
        <h2>Manual ARI Sync</h2>
        <section class="ota-form">
          <label>
            <span>Connection</span>
            <select [(ngModel)]="connectionId">
              <option value="">Select connection</option>
              <option *ngFor="let connection of connections" [value]="connection.otaConnectionId">{{ connection.connectionName }}</option>
            </select>
          </label>
          <label>
            <span>From date</span>
            <input type="date" [(ngModel)]="syncRequest.fromDate" />
          </label>
          <label>
            <span>To date</span>
            <input type="date" [(ngModel)]="syncRequest.toDate" />
          </label>
          <label>
            <span>Sync type</span>
            <select [(ngModel)]="syncType">
              <option>FullAri</option>
              <option>Availability</option>
              <option>Rate</option>
              <option>Restriction</option>
            </select>
          </label>
          <label>
            <span>Reason</span>
            <input [(ngModel)]="syncRequest.reason" />
          </label>
          <button type="button" class="ota-button primary" [disabled]="!connectionId" (click)="queue()">Queue Sync</button>
        </section>
      </section>

      <section class="ota-grid">
        <section class="ota-panel">
          <h2>Queue</h2>
          <section class="ota-table-wrap">
            <table class="ota-table">
              <thead>
                <tr>
                  <th>Sync</th>
                  <th>Status</th>
                  <th>Attempts</th>
                  <th>Scheduled</th>
                  <th>Error</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of queueRows">
                  <td>{{ row.syncType }}</td>
                  <td><span class="ota-badge">{{ row.queueStatus }}</span></td>
                  <td>{{ row.attemptCount }} / {{ row.maxAttempts }}</td>
                  <td>{{ row.scheduledOnUtc | date: 'short' }}</td>
                  <td>{{ row.lastErrorMessage || '-' }}</td>
                  <td><button type="button" class="ota-row-button" (click)="retry(row)">Retry</button></td>
                </tr>
              </tbody>
            </table>
          </section>
        </section>

        <section class="ota-panel">
          <h2>Sync Logs</h2>
          <section class="ota-table-wrap">
            <table class="ota-table">
              <thead>
                <tr>
                  <th>Started</th>
                  <th>Channel</th>
                  <th>Status</th>
                  <th>Duration</th>
                  <th>Provider Error</th>
                  <th>Correlation</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of logs">
                  <td>{{ row.startedOnUtc | date: 'short' }}</td>
                  <td>{{ row.channelCode }}</td>
                  <td><span class="ota-badge">{{ row.syncStatus }}</span></td>
                  <td>{{ row.durationMs || 0 }} ms</td>
                  <td>{{ row.providerErrorMessage || row.providerErrorCode || '-' }}</td>
                  <td>{{ row.correlationId || '-' }}</td>
                </tr>
              </tbody>
            </table>
          </section>
        </section>
      </section>

      <p *ngIf="message" class="ota-message">{{ message }}</p>
    </section>
  `,
  styles: [
    `
      .ota-page {
        display: grid;
        gap: 16px;
        padding: 16px;
      }

      .ota-toolbar,
      .ota-panel {
        border: 1px solid #d7e1ec;
        border-radius: 8px;
        background: #fff;
        padding: 16px;
      }

      .ota-toolbar,
      .ota-form {
        display: flex;
        align-items: end;
        justify-content: space-between;
        gap: 12px;
        flex-wrap: wrap;
      }

      h1,
      h2,
      p {
        margin: 0;
      }

      h1 {
        font-size: 22px;
      }

      h2 {
        margin-bottom: 12px;
        font-size: 16px;
      }

      p {
        color: #66768a;
        font-size: 13px;
      }

      label {
        display: grid;
        gap: 5px;
        min-width: 180px;
        color: #52657c;
        font-size: 12px;
        font-weight: 800;
      }

      input,
      select {
        min-height: 36px;
        border: 1px solid #bfd0df;
        border-radius: 6px;
        padding: 7px 9px;
      }

      .ota-grid {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
        gap: 16px;
      }

      .ota-table-wrap {
        overflow-x: auto;
      }

      .ota-table {
        width: 100%;
        min-width: 720px;
        border-collapse: collapse;
      }

      th,
      td {
        border-bottom: 1px solid #e3ebf3;
        padding: 10px;
        text-align: left;
        vertical-align: top;
      }

      th {
        color: #52657c;
        font-size: 12px;
        text-transform: uppercase;
      }

      .ota-badge {
        display: inline-flex;
        min-height: 24px;
        align-items: center;
        border: 1px solid #b7d8de;
        background: #f2fbfc;
        color: #0f6b73;
        padding: 2px 8px;
        font-weight: 900;
      }

      .ota-button,
      .ota-row-button {
        min-height: 34px;
        border: 1px solid #b9c9da;
        border-radius: 6px;
        background: #fff;
        color: #18324a;
        font-weight: 800;
        padding: 7px 11px;
        cursor: pointer;
      }

      .ota-button.primary {
        border-color: #0f6b73;
        background: #0f6b73;
        color: #fff;
      }

      .ota-message {
        color: #0f6b73;
        font-weight: 800;
      }

      @media (max-width: 1120px) {
        .ota-grid {
          grid-template-columns: 1fr;
        }
      }

      @media (max-width: 720px) {
        .ota-toolbar {
          display: grid;
        }
      }
    `,
  ],
})
export class OtaSyncLogsPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);

  connections: OtaConnection[] = [];
  queueRows: OtaSyncQueueItem[] = [];
  logs: OtaSyncLog[] = [];
  connectionId = '';
  syncType = 'FullAri';
  message = '';
  syncRequest: OtaAriSyncRequest = {
    syncTypes: ['FullAri'],
    fromDate: new Date().toISOString().slice(0, 10),
    toDate: new Date(Date.now() + 7 * 86400000).toISOString().slice(0, 10),
    reason: '',
  };

  ngOnInit() {
    this.ota.connections({ pageSize: 100, status: 'Active' }).subscribe(result => {
      this.connections = result.items;
      this.connectionId = result.items[0]?.otaConnectionId || '';
    });
    this.load();
  }

  load() {
    this.ota.syncQueue({ pageSize: 50 }).subscribe(result => (this.queueRows = result.items));
    this.ota.syncLogs({ pageSize: 50 }).subscribe(result => (this.logs = result.items));
  }

  queue() {
    this.ota.queueAriSync(this.connectionId, { ...this.syncRequest, syncTypes: [this.syncType] }).subscribe({
      next: result => {
        this.message = result.message || 'ARI sync queued.';
        this.load();
      },
      error: error => (this.message = error?.error?.message || 'ARI sync could not be queued.'),
    });
  }

  retry(row: OtaSyncQueueItem) {
    this.ota.retrySync(row.otaSyncQueueId).subscribe({
      next: result => {
        this.message = result.message || 'Retry queued.';
        this.load();
      },
      error: () => (this.message = 'Retry could not be queued.'),
    });
  }
}
