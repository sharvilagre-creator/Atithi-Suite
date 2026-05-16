import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CommunicationLookups, NotificationRule, UpsertNotificationRuleRequest } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-notification-rules-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel rules-page">
      <nav class="communication-subtabs" aria-label="Notification rules">
        <button *ngFor="let item of ruleTabs" type="button" [class.active]="activeRuleTab === item" (click)="activeRuleTab = item">
          {{ item }}
        </button>
      </nav>

      <form class="rule-form" (ngSubmit)="save()">
        <label class="amenity-field">
          <span>Hotel <b>*</b></span>
          <select class="amenity-select" required [(ngModel)]="draft.hotelId" name="hotelId">
            <option value="">Select Hotel</option>
            <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
          </select>
        </label>
        <label class="amenity-field">
          <span>Event Code <b>*</b></span>
          <input class="amenity-input" required [(ngModel)]="draft.eventCode" name="eventCode" />
        </label>
        <label class="amenity-field">
          <span>Channel</span>
          <select class="amenity-select" [(ngModel)]="draft.channel" name="channel">
            <option *ngFor="let item of channels" [value]="item">{{ item }}</option>
          </select>
        </label>
        <label class="amenity-field">
          <span>Recipient</span>
          <select class="amenity-select" [(ngModel)]="draft.recipientType" name="recipientType">
            <option *ngFor="let item of recipientTypes" [value]="item">{{ item }}</option>
          </select>
        </label>
        <label class="amenity-field">
          <span>Delay Minutes</span>
          <input class="amenity-input" type="number" min="0" [(ngModel)]="draft.delayMinutes" name="delayMinutes" />
        </label>
        <label class="amenity-field checkbox-field">
          <span>Enabled</span>
          <input type="checkbox" [(ngModel)]="draft.isEnabled" name="isEnabled" />
        </label>
        <footer class="form-actions">
          <button class="amenity-primary-button" type="submit">Save Rule</button>
          <span *ngIf="message">{{ message }}</span>
        </footer>
      </form>

      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load notification rules" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state title="No notification rules found" message="Create rules to control which events notify which recipients." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid rules-grid">
              <thead>
                <tr>
                  <th>Event</th>
                  <th>Channel</th>
                  <th>Recipient</th>
                  <th>Timing</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.eventCode }}</td>
                  <td>{{ row.channel }}</td>
                  <td>{{ row.recipientType }}</td>
                  <td>{{ row.sendImmediately ? 'Immediate' : (row.delayMinutes || 0) + ' min delay' }}</td>
                  <td>{{ row.isEnabled ? 'Enabled' : 'Disabled' }} / {{ row.status }}</td>
                  <td><button class="amenity-row-action" type="button" (click)="edit(row)">Edit</button></td>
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
      .rules-page,
      .rules-grid td {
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

      .rule-form {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
        gap: 12px;
        margin-bottom: 14px;
      }

      .form-actions {
        grid-column: 1 / -1;
        display: flex;
        align-items: center;
        gap: 10px;
        color: #166534;
        font-weight: 700;
      }
    `,
  ],
})
export class NotificationRulesPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);

  readonly ruleTabs = ['Event Rules', 'Channel Rules', 'Recipient Rules', 'Housekeeping Alert Rules', 'Maintenance Alert Rules'];
  readonly channels = ['Email', 'SMS', 'WhatsApp', 'Push', 'InApp'];
  readonly recipientTypes = ['Guest', 'Customer', 'Staff', 'Manager', 'Department', 'User'];

  activeRuleTab = this.ruleTabs[0];
  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  rows: NotificationRule[] = [];
  draft: UpsertNotificationRuleRequest = this.emptyDraft();
  loading = false;
  error = '';
  message = '';

  ngOnInit() {
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.draft.hotelId = lookups.hotels[0]?.id ?? '';
        this.load();
      },
    });
  }

  load() {
    this.loading = true;
    this.service.listNotificationRules({ page: 1, pageSize: 100 }).subscribe({
      next: result => {
        this.rows = result.items;
        this.loading = false;
      },
      error: () => {
        this.error = 'Notification rules could not be loaded.';
        this.loading = false;
      },
    });
  }

  edit(row: NotificationRule) {
    this.draft = { ...row };
  }

  save() {
    this.message = '';
    this.service.saveNotificationRule(this.draft).subscribe({
      next: () => {
        this.message = 'Rule saved.';
        this.draft = this.emptyDraft(this.draft.hotelId);
        this.load();
      },
      error: () => (this.message = 'Rule could not be saved.'),
    });
  }

  private emptyDraft(hotelId = ''): UpsertNotificationRuleRequest {
    return {
      hotelId,
      eventCode: '',
      channel: 'Email',
      recipientType: 'Guest',
      isEnabled: true,
      sendImmediately: true,
      delayMinutes: 0,
      status: 'Active',
    };
  }
}
