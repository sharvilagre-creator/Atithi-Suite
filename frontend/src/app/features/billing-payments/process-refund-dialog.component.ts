import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { PaymentMode, ProcessRefundResponse, RefundDueBooking } from '../../core/models/booking-payment.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';

@Component({
  selector: 'app-process-refund-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="modal-backdrop">
      <article class="dialog">
        <header><h2>Process Refund</h2><button type="button" (click)="close.emit()">Close</button></header>
        @if (booking) {
          <form (ngSubmit)="submit()">
            <div class="summary"><span>{{ booking.bookingNumber }}</span><strong>{{ booking.guestName }}</strong><span>Refund Due {{ money(booking.refundDueAmount) }}</span></div>
            <label>Refund Method Id <input name="refundMethodId" type="number" min="1" [(ngModel)]="refundMethodId" /></label>
            <label>Payment Mode <select name="paymentMode" [(ngModel)]="paymentMode"><option>Cash</option><option>Card</option><option>UPI</option><option>BankTransfer</option><option>PaymentGateway</option></select></label>
            <label>Refund Amount <input name="refundAmount" type="number" min="0.01" step="0.01" [(ngModel)]="refundAmount" /></label>
            <label>Reference <input name="reference" [(ngModel)]="transactionReference" [required]="requiresReference" /></label>
            <label>Remarks <textarea name="remarks" [(ngModel)]="remarks"></textarea></label>
            @if (errorMessage) { <p class="error">{{ errorMessage }}</p> }
            <footer><button type="submit" class="primary-btn">Process Refund</button></footer>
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
export class ProcessRefundDialogComponent {
  private readonly api = inject(BookingPaymentService);

  @Input() booking: RefundDueBooking | null = null;
  @Output() close = new EventEmitter<void>();
  @Output() completed = new EventEmitter<ProcessRefundResponse>();

  refundMethodId = 1;
  paymentMode: PaymentMode = 'UPI';
  refundAmount = 0;
  transactionReference = '';
  remarks = '';
  errorMessage = '';

  get requiresReference() {
    return ['Card', 'UPI', 'BankTransfer', 'PaymentGateway'].includes(this.paymentMode);
  }

  submit() {
    if (!this.booking) return;
    if (this.refundAmount > this.booking.refundDueAmount) {
      this.errorMessage = 'Refund amount cannot exceed refund due amount.';
      return;
    }
    if (this.requiresReference && !this.transactionReference.trim()) {
      this.errorMessage = 'Transaction reference is required for this refund mode.';
      return;
    }

    this.api.processRefund(this.booking.bookingId, {
      refundMethodId: this.refundMethodId,
      paymentMode: this.paymentMode,
      refundAmount: this.refundAmount,
      currencyCode: 'INR',
      transactionReference: this.transactionReference,
      remarks: this.remarks,
      bookingRowVersion: this.booking.rowVersion,
    }).subscribe({
      next: result => this.completed.emit(result.data),
      error: error => this.errorMessage = apiMessage(error, 'Unable to process refund.'),
    });
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; errors?: Record<string, string[] | string> } };
  const errors = response.error?.errors ? Object.values(response.error.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || response.error?.message || fallback;
}
