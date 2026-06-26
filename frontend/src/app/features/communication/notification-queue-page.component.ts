import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { NotificationQueueDetail, NotificationQueueItem } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { channelLabel, countNoun, statusLabel, t } from './communication-i18n';

@Component({
  selector: 'app-notification-queue-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel notification-page queue-page">
      <header class="queue-filter-panel">
        <section class="queue-heading">
          <section>
            <h4>{{ t('communication.queue.workbench', 'Queue Workbench') }}</h4>
            <p>{{ queueStatus ? statusLabel(queueStatus) : t('master.allStatus', 'All Status') }} {{ t('communication.queue.awaitingDispatchReview', 'notifications awaiting dispatch review') }}</p>
          </section>
          <section class="queue-stats">
            <span>{{ totalCount }} {{ recordNoun(totalCount) }}</span>
            <span>{{ queueHealthLabel }}</span>
          </section>
        </section>

        <section class="queue-filter-grid">
          <label>
            <span>{{ t('communication.common.event', 'Event') }}</span>
            <input class="amenity-input" [(ngModel)]="eventCode" placeholder="BOOKING_CONFIRMED" (keyup.enter)="load()" />
          </label>
          <label>
            <span>{{ t('communication.common.channel', 'Channel') }}</span>
            <select class="amenity-select" [(ngModel)]="channel">
              <option value="">{{ t('communication.common.allChannels', 'All Channels') }}</option>
              <option *ngFor="let item of channels" [value]="item">{{ channelLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('common.status', 'Status') }}</span>
            <select class="amenity-select" [(ngModel)]="queueStatus">
              <option value="">{{ t('master.allStatus', 'All Status') }}</option>
              <option *ngFor="let item of statuses" [value]="item">{{ statusLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.recipient', 'Recipient') }}</span>
            <input class="amenity-input" [(ngModel)]="recipient" [placeholder]="t('communication.common.emailOrMobile', 'Email or mobile')" (keyup.enter)="load()" />
          </label>
          <section class="queue-actions">
            <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
            <button class="amenity-cancel-button" type="button" (click)="clearFilters()">{{ t('communication.common.clear', 'Clear') }}</button>
          </section>
        </section>
      </header>

      <nav class="communication-subtabs queue-status-tabs" [attr.aria-label]="t('communication.queue.statusAria', 'Queue status')">
        <button type="button" [class.active]="queueStatus === 'Pending'" (click)="setStatus('Pending')">
          <strong>{{ statusLabel('Pending') }}</strong>
          <span>{{ visibleLabel(pendingCount) }}</span>
        </button>
        <button type="button" [class.active]="queueStatus === 'Failed'" (click)="setStatus('Failed')">
          <strong>{{ statusLabel('Failed') }}</strong>
          <span>{{ visibleLabel(failedCount) }}</span>
        </button>
        <button type="button" [class.active]="queueStatus === 'Processing'" (click)="setStatus('Processing')">
          <strong>{{ t('communication.queue.retry', 'Retry') }}</strong>
          <span>{{ visibleLabel(retryCount) }}</span>
        </button>
      </nav>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('communication.queue.unableToLoad', 'Unable to load notification queue')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('communication.queue.noRows', 'No queued notifications found')" [message]="t('communication.queue.empty', 'Adjust filters or wait for new notification events.')" />
      } @else {
        <section class="queue-list-header">
          <h4>{{ t('communication.queue.queuedNotifications', 'Queued Notifications') }}</h4>
          <span>{{ t('communication.common.pageNumber', 'Page {page}', { page }) }}</span>
        </section>

        <section class="amenity-table-wrap queue-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid notification-grid queue-grid">
              <colgroup>
                <col class="schedule-col" />
                <col class="event-col" />
                <col class="channel-col" />
                <col class="recipient-col" />
                <col class="status-col" />
                <col class="attempt-col" />
                <col class="error-col" />
                <col class="action-col" />
              </colgroup>
              <thead>
                <tr>
                  <th>{{ t('communication.common.schedule', 'Schedule') }}</th>
                  <th>{{ t('communication.common.event', 'Event') }}</th>
                  <th>{{ t('communication.common.channel', 'Channel') }}</th>
                  <th>{{ t('communication.common.recipient', 'Recipient') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('communication.queue.attempts', 'Attempts') }}</th>
                  <th>{{ t('communication.queue.lastError', 'Last Error') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td [attr.data-label]="t('communication.common.schedule', 'Schedule')" class="schedule-cell">
                    <strong>{{ row.scheduledOnUtc | date: 'short' }}</strong>
                    <span>{{ createdOnLabel(row.createdOnUtc) }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.common.event', 'Event')" class="event-cell">
                    <code>{{ row.eventCode }}</code>
                    <span>{{ relatedLabel(row) }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.common.channel', 'Channel')"><span class="channel-badge">{{ channelLabel(row.channel) }}</span></td>
                  <td [attr.data-label]="t('communication.common.recipient', 'Recipient')" class="recipient-cell">
                    <strong>{{ row.recipientName || row.recipientType }}</strong>
                    <span>{{ row.recipientAddress }}</span>
                  </td>
                  <td [attr.data-label]="t('common.status', 'Status')"><span class="queue-badge" [ngClass]="statusClass(row.queueStatus)">{{ statusLabel(row.queueStatus) }}</span></td>
                  <td [attr.data-label]="t('communication.queue.attempts', 'Attempts')">
                    <span class="attempt-badge" [class.warning]="row.attemptCount >= row.maxAttempts">{{ row.attemptCount }} / {{ row.maxAttempts }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.queue.lastError', 'Last Error')" class="notification-error">{{ row.lastError || '-' }}</td>
                  <td class="amenity-actions queue-row-actions">
                    <button class="amenity-row-action" type="button" (click)="open(row)">{{ t('common.view', 'View') }}</button>
                    <button class="amenity-row-action" type="button" (click)="retry(row)">{{ t('communication.queue.retry', 'Retry') }}</button>
                    <button class="amenity-row-action warn" type="button" (click)="cancel(row)">{{ t('common.cancel', 'Cancel') }}</button>
                    <button class="amenity-row-action" type="button" (click)="skip(row)">{{ t('communication.queue.skip', 'Skip') }}</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="pageSize" [pageSizeOptions]="[20, 50, 100]" (page)="changePage($event)" />
        </section>
      }

      @if (selected) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="selected = null">
          <section class="amenity-modal notification-detail-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
            <header class="detail-modal-heading">
              <section>
                <h3 class="amenity-modal-title">{{ t('communication.queue.queuedNotification', 'Queued Notification') }}</h3>
                <p>{{ selected.eventCode }}</p>
              </section>
              <span class="queue-badge" [ngClass]="statusClass(selected.queueStatus)">{{ statusLabel(selected.queueStatus) }}</span>
            </header>
            <dl class="notification-detail-list">
              <div><dt>{{ t('communication.common.recipient', 'Recipient') }}</dt><dd>{{ selected.recipientAddress }}</dd></div>
              <div><dt>{{ t('communication.common.channel', 'Channel') }}</dt><dd>{{ channelLabel(selected.channel) }}</dd></div>
              <div><dt>{{ t('communication.provider.provider', 'Provider') }}</dt><dd>{{ selected.providerName || '-' }}</dd></div>
              <div><dt>{{ t('communication.queue.attempts', 'Attempts') }}</dt><dd>{{ selected.attemptCount }} / {{ selected.maxAttempts }}</dd></div>
            </dl>
            <section class="notification-message">
              <h4>{{ selected.subject || t('communication.common.noSubject', '(No subject)') }}</h4>
              <pre>{{ selected.body }}</pre>
            </section>
            <footer class="amenity-modal-actions">
              <button class="amenity-cancel-button" type="button" (click)="selected = null">{{ t('communication.common.close', 'Close') }}</button>
            </footer>
          </section>
        </section>
      }
    </section>
  `,
  styles: [
    `
      .queue-page {
        gap: 14px;
        min-width: 0;
      }

      .queue-filter-panel {
        display: grid;
        gap: 12px;
        padding: 13px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .queue-heading,
      .queue-list-header,
      .detail-modal-heading {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .queue-heading h4,
      .queue-list-header h4 {
        margin: 0;
        color: #14263b;
        font-size: 15px;
      }

      .queue-heading p,
      .detail-modal-heading p {
        margin: 3px 0 0;
        color: #62748a;
        font-size: 12px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .queue-stats {
        display: flex;
        flex-wrap: wrap;
        gap: 7px;
        justify-content: flex-end;
      }

      .queue-stats span,
      .queue-list-header span {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        min-height: 24px;
        padding: 3px 9px;
        border: 1px solid #d9e2ec;
        background: #f8fafc;
        color: #14263b;
        font-size: 12px;
        font-weight: 900;
        white-space: nowrap;
      }

      .queue-filter-grid {
        display: grid;
        grid-template-columns: repeat(4, minmax(150px, 1fr)) auto;
        gap: 10px;
        align-items: end;
        min-width: 0;
      }

      .queue-filter-grid label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .queue-filter-grid label > span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .queue-filter-grid input,
      .queue-filter-grid select {
        width: 100%;
        min-width: 0;
      }

      .queue-actions {
        display: flex;
        gap: 8px;
        justify-content: flex-end;
      }

      .queue-actions button {
        min-height: 38px;
        min-width: 94px;
      }

      .queue-status-tabs {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin: 0;
      }

      .queue-status-tabs button {
        display: inline-grid;
        gap: 1px;
        min-width: 118px;
        min-height: 52px;
        align-content: center;
        border: 1px solid #c8d6e5;
        border-radius: 6px;
        background: #fff;
        color: #314963;
        cursor: pointer;
        padding: 7px 11px;
        text-align: left;
      }

      .queue-status-tabs button.active {
        border-color: #0b6770;
        border-left: 4px solid #b98422;
        background: #f5fbfc;
        color: #062c55;
      }

      .queue-status-tabs strong {
        font-size: 13px;
        line-height: 1.1;
      }

      .queue-status-tabs span {
        color: #64748b;
        font-size: 11px;
        font-weight: 800;
      }

      .queue-table-wrap {
        border-color: #062c55;
      }

      .queue-table-wrap .amenity-table-scroll {
        max-height: clamp(330px, calc(100vh - 430px), 620px);
        overflow-x: auto;
      }

      .queue-grid {
        min-width: 980px;
      }

      .queue-grid .schedule-col {
        width: 15%;
      }

      .queue-grid .event-col {
        width: 17%;
      }

      .queue-grid .channel-col {
        width: 9%;
      }

      .queue-grid .recipient-col {
        width: 17%;
      }

      .queue-grid .status-col,
      .queue-grid .attempt-col {
        width: 9%;
      }

      .queue-grid .error-col {
        width: 15%;
      }

      .queue-grid .action-col {
        width: 9%;
      }

      .queue-grid td {
        vertical-align: top;
        overflow-wrap: anywhere;
      }

      .schedule-cell strong,
      .recipient-cell strong {
        display: block;
        color: #14263b;
        font-size: 13px;
        line-height: 1.25;
      }

      .schedule-cell span,
      .recipient-cell span,
      .event-cell span {
        display: block;
        margin-top: 3px;
        color: #6b7d91;
        font-size: 11px;
        font-weight: 800;
      }

      .event-cell code {
        color: #12324f;
        font-family: Consolas, 'Courier New', monospace;
        font-size: 12px;
        font-weight: 800;
        white-space: normal;
      }

      .channel-badge,
      .queue-badge,
      .attempt-badge {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        min-width: 72px;
        min-height: 24px;
        padding: 3px 8px;
        border: 1px solid #bcd4dd;
        background: #f2fbfc;
        color: #0b6770;
        font-size: 12px;
        font-weight: 900;
      }

      .queue-badge {
        border-color: #d9e2ec;
        background: #f8fafc;
        color: #14263b;
      }

      .queue-badge.pending {
        border-color: #fed7aa;
        background: #fff7ed;
        color: #9a3412;
      }

      .queue-badge.failed {
        border-color: #fecaca;
        background: #fff7f7;
        color: #b42318;
      }

      .queue-badge.sent {
        border-color: #9fd4c3;
        background: #f2fbf7;
        color: #166534;
      }

      .queue-badge.processing {
        border-color: #bfdbfe;
        background: #eff6ff;
        color: #1d4ed8;
      }

      .attempt-badge.warning {
        border-color: #fecaca;
        background: #fff7f7;
        color: #b42318;
      }

      .notification-error {
        max-width: 260px;
        color: #6b3840;
        font-size: 12px;
      }

      .queue-row-actions {
        align-items: flex-start;
        gap: 5px;
      }

      .notification-detail-modal {
        width: min(760px, calc(100vw - 32px));
      }

      .detail-modal-heading {
        margin-bottom: 14px;
      }

      .detail-modal-heading .amenity-modal-title {
        margin: 0;
      }

      .notification-detail-list {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
        gap: 12px;
        margin: 0 0 16px;
      }

      .notification-detail-list div {
        min-width: 0;
      }

      .notification-detail-list dt {
        color: #64748b;
        font-size: 12px;
        font-weight: 700;
      }

      .notification-detail-list dd {
        margin: 4px 0 0;
        overflow-wrap: anywhere;
      }

      .notification-message {
        border: 1px solid #dbe3ef;
        border-radius: 8px;
        background: #fbfdff;
        padding: 12px;
      }

      .notification-message h4 {
        margin: 0 0 8px;
        color: #14263b;
      }

      .notification-message pre {
        margin: 0;
        white-space: pre-wrap;
        overflow-wrap: anywhere;
        font-family: inherit;
      }

      @media (max-width: 1180px) {
        .queue-filter-grid {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .queue-actions {
          justify-content: flex-start;
        }
      }

      @media (max-width: 700px) {
        .queue-heading,
        .queue-list-header,
        .detail-modal-heading {
          display: grid;
        }

        .queue-stats {
          justify-content: flex-start;
        }

        .queue-filter-grid {
          grid-template-columns: 1fr;
        }

        .queue-status-tabs button {
          min-width: calc(50% - 4px);
        }
      }
    `,
  ],
})
export class NotificationQueuePageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

  readonly channels = ['Email', 'SMS', 'WhatsApp', 'Push', 'InApp'];
  readonly statuses = ['Pending', 'Processing', 'Sent', 'Failed', 'Cancelled', 'Skipped'];

  rows: NotificationQueueItem[] = [];
  selected: NotificationQueueDetail | null = null;
  eventCode = '';
  channel = '';
  queueStatus = '';
  recipient = '';
  page = 1;
  pageSize = 20;
  totalCount = 0;
  loading = false;
  error = '';

  get pendingCount() {
    return this.rows.filter(row => row.queueStatus === 'Pending').length;
  }

  get failedCount() {
    return this.rows.filter(row => row.queueStatus === 'Failed').length;
  }

  get retryCount() {
    return this.rows.filter(row => row.queueStatus === 'Processing' || row.queueStatus === 'Failed').length;
  }

  get queueHealthLabel() {
    return this.failedCount > 0
      ? this.t('communication.dashboard.needsReview', 'Needs review')
      : this.t('communication.dashboard.healthy', 'Healthy');
  }

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading = true;
    this.error = '';
    this.service
      .listNotificationQueue({
        page: this.page,
        pageSize: this.pageSize,
        eventCode: this.eventCode.trim() || undefined,
        channel: this.channel || undefined,
        queueStatus: this.queueStatus || undefined,
        recipient: this.recipient.trim() || undefined,
      })
      .subscribe({
        next: result => {
          this.rows = result.items;
          this.totalCount = result.totalCount;
          this.page = result.page;
          this.pageSize = result.pageSize;
          this.loading = false;
        },
        error: () => {
          this.error = this.t('communication.queue.loadError', 'The queue could not be loaded.');
          this.loading = false;
        },
      });
  }

  clearFilters() {
    this.eventCode = '';
    this.channel = '';
    this.queueStatus = '';
    this.recipient = '';
    this.page = 1;
    this.load();
  }

  setStatus(value: string) {
    this.queueStatus = value;
    this.page = 1;
    this.load();
  }

  open(row: NotificationQueueItem) {
    this.service.getNotificationQueueItem(row.id).subscribe({
      next: detail => (this.selected = detail),
      error: () => (this.error = this.t('communication.queue.openError', 'The queued message could not be opened.')),
    });
  }

  retry(row: NotificationQueueItem) {
    this.service.retryNotificationQueueItem(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('communication.queue.retryFailed', 'Retry failed.')),
    });
  }

  cancel(row: NotificationQueueItem) {
    this.service.cancelNotificationQueueItem(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('communication.queue.cancelFailed', 'Cancel failed.')),
    });
  }

  skip(row: NotificationQueueItem) {
    this.service.markNotificationQueueItemSkipped(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('communication.queue.skipFailed', 'Skip failed.')),
    });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  relatedLabel(row: NotificationQueueItem) {
    return row.relatedEntityType && row.relatedEntityId ? `${row.relatedEntityType}: ${row.relatedEntityId}` : '-';
  }

  createdOnLabel(value: string | Date) {
    return this.t('communication.queue.createdOn', 'Created {date}', { date: new Date(value).toLocaleString() });
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return t(this.translations, key, fallback, params);
  }

  channelLabel(value: string | null | undefined) {
    return channelLabel(this.translations, value);
  }

  statusLabel(value: string | null | undefined) {
    return statusLabel(this.translations, value);
  }

  recordNoun(count: number) {
    return countNoun(this.translations, count, 'communication.common.record', 'record', 'communication.common.records', 'records');
  }

  visibleLabel(count: number) {
    return this.t('communication.common.visibleCount', '{count} visible', { count });
  }

  statusClass(status: string) {
    return {
      pending: status === 'Pending',
      processing: status === 'Processing',
      sent: status === 'Sent',
      failed: status === 'Failed',
    };
  }
}
