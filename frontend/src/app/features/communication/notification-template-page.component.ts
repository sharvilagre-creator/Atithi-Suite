import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CommunicationLookups, NotificationTemplate, UpsertNotificationTemplateRequest } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-notification-template-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" type="search" [(ngModel)]="search" placeholder="Search code or name" (keyup.enter)="load()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>Template Type</span>
          <select [(ngModel)]="templateType">
            <option value="">All Template Types</option>
            <option *ngFor="let type of lookups.templateTypes" [value]="type">{{ type }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Channel</span>
          <select [(ngModel)]="channel">
            <option value="">All Channels</option>
            <option *ngFor="let item of lookups.channels" [value]="item">{{ item }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Status</span>
          <select [(ngModel)]="status">
            <option value="">All Status</option>
            <option *ngFor="let item of lookups.statuses" [value]="item">{{ item }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Hotel</span>
          <select [(ngModel)]="hotelId">
            <option value="">All Hotels</option>
            <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">Search</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">Add Template</button>
        </section>
      </header>

      <nav class="communication-subtabs" aria-label="Template channels">
        <button type="button" [class.active]="channel === 'Email'" (click)="setChannel('Email')">Email Templates</button>
        <button type="button" [class.active]="channel === 'SMS'" (click)="setChannel('SMS')">SMS Templates</button>
        <button type="button" [class.active]="channel === 'WhatsApp'" (click)="setChannel('WhatsApp')">WhatsApp Templates</button>
        <button type="button" [class.active]="channel === 'InApp'" (click)="setChannel('InApp')">In-app Templates</button>
      </nav>

      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load notification templates" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state title="No notification templates found" message="Add a template or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid">
              <thead>
                <tr>
                  <th>Template Code</th>
                  <th>Template Name</th>
                  <th>Template Type</th>
                  <th>Channel</th>
                  <th>Language</th>
                  <th>Default</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.templateCode }}</td>
                  <td>{{ row.templateName }}</td>
                  <td>{{ row.templateType }}</td>
                  <td>{{ row.channel }}</td>
                  <td>{{ row.languageCode || '-' }}</td>
                  <td>{{ row.isDefault ? 'Yes' : 'No' }}</td>
                  <td>{{ row.status }}</td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action" type="button" (click)="edit(row)">Edit</button>
                    <button class="amenity-row-action warn" type="button" (click)="remove(row)">Delete</button>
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
            <h3 class="amenity-modal-title">{{ editingRow ? 'Edit' : 'Add' }} Notification Template</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()">
              <section class="amenity-modal-body guest-form-grid">
                <label class="amenity-field">
                  <span>Template Code <b>*</b></span>
                  <input class="amenity-input" required name="templateCode" [(ngModel)]="draft.templateCode" />
                  <small *ngIf="fieldError('templateCode')">{{ fieldError('templateCode') }}</small>
                </label>
                <label class="amenity-field">
                  <span>Template Name <b>*</b></span>
                  <input class="amenity-input" required name="templateName" [(ngModel)]="draft.templateName" />
                  <small *ngIf="fieldError('templateName')">{{ fieldError('templateName') }}</small>
                </label>
                <label class="amenity-field">
                  <span>Template Type <b>*</b></span>
                  <select class="amenity-select" required name="templateType" [(ngModel)]="draft.templateType">
                    <option *ngFor="let type of lookups.templateTypes" [value]="type">{{ type }}</option>
                  </select>
                  <small *ngIf="fieldError('templateType')">{{ fieldError('templateType') }}</small>
                </label>
                <label class="amenity-field">
                  <span>Channel <b>*</b></span>
                  <select class="amenity-select" required name="channel" [(ngModel)]="draft.channel">
                    <option *ngFor="let item of lookups.channels" [value]="item">{{ item }}</option>
                  </select>
                  <small *ngIf="fieldError('channel')">{{ fieldError('channel') }}</small>
                </label>
                <label class="amenity-field">
                  <span>Language Code</span>
                  <input class="amenity-input" maxlength="10" name="languageCode" [(ngModel)]="draft.languageCode" placeholder="en-IN" />
                  <small *ngIf="fieldError('languageCode')">{{ fieldError('languageCode') }}</small>
                </label>
                <label class="amenity-field">
                  <span>Hotel</span>
                  <select class="amenity-select" name="hotelId" [(ngModel)]="draft.hotelId">
                    <option [ngValue]="null">Global Template</option>
                    <option *ngFor="let hotel of lookups.hotels" [ngValue]="hotel.id">{{ hotel.name }}</option>
                  </select>
                  <small *ngIf="fieldError('hotelId')">{{ fieldError('hotelId') }}</small>
                </label>
                <label class="amenity-field">
                  <span>Status <b>*</b></span>
                  <select class="amenity-select" required name="status" [(ngModel)]="draft.status">
                    <option *ngFor="let item of lookups.statuses" [value]="item">{{ item }}</option>
                  </select>
                </label>
                <label class="amenity-field checkbox-field">
                  <span>Is Default Template</span>
                  <input type="checkbox" name="isDefault" [(ngModel)]="draft.isDefault" />
                </label>
                <label class="amenity-field span-2">
                  <span>Subject</span>
                  <input class="amenity-input" name="subject" [(ngModel)]="draft.subject" />
                </label>
                <label class="amenity-field span-2">
                  <span>Body <b>*</b></span>
                  <textarea class="amenity-input template-body" required name="body" [(ngModel)]="draft.body"></textarea>
                  <small *ngIf="fieldError('body')">{{ fieldError('body') }}</small>
                </label>
                <section class="amenity-field span-2 variable-field">
                  <span>Available Variables</span>
                  <textarea class="amenity-input" name="availableVariables" [(ngModel)]="variableText" [placeholder]="'{{GuestName}}, {{BookingNumber}}'"></textarea>
                  <section class="variable-chip-row" aria-label="Example variables">
                    <button *ngFor="let item of lookups.exampleVariables" class="amenity-row-action" type="button" (click)="addVariable(item)">{{ item }}</button>
                  </section>
                </section>
              </section>
              <p class="amenity-error" *ngIf="saveError">{{ saveError }}</p>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog(!!formRef.dirty)">Cancel</button>
                <button class="amenity-primary-button" type="submit">Save</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
  styles: [
    `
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
        gap: 8px;
        margin: 0 0 12px;
      }

      .communication-subtabs button {
        border: 1px solid #cbd5e1;
        border-radius: 8px;
        background: #fff;
        color: #334155;
        cursor: pointer;
        font-weight: 700;
        padding: 8px 10px;
      }

      .communication-subtabs button.active {
        border-color: #1d4ed8;
        background: #eff6ff;
        color: #1d4ed8;
      }
    `,
  ],
})
export class NotificationTemplatePageComponent implements OnInit {
  private readonly service = inject(CommunicationService);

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

  ngOnInit() {
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.load();
      },
      error: () => {
        this.error = 'Unable to load lookup values.';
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
          this.error = 'Unable to load notification templates.';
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
    if (checkDirty && !confirm('Discard unsaved changes?')) return;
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
    if (!confirm(`Delete notification template ${row.templateCode}?`)) return;
    this.service.deleteNotificationTemplate(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = 'Unable to delete notification template.'),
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
    this.saveError = error.error?.message ?? 'Unable to save notification template.';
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
}
