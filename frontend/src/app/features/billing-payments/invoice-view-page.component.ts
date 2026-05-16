import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type { InvoiceDetail } from '../../core/models/checkout-invoice.model';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-invoice-view-page',
  standalone: true,
  imports: [CommonModule, RouterLink, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel invoice-view-panel">
      @if (errorMessage) {
        <app-amenity-empty-state title="Unable to load invoice" [message]="errorMessage" />
      } @else if (!invoice) {
        <section class="amenity-loading"><span class="amenity-spinner"></span></section>
      } @else {
        <header class="invoice-actions">
          <a class="amenity-primary-button" routerLink="/admin/billing/invoices">Invoice List</a>
          <button class="amenity-primary-button" type="button" (click)="print()">Print</button>
          <button class="amenity-primary-button" type="button" (click)="print()">Download PDF</button>
        </header>

        <article class="invoice-paper">
          <header class="invoice-header">
            <section>
              <h1>{{ invoice.invoiceType === 'TaxInvoice' ? 'Tax Invoice' : 'Invoice' }}</h1>
              <h2>{{ invoice.hotelName }}</h2>
              <p>{{ invoice.hotelAddress || 'Hotel address not configured' }}</p>
              <p>Tax No: {{ invoice.hotelTaxNumber || '-' }}</p>
            </section>
            <section class="invoice-meta">
              <div><span>Invoice Number</span><strong>{{ invoice.invoiceNumber }}</strong></div>
              <div><span>Invoice Date</span><strong>{{ invoice.invoiceDateUtc | date: 'mediumDate' }}</strong></div>
              <div><span>Status</span><strong>{{ invoice.invoiceStatus }}</strong></div>
            </section>
          </header>

          <section class="invoice-context">
            <div>
              <h3>Bill To</h3>
              <strong>{{ invoice.billingName }}</strong>
              <p>{{ invoice.billingAddress || 'No billing address' }}</p>
              <p>Email: {{ invoice.billingEmail || '-' }}</p>
              <p>Phone: {{ invoice.billingPhone || invoice.mobileNumber || '-' }}</p>
              <p>Tax No: {{ invoice.taxRegistrationNumber || '-' }}</p>
            </div>
            <div>
              <h3>Stay Details</h3>
              <p>Booking: <strong>{{ invoice.bookingNumber }}</strong></p>
              <p>Guest: <strong>{{ invoice.guestName }}</strong></p>
              <p>Room: <strong>{{ invoice.roomNumbers || '-' }}</strong></p>
              <p>Check-in: <strong>{{ invoice.checkInDate | date: 'mediumDate' }}</strong></p>
              <p>Checkout: <strong>{{ invoice.checkoutDate | date: 'mediumDate' }}</strong></p>
            </div>
          </section>

          <section class="invoice-table-scroll">
            <table class="amenity-grid invoice-line-grid">
              <thead><tr><th>Date</th><th>Description</th><th>Qty</th><th>Rate</th><th>Tax</th><th>Total</th></tr></thead>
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
              <h3>Tax Breakdown</h3>
              <table class="small-table">
                <thead><tr><th>Tax</th><th>Taxable</th><th>Amount</th></tr></thead>
                <tbody>
                  @for (tax of invoice.taxBreakdowns; track tax.taxName + tax.taxPercentage) {
                    <tr>
                      <td>{{ tax.taxName }} ({{ tax.taxPercentage }}%)</td>
                      <td>{{ money(tax.taxableAmount, invoice.currencyCode) }}</td>
                      <td>{{ money(tax.taxAmount, invoice.currencyCode) }}</td>
                    </tr>
                  }
                  @if (!invoice.taxBreakdowns.length) {
                    <tr><td colspan="3">No tax breakdown.</td></tr>
                  }
                </tbody>
              </table>
            </section>

            <section class="invoice-totals">
              <div><span>Subtotal</span><strong>{{ money(invoice.subTotalAmount, invoice.currencyCode) }}</strong></div>
              <div><span>Discount</span><strong>{{ money(invoice.discountAmount, invoice.currencyCode) }}</strong></div>
              <div><span>Tax</span><strong>{{ money(invoice.taxAmount, invoice.currencyCode) }}</strong></div>
              <div><span>Round Off</span><strong>{{ money(invoice.roundOffAmount, invoice.currencyCode) }}</strong></div>
              <div class="grand"><span>Grand Total</span><strong>{{ money(invoice.grandTotalAmount, invoice.currencyCode) }}</strong></div>
              <div><span>Paid</span><strong>{{ money(invoice.paidAmount, invoice.currencyCode) }}</strong></div>
              <div><span>Balance</span><strong>{{ money(invoice.balanceAmount, invoice.currencyCode) }}</strong></div>
            </section>
          </section>

          <section class="invoice-table-scroll">
            <table class="amenity-grid payment-grid">
              <thead><tr><th>Receipt</th><th>Type</th><th>Method</th><th>Direction</th><th>Status</th><th>Amount</th><th>Paid On</th></tr></thead>
              <tbody>
                @for (payment of invoice.payments; track payment.paymentId) {
                  <tr>
                    <td>{{ payment.receiptNumber || '-' }}</td>
                    <td>{{ payment.paymentType }}</td>
                    <td>{{ payment.paymentMethodName || '-' }}</td>
                    <td>{{ payment.paymentDirection }}</td>
                    <td>{{ payment.paymentStatus }}</td>
                    <td>{{ money(payment.paymentAmount, invoice.currencyCode) }}</td>
                    <td>{{ payment.paidOnUtc | date: 'medium' }}</td>
                  </tr>
                }
                @if (!invoice.payments.length) {
                  <tr><td colspan="7">No payment records.</td></tr>
                }
              </tbody>
            </table>
          </section>

          <footer class="invoice-footer">
            <p>{{ invoice.notes || invoice.footerText || 'Thank you for staying with us.' }}</p>
            <section>
              <span>Authorized Signature</span>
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

  invoice: InvoiceDetail | null = null;
  errorMessage = '';

  ngOnInit() {
    const invoiceId = this.route.snapshot.paramMap.get('invoiceId');
    if (!invoiceId) {
      this.errorMessage = 'Invoice id is required.';
      return;
    }

    this.invoiceApi.invoice(invoiceId).subscribe({
      next: invoice => this.invoice = invoice,
      error: error => this.errorMessage = apiMessage(error, 'Unable to load invoice.'),
    });
  }

  print() {
    window.print();
  }

  money(value: number, currencyCode = 'INR') {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const errors = response.error?.errors ? Object.values(response.error.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || response.error?.message || response.error?.detail || response.error?.title || fallback;
}
