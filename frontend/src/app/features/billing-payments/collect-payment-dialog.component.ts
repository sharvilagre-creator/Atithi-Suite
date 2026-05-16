import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, OnInit, Output, SimpleChanges, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CollectPaymentRequest, CollectPaymentResponse, PaymentMode, PaymentSummary } from '../../core/models/booking-payment.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import type { PaymentMethodMaster } from '../../core/models/billing-promotions.model';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';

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
            <label>Payment Method <select name="paymentMethodId" [(ngModel)]="paymentMethodId" (ngModelChange)="syncModeFromMethod()">
              @for (method of paymentMethods; track method.id) {
                <option [ngValue]="method.id">{{ method.paymentMethodName }}</option>
              }
            </select></label>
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
export class CollectPaymentDialogComponent implements OnInit, OnChanges {
  private readonly api = inject(BookingPaymentService);
  private readonly billingApi = inject(BillingPromotionsService);

  @Input() summary: PaymentSummary | null = null;
  @Output() close = new EventEmitter<void>();
  @Output() completed = new EventEmitter<CollectPaymentResponse>();

  paymentMethods: PaymentMethodMaster[] = [];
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

  ngOnInit() {
    this.billingApi.listPaymentMethods({ page: 1, size: 100, status: 'Active', sort: 'displayOrder:asc' }).subscribe({
      next: result => {
        this.paymentMethods = result.items ?? [];
        if (this.paymentMethods.length && !this.paymentMethods.some(method => method.id === this.paymentMethodId)) {
          this.paymentMethodId = this.paymentMethods[0].id;
        }
        this.syncModeFromMethod();
      },
      error: () => {
        this.paymentMethods = [
          { id: 1, paymentMethodCode: 'CASH', paymentMethodName: 'Cash', requiresReferenceNumber: false, isOnline: false, displayOrder: 1, status: 'Active' },
          { id: 2, paymentMethodCode: 'CARD', paymentMethodName: 'Card', requiresReferenceNumber: true, isOnline: false, displayOrder: 2, status: 'Active' },
          { id: 3, paymentMethodCode: 'UPI', paymentMethodName: 'UPI', requiresReferenceNumber: true, isOnline: true, displayOrder: 3, status: 'Active' },
        ];
        this.syncModeFromMethod();
      },
    });
  }

  ngOnChanges(changes: SimpleChanges) {
    if (changes['summary'] && this.summary) {
      this.paymentAmount = this.summary.balanceAmount;
    }
  }

  syncModeFromMethod() {
    const method = this.paymentMethods.find(item => item.id === Number(this.paymentMethodId));
    if (!method) return;
    this.paymentMode = modeFromMethod(method);
  }

  submit() {
    if (!this.summary) return;
    this.syncModeFromMethod();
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

function modeFromMethod(method: PaymentMethodMaster): PaymentMode {
  const code = method.paymentMethodCode.toUpperCase();
  const name = method.paymentMethodName.toUpperCase();
  if (code.includes('UPI') || name.includes('UPI')) return 'UPI';
  if (code.includes('CARD') || name.includes('CARD')) return 'Card';
  if (code.includes('BANK') || code.includes('NETBANK') || name.includes('BANK')) return 'BankTransfer';
  if (code.includes('GATEWAY') || name.includes('GATEWAY')) return 'PaymentGateway';
  return 'Cash';
}
