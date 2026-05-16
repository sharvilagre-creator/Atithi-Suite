import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { NotificationQueueDetail, NotificationQueueItem } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-notification-queue-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel notification-page">
      <header class="amenity-panel-toolbar notification-toolbar">
        <label class="amenity-toolbar-field">
          <span>Event</span>
          <input class="amenity-input" [(ngModel)]="eventCode" placeholder="BOOKING_CONFIRMED" (keyup.enter)="load()" />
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
          <select [(ngModel)]="queueStatus">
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

      <nav class="communication-subtabs" aria-label="Queue status">
        <button type="button" [class.active]="queueStatus === 'Pending'" (click)="setStatus('Pending')">Pending</button>
        <button type="button" [class.active]="queueStatus === 'Failed'" (click)="setStatus('Failed')">Failed</button>
        <button type="button" [class.active]="queueStatus === 'Processing'" (click)="setStatus('Processing')">Retry</button>
      </nav>

      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load notification queue" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state title="No queued notifications found" message="Adjust filters or wait for new notification events." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid notification-grid">
              <thead>
                <tr>
                  <th>Created On</th>
                  <th>Scheduled On</th>
                  <th>Event</th>
                  <th>Channel</th>
                  <th>Recipient</th>
                  <th>Related Entity</th>
                  <th>Status</th>
                  <th>Attempts</th>
                  <th>Last Error</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.createdOnUtc | date: 'short' }}</td>
                  <td>{{ row.scheduledOnUtc | date: 'short' }}</td>
                  <td>{{ row.eventCode }}</td>
                  <td>{{ row.channel }}</td>
                  <td>
                    <strong>{{ row.recipientName || row.recipientType }}</strong>
                    <span>{{ row.recipientAddress }}</span>
                  </td>
                  <td>{{ relatedLabel(row) }}</td>
                  <td><span class="notification-badge">{{ row.queueStatus }}</span></td>
                  <td>{{ row.attemptCount }} / {{ row.maxAttempts }}</td>
                  <td class="notification-error">{{ row.lastError || '-' }}</td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action" type="button" (click)="open(row)">View</button>
                    <button class="amenity-row-action" type="button" (click)="retry(row)">Retry</button>
                    <button class="amenity-row-action warn" type="button" (click)="cancel(row)">Cancel</button>
                    <button class="amenity-row-action" type="button" (click)="skip(row)">Skip</button>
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
            <h3 class="amenity-modal-title">Queued Notification</h3>
            <dl class="notification-detail-list">
              <div><dt>Event</dt><dd>{{ selected.eventCode }}</dd></div>
              <div><dt>Recipient</dt><dd>{{ selected.recipientAddress }}</dd></div>
              <div><dt>Status</dt><dd>{{ selected.queueStatus }}</dd></div>
              <div><dt>Provider</dt><dd>{{ selected.providerName || '-' }}</dd></div>
            </dl>
            <section class="notification-message">
              <h4>{{ selected.subject || '(No subject)' }}</h4>
              <pre>{{ selected.body }}</pre>
            </section>
            <footer class="amenity-modal-actions">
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
        background: #eef3ff;
        color: #1d3f7a;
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
export class NotificationQueuePageComponent implements OnInit {
  private readonly service = inject(CommunicationService);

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
          this.error = 'The queue could not be loaded.';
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
      error: () => (this.error = 'The queued message could not be opened.'),
    });
  }

  retry(row: NotificationQueueItem) {
    this.service.retryNotificationQueueItem(row.id).subscribe({ next: () => this.load(), error: () => (this.error = 'Retry failed.') });
  }

  cancel(row: NotificationQueueItem) {
    this.service.cancelNotificationQueueItem(row.id).subscribe({ next: () => this.load(), error: () => (this.error = 'Cancel failed.') });
  }

  skip(row: NotificationQueueItem) {
    this.service.markNotificationQueueItemSkipped(row.id).subscribe({ next: () => this.load(), error: () => (this.error = 'Skip failed.') });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  relatedLabel(row: NotificationQueueItem) {
    return row.relatedEntityType && row.relatedEntityId ? `${row.relatedEntityType}: ${row.relatedEntityId}` : '-';
  }
}
