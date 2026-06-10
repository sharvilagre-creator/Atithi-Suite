import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import type { InAppNotification } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { NotificationInboxPageComponent } from './notification-inbox-page.component';

describe('NotificationInboxPageComponent', () => {
  let fixture: ComponentFixture<NotificationInboxPageComponent>;
  let communication: ReturnType<typeof createCommunicationStub>;
  let router: { navigateByUrl: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    communication = createCommunicationStub();
    router = { navigateByUrl: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [NotificationInboxPageComponent],
      providers: [
        { provide: CommunicationService, useValue: communication },
        { provide: TranslationService, useValue: { translateOrDefault: (_key: string, fallback: string, params?: Record<string, string | number>) => render(fallback, params) } },
        { provide: Router, useValue: router },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(NotificationInboxPageComponent);
    fixture.detectChanges();
  });

  it('loads notifications and applies filter query values from the toolbar', () => {
    const component = fixture.componentInstance;
    component.readState = 'false';
    component.priority = 'Urgent';
    component.eventCode = ' PAYMENT_FAILED ';
    component.includeArchived = true;

    component.reloadFirstPage();

    expect(communication.listInAppNotifications).toHaveBeenLastCalledWith({
      page: 1,
      pageSize: 25,
      isRead: false,
      priority: 'Urgent',
      eventCode: 'PAYMENT_FAILED',
      includeArchived: true,
    });
    expect(component.rows).toHaveLength(2);
    expect(component.unreadOnPage).toBe(1);
    expect((fixture.nativeElement.textContent as string)).toContain('Notification Inbox');
  });

  it('marks read, unread, single archive, and bulk read/archive actions', () => {
    const component = fixture.componentInstance;

    component.markRead(component.rows[0]);
    component.markUnread(component.rows[1]);
    component.markAllRead();
    component.archive(component.rows[0]);
    expect(component.rows.some(row => row.id === 'notification-1')).toBe(false);
    component.archiveAll();

    expect(communication.markInAppNotificationRead).toHaveBeenCalledWith('notification-1');
    expect(communication.markInAppNotificationUnread).toHaveBeenCalledWith('notification-2');
    expect(communication.markAllInAppNotificationsRead).toHaveBeenCalledWith({ eventCode: null });
    expect(communication.archiveInAppNotification).toHaveBeenCalledWith('notification-1');
    expect(communication.archiveAllInAppNotifications).toHaveBeenCalledWith({ eventCode: null });
  });

  it('marks unread rows before opening deep links', () => {
    fixture.componentInstance.openDeepLink(notification({ deepLink: 'admin/bookings/1' }));

    expect(communication.markInAppNotificationRead).toHaveBeenCalledWith('notification-1');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/bookings/1');
  });

  it('shows error state when the inbox cannot load', async () => {
    TestBed.resetTestingModule();
    const failingCommunication = createCommunicationStub();
    failingCommunication.listInAppNotifications.mockReturnValue(throwError(() => new Error('network')));

    await TestBed.configureTestingModule({
      imports: [NotificationInboxPageComponent],
      providers: [
        { provide: CommunicationService, useValue: failingCommunication },
        { provide: TranslationService, useValue: { translateOrDefault: (_key: string, fallback: string) => fallback } },
        { provide: Router, useValue: router },
      ],
    }).compileComponents();

    const errorFixture = TestBed.createComponent(NotificationInboxPageComponent);
    errorFixture.detectChanges();

    expect(errorFixture.componentInstance.loading).toBe(false);
    expect(errorFixture.componentInstance.error).toContain('Inbox could not be loaded');
  });
});

function createCommunicationStub() {
  return {
    listInAppNotifications: vi.fn(() => of({ items: [notification(), notification({ id: 'notification-2', title: 'Payment received', isRead: true })], totalCount: 2, page: 1, pageSize: 25 })),
    markInAppNotificationRead: vi.fn((id: string) => of(notification({ id, isRead: true, readOnUtc: '2026-06-10T09:05:00Z' }))),
    markInAppNotificationUnread: vi.fn((id: string) => of(notification({ id, isRead: false, readOnUtc: null }))),
    markAllInAppNotificationsRead: vi.fn(() => of({ updatedCount: 2, unreadCount: 0 })),
    archiveInAppNotification: vi.fn((id: string) => of(notification({ id, isRead: true, isArchived: true }))),
    archiveAllInAppNotifications: vi.fn(() => of({ updatedCount: 2, unreadCount: 0 })),
  };
}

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

function render(value: string, params?: Record<string, string | number>) {
  return Object.entries(params ?? {}).reduce((text, [key, param]) => text.replace(`{${key}}`, String(param)), value);
}
