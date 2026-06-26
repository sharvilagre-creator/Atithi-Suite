import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CommunicationLookups, NotificationProviderLookup, NotificationProviderSettingsRequest } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { channelLabel, statusLabel, t, valueLabel } from './communication-i18n';

@Component({
  selector: 'app-provider-settings-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel provider-page">
      <nav class="communication-subtabs provider-tabs" [attr.aria-label]="t('communication.provider.aria', 'Provider settings')">
        <button *ngFor="let item of providerTabs" type="button" [class.active]="channel === item.value" (click)="setChannel(item.value)">
          <strong>{{ providerTabLabel(item) }}</strong>
          <span>{{ providerTabHint(item) }}</span>
        </button>
      </nav>

      <form class="provider-config-panel" (ngSubmit)="save()">
        <header class="provider-heading">
          <section>
            <h4>{{ activeProviderLabel }}</h4>
            <p>{{ activeProviderHint }}</p>
          </section>
          <section class="provider-stats">
            <span>{{ t('communication.provider.configuredCount', '{count} configured', { count: rows.length }) }}</span>
            <span>{{ t('communication.provider.enabledCount', '{count} enabled', { count: enabledCount }) }}</span>
          </section>
        </header>

        <section class="provider-form-grid">
          <label>
            <span>{{ t('master.hotel', 'Hotel') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.hotelId" name="hotelId">
              <option [ngValue]="null">{{ t('communication.common.global', 'Global') }}</option>
              <option *ngFor="let hotel of lookups.hotels" [ngValue]="hotel.id">{{ hotel.name }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.provider.providerName', 'Provider Name') }} <b>*</b></span>
            <input class="amenity-input" required [(ngModel)]="draft.providerName" name="providerName" [placeholder]="providerPlaceholder" />
          </label>
          <label>
            <span>{{ t('communication.provider.environment', 'Environment') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.environment" name="environment">
              <option value="Sandbox">{{ environmentLabel('Sandbox') }}</option>
              <option value="Production">{{ environmentLabel('Production') }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.provider.apiBaseUrl', 'API Base URL') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.apiBaseUrl" name="apiBaseUrl" />
          </label>
          <label>
            <span>{{ t('communication.provider.apiKeyReference', 'API Key Reference') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.apiKeyReference" name="apiKeyReference" />
          </label>
          <label>
            <span>{{ t('communication.provider.secretReference', 'Secret Reference') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.secretReference" name="secretReference" />
          </label>
          <label>
            <span>{{ t('communication.provider.senderName', 'Sender Name') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.senderName" name="senderName" />
          </label>
          <label>
            <span>{{ t('communication.provider.senderEmail', 'Sender Email') }}</span>
            <input class="amenity-input" type="email" [(ngModel)]="draft.senderEmail" name="senderEmail" />
          </label>
          <label>
            <span>{{ t('communication.provider.senderPhone', 'Sender Phone') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.senderPhone" name="senderPhone" />
          </label>
          <label>
            <span>{{ t('common.status', 'Status') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.status" name="status">
              <option value="Active">{{ statusLabel('Active') }}</option>
              <option value="Inactive">{{ statusLabel('Inactive') }}</option>
            </select>
          </label>
          <label class="provider-toggle">
            <span>{{ t('communication.common.enabled', 'Enabled') }}</span>
            <input type="checkbox" [(ngModel)]="draft.isEnabled" name="isEnabled" />
          </label>
          <footer class="form-actions">
            <button class="amenity-primary-button" type="submit">{{ t('communication.provider.saveProvider', 'Save Provider') }}</button>
            <button class="amenity-cancel-button" type="button" (click)="resetDraft()">{{ t('communication.provider.newProvider', 'New Provider') }}</button>
            <span *ngIf="message" class="save-result" [class.error]="isErrorMessage">{{ message }}</span>
          </footer>
        </section>
      </form>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('communication.provider.unableToLoad', 'Unable to load provider settings')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('communication.provider.noRows', 'No provider settings found')" [message]="t('communication.provider.empty', 'Save a provider for the selected channel.')" />
      } @else {
        <section class="provider-list-header">
          <h4>{{ t('communication.provider.configuredProviders', 'Configured Providers') }}</h4>
          <span>{{ channelLabel(channel) }}</span>
        </section>
        <section class="amenity-table-wrap provider-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid provider-grid">
              <colgroup>
                <col class="channel-col" />
                <col class="provider-col" />
                <col class="environment-col" />
                <col class="sender-col" />
                <col class="secret-col" />
                <col class="status-col" />
              </colgroup>
              <thead>
                <tr>
                  <th>{{ t('communication.common.channel', 'Channel') }}</th>
                  <th>{{ t('communication.provider.provider', 'Provider') }}</th>
                  <th>{{ t('communication.provider.environment', 'Environment') }}</th>
                  <th>{{ t('communication.provider.sender', 'Sender') }}</th>
                  <th>{{ t('communication.provider.secretReference', 'Secret Reference') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of pagedRows()" (click)="edit(row)">
                  <td [attr.data-label]="t('communication.common.channel', 'Channel')"><span class="channel-badge">{{ channelLabel(row.channel) }}</span></td>
                  <td [attr.data-label]="t('communication.provider.provider', 'Provider')" class="provider-name-cell">
                    <strong>{{ row.providerName }}</strong>
                    <span>{{ row.apiBaseUrl || t('communication.provider.noApiBaseUrl', 'No API base URL') }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.provider.environment', 'Environment')"><span class="environment-badge" [class.production]="row.environment === 'Production'">{{ environmentLabel(row.environment) }}</span></td>
                  <td [attr.data-label]="t('communication.provider.sender', 'Sender')" class="sender-cell">
                    <strong>{{ row.senderName || row.senderEmail || row.senderPhone || '-' }}</strong>
                    <span>{{ senderDetail(row) }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.provider.secretReference', 'Secret Reference')"><code>{{ row.secretReference || '-' }}</code></td>
                  <td [attr.data-label]="t('common.status', 'Status')">
                    <span class="status-badge" [class.inactive]="!row.isEnabled || row.status !== 'Active'">
                      {{ row.isEnabled ? statusLabel(row.status) : t('communication.status.disabled', 'Disabled') }}
                    </span>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="rows.length"
            [pageIndex]="page - 1"
            [pageSize]="pageSize"
            [pageSizeOptions]="[20, 50, 100]"
            [exportTitle]="t('communication.provider.configuredProviders', 'Configured Providers')"
            [exportFileName]="'provider-settings'"
            (page)="changePage($event)"
          />
        </section>
      }
    </section>
  `,
  styles: [
    `
      .provider-page,
      .provider-grid td {
        min-width: 0;
        overflow-wrap: anywhere;
      }

      .provider-page {
        gap: 14px;
      }

      .provider-tabs {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin: 0;
      }

      .provider-tabs button {
        display: inline-grid;
        gap: 1px;
        min-width: 160px;
        min-height: 52px;
        align-content: center;
        border: 1px solid #c8d6e5;
        border-radius: 6px;
        background: #fff;
        color: #314963;
        cursor: pointer;
        padding: 7px 11px;
        text-align: left;
      }

      .provider-tabs button.active {
        border-color: #0b6770;
        border-left: 4px solid #b98422;
        background: #f5fbfc;
        color: #062c55;
      }

      .provider-tabs strong {
        font-size: 13px;
        line-height: 1.1;
      }

      .provider-tabs span {
        color: #64748b;
        font-size: 11px;
        font-weight: 800;
      }

      .provider-config-panel {
        display: grid;
        gap: 12px;
        padding: 13px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .provider-heading,
      .provider-list-header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .provider-heading h4,
      .provider-list-header h4 {
        margin: 0;
        color: #14263b;
        font-size: 15px;
      }

      .provider-heading p {
        margin: 3px 0 0;
        color: #62748a;
        font-size: 12px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .provider-stats {
        display: flex;
        flex-wrap: wrap;
        gap: 7px;
        justify-content: flex-end;
      }

      .provider-stats span,
      .provider-list-header span {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        min-height: 24px;
        padding: 3px 9px;
        border: 1px solid #d9e2ec;
        background: #f8fafc;
        color: #14263b;
        font-size: 12px;
        font-weight: 900;
        white-space: nowrap;
      }

      .provider-form-grid {
        display: grid;
        grid-template-columns: repeat(4, minmax(150px, 1fr));
        gap: 10px;
        align-items: end;
        min-width: 0;
      }

      .provider-form-grid label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .provider-form-grid label > span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .provider-form-grid input,
      .provider-form-grid select {
        width: 100%;
        min-width: 0;
      }

      .provider-toggle {
        align-content: center;
      }

      .provider-toggle input {
        width: 24px;
        height: 24px;
        accent-color: #0b6770;
      }

      .form-actions {
        grid-column: 1 / -1;
        display: flex;
        align-items: center;
        gap: 10px;
        flex-wrap: wrap;
      }

      .form-actions button {
        min-height: 38px;
        min-width: 126px;
      }

      .save-result {
        color: #166534;
        font-size: 13px;
        font-weight: 800;
      }

      .save-result.error {
        color: #b42318;
      }

      .provider-table-wrap {
        border-color: #062c55;
      }

      .provider-table-wrap .amenity-table-scroll {
        max-height: clamp(260px, calc(100vh - 520px), 500px);
        overflow-x: auto;
      }

      .provider-grid {
        min-width: 880px;
      }

      .provider-grid .channel-col,
      .provider-grid .environment-col,
      .provider-grid .status-col {
        width: 14%;
      }

      .provider-grid .provider-col,
      .provider-grid .sender-col,
      .provider-grid .secret-col {
        width: 19%;
      }

      .provider-grid tbody tr {
        cursor: pointer;
      }

      .provider-name-cell strong,
      .sender-cell strong {
        display: block;
        color: #14263b;
        font-size: 13px;
        line-height: 1.25;
      }

      .provider-name-cell span,
      .sender-cell span {
        display: block;
        margin-top: 3px;
        color: #6b7d91;
        font-size: 11px;
        font-weight: 800;
      }

      .provider-grid code {
        color: #12324f;
        font-family: Consolas, 'Courier New', monospace;
        font-size: 12px;
        font-weight: 800;
        white-space: normal;
      }

      .channel-badge,
      .environment-badge,
      .status-badge {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        min-width: 72px;
        min-height: 24px;
        padding: 3px 8px;
        border: 1px solid #bcd4dd;
        background: #f2fbfc;
        color: #0b6770;
        font-size: 12px;
        font-weight: 900;
      }

      .environment-badge {
        border-color: #d9e2ec;
        background: #f8fafc;
        color: #14263b;
      }

      .environment-badge.production {
        border-color: #fed7aa;
        background: #fff7ed;
        color: #9a3412;
      }

      .status-badge {
        border-color: #9fd4c3;
        background: #f2fbf7;
        color: #166534;
      }

      .status-badge.inactive {
        border-color: #d9e2ec;
        background: #f8fafc;
        color: #64748b;
      }

      @media (max-width: 1180px) {
        .provider-form-grid {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .provider-stats {
          justify-content: flex-start;
        }
      }

      @media (max-width: 700px) {
        .provider-heading,
        .provider-list-header {
          display: grid;
        }

        .provider-form-grid {
          grid-template-columns: 1fr;
        }

        .provider-tabs button {
          min-width: calc(50% - 4px);
        }
      }
    `,
  ],
})
export class ProviderSettingsPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

  readonly providerTabs = [
    { value: 'Email', label: 'Email Provider', hint: 'SMTP, SendGrid, SES' },
    { value: 'SMS', label: 'SMS Provider', hint: 'Twilio, MSG91' },
    { value: 'WhatsApp', label: 'WhatsApp Provider', hint: 'Business API' },
    { value: 'Push', label: 'Push Provider', hint: 'FCM or APNs' },
  ];

  channel = 'Email';
  rows: NotificationProviderLookup[] = [];
  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  draft: NotificationProviderSettingsRequest = this.emptyDraft();
  loading = false;
  error = '';
  message = '';
  messageIsError = false;
  page = 1;
  pageSize = 20;

  get activeProviderLabel() {
    const tab = this.providerTabs.find(item => item.value === this.channel);
    return tab ? this.providerTabLabel(tab) : this.t('nav.provider-settings', 'Provider Settings');
  }

  get activeProviderHint() {
    const tab = this.providerTabs.find(item => item.value === this.channel);
    return tab ? this.providerTabHint(tab) : this.t('communication.provider.metadata', 'Provider metadata');
  }

  get providerPlaceholder() {
    if (this.channel === 'Email') return 'SMTP';
    if (this.channel === 'SMS') return 'Twilio';
    if (this.channel === 'WhatsApp') return 'Meta';
    return 'FCM';
  }

  get enabledCount() {
    return this.rows.filter(row => row.isEnabled && row.status === 'Active').length;
  }

  get isErrorMessage() {
    return this.messageIsError;
  }

  ngOnInit() {
    this.service.getLookups().subscribe({ next: lookups => (this.lookups = lookups) });
    this.load();
  }

  setChannel(value: string) {
    this.channel = value;
    this.draft = this.emptyDraft();
    this.message = '';
    this.messageIsError = false;
    this.page = 1;
    this.load();
  }

  load() {
    this.loading = true;
    this.error = '';
    this.service.getNotificationProviders(undefined, this.channel).subscribe({
      next: rows => {
        this.rows = rows;
        this.ensurePageInRange();
        this.loading = false;
      },
      error: () => {
        this.error = this.t('communication.provider.loadError', 'Provider settings could not be loaded.');
        this.loading = false;
      },
    });
  }

  edit(row: NotificationProviderLookup) {
    this.draft = { ...row, isDefault: false };
    this.message = '';
    this.messageIsError = false;
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
  }

  pagedRows() {
    const start = (this.page - 1) * this.pageSize;
    return this.rows.slice(start, start + this.pageSize);
  }

  resetDraft() {
    this.draft = this.emptyDraft();
    this.message = '';
    this.messageIsError = false;
  }

  save() {
    this.message = '';
    this.messageIsError = false;
    const request: NotificationProviderSettingsRequest = {
      ...this.draft,
      channel: this.channel,
      hotelId: this.draft.hotelId || null,
      apiBaseUrl: this.trimToNull(this.draft.apiBaseUrl),
      apiKeyReference: this.trimToNull(this.draft.apiKeyReference),
      secretReference: this.trimToNull(this.draft.secretReference),
      senderName: this.trimToNull(this.draft.senderName),
      senderEmail: this.trimToNull(this.draft.senderEmail),
      senderPhone: this.trimToNull(this.draft.senderPhone),
      status: this.draft.status || 'Active',
    };
    this.service.saveNotificationProvider(request).subscribe({
      next: () => {
        this.message = this.t('communication.provider.saved', 'Provider settings saved.');
        this.messageIsError = false;
        this.draft = this.emptyDraft();
        this.load();
      },
      error: () => {
        this.message = this.t('communication.provider.saveError', 'Provider settings could not be saved.');
        this.messageIsError = true;
      },
    });
  }

  senderDetail(row: NotificationProviderLookup) {
    const parts = [row.senderEmail, row.senderPhone].filter(Boolean);
    return parts.length > 0 ? parts.join(' / ') : this.t('communication.provider.noSenderContact', 'No sender contact');
  }

  private emptyDraft(): NotificationProviderSettingsRequest {
    return {
      hotelId: null,
      channel: this.channel,
      providerName: '',
      apiBaseUrl: '',
      apiKeyReference: '',
      secretReference: '',
      senderName: '',
      senderEmail: '',
      senderPhone: '',
      environment: 'Sandbox',
      isDefault: false,
      isEnabled: true,
      status: 'Active',
    };
  }

  private trimToNull(value: string | null | undefined) {
    const trimmed = value?.trim();
    return trimmed ? trimmed : null;
  }

  private ensurePageInRange() {
    const totalPages = Math.max(1, Math.ceil(this.rows.length / this.pageSize));
    if (this.page > totalPages) this.page = totalPages;
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return t(this.translations, key, fallback, params);
  }

  channelLabel(value: string | null | undefined) {
    return channelLabel(this.translations, value);
  }

  statusLabel(value: string | null | undefined) {
    return statusLabel(this.translations, value);
  }

  environmentLabel(value: string | null | undefined) {
    return valueLabel(this.translations, 'communication.environment', value);
  }

  providerTabLabel(item: { value: string; label: string }) {
    return this.t(`communication.provider.${item.value}.label`, item.label);
  }

  providerTabHint(item: { value: string; hint: string }) {
    return this.t(`communication.provider.${item.value}.hint`, item.hint);
  }
}
