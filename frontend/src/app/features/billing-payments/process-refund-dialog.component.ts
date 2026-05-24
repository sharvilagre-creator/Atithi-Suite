import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, OnInit, Output, SimpleChanges, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { PaymentMode, ProcessRefundResponse, RefundDueBooking } from '../../core/models/booking-payment.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import type { PaymentMethodMaster } from '../../core/models/billing-promotions.model';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import { TranslationService } from '../../core/services/translation.service';

@Component({
  selector: 'app-process-refund-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="modal-backdrop">
      <article class="dialog">
        <header><h2>{{ t('billingPayments.processRefund', 'Process Refund') }}</h2><button type="button" (click)="close.emit()">{{ t('frontOffice.common.close', 'Close') }}</button></header>
        @if (booking) {
          <form (ngSubmit)="submit()">
            <div class="summary"><span>{{ booking.bookingNumber }}</span><strong>{{ booking.guestName }}</strong><span>{{ t('billingPayments.refundDueAmount', 'Refund Due {amount}', { amount: money(booking.refundDueAmount) }) }}</span></div>
            <label>{{ t('billingPayments.refundMethod', 'Refund Method') }} <select name="refundMethodId" [(ngModel)]="refundMethodId" (ngModelChange)="syncModeFromMethod()">
              @for (method of paymentMethods; track method.id) {
                <option [ngValue]="method.id">{{ paymentMethodLabel(method) }}</option>
              }
            </select></label>
            <label>{{ t('billingPayments.refundAmount', 'Refund Amount') }} <input name="refundAmount" type="number" min="0.01" step="0.01" [(ngModel)]="refundAmount" /></label>
            <label>{{ t('billingPayments.reference', 'Reference') }} <input name="reference" [(ngModel)]="transactionReference" [required]="requiresReference" /></label>
            <label>{{ t('billingPayments.remarks', 'Remarks') }} * <textarea name="remarks" required maxlength="500" [(ngModel)]="remarks"></textarea></label>
            @if (errorMessage) { <p class="error">{{ errorMessage }}</p> }
            <footer><button type="submit" class="primary-btn" [disabled]="!remarks.trim()">{{ t('billingPayments.processRefund', 'Process Refund') }}</button></footer>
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
export class ProcessRefundDialogComponent implements OnInit, OnChanges {
  private readonly api = inject(BookingPaymentService);
  private readonly gatewayApi = inject(PaymentGatewayService);
  private readonly billingApi = inject(BillingPromotionsService);
  private readonly translations = inject(TranslationService);

  @Input() booking: RefundDueBooking | null = null;
  @Output() close = new EventEmitter<void>();
  @Output() completed = new EventEmitter<ProcessRefundResponse>();

  paymentMethods: PaymentMethodMaster[] = [];
  refundMethodId = 1;
  paymentMode: PaymentMode = 'UPI';
  refundAmount = 0;
  transactionReference = '';
  remarks = '';
  errorMessage = '';

  get requiresReference() {
    return ['Card', 'UPI', 'BankTransfer'].includes(this.paymentMode);
  }

  ngOnInit() {
    this.billingApi.listPaymentMethods({ page: 1, size: 100, status: 'Active', sort: 'displayOrder:asc' }).subscribe({
      next: result => {
        this.paymentMethods = result.items ?? [];
        if (this.paymentMethods.length && !this.paymentMethods.some(method => method.id === this.refundMethodId)) {
          this.refundMethodId = this.paymentMethods[0].id;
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
    if (changes['booking'] && this.booking) {
      this.refundAmount = this.booking.refundDueAmount;
    }
  }

  syncModeFromMethod() {
    const method = this.paymentMethods.find(item => item.id === Number(this.refundMethodId));
    if (!method) return;
    this.paymentMode = modeFromMethod(method);
  }

  submit() {
    if (!this.booking) return;
    this.syncModeFromMethod();
    if (this.refundAmount > this.booking.refundDueAmount) {
      this.errorMessage = this.t('billingPayments.processRefund.amountExceeded', 'Refund amount cannot exceed refund due amount.');
      return;
    }
    if (this.requiresReference && !this.transactionReference.trim()) {
      this.errorMessage = this.t('billingPayments.processRefund.referenceRequired', 'Transaction reference is required for this refund mode.');
      return;
    }
    if (!this.remarks.trim()) {
      this.errorMessage = this.t('billingPayments.processRefund.reasonRequired', 'Refund reason is required.');
      return;
    }

    if (this.paymentMode === 'PaymentGateway') {
      this.gatewayApi.createRefund(this.booking.bookingId, {
        refundAmount: this.refundAmount,
        currencyCode: 'INR',
        refundReason: this.remarks.trim(),
        idempotencyKey: `refund-${this.booking.bookingId}-${Date.now()}`,
      }).subscribe({
        next: result => this.completed.emit({
          paymentId: result.data.bookingPaymentId ?? result.data.paymentGatewayRefundId,
          refundReceiptNumber: result.data.refundReceiptNumber ?? result.data.gatewayRefundId ?? '',
          bookingNumber: result.data.bookingNumber,
          refundDueAmount: result.data.refundDueAmount,
          paymentStatus: result.data.paymentStatus,
          rowVersion: this.booking?.rowVersion ?? '',
        }),
        error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.processRefund.error', 'Unable to process refund.')),
      });
      return;
    }

    this.api.processRefund(this.booking.bookingId, {
      refundMethodId: this.refundMethodId,
      paymentMode: this.paymentMode,
      refundAmount: this.refundAmount,
      currencyCode: 'INR',
      transactionReference: this.transactionReference,
      remarks: this.remarks.trim(),
      bookingRowVersion: this.booking.rowVersion,
    }).subscribe({
      next: result => this.completed.emit(result.data),
      error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.processRefund.error', 'Unable to process refund.')),
    });
  }

  money(value: number) {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  paymentMethodLabel(method: PaymentMethodMaster) {
    return this.t(`billingPayments.paymentMethod.${dashKey(method.paymentMethodCode)}`, method.paymentMethodName);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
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

function dashKey(value: string) {
  return value.replace(/_/g, '-').replace(/([a-z0-9])([A-Z])/g, '$1-$2').toLowerCase();
}
