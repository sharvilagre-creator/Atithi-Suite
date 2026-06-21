import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import type { GuestFolioDetail } from '../../core/models/guest-folio.model';

@Component({
  selector: 'app-guest-folio-detail-page',
  standalone: true,
  imports: [CommonModule, RouterLink, AmenityEmptyStateComponent],
  template: `
    <section class="folio-detail-page">
      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.guestFolio.unableToLoad', 'Unable to load guest folio')" [message]="errorMessage" />
      } @else if (!folio) {
        <app-amenity-empty-state [title]="t('billingPayments.guestFolio.loading', 'Loading guest folio')" [message]="t('billingPayments.guestFolio.fetchingDetails', 'Fetching booking folio details.')" />
      } @else {
        <header class="folio-masthead">
          <section class="folio-heading">
            <span>{{ t('billingPayments.guestFolio.title', 'Guest Folio') }}</span>
            <h1>{{ folio.bookingNumber }}</h1>
            <p>{{ folio.folioNumber }} | {{ folio.hotelName }}</p>
            <section class="folio-quick-facts" [attr.aria-label]="t('billingPayments.guestFolio.bookingDetails', 'Booking details')">
              <span><b>{{ t('frontOffice.common.guest', 'Guest') }}</b>{{ folio.guestName || '--' }}</span>
              <span><b>{{ t('frontOffice.common.address', 'Address') }}</b>{{ folio.guestAddress || '--' }}</span>
              <span><b>{{ t('frontOffice.common.mobile', 'Mobile') }}</b>{{ folio.mobileNumber || '--' }}</span>
              <span><b>{{ t('frontOffice.common.stay', 'Stay') }}</b>{{ folio.checkInDate | date: 'dd-MMM-yyyy' }} to {{ folio.checkoutDate | date: 'dd-MMM-yyyy' }}</span>
              <span><b>{{ t('common.status', 'Status') }}</b>{{ statusLabel(folio.bookingStatus, 'booking') }}</span>
              <span><b>{{ t('payment.status', 'Payment') }}</b>{{ statusLabel(folio.paymentStatus, 'payment') }}</span>
              <span class="folio-quick-balance"><b>{{ t('frontOffice.common.balance', 'Balance') }}</b>{{ folio.summary.balance | currency: folio.currencyCode }}</span>
            </section>
          </section>

          <section class="folio-actions">
            @if (returnPath) {
              <a class="secondary-action" [routerLink]="returnPath" [queryParams]="returnQueryParams">{{ t('common.back', 'Back') }}</a>
            }
            <a class="primary-action" [routerLink]="['../../post-charges']" [queryParams]="{ bookingId: folio.bookingId }">{{ t('billingPayments.postCharge', 'Post Charge') }}</a>
            <button class="primary-action" type="button" (click)="print()">{{ t('billingPayments.printStatement', 'Print Statement') }}</button>
          </section>
        </header>

        <section class="folio-statement-card">
          <section class="folio-context-grid">
            <div>
              <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
              <strong>{{ folio.guestName }}</strong>
              <small>{{ folio.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</small>
            </div>
            <div>
              <span>{{ t('frontOffice.common.room', 'Room') }}</span>
              <strong>{{ folio.roomNumber || t('billingPayments.unassignedRoom', 'Unassigned room') }}</strong>
              <small>{{ folio.roomTypeName || t('frontOffice.common.notAssigned', 'Not assigned') }}</small>
            </div>
            <div>
              <span>{{ t('frontOffice.common.stay', 'Stay') }}</span>
              <strong>{{ folio.checkInDate | date: 'dd-MMM-yyyy' }}</strong>
              <small>{{ folio.checkoutDate | date: 'dd-MMM-yyyy' }}</small>
            </div>
          </section>

          <section class="balance-panel" [class.balance-panel--settled]="folio.summary.balance <= 0">
            <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
            <strong>{{ folio.summary.balance | currency: folio.currencyCode }}</strong>
            <small>{{ folio.currencyCode }} | {{ statusLabel(folio.paymentStatus, 'payment') }}</small>
          </section>
        </section>

        <section class="summary-grid">
          <article><span>{{ t('frontOffice.common.roomCharges', 'Room Charges') }}</span><strong>{{ folio.summary.roomCharges | currency: folio.currencyCode }}</strong></article>
          <article><span>{{ t('billingPayments.extraCharges', 'Extra Charges') }}</span><strong>{{ folio.summary.extraCharges | currency: folio.currencyCode }}</strong></article>
          <article><span>{{ t('frontOffice.common.tax', 'Tax') }}</span><strong>{{ folio.summary.taxAmount | currency: folio.currencyCode }}</strong></article>
          <article><span>{{ t('frontOffice.common.discount', 'Discount') }}</span><strong>{{ folio.summary.discountAmount | currency: folio.currencyCode }}</strong></article>
          <article class="summary-total"><span>{{ t('billingPayments.totalCharges', 'Total Charges') }}</span><strong>{{ folio.summary.totalCharges | currency: folio.currencyCode }}</strong></article>
          <article><span>{{ t('billingPayments.payments', 'Payments') }}</span><strong>{{ folio.summary.payments | currency: folio.currencyCode }}</strong></article>
          <article class="summary-balance"><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong>{{ folio.summary.balance | currency: folio.currencyCode }}</strong></article>
        </section>

        <section class="ledger-grid">
          <section class="ledger-panel">
            <header>
              <div>
                <h2>{{ t('billingPayments.charges', 'Charges') }}</h2>
                <span>{{ folio.charges.length }} {{ t('billingPayments.lines', 'lines') }}</span>
              </div>
              <strong>{{ folio.summary.extraCharges | currency: folio.currencyCode }}</strong>
            </header>
            <section class="folio-table-scroll">
              <table class="folio-table folio-charge-grid">
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.common.date', 'Date') }}</th>
                    <th>{{ t('billingPayments.chargeType', 'Charge Type') }}</th>
                    <th>{{ t('common.description', 'Description') }}</th>
                    <th class="amount">{{ t('billingPayments.qty', 'Qty') }}</th>
                    <th class="amount">{{ t('billingPayments.unit', 'Unit') }}</th>
                    <th class="amount">{{ t('frontOffice.common.tax', 'Tax') }}</th>
                    <th class="amount">{{ t('billingPayments.net', 'Net') }}</th>
                    <th>{{ t('common.status', 'Status') }}</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let charge of folio.charges">
                    <td>{{ (charge.serviceDate || charge.chargeDateUtc) | date: 'dd-MMM-yyyy' }}</td>
                    <td>{{ charge.chargeTypeName }}</td>
                    <td>{{ charge.description }}</td>
                    <td class="amount">{{ charge.quantity }}</td>
                    <td class="amount">{{ charge.unitAmount | currency: folio.currencyCode }}</td>
                    <td class="amount">{{ charge.taxAmount | currency: folio.currencyCode }}</td>
                    <td class="amount">{{ charge.netAmount | currency: folio.currencyCode }}</td>
                    <td><span class="table-status">{{ statusLabel(charge.chargeStatus, 'charge') }}</span></td>
                  </tr>
                  <tr *ngIf="!folio.charges.length"><td colspan="8" class="empty">{{ t('billingPayments.guestFolio.noCharges', 'No extra charges posted.') }}</td></tr>
                </tbody>
              </table>
            </section>
          </section>

          <section class="ledger-panel">
            <header>
              <div>
                <h2>{{ t('billingPayments.payments', 'Payments') }}</h2>
                <span>{{ folio.payments.length }} {{ t('billingPayments.receipts', 'receipts') }}</span>
              </div>
              <strong>{{ folio.summary.payments | currency: folio.currencyCode }}</strong>
            </header>
            <section class="folio-table-scroll">
              <table class="folio-table folio-payment-grid">
                <thead><tr><th>{{ t('billingPayments.receipt', 'Receipt') }}</th><th>{{ t('frontOffice.common.type', 'Type') }}</th><th>{{ t('billingPayments.direction', 'Direction') }}</th><th>{{ t('common.status', 'Status') }}</th><th class="amount">{{ t('billingPayments.amount', 'Amount') }}</th><th>{{ t('billingPayments.paidOn', 'Paid On') }}</th></tr></thead>
                <tbody>
                  <tr *ngFor="let payment of folio.payments">
                    <td>{{ payment.receiptNumber || '-' }}</td>
                    <td>{{ paymentTypeLabel(payment.paymentType) }}</td>
                    <td>{{ paymentDirectionLabel(payment.paymentDirection) }}</td>
                    <td><span class="table-status">{{ statusLabel(payment.paymentStatus, 'payment') }}</span></td>
                    <td class="amount">{{ payment.amount | currency: folio.currencyCode }}</td>
                    <td>{{ payment.paidOnUtc | date: 'dd-MMM-yyyy' }}</td>
                  </tr>
                  <tr *ngIf="!folio.payments.length"><td colspan="6" class="empty">{{ t('billingPayments.guestFolio.noPayments', 'No payments recorded.') }}</td></tr>
                </tbody>
              </table>
            </section>
          </section>
        </section>
      }
    </section>
  `,
  styles: [`
    :host {
      display: block;
      background: #eef3f7;
    }

    .folio-detail-page {
      display: grid;
      gap: 8px;
      min-height: calc(100vh - 158px);
      padding: 8px;
      color: #142033;
      font-family: Raleway, Arial, sans-serif;
    }

    .folio-masthead,
    .folio-statement-card,
    .summary-grid article,
    .ledger-panel {
      border: 1px solid #cbd6e4;
      background: #fff;
      box-shadow: 0 10px 24px rgba(20, 32, 51, .08);
    }

    .folio-masthead {
      display: grid;
      grid-template-columns: minmax(260px, 1fr) auto;
      align-items: start;
      min-height: 86px;
      gap: 10px;
      padding: 9px 12px;
    }

    .folio-heading {
      display: grid;
      gap: 2px;
      min-width: 0;
    }

    .folio-heading span {
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 850;
      text-transform: uppercase;
    }

    .folio-heading h1 {
      margin: 0;
      color: #062c55;
      font-size: 22px;
      font-weight: 850;
      line-height: 26px;
      letter-spacing: 0;
    }

    .folio-heading p {
      margin: 0;
      overflow: hidden;
      color: #667085;
      font-size: 11px;
      font-weight: 750;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .folio-quick-facts {
      display: flex;
      flex-wrap: wrap;
      gap: 5px 14px;
      margin-top: 4px;
      color: #1f2937;
      font-size: 11px;
      font-weight: 750;
      line-height: 16px;
    }

    .folio-quick-facts span {
      display: inline-flex;
      align-items: baseline;
      min-width: 0;
      max-width: min(100%, 340px);
      overflow: hidden;
      text-overflow: ellipsis;
      text-transform: none;
      white-space: nowrap;
    }

    .folio-quick-facts b {
      margin-right: 4px;
      color: #5d6b7d;
      font-size: 10px;
      font-weight: 850;
      text-transform: uppercase;
    }

    .folio-quick-balance {
      color: #0f5f88;
      font-weight: 850;
    }

    .table-status {
      display: inline-flex;
      align-items: center;
      min-height: 20px;
      border: 1px solid #d8e8f7;
      border-radius: 999px;
      background: #f2f7fc;
      color: #245f90;
      font-size: 10px;
      font-weight: 850;
      padding: 0 8px;
      white-space: nowrap;
    }

    .folio-actions {
      display: flex;
      justify-content: flex-end;
      flex-wrap: wrap;
      gap: 5px;
    }

    .primary-action,
    .secondary-action,
    .folio-actions button {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-height: 30px;
      border: 1px solid #cbd6e4;
      border-bottom: 3px solid #b98422;
      border-radius: 4px;
      padding: 0 11px;
      color: #fff;
      background: #062c55;
      cursor: pointer;
      font: inherit;
      font-size: 11px;
      font-weight: 850;
      text-decoration: none;
      white-space: nowrap;
    }

    .secondary-action {
      border-bottom-color: #9fb2c7;
      background: #f2f6fa;
      color: #1f2937;
    }

    .primary-action:hover,
    .primary-action:focus-visible,
    .folio-actions button:hover,
    .folio-actions button:focus-visible,
    .secondary-action:hover,
    .secondary-action:focus-visible {
      outline: 2px solid #9ed2ee;
      outline-offset: 1px;
    }

    .folio-statement-card {
      display: grid;
      grid-template-columns: minmax(0, 1fr) minmax(190px, .28fr);
      gap: 8px;
      padding: 8px;
    }

    .folio-context-grid {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 8px;
    }

    .folio-context-grid div,
    .balance-panel,
    .summary-grid article {
      display: grid;
      align-content: center;
      gap: 2px;
      min-width: 0;
      border-radius: 7px;
      min-height: 58px;
      padding: 7px 9px;
    }

    .folio-context-grid div {
      border: 1px solid #d9e2ee;
      background: #f8fafc;
    }

    .folio-context-grid span,
    .balance-panel span,
    .summary-grid span {
      overflow: hidden;
      color: #5d6b7d;
      font-size: 10px;
      font-weight: 850;
      text-overflow: ellipsis;
      text-transform: uppercase;
      white-space: nowrap;
    }

    .folio-context-grid strong,
    .balance-panel strong,
    .summary-grid strong {
      overflow: hidden;
      color: #142033;
      font-size: 12px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .folio-context-grid small,
    .balance-panel small {
      overflow: hidden;
      color: #667085;
      font-size: 11px;
      font-weight: 750;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .balance-panel {
      align-content: center;
      border: 1px solid #b9cfdf;
      background: #eef6fb;
    }

    .balance-panel strong {
      color: #0f5f88;
      font-size: 22px;
      line-height: 26px;
    }

    .balance-panel--settled {
      border-color: #b8e2d1;
      background: #f3fbf7;
    }

    .balance-panel--settled strong {
      color: #155947;
    }

    .summary-grid {
      display: grid;
      grid-template-columns: repeat(7, minmax(120px, 1fr));
      gap: 6px;
    }

    .summary-grid article {
      border-radius: 0;
      min-height: 56px;
      padding: 7px 9px;
    }

    .summary-grid strong {
      font-size: 13px;
    }

    .summary-total {
      border-top: 3px solid #0f5f88 !important;
    }

    .summary-balance {
      border-top: 3px solid #b98422 !important;
    }

    .summary-balance strong {
      color: #0f5f88;
    }

    .ledger-grid {
      display: grid;
      grid-template-columns: minmax(0, 1.25fr) minmax(0, .85fr);
      gap: 8px;
      align-items: start;
    }

    .ledger-panel {
      display: grid;
      min-width: 0;
      border-color: #b8c0c5;
    }

    .ledger-panel header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      min-height: 32px;
      padding: 5px 8px;
      border-bottom: 1px solid #b8c0c5;
      background: #fff;
    }

    .ledger-panel header div {
      display: grid;
      gap: 2px;
    }

    .ledger-panel h2 {
      margin: 0;
      color: #142033;
      font-size: 13px;
      font-weight: 850;
    }

    .ledger-panel header span {
      color: #667085;
      font-size: 11px;
      font-weight: 750;
    }

    .ledger-panel header strong {
      color: #0f5f88;
      font-size: 13px;
      font-weight: 850;
      white-space: nowrap;
    }

    .folio-table-scroll {
      overflow-x: auto;
      background: #fff;
    }

    .folio-table {
      width: 100%;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      color: #111;
      font-size: 11px;
    }

    .folio-charge-grid { min-width: 980px; }
    .folio-payment-grid { min-width: 780px; }

    .folio-charge-grid th:nth-child(1),
    .folio-charge-grid td:nth-child(1) { width: 12%; }
    .folio-charge-grid th:nth-child(2),
    .folio-charge-grid td:nth-child(2) { width: 18%; }
    .folio-charge-grid th:nth-child(3),
    .folio-charge-grid td:nth-child(3) { width: 28%; }
    .folio-charge-grid th:nth-child(4),
    .folio-charge-grid td:nth-child(4) { width: 7%; }
    .folio-charge-grid th:nth-child(5),
    .folio-charge-grid td:nth-child(5),
    .folio-charge-grid th:nth-child(6),
    .folio-charge-grid td:nth-child(6),
    .folio-charge-grid th:nth-child(7),
    .folio-charge-grid td:nth-child(7) { width: 11%; }
    .folio-charge-grid th:nth-child(8),
    .folio-charge-grid td:nth-child(8) { width: 12%; }

    .folio-payment-grid th:nth-child(1),
    .folio-payment-grid td:nth-child(1) { width: 18%; }
    .folio-payment-grid th:nth-child(2),
    .folio-payment-grid td:nth-child(2) { width: 18%; }
    .folio-payment-grid th:nth-child(3),
    .folio-payment-grid td:nth-child(3) { width: 14%; }
    .folio-payment-grid th:nth-child(4),
    .folio-payment-grid td:nth-child(4) { width: 16%; }
    .folio-payment-grid th:nth-child(5),
    .folio-payment-grid td:nth-child(5) { width: 16%; }
    .folio-payment-grid th:nth-child(6),
    .folio-payment-grid td:nth-child(6) { width: 18%; }

    .folio-table th,
    .folio-table td {
      height: 28px;
      padding: 0 7px;
      overflow: hidden;
      border-right: 1px solid #c7c7c7;
      border-bottom: 1px solid #c7c7c7;
      text-align: left;
      text-overflow: ellipsis;
      vertical-align: middle;
      white-space: nowrap;
    }

    .folio-table th:last-child,
    .folio-table td:last-child {
      border-right: 0;
    }

    .folio-table th {
      position: static;
      height: 32px;
      background: #f4f4f4;
      color: #111;
      font-weight: 700;
      vertical-align: middle;
    }

    .folio-table td {
      color: inherit;
      font-weight: 700;
    }

    .folio-table tbody tr {
      height: 28px;
      background: #fff;
    }

    .folio-table tbody tr:nth-child(even) {
      background: #f3f3f3;
    }

    .folio-table tbody tr:hover {
      background: #f0f8fc;
    }

    .amount { text-align: right !important; }
    .empty { color: #5f6571; text-align: center !important; }

    .folio-table .table-status {
      min-height: 20px;
      max-width: 100%;
      padding: 0 7px;
      overflow: hidden;
      border-radius: 3px;
      font-size: 10px;
      line-height: 20px;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    @media (max-width: 1260px) {
      .folio-masthead,
      .folio-statement-card,
      .ledger-grid {
        grid-template-columns: 1fr;
      }

      .folio-actions {
        justify-content: flex-start;
      }

      .summary-grid {
        grid-template-columns: repeat(4, minmax(110px, 1fr));
      }
    }

    @media (max-width: 760px) {
      .folio-detail-page {
        padding: 6px;
      }

      .folio-context-grid,
      .summary-grid {
        grid-template-columns: 1fr;
      }

      .folio-actions a,
      .folio-actions button {
        flex: 1 1 auto;
      }
    }

    @media print {
      :host,
      .folio-detail-page {
        background: #fff;
      }

      .folio-detail-page {
        min-height: auto;
        padding: 0;
      }

      .folio-actions {
        display: none;
      }

      .folio-masthead,
      .folio-statement-card,
      .summary-grid article,
      .ledger-panel {
        box-shadow: none;
      }

      .ledger-grid {
        grid-template-columns: 1fr;
      }
    }
  `],
})
export class GuestFolioDetailPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly folioService = inject(GuestFolioService);
  private readonly translations = inject(TranslationService);

  folio: GuestFolioDetail | null = null;
  errorMessage = '';
  returnPath = '';
  returnQueryParams: Record<string, string> = {};

  ngOnInit() {
    const query = this.route.snapshot.queryParamMap;
    this.returnPath = query.get('returnPath') || '';
    this.returnQueryParams = query.keys.reduce((params, key) => {
      if (key === 'returnPath') {
        return params;
      }
      const value = query.get(key);
      if (value) {
        params[key] = value;
      }
      return params;
    }, {} as Record<string, string>);

    const bookingId = this.route.snapshot.paramMap.get('bookingId');
    if (bookingId) {
      this.folioService.folio(bookingId).subscribe({
        next: folio => this.folio = folio,
        error: () => this.errorMessage = this.t('billingPayments.guestFolio.detailLoadError', 'Unable to load this booking folio.'),
      });
    }
  }

  print() {
    window.print();
  }

  statusLabel(value: string | null | undefined, group: 'payment' | 'booking' | 'invoice' | 'charge') {
    if (!value) {
      return '--';
    }

    return this.t(`status.${group}.${enumKey(value)}`, value);
  }

  paymentTypeLabel(value: string | null | undefined) {
    if (!value) {
      return '--';
    }

    return this.t(`billingPayments.paymentType.${enumKey(value)}`, value);
  }

  paymentDirectionLabel(value: string | null | undefined) {
    if (!value) {
      return '--';
    }

    return this.t(`billingPayments.paymentDirection.${enumKey(value)}`, value);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
