import { Injectable, InjectionToken, inject, signal } from '@angular/core';
import { getApps, initializeApp } from 'firebase/app';
import type { FirebaseApp } from 'firebase/app';
import { getMessaging, getToken, isSupported, onMessage } from 'firebase/messaging';
import type { MessagePayload, Messaging } from 'firebase/messaging';
import { Subject, firstValueFrom } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import type { PushDevice } from '../models/communication.model';
import { CommunicationService } from './communication.service';
import { firebaseMessagingEnabled, firebasePublicConfig } from './firebase-config';

export type PushRegistrationStatus =
  | 'idle'
  | 'config-missing'
  | 'unsupported'
  | 'permission-required'
  | 'permission-denied'
  | 'registering'
  | 'registered'
  | 'failed';

export interface PushMessagingGateway {
  messagingEnabled(): boolean;
  isSupported(): Promise<boolean>;
  registerServiceWorker(): Promise<ServiceWorkerRegistration>;
  getDeviceToken(registration: ServiceWorkerRegistration): Promise<string>;
  onForegroundMessage(handler: (payload: MessagePayload) => void): Promise<() => void>;
}

@Injectable({ providedIn: 'root' })
export class FirebasePushMessagingGateway implements PushMessagingGateway {
  private app: FirebaseApp | null = null;
  private messaging: Messaging | null = null;

  messagingEnabled() {
    return firebaseMessagingEnabled();
  }

  isSupported() {
    return isSupported().catch(() => false);
  }

  registerServiceWorker() {
    return navigator.serviceWorker.register('/firebase-messaging-sw.js');
  }

  async getDeviceToken(registration: ServiceWorkerRegistration) {
    return getToken(await this.getMessaging(), {
      vapidKey: firebasePublicConfig.vapidPublicKey,
      serviceWorkerRegistration: registration,
    });
  }

  async onForegroundMessage(handler: (payload: MessagePayload) => void) {
    return onMessage(await this.getMessaging(), handler);
  }

  private async getMessaging() {
    if (this.messaging) {
      return this.messaging;
    }

    this.app = getApps().length > 0 ? getApps()[0] : initializeApp(firebasePublicConfig);
    this.messaging = getMessaging(this.app);
    return this.messaging;
  }
}

export const PUSH_MESSAGING_GATEWAY = new InjectionToken<PushMessagingGateway>('PUSH_MESSAGING_GATEWAY', {
  providedIn: 'root',
  factory: () => inject(FirebasePushMessagingGateway),
});

@Injectable({ providedIn: 'root' })
export class PushNotificationService {
  private readonly communication = inject(CommunicationService);
  private readonly auth = inject(AuthService);
  private readonly gateway = inject(PUSH_MESSAGING_GATEWAY);
  private readonly foregroundMessageSubject = new Subject<MessagePayload>();
  private foregroundUnsubscribe: (() => void) | null = null;

  readonly status = signal<PushRegistrationStatus>('idle');
  readonly permission = signal<NotificationPermission | 'unsupported'>(readNotificationPermission());
  readonly lastError = signal<string | null>(null);
  readonly foregroundMessage$ = this.foregroundMessageSubject.asObservable();

  async registerCurrentDevice(): Promise<PushDevice | null> {
    this.lastError.set(null);

    if (!this.gateway.messagingEnabled()) {
      this.status.set('config-missing');
      this.lastError.set('Firebase messaging config is missing.');
      return null;
    }

    if (typeof window === 'undefined' || !('Notification' in window) || !('serviceWorker' in navigator)) {
      this.status.set('unsupported');
      this.permission.set('unsupported');
      this.lastError.set('This browser does not support web push.');
      return null;
    }

    const supported = await this.gateway.isSupported();
    if (!supported) {
      this.status.set('unsupported');
      this.permission.set('unsupported');
      this.lastError.set('Firebase messaging is not supported in this browser.');
      return null;
    }

    if (Notification.permission !== 'granted') {
      this.status.set('permission-required');
      const permission = await Notification.requestPermission();
      this.permission.set(permission);
      if (permission !== 'granted') {
        this.status.set('permission-denied');
        return null;
      }
    }

    this.status.set('registering');

    try {
      const registration = await this.gateway.registerServiceWorker();
      const token = await this.gateway.getDeviceToken(registration);

      if (!token) {
        throw new Error('Firebase did not return a device token.');
      }

      const device = await firstValueFrom(this.communication.registerPushDevice({
        deviceToken: token,
        platform: 'Web',
        pushProvider: 'FCM',
        deviceName: this.deviceName(),
        browserName: this.browserName(),
        appVersion: 'web',
        osVersion: this.osVersion(),
        hotelId: this.auth.currentUser()?.selectedHotelId ?? null,
      }));

      await this.ensureForegroundListener();
      this.status.set('registered');
      return device;
    } catch (error) {
      this.status.set('failed');
      this.lastError.set(error instanceof Error ? error.message : 'Push registration failed.');
      return null;
    }
  }

  private async ensureForegroundListener() {
    if (this.foregroundUnsubscribe) {
      return;
    }

    this.foregroundUnsubscribe = await this.gateway.onForegroundMessage(payload => {
      this.foregroundMessageSubject.next(payload);
    });
  }

  private deviceName() {
    if (typeof navigator === 'undefined') {
      return 'Web browser';
    }

    return `${this.browserName()} on ${this.osVersion()}`;
  }

  private browserName() {
    if (typeof navigator === 'undefined') {
      return 'Browser';
    }

    const agent = navigator.userAgent;
    if (agent.includes('Edg/')) return 'Microsoft Edge';
    if (agent.includes('Chrome/')) return 'Chrome';
    if (agent.includes('Firefox/')) return 'Firefox';
    if (agent.includes('Safari/') && !agent.includes('Chrome/')) return 'Safari';
    return 'Browser';
  }

  private osVersion() {
    if (typeof navigator === 'undefined') {
      return 'Web';
    }

    const agent = navigator.userAgent;
    if (agent.includes('Windows')) return 'Windows';
    if (agent.includes('Android')) return 'Android';
    if (agent.includes('iPhone') || agent.includes('iPad')) return 'iOS';
    if (agent.includes('Mac OS')) return 'macOS';
    if (agent.includes('Linux')) return 'Linux';
    return 'Web';
  }
}

function readNotificationPermission(): NotificationPermission | 'unsupported' {
  if (typeof window === 'undefined' || !('Notification' in window)) {
    return 'unsupported';
  }

  return Notification.permission;
}
