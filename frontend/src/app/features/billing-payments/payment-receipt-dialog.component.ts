import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import type { PaymentReceipt } from '../../core/models/booking-payment.model';
import { TranslationService } from '../../core/services/translation.service';

@Component({
  selector: 'app-payment-receipt-dialog',
  standalone: true,
  imports: [CommonModule],
  template: `
    <section class="modal-backdrop">
      <article class="dialog">
        <header>
          <h2>{{ receiptTypeLabel(receipt?.receiptType) }}</h2>
          <button type="button" (click)="close.emit()">{{ t('frontOffice.common.close', 'Close') }}</button>
        </header>
        @if (receipt) {
          <dl>
            <div><dt>{{ docLabel('receiptNumber', 'Receipt Number') }}</dt><dd>{{ receipt.receiptNumber }}</dd></div>
            <div><dt>{{ docLabel('bookingNumber', 'Booking Number') }}</dt><dd>{{ receipt.bookingNumber }}</dd></div>
            <div><dt>{{ docLabel('guestName', 'Guest') }}</dt><dd>{{ receipt.guestName }}</dd></div>
            <div><dt>{{ docLabel('hotelName', 'Hotel') }}</dt><dd>{{ receipt.hotelName }}</dd></div>
            <div><dt>{{ docLabel('amount', 'Amount') }}</dt><dd>{{ money(receipt.amount, receipt.currencyCode) }}</dd></div>
            <div><dt>{{ docLabel('paymentMethod', 'Method') }}</dt><dd>{{ receipt.paymentMethodName || paymentModeLabel(receipt.paymentMode) }}</dd></div>
            <div><dt>{{ docLabel('transactionReference', 'Reference') }}</dt><dd>{{ receipt.transactionReference || '--' }}</dd></div>
            <div><dt>{{ docLabel('paidOnUtc', 'Paid On') }}</dt><dd>{{ receipt.paidOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</dd></div>
          </dl>
          <footer>
            <button type="button" class="primary-btn" (click)="print()">{{ t('billingPayments.printReceipt', 'Print Receipt') }}</button>
            <button type="button" class="secondary-btn" (click)="download()">{{ t('billingPayments.downloadPdf', 'Download PDF') }}</button>
          </footer>
        }
      </article>
    </section>
  `,
  styles: [`
    .modal-backdrop { position: fixed; inset: 0; z-index: 40; display: grid; place-items: center; background: rgba(15, 23, 42, .45); padding: 16px; }
    .dialog { width: min(560px, 100%); background: #fff; border: 1px solid #cbd5e1; box-shadow: 0 24px 70px rgba(15, 23, 42, .28); }
    header, footer { display: flex; justify-content: space-between; gap: 10px; align-items: center; padding: 12px; border-bottom: 1px solid #e2e8f0; }
    footer { border-top: 1px solid #e2e8f0; border-bottom: 0; justify-content: flex-end; }
    h2 { margin: 0; font-size: 18px; color: #031c38; }
    dl { display: grid; margin: 0; padding: 12px; }
    dl div { display: grid; grid-template-columns: 150px 1fr; gap: 10px; border-bottom: 1px solid #edf2f7; padding: 9px 0; }
    dt { color: #64748b; font-weight: 800; }
    dd { margin: 0; color: #0f172a; font-weight: 700; }
    button { min-height: 34px; border: 0; border-bottom: 3px solid #8fa1b5; padding: 0 12px; font-weight: 800; cursor: pointer; background: #e8eef5; color: #23364d; }
    .primary-btn { background: #062c55; color: #fff; border-bottom-color: #d9a441; }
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

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
