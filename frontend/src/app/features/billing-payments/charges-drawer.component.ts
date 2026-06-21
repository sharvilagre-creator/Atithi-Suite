import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, OnInit, Output, SimpleChanges, inject } from '@angular/core';
import type { FolioCharge, FolioPayment, GuestFolioDetail } from '../../core/models/guest-folio.model';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { TranslationService } from '../../core/services/translation.service';
import { CommonDrawerComponent } from '../../shared/components/common-drawer/common-drawer.component';

@Component({
  selector: 'app-charges-drawer',
  standalone: true,
  imports: [CommonModule, CommonDrawerComponent],
  template: `
    <app-common-drawer
      [open]="true"
      width="min(820px, calc(100vw - 66px))"
      [title]="t('billingPayments.charges', 'Charges')"
      [subtitle]="drawerSubtitle()"
      [primaryActionLabel]="t('billingPayments.postCharge', 'Post Charge')"
      [primaryActionDisabled]="!folio"
      [closeLabel]="t('frontOffice.common.close', 'Close')"
      (closed)="close.emit()"
      (primaryAction)="postCharge.emit(bookingId)"
    >
      <button drawer-actions type="button" [disabled]="!folio" (click)="collectPayment.emit(bookingId)">{{ t('billingPayments.collectPayment', 'Collect Payment') }}</button>
      <button drawer-actions type="button" [disabled]="!folio" (click)="printStatement()">{{ t('billingPayments.printStatement', 'Print Statement') }}</button>
      <button drawer-actions type="button" [disabled]="!folio" (click)="openFullFolio.emit(bookingId)">{{ t('billingPayments.openFullFolio', 'Open Full Folio') }}</button>

      @if (loading) {
        <section class="drawer-status">{{ t('common.loading', 'Loading') }}</section>
      } @else if (errorMessage) {
        <section class="drawer-error">{{ errorMessage }}</section>
      } @else if (folio) {
        <section class="folio-summary">
          <div>
            <span>{{ t('frontOffice.common.booking', 'Booking') }}</span>
            <strong>{{ folio.bookingNumber }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
            <strong>{{ folio.guestName || '--' }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.room', 'Room') }}</span>
            <strong>{{ folio.roomNumber || t('frontOffice.common.notAssigned', 'Unassigned room') }}</strong>
          </div>
          <div class="summary-balance">
            <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
            <strong>{{ money(folio.summary.balance, folio.currencyCode) }}</strong>
          </div>
        </section>

        <section class="metric-grid">
          <div><span>{{ t('frontOffice.common.roomCharges', 'Room Charges') }}</span><strong>{{ money(folio.summary.roomCharges, folio.currencyCode) }}</strong></div>
          <div><span>{{ t('billingPayments.extraCharges', 'Extra Charges') }}</span><strong>{{ money(folio.summary.extraCharges, folio.currencyCode) }}</strong></div>
          <div><span>{{ t('frontOffice.common.tax', 'Tax') }}</span><strong>{{ money(folio.summary.taxAmount, folio.currencyCode) }}</strong></div>
          <div><span>{{ t('billingPayments.payments', 'Payments') }}</span><strong>{{ money(folio.summary.payments, folio.currencyCode) }}</strong></div>
        </section>

        <section class="drawer-section">
          <header>
            <h3>{{ t('billingPayments.charges', 'Charges') }}</h3>
            <span>{{ folio.charges.length }}</span>
          </header>
          <section class="mini-table-wrap">
            <table class="mini-table">
              <colgroup>
                <col style="width: 16%" />
                <col style="width: 22%" />
                <col style="width: 32%" />
                <col style="width: 15%" />
                <col style="width: 15%" />
              </colgroup>
              <thead>
                <tr>
                  <th>{{ t('frontOffice.common.date', 'Date') }}</th>
                  <th>{{ t('billingPayments.chargeType', 'Charge Type') }}</th>
                  <th>{{ t('common.description', 'Description') }}</th>
                  <th class="amount">{{ t('billingPayments.net', 'Net') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (charge of folio.charges; track charge.chargeId) {
                  <tr>
                    <td>{{ chargeDate(charge) | date: 'dd-MMM-yyyy' }}</td>
                    <td>{{ charge.chargeTypeName }}</td>
                    <td>{{ charge.description }}</td>
                    <td class="amount">{{ money(charge.netAmount, folio.currencyCode) }}</td>
                    <td>{{ statusLabel(charge.chargeStatus, 'charge') }}</td>
                  </tr>
                } @empty {
                  <tr class="status-row"><td colspan="5" class="empty">{{ t('billingPayments.guestFolio.noCharges', 'No extra charges posted.') }}</td></tr>
                }
              </tbody>
            </table>
          </section>
        </section>

        <section class="drawer-section">
          <header>
            <h3>{{ t('billingPayments.payments', 'Payments') }}</h3>
            <span>{{ folio.payments.length }}</span>
          </header>
          <section class="mini-table-wrap">
            <table class="mini-table">
              <colgroup>
                <col style="width: 24%" />
                <col style="width: 21%" />
                <col style="width: 17%" />
                <col style="width: 19%" />
                <col style="width: 19%" />
              </colgroup>
              <thead>
                <tr>
                  <th>{{ t('billingPayments.receipt', 'Receipt') }}</th>
                  <th>{{ t('frontOffice.common.type', 'Type') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th class="amount">{{ t('billingPayments.amount', 'Amount') }}</th>
                  <th>{{ t('billingPayments.paidOn', 'Paid On') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (payment of folio.payments; track paymentId(payment)) {
                  <tr>
                    <td>{{ payment.receiptNumber || '-' }}</td>
                    <td>{{ paymentTypeLabel(payment.paymentType) }}</td>
                    <td>{{ statusLabel(payment.paymentStatus, 'payment') }}</td>
                    <td class="amount">{{ money(payment.amount, folio.currencyCode) }}</td>
                    <td>{{ payment.paidOnUtc | date: 'dd-MMM-yyyy' }}</td>
                  </tr>
                } @empty {
                  <tr class="status-row"><td colspan="5" class="empty">{{ t('billingPayments.guestFolio.noPayments', 'No payments recorded.') }}</td></tr>
                }
              </tbody>
            </table>
          </section>
        </section>
      }
    </app-common-drawer>
  `,
  styles: [`
    .drawer-status,
    .drawer-error {
      border-radius: 7px;
      padding: 9px 11px;
      font-size: 12px;
      font-weight: 800;
    }

    .drawer-status {
      border: 1px solid #b8c0c5;
      background: #fff;
      color: #005a8f;
    }

    .drawer-error {
      border: 1px solid #f3b8ad;
      background: #fff3f0;
      color: #8a1f11;
    }

    .folio-summary,
    .metric-grid {
      display: grid;
      gap: 9px;
    }

    .folio-summary {
      grid-template-columns: repeat(3, minmax(0, 1fr));
      border: 1px solid #b8c0c5;
      border-radius: 7px;
      background: #fff;
      padding: 10px;
    }

    .folio-summary div,
    .metric-grid div {
      display: grid;
      min-width: 0;
      gap: 3px;
    }

    .folio-summary span,
    .metric-grid span {
      overflow: hidden;
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .folio-summary strong,
    .metric-grid strong {
      overflow: hidden;
      color: #005a8f;
      font-size: 13px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .summary-balance {
      grid-column: 1 / -1;
      border-top: 1px solid #bfc3c6;
      padding-top: 8px;
    }

    .summary-balance strong {
      color: #005a8f;
      font-size: 16px;
    }

    .metric-grid {
      grid-template-columns: repeat(4, minmax(0, 1fr));
      margin-top: 10px;
    }

    .metric-grid div {
      border: 1px solid #b8c0c5;
      border-radius: 7px;
      background: #fff;
      padding: 9px;
    }

    .drawer-section {
      display: grid;
      gap: 7px;
      margin-top: 12px;
    }

    .drawer-section header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 10px;
    }

    .drawer-section h3 {
      margin: 0;
      color: #111;
      font-size: 14px;
      font-weight: 850;
    }

    .drawer-section header span {
      min-width: 28px;
      border: 1px solid #b8c0c5;
      border-radius: 4px;
      background: #fff;
      color: #005a8f;
      font-size: 11px;
      font-weight: 850;
      line-height: 22px;
      text-align: center;
    }

    .mini-table-wrap {
      overflow: hidden;
      border: 1px solid #b8c0c5;
      border-radius: 7px;
      background: #fff;
    }

    .mini-table {
      width: 100%;
      min-width: 0;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      color: #111;
      font-size: 11px;
    }

    .mini-table th,
    .mini-table td {
      overflow: hidden;
      padding: 0 10px;
      border-right: 1px solid #bfc3c6;
      border-bottom: 1px solid #bfc3c6;
      text-align: left;
      text-overflow: ellipsis;
      vertical-align: middle;
      white-space: nowrap;
    }

    .mini-table th {
      height: 38px;
      background: #f7f7f7;
      color: #111;
      font-weight: 700;
    }

    .mini-table td {
      height: 34px;
      color: #111;
      font-weight: 400;
    }

    .mini-table th:last-child,
    .mini-table td:last-child {
      border-right: 0;
    }

    .mini-table tbody tr {
      height: 34px;
      background: #fff;
    }

    .mini-table tbody tr:nth-child(even) {
      background: #f3f3f3;
    }

    .mini-table tbody tr:hover:not(.status-row) {
      background: #eaf6fd;
    }

    .mini-table .amount {
      text-align: right;
    }

    .mini-table .empty {
      color: #4f5d66;
      text-align: center;
    }

    .status-row {
      cursor: default;
    }

    @media (max-width: 720px) {
      .folio-summary,
      .metric-grid {
        grid-template-columns: 1fr;
      }

      .summary-balance {
        grid-column: auto;
      }
    }
  `],
})
export class ChargesDrawerComponent implements OnInit, OnChanges {
  private readonly folioApi = inject(GuestFolioService);
  private readonly translations = inject(TranslationService);

  @Input() bookingId = '';
  @Output() close = new EventEmitter<void>();
  @Output() collectPayment = new EventEmitter<string>();
  @Output() postCharge = new EventEmitter<string>();
  @Output() openFullFolio = new EventEmitter<string>();

  folio: GuestFolioDetail | null = null;
  loading = false;
  errorMessage = '';

  ngOnInit() {
    this.load();
  }

  ngOnChanges(changes: SimpleChanges) {
    if (changes['bookingId'] && !changes['bookingId'].firstChange) {
      this.load();
    }
  }

  load() {
    const normalizedBookingId = this.bookingId.trim();
    if (!normalizedBookingId) {
      this.errorMessage = this.t('validation.bookingRequired', 'Booking is required.');
      return;
    }

    this.loading = true;
    this.errorMessage = '';
    this.folio = null;
    this.folioApi.folio(normalizedBookingId).subscribe({
      next: folio => {
        this.folio = folio;
        this.loading = false;
      },
      error: error => {
        this.loading = false;
        this.errorMessage = apiMessage(error, this.t('billingPayments.guestFolio.detailLoadError', 'Unable to load this booking folio.'));
      },
    });
  }

  printStatement() {
    window.print();
  }

  drawerSubtitle() {
    if (this.loading) {
      return this.t('common.loading', 'Loading');
    }
    if (!this.folio) {
      return this.bookingId;
    }

    return `${this.folio.bookingNumber} | ${this.folio.guestName || '--'} | ${this.money(this.folio.summary.balance, this.folio.currencyCode)} balance`;
  }

  chargeDate(charge: FolioCharge) {
    return charge.serviceDate || charge.chargeDateUtc;
  }

  paymentId(payment: FolioPayment) {
    return payment.paymentId || `${payment.receiptNumber}-${payment.amount}-${payment.paidOnUtc}`;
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

  money(value: number, currencyCode: string) {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
