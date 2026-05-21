import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { HotelPaymentHistoryItem, PaymentReceipt } from '../../core/models/booking-payment.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { PaymentReceiptDialogComponent } from './payment-receipt-dialog.component';

@Component({
  selector: 'app-payment-history-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PaymentReceiptDialogComponent],
  template: `
    <section class="amenity-panel payment-history-panel">
      <header class="amenity-panel-toolbar payment-history-toolbar">
        <label class="amenity-toolbar-field">
          <span>{{ t('master.hotel', 'Hotel') }}</span>
          <select [(ngModel)]="hotelId" (ngModelChange)="hotelChanged($event)" [disabled]="loadingLookups">
            <option value="">{{ t('master.selectHotel', 'Select hotel') }}</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}{{ hotel.code ? ' (' + hotel.code + ')' : '' }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <input class="amenity-input" [(ngModel)]="receiptNumber" [placeholder]="t('billingPayments.receiptNo', 'Receipt no')" (keyup.enter)="applySearch()" />
        </label>
        <label class="amenity-toolbar-field">
          <input class="amenity-input" [(ngModel)]="transactionReference" [placeholder]="t('billingPayments.reference', 'Reference')" (keyup.enter)="applySearch()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('billingPayments.direction', 'Direction') }}</span>
          <select [(ngModel)]="paymentDirection">
            <option value="">{{ t('billingPayments.allDirections', 'All directions') }}</option>
            <option value="In">{{ paymentDirectionLabel('In') }}</option>
            <option value="Out">{{ paymentDirectionLabel('Out') }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button type="button" class="amenity-primary-button" (click)="applySearch()" [disabled]="!hotelId">{{ t('common.search', 'Search') }}</button>
        </section>
      </header>

      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.paymentHistory.unableToLoad', 'Unable to load payment history')" [message]="errorMessage" />
      } @else if (!rows.length) {
        <app-amenity-empty-state [title]="t('billingPayments.paymentHistory.noRows', 'No payment history found')" [message]="t('billingPayments.paymentHistory.empty', 'Collect a payment or adjust the filters.')" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="payment-history-table-scroll">
            <table class="amenity-grid payment-history-grid">
              <thead><tr><th>{{ t('billingPayments.receipt', 'Receipt') }}</th><th>{{ t('frontOffice.common.booking', 'Booking') }}</th><th>{{ t('frontOffice.common.guest', 'Guest') }}</th><th>{{ t('frontOffice.common.type', 'Type') }}</th><th>{{ t('billingPayments.direction', 'Direction') }}</th><th>{{ t('billingPayments.method', 'Method') }}</th><th>{{ t('billingPayments.amount', 'Amount') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('billingPayments.paidOn', 'Paid On') }}</th><th>{{ t('billingPayments.reference', 'Reference') }}</th><th>{{ t('billingPayments.common.action', 'Action') }}</th></tr></thead>
              <tbody>
                @for (row of rows; track row.paymentId) {
                  <tr>
                    <td>{{ row.receiptNumber || '--' }}</td>
                    <td>{{ row.bookingNumber }}</td>
                    <td>{{ row.guestName }}</td>
                    <td>{{ paymentTypeLabel(row.paymentType) }}</td>
                    <td>{{ paymentDirectionLabel(row.paymentDirection) }}</td>
                    <td>{{ row.paymentMethodName || '--' }}</td>
                    <td>{{ money(row.paymentAmount) }}</td>
                    <td>{{ statusLabel(row.paymentStatus, 'payment') }}</td>
                    <td>{{ row.paidOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</td>
                    <td>{{ row.transactionReference || '--' }}</td>
                    <td class="amenity-actions"><button type="button" class="amenity-row-action" (click)="openReceipt(row.paymentId)">{{ t('common.view', 'View') }}</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="pageSize" [pageSizeOptions]="[8, 20, 50, 100]" (page)="changePage($event)" />
        </section>
      }

      @if (receipt) {
        <app-payment-receipt-dialog [receipt]="receipt" (close)="receipt = null"></app-payment-receipt-dialog>
      }
    </section>
  `,
  styles: [`
    .payment-history-panel {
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
    .payment-history-toolbar { grid-template-columns: minmax(180px, 260px) minmax(220px, 30%) minmax(180px, 240px) minmax(150px, 190px) auto; }
    .payment-history-toolbar select { width: 100%; height: 38px; padding: 0 34px 0 10px; border: 1px solid #a9a9a9; border-radius: 0; background: #fff; color: #111827; font-family: Raleway, Arial, sans-serif; font-size: 13px; outline: 0; }
    .payment-history-panel .amenity-primary-button { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .payment-history-panel .amenity-table-wrap { align-self: start; border: 2px solid #062c55; background: #062c55; }
    .payment-history-panel .amenity-grid thead th { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .payment-history-panel .amenity-grid tbody tr { background: #eeeeee; }
    .payment-history-panel .amenity-grid tbody tr:nth-child(even) { background: #e0e0e0; }
    .payment-history-panel .amenity-grid tbody td { border-color: #a7a7a7; }
    .payment-history-table-scroll { overflow-x: auto; overflow-y: auto; background: #eeeeee; }
    .payment-history-grid { min-width: 1380px; }
    .payment-history-grid .amenity-actions { display: flex; gap: 8px; white-space: nowrap; }
    @media (max-width: 1280px) { .payment-history-toolbar { grid-template-columns: repeat(3, minmax(0, 1fr)); } }
    @media (max-width: 720px) { .payment-history-toolbar { grid-template-columns: 1fr; } }
  `],
})
export class PaymentHistoryPageComponent implements OnInit {
  private readonly api = inject(BookingPaymentService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly translations = inject(TranslationService);

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  receiptNumber = '';
  transactionReference = '';
  paymentDirection = '';
  rows: HotelPaymentHistoryItem[] = [];
  page = 1;
  pageSize = 8;
  totalCount = 0;
  receipt: PaymentReceipt | null = null;
  loadingLookups = false;
  errorMessage = '';

  ngOnInit() {
    this.loadHotels();
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
      return;
    }

    this.errorMessage = '';
    this.api.paymentHistory(this.hotelId, { receiptNumber: this.receiptNumber, transactionReference: this.transactionReference, paymentDirection: this.paymentDirection, page: this.page, pageSize: this.pageSize }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount ?? result.items.length;
      },
      error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.paymentHistory.loadError', 'Unable to load payment history.')),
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
    if (this.hotelId) {
      this.load();
    } else {
      this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
    }
  }

  openReceipt(paymentId: string) {
    this.errorMessage = '';
    this.api.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = apiMessage(error, this.t('billingPayments.receiptLoadError', 'Unable to load receipt.')),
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

  private loadHotels() {
    this.loadingLookups = true;
    this.rateInventoryApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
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
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
