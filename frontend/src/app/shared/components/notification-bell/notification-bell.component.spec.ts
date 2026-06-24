import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { Router } from '@angular/router';
import { of, Subject } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { InAppNotification, RealtimeNotificationReceived, RealtimeNotificationReadState } from '../../../core/models/communication.model';
import { CommunicationService } from '../../../core/services/communication.service';
import { NotificationRealtimeService } from '../../../core/services/notification-realtime.service';
import { PushNotificationService } from '../../../core/services/push-notification.service';
import { TranslationService } from '../../../core/services/translation.service';
import { NotificationBellComponent } from './notification-bell.component';

describe('NotificationBellComponent', () => {
  let fixture: ComponentFixture<NotificationBellComponent>;
  let communication: {
    getUnreadNotificationCount: ReturnType<typeof vi.fn>;
    listInAppNotifications: ReturnType<typeof vi.fn>;
    markInAppNotificationRead: ReturnType<typeof vi.fn>;
    markAllInAppNotificationsRead: ReturnType<typeof vi.fn>;
    archiveInAppNotification: ReturnType<typeof vi.fn>;
  };
  let router: { navigateByUrl: ReturnType<typeof vi.fn> };
  let notificationReceived: Subject<RealtimeNotificationReceived>;
  let unreadCountChanged: Subject<number>;
  let readStateChanged: Subject<RealtimeNotificationReadState>;
  let foregroundMessage: Subject<unknown>;
  let realtimeUnread: ReturnType<typeof signal<number>>;

  beforeEach(async () => {
    notificationReceived = new Subject<RealtimeNotificationReceived>();
    unreadCountChanged = new Subject<number>();
    readStateChanged = new Subject<RealtimeNotificationReadState>();
    foregroundMessage = new Subject<unknown>();
    realtimeUnread = signal(0);
    communication = {
      getUnreadNotificationCount: vi.fn(() => of({ unreadCount: 2 })),
      listInAppNotifications: vi.fn(() => of({ items: [notification(), notification({ id: 'notification-2', title: 'Payment received', isRead: true })], totalCount: 2, page: 1, pageSize: 8 })),
      markInAppNotificationRead: vi.fn((id: string) => of(notification({ id, isRead: true }))),
      markAllInAppNotificationsRead: vi.fn(() => of({ updatedCount: 2, unreadCount: 0 })),
      archiveInAppNotification: vi.fn((id: string) => of(notification({ id, isRead: true, isArchived: true }))),
    };
    router = { navigateByUrl: vi.fn(() => Promise.resolve(true)) };

    await TestBed.configureTestingModule({
      imports: [NotificationBellComponent],
      providers: [
        {
          provide: AuthService,
          useValue: {
            isAuthenticated: signal(true),
            isOwner: signal(false),
            hasAnyPermission: vi.fn(() => true),
          },
        },
        { provide: CommunicationService, useValue: communication },
        {
          provide: NotificationRealtimeService,
          useValue: {
            connected: signal(true),
            unreadCount: realtimeUnread,
            notificationReceived$: notificationReceived.asObservable(),
            unreadCountChanged$: unreadCountChanged.asObservable(),
            readStateChanged$: readStateChanged.asObservable(),
            start: vi.fn(() => Promise.resolve()),
          },
        },
        {
          provide: PushNotificationService,
          useValue: {
            status: signal('idle'),
            permission: signal('default'),
            lastError: signal<string | null>(null),
            foregroundMessage$: foregroundMessage.asObservable(),
            registerCurrentDevice: vi.fn(() => Promise.resolve(pushDevice())),
          },
        },
        { provide: TranslationService, useValue: { translateOrDefault: (_key: string, fallback: string) => fallback } },
        { provide: Router, useValue: router },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(NotificationBellComponent);
    fixture.detectChanges();
  });

  it('loads unread count, shows the badge, and renders latest dropdown items', () => {
    fixture.nativeElement.querySelector('.bell-trigger').click();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(communication.getUnreadNotificationCount).toHaveBeenCalled();
    expect(communication.listInAppNotifications).toHaveBeenCalledWith({ page: 1, pageSize: 8, includeArchived: false });
    expect(fixture.nativeElement.querySelector('.bell-badge').textContent.trim()).toBe('2');
    expect(text).toContain('Room ready');
    expect(text).toContain('Payment received');
  });

  it('shows the animated loading state while notifications refresh', () => {
    const pending = new Subject<ReturnType<typeof notificationList>>();
    communication.listInAppNotifications.mockReturnValueOnce(pending.asObservable());

    fixture.componentInstance.open.set(true);
    fixture.componentInstance.loadLatest();
    fixture.detectChanges();

    const state = fixture.nativeElement.querySelector('.bell-state--loading') as HTMLElement;
    expect(state).toBeTruthy();
    expect(state.textContent).toContain('Loading');
    expect(state.textContent).toContain('Syncing your latest alerts');
    expect(state.querySelector('.bell-loader')).toBeTruthy();

    pending.next(notificationList());
    pending.complete();
  });

  it('marks one notification read and refreshes unread count', () => {
    const item = fixture.componentInstance.items()[0];

    fixture.componentInstance.markRead(item);

    expect(communication.markInAppNotificationRead).toHaveBeenCalledWith('notification-1');
    expect(fixture.componentInstance.items()[0].isRead).toBe(true);
    expect(communication.getUnreadNotificationCount).toHaveBeenCalledTimes(2);
  });

  it('marks all read and archives individual notifications', () => {
    const stopPropagation = vi.fn();

    fixture.componentInstance.markAllRead();
    fixture.componentInstance.archive(fixture.componentInstance.items()[0], { stopPropagation } as unknown as Event);

    expect(communication.markAllInAppNotificationsRead).toHaveBeenCalledWith({});
    expect(fixture.componentInstance.items().every(item => item.isRead)).toBe(true);
    expect(communication.archiveInAppNotification).toHaveBeenCalledWith('notification-1');
    expect(stopPropagation).toHaveBeenCalled();
    expect(fixture.componentInstance.items().some(item => item.id === 'notification-1')).toBe(false);
  });

  it('prepends SignalR notifications and applies read state updates', () => {
    notificationReceived.next({
      notification: {
        id: 'notification-3',
        eventCode: 'MAINTENANCE_BLOCKED',
        title: 'Maintenance blocked',
        message: 'Room needs manager review.',
        priority: 'Urgent',
        createdOnUtc: '2026-06-10T10:00:00Z',
        isRead: false,
      },
      unreadCount: 3,
    });
    unreadCountChanged.next(4);
    readStateChanged.next({ notificationId: 'notification-3', isRead: true, isArchived: true, unreadCount: 1 });

    expect(fixture.componentInstance.unreadCount()).toBe(1);
    expect(fixture.componentInstance.items().some(item => item.id === 'notification-3')).toBe(false);
  });

  it('marks unread notification read before navigating to its deep link and exposes inbox/device routes', () => {
    fixture.componentInstance.openNotification(notification({ deepLink: 'admin/bookings/1' }));
    fixture.componentInstance.goToInbox();
    fixture.componentInstance.goToPushDevices();

    expect(communication.markInAppNotificationRead).toHaveBeenCalledWith('notification-1');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/bookings/1');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/property/communication/inbox');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/property/communication/push-devices');
  });
});

function notification(overrides: Partial<InAppNotification> = {}): InAppNotification {
  return {
    id: 'notification-1',
    userId: 'user-1',
    eventCode: 'ROOM_READY',
    title: 'Room ready',
    message: 'Room 101 is ready.',
    priority: 'High',
    deepLink: '/admin/rooms/101',
    isRead: false,
    isArchived: false,
    createdOnUtc: '2026-06-10T09:00:00Z',
    ...overrides,
  };
}

function pushDevice() {
  return {
    id: 'device-1',
    deviceTokenHash: 'hash',
    platform: 'Web',
    pushProvider: 'FCM',
    isActive: true,
    createdOnUtc: '2026-06-10T09:00:00Z',
  };
}

function notificationList() {
  return {
    items: [notification()],
    totalCount: 1,
    page: 1,
    pageSize: 8,
  };
}
