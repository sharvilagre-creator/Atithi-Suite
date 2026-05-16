import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import type { GuestFolioDetail } from '../../core/models/guest-folio.model';

@Component({
  selector: 'app-guest-folio-detail-page',
  standalone: true,
  imports: [CommonModule, RouterLink, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel folio-detail-panel">
      @if (errorMessage) {
        <app-amenity-empty-state title="Unable to load guest folio" [message]="errorMessage" />
      } @else if (!folio) {
        <app-amenity-empty-state title="Loading guest folio" message="Fetching booking folio details." />
      } @else {
        <header class="amenity-panel-toolbar folio-detail-toolbar">
          <section class="folio-title-block">
            <strong>Guest Folio: {{ folio.bookingNumber }}</strong>
            <span>{{ folio.guestName }} | {{ folio.roomNumber || 'Unassigned room' }} | {{ folio.folioStatus }}</span>
          </section>
          <section class="toolbar-actions">
            <a class="amenity-primary-button" [routerLink]="['../../post-charges']" [queryParams]="{ bookingId: folio.bookingId }">Post Charge</a>
            <button class="amenity-primary-button" type="button" (click)="print()">Print Statement</button>
          </section>
        </header>

        <section class="summary-grid">
          <div><span>Room Charges</span><strong>{{ folio.summary.roomCharges | currency: folio.currencyCode }}</strong></div>
          <div><span>Extra Charges</span><strong>{{ folio.summary.extraCharges | currency: folio.currencyCode }}</strong></div>
          <div><span>Tax</span><strong>{{ folio.summary.taxAmount | currency: folio.currencyCode }}</strong></div>
          <div><span>Discount</span><strong>{{ folio.summary.discountAmount | currency: folio.currencyCode }}</strong></div>
          <div><span>Total Charges</span><strong>{{ folio.summary.totalCharges | currency: folio.currencyCode }}</strong></div>
          <div><span>Payments</span><strong>{{ folio.summary.payments | currency: folio.currencyCode }}</strong></div>
          <div><span>Balance</span><strong>{{ folio.summary.balance | currency: folio.currencyCode }}</strong></div>
        </section>

        <h2>Charges</h2>
        <section class="amenity-table-wrap">
          <section class="folio-table-scroll">
            <table class="amenity-grid folio-charge-grid">
              <thead>
                <tr>
                  <th>Date</th>
                  <th>Charge Type</th>
                  <th>Description</th>
                  <th class="amount">Qty</th>
                  <th class="amount">Unit</th>
                  <th class="amount">Tax</th>
                  <th class="amount">Net</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let charge of folio.charges">
                  <td>{{ (charge.serviceDate || charge.chargeDateUtc) | date }}</td>
                  <td>{{ charge.chargeTypeName }}</td>
                  <td>{{ charge.description }}</td>
                  <td class="amount">{{ charge.quantity }}</td>
                  <td class="amount">{{ charge.unitAmount | currency: folio.currencyCode }}</td>
                  <td class="amount">{{ charge.taxAmount | currency: folio.currencyCode }}</td>
                  <td class="amount">{{ charge.netAmount | currency: folio.currencyCode }}</td>
                  <td>{{ charge.chargeStatus }}</td>
                </tr>
                <tr *ngIf="!folio.charges.length"><td colspan="8" class="empty">No extra charges posted.</td></tr>
              </tbody>
            </table>
          </section>
        </section>

        <h2>Payments</h2>
        <section class="amenity-table-wrap">
          <section class="folio-table-scroll">
            <table class="amenity-grid folio-payment-grid">
              <thead><tr><th>Receipt</th><th>Type</th><th>Direction</th><th>Status</th><th class="amount">Amount</th><th>Paid On</th></tr></thead>
              <tbody>
                <tr *ngFor="let payment of folio.payments">
                  <td>{{ payment.receiptNumber || '-' }}</td>
                  <td>{{ payment.paymentType }}</td>
                  <td>{{ payment.paymentDirection }}</td>
                  <td>{{ payment.paymentStatus }}</td>
                  <td class="amount">{{ payment.amount | currency: folio.currencyCode }}</td>
                  <td>{{ payment.paidOnUtc | date }}</td>
                </tr>
                <tr *ngIf="!folio.payments.length"><td colspan="6" class="empty">No payments recorded.</td></tr>
              </tbody>
            </table>
          </section>
        </section>
      }
    </section>
  `,
  styles: [`
    .folio-detail-panel {
      --amenity-navy: #062c55;
      --amenity-navy-light: #0b3c70;
      --amenity-gold: #d9a441;
      --amenity-gold-dark: #b98422;
      --amenity-table-green: #062c55;
      --amenity-table-green-dark: #041f3f;
      --amenity-row-gray: #eeeeee;
      --amenity-row-gray-alt: #e0e0e0;
      --amenity-line: #a7a7a7;
      --amenity-soft-line: #d7d7d7;
      --atithi-grid-header-background-color: #062c55;
      --atithi-grid-row-background-color: #eeeeee;
      --atithi-grid-row-alt-background-color: #e0e0e0;
      gap: 14px;
      min-height: calc(100vh - 158px);
      padding: 0 10px 14px;
      border: 1px solid #d7d7d7;
      background: #e0e0e0;
      color: #000;
      font-family: Raleway, Arial, sans-serif;
    }
    .folio-detail-toolbar { grid-template-columns: minmax(320px, 1fr) auto; }
    .folio-detail-panel .amenity-primary-button { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .folio-detail-panel .amenity-table-wrap { border: 2px solid #062c55; background: #062c55; }
    .folio-detail-panel .amenity-grid thead th { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .folio-detail-panel .amenity-grid tbody tr { background: #eeeeee; }
    .folio-detail-panel .amenity-grid tbody tr:nth-child(even) { background: #e0e0e0; }
    .folio-detail-panel .amenity-grid tbody td { border-color: #a7a7a7; }
    .folio-title-block { display: grid; gap: 4px; }
    .folio-title-block strong { color: #111827; font-size: 16px; font-weight: 700; }
    .folio-title-block span { color: #5f6571; font-size: 13px; font-weight: 600; }
    h2 { margin: 4px 0 0; color: #111827; font-size: 16px; font-weight: 700; }
    .summary-grid { display: grid; grid-template-columns: repeat(7, minmax(120px, 1fr)); gap: 10px; }
    .summary-grid div { border: 1px solid #d6d6d6; background: #fff; padding: 10px; display: grid; gap: 6px; }
    .summary-grid span { color: #5f6571; font-size: 12px; font-weight: 700; }
    .summary-grid strong { color: #111827; font-size: 15px; font-weight: 700; }
    .folio-table-scroll { overflow-x: auto; }
    .folio-charge-grid { min-width: 980px; }
    .folio-payment-grid { min-width: 780px; }
    .amount { text-align: right; }
    .empty { text-align: center; color: #5f6571; }
    @media (max-width: 1100px) { .summary-grid { grid-template-columns: repeat(3, minmax(120px, 1fr)); } }
    @media (max-width: 720px) { .folio-detail-toolbar, .summary-grid { grid-template-columns: 1fr; } }
  `],
})
export class GuestFolioDetailPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly folioService = inject(GuestFolioService);

  folio: GuestFolioDetail | null = null;
  errorMessage = '';

  ngOnInit() {
    const bookingId = this.route.snapshot.paramMap.get('bookingId');
    if (bookingId) {
      this.folioService.folio(bookingId).subscribe({
        next: folio => this.folio = folio,
        error: () => this.errorMessage = 'Unable to load this booking folio.',
      });
    }
  }

  print() {
    window.print();
  }
}
