import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import type { AgodaHealthSummary, ExpediaHealthSummary, OtaConnection, OtaErrorLog, OtaModificationReportRow, OtaReconciliationRun } from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-ota-error-center-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Error Center</h1>
          <p>Review failed sync, import, and webhook events, resolve operational errors, and start reconciliation runs.</p>
        </section>
        <button type="button" class="ota-button" (click)="load()">Refresh</button>
      </header>

      <section class="ota-panel">
        <section class="ota-form">
          <label>
            <span>Severity</span>
            <select [(ngModel)]="severity" (change)="load()">
              <option value="">All</option>
              <option>Error</option>
              <option>Warning</option>
              <option>Critical</option>
            </select>
          </label>
          <label>
            <span>Provider</span>
            <select [(ngModel)]="providerFilter" (change)="load()">
              <option value="">All</option>
              <option value="GO_MMT">Go-MMT</option>
              <option value="EXPEDIA">Expedia</option>
              <option value="AGODA">Agoda</option>
              <option value="BOOKING_COM">Booking.com</option>
            </select>
          </label>
          <label>
            <span>Source</span>
            <input [(ngModel)]="source" (keyup.enter)="load()" />
          </label>
          <button type="button" class="ota-button primary" (click)="load()">Search</button>
        </section>

        <section class="ota-table-wrap">
          <table class="ota-table">
            <thead>
              <tr>
                <th>Created</th>
                <th>Source</th>
                <th>Provider</th>
                <th>Severity</th>
                <th>Category</th>
                <th>Error</th>
                <th>Related</th>
                <th>Retry Action</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of errors">
                <td>{{ row.createdOnUtc | date: 'short' }}</td>
                <td>{{ row.errorSource }}</td>
                <td><span class="ota-badge" [class.expedia]="row.channelCode === 'EXPEDIA'" [class.agoda]="row.channelCode === 'AGODA'" [class.go-mmt]="row.channelCode === 'GO_MMT'">{{ row.channelCode || '-' }}</span></td>
                <td><span class="ota-badge">{{ row.severity }}</span></td>
                <td>{{ row.errorCategory || '-' }}</td>
                <td>
                  <strong>{{ row.errorCode || 'OTA_ERROR' }}</strong>
                  <span>{{ row.errorMessage }}</span>
                </td>
                <td>
                  <a *ngIf="row.relatedLink" [routerLink]="row.relatedLink" class="ota-link">{{ row.relatedActionLabel || row.relatedEntityType || 'Open' }}</a>
                  <span *ngIf="!row.relatedLink">{{ row.relatedEntityType || '-' }}</span>
                </td>
                <td>{{ row.suggestedRetryAction || '-' }}</td>
                <td>{{ row.isResolved ? 'Resolved' : 'Open' }}</td>
                <td>
                  <button type="button" class="ota-row-button" [disabled]="row.isResolved || (isOpenAction(row) && !row.relatedLink)" (click)="handleAction(row)">
                    {{ actionText(row) }}
                  </button>
                </td>
              </tr>
              <tr *ngIf="errors.length === 0">
                <td colspan="10">No matching OTA errors.</td>
              </tr>
            </tbody>
          </table>
        </section>
      </section>

      <section class="ota-panel">
        <section class="ota-panel-heading">
          <h2>Agoda Health</h2>
          <button type="button" class="ota-button primary" (click)="load()">Refresh Health</button>
        </section>
        <section class="ota-table-wrap">
          <table class="ota-table compact">
            <thead>
              <tr>
                <th>Connection</th>
                <th>Mode</th>
                <th>Token</th>
                <th>IP</th>
                <th>Sync</th>
                <th>Review</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of agodaHealth">
                <td>{{ row.connectionId }}</td>
                <td><span class="ota-badge agoda">{{ row.providerMode }}</span></td>
                <td>{{ row.tokenStatus }} {{ row.tokenExpiresOnUtc ? (row.tokenExpiresOnUtc | date: 'short') : '' }}</td>
                <td>{{ row.ipWhitelistStatus || '-' }}</td>
                <td>{{ row.pendingSyncCount }} pending / {{ row.failedSyncCount }} failed</td>
                <td>{{ row.needsReviewCount }}</td>
              </tr>
            </tbody>
          </table>
        </section>
      </section>

      <section class="ota-panel">
        <section class="ota-panel-heading">
          <h2>Expedia Health</h2>
          <a routerLink="/admin/distribution/expedia-health" class="ota-button">Open Health</a>
        </section>
        <section class="ota-table-wrap">
          <table class="ota-table compact">
            <thead>
              <tr>
                <th>Connection</th>
                <th>Mode</th>
                <th>Credentials</th>
                <th>Mappings</th>
                <th>Sync</th>
                <th>Reservations</th>
                <th>Confirm</th>
                <th>Review</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of expediaHealth">
                <td>{{ row.hotelName || row.connectionId }}</td>
                <td><span class="ota-badge expedia">{{ row.providerMode }}</span> {{ row.reservationManagementMode }}</td>
                <td>{{ row.credentialStatus }}</td>
                <td>{{ row.mappingStatus }}</td>
                <td>{{ row.pendingSyncCount }} pending / {{ row.failedSyncCount }} failed</td>
                <td>{{ row.reservationsImportedToday }} today / {{ row.lastReservationPullOnUtc ? (row.lastReservationPullOnUtc | date: 'short') : 'No pull' }}</td>
                <td>{{ row.confirmationFailureCount }} failed</td>
                <td>{{ row.needsReviewCount }}</td>
              </tr>
              <tr *ngIf="expediaHealth.length === 0">
                <td colspan="8">No Expedia health rows found.</td>
              </tr>
            </tbody>
          </table>
        </section>
      </section>

      <section class="ota-panel">
        <section class="ota-panel-heading">
          <h2>Reconciliation</h2>
          <button type="button" class="ota-button primary" [disabled]="!reconcileConnectionId" (click)="createRun()">Create Run</button>
        </section>
        <section class="ota-form">
          <label>
            <span>Connection</span>
            <select [(ngModel)]="reconcileConnectionId" (change)="syncSelectedHotel()">
              <option value="">Select connection</option>
              <option *ngFor="let connection of connections" [value]="connection.otaConnectionId">{{ connection.connectionName }}</option>
            </select>
          </label>
          <label>
            <span>From date</span>
            <input type="date" [(ngModel)]="fromDate" />
          </label>
          <label>
            <span>To date</span>
            <input type="date" [(ngModel)]="toDate" />
          </label>
          <label>
            <span>Run type</span>
            <input [value]="reconciliationRunType()" readonly />
          </label>
        </section>
        <section class="ota-table-wrap">
          <table class="ota-table">
            <thead>
              <tr>
                <th>Created</th>
                <th>Run Type</th>
                <th>Status</th>
                <th>Range</th>
                <th>Summary</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of reconciliationRuns">
                <td>{{ row.createdOnUtc | date: 'short' }}</td>
                <td>{{ row.runType }}</td>
                <td><span class="ota-badge">{{ row.runStatus }}</span></td>
                <td>{{ row.fromDate || '-' }} to {{ row.toDate || '-' }}</td>
                <td>{{ row.summaryJson || '-' }}</td>
              </tr>
            </tbody>
          </table>
        </section>
      </section>

      <section class="ota-panel">
        <section class="ota-panel-heading">
          <h2>Modification Report</h2>
          <button type="button" class="ota-button primary" (click)="load()">Refresh Report</button>
        </section>
        <section class="ota-form">
          <label>
            <span>Status</span>
            <select [(ngModel)]="modificationReportStatus" (change)="load()">
              <option value="">All</option>
              <option>NeedsReview</option>
              <option>AutoApplied</option>
              <option>Applied</option>
              <option>Failed</option>
            </select>
          </label>
          <label>
            <span>Risk</span>
            <select [(ngModel)]="modificationReportRisk" (change)="load()">
              <option value="">All</option>
              <option>Low</option>
              <option>Medium</option>
              <option>High</option>
              <option>Critical</option>
            </select>
          </label>
        </section>
        <section class="ota-table-wrap">
          <table class="ota-table">
            <thead>
              <tr>
                <th>Reservation</th>
                <th>Provider</th>
                <th>Status</th>
                <th>Risk</th>
                <th>Guest</th>
                <th>Payment</th>
                <th>Financial Impact</th>
                <th>Outcome</th>
                <th>Applied On</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of modificationReportRows">
                <td>{{ row.externalReservationId }}</td>
                <td><span class="ota-badge" [class.expedia]="row.channelCode === 'EXPEDIA'" [class.go-mmt]="row.channelCode === 'GO_MMT'">{{ row.channelCode || row.otaChannelName || '-' }}</span></td>
                <td><span class="ota-badge">{{ row.reviewStatus }}</span></td>
                <td>{{ row.riskLevel }}</td>
                <td>{{ row.guestName || '-' }}</td>
                <td>{{ row.paymentCollectType || '-' }} {{ row.expediaBusinessModel ? '/ ' + row.expediaBusinessModel : '' }}</td>
                <td>{{ row.financialImpactAmount ?? '-' }}</td>
                <td>{{ row.cancellationOutcome || row.modificationOutcome || row.needsReviewReason || '-' }}</td>
                <td>{{ row.appliedOnUtc ? (row.appliedOnUtc | date: 'short') : '-' }}</td>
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
      .ota-panel-heading,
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
        font-size: 16px;
      }

      p,
      td span {
        color: #66768a;
        font-size: 12px;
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

      .ota-table-wrap {
        margin-top: 14px;
        overflow-x: auto;
      }

      .ota-table {
        width: 100%;
        min-width: 860px;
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

      td strong {
        display: block;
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

      .ota-button:disabled,
      .ota-row-button:disabled {
        opacity: 0.55;
        cursor: not-allowed;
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

      .ota-badge.agoda {
        border-color: #91c7b1;
        background: #f3fbf6;
        color: #25664b;
      }

      .ota-badge.expedia {
        border-color: #7cb8d7;
        background: #eff8ff;
        color: #174f70;
      }

      .ota-badge.go-mmt {
        border-color: #9ab6e0;
        background: #f3f7ff;
        color: #284f8f;
      }

      .ota-link {
        color: #0f6b73;
        font-weight: 800;
        text-decoration: none;
      }

      .ota-message {
        color: #0f6b73;
        font-weight: 800;
      }
    `,
  ],
})
export class OtaErrorCenterPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);
  private readonly router = inject(Router);

  errors: OtaErrorLog[] = [];
  connections: OtaConnection[] = [];
  reconciliationRuns: OtaReconciliationRun[] = [];
  modificationReportRows: OtaModificationReportRow[] = [];
  agodaHealth: AgodaHealthSummary[] = [];
  expediaHealth: ExpediaHealthSummary[] = [];
  severity = '';
  providerFilter = '';
  source = '';
  modificationReportStatus = '';
  modificationReportRisk = '';
  reconcileConnectionId = '';
  reconcileHotelId = '';
  fromDate = new Date(Date.now() - 7 * 86400000).toISOString().slice(0, 10);
  toDate = new Date().toISOString().slice(0, 10);
  message = '';

  ngOnInit() {
    this.ota.connections({ pageSize: 100 }).subscribe(result => {
      this.connections = result.items;
      this.reconcileConnectionId = result.items[0]?.otaConnectionId || '';
      this.syncSelectedHotel();
    });
    this.load();
  }

  load() {
    this.ota.errorCenter({ status: this.severity || undefined, channelCode: this.providerFilter || undefined, search: this.source || undefined, pageSize: 50 }).subscribe(result => {
      this.errors = this.filterByProvider(result.items || []);
    });
    this.ota.agodaHealth({ pageSize: 25 }).subscribe(result => (this.agodaHealth = result.items));
    this.ota.expediaHealth({ pageSize: 25 }).subscribe(result => (this.expediaHealth = result.items || []));
    this.ota.reconciliationRuns({ pageSize: 25 }).subscribe(result => (this.reconciliationRuns = result.items));
    this.ota
      .modificationReport({ reviewStatus: this.modificationReportStatus || undefined, riskLevel: this.modificationReportRisk || undefined, pageSize: 25 })
      .subscribe(result => (this.modificationReportRows = result.items));
  }

  resolve(row: OtaErrorLog) {
    this.ota.resolveError(row.otaErrorLogId, { resolutionAction: 'MarkResolved', note: 'Resolved from Error Center.' }).subscribe({
      next: result => {
        this.message = result.message || 'Error resolved.';
        this.load();
      },
      error: () => (this.message = 'Error could not be resolved.'),
    });
  }

  handleAction(row: OtaErrorLog) {
    if (this.isOpenAction(row)) {
      if (row.relatedLink) {
        this.router.navigateByUrl(row.relatedLink);
      } else {
        this.message = 'Related OTA workflow is not available for this error.';
      }
      return;
    }

    this.retry(row);
  }

  retry(row: OtaErrorLog) {
    const action = row.suggestedRetryAction || 'MarkResolved';
    this.ota.resolveError(row.otaErrorLogId, { resolutionAction: action, note: `${action} from Error Center.` }).subscribe({
      next: result => {
        this.message = result.message || (action === 'MarkResolved' ? 'Error resolved.' : 'Retry action recorded.');
        this.load();
      },
      error: () => (this.message = 'Retry action could not be recorded.'),
    });
  }

  createRun() {
    this.syncSelectedHotel();
    this.ota
      .createReconciliationRun({
        hotelId: this.reconcileHotelId,
        otaConnectionId: this.reconcileConnectionId,
        runType: this.reconciliationRunType(),
        fromDate: this.fromDate,
        toDate: this.toDate,
      })
      .subscribe({
        next: result => {
          this.message = result.message || 'Reconciliation run created.';
          this.load();
        },
        error: error => (this.message = error?.error?.message || 'Reconciliation run could not be created.'),
      });
  }

  syncSelectedHotel() {
    const selected = this.connections.find(connection => connection.otaConnectionId === this.reconcileConnectionId);
    this.reconcileHotelId = selected?.hotelId || '';
  }

  reconciliationRunType() {
    if (this.isGoMmtConnection(this.reconcileConnectionId)) return 'GoMmtOperational';
    return this.isExpediaConnection(this.reconcileConnectionId) ? 'ExpediaOperational' : 'BookingReference';
  }

  actionText(row: OtaErrorLog) {
    const action = row.suggestedRetryAction || '';
    if (action.startsWith('Open')) return 'Open';
    if (action.startsWith('Retry')) return 'Retry';
    return 'Resolve';
  }

  isOpenAction(row: OtaErrorLog) {
    return (row.suggestedRetryAction || '').startsWith('Open');
  }

  private filterByProvider(rows: OtaErrorLog[]) {
    const provider = this.providerFilter.toUpperCase();
    if (!provider) return rows;
    return rows.filter(row => this.matchesProvider(row, provider));
  }

  private matchesProvider(row: OtaErrorLog, provider: string) {
    return row.channelCode?.toUpperCase() === provider ||
      row.errorSource?.toUpperCase().includes(provider) ||
      row.errorCode?.toUpperCase().includes(provider);
  }

  private isExpediaConnection(connectionId: string) {
    const selected = this.connections.find(connection => connection.otaConnectionId === connectionId);
    return selected?.channelCode === 'EXPEDIA' || selected?.channelName?.toLowerCase().includes('expedia');
  }

  private isGoMmtConnection(connectionId: string) {
    const selected = this.connections.find(connection => connection.otaConnectionId === connectionId);
    return selected?.channelCode === 'GO_MMT' ||
      selected?.channelName?.toLowerCase().includes('makemytrip') ||
      selected?.channelName?.toLowerCase().includes('goibibo');
  }
}
