import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import type {
  OtaAriValidationError,
  OtaConnection,
  OtaSyncLog,
  OtaSyncQueueItem,
} from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-ota-sync-monitor-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>ARI Sync Monitor</h1>
          <p>Queue health, retry controls, validation errors, and provider attempt logs.</p>
        </section>
        <button type="button" class="ota-button" (click)="load()">Refresh</button>
      </header>

      <section class="ota-panel">
        <section class="ota-filters">
          <label>
            <span>Connection</span>
            <select [(ngModel)]="connectionId" (change)="load()">
              <option value="">All active connections</option>
              <option *ngFor="let connection of connections" [value]="connection.otaConnectionId">
                {{ connection.connectionName }}
              </option>
            </select>
          </label>
          <label>
            <span>Channel</span>
            <select [(ngModel)]="channelCode" (change)="load()">
              <option value="">All channels</option>
              <option>AGODA</option>
              <option>EXPEDIA</option>
              <option>GO_MMT</option>
              <option>BOOKING_COM</option>
            </select>
          </label>
          <label>
            <span>Status</span>
            <select [(ngModel)]="status" (change)="load()">
              <option value="">All statuses</option>
              <option>Pending</option>
              <option>Processing</option>
              <option>Failed</option>
              <option>Success</option>
              <option>Cancelled</option>
            </select>
          </label>
          <label>
            <span>Sync type</span>
            <select [(ngModel)]="syncType" (change)="load()">
              <option value="">All sync types</option>
              <option>Availability</option>
              <option>Rate</option>
              <option>Restriction</option>
              <option>FullAri</option>
            </select>
          </label>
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
                  <th>Channel</th>
                  <th>Status</th>
                  <th>Date Range</th>
                  <th>Attempts</th>
                  <th>Correlation</th>
                  <th>Error</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of queueRows">
                  <td>{{ row.syncType }}</td>
                  <td><span class="ota-badge" [class.agoda]="row.channelCode === 'AGODA'" [class.expedia]="row.channelCode === 'EXPEDIA'" [class.go-mmt]="row.channelCode === 'GO_MMT'">{{ row.channelCode }}</span></td>
                  <td><span class="ota-badge" [class.failed]="row.queueStatus === 'Failed'">{{ row.queueStatus }}</span></td>
                  <td>{{ row.fromDate || '-' }} to {{ row.toDate || '-' }}</td>
                  <td>{{ row.attemptCount }} / {{ row.maxAttempts }}</td>
                  <td>{{ row.lastProviderCorrelationId || '-' }}</td>
                  <td>{{ row.lastErrorMessage || row.lastErrorCode || '-' }}</td>
                  <td class="ota-actions">
                    <button type="button" class="ota-row-button" (click)="retry(row)">Retry</button>
                    <button type="button" class="ota-row-button" (click)="cancel(row)">Cancel</button>
                    <button type="button" class="ota-row-button" *ngIf="isMappingRelated(row)" (click)="openMapping(row)">Map</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
          <p *ngIf="queueRows.length === 0" class="ota-empty">No queue items match the current filters.</p>
        </section>

        <section class="ota-panel">
          <h2>Validation Errors</h2>
          <section class="ota-table-wrap">
            <table class="ota-table compact">
              <thead>
                <tr>
                  <th>Code</th>
                  <th>Message</th>
                  <th>Status</th>
                  <th>Created</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of validationErrors">
                  <td>{{ row.errorCode }}</td>
                  <td>{{ row.errorMessage }}</td>
                  <td>{{ row.resolutionStatus }}</td>
                  <td>{{ row.createdOnUtc | date: 'short' }}</td>
                  <td><button type="button" class="ota-row-button" (click)="resolve(row)">Resolve</button></td>
                </tr>
              </tbody>
            </table>
          </section>
          <p *ngIf="validationErrors.length === 0" class="ota-empty">No open validation errors.</p>
        </section>
      </section>

      <section class="ota-panel">
        <h2>Attempt Logs</h2>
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
                <th>Payload</th>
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
                <td>
                  <details *ngIf="row.requestPayload || row.responsePayload" class="ota-payload">
                    <summary>View</summary>
                    <pre *ngIf="row.requestPayload">{{ row.requestPayload }}</pre>
                    <pre *ngIf="row.responsePayload">{{ row.responsePayload }}</pre>
                  </details>
                  <span *ngIf="!row.requestPayload && !row.responsePayload">-</span>
                </td>
              </tr>
            </tbody>
          </table>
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
      .ota-filters {
        display: flex;
        align-items: end;
        justify-content: space-between;
        gap: 12px;
        flex-wrap: wrap;
      }

      .ota-grid {
        display: grid;
        grid-template-columns: minmax(0, 1.2fr) minmax(320px, 0.8fr);
        gap: 16px;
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

      select {
        min-height: 36px;
        border: 1px solid #bfd0df;
        border-radius: 6px;
        padding: 7px 9px;
      }

      .ota-table-wrap {
        overflow-x: auto;
      }

      .ota-table {
        width: 100%;
        min-width: 720px;
        border-collapse: collapse;
      }

      .ota-table.compact {
        min-width: 560px;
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

      .ota-badge.failed {
        border-color: #efb4b4;
        background: #fff6f6;
        color: #a73333;
      }

      .ota-badge.agoda {
        border-color: #91c7b1;
        background: #f3fbf6;
        color: #25664b;
      }

      .ota-badge.expedia {
        border-color: #9eb7e4;
        background: #f5f8ff;
        color: #244f9e;
      }

      .ota-badge.go-mmt {
        border-color: #a9c5a4;
        background: #f5fbf2;
        color: #32631e;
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

      .ota-actions {
        display: flex;
        gap: 6px;
      }

      .ota-payload {
        max-width: 280px;
      }

      .ota-payload pre {
        max-height: 120px;
        overflow: auto;
        white-space: pre-wrap;
        word-break: break-word;
        margin: 6px 0 0;
        border: 1px solid #d7e1ec;
        border-radius: 6px;
        background: #f8fafc;
        padding: 8px;
        color: #18324a;
        font-size: 11px;
      }

      .ota-message {
        color: #0f6b73;
        font-weight: 800;
      }

      .ota-empty {
        margin-top: 12px;
      }

      @media (max-width: 1120px) {
        .ota-grid {
          grid-template-columns: 1fr;
        }
      }

      @media (max-width: 720px) {
        .ota-toolbar,
        .ota-filters {
          display: grid;
          justify-content: stretch;
        }
      }
    `,
  ],
})
export class OtaSyncMonitorPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);
  private readonly router = inject(Router);

  connections: OtaConnection[] = [];
  queueRows: OtaSyncQueueItem[] = [];
  validationErrors: OtaAriValidationError[] = [];
  logs: OtaSyncLog[] = [];
  connectionId = '';
  channelCode = '';
  status = '';
  syncType = '';
  message = '';

  ngOnInit() {
    this.ota.connections({ pageSize: 100, status: 'Active' }).subscribe(result => (this.connections = result.items));
    this.load();
  }

  load() {
    const filter = {
      connectionId: this.connectionId || null,
      status: this.status || null,
      search: this.syncType || null,
      pageSize: 50,
    };
    this.ota.ariSyncQueue(filter).subscribe(result => (this.queueRows = this.filterChannel(result.items)));
    this.ota.ariSyncLogs(filter).subscribe(result => (this.logs = this.filterChannel(result.items)));
    this.ota.ariValidationErrors({ connectionId: this.connectionId || null, status: 'Open', pageSize: 50 }).subscribe(result => {
      this.validationErrors = result.items;
    });
  }

  retry(row: OtaSyncQueueItem) {
    this.ota.retryAriSync(row.otaSyncQueueId).subscribe({
      next: result => {
        this.message = result.message || 'Retry queued.';
        this.load();
      },
      error: error => (this.message = error?.error?.message || 'Retry could not be queued.'),
    });
  }

  cancel(row: OtaSyncQueueItem) {
    this.ota.cancelAriSync(row.otaSyncQueueId).subscribe({
      next: result => {
        this.message = result.message || 'Queue item cancelled.';
        this.load();
      },
      error: error => (this.message = error?.error?.message || 'Queue item could not be cancelled.'),
    });
  }

  resolve(row: OtaAriValidationError) {
    this.ota.resolveAriValidationError(row.validationErrorId, { resolutionStatus: 'Resolved', remarks: 'Resolved from monitor' }).subscribe({
      next: () => {
        this.message = 'Validation error resolved.';
        this.load();
      },
      error: () => (this.message = 'Validation error could not be resolved.'),
    });
  }

  openMapping(row: OtaSyncQueueItem) {
    this.router.navigate(['/admin/distribution/ota-mappings'], { queryParams: { connectionId: row.otaConnectionId } });
  }

  isMappingRelated(row: OtaSyncQueueItem) {
    return row.channelCode === 'EXPEDIA' ||
      row.channelCode === 'GO_MMT' ||
      (row.lastErrorCode || '').toLowerCase().includes('mapping') ||
      (row.lastErrorMessage || '').toLowerCase().includes('mapping');
  }

  private filterChannel<T extends { channelCode?: string | null }>(rows: T[]): T[] {
    return this.channelCode ? rows.filter(row => row.channelCode === this.channelCode) : rows;
  }
}
