import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import type { NotificationDashboard } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-notification-dashboard-page',
  standalone: true,
  imports: [CommonModule, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel communication-dashboard">
      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load notification dashboard" [message]="error" />
      } @else {
        <section class="metric-grid">
          <article class="metric-card urgent">
            <span>Failed</span>
            <strong>{{ dashboard.failedCount }}</strong>
          </article>
          <article class="metric-card warning">
            <span>Pending</span>
            <strong>{{ dashboard.pendingCount }}</strong>
          </article>
          <article class="metric-card success">
            <span>Sent Today</span>
            <strong>{{ dashboard.sentTodayCount }}</strong>
          </article>
          <article class="metric-card">
            <span>Unread In-app</span>
            <strong>{{ dashboard.unreadInAppCount }}</strong>
          </article>
        </section>

        <section class="status-grid">
          <article>
            <h4>Configuration</h4>
            <dl>
              <div><dt>Active Templates</dt><dd>{{ dashboard.activeTemplateCount }}</dd></div>
              <div><dt>Active Rules</dt><dd>{{ dashboard.activeRuleCount }}</dd></div>
              <div><dt>Enabled Reminders</dt><dd>{{ dashboard.enabledReminderCount }}</dd></div>
            </dl>
          </article>
          <article>
            <h4>Operations</h4>
            <dl>
              <div><dt>Skipped Today</dt><dd>{{ dashboard.skippedTodayCount }}</dd></div>
              <div><dt>Queue Health</dt><dd>{{ dashboard.failedCount === 0 ? 'Healthy' : 'Needs review' }}</dd></div>
              <div><dt>Dispatch Mode</dt><dd>Stored queue</dd></div>
            </dl>
          </article>
        </section>
      }
    </section>
  `,
  styles: [
    `
      .communication-dashboard {
        min-width: 0;
      }

      .metric-grid,
      .status-grid {
        display: grid;
        gap: 12px;
      }

      .metric-grid {
        grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
      }

      .metric-card,
      .status-grid article {
        border: 1px solid #dbe3ef;
        border-radius: 8px;
        background: #fff;
      }

      .metric-card {
        padding: 14px;
      }

      .metric-card span,
      .status-grid dt {
        color: #64748b;
        font-size: 12px;
        font-weight: 700;
      }

      .metric-card strong {
        display: block;
        margin-top: 4px;
        color: #0f172a;
        font-size: 26px;
      }

      .metric-card.urgent strong {
        color: #b42318;
      }

      .metric-card.warning strong {
        color: #a15c07;
      }

      .metric-card.success strong {
        color: #166534;
      }

      .status-grid {
        grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
        margin-top: 14px;
      }

      .status-grid article {
        padding: 14px;
      }

      .status-grid h4 {
        margin: 0 0 10px;
        color: #0f172a;
        font-size: 15px;
      }

      .status-grid dl {
        display: grid;
        gap: 8px;
        margin: 0;
      }

      .status-grid div {
        display: flex;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .status-grid dd {
        margin: 0;
        color: #0f172a;
        font-weight: 700;
        text-align: right;
        overflow-wrap: anywhere;
      }
    `,
  ],
})
export class NotificationDashboardPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);

  dashboard: NotificationDashboard = {
    pendingCount: 0,
    failedCount: 0,
    sentTodayCount: 0,
    skippedTodayCount: 0,
    unreadInAppCount: 0,
    activeTemplateCount: 0,
    activeRuleCount: 0,
    enabledReminderCount: 0,
  };
  loading = false;
  error = '';

  ngOnInit() {
    this.loading = true;
    this.service.getNotificationDashboard().subscribe({
      next: dashboard => {
        this.dashboard = dashboard;
        this.loading = false;
      },
      error: () => {
        this.error = 'Dashboard metrics could not be loaded.';
        this.loading = false;
      },
    });
  }
}
