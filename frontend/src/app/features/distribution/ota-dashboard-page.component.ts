import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { AgodaHealthSummary, ExpediaHealthSummary, GoMmtHealthSummary, OtaDashboardSummary } from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';

@Component({
  selector: 'app-ota-dashboard-page',
  standalone: true,
  imports: [CommonModule, RouterLink, PmsScreenLoaderComponent],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Dashboard</h1>
          <p>Distribution health across connections, sync queue, imports, and errors.</p>
        </section>
        <button type="button" class="ota-button primary" (click)="load()" [disabled]="loading">Refresh</button>
      </header>

      @if (loading) {
        <app-pms-screen-loader message="Loading dashboard" subtext="Preparing OTA dashboard data."></app-pms-screen-loader>
      }

      <section class="ota-metrics">
        <article *ngFor="let metric of metrics" class="ota-metric">
          <span>{{ metric.label }}</span>
          <strong>{{ metric.value }}</strong>
        </article>
      </section>

      <section class="ota-actions">
        <a routerLink="/admin/distribution/ota-connections">Connections</a>
        <a routerLink="/admin/distribution/ota-mappings">Mappings</a>
        <a routerLink="/admin/distribution/ota-sync">Sync Queue</a>
        <a routerLink="/admin/distribution/ota-imports">Imports</a>
        <a routerLink="/admin/distribution/ota-error-center">Error Center</a>
        <a routerLink="/admin/distribution/expedia-health">Expedia Health</a>
        <a routerLink="/admin/distribution/go-mmt-health">Go-MMT Health</a>
        <a routerLink="/admin/distribution/ota-ari-matrix">ARI Matrix</a>
      </section>

      <section class="ota-panel">
        <h2>Latest Activity</h2>
        <dl class="ota-detail-grid">
          <div>
            <dt>Latest successful sync</dt>
            <dd>{{ summary?.latestSyncOnUtc ? (summary?.latestSyncOnUtc | date: 'short') : 'No sync yet' }}</dd>
          </div>
          <div>
            <dt>Latest processed import</dt>
            <dd>{{ summary?.latestImportOnUtc ? (summary?.latestImportOnUtc | date: 'short') : 'No import yet' }}</dd>
          </div>
        </dl>
      </section>

      <section class="ota-panel">
        <div class="ota-panel-heading">
          <h2>Agoda Health</h2>
          <span>{{ agodaHealth.length }} connection(s)</span>
        </div>
        <section class="ota-agoda-totals">
          <div>
            <span>Active tokens</span>
            <strong>{{ agodaTotals.activeTokens }}</strong>
          </div>
          <div>
            <span>Failed sync</span>
            <strong>{{ agodaTotals.failedSync }}</strong>
          </div>
          <div>
            <span>NeedsReview</span>
            <strong>{{ agodaTotals.needsReview }}</strong>
          </div>
          <div>
            <span>Imports today</span>
            <strong>{{ agodaTotals.importsToday }}</strong>
          </div>
        </section>
        <div class="ota-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Connection</th>
                <th>Mode</th>
                <th>Token</th>
                <th>IP</th>
                <th>Last ARI</th>
                <th>Last Poll</th>
                <th>Queue</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of agodaHealth">
                <td>{{ row.hotelName || row.connectionId }}</td>
                <td>{{ row.providerMode }}</td>
                <td><span class="ota-badge" [class.warn]="row.tokenStatus !== 'Active'">{{ row.tokenStatus }}</span></td>
                <td>{{ row.ipWhitelistStatus || 'NotRequired' }}</td>
                <td>{{ row.lastAriSyncOnUtc ? (row.lastAriSyncOnUtc | date: 'short') : 'No sync' }}</td>
                <td>{{ row.lastBookingPollOnUtc ? (row.lastBookingPollOnUtc | date: 'short') : 'No poll' }}</td>
                <td>{{ row.pendingSyncCount }} pending / {{ row.failedSyncCount }} failed</td>
              </tr>
              <tr *ngIf="!agodaHealth.length">
                <td colspan="7">No Agoda connections found.</td>
              </tr>
            </tbody>
          </table>
        </div>
        <p *ngIf="agodaError" class="ota-error">{{ agodaError }}</p>
      </section>

      <section class="ota-panel">
        <div class="ota-panel-heading">
          <h2>Expedia Health</h2>
          <span>{{ expediaHealth.length }} connection(s)</span>
        </div>
        <section class="ota-agoda-totals expedia">
          <div>
            <span>Configured credentials</span>
            <strong>{{ expediaTotals.configuredCredentials }}</strong>
          </div>
          <div>
            <span>Failed sync</span>
            <strong>{{ expediaTotals.failedSync }}</strong>
          </div>
          <div>
            <span>Confirm failed</span>
            <strong>{{ expediaTotals.confirmationFailures }}</strong>
          </div>
          <div>
            <span>NeedsReview</span>
            <strong>{{ expediaTotals.needsReview }}</strong>
          </div>
        </section>
        <div class="ota-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Connection</th>
                <th>Mode</th>
                <th>Credentials</th>
                <th>Mappings</th>
                <th>Last ARI</th>
                <th>Last Pull</th>
                <th>Queue</th>
                <th>Imports</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of expediaHealth">
                <td>{{ row.hotelName || row.connectionId }}</td>
                <td>{{ row.providerMode }} / {{ row.reservationManagementMode }}</td>
                <td><span class="ota-badge expedia" [class.warn]="row.credentialStatus !== 'Configured'">{{ row.credentialStatus }}</span></td>
                <td><span class="ota-badge expedia" [class.warn]="row.mappingStatus !== 'Complete'">{{ row.mappingStatus }}</span></td>
                <td>{{ row.lastAriSyncOnUtc ? (row.lastAriSyncOnUtc | date: 'short') : 'No sync' }}</td>
                <td>{{ row.lastReservationPullOnUtc ? (row.lastReservationPullOnUtc | date: 'short') : 'No pull' }}</td>
                <td>{{ row.pendingSyncCount }} pending / {{ row.failedSyncCount }} failed</td>
                <td>{{ row.reservationsImportedToday }} today / {{ row.confirmationFailureCount }} confirm failed</td>
              </tr>
              <tr *ngIf="!expediaHealth.length">
                <td colspan="8">No Expedia connections found.</td>
              </tr>
            </tbody>
          </table>
        </div>
        <p *ngIf="expediaError" class="ota-error">{{ expediaError }}</p>
      </section>

      <section class="ota-panel">
        <div class="ota-panel-heading">
          <h2>Go-MMT Health</h2>
          <span>{{ goMmtHealth.length }} connection(s)</span>
        </div>
        <section class="ota-agoda-totals go-mmt">
          <div>
            <span>ARI failed</span>
            <strong>{{ goMmtTotals.ariFailed }}</strong>
          </div>
          <div>
            <span>Bookings today</span>
            <strong>{{ goMmtTotals.bookingsToday }}</strong>
          </div>
          <div>
            <span>Payment pending</span>
            <strong>{{ goMmtTotals.paymentPending | number: '1.0-0' }}</strong>
          </div>
          <div>
            <span>GST pending</span>
            <strong>{{ goMmtTotals.gstPending }}</strong>
          </div>
        </section>
        <div class="ota-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Connection</th>
                <th>Status</th>
                <th>Brands</th>
                <th>ARI</th>
                <th>Bookings</th>
                <th>Payment</th>
                <th>GST</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of goMmtHealth">
                <td>{{ row.hotelName || row.connectionId }}</td>
                <td><span class="ota-badge go-mmt" [class.warn]="row.connectionStatus !== 'Active'">{{ row.connectionStatus }}</span></td>
                <td>{{ row.makeMyTripEnabled ? 'MMT' : '-' }} / {{ row.goibiboEnabled ? 'Goibibo' : '-' }}</td>
                <td>{{ row.ariPending }} pending / {{ row.ariFailed }} failed</td>
                <td>{{ row.bookingsToday }} today / {{ row.needsReview }} review</td>
                <td>{{ row.paymentPendingAmount | number: '1.0-2' }}</td>
                <td>{{ row.gstInvoicePending }} pending</td>
              </tr>
              <tr *ngIf="!goMmtHealth.length">
                <td colspan="7">No Go-MMT connections found.</td>
              </tr>
            </tbody>
          </table>
        </div>
        <p *ngIf="goMmtError" class="ota-error">{{ goMmtError }}</p>
      </section>

      <p *ngIf="error" class="ota-error">{{ error }}</p>
    </section>
  `,
  styles: [
    `
      .ota-page {
        position: relative;
        display: grid;
        gap: 16px;
        padding: 0 16px 16px;
        color: #172033;
      }

      .ota-toolbar,
      .ota-panel {
        border: 1px solid #d7e1ec;
        border-radius: 8px;
        background: #fff;
        padding: 16px;
      }

      .ota-toolbar {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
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
        color: #65758b;
        font-size: 13px;
        line-height: 1.5;
      }

      .ota-metrics {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
        gap: 12px;
      }

      .ota-metric {
        min-height: 96px;
        border: 1px solid #d7e1ec;
        border-radius: 8px;
        background: #fbfdff;
        padding: 14px;
      }

      .ota-metric span {
        display: block;
        color: #607086;
        font-size: 12px;
        font-weight: 800;
      }

      .ota-metric strong {
        display: block;
        margin-top: 10px;
        font-size: 28px;
      }

      .ota-actions {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
      }

      .ota-actions a,
      .ota-button {
        min-height: 36px;
        border: 1px solid #b9c9da;
        border-radius: 6px;
        background: #fff;
        color: #18324a;
        font-weight: 800;
        padding: 8px 12px;
        text-decoration: none;
        cursor: pointer;
      }

      .ota-button.primary {
        border-color: #0f6b73;
        background: #0f6b73;
        color: #fff;
      }

      .ota-detail-grid {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
        gap: 12px;
        margin: 0;
      }

      .ota-detail-grid div {
        min-width: 0;
      }

      dt {
        color: #607086;
        font-size: 12px;
        font-weight: 800;
      }

      dd {
        margin: 4px 0 0;
        font-weight: 800;
      }

      .ota-panel-heading {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        margin-bottom: 12px;
      }

      .ota-panel-heading span {
        color: #607086;
        font-size: 12px;
        font-weight: 800;
      }

      .ota-agoda-totals {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(130px, 1fr));
        gap: 8px;
        margin-bottom: 12px;
      }

      .ota-agoda-totals div {
        border: 1px solid #d7e1ec;
        border-radius: 6px;
        background: #f7fbf9;
        padding: 10px;
      }

      .ota-agoda-totals.expedia div {
        background: #f5fbff;
      }

      .ota-agoda-totals.go-mmt div {
        background: #f7fbf2;
      }

      .ota-agoda-totals span {
        display: block;
        color: #607086;
        font-size: 11px;
        font-weight: 800;
      }

      .ota-agoda-totals strong {
        display: block;
        margin-top: 6px;
        font-size: 20px;
      }

      .ota-table-wrap {
        overflow-x: auto;
      }

      table {
        width: 100%;
        min-width: 760px;
        border-collapse: collapse;
      }

      th,
      td {
        border-bottom: 1px solid #e2e8f0;
        padding: 10px 8px;
        text-align: left;
        white-space: nowrap;
      }

      th {
        color: #607086;
        font-size: 11px;
        text-transform: uppercase;
      }

      td {
        font-size: 13px;
      }

      .ota-badge {
        display: inline-flex;
        align-items: center;
        min-height: 24px;
        border-radius: 999px;
        background: #dff7ea;
        color: #116034;
        font-size: 12px;
        font-weight: 800;
        padding: 2px 8px;
      }

      .ota-badge.warn {
        background: #fff4d6;
        color: #875300;
      }

      .ota-badge.expedia {
        background: #e5f4ff;
        color: #174f70;
      }

      .ota-badge.go-mmt {
        background: #e7f5df;
        color: #32631e;
      }

      .ota-badge.expedia.warn {
        background: #fff4d6;
        color: #875300;
      }

      .ota-error {
        color: #b42318;
        font-weight: 800;
      }

      @media (max-width: 720px) {
        .ota-toolbar {
          display: grid;
        }
      }
    `,
  ],
})
export class OtaDashboardPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);

  summary: OtaDashboardSummary | null = null;
  agodaHealth: AgodaHealthSummary[] = [];
  expediaHealth: ExpediaHealthSummary[] = [];
  goMmtHealth: GoMmtHealthSummary[] = [];
  error = '';
  agodaError = '';
  expediaError = '';
  goMmtError = '';
  loading = false;
  private pendingDashboardLoads = 0;

  get metrics() {
    const summary = this.summary;
    return [
      { label: 'Active connections', value: summary?.activeConnections ?? 0 },
      { label: 'Pending sync', value: summary?.pendingSyncCount ?? 0 },
      { label: 'Failed sync', value: summary?.failedSyncCount ?? 0 },
      { label: 'NeedsReview', value: summary?.needsReviewCount ?? 0 },
      { label: 'Duplicate events', value: summary?.duplicateEventCount ?? 0 },
      { label: 'Open errors', value: summary?.openErrorCount ?? 0 },
      { label: 'Modification review', value: summary?.modificationNeedsReviewCount ?? 0 },
      { label: 'Modification failures', value: summary?.modificationFailedCount ?? 0 },
      { label: 'Auto-applied modifications', value: summary?.modificationAutoAppliedCount ?? 0 },
    ];
  }

  ngOnInit() {
    this.load();
  }

  load() {
    this.error = '';
    this.loadAgodaHealth();
    this.loadExpediaHealth();
    this.loadGoMmtHealth();
    this.trackLoad();
    this.ota.dashboard().subscribe({
      next: summary => (this.summary = summary),
      error: () => {
        this.error = 'OTA dashboard could not be loaded.';
        this.finishLoad();
      },
      complete: () => this.finishLoad(),
    });
  }

  loadAgodaHealth() {
    this.agodaError = '';
    this.trackLoad();
    this.ota.agodaHealth({ page: 1, pageSize: 5 }).subscribe({
      next: page => (this.agodaHealth = page.items || []),
      error: () => {
        this.agodaError = 'Agoda health could not be loaded.';
        this.finishLoad();
      },
      complete: () => this.finishLoad(),
    });
  }

  loadExpediaHealth() {
    this.expediaError = '';
    this.trackLoad();
    this.ota.expediaHealth({ page: 1, pageSize: 5 }).subscribe({
      next: page => (this.expediaHealth = page.items || []),
      error: () => {
        this.expediaError = 'Expedia health could not be loaded.';
        this.finishLoad();
      },
      complete: () => this.finishLoad(),
    });
  }

  loadGoMmtHealth() {
    this.goMmtError = '';
    this.trackLoad();
    this.ota.goMmtHealth({ page: 1, pageSize: 5 }).subscribe({
      next: page => (this.goMmtHealth = page.items || []),
      error: () => {
        this.goMmtError = 'Go-MMT health could not be loaded.';
        this.finishLoad();
      },
      complete: () => this.finishLoad(),
    });
  }

  private trackLoad() {
    this.pendingDashboardLoads += 1;
    this.loading = true;
  }

  private finishLoad() {
    this.pendingDashboardLoads = Math.max(0, this.pendingDashboardLoads - 1);
    this.loading = this.pendingDashboardLoads > 0;
  }

  get agodaTotals() {
    return this.agodaHealth.reduce(
      (totals, row) => ({
        activeTokens: totals.activeTokens + (row.tokenStatus === 'Active' ? 1 : 0),
        failedSync: totals.failedSync + row.failedSyncCount,
        needsReview: totals.needsReview + row.needsReviewCount,
        importsToday: totals.importsToday + row.bookingsImportedToday,
      }),
      { activeTokens: 0, failedSync: 0, needsReview: 0, importsToday: 0 }
    );
  }

  get expediaTotals() {
    return this.expediaHealth.reduce(
      (totals, row) => ({
        configuredCredentials: totals.configuredCredentials + (row.credentialStatus === 'Configured' ? 1 : 0),
        failedSync: totals.failedSync + row.failedSyncCount,
        confirmationFailures: totals.confirmationFailures + row.confirmationFailureCount,
        needsReview: totals.needsReview + row.needsReviewCount,
      }),
      { configuredCredentials: 0, failedSync: 0, confirmationFailures: 0, needsReview: 0 }
    );
  }

  get goMmtTotals() {
    return this.goMmtHealth.reduce(
      (totals, row) => ({
        ariFailed: totals.ariFailed + row.ariFailed,
        bookingsToday: totals.bookingsToday + row.bookingsToday,
        paymentPending: totals.paymentPending + row.paymentPendingAmount,
        gstPending: totals.gstPending + row.gstInvoicePending,
      }),
      { ariFailed: 0, bookingsToday: 0, paymentPending: 0, gstPending: 0 }
    );
  }
}
