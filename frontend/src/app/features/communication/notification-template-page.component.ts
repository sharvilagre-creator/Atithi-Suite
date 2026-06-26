import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CommunicationLookups, NotificationTemplate, UpsertNotificationTemplateRequest } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { channelLabel, countNoun, statusLabel, t, valueLabel } from './communication-i18n';

@Component({
  selector: 'app-notification-template-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel template-page">
      <header class="template-filter-panel">
        <section class="template-filter-grid">
          <label class="template-search">
            <span>{{ t('common.search', 'Search') }}</span>
            <input class="amenity-input" type="search" [(ngModel)]="search" [placeholder]="t('communication.common.codeOrName', 'Code or name')" (keyup.enter)="load()" />
          </label>
          <label>
            <span>{{ t('communication.common.templateType', 'Template Type') }}</span>
            <select class="amenity-select" [(ngModel)]="templateType">
              <option value="">{{ t('communication.common.allTemplateTypes', 'All Template Types') }}</option>
              <option *ngFor="let type of lookups.templateTypes" [value]="type">{{ templateTypeLabel(type) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('communication.common.channel', 'Channel') }}</span>
            <select class="amenity-select" [(ngModel)]="channel">
              <option value="">{{ t('communication.common.allChannels', 'All Channels') }}</option>
              <option *ngFor="let item of lookups.channels" [value]="item">{{ channelLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('common.status', 'Status') }}</span>
            <select class="amenity-select" [(ngModel)]="status">
              <option value="">{{ t('master.allStatus', 'All Status') }}</option>
              <option *ngFor="let item of lookups.statuses" [value]="item">{{ statusLabel(item) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('master.hotel', 'Hotel') }}</span>
            <select class="amenity-select" [(ngModel)]="hotelId">
              <option value="">{{ t('master.allHotels', 'All Hotels') }}</option>
              <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
            </select>
          </label>
        </section>
        <section class="template-actions">
          <button class="amenity-cancel-button" type="button" (click)="clearFilters()">{{ t('communication.common.clear', 'Clear') }}</button>
          <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
          <button class="amenity-primary-button add-button" type="button" (click)="openDialog()">{{ t('communication.templates.addTemplate', 'Add Template') }}</button>
        </section>
      </header>

      <nav class="communication-subtabs template-channel-tabs" [attr.aria-label]="t('communication.templates.channelTabs', 'Template channels')">
        <button type="button" [class.active]="channel === 'Email'" (click)="setChannel('Email')">
          <strong>{{ channelLabel('Email') }}</strong>
          <span>{{ t('communication.common.templates', 'Templates') }}</span>
        </button>
        <button type="button" [class.active]="channel === 'SMS'" (click)="setChannel('SMS')">
          <strong>{{ channelLabel('SMS') }}</strong>
          <span>{{ t('communication.common.templates', 'Templates') }}</span>
        </button>
        <button type="button" [class.active]="channel === 'WhatsApp'" (click)="setChannel('WhatsApp')">
          <strong>{{ channelLabel('WhatsApp') }}</strong>
          <span>{{ t('communication.common.templates', 'Templates') }}</span>
        </button>
        <button type="button" [class.active]="channel === 'InApp'" (click)="setChannel('InApp')">
          <strong>{{ channelLabel('InApp') }}</strong>
          <span>{{ t('communication.common.templates', 'Templates') }}</span>
        </button>
      </nav>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('communication.templates.unableToLoad', 'Unable to load notification templates')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('communication.templates.noRows', 'No notification templates found')" [message]="t('communication.templates.empty', 'Add a template or adjust the filters.')" />
      } @else {
        <section class="template-list-header">
          <h4>{{ t('communication.templates.library', 'Template Library') }}</h4>
          <span>{{ totalCount }} {{ recordNoun(totalCount) }}</span>
        </section>
        <section class="amenity-table-wrap template-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid template-grid">
              <colgroup>
                <col class="code-col" />
                <col class="name-col" />
                <col class="type-col" />
                <col class="channel-col" />
                <col class="language-col" />
                <col class="default-col" />
                <col class="status-col" />
                <col class="actions-col" />
              </colgroup>
              <thead>
                <tr>
                  <th>{{ t('communication.templates.templateCode', 'Template Code') }}</th>
                  <th>{{ t('communication.templates.templateName', 'Template Name') }}</th>
                  <th>{{ t('communication.common.templateType', 'Template Type') }}</th>
                  <th>{{ t('communication.common.channel', 'Channel') }}</th>
                  <th>{{ t('communication.common.language', 'Language') }}</th>
                  <th>{{ t('communication.common.default', 'Default') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td [attr.data-label]="t('communication.templates.templateCode', 'Template Code')"><code>{{ row.templateCode }}</code></td>
                  <td [attr.data-label]="t('communication.templates.templateName', 'Template Name')" class="template-name-cell">
                    <strong>{{ row.templateName }}</strong>
                    <span>{{ row.hotelName || t('communication.templates.globalTemplate', 'Global template') }}</span>
                  </td>
                  <td [attr.data-label]="t('communication.common.templateType', 'Template Type')">{{ templateTypeLabel(row.templateType) }}</td>
                  <td [attr.data-label]="t('communication.common.channel', 'Channel')"><span class="channel-badge">{{ channelLabel(row.channel) }}</span></td>
                  <td [attr.data-label]="t('communication.common.language', 'Language')">{{ languageLabel(row.languageCode) }}</td>
                  <td [attr.data-label]="t('communication.common.default', 'Default')"><span class="default-badge" [class.off]="!row.isDefault">{{ defaultLabel(row.isDefault) }}</span></td>
                  <td [attr.data-label]="t('common.status', 'Status')"><span class="status-badge" [class.inactive]="row.status !== 'Active'">{{ statusLabel(row.status) }}</span></td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button>
                    <button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="size" [pageSizeOptions]="[20, 50, 100]" (page)="changePage($event)" />
        </section>
      }

      @if (dialogOpen) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section class="amenity-modal guest-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
            <h3 class="amenity-modal-title">{{ dialogTitle() }}</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()">
              <section class="amenity-modal-body guest-form-grid">
                <label class="amenity-field">
                  <span>{{ t('communication.templates.templateCode', 'Template Code') }} <b>*</b></span>
                  <input class="amenity-input" required name="templateCode" [(ngModel)]="draft.templateCode" />
                  <small *ngIf="fieldError('templateCode')">{{ fieldError('templateCode') }}</small>
                </label>
                <label class="amenity-field">
                  <span>{{ t('communication.templates.templateName', 'Template Name') }} <b>*</b></span>
                  <input class="amenity-input" required name="templateName" [(ngModel)]="draft.templateName" />
                  <small *ngIf="fieldError('templateName')">{{ fieldError('templateName') }}</small>
                </label>
                <label class="amenity-field">
                  <span>{{ t('communication.common.templateType', 'Template Type') }} <b>*</b></span>
                  <select class="amenity-select" required name="templateType" [(ngModel)]="draft.templateType">
                    <option *ngFor="let type of lookups.templateTypes" [value]="type">{{ templateTypeLabel(type) }}</option>
                  </select>
                  <small *ngIf="fieldError('templateType')">{{ fieldError('templateType') }}</small>
                </label>
                <label class="amenity-field">
                  <span>{{ t('communication.common.channel', 'Channel') }} <b>*</b></span>
                  <select class="amenity-select" required name="channel" [(ngModel)]="draft.channel">
                    <option *ngFor="let item of lookups.channels" [value]="item">{{ channelLabel(item) }}</option>
                  </select>
                  <small *ngIf="fieldError('channel')">{{ fieldError('channel') }}</small>
                </label>
                <label class="amenity-field">
                  <span>{{ t('communication.common.languageCode', 'Language Code') }}</span>
                  <select class="amenity-select" name="languageCode" [(ngModel)]="draft.languageCode">
                    <option value="">{{ t('communication.common.defaultLanguage', 'Default language') }}</option>
                    <option *ngFor="let language of languageOptions" [value]="language">{{ languageLabel(language) }}</option>
                  </select>
                  <small *ngIf="fieldError('languageCode')">{{ fieldError('languageCode') }}</small>
                </label>
                <label class="amenity-field">
                  <span>{{ t('master.hotel', 'Hotel') }}</span>
                  <select class="amenity-select" name="hotelId" [(ngModel)]="draft.hotelId">
                    <option [ngValue]="null">{{ t('communication.templates.globalTemplateTitle', 'Global Template') }}</option>
                    <option *ngFor="let hotel of lookups.hotels" [ngValue]="hotel.id">{{ hotel.name }}</option>
                  </select>
                  <small *ngIf="fieldError('hotelId')">{{ fieldError('hotelId') }}</small>
                </label>
                <label class="amenity-field">
                  <span>{{ t('common.status', 'Status') }} <b>*</b></span>
                  <select class="amenity-select" required name="status" [(ngModel)]="draft.status">
                    <option *ngFor="let item of lookups.statuses" [value]="item">{{ statusLabel(item) }}</option>
                  </select>
                </label>
                <label class="amenity-field checkbox-field">
                  <span>{{ t('communication.templates.isDefaultTemplate', 'Is Default Template') }}</span>
                  <input type="checkbox" name="isDefault" [(ngModel)]="draft.isDefault" />
                </label>
                <label class="amenity-field span-2">
                  <span>{{ t('communication.common.subject', 'Subject') }}</span>
                  <input class="amenity-input" name="subject" [(ngModel)]="draft.subject" />
                </label>
                <label class="amenity-field span-2">
                  <span>{{ t('communication.common.body', 'Body') }} <b>*</b></span>
                  <textarea class="amenity-input template-body" required name="body" [(ngModel)]="draft.body"></textarea>
                  <small *ngIf="fieldError('body')">{{ fieldError('body') }}</small>
                </label>
                <section class="amenity-field span-2 variable-field">
                  <span>{{ t('communication.common.availableVariables', 'Available Variables') }}</span>
                  <textarea class="amenity-input" name="availableVariables" [(ngModel)]="variableText" [placeholder]="'{{GuestName}}, {{BookingNumber}}'"></textarea>
                  <section class="variable-chip-row" [attr.aria-label]="t('communication.common.exampleVariables', 'Example variables')">
                    <button *ngFor="let item of lookups.exampleVariables" class="amenity-row-action" type="button" (click)="addVariable(item)">{{ item }}</button>
                  </section>
                </section>
              </section>
              <p class="amenity-error" *ngIf="saveError">{{ saveError }}</p>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog(!!formRef.dirty)">{{ t('common.cancel', 'Cancel') }}</button>
                <button class="amenity-primary-button" type="submit">{{ t('common.save', 'Save') }}</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
  styles: [
    `
      .template-page {
        gap: 14px;
        min-width: 0;
      }

      .template-filter-panel {
        display: grid;
        grid-template-columns: minmax(0, 1fr) auto;
        gap: 12px;
        align-items: end;
        padding: 13px;
        border: 1px solid #c8d6e5;
        background: #fbfdff;
      }

      .template-filter-grid {
        display: grid;
        grid-template-columns: minmax(260px, 1.6fr) repeat(4, minmax(150px, 1fr));
        gap: 10px;
        align-items: end;
        min-width: 0;
      }

      .template-filter-grid label {
        display: grid;
        gap: 5px;
        min-width: 0;
      }

      .template-filter-grid span {
        color: #5f7187;
        font-size: 11px;
        font-weight: 900;
      }

      .template-filter-grid input,
      .template-filter-grid select {
        width: 100%;
        min-width: 0;
      }

      .template-actions {
        display: flex;
        gap: 8px;
        justify-content: flex-end;
        align-items: center;
        flex-wrap: wrap;
      }

      .template-actions button {
        min-height: 38px;
      }

      .add-button {
        min-width: 128px;
      }

      .template-body {
        min-height: 128px;
        resize: vertical;
      }

      .variable-field {
        align-items: stretch;
      }

      .variable-chip-row {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin-top: 8px;
      }

      .communication-subtabs {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin: 0;
      }

      .communication-subtabs button {
        display: inline-grid;
        gap: 1px;
        min-width: 136px;
        min-height: 48px;
        align-content: center;
        border: 1px solid #c8d6e5;
        border-radius: 6px;
        background: #fff;
        color: #314963;
        cursor: pointer;
        padding: 6px 11px;
        text-align: left;
      }

      .communication-subtabs button.active {
        border-color: #0b6770;
        border-left: 4px solid #b98422;
        background: #f5fbfc;
        color: #062c55;
      }

      .communication-subtabs strong {
        font-size: 13px;
        line-height: 1.1;
      }

      .communication-subtabs span {
        color: #64748b;
        font-size: 11px;
        font-weight: 800;
      }

      .template-list-header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        margin-bottom: -4px;
      }

      .template-list-header h4 {
        margin: 0;
        color: #14263b;
        font-size: 15px;
      }

      .template-list-header span {
        color: #64748b;
        font-size: 12px;
        font-weight: 800;
      }

      .template-table-wrap {
        border-color: #062c55;
      }

      .template-table-wrap .amenity-table-scroll {
        max-height: clamp(330px, calc(100vh - 425px), 600px);
        overflow-x: auto;
      }

      .template-grid {
        min-width: 900px;
      }

      .template-grid .code-col {
        width: 15%;
      }

      .template-grid .name-col {
        width: 20%;
      }

      .template-grid .type-col {
        width: 15%;
      }

      .template-grid .channel-col,
      .template-grid .language-col,
      .template-grid .default-col,
      .template-grid .status-col {
        width: 10%;
      }

      .template-grid .actions-col {
        width: 10%;
      }

      .template-grid td {
        height: 52px;
      }

      .template-grid code {
        display: inline-block;
        max-width: 100%;
        color: #12324f;
        font-family: Consolas, 'Courier New', monospace;
        font-size: 12px;
        font-weight: 800;
        overflow-wrap: anywhere;
        white-space: normal;
      }

      .template-name-cell {
        min-width: 0;
      }

      .template-name-cell strong {
        display: block;
        color: #14263b;
        font-size: 13px;
        line-height: 1.25;
      }

      .template-name-cell span {
        display: block;
        margin-top: 3px;
        color: #6b7d91;
        font-size: 11px;
        font-weight: 800;
        overflow-wrap: anywhere;
      }

      .channel-badge,
      .default-badge,
      .status-badge {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        min-width: 72px;
        min-height: 24px;
        padding: 3px 8px;
        border: 1px solid #c8d6e5;
        background: #f8fafc;
        color: #14263b;
        font-size: 12px;
        font-weight: 900;
      }

      .channel-badge {
        border-color: #bcd4dd;
        background: #f2fbfc;
        color: #0b6770;
      }

      .default-badge {
        border-color: #9fd4c3;
        background: #f2fbf7;
        color: #166534;
      }

      .default-badge.off {
        border-color: #d9e2ec;
        background: #f8fafc;
        color: #5f7187;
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

      .template-grid .amenity-actions {
        justify-content: flex-start;
      }

      @media (max-width: 1200px) {
        .template-filter-panel {
          grid-template-columns: 1fr;
        }

        .template-actions {
          justify-content: flex-start;
        }
      }

      @media (max-width: 900px) {
        .template-filter-grid {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .template-search {
          grid-column: 1 / -1;
        }
      }

      @media (max-width: 640px) {
        .template-filter-grid {
          grid-template-columns: 1fr;
        }

        .communication-subtabs button {
          min-width: calc(50% - 4px);
        }
      }
    `,
  ],
})
export class NotificationTemplatePageComponent implements OnInit {
  private readonly service = inject(CommunicationService);
  private readonly translations = inject(TranslationService);

  rows: NotificationTemplate[] = [];
  lookups: CommunicationLookups = {
    templateTypes: [],
    channels: [],
    statuses: ['Active', 'Inactive'],
    exampleVariables: [],
    hotels: [],
  };
  loading = false;
  error = '';
  saveError = '';
  fieldErrors: Record<string, string[]> = {};
  search = '';
  templateType = '';
  channel = '';
  status = '';
  hotelId = '';
  page = 1;
  size = 20;
  totalCount = 0;
  dialogOpen = false;
  editingRow: NotificationTemplate | null = null;
  draft: UpsertNotificationTemplateRequest = this.emptyDraft();
  variableText = '';
  readonly languageOptions = ['en-IN', 'mr-IN'];

  ngOnInit() {
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.load();
      },
      error: () => {
        this.error = this.t('communication.templates.lookupError', 'Unable to load lookup values.');
        this.load();
      },
    });
  }

  load() {
    this.loading = true;
    this.error = '';
    this.service
      .listNotificationTemplates({
        page: this.page,
        size: this.size,
        search: this.search,
        templateType: this.templateType,
        channel: this.channel,
        status: this.status,
        hotelId: this.hotelId,
      })
      .subscribe({
        next: result => {
          this.rows = result.items;
          this.totalCount = result.totalCount;
          this.page = result.page;
          this.size = result.pageSize || result.size;
          this.loading = false;
        },
        error: () => {
          this.error = this.t('communication.templates.loadError', 'Unable to load notification templates.');
          this.loading = false;
        },
      });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.size = event.pageSize;
    this.load();
  }

  setChannel(value: string) {
    this.channel = value;
    this.page = 1;
    this.load();
  }

  clearFilters() {
    this.search = '';
    this.templateType = '';
    this.channel = '';
    this.status = '';
    this.hotelId = '';
    this.page = 1;
    this.load();
  }

  openDialog() {
    this.editingRow = null;
    this.draft = this.emptyDraft();
    this.variableText = '';
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  edit(row: NotificationTemplate) {
    this.editingRow = row;
    this.draft = {
      hotelId: row.hotelId ?? null,
      templateCode: row.templateCode,
      templateName: row.templateName,
      templateType: row.templateType,
      channel: row.channel,
      subject: row.subject ?? '',
      body: row.body,
      availableVariables: [...row.availableVariables],
      languageCode: row.languageCode ?? '',
      isDefault: row.isDefault,
      status: row.status,
    };
    this.variableText = row.availableVariables.join('\n');
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  closeDialog(checkDirty = false) {
    if (checkDirty && !confirm(this.t('common.discardUnsavedChanges', 'Discard unsaved changes?'))) return;
    this.dialogOpen = false;
  }

  save() {
    this.fieldErrors = {};
    this.saveError = '';
    const request: UpsertNotificationTemplateRequest = {
      ...this.draft,
      hotelId: this.draft.hotelId || null,
      subject: this.trimToNull(this.draft.subject),
      languageCode: this.trimToNull(this.draft.languageCode),
      availableVariables: this.parseVariableText(),
    };
    const onSaved = () => {
      this.dialogOpen = false;
      this.load();
    };

    if (this.editingRow) {
      this.service.updateNotificationTemplate(this.editingRow.id, request).subscribe({
        next: onSaved,
        error: (error: HttpErrorResponse) => this.applyError(error),
      });
      return;
    }

    this.service.createNotificationTemplate(request).subscribe({
      next: onSaved,
      error: (error: HttpErrorResponse) => this.applyError(error),
    });
  }

  remove(row: NotificationTemplate) {
    if (!confirm(this.t('communication.templates.deleteConfirm', 'Delete notification template {code}?', { code: row.templateCode }))) return;
    this.service.deleteNotificationTemplate(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('communication.templates.deleteError', 'Unable to delete notification template.')),
    });
  }

  addVariable(value: string) {
    const variables = this.parseVariableText();
    if (!variables.some(item => item.toLowerCase() === value.toLowerCase())) {
      variables.push(value);
    }
    this.variableText = variables.join('\n');
  }

  fieldError(field: string) {
    return this.fieldErrors[field]?.[0] ?? '';
  }

  private applyError(error: HttpErrorResponse) {
    this.saveError = error.error?.message ?? this.t('communication.templates.saveError', 'Unable to save notification template.');
    this.fieldErrors = error.error?.errors ?? {};
  }

  private emptyDraft(): UpsertNotificationTemplateRequest {
    return {
      hotelId: null,
      templateCode: '',
      templateName: '',
      templateType: this.lookups.templateTypes[0] ?? 'BookingConfirmation',
      channel: this.lookups.channels[0] ?? 'Email',
      subject: '',
      body: '',
      availableVariables: [],
      languageCode: '',
      isDefault: false,
      status: this.lookups.statuses[0] ?? 'Active',
    };
  }

  private parseVariableText() {
    return this.variableText
      .split(/[\n,]+/)
      .map(value => value.trim())
      .filter((value, index, all) => value.length > 0 && all.findIndex(item => item.toLowerCase() === value.toLowerCase()) === index);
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

  templateTypeLabel(value: string | null | undefined) {
    return valueLabel(this.translations, 'communication.templateType', value);
  }

  statusLabel(value: string | null | undefined) {
    return statusLabel(this.translations, value);
  }

  defaultLabel(isDefault: boolean) {
    return isDefault ? this.t('communication.common.default', 'Default') : this.t('communication.common.custom', 'Custom');
  }

  languageLabel(value: string | null | undefined) {
    const code = value?.trim();
    if (!code) {
      return this.t('communication.common.defaultLanguage', 'Default language');
    }

    const fallback = code.toLowerCase() === 'en-in' ? 'English (India)' : code.toLowerCase() === 'mr-in' ? 'Marathi' : code;
    return this.t(`localization.language.${code}`, fallback);
  }

  recordNoun(count: number) {
    return countNoun(this.translations, count, 'communication.common.record', 'record', 'communication.common.records', 'records');
  }

  dialogTitle() {
    return this.editingRow
      ? this.t('communication.templates.editTemplate', 'Edit Notification Template')
      : this.t('communication.templates.addNotificationTemplate', 'Add Notification Template');
  }
}
