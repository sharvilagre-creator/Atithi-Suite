import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type {
  CommunicationLookups,
  NotificationPreference,
  NotificationRule,
  UpsertNotificationPreferenceRequest,
  UpsertNotificationRuleRequest,
} from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { camelKey, channelLabel, countNoun, statusLabel, t, valueLabel } from './communication-i18n';

interface RuleTab {
  label: string;
  hint: string;
  defaultEvent: string;
  defaultRecipient: string;
}

@Component({
  selector: 'app-notification-rules-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel rules-page">
      <nav class="communication-subtabs rule-tabs" [attr.aria-label]="t('communication.rules.aria', 'Notification rules')">
        <button *ngFor="let item of ruleTabs" type="button" [class.active]="activeRuleTab.label === item.label" (click)="setRuleTab(item)">
          <strong>{{ ruleTabLabel(item) }}</strong>
          <span>{{ ruleTabHint(item) }}</span>
        </button>
      </nav>

      <form class="rule-builder-panel" (ngSubmit)="save()">
        <header class="rule-heading">
          <section>
            <h4>{{ ruleTabLabel(activeRuleTab) }}</h4>
            <p>{{ ruleTabHint(activeRuleTab) }}</p>
          </section>
          <section class="rule-stats">
            <span>{{ totalCount }} {{ ruleNoun(totalCount) }}</span>
            <span>{{ t('communication.provider.enabledCount', '{count} enabled', { count: enabledCount }) }}</span>
          </section>
        </header>

        <section class="rule-form-grid">
          <label>
            <span>{{ t('master.hotel', 'Hotel') }} <b>*</b></span>
            <select class="amenity-select" required [(ngModel)]="draft.hotelId" name="hotelId" (change)="onHotelChanged()">
              <option value="">{{ t('master.selectHotel', 'Select Hotel') }}</option>
              <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.eventCode', 'Event Code') }} <b>*</b></span>
            <input class="amenity-input" required [(ngModel)]="draft.eventCode" name="eventCode" placeholder="BOOKING_CONFIRMED" />
          </label>
          <label>
            <span>{{ t('communication.common.channel', 'Channel') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.channel" name="channel">
              <option *ngFor="let item of channels" [value]="item">{{ channelLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.recipient', 'Recipient') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.recipientType" name="recipientType">
              <option *ngFor="let item of recipientTypes" [value]="item">{{ recipientTypeLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.rules.timing', 'Timing') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.sendImmediately" name="sendImmediately">
              <option [ngValue]="true">{{ t('communication.rules.immediate', 'Immediate') }}</option>
              <option [ngValue]="false">{{ t('communication.rules.delayed', 'Delayed') }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.rules.delayMinutes', 'Delay Minutes') }}</span>
            <input class="amenity-input" type="number" min="0" [(ngModel)]="draft.delayMinutes" name="delayMinutes" [disabled]="draft.sendImmediately" />
          </label>
          <label>
            <span>{{ t('communication.rules.templateId', 'Template Id') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.templateId" name="templateId" />
          </label>
          <label>
            <span>{{ t('common.status', 'Status') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.status" name="status">
              <option value="Active">{{ statusLabel('Active') }}</option>
              <option value="Inactive">{{ statusLabel('Inactive') }}</option>
            </select>
          </label>
          <label class="rule-toggle">
            <span>{{ t('communication.common.enabled', 'Enabled') }}</span>
            <input type="checkbox" [(ngModel)]="draft.isEnabled" name="isEnabled" />
          </label>
          <footer class="form-actions">
            <button class="amenity-primary-button" type="submit">{{ t('communication.rules.saveRule', 'Save Rule') }}</button>
            <button class="amenity-cancel-button" type="button" (click)="resetDraft()">{{ t('communication.rules.newRule', 'New Rule') }}</button>
            <span *ngIf="message" class="save-result" [class.error]="isErrorMessage">{{ message }}</span>
          </footer>
        </section>
      </form>

      <section class="preference-panel">
        <header class="rule-heading">
          <section>
            <h4>{{ t('communication.preferences.title', 'Notification Preferences') }}</h4>
            <p>{{ t('communication.preferences.subtitle', 'Per-event channel switches. Critical alerts can still override mutes.') }}</p>
          </section>
          <section class="rule-stats">
            <span>{{ preferences.length }} {{ t('communication.preferences.saved', 'saved') }}</span>
          </section>
        </header>

        <form class="preference-form-grid" (ngSubmit)="savePreference()">
          <label>
            <span>{{ t('master.hotel', 'Hotel') }}</span>
            <select class="amenity-select" [(ngModel)]="preferenceDraft.hotelId" name="preferenceHotelId">
              <option [ngValue]="null">{{ t('communication.common.global', 'Global') }}</option>
              <option *ngFor="let hotel of lookups.hotels" [ngValue]="hotel.id">{{ hotel.name }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.eventCode', 'Event Code') }} <b>*</b></span>
            <input class="amenity-input" required [(ngModel)]="preferenceDraft.eventCode" name="preferenceEventCode" />
          </label>
          <label>
            <span>{{ t('communication.common.languageCode', 'Language Code') }}</span>
            <select class="amenity-select" [(ngModel)]="preferenceDraft.preferredLanguageCode" name="preferenceLanguage">
              <option value="en-IN">en-IN</option>
              <option value="mr-IN">mr-IN</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.preferences.mutedUntil', 'Muted Until') }}</span>
            <input class="amenity-input" type="datetime-local" [(ngModel)]="preferenceMutedUntil" name="preferenceMutedUntil" />
          </label>
          <section class="preference-switches">
            <label><input type="checkbox" [(ngModel)]="preferenceDraft.allowInApp" name="allowInApp" /> {{ channelLabel('InApp') }}</label>
            <label><input type="checkbox" [(ngModel)]="preferenceDraft.allowPush" name="allowPush" /> {{ channelLabel('Push') }}</label>
            <label><input type="checkbox" [(ngModel)]="preferenceDraft.allowEmail" name="allowEmail" /> {{ channelLabel('Email') }}</label>
            <label><input type="checkbox" [(ngModel)]="preferenceDraft.allowSms" name="allowSms" /> {{ channelLabel('SMS') }}</label>
            <label><input type="checkbox" [(ngModel)]="preferenceDraft.allowWhatsApp" name="allowWhatsApp" /> {{ channelLabel('WhatsApp') }}</label>
            <label><input type="checkbox" [(ngModel)]="preferenceDraft.isMuted" name="isMuted" /> {{ t('communication.preferences.muted', 'Muted') }}</label>
          </section>
          <footer class="form-actions preference-actions">
            <button class="amenity-primary-button" type="submit">{{ t('communication.preferences.save', 'Save Preference') }}</button>
            <button class="amenity-cancel-button" type="button" (click)="resetPreferenceDraft()">{{ t('communication.preferences.new', 'New Preference') }}</button>
            <button class="amenity-cancel-button" type="button" (click)="loadPreferences()">{{ t('common.refresh', 'Refresh') }}</button>
            <span *ngIf="preferenceMessage" class="save-result" [class.error]="preferenceIsError">{{ preferenceMessage }}</span>
          </footer>
        </form>

        @if (preferencesLoading) {
          <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
        } @else if (preferencesError) {
          <app-amenity-empty-state [title]="t('communication.preferences.unableToLoad', 'Unable to load preferences')" [message]="preferencesError" />
        } @else if (preferences.length > 0) {
          <section class="amenity-table-wrap preference-table-wrap">
            <section class="amenity-table-scroll">
              <table class="amenity-grid room-setup-grid preference-grid">
                <thead>
                  <tr>
                    <th>{{ t('communication.common.event', 'Event') }}</th>
                    <th>{{ t('communication.common.channel', 'Channel') }}</th>
                    <th>{{ t('communication.preferences.muted', 'Muted') }}</th>
                    <th>{{ t('communication.common.language', 'Language') }}</th>
                    <th>{{ t('common.actions', 'Actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let row of preferences">
                    <td><code>{{ row.eventCode }}</code></td>
                    <td>{{ preferenceChannels(row) }}</td>
                    <td>{{ row.isMuted ? t('common.yes', 'Yes') : t('common.no', 'No') }}</td>
                    <td>{{ row.preferredLanguageCode }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="editPreference(row)">{{ t('common.edit', 'Edit') }}</button>
                    </td>
                  </tr>
                </tbody>
              </table>
            </section>
          </section>
        }
      </section>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('communication.rules.unableToLoad', 'Unable to load notification rules')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('communication.rules.noRows', 'No notification rules found')" [message]="t('communication.rules.empty', 'Create rules to control which events notify which recipients.')" />
      } @else {
        <section class="rule-list-header">
          <h4>{{ t('communication.rules.notificationRules', 'Notification Rules') }}</h4>
          <span>{{ ruleTabLabel(activeRuleTab) }}</span>
        </section>
        <section class="amenity-table-wrap rules-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid rules-grid">
              <colgroup>
                <col class="event-col" />
                <col class="channel-col" />
                <col class="recipient-col" />
                <col class="timing-col" />
                <col class="template-col" />
                <col class="status-col" />
                <col class="action-col" />
              </colgroup>
              <thead>
                <tr>
                  <th>{{ t('communication.common.event', 'Event') }}</th>
                  <th>{{ t('communication.common.channel', 'Channel') }}</th>
                  <th>{{ t('communication.common.recipient', 'Recipient') }}</th>
                  <th>{{ t('communication.rules.timing', 'Timing') }}</th>
                  <th>{{ t('communication.common.template', 'Template') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td [attr.data-label]="t('communication.common.event', 'Event')" class="event-cell">
                    <code>{{ row.eventCode }}</code>
                    <span>{{ row.hotelId }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.common.channel', 'Channel')"><span class="channel-badge">{{ channelLabel(row.channel) }}</span></td>
                  <td [attr.data-label]="t('communication.common.recipient', 'Recipient')">{{ recipientTypeLabel(row.recipientType) }}</td>
                  <td [attr.data-label]="t('communication.rules.timing', 'Timing')">
                    <span class="timing-badge" [class.delayed]="!row.sendImmediately">{{ timingLabel(row) }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.common.template', 'Template')"><code>{{ row.templateId || '-' }}</code></td>
                  <td [attr.data-label]="t('common.status', 'Status')">
                    <span class="status-badge" [class.inactive]="!row.isEnabled || row.status !== 'Active'">
                      {{ row.isEnabled ? statusLabel(row.status) : t('communication.status.disabled', 'Disabled') }}
                    </span>
                  </td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="totalCount"
            [pageIndex]="page - 1"
            [pageSize]="pageSize"
            [pageSizeOptions]="[20, 50, 100]"
            [exportTitle]="t('communication.rules.notificationRules', 'Notification Rules')"
            [exportFileName]="'notification-rules'"
            (page)="changePage($event)"
          />
        </section>
      }
    </section>
  `,
  styles: [
    `
      .rules-page,
      .rules-grid td {
        min-width: 0;
        overflow-wrap: anywhere;
      }

      .rules-page {
        gap: 14px;
      }

      .rule-tabs {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin: 0;
      }

      .rule-tabs button {
        display: inline-grid;
        gap: 1px;
        min-width: 172px;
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

      .rule-tabs button.active {
        border-color: #0b6770;
        border-left: 4px solid #b98422;
        background: #f5fbfc;
        color: #062c55;
      }

      .rule-tabs strong {
        font-size: 13px;
        line-height: 1.1;
      }

      .rule-tabs span {
        color: #64748b;
        font-size: 11px;
        font-weight: 800;
      }

      .rule-builder-panel,
      .preference-panel {
        display: grid;
        gap: 12px;
        padding: 13px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .preference-panel {
        border-left-color: #b98422;
      }

      .rule-heading,
      .rule-list-header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .rule-heading h4,
      .rule-list-header h4 {
        margin: 0;
        color: #14263b;
        font-size: 15px;
      }

      .rule-heading p {
        margin: 3px 0 0;
        color: #62748a;
        font-size: 12px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .rule-stats {
        display: flex;
        flex-wrap: wrap;
        gap: 7px;
        justify-content: flex-end;
      }

      .rule-stats span,
      .rule-list-header span {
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

      .rule-form-grid,
      .preference-form-grid {
        display: grid;
        grid-template-columns: repeat(4, minmax(150px, 1fr));
        gap: 10px;
        align-items: end;
        min-width: 0;
      }

      .rule-form-grid label,
      .preference-form-grid label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .rule-form-grid label > span,
      .preference-form-grid label > span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .rule-form-grid input,
      .rule-form-grid select,
      .preference-form-grid input,
      .preference-form-grid select {
        width: 100%;
        min-width: 0;
      }

      .rule-toggle {
        align-content: center;
      }

      .rule-toggle input {
        width: 24px;
        height: 24px;
        accent-color: #0b6770;
      }

      .preference-switches {
        grid-column: 1 / -1;
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
        min-width: 0;
      }

      .preference-switches label {
        display: inline-flex;
        min-height: 32px;
        align-items: center;
        gap: 7px;
        border: 1px solid #d8e2ed;
        background: #fff;
        color: #314963;
        font-size: 12px;
        font-weight: 900;
        padding: 5px 9px;
      }

      .preference-actions {
        grid-column: 1 / -1;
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
        min-width: 110px;
      }

      .save-result {
        color: #166534;
        font-size: 13px;
        font-weight: 800;
      }

      .save-result.error {
        color: #b42318;
      }

      .rules-table-wrap {
        border-color: #062c55;
      }

      .preference-table-wrap {
        border-color: #b98422;
      }

      .rules-table-wrap .amenity-table-scroll {
        max-height: clamp(280px, calc(100vh - 520px), 520px);
        overflow-x: auto;
      }

      .rules-grid {
        min-width: 900px;
      }

      .rules-grid .event-col {
        width: 24%;
      }

      .rules-grid .channel-col,
      .rules-grid .recipient-col,
      .rules-grid .timing-col,
      .rules-grid .status-col,
      .rules-grid .action-col {
        width: 11%;
      }

      .rules-grid .template-col {
        width: 21%;
      }

      .event-cell code,
      .rules-grid td code {
        color: #12324f;
        font-family: Consolas, 'Courier New', monospace;
        font-size: 12px;
        font-weight: 800;
        white-space: normal;
      }

      .event-cell span {
        display: block;
        margin-top: 3px;
        color: #6b7d91;
        font-size: 11px;
        font-weight: 800;
      }

      .channel-badge,
      .timing-badge,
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

      .timing-badge {
        border-color: #9fd4c3;
        background: #f2fbf7;
        color: #166534;
      }

      .timing-badge.delayed {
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
        .rule-form-grid,
        .preference-form-grid {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .rule-stats {
          justify-content: flex-start;
        }
      }

      @media (max-width: 700px) {
        .rule-heading,
        .rule-list-header {
          display: grid;
        }

        .rule-form-grid,
        .preference-form-grid {
          grid-template-columns: 1fr;
        }

        .rule-tabs button {
          min-width: calc(50% - 4px);
        }
      }
    `,
  ],
})
export class NotificationRulesPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

  readonly ruleTabs: RuleTab[] = [
    { label: 'Event Rules', hint: 'Event trigger setup', defaultEvent: 'BOOKING_CONFIRMED', defaultRecipient: 'Guest' },
    { label: 'Channel Rules', hint: 'Channel behavior per event', defaultEvent: 'PAYMENT_RECEIVED', defaultRecipient: 'Guest' },
    { label: 'Recipient Rules', hint: 'Guest, staff, and manager routing', defaultEvent: 'CHECKIN_REMINDER', defaultRecipient: 'Staff' },
    { label: 'Housekeeping Alert Rules', hint: 'Cleaning and room-ready alerts', defaultEvent: 'HOUSEKEEPING_TASK_OVERDUE', defaultRecipient: 'Staff' },
    { label: 'Maintenance Alert Rules', hint: 'Repair and out-of-order alerts', defaultEvent: 'MAINTENANCE_REQUEST_OVERDUE', defaultRecipient: 'Staff' },
  ];
  readonly channels = ['Email', 'SMS', 'WhatsApp', 'Push', 'InApp'];
  readonly recipientTypes = ['Guest', 'Customer', 'Staff', 'Manager', 'Department', 'User'];

  activeRuleTab = this.ruleTabs[0];
  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  rows: NotificationRule[] = [];
  totalCount = 0;
  draft: UpsertNotificationRuleRequest = this.emptyDraft();
  loading = false;
  error = '';
  message = '';
  page = 1;
  pageSize = 20;
  preferences: NotificationPreference[] = [];
  preferencesLoading = false;
  preferencesError = '';
  preferenceMessage = '';
  preferenceMutedUntil = '';
  preferenceDraft: UpsertNotificationPreferenceRequest = this.emptyPreferenceDraft();

  get enabledCount() {
    return this.rows.filter(row => row.isEnabled && row.status === 'Active').length;
  }

  get isErrorMessage() {
    return this.message.toLowerCase().includes('could not') || this.message.toLowerCase().includes('failed');
  }

  get preferenceIsError() {
    return this.preferenceMessage.toLowerCase().includes('could not') || this.preferenceMessage.toLowerCase().includes('failed');
  }

  ngOnInit() {
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.draft.hotelId = lookups.hotels[0]?.id ?? '';
        this.preferenceDraft.hotelId = this.draft.hotelId || null;
        this.load();
        this.loadPreferences();
      },
    });
  }

  setRuleTab(tab: RuleTab) {
    this.activeRuleTab = tab;
    this.page = 1;
    this.resetDraft();
    if (!this.preferenceDraft.id) {
      this.preferenceDraft.eventCode = tab.defaultEvent;
    }
  }

  onHotelChanged() {
    this.preferenceDraft.hotelId = this.draft.hotelId || null;
    this.load();
    this.loadPreferences();
  }

  load() {
    this.loading = true;
    this.error = '';
    this.service
      .listNotificationRules({
        page: this.page,
        pageSize: this.pageSize,
        hotelId: this.draft.hotelId || undefined,
      })
      .subscribe({
        next: result => {
          this.rows = result.items;
          this.totalCount = result.totalCount;
          this.page = result.page;
          this.pageSize = result.pageSize;
          this.loading = false;
        },
        error: () => {
          this.error = this.t('communication.rules.loadError', 'Notification rules could not be loaded.');
          this.loading = false;
        },
      });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  edit(row: NotificationRule) {
    this.draft = { ...row };
    this.message = '';
  }

  resetDraft() {
    const hotelId = this.draft.hotelId || this.lookups.hotels[0]?.id || '';
    this.draft = this.emptyDraft(hotelId);
    this.message = '';
  }

  save() {
    this.message = '';
    const request: UpsertNotificationRuleRequest = {
      ...this.draft,
      templateId: this.trimToNull(this.draft.templateId),
      delayMinutes: this.draft.sendImmediately ? 0 : Number(this.draft.delayMinutes) || 0,
      status: this.draft.status || 'Active',
    };
    this.service.saveNotificationRule(request).subscribe({
      next: () => {
        this.message = this.t('communication.rules.saved', 'Rule saved.');
        this.draft = this.emptyDraft(this.draft.hotelId);
        this.load();
      },
      error: () => (this.message = this.t('communication.rules.saveError', 'Rule could not be saved.')),
    });
  }

  loadPreferences() {
    this.preferencesLoading = true;
    this.preferencesError = '';
    this.service.listNotificationPreferences().subscribe({
      next: result => {
        this.preferences = result.items;
        this.preferencesLoading = false;
      },
      error: () => {
        this.preferencesError = this.t('communication.preferences.loadError', 'Notification preferences could not be loaded.');
        this.preferencesLoading = false;
      },
    });
  }

  editPreference(row: NotificationPreference) {
    this.preferenceDraft = { ...row };
    this.preferenceMutedUntil = toLocalDateTime(row.mutedUntilUtc);
    this.preferenceMessage = '';
  }

  resetPreferenceDraft() {
    this.preferenceDraft = this.emptyPreferenceDraft(this.draft.hotelId || null);
    this.preferenceMutedUntil = '';
    this.preferenceMessage = '';
  }

  savePreference() {
    this.preferenceMessage = '';
    const request: UpsertNotificationPreferenceRequest = {
      ...this.preferenceDraft,
      eventCode: this.preferenceDraft.eventCode.trim().toUpperCase(),
      mutedUntilUtc: this.preferenceMutedUntil ? new Date(this.preferenceMutedUntil).toISOString() : null,
      preferredLanguageCode: this.preferenceDraft.preferredLanguageCode || 'en-IN',
    };

    this.service.saveNotificationPreference(request).subscribe({
      next: saved => {
        this.preferenceMessage = this.t('communication.preferences.savedMessage', 'Preference saved.');
        this.preferenceDraft = { ...saved };
        this.preferenceMutedUntil = toLocalDateTime(saved.mutedUntilUtc);
        this.loadPreferences();
      },
      error: () => this.preferenceMessage = this.t('communication.preferences.saveError', 'Preference could not be saved.'),
    });
  }

  preferenceChannels(row: NotificationPreference) {
    const channels = [
      row.allowInApp ? this.channelLabel('InApp') : null,
      row.allowPush ? this.channelLabel('Push') : null,
      row.allowEmail ? this.channelLabel('Email') : null,
      row.allowSms ? this.channelLabel('SMS') : null,
      row.allowWhatsApp ? this.channelLabel('WhatsApp') : null,
    ].filter(Boolean);

    return channels.length > 0 ? channels.join(', ') : this.t('communication.preferences.none', 'None');
  }

  timingLabel(row: NotificationRule) {
    return row.sendImmediately ? this.t('communication.rules.immediate', 'Immediate') : this.t('communication.common.minutesShort', '{count} min', { count: row.delayMinutes || 0 });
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

  recipientTypeLabel(value: string | null | undefined) {
    return valueLabel(this.translations, 'communication.recipientType', value);
  }

  ruleNoun(count: number) {
    return countNoun(this.translations, count, 'communication.common.rule', 'rule', 'communication.common.rules', 'rules');
  }

  ruleTabLabel(tab: RuleTab) {
    return this.t(`communication.rules.${camelKey(tab.label)}`, tab.label);
  }

  ruleTabHint(tab: RuleTab) {
    return this.t(`communication.rules.${camelKey(tab.label)}.hint`, tab.hint);
  }

  private emptyDraft(hotelId = ''): UpsertNotificationRuleRequest {
    return {
      hotelId,
      eventCode: this.activeRuleTab.defaultEvent,
      channel: 'Email',
      recipientType: this.activeRuleTab.defaultRecipient,
      templateId: null,
      isEnabled: true,
      sendImmediately: true,
      delayMinutes: 0,
      status: 'Active',
    };
  }

  private emptyPreferenceDraft(hotelId: string | null = null): UpsertNotificationPreferenceRequest {
    return {
      hotelId,
      eventCode: this.activeRuleTab.defaultEvent,
      allowInApp: true,
      allowPush: true,
      allowEmail: true,
      allowSms: false,
      allowWhatsApp: false,
      isMuted: false,
      mutedUntilUtc: null,
      preferredLanguageCode: 'en-IN',
    };
  }

  private trimToNull(value: string | null | undefined) {
    const trimmed = value?.trim();
    return trimmed ? trimmed : null;
  }
}

function toLocalDateTime(value: string | null | undefined) {
  if (!value) {
    return '';
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  const offsetDate = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
  return offsetDate.toISOString().slice(0, 16);
}
