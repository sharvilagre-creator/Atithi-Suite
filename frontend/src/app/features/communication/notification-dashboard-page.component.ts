import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import type { NotificationDashboard } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { channelLabel, t } from './communication-i18n';

@Component({
  selector: 'app-notification-dashboard-page',
  standalone: true,
  imports: [CommonModule, AmenityEmptyStateComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel communication-dashboard">
      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('communication.dashboard.unableToLoad', 'Unable to load notification dashboard')" [message]="error" />
      } @else {
        <header class="dashboard-heading">
          <section>
            <h4>{{ t('communication.dashboard.deliveryHealth', 'Delivery Health') }}</h4>
            <p>{{ t('communication.dashboard.queueDeliveryStatus', 'Queue, delivery, in-app, template, rule, and reminder status') }}</p>
          </section>
          <span class="health-pill" [class.review]="dashboard.failedCount > 0">
            {{ healthLabel() }}
          </span>
        </header>

        <section class="metric-grid">
          <article class="metric-card urgent">
            <span>{{ t('communication.dashboard.failed', 'Failed') }}</span>
            <strong>{{ dashboard.failedCount }}</strong>
            <small>{{ t('communication.dashboard.requiresAction', 'Requires action') }}</small>
          </article>
          <article class="metric-card warning">
            <span>{{ t('communication.dashboard.pending', 'Pending') }}</span>
            <strong>{{ dashboard.pendingCount }}</strong>
            <small>{{ t('communication.dashboard.awaitingDispatch', 'Awaiting dispatch') }}</small>
          </article>
          <article class="metric-card success">
            <span>{{ t('communication.dashboard.sentToday', 'Sent Today') }}</span>
            <strong>{{ dashboard.sentTodayCount }}</strong>
            <small>{{ t('communication.dashboard.deliveredByQueue', 'Delivered by queue') }}</small>
          </article>
          <article class="metric-card">
            <span>{{ t('communication.dashboard.unreadInApp', 'Unread In-app') }}</span>
            <strong>{{ dashboard.unreadInAppCount }}</strong>
            <small>{{ t('communication.dashboard.staffInbox', 'Staff inbox') }}</small>
          </article>
        </section>

        <section class="status-grid dashboard-panels">
          <article class="status-panel">
            <h4>{{ t('communication.dashboard.configuration', 'Configuration') }}</h4>
            <dl>
              <div><dt>{{ t('communication.dashboard.activeTemplates', 'Active Templates') }}</dt><dd>{{ dashboard.activeTemplateCount }}</dd></div>
              <div><dt>{{ t('communication.dashboard.activeRules', 'Active Rules') }}</dt><dd>{{ dashboard.activeRuleCount }}</dd></div>
              <div><dt>{{ t('communication.dashboard.enabledReminders', 'Enabled Reminders') }}</dt><dd>{{ dashboard.enabledReminderCount }}</dd></div>
            </dl>
          </article>
          <article class="status-panel">
            <h4>{{ t('communication.dashboard.operations', 'Operations') }}</h4>
            <dl>
              <div><dt>{{ t('communication.dashboard.skippedToday', 'Skipped Today') }}</dt><dd>{{ dashboard.skippedTodayCount }}</dd></div>
              <div><dt>{{ t('communication.dashboard.queueHealth', 'Queue Health') }}</dt><dd>{{ healthLabel() }}</dd></div>
              <div><dt>{{ t('communication.dashboard.dispatchMode', 'Dispatch Mode') }}</dt><dd>{{ t('communication.dashboard.storedQueue', 'Stored queue') }}</dd></div>
            </dl>
          </article>
          <article class="status-panel channel-panel">
            <h4>{{ t('communication.dashboard.channelReadiness', 'Channel Readiness') }}</h4>
            <section class="channel-strip" [attr.aria-label]="t('communication.dashboard.channelReadiness', 'Channel readiness')">
              <span>{{ channelLabel('Email') }}</span>
              <span>{{ channelLabel('SMS') }}</span>
              <span>{{ channelLabel('WhatsApp') }}</span>
              <span>{{ channelLabel('InApp') }}</span>
              <span>{{ channelLabel('Push') }}</span>
            </section>
          </article>
        </section>
      }
    </section>
  `,
  styles: [
    `
      .communication-dashboard {
        min-width: 0;
        gap: 14px;
      }

      .metric-grid,
      .status-grid {
        display: grid;
        gap: 14px;
      }

      .dashboard-heading {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 16px;
        padding: 14px 16px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .dashboard-heading h4 {
        margin: 0;
        color: #14263b;
        font-size: 16px;
      }

      .dashboard-heading p {
        margin: 4px 0 0;
        color: #62748a;
        font-size: 12px;
        font-weight: 700;
      }

      .health-pill {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        min-width: 104px;
        min-height: 28px;
        padding: 3px 10px;
        border: 1px solid #9fd4c3;
        background: #f2fbf7;
        color: #166534;
        font-size: 12px;
        font-weight: 900;
      }

      .health-pill.review {
        border-color: #fecaca;
        background: #fff7f7;
        color: #b42318;
      }

      .metric-grid {
        grid-template-columns: repeat(4, minmax(150px, 1fr));
      }

      .metric-card,
      .status-grid article {
        border: 1px solid #cfdbe8;
        border-radius: 8px;
        background: #fff;
        box-shadow: 0 1px 2px rgba(18, 38, 63, 0.05);
      }

      .metric-card {
        min-height: 94px;
        padding: 13px 14px;
        border-top: 4px solid #64748b;
      }

      .metric-card span,
      .status-grid dt {
        color: #64748b;
        font-size: 12px;
        font-weight: 700;
      }

      .metric-card strong {
        display: block;
        margin-top: 8px;
        color: #0f172a;
        font-size: 28px;
        line-height: 1;
      }

      .metric-card small {
        display: block;
        margin-top: 8px;
        color: #62748a;
        font-size: 11px;
        font-weight: 800;
      }

      .metric-card.urgent {
        border-top-color: #b42318;
      }

      .metric-card.urgent strong {
        color: #b42318;
      }

      .metric-card.warning {
        border-top-color: #b98422;
      }

      .metric-card.warning strong {
        color: #a15c07;
      }

      .metric-card.success {
        border-top-color: #0b6770;
      }

      .metric-card.success strong {
        color: #166534;
      }

      .status-grid {
        grid-template-columns: repeat(3, minmax(220px, 1fr));
      }

      .status-grid article {
        padding: 14px 16px;
      }

      .status-grid h4 {
        margin: 0 0 10px;
        color: #14263b;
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

      .channel-strip {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
      }

      .channel-strip span {
        display: inline-flex;
        min-height: 28px;
        align-items: center;
        justify-content: center;
        padding: 3px 10px;
        border: 1px solid #d9e2ec;
        background: #f8fafc;
        color: #14263b;
        font-size: 12px;
        font-weight: 900;
      }

      @media (max-width: 1100px) {
        .metric-grid,
        .status-grid {
          grid-template-columns: repeat(2, minmax(180px, 1fr));
        }
      }

      @media (max-width: 680px) {
        .dashboard-heading,
        .status-grid div {
          display: grid;
        }

        .metric-grid,
        .status-grid {
          grid-template-columns: 1fr;
        }

        .status-grid dd {
          text-align: left;
        }
      }
    `,
  ],
})
export class NotificationDashboardPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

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
        this.error = this.t('communication.dashboard.loadError', 'Dashboard metrics could not be loaded.');
        this.loading = false;
      },
    });
  }

  t(key: string, fallback: string) {
    return t(this.translations, key, fallback);
  }

  channelLabel(value: string) {
    return channelLabel(this.translations, value);
  }

  healthLabel() {
    return this.dashboard.failedCount === 0
      ? this.t('communication.dashboard.healthy', 'Healthy')
      : this.t('communication.dashboard.needsReview', 'Needs review');
  }
}
