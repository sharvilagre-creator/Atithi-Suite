import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { NotificationLog, NotificationLogDetail } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-notification-logs-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel notification-page">
      <header class="amenity-panel-toolbar notification-toolbar">
        <label class="amenity-toolbar-field">
          <span>Event</span>
          <input class="amenity-input" [(ngModel)]="eventCode" placeholder="PAYMENT_RECEIVED" (keyup.enter)="load()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>Channel</span>
          <select [(ngModel)]="channel">
            <option value="">All Channels</option>
            <option *ngFor="let item of channels" [value]="item">{{ item }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Status</span>
          <select [(ngModel)]="deliveryStatus">
            <option value="">All Status</option>
            <option *ngFor="let item of statuses" [value]="item">{{ item }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Recipient</span>
          <input class="amenity-input" [(ngModel)]="recipient" placeholder="Email or mobile" (keyup.enter)="load()" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">Search</button>
          <button class="amenity-cancel-button" type="button" (click)="clearFilters()">Clear</button>
        </section>
      </header>

      <nav class="communication-subtabs" aria-label="Log channels">
        <button type="button" [class.active]="channel === ''" (click)="setChannel('')">All Logs</button>
        <button type="button" [class.active]="channel === 'Email'" (click)="setChannel('Email')">Email Logs</button>
        <button type="button" [class.active]="channel === 'SMS'" (click)="setChannel('SMS')">SMS Logs</button>
        <button type="button" [class.active]="channel === 'WhatsApp'" (click)="setChannel('WhatsApp')">WhatsApp Logs</button>
        <button type="button" [class.active]="channel === 'InApp'" (click)="setChannel('InApp')">In-app Logs</button>
      </nav>

      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load notification logs" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state title="No notification logs found" message="Sent, skipped, failed, and cancelled messages will appear here." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid notification-grid">
              <thead>
                <tr>
                  <th>Date</th>
                  <th>Event</th>
                  <th>Channel</th>
                  <th>Recipient</th>
                  <th>Status</th>
                  <th>Provider</th>
                  <th>Provider Message Id</th>
                  <th>Related Entity</th>
                  <th>Error</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.createdOnUtc | date: 'short' }}</td>
                  <td>{{ row.eventCode }}</td>
                  <td>{{ row.channel }}</td>
                  <td>
                    <strong>{{ row.recipientName || row.recipientType }}</strong>
                    <span>{{ row.recipientAddress }}</span>
                  </td>
                  <td><span class="notification-badge">{{ row.deliveryStatus }}</span></td>
                  <td>{{ row.providerName || '-' }}</td>
                  <td>{{ row.providerMessageId || '-' }}</td>
                  <td>{{ relatedLabel(row) }}</td>
                  <td class="notification-error">{{ row.errorMessage || '-' }}</td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action" type="button" (click)="open(row)">View</button>
                    <button class="amenity-row-action" type="button" (click)="resend(row)">Resend</button>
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
            <h3 class="amenity-modal-title">Notification Log</h3>
            <dl class="notification-detail-list">
              <div><dt>Event</dt><dd>{{ selected.eventCode }}</dd></div>
              <div><dt>Recipient</dt><dd>{{ selected.recipientAddress }}</dd></div>
              <div><dt>Status</dt><dd>{{ selected.deliveryStatus }}</dd></div>
              <div><dt>Provider</dt><dd>{{ selected.providerName || '-' }}</dd></div>
            </dl>
            <section class="notification-message">
              <h4>{{ selected.subject || '(No subject)' }}</h4>
              <pre>{{ selected.body || '' }}</pre>
            </section>
            <footer class="amenity-modal-actions">
              <button class="amenity-primary-button" type="button" (click)="resend(selected)">Resend</button>
              <button class="amenity-cancel-button" type="button" (click)="selected = null">Close</button>
            </footer>
          </section>
        </section>
      }
    </section>
  `,
  styles: [
    `
      .notification-page {
        min-width: 0;
      }

      .notification-toolbar {
        grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
      }

      .notification-grid td {
        vertical-align: top;
        overflow-wrap: anywhere;
      }

      .notification-grid td span {
        display: block;
        margin-top: 2px;
      }

      .notification-badge {
        display: inline-flex;
        width: fit-content;
        min-width: 74px;
        justify-content: center;
        border-radius: 999px;
        padding: 3px 8px;
        background: #edf7f1;
        color: #166534;
        font-size: 12px;
        font-weight: 700;
      }

      .notification-error {
        max-width: 260px;
      }

      .notification-detail-modal {
        width: min(720px, calc(100vw - 32px));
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
        padding: 12px;
      }

      .notification-message h4 {
        margin: 0 0 8px;
      }

      .notification-message pre {
        margin: 0;
        white-space: pre-wrap;
        overflow-wrap: anywhere;
        font-family: inherit;
      }

      .communication-subtabs {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
        margin: 0 0 12px;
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
    `,
  ],
})
export class NotificationLogsPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);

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
          this.error = 'The delivery history could not be loaded.';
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
      error: () => (this.error = 'The logged message could not be opened.'),
    });
  }

  resend(row: NotificationLog) {
    this.service.resendNotificationLog(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = 'Resend failed.'),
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
}
