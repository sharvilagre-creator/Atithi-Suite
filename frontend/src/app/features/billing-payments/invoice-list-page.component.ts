import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { InvoiceDetail, InvoiceListItem } from '../../core/models/checkout-invoice.model';
import type { HotelBookingPolicySettingsRow } from '../../core/models/hotel-booking-policy-settings.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { HotelBookingPolicySettingsService } from '../../core/services/hotel-booking-policy-settings.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScrollColumnsComponent } from '../../shared/components/pms-scroll-columns/pms-scroll-columns.component';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

type InvoiceSortKey =
  | 'invoiceNumber'
  | 'bookingNumber'
  | 'billingName'
  | 'invoiceDateUtc'
  | 'billingTo'
  | 'grandTotalAmount'
  | 'paidAmount'
  | 'balanceAmount'
  | 'invoiceStatus';

type SortDirection = 'asc' | 'desc';
type InvoiceAction = 'view' | 'print' | 'pdf';

@Component({
  selector: 'app-invoice-list-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScrollColumnsComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel invoice-list-panel">
      <header class="invoice-page-heading">
        <section>
          <span>{{ t('billingPayments.invoice.register', 'Billing Register') }}</span>
          <h1>{{ t('billingPayments.invoice.title', 'Invoices') }}</h1>
        </section>
        <section class="invoice-heading-meta">
          <strong>{{ selectedHotelName() }}</strong>
          <span>{{ fromDate | date: 'mediumDate' }} - {{ toDate | date: 'mediumDate' }}</span>
        </section>
      </header>

      <section class="invoice-filter-card">
        <header class="amenity-panel-toolbar invoice-toolbar">
          <label class="amenity-toolbar-field invoice-search-field">
            <span>{{ t('common.search', 'Search') }}</span>
            <input class="amenity-input" name="search" [(ngModel)]="search" [placeholder]="t('billingPayments.invoice.searchPlaceholder', 'Invoice, booking, guest, mobile, tax no.')" (keyup.enter)="applySearch()" />
          </label>
          <section class="toolbar-actions">
            <button class="amenity-secondary-button" type="button" (click)="resetFilters()" [disabled]="!hotelId || loading">{{ t('common.reset', 'Reset') }}</button>
            <button class="amenity-primary-button" type="button" (click)="applySearch()" [disabled]="!hotelId || loading">{{ t('common.search', 'Search') }}</button>
          </section>
        </header>
      </section>

      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.invoice.unableToLoad', 'Unable to load invoices')" [message]="errorMessage" />
      } @else if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (!rows.length) {
        <app-amenity-empty-state [title]="t('billingPayments.invoice.noRows', 'No invoices found')" [message]="t('billingPayments.invoice.empty', 'Issued checkout invoices for the selected filters will appear here.')" />
      } @else {
        <section class="invoice-summary" [attr.aria-label]="t('billingPayments.invoice.summary', 'Invoice summary')">
          <article class="metric-visible">
            <span>{{ t('frontOffice.common.visible', 'Visible') }}</span>
            <strong>{{ rows.length }}</strong>
            <small>{{ t('frontOffice.common.total', 'Total') }} {{ totalCount }}</small>
          </article>
          <article class="metric-grand">
            <span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span>
            <strong>{{ money(totalGrand(), rows[0].currencyCode) }}</strong>
            <small>{{ t('billingPayments.invoice.filteredAmount', 'Filtered amount') }}</small>
          </article>
          <article class="metric-paid">
            <span>{{ t('billingPayments.common.paid', 'Paid') }}</span>
            <strong>{{ money(totalPaid(), rows[0].currencyCode) }}</strong>
            <small>{{ paidCount() }} {{ t('billingPayments.invoice.paidInvoices', 'paid invoices') }}</small>
          </article>
          <article [class.summary-alert]="totalBalance() > 0">
            <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
            <strong>{{ money(totalBalance(), rows[0].currencyCode) }}</strong>
            <small>{{ dueCount() }} {{ t('billingPayments.invoice.withBalance', 'with balance') }}</small>
          </article>
        </section>

        <section class="amenity-table-wrap invoice-table-wrap">
          <app-pms-scroll-columns [title]="t('billingPayments.invoice.title', 'Invoices')" />
          <section class="invoice-table-scroll">
            <table class="amenity-grid invoice-grid">
              <thead>
                <tr>
                  <th [attr.aria-sort]="ariaSort('invoiceNumber')">
                    <button class="amenity-sort-button invoice-sort-button" type="button" [class.is-active]="sortKey === 'invoiceNumber'" [class.asc]="sortKey === 'invoiceNumber' && sortDirection === 'asc'" [class.desc]="sortKey === 'invoiceNumber' && sortDirection === 'desc'" (click)="sortBy('invoiceNumber')">
                      {{ t('billingPayments.invoiceNumber', 'Invoice Number') }}
                    </button>
                  </th>
                  <th [attr.aria-sort]="ariaSort('bookingNumber')">
                    <button class="amenity-sort-button invoice-sort-button" type="button" [class.is-active]="sortKey === 'bookingNumber'" [class.asc]="sortKey === 'bookingNumber' && sortDirection === 'asc'" [class.desc]="sortKey === 'bookingNumber' && sortDirection === 'desc'" (click)="sortBy('bookingNumber')">
                      {{ t('frontOffice.common.bookingNumber', 'Booking Number') }}
                    </button>
                  </th>
                  <th [attr.aria-sort]="ariaSort('billingName')">
                    <button class="amenity-sort-button invoice-sort-button" type="button" [class.is-active]="sortKey === 'billingName'" [class.asc]="sortKey === 'billingName' && sortDirection === 'asc'" [class.desc]="sortKey === 'billingName' && sortDirection === 'desc'" (click)="sortBy('billingName')">
                      {{ t('billingPayments.invoice.guestBillingName', 'Guest / Billing Name') }}
                    </button>
                  </th>
                  <th [attr.aria-sort]="ariaSort('invoiceDateUtc')">
                    <button class="amenity-sort-button invoice-sort-button" type="button" [class.is-active]="sortKey === 'invoiceDateUtc'" [class.asc]="sortKey === 'invoiceDateUtc' && sortDirection === 'asc'" [class.desc]="sortKey === 'invoiceDateUtc' && sortDirection === 'desc'" (click)="sortBy('invoiceDateUtc')">
                      {{ t('billingPayments.invoiceDate', 'Invoice Date') }}
                    </button>
                  </th>
                  <th [attr.aria-sort]="ariaSort('billingTo')">
                    <button class="amenity-sort-button invoice-sort-button" type="button" [class.is-active]="sortKey === 'billingTo'" [class.asc]="sortKey === 'billingTo' && sortDirection === 'asc'" [class.desc]="sortKey === 'billingTo' && sortDirection === 'desc'" (click)="sortBy('billingTo')">
                      {{ t('frontOffice.checkout.billingTo', 'Billing To') }}
                    </button>
                  </th>
                  <th [attr.aria-sort]="ariaSort('grandTotalAmount')">
                    <button class="amenity-sort-button invoice-sort-button" type="button" [class.is-active]="sortKey === 'grandTotalAmount'" [class.asc]="sortKey === 'grandTotalAmount' && sortDirection === 'asc'" [class.desc]="sortKey === 'grandTotalAmount' && sortDirection === 'desc'" (click)="sortBy('grandTotalAmount')">
                      {{ t('frontOffice.common.grandTotal', 'Grand Total') }}
                    </button>
                  </th>
                  <th [attr.aria-sort]="ariaSort('paidAmount')">
                    <button class="amenity-sort-button invoice-sort-button" type="button" [class.is-active]="sortKey === 'paidAmount'" [class.asc]="sortKey === 'paidAmount' && sortDirection === 'asc'" [class.desc]="sortKey === 'paidAmount' && sortDirection === 'desc'" (click)="sortBy('paidAmount')">
                      {{ t('billingPayments.common.paid', 'Paid') }}
                    </button>
                  </th>
                  <th [attr.aria-sort]="ariaSort('balanceAmount')">
                    <button class="amenity-sort-button invoice-sort-button" type="button" [class.is-active]="sortKey === 'balanceAmount'" [class.asc]="sortKey === 'balanceAmount' && sortDirection === 'asc'" [class.desc]="sortKey === 'balanceAmount' && sortDirection === 'desc'" (click)="sortBy('balanceAmount')">
                      {{ t('frontOffice.common.balance', 'Balance') }}
                    </button>
                  </th>
                  <th [attr.aria-sort]="ariaSort('invoiceStatus')">
                    <button class="amenity-sort-button invoice-sort-button" type="button" [class.is-active]="sortKey === 'invoiceStatus'" [class.asc]="sortKey === 'invoiceStatus' && sortDirection === 'asc'" [class.desc]="sortKey === 'invoiceStatus' && sortDirection === 'desc'" (click)="sortBy('invoiceStatus')">
                      {{ t('common.status', 'Status') }}
                    </button>
                  </th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (row of sortedRows(); track row.invoiceId) {
                  <tr>
                    <td class="invoice-number-cell"><strong>{{ row.invoiceNumber }}</strong></td>
                    <td>{{ row.bookingNumber }}</td>
                    <td>
                      <strong>{{ row.billingName || row.guestName }}</strong>
                      <span>{{ row.guestName }}</span>
                    </td>
                    <td>{{ row.invoiceDateUtc | date: 'mediumDate' }}</td>
                    <td>{{ billingToLabel(row.billingTo) }}</td>
                    <td class="amount-cell">{{ money(row.grandTotalAmount, row.currencyCode) }}</td>
                    <td class="amount-cell">{{ money(row.paidAmount, row.currencyCode) }}</td>
                    <td class="amount-cell" [class.amount-due]="row.balanceAmount > 0">{{ money(row.balanceAmount, row.currencyCode) }}</td>
                    <td><span class="invoice-status" [ngClass]="statusClass(row.invoiceStatus)">{{ statusLabel(row.invoiceStatus, 'invoice') }}</span></td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action primary-action" type="button" (click)="openInvoice(row, 'view')" [disabled]="invoiceActionLoadingId === row.invoiceId">{{ t('common.view', 'View') }}</button>
                      <button class="amenity-row-action" type="button" (click)="openInvoice(row, 'print')" [disabled]="invoiceActionLoadingId === row.invoiceId">{{ t('billingPayments.print', 'Print') }}</button>
                      <button class="amenity-row-action" type="button" (click)="openInvoice(row, 'pdf')" [disabled]="invoiceActionLoadingId === row.invoiceId">{{ t('billingPayments.downloadPdfShort', 'PDF') }}</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="totalCount"
            [pageIndex]="page - 1"
            [pageSize]="pageSize"
            [pageSizeOptions]="[20, 50, 100]"
            [enableExport]="false"
            [enableDomSorting]="false"
            [showScrollActions]="false"
            (page)="changePage($event)"
          />
        </section>
      }

      @if (invoicePreviewLoading || invoicePreviewError || selectedInvoice) {
        <section class="invoice-preview-backdrop" tabindex="-1" (click)="closeInvoicePreview()" (keydown.escape)="closeInvoicePreview()">
          <aside class="invoice-preview-drawer" role="dialog" aria-modal="true" [attr.aria-label]="t('billingPayments.invoice.preview', 'Invoice preview')" (click)="$event.stopPropagation()">
            <header class="invoice-preview-toolbar">
              <section>
                <span>{{ t('billingPayments.invoice.preview', 'Invoice preview') }}</span>
                <strong>{{ selectedInvoice?.invoiceNumber || invoicePreviewTitle }}</strong>
              </section>
              <section class="invoice-preview-actions">
                <button class="amenity-secondary-button" type="button" (click)="printSelectedInvoice()" [disabled]="!selectedInvoice || invoicePreviewLoading">{{ t('billingPayments.print', 'Print') }}</button>
                <button class="amenity-primary-button" type="button" (click)="downloadSelectedInvoicePdf()" [disabled]="!selectedInvoice || invoicePreviewLoading">{{ t('billingPayments.downloadPdfShort', 'PDF') }}</button>
                <button class="invoice-preview-close" type="button" (click)="closeInvoicePreview()">{{ t('common.close', 'Close') }}</button>
              </section>
            </header>

            @if (invoicePreviewLoading) {
              <section class="invoice-preview-state">
                <span class="amenity-spinner"></span>
                <strong>{{ t('billingPayments.invoice.loadingPreview', 'Loading invoice preview') }}</strong>
              </section>
            } @else if (invoicePreviewError) {
              <app-amenity-empty-state [title]="t('billingPayments.invoice.unableToLoad', 'Unable to load invoice')" [message]="invoicePreviewError" />
            } @else if (selectedInvoice; as invoice) {
              <article class="invoice-preview-paper invoice-preview-print-area">
                <header class="invoice-preview-head">
                  <section>
                    <span>{{ invoice.invoiceType === 'TaxInvoice' ? t('billingPayments.taxInvoice', 'Tax Invoice') : t('billingPayments.invoice', 'Invoice') }}</span>
                    <h2>{{ invoice.hotelName }}</h2>
                    <p>{{ invoice.hotelAddress || t('billingPayments.hotelAddressNotConfigured', 'Hotel address not configured') }}</p>
                    <p>{{ t('billingPayments.taxNo', 'Tax No') }}: {{ invoice.hotelTaxNumber || '-' }}</p>
                  </section>
                  <section class="invoice-preview-meta">
                    <div><span>{{ t('billingPayments.invoiceNumber', 'Invoice Number') }}</span><strong>{{ invoice.invoiceNumber || '-' }}</strong></div>
                    <div><span>{{ t('billingPayments.invoiceDate', 'Invoice Date') }}</span><strong>{{ invoice.invoiceDateUtc | date: 'mediumDate' }}</strong></div>
                    <div><span>{{ t('common.status', 'Status') }}</span><strong>{{ statusLabel(invoice.invoiceStatus, 'invoice') }}</strong></div>
                  </section>
                </header>

                <section class="invoice-preview-context">
                  <div>
                    <h3>{{ t('billingPayments.billTo', 'Bill To') }}</h3>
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

                <section class="invoice-preview-table-scroll">
                  <table class="invoice-preview-grid">
                    <thead>
                      <tr>
                        <th>{{ t('frontOffice.common.date', 'Date') }}</th>
                        <th>{{ t('common.description', 'Description') }}</th>
                        <th>{{ t('billingPayments.qty', 'Qty') }}</th>
                        <th>{{ t('billingPayments.rate', 'Rate') }}</th>
                        <th>{{ t('frontOffice.common.tax', 'Tax') }}</th>
                        <th>{{ t('frontOffice.common.total', 'Total') }}</th>
                      </tr>
                    </thead>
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

                <section class="invoice-preview-bottom">
                  <section>
                    <h3>{{ t('billingPayments.taxBreakdown', 'Tax Breakdown') }}</h3>
                    <table class="invoice-preview-small-table">
                      <thead><tr><th>{{ t('frontOffice.common.tax', 'Tax') }}</th><th>{{ t('billingPayments.taxable', 'Taxable') }}</th><th>{{ t('billingPayments.amount', 'Amount') }}</th></tr></thead>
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

                  <section class="invoice-preview-totals">
                    <div><span>{{ t('billingPayments.subtotal', 'Subtotal') }}</span><strong>{{ money(invoice.subTotalAmount, invoice.currencyCode) }}</strong></div>
                    <div><span>{{ t('frontOffice.common.discount', 'Discount') }}</span><strong>{{ money(invoice.discountAmount, invoice.currencyCode) }}</strong></div>
                    <div><span>{{ t('frontOffice.common.tax', 'Tax') }}</span><strong>{{ money(invoice.taxAmount, invoice.currencyCode) }}</strong></div>
                    <div><span>{{ t('billingPayments.roundOff', 'Round Off') }}</span><strong>{{ money(invoice.roundOffAmount, invoice.currencyCode) }}</strong></div>
                    <div class="grand"><span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span><strong>{{ money(invoice.grandTotalAmount, invoice.currencyCode) }}</strong></div>
                    <div><span>{{ t('billingPayments.common.paid', 'Paid') }}</span><strong>{{ money(invoice.paidAmount, invoice.currencyCode) }}</strong></div>
                    <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong>{{ money(invoice.balanceAmount, invoice.currencyCode) }}</strong></div>
                  </section>
                </section>

                <section class="invoice-preview-table-scroll">
                  <table class="invoice-preview-payment-grid">
                    <thead>
                      <tr>
                        <th>{{ t('billingPayments.receipt', 'Receipt') }}</th>
                        <th>{{ t('frontOffice.common.type', 'Type') }}</th>
                        <th>{{ t('billingPayments.method', 'Method') }}</th>
                        <th>{{ t('billingPayments.direction', 'Direction') }}</th>
                        <th>{{ t('common.status', 'Status') }}</th>
                        <th>{{ t('billingPayments.amount', 'Amount') }}</th>
                        <th>{{ t('billingPayments.paidOn', 'Paid On') }}</th>
                      </tr>
                    </thead>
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

                @if (selectedInvoicePolicyText) {
                  <section class="invoice-preview-terms">
                    <h3>{{ t('billingPayments.termsAndConditions', 'Terms & Conditions') }}</h3>
                    <p>{{ selectedInvoicePolicyText }}</p>
                  </section>
                }

                <footer class="invoice-preview-footer">
                  <p>{{ invoice.notes || invoice.footerText || t('billingPayments.thankYou', 'Thank you for staying with us.') }}</p>
                  <section>
                    <span>{{ t('billingPayments.authorizedSignature', 'Authorized Signature') }}</span>
                  </section>
                </footer>
              </article>
            }
          </aside>
        </section>
      }
    </section>
  `,
  styles: [`
    .invoice-list-panel {
      align-content: start;
      gap: 12px;
      min-height: calc(100vh - 46px);
      padding: 14px;
      border: 0;
      background: #eef3f7;
      color: #0f1f33;
    }
    .invoice-page-heading {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 14px;
      min-height: 66px;
      border: 1px solid #cbd8e5;
      border-left: 4px solid #0f5f94;
      background: #fff;
      padding: 12px 14px;
    }
    .invoice-page-heading section {
      display: grid;
      gap: 3px;
      min-width: 0;
    }
    .invoice-page-heading span {
      color: #64748b;
      font-size: 11px;
      font-weight: 800;
      text-transform: uppercase;
    }
    .invoice-page-heading h1 {
      margin: 0;
      color: #0b2038;
      font-size: 22px;
      font-weight: 850;
      line-height: 1.1;
    }
    .invoice-heading-meta {
      justify-items: end;
      text-align: right;
    }
    .invoice-heading-meta strong {
      max-width: 420px;
      overflow: hidden;
      color: #102f4f;
      font-size: 14px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .invoice-filter-card {
      border: 1px solid #cbd8e5;
      background: #fff;
      padding: 12px;
    }
    .invoice-toolbar {
      grid-template-columns: minmax(280px, 1fr) auto;
      align-items: end;
      gap: 10px;
      padding: 0;
    }
    .invoice-search-field {
      max-width: 560px;
    }
    .invoice-list-panel .amenity-toolbar-field {
      color: #475569;
      font-weight: 700;
    }
    .invoice-list-panel .amenity-input,
    .invoice-list-panel .amenity-select {
      height: 38px;
      border-color: #b7c2d0;
      color: #0f172a;
    }
    .invoice-list-panel .amenity-primary-button,
    .invoice-list-panel .amenity-secondary-button {
      height: 34px;
      border: 0;
      border-bottom: 3px solid #d9a441;
      color: #fff;
      font-weight: 800;
    }
    .invoice-list-panel .amenity-primary-button {
      background: #062c55;
    }
    .invoice-list-panel .amenity-secondary-button {
      border-bottom-color: #8fa1b5;
      background: #41546b;
    }
    .invoice-summary {
      display: grid;
      grid-template-columns: repeat(4, minmax(0, 1fr));
      gap: 10px;
    }
    .invoice-summary article {
      display: grid;
      gap: 5px;
      min-height: 76px;
      border: 1px solid #cbd8e5;
      border-top: 3px solid #0f5f94;
      background: #fff;
      padding: 11px 13px;
    }
    .invoice-summary span {
      color: #64748b;
      font-size: 11px;
      font-weight: 800;
      text-transform: uppercase;
    }
    .invoice-summary strong {
      color: #0f172a;
      font-size: 17px;
      font-weight: 850;
      line-height: 1.1;
    }
    .invoice-summary small {
      color: #607086;
      font-size: 12px;
      font-weight: 700;
    }
    .invoice-summary .metric-grand {
      border-top-color: #b98422;
    }
    .invoice-summary .metric-paid {
      border-top-color: #16825d;
    }
    .invoice-summary .summary-alert {
      border-left-color: #b42318;
      border-top-color: #b42318;
    }
    .invoice-table-scroll {
      max-height: calc(100vh - 260px);
      overflow: auto;
    }
    .invoice-grid {
      min-width: 1350px;
      border-collapse: collapse;
      table-layout: fixed;
    }
    .invoice-grid td strong {
      display: block;
      overflow: hidden;
      font-weight: 800;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .invoice-grid td span:not(.invoice-status) {
      display: block;
      margin-top: 3px;
      overflow: hidden;
      color: #6a7b8f;
      font-size: 12px;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .invoice-number-cell strong {
      color: #062c55;
    }
    .amount-cell {
      font-variant-numeric: tabular-nums;
      text-align: right;
      white-space: nowrap;
    }
    .invoice-status {
      display: inline-flex;
      align-items: center;
      min-height: 26px;
      max-width: 100%;
      border: 1px solid #cbd5e1;
      background: #eef2f7;
      padding: 4px 8px;
      color: #334155;
      font-size: 12px;
      font-weight: 850;
      line-height: 1.2;
      white-space: nowrap;
    }
    .invoice-status.status-paid {
      border-color: #bbf7d0;
      background: #f0fdf4;
      color: #166534;
    }
    .invoice-status.status-issued,
    .invoice-status.status-partially-paid {
      border-color: #fde68a;
      background: #fffbeb;
      color: #92400e;
    }
    .invoice-status.status-cancelled,
    .invoice-status.status-voided {
      border-color: #fecaca;
      background: #fef2f2;
      color: #991b1b;
    }
    .invoice-grid .amenity-actions {
      display: flex;
      align-items: center;
      gap: 10px;
      white-space: nowrap;
    }
    .invoice-grid .amenity-actions .amenity-row-action {
      display: inline-flex;
      align-items: center;
      height: 28px;
      border: 0;
      background: transparent;
      padding: 0 3px;
      color: #0b5e92;
      font-weight: 800;
    }
    .invoice-grid .amenity-actions .amenity-row-action:disabled {
      cursor: wait;
      opacity: 0.55;
    }
    .invoice-grid .amenity-actions .amenity-row-action.primary-action {
      border-bottom: 2px solid #0f5f94;
      color: #062c55;
    }
    .amount-due {
      color: #991b1b !important;
      font-weight: 850;
    }
    .invoice-preview-backdrop {
      position: fixed;
      z-index: 1200;
      inset: 0;
      display: flex;
      justify-content: flex-end;
      background: rgba(15, 31, 51, 0.42);
    }
    .invoice-preview-drawer {
      display: grid;
      grid-template-rows: auto 1fr;
      width: min(1180px, 96vw);
      height: 100%;
      border-left: 1px solid #b8c9da;
      background: #f8fbfd;
      box-shadow: -18px 0 34px rgba(15, 31, 51, 0.2);
      overflow: hidden;
    }
    .invoice-preview-toolbar {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      min-height: 72px;
      border-bottom: 1px solid #cbd8e5;
      background: #fff;
      padding: 12px 16px;
    }
    .invoice-preview-toolbar section:first-child {
      display: grid;
      gap: 3px;
      min-width: 0;
    }
    .invoice-preview-toolbar span {
      color: #64748b;
      font-size: 11px;
      font-weight: 850;
      text-transform: uppercase;
    }
    .invoice-preview-toolbar strong {
      overflow: hidden;
      color: #0b2038;
      font-size: 18px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .invoice-preview-actions {
      display: flex;
      align-items: center;
      justify-content: flex-end;
      gap: 8px;
    }
    .invoice-preview-actions .amenity-primary-button,
    .invoice-preview-actions .amenity-secondary-button,
    .invoice-preview-close {
      min-width: 74px;
      height: 32px;
      border: 0;
      border-bottom: 3px solid #d9a441;
      padding: 0 12px;
      font-weight: 850;
    }
    .invoice-preview-actions .amenity-primary-button {
      background: #062c55;
      color: #fff;
    }
    .invoice-preview-actions .amenity-secondary-button {
      border-bottom-color: #8fa1b5;
      background: #41546b;
      color: #fff;
    }
    .invoice-preview-close {
      border: 1px solid #b7c2d0;
      border-bottom-color: #b7c2d0;
      background: #fff;
      color: #102f4f;
    }
    .invoice-preview-state {
      display: grid;
      place-items: center;
      align-content: center;
      gap: 12px;
      min-height: 320px;
      padding: 24px;
      color: #102f4f;
    }
    .invoice-preview-paper {
      display: grid;
      gap: 18px;
      min-height: 0;
      margin: 14px 16px 16px;
      border: 1px solid #cbd8e5;
      background: #fff;
      padding: 24px 26px;
      color: #111827;
      overflow-x: hidden;
      overflow-y: auto;
    }
    .invoice-preview-head,
    .invoice-preview-context,
    .invoice-preview-bottom,
    .invoice-preview-footer {
      display: grid;
      grid-template-columns: minmax(0, 1fr) minmax(320px, 0.58fr);
      gap: 18px;
    }
    .invoice-preview-paper h2,
    .invoice-preview-paper h3,
    .invoice-preview-paper p {
      margin: 0;
    }
    .invoice-preview-paper h2 {
      margin-top: 6px;
      color: #0b2038;
      font-size: 22px;
      font-weight: 850;
    }
    .invoice-preview-paper h3 {
      margin-bottom: 8px;
      color: #102f4f;
      font-size: 14px;
      font-weight: 850;
    }
    .invoice-preview-paper p {
      color: #475569;
      line-height: 1.45;
    }
    .invoice-preview-head > section:first-child > span {
      color: #0f5f94;
      font-size: 12px;
      font-weight: 850;
      text-transform: uppercase;
    }
    .invoice-preview-meta,
    .invoice-preview-totals {
      display: grid;
      gap: 8px;
    }
    .invoice-preview-meta div,
    .invoice-preview-totals div {
      display: flex;
      justify-content: space-between;
      gap: 12px;
      border-bottom: 1px solid #e2e8f0;
      padding: 7px 0;
    }
    .invoice-preview-paper span {
      color: #64748b;
      font-size: 12px;
      font-weight: 750;
    }
    .invoice-preview-paper strong {
      color: #111827;
      font-weight: 850;
    }
    .invoice-preview-context > div {
      border: 1px solid #d8e2ec;
      background: #fbfdff;
      padding: 12px;
    }
    .invoice-preview-table-scroll {
      border: 1px solid #cbd8e5;
      border-top: 3px solid #0f5f94;
      overflow: hidden;
    }
    .invoice-preview-grid,
    .invoice-preview-payment-grid {
      width: 100%;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      font-size: 12px;
    }
    .invoice-preview-grid th,
    .invoice-preview-payment-grid th {
      height: 38px;
      border-right: 1px solid #d7e3ee;
      border-bottom: 1px solid #cbd8e5;
      background: #edf5fb;
      padding: 8px 10px;
      color: #0b3d63;
      font-weight: 850;
      text-align: left;
      vertical-align: middle;
    }
    .invoice-preview-grid td,
    .invoice-preview-payment-grid td {
      border-right: 1px solid #edf2f7;
      border-bottom: 1px solid #e2eaf2;
      padding: 9px 10px;
      color: #1f2937;
      line-height: 1.35;
      overflow-wrap: anywhere;
      vertical-align: top;
    }
    .invoice-preview-grid th:last-child,
    .invoice-preview-grid td:last-child,
    .invoice-preview-payment-grid th:last-child,
    .invoice-preview-payment-grid td:last-child {
      border-right: 0;
    }
    .invoice-preview-grid th:nth-child(1) {
      width: 15%;
    }
    .invoice-preview-grid th:nth-child(2) {
      width: 35%;
    }
    .invoice-preview-grid th:nth-child(3) {
      width: 8%;
    }
    .invoice-preview-grid td:nth-child(n+3),
    .invoice-preview-grid th:nth-child(n+3),
    .invoice-preview-payment-grid td:nth-child(6),
    .invoice-preview-payment-grid th:nth-child(6) {
      text-align: right;
    }
    .invoice-preview-payment-grid th:nth-child(1) {
      width: 16%;
    }
    .invoice-preview-payment-grid th:nth-child(2),
    .invoice-preview-payment-grid th:nth-child(4),
    .invoice-preview-payment-grid th:nth-child(5) {
      width: 12%;
    }
    .invoice-preview-payment-grid th:nth-child(6) {
      width: 13%;
    }
    .invoice-preview-payment-grid th:nth-child(7) {
      width: 18%;
    }
    .invoice-preview-small-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 13px;
    }
    .invoice-preview-small-table th,
    .invoice-preview-small-table td {
      border: 1px solid #d8e2ec;
      padding: 8px;
      text-align: left;
    }
    .invoice-preview-totals .grand strong {
      color: #062c55;
      font-size: 18px;
    }
    .invoice-preview-terms {
      border: 1px solid #d8e2ec;
      border-left: 3px solid #0f5f94;
      background: #fbfdff;
      padding: 12px;
    }
    .invoice-preview-terms h3 {
      margin-bottom: 6px;
    }
    .invoice-preview-terms p {
      color: #475569;
      font-size: 12px;
      line-height: 1.5;
      white-space: pre-line;
    }
    .invoice-preview-footer {
      align-items: end;
      min-height: 92px;
      border-top: 1px solid #d8e2ec;
      padding-top: 16px;
    }
    .invoice-preview-footer section {
      display: grid;
      justify-items: end;
      padding-top: 44px;
      border-top: 1px solid #111827;
    }
    @media (max-width: 1280px) {
      .invoice-toolbar {
        grid-template-columns: minmax(280px, 1fr) auto;
      }
    }
    @media (max-width: 760px) {
      .invoice-list-panel {
        padding: 10px;
      }
      .invoice-page-heading {
        align-items: start;
        flex-direction: column;
      }
      .invoice-heading-meta {
        justify-items: start;
        text-align: left;
      }
      .invoice-toolbar,
      .invoice-summary {
        grid-template-columns: 1fr;
      }
      .invoice-search-field,
      .invoice-toolbar .toolbar-actions {
        grid-column: auto;
      }
      .toolbar-actions {
        justify-content: stretch;
      }
      .toolbar-actions .amenity-primary-button,
      .toolbar-actions .amenity-secondary-button {
        flex: 1;
      }
      .invoice-preview-drawer {
        width: 100vw;
      }
      .invoice-preview-toolbar,
      .invoice-preview-actions {
        align-items: stretch;
        flex-direction: column;
      }
      .invoice-preview-actions .amenity-primary-button,
      .invoice-preview-actions .amenity-secondary-button,
      .invoice-preview-close {
        width: 100%;
      }
      .invoice-preview-paper {
        margin: 10px;
        padding: 14px;
      }
      .invoice-preview-head,
      .invoice-preview-context,
      .invoice-preview-bottom,
      .invoice-preview-footer {
        grid-template-columns: 1fr;
      }
    }
    @media print {
      .invoice-preview-backdrop {
        position: static;
        display: block;
        background: #fff;
      }
      .invoice-preview-drawer {
        width: 100%;
        height: auto;
        border: 0;
        box-shadow: none;
        overflow: visible;
      }
      .invoice-preview-toolbar {
        display: none;
      }
      .invoice-preview-paper {
        margin: 0;
        border: 0;
        padding: 0;
        overflow: visible;
      }
    }
  `],
})
export class InvoiceListPageComponent implements OnInit, OnDestroy {
  private readonly invoiceApi = inject(CheckoutInvoiceService);
  private readonly policyApi = inject(HotelBookingPolicySettingsService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  fromDate = firstDayOfMonth();
  toDate = toDateInput(new Date());
  invoiceStatus = '';
  billingTo = '';
  search = '';
  rows: InvoiceListItem[] = [];
  page = 1;
  pageSize = 20;
  totalCount = 0;
  sortKey: InvoiceSortKey = 'invoiceDateUtc';
  sortDirection: SortDirection = 'desc';
  loading = false;
  errorMessage = '';
  selectedInvoice: InvoiceDetail | null = null;
  invoicePreviewLoading = false;
  invoicePreviewError = '';
  invoicePreviewTitle = '';
  invoiceActionLoadingId = '';
  selectedInvoicePolicyText = '';
  private unregisterShellFilters: (() => void) | null = null;
  private readonly invoiceDetailCache = new Map<string, InvoiceDetail>();
  private readonly hotelPolicyCache = new Map<string, string>();

  ngOnInit() {
    this.registerShellFilters();
    this.rateInventoryApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        this.registerShellFilters();
        if (this.hotelId) this.load();
      },
      error: () => this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.'),
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      this.totalCount = 0;
      return;
    }

    this.loading = true;
    this.errorMessage = '';
    this.invoiceApi.invoices(this.hotelId, {
      fromDate: this.fromDate,
      toDate: this.toDate,
      invoiceStatus: this.invoiceStatus,
      billingTo: this.billingTo,
      search: this.search,
      pageNumber: this.page,
      pageSize: this.pageSize,
    }).subscribe({
      next: response => {
        this.rows = response.items;
        this.totalCount = response.totalCount ?? response.items.length;
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('billingPayments.invoice.loadError', 'Unable to load invoices.'));
        this.loading = false;
      },
    });
  }

  applySearch() {
    this.page = 1;
    this.load();
  }

  hotelChanged(hotelId: string) {
    this.hotelId = hotelId || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  sortBy(key: InvoiceSortKey) {
    if (this.sortKey === key) {
      this.sortDirection = this.sortDirection === 'asc' ? 'desc' : 'asc';
      return;
    }

    this.sortKey = key;
    this.sortDirection = this.defaultSortDirection(key);
  }

  sortedRows() {
    const direction = this.sortDirection === 'asc' ? 1 : -1;
    return [...this.rows].sort((left, right) => this.compareSortValue(left, right) * direction);
  }

  ariaSort(key: InvoiceSortKey) {
    if (this.sortKey !== key) {
      return 'none';
    }

    return this.sortDirection === 'asc' ? 'ascending' : 'descending';
  }

  totalGrand() {
    return this.rows.reduce((total, row) => total + (row.grandTotalAmount || 0), 0);
  }

  totalBalance() {
    return this.rows.reduce((total, row) => total + (row.balanceAmount || 0), 0);
  }

  totalPaid() {
    return this.rows.reduce((total, row) => total + (row.paidAmount || 0), 0);
  }

  paidCount() {
    return this.rows.filter(row => row.invoiceStatus === 'Paid' || row.balanceAmount <= 0).length;
  }

  dueCount() {
    return this.rows.filter(row => row.balanceAmount > 0).length;
  }

  openInvoice(row: InvoiceListItem, action: InvoiceAction = 'view') {
    this.invoicePreviewError = '';
    this.invoicePreviewTitle = row.invoiceNumber;

    const cachedInvoice = this.invoiceDetailCache.get(row.invoiceId);
    if (cachedInvoice) {
      this.applyInvoiceDetail(cachedInvoice, action);
      return;
    }

    this.selectedInvoice = null;
    this.selectedInvoicePolicyText = '';
    this.invoicePreviewLoading = true;
    this.invoiceActionLoadingId = row.invoiceId;

    this.invoiceApi.invoice(row.invoiceId).subscribe({
      next: invoice => {
        this.invoiceDetailCache.set(row.invoiceId, invoice);
        this.applyInvoiceDetail(invoice, action);
      },
      error: error => {
        this.invoicePreviewError = apiMessage(error, this.t('billingPayments.invoice.loadError', 'Unable to load invoice.'));
        this.invoicePreviewLoading = false;
        this.invoiceActionLoadingId = '';
      },
    });
  }

  closeInvoicePreview() {
    this.selectedInvoice = null;
    this.invoicePreviewError = '';
    this.invoicePreviewLoading = false;
    this.invoicePreviewTitle = '';
    this.invoiceActionLoadingId = '';
    this.selectedInvoicePolicyText = '';
  }

  printSelectedInvoice() {
    this.printInvoiceDocument(this.selectedInvoice);
  }

  downloadSelectedInvoicePdf() {
    this.printInvoiceDocument(this.selectedInvoice);
  }

  resetFilters() {
    this.fromDate = firstDayOfMonth();
    this.toDate = toDateInput(new Date());
    this.invoiceStatus = '';
    this.billingTo = '';
    this.search = '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  selectedHotelName() {
    return this.hotels.find(hotel => hotel.id === this.hotelId)?.name || this.t('master.selectHotel', 'Select hotel');
  }

  money(value: number, currencyCode = 'INR') {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }

  statusLabel(value: string | null | undefined, group: 'payment' | 'booking' | 'invoice') {
    if (!value) {
      return '--';
    }

    return this.t(`status.${group}.${enumKey(value)}`, value);
  }

  billingToLabel(value: string | null | undefined) {
    if (!value) {
      return '--';
    }

    return this.t(`frontOffice.checkout.billingTo.${enumKey(value)}`, value);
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

  statusClass(value: string | null | undefined) {
    if (!value) {
      return 'status-neutral';
    }

    return `status-${value
      .replace(/([a-z])([A-Z])/g, '$1-$2')
      .replace(/[^a-zA-Z0-9]+/g, '-')
      .toLowerCase()}`;
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private applyInvoiceDetail(invoice: InvoiceDetail, action: InvoiceAction) {
    this.selectedInvoice = invoice;
    this.selectedInvoicePolicyText = '';
    this.invoicePreviewLoading = true;
    this.loadInvoicePolicy(invoice, () => {
      this.invoicePreviewLoading = false;
      this.invoiceActionLoadingId = '';
      this.runRequestedAction(action);
    });
  }

  private registerShellFilters(): void {
    const config = this.invoiceShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private invoiceShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'billing-payments-invoices',
      title: this.t('billingPayments.filtersTitle', 'Billing and payment filters'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          width: 'lg',
        },
        {
          id: 'fromDate',
          label: this.t('common.from', 'From'),
          type: 'date',
          width: 'sm',
          defaultValue: firstDayOfMonth(),
        },
        {
          id: 'toDate',
          label: this.t('common.to', 'To'),
          type: 'date',
          width: 'sm',
          defaultValue: toDateInput(new Date()),
        },
        {
          id: 'invoiceStatus',
          label: this.t('common.status', 'Status'),
          type: 'select',
          options: this.invoiceStatusOptions(),
        },
        {
          id: 'billingTo',
          label: this.t('frontOffice.checkout.billingTo', 'Billing To'),
          type: 'select',
          options: this.billingToOptions(),
        },
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      hotelId: this.hotelId,
      fromDate: this.fromDate,
      toDate: this.toDate,
      invoiceStatus: this.invoiceStatus,
      billingTo: this.billingTo,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] || '';
    this.fromDate = values['fromDate'] || '';
    this.toDate = values['toDate'] || '';
    this.invoiceStatus = values['invoiceStatus'] || '';
    this.billingTo = values['billingTo'] || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.selectHotel', 'Select hotel'), value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
    ];
  }

  private invoiceStatusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      { label: this.statusLabel('Issued', 'invoice'), value: 'Issued' },
      { label: this.statusLabel('Paid', 'invoice'), value: 'Paid' },
      { label: this.statusLabel('PartiallyPaid', 'invoice'), value: 'PartiallyPaid' },
      { label: this.statusLabel('Cancelled', 'invoice'), value: 'Cancelled' },
      { label: this.statusLabel('Voided', 'invoice'), value: 'Voided' },
    ];
  }

  private billingToOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      { label: this.billingToLabel('Guest'), value: 'Guest' },
      { label: this.billingToLabel('Corporate'), value: 'Corporate' },
      { label: this.billingToLabel('TravelAgent'), value: 'TravelAgent' },
      { label: this.billingToLabel('OTA'), value: 'OTA' },
      { label: this.billingToLabel('Company'), value: 'Company' },
    ];
  }

  private loadInvoicePolicy(invoice: InvoiceDetail, done: () => void) {
    const cachedPolicy = this.hotelPolicyCache.get(invoice.hotelId);
    if (cachedPolicy !== undefined) {
      this.selectedInvoicePolicyText = cachedPolicy;
      done();
      return;
    }

    this.policyApi.listSettings({
      hotelId: invoice.hotelId,
      status: 'Active',
      page: 1,
      size: 1,
    }).subscribe({
      next: result => {
        const policyText = this.hotelPolicyText(result.items[0]);
        this.hotelPolicyCache.set(invoice.hotelId, policyText);
        this.selectedInvoicePolicyText = policyText;
        done();
      },
      error: () => {
        this.hotelPolicyCache.set(invoice.hotelId, '');
        this.selectedInvoicePolicyText = '';
        done();
      },
    });
  }

  private hotelPolicyText(setting: HotelBookingPolicySettingsRow | undefined) {
    if (!setting) {
      return '';
    }

    const explicitTerms = setting.termsAndConditions?.trim();
    if (explicitTerms) {
      return explicitTerms;
    }

    const lines: string[] = [];
    if (setting.defaultCancellationPolicyName) {
      lines.push(`${this.t('rateInventory.cancellationPolicy', 'Cancellation Policy')}: ${setting.defaultCancellationPolicyName}.`);
    }
    if (setting.defaultNoShowPolicyName) {
      lines.push(`${this.t('rateInventory.noShowPolicy', 'No-show Policy')}: ${setting.defaultNoShowPolicyName}.`);
    }
    if (setting.idProofRequired) {
      lines.push(`${this.t('hotelSettings.idProofRequired', 'ID proof required')} (${this.t(`hotelSettings.idProofRequiredAt.${enumKey(setting.idProofRequiredAt)}`, setting.idProofRequiredAt)}).`);
    }

    lines.push(`${this.t('hotelSettings.minimumGuestAge', 'Minimum guest age')}: ${setting.minimumGuestAge} ${this.t('common.years', 'years')}.`);
    lines.push(setting.childrenAllowed
      ? `${this.t('hotelSettings.childrenAllowed', 'Children allowed')}${setting.childAgeLimit ? ` ${this.t('hotelSettings.childAgeLimit', 'up to age')} ${setting.childAgeLimit}.` : '.'}`
      : `${this.t('hotelSettings.childrenNotAllowed', 'Children are not allowed')}.`);
    lines.push(setting.petsAllowed
      ? `${this.t('hotelSettings.petsAllowed', 'Pets allowed')}.`
      : `${this.t('hotelSettings.petsNotAllowed', 'Pets are not allowed')}.`);
    lines.push(setting.smokingAllowed
      ? `${this.t('hotelSettings.smokingAllowed', 'Smoking allowed in designated areas')}.`
      : `${this.t('hotelSettings.smokingNotAllowed', 'Smoking is not allowed')}.`);
    lines.push(setting.localIdAllowed
      ? `${this.t('hotelSettings.localIdAllowed', 'Local ID accepted')}.`
      : `${this.t('hotelSettings.localIdNotAllowed', 'Local ID is not accepted')}.`);
    lines.push(setting.unmarriedCouplesAllowed
      ? `${this.t('hotelSettings.unmarriedCouplesAllowed', 'Unmarried couples allowed')}.`
      : `${this.t('hotelSettings.unmarriedCouplesNotAllowed', 'Unmarried couples are not allowed')}.`);

    return lines.join('\n');
  }

  private runRequestedAction(action: InvoiceAction) {
    if (action === 'print' || action === 'pdf') {
      window.setTimeout(() => this.printInvoiceDocument(this.selectedInvoice), 0);
    }
  }

  private printInvoiceDocument(invoice: InvoiceDetail | null) {
    if (!invoice) {
      return;
    }

    const frame = document.createElement('iframe');
    frame.title = `${invoice.invoiceNumber || 'Invoice'} print`;
    frame.setAttribute('aria-hidden', 'true');
    frame.style.position = 'fixed';
    frame.style.right = '0';
    frame.style.bottom = '0';
    frame.style.width = '1px';
    frame.style.height = '1px';
    frame.style.border = '0';
    frame.style.opacity = '0';
    frame.style.pointerEvents = 'none';
    document.body.appendChild(frame);

    const frameWindow = frame.contentWindow;
    const frameDocument = frame.contentDocument || frameWindow?.document;
    if (!frameWindow || !frameDocument) {
      frame.remove();
      window.print();
      return;
    }

    let printed = false;
    const cleanup = () => window.setTimeout(() => frame.remove(), 750);
    const printFrame = () => {
      if (printed) {
        return;
      }

      printed = true;
      frameWindow.focus();
      frameWindow.print();
      window.setTimeout(cleanup, 120000);
    };

    frameWindow.addEventListener('afterprint', cleanup, { once: true });
    frame.onload = () => window.setTimeout(printFrame, 100);
    frameDocument.open();
    frameDocument.write(this.buildInvoicePrintHtml(invoice));
    frameDocument.close();
    window.setTimeout(printFrame, 350);
  }

  private invoicePolicyText(invoice: InvoiceDetail) {
    const selectedInvoiceId = this.selectedInvoice?.invoiceIdValue || this.selectedInvoice?.invoiceId;
    const invoiceId = invoice.invoiceIdValue || invoice.invoiceId;
    if (selectedInvoiceId && invoiceId && selectedInvoiceId === invoiceId) {
      return this.selectedInvoicePolicyText;
    }

    return this.hotelPolicyCache.get(invoice.hotelId) ?? '';
  }

  private buildInvoicePrintHtml(invoice: InvoiceDetail) {
    const label = {
      taxInvoice: this.t('billingPayments.taxInvoice', 'Tax Invoice'),
      invoice: this.t('billingPayments.invoice', 'Invoice'),
      invoiceNumber: this.t('billingPayments.invoiceNumber', 'Invoice Number'),
      invoiceDate: this.t('billingPayments.invoiceDate', 'Invoice Date'),
      status: this.t('common.status', 'Status'),
      taxNo: this.t('billingPayments.taxNo', 'Tax No'),
      billTo: this.t('billingPayments.billTo', 'Bill To'),
      stayDetails: this.t('frontOffice.common.stayDetails', 'Stay Details'),
      booking: this.t('frontOffice.common.booking', 'Booking'),
      guest: this.t('frontOffice.common.guest', 'Guest'),
      room: this.t('frontOffice.common.room', 'Room'),
      checkIn: this.t('frontOffice.common.checkIn', 'Check-in'),
      checkout: this.t('frontOffice.common.checkout', 'Checkout'),
      date: this.t('frontOffice.common.date', 'Date'),
      description: this.t('common.description', 'Description'),
      qty: this.t('billingPayments.qty', 'Qty'),
      rate: this.t('billingPayments.rate', 'Rate'),
      tax: this.t('frontOffice.common.tax', 'Tax'),
      total: this.t('frontOffice.common.total', 'Total'),
      taxBreakdown: this.t('billingPayments.taxBreakdown', 'Tax Breakdown'),
      taxable: this.t('billingPayments.taxable', 'Taxable'),
      amount: this.t('billingPayments.amount', 'Amount'),
      subtotal: this.t('billingPayments.subtotal', 'Subtotal'),
      discount: this.t('frontOffice.common.discount', 'Discount'),
      roundOff: this.t('billingPayments.roundOff', 'Round Off'),
      grandTotal: this.t('frontOffice.common.grandTotal', 'Grand Total'),
      paid: this.t('billingPayments.common.paid', 'Paid'),
      balance: this.t('frontOffice.common.balance', 'Balance'),
      payments: this.t('billingPayments.payments', 'Payments'),
      receipt: this.t('billingPayments.receipt', 'Receipt'),
      type: this.t('frontOffice.common.type', 'Type'),
      method: this.t('billingPayments.method', 'Method'),
      paidOn: this.t('billingPayments.paidOn', 'Paid On'),
      noPaymentRecords: this.t('billingPayments.noPaymentRecords', 'No payment records.'),
      noTaxBreakdown: this.t('billingPayments.noTaxBreakdown', 'No tax breakdown.'),
      noInvoiceLines: this.t('billingPayments.noInvoiceLines', 'No invoice line items.'),
      email: this.t('billingPayments.email', 'Email'),
      phone: this.t('billingPayments.phone', 'Phone'),
      authorizedSignature: this.t('billingPayments.authorizedSignature', 'Authorized Signature'),
      thankYou: this.t('billingPayments.thankYou', 'Thank you for staying with us.'),
      termsAndConditions: this.t('billingPayments.termsAndConditions', 'Terms & Conditions'),
    };
    const text = (value: unknown, fallback = '-') => escapeHtml(displayValue(value, fallback));
    const multiline = (value: unknown, fallback = '-') => text(value, fallback).replace(/\r?\n/g, '<br>');
    const date = (value: string | null | undefined, includeTime = false) => this.formatInvoicePrintDate(value, includeTime);
    const currency = (value: number | null | undefined) => text(this.money(value ?? 0, invoice.currencyCode));
    const lines = invoice.lines.length
      ? invoice.lines.map(line => `
          <tr>
            <td>${date(line.serviceDate)}</td>
            <td>${text(line.description)}</td>
            <td class="number">${text(line.quantity)}</td>
            <td class="number">${currency(line.unitAmount)}</td>
            <td class="number">${currency(line.taxAmount)}</td>
            <td class="number">${currency(line.netAmount)}</td>
          </tr>
        `).join('')
      : `<tr><td colspan="6" class="muted">${text(label.noInvoiceLines)}</td></tr>`;
    const taxes = invoice.taxBreakdowns.length
      ? invoice.taxBreakdowns.map(tax => `
          <tr>
            <td>${text(tax.taxName)} (${text(tax.taxPercentage)}%)</td>
            <td class="number">${currency(tax.taxableAmount)}</td>
            <td class="number">${currency(tax.taxAmount)}</td>
          </tr>
        `).join('')
      : `<tr><td colspan="3" class="muted">${text(label.noTaxBreakdown)}</td></tr>`;
    const payments = invoice.payments.length
      ? invoice.payments.map(payment => `
          <tr>
            <td>${text(payment.receiptNumber)}</td>
            <td>${text(this.paymentTypeLabel(payment.paymentType))}</td>
            <td>${text(payment.paymentMethodName)}</td>
            <td>${text(this.statusLabel(payment.paymentStatus, 'payment'))}</td>
            <td class="number">${currency(payment.paymentAmount)}</td>
            <td>${date(payment.paidOnUtc, true)}</td>
          </tr>
        `).join('')
      : `<tr><td colspan="6" class="muted">${text(label.noPaymentRecords)}</td></tr>`;
    const policyText = this.invoicePolicyText(invoice);
    const policySection = policyText
      ? `<section class="terms">
          <h2 class="section-title">${text(label.termsAndConditions)}</h2>
          <p>${multiline(policyText)}</p>
        </section>`
      : '';

    return `<!doctype html>
      <html>
        <head>
          <meta charset="utf-8">
          <title>&#8203;</title>
          <style>
            @page { size: A4 portrait; margin: 0; }
            * { box-sizing: border-box; }
            html, body { margin: 0; padding: 0; background: #fff; color: #111827; }
            body {
              font-family: Arial, "Segoe UI", sans-serif;
              font-size: 11.5px;
              line-height: 1.42;
              -webkit-print-color-adjust: exact;
              print-color-adjust: exact;
            }
            .invoice-page {
              width: 210mm;
              min-height: 297mm;
              margin: 0 auto;
              padding: 12mm;
              background: #fff;
            }
            .top-rule { height: 4px; margin-bottom: 15px; background: #0f5f94; }
            .header {
              display: grid;
              grid-template-columns: minmax(0, 1fr) 245px;
              gap: 24px;
              align-items: start;
              margin-bottom: 16px;
            }
            .kicker {
              margin: 0 0 7px;
              color: #0f5f94;
              font-size: 11px;
              font-weight: 800;
              text-transform: uppercase;
            }
            h1 {
              margin: 0 0 6px;
              color: #0b2038;
              font-size: 24px;
              line-height: 1.16;
            }
            h2 {
              margin: 0 0 8px;
              color: #0b2038;
              font-size: 14px;
            }
            p { margin: 0; color: #475569; }
            .meta {
              border: 1px solid #cbd8e5;
              background: #fbfdff;
            }
            .meta div {
              display: grid;
              grid-template-columns: 1fr;
              gap: 3px;
              padding: 8px 10px;
              border-bottom: 1px solid #dfe8f1;
            }
            .meta div:last-child { border-bottom: 0; }
            .label {
              color: #64748b;
              font-size: 10px;
              font-weight: 800;
              letter-spacing: 0.02em;
              text-transform: uppercase;
            }
            .meta strong {
              color: #111827;
              font-size: 13px;
              text-align: right;
            }
            .context {
              display: grid;
              grid-template-columns: 1fr 1fr;
              gap: 12px;
              margin-bottom: 16px;
            }
            .box {
              min-height: 116px;
              border: 1px solid #cbd8e5;
              background: #fbfdff;
              padding: 11px 12px;
              break-inside: avoid;
            }
            .box strong { color: #111827; }
            table {
              width: 100%;
              border-collapse: collapse;
              table-layout: fixed;
              page-break-inside: auto;
            }
            thead { display: table-header-group; }
            tr { page-break-inside: avoid; page-break-after: auto; }
            th {
              border: 1px solid #cbd8e5;
              background: #edf5fb;
              padding: 7px 8px;
              color: #0b3d63;
              font-size: 10.5px;
              font-weight: 800;
              text-align: left;
            }
            td {
              border: 1px solid #dfe8f1;
              padding: 7px 8px;
              color: #1f2937;
              vertical-align: top;
              overflow-wrap: anywhere;
            }
            .number {
              text-align: right;
              white-space: nowrap;
            }
            .invoice-lines th:nth-child(1) { width: 15%; }
            .invoice-lines th:nth-child(2) { width: 35%; }
            .invoice-lines th:nth-child(3) { width: 8%; }
            .summary {
              display: grid;
              grid-template-columns: minmax(0, 1fr) 280px;
              gap: 16px;
              align-items: start;
              margin-top: 16px;
            }
            .section-title {
              margin: 0 0 8px;
              color: #0b2038;
              font-size: 13px;
              font-weight: 800;
            }
            .totals {
              border: 1px solid #cbd8e5;
              background: #fff;
              break-inside: avoid;
            }
            .totals div {
              display: flex;
              justify-content: space-between;
              gap: 16px;
              padding: 8px 10px;
              border-bottom: 1px solid #dfe8f1;
            }
            .totals div:last-child { border-bottom: 0; }
            .totals span { color: #64748b; font-weight: 800; }
            .totals strong { color: #111827; }
            .totals .grand {
              background: #edf5fb;
              color: #062c55;
              font-size: 14px;
              font-weight: 900;
            }
            .payments { margin-top: 16px; break-inside: avoid; }
            .terms {
              margin-top: 16px;
              border: 1px solid #cbd8e5;
              border-left: 3px solid #0f5f94;
              background: #fbfdff;
              padding: 10px 12px;
              break-inside: auto;
            }
            .terms p {
              color: #475569;
              white-space: normal;
            }
            .footer {
              display: grid;
              grid-template-columns: minmax(0, 1fr) 250px;
              gap: 32px;
              align-items: end;
              margin-top: 34px;
              break-inside: avoid;
            }
            .signature {
              border-top: 1px solid #111827;
              padding-top: 8px;
              color: #475569;
              font-weight: 800;
              text-align: center;
            }
            .muted { color: #64748b; }
          </style>
        </head>
        <body>
          <main class="invoice-page">
            <div class="top-rule"></div>
            <header class="header">
              <section>
                <p class="kicker">${text(invoice.invoiceType === 'TaxInvoice' ? label.taxInvoice : label.invoice)}</p>
                <h1>${text(invoice.hotelName)}</h1>
                <p>${multiline(invoice.hotelAddress, this.t('billingPayments.hotelAddressNotConfigured', 'Hotel address not configured'))}</p>
                <p>${text(label.taxNo)}: ${text(invoice.hotelTaxNumber)}</p>
              </section>
              <section class="meta">
                <div><span class="label">${text(label.invoiceNumber)}</span><strong>${text(invoice.invoiceNumber)}</strong></div>
                <div><span class="label">${text(label.invoiceDate)}</span><strong>${date(invoice.invoiceDateUtc)}</strong></div>
                <div><span class="label">${text(label.status)}</span><strong>${text(this.statusLabel(invoice.invoiceStatus, 'invoice'))}</strong></div>
              </section>
            </header>

            <section class="context">
              <div class="box">
                <h2>${text(label.billTo)}</h2>
                <p><strong>${text(invoice.billingName)}</strong></p>
                <p>${multiline(invoice.billingAddress, this.t('billingPayments.noBillingAddress', 'No billing address'))}</p>
                <p>${text(label.email)}: ${text(invoice.billingEmail)}</p>
                <p>${text(label.phone)}: ${text(invoice.billingPhone || invoice.mobileNumber)}</p>
                <p>${text(label.taxNo)}: ${text(invoice.taxRegistrationNumber)}</p>
              </div>
              <div class="box">
                <h2>${text(label.stayDetails)}</h2>
                <p>${text(label.booking)}: <strong>${text(invoice.bookingNumber)}</strong></p>
                <p>${text(label.guest)}: <strong>${text(invoice.guestName)}</strong></p>
                <p>${text(label.room)}: <strong>${text(invoice.roomNumbers)}</strong></p>
                <p>${text(label.checkIn)}: <strong>${date(invoice.checkInDate)}</strong></p>
                <p>${text(label.checkout)}: <strong>${date(invoice.checkoutDate)}</strong></p>
              </div>
            </section>

            <table class="invoice-lines">
              <thead>
                <tr>
                  <th>${text(label.date)}</th>
                  <th>${text(label.description)}</th>
                  <th class="number">${text(label.qty)}</th>
                  <th class="number">${text(label.rate)}</th>
                  <th class="number">${text(label.tax)}</th>
                  <th class="number">${text(label.total)}</th>
                </tr>
              </thead>
              <tbody>${lines}</tbody>
            </table>

            <section class="summary">
              <section>
                <h2 class="section-title">${text(label.taxBreakdown)}</h2>
                <table>
                  <thead>
                    <tr><th>${text(label.tax)}</th><th class="number">${text(label.taxable)}</th><th class="number">${text(label.amount)}</th></tr>
                  </thead>
                  <tbody>${taxes}</tbody>
                </table>
              </section>
              <section class="totals">
                <div><span>${text(label.subtotal)}</span><strong>${currency(invoice.subTotalAmount)}</strong></div>
                <div><span>${text(label.discount)}</span><strong>${currency(invoice.discountAmount)}</strong></div>
                <div><span>${text(label.tax)}</span><strong>${currency(invoice.taxAmount)}</strong></div>
                <div><span>${text(label.roundOff)}</span><strong>${currency(invoice.roundOffAmount)}</strong></div>
                <div class="grand"><span>${text(label.grandTotal)}</span><strong>${currency(invoice.grandTotalAmount)}</strong></div>
                <div><span>${text(label.paid)}</span><strong>${currency(invoice.paidAmount)}</strong></div>
                <div><span>${text(label.balance)}</span><strong>${currency(invoice.balanceAmount)}</strong></div>
              </section>
            </section>

            <section class="payments">
              <h2 class="section-title">${text(label.payments)}</h2>
              <table>
                <thead>
                  <tr>
                    <th>${text(label.receipt)}</th>
                    <th>${text(label.type)}</th>
                    <th>${text(label.method)}</th>
                    <th>${text(label.status)}</th>
                    <th class="number">${text(label.amount)}</th>
                    <th>${text(label.paidOn)}</th>
                  </tr>
                </thead>
                <tbody>${payments}</tbody>
              </table>
            </section>

            ${policySection}

            <footer class="footer">
              <p>${multiline(invoice.notes || invoice.footerText || label.thankYou)}</p>
              <section class="signature">${text(label.authorizedSignature)}</section>
            </footer>
          </main>
        </body>
      </html>`;
  }

  private formatInvoicePrintDate(value: string | null | undefined, includeTime = false) {
    if (!value) {
      return '-';
    }

    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
      return escapeHtml(value);
    }

    return escapeHtml(new Intl.DateTimeFormat(this.translations.activeLanguage(), {
      dateStyle: 'medium',
      timeStyle: includeTime ? 'short' : undefined,
    }).format(date));
  }

  private compareSortValue(left: InvoiceListItem, right: InvoiceListItem) {
    const leftValue = this.sortValue(left, this.sortKey);
    const rightValue = this.sortValue(right, this.sortKey);

    if (typeof leftValue === 'number' && typeof rightValue === 'number') {
      return leftValue - rightValue;
    }

    return leftValue.toString().localeCompare(rightValue.toString(), this.translations.activeLanguage(), {
      numeric: true,
      sensitivity: 'base',
    });
  }

  private sortValue(row: InvoiceListItem, key: InvoiceSortKey): string | number {
    switch (key) {
      case 'invoiceNumber':
        return row.invoiceNumber || '';
      case 'bookingNumber':
        return row.bookingNumber || '';
      case 'billingName':
        return row.billingName || row.guestName || '';
      case 'invoiceDateUtc':
        return Date.parse(row.invoiceDateUtc || '') || 0;
      case 'billingTo':
        return this.billingToLabel(row.billingTo);
      case 'grandTotalAmount':
        return row.grandTotalAmount || 0;
      case 'paidAmount':
        return row.paidAmount || 0;
      case 'balanceAmount':
        return row.balanceAmount || 0;
      case 'invoiceStatus':
        return this.statusLabel(row.invoiceStatus, 'invoice');
    }
  }

  private defaultSortDirection(key: InvoiceSortKey): SortDirection {
    return key === 'invoiceDateUtc' || key === 'grandTotalAmount' || key === 'paidAmount' || key === 'balanceAmount'
      ? 'desc'
      : 'asc';
  }
}

function firstDayOfMonth() {
  const now = new Date();
  return toDateInput(new Date(now.getFullYear(), now.getMonth(), 1));
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const errors = response.error?.errors ? Object.values(response.error.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || response.error?.message || response.error?.detail || response.error?.title || fallback;
}

function displayValue(value: unknown, fallback = '-') {
  if (value === undefined || value === null || value === '') {
    return fallback;
  }

  return value.toString();
}

function escapeHtml(value: unknown) {
  return displayValue(value, '').replace(/[&<>"']/g, character => ({
    '&': '&amp;',
    '<': '&lt;',
    '>': '&gt;',
    '"': '&quot;',
    "'": '&#39;',
  })[character] ?? character);
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
