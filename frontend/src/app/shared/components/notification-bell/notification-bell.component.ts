import { CommonModule } from '@angular/common';
import { Component, DestroyRef, HostListener, OnInit, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../../core/auth/auth.service';
import type { InAppNotification, RealtimeNotification } from '../../../core/models/communication.model';
import { CommunicationService } from '../../../core/services/communication.service';
import { NotificationRealtimeService } from '../../../core/services/notification-realtime.service';
import { PushNotificationService } from '../../../core/services/push-notification.service';
import { TranslationService } from '../../../core/services/translation.service';

type BellNotification = Pick<
  InAppNotification,
  'id' | 'eventCode' | 'title' | 'message' | 'priority' | 'deepLink' | 'createdOnUtc' | 'isRead'
> & {
  severity?: string | null;
  isArchived?: boolean | null;
};

@Component({
  selector: 'app-notification-bell',
  standalone: true,
  imports: [CommonModule],
  template: `
    @if (canUseNotifications()) {
      <section class="notification-bell" (click)="$event.stopPropagation()">
        <button
          type="button"
          class="bell-trigger"
          [class.connected]="realtime.connected()"
          [attr.aria-label]="t('notificationBell.open', 'Open notifications')"
          [attr.aria-expanded]="open()"
          [title]="t('notificationBell.open', 'Open notifications')"
          (click)="toggle()"
        >
          <span class="bell-icon" aria-hidden="true"></span>
          @if (unreadCount() > 0) {
            <span class="bell-badge">{{ badgeText() }}</span>
          }
        </button>

        @if (open()) {
          <section class="bell-popover" role="dialog" [attr.aria-label]="t('notificationBell.title', 'Notifications')">
            <header class="bell-popover-head">
              <section>
                <h4>{{ t('notificationBell.title', 'Notifications') }}</h4>
                <span>{{ unreadCount() }} {{ t('communication.inApp.unread', 'unread') }}</span>
              </section>
              <section class="bell-actions">
                <button type="button" [title]="t('common.refresh', 'Refresh')" (click)="loadLatest()">R</button>
                <button type="button" [disabled]="unreadCount() === 0" [title]="t('notificationBell.markAllRead', 'Mark all read')" (click)="markAllRead()">OK</button>
              </section>
            </header>

            @if (pushActionVisible()) {
              <section class="push-row">
                <span>{{ pushStatusText() }}</span>
                <button type="button" (click)="enablePush()" [disabled]="push.status() === 'registering'">
                  {{ push.status() === 'registering' ? t('notificationBell.enabling', 'Enabling') : t('notificationBell.enablePush', 'Enable Push') }}
                </button>
              </section>
            }

            @if (loading()) {
              <section class="bell-state bell-state--loading" role="status" aria-live="polite">
                <span class="bell-loader" aria-hidden="true"></span>
                <strong>{{ t('common.loading', 'Loading') }}</strong>
                <small>{{ t('notificationBell.loadingHint', 'Syncing your latest alerts') }}</small>
              </section>
            } @else if (error()) {
              <section class="bell-state error">{{ error() }}</section>
            } @else if (items().length === 0) {
              <section class="bell-state">{{ t('notificationBell.empty', 'No notifications') }}</section>
            } @else {
              <section class="bell-list">
                @for (item of items(); track item.id) {
                  <article [class.unread]="!item.isRead">
                    <button type="button" class="bell-item-main" (click)="openNotification(item)">
                      <strong>{{ item.title }}</strong>
                      <span>{{ item.message }}</span>
                    </button>
                    <footer>
                      <span>{{ item.eventCode }}</span>
                      <span>{{ item.createdOnUtc | date: 'short' }}</span>
                      <button type="button" [disabled]="item.isRead" (click)="markRead(item, $event)">
                        {{ t('communication.inApp.markRead', 'Mark Read') }}
                      </button>
                      <button type="button" (click)="archive(item, $event)">
                        {{ t('notificationBell.archive', 'Archive') }}
                      </button>
                    </footer>
                  </article>
                }
              </section>
            }

            <footer class="bell-popover-foot">
              <button type="button" (click)="goToInbox()">{{ t('notificationBell.viewInbox', 'View Inbox') }}</button>
              <button type="button" *ngIf="canManagePush()" (click)="goToPushDevices()">{{ t('notificationBell.devices', 'Devices') }}</button>
            </footer>
          </section>
        }
      </section>
    }
  `,
  styles: [
    `
      :host {
        display: inline-flex;
        height: 100%;
        align-items: center;
      }

      .notification-bell {
        position: relative;
        z-index: 2;
        display: inline-flex;
        height: 100%;
        align-items: center;
        border-left: 1px solid rgba(255, 255, 255, 0.2);
      }

      .bell-trigger {
        position: relative;
        display: inline-grid;
        width: 46px;
        height: 100%;
        place-items: center;
        border: 0;
        background: transparent;
        color: #fff;
        cursor: pointer;
      }

      .bell-trigger:hover,
      .bell-trigger:focus-visible,
      .bell-trigger.connected {
        background: rgba(255, 255, 255, 0.12);
      }

      .bell-icon {
        position: relative;
        width: 17px;
        height: 17px;
        border: 2px solid currentColor;
        border-bottom: 0;
        border-radius: 10px 10px 3px 3px;
      }

      .bell-icon::before {
        content: "";
        position: absolute;
        left: 50%;
        bottom: -5px;
        width: 23px;
        height: 2px;
        border-radius: 2px;
        background: currentColor;
        transform: translateX(-50%);
      }

      .bell-icon::after {
        content: "";
        position: absolute;
        left: 50%;
        bottom: -9px;
        width: 5px;
        height: 5px;
        border-radius: 50%;
        background: currentColor;
        transform: translateX(-50%);
      }

      .bell-badge {
        position: absolute;
        top: 10px;
        right: 7px;
        display: inline-grid;
        min-width: 18px;
        height: 18px;
        place-items: center;
        border: 2px solid #0b4778;
        border-radius: 999px;
        background: #d64b3f;
        color: #fff;
        font-size: 10px;
        font-weight: 900;
        line-height: 1;
      }

      .bell-popover {
        position: absolute;
        top: calc(100% + 8px);
        right: 0;
        z-index: 3600;
        display: grid;
        width: min(390px, calc(100vw - 24px));
        max-height: min(620px, calc(100vh - 86px));
        overflow: hidden;
        border: 1px solid #c8d6e5;
        border-radius: 8px;
        background: #fff;
        box-shadow: 0 20px 44px rgba(15, 35, 60, 0.22);
        color: #14263b;
        transform-origin: top right;
        animation: bell-popover-in 160ms ease-out;
      }

      .bell-popover::before {
        position: absolute;
        top: -6px;
        right: 18px;
        width: 12px;
        height: 12px;
        border-top: 1px solid #c8d6e5;
        border-left: 1px solid #c8d6e5;
        background: #f7fafc;
        content: "";
        transform: rotate(45deg);
      }

      .bell-popover-head,
      .bell-popover-foot,
      .push-row,
      article footer {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 8px;
        min-width: 0;
      }

      .bell-popover-head {
        position: relative;
        z-index: 1;
        padding: 12px 13px;
        border-bottom: 1px solid #dbe3ef;
        background: linear-gradient(135deg, #f8fbfe 0%, #eaf5fb 100%);
      }

      .bell-popover-head h4 {
        margin: 0;
        color: #14263b;
        font-size: 15px;
      }

      .bell-popover-head span,
      .push-row span,
      article footer span {
        color: #66788f;
        font-size: 11px;
        font-weight: 800;
      }

      .bell-actions {
        display: flex;
        gap: 6px;
      }

      .bell-actions button,
      .bell-popover-foot button,
      .push-row button,
      article footer button {
        min-height: 28px;
        border: 1px solid #bed3e5;
        border-radius: 4px;
        background: #fff;
        color: #12324f;
        cursor: pointer;
        font-size: 11px;
        font-weight: 900;
      }

      .bell-actions button {
        min-width: 32px;
      }

      .bell-actions button:disabled,
      .push-row button:disabled,
      article footer button:disabled {
        cursor: not-allowed;
        opacity: 0.5;
      }

      .push-row {
        padding: 9px 13px;
        border-bottom: 1px solid #e3ebf4;
        background: #fffaf0;
      }

      .bell-state {
        padding: 22px 14px;
        color: #66788f;
        font-size: 13px;
        font-weight: 800;
        text-align: center;
      }

      .bell-state.error {
        color: #b42318;
      }

      .bell-state--loading {
        display: grid;
        min-height: 118px;
        place-items: center;
        gap: 8px;
        background:
          linear-gradient(90deg, rgba(0, 122, 195, 0), rgba(0, 122, 195, 0.08), rgba(0, 122, 195, 0)),
          #f9fcfe;
        background-size: 220% 100%, auto;
        animation: bell-loading-shimmer 1.2s ease-in-out infinite;
      }

      .bell-state--loading strong {
        color: #173754;
        font-size: 13px;
        line-height: 1;
      }

      .bell-state--loading small {
        color: #66788f;
        font-size: 11px;
        font-weight: 700;
        line-height: 1;
      }

      .bell-loader {
        position: relative;
        display: inline-block;
        width: 32px;
        height: 32px;
        border: 3px solid #d7e8f3;
        border-top-color: #007ac3;
        border-radius: 50%;
        animation: bell-loader-spin 720ms linear infinite;
      }

      .bell-loader::after {
        position: absolute;
        inset: 7px;
        border-radius: 50%;
        background: #eaf5fb;
        content: "";
      }

      .bell-list {
        display: grid;
        max-height: 430px;
        overflow: auto;
      }

      article {
        display: grid;
        gap: 8px;
        padding: 10px 13px;
        border-bottom: 1px solid #edf2f7;
      }

      article.unread {
        background: #f5fbfc;
        box-shadow: inset 4px 0 #0b6770;
      }

      .bell-item-main {
        display: grid;
        gap: 4px;
        min-width: 0;
        border: 0;
        background: transparent;
        color: inherit;
        cursor: pointer;
        padding: 0;
        text-align: left;
      }

      .bell-item-main strong,
      .bell-item-main span {
        overflow: hidden;
        display: -webkit-box;
        -webkit-box-orient: vertical;
        overflow-wrap: anywhere;
      }

      .bell-item-main strong {
        -webkit-line-clamp: 1;
        color: #14263b;
        font-size: 13px;
        line-height: 1.25;
      }

      .bell-item-main span {
        -webkit-line-clamp: 2;
        color: #42536a;
        font-size: 12px;
        line-height: 1.35;
      }

      article footer {
        justify-content: flex-start;
        flex-wrap: wrap;
      }

      article footer button {
        padding: 0 8px;
      }

      .bell-popover-foot {
        position: relative;
        z-index: 1;
        padding: 9px 13px;
        border-top: 1px solid #dbe3ef;
        background: #f7fafc;
      }

      .bell-popover-foot button {
        min-width: 92px;
        padding: 0 10px;
        background: #12324f;
        color: #fff;
      }

      @media (max-width: 720px) {
        .bell-popover {
          right: -128px;
        }
      }

      @keyframes bell-popover-in {
        from {
          opacity: 0;
          transform: translateY(-8px) scale(0.98);
        }

        to {
          opacity: 1;
          transform: translateY(0) scale(1);
        }
      }

      @keyframes bell-loader-spin {
        to {
          transform: rotate(360deg);
        }
      }

      @keyframes bell-loading-shimmer {
        0% {
          background-position: 220% 0, 0 0;
        }

        100% {
          background-position: -220% 0, 0 0;
        }
      }

      @media (prefers-reduced-motion: reduce) {
        .bell-popover,
        .bell-state--loading,
        .bell-loader {
          animation: none;
        }
      }
    `,
  ],
})
export class NotificationBellComponent implements OnInit {
  readonly realtime = inject(NotificationRealtimeService);
  readonly push = inject(PushNotificationService);
  private readonly communication = inject(CommunicationService);
  private readonly auth = inject(AuthService);
  private readonly translations = inject(TranslationService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly open = signal(false);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly items = signal<BellNotification[]>([]);
  private readonly localUnreadCount = signal(0);

  readonly canUseNotifications = computed(() => this.auth.isAuthenticated());
  readonly canManagePush = computed(() => this.auth.isAuthenticated());
  readonly unreadCount = computed(() => Math.max(this.localUnreadCount(), this.realtime.unreadCount()));
  readonly pushActionVisible = computed(() =>
    this.canManagePush() && this.push.status() !== 'registered' && this.push.permission() !== 'denied'
  );

  ngOnInit() {
    if (!this.canUseNotifications()) {
      return;
    }

    void this.realtime.start();
    this.loadUnreadCount();
    this.loadLatest();

    this.realtime.notificationReceived$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(event => {
        this.localUnreadCount.set(Number(event.unreadCount ?? this.localUnreadCount()));
        this.prepend(event.notification);
      });

    this.realtime.unreadCountChanged$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(count => this.localUnreadCount.set(count));

    this.realtime.readStateChanged$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(event => {
        this.localUnreadCount.set(event.unreadCount);
        this.items.update(items => items.map(item => item.id === event.notificationId
          ? { ...item, isRead: event.isRead, isArchived: event.isArchived }
          : item).filter(item => !item.isArchived));
      });

    this.push.foregroundMessage$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.loadUnreadCount();
        this.loadLatest();
      });
  }

  @HostListener('document:click')
  close() {
    this.open.set(false);
  }

  toggle() {
    this.open.update(value => !value);
    if (this.open()) {
      this.loadLatest();
    }
  }

  loadLatest() {
    if (!this.canUseNotifications()) {
      return;
    }

    this.loading.set(true);
    this.error.set('');
    this.communication.listInAppNotifications({ page: 1, pageSize: 8, includeArchived: false }).subscribe({
      next: result => {
        this.items.set(result.items.map(toBellNotification));
        this.loading.set(false);
      },
      error: () => {
        this.error.set(this.t('notificationBell.loadError', 'Notifications could not be loaded.'));
        this.loading.set(false);
      },
    });
  }

  markRead(item: BellNotification, event?: Event) {
    event?.stopPropagation();
    if (item.isRead) {
      return;
    }

    this.communication.markInAppNotificationRead(item.id).subscribe({
      next: updated => {
        this.replaceItem(toBellNotification(updated));
        this.loadUnreadCount();
      },
      error: () => this.error.set(this.t('notificationBell.markReadError', 'Notification could not be marked read.')),
    });
  }

  archive(item: BellNotification, event: Event) {
    event.stopPropagation();
    this.communication.archiveInAppNotification(item.id).subscribe({
      next: () => {
        this.items.update(items => items.filter(row => row.id !== item.id));
        this.loadUnreadCount();
      },
      error: () => this.error.set(this.t('notificationBell.archiveError', 'Notification could not be archived.')),
    });
  }

  markAllRead() {
    this.communication.markAllInAppNotificationsRead({}).subscribe({
      next: result => {
        this.localUnreadCount.set(result.unreadCount);
        this.items.update(items => items.map(item => ({ ...item, isRead: true })));
      },
      error: () => this.error.set(this.t('notificationBell.markAllReadError', 'Notifications could not be marked read.')),
    });
  }

  openNotification(item: BellNotification) {
    const target = normalizeRoute(item.deepLink) ?? this.inboxRoute();
    const navigate = () => {
      this.open.set(false);
      this.router.navigateByUrl(target);
    };

    if (!item.isRead) {
      this.communication.markInAppNotificationRead(item.id).subscribe({
        next: updated => {
          this.replaceItem(toBellNotification(updated));
          this.loadUnreadCount();
          navigate();
        },
        error: navigate,
      });
      return;
    }

    navigate();
  }

  goToInbox() {
    this.open.set(false);
    this.router.navigateByUrl(this.inboxRoute());
  }

  goToPushDevices() {
    this.open.set(false);
    this.router.navigateByUrl(`${this.portalPrefix()}/property/communication/push-devices`);
  }

  async enablePush() {
    const device = await this.push.registerCurrentDevice();
    if (device) {
      this.loadLatest();
    }
  }

  badgeText() {
    const count = this.unreadCount();
    return count > 99 ? '99+' : String(count);
  }

  pushStatusText() {
    const status = this.push.status();
    if (status === 'config-missing') return this.t('notificationBell.pushConfigMissing', 'Push config missing');
    if (status === 'unsupported') return this.t('notificationBell.pushUnsupported', 'Push unsupported');
    if (status === 'permission-denied') return this.t('notificationBell.pushDenied', 'Push blocked');
    if (status === 'failed') return this.push.lastError() ?? this.t('notificationBell.pushFailed', 'Push failed');
    return this.t('notificationBell.pushAvailable', 'Push available');
  }

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }

  private loadUnreadCount() {
    this.communication.getUnreadNotificationCount().subscribe({
      next: result => this.localUnreadCount.set(result.unreadCount),
      error: () => undefined,
    });
  }

  private prepend(notification: RealtimeNotification) {
    const nextItem: BellNotification = {
      ...notification,
      isArchived: false,
    };
    this.items.update(items => [nextItem, ...items.filter(item => item.id !== nextItem.id)].slice(0, 8));
  }

  private replaceItem(item: BellNotification) {
    this.items.update(items => items.map(row => row.id === item.id ? item : row));
  }

  private inboxRoute() {
    return `${this.portalPrefix()}/property/communication/inbox`;
  }

  private portalPrefix() {
    return this.auth.isOwner() ? '/owner' : '/admin';
  }
}

function toBellNotification(notification: InAppNotification): BellNotification {
  return {
    id: notification.id,
    eventCode: notification.eventCode,
    title: notification.title,
    message: notification.message,
    priority: notification.priority,
    severity: notification.severity,
    deepLink: notification.deepLink,
    createdOnUtc: notification.createdOnUtc,
    isRead: notification.isRead,
    isArchived: notification.isArchived,
  };
}

function normalizeRoute(value: string | null | undefined) {
  const trimmed = value?.trim();
  if (!trimmed) {
    return null;
  }

  return trimmed.startsWith('/') ? trimmed : `/${trimmed}`;
}
