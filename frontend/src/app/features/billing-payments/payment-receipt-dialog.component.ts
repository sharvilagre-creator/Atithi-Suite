import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import type { PaymentReceipt } from '../../core/models/booking-payment.model';
import { TranslationService } from '../../core/services/translation.service';

@Component({
  selector: 'app-payment-receipt-dialog',
  standalone: true,
  imports: [CommonModule],
  template: `
    <section class="modal-backdrop" role="presentation">
      <article class="receipt-dialog" role="dialog" aria-modal="true" [attr.aria-label]="receiptTypeLabel(receipt?.receiptType)">
        <header class="receipt-header">
          <div>
            <h2>{{ receiptTypeLabel(receipt?.receiptType) }}</h2>
            <p>{{ successMessage() }}</p>
          </div>
          <button type="button" class="close-btn" (click)="close.emit()">{{ t('frontOffice.common.close', 'Close') }}</button>
        </header>
        @if (receipt) {
          <section class="receipt-hero">
            <div>
              <span>{{ docLabel('receiptNumber', 'Receipt Number') }}</span>
              <strong>{{ receipt.receiptNumber }}</strong>
            </div>
            <div class="receipt-amount">
              <span>{{ docLabel('amount', 'Amount') }}</span>
              <strong>{{ money(receipt.amount, receipt.currencyCode) }}</strong>
            </div>
          </section>

          <dl class="receipt-details">
            <div><dt>{{ docLabel('bookingNumber', 'Booking Number') }}</dt><dd>{{ receipt.bookingNumber }}</dd></div>
            <div><dt>{{ docLabel('guestName', 'Guest') }}</dt><dd>{{ receipt.guestName }}</dd></div>
            <div><dt>{{ docLabel('hotelName', 'Hotel') }}</dt><dd>{{ receipt.hotelName }}</dd></div>
            <div><dt>{{ docLabel('paymentMethod', 'Payment Method') }}</dt><dd>{{ receipt.paymentMethodName || paymentModeLabel(receipt.paymentMode) }}</dd></div>
            <div><dt>{{ docLabel('transactionReference', 'Transaction Reference') }}</dt><dd>{{ receipt.transactionReference || '--' }}</dd></div>
            <div><dt>{{ docLabel('paidOnUtc', 'Paid On') }}</dt><dd>{{ receipt.paidOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</dd></div>
          </dl>
          <footer class="receipt-actions">
            <button type="button" class="primary-btn" (click)="print()">{{ t('billingPayments.printReceipt', 'Print Receipt') }}</button>
            <button type="button" class="secondary-btn" (click)="download()">{{ t('billingPayments.downloadPdf', 'Download PDF') }}</button>
            <button type="button" class="secondary-btn" (click)="close.emit()">{{ t('frontOffice.common.close', 'Close') }}</button>
          </footer>
        }
      </article>
    </section>
  `,
  styles: [`
    .modal-backdrop { position: fixed; inset: 0; z-index: 40; display: grid; place-items: center; background: rgba(15, 23, 42, .45); padding: 16px; }
    .receipt-dialog { width: min(590px, 100%); max-height: calc(100vh - 32px); display: flex; flex-direction: column; overflow: hidden; background: #fff; border: 1px solid #cbd5e1; box-shadow: 0 24px 70px rgba(15, 23, 42, .28); }
    .receipt-header, .receipt-actions { display: flex; justify-content: space-between; gap: 10px; align-items: center; padding: 12px; border-bottom: 1px solid #e2e8f0; }
    .receipt-header div { display: grid; gap: 3px; min-width: 0; }
    .receipt-header h2 { margin: 0; color: #031c38; font-size: 18px; font-weight: 500; line-height: 24px; }
    .receipt-header p { margin: 0; color: #155947; font-size: 12px; font-weight: 800; }
    .receipt-hero { display: grid; grid-template-columns: minmax(0, 1.25fr) minmax(160px, .75fr); gap: 10px; margin: 12px 12px 0; border: 1px solid #d8e8f7; border-radius: 7px; background: #f2f7fc; padding: 10px; }
    .receipt-hero div { display: grid; gap: 4px; min-width: 0; }
    .receipt-hero span { color: #5d6b7d; font-size: 11px; font-weight: 850; text-transform: uppercase; }
    .receipt-hero strong { overflow: hidden; color: #142033; font-size: 15px; font-weight: 850; text-overflow: ellipsis; white-space: nowrap; }
    .receipt-hero .receipt-amount strong { color: #0f5f88; font-size: 20px; }
    .receipt-details { display: grid; min-height: 0; overflow: auto; margin: 0; padding: 8px 12px 12px; }
    .receipt-details div { display: grid; grid-template-columns: 160px minmax(0, 1fr); gap: 10px; border-bottom: 1px solid #edf2f7; padding: 9px 0; }
    .receipt-details div:last-child { border-bottom: 0; }
    dt { color: #64748b; font-size: 12px; font-weight: 850; }
    dd { min-width: 0; margin: 0; overflow: hidden; color: #0f172a; font-size: 12px; font-weight: 750; text-overflow: ellipsis; white-space: nowrap; }
    .receipt-actions { border-top: 1px solid #e2e8f0; border-bottom: 0; justify-content: flex-end; background: #fff; }
    button { min-height: 34px; border: 0; border-bottom: 3px solid #8fa1b5; padding: 0 12px; font-weight: 800; cursor: pointer; background: #e8eef5; color: #23364d; }
    button:hover:not(:disabled), button:focus-visible { background: #dce8f3; outline: 2px solid #9ed2ee; outline-offset: 1px; }
    .close-btn { flex: 0 0 auto; }
    .primary-btn { background: #062c55; color: #fff; border-bottom-color: #d9a441; }
    .primary-btn:hover:not(:disabled), .primary-btn:focus-visible { background: #0b3c70; }
    @media (max-width: 560px) {
      .receipt-hero { grid-template-columns: 1fr; }
      .receipt-details div { grid-template-columns: 1fr; gap: 3px; }
      dd { white-space: normal; overflow-wrap: anywhere; }
      .receipt-actions { flex-wrap: wrap; }
    }
  `],
})
export class PaymentReceiptDialogComponent {
  private readonly translations = inject(TranslationService);

  @Input() receipt: PaymentReceipt | null = null;
  @Output() close = new EventEmitter<void>();

  print() {
    window.print();
  }

  download() {
    window.print();
  }

  money(value: number, currencyCode: string) {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }

  docLabel(key: string, fallback: string) {
    return this.receipt?.labels?.[key] || this.t(`documents.receipt.${key}`, fallback);
  }

  receiptTypeLabel(value: string | null | undefined) {
    if (!value) {
      return this.t('billingPayments.paymentReceipt', 'Payment Receipt');
    }

    return this.t(`billingPayments.receiptType.${enumKey(value)}`, value);
  }

  paymentModeLabel(value: string | null | undefined) {
    if (!value) {
      return '--';
    }

    return this.t(`billingPayments.paymentMode.${enumKey(value)}`, value);
  }

  successMessage() {
    const type = `${this.receipt?.receiptType ?? ''} ${this.receipt?.paymentDirection ?? ''}`.toLowerCase();
    if (type.includes('refund') || type.includes('out')) {
      return this.t('billingPayments.receiptGeneratedSuccessfully', 'Receipt generated successfully.');
    }

    return this.t('billingPayments.paymentCollectedSuccessfully', 'Payment collected successfully.');
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
