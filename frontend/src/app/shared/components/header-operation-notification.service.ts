import { Injectable, signal } from '@angular/core';

export type HeaderOperationNotificationType = 'success' | 'delete' | 'error' | 'info';

export interface HeaderOperationNotification {
  id: number;
  message: string;
  type: HeaderOperationNotificationType;
}

@Injectable({ providedIn: 'root' })
export class HeaderOperationNotificationService {
  private nextId = 1;
  private dismissTimer: ReturnType<typeof setTimeout> | null = null;

  readonly notification = signal<HeaderOperationNotification | null>(null);

  success(message: string, durationMs = 3500) {
    this.show(message, 'success', durationMs);
  }

  deleted(message: string, durationMs = 3500) {
    this.show(message, 'delete', durationMs);
  }

  error(message: string, durationMs = 5000) {
    this.show(message, 'error', durationMs);
  }

  info(message: string, durationMs = 3500) {
    this.show(message, 'info', durationMs);
  }

  clear() {
    this.clearTimer();
    this.notification.set(null);
  }

  private show(message: string, type: HeaderOperationNotificationType, durationMs: number) {
    this.clearTimer();
    const notification: HeaderOperationNotification = {
      id: this.nextId++,
      message,
      type,
    };
    this.notification.set(notification);

    if (durationMs > 0) {
      this.dismissTimer = setTimeout(() => {
        if (this.notification()?.id === notification.id) {
          this.clear();
        }
      }, durationMs);
    }
  }

  private clearTimer() {
    if (this.dismissTimer) {
      clearTimeout(this.dismissTimer);
      this.dismissTimer = null;
    }
  }
}
