import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, OnInit, Output, SimpleChanges, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { CollectPaymentRequest, CollectPaymentResponse, PaymentMode, PaymentSummary } from '../../core/models/booking-payment.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import type { PaymentMethodMaster } from '../../core/models/billing-promotions.model';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { TranslationService } from '../../core/services/translation.service';
import { CommonDrawerComponent } from '../../shared/components/common-drawer/common-drawer.component';

@Component({
  selector: 'app-collect-payment-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule, CommonDrawerComponent],
  template: `
    @if (presentation === 'drawer') {
      <app-common-drawer
        [open]="true"
        width="min(560px, calc(100vw - 66px))"
        [title]="t('billingPayments.collectPayment', 'Collect Payment')"
        [subtitle]="drawerSubtitle()"
        [layer]="drawerLayer"
        [primaryActionLabel]="t('billingPayments.collectPayment', 'Collect Payment')"
        [primaryActionDisabled]="submitDisabled()"
        [closeLabel]="t('frontOffice.common.close', 'Close')"
        (closed)="close.emit()"
        (primaryAction)="submit()"
      >
        <button drawer-actions type="button" (click)="close.emit()">{{ drawerCancelLabel || t('common.cancel', 'Cancel') }}</button>
        @if (summary) {
          <form class="payment-form payment-form--drawer" (ngSubmit)="submit()">
            <div class="summary">
              <div>
                <span>{{ t('frontOffice.common.booking', 'Booking') }}</span>
                <strong>{{ summary.bookingNumber }}</strong>
              </div>
              <div>
                <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
                <strong>{{ summary.guestName || '--' }}</strong>
              </div>
              <div class="summary-balance">
                <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
                <strong>{{ money(summary.balanceAmount) }}</strong>
              </div>
            </div>

            <label>{{ t('billingPayments.paymentTypeLabel', 'Payment Type') }} <select name="paymentType" [(ngModel)]="paymentType"><option value="Advance">{{ paymentTypeLabel('Advance') }}</option><option value="BookingPayment">{{ paymentTypeLabel('BookingPayment') }}</option><option value="BalancePayment">{{ paymentTypeLabel('BalancePayment') }}</option><option value="Deposit">{{ paymentTypeLabel('Deposit') }}</option><option value="Adjustment">{{ paymentTypeLabel('Adjustment') }}</option></select></label>
            <label>{{ t('frontOffice.common.paymentMethod', 'Payment Method') }} <select name="paymentMethodId" [(ngModel)]="paymentMethodId" (ngModelChange)="syncModeFromMethod()">
              @for (method of paymentMethods; track method.id) {
                <option [ngValue]="method.id">{{ paymentMethodLabel(method) }}</option>
              }
            </select></label>
            <label>{{ t('billingPayments.amount', 'Amount') }} <input name="amount" type="number" min="0.01" step="0.01" [(ngModel)]="paymentAmount" /></label>
            <label>{{ t('billingPayments.reference', 'Reference') }} <input name="reference" [(ngModel)]="transactionReference" [required]="requiresReference" /></label>
            <label>{{ t('billingPayments.remarks', 'Remarks') }} <textarea name="remarks" [(ngModel)]="remarks"></textarea></label>
            @if (errorMessage) { <p class="error">{{ errorMessage }}</p> }
          </form>
        }
      </app-common-drawer>
    } @else {
      <section class="modal-backdrop">
        <article class="dialog" role="dialog" aria-modal="true">
        <header><h2>{{ t('billingPayments.collectPayment', 'Collect Payment') }}</h2><button type="button" (click)="close.emit()">{{ t('frontOffice.common.close', 'Close') }}</button></header>
        @if (summary) {
          <form class="payment-form" (ngSubmit)="submit()">
            <div class="summary">
              <div>
                <span>{{ t('frontOffice.common.booking', 'Booking') }}</span>
                <strong>{{ summary.bookingNumber }}</strong>
              </div>
              <div>
                <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
                <strong>{{ summary.guestName || '--' }}</strong>
              </div>
              <div class="summary-balance">
                <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
                <strong>{{ money(summary.balanceAmount) }}</strong>
              </div>
            </div>
            <label>{{ t('billingPayments.paymentTypeLabel', 'Payment Type') }} <select name="paymentType" [(ngModel)]="paymentType"><option value="Advance">{{ paymentTypeLabel('Advance') }}</option><option value="BookingPayment">{{ paymentTypeLabel('BookingPayment') }}</option><option value="BalancePayment">{{ paymentTypeLabel('BalancePayment') }}</option><option value="Deposit">{{ paymentTypeLabel('Deposit') }}</option><option value="Adjustment">{{ paymentTypeLabel('Adjustment') }}</option></select></label>
            <label>{{ t('frontOffice.common.paymentMethod', 'Payment Method') }} <select name="paymentMethodId" [(ngModel)]="paymentMethodId" (ngModelChange)="syncModeFromMethod()">
              @for (method of paymentMethods; track method.id) {
                <option [ngValue]="method.id">{{ paymentMethodLabel(method) }}</option>
              }
            </select></label>
            <label>{{ t('billingPayments.amount', 'Amount') }} <input name="amount" type="number" min="0.01" step="0.01" [(ngModel)]="paymentAmount" /></label>
            <label>{{ t('billingPayments.reference', 'Reference') }} <input name="reference" [(ngModel)]="transactionReference" [required]="requiresReference" /></label>
            <label>{{ t('billingPayments.remarks', 'Remarks') }} <textarea name="remarks" [(ngModel)]="remarks"></textarea></label>
            @if (errorMessage) { <p class="error">{{ errorMessage }}</p> }
            <footer><button type="submit" class="primary-btn">{{ t('billingPayments.collectPayment', 'Collect Payment') }}</button></footer>
          </form>
        }
        </article>
      </section>
    }
  `,
  styles: [`
    .modal-backdrop { position: fixed; inset: 0; z-index: 40; display: grid; place-items: center; background: rgba(15, 23, 42, .45); padding: 16px; }
    .dialog { width: min(540px, 100%); background: #fff; border: 1px solid #b8c0c5; box-shadow: 0 22px 58px rgba(15, 23, 42, .24); }
    header, footer { display: flex; justify-content: space-between; gap: 10px; padding: 12px; border-bottom: 1px solid #bfc3c6; }
    footer { border-top: 1px solid #bfc3c6; border-bottom: 0; justify-content: flex-end; }
    .payment-form { display: grid; gap: 10px; padding: 12px; }
    .payment-form--drawer { gap: 12px; padding: 0; }
    h2 { margin: 0; font-size: 18px; color: #031c38; }
    label { display: grid; gap: 5px; color: #5d6b7d; font-size: 12px; font-weight: 800; }
    input, select, textarea { box-sizing: border-box; width: 100%; min-height: 36px; border: 1px solid #b8c0c5; border-radius: 7px; background: #fff; color: #005a8f; padding: 0 10px; font: inherit; }
    input:focus, select:focus, textarea:focus { border-color: #005a8f; outline: 2px solid rgba(0, 90, 143, 0.16); outline-offset: 1px; box-shadow: 0 0 0 1px rgba(0, 90, 143, 0.06); }
    textarea { min-height: 82px; padding-top: 8px; resize: vertical; }
    button { min-height: 34px; border: 0; border-bottom: 3px solid #8fa1b5; padding: 0 12px; font-weight: 800; cursor: pointer; background: #e8eef5; color: #23364d; }
    .primary-btn { background: #062c55; color: #fff; border-bottom-color: #d9a441; }
    .summary { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1.2fr); gap: 9px; border: 1px solid #b8c0c5; border-radius: 7px; background: #fff; padding: 10px; }
    .summary div { display: grid; gap: 3px; min-width: 0; }
    .summary span { overflow: hidden; color: #5d6b7d; font-size: 11px; font-weight: 800; text-overflow: ellipsis; white-space: nowrap; }
    .summary strong { overflow: hidden; color: #005a8f; font-size: 13px; font-weight: 850; text-overflow: ellipsis; white-space: nowrap; }
    .summary-balance { grid-column: 1 / -1; border-top: 1px solid #bfc3c6; padding-top: 8px; }
    .summary-balance strong { color: #005a8f; font-size: 16px; }
    .error { border: 1px solid #f3b8ad; border-radius: 7px; background: #fff3f0; color: #8a1f11; padding: 9px 11px; font-size: 12px; font-weight: 800; margin: 0; }
  `],
})
export class CollectPaymentDialogComponent implements OnInit, OnChanges {
  private readonly api = inject(BookingPaymentService);
  private readonly billingApi = inject(BillingPromotionsService);
  private readonly translations = inject(TranslationService);

  @Input() summary: PaymentSummary | null = null;
  @Input() presentation: 'modal' | 'drawer' = 'modal';
  @Input() defaultPaymentType: CollectPaymentRequest['paymentType'] = 'BalancePayment';
  @Input() defaultAmount: number | null = null;
  @Input() drawerLayer: 'default' | 'top' = 'default';
  @Input() drawerCancelLabel = '';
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
  submitting = false;

  get requiresReference() {
    const method = this.paymentMethods.find(item => item.id === Number(this.paymentMethodId));
    return Boolean(method?.requiresReferenceNumber) || ['Card', 'UPI', 'BankTransfer', 'PaymentGateway'].includes(this.paymentMode);
  }

  submitDisabled() {
    return this.submitting || !this.summary || Number(this.paymentAmount || 0) <= 0;
  }

  drawerSubtitle() {
    if (!this.summary) {
      return '';
    }

    return `${this.summary.bookingNumber} | ${this.summary.guestName || '--'} | ${this.money(this.summary.balanceAmount)} due`;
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
      this.paymentType = this.defaultPaymentType;
      this.paymentAmount = this.defaultAmount ?? this.summary.balanceAmount;
      this.transactionReference = '';
      this.remarks = '';
      this.errorMessage = '';
      this.submitting = false;
    }
  }

  syncModeFromMethod() {
    const method = this.paymentMethods.find(item => item.id === Number(this.paymentMethodId));
    if (!method) return;
    this.paymentMode = modeFromMethod(method);
  }

  submit() {
    if (!this.summary || this.submitting) return;
    this.syncModeFromMethod();
    if (Number(this.paymentAmount || 0) <= 0) {
      this.errorMessage = this.t('billingPayments.collectPayment.amountRequired', 'Payment amount must be greater than zero.');
      return;
    }
    if (this.requiresReference && !this.transactionReference.trim()) {
      this.errorMessage = this.t('billingPayments.collectPayment.referenceRequired', 'Transaction reference is required for this payment mode.');
      return;
    }

    this.submitting = true;
    this.errorMessage = '';
    this.api.collectPayment(this.summary.bookingId, {
      paymentType: this.paymentType,
      paymentMethodId: this.paymentMethodId,
      paymentMode: this.paymentMode,
      paymentAmount: this.paymentAmount,
      currencyCode: this.summary.currencyCode,
      transactionReference: this.transactionReference.trim(),
      paidOnUtc: new Date().toISOString(),
      languageCode: this.translations.activeLanguage(),
      remarks: this.remarks.trim(),
      bookingRowVersion: this.summary.rowVersion,
    }).subscribe({
      next: result => {
        this.submitting = false;
        this.completed.emit(result.data);
      },
      error: error => {
        this.submitting = false;
        this.errorMessage = apiMessage(error, this.t('billingPayments.collectPayment.error', 'Unable to collect payment.'));
      },
    });
  }

  money(value: number) {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: this.summary?.currencyCode || 'INR' }).format(value ?? 0);
  }

  paymentTypeLabel(value: string) {
    return this.t(`billingPayments.paymentType.${enumKey(value)}`, value);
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

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}

function dashKey(value: string) {
  return value.replace(/_/g, '-').replace(/([a-z0-9])([A-Z])/g, '$1-$2').toLowerCase();
}
