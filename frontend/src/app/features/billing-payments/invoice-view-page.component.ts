import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type { InvoiceDetail } from '../../core/models/checkout-invoice.model';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-invoice-view-page',
  standalone: true,
  imports: [CommonModule, RouterLink, AmenityEmptyStateComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel invoice-view-panel">
      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.invoice.unableToLoad', 'Unable to load invoice')" [message]="errorMessage" />
      } @else if (!invoice) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else {
        <header class="invoice-actions">
          <a class="amenity-primary-button" routerLink="/admin/billing/invoices">{{ t('billingPayments.invoiceList', 'Invoice List') }}</a>
          <button class="amenity-primary-button" type="button" (click)="print()">{{ t('billingPayments.print', 'Print') }}</button>
          <button class="amenity-primary-button" type="button" (click)="print()">{{ t('billingPayments.downloadPdf', 'Download PDF') }}</button>
        </header>

        <article class="invoice-paper">
          <header class="invoice-header">
            <section>
              <h1>{{ invoiceTypeLabel(invoice.invoiceType) }}</h1>
              <h2>{{ invoice.hotelName }}</h2>
              <p>{{ invoice.hotelAddress || t('billingPayments.hotelAddressNotConfigured', 'Hotel address not configured') }}</p>
              <p>{{ t('billingPayments.taxNo', 'Tax No') }}: {{ invoice.hotelTaxNumber || '-' }}</p>
            </section>
            <section class="invoice-meta">
              <div><span>{{ docLabel('invoiceNumber', 'Invoice Number') }}</span><strong>{{ invoice.invoiceNumber }}</strong></div>
              <div><span>{{ docLabel('invoiceDate', 'Invoice Date') }}</span><strong>{{ invoice.invoiceDateUtc | date: 'mediumDate' }}</strong></div>
              <div><span>{{ docLabel('invoiceStatus', 'Status') }}</span><strong>{{ statusLabel(invoice.invoiceStatus, 'invoice') }}</strong></div>
            </section>
          </header>

          <section class="invoice-context">
            <div>
              <h3>{{ docLabel('billingTo', 'Bill To') }}</h3>
              <strong>{{ invoice.billingName }}</strong>
              <p>{{ invoice.billingAddress || t('billingPayments.noBillingAddress', 'No billing address') }}</p>
              <p>{{ t('billingPayments.email', 'Email') }}: {{ invoice.billingEmail || '-' }}</p>
              <p>{{ t('billingPayments.phone', 'Phone') }}: {{ invoice.billingPhone || invoice.mobileNumber || '-' }}</p>
              <p>{{ t('billingPayments.taxNo', 'Tax No') }}: {{ invoice.taxRegistrationNumber || '-' }}</p>
            </div>
            <div>
              <h3>{{ t('frontOffice.common.stayDetails', 'Stay Details') }}</h3>
              <p>{{ t('frontOffice.common.booking', 'Booking') }}: <strong>{{ invoice.bookingNumber }}</strong></p>
              <p>{{ t('frontOffice.common.guest', 'Guest') }}: <strong>{{ invoice.guestName }}</strong></p>
              <p>{{ t('frontOffice.common.room', 'Room') }}: <strong>{{ invoice.roomNumbers || '-' }}</strong></p>
              <p>{{ t('frontOffice.common.checkIn', 'Check-in') }}: <strong>{{ invoice.checkInDate | date: 'mediumDate' }}</strong></p>
              <p>{{ t('frontOffice.common.checkout', 'Checkout') }}: <strong>{{ invoice.checkoutDate | date: 'mediumDate' }}</strong></p>
            </div>
          </section>

          <section class="invoice-table-scroll">
            <table class="amenity-grid invoice-line-grid">
              <thead><tr><th>{{ t('frontOffice.common.date', 'Date') }}</th><th>{{ docLabel('lineDescription', 'Description') }}</th><th>{{ docLabel('quantity', 'Qty') }}</th><th>{{ docLabel('unitAmount', 'Rate') }}</th><th>{{ docLabel('taxAmount', 'Tax') }}</th><th>{{ docLabel('netAmount', 'Total') }}</th></tr></thead>
              <tbody>
                @for (line of invoice.lines; track line.id || line.displayOrder) {
                  <tr>
                    <td>{{ line.serviceDate | date: 'mediumDate' }}</td>
                    <td>{{ line.description }}</td>
                    <td>{{ line.quantity }}</td>
                    <td>{{ money(line.unitAmount, invoice.currencyCode) }}</td>
                    <td>{{ money(line.taxAmount, invoice.currencyCode) }}</td>
                    <td>{{ money(line.netAmount, invoice.currencyCode) }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </section>

          <section class="invoice-bottom">
            <section>
              <h3>{{ t('billingPayments.taxBreakdown', 'Tax Breakdown') }}</h3>
              <table class="small-table">
                <thead><tr><th>{{ docLabel('taxAmount', 'Tax') }}</th><th>{{ docLabel('taxableAmount', 'Taxable') }}</th><th>{{ t('billingPayments.amount', 'Amount') }}</th></tr></thead>
                <tbody>
                  @for (tax of invoice.taxBreakdowns; track tax.taxName + tax.taxPercentage) {
                    <tr>
                      <td>{{ tax.taxName }} ({{ tax.taxPercentage }}%)</td>
                      <td>{{ money(tax.taxableAmount, invoice.currencyCode) }}</td>
                      <td>{{ money(tax.taxAmount, invoice.currencyCode) }}</td>
                    </tr>
                  }
                  @if (!invoice.taxBreakdowns.length) {
                    <tr><td colspan="3">{{ t('billingPayments.noTaxBreakdown', 'No tax breakdown.') }}</td></tr>
                  }
                </tbody>
              </table>
            </section>

            <section class="invoice-totals">
              <div><span>{{ docLabel('subTotalAmount', 'Subtotal') }}</span><strong>{{ money(invoice.subTotalAmount, invoice.currencyCode) }}</strong></div>
              <div><span>{{ docLabel('discountAmount', 'Discount') }}</span><strong>{{ money(invoice.discountAmount, invoice.currencyCode) }}</strong></div>
              <div><span>{{ docLabel('taxAmount', 'Tax') }}</span><strong>{{ money(invoice.taxAmount, invoice.currencyCode) }}</strong></div>
              <div><span>{{ docLabel('roundOffAmount', 'Round Off') }}</span><strong>{{ money(invoice.roundOffAmount, invoice.currencyCode) }}</strong></div>
              <div class="grand"><span>{{ docLabel('grandTotalAmount', 'Grand Total') }}</span><strong>{{ money(invoice.grandTotalAmount, invoice.currencyCode) }}</strong></div>
              <div><span>{{ docLabel('paidAmount', 'Paid') }}</span><strong>{{ money(invoice.paidAmount, invoice.currencyCode) }}</strong></div>
              <div><span>{{ docLabel('balanceAmount', 'Balance') }}</span><strong>{{ money(invoice.balanceAmount, invoice.currencyCode) }}</strong></div>
            </section>
          </section>

          <section class="invoice-table-scroll">
            <table class="amenity-grid payment-grid">
              <thead><tr><th>{{ t('billingPayments.receipt', 'Receipt') }}</th><th>{{ t('frontOffice.common.type', 'Type') }}</th><th>{{ t('billingPayments.method', 'Method') }}</th><th>{{ t('billingPayments.direction', 'Direction') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('billingPayments.amount', 'Amount') }}</th><th>{{ t('billingPayments.paidOn', 'Paid On') }}</th></tr></thead>
              <tbody>
                @for (payment of invoice.payments; track payment.paymentId) {
                  <tr>
                    <td>{{ payment.receiptNumber || '-' }}</td>
                    <td>{{ paymentTypeLabel(payment.paymentType) }}</td>
                    <td>{{ payment.paymentMethodName || '-' }}</td>
                    <td>{{ paymentDirectionLabel(payment.paymentDirection) }}</td>
                    <td>{{ statusLabel(payment.paymentStatus, 'payment') }}</td>
                    <td>{{ money(payment.paymentAmount, invoice.currencyCode) }}</td>
                    <td>{{ payment.paidOnUtc | date: 'medium' }}</td>
                  </tr>
                }
                @if (!invoice.payments.length) {
                  <tr><td colspan="7">{{ t('billingPayments.noPaymentRecords', 'No payment records.') }}</td></tr>
                }
              </tbody>
            </table>
          </section>

          <footer class="invoice-footer">
            <p>{{ invoice.notes || invoice.footerText || t('billingPayments.thankYou', 'Thank you for staying with us.') }}</p>
            <section>
              <span>{{ t('billingPayments.authorizedSignature', 'Authorized Signature') }}</span>
            </section>
          </footer>
        </article>
      }
    </section>
  `,
  styles: [`
    .invoice-view-panel { gap: 14px; min-height: calc(100vh - 158px); padding: 0 10px 16px; border: 1px solid #d7d7d7; background: #e0e0e0; color: #000; font-family: Raleway, Arial, sans-serif; }
    .invoice-actions { display: flex; justify-content: flex-end; gap: 8px; }
    .invoice-paper { display: grid; gap: 16px; border: 1px solid #c5c5c5; background: #fff; padding: 24px; color: #111827; }
    .invoice-header, .invoice-context, .invoice-bottom, .invoice-footer { display: grid; grid-template-columns: minmax(0, 1fr) minmax(280px, .65fr); gap: 18px; }
    h1, h2, h3, p { margin: 0; }
    h1 { color: #062c55; font-size: 26px; text-transform: uppercase; }
    h2 { margin-top: 8px; font-size: 20px; }
    h3 { margin-bottom: 8px; color: #062c55; font-size: 15px; }
    p { color: #374151; line-height: 1.5; }
    .invoice-meta, .invoice-totals { display: grid; gap: 8px; }
    .invoice-meta div, .invoice-totals div { display: flex; justify-content: space-between; gap: 12px; border-bottom: 1px solid #e5e7eb; padding: 7px 0; }
    span { color: #5f6571; font-size: 12px; font-weight: 700; }
    strong { color: #111827; font-weight: 800; }
    .invoice-context > div { border: 1px solid #d6d6d6; padding: 12px; }
    .invoice-table-scroll { overflow-x: auto; border: 2px solid #062c55; }
    .invoice-line-grid { min-width: 920px; }
    .payment-grid { min-width: 980px; }
    .small-table { width: 100%; border-collapse: collapse; font-size: 13px; }
    .small-table th, .small-table td { border: 1px solid #d6d6d6; padding: 8px; text-align: left; }
    .grand strong { color: #062c55; font-size: 18px; }
    .invoice-footer { align-items: end; min-height: 96px; border-top: 1px solid #d6d6d6; padding-top: 16px; }
    .invoice-footer section { display: grid; justify-items: end; padding-top: 48px; border-top: 1px solid #111827; }
    @media (max-width: 760px) { .invoice-header, .invoice-context, .invoice-bottom, .invoice-footer { grid-template-columns: 1fr; } .invoice-actions { justify-content: flex-start; flex-wrap: wrap; } }
    @media print { .invoice-view-panel { border: 0; background: #fff; padding: 0; } .invoice-actions { display: none; } .invoice-paper { border: 0; padding: 0; } }
  `],
})
export class InvoiceViewPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly invoiceApi = inject(CheckoutInvoiceService);
  private readonly translations = inject(TranslationService);

  invoice: InvoiceDetail | null = null;
  errorMessage = '';

  ngOnInit() {
    const invoiceId = this.route.snapshot.paramMap.get('invoiceId');
    if (!invoiceId) {
      this.errorMessage = this.t('billingPayments.invoice.idRequired', 'Invoice id is required.');
      return;
    }

    this.invoiceApi.invoice(invoiceId).subscribe({
      next: invoice => this.invoice = invoice,
      error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.invoice.loadError', 'Unable to load invoice.')),
    });
  }

  print() {
    window.print();
  }

  money(value: number, currencyCode = 'INR') {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }

  docLabel(key: string, fallback: string) {
    return this.invoice?.labels?.[key] || this.t(`documents.invoice.${key}`, fallback);
  }

  invoiceTypeLabel(value: string | null | undefined) {
    if (!value) {
      return this.t('billingPayments.invoice', 'Invoice');
    }

    return this.t(`billingPayments.invoiceType.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  statusLabel(value: string | null | undefined, group: 'payment' | 'booking' | 'invoice') {
    if (!value) {
      return '--';
    }

    return this.t(`status.${group}.${enumKey(value)}`, value);
  }

  paymentTypeLabel(value: string | null | undefined) {
    if (!value) {
      return '--';
    }

    return this.t(`billingPayments.paymentType.${enumKey(value)}`, value);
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
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const errors = response.error?.errors ? Object.values(response.error.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || response.error?.message || response.error?.detail || response.error?.title || fallback;
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
