import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import type { OtaMonitoringDashboard, OtaOperationalAlert } from '../../core/models/ota-go-live-readiness.model';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';

@Component({
  selector: 'app-ota-monitoring-dashboard-page',
  standalone: true,
  imports: [CommonModule, PmsScreenLoaderComponent],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Monitoring Dashboard</h1>
          <p>{{ dashboard?.lastCapturedOnUtc ? (dashboard?.lastCapturedOnUtc | date: 'short') : 'No capture yet' }}</p>
        </section>
        <button type="button" class="ota-button" (click)="load()" [disabled]="loading">Refresh</button>
      </header>

      @if (loading) {
        <app-pms-screen-loader message="Loading dashboard" subtext="Preparing OTA monitoring data."></app-pms-screen-loader>
      }

      <section class="ota-metrics">
        <article><span>Total</span><strong>{{ dashboard?.totalConnections || 0 }}</strong></article>
        <article><span>Healthy</span><strong>{{ dashboard?.healthyConnections || 0 }}</strong></article>
        <article><span>Degraded</span><strong>{{ dashboard?.degradedConnections || 0 }}</strong></article>
        <article><span>Down</span><strong>{{ dashboard?.downConnections || 0 }}</strong></article>
        <article><span>Open Alerts</span><strong>{{ dashboard?.openAlerts || 0 }}</strong></article>
        <article><span>Critical</span><strong>{{ dashboard?.criticalAlerts || 0 }}</strong></article>
        <article><span>Failed Sync</span><strong>{{ dashboard?.failedSyncCount || 0 }}</strong></article>
        <article><span>Pending Sync</span><strong>{{ dashboard?.pendingSyncCount || 0 }}</strong></article>
      </section>

      <section class="ota-panel">
        <h2>Operational Alerts</h2>
        <div class="ota-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Title</th>
                <th>Channel</th>
                <th>Severity</th>
                <th>Status</th>
                <th>Created</th>
                <th>Message</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of alerts">
                <td>{{ row.title }}</td>
                <td>{{ row.channelCode || '-' }}</td>
                <td><span class="ota-badge" [class.fail]="row.severity === 'Critical'">{{ row.severity }}</span></td>
                <td>{{ row.alertStatus }}</td>
                <td>{{ row.createdOnUtc | date: 'short' }}</td>
                <td>{{ row.message }}</td>
                <td class="ota-actions">
                  <button type="button" class="ota-row-button" (click)="ack(row)">Ack</button>
                  <button type="button" class="ota-row-button" (click)="resolve(row)">Resolve</button>
                  <button type="button" class="ota-row-button" (click)="ignore(row)">Ignore</button>
                  <button type="button" class="ota-row-button" (click)="escalate(row)">Escalate</button>
                  <button *ngIf="row.otaConnectionId" type="button" class="ota-row-button" (click)="test(row)">Test</button>
                  <button *ngIf="row.otaConnectionId" type="button" class="ota-row-button" (click)="retry(row)">Retry</button>
                </td>
              </tr>
              <tr *ngIf="alerts.length === 0"><td colspan="7">No operational alerts found.</td></tr>
            </tbody>
          </table>
        </div>
      </section>

      <p *ngIf="message" class="ota-message">{{ message }}</p>
    </section>
  `,
  styles: [`
    .ota-page { position: relative; display: grid; gap: 16px; padding: 0 16px 16px; color: #172033; }
    .ota-toolbar, .ota-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .ota-toolbar { display: flex; justify-content: space-between; gap: 12px; align-items: center; }
    h1, h2, p { margin: 0; } h1 { font-size: 22px; } h2 { font-size: 16px; margin-bottom: 12px; }
    p, span, td { color: #66768a; font-size: 12px; }
    button { min-height: 34px; border: 1px solid #cbd8e6; border-radius: 6px; background: #fff; padding: 0 9px; }
    .ota-metrics { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
    .ota-metrics article { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 14px; display: grid; gap: 6px; }
    .ota-metrics strong { color: #172033; font-size: 22px; }
    .ota-table-wrap { overflow-x: auto; } table { width: 100%; border-collapse: collapse; min-width: 920px; }
    th, td { border-bottom: 1px solid #edf2f7; padding: 10px; text-align: left; } th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    .ota-actions { display: flex; gap: 6px; }
    .ota-row-button { min-height: 30px; font-size: 12px; }
    .ota-badge { display: inline-flex; border-radius: 999px; padding: 3px 8px; background: #e8f0ff; color: #1458d4; font-weight: 800; }
    .ota-badge.fail { background: #ffe8e8; color: #a0272a; }
    .ota-message { color: #1458d4; font-weight: 800; }
    @media (max-width: 760px) { .ota-metrics { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
  `],
})
export class OtaMonitoringDashboardPageComponent implements OnInit {
  private readonly service = inject(OtaGoLiveReadinessService);

  dashboard: OtaMonitoringDashboard | null = null;
  alerts: OtaOperationalAlert[] = [];
  message = '';
  loading = false;
  private pendingDashboardLoads = 0;

  ngOnInit() {
    this.load();
  }

  load() {
    this.trackLoad();
    this.service.dashboard().subscribe({
      next: result => (this.dashboard = result),
      error: () => {
        this.message = 'Monitoring dashboard could not be loaded.';
        this.finishLoad();
      },
      complete: () => this.finishLoad(),
    });
    this.trackLoad();
    this.service.alerts({ pageSize: 100 }).subscribe({
      next: result => (this.alerts = result.items),
      error: () => {
        this.message = 'Operational alerts could not be loaded.';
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

  ack(alert: OtaOperationalAlert) {
    this.service.acknowledgeAlert(alert.otaOperationalAlertId).subscribe(result => {
      this.message = result.message;
      this.load();
    });
  }

  resolve(alert: OtaOperationalAlert) {
    this.service.resolveAlert(alert.otaOperationalAlertId).subscribe(result => {
      this.message = result.message;
      this.load();
    });
  }

  ignore(alert: OtaOperationalAlert) {
    this.service.ignoreAlert(alert.otaOperationalAlertId, { note: 'Ignored from monitoring dashboard' }).subscribe(result => {
      this.message = result.message;
      this.load();
    });
  }

  escalate(alert: OtaOperationalAlert) {
    this.service.escalateAlert(alert.otaOperationalAlertId, { note: 'Escalated from monitoring dashboard' }).subscribe(result => {
      this.message = result.message;
      this.load();
    });
  }

  test(alert: OtaOperationalAlert) {
    if (!alert.otaConnectionId) return;
    this.service.testConnection(alert.otaConnectionId, { reason: 'Monitoring dashboard test' }).subscribe(result => {
      this.message = result.message;
      this.load();
    });
  }

  retry(alert: OtaOperationalAlert) {
    if (!alert.otaConnectionId) return;
    this.service.retryFailedSyncs(alert.otaConnectionId, { reason: 'Monitoring dashboard retry' }).subscribe(result => {
      this.message = result.message;
      this.load();
    });
  }
}
