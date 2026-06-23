import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import type { BookingPaymentDueItem, PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScrollColumnsComponent } from '../../shared/components/pms-scroll-columns/pms-scroll-columns.component';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { CollectPaymentDialogComponent } from './collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from './payment-receipt-dialog.component';

@Component({
  selector: 'app-payment-collection-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScrollColumnsComponent, CollectPaymentDialogComponent, PaymentReceiptDialogComponent],
  template: `
    <section class="amenity-panel payment-collection-panel billing-page-shell">
      <header class="billing-page-header">
        <section>
          <span>{{ t('billingPayments.moduleTitle', 'Billing & Payments') }}</span>
          <h1>{{ t('billingPayments.paymentCollection.title', 'Payment Collection') }}</h1>
        </section>
        <strong>{{ totalCount }} {{ t('common.records', 'records') }}</strong>
      </header>

      <section class="billing-page-toolbar-card">
        <header class="amenity-panel-toolbar payment-collection-toolbar">
          <label class="amenity-toolbar-field">
            <input class="amenity-input" [(ngModel)]="search" [placeholder]="t('frontOffice.common.searchBookingGuestMobile', 'Booking, guest, mobile')" (keyup.enter)="applySearch()" />
          </label>
          <section class="toolbar-actions">
            <button type="button" class="amenity-primary-button" (click)="applySearch()" [disabled]="!hotelId">{{ t('common.search', 'Search') }}</button>
          </section>
        </header>
      </section>

      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.paymentCollection.unableToLoad', 'Unable to load payment collection')" [message]="errorMessage" />
      } @else if (!rows.length) {
        <app-amenity-empty-state [title]="t('billingPayments.paymentCollection.noRows', 'No balance-due bookings found')" [message]="t('billingPayments.paymentCollection.empty', 'Adjust the filters or create a booking with pending payment.')" />
      } @else {
        <section class="amenity-table-wrap billing-table-shell">
          <app-pms-scroll-columns title="Payment Collection" />
          <section class="payment-collection-table-scroll billing-table-scroll">
            <table class="amenity-grid payment-collection-grid">
              <thead>
                <tr>
                  <th>{{ t('frontOffice.common.bookingNo', 'Booking No') }}</th><th>{{ t('frontOffice.common.guest', 'Guest') }}</th><th>{{ t('frontOffice.common.mobile', 'Mobile') }}</th><th>{{ t('frontOffice.common.checkIn', 'Check-in') }}</th><th>{{ t('frontOffice.common.checkout', 'Checkout') }}</th>
                  <th>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</th><th>{{ t('billingPayments.common.paid', 'Paid') }}</th><th>{{ t('frontOffice.common.balance', 'Balance') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('billingPayments.common.action', 'Action') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (row of rows; track row.bookingId) {
                  <tr>
                    <td>{{ row.bookingNumber }}</td>
                    <td>{{ row.guestName || '--' }}</td>
                    <td>{{ row.mobileNumber || '--' }}</td>
                    <td>{{ row.checkInDate }}</td>
                    <td>{{ row.checkoutDate }}</td>
                    <td>{{ money(row.grandTotalAmount) }}</td>
                    <td>{{ money(row.paidAmount) }}</td>
                    <td>{{ money(row.balanceAmount) }}</td>
                    <td>{{ statusLabel(row.paymentStatus, 'payment') }}</td>
                    <td class="amenity-actions"><button type="button" class="amenity-row-action" (click)="open(row)">{{ t('billingPayments.collect', 'Collect') }}</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="pageSize" [pageSizeOptions]="[8, 20, 50, 100]" [showScrollActions]="false" (page)="changePage($event)" />
        </section>
      }

      @if (selectedSummary) {
        <app-collect-payment-dialog
          [summary]="selectedSummary"
          [defaultAmount]="defaultPaymentAmount"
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
    .payment-collection-panel {
      --amenity-navy: #062c55;
      --amenity-gold-dark: #b98422;
      --amenity-line: #a7a7a7;
      --atithi-grid-header-background-color: #062c55;
      --atithi-grid-row-background-color: #eeeeee;
      --atithi-grid-row-alt-background-color: #e0e0e0;
      gap: 14px;
      padding: 0 10px 14px;
      border: 1px solid #d7d7d7;
      background: #e0e0e0;
      color: #000;
      font-family: Raleway, Arial, sans-serif;
      align-content: start;
    }
    .payment-collection-toolbar { grid-template-columns: minmax(280px, 1fr) auto; }
    .payment-collection-toolbar .amenity-toolbar-field { max-width: 520px; }
    .payment-collection-toolbar select { width: 100%; height: 38px; padding: 0 34px 0 10px; border: 1px solid #a9a9a9; border-radius: 0; background: #fff; color: #111827; font-family: Raleway, Arial, sans-serif; font-size: 13px; outline: 0; }
    .payment-collection-panel .amenity-primary-button { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .payment-collection-panel .amenity-table-wrap { align-self: start; }
    .payment-collection-table-scroll { overflow-x: auto; overflow-y: auto; background: var(--atithi-list-table-row-background-color); }
    .payment-collection-grid { min-width: 1240px; }
    .payment-collection-grid .amenity-actions { display: flex; gap: 8px; white-space: nowrap; }
    @media (max-width: 720px) { .payment-collection-toolbar { grid-template-columns: 1fr; } }
  `],
})
export class PaymentCollectionPageComponent implements OnInit, OnDestroy {
  private readonly api = inject(BookingPaymentService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;
  private readonly directBookingId = this.route.snapshot.paramMap.get('bookingId') || this.route.snapshot.queryParamMap.get('bookingId') || '';

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  paymentStatus = '';
  search = '';
  rows: BookingPaymentDueItem[] = [];
  page = 1;
  pageSize = 8;
  totalCount = 0;
  selectedSummary: PaymentSummary | null = null;
  defaultPaymentAmount: number | null = null;
  receipt: PaymentReceipt | null = null;
  loadingLookups = false;
  errorMessage = '';

  ngOnInit() {
    this.defaultPaymentAmount = positiveNumber(this.route.snapshot.queryParamMap.get('amount'));
    if (this.directBookingId) {
      this.search = this.directBookingId;
      this.openBookingPayment(this.directBookingId, this.defaultPaymentAmount);
    }
    this.registerShellFilters();
    this.loadHotels();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
      return;
    }

    this.errorMessage = '';
    this.api.bookingsDue(this.hotelId, { paymentStatus: this.paymentStatus, search: this.search, page: this.page, pageSize: this.pageSize }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount ?? result.items.length;
      },
      error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.paymentCollection.loadError', 'Unable to load payment collection list.')),
    });
  }

  applySearch() {
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  hotelChanged(hotelId: string) {
    this.hotelId = hotelId || '';
    this.rows = [];
    this.page = 1;
    this.registerShellFilters();
    if (this.hotelId) {
      this.load();
    } else {
      this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
    }
  }

  open(row: BookingPaymentDueItem) {
    this.openBookingPayment(row.bookingId);
  }

  private openBookingPayment(bookingId: string, defaultAmount: number | null = null) {
    const normalizedBookingId = bookingId.trim();
    if (!normalizedBookingId) return;
    this.errorMessage = '';
    this.defaultPaymentAmount = defaultAmount;
    this.api.summary(normalizedBookingId).subscribe({
      next: summary => this.selectedSummary = summary,
      error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.paymentCollection.openError', 'Unable to open payment collection.')),
    });
  }

  paymentCompleted(paymentId: string) {
    this.selectedSummary = null;
    this.load();
    this.api.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.paymentCollection.receiptLoadError', 'Payment collected, but receipt could not be loaded.')),
    });
  }

  money(value: number) {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  statusLabel(value: string | null | undefined, group: 'payment' | 'booking' | 'invoice') {
    if (!value) {
      return '--';
    }

    return this.t(`status.${group}.${enumKey(value)}`, value);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private loadHotels() {
    this.loadingLookups = true;
    this.rateInventoryApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        this.registerShellFilters();
        if (this.hotelId) this.load();
        else this.errorMessage = this.t('billingPayments.noActiveHotels', 'No active hotels are available.');
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.');
      },
      complete: () => {
        this.loadingLookups = false;
      },
    });
  }

  private registerShellFilters(): void {
    const config = this.paymentCollectionShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private paymentCollectionShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'billing-payments-payment-collection',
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
          id: 'paymentStatus',
          label: this.t('common.status', 'Status'),
          type: 'select',
          options: this.paymentStatusOptions(),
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
      paymentStatus: this.paymentStatus,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] || '';
    this.paymentStatus = values['paymentStatus'] || '';
    this.rows = [];
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.selectHotel', 'Select hotel'), value: '' },
      ...this.hotels.map(hotel => ({ label: `${hotel.name}${hotel.code ? ' (' + hotel.code + ')' : ''}`, value: hotel.id })),
    ];
  }

  private paymentStatusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('billingPayments.allPaymentStatus', 'All payment status'), value: '' },
      { label: this.statusLabel('Unpaid', 'payment'), value: 'Unpaid' },
      { label: this.statusLabel('PartiallyPaid', 'payment'), value: 'PartiallyPaid' },
      { label: this.statusLabel('RefundDue', 'payment'), value: 'RefundDue' },
    ];
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}

function positiveNumber(value: string | null) {
  const parsed = Number(value);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : null;
}
