import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { OtaConnection } from '../../core/models/ota-integration.model';
import type { Observable } from 'rxjs';
import type { OtaApiResponse, OtaGoLiveChecklist, OtaGoLiveChecklistDetail, OtaReadinessValidationResult, OtaSupportActionResult } from '../../core/models/ota-go-live-readiness.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';

@Component({
  selector: 'app-ota-go-live-readiness-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Go-Live Readiness</h1>
          <p>{{ totalCount }} checklist(s)</p>
        </section>
        <section class="ota-actions">
          <select [(ngModel)]="connectionId">
            <option value="">Select connection</option>
            <option *ngFor="let connection of connections" [value]="connection.otaConnectionId">
              {{ connection.connectionName }}
            </option>
          </select>
          <button type="button" class="ota-button primary" (click)="create()">Create</button>
          <button type="button" class="ota-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <section class="ota-metrics">
        <article>
          <span>Ready</span>
          <strong>{{ count('ReadyForApproval') }}</strong>
        </article>
        <article>
          <span>Approved</span>
          <strong>{{ count('Approved') }}</strong>
        </article>
        <article>
          <span>Live</span>
          <strong>{{ count('Live') }}</strong>
        </article>
        <article>
          <span>Blocked</span>
          <strong>{{ blockedCount }}</strong>
        </article>
      </section>

      <section class="ota-panel">
        <div class="ota-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Connection</th>
                <th>Channel</th>
                <th>Environment</th>
                <th>Status</th>
                <th>Readiness</th>
                <th>Score</th>
                <th>Required</th>
                <th>Blockers</th>
                <th>Validated</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of checklists">
                <td>{{ row.connectionName }}</td>
                <td>{{ row.channelName }}</td>
                <td>{{ row.environment }}</td>
                <td><span class="ota-badge" [class.live]="row.checklistStatus === 'Live'" [class.warn]="row.failedItems || row.blockedItems">{{ row.checklistStatus }}</span></td>
                <td><span class="ota-badge" [class.live]="row.readinessStatus === 'Ready'" [class.warn]="row.readinessStatus === 'Warning'" [class.fail]="row.readinessStatus === 'NotReady'">{{ row.readinessStatus }}</span></td>
                <td>{{ row.readinessScore }}%</td>
                <td>{{ row.requiredPassedItems }} / {{ row.requiredItems }}</td>
                <td>{{ blockingLabel(row) }}</td>
                <td>{{ row.lastValidatedOnUtc ? (row.lastValidatedOnUtc | date: 'short') : '-' }}</td>
                <td class="row-actions">
                  <button type="button" class="ota-row-button" [disabled]="isBusy(row.checklistId)" (click)="validate(row)">Validate</button>
                  <button type="button" class="ota-row-button" [disabled]="isBusy(row.checklistId)" (click)="approve(row)">Approve</button>
                  <button type="button" class="ota-row-button" [disabled]="isBusy(row.checklistId)" (click)="markLive(row)">Live</button>
                  <button type="button" class="ota-row-button danger" [disabled]="isBusy(row.checklistId)" (click)="suspend(row)">Suspend</button>
                  <button type="button" class="ota-row-button danger" [disabled]="isBusy(row.checklistId)" (click)="disable(row)">Disable</button>
                  <button type="button" class="ota-row-button" [disabled]="isBusy(row.checklistId)" (click)="test(row)">Test</button>
                  <button type="button" class="ota-row-button" [disabled]="isBusy(row.checklistId)" (click)="retry(row)">Retry</button>
                  <a [routerLink]="['/admin/distribution/ota-certification-checklist']" [queryParams]="{ checklistId: row.checklistId }">Open</a>
                </td>
              </tr>
              <tr *ngIf="checklists.length === 0">
                <td colspan="10">No go-live checklists found.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <p *ngIf="loading" class="ota-message">Loading...</p>
      <p *ngIf="message" class="ota-message" [class.error]="messageType === 'error'">{{ message }}</p>
    </section>
  `,
  styles: [`
    .ota-page { display: grid; gap: 16px; padding: 16px; color: #172033; }
    .ota-toolbar, .ota-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .ota-toolbar { display: flex; justify-content: space-between; gap: 12px; align-items: end; flex-wrap: wrap; }
    .ota-actions { display: flex; gap: 8px; align-items: center; flex-wrap: wrap; }
    h1, p { margin: 0; } h1 { font-size: 22px; } p, span, td { color: #66768a; font-size: 12px; }
    select, button { min-height: 36px; border: 1px solid #cbd8e6; border-radius: 6px; background: #fff; padding: 0 10px; }
    .ota-button.primary { background: #1458d4; border-color: #1458d4; color: #fff; }
    .ota-metrics { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
    .ota-metrics article { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 14px; display: grid; gap: 6px; }
    .ota-metrics strong { font-size: 24px; color: #172033; }
    .ota-table-wrap { overflow-x: auto; } table { width: 100%; border-collapse: collapse; min-width: 860px; }
    th, td { border-bottom: 1px solid #edf2f7; padding: 10px; text-align: left; } th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    .ota-badge { display: inline-flex; border-radius: 999px; padding: 3px 8px; background: #e8f0ff; color: #1458d4; font-weight: 800; }
    .ota-badge.live { background: #e8f7ee; color: #107a3d; } .ota-badge.warn { background: #fff3df; color: #9a5b00; } .ota-badge.fail { background: #ffe8e8; color: #a0272a; }
    .row-actions { display: flex; gap: 6px; align-items: center; flex-wrap: wrap; min-width: 420px; }
    .ota-row-button { min-height: 30px; font-size: 12px; padding: 0 8px; }
    .ota-row-button.danger { color: #a0272a; }
    button:disabled { opacity: 0.55; cursor: wait; }
    .ota-message { color: #1458d4; font-weight: 800; }
    .ota-message.error { color: #a0272a; }
    @media (max-width: 760px) { .ota-metrics { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
  `],
})
export class OtaGoLiveReadinessPageComponent implements OnInit {
  private readonly readiness = inject(OtaGoLiveReadinessService);
  private readonly ota = inject(OtaIntegrationService);

  checklists: OtaGoLiveChecklist[] = [];
  connections: OtaConnection[] = [];
  connectionId = '';
  totalCount = 0;
  message = '';
  messageType: 'info' | 'error' = 'info';
  loading = false;
  activeActionId = '';

  get blockedCount() {
    return this.checklists.filter(row => row.failedItems > 0 || row.blockedItems > 0).length;
  }

  ngOnInit() {
    this.loadConnections();
    this.load();
  }

  load() {
    this.loading = true;
    this.readiness.checklists({ pageSize: 50 }).subscribe({
      next: result => {
        this.checklists = result.items;
        this.totalCount = result.totalCount;
        this.loading = false;
      },
      error: error => this.showError(error),
    });
  }

  loadConnections() {
    this.ota.connections({ pageSize: 100 }).subscribe({
      next: result => (this.connections = result.items),
      error: error => this.showError(error),
    });
  }

  create() {
    if (!this.connectionId) {
      this.message = 'Select a connection.';
      return;
    }

    this.readiness.createChecklist({ otaConnectionId: this.connectionId }).subscribe({
      next: result => this.afterAction(result.message),
      error: error => this.showError(error),
    });
  }

  count(status: string) {
    return this.checklists.filter(row => row.checklistStatus === status).length;
  }

  blockingLabel(row: OtaGoLiveChecklist) {
    const blockers = row.failedItems + row.blockedItems;
    return blockers ? `${blockers} blocker(s)` : '-';
  }

  validate(row: OtaGoLiveChecklist) {
    this.call(row, () => this.readiness.runValidation(row.checklistId));
  }

  approve(row: OtaGoLiveChecklist) {
    this.call(row, () => this.readiness.approve(row.checklistId));
  }

  markLive(row: OtaGoLiveChecklist) {
    this.call(row, () => this.readiness.markLive(row.checklistId));
  }

  suspend(row: OtaGoLiveChecklist) {
    this.call(row, () => this.readiness.suspend(row.checklistId, { note: 'Suspended from readiness overview' }));
  }

  disable(row: OtaGoLiveChecklist) {
    this.call(row, () => this.readiness.disable(row.checklistId, { note: 'Disabled from readiness overview' }));
  }

  test(row: OtaGoLiveChecklist) {
    this.call(row, () => this.readiness.testConnection(row.otaConnectionId, { reason: 'Readiness overview test' }));
  }

  retry(row: OtaGoLiveChecklist) {
    this.call(row, () => this.readiness.retryFailedSyncs(row.otaConnectionId, { reason: 'Readiness overview retry' }));
  }

  isBusy(checklistId: string) {
    return this.activeActionId === checklistId;
  }

  private call(
    row: OtaGoLiveChecklist,
    factory: () => Observable<OtaApiResponse<OtaGoLiveChecklistDetail | OtaReadinessValidationResult | OtaSupportActionResult>>
  ) {
    this.activeActionId = row.checklistId;
    factory().subscribe({
      next: result => this.afterAction(result.message || 'Done.'),
      error: error => this.showError(error),
    });
  }

  private afterAction(message: string) {
    this.messageType = 'info';
    this.message = message;
    this.activeActionId = '';
    this.load();
  }

  private showError(error: any) {
    this.loading = false;
    this.activeActionId = '';
    this.messageType = 'error';
    this.message = error?.error?.message || error?.message || 'OTA readiness action failed.';
  }
}
