import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { DepartureListItem } from '../../core/models/checkout-invoice.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';

@Component({
  selector: 'app-departures-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    AmenityEmptyStateComponent,
    AmenityPagerComponent,
    CollectPaymentDialogComponent,
    PaymentReceiptDialogComponent,
    PmsScreenLoaderComponent,
  ],
  template: `
    <section class="ops-page departure-panel">
      <header class="ops-header">
        <div class="ops-heading">
          <h1>{{ t('frontOffice.departures.title', 'Departures') }}</h1>
          <p>{{ headerSummary() }}</p>
        </div>
        <div class="ops-counts">
          <div>
            <span>{{ t('frontOffice.common.visible', 'Visible') }}</span>
            <strong>{{ rows.length }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.total', 'Total') }}</span>
            <strong>{{ totalCount }}</strong>
          </div>
        </div>
      </header>

      <section class="quick-row" [attr.aria-label]="t('frontOffice.departures.quickFilters', 'Departure quick filters')">
        <button type="button" class="amenity-row-action" (click)="setDate(0)">{{ t('frontOffice.quick.today', 'Today') }}</button>
        <button type="button" class="amenity-row-action" (click)="setDate(1)">{{ t('frontOffice.quick.tomorrow', 'Tomorrow') }}</button>
        <button type="button" class="amenity-row-action" (click)="setWeek()">{{ t('frontOffice.quick.thisWeek', 'This Week') }}</button>
        <button type="button" class="amenity-row-action" (click)="setBalance('Due')">{{ t('frontOffice.common.pendingBalance', 'Pending Balance') }}</button>
        <button type="button" class="amenity-row-action" (click)="setBalance('Ready')">{{ t('frontOffice.departures.readyForCheckout', 'Ready for Checkout') }}</button>
        <button type="button" class="amenity-row-action" (click)="showCheckedOut()">{{ t('frontOffice.departures.alreadyCheckedOut', 'Already Checked Out') }}</button>
      </section>

      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('frontOffice.departures.unableToLoad', 'Unable to load departures')" [message]="errorMessage" />
      } @else if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (!rows.length) {
        <app-amenity-empty-state [title]="t('frontOffice.departures.emptyTitle', 'No departures found')" [message]="t('frontOffice.departures.emptyMessage', 'Expected checkouts for the selected hotel and date will appear here.')" />
      } @else {
        <section class="departure-summary">
          <div><span>{{ t('frontOffice.common.visible', 'Visible') }}</span><strong>{{ rows.length }}</strong></div>
          <div><span>{{ t('frontOffice.common.total', 'Total') }}</span><strong>{{ totalCount }}</strong></div>
          <div><span>{{ t('frontOffice.common.pendingBalance', 'Pending Balance') }}</span><strong>{{ money(pendingBalanceTotal(), rows[0].currencyCode) }}</strong></div>
          <div><span>{{ t('frontOffice.common.ready', 'Ready') }}</span><strong>{{ readyCount() }}</strong></div>
        </section>

        <section class="amenity-table-wrap">
          <section class="departure-table-scroll">
            <table class="amenity-grid departure-grid">
              <thead>
                <tr>
                  <th>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</th>
                  <th>{{ t('frontOffice.common.guest', 'Guest') }}</th>
                  <th>{{ t('frontOffice.common.room', 'Room') }}</th>
                  <th>{{ t('frontOffice.common.stay', 'Stay') }}</th>
                  <th>{{ t('frontOffice.departures.folioTotal', 'Folio Total') }}</th>
                  <th>{{ t('status.payment.paid', 'Paid') }}</th>
                  <th>{{ t('frontOffice.common.balance', 'Balance') }}</th>
                  <th>{{ t('frontOffice.common.payment', 'Payment') }}</th>
                  <th>{{ t('frontOffice.departures.folio', 'Folio') }}</th>
                  <th>{{ t('frontOffice.common.booking', 'Booking') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (row of rows; track row.bookingId) {
                  <tr>
                    <td><strong>{{ row.bookingNumber }}</strong></td>
                    <td>
                      <strong>{{ row.guestName || '--' }}</strong>
                      <span>{{ row.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</span>
                    </td>
                    <td>{{ row.roomNumber || '--' }}<span>{{ roomDisplay(row) }}</span></td>
                    <td>{{ row.checkInDate | date: 'mediumDate' }}<span>{{ row.checkoutDate | date: 'mediumDate' }} | {{ row.nights }} {{ row.nights === 1 ? t('frontOffice.common.night', 'night') : t('frontOffice.common.nightsLower', 'nights') }}</span></td>
                    <td>{{ money(row.folioTotal, row.currencyCode) }}</td>
                    <td>{{ money(row.paidAmount, row.currencyCode) }}</td>
                    <td [class.amount-due]="row.balanceAmount > 0">{{ money(row.balanceAmount, row.currencyCode) }}</td>
                    <td>{{ label(row.paymentStatus, 'payment') }}</td>
                    <td>{{ label(row.folioStatus, 'invoice') }}</td>
                    <td>{{ label(row.bookingStatus, 'booking') }}</td>
                    <td class="amenity-actions">
                      <a class="amenity-row-action" [routerLink]="['/admin/front-office/bookings', row.bookingId, 'view']">{{ t('common.view', 'View') }}</a>
                      <a class="amenity-row-action" [routerLink]="['/admin/billing/folios', row.bookingId]">{{ t('frontOffice.departures.folio', 'Folio') }}</a>
                      <a class="amenity-row-action" [routerLink]="['/admin/billing/post-charges']" [queryParams]="{ bookingId: row.bookingId }">{{ t('frontOffice.inHouse.postCharge', 'Post Charge') }}</a>
                      <button type="button" class="amenity-row-action" (click)="collectPayment(row)" [disabled]="row.paymentStatus === 'Paid'">{{ t('frontOffice.departures.collect', 'Collect') }}</button>
                      <a class="amenity-row-action" [class.warn]="row.balanceAmount > 0" [routerLink]="['/admin/front-office/bookings', row.bookingId, 'checkout']">{{ t('frontOffice.common.checkout', 'Checkout') }}</a>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="totalCount"
            [pageIndex]="page - 1"
            [pageSize]="pageSize"
            [pageSizeOptions]="[20, 50, 100]"
            (page)="changePage($event)"
          />
        </section>
      }

      @if (selectedSummary) {
        <app-collect-payment-dialog
          [summary]="selectedSummary"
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
    .departure-panel {
      display: grid;
      align-content: start;
      gap: 14px;
      min-height: calc(100vh - 158px);
      padding: 18px;
      border: 0;
      background: #e9eaec;
      color: #0f1f33;
      font-family: Raleway, Arial, sans-serif;
    }
    .ops-header {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-start;
      justify-content: space-between;
      gap: 16px;
    }
    .ops-heading {
      display: grid;
      gap: 6px;
      min-width: 0;
    }
    .ops-heading h1 {
      margin: 0;
      color: #102a43;
      font-size: 24px;
      font-weight: 700;
    }
    .ops-heading p {
      margin: 0;
      color: #64748b;
      font-weight: 700;
    }
    .ops-counts {
      display: grid;
      grid-template-columns: repeat(2, minmax(140px, 1fr));
      gap: 10px;
      min-width: min(100%, 320px);
    }
    .ops-counts div {
      border: 1px solid #cbd5e1;
      background: #fff;
      padding: 10px;
    }
    .ops-counts span {
      display: block;
      color: #64748b;
      font-size: 12px;
      font-weight: 700;
    }
    .ops-counts strong {
      display: block;
      margin-top: 4px;
      color: #0f172a;
      font-size: 16px;
      font-weight: 800;
    }
    .quick-row {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      align-items: center;
      border: 1px solid #cbd5e1;
      background: #f8fafc;
      padding: 10px 12px;
    }
    .quick-row .amenity-row-action {
      min-height: 34px;
      height: 34px;
      border: 0;
      border-bottom: 3px solid #8fa1b5;
      background: #e8eef5;
      padding: 0 12px;
      color: #23364d;
      font-weight: 800;
    }
    .departure-summary { display: grid; grid-template-columns: repeat(4, minmax(140px, 1fr)); gap: 10px; }
    .departure-summary div { border: 1px solid #cbd5e1; background: #fff; padding: 10px; }
    .departure-summary span { display: block; color: #64748b; font-size: 12px; font-weight: 700; }
    .departure-summary strong { display: block; margin-top: 4px; color: #0f172a; font-size: 16px; font-weight: 800; }
    .departure-table-scroll {
      overflow: auto;
      max-height: calc(100vh - 360px);
      background: #fff;
    }
    .departure-grid {
      min-width: 1800px;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
    }
    .departure-grid th:nth-child(1), .departure-grid td:nth-child(1) { width: 150px; }
    .departure-grid th:nth-child(2), .departure-grid td:nth-child(2) { width: 180px; }
    .departure-grid th:nth-child(3), .departure-grid td:nth-child(3) { width: 150px; }
    .departure-grid th:nth-child(4), .departure-grid td:nth-child(4) { width: 190px; }
    .departure-grid th:nth-child(5), .departure-grid td:nth-child(5) { width: 130px; }
    .departure-grid th:nth-child(6), .departure-grid td:nth-child(6) { width: 120px; }
    .departure-grid th:nth-child(7), .departure-grid td:nth-child(7) { width: 130px; }
    .departure-grid th:nth-child(8), .departure-grid td:nth-child(8) { width: 120px; }
    .departure-grid th:nth-child(9), .departure-grid td:nth-child(9) { width: 120px; }
    .departure-grid th:nth-child(10), .departure-grid td:nth-child(10) { width: 130px; }
    .departure-grid th:nth-child(11), .departure-grid td:nth-child(11) { width: 380px; }
    .departure-panel .departure-grid tbody tr {
      cursor: default;
    }
    .departure-grid td span { display: block; margin-top: 3px; color: #5f6571; font-size: 12px; }
    .departure-grid .amenity-actions { display: flex; align-items: center; gap: 12px; white-space: nowrap; overflow: visible; }
    .departure-grid .amenity-actions .amenity-row-action {
      display: inline-flex;
      align-items: center;
      height: 28px;
      border: 0;
      border-bottom: 0;
      background: transparent;
      padding: 0 3px;
      color: #062c55;
      font-weight: 800;
    }
    .departure-grid .amenity-actions .amenity-row-action:last-child { min-width: 68px; }
    .departure-grid .amenity-row-action:disabled { color: #8794a3; cursor: default; }
    .departure-grid .amenity-actions .amenity-row-action.warn {
      color: #b00020;
    }
    .amount-due { color: #991b1b !important; font-weight: 800; }
    @media (max-width: 1280px) {
      .ops-counts {
        min-width: 0;
      }
    }
    @media (max-width: 760px) {
      .departure-panel { padding: 14px 10px; }
      .ops-header { display: grid; }
      .departure-summary { grid-template-columns: 1fr; }
      .ops-counts {
        grid-template-columns: 1fr;
      }
      .quick-row .amenity-row-action { width: 100%; }
    }
  `],
})
export class DeparturesPageComponent implements OnInit, OnDestroy {
  private readonly checkoutApi = inject(CheckoutInvoiceService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  departureDate = toDateInput(new Date());
  bookingStatus = 'CheckedIn';
  paymentStatus = '';
  folioStatus = '';
  balanceStatus = '';
  search = '';
  rows: DepartureListItem[] = [];
  page = 1;
  pageSize = 20;
  totalCount = 0;
  loading = false;
  errorMessage = '';
  selectedSummary: PaymentSummary | null = null;
  receipt: PaymentReceipt | null = null;
  private unregisterShellFilters: (() => void) | null = null;

  ngOnInit() {
    this.registerShellFilters();
    this.rateInventoryApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        this.registerShellFilters();
        if (this.hotelId) this.load();
      },
      error: () => this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.'),
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  headerSummary() {
    return this.t('frontOffice.departures.subtitle', 'Review due checkouts, settle balances, and complete departures.');
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      this.totalCount = 0;
      this.registerShellFilters();
      return;
    }

    this.loading = true;
    this.errorMessage = '';
    this.checkoutApi.departures(this.hotelId, {
      departureDate: this.departureDate,
      bookingStatus: this.bookingStatus,
      paymentStatus: this.paymentStatus,
      folioStatus: this.folioStatus,
      balanceStatus: this.balanceStatus,
      search: this.search,
      pageNumber: this.page,
      pageSize: this.pageSize,
    }).subscribe({
      next: response => {
        this.rows = response.items;
        this.totalCount = response.totalCount ?? response.items.length;
        this.loading = false;
        this.registerShellFilters();
        this.enrichMissingBedTypes(response.items);
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.departures.loadFailed', 'Unable to load departures.'));
        this.loading = false;
        this.registerShellFilters();
      },
    });
  }

  applySearch() {
    this.page = 1;
    this.load();
  }

  filterChanged() {
    this.page = 1;
    this.load();
  }

  setDate(offsetDays: number) {
    this.bookingStatus = 'CheckedIn';
    this.departureDate = toDateInput(addDays(new Date(), offsetDays));
    this.page = 1;
    this.load();
  }

  setWeek() {
    this.bookingStatus = 'CheckedIn';
    this.departureDate = toDateInput(addDays(new Date(), 6));
    this.page = 1;
    this.load();
  }

  setBalance(status: string) {
    this.bookingStatus = 'CheckedIn';
    this.balanceStatus = status;
    this.page = 1;
    this.load();
  }

  showCheckedOut() {
    this.bookingStatus = 'CheckedOut';
    this.balanceStatus = '';
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  collectPayment(row: DepartureListItem) {
    this.errorMessage = '';
    this.paymentApi.summary(row.bookingId).subscribe({
      next: summary => this.selectedSummary = summary,
      error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.paymentOpenFailed', 'Unable to open payment collection.')),
    });
  }

  paymentCompleted(paymentId: string) {
    this.selectedSummary = null;
    this.load();
    this.paymentApi.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.receiptLoadFailed', 'Payment collected, but receipt could not be loaded.')),
    });
  }

  pendingBalanceTotal() {
    return this.rows.reduce((total, row) => total + (row.balanceAmount || 0), 0);
  }

  readyCount() {
    return this.rows.filter(row => row.canCheckout || row.balanceAmount <= 0).length;
  }

  roomDisplay(row: DepartureListItem) {
    const parts = [row.roomTypeName, row.bedTypeName]
      .map(value => value?.trim())
      .filter(Boolean);
    return parts.length ? parts.join(' | ') : '--';
  }

  private enrichMissingBedTypes(items: DepartureListItem[]) {
    if (!items.some(row => row.roomNumber?.trim() && !row.bedTypeName?.trim())) return;

    this.roomApi.listRooms(this.hotelId, { page: 1, size: 500, sort: 'roomNumber:asc' }).subscribe({
      next: rooms => {
        const bedTypesByRoom = new Map<string, string>();
        rooms.items.forEach(room => {
          const roomNumber = room.roomNumber?.trim().toLowerCase();
          const bedTypeName = room.bedTypeName?.trim();
          if (roomNumber && bedTypeName) bedTypesByRoom.set(roomNumber, bedTypeName);
        });

        this.rows = this.rows.map(row => row.bedTypeName?.trim()
          ? row
          : { ...row, bedTypeName: bedTypesForRooms(row.roomNumber, bedTypesByRoom) });
      },
      error: () => {
        // The departures API remains the source of truth; this lookup only fills display text for older running API builds.
      },
    });
  }

  private registerShellFilters() {
    const config = this.departureShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private departureShellFilterConfig(): ShellTopFilterConfig {
    const defaultHotelId = this.hotels[0]?.id ?? '';
    return {
      screenId: 'front-office-departures',
      title: this.t('frontOffice.departures.title', 'Departures'),
      summaryText: this.t('frontOffice.departures.filterSummary', 'Hotel, departure date, booking status, balance, payment, and search'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          defaultValue: defaultHotelId,
          countAsActive: false,
          width: 'lg',
          options: [
            { label: this.t('master.selectHotel', 'Select hotel'), value: '' },
            ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
          ],
        },
        {
          id: 'departureDate',
          label: this.t('frontOffice.departures.departureDate', 'Departure Date'),
          type: 'date',
          defaultValue: toDateInput(new Date()),
          countAsActive: false,
        },
        {
          id: 'bookingStatus',
          label: this.t('common.status', 'Status'),
          type: 'select',
          defaultValue: 'CheckedIn',
          options: [
            { label: this.t('frontOffice.departures.checkedInOnly', 'Checked-in only'), value: 'CheckedIn' },
            { label: this.t('frontOffice.departures.alreadyCheckedOut', 'Already Checked Out'), value: 'CheckedOut' },
          ],
        },
        {
          id: 'paymentStatus',
          label: this.t('payment.status', 'Payment Status'),
          type: 'select',
          defaultValue: '',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            { label: this.t('status.payment.paid', 'Paid'), value: 'Paid' },
            { label: this.t('status.payment.partiallyPaid', 'Partially Paid'), value: 'PartiallyPaid' },
            { label: this.t('status.payment.unpaid', 'Unpaid'), value: 'Unpaid' },
            { label: this.t('status.payment.refundDue', 'Refund Due'), value: 'RefundDue' },
          ],
        },
        {
          id: 'balanceStatus',
          label: this.t('frontOffice.common.balance', 'Balance'),
          type: 'select',
          defaultValue: '',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            { label: this.t('frontOffice.common.pendingBalance', 'Pending Balance'), value: 'Due' },
            { label: this.t('frontOffice.departures.readyForCheckout', 'Ready for Checkout'), value: 'Ready' },
          ],
        },
        {
          id: 'search',
          label: this.t('common.search', 'Search'),
          type: 'search',
          defaultValue: '',
          width: 'lg',
          placeholder: this.t('frontOffice.departures.searchPlaceholder', 'Booking, guest, mobile, room'),
        },
      ],
      values: {
        hotelId: this.hotelId,
        departureDate: this.departureDate,
        bookingStatus: this.bookingStatus,
        paymentStatus: this.paymentStatus,
        balanceStatus: this.balanceStatus,
        search: this.search,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues) {
    this.hotelId = values['hotelId'] || this.hotels[0]?.id || '';
    this.departureDate = values['departureDate'] || toDateInput(new Date());
    this.bookingStatus = values['bookingStatus'] || 'CheckedIn';
    this.paymentStatus = values['paymentStatus'] || '';
    this.balanceStatus = values['balanceStatus'] || '';
    this.search = values['search'] || '';
    this.page = 1;
    this.load();
  }

  money(value: number, currencyCode = 'INR') {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }

  label(value?: string | null, group: 'booking' | 'payment' | 'invoice' = 'booking') {
    if (!value) {
      return '--';
    }

    return this.translations.translateOrDefault(`status.${group}.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }
}

function addDays(date: Date, days: number) {
  const copy = new Date(date);
  copy.setDate(copy.getDate() + days);
  return copy;
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}

function enumKey(value: string) {
  const normalized = value.charAt(0).toLowerCase() + value.slice(1);
  return normalized.replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase());
}

function bedTypesForRooms(roomNumbers: string, bedTypesByRoom: Map<string, string>) {
  const bedTypes = roomNumbers
    .split(',')
    .map(roomNumber => bedTypesByRoom.get(roomNumber.trim().toLowerCase()))
    .filter((value): value is string => !!value);
  return Array.from(new Set(bedTypes)).join(', ');
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const errors = response.error?.errors ? Object.values(response.error.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || response.error?.message || response.error?.detail || response.error?.title || fallback;
}
