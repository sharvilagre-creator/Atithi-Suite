import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type {
  CommunicationLookups,
  ManagerSummarySchedule,
  NotificationReminderSchedule,
  UpsertManagerSummaryScheduleRequest,
  UpsertNotificationReminderScheduleRequest,
} from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { camelKey, channelLabel, countNoun, statusLabel, t, valueLabel } from './communication-i18n';

interface ReminderTab {
  label: string;
  code: string;
  eventCode: string;
  triggerType: string;
  offsetMinutes: number;
  recipientType: string;
}

@Component({
  selector: 'app-notification-reminders-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel communication-config-page reminders-page">
      <nav class="communication-subtabs reminder-tabs" [attr.aria-label]="t('communication.reminders.aria', 'Reminder settings')">
        <button *ngFor="let tab of tabs" type="button" [class.active]="activeTab.code === tab.code" (click)="selectTab(tab)">
          <strong>{{ tabLabel(tab) }}</strong>
          <span>{{ recipientTypeLabel(tab.recipientType) }} / {{ minuteLabel(tab.offsetMinutes) }}</span>
        </button>
      </nav>

      <header class="reminder-config-panel">
        <section class="active-reminder-summary">
          <section>
            <h4>{{ tabLabel(activeTab) }}</h4>
            <p>{{ activeTab.eventCode }}</p>
          </section>
          <span class="channel-chip">{{ channel ? channelLabel(channel) : t('communication.common.allChannels', 'All Channels') }}</span>
        </section>

        <section class="reminder-filter-grid">
          <label>
            <span>{{ t('master.hotel', 'Hotel') }}</span>
            <select class="amenity-select" [(ngModel)]="hotelId" (change)="page = 1; load()">
              <option value="">{{ t('master.selectHotel', 'Select Hotel') }}</option>
              <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.channel', 'Channel') }}</span>
            <select class="amenity-select" [(ngModel)]="channel" (change)="page = 1; load()">
              <option value="">{{ t('communication.common.allChannels', 'All Channels') }}</option>
              <option *ngFor="let item of channels" [value]="item">{{ channelLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.recipient', 'Recipient') }}</span>
            <select class="amenity-select" [(ngModel)]="recipientType">
              <option *ngFor="let item of recipientTypes" [value]="item">{{ recipientTypeLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.trigger', 'Trigger') }}</span>
            <select class="amenity-select" [(ngModel)]="triggerType">
              <option *ngFor="let item of triggerTypes" [value]="item">{{ triggerTypeLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.offsetMinutes', 'Offset Minutes') }}</span>
            <input class="amenity-input" type="number" min="0" step="1" [(ngModel)]="offsetMinutes" />
          </label>
          <section class="reminder-actions">
            <button class="amenity-primary-button" type="button" (click)="saveDefault()">{{ t('communication.reminders.saveSetting', 'Save Setting') }}</button>
          </section>
        </section>
      </header>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('communication.reminders.unableToLoad', 'Unable to load reminder settings')" [message]="error" />
      } @else {
        <section class="reminder-list-header">
          <h4>{{ t('communication.reminders.scheduleRules', 'Schedule Rules') }}</h4>
          <span>{{ totalCount }} {{ recordNoun(totalCount) }}</span>
        </section>

        @if (rows.length === 0) {
          <app-amenity-empty-state [title]="t('communication.reminders.noRows', 'No reminder schedules found')" [message]="t('communication.reminders.empty', 'No schedules match the selected reminder and channel.')" />
        } @else {
          <section class="amenity-table-wrap reminder-table-wrap">
            <section class="amenity-table-scroll">
              <table class="amenity-grid room-setup-grid config-grid reminder-grid">
                <colgroup>
                  <col class="name-col" />
                  <col class="event-col" />
                  <col class="channel-col" />
                  <col class="recipient-col" />
                  <col class="trigger-col" />
                  <col class="offset-col" />
                  <col class="status-col" />
                </colgroup>
                <thead>
                  <tr>
                    <th>{{ t('communication.reminders.reminder', 'Reminder') }}</th>
                    <th>{{ t('communication.common.event', 'Event') }}</th>
                    <th>{{ t('communication.common.channel', 'Channel') }}</th>
                    <th>{{ t('communication.common.recipient', 'Recipient') }}</th>
                    <th>{{ t('communication.common.trigger', 'Trigger') }}</th>
                    <th>{{ t('communication.common.offsetMinutes', 'Offset Minutes') }}</th>
                    <th>{{ t('common.status', 'Status') }}</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let row of rows">
                    <td [attr.data-label]="t('communication.reminders.reminder', 'Reminder')" class="reminder-name-cell">
                      <strong>{{ reminderNameLabel(row.reminderCode, row.reminderName) }}</strong>
                      <span>{{ row.reminderCode }}</span>
                    </td>
                    <td [attr.data-label]="t('communication.common.event', 'Event')"><code>{{ row.eventCode }}</code></td>
                    <td [attr.data-label]="t('communication.common.channel', 'Channel')"><span class="channel-badge">{{ channelLabel(row.channel) }}</span></td>
                    <td [attr.data-label]="t('communication.common.recipient', 'Recipient')">{{ recipientTypeLabel(row.recipientType) }}</td>
                    <td [attr.data-label]="t('communication.common.trigger', 'Trigger')">{{ triggerTypeLabel(row.triggerType) }}</td>
                    <td [attr.data-label]="t('communication.common.offsetMinutes', 'Offset Minutes')">{{ row.offsetMinutes }}</td>
                    <td [attr.data-label]="t('common.status', 'Status')">
                      <span class="status-badge" [class.inactive]="!row.isEnabled || row.status !== 'Active'">
                        {{ row.isEnabled ? statusLabel(row.status) : t('communication.status.disabled', 'Disabled') }}
                      </span>
                    </td>
                  </tr>
                </tbody>
              </table>
            </section>
            <app-amenity-pager
              [length]="totalCount"
              [pageIndex]="page - 1"
              [pageSize]="pageSize"
              [pageSizeOptions]="[20, 50, 100]"
              [exportTitle]="t('communication.reminders.scheduleRules', 'Schedule Rules')"
              [exportFileName]="'notification-reminders'"
              (page)="changePage($event)"
            />
          </section>
        }

        <section class="summary-panel">
          <header class="summary-header">
            <section>
              <h4>{{ t('communication.reminders.dailyManagerSummary', 'Daily Manager Summary') }}</h4>
              <p>{{ t('communication.reminders.previousDaySummarySchedule', 'Previous day summary schedule') }}</p>
            </section>
            <span>{{ summaries.length }} {{ scheduleNoun(summaries.length) }}</span>
          </header>
          <section class="summary-form">
            <label class="amenity-field">
              <span>{{ t('communication.common.sendTime', 'Send Time') }}</span>
              <input class="amenity-input" type="time" [(ngModel)]="summaryTime" />
            </label>
            <label class="amenity-field">
              <span>{{ t('communication.common.channel', 'Channel') }}</span>
              <select class="amenity-select" [(ngModel)]="summaryChannel">
                <option *ngFor="let item of channels" [value]="item">{{ channelLabel(item) }}</option>
              </select>
            </label>
            <label class="amenity-field">
              <span>{{ t('communication.common.recipientEmail', 'Recipient Email') }}</span>
              <input class="amenity-input" type="email" [(ngModel)]="summaryEmail" />
            </label>
            <button class="amenity-primary-button" type="button" (click)="saveSummary()">{{ t('communication.reminders.saveSummary', 'Save Summary') }}</button>
          </section>
          <section class="summary-schedules" *ngIf="summaries.length > 0">
            <article *ngFor="let item of summaries">
              <strong>{{ scheduleNameLabel(item.scheduleName) }}</strong>
              <span>{{ item.sendTimeLocal }} / {{ channelLabel(item.channel) }}</span>
              <small>{{ item.recipientEmail || item.recipientMobile || t('communication.reminders.recipientFromUserProfile', 'Recipient from user profile') }}</small>
            </article>
          </section>
        </section>
      }
    </section>
  `,
  styles: [
    `
      .reminders-page,
      .reminder-grid td {
        min-width: 0;
        overflow-wrap: anywhere;
      }

      .reminders-page {
        gap: 14px;
      }

      .reminder-tabs {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin: 0;
      }

      .reminder-tabs button {
        display: inline-grid;
        gap: 1px;
        min-width: 188px;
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

      .reminder-tabs button.active {
        border-color: #0b6770;
        border-left: 4px solid #b98422;
        background: #f5fbfc;
        color: #062c55;
      }

      .reminder-tabs strong {
        font-size: 13px;
        line-height: 1.1;
      }

      .reminder-tabs span {
        color: #64748b;
        font-size: 11px;
        font-weight: 800;
      }

      .reminder-config-panel {
        display: grid;
        gap: 12px;
        padding: 13px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .active-reminder-summary,
      .reminder-list-header,
      .summary-header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .active-reminder-summary h4,
      .reminder-list-header h4,
      .summary-header h4 {
        margin: 0;
        color: #14263b;
        font-size: 15px;
      }

      .active-reminder-summary p,
      .summary-header p {
        margin: 3px 0 0;
        color: #62748a;
        font-size: 12px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .channel-chip,
      .summary-header > span,
      .reminder-list-header span {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        min-height: 26px;
        padding: 3px 10px;
        border: 1px solid #d9e2ec;
        background: #f8fafc;
        color: #14263b;
        font-size: 12px;
        font-weight: 900;
        white-space: nowrap;
      }

      .reminder-filter-grid {
        display: grid;
        grid-template-columns: minmax(200px, 1.4fr) repeat(4, minmax(130px, 1fr)) auto;
        gap: 10px;
        align-items: end;
        min-width: 0;
      }

      .reminder-filter-grid label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .reminder-filter-grid label > span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .reminder-filter-grid input,
      .reminder-filter-grid select {
        width: 100%;
        min-width: 0;
      }

      .reminder-actions {
        display: flex;
        justify-content: flex-end;
      }

      .reminder-actions button,
      .summary-form button {
        min-height: 38px;
        min-width: 126px;
      }

      .reminder-table-wrap {
        border-color: #062c55;
      }

      .reminder-table-wrap .amenity-table-scroll {
        max-height: clamp(250px, calc(100vh - 520px), 430px);
        overflow-x: auto;
      }

      .reminder-grid {
        min-width: 900px;
      }

      .reminder-grid .name-col {
        width: 20%;
      }

      .reminder-grid .event-col,
      .reminder-grid .trigger-col {
        width: 18%;
      }

      .reminder-grid .channel-col,
      .reminder-grid .recipient-col,
      .reminder-grid .offset-col,
      .reminder-grid .status-col {
        width: 11%;
      }

      .reminder-name-cell strong {
        display: block;
        color: #14263b;
        font-size: 13px;
        line-height: 1.25;
      }

      .reminder-name-cell span {
        display: block;
        margin-top: 3px;
        color: #6b7d91;
        font-size: 11px;
        font-weight: 800;
      }

      .reminder-grid code {
        color: #12324f;
        font-family: Consolas, 'Courier New', monospace;
        font-size: 12px;
        font-weight: 800;
        white-space: normal;
      }

      .channel-badge,
      .status-badge {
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

      .status-badge {
        border-color: #9fd4c3;
        background: #f2fbf7;
        color: #166534;
      }

      .status-badge.inactive {
        border-color: #d9e2ec;
        background: #f8fafc;
        color: #64748b;
      }

      .summary-panel {
        border: 1px solid #dbe3ef;
        border-radius: 8px;
        margin-top: 14px;
        padding: 13px;
        background: #fff;
      }

      .summary-header {
        margin-bottom: 12px;
      }

      .summary-form {
        display: grid;
        grid-template-columns: repeat(3, minmax(180px, 1fr)) auto;
        gap: 12px;
        align-items: end;
      }

      .summary-schedules {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
        gap: 10px;
        margin-top: 12px;
      }

      .summary-schedules article {
        display: grid;
        gap: 3px;
        padding: 10px;
        border: 1px solid #dbe3ef;
        background: #fbfdff;
      }

      .summary-schedules strong {
        color: #14263b;
        font-size: 13px;
      }

      .summary-schedules span,
      .summary-schedules small {
        color: #62748a;
        font-size: 12px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      @media (max-width: 1180px) {
        .reminder-filter-grid,
        .summary-form {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .reminder-actions {
          justify-content: flex-start;
        }
      }

      @media (max-width: 700px) {
        .active-reminder-summary,
        .reminder-list-header,
        .summary-header {
          display: grid;
        }

        .reminder-tabs button {
          min-width: calc(50% - 4px);
        }

        .reminder-filter-grid,
        .summary-form {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class NotificationRemindersPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

  readonly tabs: ReminderTab[] = [
    { label: 'Check-in Reminders', code: 'CHECKIN_REMINDER', eventCode: 'CHECKIN_REMINDER', triggerType: 'BeforeCheckIn', offsetMinutes: 1440, recipientType: 'Guest' },
    { label: 'Checkout Reminders', code: 'CHECKOUT_REMINDER', eventCode: 'CHECKOUT_REMINDER', triggerType: 'BeforeCheckout', offsetMinutes: 240, recipientType: 'Guest' },
    { label: 'Payment Due Reminders', code: 'PAYMENT_DUE_REMINDER', eventCode: 'PAYMENT_DUE_REMINDER', triggerType: 'BeforeCheckIn', offsetMinutes: 1440, recipientType: 'Guest' },
    { label: 'Hold Expiry Reminders', code: 'HOLD_EXPIRY_REMINDER', eventCode: 'HOLD_EXPIRY_REMINDER', triggerType: 'BeforeHoldExpiry', offsetMinutes: 60, recipientType: 'Staff' },
    { label: 'No-show Reminders', code: 'NO_SHOW_PENDING_REMINDER', eventCode: 'NO_SHOW_PENDING_REMINDER', triggerType: 'OnCheckInDate', offsetMinutes: 1380, recipientType: 'Staff' },
    { label: 'Housekeeping Reminders', code: 'HOUSEKEEPING_TASK_OVERDUE', eventCode: 'HOUSEKEEPING_TASK_OVERDUE', triggerType: 'BeforeTaskDue', offsetMinutes: 30, recipientType: 'Staff' },
    { label: 'Maintenance Reminders', code: 'MAINTENANCE_REQUEST_OVERDUE', eventCode: 'MAINTENANCE_REQUEST_OVERDUE', triggerType: 'BeforeTaskDue', offsetMinutes: 30, recipientType: 'Staff' },
    { label: 'Daily Manager Summary', code: 'DAILY_MANAGER_SUMMARY', eventCode: 'DAILY_MANAGER_SUMMARY', triggerType: 'DailyTime', offsetMinutes: 0, recipientType: 'Manager' },
  ];
  readonly channels = ['Email', 'SMS', 'WhatsApp', 'Push', 'InApp'];
  readonly recipientTypes = ['Guest', 'Customer', 'Staff', 'Manager', 'Department', 'User'];
  readonly triggerTypes = ['BeforeCheckIn', 'OnCheckInDate', 'BeforeCheckout', 'OnCheckoutDate', 'BeforeHoldExpiry', 'AfterTaskAssigned', 'BeforeTaskDue', 'DailyTime'];

  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  activeTab = this.tabs[0];
  rows: NotificationReminderSchedule[] = [];
  summaries: ManagerSummarySchedule[] = [];
  totalCount = 0;
  hotelId = '';
  channel = '';
  recipientType = this.activeTab.recipientType;
  triggerType = this.activeTab.triggerType;
  offsetMinutes = this.activeTab.offsetMinutes;
  summaryTime = '08:00';
  summaryChannel = 'Email';
  summaryEmail = '';
  loading = false;
  error = '';
  page = 1;
  pageSize = 20;

  ngOnInit() {
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.hotelId = lookups.hotels[0]?.id ?? '';
        this.load();
      },
      error: () => {
        this.error = this.t('communication.reminders.lookupError', 'Lookup values could not be loaded.');
      },
    });
  }

  selectTab(tab: ReminderTab) {
    this.activeTab = tab;
    this.page = 1;
    this.syncDraftFromTab();
    this.load();
  }

  load() {
    if (!this.hotelId) return;
    this.loading = true;
    this.service
      .listReminderSchedules({
        hotelId: this.hotelId,
        reminderCode: this.activeTab.code,
        channel: this.channel || undefined,
        page: this.page,
        pageSize: this.pageSize,
      })
      .subscribe({
        next: result => {
          this.rows = result.items;
          this.totalCount = result.totalCount;
          this.page = result.page;
          this.pageSize = result.pageSize;
          this.applySelectedSchedule(result.items);
          this.loading = false;
        },
        error: () => {
          this.error = this.t('communication.reminders.loadError', 'Reminder settings could not be loaded.');
          this.loading = false;
        },
      });

    this.service.listManagerSummarySchedules(this.hotelId).subscribe({
      next: result => (this.summaries = result.items),
    });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  saveDefault() {
    if (!this.hotelId) return;
    const request: UpsertNotificationReminderScheduleRequest = {
      hotelId: this.hotelId,
      reminderCode: this.activeTab.code,
      reminderName: this.activeTab.label,
      eventCode: this.activeTab.eventCode,
      channel: this.channel || 'Email',
      recipientType: this.recipientType,
      triggerType: this.triggerType,
      offsetMinutes: Number(this.offsetMinutes) || 0,
      isEnabled: true,
      status: 'Active',
    };
    this.service.saveReminderSchedule(request).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('communication.reminders.saveError', 'Reminder setting could not be saved.')),
    });
  }

  saveSummary() {
    if (!this.hotelId) return;
    const request: UpsertManagerSummaryScheduleRequest = {
      hotelId: this.hotelId,
      scheduleName: 'Daily Manager Summary',
      sendTimeLocal: `${this.summaryTime}:00`,
      summaryPeriod: 'PreviousDay',
      channel: this.summaryChannel,
      recipientEmail: this.summaryEmail || null,
      isEnabled: true,
      status: 'Active',
    };
    this.service.saveManagerSummarySchedule(request).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('communication.reminders.summarySaveError', 'Manager summary could not be saved.')),
    });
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

  recipientTypeLabel(value: string | null | undefined) {
    return valueLabel(this.translations, 'communication.recipientType', value);
  }

  triggerTypeLabel(value: string | null | undefined) {
    return valueLabel(this.translations, 'communication.triggerType', value);
  }

  tabLabel(tab: ReminderTab) {
    return this.reminderNameLabel(tab.code, tab.label);
  }

  reminderNameLabel(code: string | null | undefined, fallback: string) {
    return this.t(`communication.reminders.${camelKey(code)}`, fallback);
  }

  scheduleNameLabel(value: string) {
    return value === 'Daily Manager Summary' ? this.t('communication.reminders.dailyManagerSummary', value) : value;
  }

  recordNoun(count: number) {
    return countNoun(this.translations, count, 'communication.common.record', 'record', 'communication.common.records', 'records');
  }

  scheduleNoun(count: number) {
    return countNoun(this.translations, count, 'communication.common.schedule', 'schedule', 'communication.common.schedules', 'schedules');
  }

  minuteLabel(minutes: number) {
    return this.t('communication.common.minutesShort', '{count} min', { count: minutes });
  }

  private syncDraftFromTab() {
    this.recipientType = this.activeTab.recipientType;
    this.triggerType = this.activeTab.triggerType;
    this.offsetMinutes = this.activeTab.offsetMinutes;
  }

  private applySelectedSchedule(items: NotificationReminderSchedule[]) {
    if (!this.channel || items.length === 0) return;
    const selected = items.find(item => item.channel === this.channel) ?? items[0];
    this.recipientType = selected.recipientType;
    this.triggerType = selected.triggerType;
    this.offsetMinutes = selected.offsetMinutes;
  }
}
