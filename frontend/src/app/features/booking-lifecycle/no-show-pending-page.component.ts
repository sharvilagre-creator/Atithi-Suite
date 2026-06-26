import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { NoShowCandidate, NoShowQuoteResponse } from '../../core/models/booking-lifecycle.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { BookingLifecycleService } from '../../core/services/booking-lifecycle.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-no-show-pending-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="ops-page">
      <header class="ops-header">
        <div>
          <h1>{{ t('frontOffice.noShowPending.title', 'No-show Pending') }}</h1>
          <p>{{ t('frontOffice.noShowPending.subtitle', 'Confirmed bookings where the expected check-in date has passed and the guest has not checked in.') }}</p>
        </div>
        <button type="button" class="primary-btn" (click)="load()" [disabled]="loading || !hotelId">{{ t('frontOffice.common.refresh', 'Refresh') }}</button>
      </header>

      <section class="filters">
        <label>
          <span>{{ t('master.hotel', 'Hotel') }}</span>
          <select [(ngModel)]="hotelId" name="hotelId" (ngModelChange)="load()" [disabled]="loadingLookups">
            <option value="">{{ t('master.selectHotel', 'Select hotel') }}</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ t('frontOffice.common.date', 'Date') }}</span>
          <input type="date" [(ngModel)]="selectedDate" name="selectedDate" />
        </label>
        <div class="filter-actions">
          <button type="button" class="primary-btn" (click)="load()" [disabled]="loading || !hotelId">{{ t('common.search', 'Search') }}</button>
        </div>
      </section>

      @if (errorMessage) {
        <section class="alert error">{{ errorMessage }}</section>
      }

      <section class="grid-panel">
        @if (loading) {
          <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
        } @else if (!items.length) {
          <div class="empty-state">
            <h2>{{ t('frontOffice.noShowPending.emptyTitle', 'No pending no-shows') }}</h2>
            <p>{{ t('frontOffice.noShowPending.emptyMessage', 'There are no confirmed arrivals pending no-show action for this date.') }}</p>
          </div>
        } @else {
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{{ t('frontOffice.common.bookingNo', 'Booking No') }}</th>
                  <th>{{ t('frontOffice.common.guest', 'Guest') }}</th>
                  <th>{{ t('frontOffice.common.mobile', 'Mobile') }}</th>
                  <th>{{ t('frontOffice.common.checkIn', 'Check-in') }}</th>
                  <th>{{ t('frontOffice.common.checkout', 'Checkout') }}</th>
                  <th>{{ t('frontOffice.noShowPending.eta', 'ETA') }}</th>
                  <th>{{ t('frontOffice.common.payment', 'Payment') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('status.payment.paid', 'Paid') }}</th>
                  <th>{{ t('frontOffice.common.balance', 'Balance') }}</th>
                  <th>{{ t('common.actions', 'Action') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (booking of pagedItems; track booking.bookingId) {
                  <tr>
                    <td [attr.data-label]="t('frontOffice.common.bookingNo', 'Booking No')"><button type="button" class="link-btn" (click)="view(booking)">{{ booking.bookingNumber }}</button></td>
                    <td [attr.data-label]="t('frontOffice.common.guest', 'Guest')">{{ booking.guestName || '--' }}</td>
                    <td [attr.data-label]="t('frontOffice.common.mobile', 'Mobile')">{{ booking.mobileNumber || '--' }}</td>
                    <td [attr.data-label]="t('frontOffice.common.checkIn', 'Check-in')">{{ booking.checkInDate }}</td>
                    <td [attr.data-label]="t('frontOffice.common.checkout', 'Checkout')">{{ booking.checkoutDate }}</td>
                    <td [attr.data-label]="t('frontOffice.noShowPending.eta', 'ETA')">{{ booking.expectedArrivalTime || '--' }}</td>
                    <td [attr.data-label]="t('frontOffice.common.payment', 'Payment')"><span class="badge payment">{{ label(booking.paymentStatus, 'payment') }}</span></td>
                    <td [attr.data-label]="t('common.status', 'Status')"><span class="badge booking">{{ label(booking.bookingStatus, 'booking') }}</span></td>
                    <td [attr.data-label]="t('status.payment.paid', 'Paid')">{{ money(booking.paidAmount) }}</td>
                    <td [attr.data-label]="t('frontOffice.common.balance', 'Balance')">{{ money(booking.balanceAmount) }}</td>
                    <td [attr.data-label]="t('common.actions', 'Action')">
                      <button type="button" class="secondary-btn small" (click)="openNoShow(booking)">{{ t('frontOffice.noShowPending.markNoShow', 'Mark No-show') }}</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <app-amenity-pager
            [length]="items.length"
            [pageIndex]="pageIndex"
            [pageSize]="pageSize"
            [pageSizeOptions]="[20, 50, 100]"
            [enableExport]="false"
            [enableDomSorting]="false"
            (page)="changePage($event)"
          />
        }
      </section>

      @if (selected) {
        <section class="modal-backdrop" role="presentation">
          <form class="modal-panel" (ngSubmit)="confirmNoShow()">
            <header>
              <h2>{{ t('frontOffice.noShowPending.markAsNoShow', 'Mark as No-show') }}</h2>
              <button type="button" class="icon-btn" (click)="closeNoShow()" [attr.aria-label]="t('frontOffice.common.close', 'Close')">x</button>
            </header>
            <dl>
              <div><dt>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</dt><dd>{{ selected.bookingNumber }}</dd></div>
              <div><dt>{{ t('frontOffice.common.guest', 'Guest') }}</dt><dd>{{ selected.guestName || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ selected.checkInDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ selected.checkoutDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.paidAmount', 'Paid Amount') }}</dt><dd>{{ money(selected.paidAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(selected.balanceAmount) }}</dd></div>
            </dl>
            <label>
              <span>{{ t('master.remarks', 'Remarks') }} *</span>
              <textarea [(ngModel)]="remarks" name="remarks" rows="3" required maxlength="500"></textarea>
            </label>
            @if (quote) {
              <section class="quote-grid">
                <div><span>{{ t('frontOffice.common.noShowPolicy', 'No-show Policy') }}</span><strong>{{ quote.policyName }}</strong></div>
                <div><span>{{ t('frontOffice.noShowPending.noShowCharge', 'No-show Charge') }}</span><strong>{{ money(quote.noShowCharge) }}</strong></div>
                <div><span>{{ t('frontOffice.noShowPending.refundDue', 'Refund Due') }}</span><strong>{{ money(quote.refundDueAmount) }}</strong></div>
                <div><span>{{ t('frontOffice.noShowPending.balanceToCollect', 'Balance to Collect') }}</span><strong>{{ money(quote.balanceToCollect) }}</strong></div>
                <div><span>{{ t('frontOffice.noShowPending.inventoryRelease', 'Inventory Release') }}</span><strong>{{ quote.inventoryWillBeReleased ? t('common.yes', 'Yes') : t('common.no', 'No') }}</strong></div>
              </section>
            }
            @if (modalMessage) {
              <p class="alert" [class.error]="modalError">{{ modalMessage }}</p>
            }
            <footer>
              <button type="button" class="secondary-btn" (click)="previewNoShow()" [disabled]="modalLoading || !remarks.trim()">{{ t('frontOffice.noShowPending.previewCharges', 'Preview Charges') }}</button>
              <button type="submit" class="primary-btn" [disabled]="modalLoading || !quote || !remarks.trim()">{{ t('frontOffice.noShowPending.confirmNoShow', 'Confirm No-show') }}</button>
              <button type="button" class="secondary-btn" (click)="closeNoShow()">{{ t('frontOffice.common.close', 'Close') }}</button>
            </footer>
          </form>
        </section>
      }
    </section>
  `,
  styles: [`
    .ops-page { display: grid; gap: 14px; padding: 22px 18px 82px; background: #e9eaec; color: #0f1f33; min-width: 0; }
    .ops-header { display: flex; justify-content: space-between; gap: 16px; align-items: flex-start; }
    h1 { margin: 0; font-size: 22px; color: #031c38; text-transform: uppercase; }
    .ops-header p { margin: 6px 0 0; color: #5f6b7a; font-size: 13px; }
    .filters { display: grid; grid-template-columns: minmax(220px, 1fr) 180px auto; gap: 10px; border: 1px solid #cbd5e1; background: #f8fafc; padding: 12px; align-items: end; min-width: 0; }
    label { display: grid; gap: 5px; color: #475569; font-size: 12px; font-weight: 800; }
    input, select, textarea { width: 100%; min-width: 0; border: 1px solid #b7c2d0; background: #fff; padding: 9px 10px; font: inherit; font-size: 13px; }
    .primary-btn, .secondary-btn, .icon-btn { min-height: 34px; border: 0; border-bottom: 3px solid #d9a441; padding: 0 12px; font-weight: 800; cursor: pointer; white-space: nowrap; }
    .primary-btn { background: #062c55; color: #fff; }
    .secondary-btn, .icon-btn { background: #e8eef5; color: #23364d; border-bottom-color: #8fa1b5; }
    .small { min-height: 30px; padding: 0 9px; font-size: 12px; }
    button:disabled { cursor: not-allowed; opacity: .55; }
    .alert { margin: 0; border: 1px solid #bfdbfe; background: #eff6ff; color: #1e3a8a; padding: 10px; font-weight: 800; }
    .alert.error { border-color: #fecaca; background: #fef2f2; color: #991b1b; }
    .grid-panel { border: 1px solid var(--atithi-list-table-border-color, #b9cfdf); border-top: 2px solid var(--atithi-list-table-accent-color, #0b6fa4); background: var(--atithi-list-table-row-background-color, #fff); min-width: 0; }
    .table-wrap { overflow: auto; max-height: calc(100vh - 260px); }
    table { width: 100%; border-collapse: collapse; background: var(--atithi-list-table-row-background-color, #fff); color: var(--atithi-list-table-cell-text-color, #0f172a); font-size: 13px; }
    th { position: sticky; top: 0; border-bottom: 1px solid var(--atithi-list-table-border-color, #b9cfdf); background: var(--atithi-list-table-header-background-color, #edf5fb); color: var(--atithi-list-table-header-text-color, #0b3d63); text-align: left; white-space: nowrap; }
    th, td { padding: 10px; vertical-align: top; }
    td { border-bottom: 1px solid var(--atithi-list-table-cell-border-color, #dfeaf3); color: var(--atithi-list-table-cell-text-color, #0f172a); overflow-wrap: anywhere; }
    tbody tr:nth-child(even) { background: var(--atithi-list-table-row-alt-background-color, #f8fbfe); }
    tbody tr:hover { background: var(--atithi-list-table-row-hover-background-color, #edf7fc); }
    .link-btn { border: 0; background: transparent; color: var(--atithi-list-table-header-text-color, #0b3d63); font-weight: 800; cursor: pointer; padding: 0; }
    .badge { display: inline-flex; border: 1px solid #cbd5e1; background: #eef2f7; padding: 4px 7px; font-size: 12px; font-weight: 800; white-space: nowrap; }
    .badge.booking { border-color: #bfdbfe; background: #eff6ff; color: #1e3a8a; }
    .badge.payment { border-color: #bbf7d0; background: #f0fdf4; color: #166534; }
    .loading-row, .empty-state { min-height: 220px; display: grid; place-items: center; text-align: center; }
    .loading-row span { width: 28px; height: 28px; border: 3px solid #cbd5e1; border-top-color: #062c55; border-radius: 50%; animation: spin .8s linear infinite; }
    .empty-state h2 { margin: 0; font-size: 16px; }
    .empty-state p { margin: 6px 0 0; color: #64748b; }
    .modal-backdrop { position: fixed; inset: 0; z-index: 50; display: grid; place-items: center; background: rgba(15, 23, 42, .42); padding: 18px; }
    .modal-panel { width: min(640px, 100%); max-height: 92vh; overflow: auto; background: #fff; border: 1px solid #cbd5e1; padding: 16px; display: grid; gap: 12px; }
    .modal-panel header, .modal-panel footer { display: flex; justify-content: space-between; gap: 8px; align-items: center; flex-wrap: wrap; }
    .modal-panel h2 { margin: 0; color: #031c38; font-size: 18px; text-transform: uppercase; }
    dl, .quote-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 8px; margin: 0; }
    dl div, .quote-grid div { border: 1px solid #e2e8f0; padding: 9px; }
    dt, .quote-grid span { color: #64748b; font-size: 12px; font-weight: 800; }
    dd, .quote-grid strong { margin: 2px 0 0; display: block; color: #0f172a; font-size: 14px; }
    .icon-btn { width: 34px; padding: 0; }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 820px) {
      .ops-page { padding: 14px 10px 72px; }
      .ops-header { display: grid; }
      .ops-header > button, .filter-actions button { width: 100%; }
      .filters { grid-template-columns: minmax(0, 1fr) minmax(150px, 220px); }
      .filter-actions { grid-column: 1 / -1; }
      .table-wrap { max-height: none; overflow: visible; }
      table, thead, tbody, tr, td { display: block; }
      table { border-collapse: separate; border-spacing: 0; }
      thead { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); }
      tbody { display: grid; gap: 10px; padding: 10px; background: #f8fafc; }
      tbody tr { border: 1px solid #cbd5e1; background: #fff; padding: 8px 10px; }
      td { display: grid; grid-template-columns: minmax(112px, 38%) minmax(0, 1fr); gap: 10px; border-top: 1px solid #edf2f7; padding: 8px 0; align-items: start; }
      td:first-child { border-top: 0; }
      td::before { content: attr(data-label); color: #64748b; font-size: 12px; font-weight: 800; }
      td[data-label="Action"] { align-items: stretch; }
      td[data-label="Action"] .secondary-btn { width: 100%; white-space: normal; }
      dl, .quote-grid { grid-template-columns: 1fr; }
    }
    @media (max-width: 520px) {
      h1 { font-size: 19px; }
      .filters { grid-template-columns: 1fr; }
      td { grid-template-columns: 1fr; gap: 4px; }
      .modal-backdrop { align-items: start; padding: 10px; overflow: auto; }
      .modal-panel footer { display: grid; grid-template-columns: 1fr; }
      .modal-panel footer button { width: 100%; white-space: normal; }
    }
  `],
})
export class NoShowPendingPageComponent implements OnInit {
  private readonly lifecycleApi = inject(BookingLifecycleService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  selectedDate = todayInput();
  items: NoShowCandidate[] = [];
  page = 1;
  pageSize = 20;
  loading = false;
  loadingLookups = false;
  errorMessage = '';

  selected: NoShowCandidate | null = null;
  quote: NoShowQuoteResponse | null = null;
  remarks = '';
  modalLoading = false;
  modalMessage = '';
  modalError = false;
  private requestedBookingId = '';

  get pageCount() {
    return Math.max(1, Math.ceil(this.items.length / this.pageSize));
  }

  get pageIndex() {
    return Math.min(this.page, this.pageCount) - 1;
  }

  get pagedItems() {
    const start = this.pageIndex * this.pageSize;
    return this.items.slice(start, start + this.pageSize);
  }

  ngOnInit() {
    const params = this.route.snapshot.queryParamMap;
    const requestedHotelId = params.get('hotelId') || '';
    this.requestedBookingId = params.get('bookingId') || '';
    this.selectedDate = params.get('date') || this.selectedDate;

    this.loadingLookups = true;
    this.rateInventoryApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = requestedHotelId || hotels[0]?.id || '';
        if (this.hotelId) this.load();
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.');
      },
      complete: () => {
        this.loadingLookups = false;
      },
    });
  }

  load() {
    if (!this.hotelId) {
      this.items = [];
      this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
      return;
    }

    this.loading = true;
    this.errorMessage = '';
    this.resetPagination();
    this.lifecycleApi.noShowCandidates(this.hotelId, this.selectedDate).subscribe({
      next: response => {
        this.items = response.items;
        this.openRequestedBooking();
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.noShowPending.loadFailed', 'Unable to load no-show candidates.'));
        this.loading = false;
      },
    });
  }

  openNoShow(booking: NoShowCandidate) {
    this.selected = booking;
    this.quote = null;
    this.remarks = '';
    this.modalMessage = '';
    this.modalError = false;
  }

  closeNoShow() {
    this.selected = null;
    this.quote = null;
    this.remarks = '';
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
  }

  previewNoShow() {
    if (!this.selected || !this.remarks.trim()) return;
    this.modalLoading = true;
    this.modalMessage = '';
    this.lifecycleApi.noShowQuote(this.selected.bookingId, {
      markedOnUtc: new Date().toISOString(),
      remarks: this.remarks,
    }).subscribe({
      next: quote => {
        this.quote = quote;
        this.modalLoading = false;
      },
      error: error => {
        this.modalMessage = apiMessage(error, this.t('frontOffice.noShowPending.previewFailed', 'Unable to preview no-show charges.'));
        this.modalError = true;
        this.modalLoading = false;
      },
    });
  }

  confirmNoShow() {
    if (!this.selected || !this.quote || !this.remarks.trim()) return;
    this.modalLoading = true;
    this.modalMessage = '';
    this.lifecycleApi.markNoShow(this.selected.bookingId, {
      rowVersion: this.quote.rowVersion || this.selected.rowVersion,
      noShowReason: this.remarks,
      noShowRemarks: this.remarks,
    }).subscribe({
      next: () => {
        this.modalLoading = false;
        this.closeNoShow();
        this.load();
      },
      error: error => {
        this.modalMessage = apiMessage(error, this.t('frontOffice.noShowPending.markFailed', 'Unable to mark no-show.'));
        this.modalError = true;
        this.modalLoading = false;
      },
    });
  }

  view(booking: NoShowCandidate) {
    this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'view']);
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  label(value?: string | null, group: 'booking' | 'payment' = 'booking') {
    if (!value) {
      return '--';
    }

    return this.translations.translateOrDefault(`status.${group}.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }

  private resetPagination() {
    this.page = 1;
  }

  private openRequestedBooking() {
    if (!this.requestedBookingId) {
      return;
    }

    const requested = this.items.find(booking => booking.bookingId === this.requestedBookingId);
    if (requested) {
      this.openNoShow(requested);
      this.requestedBookingId = '';
    }
  }
}

function enumKey(value: string) {
  const normalized = value.charAt(0).toLowerCase() + value.slice(1);
  return normalized.replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase());
}

function todayInput() {
  const now = new Date();
  const month = `${now.getMonth() + 1}`.padStart(2, '0');
  const day = `${now.getDate()}`.padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}
