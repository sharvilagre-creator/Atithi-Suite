import { CommonModule } from '@angular/common';
import { Component, ElementRef, OnInit, ViewChild, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import type {
  BillingTo,
  CheckoutConfirmation,
  CheckoutReadiness,
  ConfirmCheckoutRequest,
  InvoicePreview,
  InvoicePreviewResponse,
  InvoiceType,
} from '../../core/models/checkout-invoice.model';
import type { BookingPaymentHistoryItem, PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { GuestFolioDetail } from '../../core/models/guest-folio.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';

@Component({
  selector: 'app-checkout-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    AmenityEmptyStateComponent,
    CollectPaymentDialogComponent,
    PaymentReceiptDialogComponent,
    PmsScreenLoaderComponent,
  ],
  template: `
    <section class="amenity-panel checkout-panel">
      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (!readiness) {
        @if (errorMessage) {
          <section class="checkout-alert error">{{ errorMessage }}</section>
        }
        <app-amenity-empty-state [title]="t('frontOffice.checkout.unavailable', 'Checkout unavailable')" [message]="t('frontOffice.checkout.unavailableMessage', 'Open checkout from Departures or an in-house guest record.')" />
      } @else {
        <section class="checkout-top">
          @if (errorMessage) {
            <section class="checkout-alert error">{{ errorMessage }}</section>
          }
          @if (successMessage) {
            <section class="checkout-alert success">{{ successMessage }}</section>
          }

          <header class="checkout-header">
            <section>
              <h1>{{ t('frontOffice.checkout.title', 'Checkout') }}: {{ readiness.bookingNumber }}</h1>
              <p>{{ folio?.guestName || t('frontOffice.common.guest', 'Guest') }} | {{ readiness.summary.roomNumbers || t('frontOffice.checkout.noRoom', 'No room') }} | {{ label(readiness.summary.bookingStatus, 'booking') }}</p>
            </section>
            <section class="header-actions">
              <a class="amenity-primary-button" [routerLink]="['/admin/front-office/departures']">{{ t('frontOffice.departures.title', 'Departures') }}</a>
              <button type="button" class="amenity-primary-button" (click)="refresh()" [disabled]="actionLoading">{{ t('frontOffice.checkout.refreshFolio', 'Refresh Folio') }}</button>
              @if (completed) {
                <button type="button" class="amenity-primary-button" (click)="openInvoice()">{{ t('frontOffice.checkout.printInvoice', 'Print Invoice') }}</button>
              }
            </section>
          </header>

          <section class="summary-strip">
            <div><span>{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</span><strong>{{ label(readiness.summary.bookingStatus, 'booking') }}</strong></div>
            <div><span>{{ t('frontOffice.checkout.folioStatus', 'Folio Status') }}</span><strong>{{ label(readiness.summary.folioStatus, 'invoice') }}</strong></div>
            <div><span>{{ t('payment.status', 'Payment Status') }}</span><strong>{{ label(readiness.summary.paymentStatus, 'payment') }}</strong></div>
            <div><span>{{ t('frontOffice.checkout.checkoutDate', 'Checkout Date') }}</span><strong>{{ readiness.summary.checkoutDate | date: 'mediumDate' }}</strong></div>
            <div><span>{{ t('frontOffice.checkout.actualCheckout', 'Actual Checkout') }}</span><strong>{{ actualCheckoutOnUtc | date: 'short' }}</strong></div>
            <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong [class.amount-due]="readiness.summary.balanceAmount > 0">{{ money(readiness.summary.balanceAmount, readiness.summary.currencyCode) }}</strong></div>
          </section>
        </section>

        <section class="checkout-scroll">
          @if (isEarlyCheckout(readiness)) {
            <section class="checkout-alert warn">{{ t('frontOffice.checkout.earlyCheckoutWarning', 'Early checkout detected. Review charges before confirming checkout.') }}</section>
          }
          @if (isLateCheckout(readiness)) {
            <section class="checkout-alert warn">{{ t('frontOffice.checkout.lateCheckoutWarning', 'Late checkout detected. Post late checkout charges before confirming checkout.') }}</section>
          }

        <section class="checkout-workspace">
          <section class="checkout-column">
            <article class="checkout-section">
              <h2>{{ t('frontOffice.walkIn.bookingSummary', 'Booking Summary') }}</h2>
              <dl>
                <div><dt>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</dt><dd>{{ readiness.bookingNumber }}</dd></div>
                <div><dt>{{ t('frontOffice.common.guest', 'Guest') }}</dt><dd>{{ folio?.guestName || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.mobile', 'Mobile') }}</dt><dd>{{ folio?.mobileNumber || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ readiness.summary.checkInDate | date: 'mediumDate' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ readiness.summary.checkoutDate | date: 'mediumDate' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ nightsText() }}</dd></div>
              </dl>
            </article>

            <article class="checkout-section">
              <h2>{{ t('frontOffice.checkout.roomStayDetails', 'Room & Stay Details') }}</h2>
              <dl>
                <div><dt>{{ t('frontOffice.common.room', 'Room') }}</dt><dd>{{ readiness.summary.roomNumbers || '--' }}</dd></div>
                <div><dt>{{ t('roomMaster.roomType', 'Room Type') }}</dt><dd>{{ readiness.summary.roomTypeNames || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.checkout.assignment', 'Assignment') }}</dt><dd>{{ label('CheckedIn', 'booking') }}</dd></div>
                <div><dt>{{ t('frontOffice.checkout.occupancyAfterCheckout', 'Occupancy After Checkout') }}</dt><dd>{{ label('Vacant', 'room') }}</dd></div>
                <div><dt>{{ t('frontOffice.checkout.housekeepingAfterCheckout', 'Housekeeping After Checkout') }}</dt><dd>{{ label('Dirty', 'room') }}</dd></div>
              </dl>
            </article>

            <article class="checkout-section">
              <h2>{{ t('frontOffice.checkout.folioSummary', 'Folio Summary') }}</h2>
              <section class="amount-grid">
                <div><span>{{ t('frontOffice.common.roomCharges', 'Room Charges') }}</span><strong>{{ money(readiness.summary.roomCharges, readiness.summary.currencyCode) }}</strong></div>
                <div><span>{{ t('frontOffice.checkout.extraCharges', 'Extra Charges') }}</span><strong>{{ money(readiness.summary.extraCharges, readiness.summary.currencyCode) }}</strong></div>
                <div><span>{{ t('frontOffice.common.tax', 'Tax') }}</span><strong>{{ money(readiness.summary.taxAmount, readiness.summary.currencyCode) }}</strong></div>
                <div><span>{{ t('frontOffice.common.discount', 'Discount') }}</span><strong>{{ money(readiness.summary.discountAmount, readiness.summary.currencyCode) }}</strong></div>
                <div><span>{{ t('frontOffice.checkout.totalCharges', 'Total Charges') }}</span><strong>{{ money(readiness.summary.totalCharges, readiness.summary.currencyCode) }}</strong></div>
                <div><span>{{ t('frontOffice.bookingDetail.tab.payments', 'Payments') }}</span><strong>{{ money(readiness.summary.paidAmount, readiness.summary.currencyCode) }}</strong></div>
                <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong [class.amount-due]="readiness.summary.balanceAmount > 0">{{ money(readiness.summary.balanceAmount, readiness.summary.currencyCode) }}</strong></div>
              </section>
              <footer class="section-actions">
                <a class="amenity-row-action" [routerLink]="['/admin/billing/folios', bookingId]">{{ t('frontOffice.inHouse.viewFolio', 'View Folio') }}</a>
                <a class="amenity-row-action" [routerLink]="['/admin/billing/post-charges']" [queryParams]="{ bookingId: bookingId }">{{ t('frontOffice.inHouse.postCharge', 'Post Extra Charge') }}</a>
                <button type="button" class="amenity-row-action" (click)="collectPayment()">{{ t('frontOffice.inHouse.collectPayment', 'Collect Payment') }}</button>
              </footer>
            </article>

            <article class="checkout-section">
              <h2>{{ t('frontOffice.bookingDetail.tab.payments', 'Payments') }}</h2>
              <section class="mini-table-scroll">
                <table class="amenity-grid mini-grid">
                  <thead><tr><th>{{ t('frontOffice.common.receipt', 'Receipt') }}</th><th>{{ t('frontOffice.common.type', 'Type') }}</th><th>{{ t('frontOffice.common.method', 'Method') }}</th><th>{{ t('frontOffice.common.direction', 'Direction') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th><th>{{ t('frontOffice.common.amount', 'Amount') }}</th></tr></thead>
                  <tbody>
                    @for (payment of payments; track payment.paymentId) {
                      <tr>
                        <td>{{ payment.receiptNumber || '-' }}</td>
                        <td>{{ paymentTypeLabel(payment.paymentType) }}</td>
                        <td>{{ payment.paymentMethodName || payment.paymentMode }}</td>
                        <td>{{ paymentDirectionLabel(payment.paymentDirection) }}</td>
                        <td>{{ label(payment.paymentStatus, 'payment') }}</td>
                        <td>{{ money(payment.paymentAmount, payment.currencyCode) }}</td>
                      </tr>
                    }
                    @if (!payments.length) {
                      <tr><td colspan="6">{{ t('frontOffice.checkout.noPayments', 'No payments recorded.') }}</td></tr>
                    }
                  </tbody>
                </table>
              </section>
            </article>
          </section>

          <section class="checkout-column">
            <article class="checkout-section">
              <h2>{{ t('frontOffice.checkout.invoiceDetails', 'Invoice Details') }}</h2>
              <form class="invoice-form">
                <label class="amenity-field">
                  <span>{{ t('frontOffice.checkout.invoiceType', 'Invoice Type') }} *</span>
                  <select class="amenity-select" name="invoiceType" [(ngModel)]="invoiceType">
                    <option value="TaxInvoice">{{ invoiceTypeLabel('TaxInvoice') }}</option>
                    <option value="BillOfSupply">{{ invoiceTypeLabel('BillOfSupply') }}</option>
                    <option value="Proforma">{{ invoiceTypeLabel('Proforma') }}</option>
                  </select>
                </label>
                <label class="amenity-field">
                  <span>{{ t('frontOffice.checkout.billingTo', 'Billing To') }} *</span>
                  <select class="amenity-select" name="billingTo" [(ngModel)]="billingTo">
                    <option value="Guest">{{ billingToLabel('Guest') }}</option>
                    <option value="Corporate">{{ billingToLabel('Corporate') }}</option>
                    <option value="TravelAgent">{{ billingToLabel('TravelAgent') }}</option>
                    <option value="OTA">{{ billingToLabel('OTA') }}</option>
                    <option value="Company">{{ billingToLabel('Company') }}</option>
                  </select>
                </label>
                <label class="amenity-field">
                  <span>{{ t('frontOffice.checkout.invoiceDate', 'Invoice Date') }}</span>
                  <input class="amenity-input" name="invoiceDateLocal" type="datetime-local" [(ngModel)]="invoiceDateLocal" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('frontOffice.common.billingName', 'Billing Name') }} *</span>
                  <input class="amenity-input" name="billingName" [(ngModel)]="billingName" required />
                </label>
                <label class="amenity-field">
                  <span>{{ t('frontOffice.checkout.billingEmail', 'Billing Email') }}</span>
                  <input class="amenity-input" name="billingEmail" type="email" [(ngModel)]="billingEmail" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('frontOffice.checkout.billingPhone', 'Billing Phone') }}</span>
                  <input class="amenity-input" name="billingPhone" [(ngModel)]="billingPhone" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('frontOffice.checkout.taxRegistrationNo', 'Tax Registration No.') }}</span>
                  <input class="amenity-input" name="taxRegistrationNumber" [(ngModel)]="taxRegistrationNumber" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('frontOffice.checkout.placeOfSupply', 'Place of Supply') }}</span>
                  <input class="amenity-input" name="placeOfSupply" [(ngModel)]="placeOfSupply" />
                </label>
                <label class="amenity-field span-2">
                  <span>{{ t('frontOffice.common.billingAddress', 'Billing Address') }}</span>
                  <textarea class="amenity-input" name="billingAddress" rows="3" [(ngModel)]="billingAddress"></textarea>
                </label>
                <label class="amenity-field span-2">
                  <span>{{ t('frontOffice.checkout.invoiceNotes', 'Invoice Notes') }}</span>
                  <textarea class="amenity-input" name="notes" rows="2" [(ngModel)]="notes"></textarea>
                </label>
              </form>
            </article>

            <article class="checkout-section">
              <h2>{{ t('frontOffice.checkout.readiness', 'Checkout Readiness') }}</h2>
              <ul class="checklist">
                @for (item of readiness.checklist; track item.code) {
                  <li [class.done]="item.status === 'Passed'" [class.blocked]="item.status === 'Failed'">
                    <span>{{ item.status === 'Passed' ? 'OK' : item.status === 'Failed' ? '!' : '-' }}</span>
                    <strong>{{ item.label }}</strong>
                    @if (item.message) { <small>{{ item.message }}</small> }
                  </li>
                }
              </ul>
              @if (readiness.issues.length) {
                <section class="issue-list">
                  @for (issue of readiness.issues; track issue.code) {
                    <p>{{ issue.message }}</p>
                  }
                </section>
              }
              @if (readiness.warnings.length) {
                <section class="issue-list warn-list">
                  @for (warning of readiness.warnings; track warning.code) {
                    <p>{{ warning.message }}</p>
                  }
                </section>
              }
            </article>

            <article class="checkout-section">
              <h2>{{ t('frontOffice.checkout.finalConfirmation', 'Final Confirmation') }}</h2>
              <label class="check-row"><input type="checkbox" name="roomKeysReturned" [(ngModel)]="roomKeysReturned" /> {{ t('frontOffice.checkout.roomKeyReturned', 'Room key returned') }}</label>
              <label class="check-row"><input type="checkbox" name="miniBarChecked" [(ngModel)]="miniBarChecked" /> {{ t('frontOffice.checkout.miniBarChecked', 'Mini bar checked') }}</label>
              <label class="check-row"><input type="checkbox" name="housekeepingNotified" [(ngModel)]="housekeepingNotified" /> {{ t('frontOffice.checkout.housekeepingNotified', 'Housekeeping notified') }}</label>
              @if (readiness.summary.balanceAmount > 0) {
                <label class="check-row"><input type="checkbox" name="balanceAllowed" [(ngModel)]="balanceAllowed" /> {{ t('frontOffice.checkout.allowBalance', 'Allow checkout with balance') }}</label>
                <label class="amenity-field">
                  <span>{{ t('frontOffice.arrivals.balanceAllowedReason', 'Balance Allowed Reason') }}</span>
                  <textarea class="amenity-input" name="balanceAllowedReason" rows="2" [(ngModel)]="balanceAllowedReason"></textarea>
                </label>
              }
              <label class="amenity-field">
                <span>{{ t('frontOffice.common.remarks', 'Remarks') }}</span>
                <textarea class="amenity-input" name="remarks" rows="2" [(ngModel)]="remarks"></textarea>
              </label>
            </article>
          </section>
        </section>

        </section>

        <footer class="checkout-action-bar">
          <section class="checkout-action-context">
            <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
            <strong [class.amount-due]="readiness.summary.balanceAmount > 0">{{ money(readiness.summary.balanceAmount, readiness.summary.currencyCode) }}</strong>
            <small [class.error]="errorMessage" [class.success]="preview && !errorMessage">{{ checkoutActionHint(readiness) }}</small>
          </section>
          <section class="final-actions">
            <button
              type="button"
              class="amenity-primary-button preview-action"
              (click)="generatePreview()"
              [disabled]="actionLoading || !billingName.trim()"
              [title]="billingName.trim() ? t('frontOffice.checkout.generatePreviewTitle', 'Generate and show invoice preview') : t('validation.billingNameRequired', 'Billing name is required')">
              {{ activeAction === 'preview' ? t('frontOffice.checkout.generatingPreviewShort', 'Generating Preview...') : t('frontOffice.checkout.generatePreview', 'Generate Invoice Preview') }}
            </button>
            <button
              type="button"
              class="amenity-primary-button confirm"
              (click)="confirmCheckout()"
              [disabled]="isCheckoutDisabled(readiness)"
              [title]="checkoutActionHint(readiness)">
              {{ activeAction === 'checkout' ? t('frontOffice.checkout.confirmingShort', 'Confirming...') : t('frontOffice.checkout.confirmCheckout', 'Confirm Checkout') }}
            </button>
          </section>
        </footer>

        @if (preview && previewOpen) {
          <section class="modal-backdrop invoice-preview-backdrop">
            <article #invoicePreviewSection class="dialog invoice-preview-dialog" role="dialog" aria-modal="true" aria-labelledby="invoicePreviewTitle" tabindex="-1">
              <header class="preview-header">
                <section>
                  <h2 id="invoicePreviewTitle">{{ t('frontOffice.checkout.invoicePreview', 'Invoice Preview') }}</h2>
                  <p>{{ docLabel('invoiceNumber', 'Invoice No') }}: {{ preview.invoiceNumber || t('frontOffice.checkout.generatedOnConfirmation', 'Generated on confirmation') }} | {{ preview.invoiceDateUtc | date: 'medium' }}</p>
                </section>
                <section class="preview-header-actions">
                  <strong>{{ money(preview.grandTotalAmount, preview.currencyCode) }}</strong>
                  <button type="button" class="preview-close" [attr.aria-label]="t('frontOffice.checkout.closePreview', 'Close invoice preview')" (click)="closePreview()">&times;</button>
                </section>
              </header>
              <section class="invoice-preview-body">
                <section class="bill-to">
                  <div><span>{{ docLabel('billingTo', 'Bill To') }}</span><strong>{{ preview.billingName }}</strong><small>{{ preview.billingAddress || t('frontOffice.checkout.noAddress', 'No address') }}</small></div>
                  <div><span>{{ t('frontOffice.checkout.taxNo', 'Tax No.') }}</span><strong>{{ preview.taxRegistrationNumber || '-' }}</strong><small>{{ preview.placeOfSupply || '-' }}</small></div>
                </section>
                <section class="mini-table-scroll">
                  <table class="amenity-grid invoice-line-grid">
                    <thead><tr><th>{{ t('frontOffice.common.date', 'Date') }}</th><th>{{ docLabel('lineDescription', 'Description') }}</th><th>{{ docLabel('quantity', 'Qty') }}</th><th>{{ docLabel('unitAmount', 'Rate') }}</th><th>{{ docLabel('taxAmount', 'Tax') }}</th><th>{{ docLabel('netAmount', 'Total') }}</th></tr></thead>
                    <tbody>
                      @for (line of preview.lines; track line.displayOrder) {
                        <tr>
                          <td>{{ line.serviceDate | date: 'mediumDate' }}</td>
                          <td>{{ line.description }}</td>
                          <td>{{ line.quantity }}</td>
                          <td>{{ money(line.unitAmount, preview.currencyCode) }}</td>
                          <td>{{ money(line.taxAmount, preview.currencyCode) }}</td>
                          <td>{{ money(line.netAmount, preview.currencyCode) }}</td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </section>
              </section>
              <footer class="invoice-preview-footer" [attr.aria-label]="t('frontOffice.checkout.invoiceTotalsActions', 'Invoice totals and checkout actions')">
                <section class="preview-footer-actions">
                  <button type="button" class="amenity-row-action" (click)="closePreview()">{{ t('frontOffice.checkout.backToCheckout', 'Back to Checkout') }}</button>
                  <button
                    type="button"
                    class="amenity-primary-button confirm"
                    (click)="confirmCheckout()"
                    [disabled]="isCheckoutDisabled(readiness)"
                    [title]="checkoutActionHint(readiness)">
                    {{ activeAction === 'checkout' ? t('frontOffice.checkout.confirmingShort', 'Confirming...') : t('frontOffice.checkout.confirmCheckout', 'Confirm Checkout') }}
                  </button>
                </section>
                <section class="total-lines">
                  <div><span>{{ docLabel('subTotalAmount', 'Subtotal') }}</span><strong>{{ money(preview.subTotalAmount, preview.currencyCode) }}</strong></div>
                  <div><span>{{ docLabel('discountAmount', 'Discount') }}</span><strong>{{ money(preview.discountAmount, preview.currencyCode) }}</strong></div>
                  <div><span>{{ docLabel('taxAmount', 'Tax') }}</span><strong>{{ money(preview.taxAmount, preview.currencyCode) }}</strong></div>
                  <div><span>{{ docLabel('roundOffAmount', 'Round Off') }}</span><strong>{{ money(preview.roundOffAmount, preview.currencyCode) }}</strong></div>
                  <div class="grand-total"><span>{{ docLabel('grandTotalAmount', 'Grand Total') }}</span><strong>{{ money(preview.grandTotalAmount, preview.currencyCode) }}</strong></div>
                  <div><span>{{ docLabel('paidAmount', 'Paid') }}</span><strong>{{ money(preview.paidAmount, preview.currencyCode) }}</strong></div>
                  <div><span>{{ docLabel('balanceAmount', 'Balance') }}</span><strong [class.amount-due]="preview.balanceAmount > 0">{{ money(preview.balanceAmount, preview.currencyCode) }}</strong></div>
                </section>
              </footer>
            </article>
          </section>
        }
      }

      @if (selectedSummary) {
        <app-collect-payment-dialog
          [summary]="selectedSummary"
          (close)="selectedSummary = null"
          (completed)="paymentCompleted($event.paymentId)">
        </app-collect-payment-dialog>
      }

      @if (receipt) {
        <app-payment-receipt-dialog [receipt]="receipt" (close)="receipt = null"></app-payment-receipt-dialog>
      }
    </section>
  `,
  styles: [`
    :host { display: block; width: 100%; min-width: 0; height: calc(100vh - 60px); min-height: 0; overflow: hidden; }
    .checkout-panel { display: grid; position: relative; isolation: isolate; grid-template-rows: auto minmax(0, 1fr) auto; align-content: stretch; gap: 10px; height: 100%; min-height: 0; padding: 0 10px 8px; border: 1px solid #d7d7d7; background: #e0e0e0; color: #000; font-family: Raleway, Arial, sans-serif; overflow: hidden; }
    .checkout-top { display: grid; gap: 10px; min-height: 0; background: #e0e0e0; }
    .checkout-scroll { position: relative; z-index: 1; display: grid; align-content: start; gap: 14px; min-height: 0; padding: 0 0 12px; overflow-x: hidden; overflow-y: auto; scrollbar-gutter: stable; }
    .checkout-action-bar { position: relative; z-index: 30; display: flex; align-items: center; justify-content: space-between; gap: 12px; min-height: 72px; padding: 14px 12px; border: 1px solid #b8c4d2; border-bottom: 3px solid #b98422; background: #f8fafc; box-shadow: 0 -3px 8px rgba(15, 23, 42, .12); pointer-events: auto; }
    .checkout-action-context { display: grid; gap: 2px; min-width: 260px; }
    .checkout-action-context small { color: #475569; font-size: 12px; font-weight: 700; }
    .checkout-action-context small.error { color: #991b1b; }
    .checkout-action-context small.success { color: #166534; }
    .checkout-header, .preview-header, .final-actions, .section-actions { display: flex; justify-content: space-between; align-items: center; gap: 12px; }
    .modal-backdrop.invoice-preview-backdrop { position: fixed; inset: 0; z-index: 45; display: grid; place-items: center; padding: 16px; background: rgba(15, 23, 42, .45); }
    .invoice-preview-dialog { display: grid; grid-template-rows: auto minmax(0, 1fr) auto; width: min(1180px, calc(100vw - 32px)); max-height: min(780px, calc(100vh - 32px)); overflow: hidden; border: 1px solid #cbd5e1; background: #fff; box-shadow: 0 24px 70px rgba(15, 23, 42, .28); outline: 0; }
    .invoice-preview-dialog .preview-header { padding: 12px; border-bottom: 1px solid #e2e8f0; }
    .invoice-preview-dialog h2 { margin: 0; color: #031c38; font-size: 18px; font-weight: 800; }
    .invoice-preview-body { display: grid; gap: 12px; min-height: 0; padding: 12px; overflow: auto; }
    .invoice-preview-dialog .bill-to { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    .invoice-preview-footer { display: flex; align-items: end; justify-content: space-between; gap: 16px; padding: 12px; border-top: 1px solid #e2e8f0; background: #fff; }
    .preview-footer-actions { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
    .preview-footer-actions .amenity-primary-button { display: inline-flex; align-items: center; justify-content: center; box-sizing: border-box; min-width: 178px; height: 40px; min-height: 40px; padding: 0 18px; opacity: 1; line-height: 1; white-space: nowrap; cursor: pointer; pointer-events: auto; }
    .total-lines { display: grid; gap: 5px; width: min(360px, 100%); }
    .total-lines div { display: grid; grid-template-columns: minmax(0, 1fr) auto; align-items: center; gap: 24px; min-height: 24px; }
    .total-lines span { text-align: right; }
    .total-lines strong { text-align: right; min-width: 110px; }
    .total-lines .grand-total { margin-top: 4px; padding-top: 7px; border-top: 1px solid #cbd5e1; }
    .preview-header-actions { display: inline-flex; align-items: center; gap: 12px; }
    .preview-close { display: inline-grid; place-items: center; width: 32px; height: 32px; border: 1px solid #cbd5e1; border-bottom: 3px solid #94a3b8; background: #fff; color: #111827; cursor: pointer; font-size: 22px; font-weight: 800; line-height: 1; }
    .preview-close:hover { background: #eef2f7; }
    .final-actions { position: relative; z-index: 31; pointer-events: auto; }
    .checkout-header h1, .checkout-section h2 { margin: 0; color: #111827; font-size: 18px; font-weight: 800; }
    .checkout-header p, .preview-header p { margin: 4px 0 0; color: #5f6571; font-size: 13px; font-weight: 600; }
    .header-actions, .final-actions, .section-actions { flex-wrap: wrap; justify-content: flex-end; }
    .section-actions { min-height: 36px; align-content: center; }
    .section-actions .amenity-row-action { display: inline-flex; align-items: center; justify-content: center; height: 32px; line-height: 1; }
    .summary-strip, .amount-grid, .totals-grid, .bill-to { display: grid; grid-template-columns: repeat(6, minmax(130px, 1fr)); gap: 10px; }
    .summary-strip div, .amount-grid div, .totals-grid div, .bill-to div { display: grid; align-content: center; gap: 5px; min-width: 0; border: 1px solid #c5c5c5; background: #fff; padding: 10px; }
    span, dt { color: #5f6571; font-size: 12px; font-weight: 700; line-height: 1.2; }
    strong, dd { color: #111827; font-weight: 800; line-height: 1.25; }
    .summary-strip strong, .amount-grid strong, .totals-grid strong, .bill-to strong { display: block; overflow-wrap: anywhere; }
    .checkout-workspace { display: grid; grid-template-columns: minmax(0, 1.05fr) minmax(360px, .95fr); gap: 14px; align-items: start; min-height: 0; }
    .checkout-column, .checkout-section { display: grid; gap: 12px; min-width: 0; }
    .checkout-section { border: 1px solid #c5c5c5; background: #fff; padding: 12px; }
    dl { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 0 12px; margin: 0; }
    dl div { display: grid; grid-template-columns: 130px minmax(0, 1fr); gap: 8px; border-bottom: 1px solid #edf0f5; padding: 8px 0; }
    dd { margin: 0; overflow-wrap: anywhere; }
    .amount-grid, .totals-grid { grid-template-columns: repeat(3, minmax(120px, 1fr)); }
    .invoice-form { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 10px; }
    .span-2 { grid-column: 1 / -1; }
    .checklist { display: grid; gap: 7px; margin: 0; padding: 0; list-style: none; }
    .checklist li, .check-row { display: grid; grid-template-columns: 34px minmax(0, 1fr); gap: 8px; align-items: center; border: 1px solid #e2e8f0; padding: 8px; }
    .checklist li span { display: inline-grid; place-items: center; width: 24px; height: 24px; background: #eef2f7; color: #334155; }
    .checklist li.done span { background: #dcfce7; color: #166534; }
    .checklist li.blocked span { background: #fee2e2; color: #991b1b; }
    .checklist small, .bill-to small { display: block; color: #64748b; font-size: 12px; }
    .issue-list { display: grid; gap: 6px; border: 1px solid #fecaca; background: #fef2f2; padding: 8px; color: #991b1b; font-weight: 700; }
    .issue-list p { margin: 0; font-size: 12px; }
    .warn-list, .checkout-alert.warn { border-color: #facc15; background: #fefce8; color: #854d0e; }
    .check-row { grid-template-columns: 18px minmax(0, 1fr); color: #111827; font-weight: 700; }
    .mini-table-scroll { overflow-x: auto; border: 2px solid #062c55; }
    .mini-grid { min-width: 760px; }
    .invoice-line-grid { min-width: 900px; }
    .checkout-alert { border: 1px solid; padding: 10px 12px; background: #fff; font-size: 13px; font-weight: 800; }
    .checkout-alert.error { border-color: #fecaca; color: #991b1b; background: #fef2f2; }
    .checkout-alert.success { border-color: #86efac; color: #166534; background: #f0fdf4; }
    .amount-due { color: #991b1b !important; }
    .final-actions .amenity-primary-button { display: inline-flex; align-items: center; justify-content: center; box-sizing: border-box; min-width: 178px; height: 40px; min-height: 40px; padding: 0 18px; opacity: 1; line-height: 1; white-space: nowrap; cursor: pointer; pointer-events: auto; }
    .final-actions .preview-action { min-width: 220px; background: #062c55; color: #fff; }
    .final-actions .amenity-primary-button:disabled, .preview-footer-actions .amenity-primary-button:disabled { background: #d9e2ec; color: #475569; border-bottom-color: #94a3b8; cursor: not-allowed; }
    .confirm { background: #0f6b54; }
    .final-actions .confirm:disabled, .preview-footer-actions .confirm:disabled { background: #cfe1dc; color: #31544b; }
    @media (max-width: 1180px) { .checkout-workspace, .summary-strip { grid-template-columns: 1fr; } .summary-strip { grid-template-columns: repeat(3, minmax(0, 1fr)); } }
    @media (max-width: 760px) { :host { height: auto; min-height: calc(100vh - 60px); overflow: visible; } .checkout-panel { height: auto; min-height: calc(100vh - 60px); overflow: visible; } .checkout-scroll { overflow: visible; } .checkout-header, .preview-header, .checkout-action-bar, .invoice-preview-footer { display: grid; } .summary-strip, .amount-grid, .totals-grid, .bill-to, .invoice-form, dl { grid-template-columns: 1fr; } dl div { grid-template-columns: 1fr; } }
  `],
})
export class CheckoutPageComponent implements OnInit {
  @ViewChild('invoicePreviewSection') private invoicePreviewSection?: ElementRef<HTMLElement>;

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly checkoutApi = inject(CheckoutInvoiceService);
  private readonly folioApi = inject(GuestFolioService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly translations = inject(TranslationService);

  bookingId = '';
  readiness: CheckoutReadiness | null = null;
  folio: GuestFolioDetail | null = null;
  payments: BookingPaymentHistoryItem[] = [];
  preview: InvoicePreview | null = null;
  previewOpen = false;
  completed: CheckoutConfirmation | null = null;
  selectedSummary: PaymentSummary | null = null;
  receipt: PaymentReceipt | null = null;
  actualCheckoutOnUtc = new Date().toISOString();

  invoiceType: InvoiceType = 'TaxInvoice';
  billingTo: BillingTo = 'Guest';
  billingName = '';
  billingEmail = '';
  billingPhone = '';
  billingAddress = '';
  taxRegistrationNumber = '';
  placeOfSupply = '';
  invoiceDateLocal = toDateTimeLocal(new Date());
  notes = '';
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

  ngOnInit() {
    this.bookingId = this.route.snapshot.paramMap.get('bookingId') ?? '';
    this.refresh();
  }

  refresh() {
    if (!this.bookingId) return;
    this.loading = true;
    this.clearMessages();
    this.actualCheckoutOnUtc = new Date().toISOString();
    forkJoin({
      readiness: this.checkoutApi.readiness(this.bookingId),
      folio: this.folioApi.folio(this.bookingId),
      payments: this.paymentApi.bookingPayments(this.bookingId),
    }).subscribe({
      next: result => {
        this.readiness = result.readiness;
        this.folio = result.folio;
        this.payments = result.payments.items;
        this.applyBillingDefaults(result.folio);
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.checkout.loadFailed', 'Unable to load checkout details.'));
        this.loading = false;
      },
    });
  }

  generatePreview() {
    if (!this.bookingId) return;
    this.actionLoading = true;
    this.activeAction = 'preview';
    this.clearMessages();
    this.checkoutApi.invoicePreview(this.bookingId, this.billingPayload()).subscribe({
      next: response => {
        this.applyPreviewRowVersions(response);
        this.preview = response.invoicePreview;
        this.previewOpen = true;
        this.successMessage = this.t('frontOffice.checkout.previewGenerated', 'Invoice preview generated. Review it below.');
        this.actionLoading = false;
        this.activeAction = null;
        this.revealPreview();
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.checkout.previewFailed', 'Unable to generate invoice preview.'));
        this.actionLoading = false;
        this.activeAction = null;
      },
    });
  }

  confirmCheckout() {
    if (!this.bookingId || !this.readiness) return;
    this.clearMessages();
    if (!this.billingName.trim()) {
      this.errorMessage = this.t('validation.billingNameRequired', 'Billing name is required.');
      return;
    }
    if (this.balanceAllowed && this.readiness.summary.balanceAmount > 0 && !this.balanceAllowedReason.trim()) {
      this.errorMessage = this.t('validation.balanceAllowedReasonRequired', 'Balance allowed reason is required.');
      return;
    }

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

    this.actionLoading = true;
    this.activeAction = 'checkout';
    this.checkoutApi.confirmCheckout(this.bookingId, request).subscribe({
      next: response => {
        this.completed = response.data ?? null;
        this.successMessage = response.message || this.t('frontOffice.checkout.completed', 'Checkout completed successfully.');
        this.actionLoading = false;
        this.activeAction = null;
        if (this.completed?.invoiceId) {
          this.preview = null;
          this.previewOpen = false;
        }
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.checkout.confirmFailed', 'Unable to confirm checkout.'));
        this.actionLoading = false;
        this.activeAction = null;
      },
    });
  }

  canConfirm(readiness: CheckoutReadiness) {
    const balanceOk = readiness.summary.balanceAmount <= 0 || this.balanceAllowed;
    const balanceReasonOk = readiness.summary.balanceAmount <= 0 || !this.balanceAllowed || Boolean(this.balanceAllowedReason.trim());
    return readiness.canCheckout && balanceOk && balanceReasonOk && Boolean(this.billingName.trim());
  }

  isCheckoutDisabled(readiness: CheckoutReadiness) {
    return this.actionLoading || Boolean(this.completed) || !this.preview || !this.canConfirm(readiness);
  }

  checkoutActionHint(readiness: CheckoutReadiness) {
    if (this.completed) return this.t('frontOffice.checkout.completedHint', 'Checkout completed.');
    if (this.activeAction === 'preview') return this.t('frontOffice.checkout.generatingPreview', 'Generating invoice preview...');
    if (this.activeAction === 'checkout') return this.t('frontOffice.checkout.confirming', 'Confirming checkout...');
    if (this.errorMessage) return this.errorMessage;
    if (!readiness.canCheckout) return readiness.issues[0]?.message || this.t('frontOffice.checkout.resolveIssues', 'Resolve checkout readiness issues before checkout.');
    if (!this.billingName.trim()) return this.t('validation.billingNameRequired', 'Billing name is required.');
    if (readiness.summary.balanceAmount > 0 && !this.balanceAllowed) return this.t('frontOffice.checkout.collectBalanceHint', 'Collect balance or allow checkout with balance.');
    if (readiness.summary.balanceAmount > 0 && this.balanceAllowed && !this.balanceAllowedReason.trim()) return this.t('validation.balanceAllowedReasonRequired', 'Balance allowed reason is required.');
    if (!this.preview) return this.t('frontOffice.checkout.generatePreviewHint', 'Generate invoice preview to enable checkout.');
    return this.t('frontOffice.checkout.readyToConfirm', 'Preview generated. Ready to confirm checkout.');
  }

  collectPayment() {
    if (!this.bookingId) return;
    this.clearMessages();
    this.paymentApi.summary(this.bookingId).subscribe({
      next: summary => this.selectedSummary = summary,
      error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.paymentOpenFailed', 'Unable to open payment collection.')),
    });
  }

  paymentCompleted(paymentId: string) {
    this.selectedSummary = null;
    this.preview = null;
    this.previewOpen = false;
    this.refresh();
    this.paymentApi.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.receiptLoadFailed', 'Payment collected, but receipt could not be loaded.')),
    });
  }

  openInvoice() {
    if (!this.completed?.invoiceId) return;
    this.router.navigate(['/admin/billing/invoices', this.completed.invoiceId, 'view']);
  }

  closePreview() {
    this.previewOpen = false;
  }

  nightsText() {
    return this.folio ? this.nights(this.folio) : '--';
  }

  nights(folio: GuestFolioDetail) {
    const start = new Date(folio.checkInDate);
    const end = new Date(folio.checkoutDate);
    const nights = Math.max(0, Math.round((end.getTime() - start.getTime()) / 86400000));
    return nights || '--';
  }

  isEarlyCheckout(readiness: CheckoutReadiness) {
    return toDateInput(new Date()) < readiness.summary.checkoutDate;
  }

  isLateCheckout(readiness: CheckoutReadiness) {
    return toDateInput(new Date()) > readiness.summary.checkoutDate;
  }

  money(value: number, currencyCode = 'INR') {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }

  docLabel(key: string, fallback: string) {
    return this.preview?.labels?.[key] || this.t(`documents.invoice.${key}`, fallback);
  }

  label(value?: string | null, group: 'booking' | 'payment' | 'invoice' | 'room' = 'booking') {
    if (!value) {
      return '--';
    }
    return this.t(`status.${group}.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  invoiceTypeLabel(value: string) {
    return this.t(`frontOffice.checkout.invoiceType.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  billingToLabel(value: string) {
    return this.t(`frontOffice.checkout.billingTo.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  paymentTypeLabel(value: string | null | undefined) {
    if (!value) {
      return '--';
    }

    return this.t(`billingPayments.paymentType.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  paymentDirectionLabel(value: string | null | undefined) {
    if (!value) {
      return '--';
    }

    return this.t(`billingPayments.paymentDirection.${enumKey(value)}`, value);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private billingPayload() {
    return {
      invoiceType: this.invoiceType,
      billingTo: this.billingTo,
      billingName: this.billingName.trim(),
      billingEmail: this.billingEmail.trim() || null,
      billingPhone: this.billingPhone.trim() || null,
      billingAddress: this.billingAddress.trim() || null,
      taxRegistrationNumber: this.taxRegistrationNumber.trim() || null,
      placeOfSupply: this.placeOfSupply.trim() || null,
      invoiceDateUtc: this.invoiceDateLocal ? new Date(this.invoiceDateLocal).toISOString() : null,
      languageCode: this.translations.activeLanguage(),
      notes: this.notes.trim() || null,
      footerText: this.footerText.trim() || null,
    };
  }

  private applyBillingDefaults(folio: GuestFolioDetail) {
    if (!this.billingName.trim()) this.billingName = folio.guestName || '';
    if (!this.billingPhone.trim()) this.billingPhone = folio.mobileNumber || '';
  }

  private applyPreviewRowVersions(response: InvoicePreviewResponse) {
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

  private clearMessages() {
    this.errorMessage = '';
    this.successMessage = '';
  }

  private revealPreview() {
    setTimeout(() => this.invoicePreviewSection?.nativeElement.focus?.());
  }
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}

function toDateTimeLocal(date: Date) {
  const offset = date.getTimezoneOffset() * 60000;
  return new Date(date.getTime() - offset).toISOString().slice(0, 16);
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const errors = response.error?.errors ? Object.values(response.error.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || response.error?.message || response.error?.detail || response.error?.title || fallback;
}

function enumKey(value: string) {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase())
    .replace(/^./, char => char.toLowerCase());
}
