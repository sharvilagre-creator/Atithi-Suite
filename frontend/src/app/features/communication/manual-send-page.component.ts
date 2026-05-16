import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CommunicationLookups, ManualNotificationRequest, NotificationTemplate } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';

@Component({
  selector: 'app-manual-send-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="amenity-panel manual-send-page">
      <nav class="communication-subtabs" aria-label="Manual send channel">
        <button *ngFor="let item of channelTabs" type="button" [class.active]="draft.channel === item.value" (click)="setChannel(item.value)">
          {{ item.label }}
        </button>
      </nav>

      <form class="manual-form" (ngSubmit)="send()">
        <label class="amenity-field">
          <span>Hotel</span>
          <select class="amenity-select" [(ngModel)]="draft.hotelId" name="hotelId">
            <option [ngValue]="null">Global</option>
            <option *ngFor="let hotel of lookups.hotels" [ngValue]="hotel.id">{{ hotel.name }}</option>
          </select>
        </label>
        <label class="amenity-field">
          <span>Template</span>
          <select class="amenity-select" [(ngModel)]="draft.templateId" name="templateId">
            <option [ngValue]="null">No Template</option>
            <option *ngFor="let template of templates" [ngValue]="template.id">{{ template.templateCode }} · {{ template.templateName }}</option>
          </select>
        </label>
        <label class="amenity-field">
          <span>Recipient Type</span>
          <select class="amenity-select" [(ngModel)]="draft.recipientType" name="recipientType">
            <option *ngFor="let item of recipientTypes" [value]="item">{{ item }}</option>
          </select>
        </label>
        <label class="amenity-field">
          <span>Recipient Address <b>*</b></span>
          <input class="amenity-input" required [(ngModel)]="draft.recipientAddress" name="recipientAddress" />
        </label>
        <label class="amenity-field">
          <span>Recipient Name</span>
          <input class="amenity-input" [(ngModel)]="draft.recipientName" name="recipientName" />
        </label>
        <label class="amenity-field span-2">
          <span>Subject</span>
          <input class="amenity-input" [(ngModel)]="draft.subject" name="subject" />
        </label>
        <label class="amenity-field span-2">
          <span>Message <b>*</b></span>
          <textarea class="amenity-input message-box" required [(ngModel)]="draft.message" name="message"></textarea>
        </label>
        <footer class="form-actions">
          <button class="amenity-primary-button" type="submit">Send</button>
          <span *ngIf="message" class="send-result">{{ message }}</span>
        </footer>
      </form>
    </section>
  `,
  styles: [
    `
      .manual-send-page {
        min-width: 0;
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

      .manual-form {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(230px, 1fr));
        gap: 12px;
      }

      .span-2,
      .form-actions {
        grid-column: 1 / -1;
      }

      .message-box {
        min-height: 130px;
        resize: vertical;
      }

      .send-result {
        margin-left: 10px;
        color: #166534;
        font-weight: 700;
      }
    `,
  ],
})
export class ManualSendPageComponent implements OnInit {
  private readonly service = inject(CommunicationService);

  readonly channelTabs = [
    { value: 'Email', label: 'Send Email' },
    { value: 'SMS', label: 'Send SMS' },
    { value: 'WhatsApp', label: 'Send WhatsApp' },
    { value: 'InApp', label: 'Send In-app Notification' },
  ];
  readonly recipientTypes = ['Guest', 'Customer', 'Staff', 'Manager', 'Department', 'User'];

  lookups: CommunicationLookups = { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [] };
  templates: NotificationTemplate[] = [];
  message = '';
  draft: ManualNotificationRequest = {
    hotelId: null,
    channel: 'Email',
    recipientType: 'Guest',
    recipientAddress: '',
    recipientName: '',
    templateId: null,
    subject: '',
    message: '',
    variables: {},
  };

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
    this.loadTemplates();
  }

  loadTemplates() {
    this.service.listNotificationTemplates({ page: 1, size: 100, channel: this.draft.channel, status: 'Active' }).subscribe({
      next: result => (this.templates = result.items),
    });
  }

  send() {
    this.message = '';
    const request: ManualNotificationRequest = { ...this.draft, variables: { ...this.draft.variables } };
    this.service.sendManualNotification(request).subscribe({
      next: result => {
        this.message = result.message;
        this.draft.recipientAddress = '';
        this.draft.recipientName = '';
        this.draft.subject = '';
        this.draft.message = '';
        this.draft.templateId = null;
      },
      error: () => (this.message = 'Manual notification could not be queued.'),
    });
  }
}
