import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import type { GuestFolioListItem } from '../../core/models/guest-folio.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';

@Component({
  selector: 'app-guest-folio-list-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel billing-panel">
      <header class="amenity-panel-toolbar folio-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" name="bookingNumber" [(ngModel)]="bookingNumber" [placeholder]="t('billingPayments.guestFolio.searchBookingNumber', 'Search booking number')" (keyup.enter)="applySearch()" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="applySearch()">{{ t('common.search', 'Search') }}</button>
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
          <app-amenity-pager
            [length]="totalCount"
            [pageIndex]="page - 1"
            [pageSize]="pageSize"
            [pageSizeOptions]="[20, 50, 100]"
            [enableDomSorting]="false"
            (page)="changePage($event)"
          />
        </section>
      }
    </section>
  `,
  styles: [`
    :host { display: table-cell; width: auto; min-width: 0; vertical-align: top; background: #eef3f7; }
    .billing-panel {
      gap: 14px;
      align-content: start;
      min-height: calc(100vh - 60px);
      padding: clamp(10px, 1.4vw, 16px);
      padding-bottom: clamp(90px, 10vh, 130px);
      border: 0;
      background: #eef3f7;
      color: #13263b;
      font-family: Raleway, Arial, sans-serif;
    }
    .folio-toolbar {
      grid-template-columns: minmax(280px, 1fr) auto;
      align-items: end;
      padding: 12px;
      border: 1px solid var(--atithi-list-table-border-color, #b9cfdf);
      background: #fff;
    }
    .folio-toolbar .amenity-toolbar-field { max-width: 520px; }
    .folio-toolbar select {
      width: 100%;
      height: 38px;
      padding: 0 34px 0 10px;
      border: 1px solid var(--atithi-form-control-border-color, #b9c7d6);
      border-radius: 0;
      background: #fff;
      color: #111827;
      font-family: Raleway, Arial, sans-serif;
      font-size: 13px;
      outline: 0;
    }
    .folio-toolbar .toolbar-actions { align-self: end; justify-content: flex-end; }
    .billing-panel .amenity-primary-button { border-bottom: 3px solid var(--atithi-button-bottom-accent-color, #d9a441); background: #062c55; color: #fff; }
    .billing-table-scroll { max-height: min(60vh, 660px); overflow: auto; background: var(--atithi-list-table-row-background-color, #fff); }
    .billing-grid { min-width: 1320px; }
    .billing-grid strong { display: block; font-weight: 700; }
    .billing-grid .amenity-actions { display: flex; gap: 8px; white-space: nowrap; }
    @media (max-width: 720px) { .folio-toolbar { grid-template-columns: 1fr; } }
  `],
})
export class GuestFolioListPageComponent implements OnInit, OnDestroy {
  private readonly folios = inject(GuestFolioService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  bookingNumber = '';
  guestName = '';
  folioStatus = '';
  items: GuestFolioListItem[] = [];
  page = 1;
  pageSize = 20;
  totalCount = 0;
  errorMessage = '';
  emptyMessage = this.t('billingPayments.loadingHotels', 'Loading hotels...');

  ngOnInit() {
    this.registerShellFilters();
    this.rateInventory.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        this.registerShellFilters();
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

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    if (!this.hotelId.trim()) {
      this.items = [];
      this.totalCount = 0;
      return;
    }
    this.errorMessage = '';
    this.folios.folios(this.hotelId.trim(), {
      bookingNumber: this.bookingNumber,
      guestName: this.guestName,
      folioStatus: this.folioStatus as never,
      page: this.page,
      pageSize: this.pageSize,
    }).subscribe({
      next: response => {
        this.items = response.items;
        this.totalCount = response.totalCount ?? response.items.length;
        this.emptyMessage = this.t('billingPayments.guestFolio.noFilteredFolios', 'No checked-in guest folios found for the selected filters.');
      },
      error: () => {
        this.items = [];
        this.totalCount = 0;
        this.errorMessage = this.t('billingPayments.guestFolio.loadError', 'Unable to load guest folios.');
        this.emptyMessage = this.t('billingPayments.guestFolio.loadingFailed', 'Folio loading failed.');
      },
    });
  }

  applySearch() {
    this.page = 1;
    this.load();
  }

  hotelChanged(hotelId: string) {
    this.hotelId = hotelId || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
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

  private registerShellFilters(): void {
    const config = this.guestFolioShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private guestFolioShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'billing-payments-guest-folios',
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
          id: 'guestName',
          label: this.t('frontOffice.common.guest', 'Guest'),
          type: 'text',
          placeholder: this.t('billingPayments.guestFolio.guestName', 'Guest name'),
          width: 'lg',
        },
        {
          id: 'folioStatus',
          label: this.t('common.status', 'Status'),
          type: 'select',
          options: this.folioStatusOptions(),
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
      guestName: this.guestName,
      folioStatus: this.folioStatus,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] || '';
    this.guestName = values['guestName'] || '';
    this.folioStatus = values['folioStatus'] || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.selectHotel', 'Select hotel'), value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
    ];
  }

  private folioStatusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      { label: this.statusLabel('Open', 'invoice'), value: 'Open' },
      { label: this.statusLabel('Closed', 'invoice'), value: 'Closed' },
    ];
  }
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
