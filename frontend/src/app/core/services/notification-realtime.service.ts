import { Injectable, NgZone, effect, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import type {
  RealtimeNotificationReadState,
  RealtimeNotificationReceived,
} from '../models/communication.model';

@Injectable({ providedIn: 'root' })
export class NotificationRealtimeService {
  private readonly auth = inject(AuthService);
  private readonly zone = inject(NgZone);
  private readonly notificationReceivedSubject = new Subject<RealtimeNotificationReceived>();
  private readonly unreadCountChangedSubject = new Subject<number>();
  private readonly readStateChangedSubject = new Subject<RealtimeNotificationReadState>();
  private connection: HubConnection | null = null;
  private startPromise: Promise<void> | null = null;

  readonly connected = signal(false);
  readonly unreadCount = signal(0);
  readonly notificationReceived$ = this.notificationReceivedSubject.asObservable();
  readonly unreadCountChanged$ = this.unreadCountChangedSubject.asObservable();
  readonly readStateChanged$ = this.readStateChangedSubject.asObservable();

  constructor() {
    effect(() => {
      const token = this.auth.accessToken();
      if (this.auth.isAuthenticated() && token) {
        void this.start();
        return;
      }

      void this.stop();
    });
  }

  async start() {
    if (typeof window === 'undefined' || !this.auth.accessToken()) {
      return;
    }

    if (this.connection) {
      return this.startPromise ?? Promise.resolve();
    }

    const connection = new HubConnectionBuilder()
      .withUrl('/hubs/notifications', {
        accessTokenFactory: () => this.auth.accessToken() ?? '',
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    this.configureConnection(connection);
    this.connection = connection;
    this.startPromise = connection
      .start()
      .then(() => this.zone.run(() => this.connected.set(true)))
      .catch(error => {
        this.zone.run(() => this.connected.set(false));
        this.connection = null;
        console.warn('Notification realtime connection failed.', error);
      })
      .finally(() => {
        this.startPromise = null;
      });

    return this.startPromise;
  }

  async stop() {
    const connection = this.connection;
    this.connection = null;
    this.connected.set(false);

    if (!connection) {
      return;
    }

    await connection.stop().catch(() => undefined);
  }

  private configureConnection(connection: HubConnection) {
    connection.on('notificationReceived', payload => {
      this.zone.run(() => {
        const event = payload as RealtimeNotificationReceived;
        this.unreadCount.set(Number(event.unreadCount ?? 0));
        this.notificationReceivedSubject.next(event);
      });
    });

    connection.on('unreadCountChanged', payload => {
      this.zone.run(() => {
        const count = typeof payload === 'number' ? payload : Number(payload?.unreadCount ?? 0);
        this.unreadCount.set(count);
        this.unreadCountChangedSubject.next(count);
      });
    });

    connection.on('notificationReadStateChanged', payload => {
      this.zone.run(() => {
        const event = payload as RealtimeNotificationReadState;
        this.unreadCount.set(Number(event.unreadCount ?? this.unreadCount()));
        this.readStateChangedSubject.next(event);
      });
    });

    connection.onreconnecting(() => this.zone.run(() => this.connected.set(false)));
    connection.onreconnected(() => this.zone.run(() => this.connected.set(true)));
    connection.onclose(() => this.zone.run(() => this.connected.set(false)));
  }
}
