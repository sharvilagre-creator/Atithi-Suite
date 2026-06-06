import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { OtaModificationQuery, OtaModificationReviewSummary } from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-ota-modifications-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Modifications</h1>
          <p>Review changed OTA reservations before booking, inventory, and ARI updates are applied.</p>
        </section>
        <button type="button" class="ota-button" (click)="load()">Refresh</button>
      </header>

      <section class="ota-panel ota-filters">
        <label>
          <span>Status</span>
          <select [(ngModel)]="filter.reviewStatus" name="reviewStatus" (change)="load()">
            <option value="">All</option>
            <option>NeedsReview</option>
            <option>Validated</option>
            <option>Approved</option>
            <option>Applied</option>
            <option>Rejected</option>
            <option>Failed</option>
            <option>Duplicate</option>
            <option>Ignored</option>
          </select>
        </label>
        <label>
          <span>Risk</span>
          <select [(ngModel)]="filter.riskLevel" name="riskLevel" (change)="load()">
            <option value="">All</option>
            <option>Low</option>
            <option>Medium</option>
            <option>High</option>
            <option>Critical</option>
          </select>
        </label>
        <label>
          <span>Search</span>
          <input [(ngModel)]="filter.search" name="search" (keyup.enter)="load()" />
        </label>
        <label>
          <span>Channel</span>
          <select [(ngModel)]="channelFilter" name="channelFilter" (change)="load()">
            <option value="">All</option>
            <option>EXPEDIA</option>
            <option>GO_MMT</option>
          </select>
        </label>
        <label>
          <span>Payment</span>
          <select [(ngModel)]="paymentFilter" name="paymentFilter" (change)="load()">
            <option value="">All</option>
            <option>HotelCollect</option>
            <option>ExpediaCollect</option>
            <option>OTACollect</option>
            <option>Paid</option>
            <option>Pending</option>
            <option>PayNow</option>
            <option>Unknown</option>
          </select>
        </label>
      </section>

      <section class="ota-panel">
        <section class="ota-table-wrap">
          <table class="ota-table">
            <thead>
              <tr>
                <th>Reservation</th>
                <th>Guest</th>
                <th>Stay</th>
                <th>Type</th>
                <th>Payment</th>
                <th>VCC</th>
                <th>GST</th>
                <th>Corp</th>
                <th>Modified</th>
                <th>Risk</th>
                <th>Status</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let item of rows">
                <td>
                  <strong>{{ item.externalReservationId }}</strong>
                  <span>{{ item.bookingNumber || item.externalReservationCode || '-' }}</span>
                </td>
                <td>{{ item.guestName || '-' }}</td>
                <td>{{ item.checkInDate || '-' }} to {{ item.checkoutDate || '-' }}</td>
                <td>{{ item.modificationType }}</td>
                <td>{{ item.paymentCollectType || item.expediaBusinessModel || item.goMmtPaymentStatus || '-' }}</td>
                <td>{{ item.virtualCardStatus || '-' }}</td>
                <td>{{ item.goMmtInvoiceStatus || '-' }}</td>
                <td>{{ item.isMyBizBooking ? 'MyBiz' : item.isMyPartnerBooking ? 'Partner' : '-' }}</td>
                <td>{{ item.externalModifiedOnUtc ? (item.externalModifiedOnUtc | date: 'short') : '-' }}</td>
                <td><span class="ota-badge" [class.warn]="item.riskLevel === 'High' || item.riskLevel === 'Critical'">{{ item.riskLevel }}</span></td>
                <td><span class="ota-badge">{{ item.reviewStatus }}</span></td>
                <td><a class="ota-row-button" [routerLink]="['/admin/distribution/ota-modifications', item.otaModificationReviewId]">Open</a></td>
              </tr>
            </tbody>
          </table>
        </section>
        <p *ngIf="!loading && rows.length === 0" class="ota-empty">No OTA modification reviews found.</p>
        <p *ngIf="loading" class="ota-empty">Loading...</p>
      </section>
    </section>
  `,
  styles: [`
    .ota-page { display: grid; gap: 16px; padding: 16px; }
    .ota-toolbar, .ota-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .ota-toolbar { display: flex; justify-content: space-between; gap: 12px; align-items: center; }
    h1, p { margin: 0; }
    h1 { font-size: 22px; }
    p, td span { color: #66768a; font-size: 12px; }
    .ota-filters { display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 12px; }
    label { display: grid; gap: 5px; min-width: 0; color: #52657c; font-size: 12px; font-weight: 800; }
    input, select { min-height: 36px; min-width: 0; border: 1px solid #bfd0df; border-radius: 6px; padding: 7px 9px; }
    .ota-button, .ota-row-button { min-height: 34px; border: 1px solid #b9c9da; border-radius: 6px; background: #fff; color: #18324a; font-weight: 800; padding: 7px 11px; text-decoration: none; cursor: pointer; }
    .ota-table-wrap { overflow-x: auto; }
    .ota-table { width: 100%; min-width: 1080px; border-collapse: collapse; }
    th, td { border-bottom: 1px solid #e3ebf3; padding: 10px; text-align: left; vertical-align: top; }
    th { color: #52657c; font-size: 12px; text-transform: uppercase; }
    td strong { display: block; }
    .ota-badge { display: inline-flex; min-height: 24px; align-items: center; border: 1px solid #b7d8de; background: #f2fbfc; color: #0f6b73; padding: 2px 8px; font-weight: 900; }
    .ota-badge.warn { border-color: #e7c26c; background: #fff7df; color: #744b00; }
    .ota-empty { margin-top: 12px; }
    @media (max-width: 720px) { .ota-toolbar, .ota-filters { display: grid; } .ota-filters { grid-template-columns: 1fr; } }
  `],
})
export class OtaModificationsPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);

  rows: OtaModificationReviewSummary[] = [];
  loading = false;
  filter: OtaModificationQuery = { page: 1, pageSize: 50, reviewStatus: 'NeedsReview' };
  channelFilter = '';
  paymentFilter = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading = true;
    this.ota.modifications(this.filter).subscribe({
      next: result => {
        this.rows = result.items
          .filter(item => !this.channelFilter || item.channelCode === this.channelFilter || item.otaChannelName?.toUpperCase().includes(this.channelFilter))
          .filter(item => !this.paymentFilter ||
            item.paymentCollectType === this.paymentFilter ||
            item.expediaBusinessModel === this.paymentFilter ||
            item.goMmtPaymentStatus === this.paymentFilter ||
            item.goMmtInvoiceStatus === this.paymentFilter);
        this.loading = false;
      },
      error: () => {
        this.rows = [];
        this.loading = false;
      },
    });
  }
}
