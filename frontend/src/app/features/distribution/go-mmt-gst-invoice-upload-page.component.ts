import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { GoMmtInvoiceUploadRecord } from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-go-mmt-gst-invoice-upload-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>Go-MMT GST Invoice Upload</h1>
          <p>Pending, manual, uploaded, failed, rejected, and not-required invoice records.</p>
        </section>
        <button type="button" class="ota-button primary" (click)="load()">Refresh</button>
      </header>

      <section class="ota-panel">
        <section class="ota-filters">
          <label>
            <span>Status</span>
            <select [(ngModel)]="status" (change)="load()" name="invoiceStatus">
              <option value="">All statuses</option>
              <option>Pending</option>
              <option>Uploaded</option>
              <option>Failed</option>
              <option>Rejected</option>
              <option>NotRequired</option>
              <option>Manual</option>
            </select>
          </label>
          <label>
            <span>Search</span>
            <input [(ngModel)]="search" name="invoiceSearch" (keyup.enter)="load()" />
          </label>
          <button type="button" class="ota-button" (click)="load()">Apply</button>
        </section>
      </section>

      <section class="ota-panel">
        <div class="ota-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Booking</th>
                <th>Brand</th>
                <th>Invoice</th>
                <th>Status</th>
                <th>Provider Ref</th>
                <th>Uploaded</th>
                <th>Error</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of rows">
                <td>
                  <strong>{{ row.bookingId }}</strong>
                  <span>{{ row.externalReservationId }}</span>
                </td>
                <td>{{ row.brandCode || '-' }}</td>
                <td>{{ row.invoiceId || '-' }}</td>
                <td><span class="ota-badge" [class.warn]="row.uploadStatus !== 'Uploaded'">{{ row.uploadStatus }}</span></td>
                <td>{{ row.providerReferenceNumber || '-' }}</td>
                <td>{{ row.uploadedOnUtc ? (row.uploadedOnUtc | date: 'short') : '-' }}</td>
                <td>{{ row.errorMessage || '-' }}</td>
                <td class="ota-actions">
                  <button type="button" class="ota-row-button" (click)="update(row, 'Upload')">Upload</button>
                  <button type="button" class="ota-row-button" (click)="update(row, 'MarkManual')">Manual</button>
                  <button type="button" class="ota-row-button" (click)="update(row, 'Retry')">Retry</button>
                  <button type="button" class="ota-row-button" (click)="update(row, 'MarkUploaded')">Uploaded</button>
                  <button type="button" class="ota-row-button" (click)="update(row, 'MarkNotRequired')">Not Required</button>
                </td>
              </tr>
              <tr *ngIf="!rows.length">
                <td colspan="8">No Go-MMT invoice upload records found.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <p *ngIf="message" class="ota-message">{{ message }}</p>
      <p *ngIf="error" class="ota-error">{{ error }}</p>
    </section>
  `,
  styles: [
    `
      .ota-page {
        display: grid;
        gap: 16px;
        padding: 16px;
        color: #172033;
      }

      .ota-toolbar,
      .ota-panel {
        border: 1px solid #d7e1ec;
        border-radius: 8px;
        background: #fff;
        padding: 16px;
      }

      .ota-toolbar,
      .ota-filters {
        display: flex;
        align-items: end;
        justify-content: space-between;
        gap: 12px;
        flex-wrap: wrap;
      }

      h1,
      p {
        margin: 0;
      }

      h1 {
        font-size: 22px;
      }

      label {
        display: grid;
        gap: 5px;
        min-width: 180px;
        color: #52657c;
        font-size: 12px;
        font-weight: 800;
      }

      input,
      select {
        min-height: 36px;
        border: 1px solid #bfd0df;
        border-radius: 6px;
        padding: 7px 9px;
      }

      .ota-button,
      .ota-row-button {
        min-height: 34px;
        border: 1px solid #b9c9da;
        border-radius: 6px;
        background: #fff;
        color: #18324a;
        font-weight: 800;
        padding: 7px 11px;
        cursor: pointer;
      }

      .ota-button.primary {
        border-color: #1e6b5d;
        background: #1e6b5d;
        color: #fff;
      }

      .ota-table-wrap {
        overflow-x: auto;
      }

      table {
        width: 100%;
        min-width: 980px;
        border-collapse: collapse;
      }

      th,
      td {
        border-bottom: 1px solid #e6edf4;
        padding: 10px;
        text-align: left;
        vertical-align: top;
      }

      td span {
        display: block;
        color: #66768a;
        font-size: 12px;
      }

      .ota-actions {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
      }

      .ota-badge {
        display: inline-flex;
        border-radius: 999px;
        background: #e7f5ef;
        color: #17664f;
        padding: 3px 8px;
        font-size: 12px;
      }

      .ota-badge.warn {
        background: #fff1d8;
        color: #7a4a00;
      }

      .ota-message {
        color: #0f6b73;
        font-weight: 800;
      }

      .ota-error {
        color: #a31919;
      }
    `,
  ],
})
export class GoMmtGstInvoiceUploadPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);

  rows: GoMmtInvoiceUploadRecord[] = [];
  status = 'Pending';
  search = '';
  message = '';
  error = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.error = '';
    this.ota.goMmtInvoiceUploads({ status: this.status || null, search: this.search || null, pageSize: 100 }).subscribe({
      next: result => (this.rows = result.items || []),
      error: () => (this.error = 'Go-MMT invoice upload records could not be loaded.'),
    });
  }

  update(row: GoMmtInvoiceUploadRecord, action: string) {
    this.ota.uploadGoMmtInvoice(row.invoiceUploadRecordId, {
      action,
      invoiceId: row.invoiceId,
      providerReferenceNumber: row.providerReferenceNumber,
      note: `${action} from GST invoice page`,
    }).subscribe({
      next: result => {
        this.message = result.message || 'Invoice upload record updated.';
        this.load();
      },
      error: error => (this.error = error?.error?.message || 'Invoice upload record could not be updated.'),
    });
  }
}
