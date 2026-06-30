import { Component, inject } from '@angular/core';
import { HeaderOperationNotificationService } from './header-operation-notification.service';

@Component({
  selector: 'app-header-operation-notification',
  standalone: true,
  template: `
    @if (notification(); as current) {
      <section
        class="header-operation-notice"
        [class.header-operation-notice--success]="current.type === 'success'"
        [class.header-operation-notice--delete]="current.type === 'delete'"
        [class.header-operation-notice--error]="current.type === 'error'"
        [class.header-operation-notice--info]="current.type === 'info'"
        role="status"
        aria-live="polite"
      >
        <span class="header-operation-notice-text">{{ current.message }}</span>
      </section>
    }
  `,
  styles: [`
    :host {
      position: absolute;
      z-index: 2;
      top: 7px;
      right: auto;
      left: calc(clamp(196px, 14vw, 220px) + clamp(180px, 20vw, 260px) + 10px);
      display: flex;
      width: clamp(220px, 22vw, 360px);
      min-width: 0;
      justify-content: flex-start;
      pointer-events: none;
    }

    .header-operation-notice {
      display: inline-flex;
      max-width: 100%;
      min-height: 30px;
      align-items: center;
      gap: 8px;
      padding: 5px 8px 5px 12px;
      border: 1px solid #2f7d42;
      border-radius: 2px;
      background: #348447;
      color: #fff;
      font-size: 13px;
      font-weight: 800;
      line-height: 17px;
      box-shadow: 0 8px 18px rgba(19, 82, 38, 0.24);
      animation: header-operation-notice-enter 240ms ease-out both;
      pointer-events: auto;
    }

    .header-operation-notice--success,
    .header-operation-notice--delete {
      border-color: #2f7d42;
      background: #348447;
      color: #fff;
      box-shadow: 0 8px 18px rgba(19, 82, 38, 0.24);
    }

    .header-operation-notice--error {
      border-color: #a82f2f;
      background: #c63d3d;
      color: #fff;
      box-shadow: 0 8px 18px rgba(116, 24, 24, 0.25);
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

    @keyframes header-operation-notice-enter {
      from {
        opacity: 0;
        transform: translateY(-16px);
      }

      to {
        opacity: 1;
        transform: translateY(0);
      }
    }

    @media (max-width: 1280px) {
      :host {
        left: calc(clamp(196px, 14vw, 220px) + clamp(168px, 18vw, 220px) + 10px);
        width: clamp(200px, 22vw, 320px);
      }
    }

    @media (max-width: 1180px) {
      :host {
        left: 350px;
        width: 260px;
      }
    }

    @media (max-width: 1080px) {
      :host {
        left: 322px;
        width: 240px;
      }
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
}
