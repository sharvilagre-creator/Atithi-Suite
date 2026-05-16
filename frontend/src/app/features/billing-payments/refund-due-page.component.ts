import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { PaymentReceipt, RefundDueBooking } from '../../core/models/booking-payment.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { PaymentReceiptDialogComponent } from './payment-receipt-dialog.component';
import { ProcessRefundDialogComponent } from './process-refund-dialog.component';

@Component({
  selector: 'app-refund-due-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, ProcessRefundDialogComponent, PaymentReceiptDialogComponent],
  template: `
    <section class="amenity-panel refund-due-panel">
      <header class="amenity-panel-toolbar refund-due-toolbar">
        <label class="amenity-toolbar-field">
          <span>Hotel</span>
          <select [(ngModel)]="hotelId" (ngModelChange)="hotelChanged($event)" [disabled]="loadingLookups">
            <option value="">Select hotel</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}{{ hotel.code ? ' (' + hotel.code + ')' : '' }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <input class="amenity-input" [(ngModel)]="search" placeholder="Booking, guest, mobile" (keyup.enter)="applySearch()" />
        </label>
        <section class="toolbar-actions">
          <button type="button" class="amenity-primary-button" (click)="applySearch()" [disabled]="!hotelId">Search</button>
        </section>
      </header>

      @if (errorMessage) {
        <app-amenity-empty-state title="Unable to load refunds due" [message]="errorMessage" />
      } @else if (!rows.length) {
        <app-amenity-empty-state title="No refund due bookings found" message="Adjust the filters or process a refund from eligible bookings." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="refund-due-table-scroll">
            <table class="amenity-grid refund-due-grid">
              <thead><tr><th>Booking No</th><th>Guest</th><th>Mobile</th><th>Status</th><th>Paid</th><th>Charge</th><th>Refund Due</th><th>Payment Status</th><th>Action</th></tr></thead>
              <tbody>
                @for (row of rows; track row.bookingId) {
                  <tr>
                    <td>{{ row.bookingNumber }}</td>
                    <td>{{ row.guestName }}</td>
                    <td>{{ row.mobileNumber || '--' }}</td>
                    <td>{{ row.bookingStatus }}</td>
                    <td>{{ money(row.paidAmount) }}</td>
                    <td>{{ money(row.chargeAmount) }}</td>
                    <td>{{ money(row.refundDueAmount) }}</td>
                    <td>{{ row.paymentStatus }}</td>
                    <td class="amenity-actions"><button type="button" class="amenity-row-action" (click)="open(row)">Process Refund</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="pageSize" [pageSizeOptions]="[8, 20, 50, 100]" (page)="changePage($event)" />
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
    .refund-due-toolbar { grid-template-columns: minmax(180px, 260px) minmax(260px, 35%) auto; }
    .refund-due-toolbar select { width: 100%; height: 38px; padding: 0 34px 0 10px; border: 1px solid #a9a9a9; border-radius: 0; background: #fff; color: #111827; font-family: Raleway, Arial, sans-serif; font-size: 13px; outline: 0; }
    .refund-due-panel .amenity-primary-button { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .refund-due-panel .amenity-table-wrap { align-self: start; border: 2px solid #062c55; background: #062c55; }
    .refund-due-panel .amenity-grid thead th { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .refund-due-panel .amenity-grid tbody tr { background: #eeeeee; }
    .refund-due-panel .amenity-grid tbody tr:nth-child(even) { background: #e0e0e0; }
    .refund-due-panel .amenity-grid tbody td { border-color: #a7a7a7; }
    .refund-due-table-scroll { overflow-x: auto; overflow-y: auto; background: #eeeeee; }
    .refund-due-grid { min-width: 1120px; }
    .refund-due-grid .amenity-actions { display: flex; gap: 8px; white-space: nowrap; }
    @media (max-width: 1280px) { .refund-due-toolbar { grid-template-columns: repeat(3, minmax(0, 1fr)); } }
    @media (max-width: 720px) { .refund-due-toolbar { grid-template-columns: 1fr; } }
  `],
})
export class RefundDuePageComponent implements OnInit {
  private readonly api = inject(BookingPaymentService);
  private readonly rateInventoryApi = inject(RateInventoryService);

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

  ngOnInit() {
    this.loadHotels();
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      this.errorMessage = 'Hotel is required.';
      return;
    }

    this.errorMessage = '';
    this.api.refundsDue(this.hotelId, { search: this.search, page: this.page, pageSize: this.pageSize }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount ?? result.items.length;
      },
      error: error => this.errorMessage = apiMessage(error, 'Unable to load refund due list.'),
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
      this.errorMessage = 'Hotel is required.';
    }
  }

  open(row: RefundDueBooking) {
    this.selectedBooking = row;
  }

  refundCompleted(paymentId: string) {
    this.selectedBooking = null;
    this.load();
    this.api.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = apiMessage(error, 'Refund processed, but receipt could not be loaded.'),
    });
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  private loadHotels() {
    this.loadingLookups = true;
    this.rateInventoryApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        if (this.hotelId) this.load();
        else this.errorMessage = 'No active hotels are available.';
      },
      error: () => {
        this.errorMessage = 'Unable to load hotels.';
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
