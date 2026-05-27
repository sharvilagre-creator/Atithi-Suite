import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import type { InHouseGuest } from '../../core/models/check-in.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { CheckInService } from '../../core/services/check-in.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-in-house-guests-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="ops-page">
      <header class="ops-header">
        <div>
          <h1>{{ t('frontOffice.inHouse.title', 'In-house Guests') }}</h1>
          <p>{{ t('frontOffice.inHouse.subtitle', 'Guests currently staying in occupied rooms.') }}</p>
        </div>
        <div class="ops-counts">
          <span>{{ guests.length }} {{ t('frontOffice.common.visible', 'visible') }}</span>
          <strong>{{ totalCount }} {{ t('frontOffice.common.total', 'total') }}</strong>
        </div>
      </header>

      <section class="ops-filters" [attr.aria-label]="t('frontOffice.inHouse.filters', 'In-house guest filters')">
        <label>
          <span>{{ t('master.hotel', 'Hotel') }}</span>
          <select [(ngModel)]="hotelId" name="hotelId" (ngModelChange)="filterChanged()">
            <option value="">{{ t('master.selectHotel', 'Select hotel') }}</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>

        <label>
          <span>{{ t('frontOffice.common.date', 'Date') }}</span>
          <input type="date" [(ngModel)]="date" name="date" (ngModelChange)="filterChanged()" />
        </label>

        <label>
          <span>{{ t('frontOffice.common.payment', 'Payment') }}</span>
          <select [(ngModel)]="paymentStatus" name="paymentStatus" (ngModelChange)="filterChanged()">
            <option value="">{{ t('common.all', 'All') }}</option>
            <option value="Paid">{{ t('status.payment.paid', 'Paid') }}</option>
            <option value="PartiallyPaid">{{ t('status.payment.partiallyPaid', 'Partially Paid') }}</option>
            <option value="Unpaid">{{ t('status.payment.unpaid', 'Unpaid') }}</option>
          </select>
        </label>

        <label>
          <span>{{ t('common.search', 'Search') }}</span>
          <input
            type="search"
            [(ngModel)]="search"
            name="search"
            [placeholder]="t('frontOffice.common.searchBookingGuestMobile', 'Booking, guest, mobile')"
            (keyup.enter)="filterChanged()"
          />
        </label>

        <div class="filter-actions">
          <button type="button" class="secondary-btn" (click)="resetFilters()">{{ t('frontOffice.common.reset', 'Reset') }}</button>
          <button type="button" class="primary-btn" (click)="filterChanged()" [disabled]="loading || !hotelId">{{ t('common.search', 'Search') }}</button>
        </div>
      </section>

      @if (errorMessage) {
        <div class="error-banner">{{ errorMessage }}</div>
      }

      @if (!loading && guests.length === 0) {
        <app-amenity-empty-state
          [title]="t('frontOffice.inHouse.emptyTitle', 'No in-house guests found')"
          [message]="t('frontOffice.inHouse.emptyMessage', 'Checked-in bookings for the selected hotel and date will appear here.')"
        />
      } @else {
        <div class="ops-table-wrap">
          <table class="ops-table">
            <thead>
              <tr>
                <th>{{ t('frontOffice.common.booking', 'Booking') }}</th>
                <th>{{ t('frontOffice.common.guest', 'Guest') }}</th>
                <th>{{ t('frontOffice.common.room', 'Room') }}</th>
                <th>{{ t('master.roomType', 'Room Type') }}</th>
                <th>{{ t('frontOffice.common.checkIn', 'Check-in') }}</th>
                <th>{{ t('frontOffice.common.checkout', 'Checkout') }}</th>
                <th>{{ t('frontOffice.common.payment', 'Payment') }}</th>
                <th>{{ t('frontOffice.common.balance', 'Balance') }}</th>
                <th>{{ t('common.actions', 'Actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (guest of guests; track guest.bookingId) {
                <tr>
                  <td>{{ guest.bookingNumber }}</td>
                  <td>
                    <strong>{{ guest.guestName }}</strong>
                    <span>{{ guest.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</span>
                  </td>
                  <td>{{ guest.roomNumbers || t('frontOffice.common.notAssigned', 'Not assigned') }}</td>
                  <td>{{ guest.roomTypeNames }}</td>
                  <td>{{ guest.actualCheckInOnUtc | date: 'short' }}</td>
                  <td>{{ guest.checkoutDate | date: 'mediumDate' }}</td>
                  <td>{{ label(guest.paymentStatus) }}</td>
                  <td>{{ (guest.folioBalanceAmount ?? guest.balanceAmount) | currency: 'INR' }}</td>
                  <td>
                    <button type="button" class="link-btn" (click)="viewFolio(guest)" [disabled]="guest.canViewFolio === false">{{ t('frontOffice.inHouse.viewFolio', 'View Folio') }}</button>
                    <button type="button" class="link-btn" (click)="postCharge(guest)" [disabled]="guest.canPostCharge === false">{{ t('frontOffice.inHouse.postCharge', 'Post Charge') }}</button>
                    <button type="button" class="link-btn" [disabled]="!guest.canCollectPayment">{{ t('frontOffice.inHouse.collectPayment', 'Collect Payment') }}</button>
                    <button type="button" class="link-btn" (click)="moveRoom(guest)" [disabled]="!guest.canRoomMove">{{ t('frontOffice.common.roomMove', 'Room Move') }}</button>
                    <button type="button" class="link-btn" (click)="checkout(guest)" [disabled]="!guest.canCheckout">{{ t('frontOffice.common.checkout', 'Checkout') }}</button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <app-amenity-pager
          [length]="totalCount"
          [pageIndex]="page - 1"
          [pageSize]="pageSize"
          [pageSizeOptions]="[20, 50, 100]"
          [enableExport]="false"
          [enableDomSorting]="false"
          (page)="changePage($event)"
        />
      }
    </section>
  `,
  styles: [`
    .ops-page { display: grid; gap: 1rem; padding: 1rem; color: #172033; }
    .ops-header, .ops-filters { display: flex; flex-wrap: wrap; align-items: end; justify-content: space-between; gap: 1rem; }
    .ops-header h1 { margin: 0; font-size: 1.6rem; }
    .ops-header p { margin: .25rem 0 0; color: #5b6475; }
    .ops-counts { display: flex; gap: .75rem; align-items: center; }
    .ops-filters { justify-content: flex-start; padding: .75rem; border: 1px solid #d9dee8; border-radius: 8px; background: #fff; }
    label { display: grid; gap: .25rem; min-width: 12rem; font-size: .82rem; color: #5b6475; }
    input, select { min-height: 2.25rem; border: 1px solid #cbd3df; border-radius: 6px; padding: .35rem .55rem; color: #172033; background: #fff; }
    .filter-actions { display: flex; gap: .5rem; }
    button { min-height: 2.25rem; border-radius: 6px; border: 1px solid #2f5d9f; padding: .35rem .7rem; background: #2f5d9f; color: #fff; }
    button:disabled { opacity: .5; cursor: not-allowed; }
    .secondary-btn { background: #fff; color: #2f5d9f; }
    .link-btn { min-height: 1.9rem; margin-right: .35rem; background: #fff; color: #2f5d9f; }
    .error-banner { padding: .75rem; border: 1px solid #d9534f; border-radius: 8px; color: #8a1f1b; background: #fff4f3; }
    .ops-table-wrap { overflow: auto; border: 1px solid var(--atithi-list-table-border-color, #b9cfdf); border-top: 2px solid var(--atithi-list-table-accent-color, #0b6fa4); background: var(--atithi-list-table-row-background-color, #fff); }
    .ops-table { width: 100%; border-collapse: collapse; min-width: 62rem; background: var(--atithi-list-table-row-background-color, #fff); color: var(--atithi-list-table-cell-text-color, #0f172a); }
    th, td { padding: .75rem; text-align: left; vertical-align: top; }
    th { border-bottom: 1px solid var(--atithi-list-table-border-color, #b9cfdf); background: var(--atithi-list-table-header-background-color, #edf5fb); color: var(--atithi-list-table-header-text-color, #0b3d63); font-size: .78rem; }
    td { border-bottom: 1px solid var(--atithi-list-table-cell-border-color, #dfeaf3); color: var(--atithi-list-table-cell-text-color, #0f172a); }
    tbody tr:nth-child(even) { background: var(--atithi-list-table-row-alt-background-color, #f8fbfe); }
    tbody tr:hover { background: var(--atithi-list-table-row-hover-background-color, #edf7fc); }
    td span { display: block; margin-top: .2rem; color: #5b6475; font-size: .82rem; }
  `],
})
export class InHouseGuestsPageComponent implements OnInit {
  private readonly checkInService = inject(CheckInService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);

  hotels: RateInventoryLookup[] = [];
  guests: InHouseGuest[] = [];
  totalCount = 0;
  hotelId = '';
  date = new Date().toISOString().slice(0, 10);
  paymentStatus = '';
  search = '';
  page = 1;
  pageSize = 20;
  loading = false;
  errorMessage = '';

  ngOnInit() {
    this.rateInventory.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        this.loadGuests();
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.');
      },
    });
  }

  loadGuests() {
    if (!this.hotelId) {
      this.guests = [];
      this.totalCount = 0;
      return;
    }

    this.loading = true;
    this.errorMessage = '';
    this.checkInService.inHouseGuests(this.hotelId, {
      date: this.date,
      paymentStatus: this.paymentStatus || null,
      search: this.search || null,
      pageNumber: this.page,
      pageSize: this.pageSize,
    }).subscribe({
      next: response => {
        this.guests = response.items;
        this.totalCount = response.totalCount;
        this.loading = false;
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.inHouse.loadFailed', 'Unable to load in-house guests.');
        this.loading = false;
      },
    });
  }

  resetFilters() {
    this.date = new Date().toISOString().slice(0, 10);
    this.paymentStatus = '';
    this.search = '';
    this.page = 1;
    this.loadGuests();
  }

  filterChanged() {
    this.page = 1;
    this.loadGuests();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadGuests();
  }

  moveRoom(guest: InHouseGuest) {
    if (!guest.canRoomMove) return;
    this.router.navigate(['/admin/front-office/room-move'], { queryParams: { bookingId: guest.bookingId } });
  }

  viewFolio(guest: InHouseGuest) {
    if (guest.canViewFolio === false) return;
    this.router.navigate(['/admin/billing/folios', guest.bookingId]);
  }

  postCharge(guest: InHouseGuest) {
    if (guest.canPostCharge === false) return;
    this.router.navigate(['/admin/billing/post-charges'], { queryParams: { bookingId: guest.bookingId } });
  }

  checkout(guest: InHouseGuest) {
    if (!guest.canCheckout) return;
    this.router.navigate(['/admin/front-office/bookings', guest.bookingId, 'checkout']);
  }

  label(value?: string | null) {
    if (!value) {
      return '--';
    }

    return this.translations.translateOrDefault(`status.payment.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }
}

function enumKey(value: string) {
  const normalized = value.charAt(0).toLowerCase() + value.slice(1);
  return normalized.replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase());
}
