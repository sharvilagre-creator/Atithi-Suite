import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { BookingOperationsDetail } from '../../core/models/booking-operations.model';
import type { CancellationQuoteResponse } from '../../core/models/booking-lifecycle.model';
import { BookingLifecycleService } from '../../core/services/booking-lifecycle.service';
import { TranslationService } from '../../core/services/translation.service';

@Component({
  selector: 'app-cancel-booking-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="modal-backdrop" role="presentation">
      <form class="modal-panel" (ngSubmit)="confirm()">
        <header>
          <h2>{{ t('frontOffice.bookingDetail.cancelBooking', 'Cancel Booking') }}</h2>
          <button type="button" class="icon-btn" (click)="close.emit()" [attr.aria-label]="t('frontOffice.common.close', 'Close')">x</button>
        </header>

        @if (booking) {
          <dl>
            <div><dt>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</dt><dd>{{ booking.booking.bookingNumber }}</dd></div>
            <div><dt>{{ t('frontOffice.common.guest', 'Guest') }}</dt><dd>{{ booking.booking.primaryGuestName || '--' }}</dd></div>
            <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ booking.booking.checkInDate }}</dd></div>
            <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ booking.booking.checkoutDate }}</dd></div>
            <div><dt>{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</dt><dd>{{ label(booking.booking.bookingStatus, 'booking') }}</dd></div>
            <div><dt>{{ t('payment.status', 'Payment Status') }}</dt><dd>{{ label(booking.booking.paymentStatus, 'payment') }}</dd></div>
            <div><dt>{{ t('frontOffice.common.paidAmount', 'Paid Amount') }}</dt><dd>{{ money(booking.booking.paidAmount) }}</dd></div>
          </dl>

          <label>
            <span>{{ t('frontOffice.lifecycle.cancellationReason', 'Cancellation Reason') }} *</span>
            <input [(ngModel)]="reason" name="reason" required maxlength="250" />
          </label>
          <label>
            <span>{{ t('frontOffice.common.remarks', 'Remarks') }}</span>
            <textarea [(ngModel)]="remarks" name="remarks" rows="3" maxlength="500"></textarea>
          </label>

          @if (quote) {
            <section class="quote-grid">
              <div><span>{{ t('frontOffice.common.cancellationPolicy', 'Cancellation Policy') }}</span><strong>{{ quote.policyName }}</strong></div>
              <div><span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span><strong>{{ money(quote.grandTotalAmount) }}</strong></div>
              <div><span>{{ t('frontOffice.common.paidAmount', 'Paid Amount') }}</span><strong>{{ money(quote.paidAmount) }}</strong></div>
              <div><span>{{ t('frontOffice.lifecycle.cancellationCharge', 'Cancellation Charge') }}</span><strong>{{ money(quote.cancellationCharge) }}</strong></div>
              <div><span>{{ t('frontOffice.noShowPending.refundDue', 'Refund Due') }}</span><strong>{{ money(quote.refundDueAmount) }}</strong></div>
              <div><span>{{ t('frontOffice.noShowPending.balanceToCollect', 'Balance to Collect') }}</span><strong>{{ money(quote.balanceToCollect) }}</strong></div>
              <div><span>{{ t('frontOffice.noShowPending.inventoryRelease', 'Inventory Release') }}</span><strong>{{ quote.inventoryWillBeReleased ? t('common.yes', 'Yes') : t('common.no', 'No') }}</strong></div>
            </section>
          }

          @if (message) {
            <p class="alert" [class.error]="isError">{{ message }}</p>
          }

          <footer>
            <button type="button" class="secondary-btn" (click)="preview()" [disabled]="loading || !reason.trim()">{{ t('frontOffice.noShowPending.previewCharges', 'Preview Charges') }}</button>
            <button type="submit" class="primary-btn" [disabled]="loading || !quote || !reason.trim()">{{ t('frontOffice.lifecycle.confirmCancellation', 'Confirm Cancellation') }}</button>
            <button type="button" class="secondary-btn" (click)="close.emit()">{{ t('frontOffice.common.close', 'Close') }}</button>
          </footer>
        }
      </form>
    </section>
  `,
  styles: [`
    .modal-backdrop { position: fixed; inset: 0; z-index: 50; display: grid; place-items: center; background: rgba(15, 23, 42, .42); padding: 18px; }
    .modal-panel { width: min(680px, 100%); max-height: 92vh; overflow: auto; background: #fff; border: 1px solid #cbd5e1; padding: 16px; display: grid; gap: 12px; }
    header, footer { display: flex; justify-content: space-between; gap: 8px; align-items: center; flex-wrap: wrap; }
    h2 { margin: 0; color: #031c38; font-size: 18px; text-transform: uppercase; }
    dl, .quote-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 8px; margin: 0; }
    dl div, .quote-grid div { border: 1px solid #e2e8f0; padding: 9px; }
    dt, span { color: #64748b; font-size: 12px; font-weight: 800; }
    dd, strong { margin: 2px 0 0; display: block; color: #0f172a; font-size: 14px; }
    label { display: grid; gap: 5px; color: #475569; font-size: 12px; font-weight: 800; }
    input, textarea { border: 1px solid #b7c2d0; padding: 9px 10px; font: inherit; }
    .primary-btn, .secondary-btn, .icon-btn { min-height: 34px; border: 0; border-bottom: 3px solid #d9a441; padding: 0 12px; font-weight: 800; cursor: pointer; }
    .primary-btn { background: #062c55; color: #fff; }
    .secondary-btn, .icon-btn { background: #e8eef5; color: #23364d; border-bottom-color: #8fa1b5; }
    .icon-btn { width: 34px; padding: 0; }
    button:disabled { opacity: .55; cursor: not-allowed; }
    .alert { margin: 0; border: 1px solid #bfdbfe; background: #eff6ff; color: #1e3a8a; padding: 10px; font-weight: 800; }
    .alert.error { border-color: #fecaca; background: #fef2f2; color: #991b1b; }
    @media (max-width: 620px) { dl, .quote-grid { grid-template-columns: 1fr; } }
  `],
})
export class CancelBookingDialogComponent {
  private readonly lifecycleApi = inject(BookingLifecycleService);
  private readonly translations = inject(TranslationService);

  @Input({ required: true }) booking: BookingOperationsDetail | null = null;
  @Output() close = new EventEmitter<void>();
  @Output() completed = new EventEmitter<void>();

  reason = '';
  remarks = '';
  quote: CancellationQuoteResponse | null = null;
  loading = false;
  message = '';
  isError = false;

  preview() {
    if (!this.booking || !this.reason.trim()) return;
    this.loading = true;
    this.message = '';
    this.lifecycleApi.cancellationQuote(this.booking.booking.bookingId, {
      cancellationReason: this.reason,
      cancelledOnUtc: new Date().toISOString(),
    }).subscribe({
      next: quote => {
        this.quote = quote;
        this.loading = false;
      },
      error: error => {
        this.showError(error, this.t('frontOffice.lifecycle.previewCancellationFailed', 'Unable to preview cancellation charges.'));
        this.loading = false;
      },
    });
  }

  confirm() {
    if (!this.booking || !this.quote || !this.reason.trim()) return;
    this.loading = true;
    this.message = '';
    this.lifecycleApi.cancel(this.booking.booking.bookingId, {
      rowVersion: this.quote.rowVersion || this.booking.booking.rowVersion,
      cancellationReason: this.reason,
      cancellationRemarks: this.remarks || null,
    }).subscribe({
      next: () => {
        this.loading = false;
        this.completed.emit();
      },
      error: error => {
        this.showError(error, this.t('frontOffice.lifecycle.cancelFailed', 'Unable to cancel booking.'));
        this.loading = false;
      },
    });
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  label(value?: string | null, group: 'booking' | 'payment' = 'booking') {
    if (!value) {
      return '--';
    }
    return this.t(`status.${group}.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private showError(error: unknown, fallback: string) {
    this.message = apiMessage(error, fallback);
    this.isError = true;
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}

function enumKey(value: string) {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase())
    .replace(/^./, char => char.toLowerCase());
}
