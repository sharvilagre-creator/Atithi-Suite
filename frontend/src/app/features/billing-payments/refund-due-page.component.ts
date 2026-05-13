import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { PaymentReceipt, RefundDueBooking } from '../../core/models/booking-payment.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { PaymentReceiptDialogComponent } from './payment-receipt-dialog.component';
import { ProcessRefundDialogComponent } from './process-refund-dialog.component';

@Component({
  selector: 'app-refund-due-page',
  standalone: true,
  imports: [CommonModule, FormsModule, ProcessRefundDialogComponent, PaymentReceiptDialogComponent],
  template: `
    <section class="ops-page">
      <header>
        <h1>Refund Due</h1>
        <div class="filters">
          <select [(ngModel)]="hotelId" (ngModelChange)="hotelChanged($event)" [disabled]="loadingLookups">
            <option value="">Select hotel</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}{{ hotel.code ? ' (' + hotel.code + ')' : '' }}</option>
            }
          </select>
          <input [(ngModel)]="search" placeholder="Booking, guest, mobile" />
          <button type="button" class="primary-btn" (click)="load()" [disabled]="!hotelId">Search</button>
        </div>
      </header>
      @if (errorMessage) { <section class="alert error">{{ errorMessage }}</section> }
      <div class="table-wrap">
        <table>
          <thead><tr><th>Booking No</th><th>Guest</th><th>Mobile</th><th>Status</th><th>Paid</th><th>Charge</th><th>Refund Due</th><th>Payment Status</th><th>Action</th></tr></thead>
          <tbody>
            @for (row of rows; track row.bookingId) {
              <tr><td>{{ row.bookingNumber }}</td><td>{{ row.guestName }}</td><td>{{ row.mobileNumber || '--' }}</td><td>{{ row.bookingStatus }}</td><td>{{ money(row.paidAmount) }}</td><td>{{ money(row.chargeAmount) }}</td><td>{{ money(row.refundDueAmount) }}</td><td>{{ row.paymentStatus }}</td><td><button type="button" class="secondary-btn" (click)="open(row)">Process Refund</button></td></tr>
            } @empty {
              <tr><td colspan="9" class="empty">No refund due bookings found.</td></tr>
            }
          </tbody>
        </table>
      </div>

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
    .ops-page { display: grid; gap: 14px; padding: 22px 18px 82px; background: #e9eaec; color: #0f1f33; }
    h1 { margin: 0; font-size: 22px; color: #031c38; text-transform: uppercase; }
    .filters { display: flex; gap: 8px; flex-wrap: wrap; margin-top: 10px; }
    input { min-height: 34px; border: 1px solid #b8c4d2; padding: 0 10px; background: #fff; }
    .primary-btn, .secondary-btn { min-height: 34px; border: 0; border-bottom: 3px solid #d9a441; padding: 0 12px; font-weight: 800; cursor: pointer; }
    .primary-btn { background: #062c55; color: #fff; }
    .secondary-btn { background: #e8eef5; color: #23364d; border-bottom-color: #8fa1b5; }
    .table-wrap { overflow: auto; background: #fff; border: 1px solid #cbd5e1; }
    table { width: 100%; border-collapse: collapse; font-size: 13px; }
    th { background: #edf2f7; color: #24364b; text-align: left; white-space: nowrap; }
    th, td { border-top: 1px solid #e2e8f0; padding: 10px; vertical-align: top; }
    .empty { color: #64748b; text-align: center; }
    .alert { border: 1px solid #fecaca; background: #fef2f2; color: #991b1b; padding: 12px; font-weight: 800; }
  `],
})
export class RefundDuePageComponent implements OnInit {
  private readonly api = inject(BookingPaymentService);
  private readonly rateInventoryApi = inject(RateInventoryService);

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  search = '';
  rows: RefundDueBooking[] = [];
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
    this.api.refundsDue(this.hotelId, { search: this.search, page: 1, pageSize: 50 }).subscribe({
      next: result => this.rows = result.items,
      error: error => this.errorMessage = apiMessage(error, 'Unable to load refund due list.'),
    });
  }

  hotelChanged(hotelId: string) {
    this.hotelId = hotelId || '';
    this.rows = [];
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
