import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { OtaSettlementDashboard } from '../../core/models/ota-settlement-finance.model';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';

@Component({
  selector: 'app-ota-settlement-dashboard-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, PmsScreenLoaderComponent],
  template: `
    <section class="settlement-page">
      <header class="settlement-toolbar">
        <section>
          <h1>OTA Settlement Dashboard</h1>
          <p>Open batches, unmatched lines, disputes, and posting readiness.</p>
        </section>
        <section class="toolbar-actions">
          <input type="date" [(ngModel)]="dateFrom" name="dateFrom" />
          <input type="date" [(ngModel)]="dateTo" name="dateTo" />
          <button type="button" class="button primary" (click)="load()" [disabled]="loading">Refresh</button>
        </section>
      </header>

      @if (loading) {
        <app-pms-screen-loader message="Loading dashboard" subtext="Preparing settlement dashboard data."></app-pms-screen-loader>
      }

      <section class="metrics">
        <article>
          <span>Expected</span>
          <strong>{{ dashboard?.expectedAmount ?? 0 | number: '1.0-2' }}</strong>
        </article>
        <article>
          <span>Settled</span>
          <strong>{{ dashboard?.settledAmount ?? 0 | number: '1.0-2' }}</strong>
        </article>
        <article>
          <span>Open</span>
          <strong>{{ dashboard?.openAmount ?? 0 | number: '1.0-2' }}</strong>
        </article>
        <article>
          <span>Disputed</span>
          <strong>{{ dashboard?.disputedAmount ?? 0 | number: '1.0-2' }}</strong>
        </article>
      </section>

      <nav class="quick-links">
        <a routerLink="/admin/distribution/ota-settlement-import">Import</a>
        <a routerLink="/admin/distribution/ota-settlement-workbench">Workbench</a>
        <a routerLink="/admin/distribution/ota-settlement-disputes">Disputes</a>
        <a routerLink="/admin/distribution/ota-settlement-bank-match">Bank Match</a>
      </nav>

      <section class="settlement-panel">
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>OTA</th>
                <th>Batches</th>
                <th>Expected</th>
                <th>Settled</th>
                <th>Disputed</th>
                <th>Unmatched</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of dashboard?.channelSummaries || []">
                <td>
                  <strong>{{ row.channelName || row.channelCode }}</strong>
                  <span>{{ row.channelCode }}</span>
                </td>
                <td>{{ row.batchCount }}</td>
                <td>{{ row.expectedAmount | number: '1.0-2' }}</td>
                <td>{{ row.settledAmount | number: '1.0-2' }}</td>
                <td>{{ row.disputedAmount | number: '1.0-2' }}</td>
                <td>{{ row.unmatchedLineCount }}</td>
              </tr>
              <tr *ngIf="!(dashboard?.channelSummaries || []).length">
                <td colspan="6">No settlement dashboard data found.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <p *ngIf="error" class="message error">{{ error }}</p>
    </section>
  `,
  styles: [`
    .settlement-page { position: relative; display: grid; gap: 16px; padding: 0 16px 16px; color: #172033; }
    .settlement-toolbar, .settlement-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .settlement-toolbar, .toolbar-actions, .quick-links { display: flex; align-items: end; justify-content: space-between; gap: 12px; flex-wrap: wrap; }
    h1, p { margin: 0; } h1 { font-size: 22px; }
    p, span, td { color: #66768a; font-size: 12px; }
    input, .button, .quick-links a { min-height: 36px; border: 1px solid #c6d4e2; border-radius: 6px; background: #fff; padding: 7px 10px; color: #18324a; font-weight: 800; text-decoration: none; }
    .button.primary { background: #1e6b5d; border-color: #1e6b5d; color: #fff; }
    .metrics { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
    .metrics article { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 14px; display: grid; gap: 6px; }
    .metrics strong { color: #172033; font-size: 24px; }
    .table-wrap { overflow-x: auto; } table { width: 100%; min-width: 720px; border-collapse: collapse; }
    th, td { border-bottom: 1px solid #e6edf4; padding: 10px; text-align: left; } th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    td span { display: block; }
    .message.error { color: #a31919; }
    @media (max-width: 760px) { .metrics { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
  `],
})
export class OtaSettlementDashboardPageComponent implements OnInit {
  private readonly settlements = inject(OtaSettlementFinanceService);

  dashboard: OtaSettlementDashboard | null = null;
  dateFrom = '';
  dateTo = '';
  error = '';
  loading = false;

  ngOnInit() {
    this.load();
  }

  load() {
    this.error = '';
    this.loading = true;
    this.settlements.dashboard({ dateFrom: this.dateFrom || null, dateTo: this.dateTo || null }).subscribe({
      next: result => {
        this.dashboard = result;
        this.loading = false;
      },
      error: error => {
        this.error = error?.error?.message || 'Settlement dashboard could not be loaded.';
        this.loading = false;
      },
    });
  }
}
