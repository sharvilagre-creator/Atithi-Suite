import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CommunicationLookups, NotificationProviderLookup, NotificationProviderSettingsRequest } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-provider-settings-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel provider-page">
      <nav class="communication-subtabs" aria-label="Provider settings">
        <button *ngFor="let item of providerTabs" type="button" [class.active]="channel === item.value" (click)="setChannel(item.value)">
          {{ item.label }}
        </button>
      </nav>

      <form class="provider-form" (ngSubmit)="save()">
        <label class="amenity-field">
          <span>Hotel</span>
          <select class="amenity-select" [(ngModel)]="draft.hotelId" name="hotelId">
            <option [ngValue]="null">Global</option>
            <option *ngFor="let hotel of lookups.hotels" [ngValue]="hotel.id">{{ hotel.name }}</option>
          </select>
        </label>
        <label class="amenity-field">
          <span>Provider Name <b>*</b></span>
          <input class="amenity-input" required [(ngModel)]="draft.providerName" name="providerName" />
        </label>
        <label class="amenity-field">
          <span>Environment</span>
          <select class="amenity-select" [(ngModel)]="draft.environment" name="environment">
            <option>Sandbox</option>
            <option>Production</option>
          </select>
        </label>
        <label class="amenity-field">
          <span>API Base URL</span>
          <input class="amenity-input" [(ngModel)]="draft.apiBaseUrl" name="apiBaseUrl" />
        </label>
        <label class="amenity-field">
          <span>API Key Reference</span>
          <input class="amenity-input" [(ngModel)]="draft.apiKeyReference" name="apiKeyReference" />
        </label>
        <label class="amenity-field">
          <span>Secret Reference</span>
          <input class="amenity-input" [(ngModel)]="draft.secretReference" name="secretReference" />
        </label>
        <label class="amenity-field">
          <span>Sender Name</span>
          <input class="amenity-input" [(ngModel)]="draft.senderName" name="senderName" />
        </label>
        <label class="amenity-field">
          <span>Sender Email</span>
          <input class="amenity-input" [(ngModel)]="draft.senderEmail" name="senderEmail" />
        </label>
        <label class="amenity-field">
          <span>Sender Phone</span>
          <input class="amenity-input" [(ngModel)]="draft.senderPhone" name="senderPhone" />
        </label>
        <label class="amenity-field checkbox-field">
          <span>Enabled</span>
          <input type="checkbox" [(ngModel)]="draft.isEnabled" name="isEnabled" />
        </label>
        <footer class="form-actions">
          <button class="amenity-primary-button" type="submit">Save Provider</button>
          <span *ngIf="message" class="save-result">{{ message }}</span>
        </footer>
      </form>

      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load provider settings" [message]="error" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid provider-grid">
              <thead>
                <tr>
                  <th>Channel</th>
                  <th>Provider</th>
                  <th>Environment</th>
                  <th>Sender</th>
                  <th>Secret Reference</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows" (click)="edit(row)">
                  <td>{{ row.channel }}</td>
                  <td>{{ row.providerName }}</td>
                  <td>{{ row.environment }}</td>
                  <td>{{ row.senderName || row.senderEmail || row.senderPhone || '-' }}</td>
                  <td>{{ row.secretReference || '-' }}</td>
                  <td>{{ row.isEnabled ? 'Enabled' : 'Disabled' }} / {{ row.status }}</td>
                </tr>
              </tbody>
            </table>
          </section>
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

      .communication-subtabs {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
        margin-bottom: 12px;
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

      .provider-form {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
        gap: 12px;
        margin-bottom: 14px;
      }

      .form-actions {
        grid-column: 1 / -1;
      }

      .save-result {
        margin-left: 10px;
        color: #166534;
        font-weight: 700;
      }

      .provider-grid tbody tr {
        cursor: pointer;
      }
    `,
  ],
})
export class ProviderSettingsPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);

  readonly providerTabs = [
    { value: 'Email', label: 'Email Provider' },
    { value: 'SMS', label: 'SMS Provider' },
    { value: 'WhatsApp', label: 'WhatsApp Provider' },
    { value: 'Push', label: 'Push Provider' },
  ];

  channel = 'Email';
  rows: NotificationProviderLookup[] = [];
  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  draft: NotificationProviderSettingsRequest = this.emptyDraft();
  loading = false;
  error = '';
  message = '';

  ngOnInit() {
    this.service.getLookups().subscribe({ next: lookups => (this.lookups = lookups) });
    this.load();
  }

  setChannel(value: string) {
    this.channel = value;
    this.draft = this.emptyDraft();
    this.load();
  }

  load() {
    this.loading = true;
    this.service.getNotificationProviders(undefined, this.channel).subscribe({
      next: rows => {
        this.rows = rows;
        this.loading = false;
      },
      error: () => {
        this.error = 'Provider settings could not be loaded.';
        this.loading = false;
      },
    });
  }

  edit(row: NotificationProviderLookup) {
    this.draft = { ...row, isDefault: false };
  }

  save() {
    this.message = '';
    this.service.saveNotificationProvider({ ...this.draft, channel: this.channel }).subscribe({
      next: () => {
        this.message = 'Provider settings saved.';
        this.draft = this.emptyDraft();
        this.load();
      },
      error: () => (this.message = 'Provider settings could not be saved.'),
    });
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
}
