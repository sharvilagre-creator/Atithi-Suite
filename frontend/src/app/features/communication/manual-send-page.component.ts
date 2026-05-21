import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CommunicationLookups, ManualNotificationRequest, NotificationTemplate } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { channelLabel, countNoun, t, valueLabel } from './communication-i18n';

@Component({
  selector: 'app-manual-send-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="amenity-panel manual-send-page">
      <nav class="communication-subtabs manual-channel-tabs" [attr.aria-label]="t('communication.manualSend.channelTabs', 'Manual send channel')">
        <button *ngFor="let item of channelTabs" type="button" [class.active]="draft.channel === item.value" (click)="setChannel(item.value)">
          <strong>{{ channelTabLabel(item) }}</strong>
          <span>{{ channelTabHint(item) }}</span>
        </button>
      </nav>

      <form class="manual-composer" (ngSubmit)="send()">
        <header class="composer-heading">
          <section>
            <h4>{{ activeChannelLabel }}</h4>
            <p>{{ t('communication.manualSend.activeTemplatesAvailable', '{count} active {channel} {noun} available', { count: templates.length, channel: channelLabel(draft.channel), noun: templateNoun(templates.length) }) }}</p>
          </section>
          <span class="channel-chip">{{ channelLabel(draft.channel) }}</span>
        </header>

        <section class="composer-grid">
          <label>
            <span>{{ t('master.hotel', 'Hotel') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.hotelId" name="hotelId">
              <option [ngValue]="null">{{ t('communication.common.global', 'Global') }}</option>
              <option *ngFor="let hotel of lookups.hotels" [ngValue]="hotel.id">{{ hotel.name }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.template', 'Template') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.templateId" name="templateId" (ngModelChange)="applyTemplate()">
              <option [ngValue]="null">{{ t('communication.manualSend.noTemplate', 'No Template') }}</option>
              <option *ngFor="let template of templates" [ngValue]="template.id">{{ template.templateCode }} - {{ template.templateName }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.recipientType', 'Recipient Type') }}</span>
            <select class="amenity-select" [(ngModel)]="draft.recipientType" name="recipientType">
              <option *ngFor="let item of recipientTypes" [value]="item">{{ recipientTypeLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ recipientAddressLabel }} <b>*</b></span>
            <input class="amenity-input" required [(ngModel)]="draft.recipientAddress" name="recipientAddress" />
          </label>
          <label>
            <span>{{ t('communication.common.recipientName', 'Recipient Name') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.recipientName" name="recipientName" />
          </label>
          <label>
            <span>{{ t('communication.inApp.recipientUserId', 'Recipient User Id') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.recipientUserId" name="recipientUserId" />
          </label>
          <label>
            <span>{{ t('communication.common.relatedEntityType', 'Related Entity Type') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.relatedEntityType" name="relatedEntityType" placeholder="Booking" />
          </label>
          <label>
            <span>{{ t('communication.common.relatedEntityId', 'Related Entity Id') }}</span>
            <input class="amenity-input" [(ngModel)]="draft.relatedEntityId" name="relatedEntityId" />
          </label>
        </section>

        <section class="message-layout">
          <section class="message-editor">
            <label>
              <span>{{ t('communication.common.subject', 'Subject') }}</span>
              <input class="amenity-input" [(ngModel)]="draft.subject" name="subject" [disabled]="draft.channel === 'SMS'" />
            </label>
            <label>
              <span>{{ t('communication.common.message', 'Message') }} <b>*</b></span>
              <textarea class="amenity-input message-box" required [(ngModel)]="draft.message" name="message"></textarea>
            </label>
            <label>
              <span>{{ t('communication.common.variables', 'Variables') }}</span>
              <textarea class="amenity-input variable-box" [(ngModel)]="variableText" name="variables" placeholder="GuestName=Raj&#10;BookingNumber=BK-2026-000101"></textarea>
            </label>
          </section>

          <aside class="send-summary" [attr.aria-label]="t('communication.manualSend.summaryAria', 'Manual send summary')">
            <h4>{{ t('communication.manualSend.sendSummary', 'Send Summary') }}</h4>
            <dl>
              <div><dt>{{ t('communication.common.channel', 'Channel') }}</dt><dd>{{ channelLabel(draft.channel) }}</dd></div>
              <div><dt>{{ t('communication.common.recipient', 'Recipient') }}</dt><dd>{{ draft.recipientAddress || t('communication.manualSend.notSet', 'Not set') }}</dd></div>
              <div><dt>{{ t('communication.common.template', 'Template') }}</dt><dd>{{ selectedTemplateLabel }}</dd></div>
              <div><dt>{{ t('communication.manualSend.messageLength', 'Message Length') }}</dt><dd>{{ draft.message?.length || 0 }}</dd></div>
            </dl>
            <section class="summary-chips">
              <span>{{ recipientTypeLabel(draft.recipientType) }}</span>
              <span>{{ draft.hotelId ? t('communication.manualSend.hotelSpecific', 'Hotel specific') : t('communication.common.global', 'Global') }}</span>
            </section>
          </aside>
        </section>

        <footer class="form-actions">
          <button class="amenity-primary-button" type="submit">{{ t('communication.manualSend.send', 'Send') }}</button>
          <span *ngIf="message" class="send-result" [class.error]="isErrorMessage">{{ message }}</span>
        </footer>
      </form>
    </section>
  `,
  styles: [
    `
      .manual-send-page {
        gap: 14px;
        min-width: 0;
      }

      .manual-channel-tabs {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin: 0;
      }

      .manual-channel-tabs button {
        display: inline-grid;
        gap: 1px;
        min-width: 158px;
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

      .manual-channel-tabs button.active {
        border-color: #0b6770;
        border-left: 4px solid #b98422;
        background: #f5fbfc;
        color: #062c55;
      }

      .manual-channel-tabs strong {
        font-size: 13px;
        line-height: 1.1;
      }

      .manual-channel-tabs span {
        color: #64748b;
        font-size: 11px;
        font-weight: 800;
      }

      .manual-composer {
        display: grid;
        gap: 14px;
        padding: 13px;
        border: 1px solid #c8d6e5;
        border-left: 4px solid #0b6770;
        background: #fbfdff;
      }

      .composer-heading {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        min-width: 0;
      }

      .composer-heading h4,
      .send-summary h4 {
        margin: 0;
        color: #14263b;
        font-size: 15px;
      }

      .composer-heading p {
        margin: 3px 0 0;
        color: #62748a;
        font-size: 12px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .channel-chip,
      .summary-chips span {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        min-height: 24px;
        padding: 3px 9px;
        border: 1px solid #bcd4dd;
        background: #f2fbfc;
        color: #0b6770;
        font-size: 12px;
        font-weight: 900;
        white-space: nowrap;
      }

      .composer-grid {
        display: grid;
        grid-template-columns: repeat(4, minmax(150px, 1fr));
        gap: 10px;
        align-items: end;
        min-width: 0;
      }

      .composer-grid label,
      .message-editor label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .composer-grid label > span,
      .message-editor label > span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .composer-grid input,
      .composer-grid select,
      .message-editor input,
      .message-editor textarea {
        width: 100%;
        min-width: 0;
      }

      .message-layout {
        display: grid;
        grid-template-columns: minmax(0, 1fr) minmax(240px, 300px);
        gap: 14px;
        align-items: start;
      }

      .message-editor {
        display: grid;
        gap: 10px;
        min-width: 0;
      }

      .message-box {
        min-height: 150px;
        resize: vertical;
      }

      .variable-box {
        min-height: 88px;
        resize: vertical;
      }

      .send-summary {
        display: grid;
        gap: 12px;
        padding: 12px;
        border: 1px solid #dbe3ef;
        border-radius: 8px;
        background: #fff;
        box-shadow: 0 1px 2px rgba(18, 38, 63, 0.05);
      }

      .send-summary dl {
        display: grid;
        gap: 8px;
        margin: 0;
      }

      .send-summary div {
        display: grid;
        gap: 2px;
      }

      .send-summary dt {
        color: #64748b;
        font-size: 11px;
        font-weight: 800;
      }

      .send-summary dd {
        margin: 0;
        color: #14263b;
        font-size: 13px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .summary-chips {
        display: flex;
        flex-wrap: wrap;
        gap: 7px;
      }

      .summary-chips span {
        border-color: #d9e2ec;
        background: #f8fafc;
        color: #14263b;
      }

      .form-actions {
        display: flex;
        align-items: center;
        gap: 10px;
        flex-wrap: wrap;
      }

      .form-actions button {
        min-height: 38px;
        min-width: 110px;
      }

      .send-result {
        color: #166534;
        font-size: 13px;
        font-weight: 800;
      }

      .send-result.error {
        color: #b42318;
      }

      @media (max-width: 1180px) {
        .composer-grid {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .message-layout {
          grid-template-columns: 1fr;
        }
      }

      @media (max-width: 700px) {
        .composer-heading {
          display: grid;
        }

        .composer-grid {
          grid-template-columns: 1fr;
        }

        .manual-channel-tabs button {
          min-width: calc(50% - 4px);
        }
      }
    `,
  ],
})
export class ManualSendPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

  readonly channelTabs = [
    { value: 'Email', label: 'Send Email', hint: 'Subject and message' },
    { value: 'SMS', label: 'Send SMS', hint: 'Short text' },
    { value: 'WhatsApp', label: 'Send WhatsApp', hint: 'Template or text' },
    { value: 'InApp', label: 'Send In-app Notification', hint: 'Portal inbox' },
  ];
  readonly recipientTypes = ['Guest', 'Customer', 'Staff', 'Manager', 'Department', 'User'];

  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  templates: NotificationTemplate[] = [];
  message = '';
  messageIsError = false;
  variableText = '';
  draft: ManualNotificationRequest = {
    hotelId: null,
    channel: 'Email',
    recipientType: 'Guest',
    recipientAddress: '',
    recipientName: '',
    recipientUserId: null,
    templateId: null,
    subject: '',
    message: '',
    relatedEntityType: '',
    relatedEntityId: '',
    variables: {},
  };

  get activeChannelLabel() {
    const tab = this.channelTabs.find(item => item.value === this.draft.channel);
    return tab ? this.channelTabLabel(tab) : this.t('nav.manual-send', 'Manual Send');
  }

  get recipientAddressLabel() {
    if (this.draft.channel === 'Email') return this.t('communication.common.recipientEmail', 'Recipient Email');
    if (this.draft.channel === 'InApp') return this.t('communication.manualSend.recipientAddressOrUserId', 'Recipient Address or User Id');
    return this.t('communication.common.recipientMobile', 'Recipient Mobile');
  }

  get selectedTemplateLabel() {
    const template = this.templates.find(item => item.id === this.draft.templateId);
    return template ? template.templateCode : this.t('communication.manualSend.noTemplate', 'No Template');
  }

  get isErrorMessage() {
    return this.messageIsError;
  }

  ngOnInit() {
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.loadTemplates();
      },
    });
  }

  setChannel(value: string) {
    this.draft.channel = value;
    this.draft.templateId = null;
    this.message = '';
    this.messageIsError = false;
    if (value === 'SMS') {
      this.draft.subject = '';
    }
    this.loadTemplates();
  }

  loadTemplates() {
    this.service.listNotificationTemplates({ page: 1, size: 100, channel: this.draft.channel, status: 'Active' }).subscribe({
      next: result => (this.templates = result.items),
    });
  }

  applyTemplate() {
    const template = this.templates.find(item => item.id === this.draft.templateId);
    if (!template) return;
    this.draft.subject = template.subject ?? this.draft.subject ?? '';
    this.draft.message = template.body ?? this.draft.message ?? '';
  }

  send() {
    this.message = '';
    this.messageIsError = false;
    const request: ManualNotificationRequest = {
      ...this.draft,
      hotelId: this.draft.hotelId || null,
      recipientUserId: this.draft.recipientUserId || null,
      recipientName: this.trimToNull(this.draft.recipientName),
      templateId: this.draft.templateId || null,
      subject: this.trimToNull(this.draft.subject),
      message: this.trimToNull(this.draft.message),
      relatedEntityType: this.trimToNull(this.draft.relatedEntityType),
      relatedEntityId: this.trimToNull(this.draft.relatedEntityId),
      variables: this.parseVariables(),
    };
    this.service.sendManualNotification(request).subscribe({
      next: result => {
        this.message = result.message;
        this.messageIsError = false;
        this.resetAfterSend();
      },
      error: () => {
        this.message = this.t('communication.manualSend.queueError', 'Manual notification could not be queued.');
        this.messageIsError = true;
      },
    });
  }

  private resetAfterSend() {
    this.draft.recipientAddress = '';
    this.draft.recipientName = '';
    this.draft.recipientUserId = null;
    this.draft.subject = '';
    this.draft.message = '';
    this.draft.templateId = null;
    this.draft.relatedEntityType = '';
    this.draft.relatedEntityId = '';
    this.variableText = '';
  }

  private parseVariables() {
    return this.variableText
      .split('\n')
      .map(line => line.trim())
      .filter(Boolean)
      .reduce<Record<string, string | null>>((variables, line) => {
        const separator = line.indexOf('=');
        if (separator <= 0) return variables;
        const key = line.slice(0, separator).trim();
        const value = line.slice(separator + 1).trim();
        if (key) variables[key] = value || null;
        return variables;
      }, {});
  }

  private trimToNull(value: string | null | undefined) {
    const trimmed = value?.trim();
    return trimmed ? trimmed : null;
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return t(this.translations, key, fallback, params);
  }

  channelLabel(value: string | null | undefined) {
    return channelLabel(this.translations, value);
  }

  recipientTypeLabel(value: string | null | undefined) {
    return valueLabel(this.translations, 'communication.recipientType', value);
  }

  templateNoun(count: number) {
    return countNoun(this.translations, count, 'communication.common.template', 'template', 'communication.common.templates', 'templates');
  }

  channelTabLabel(item: { value: string; label: string }) {
    return this.t(`communication.manualSend.${item.value}.label`, item.label);
  }

  channelTabHint(item: { value: string; hint: string }) {
    return this.t(`communication.manualSend.${item.value}.hint`, item.hint);
  }
}
