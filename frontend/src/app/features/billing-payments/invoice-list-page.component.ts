import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { InvoiceListItem } from '../../core/models/checkout-invoice.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-invoice-list-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel invoice-list-panel">
      <header class="amenity-panel-toolbar invoice-toolbar">
        <label class="amenity-toolbar-field">
          <span>Hotel</span>
          <select class="amenity-select" name="hotelId" [(ngModel)]="hotelId" (ngModelChange)="load()">
            <option value="">Select hotel</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>From</span>
          <input class="amenity-input" name="fromDate" type="date" [(ngModel)]="fromDate" />
        </label>
        <label class="amenity-toolbar-field">
          <span>To</span>
          <input class="amenity-input" name="toDate" type="date" [(ngModel)]="toDate" />
        </label>
        <label class="amenity-toolbar-field">
          <span>Status</span>
          <select class="amenity-select" name="invoiceStatus" [(ngModel)]="invoiceStatus">
            <option value="">All</option>
            <option value="Issued">Issued</option>
            <option value="Paid">Paid</option>
            <option value="PartiallyPaid">Partially Paid</option>
            <option value="Cancelled">Cancelled</option>
            <option value="Voided">Voided</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Billing To</span>
          <select class="amenity-select" name="billingTo" [(ngModel)]="billingTo">
            <option value="">All</option>
            <option value="Guest">Guest</option>
            <option value="Corporate">Corporate</option>
            <option value="TravelAgent">Travel Agent</option>
            <option value="OTA">OTA</option>
            <option value="Company">Company</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Search</span>
          <input class="amenity-input" name="search" [(ngModel)]="search" placeholder="Invoice, booking, guest, mobile, tax no." (keyup.enter)="load()" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()" [disabled]="!hotelId">Search</button>
        </section>
      </header>

      @if (errorMessage) {
        <app-amenity-empty-state title="Unable to load invoices" [message]="errorMessage" />
      } @else if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner"></span></section>
      } @else if (!rows.length) {
        <app-amenity-empty-state title="No invoices found" message="Issued checkout invoices for the selected filters will appear here." />
      } @else {
        <section class="invoice-summary">
          <div><span>Visible</span><strong>{{ rows.length }}</strong></div>
          <div><span>Total</span><strong>{{ totalCount }}</strong></div>
          <div><span>Grand Total</span><strong>{{ money(totalGrand(), rows[0].currencyCode) }}</strong></div>
          <div><span>Balance</span><strong>{{ money(totalBalance(), rows[0].currencyCode) }}</strong></div>
        </section>

        <section class="amenity-table-wrap">
          <section class="invoice-table-scroll">
            <table class="amenity-grid invoice-grid">
              <thead>
                <tr>
                  <th>Invoice Number</th>
                  <th>Booking Number</th>
                  <th>Guest / Billing Name</th>
                  <th>Invoice Date</th>
                  <th>Billing To</th>
                  <th>Grand Total</th>
                  <th>Paid</th>
                  <th>Balance</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (row of rows; track row.invoiceId) {
                  <tr>
                    <td><strong>{{ row.invoiceNumber }}</strong></td>
                    <td>{{ row.bookingNumber }}</td>
                    <td><strong>{{ row.billingName || row.guestName }}</strong><span>{{ row.guestName }}</span></td>
                    <td>{{ row.invoiceDateUtc | date: 'mediumDate' }}</td>
                    <td>{{ row.billingTo }}</td>
                    <td>{{ money(row.grandTotalAmount, row.currencyCode) }}</td>
                    <td>{{ money(row.paidAmount, row.currencyCode) }}</td>
                    <td [class.amount-due]="row.balanceAmount > 0">{{ money(row.balanceAmount, row.currencyCode) }}</td>
                    <td>{{ row.invoiceStatus }}</td>
                    <td class="amenity-actions">
                      <a class="amenity-row-action" [routerLink]="['./', row.invoiceId, 'view']">View</a>
                      <a class="amenity-row-action" [routerLink]="['./', row.invoiceId, 'view']">Print</a>
                      <a class="amenity-row-action" [routerLink]="['./', row.invoiceId, 'view']">Download PDF</a>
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
      error: () => this.errorMessage = 'Unable to load hotels.',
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
        this.errorMessage = apiMessage(error, 'Unable to load invoices.');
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
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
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
