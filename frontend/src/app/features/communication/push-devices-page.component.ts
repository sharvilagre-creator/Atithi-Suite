import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { PushDevice } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { PushNotificationService } from '../../core/services/push-notification.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { t } from './communication-i18n';

@Component({
  selector: 'app-push-devices-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel push-page">
      <header class="push-toolbar">
        <section>
          <h4>{{ t('pushDevices.title', 'Push Devices') }}</h4>
          <p>{{ totalCount }} {{ t('pushDevices.registered', 'registered') }} - {{ activeCount }} {{ t('pushDevices.active', 'active') }}</p>
        </section>
        <section class="toolbar-actions">
          <button type="button" class="amenity-primary-button" [disabled]="push.status() === 'registering'" (click)="registerDevice()">
            {{ push.status() === 'registering' ? t('notificationBell.enabling', 'Enabling') : t('pushDevices.registerThisBrowser', 'Register This Browser') }}
          </button>
          <button type="button" class="amenity-cancel-button" (click)="load()">{{ t('common.refresh', 'Refresh') }}</button>
        </section>
      </header>

      @if (statusText) {
        <section class="push-message" [class.error]="isError">{{ statusText }}</section>
      }

      <form class="push-test-panel" (ngSubmit)="sendTest()">
        <label>
          <span>{{ t('pushDevices.testDevice', 'Test Device') }}</span>
          <select class="amenity-select" [(ngModel)]="testDeviceId" name="testDeviceId">
            <option [ngValue]="null">{{ t('pushDevices.firstActiveDevice', 'First active device') }}</option>
            <option *ngFor="let row of rows" [ngValue]="row.id">{{ deviceLabel(row) }}</option>
          </select>
        </label>
        <label>
          <span>{{ t('communication.inApp.title', 'Title') }}</span>
          <input class="amenity-input" required [(ngModel)]="testTitle" name="testTitle" />
        </label>
        <label>
          <span>{{ t('communication.common.message', 'Message') }}</span>
          <input class="amenity-input" required [(ngModel)]="testMessage" name="testMessage" />
        </label>
        <button type="submit" class="amenity-primary-button">{{ t('pushDevices.sendTest', 'Send Test') }}</button>
      </form>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('pushDevices.unableToLoad', 'Unable to load push devices')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('pushDevices.emptyTitle', 'No push devices')" [message]="t('pushDevices.empty', 'Register this browser to receive push notifications.')" />
      } @else {
        <section class="device-grid">
          @for (row of rows; track row.id) {
            <article [class.inactive]="!row.isActive">
              <header>
                <section>
                  <strong>{{ deviceLabel(row) }}</strong>
                  <span>{{ row.deviceTokenHash }}</span>
                </section>
                <span class="status-badge" [class.inactive]="!row.isActive">{{ row.isActive ? t('pushDevices.active', 'active') : t('pushDevices.inactive', 'inactive') }}</span>
              </header>
              <section class="device-meta">
                <span>{{ row.pushProvider }}</span>
                <span>{{ row.platform }}</span>
                <span>{{ row.createdOnUtc | date: 'short' }}</span>
                @if (row.lastSeenOnUtc) {
                  <span>{{ lastSeenText(row) }}</span>
                }
              </section>
              <footer>
                <button type="button" class="amenity-row-action" (click)="selectForTest(row)">{{ t('pushDevices.test', 'Test') }}</button>
                <button type="button" class="amenity-row-action warn" (click)="unregister(row)">{{ t('pushDevices.unregister', 'Unregister') }}</button>
              </footer>
            </article>
          }
        </section>
      }
    </section>
  `,
  styles: [
    `
      .push-page {
        gap: 14px;
        min-width: 0;
      }

      .push-toolbar,
      .device-grid article header,
      .device-grid article footer {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .push-toolbar,
      .push-test-panel {
        padding: 12px 13px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .push-toolbar h4 {
        margin: 0;
        color: #14263b;
        font-size: 16px;
      }

      .push-toolbar p {
        margin: 3px 0 0;
        color: #64748b;
        font-size: 12px;
        font-weight: 800;
      }

      .toolbar-actions,
      .device-meta {
        display: flex;
        flex-wrap: wrap;
        gap: 7px;
        align-items: center;
      }

      .push-test-panel {
        display: grid;
        grid-template-columns: minmax(180px, 1.1fr) repeat(2, minmax(180px, 1fr)) auto;
        gap: 10px;
        align-items: end;
      }

      .push-test-panel label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .push-test-panel label > span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .push-test-panel button,
      .toolbar-actions button {
        min-height: 36px;
      }

      .push-message {
        border: 1px solid #c8d6e5;
        background: #f8fafc;
        color: #12324f;
        font-size: 12px;
        font-weight: 800;
        padding: 9px 11px;
      }

      .push-message.error {
        border-color: #fecaca;
        background: #fff7f7;
        color: #b42318;
      }

      .device-grid {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
        gap: 10px;
      }

      .device-grid article {
        display: grid;
        gap: 10px;
        border: 1px solid #dbe3ef;
        border-radius: 8px;
        background: #fff;
        padding: 12px 13px;
      }

      .device-grid article.inactive {
        opacity: 0.72;
      }

      .device-grid strong {
        display: block;
        color: #14263b;
        font-size: 14px;
        overflow-wrap: anywhere;
      }

      .device-grid header section:first-child span,
      .device-meta span {
        display: block;
        margin-top: 3px;
        color: #65758a;
        font-size: 11px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .device-meta span,
      .status-badge {
        border: 1px solid #d9e2ec;
        background: #f8fafc;
        padding: 3px 8px;
      }

      .status-badge {
        color: #166534;
        background: #f2fbf7;
        border-color: #9fd4c3;
        font-size: 12px;
        font-weight: 900;
      }

      .status-badge.inactive {
        background: #f8fafc;
        color: #64748b;
        border-color: #d9e2ec;
      }

      @media (max-width: 1080px) {
        .push-toolbar {
          align-items: flex-start;
          flex-direction: column;
        }

        .push-test-panel {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }
      }

      @media (max-width: 640px) {
        .push-test-panel {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class PushDevicesPageComponent implements OnInit {
  readonly push = inject(PushNotificationService);
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

  rows: PushDevice[] = [];
  totalCount = 0;
  loading = false;
  error = '';
  statusText = '';
  isError = false;
  testDeviceId: string | null = null;
  testTitle = 'Atithi suite push test';
  testMessage = 'Push notifications are ready.';

  get activeCount() {
    return this.rows.filter(row => row.isActive).length;
  }

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading = true;
    this.error = '';
    this.service.listPushDevices().subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
        this.loading = false;
      },
      error: () => {
        this.error = this.t('pushDevices.loadError', 'Push devices could not be loaded.');
        this.loading = false;
      },
    });
  }

  async registerDevice() {
    this.statusText = '';
    this.isError = false;
    const device = await this.push.registerCurrentDevice();
    if (device) {
      this.statusText = this.t('pushDevices.registeredMessage', 'Browser registered for push notifications.');
      this.load();
      return;
    }

    this.statusText = this.push.lastError() ?? this.t('pushDevices.registerError', 'Browser could not be registered.');
    this.isError = true;
  }

  selectForTest(row: PushDevice) {
    this.testDeviceId = row.id;
  }

  sendTest() {
    this.statusText = '';
    this.isError = false;
    this.service.sendPushTest({
      deviceId: this.testDeviceId,
      title: this.testTitle.trim(),
      message: this.testMessage.trim(),
    }).subscribe({
      next: result => {
        this.statusText = `${result.deliveryStatus}: ${result.message}`;
        this.isError = result.deliveryStatus !== 'Sent';
      },
      error: () => {
        this.statusText = this.t('pushDevices.testError', 'Push test could not be sent.');
        this.isError = true;
      },
    });
  }

  unregister(row: PushDevice) {
    this.service.unregisterPushDevice({ deviceId: row.id }).subscribe({
      next: () => {
        this.statusText = this.t('pushDevices.unregisteredMessage', 'Device unregistered.');
        this.load();
      },
      error: () => {
        this.statusText = this.t('pushDevices.unregisterError', 'Device could not be unregistered.');
        this.isError = true;
      },
    });
  }

  deviceLabel(row: PushDevice) {
    return row.deviceName || row.browserName || `${row.platform} ${row.pushProvider}`;
  }

  lastSeenText(row: PushDevice) {
    return this.t('pushDevices.lastSeen', 'Seen {date}', { date: row.lastSeenOnUtc ? new Date(row.lastSeenOnUtc).toLocaleString() : '' });
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return t(this.translations, key, fallback, params);
  }
}
