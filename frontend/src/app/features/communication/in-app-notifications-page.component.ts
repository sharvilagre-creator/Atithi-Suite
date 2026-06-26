import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CommunicationLookups, CreateInAppNotificationRequest, InAppNotification } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { countNoun, t, valueLabel } from './communication-i18n';

type InAppTab = 'inbox' | 'staff' | 'broadcast';

@Component({
  selector: 'app-in-app-notifications-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel in-app-page">
      <nav class="communication-subtabs in-app-tabs" [attr.aria-label]="t('communication.inApp.aria', 'In-app notifications')">
        <button type="button" [class.active]="tab === 'inbox'" (click)="setTab('inbox')">
          <strong>{{ t('communication.inApp.inbox', 'Inbox') }}</strong>
          <span>{{ unreadCount }} {{ t('communication.inApp.unread', 'unread') }}</span>
        </button>
        <button type="button" [class.active]="tab === 'staff'" (click)="setTab('staff')">
          <strong>{{ t('communication.inApp.staffNotifications', 'Staff Notifications') }}</strong>
          <span>{{ urgentCount }} {{ t('communication.priority.urgent', 'urgent') }}</span>
        </button>
        <button type="button" [class.active]="tab === 'broadcast'" (click)="setTab('broadcast')">
          <strong>{{ t('communication.inApp.broadcastMessage', 'Broadcast Message') }}</strong>
          <span>{{ t('communication.inApp.manualInAppSend', 'Manual in-app send') }}</span>
        </button>
      </nav>

      @if (tab === 'broadcast') {
        <section class="broadcast-panel">
          <header class="broadcast-heading">
            <section>
              <h4>{{ t('communication.inApp.broadcastMessage', 'Broadcast Message') }}</h4>
              <p>{{ draft.eventCode }}</p>
            </section>
            <span class="priority-badge" [class.high]="draft.priority === 'High'" [class.urgent]="draft.priority === 'Urgent'">
              {{ priorityLabel(draft.priority) }}
            </span>
          </header>

          <form class="broadcast-form" (ngSubmit)="send()">
            <label class="amenity-field">
              <span>{{ t('master.hotel', 'Hotel') }}</span>
              <select class="amenity-select" [(ngModel)]="draft.hotelId" name="hotelId">
                <option [ngValue]="null">{{ t('communication.common.global', 'Global') }}</option>
                <option *ngFor="let hotel of lookups.hotels" [ngValue]="hotel.id">{{ hotel.name }}</option>
              </select>
            </label>
            <label class="amenity-field">
              <span>{{ t('communication.inApp.recipientUserId', 'Recipient User Id') }} <b>*</b></span>
              <input class="amenity-input" required [(ngModel)]="draft.userId" name="userId" />
            </label>
            <label class="amenity-field">
              <span>{{ t('communication.common.priority', 'Priority') }}</span>
              <select class="amenity-select" [(ngModel)]="draft.priority" name="priority">
                <option *ngFor="let item of priorities" [value]="item">{{ priorityLabel(item) }}</option>
              </select>
            </label>
            <label class="amenity-field">
              <span>{{ t('communication.common.eventCode', 'Event Code') }}</span>
              <select class="amenity-select" [(ngModel)]="draft.eventCode" name="eventCode">
                <option *ngFor="let item of broadcastEventCodes" [value]="item">{{ item }}</option>
              </select>
            </label>
            <label class="amenity-field span-2">
              <span>{{ t('communication.inApp.deepLink', 'Deep Link') }}</span>
              <input class="amenity-input" [(ngModel)]="draft.deepLink" name="deepLink" placeholder="/admin/property/dashboard" />
            </label>
            <label class="amenity-field span-2">
              <span>{{ t('communication.inApp.title', 'Title') }} <b>*</b></span>
              <input class="amenity-input" required [(ngModel)]="draft.title" name="title" />
            </label>
            <label class="amenity-field span-2">
              <span>{{ t('communication.common.message', 'Message') }} <b>*</b></span>
              <textarea class="amenity-input message-box" required [(ngModel)]="draft.message" name="message"></textarea>
            </label>
            <footer class="form-actions">
              <button class="amenity-primary-button" type="submit">{{ t('communication.inApp.sendBroadcast', 'Send Broadcast') }}</button>
            </footer>
          </form>
        </section>
      } @else {
        <header class="in-app-filter-panel">
          <section class="in-app-list-heading">
            <section>
              <h4>{{ tab === 'inbox' ? t('communication.inApp.inbox', 'Inbox') : t('communication.inApp.staffNotifications', 'Staff Notifications') }}</h4>
              <p>{{ tab === 'inbox' ? t('communication.inApp.inboxDescription', 'Admin and user notification inbox') : t('communication.inApp.staffDescription', 'Staff alert history and pending reads') }}</p>
            </section>
            <section class="in-app-stats">
              <span>{{ totalCount }} {{ recordNoun(totalCount) }}</span>
              <span>{{ unreadCount }} {{ t('communication.inApp.unread', 'unread') }}</span>
            </section>
          </section>

          <section class="in-app-filter-grid">
            <label>
              <span>{{ t('master.hotel', 'Hotel') }}</span>
              <select class="amenity-select" [(ngModel)]="hotelId">
                <option value="">{{ t('master.allHotels', 'All Hotels') }}</option>
                <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
              </select>
            </label>
            <label>
              <span>{{ t('communication.common.priority', 'Priority') }}</span>
              <select class="amenity-select" [(ngModel)]="priority">
                <option value="">{{ t('communication.inApp.allPriorities', 'All Priorities') }}</option>
                <option *ngFor="let item of priorities" [value]="item">{{ priorityLabel(item) }}</option>
              </select>
            </label>
            <label>
              <span>{{ t('communication.inApp.readState', 'Read State') }}</span>
              <select class="amenity-select" [(ngModel)]="readState">
                <option value="">{{ t('common.all', 'All') }}</option>
                <option value="false">{{ t('communication.inApp.unreadTitle', 'Unread') }}</option>
                <option value="true">{{ t('communication.inApp.read', 'Read') }}</option>
              </select>
            </label>
            <label>
              <span>{{ t('communication.common.eventCode', 'Event Code') }}</span>
              <input class="amenity-input" [(ngModel)]="eventCode" placeholder="BROADCAST_MESSAGE" (keyup.enter)="load()" />
            </label>
            <section class="filter-actions">
              <button class="amenity-cancel-button" type="button" (click)="clearFilters()">{{ t('communication.common.clear', 'Clear') }}</button>
              <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
            </section>
          </section>
        </header>

        @if (loading) {
          <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
        } @else if (error) {
          <app-amenity-empty-state [title]="t('communication.inApp.unableToLoad', 'Unable to load in-app notifications')" [message]="error" />
        } @else if (rows.length === 0) {
          <app-amenity-empty-state [title]="t('communication.inApp.noRows', 'No in-app notifications found')" [message]="t('communication.inApp.empty', 'New staff and admin alerts will appear here.')" />
        } @else {
          <section class="notification-list">
            <article *ngFor="let row of rows" [class.unread]="!row.isRead">
              <header class="notification-card-header">
                <section>
                  <strong>{{ row.title }}</strong>
                  <span>{{ row.userId }}</span>
                </section>
                <section class="notification-badges">
                  <span class="priority-badge" [class.high]="row.priority === 'High'" [class.urgent]="row.priority === 'Urgent'">
                    {{ priorityLabel(row.priority) }}
                  </span>
                  <span class="read-badge" [class.unread]="!row.isRead">{{ row.isRead ? t('communication.inApp.read', 'Read') : t('communication.inApp.unreadTitle', 'Unread') }}</span>
                </section>
              </header>
              <p>{{ row.message }}</p>
              <section class="notification-meta">
                <span>{{ row.eventCode }}</span>
                <span>{{ row.createdOnUtc | date: 'short' }}</span>
                <span *ngIf="row.deepLink">{{ row.deepLink }}</span>
              </section>
              <footer class="notification-card-actions">
                <span>{{ row.relatedEntityType || t('communication.inApp.notification', 'Notification') }}</span>
                <button class="amenity-row-action" type="button" (click)="markRead(row)" [disabled]="row.isRead">{{ t('communication.inApp.markRead', 'Mark Read') }}</button>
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
        gap: 14px;
        min-width: 0;
      }

      .in-app-tabs {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin: 0;
      }

      .in-app-tabs button {
        display: inline-grid;
        gap: 1px;
        min-width: 172px;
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

      .in-app-tabs button.active {
        border-color: #0b6770;
        border-left: 4px solid #b98422;
        background: #f5fbfc;
        color: #062c55;
      }

      .in-app-tabs strong {
        font-size: 13px;
        line-height: 1.1;
      }

      .in-app-tabs span {
        color: #64748b;
        font-size: 11px;
        font-weight: 800;
      }

      .in-app-filter-panel,
      .broadcast-panel {
        display: grid;
        gap: 12px;
        padding: 13px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .in-app-list-heading,
      .broadcast-heading,
      .notification-card-header,
      .notification-card-actions {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .in-app-list-heading h4,
      .broadcast-heading h4 {
        margin: 0;
        color: #14263b;
        font-size: 15px;
      }

      .in-app-list-heading p,
      .broadcast-heading p {
        margin: 3px 0 0;
        color: #62748a;
        font-size: 12px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .in-app-stats,
      .notification-badges {
        display: flex;
        flex-wrap: wrap;
        gap: 7px;
        justify-content: flex-end;
      }

      .in-app-stats span,
      .priority-badge,
      .read-badge {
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

      .priority-badge {
        border-color: #bcd4dd;
        background: #f2fbfc;
        color: #0b6770;
      }

      .priority-badge.high {
        border-color: #fed7aa;
        background: #fff7ed;
        color: #9a3412;
      }

      .priority-badge.urgent {
        border-color: #fecaca;
        background: #fff7f7;
        color: #b42318;
      }

      .read-badge.unread {
        border-color: #c8d6e5;
        background: #eef8fa;
        color: #0b6770;
      }

      .in-app-filter-grid {
        display: grid;
        grid-template-columns: minmax(190px, 1.2fr) repeat(3, minmax(150px, 1fr)) auto;
        gap: 10px;
        align-items: end;
        min-width: 0;
      }

      .in-app-filter-grid label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .in-app-filter-grid label > span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .in-app-filter-grid input,
      .in-app-filter-grid select {
        width: 100%;
        min-width: 0;
      }

      .filter-actions {
        display: flex;
        gap: 8px;
        justify-content: flex-end;
      }

      .filter-actions button,
      .form-actions button {
        min-height: 38px;
        min-width: 94px;
      }

      .broadcast-form {
        display: grid;
        grid-template-columns: repeat(4, minmax(160px, 1fr));
        gap: 12px;
      }

      .span-2 {
        grid-column: span 2;
      }

      .message-box {
        min-height: 128px;
        resize: vertical;
      }

      .form-actions {
        grid-column: 1 / -1;
        display: flex;
        justify-content: flex-end;
      }

      .notification-list {
        display: grid;
        gap: 10px;
        max-height: clamp(330px, calc(100vh - 415px), 620px);
        overflow: auto;
        padding-right: 2px;
      }

      .notification-list article {
        display: grid;
        gap: 8px;
        border: 1px solid #dbe3ef;
        border-radius: 8px;
        padding: 12px 13px;
        background: #fff;
        box-shadow: 0 1px 2px rgba(18, 38, 63, 0.05);
      }

      .notification-list article.unread {
        border-color: #96d1d8;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .notification-card-header strong {
        display: block;
        color: #14263b;
        font-size: 14px;
        line-height: 1.25;
        overflow-wrap: anywhere;
      }

      .notification-card-header section:first-child > span,
      .notification-card-actions > span {
        display: block;
        margin-top: 3px;
        color: #62748a;
        font-size: 11px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .notification-list p {
        margin: 0;
        color: #26394f;
        font-size: 13px;
        line-height: 1.45;
        overflow-wrap: anywhere;
      }

      .notification-meta {
        display: flex;
        flex-wrap: wrap;
        gap: 7px;
      }

      .notification-meta span {
        padding: 3px 7px;
        border: 1px solid #d9e2ec;
        background: #f8fafc;
        color: #5f7187;
        font-size: 11px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      @media (max-width: 1180px) {
        .in-app-filter-grid,
        .broadcast-form {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .filter-actions,
        .form-actions {
          justify-content: flex-start;
        }
      }

      @media (max-width: 700px) {
        .in-app-tabs button {
          min-width: calc(50% - 4px);
        }

        .in-app-list-heading,
        .broadcast-heading,
        .notification-card-header,
        .notification-card-actions {
          display: grid;
        }

        .in-app-stats,
        .notification-badges {
          justify-content: flex-start;
        }

        .in-app-filter-grid,
        .broadcast-form {
          grid-template-columns: 1fr;
        }

        .span-2 {
          grid-column: 1 / -1;
        }
      }
    `,
  ],
})
export class InAppNotificationsPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

  readonly priorities = ['Low', 'Normal', 'High', 'Urgent'];
  readonly broadcastEventCodes = ['BROADCAST_MESSAGE', 'STAFF_NOTIFICATION', 'HOUSEKEEPING_ALERT', 'MAINTENANCE_ALERT', 'DAILY_MANAGER_SUMMARY'];

  tab: InAppTab = 'inbox';
  rows: InAppNotification[] = [];
  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  totalCount = 0;
  hotelId = '';
  priority = '';
  readState = '';
  eventCode = '';
  loading = false;
  error = '';
  draft: CreateInAppNotificationRequest = {
    hotelId: null,
    userId: '',
    eventCode: 'BROADCAST_MESSAGE',
    title: '',
    message: '',
    priority: 'Normal',
    deepLink: '',
  };

  get unreadCount() {
    return this.rows.filter(row => !row.isRead).length;
  }

  get urgentCount() {
    return this.rows.filter(row => row.priority === 'Urgent').length;
  }

  ngOnInit() {
    this.service.getLookups().subscribe({ next: lookups => (this.lookups = lookups) });
    this.load();
  }

  setTab(value: InAppTab) {
    this.tab = value;
    if (value !== 'broadcast') this.load();
  }

  load() {
    this.loading = true;
    this.error = '';
    this.service
      .listInAppNotifications({
        page: 1,
        pageSize: 50,
        hotelId: this.hotelId || undefined,
        priority: this.priority || undefined,
        isRead: this.readState === '' ? undefined : this.readState === 'true',
        eventCode: this.eventCode || undefined,
      })
      .subscribe({
        next: result => {
          this.rows = result.items;
          this.totalCount = result.totalCount;
          this.loading = false;
        },
        error: () => {
          this.error = this.t('communication.inApp.loadError', 'In-app notifications could not be loaded.');
          this.loading = false;
        },
      });
  }

  send() {
    this.service
      .createInAppNotification({
        ...this.draft,
        hotelId: this.draft.hotelId || null,
        deepLink: this.draft.deepLink?.trim() || null,
      })
      .subscribe({
        next: () => {
          this.resetDraft();
          this.tab = 'staff';
          this.load();
        },
        error: () => (this.error = this.t('communication.inApp.sendError', 'Broadcast message could not be sent.')),
      });
  }

  markRead(row: InAppNotification) {
    this.service.markInAppNotificationRead(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('communication.inApp.markReadError', 'Notification could not be marked read.')),
    });
  }

  clearFilters() {
    this.hotelId = '';
    this.priority = '';
    this.readState = '';
    this.eventCode = '';
    this.load();
  }

  private resetDraft() {
    this.draft = {
      hotelId: this.draft.hotelId || null,
      userId: '',
      eventCode: 'BROADCAST_MESSAGE',
      title: '',
      message: '',
      priority: 'Normal',
      deepLink: '',
    };
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return t(this.translations, key, fallback, params);
  }

  priorityLabel(value: string | null | undefined) {
    return valueLabel(this.translations, 'communication.priority', value);
  }

  recordNoun(count: number) {
    return countNoun(this.translations, count, 'communication.common.record', 'record', 'communication.common.records', 'records');
  }
}
