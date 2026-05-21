import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { InvoiceListItem } from '../../core/models/checkout-invoice.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-invoice-list-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel invoice-list-panel">
      <header class="amenity-panel-toolbar invoice-toolbar">
        <label class="amenity-toolbar-field">
          <span>{{ t('master.hotel', 'Hotel') }}</span>
          <select class="amenity-select" name="hotelId" [(ngModel)]="hotelId" (ngModelChange)="load()">
            <option value="">{{ t('master.selectHotel', 'Select hotel') }}</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('common.from', 'From') }}</span>
          <input class="amenity-input" name="fromDate" type="date" [(ngModel)]="fromDate" />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('common.to', 'To') }}</span>
          <input class="amenity-input" name="toDate" type="date" [(ngModel)]="toDate" />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('common.status', 'Status') }}</span>
          <select class="amenity-select" name="invoiceStatus" [(ngModel)]="invoiceStatus">
            <option value="">{{ t('common.all', 'All') }}</option>
            <option value="Issued">{{ statusLabel('Issued', 'invoice') }}</option>
            <option value="Paid">{{ statusLabel('Paid', 'invoice') }}</option>
            <option value="PartiallyPaid">{{ statusLabel('PartiallyPaid', 'invoice') }}</option>
            <option value="Cancelled">{{ statusLabel('Cancelled', 'invoice') }}</option>
            <option value="Voided">{{ statusLabel('Voided', 'invoice') }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('frontOffice.checkout.billingTo', 'Billing To') }}</span>
          <select class="amenity-select" name="billingTo" [(ngModel)]="billingTo">
            <option value="">{{ t('common.all', 'All') }}</option>
            <option value="Guest">{{ billingToLabel('Guest') }}</option>
            <option value="Corporate">{{ billingToLabel('Corporate') }}</option>
            <option value="TravelAgent">{{ billingToLabel('TravelAgent') }}</option>
            <option value="OTA">{{ billingToLabel('OTA') }}</option>
            <option value="Company">{{ billingToLabel('Company') }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('common.search', 'Search') }}</span>
          <input class="amenity-input" name="search" [(ngModel)]="search" [placeholder]="t('billingPayments.invoice.searchPlaceholder', 'Invoice, booking, guest, mobile, tax no.')" (keyup.enter)="load()" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()" [disabled]="!hotelId">{{ t('common.search', 'Search') }}</button>
        </section>
      </header>

      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.invoice.unableToLoad', 'Unable to load invoices')" [message]="errorMessage" />
      } @else if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner"></span></section>
      } @else if (!rows.length) {
        <app-amenity-empty-state [title]="t('billingPayments.invoice.noRows', 'No invoices found')" [message]="t('billingPayments.invoice.empty', 'Issued checkout invoices for the selected filters will appear here.')" />
      } @else {
        <section class="invoice-summary">
          <div><span>{{ t('frontOffice.common.visible', 'Visible') }}</span><strong>{{ rows.length }}</strong></div>
          <div><span>{{ t('frontOffice.common.total', 'Total') }}</span><strong>{{ totalCount }}</strong></div>
          <div><span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span><strong>{{ money(totalGrand(), rows[0].currencyCode) }}</strong></div>
          <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong>{{ money(totalBalance(), rows[0].currencyCode) }}</strong></div>
        </section>

        <section class="amenity-table-wrap">
          <section class="invoice-table-scroll">
            <table class="amenity-grid invoice-grid">
              <thead>
                <tr>
                  <th>{{ t('billingPayments.invoiceNumber', 'Invoice Number') }}</th>
                  <th>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</th>
                  <th>{{ t('billingPayments.invoice.guestBillingName', 'Guest / Billing Name') }}</th>
                  <th>{{ t('billingPayments.invoiceDate', 'Invoice Date') }}</th>
                  <th>{{ t('frontOffice.checkout.billingTo', 'Billing To') }}</th>
                  <th>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</th>
                  <th>{{ t('billingPayments.common.paid', 'Paid') }}</th>
                  <th>{{ t('frontOffice.common.balance', 'Balance') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (row of rows; track row.invoiceId) {
                  <tr>
                    <td><strong>{{ row.invoiceNumber }}</strong></td>
                    <td>{{ row.bookingNumber }}</td>
                    <td><strong>{{ row.billingName || row.guestName }}</strong><span>{{ row.guestName }}</span></td>
                    <td>{{ row.invoiceDateUtc | date: 'mediumDate' }}</td>
                    <td>{{ billingToLabel(row.billingTo) }}</td>
                    <td>{{ money(row.grandTotalAmount, row.currencyCode) }}</td>
                    <td>{{ money(row.paidAmount, row.currencyCode) }}</td>
                    <td [class.amount-due]="row.balanceAmount > 0">{{ money(row.balanceAmount, row.currencyCode) }}</td>
                    <td>{{ statusLabel(row.invoiceStatus, 'invoice') }}</td>
                    <td class="amenity-actions">
                      <a class="amenity-row-action" [routerLink]="['./', row.invoiceId, 'view']">{{ t('common.view', 'View') }}</a>
                      <a class="amenity-row-action" [routerLink]="['./', row.invoiceId, 'view']">{{ t('billingPayments.print', 'Print') }}</a>
                      <a class="amenity-row-action" [routerLink]="['./', row.invoiceId, 'view']">{{ t('billingPayments.downloadPdf', 'Download PDF') }}</a>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
        </section>
      }
    </section>
  `,
  styles: [`
    .invoice-list-panel { gap: 14px; min-height: calc(100vh - 158px); padding: 0 10px 14px; border: 1px solid #d7d7d7; background: #e0e0e0; color: #000; font-family: Raleway, Arial, sans-serif; }
    .invoice-toolbar { grid-template-columns: minmax(190px, 1.2fr) 135px 135px 150px 140px minmax(220px, 1fr) auto; align-items: end; }
    .invoice-summary { display: grid; grid-template-columns: repeat(4, minmax(140px, 1fr)); gap: 10px; }
    .invoice-summary div { border: 1px solid #c5c5c5; background: #fff; padding: 10px; }
    .invoice-summary span { display: block; color: #5f6571; font-size: 12px; font-weight: 700; }
    .invoice-summary strong { display: block; margin-top: 4px; color: #111827; font-size: 16px; font-weight: 800; }
    .invoice-table-scroll { overflow-x: auto; background: #eeeeee; }
    .invoice-grid { min-width: 1280px; }
    .invoice-grid td span { display: block; margin-top: 3px; color: #5f6571; font-size: 12px; }
    .invoice-grid .amenity-actions { display: flex; gap: 8px; white-space: nowrap; }
    .amount-due { color: #991b1b !important; font-weight: 800; }
    @media (max-width: 1280px) { .invoice-toolbar { grid-template-columns: repeat(3, minmax(0, 1fr)); } }
    @media (max-width: 760px) { .invoice-toolbar, .invoice-summary { grid-template-columns: 1fr; } }
  `],
})
export class InvoiceListPageComponent implements OnInit {
  private readonly invoiceApi = inject(CheckoutInvoiceService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly translations = inject(TranslationService);

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  fromDate = firstDayOfMonth();
  toDate = toDateInput(new Date());
  invoiceStatus = '';
  billingTo = '';
  search = '';
  rows: InvoiceListItem[] = [];
  totalCount = 0;
  loading = false;
  errorMessage = '';

  ngOnInit() {
    this.rateInventoryApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        if (this.hotelId) this.load();
      },
      error: () => this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.'),
    });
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
      pageNumber: 1,
      pageSize: 100,
    }).subscribe({
      next: response => {
        this.rows = response.items;
        this.totalCount = response.totalCount;
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('billingPayments.invoice.loadError', 'Unable to load invoices.'));
        this.loading = false;
      },
    });
  }

  totalGrand() {
    return this.rows.reduce((total, row) => total + (row.grandTotalAmount || 0), 0);
  }

  totalBalance() {
    return this.rows.reduce((total, row) => total + (row.balanceAmount || 0), 0);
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

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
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

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
