import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HubConnectionBuilder } from '@microsoft/signalr';
import { AuthService } from '../auth/auth.service';
import { NotificationRealtimeService } from './notification-realtime.service';

describe('NotificationRealtimeService', () => {
  let authState: ReturnType<typeof signal<{ accessToken: string } | null>>;
  let service: NotificationRealtimeService;
  let connection: FakeConnection;
  let capturedUrl: string | null;
  let capturedOptions: { accessTokenFactory: () => string } | null;

  beforeEach(() => {
    vi.restoreAllMocks();
    connection = new FakeConnection();
    capturedUrl = null;
    capturedOptions = null;
    authState = signal<{ accessToken: string } | null>(null);

    vi.spyOn(HubConnectionBuilder.prototype, 'withUrl').mockImplementation(function (this: HubConnectionBuilder, url: string, options?: unknown) {
      capturedUrl = url;
      capturedOptions = options as { accessTokenFactory: () => string };
      return this;
    });
    vi.spyOn(HubConnectionBuilder.prototype, 'withAutomaticReconnect').mockImplementation(function (this: HubConnectionBuilder) {
      return this;
    });
    vi.spyOn(HubConnectionBuilder.prototype, 'configureLogging').mockImplementation(function (this: HubConnectionBuilder) {
      return this;
    });
    vi.spyOn(HubConnectionBuilder.prototype, 'build').mockReturnValue(connection as never);

    TestBed.configureTestingModule({
      providers: [
        NotificationRealtimeService,
        {
          provide: AuthService,
          useValue: {
            accessToken: computed(() => authState()?.accessToken ?? null),
            isAuthenticated: computed(() => authState() !== null),
          },
        },
      ],
    });
    service = TestBed.inject(NotificationRealtimeService);
  });

  it('builds the hub with an access token factory and automatic reconnect', async () => {
    authState.set({ accessToken: 'token-1' });

    await service.start();

    expect(capturedUrl).toBe('/hubs/notifications');
    expect(capturedOptions?.accessTokenFactory()).toBe('token-1');
    expect(HubConnectionBuilder.prototype.withAutomaticReconnect).toHaveBeenCalled();
    expect(connection.start).toHaveBeenCalled();
    expect(service.connected()).toBe(true);
  });

  it('handles notification, unread count, and read state messages inside Angular state', async () => {
    const notifications: unknown[] = [];
    const unreadCounts: number[] = [];
    const readStates: unknown[] = [];
    service.notificationReceived$.subscribe(event => notifications.push(event));
    service.unreadCountChanged$.subscribe(count => unreadCounts.push(count));
    service.readStateChanged$.subscribe(event => readStates.push(event));
    authState.set({ accessToken: 'token-1' });
    await service.start();

    connection.emit('notificationReceived', {
      notification: {
        id: 'notification-1',
        eventCode: 'ROOM_READY',
        title: 'Room ready',
        message: 'Room 101 is ready.',
        priority: 'High',
        createdOnUtc: '2026-06-10T09:00:00Z',
        isRead: false,
      },
      unreadCount: 3,
    });
    connection.emit('unreadCountChanged', { unreadCount: 5 });
    connection.emit('notificationReadStateChanged', {
      notificationId: 'notification-1',
      isRead: true,
      isArchived: false,
      unreadCount: 4,
    });

    expect(service.unreadCount()).toBe(4);
    expect(notifications).toHaveLength(1);
    expect(unreadCounts).toEqual([5]);
    expect(readStates).toHaveLength(1);
  });

  it('tracks reconnect and close lifecycle state', async () => {
    authState.set({ accessToken: 'token-1' });
    await service.start();

    connection.reconnecting();
    expect(service.connected()).toBe(false);
    connection.reconnected();
    expect(service.connected()).toBe(true);
    connection.close();
    expect(service.connected()).toBe(false);
  });

  it('stops the active connection and clears connected state', async () => {
    authState.set({ accessToken: 'token-1' });
    await service.start();

    await service.stop();

    expect(connection.stop).toHaveBeenCalled();
    expect(service.connected()).toBe(false);
  });
});

class FakeConnection {
  readonly start = vi.fn(() => Promise.resolve());
  readonly stop = vi.fn(() => Promise.resolve());
  private readonly handlers = new Map<string, (payload: unknown) => void>();
  private reconnectingHandler: (() => void) | null = null;
  private reconnectedHandler: (() => void) | null = null;
  private closeHandler: (() => void) | null = null;

  on(eventName: string, handler: (payload: unknown) => void) {
    this.handlers.set(eventName, handler);
  }

  onreconnecting(handler: () => void) {
    this.reconnectingHandler = handler;
  }

  onreconnected(handler: () => void) {
    this.reconnectedHandler = handler;
  }

  onclose(handler: () => void) {
    this.closeHandler = handler;
  }

  emit(eventName: string, payload: unknown) {
    this.handlers.get(eventName)?.(payload);
  }

  reconnecting() {
    this.reconnectingHandler?.();
  }

  reconnected() {
    this.reconnectedHandler?.();
  }

  close() {
    this.closeHandler?.();
  }
}
