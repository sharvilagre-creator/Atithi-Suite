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
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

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
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel communication-config-page">
      <nav class="communication-subtabs" aria-label="Reminder settings">
        <button *ngFor="let tab of tabs" type="button" [class.active]="activeTab.code === tab.code" (click)="selectTab(tab)">
          {{ tab.label }}
        </button>
      </nav>

      <header class="amenity-panel-toolbar notification-toolbar">
        <label class="amenity-toolbar-field">
          <span>Hotel</span>
          <select [(ngModel)]="hotelId" (change)="load()">
            <option value="">Select Hotel</option>
            <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Channel</span>
          <select [(ngModel)]="channel" (change)="load()">
            <option value="">All Channels</option>
            <option *ngFor="let item of channels" [value]="item">{{ item }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="saveDefault()">Save Setting</button>
        </section>
      </header>

      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load reminder settings" [message]="error" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid config-grid">
              <thead>
                <tr>
                  <th>Reminder</th>
                  <th>Event</th>
                  <th>Channel</th>
                  <th>Recipient</th>
                  <th>Trigger</th>
                  <th>Offset Minutes</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.reminderName }}</td>
                  <td>{{ row.eventCode }}</td>
                  <td>{{ row.channel }}</td>
                  <td>{{ row.recipientType }}</td>
                  <td>{{ row.triggerType }}</td>
                  <td>{{ row.offsetMinutes }}</td>
                  <td>{{ row.isEnabled ? 'Enabled' : 'Disabled' }} / {{ row.status }}</td>
                </tr>
              </tbody>
            </table>
          </section>
        </section>
        <section class="summary-panel">
          <h4>Daily Manager Summary</h4>
          <section class="summary-form">
            <label class="amenity-field">
              <span>Send Time</span>
              <input class="amenity-input" type="time" [(ngModel)]="summaryTime" />
            </label>
            <label class="amenity-field">
              <span>Channel</span>
              <select class="amenity-select" [(ngModel)]="summaryChannel">
                <option *ngFor="let item of channels" [value]="item">{{ item }}</option>
              </select>
            </label>
            <label class="amenity-field">
              <span>Recipient Email</span>
              <input class="amenity-input" [(ngModel)]="summaryEmail" />
            </label>
            <button class="amenity-primary-button" type="button" (click)="saveSummary()">Save Summary</button>
          </section>
          <p *ngFor="let item of summaries">{{ item.scheduleName }} at {{ item.sendTimeLocal }} via {{ item.channel }}</p>
        </section>
      }
    </section>
  `,
  styles: [
    `
      .communication-config-page,
      .config-grid td {
        min-width: 0;
        overflow-wrap: anywhere;
      }

      .communication-subtabs {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
        margin-bottom: 12px;
      }

      .communication-subtabs button {
        border: 1px solid #cbd5e1;
        border-radius: 8px;
        background: #fff;
        color: #334155;
        cursor: pointer;
        font-weight: 700;
        padding: 8px 10px;
      }

      .communication-subtabs button.active {
        border-color: #1d4ed8;
        background: #eff6ff;
        color: #1d4ed8;
      }

      .summary-panel {
        border: 1px solid #dbe3ef;
        border-radius: 8px;
        margin-top: 14px;
        padding: 12px;
      }

      .summary-panel h4 {
        margin: 0 0 10px;
      }

      .summary-form {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
        gap: 12px;
        align-items: end;
      }
    `,
  ],
})
export class NotificationRemindersPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);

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

  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  activeTab = this.tabs[0];
  rows: NotificationReminderSchedule[] = [];
  summaries: ManagerSummarySchedule[] = [];
  hotelId = '';
  channel = '';
  summaryTime = '08:00';
  summaryChannel = 'Email';
  summaryEmail = '';
  loading = false;
  error = '';

  ngOnInit() {
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.hotelId = lookups.hotels[0]?.id ?? '';
        this.load();
      },
      error: () => {
        this.error = 'Lookup values could not be loaded.';
      },
    });
  }

  selectTab(tab: ReminderTab) {
    this.activeTab = tab;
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
        page: 1,
        pageSize: 50,
      })
      .subscribe({
        next: result => {
          this.rows = result.items;
          this.loading = false;
        },
        error: () => {
          this.error = 'Reminder settings could not be loaded.';
          this.loading = false;
        },
      });

    this.service.listManagerSummarySchedules(this.hotelId).subscribe({
      next: result => (this.summaries = result.items),
    });
  }

  saveDefault() {
    if (!this.hotelId) return;
    const request: UpsertNotificationReminderScheduleRequest = {
      hotelId: this.hotelId,
      reminderCode: this.activeTab.code,
      reminderName: this.activeTab.label,
      eventCode: this.activeTab.eventCode,
      channel: this.channel || 'Email',
      recipientType: this.activeTab.recipientType,
      triggerType: this.activeTab.triggerType,
      offsetMinutes: this.activeTab.offsetMinutes,
      isEnabled: true,
      status: 'Active',
    };
    this.service.saveReminderSchedule(request).subscribe({ next: () => this.load(), error: () => (this.error = 'Reminder setting could not be saved.') });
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
    this.service.saveManagerSummarySchedule(request).subscribe({ next: () => this.load(), error: () => (this.error = 'Manager summary could not be saved.') });
  }
}
