import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CollectPaymentRequest, CollectPaymentResponse, PaymentMode, PaymentSummary } from '../../core/models/booking-payment.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';

@Component({
  selector: 'app-collect-payment-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="modal-backdrop">
      <article class="dialog">
        <header><h2>Collect Payment</h2><button type="button" (click)="close.emit()">Close</button></header>
        @if (summary) {
          <form (ngSubmit)="submit()">
            <div class="summary">
              <span>{{ summary.bookingNumber }}</span>
              <strong>{{ summary.guestName }}</strong>
              <span>Balance {{ money(summary.balanceAmount) }}</span>
            </div>
            <label>Payment Type <select name="paymentType" [(ngModel)]="paymentType"><option>Advance</option><option>BookingPayment</option><option>BalancePayment</option><option>Deposit</option><option>Adjustment</option></select></label>
            <label>Payment Method Id <input name="paymentMethodId" type="number" min="1" [(ngModel)]="paymentMethodId" /></label>
            <label>Payment Mode <select name="paymentMode" [(ngModel)]="paymentMode"><option>Cash</option><option>Card</option><option>UPI</option><option>BankTransfer</option><option>PaymentGateway</option><option>PayAtHotel</option><option>CorporateCredit</option><option>TravelAgentCredit</option></select></label>
            <label>Amount <input name="amount" type="number" min="0.01" step="0.01" [(ngModel)]="paymentAmount" /></label>
            <label>Reference <input name="reference" [(ngModel)]="transactionReference" [required]="requiresReference" /></label>
            <label>Remarks <textarea name="remarks" [(ngModel)]="remarks"></textarea></label>
            @if (errorMessage) { <p class="error">{{ errorMessage }}</p> }
            <footer><button type="submit" class="primary-btn">Collect Payment</button></footer>
          </form>
        }
      </article>
    </section>
  `,
  styles: [`
    .modal-backdrop { position: fixed; inset: 0; z-index: 40; display: grid; place-items: center; background: rgba(15, 23, 42, .45); padding: 16px; }
    .dialog { width: min(540px, 100%); background: #fff; border: 1px solid #cbd5e1; }
    header, footer { display: flex; justify-content: space-between; gap: 10px; padding: 12px; border-bottom: 1px solid #e2e8f0; }
    footer { border-top: 1px solid #e2e8f0; border-bottom: 0; justify-content: flex-end; }
    form { display: grid; gap: 10px; padding: 12px; }
    h2 { margin: 0; font-size: 18px; color: #031c38; }
    label { display: grid; gap: 5px; color: #334155; font-weight: 800; }
    input, select, textarea { min-height: 34px; border: 1px solid #b8c4d2; padding: 0 10px; }
    textarea { min-height: 72px; padding-top: 8px; }
    button { min-height: 34px; border: 0; border-bottom: 3px solid #8fa1b5; padding: 0 12px; font-weight: 800; cursor: pointer; background: #e8eef5; color: #23364d; }
    .primary-btn { background: #062c55; color: #fff; border-bottom-color: #d9a441; }
    .summary { display: flex; justify-content: space-between; gap: 10px; padding: 10px; background: #edf2f7; }
    .error { color: #991b1b; font-weight: 800; margin: 0; }
  `],
})
export class CollectPaymentDialogComponent {
  private readonly api = inject(BookingPaymentService);

  @Input() summary: PaymentSummary | null = null;
  @Output() close = new EventEmitter<void>();
  @Output() completed = new EventEmitter<CollectPaymentResponse>();

  paymentType: CollectPaymentRequest['paymentType'] = 'BalancePayment';
  paymentMethodId = 1;
  paymentMode: PaymentMode = 'Cash';
  paymentAmount = 0;
  transactionReference = '';
  remarks = '';
  errorMessage = '';

  get requiresReference() {
    return ['Card', 'UPI', 'BankTransfer', 'PaymentGateway'].includes(this.paymentMode);
  }

  submit() {
    if (!this.summary) return;
    if (this.requiresReference && !this.transactionReference.trim()) {
      this.errorMessage = 'Transaction reference is required for this payment mode.';
      return;
    }

    this.api.collectPayment(this.summary.bookingId, {
      paymentType: this.paymentType,
      paymentMethodId: this.paymentMethodId,
      paymentMode: this.paymentMode,
      paymentAmount: this.paymentAmount,
      currencyCode: this.summary.currencyCode,
      transactionReference: this.transactionReference,
      paidOnUtc: new Date().toISOString(),
      remarks: this.remarks,
      bookingRowVersion: this.summary.rowVersion,
    }).subscribe({
      next: result => this.completed.emit(result.data),
      error: error => this.errorMessage = apiMessage(error, 'Unable to collect payment.'),
    });
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: this.summary?.currencyCode || 'INR' }).format(value ?? 0);
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; errors?: Record<string, string[] | string> } };
  const errors = response.error?.errors ? Object.values(response.error.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || response.error?.message || fallback;
}
