import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import type { GuestFolioListItem } from '../../core/models/guest-folio.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';

@Component({
  selector: 'app-guest-folio-list-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel billing-panel">
      <header class="amenity-panel-toolbar folio-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" name="bookingNumber" [(ngModel)]="bookingNumber" [placeholder]="t('billingPayments.guestFolio.searchBookingNumber', 'Search booking number')" (keyup.enter)="load()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('master.hotel', 'Hotel') }}</span>
          <select name="hotelId" [(ngModel)]="hotelId" (ngModelChange)="load()" required>
            <option value="">{{ t('master.selectHotel', 'Select hotel') }}</option>
            <option *ngFor="let hotel of hotels" [value]="hotel.id">{{ hotel.name }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
          <input class="amenity-input" name="guestName" [(ngModel)]="guestName" [placeholder]="t('billingPayments.guestFolio.guestName', 'Guest name')" />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('common.status', 'Status') }}</span>
          <select name="folioStatus" [(ngModel)]="folioStatus">
            <option value="">{{ t('common.all', 'All') }}</option>
            <option value="Open">{{ statusLabel('Open', 'invoice') }}</option>
            <option value="Closed">{{ statusLabel('Closed', 'invoice') }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
          <a class="amenity-primary-button" routerLink="../post-charges">{{ t('billingPayments.postCharge', 'Post Charge') }}</a>
        </section>
      </header>

      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.guestFolio.unableToLoad', 'Unable to load guest folios')" [message]="errorMessage" />
      } @else if (!items.length) {
        <app-amenity-empty-state [title]="t('billingPayments.guestFolio.noRows', 'No guest folios found')" [message]="emptyMessage" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="billing-table-scroll">
            <table class="amenity-grid billing-grid">
              <thead>
                <tr>
                  <th>{{ t('billingPayments.folioNumber', 'Folio Number') }}</th>
                  <th>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</th>
                  <th>{{ t('frontOffice.common.guestName', 'Guest Name') }}</th>
                  <th>{{ t('billingPayments.roomNumber', 'Room Number') }}</th>
                  <th>{{ t('frontOffice.common.checkIn', 'Check-in') }}</th>
                  <th>{{ t('frontOffice.common.checkout', 'Checkout') }}</th>
                  <th>{{ t('billingPayments.folioStatus', 'Folio Status') }}</th>
                  <th>{{ t('frontOffice.common.roomCharges', 'Room Charges') }}</th>
                  <th>{{ t('billingPayments.extraCharges', 'Extra Charges') }}</th>
                  <th>{{ t('billingPayments.payments', 'Payments') }}</th>
                  <th>{{ t('frontOffice.common.balance', 'Balance') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let folio of items">
                  <td><strong>{{ folio.folioNumber }}</strong></td>
                  <td>{{ folio.bookingNumber }}</td>
                  <td>{{ folio.guestName }}</td>
                  <td>{{ folio.roomNumber || '-' }}</td>
                  <td>{{ folio.checkInDate | date: 'mediumDate' }}</td>
                  <td>{{ folio.checkoutDate | date: 'mediumDate' }}</td>
                  <td>{{ statusLabel(folio.folioStatus, 'invoice') }}</td>
                  <td>{{ folio.roomCharges | currency: folio.currencyCode }}</td>
                  <td>{{ folio.extraCharges | currency: folio.currencyCode }}</td>
                  <td>{{ folio.payments | currency: folio.currencyCode }}</td>
                  <td>{{ folio.balance | currency: folio.currencyCode }}</td>
                  <td class="amenity-actions">
                    <a class="amenity-row-action" [routerLink]="['./', folio.bookingId]">{{ t('common.view', 'View') }}</a>
                    <a class="amenity-row-action" [routerLink]="['../post-charges']" [queryParams]="{ bookingId: folio.bookingId }">{{ t('billingPayments.postCharge', 'Post Charge') }}</a>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
        </section>
      }
    </section>
  `,
  styles: [`
    .billing-panel {
      --amenity-navy: #062c55;
      --amenity-navy-light: #0b3c70;
      --amenity-gold: #d9a441;
      --amenity-gold-dark: #b98422;
      --amenity-table-green: #062c55;
      --amenity-table-green-dark: #041f3f;
      --amenity-row-gray: #eeeeee;
      --amenity-row-gray-alt: #e0e0e0;
      --amenity-line: #a7a7a7;
      --amenity-soft-line: #d7d7d7;
      --atithi-grid-header-background-color: #062c55;
      --atithi-grid-row-background-color: #eeeeee;
      --atithi-grid-row-alt-background-color: #e0e0e0;
      gap: 14px;
      min-height: calc(100vh - 158px);
      padding: 0 10px 14px;
      border: 1px solid #d7d7d7;
      background: #e0e0e0;
      color: #000;
      font-family: Raleway, Arial, sans-serif;
    }
    .folio-toolbar { grid-template-columns: minmax(260px, 30%) minmax(180px, 230px) minmax(170px, 220px) minmax(150px, 190px) auto; }
    .folio-toolbar select { width: 100%; height: 38px; padding: 0 34px 0 10px; border: 1px solid #a9a9a9; border-radius: 0; background: #fff; color: #111827; font-family: Raleway, Arial, sans-serif; font-size: 13px; outline: 0; }
    .billing-panel .amenity-primary-button { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .billing-panel .amenity-table-wrap { border: 2px solid #062c55; background: #062c55; }
    .billing-panel .amenity-grid thead th { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .billing-panel .amenity-grid tbody tr { background: #eeeeee; }
    .billing-panel .amenity-grid tbody tr:nth-child(even) { background: #e0e0e0; }
    .billing-panel .amenity-grid tbody td { border-color: #a7a7a7; }
    .billing-table-scroll { overflow-x: auto; }
    .billing-grid { min-width: 1320px; }
    .billing-grid strong { display: block; font-weight: 700; }
    .billing-grid .amenity-actions { display: flex; gap: 8px; white-space: nowrap; }
    @media (max-width: 1280px) { .folio-toolbar { grid-template-columns: repeat(3, minmax(0, 1fr)); } }
    @media (max-width: 720px) { .folio-toolbar { grid-template-columns: 1fr; } }
  `],
})
export class GuestFolioListPageComponent implements OnInit {
  private readonly folios = inject(GuestFolioService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly translations = inject(TranslationService);

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  bookingNumber = '';
  guestName = '';
  folioStatus = '';
  items: GuestFolioListItem[] = [];
  errorMessage = '';
  emptyMessage = this.t('billingPayments.loadingHotels', 'Loading hotels...');

  ngOnInit() {
    this.rateInventory.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        this.emptyMessage = this.hotelId
          ? this.t('billingPayments.guestFolio.noCheckedInFolios', 'No checked-in guest folios found.')
          : this.t('billingPayments.noHotelsFound', 'No hotels found.');
        this.load();
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.');
        this.emptyMessage = this.t('billingPayments.hotelLookupFailed', 'Hotel lookup failed.');
      },
    });
  }

  load() {
    if (!this.hotelId.trim()) return;
    this.errorMessage = '';
    this.folios.folios(this.hotelId.trim(), {
      bookingNumber: this.bookingNumber,
      guestName: this.guestName,
      folioStatus: this.folioStatus as never,
      page: 1,
      pageSize: 50,
    }).subscribe({
      next: response => {
        this.items = response.items;
        this.emptyMessage = this.t('billingPayments.guestFolio.noFilteredFolios', 'No checked-in guest folios found for the selected filters.');
      },
      error: () => {
        this.items = [];
        this.errorMessage = this.t('billingPayments.guestFolio.loadError', 'Unable to load guest folios.');
        this.emptyMessage = this.t('billingPayments.guestFolio.loadingFailed', 'Folio loading failed.');
      },
    });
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
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
