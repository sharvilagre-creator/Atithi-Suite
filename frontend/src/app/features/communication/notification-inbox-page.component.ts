import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import type { InAppNotification } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { countNoun, t, valueLabel } from './communication-i18n';

@Component({
  selector: 'app-notification-inbox-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel inbox-page">
      <header class="inbox-toolbar">
        <section>
          <h4>{{ t('notificationInbox.title', 'Notification Inbox') }}</h4>
          <p>{{ totalCount }} {{ recordNoun(totalCount) }} - {{ unreadOnPage }} {{ t('communication.inApp.unread', 'unread') }}</p>
        </section>
        <section class="toolbar-actions">
          <button type="button" class="amenity-cancel-button" (click)="load()">{{ t('common.refresh', 'Refresh') }}</button>
          <button type="button" class="amenity-primary-button" [disabled]="unreadOnPage === 0" (click)="markAllRead()">{{ t('notificationInbox.markAllRead', 'Mark All Read') }}</button>
          <button type="button" class="amenity-cancel-button" [disabled]="rows.length === 0" (click)="archiveAll()">{{ t('notificationInbox.archiveAll', 'Archive All') }}</button>
        </section>
      </header>

      <section class="inbox-filters">
        <label>
          <span>{{ t('communication.inApp.readState', 'Read State') }}</span>
          <select class="amenity-select" [(ngModel)]="readState" (change)="reloadFirstPage()">
            <option value="">{{ t('common.all', 'All') }}</option>
            <option value="false">{{ t('communication.inApp.unreadTitle', 'Unread') }}</option>
            <option value="true">{{ t('communication.inApp.read', 'Read') }}</option>
          </select>
        </label>
        <label>
          <span>{{ t('communication.common.priority', 'Priority') }}</span>
          <select class="amenity-select" [(ngModel)]="priority" (change)="reloadFirstPage()">
            <option value="">{{ t('communication.inApp.allPriorities', 'All Priorities') }}</option>
            <option *ngFor="let item of priorities" [value]="item">{{ priorityLabel(item) }}</option>
          </select>
        </label>
        <label>
          <span>{{ t('communication.common.eventCode', 'Event Code') }}</span>
          <input class="amenity-input" [(ngModel)]="eventCode" placeholder="PAYMENT_RECEIVED" (keyup.enter)="reloadFirstPage()" />
        </label>
        <label class="archive-toggle">
          <span>{{ t('notificationInbox.showArchived', 'Show Archived') }}</span>
          <input type="checkbox" [(ngModel)]="includeArchived" (change)="reloadFirstPage()" />
        </label>
      </section>

      @if (message) {
        <section class="inbox-message">{{ message }}</section>
      }

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('notificationInbox.unableToLoad', 'Unable to load inbox')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('notificationInbox.emptyTitle', 'Inbox is empty')" [message]="t('notificationInbox.empty', 'New notifications will appear here.')" />
      } @else {
        <section class="inbox-list">
          @for (row of rows; track row.id) {
            <article [class.unread]="!row.isRead" [class.archived]="row.isArchived">
              <header>
                <section>
                  <strong>{{ row.title }}</strong>
                  <span>{{ row.eventCode }} - {{ row.createdOnUtc | date: 'short' }}</span>
                </section>
                <section class="badges">
                  <span class="priority-badge" [class.high]="row.priority === 'High'" [class.urgent]="row.priority === 'Urgent'">{{ priorityLabel(row.priority) }}</span>
                  <span class="read-badge" [class.unread]="!row.isRead">{{ row.isRead ? t('communication.inApp.read', 'Read') : t('communication.inApp.unreadTitle', 'Unread') }}</span>
                  @if (row.isArchived) {
                    <span class="read-badge">{{ t('notificationInbox.archived', 'Archived') }}</span>
                  }
                </section>
              </header>
              <p>{{ row.message }}</p>
              <footer>
                <section>
                  @if (row.relatedEntityType) {
                    <span>{{ row.relatedEntityType }}</span>
                  }
                  @if (row.deepLink) {
                    <button type="button" class="link-action" (click)="openDeepLink(row)">{{ t('notificationInbox.open', 'Open') }}</button>
                  }
                </section>
                <section class="row-actions">
                  <button type="button" class="amenity-row-action" [disabled]="row.isRead" (click)="markRead(row)">{{ t('communication.inApp.markRead', 'Mark Read') }}</button>
                  <button type="button" class="amenity-row-action" [disabled]="!row.isRead" (click)="markUnread(row)">{{ t('notificationInbox.markUnread', 'Mark Unread') }}</button>
                  <button type="button" class="amenity-row-action warn" [disabled]="row.isArchived" (click)="archive(row)">{{ t('notificationInbox.archive', 'Archive') }}</button>
                </section>
              </footer>
            </article>
          }
        </section>

        <footer class="inbox-pager">
          <button type="button" class="amenity-cancel-button" [disabled]="page === 1" (click)="previousPage()">{{ t('common.previous', 'Previous') }}</button>
          <span>{{ t('communication.common.pageNumber', 'Page {page}', { page: page }) }}</span>
          <button type="button" class="amenity-cancel-button" [disabled]="page * pageSize >= totalCount" (click)="nextPage()">{{ t('common.next', 'Next') }}</button>
        </footer>
      }
    </section>
  `,
  styles: [
    `
      .inbox-page {
        gap: 14px;
        min-width: 0;
      }

      .inbox-toolbar,
      .inbox-list article header,
      .inbox-list article footer,
      .inbox-pager {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .inbox-toolbar {
        padding: 12px 13px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .inbox-toolbar h4 {
        margin: 0;
        color: #14263b;
        font-size: 16px;
      }

      .inbox-toolbar p {
        margin: 3px 0 0;
        color: #64748b;
        font-size: 12px;
        font-weight: 800;
      }

      .toolbar-actions,
      .row-actions,
      .badges,
      .inbox-list article footer section {
        display: flex;
        flex-wrap: wrap;
        gap: 7px;
        align-items: center;
      }

      .toolbar-actions button {
        min-height: 36px;
      }

      .inbox-filters {
        display: grid;
        grid-template-columns: repeat(3, minmax(170px, 1fr)) auto;
        gap: 10px;
        align-items: end;
      }

      .inbox-filters label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .inbox-filters label > span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .archive-toggle {
        min-height: 58px;
        align-content: center;
        justify-items: center;
        border: 1px solid #d8e2ed;
        background: #fff;
        padding: 6px 10px;
      }

      .inbox-message {
        border: 1px solid #c8d6e5;
        background: #f8fafc;
        color: #12324f;
        font-size: 12px;
        font-weight: 800;
        padding: 9px 11px;
      }

      .inbox-list {
        display: grid;
        gap: 10px;
      }

      .inbox-list article {
        display: grid;
        gap: 9px;
        border: 1px solid #dbe3ef;
        border-radius: 8px;
        background: #fff;
        padding: 12px 13px;
      }

      .inbox-list article.unread {
        border-color: #96d1d8;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .inbox-list article.archived {
        opacity: 0.72;
      }

      .inbox-list strong {
        display: block;
        color: #14263b;
        font-size: 14px;
        overflow-wrap: anywhere;
      }

      .inbox-list header section:first-child span,
      .inbox-list footer span {
        display: block;
        margin-top: 3px;
        color: #65758a;
        font-size: 11px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .inbox-list p {
        margin: 0;
        color: #26394f;
        font-size: 13px;
        line-height: 1.45;
        overflow-wrap: anywhere;
      }

      .priority-badge,
      .read-badge {
        display: inline-flex;
        min-height: 24px;
        align-items: center;
        border: 1px solid #d9e2ec;
        background: #f8fafc;
        color: #14263b;
        font-size: 12px;
        font-weight: 900;
        padding: 3px 9px;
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
        border-color: #96d1d8;
        background: #eef8fa;
        color: #0b6770;
      }

      .link-action {
        min-height: 28px;
        border: 1px solid #bed3e5;
        border-radius: 4px;
        background: #fff;
        color: #12324f;
        cursor: pointer;
        font-size: 11px;
        font-weight: 900;
        padding: 0 9px;
      }

      .inbox-pager {
        justify-content: center;
      }

      .inbox-pager span {
        color: #52667d;
        font-size: 12px;
        font-weight: 900;
      }

      @media (max-width: 980px) {
        .inbox-toolbar,
        .inbox-list article header,
        .inbox-list article footer {
          align-items: flex-start;
          flex-direction: column;
        }

        .inbox-filters {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }
      }

      @media (max-width: 640px) {
        .inbox-filters {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class NotificationInboxPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);
  private readonly router = inject(Router);

  readonly priorities = ['Low', 'Normal', 'High', 'Urgent'];
  rows: InAppNotification[] = [];
  totalCount = 0;
  page = 1;
  pageSize = 25;
  readState = '';
  priority = '';
  eventCode = '';
  includeArchived = false;
  loading = false;
  error = '';
  message = '';

  get unreadOnPage() {
    return this.rows.filter(row => !row.isRead).length;
  }

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading = true;
    this.error = '';
    this.message = '';
    this.service.listInAppNotifications({
      page: this.page,
      pageSize: this.pageSize,
      isRead: this.readState === '' ? undefined : this.readState === 'true',
      priority: this.priority || undefined,
      eventCode: this.eventCode.trim() || undefined,
      includeArchived: this.includeArchived,
    }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
        this.page = result.page;
        this.pageSize = result.pageSize;
        this.loading = false;
      },
      error: () => {
        this.error = this.t('notificationInbox.loadError', 'Inbox could not be loaded.');
        this.loading = false;
      },
    });
  }

  reloadFirstPage() {
    this.page = 1;
    this.load();
  }

  markRead(row: InAppNotification) {
    this.service.markInAppNotificationRead(row.id).subscribe({
      next: updated => this.replace(updated),
      error: () => this.message = this.t('notificationInbox.markReadError', 'Notification could not be marked read.'),
    });
  }

  markUnread(row: InAppNotification) {
    this.service.markInAppNotificationUnread(row.id).subscribe({
      next: updated => this.replace(updated),
      error: () => this.message = this.t('notificationInbox.markUnreadError', 'Notification could not be marked unread.'),
    });
  }

  archive(row: InAppNotification) {
    this.service.archiveInAppNotification(row.id).subscribe({
      next: updated => {
        if (this.includeArchived) {
          this.replace(updated);
          return;
        }

        this.rows = this.rows.filter(item => item.id !== row.id);
        this.totalCount = Math.max(0, this.totalCount - 1);
      },
      error: () => this.message = this.t('notificationInbox.archiveError', 'Notification could not be archived.'),
    });
  }

  markAllRead() {
    this.service.markAllInAppNotificationsRead({ eventCode: this.eventCode.trim() || null }).subscribe({
      next: result => {
        this.rows = this.rows.map(row => ({ ...row, isRead: true, readOnUtc: row.readOnUtc ?? new Date().toISOString() }));
        this.message = this.t('notificationInbox.updatedCount', '{count} notifications updated.', { count: result.updatedCount });
      },
      error: () => this.message = this.t('notificationInbox.markAllReadError', 'Notifications could not be marked read.'),
    });
  }

  archiveAll() {
    this.service.archiveAllInAppNotifications({ eventCode: this.eventCode.trim() || null }).subscribe({
      next: result => {
        this.message = this.t('notificationInbox.updatedCount', '{count} notifications updated.', { count: result.updatedCount });
        this.load();
      },
      error: () => this.message = this.t('notificationInbox.archiveAllError', 'Notifications could not be archived.'),
    });
  }

  openDeepLink(row: InAppNotification) {
    const route = row.deepLink?.trim();
    if (!route) {
      return;
    }

    if (!row.isRead) {
      this.service.markInAppNotificationRead(row.id).subscribe({ next: updated => this.replace(updated), error: () => undefined });
    }

    this.router.navigateByUrl(route.startsWith('/') ? route : `/${route}`);
  }

  previousPage() {
    if (this.page <= 1) {
      return;
    }

    this.page -= 1;
    this.load();
  }

  nextPage() {
    if (this.page * this.pageSize >= this.totalCount) {
      return;
    }

    this.page += 1;
    this.load();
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

  private replace(updated: InAppNotification) {
    this.rows = this.rows.map(row => row.id === updated.id ? updated : row);
  }
}
