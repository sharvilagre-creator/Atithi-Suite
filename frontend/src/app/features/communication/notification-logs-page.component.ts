import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { NotificationLog, NotificationLogDetail } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { channelLabel, countNoun, statusLabel, t } from './communication-i18n';

@Component({
  selector: 'app-notification-logs-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel notification-page logs-page">
      <header class="logs-filter-panel">
        <section class="logs-heading">
          <section>
            <h4>{{ t('communication.logs.deliveryHistory', 'Delivery History') }}</h4>
            <p>{{ channel ? channelLabel(channel) : t('communication.common.allChannels', 'All Channels') }} {{ t('communication.logs.historyDescription', 'logs for sent, failed, skipped, and cancelled notifications') }}</p>
          </section>
          <section class="logs-stats">
            <span>{{ totalCount }} {{ recordNoun(totalCount) }}</span>
            <span>{{ failureCount }} {{ t('communication.status.failed', 'failed') }}</span>
          </section>
        </section>

        <section class="logs-filter-grid">
          <label>
            <span>{{ t('communication.common.event', 'Event') }}</span>
            <input class="amenity-input" [(ngModel)]="eventCode" placeholder="PAYMENT_RECEIVED" (keyup.enter)="load()" />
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
            <select class="amenity-select" [(ngModel)]="deliveryStatus">
              <option value="">{{ t('master.allStatus', 'All Status') }}</option>
              <option *ngFor="let item of statuses" [value]="item">{{ statusLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.recipient', 'Recipient') }}</span>
            <input class="amenity-input" [(ngModel)]="recipient" [placeholder]="t('communication.common.emailOrMobile', 'Email or mobile')" (keyup.enter)="load()" />
          </label>
          <section class="logs-actions">
            <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
            <button class="amenity-cancel-button" type="button" (click)="clearFilters()">{{ t('communication.common.clear', 'Clear') }}</button>
          </section>
        </section>
      </header>

      <nav class="communication-subtabs log-channel-tabs" [attr.aria-label]="t('communication.logs.channelTabs', 'Log channels')">
        <button type="button" [class.active]="channel === ''" (click)="setChannel('')">
          <strong>{{ t('communication.logs.allLogs', 'All Logs') }}</strong>
          <span>{{ visibleLabel(rows.length) }}</span>
        </button>
        <button type="button" [class.active]="channel === 'Email'" (click)="setChannel('Email')">
          <strong>{{ t('communication.logs.emailLogs', 'Email Logs') }}</strong>
          <span>{{ visibleLabel(visibleChannelCount('Email')) }}</span>
        </button>
        <button type="button" [class.active]="channel === 'SMS'" (click)="setChannel('SMS')">
          <strong>{{ t('communication.logs.smsLogs', 'SMS Logs') }}</strong>
          <span>{{ visibleLabel(visibleChannelCount('SMS')) }}</span>
        </button>
        <button type="button" [class.active]="channel === 'WhatsApp'" (click)="setChannel('WhatsApp')">
          <strong>{{ t('communication.logs.whatsAppLogs', 'WhatsApp Logs') }}</strong>
          <span>{{ visibleLabel(visibleChannelCount('WhatsApp')) }}</span>
        </button>
        <button type="button" [class.active]="channel === 'InApp'" (click)="setChannel('InApp')">
          <strong>{{ t('communication.logs.inAppLogs', 'In-app Logs') }}</strong>
          <span>{{ visibleLabel(visibleChannelCount('InApp')) }}</span>
        </button>
      </nav>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('communication.logs.unableToLoad', 'Unable to load notification logs')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('communication.logs.noRows', 'No notification logs found')" [message]="t('communication.logs.empty', 'Sent, skipped, failed, and cancelled messages will appear here.')" />
      } @else {
        <section class="logs-list-header">
          <h4>{{ t('communication.logs.notificationLogs', 'Notification Logs') }}</h4>
          <span>{{ t('communication.common.pageNumber', 'Page {page}', { page }) }}</span>
        </section>

        <section class="amenity-table-wrap logs-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid notification-grid logs-grid">
              <colgroup>
                <col class="date-col" />
                <col class="event-col" />
                <col class="channel-col" />
                <col class="recipient-col" />
                <col class="status-col" />
                <col class="provider-col" />
                <col class="related-col" />
                <col class="error-col" />
                <col class="action-col" />
              </colgroup>
              <thead>
                <tr>
                  <th>{{ t('communication.common.date', 'Date') }}</th>
                  <th>{{ t('communication.common.event', 'Event') }}</th>
                  <th>{{ t('communication.common.channel', 'Channel') }}</th>
                  <th>{{ t('communication.common.recipient', 'Recipient') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('communication.provider.provider', 'Provider') }}</th>
                  <th>{{ t('communication.logs.relatedEntity', 'Related Entity') }}</th>
                  <th>{{ t('common.error', 'Error') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td [attr.data-label]="t('communication.common.date', 'Date')" class="date-cell">
                    <strong>{{ row.createdOnUtc | date: 'short' }}</strong>
                    <span *ngIf="row.deliveredOnUtc">{{ deliveredOnLabel(row.deliveredOnUtc) }}</span>
                    <span *ngIf="row.failedOnUtc">{{ failedOnLabel(row.failedOnUtc) }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.common.event', 'Event')" class="event-cell">
                    <code>{{ row.eventCode }}</code>
                    <span>{{ row.subject || t('communication.common.noSubject', '(No subject)') }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.common.channel', 'Channel')"><span class="channel-badge">{{ channelLabel(row.channel) }}</span></td>
                  <td [attr.data-label]="t('communication.common.recipient', 'Recipient')" class="recipient-cell">
                    <strong>{{ row.recipientName || row.recipientType }}</strong>
                    <span>{{ row.recipientAddress }}</span>
                  </td>
                  <td [attr.data-label]="t('common.status', 'Status')"><span class="log-badge" [ngClass]="statusClass(row.deliveryStatus)">{{ statusLabel(row.deliveryStatus) }}</span></td>
                  <td [attr.data-label]="t('communication.provider.provider', 'Provider')" class="provider-cell">
                    <strong>{{ row.providerName || '-' }}</strong>
                    <span>{{ row.providerMessageId || t('communication.logs.noProviderId', 'No provider id') }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.logs.relatedEntity', 'Related Entity')">{{ relatedLabel(row) }}</td>
                  <td [attr.data-label]="t('common.error', 'Error')" class="notification-error">{{ row.errorMessage || '-' }}</td>
                  <td class="amenity-actions logs-row-actions">
                    <button class="amenity-row-action" type="button" (click)="open(row)">{{ t('common.view', 'View') }}</button>
                    <button class="amenity-row-action" type="button" (click)="resend(row)">{{ t('communication.logs.resend', 'Resend') }}</button>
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
                <h3 class="amenity-modal-title">{{ t('communication.logs.notificationLog', 'Notification Log') }}</h3>
                <p>{{ selected.eventCode }}</p>
              </section>
              <span class="log-badge" [ngClass]="statusClass(selected.deliveryStatus)">{{ statusLabel(selected.deliveryStatus) }}</span>
            </header>
            <dl class="notification-detail-list">
              <div><dt>{{ t('communication.common.recipient', 'Recipient') }}</dt><dd>{{ selected.recipientAddress }}</dd></div>
              <div><dt>{{ t('communication.common.channel', 'Channel') }}</dt><dd>{{ channelLabel(selected.channel) }}</dd></div>
              <div><dt>{{ t('communication.provider.provider', 'Provider') }}</dt><dd>{{ selected.providerName || '-' }}</dd></div>
              <div><dt>{{ t('communication.logs.providerMessageId', 'Provider Message Id') }}</dt><dd>{{ selected.providerMessageId || '-' }}</dd></div>
            </dl>
            <section class="notification-message">
              <h4>{{ selected.subject || t('communication.common.noSubject', '(No subject)') }}</h4>
              <pre>{{ selected.body || '' }}</pre>
            </section>
            <footer class="amenity-modal-actions">
              <button class="amenity-primary-button" type="button" (click)="resend(selected)">{{ t('communication.logs.resend', 'Resend') }}</button>
              <button class="amenity-cancel-button" type="button" (click)="selected = null">{{ t('communication.common.close', 'Close') }}</button>
            </footer>
          </section>
        </section>
      }
    </section>
  `,
  styles: [
    `
      .logs-page {
        gap: 14px;
        min-width: 0;
      }

      .logs-filter-panel {
        display: grid;
        gap: 12px;
        padding: 13px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .logs-heading,
      .logs-list-header,
      .detail-modal-heading {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .logs-heading h4,
      .logs-list-header h4 {
        margin: 0;
        color: #14263b;
        font-size: 15px;
      }

      .logs-heading p,
      .detail-modal-heading p {
        margin: 3px 0 0;
        color: #62748a;
        font-size: 12px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .logs-stats {
        display: flex;
        flex-wrap: wrap;
        gap: 7px;
        justify-content: flex-end;
      }

      .logs-stats span,
      .logs-list-header span {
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

      .logs-filter-grid {
        display: grid;
        grid-template-columns: repeat(4, minmax(150px, 1fr)) auto;
        gap: 10px;
        align-items: end;
        min-width: 0;
      }

      .logs-filter-grid label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .logs-filter-grid label > span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .logs-filter-grid input,
      .logs-filter-grid select {
        width: 100%;
        min-width: 0;
      }

      .logs-actions {
        display: flex;
        gap: 8px;
        justify-content: flex-end;
      }

      .logs-actions button {
        min-height: 38px;
        min-width: 94px;
      }

      .log-channel-tabs {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin: 0;
      }

      .log-channel-tabs button {
        display: inline-grid;
        gap: 1px;
        min-width: 136px;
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

      .log-channel-tabs button.active {
        border-color: #0b6770;
        border-left: 4px solid #b98422;
        background: #f5fbfc;
        color: #062c55;
      }

      .log-channel-tabs strong {
        font-size: 13px;
        line-height: 1.1;
      }

      .log-channel-tabs span {
        color: #64748b;
        font-size: 11px;
        font-weight: 800;
      }

      .logs-table-wrap {
        border-color: #062c55;
      }

      .logs-table-wrap .amenity-table-scroll {
        max-height: clamp(330px, calc(100vh - 430px), 620px);
        overflow-x: auto;
      }

      .logs-grid {
        min-width: 1020px;
      }

      .logs-grid .date-col {
        width: 14%;
      }

      .logs-grid .event-col {
        width: 16%;
      }

      .logs-grid .channel-col,
      .logs-grid .status-col,
      .logs-grid .action-col {
        width: 9%;
      }

      .logs-grid .recipient-col,
      .logs-grid .provider-col {
        width: 15%;
      }

      .logs-grid .related-col,
      .logs-grid .error-col {
        width: 11%;
      }

      .logs-grid td {
        vertical-align: top;
        overflow-wrap: anywhere;
      }

      .date-cell strong,
      .recipient-cell strong,
      .provider-cell strong {
        display: block;
        color: #14263b;
        font-size: 13px;
        line-height: 1.25;
      }

      .date-cell span,
      .recipient-cell span,
      .provider-cell span,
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
      .log-badge {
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

      .log-badge {
        border-color: #d9e2ec;
        background: #f8fafc;
        color: #14263b;
      }

      .log-badge.sent,
      .log-badge.delivered {
        border-color: #9fd4c3;
        background: #f2fbf7;
        color: #166534;
      }

      .log-badge.failed {
        border-color: #fecaca;
        background: #fff7f7;
        color: #b42318;
      }

      .log-badge.skipped,
      .log-badge.cancelled {
        border-color: #d9e2ec;
        background: #f8fafc;
        color: #64748b;
      }

      .notification-error {
        max-width: 260px;
        color: #6b3840;
        font-size: 12px;
      }

      .logs-row-actions {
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
        .logs-filter-grid {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .logs-actions {
          justify-content: flex-start;
        }
      }

      @media (max-width: 700px) {
        .logs-heading,
        .logs-list-header,
        .detail-modal-heading {
          display: grid;
        }

        .logs-stats {
          justify-content: flex-start;
        }

        .logs-filter-grid {
          grid-template-columns: 1fr;
        }

        .log-channel-tabs button {
          min-width: calc(50% - 4px);
        }
      }
    `,
  ],
})
export class NotificationLogsPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

  readonly channels = ['Email', 'SMS', 'WhatsApp', 'Push', 'InApp'];
  readonly statuses = ['Sent', 'Delivered', 'Failed', 'Skipped', 'Cancelled'];

  rows: NotificationLog[] = [];
  selected: NotificationLogDetail | null = null;
  eventCode = '';
  channel = '';
  deliveryStatus = '';
  recipient = '';
  page = 1;
  pageSize = 20;
  totalCount = 0;
  loading = false;
  error = '';

  get failureCount() {
    return this.rows.filter(row => row.deliveryStatus === 'Failed').length;
  }

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading = true;
    this.error = '';
    this.service
      .listNotificationLogs({
        page: this.page,
        pageSize: this.pageSize,
        eventCode: this.eventCode.trim() || undefined,
        channel: this.channel || undefined,
        deliveryStatus: this.deliveryStatus || undefined,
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
          this.error = this.t('communication.logs.loadError', 'The delivery history could not be loaded.');
          this.loading = false;
        },
      });
  }

  clearFilters() {
    this.eventCode = '';
    this.channel = '';
    this.deliveryStatus = '';
    this.recipient = '';
    this.page = 1;
    this.load();
  }

  setChannel(value: string) {
    this.channel = value;
    this.page = 1;
    this.load();
  }

  open(row: NotificationLog) {
    this.service.getNotificationLog(row.id).subscribe({
      next: detail => (this.selected = detail),
      error: () => (this.error = this.t('communication.logs.openError', 'The logged message could not be opened.')),
    });
  }

  resend(row: NotificationLog) {
    this.service.resendNotificationLog(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('communication.logs.resendFailed', 'Resend failed.')),
    });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  relatedLabel(row: NotificationLog) {
    return row.relatedEntityType && row.relatedEntityId ? `${row.relatedEntityType}: ${row.relatedEntityId}` : '-';
  }

  visibleChannelCount(channel: string) {
    return this.rows.filter(row => row.channel === channel).length;
  }

  deliveredOnLabel(value: string | Date) {
    return this.t('communication.logs.deliveredOn', 'Delivered {date}', { date: new Date(value).toLocaleString() });
  }

  failedOnLabel(value: string | Date) {
    return this.t('communication.logs.failedOn', 'Failed {date}', { date: new Date(value).toLocaleString() });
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
      sent: status === 'Sent',
      delivered: status === 'Delivered',
      failed: status === 'Failed',
      skipped: status === 'Skipped',
      cancelled: status === 'Cancelled',
    };
  }
}
