import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CommunicationLookups, InAppNotification } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-in-app-notifications-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel in-app-page">
      <nav class="communication-subtabs" aria-label="In-app notifications">
        <button type="button" [class.active]="tab === 'inbox'" (click)="setTab('inbox')">Inbox</button>
        <button type="button" [class.active]="tab === 'staff'" (click)="setTab('staff')">Staff Notifications</button>
        <button type="button" [class.active]="tab === 'broadcast'" (click)="setTab('broadcast')">Broadcast Message</button>
      </nav>

      @if (tab === 'broadcast') {
        <form class="broadcast-form" (ngSubmit)="send()">
          <label class="amenity-field">
            <span>Hotel</span>
            <select class="amenity-select" [(ngModel)]="draft.hotelId" name="hotelId">
              <option [ngValue]="null">Global</option>
              <option *ngFor="let hotel of lookups.hotels" [ngValue]="hotel.id">{{ hotel.name }}</option>
            </select>
          </label>
          <label class="amenity-field">
            <span>User Id <b>*</b></span>
            <input class="amenity-input" required [(ngModel)]="draft.userId" name="userId" />
          </label>
          <label class="amenity-field">
            <span>Priority</span>
            <select class="amenity-select" [(ngModel)]="draft.priority" name="priority">
              <option *ngFor="let item of priorities" [value]="item">{{ item }}</option>
            </select>
          </label>
          <label class="amenity-field span-2">
            <span>Title <b>*</b></span>
            <input class="amenity-input" required [(ngModel)]="draft.title" name="title" />
          </label>
          <label class="amenity-field span-2">
            <span>Message <b>*</b></span>
            <textarea class="amenity-input message-box" required [(ngModel)]="draft.message" name="message"></textarea>
          </label>
          <footer class="form-actions">
            <button class="amenity-primary-button" type="submit">Send Broadcast</button>
          </footer>
        </form>
      } @else {
        <header class="amenity-panel-toolbar notification-toolbar">
          <label class="amenity-toolbar-field">
            <span>Priority</span>
            <select [(ngModel)]="priority" (change)="load()">
              <option value="">All Priorities</option>
              <option *ngFor="let item of priorities" [value]="item">{{ item }}</option>
            </select>
          </label>
          <label class="amenity-toolbar-field">
            <span>Read State</span>
            <select [(ngModel)]="readState" (change)="load()">
              <option value="">All</option>
              <option value="false">Unread</option>
              <option value="true">Read</option>
            </select>
          </label>
        </header>

        @if (loading) {
          <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
        } @else if (error) {
          <app-amenity-empty-state title="Unable to load in-app notifications" [message]="error" />
        } @else if (rows.length === 0) {
          <app-amenity-empty-state title="No in-app notifications found" message="New staff and admin alerts will appear here." />
        } @else {
          <section class="notification-list">
            <article *ngFor="let row of rows" [class.unread]="!row.isRead">
              <header>
                <strong>{{ row.title }}</strong>
                <span>{{ row.priority }}</span>
              </header>
              <p>{{ row.message }}</p>
              <footer>
                <span>{{ row.eventCode }} · {{ row.createdOnUtc | date: 'short' }}</span>
                <button class="amenity-row-action" type="button" (click)="markRead(row)" [disabled]="row.isRead">Mark Read</button>
              </footer>
            </article>
          </section>
        }
      }
    </section>
  `,
  styles: [
    `
      .in-app-page {
        min-width: 0;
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

      .broadcast-form {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(230px, 1fr));
        gap: 12px;
      }

      .span-2 {
        grid-column: 1 / -1;
      }

      .message-box {
        min-height: 110px;
        resize: vertical;
      }

      .form-actions {
        grid-column: 1 / -1;
      }

      .notification-list {
        display: grid;
        gap: 10px;
      }

      .notification-list article {
        border: 1px solid #dbe3ef;
        border-radius: 8px;
        padding: 12px;
      }

      .notification-list article.unread {
        border-color: #93c5fd;
        background: #eff6ff;
      }

      .notification-list header,
      .notification-list footer {
        display: flex;
        justify-content: space-between;
        gap: 12px;
      }

      .notification-list p {
        margin: 8px 0;
        overflow-wrap: anywhere;
      }
    `,
  ],
})
export class InAppNotificationsPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);

  readonly priorities = ['Low', 'Normal', 'High', 'Urgent'];
  tab: 'inbox' | 'staff' | 'broadcast' = 'inbox';
  rows: InAppNotification[] = [];
  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  priority = '';
  readState = '';
  loading = false;
  error = '';
  draft = {
    hotelId: null as string | null,
    userId: '',
    eventCode: 'BROADCAST_MESSAGE',
    title: '',
    message: '',
    priority: 'Normal',
  };

  ngOnInit() {
    this.service.getLookups().subscribe({ next: lookups => (this.lookups = lookups) });
    this.load();
  }

  setTab(value: 'inbox' | 'staff' | 'broadcast') {
    this.tab = value;
    if (value !== 'broadcast') this.load();
  }

  load() {
    this.loading = true;
    this.service
      .listInAppNotifications({
        page: 1,
        pageSize: 50,
        priority: this.priority || undefined,
        isRead: this.readState === '' ? undefined : this.readState === 'true',
      })
      .subscribe({
        next: result => {
          this.rows = result.items;
          this.loading = false;
        },
        error: () => {
          this.error = 'In-app notifications could not be loaded.';
          this.loading = false;
        },
      });
  }

  send() {
    this.service
      .createInAppNotification({
        ...this.draft,
        hotelId: this.draft.hotelId || null,
      })
      .subscribe({
        next: () => {
          this.draft.title = '';
          this.draft.message = '';
          this.tab = 'staff';
          this.load();
        },
        error: () => (this.error = 'Broadcast message could not be sent.'),
      });
  }

  markRead(row: InAppNotification) {
    this.service.markInAppNotificationRead(row.id).subscribe({ next: () => this.load(), error: () => (this.error = 'Notification could not be marked read.') });
  }
}
