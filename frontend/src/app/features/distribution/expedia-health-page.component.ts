import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { ExpediaHealthSummary } from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-expedia-health-page',
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>Expedia Health</h1>
          <p>Connection, ARI, reservation, confirmation, and review status.</p>
        </section>
        <button type="button" class="ota-button primary" (click)="load()">Refresh</button>
      </header>

      <section class="ota-metrics">
        <article>
          <span>Connections</span>
          <strong>{{ rows.length }}</strong>
        </article>
        <article>
          <span>Failed sync</span>
          <strong>{{ totals.failedSync }}</strong>
        </article>
        <article>
          <span>Confirm failed</span>
          <strong>{{ totals.confirmationFailures }}</strong>
        </article>
        <article>
          <span>NeedsReview</span>
          <strong>{{ totals.needsReview }}</strong>
        </article>
      </section>

      <nav class="ota-actions">
        <a routerLink="/admin/distribution/ota-connections">Connections</a>
        <a routerLink="/admin/distribution/ota-mappings">Mappings</a>
        <a routerLink="/admin/distribution/ota-ari-monitor">ARI Monitor</a>
        <a routerLink="/admin/distribution/ota-imports">Imports</a>
        <a routerLink="/admin/distribution/ota-error-center">Error Center</a>
      </nav>

      <section class="ota-panel">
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
              <tr *ngFor="let row of rows">
                <td>{{ row.hotelName || row.connectionId }}</td>
                <td>{{ row.providerMode }} / {{ row.reservationManagementMode }}</td>
                <td><span class="ota-badge" [class.warn]="row.credentialStatus !== 'Configured'">{{ row.credentialStatus }}</span></td>
                <td><span class="ota-badge" [class.warn]="row.mappingStatus !== 'Complete'">{{ row.mappingStatus }}</span></td>
                <td>{{ row.lastAriSyncOnUtc ? (row.lastAriSyncOnUtc | date: 'short') : 'No sync' }}</td>
                <td>{{ row.lastReservationPullOnUtc ? (row.lastReservationPullOnUtc | date: 'short') : 'No pull' }}</td>
                <td>{{ row.pendingSyncCount }} pending / {{ row.failedSyncCount }} failed</td>
                <td>{{ row.reservationsImportedToday }} today / {{ row.confirmationFailureCount }} confirm failed</td>
              </tr>
              <tr *ngIf="!rows.length">
                <td colspan="8">No Expedia connections found.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <p *ngIf="error" class="ota-error">{{ error }}</p>
    </section>
  `,
  styles: [
    `
      .ota-page {
        display: grid;
        gap: 16px;
        padding: 16px;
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
      p {
        margin: 0;
      }

      h1 {
        font-size: 22px;
      }

      .ota-button,
      .ota-actions a {
        border: 1px solid #8fa4bc;
        border-radius: 6px;
        background: #fff;
        color: #172033;
        padding: 8px 12px;
        text-decoration: none;
        cursor: pointer;
      }

      .ota-button.primary {
        border-color: #1e6b5d;
        background: #1e6b5d;
        color: #fff;
      }

      .ota-actions,
      .ota-metrics {
        display: flex;
        flex-wrap: wrap;
        gap: 12px;
      }

      .ota-metrics article {
        min-width: 150px;
        border: 1px solid #d7e1ec;
        border-radius: 8px;
        background: #fff;
        padding: 12px;
      }

      .ota-metrics span {
        display: block;
        color: #5b6675;
        font-size: 12px;
      }

      .ota-metrics strong {
        font-size: 22px;
      }

      .ota-table-wrap {
        overflow-x: auto;
      }

      table {
        width: 100%;
        min-width: 920px;
        border-collapse: collapse;
      }

      th,
      td {
        border-bottom: 1px solid #e6edf4;
        padding: 10px;
        text-align: left;
        vertical-align: top;
      }

      .ota-badge {
        display: inline-flex;
        border-radius: 999px;
        background: #e7f5ef;
        color: #17664f;
        padding: 3px 8px;
        font-size: 12px;
      }

      .ota-badge.warn {
        background: #fff1d8;
        color: #7a4a00;
      }

      .ota-error {
        color: #a31919;
      }
    `,
  ],
})
export class ExpediaHealthPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);

  rows: ExpediaHealthSummary[] = [];
  error = '';

  get totals() {
    return {
      failedSync: this.rows.reduce((sum, row) => sum + row.failedSyncCount, 0),
      confirmationFailures: this.rows.reduce((sum, row) => sum + row.confirmationFailureCount, 0),
      needsReview: this.rows.reduce((sum, row) => sum + row.needsReviewCount, 0),
    };
  }

  ngOnInit() {
    this.load();
  }

  load() {
    this.error = '';
    this.ota.expediaHealth({ pageSize: 100 }).subscribe({
      next: result => (this.rows = result.items || []),
      error: () => (this.error = 'Expedia health could not be loaded.'),
    });
  }
}
