import { Component, inject } from '@angular/core';
import { HeaderOperationNotificationService } from './header-operation-notification.service';

@Component({
  selector: 'app-header-operation-notification',
  standalone: true,
  template: `
    @if (notification(); as current) {
      <section
        class="header-operation-notice"
        [class.header-operation-notice--delete]="current.type === 'delete'"
        [class.header-operation-notice--error]="current.type === 'error'"
        [class.header-operation-notice--info]="current.type === 'info'"
        role="status"
        aria-live="polite"
      >
        <span class="header-operation-notice-text">{{ current.message }}</span>
        <button type="button" aria-label="Close message" (click)="clear()">x</button>
      </section>
    }
  `,
  styles: [`
    :host {
      position: absolute;
      z-index: 2;
      top: 9px;
      right: clamp(180px, 28vw, 520px);
      left: clamp(330px, 30vw, 520px);
      display: flex;
      min-width: 0;
      justify-content: center;
      pointer-events: none;
    }

    .header-operation-notice {
      display: inline-flex;
      max-width: 100%;
      min-height: 24px;
      align-items: center;
      gap: 8px;
      padding: 3px 6px 3px 10px;
      border: 1px solid #7fc998;
      background: #edfff4;
      color: #0f6b2f;
      font-size: 12px;
      font-weight: 800;
      line-height: 16px;
      box-shadow: 0 1px 0 rgba(15, 107, 47, 0.12);
      pointer-events: auto;
    }

    .header-operation-notice--delete {
      border-color: #e2bf42;
      background: #fff8cc;
      color: #6b5100;
      box-shadow: 0 1px 0 rgba(107, 81, 0, 0.12);
    }

    .header-operation-notice--error {
      border-color: #f2a6a6;
      background: #fff0f0;
      color: #991b1b;
      box-shadow: 0 1px 0 rgba(153, 27, 27, 0.12);
    }

    .header-operation-notice--info {
      border-color: #8cc7eb;
      background: #e8f5fc;
      color: #005a8f;
      box-shadow: 0 1px 0 rgba(0, 90, 143, 0.12);
    }

    .header-operation-notice-text {
      min-width: 0;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    button {
      height: 18px;
      min-width: 18px;
      padding: 0 6px;
      border: 1px solid currentColor;
      background: rgba(255, 255, 255, 0.72);
      color: inherit;
      cursor: pointer;
      font: inherit;
      font-size: 10px;
      line-height: 16px;
    }

    @media (max-width: 900px) {
      :host {
        top: 48px;
        right: 12px;
        left: 12px;
      }

      .header-operation-notice {
        max-width: calc(100vw - 24px);
      }
    }
  `],
})
export class HeaderOperationNotificationComponent {
  private readonly notifications = inject(HeaderOperationNotificationService);
  readonly notification = this.notifications.notification;

  clear() {
    this.notifications.clear();
  }
}
