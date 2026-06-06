import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { OtaConnection, OtaNeedsReviewItem, OtaReservationImport } from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-ota-imports-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Reservation Imports</h1>
          <p>Monitor webhook imports, duplicate handling, raw payload masking, and NeedsReview resolution.</p>
        </section>
        <section class="ota-filter">
          <select [(ngModel)]="status" (change)="load()">
            <option value="">All statuses</option>
            <option>Processed</option>
            <option>Duplicate</option>
            <option>NeedsReview</option>
            <option>Failed</option>
            <option>Ignored</option>
          </select>
          <select [(ngModel)]="channelCode" (change)="load()">
            <option value="">All channels</option>
            <option>AGODA</option>
            <option>EXPEDIA</option>
            <option>GO_MMT</option>
            <option>BOOKING_COM</option>
          </select>
          <select [(ngModel)]="goMmtBrandCode" (change)="load()">
            <option value="">All Go-MMT brands</option>
            <option value="MAKEMYTRIP">MakeMyTrip</option>
            <option value="GOIBIBO">Goibibo</option>
            <option value="UNKNOWN">Unknown</option>
          </select>
          <select [(ngModel)]="paymentStatus" (change)="load()">
            <option value="">All payments</option>
            <option>Paid</option>
            <option>Pending</option>
            <option>Failed</option>
            <option>Unknown</option>
          </select>
          <select [(ngModel)]="invoiceStatus" (change)="load()">
            <option value="">All invoices</option>
            <option>Pending</option>
            <option>Uploaded</option>
            <option>Rejected</option>
            <option>NotRequired</option>
          </select>
          <select [(ngModel)]="expediaConnectionId">
            <option value="">Expedia connection</option>
            <option *ngFor="let connection of expediaConnections" [value]="connection.otaConnectionId">{{ connection.connectionName }}</option>
          </select>
          <select [(ngModel)]="goMmtConnectionId">
            <option value="">Go-MMT connection</option>
            <option *ngFor="let connection of goMmtConnections" [value]="connection.otaConnectionId">{{ connection.connectionName }}</option>
          </select>
          <button type="button" class="ota-button" [disabled]="!expediaConnectionId" (click)="pullExpedia()">Pull Expedia</button>
          <button type="button" class="ota-button" [disabled]="!goMmtConnectionId" (click)="pullGoMmt()">Pull Go-MMT</button>
          <button type="button" class="ota-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <section class="ota-panel">
        <h2>Imports</h2>
        <section class="ota-table-wrap">
          <table class="ota-table">
            <thead>
              <tr>
                <th>Reservation</th>
                <th>Guest</th>
                <th>Stay</th>
                <th>Agoda Price</th>
                <th>Expedia Payment</th>
                <th>Go-MMT</th>
                <th>Confirmation</th>
                <th>Status</th>
                <th>Mapping</th>
                <th>Raw</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of imports">
                <td>
                  <strong>{{ row.externalReservationId }}</strong>
                  <span>{{ row.channelCode }} · {{ row.reservationAction }}</span>
                </td>
                <td>
                  <strong>{{ row.guestName || '-' }}</strong>
                  <span>{{ row.guestEmail || row.guestMobile || '-' }}</span>
                </td>
                <td>{{ row.checkInDate || '-' }} → {{ row.checkoutDate || '-' }}</td>
                <td>
                  <strong>{{ row.referenceSellAmount ?? row.totalAmount ?? '-' }} {{ row.currencyCode }}</strong>
                  <span>Net {{ row.netInclusiveAmount ?? '-' }} / Commission {{ row.commissionAmount ?? '-' }}</span>
                </td>
                <td>
                  <strong>{{ row.paymentCollectType || row.expediaBusinessModel || '-' }}</strong>
                  <span>{{ row.virtualCardStatus || 'No virtual card' }} / {{ row.maskedCardNumber || 'masked' }}</span>
                </td>
                <td>
                  <strong>{{ row.otaBookingBrandCode || '-' }}</strong>
                  <span>{{ row.goMmtPaymentStatus || row.goMmtCustomerPaymentStatus || '-' }} / {{ row.goMmtInvoiceStatus || '-' }}</span>
                  <a *ngIf="row.goMmtBookingVoucherUrl" [href]="row.goMmtBookingVoucherUrl" target="_blank" rel="noopener">Voucher</a>
                </td>
                <td>
                  <strong>{{ row.providerConfirmationStatus || 'NotRequired' }}</strong>
                  <span>{{ row.providerConfirmationNumber || row.providerConfirmationError || '-' }}</span>
                </td>
                <td><span class="ota-badge">{{ row.importStatus }}</span></td>
                <td>{{ row.externalRoomTypeCode || '-' }} / {{ row.externalRatePlanCode || '-' }}</td>
                <td>
                  <details *ngIf="row.rawPayloadJson">
                    <summary>View</summary>
                    <pre>{{ row.rawPayloadJson }}</pre>
                  </details>
                  <span *ngIf="!row.rawPayloadJson">Hidden</span>
                </td>
                <td class="ota-actions-cell">
                  <button type="button" class="ota-row-button" *ngIf="canConfirmExpedia(row)" (click)="confirmExpedia(row)">Confirm</button>
                  <button type="button" class="ota-row-button" (click)="retry(row)">Retry</button>
                  <button type="button" class="ota-row-button" (click)="resolveImport(row, 'MarkResolved')">Resolve</button>
                  <button type="button" class="ota-row-button" (click)="resolveImport(row, 'Ignore')">Ignore</button>
                </td>
              </tr>
            </tbody>
          </table>
        </section>
      </section>

      <section class="ota-panel">
        <h2>NeedsReview</h2>
        <section class="ota-table-wrap">
          <table class="ota-table">
            <thead>
              <tr>
                <th>Reason</th>
                <th>Suggested Action</th>
                <th>Status</th>
                <th>ARI</th>
                <th>Created</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of needsReview">
                <td>{{ row.reviewReason }}</td>
                <td>{{ row.suggestedAction || '-' }}</td>
                <td><span class="ota-badge">{{ row.reviewStatus }}</span></td>
                <td>{{ row.ariQueueMessage || '-' }}</td>
                <td>{{ row.createdOnUtc | date: 'short' }}</td>
                <td class="ota-actions-cell">
                  <button type="button" class="ota-row-button" (click)="resolveNeedsReview(row, 'MarkResolved')">Mark Resolved</button>
                  <button type="button" class="ota-row-button" (click)="resolveNeedsReview(row, 'Ignore')">Ignore</button>
                </td>
              </tr>
            </tbody>
          </table>
        </section>
      </section>

      <p *ngIf="message" class="ota-message">{{ message }}</p>
    </section>
  `,
  styles: [
    `
      .ota-page {
        display: grid;
        gap: 16px;
        padding: 16px;
      }

      .ota-toolbar,
      .ota-panel {
        border: 1px solid #d7e1ec;
        border-radius: 8px;
        background: #fff;
        padding: 16px;
      }

      .ota-toolbar,
      .ota-filter,
      .ota-actions-cell {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 10px;
      }

      h1,
      h2,
      p {
        margin: 0;
      }

      h1 {
        font-size: 22px;
      }

      h2 {
        margin-bottom: 12px;
        font-size: 16px;
      }

      p,
      td span {
        color: #66768a;
        font-size: 12px;
      }

      select {
        min-height: 36px;
        border: 1px solid #bfd0df;
        border-radius: 6px;
        padding: 7px 9px;
      }

      .ota-table-wrap {
        overflow-x: auto;
      }

      .ota-table {
        width: 100%;
        min-width: 1040px;
        border-collapse: collapse;
      }

      th,
      td {
        border-bottom: 1px solid #e3ebf3;
        padding: 10px;
        text-align: left;
        vertical-align: top;
      }

      th {
        color: #52657c;
        font-size: 12px;
        text-transform: uppercase;
      }

      td strong {
        display: block;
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
        white-space: nowrap;
      }

      .ota-badge {
        display: inline-flex;
        min-height: 24px;
        align-items: center;
        border: 1px solid #b7d8de;
        background: #f2fbfc;
        color: #0f6b73;
        padding: 2px 8px;
        font-weight: 900;
      }

      .ota-message {
        color: #0f6b73;
        font-weight: 800;
      }

      pre {
        max-width: 280px;
        max-height: 120px;
        overflow: auto;
        white-space: pre-wrap;
        word-break: break-word;
        margin: 6px 0 0;
        border: 1px solid #d7e1ec;
        border-radius: 6px;
        background: #f8fafc;
        padding: 8px;
        font-size: 11px;
      }

      @media (max-width: 760px) {
        .ota-toolbar,
        .ota-filter {
          display: grid;
          justify-content: stretch;
        }
      }
    `,
  ],
})
export class OtaImportsPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);

  imports: OtaReservationImport[] = [];
  needsReview: OtaNeedsReviewItem[] = [];
  connections: OtaConnection[] = [];
  expediaConnectionId = '';
  goMmtConnectionId = '';
  channelCode = '';
  goMmtBrandCode = '';
  paymentStatus = '';
  invoiceStatus = '';
  status = '';
  message = '';

  ngOnInit() {
    this.ota.connections({ pageSize: 100 }).subscribe(result => {
      this.connections = result.items;
      this.expediaConnectionId = this.expediaConnections[0]?.otaConnectionId || '';
      this.goMmtConnectionId = this.goMmtConnections[0]?.otaConnectionId || '';
    });
    this.load();
  }

  load() {
    this.ota.reservationImports({
      status: this.status || undefined,
      channelCode: this.channelCode || undefined,
      brandCode: this.goMmtBrandCode || undefined,
      paymentStatus: this.paymentStatus || undefined,
      invoiceStatus: this.invoiceStatus || undefined,
      pageSize: 50,
    }).subscribe(result => {
      this.imports = result.items.filter(item => this.matchesFilters(item));
    });
    this.ota.needsReview({ status: 'Open', pageSize: 50 }).subscribe(result => (this.needsReview = result.items));
  }

  get expediaConnections() {
    return this.connections.filter(connection => connection.channelCode === 'EXPEDIA');
  }

  get goMmtConnections() {
    return this.connections.filter(connection => connection.channelCode === 'GO_MMT');
  }

  pullExpedia() {
    if (!this.expediaConnectionId) return;
    const toUtc = new Date();
    const fromUtc = new Date(toUtc.getTime() - 60 * 60 * 1000);
    this.ota.pullExpediaReservations(this.expediaConnectionId, {
      fromUtc: fromUtc.toISOString(),
      toUtc: toUtc.toISOString(),
      includeDetails: true,
      reason: 'Manual pull from imports page',
    }).subscribe({
      next: result => {
        this.message = `${result.message || 'Expedia reservations pulled.'} ${result.data?.fetchedCount || 0} fetched / ${result.data?.duplicateCount || 0} duplicate(s).`;
        this.load();
      },
      error: error => (this.message = error?.error?.message || 'Expedia pull failed.'),
    });
  }

  pullGoMmt() {
    if (!this.goMmtConnectionId) return;
    const toUtc = new Date();
    const fromUtc = new Date(toUtc.getTime() - 60 * 60 * 1000);
    this.ota.pullGoMmtBookings(this.goMmtConnectionId, {
      fromUtc: fromUtc.toISOString(),
      toUtc: toUtc.toISOString(),
      brand: this.goMmtBrandCode || null,
      includeCancellations: true,
      includeModifications: true,
      reason: 'Manual pull from imports page',
    }).subscribe({
      next: result => {
        this.message = `${result.message || 'Go-MMT bookings pulled.'} ${result.data?.processedCount || 0} processed / ${result.data?.duplicateCount || 0} duplicate(s).`;
        this.load();
      },
      error: error => (this.message = error?.error?.message || 'Go-MMT pull failed.'),
    });
  }

  canConfirmExpedia(row: OtaReservationImport) {
    return row.channelCode === 'EXPEDIA' && ['Pending', 'Failed', 'Retrying'].includes(row.providerConfirmationStatus || '');
  }

  confirmExpedia(row: OtaReservationImport) {
    this.ota.confirmExpediaReservation(row.otaReservationImportId, { confirmationStatus: 'Confirmed' }).subscribe({
      next: result => {
        this.message = result.message || 'Expedia confirmation saved.';
        this.load();
      },
      error: error => (this.message = error?.error?.message || 'Expedia confirmation failed.'),
    });
  }

  retry(row: OtaReservationImport) {
    this.ota.retryReservationImport(row.otaReservationImportId).subscribe({
      next: result => {
        this.message = result.message || 'Import retry queued.';
        this.load();
      },
      error: () => (this.message = 'Import retry failed.'),
    });
  }

  resolveImport(row: OtaReservationImport, resolutionAction: string) {
    this.ota.resolveReservationImport(row.otaReservationImportId, { resolutionAction, note: 'Resolved from import list.' }).subscribe({
      next: result => {
        this.message = result.message || 'Import resolved.';
        this.load();
      },
      error: () => (this.message = 'Import could not be resolved.'),
    });
  }

  resolveNeedsReview(row: OtaNeedsReviewItem, resolutionAction: string) {
    this.ota.resolveNeedsReview(row.needsReviewItemId, { resolutionAction, note: 'Resolved from NeedsReview queue.' }).subscribe({
      next: result => {
        this.message = result.message || 'NeedsReview resolved.';
        this.load();
      },
      error: () => (this.message = 'NeedsReview action failed.'),
    });
  }

  private matchesFilters(row: OtaReservationImport) {
    return (!this.channelCode || row.channelCode === this.channelCode) &&
      (!this.goMmtBrandCode || row.otaBookingBrandCode === this.goMmtBrandCode) &&
      (!this.paymentStatus || row.goMmtPaymentStatus === this.paymentStatus || row.goMmtCustomerPaymentStatus === this.paymentStatus) &&
      (!this.invoiceStatus || row.goMmtInvoiceStatus === this.invoiceStatus);
  }
}
