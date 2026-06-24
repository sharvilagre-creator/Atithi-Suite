import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { BookingOperationsListRow } from '../../core/models/booking-operations.model';
import type {
  BillingTo,
  CheckoutConfirmation,
  CheckoutReadiness,
  ConfirmCheckoutRequest,
  InvoicePreview,
  InvoicePreviewResponse,
  InvoiceType,
} from '../../core/models/checkout-invoice.model';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { TranslationService } from '../../core/services/translation.service';
import { CommonDrawerComponent } from '../../shared/components/common-drawer/common-drawer.component';

@Component({
  selector: 'app-booking-checkout-drawer',
  standalone: true,
  imports: [CommonModule, FormsModule, CommonDrawerComponent],
  template: `
    <app-common-drawer
      [open]="!!booking"
      width="min(880px, calc(100vw - 66px))"
      [title]="t('frontOffice.checkout.completeCheckout', 'Complete Checkout')"
      [subtitle]="drawerSubtitle()"
      [primaryActionLabel]="actionLoading && activeAction === 'checkout' ? t('frontOffice.checkout.confirmingShort', 'Confirming...') : t('frontOffice.checkout.confirmCheckout', 'Confirm Checkout')"
      [primaryActionDisabled]="isCheckoutDisabled()"
      [closeLabel]="t('frontOffice.common.close', 'Close')"
      (closed)="close.emit()"
      (primaryAction)="confirmCheckout()"
    >
      <button drawer-actions type="button" (click)="close.emit()">{{ t('common.cancel', 'Cancel') }}</button>
      <button drawer-actions type="button" [disabled]="loading || actionLoading" (click)="load()">{{ t('frontOffice.common.refresh', 'Refresh') }}</button>
      <button drawer-actions type="button" [disabled]="!booking" (click)="viewFolio.emit(booking!.bookingId)">{{ t('billingPayments.viewFolio', 'View Folio') }}</button>
      @if (hasPendingBalance()) {
        <button drawer-actions type="button" [disabled]="actionLoading" (click)="collectBalance.emit(booking!.bookingId)">{{ t('frontOffice.arrivals.collectBalance', 'Collect Balance') }}</button>
      }
      <button drawer-actions type="button" [disabled]="!booking" (click)="openFullCheckout.emit(booking!.bookingId)">{{ t('frontOffice.checkout.openFullCheckout', 'Open Full Checkout') }}</button>
      <button drawer-actions type="button" [disabled]="!canGeneratePreview()" (click)="generatePreview()">
        {{ activeAction === 'preview' ? t('frontOffice.checkout.generatingPreview', 'Generating...') : t('frontOffice.checkout.generatePreview', 'Generate Preview') }}
      </button>

      @if (loading) {
        <section class="drawer-status">{{ t('frontOffice.checkout.loadingDetails', 'Loading checkout details...') }}</section>
      } @else if (errorMessage && !readiness) {
        <section class="drawer-error">{{ errorMessage }}</section>
      } @else if (booking && readiness) {
        @if (errorMessage) {
          <section class="drawer-error">{{ errorMessage }}</section>
        }
        @if (successMessage) {
          <section class="drawer-success">{{ successMessage }}</section>
        }

        <section class="checkout-summary">
          <div>
            <span>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</span>
            <strong>{{ readiness.bookingNumber || booking.bookingNumber }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
            <strong>{{ booking.primaryGuestName || '--' }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.stay', 'Stay') }}</span>
            <strong>{{ readiness.summary.checkInDate }} - {{ readiness.summary.checkoutDate }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.room', 'Room') }}</span>
            <strong>{{ readiness.summary.roomNumbers || booking.roomNumberSummary || booking.roomSummary || '--' }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.checkout.folioStatus', 'Folio Status') }}</span>
            <strong>{{ label(readiness.summary.folioStatus, 'invoice') }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
            <strong [class.amount-due]="hasPendingBalance()">{{ money(readiness.summary.balanceAmount, readiness.summary.currencyCode) }}</strong>
          </div>
        </section>

        <section class="drawer-section">
          <header>
            <h3>{{ t('frontOffice.checkout.readiness', 'Checkout Readiness') }}</h3>
            <span [class.ready]="readiness.canCheckout">{{ readiness.canCheckout ? t('frontOffice.checkout.ready', 'Ready') : t('frontOffice.checkout.needsAttention', 'Needs attention') }}</span>
          </header>

          <section class="readiness-list">
            @for (item of readiness.checklist; track item.code) {
              <div [class.ready]="item.status === 'Ready' || item.status === 'Passed'">
                <strong>{{ item.label }}</strong>
                <span>{{ item.message || item.status }}</span>
              </div>
            }
          </section>

          @if (readiness.issues.length) {
            <section class="issue-list">
              @for (issue of readiness.issues; track issue.code) {
                <p>{{ issue.message }}</p>
              }
            </section>
          }
          @if (readiness.warnings.length) {
            <section class="warning-list">
              @for (warning of readiness.warnings; track warning.code) {
                <p>{{ warning.message }}</p>
              }
            </section>
          }
        </section>

        <section class="drawer-section">
          <header>
            <h3>{{ t('frontOffice.checkout.invoiceAndSettlement', 'Invoice & Settlement') }}</h3>
            <span>{{ preview ? t('frontOffice.checkout.previewReady', 'Preview ready') : t('frontOffice.checkout.previewRequired', 'Preview required') }}</span>
          </header>

          <section class="invoice-grid">
            <label class="drawer-field">
              <span>{{ t('frontOffice.checkout.invoiceType', 'Invoice Type') }}</span>
              <select [(ngModel)]="invoiceType" name="checkoutInvoiceType" (ngModelChange)="preview = null">
                <option value="TaxInvoice">{{ t('frontOffice.checkout.invoiceType.taxInvoice', 'Tax Invoice') }}</option>
                <option value="BillOfSupply">{{ t('frontOffice.checkout.invoiceType.billOfSupply', 'Bill of Supply') }}</option>
                <option value="Proforma">{{ t('frontOffice.checkout.invoiceType.proforma', 'Proforma') }}</option>
              </select>
            </label>
            <label class="drawer-field">
              <span>{{ t('frontOffice.checkout.billingTo.label', 'Billing To') }}</span>
              <select [(ngModel)]="billingTo" name="checkoutBillingTo" (ngModelChange)="preview = null">
                <option value="Guest">{{ t('frontOffice.checkout.billingTo.guest', 'Guest') }}</option>
                <option value="Corporate">{{ t('frontOffice.checkout.billingTo.corporate', 'Corporate') }}</option>
                <option value="TravelAgent">{{ t('frontOffice.checkout.billingTo.travelAgent', 'Travel Agent') }}</option>
                <option value="OTA">{{ t('frontOffice.checkout.billingTo.ota', 'OTA') }}</option>
              </select>
            </label>
            <label class="drawer-field">
              <span>{{ t('frontOffice.checkout.billingName', 'Billing Name') }}</span>
              <input [(ngModel)]="billingName" name="checkoutBillingName" (ngModelChange)="preview = null" />
            </label>
            <label class="drawer-field">
              <span>{{ t('frontOffice.checkout.billingPhone', 'Billing Phone') }}</span>
              <input [(ngModel)]="billingPhone" name="checkoutBillingPhone" (ngModelChange)="preview = null" />
            </label>
          </section>

          @if (preview) {
            <section class="preview-summary">
              <div>
                <span>{{ t('frontOffice.checkout.invoiceTotal', 'Invoice Total') }}</span>
                <strong>{{ money(preview.grandTotalAmount, preview.currencyCode) }}</strong>
              </div>
              <div>
                <span>{{ t('frontOffice.checkout.paidAmount', 'Paid') }}</span>
                <strong>{{ money(preview.paidAmount, preview.currencyCode) }}</strong>
              </div>
              <div>
                <span>{{ t('frontOffice.checkout.balanceAmount', 'Balance') }}</span>
                <strong [class.amount-due]="preview.balanceAmount > 0">{{ money(preview.balanceAmount, preview.currencyCode) }}</strong>
              </div>
              <div>
                <span>{{ t('frontOffice.checkout.lineItems', 'Line Items') }}</span>
                <strong>{{ preview.lines.length }}</strong>
              </div>
            </section>
          } @else {
            <section class="drawer-hint">{{ t('frontOffice.checkout.generatePreviewHint', 'Generate invoice preview to enable checkout.') }}</section>
          }
        </section>

        <section class="drawer-section">
          <header>
            <h3>{{ t('frontOffice.checkout.finalChecks', 'Final Checks') }}</h3>
          </header>

          @if (hasPendingBalance()) {
            <section class="balance-box">
              <div>
                <span>{{ t('frontOffice.common.pendingBalance', 'Pending Balance') }}</span>
                <strong>{{ money(readiness.summary.balanceAmount, readiness.summary.currencyCode) }}</strong>
              </div>
              <label class="checkbox-row">
                <input type="checkbox" [(ngModel)]="balanceAllowed" name="checkoutBalanceAllowed" (ngModelChange)="preview = null" />
                <span>{{ t('frontOffice.checkout.allowBalance', 'Allow checkout with balance') }}</span>
              </label>
              @if (balanceAllowed) {
                <label class="drawer-field">
                  <span>{{ t('frontOffice.checkout.balanceAllowedReason', 'Balance Allowed Reason') }}</span>
                  <textarea rows="2" [(ngModel)]="balanceAllowedReason" name="checkoutBalanceAllowedReason" [placeholder]="t('frontOffice.checkout.balanceReasonPlaceholder', 'Manager approval or reason')"></textarea>
                </label>
              }
            </section>
          }

          <label class="checkbox-row">
            <input type="checkbox" [(ngModel)]="roomKeysReturned" name="checkoutRoomKeysReturned" />
            <span>{{ t('frontOffice.checkout.roomKeysReturned', 'Room keys returned') }}</span>
          </label>
          <label class="checkbox-row">
            <input type="checkbox" [(ngModel)]="miniBarChecked" name="checkoutMiniBarChecked" />
            <span>{{ t('frontOffice.checkout.miniBarChecked', 'Mini bar / extra charges checked') }}</span>
          </label>
          <label class="checkbox-row">
            <input type="checkbox" [(ngModel)]="housekeepingNotified" name="checkoutHousekeepingNotified" />
            <span>{{ t('frontOffice.checkout.housekeepingNotified', 'Housekeeping notified for vacant dirty room') }}</span>
          </label>
          <label class="drawer-field">
            <span>{{ t('master.remarks', 'Remarks') }}</span>
            <textarea rows="3" [(ngModel)]="remarks" name="checkoutRemarks" [placeholder]="t('frontOffice.checkout.remarksPlaceholder', 'Checkout remarks')"></textarea>
          </label>
        </section>

        <section class="drawer-hint" [class.error]="!!checkoutActionHint()">
          {{ checkoutActionHint() || t('frontOffice.checkout.readyToConfirm', 'Preview generated. Ready to confirm checkout.') }}
        </section>
      }
    </app-common-drawer>
  `,
  styles: [`
    :host {
      color: #111;
      font: 12px Arial, Helvetica, sans-serif;
      letter-spacing: 0;
    }

    .drawer-status,
    .drawer-error,
    .drawer-success,
    .drawer-hint {
      padding: 10px 12px;
      border: 1px solid #c8d8e0;
      background: #fff;
      color: #324357;
      font-weight: 700;
    }

    .drawer-error,
    .drawer-hint.error {
      border-color: #e3b6b6;
      background: #fff5f5;
      color: #9f1d1d;
    }

    .drawer-success {
      border-color: #afd6b6;
      background: #f2fbf4;
      color: #1f6f33;
    }

    .checkout-summary,
    .invoice-grid,
    .preview-summary {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 8px;
      margin-bottom: 10px;
    }

    .invoice-grid {
      grid-template-columns: repeat(2, minmax(0, 1fr));
      margin-bottom: 0;
    }

    .checkout-summary div,
    .preview-summary div,
    .drawer-section {
      border: 1px solid #c8d8e0;
      background: #fff;
    }

    .checkout-summary div,
    .preview-summary div {
      display: grid;
      gap: 4px;
      min-height: 56px;
      padding: 8px 10px;
    }

    .checkout-summary span,
    .preview-summary span,
    .drawer-field span,
    .checkbox-row span,
    .balance-box span {
      color: #586b7c;
      font-size: 11px;
      font-weight: 700;
    }

    .checkout-summary strong,
    .preview-summary strong {
      min-width: 0;
      overflow: hidden;
      color: #102941;
      font-size: 13px;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .amount-due {
      color: #9f5a00 !important;
    }

    .drawer-section {
      display: grid;
      gap: 10px;
      margin-top: 10px;
      padding: 10px;
    }

    .drawer-section header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      padding-bottom: 8px;
      border-bottom: 1px solid #e3edf3;
    }

    .drawer-section h3 {
      margin: 0;
      color: #102941;
      font-size: 14px;
    }

    .drawer-section header span {
      color: #8a5a00;
      font-size: 11px;
      font-weight: 800;
    }

    .drawer-section header span.ready {
      color: #18703a;
    }

    .readiness-list {
      display: grid;
      gap: 6px;
    }

    .readiness-list div {
      display: flex;
      justify-content: space-between;
      gap: 10px;
      padding: 7px 8px;
      border: 1px solid #d7e3eb;
      background: #f9fbfd;
      color: #324357;
    }

    .readiness-list div.ready {
      border-color: #b9d9c4;
      background: #f4fbf5;
    }

    .readiness-list strong,
    .readiness-list span {
      min-width: 0;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .issue-list,
    .warning-list,
    .balance-box {
      display: grid;
      gap: 7px;
      padding: 8px;
      border: 1px solid #e3b6b6;
      background: #fff5f5;
      color: #9f1d1d;
      font-weight: 700;
    }

    .warning-list,
    .balance-box {
      border-color: #ead39e;
      background: #fff9ec;
      color: #7c5200;
    }

    .issue-list p,
    .warning-list p {
      margin: 0;
    }

    .drawer-field {
      display: grid;
      gap: 5px;
      min-width: 0;
    }

    .drawer-field input,
    .drawer-field select,
    .drawer-field textarea {
      width: 100%;
      box-sizing: border-box;
      border: 1px solid #bfcbd5;
      background: #fff;
      color: #111;
      font: inherit;
      padding: 7px 8px;
    }

    .drawer-field textarea {
      resize: vertical;
    }

    .checkbox-row {
      display: flex;
      align-items: center;
      gap: 8px;
    }

    .checkbox-row input {
      width: 16px;
      height: 16px;
      flex: 0 0 auto;
    }

    .balance-box div {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 10px;
    }

    @media (max-width: 900px) {
      .checkout-summary,
      .invoice-grid,
      .preview-summary {
        grid-template-columns: 1fr;
      }
    }
  `],
})
export class BookingCheckoutDrawerComponent implements OnChanges {
  private readonly checkoutApi = inject(CheckoutInvoiceService);
  private readonly translations = inject(TranslationService);

  @Input() booking: BookingOperationsListRow | null = null;

  @Output() close = new EventEmitter<void>();
  @Output() completed = new EventEmitter<CheckoutConfirmation>();
  @Output() collectBalance = new EventEmitter<string>();
  @Output() openFullCheckout = new EventEmitter<string>();
  @Output() viewFolio = new EventEmitter<string>();

  readiness: CheckoutReadiness | null = null;
  preview: InvoicePreview | null = null;
  invoiceType: InvoiceType = 'TaxInvoice';
  billingTo: BillingTo = 'Guest';
  billingName = '';
  billingPhone = '';
  billingEmail = '';
  footerText = this.t('frontOffice.checkout.defaultFooter', 'Thank you for staying with us.');
  roomKeysReturned = false;
  miniBarChecked = false;
  housekeepingNotified = true;
  balanceAllowed = false;
  balanceAllowedReason = '';
  remarks = '';
  loading = false;
  actionLoading = false;
  activeAction: 'preview' | 'checkout' | null = null;
  errorMessage = '';
  successMessage = '';

  ngOnChanges(changes: SimpleChanges): void {
    if ('booking' in changes) {
      this.reset();
      if (this.booking) {
        this.applyBookingDefaults();
        this.load();
      }
    }
  }

  load(): void {
    if (!this.booking) return;
    this.loading = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.preview = null;
    this.checkoutApi.readiness(this.booking.bookingId).subscribe({
      next: readiness => {
        this.readiness = readiness;
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.checkout.loadFailed', 'Unable to load checkout details.'));
        this.loading = false;
      },
    });
  }

  generatePreview(): void {
    if (!this.booking || !this.readiness || !this.canGeneratePreview()) return;
    this.actionLoading = true;
    this.activeAction = 'preview';
    this.errorMessage = '';
    this.successMessage = '';
    this.checkoutApi.invoicePreview(this.booking.bookingId, this.billingPayload()).subscribe({
      next: response => {
        this.applyPreviewRowVersions(response);
        this.preview = response.invoicePreview;
        this.successMessage = this.t('frontOffice.checkout.previewGenerated', 'Invoice preview generated.');
        this.actionLoading = false;
        this.activeAction = null;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.checkout.previewFailed', 'Unable to generate invoice preview.'));
        this.actionLoading = false;
        this.activeAction = null;
      },
    });
  }

  confirmCheckout(): void {
    if (!this.booking || !this.readiness || this.isCheckoutDisabled()) return;
    this.actionLoading = true;
    this.activeAction = 'checkout';
    this.errorMessage = '';
    this.successMessage = '';

    const request: ConfirmCheckoutRequest = {
      ...this.billingPayload(),
      bookingRowVersion: this.readiness.bookingRowVersion,
      folioRowVersion: this.readiness.folioRowVersion,
      roomKeysReturned: this.roomKeysReturned,
      miniBarChecked: this.miniBarChecked,
      housekeepingNotified: this.housekeepingNotified,
      balanceAllowed: this.balanceAllowed,
      balanceAllowedReason: this.balanceAllowedReason.trim() || null,
      remarks: this.remarks.trim() || null,
    };

    this.checkoutApi.confirmCheckout(this.booking.bookingId, request).subscribe({
      next: response => {
        this.actionLoading = false;
        this.activeAction = null;
        if (response.data) {
          this.completed.emit(response.data);
          return;
        }

        this.successMessage = response.message || this.t('frontOffice.checkout.completed', 'Checkout completed successfully.');
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.checkout.confirmFailed', 'Unable to confirm checkout.'));
        this.actionLoading = false;
        this.activeAction = null;
      },
    });
  }

  canGeneratePreview(): boolean {
    return Boolean(this.readiness && this.billingName.trim() && !this.actionLoading);
  }

  isCheckoutDisabled(): boolean {
    if (!this.readiness) return true;
    if (this.actionLoading || !this.preview) return true;
    if (!this.readiness.canCheckout || !this.billingName.trim()) return true;
    if (this.hasPendingBalance() && !this.balanceAllowed) return true;
    if (this.hasPendingBalance() && this.balanceAllowed && !this.balanceAllowedReason.trim()) return true;
    return false;
  }

  checkoutActionHint(): string {
    if (!this.readiness) return '';
    if (!this.readiness.canCheckout) {
      return this.readiness.issues[0]?.message || this.t('frontOffice.checkout.resolveIssues', 'Resolve checkout readiness issues before checkout.');
    }
    if (!this.billingName.trim()) return this.t('validation.billingNameRequired', 'Billing name is required.');
    if (this.hasPendingBalance() && !this.balanceAllowed) return this.t('frontOffice.checkout.collectBalanceHint', 'Collect balance or allow checkout with balance.');
    if (this.hasPendingBalance() && this.balanceAllowed && !this.balanceAllowedReason.trim()) return this.t('validation.balanceAllowedReasonRequired', 'Balance allowed reason is required.');
    if (!this.preview) return this.t('frontOffice.checkout.generatePreviewHint', 'Generate invoice preview to enable checkout.');
    return '';
  }

  hasPendingBalance(): boolean {
    return (this.readiness?.summary.balanceAmount ?? this.booking?.balanceAmount ?? 0) > 0;
  }

  drawerSubtitle(): string {
    if (!this.booking) return '';
    return `${this.booking.bookingNumber} | ${this.booking.primaryGuestName || '--'} | ${this.booking.checkoutDate}`;
  }

  money(value: number, currencyCode = 'INR'): string {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }

  label(value?: string | null, group: 'booking' | 'payment' | 'invoice' = 'booking'): string {
    if (!value) return '--';
    return this.t(`status.${group}.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  t(key: string, fallback: string, params?: Record<string, string | number>): string {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private billingPayload() {
    return {
      invoiceType: this.invoiceType,
      billingTo: this.billingTo,
      billingName: this.billingName.trim(),
      billingEmail: this.billingEmail.trim() || null,
      billingPhone: this.billingPhone.trim() || null,
      billingAddress: null,
      taxRegistrationNumber: null,
      placeOfSupply: null,
      invoiceDateUtc: new Date().toISOString(),
      languageCode: this.translations.activeLanguage(),
      notes: null,
      footerText: this.footerText.trim() || null,
    };
  }

  private applyPreviewRowVersions(response: InvoicePreviewResponse): void {
    if (!this.readiness) return;
    const bookingRowVersion = response.bookingRowVersion?.trim();
    const folioRowVersion = response.folioRowVersion?.trim();
    if (!bookingRowVersion && !folioRowVersion) return;

    this.readiness = {
      ...this.readiness,
      bookingRowVersion: bookingRowVersion || this.readiness.bookingRowVersion,
      folioRowVersion: folioRowVersion || this.readiness.folioRowVersion,
    };
  }

  private applyBookingDefaults(): void {
    if (!this.booking) return;
    this.billingName = this.booking.primaryGuestName || '';
    this.billingPhone = this.booking.mobileNumber || '';
    this.billingEmail = this.booking.email || '';
  }

  private reset(): void {
    this.readiness = null;
    this.preview = null;
    this.invoiceType = 'TaxInvoice';
    this.billingTo = 'Guest';
    this.billingName = '';
    this.billingPhone = '';
    this.billingEmail = '';
    this.footerText = this.t('frontOffice.checkout.defaultFooter', 'Thank you for staying with us.');
    this.roomKeysReturned = false;
    this.miniBarChecked = false;
    this.housekeepingNotified = true;
    this.balanceAllowed = false;
    this.balanceAllowedReason = '';
    this.remarks = '';
    this.loading = false;
    this.actionLoading = false;
    this.activeAction = null;
    this.errorMessage = '';
    this.successMessage = '';
  }
}

function apiMessage(error: unknown, fallback: string): string {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const errors = response.error?.errors ? Object.values(response.error.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || response.error?.message || response.error?.detail || response.error?.title || fallback;
}

function enumKey(value: string): string {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase())
    .replace(/^./, char => char.toLowerCase());
}
