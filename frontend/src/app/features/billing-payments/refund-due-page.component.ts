import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { PaymentReceipt, RefundDueBooking } from '../../core/models/booking-payment.model';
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
import { PaymentReceiptDialogComponent } from './payment-receipt-dialog.component';
import { ProcessRefundDialogComponent } from './process-refund-dialog.component';

@Component({
  selector: 'app-refund-due-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScrollColumnsComponent, ProcessRefundDialogComponent, PaymentReceiptDialogComponent],
  template: `
    <section class="amenity-panel refund-due-panel billing-page-shell">
      <header class="billing-page-header">
        <section>
          <span>{{ t('billingPayments.moduleTitle', 'Billing & Payments') }}</span>
          <h1>{{ t('billingPayments.refundDue.title', 'Refunds Due') }}</h1>
        </section>
        <strong>{{ totalCount }} {{ t('common.records', 'records') }}</strong>
      </header>

      <section class="billing-page-toolbar-card">
        <header class="amenity-panel-toolbar refund-due-toolbar">
          <label class="amenity-toolbar-field">
            <input class="amenity-input" [(ngModel)]="search" [placeholder]="t('frontOffice.common.searchBookingGuestMobile', 'Booking, guest, mobile')" (keyup.enter)="applySearch()" />
          </label>
          <section class="toolbar-actions">
            <button type="button" class="amenity-primary-button" (click)="applySearch()" [disabled]="!hotelId">{{ t('common.search', 'Search') }}</button>
          </section>
        </header>
      </section>
      @if (noticeMessage) {
        <p class="refund-due-notice">{{ noticeMessage }}</p>
      }

      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.refundDue.unableToLoad', 'Unable to load refunds due')" [message]="errorMessage" />
      } @else if (!rows.length) {
        <app-amenity-empty-state [title]="t('billingPayments.refundDue.noRows', 'No refund due bookings found')" [message]="t('billingPayments.refundDue.empty', 'Adjust the filters or process a refund from eligible bookings.')" />
      } @else {
        <section class="amenity-table-wrap billing-table-shell">
          <app-pms-scroll-columns title="Refunds Due" />
          <section class="refund-due-table-scroll billing-table-scroll">
            <table class="amenity-grid refund-due-grid">
              <thead><tr><th>{{ t('frontOffice.common.bookingNo', 'Booking No') }}</th><th>{{ t('frontOffice.common.guest', 'Guest') }}</th><th>{{ t('frontOffice.common.mobile', 'Mobile') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('billingPayments.common.paid', 'Paid') }}</th><th>{{ t('billingPayments.charge', 'Charge') }}</th><th>{{ t('billingPayments.refundDue.title', 'Refund Due') }}</th><th>{{ t('payment.status', 'Payment Status') }}</th><th>{{ t('billingPayments.common.action', 'Action') }}</th></tr></thead>
              <tbody>
                @for (row of rows; track row.bookingId) {
                  <tr>
                    <td>{{ row.bookingNumber }}</td>
                    <td>{{ row.guestName }}</td>
                    <td>{{ row.mobileNumber || '--' }}</td>
                    <td>{{ statusLabel(row.bookingStatus, 'booking') }}</td>
                    <td>{{ money(row.paidAmount) }}</td>
                    <td>{{ money(row.chargeAmount) }}</td>
                    <td>{{ money(row.refundDueAmount) }}</td>
                    <td>{{ statusLabel(row.paymentStatus, 'payment') }}</td>
                    <td class="amenity-actions"><button type="button" class="amenity-row-action" (click)="open(row)">{{ t('billingPayments.processRefund', 'Process Refund') }}</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="pageSize" [pageSizeOptions]="[8, 20, 50, 100]" [showScrollActions]="false" (page)="changePage($event)" />
        </section>
      }

      @if (selectedBooking) {
        <app-process-refund-dialog
          [booking]="selectedBooking"
          (close)="selectedBooking = null"
          (completed)="refundCompleted($event.paymentId)">
        </app-process-refund-dialog>
      }

      @if (receipt) {
        <app-payment-receipt-dialog [receipt]="receipt" (close)="receipt = null"></app-payment-receipt-dialog>
      }
    </section>
  `,
  styles: [`
    .refund-due-panel {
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
    .refund-due-toolbar { grid-template-columns: minmax(280px, 1fr) auto; }
    .refund-due-toolbar .amenity-toolbar-field { max-width: 520px; }
    .refund-due-toolbar select { width: 100%; height: 38px; padding: 0 34px 0 10px; border: 1px solid #a9a9a9; border-radius: 0; background: #fff; color: #111827; font-family: Raleway, Arial, sans-serif; font-size: 13px; outline: 0; }
    .refund-due-panel .amenity-primary-button { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .refund-due-panel .amenity-table-wrap { align-self: start; }
    .refund-due-notice { margin: 0; border: 1px solid #7dd3c7; background: #ecfdf9; padding: 10px 12px; color: #065f56; font-weight: 800; }
    .refund-due-table-scroll { overflow-x: auto; overflow-y: auto; background: var(--atithi-list-table-row-background-color); }
    .refund-due-grid { min-width: 1120px; }
    .refund-due-grid .amenity-actions { display: flex; gap: 8px; white-space: nowrap; }
    @media (max-width: 720px) { .refund-due-toolbar { grid-template-columns: 1fr; } }
  `],
})
export class RefundDuePageComponent implements OnInit, OnDestroy {
  private readonly api = inject(BookingPaymentService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  search = '';
  rows: RefundDueBooking[] = [];
  page = 1;
  pageSize = 8;
  totalCount = 0;
  selectedBooking: RefundDueBooking | null = null;
  receipt: PaymentReceipt | null = null;
  loadingLookups = false;
  errorMessage = '';
  noticeMessage = '';

  ngOnInit() {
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
    this.api.refundsDue(this.hotelId, { search: this.search, page: this.page, pageSize: this.pageSize }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount ?? result.items.length;
      },
      error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.refundDue.loadError', 'Unable to load refund due list.')),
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

  open(row: RefundDueBooking) {
    this.selectedBooking = row;
  }

  refundCompleted(paymentId: string) {
    this.selectedBooking = null;
    this.load();
    if (!paymentId) {
      this.noticeMessage = this.t('billingPayments.refundDue.gatewayPending', 'Refund request sent to the gateway. Refund due will update after provider confirmation.');
      return;
    }

    this.noticeMessage = '';
    this.api.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.refundDue.receiptLoadError', 'Refund processed, but receipt could not be loaded.')),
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
    const config = this.refundDueShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private refundDueShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'billing-payments-refunds-due',
      title: this.t('billingPayments.filtersTitle', 'Billing and payment filters'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          width: 'lg',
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
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] || '';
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
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
