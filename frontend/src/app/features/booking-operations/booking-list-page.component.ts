import { CommonModule } from '@angular/common';
import { Component, ElementRef, HostListener, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, ParamMap, Router } from '@angular/router';
import { catchError, forkJoin, map, of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import type { CollectPaymentResponse, PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { PostFolioChargeResponse } from '../../core/models/guest-folio.model';
import type { BookingOperationsListQuery, BookingOperationsListRow, BookingOperationsPagedResponse } from '../../core/models/booking-operations.model';
import type { CheckInResponse } from '../../core/models/check-in.model';
import type { CheckoutConfirmation } from '../../core/models/checkout-invoice.model';
import type { CustomerType } from '../../core/models/guest-customer.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { BookingSource } from '../../core/models/source-channel.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { exportAmenityTable, type AmenityExportPayload } from '../amenities-master/shared/table-export';
import { ChargesDrawerComponent } from '../billing-payments/charges-drawer.component';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';
import { PostChargeDrawerComponent } from '../billing-payments/post-charge-drawer.component';
import { BookingAuditDrawerComponent } from './booking-audit-drawer.component';
import { BookingCheckInDrawerComponent } from './booking-check-in-drawer.component';
import { BookingCheckoutDrawerComponent } from './booking-checkout-drawer.component';
import { RoomMoveDrawerComponent } from '../check-in/room-move-drawer.component';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';

const BOOKING_EXPORT_PAGE_SIZE = 500;

type QuickFilter =
  | 'today'
  | 'tomorrow'
  | 'thisWeek'
  | 'thisMonth'
  | 'arrivalsToday'
  | 'departuresToday'
  | 'inHouseToday'
  | 'unpaid'
  | 'hold'
  | 'pendingPayment'
  | 'cancelled'
  | 'noShow';

type CollectPaymentReturnContext = 'checkout' | 'checkIn' | null;

const QUICK_FILTER_KEYS: QuickFilter[] = [
  'today',
  'tomorrow',
  'thisWeek',
  'thisMonth',
  'arrivalsToday',
  'departuresToday',
  'inHouseToday',
  'unpaid',
  'hold',
  'pendingPayment',
  'cancelled',
  'noShow',
];

@Component({
  selector: 'app-booking-list-page',
  standalone: true,
  imports: [CommonModule, FormsModule, BookingAuditDrawerComponent, BookingCheckInDrawerComponent, BookingCheckoutDrawerComponent, ChargesDrawerComponent, CollectPaymentDialogComponent, PaymentReceiptDialogComponent, PostChargeDrawerComponent, RoomMoveDrawerComponent],
  template: `
    <section class="ops-page pms-page booking-reference-page">
      <nav class="front-office-tab-strip" [attr.aria-label]="t('frontOffice.bookingList.frontOfficeScreens', 'Front office screens')">
        <button type="button" [class.active]="isFrontOfficeTabActive('bookings')" (click)="goBookings()">{{ t('frontOffice.common.bookings', 'Bookings') }}</button>
        <button type="button" [class.active]="isFrontOfficeTabActive('planner')" (click)="goPlanner()">{{ t('frontOffice.common.planner', 'Planner') }}</button>
        <button type="button" [class.active]="isFrontOfficeTabActive('arrivals')" (click)="goArrivals()">{{ t('frontOffice.bookingList.tab.arrivals', 'Arrivals') }}</button>
        <button type="button" [class.active]="isFrontOfficeTabActive('in-house')" (click)="goInHouse()">{{ t('frontOffice.bookingList.tab.inHouse', 'In-house') }}</button>
        <button type="button" [class.active]="isFrontOfficeTabActive('departures')" (click)="goDepartures()">{{ t('frontOffice.bookingList.tab.departures', 'Departures') }}</button>
        <button type="button" [class.active]="isFrontOfficeTabActive('room-assignment')" (click)="goRoomAssignment()">{{ t('frontOffice.common.roomAssignment', 'Room Assignment') }}</button>
        <button type="button" [class.active]="isFrontOfficeTabActive('walk-in')" (click)="goWalkIn()">{{ t('frontOffice.bookingList.tab.walkIn', 'Walk-in') }}</button>
      </nav>

      <section
        id="booking-list-ribbon"
        class="booking-ribbon pms-command-ribbon"
        [class.booking-ribbon--collapsed]="ribbonCollapsed"
        [class.booking-ribbon--menu-open]="quickFilterMenuOpen || addMenuOpen"
        [attr.aria-label]="t('frontOffice.bookingList.ribbonCommands', 'Booking commands')"
      >
        <section class="ribbon-inner">
          <section class="ribbon-group ribbon-group-booking">
            <button type="button" class="ribbon-command ribbon-command--primary" [attr.aria-label]="openBookingCommandLabel()" [disabled]="!quickView" (click)="openSelected()">
              <span class="ribbon-icon ribbon-icon-open" aria-hidden="true">
                <img src="assets/hotelerp/shell%20tabs%20icon/open.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ openBookingCommandLabel() }}</span>
            </button>
            <button
              type="button"
              class="ribbon-command ribbon-command--accent add-menu-trigger"
              [attr.aria-label]="t('frontOffice.bookingList.addBooking', 'Add Booking')"
              aria-haspopup="menu"
              aria-controls="booking-add-menu"
              [attr.aria-expanded]="addMenuOpen"
              (click)="toggleAddMenu()"
            >
              <span class="ribbon-icon ribbon-icon-add" aria-hidden="true">
                <img src="assets/hotelerp/shell%20tabs%20icon/add%281%29.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.add', 'Add') }}</span>
            </button>
            @if (addMenuOpen) {
              <section id="booking-add-menu" class="add-menu" role="menu" [attr.aria-label]="t('frontOffice.bookingList.addBookingOptions', 'Add booking options')">
                <button type="button" role="menuitem" class="add-menu-option" (click)="goNewReservation()">
                  <span class="add-menu-option-icon" aria-hidden="true">
                    <img src="assets/hotelerp/shell%20tabs%20icon/date-picker.svg" alt="" />
                  </span>
                  <span class="add-menu-option-label">{{ t('frontOffice.common.newReservation', 'New Reservation') }}</span>
                </button>
                <button type="button" role="menuitem" class="add-menu-option" (click)="goWalkIn(true)">
                  <span class="add-menu-option-icon" aria-hidden="true">
                    <img src="assets/hotelerp/shell%20tabs%20icon/export.svg" alt="" />
                  </span>
                  <span class="add-menu-option-label">{{ t('frontOffice.common.walkInBooking', 'Walk-in Booking') }}</span>
                </button>
              </section>
            }
            <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.booking', 'Booking') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-filter" [class.ribbon-group-filter--open]="quickFilterMenuOpen">
            <button
              type="button"
              class="ribbon-command ribbon-command-wide ribbon-command--primary quick-filter-trigger"
              [attr.aria-label]="t('frontOffice.bookingList.quickFilter', 'Quick Filter')"
              [attr.aria-expanded]="quickFilterMenuOpen"
              (click)="toggleQuickFilterMenu()"
            >
              <span class="ribbon-icon ribbon-icon-filter" aria-hidden="true">
                <img src="assets/hotelerp/shell%20tabs%20icon/filter.svg" alt="" />
              </span>
              @if (selectedQuickFilterCount()) {
                <span class="quick-filter-badge" [attr.aria-label]="t('frontOffice.bookingList.selectedQuickFilters', 'Selected quick filters')">{{ selectedQuickFilterCount() }}</span>
              }
              <span class="ribbon-label">{{ t('frontOffice.bookingList.quickFilter', 'Quick Filter') }}</span>
            </button>
            @if (quickFilterMenuOpen) {
              <section class="quick-filter-menu" [attr.aria-label]="t('frontOffice.bookingList.quickFilterOptions', 'Quick filter options')">
                <section class="quick-filter-options">
                  @for (quick of quickFilters; track quick.key) {
                    <label class="quick-filter-option" [class.quick-filter-option--selected]="selectedQuickFilters.has(quick.key)">
                      <input
                        class="quick-filter-input"
                        type="checkbox"
                        [checked]="selectedQuickFilters.has(quick.key)"
                        (change)="toggleQuickFilter(quick.key, $any($event.target).checked)"
                      />
                      <span class="quick-filter-check" aria-hidden="true">
                        @if (selectedQuickFilters.has(quick.key)) {
                          <img src="assets/hotelerp/shell%20tabs%20icon/cb-check.svg" alt="" />
                        }
                      </span>
                      <span class="quick-filter-text">{{ t('frontOffice.quick.' + quick.key, quick.label) }}</span>
                    </label>
                  }
                </section>
                <section class="quick-filter-actions">
                  <button type="button" class="quick-filter-clear" [disabled]="!selectedQuickFilterCount()" (click)="clearSelectedQuickFilters()">{{ t('frontOffice.common.clear', 'Clear') }}</button>
                  <button type="button" class="quick-filter-apply" [disabled]="!selectedQuickFilterCount()" (click)="applySelectedQuickFilters()">{{ t('frontOffice.common.apply', 'Apply') }}</button>
                </section>
              </section>
            }
            <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.filter', 'Filter') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-operations">
            <button type="button" class="ribbon-command ribbon-command--success" [attr.aria-label]="t('frontOffice.common.checkIn', 'Check-in')" [disabled]="!quickView || !canCheckIn(quickView)" (click)="checkInSelected()">
              <span class="ribbon-icon ribbon-icon-checkin" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/check-in.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.checkIn', 'Check-in') }}</span>
            </button>
            <button type="button" class="ribbon-command" [attr.aria-label]="t('frontOffice.common.checkout', 'Checkout')" [disabled]="!quickView || !canCheckout(quickView)" (click)="checkoutSelected()">
              <span class="ribbon-icon ribbon-icon-checkout" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/check-out.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.checkout', 'Checkout') }}</span>
            </button>
            <button type="button" class="ribbon-command" [attr.aria-label]="t('frontOffice.common.roomMove', 'Room Move')" [disabled]="!quickView || !canRoomMove(quickView)" (click)="roomMoveSelected()">
              <span class="ribbon-icon ribbon-icon-room-move" aria-hidden="true">
                <svg viewBox="0 0 32 32">
                  <path class="icon-fill" d="M6 10h9v14H6z"></path>
                  <path class="icon-fill" d="M18 7h8v17h-8z"></path>
                  <path d="M6 10h9v14H6z"></path>
                  <path d="M18 7h8v17h-8z"></path>
                  <path class="icon-accent" d="M13 16h9"></path>
                  <path class="icon-accent" d="m19 13 3 3-3 3"></path>
                </svg>
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.roomMove', 'Room Move') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command--danger" [attr.aria-label]="t('common.cancel', 'Cancel')" [disabled]="!quickView || !canCancel(quickView)" (click)="cancelSelected()">
              <span class="ribbon-icon ribbon-icon-delete" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/travel_cancel.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('common.cancel', 'Cancel') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command--danger" [attr.aria-label]="t('frontOffice.common.noShow', 'No-show')" [disabled]="!quickView || !canMarkNoShow(quickView)" (click)="markSelectedNoShow()">
              <span class="ribbon-icon ribbon-icon-finalize" aria-hidden="true">
                <svg viewBox="0 0 32 32">
                  <circle class="icon-fill" cx="14" cy="11" r="4"></circle>
                  <path d="M14 15c-5 0-8 3-8 8v2h11"></path>
                  <path class="icon-danger" d="M20 18h6"></path>
                  <path class="icon-danger" d="M26 18c0 3-2 6-6 7"></path>
                </svg>
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.noShow', 'No-show') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.operations', 'Operations') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-payments">
            <button type="button" class="ribbon-command ribbon-command-wide" [attr.aria-label]="t('frontOffice.common.payment', 'Payment')" [disabled]="!quickView || paymentDialogLoading" (click)="paymentOptionSelected()">
              <span class="ribbon-icon ribbon-icon-payment" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/payment-options.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.payment', 'Payment') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command-wide" [attr.aria-label]="t('frontOffice.common.charges', 'Charges')" [disabled]="!quickView" (click)="folioChargesSelected()">
              <span class="ribbon-icon ribbon-icon-folio" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/charges.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.charges', 'Charges') }}</span>
            </button>
            <button type="button" class="ribbon-command" [attr.aria-label]="t('frontOffice.common.postCharge', 'Post Charge')" [disabled]="!quickView" (click)="postChargeSelected()">
              <span class="ribbon-icon ribbon-icon-post-charge" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/post-charges.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.postCharge', 'Post Charge') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.payments', 'Payments') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-tools">
            <button type="button" class="ribbon-command ribbon-command--secondary" [attr.aria-label]="t('frontOffice.common.audit', 'Audit')" [disabled]="!quickView" (click)="auditSelected()">
              <span class="ribbon-icon ribbon-icon-audit" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/audit.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.audit', 'Audit') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command--secondary" [attr.aria-label]="t('frontOffice.common.refresh', 'Refresh')" (click)="load()" [disabled]="loading || !hotelId">
              <span class="ribbon-icon ribbon-icon-refresh" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/refresh_data.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.refresh', 'Refresh') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command--secondary" [attr.aria-label]="t('frontOffice.bookingList.openPlanner', 'Open Planner')" (click)="openPlannerFromRibbon()">
              <span class="ribbon-icon ribbon-icon-planner" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/calendar.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.planner', 'Planner') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.tools', 'Tools') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-documents">
            <button type="button" class="ribbon-command ribbon-command-wide ribbon-command--secondary" [attr.aria-label]="t('frontOffice.common.printVoucher', 'Print Voucher')" disabled>
              <span class="ribbon-icon ribbon-icon-print" aria-hidden="true">
                <svg viewBox="0 0 32 32">
                  <path class="icon-fill" d="M10 5h12v8H10z"></path>
                  <path d="M10 5h12v8H10z"></path>
                  <path d="M8 14h16a3 3 0 0 1 3 3v6h-5"></path>
                  <path d="M10 23H5v-6a3 3 0 0 1 3-3"></path>
                  <path class="icon-accent" d="M10 20h12v7H10z"></path>
                  <path d="M23 17h.1"></path>
                </svg>
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.printVoucher', 'Print Voucher') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command-wide ribbon-command--secondary" [attr.aria-label]="t('frontOffice.common.sendConfirmation', 'Send Confirmation')" disabled>
              <span class="ribbon-icon ribbon-icon-send" aria-hidden="true">
                <svg viewBox="0 0 32 32">
                  <path class="icon-fill" d="M5 9h22v15H5z"></path>
                  <path d="M5 9h22v15H5z"></path>
                  <path d="m6 10 10 8 10-8"></path>
                  <path class="icon-accent" d="M20 22h7"></path>
                  <path class="icon-accent" d="m24 18 4 4-4 4"></path>
                </svg>
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.sendConfirmation', 'Send Confirmation') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.documents', 'Documents') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-export">
            <button
              type="button"
              class="ribbon-command ribbon-command--success"
              [attr.aria-label]="t('frontOffice.common.excel', 'Excel')"
              [disabled]="exporting || loading || !hotelId || response.totalRecords === 0"
              (click)="exportBookings()"
            >
              <span class="ribbon-icon ribbon-icon-excel" aria-hidden="true">
                <img src="assets/hotelerp/shell%20tabs%20icon/excel.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.excel', 'Excel') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.export', 'Export') }}</span>
          </section>
        </section>
        <button
          type="button"
          class="ribbon-toggle"
          [class.ribbon-toggle--collapsed]="ribbonCollapsed"
          [attr.aria-expanded]="!ribbonCollapsed"
          aria-controls="booking-list-ribbon"
          [attr.aria-label]="ribbonCollapsed ? t('frontOffice.bookingList.expandRibbon', 'Expand ribbon') : t('frontOffice.bookingList.collapseRibbon', 'Collapse ribbon')"
          (click)="toggleRibbon()"
        >
          <span></span>
        </button>
      </section>

      <section class="content">
        @if (errorMessage) {
          <section class="alert error">{{ errorMessage }}</section>
        }
        @if (successMessage) {
          <section class="alert success">{{ successMessage }}</section>
        }
        <section class="search-row">
          <label class="search-box">
            <span class="search-icon" aria-hidden="true"></span>
            <input
              type="search"
              [(ngModel)]="filters.search"
              name="bookingListSearch"
              [placeholder]="t('common.search', 'Search')"
              [attr.aria-label]="t('frontOffice.bookingList.searchPlaceholder', 'Booking No / Guest / Mobile / Email')"
              (keyup.enter)="search()"
            />
            <button
              type="button"
              class="search-clear"
              [attr.aria-label]="t('frontOffice.bookingList.clearSearch', 'Clear search')"
              (click)="clearSearch()"
            ></button>
          </label>
          @if (activeFilterChips().length) {
            <section class="active-filter-strip" [attr.aria-label]="t('frontOffice.bookingList.activeFilters', 'Active filters')">
              @for (chip of activeFilterChips(); track chip) {
                <span>{{ chip }}</span>
              }
              <button type="button" (click)="clearActiveFilters()">{{ t('frontOffice.common.clear', 'Clear') }}</button>
            </section>
          }
        </section>

        <section class="grid-shell">
          <section class="scroll-columns" [attr.aria-label]="t('frontOffice.bookingList.columnControls', 'Booking list column controls')">
            <button type="button" class="scroll-button" (click)="scrollBookingColumns('left')">
              <span class="scroll-icon" aria-hidden="true">&laquo;</span>
              <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
            </button>
            <div class="worksheet-title">{{ t('frontOffice.bookingList.title', 'Booking List') }}</div>
            <button type="button" class="scroll-button" (click)="scrollBookingColumns('right')">
              <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
              <span class="scroll-icon" aria-hidden="true">&raquo;</span>
            </button>
          </section>

          <section class="table-wrap pms-grid-wrap" #bookingTableWrap>
            <table class="pms-table booking-grid">
              <colgroup>
                <col style="width: 150px" />
                <col style="width: 152px" />
                <col style="width: 152px" />
                <col style="width: 150px" />
                <col style="width: 110px" />
                <col style="width: 150px" />
                <col style="width: 150px" />
                <col style="width: 115px" />
                <col style="width: 115px" />
                <col style="width: 115px" />
                <col style="width: 115px" />
                <col style="width: 115px" />
                <col style="width: 200px" />
                <col style="width: 150px" />
                <col style="width: 150px" />
              </colgroup>
              <thead>
                <tr>
                  <th [class]="sortHeaderClass('BookingNumber')" [attr.aria-sort]="ariaSort('BookingNumber')">
                    <button type="button" (click)="sort('BookingNumber')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.bookingNo', 'Booking No'), 'BookingNumber')">{{ t('frontOffice.bookingList.column.bookingNo', 'Booking No') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('PrimaryGuestName')" [attr.aria-sort]="ariaSort('PrimaryGuestName')">
                    <button type="button" (click)="sort('PrimaryGuestName')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.guest', 'Guest'), 'PrimaryGuestName')">{{ t('frontOffice.bookingList.column.guest', 'Guest') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('MobileNumber')" [attr.aria-sort]="ariaSort('MobileNumber')">
                    <button type="button" (click)="sort('MobileNumber')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.mobile', 'Mobile'), 'MobileNumber')">{{ t('frontOffice.bookingList.column.mobile', 'Mobile') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('CheckInDate')" [attr.aria-sort]="ariaSort('CheckInDate')">
                    <button type="button" (click)="sort('CheckInDate')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.stay', 'Stay'), 'CheckInDate')">{{ t('frontOffice.bookingList.column.stay', 'Stay') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('RoomNumberSummary')" [attr.aria-sort]="ariaSort('RoomNumberSummary')">
                    <button type="button" (click)="sort('RoomNumberSummary')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.roomNo', 'Room No'), 'RoomNumberSummary')">{{ t('frontOffice.bookingList.column.roomNo', 'Room No') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('RoomTypeSummary')" [attr.aria-sort]="ariaSort('RoomTypeSummary')">
                    <button type="button" (click)="sort('RoomTypeSummary')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.room', 'Room'), 'RoomTypeSummary')">{{ t('frontOffice.bookingList.column.room', 'Room') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('BedTypeSummary')" [attr.aria-sort]="ariaSort('BedTypeSummary')">
                    <button type="button" (click)="sort('BedTypeSummary')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.bedType', 'Bed Type'), 'BedTypeSummary')">{{ t('frontOffice.bookingList.column.bedType', 'Bed Type') }}</button>
                  </th>
                  <th [class]="'amount ' + sortHeaderClass('GrandTotalAmount')" [attr.aria-sort]="ariaSort('GrandTotalAmount')">
                    <button type="button" (click)="sort('GrandTotalAmount')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.total', 'Total'), 'GrandTotalAmount')">{{ t('frontOffice.bookingList.column.total', 'Total') }}</button>
                  </th>
                  <th [class]="'amount ' + sortHeaderClass('RoomChargesAmount')" [attr.aria-sort]="ariaSort('RoomChargesAmount')">
                    <button type="button" (click)="sort('RoomChargesAmount')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.roomCharges', 'Room Charges'), 'RoomChargesAmount')">{{ t('frontOffice.bookingList.column.roomCharges', 'Room Charges') }}</button>
                  </th>
                  <th [class]="'amount ' + sortHeaderClass('ExtraChargesAmount')" [attr.aria-sort]="ariaSort('ExtraChargesAmount')">
                    <button type="button" (click)="sort('ExtraChargesAmount')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.extraCharges', 'Extra Charges'), 'ExtraChargesAmount')">{{ t('frontOffice.bookingList.column.extraCharges', 'Extra Charges') }}</button>
                  </th>
                  <th [class]="'amount ' + sortHeaderClass('TaxAmount')" [attr.aria-sort]="ariaSort('TaxAmount')">
                    <button type="button" (click)="sort('TaxAmount')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.tax', 'Tax'), 'TaxAmount')">{{ t('frontOffice.bookingList.column.tax', 'Tax') }}</button>
                  </th>
                  <th [class]="'amount ' + sortHeaderClass('BalanceAmount')" [attr.aria-sort]="ariaSort('BalanceAmount')">
                    <button type="button" (click)="sort('BalanceAmount')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.balance', 'Balance'), 'BalanceAmount')">{{ t('frontOffice.bookingList.column.balance', 'Balance') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('BookingStatus')" [attr.aria-sort]="ariaSort('BookingStatus')">
                    <button type="button" (click)="sort('BookingStatus')" [attr.aria-label]="sortLabel(t('frontOffice.bookingList.column.state', 'State'), 'BookingStatus')">{{ t('frontOffice.bookingList.column.state', 'State') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('CheckInDate')" [attr.aria-sort]="ariaSort('CheckInDate')">
                    <button type="button" (click)="sort('CheckInDate')" [attr.aria-label]="sortLabel(t('frontOffice.common.checkIn', 'Check-in'), 'CheckInDate')">{{ t('frontOffice.common.checkIn', 'Check-in') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('CheckoutDate')" [attr.aria-sort]="ariaSort('CheckoutDate')">
                    <button type="button" (click)="sort('CheckoutDate')" [attr.aria-label]="sortLabel(t('frontOffice.common.checkout', 'Checkout'), 'CheckoutDate')">{{ t('frontOffice.common.checkout', 'Checkout') }}</button>
                  </th>
                </tr>
              </thead>
              <tbody>
                @if (loading) {
                  <tr class="status-row">
                    <td colspan="15">{{ t('common.loading', 'Loading') }}</td>
                  </tr>
                } @else if (!response.items.length) {
                  <tr class="status-row">
                    <td colspan="15">{{ t('frontOffice.bookingList.emptyTitle', 'No bookings found') }}</td>
                  </tr>
                } @else {
                  @for (booking of response.items; track booking.bookingId) {
                    <tr
                      (click)="openQuickView(booking)"
                      (dblclick)="openBooking(booking)"
                      (keydown.enter)="openBookingFromKeyboard($event, booking)"
                      (keydown.space)="openQuickViewFromKeyboard($event, booking)"
                      (keydown.arrowUp)="moveQuickViewFromKeyboard($event, booking, -1)"
                      (keydown.arrowDown)="moveQuickViewFromKeyboard($event, booking, 1)"
                      [class.selected]="quickView?.bookingId === booking.bookingId"
                      [class.highlight-created]="isHighlightedBooking(booking)"
                      [attr.aria-label]="t('frontOffice.bookingList.openQuickView', 'Open quick view') + ': ' + booking.bookingNumber"
                      [attr.aria-selected]="quickView?.bookingId === booking.bookingId ? 'true' : 'false'"
                      [attr.tabindex]="0"
                    >
                      <td [title]="booking.bookingNumber">{{ booking.bookingNumber }}</td>
                      <td [title]="booking.primaryGuestName || '--'">{{ booking.primaryGuestName || '--' }}</td>
                      <td [title]="booking.mobileNumber || '--'">{{ booking.mobileNumber || '--' }}</td>
                      <td [title]="stayDetails(booking)">{{ stayDetails(booking) }}</td>
                      <td [title]="booking.roomNumberSummary || '--'">{{ booking.roomNumberSummary || '--' }}</td>
                      <td [title]="booking.roomTypeSummary || booking.roomSummary || '--'">{{ booking.roomTypeSummary || booking.roomSummary || '--' }}</td>
                      <td [title]="booking.bedTypeSummary || '--'">{{ booking.bedTypeSummary || '--' }}</td>
                      <td class="amount" [title]="money(booking.grandTotalAmount)">{{ money(booking.grandTotalAmount) }}</td>
                      <td class="amount" [title]="money(booking.roomChargesAmount ?? 0)">{{ money(booking.roomChargesAmount ?? 0) }}</td>
                      <td class="amount" [title]="money(booking.extraChargesAmount ?? 0)">{{ money(booking.extraChargesAmount ?? 0) }}</td>
                      <td class="amount" [title]="money(booking.taxAmount ?? 0)">{{ money(booking.taxAmount ?? 0) }}</td>
                      <td class="amount" [title]="money(booking.balanceAmount)">{{ money(booking.balanceAmount) }}</td>
                      <td [title]="label(booking.bookingStatus)">{{ label(booking.bookingStatus) }}</td>
                      <td [title]="booking.checkInDate">{{ booking.checkInDate }}</td>
                      <td [title]="booking.checkoutDate">{{ booking.checkoutDate }}</td>
                    </tr>
                  }
                }
              </tbody>
            </table>
          </section>

          <nav class="booking-pager pms-pager" [attr.aria-label]="t('frontOffice.bookingList.pagination', 'Booking pagination')">
            <section class="pager-side pager-side-left">
              <button type="button" class="pager-btn pager-first" [attr.aria-label]="t('frontOffice.bookingList.firstPage', 'First page')" [disabled]="currentPage() <= 1" (click)="firstPage()"></button>
              <button type="button" class="pager-btn pager-prev" [attr.aria-label]="t('frontOffice.bookingList.previousPage', 'Previous page')" [disabled]="currentPage() <= 1" (click)="previousPage()"></button>
            </section>
            <section class="pager-center">
              <span>{{ t('frontOffice.bookingList.page', 'Page') }}</span>
              <input
                type="number"
                min="1"
                [max]="totalPages()"
                [ngModel]="currentPage()"
                [ngModelOptions]="{ standalone: true }"
                [attr.aria-label]="t('frontOffice.bookingList.currentPage', 'Current page')"
                (change)="goToPage($any($event.target).value)"
                (keyup.enter)="goToPage($any($event.target).value)"
              />
              <span>{{ t('frontOffice.bookingList.ofPages', 'of {total}', { total: totalPages() }) }}</span>
              <span class="pager-total">{{ t('frontOffice.bookingList.totalRecords', 'Total: {total}', { total: response.totalRecords }) }}</span>
            </section>
            <section class="pager-side pager-side-right">
              <button type="button" class="pager-btn pager-next" [attr.aria-label]="t('frontOffice.bookingList.nextPage', 'Next page')" [disabled]="currentPage() >= totalPages()" (click)="nextPage()"></button>
              <button type="button" class="pager-btn pager-last" [attr.aria-label]="t('frontOffice.bookingList.lastPage', 'Last page')" [disabled]="currentPage() >= totalPages()" (click)="lastPage()"></button>
            </section>
          </nav>
        </section>
      </section>

      @if (paymentReceipt) {
        <app-payment-receipt-dialog [receipt]="paymentReceipt" (close)="paymentReceipt = null"></app-payment-receipt-dialog>
      }

      @if (chargesBookingId) {
        <app-charges-drawer
          [bookingId]="chargesBookingId"
          (close)="closeChargesDrawer()"
          (collectPayment)="collectPaymentFromCharges($event)"
          (postCharge)="postChargeFromCharges($event)"
          (openFullFolio)="openFullFolioFromCharges($event)">
        </app-charges-drawer>
      }

      @if (postChargeBookingId) {
        <app-post-charge-drawer
          [bookingId]="postChargeBookingId"
          (close)="closePostChargeDrawer()"
          (completed)="postChargeCompleted($event)">
        </app-post-charge-drawer>
      }

      @if (roomMoveBookingId) {
        <app-room-move-drawer
          [bookingId]="roomMoveBookingId"
          (close)="closeRoomMoveDrawer()"
          (completed)="roomMoveCompleted()">
        </app-room-move-drawer>
      }

      @if (checkInDrawerBooking) {
        <app-booking-check-in-drawer
          [booking]="checkInDrawerBooking"
          (close)="closeCheckInDrawer()"
          (completed)="checkInCompleted($event)"
          (collectBalance)="collectBalanceFromCheckIn($event)"
          (openFullCheckIn)="openFullCheckInFromDrawer($event)">
        </app-booking-check-in-drawer>
      }

      @if (checkoutDrawerBooking) {
        <app-booking-checkout-drawer
          [booking]="checkoutDrawerBooking"
          (close)="closeCheckoutDrawer()"
          (completed)="checkoutCompleted($event)"
          (collectBalance)="collectBalanceFromCheckout($event)"
          (openFullCheckout)="openFullCheckoutFromDrawer($event)"
          (viewFolio)="viewFolioFromCheckout($event)">
        </app-booking-checkout-drawer>
      }

      @if (auditDrawerBooking) {
        <app-booking-audit-drawer
          [booking]="auditDrawerBooking"
          (close)="closeAuditDrawer()"
          (openFullHistory)="openFullHistoryFromAudit($event)">
        </app-booking-audit-drawer>
      }

      @if (selectedPaymentSummary) {
        <app-collect-payment-dialog
          presentation="drawer"
          [summary]="selectedPaymentSummary"
          [defaultAmount]="defaultPaymentAmount"
          [drawerLayer]="collectPaymentDrawerLayer()"
          [drawerCancelLabel]="collectPaymentBackLabel()"
          (close)="closeCollectPayment()"
          (completed)="paymentCollected($event)">
        </app-collect-payment-dialog>
      }

      @if (screenLoadingMessage) {
        <section class="screen-loader" role="status" aria-live="polite" aria-busy="true">
          <div class="screen-loader-panel">
            <div class="screen-loader-mark" aria-hidden="true">
              <span></span>
              <span></span>
              <span></span>
            </div>
            <strong>{{ screenLoadingMessage }}</strong>
            <small>{{ t('frontOffice.common.screenLoadingSubtext', 'Preparing your screen and data.') }}</small>
          </div>
        </section>
      }
    </section>
  `,
  styles: [`
    :host {
      display: block;
      width: 100%;
      height: calc(100vh - var(--pms-topbar-height, 76px));
      min-width: 1024px;
      min-height: 0;
      background: #f4f4f4;
      color: #111;
      font: 11px/1.25 Arial, Helvetica, sans-serif;
      overflow: hidden;
    }

    .ops-page {
      display: flex;
      width: 100%;
      height: 100%;
      min-width: 1024px;
      min-height: 0;
      flex-direction: column;
      background: #f4f4f4;
      color: #111;
      overflow: hidden;
    }

    .screen-loader {
      position: fixed;
      inset: 0;
      z-index: 900;
      display: grid;
      place-items: center;
      padding: 24px;
      background: rgba(244, 244, 244, 0.76);
      backdrop-filter: blur(3px);
    }

    .screen-loader-panel {
      display: grid;
      width: min(360px, calc(100vw - 48px));
      justify-items: center;
      gap: 10px;
      border: 1px solid #b8c0c5;
      border-top: 4px solid #007ac3;
      border-radius: 6px;
      background: #fff;
      box-shadow: 0 18px 42px rgba(15, 31, 51, 0.24);
      padding: 26px 24px 22px;
      color: #111;
      text-align: center;
    }

    .screen-loader-mark {
      display: inline-flex;
      align-items: end;
      justify-content: center;
      gap: 5px;
      width: 54px;
      height: 38px;
      margin-bottom: 2px;
    }

    .screen-loader-mark span {
      display: block;
      width: 10px;
      border: 1px solid #005a8f;
      border-radius: 2px 2px 0 0;
      background: linear-gradient(180deg, #dff2fa 0%, #007ac3 100%);
      animation: screen-loader-rise 840ms ease-in-out infinite;
    }

    .screen-loader-mark span:nth-child(1) {
      height: 20px;
    }

    .screen-loader-mark span:nth-child(2) {
      height: 31px;
      animation-delay: 120ms;
    }

    .screen-loader-mark span:nth-child(3) {
      height: 24px;
      animation-delay: 240ms;
    }

    .screen-loader-panel strong {
      color: #005a8f;
      font-size: 15px;
      font-weight: 850;
    }

    .screen-loader-panel small {
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 800;
    }

    @keyframes screen-loader-rise {
      0%, 100% {
        transform: scaleY(0.72);
        opacity: 0.64;
      }

      48% {
        transform: scaleY(1);
        opacity: 1;
      }
    }

    button,
    input {
      font: inherit;
    }

    button:disabled {
      cursor: default;
      opacity: 0.45;
    }

    .front-office-tab-strip {
      position: relative;
      z-index: 620;
      display: flex;
      height: var(--pms-tabbar-height, 32px);
      min-height: var(--pms-tabbar-height, 32px);
      flex: 0 0 var(--pms-tabbar-height, 32px);
      align-items: stretch;
      overflow-x: auto;
      overflow-y: hidden;
      margin-top: calc(-1 * var(--pms-tabbar-height, 32px));
      margin-left: 122px;
      background: #1f1f1f;
      scrollbar-width: thin;
    }

    .front-office-tab-strip button {
      min-width: 94px;
      flex: 0 0 auto;
      padding: 0 12px;
      border: 0;
      border-right: 1px solid #2e2e2e;
      background: transparent;
      color: #fff;
      cursor: pointer;
      font-size: 11px;
      font-weight: 800;
      line-height: var(--pms-tabbar-height, 32px);
      white-space: nowrap;
    }

    .front-office-tab-strip button.active {
      background: #0078b7;
      color: #fff;
    }

    .booking-ribbon {
      position: relative;
      z-index: 5;
      display: block;
      height: 104px;
      min-height: 104px;
      flex: 0 0 104px;
      overflow: visible;
      border: 0;
      border-bottom: 1px solid #bcc7cf;
      background: linear-gradient(180deg, #ffffff 0%, #fbfdff 64%, #f4f8fb 100%);
      box-shadow: 0 2px 6px rgba(15, 31, 51, 0.14);
      transition: flex-basis 160ms ease, height 160ms ease, min-height 160ms ease;
    }

    .booking-ribbon--collapsed {
      height: 54px;
      min-height: 54px;
      flex-basis: 54px;
      border-bottom: 1px solid #bcc7cf;
      box-shadow: none;
    }

    .booking-ribbon--menu-open {
      z-index: 760;
    }

    .ribbon-inner {
      display: flex;
      height: 100%;
      min-width: 0;
      padding-right: 22px;
    }

    .ribbon-toggle {
      position: absolute;
      right: 0;
      bottom: 0;
      z-index: 2;
      width: 31px;
      height: 11px;
      padding: 0;
      border: 0;
      background: transparent;
      cursor: pointer;
    }

    .ribbon-toggle span {
      position: absolute;
      right: 12px;
      top: 3px;
      width: 0;
      height: 0;
      border-right: 4px solid transparent;
      border-left: 4px solid transparent;
      border-bottom: 5px solid #007ac3;
    }

    .ribbon-toggle--collapsed span {
      top: 23px;
      border-top: 5px solid #007ac3;
      border-bottom: 0;
    }

    .booking-ribbon--collapsed .ribbon-toggle {
      top: 0;
      bottom: auto;
      height: 53px;
      border-left: 1px solid #d7e1e7;
      background: linear-gradient(180deg, #fafcfd 0%, #f1f5f8 100%);
    }

    .ribbon-toggle:hover,
    .ribbon-toggle:focus-visible {
      background: #edf5f9;
      outline: 2px solid #0097c9;
      outline-offset: -2px;
    }

    .ribbon-group {
      position: relative;
      display: flex;
      min-width: 72px;
      height: 100%;
      align-items: flex-start;
      gap: 6px;
      padding: 7px 8px 18px;
      border-right: 1px solid #d8e0e6;
      background: linear-gradient(180deg, rgba(255, 255, 255, 0.95) 0%, rgba(248, 251, 253, 0.92) 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.9);
    }

    .ribbon-group::before {
      position: absolute;
      top: 0;
      right: 10px;
      left: 10px;
      height: 2px;
      border-radius: 0 0 2px 2px;
      background: linear-gradient(90deg, rgba(0, 122, 195, 0.18) 0%, rgba(0, 122, 195, 0.05) 100%);
      content: "";
      pointer-events: none;
    }

    .ribbon-group-booking {
      min-width: 122px;
    }

    .ribbon-group-filter {
      min-width: 78px;
    }

    .ribbon-group-filter--open {
      z-index: 2;
    }

    .ribbon-group-operations {
      min-width: 266px;
    }

    .ribbon-group-payments {
      min-width: 198px;
    }

    .ribbon-group-tools {
      min-width: 176px;
    }

    .ribbon-group-documents {
      min-width: 146px;
    }

    .ribbon-group-export {
      min-width: 70px;
    }

    .ribbon-group-title {
      position: absolute;
      right: 0;
      bottom: 4px;
      left: 0;
      pointer-events: none;
      color: #0b5c8a;
      font-size: 11px;
      font-weight: 800;
      line-height: 1;
      text-align: center;
      text-shadow: 0 1px 0 rgba(255, 255, 255, 0.9);
    }

    .booking-ribbon--collapsed .ribbon-group {
      min-width: auto;
      height: 53px;
      align-items: center;
      gap: 5px;
      padding: 5px 7px;
    }

    .booking-ribbon--collapsed .ribbon-group-booking,
    .booking-ribbon--collapsed .ribbon-group-filter,
    .booking-ribbon--collapsed .ribbon-group-operations,
    .booking-ribbon--collapsed .ribbon-group-payments,
    .booking-ribbon--collapsed .ribbon-group-tools,
    .booking-ribbon--collapsed .ribbon-group-documents,
    .booking-ribbon--collapsed .ribbon-group-export {
      min-width: auto;
    }

    .booking-ribbon--collapsed .ribbon-group::before,
    .booking-ribbon--collapsed .ribbon-group-title {
      display: none;
    }

    .ribbon-command {
      position: relative;
      z-index: 1;
      display: flex;
      width: 52px;
      height: 74px;
      box-sizing: border-box;
      flex-direction: column;
      align-items: center;
      justify-content: flex-start;
      gap: 4px;
      padding: 4px 2px 0;
      border: 1px solid transparent;
      border-radius: 6px;
      background: transparent;
      color: #102941;
      cursor: pointer;
      text-align: center;
      transition:
        background 120ms ease,
        border-color 120ms ease,
        box-shadow 120ms ease,
        transform 120ms ease;
    }

    .ribbon-command-wide {
      width: 66px;
    }

    .booking-ribbon--collapsed .ribbon-command {
      width: 46px;
      height: 44px;
      justify-content: center;
      padding: 0;
      overflow: visible;
    }

    .ribbon-command:hover:not(:disabled),
    .ribbon-command:focus-visible {
      border-color: #c7dde9;
      background: linear-gradient(180deg, rgba(239, 247, 252, 0.98) 0%, rgba(225, 239, 248, 0.94) 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.92), 0 1px 3px rgba(15, 31, 51, 0.08);
      outline: none;
      transform: translateY(-1px);
    }

    .ribbon-icon {
      position: relative;
      display: block;
      width: 38px;
      height: 38px;
      margin-bottom: 2px;
      border: 1px solid #ccdbe4;
      border-radius: 8px;
      background:
        linear-gradient(180deg, #ffffff 0%, #f7fbfe 56%, #eaf3f8 100%);
      box-shadow:
        inset 0 1px 0 rgba(255, 255, 255, 0.95),
        0 1px 2px rgba(15, 31, 51, 0.08);
    }

    .booking-ribbon--collapsed .ribbon-icon {
      margin: 0;
      width: 36px;
      height: 36px;
      transform: none;
    }

    .ribbon-icon-open,
    .ribbon-icon-planner,
    .ribbon-icon-add,
    .ribbon-icon-filter,
    .ribbon-icon-checkin,
    .ribbon-icon-checkout,
    .ribbon-icon-room-move,
    .ribbon-icon-payment,
    .ribbon-icon-folio,
    .ribbon-icon-post-charge,
    .ribbon-icon-delete,
    .ribbon-icon-finalize,
    .ribbon-icon-audit,
    .ribbon-icon-print,
    .ribbon-icon-send,
    .ribbon-icon-refresh,
    .ribbon-icon-excel {
      display: grid;
      place-items: center;
      border: 1px solid #b8d6e5;
      border-radius: 3px;
      background:
        linear-gradient(180deg, #ffffff 0%, #f5fbfd 45%, #e6f5fb 100%);
      box-shadow:
        inset 0 1px 0 #fff,
        0 1px 1px rgba(0, 0, 0, 0.08);
    }

    .ribbon-icon::before,
    .ribbon-icon::after {
      display: none !important;
      content: none !important;
    }

    .ribbon-icon svg {
      position: relative;
      z-index: 1;
      width: 24px;
      height: 24px;
      overflow: visible;
      fill: none;
      stroke: #1a78aa;
      stroke-linecap: round;
      stroke-linejoin: round;
      stroke-width: 2.1;
    }

    .ribbon-icon img {
      position: relative;
      z-index: 1;
      width: 24px;
      height: 24px;
      display: block;
    }

    .ribbon-icon .icon-fill {
      fill: #dff2fa;
      stroke: none;
    }

    .ribbon-icon .icon-fill-danger {
      fill: #f3e7e3;
    }

    .ribbon-icon .icon-fill-green {
      fill: #e4f4eb;
    }

    .ribbon-icon .icon-accent {
      stroke: #31a66a;
    }

    .ribbon-icon .icon-danger {
      stroke: #9d4646;
    }

    .ribbon-command:disabled {
      opacity: 0.58;
      transform: none;
    }

    .ribbon-command:disabled .ribbon-icon {
      border-color: #dbe3e8;
      background: linear-gradient(180deg, #ffffff 0%, #f4f7f9 100%);
      filter: grayscale(0.18) saturate(0.35);
    }

    .ribbon-command:not(:disabled):hover .ribbon-icon,
    .ribbon-command:focus-visible .ribbon-icon {
      border-color: #8dbed8;
      background: linear-gradient(180deg, #ffffff 0%, #eef8fd 52%, #dfeff8 100%);
    }

    .ribbon-command--primary .ribbon-icon {
      border-color: #9fc6dc;
      background: linear-gradient(180deg, #ffffff 0%, #eff8ff 54%, #dbeef9 100%);
    }

    .ribbon-command--primary .ribbon-label {
      color: #0a5e8d;
    }

    .ribbon-command--accent .ribbon-icon,
    .ribbon-command--success .ribbon-icon {
      border-color: #b7d8c2;
      background: linear-gradient(180deg, #ffffff 0%, #f3fbf5 54%, #e2f2e7 100%);
    }

    .ribbon-command--accent .ribbon-label,
    .ribbon-command--success .ribbon-label {
      color: #1c6e43;
    }

    .ribbon-command--danger .ribbon-icon {
      border-color: #e1c5c1;
      background: linear-gradient(180deg, #ffffff 0%, #fdf4f3 56%, #f5e7e4 100%);
    }

    .ribbon-command--danger .ribbon-label {
      color: #8f4040;
    }

    .ribbon-command--danger .ribbon-icon svg {
      stroke: #9d4646;
    }

    .ribbon-command--secondary .ribbon-icon {
      border-color: #d3dde4;
      background: linear-gradient(180deg, #ffffff 0%, #f7fafc 54%, #edf3f7 100%);
    }

    .ribbon-command--secondary .ribbon-label {
      color: #36536a;
    }

    .ribbon-label {
      display: block;
      width: 100%;
      min-height: 24px;
      overflow: hidden;
      color: #112d46;
      font-size: 10px;
      font-weight: 700;
      line-height: 12px;
      text-align: center;
      overflow-wrap: anywhere;
    }

    .booking-ribbon--collapsed .ribbon-label {
      display: none;
    }

    .quick-filter-trigger {
      position: relative;
    }

    .add-menu-trigger {
      position: relative;
    }

    .add-menu-trigger[aria-expanded="true"] {
      border-color: #9fc6dc;
      background: linear-gradient(180deg, #f7fcff 0%, #e5f2f9 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.95);
    }

    .add-menu {
      position: absolute;
      top: 79px;
      left: 8px;
      z-index: 31;
      width: 224px;
      overflow: visible;
      border: 1px solid #95b5c7;
      border-top: 3px solid #0a79b3;
      border-radius: 6px;
      background: linear-gradient(180deg, #ffffff 0%, #f7fbfd 100%);
      box-shadow: 0 12px 24px rgba(15, 31, 51, 0.24), 0 2px 4px rgba(15, 31, 51, 0.18);
      color: #111;
    }

    .add-menu::before {
      position: absolute;
      top: -9px;
      left: 21px;
      width: 12px;
      height: 12px;
      border-top: 1px solid #7fa9bf;
      border-left: 1px solid #7fa9bf;
      background: #fff;
      content: "";
      transform: rotate(45deg);
    }

    .booking-ribbon--collapsed .add-menu {
      top: 53px;
    }

    .add-menu-option {
      display: flex;
      width: 100%;
      min-height: 36px;
      align-items: center;
      gap: 8px;
      padding: 5px 8px;
      border: 0;
      border-bottom: 1px solid #d9e4ea;
      background: transparent;
      color: #111;
      cursor: pointer;
      text-align: left;
    }

    .add-menu-option:last-child {
      border-bottom: 0;
    }

    .add-menu-option:hover,
    .add-menu-option:focus-visible {
      background: linear-gradient(180deg, #edf8ff 0%, #d8edf9 100%);
      box-shadow: inset 3px 0 0 #0078b7;
      outline: none;
    }

    .add-menu-option:hover .add-menu-option-icon,
    .add-menu-option:focus-visible .add-menu-option-icon {
      border-color: #6fb6d9;
      background: #fff;
    }

    .add-menu-option-icon {
      display: grid;
      width: 26px;
      height: 26px;
      flex: 0 0 26px;
      place-items: center;
      border: 1px solid #b8d6e5;
      border-radius: 3px;
      background: linear-gradient(180deg, #ffffff 0%, #eef8fc 100%);
      box-shadow: inset 0 1px 0 #fff, 0 1px 1px rgba(15, 31, 51, 0.12);
    }

    .add-menu-option-icon img {
      width: 20px;
      height: 20px;
      display: block;
    }

    .add-menu-option-label {
      overflow: hidden;
      color: #0e263d;
      font-size: 11px;
      font-weight: 800;
      line-height: 15px;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .quick-filter-badge {
      position: absolute;
      top: 1px;
      right: 4px;
      min-width: 15px;
      height: 15px;
      padding: 0 4px;
      border-radius: 999px;
      background: #1f8b53;
      color: #fff;
      font-size: 9px;
      font-weight: 800;
      line-height: 15px;
      text-align: center;
      box-shadow: 0 1px 2px rgba(15, 31, 51, 0.18);
    }

    .booking-ribbon--collapsed .quick-filter-badge {
      top: 1px;
      right: 1px;
    }

    .quick-filter-menu {
      position: absolute;
      top: 79px;
      left: 8px;
      z-index: 80;
      width: 264px;
      overflow: visible;
      border: 1px solid #95b5c7;
      border-top: 3px solid #0a79b3;
      border-radius: 6px;
      background: linear-gradient(180deg, #ffffff 0%, #f7fbfd 100%);
      box-shadow: 0 12px 24px rgba(15, 31, 51, 0.24), 0 2px 4px rgba(15, 31, 51, 0.18);
      box-sizing: border-box;
      color: #111;
      pointer-events: auto;
    }

    .quick-filter-menu::before {
      position: absolute;
      top: -9px;
      left: 27px;
      width: 12px;
      height: 12px;
      border-top: 1px solid #7fa9bf;
      border-left: 1px solid #7fa9bf;
      background: #fff;
      content: "";
      transform: rotate(45deg);
    }

    .booking-ribbon--collapsed .quick-filter-menu {
      top: 53px;
    }

    .quick-filter-options {
      display: grid;
      max-height: min(244px, calc(100vh - 184px));
      overflow-x: hidden;
      overflow-y: auto;
      padding: 5px;
      border-radius: 3px 3px 0 0;
      background: #fff;
      gap: 2px;
      scrollbar-gutter: stable;
    }

    .quick-filter-option {
      position: relative;
      display: flex;
      width: 100%;
      box-sizing: border-box;
      min-height: 28px;
      align-items: center;
      gap: 8px;
      padding: 3px 6px;
      border: 1px solid transparent;
      border-radius: 3px;
      color: #0e263d;
      cursor: pointer;
      line-height: 1;
    }

    .quick-filter-option:hover,
    .quick-filter-option:focus-within {
      border-color: #9cc5dc;
      background: linear-gradient(180deg, #edf8ff 0%, #d8edf9 100%);
      box-shadow: inset 3px 0 0 #0078b7;
    }

    .quick-filter-option--selected {
      border-color: #b7d9b4;
      background: linear-gradient(180deg, #f6fff4 0%, #e6f7e2 100%);
    }

    .quick-filter-input {
      position: absolute;
      width: 1px;
      height: 1px;
      margin: 0;
      opacity: 0;
      pointer-events: none;
    }

    .quick-filter-check {
      display: grid;
      width: 18px;
      height: 18px;
      flex: 0 0 auto;
      place-items: center;
      border: 1px solid #9eb1bb;
      border-radius: 3px;
      background: linear-gradient(180deg, #fff 0%, #eef2f4 100%);
      box-shadow: inset 0 1px 0 #fff, 0 1px 1px rgba(15, 31, 51, 0.1);
    }

    .quick-filter-option--selected .quick-filter-check {
      border-color: #098a00;
      background: #fff;
    }

    .quick-filter-check img {
      width: 16px;
      height: 16px;
      display: block;
    }

    .quick-filter-text {
      overflow: hidden;
      font-size: 11px;
      font-weight: 800;
      line-height: 15px;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .quick-filter-actions {
      display: flex;
      justify-content: flex-end;
      gap: 4px;
      padding: 5px;
      border-top: 1px solid #c7d7df;
      background: linear-gradient(180deg, #f4f8fb 0%, #e9eff3 100%);
    }

    .quick-filter-actions button {
      height: 24px;
      min-width: 58px;
      padding: 0 9px;
      border: 1px solid #9eb1bb;
      border-radius: 2px;
      background: linear-gradient(#fff, #eef2f4);
      color: #005a7f;
      cursor: pointer;
      font-size: 10px;
      font-weight: 800;
      line-height: 22px;
    }

    .quick-filter-actions button:disabled {
      cursor: default;
      opacity: 0.55;
    }

    .quick-filter-apply:not(:disabled) {
      border-color: #0078b7;
      background: #0078b7;
      color: #fff;
    }

    .content {
      display: flex;
      min-height: 0;
      flex: 1 1 auto;
      flex-direction: column;
      background: #f4f4f4;
    }

    .alert {
      height: 26px;
      flex: 0 0 26px;
      padding: 6px 8px;
      border-bottom: 1px solid #e8b3b3;
      background: #fff5f5;
      color: #9f1d1d;
      font-weight: 700;
    }

    .alert.success {
      border-bottom-color: #a8d5bd;
      background: #f0fbf4;
      color: #1d6f43;
    }

    .search-row {
      display: flex;
      height: 34px;
      flex: 0 0 34px;
      align-items: center;
      gap: 7px;
      padding: 6px 0 4px 5px;
      background: #f4f4f4;
    }

    .search-box {
      position: relative;
      display: block;
      width: 626px;
      max-width: calc(100vw - 16px);
      height: 26px;
      border: 1px solid #b9b9b9;
      background: #fff;
      box-shadow: inset 0 1px 2px rgba(0, 0, 0, 0.08);
    }

    .search-box input {
      width: 100%;
      height: 24px;
      padding: 0 27px 0 32px;
      border: 0;
      outline: none;
      color: #111;
      font-size: 11px;
      line-height: 24px;
    }

    .search-box input::placeholder {
      color: #9aa4aa;
    }

    .search-icon {
      position: absolute;
      top: 5px;
      left: 9px;
      width: 13px;
      height: 13px;
      border: 2px solid #6d6d6d;
      border-radius: 50%;
    }

    .search-icon::after {
      position: absolute;
      right: -6px;
      bottom: -4px;
      width: 8px;
      height: 2px;
      background: #6d6d6d;
      transform: rotate(45deg);
      content: "";
    }

    .search-clear {
      position: absolute;
      top: 4px;
      right: 5px;
      width: 18px;
      height: 18px;
      border: 0;
      background: transparent;
      cursor: pointer;
    }

    .search-clear::before,
    .search-clear::after {
      position: absolute;
      top: 8px;
      left: 1px;
      width: 17px;
      height: 2px;
      background: #7a7a7a;
      content: "";
    }

    .search-clear::before {
      transform: rotate(45deg);
    }

    .search-clear::after {
      transform: rotate(-45deg);
    }

    .active-filter-strip {
      display: flex;
      min-width: 0;
      max-width: calc(100vw - 650px);
      align-items: center;
      gap: 4px;
      overflow: hidden;
      white-space: nowrap;
    }

    .active-filter-strip span {
      display: inline-flex;
      max-width: 155px;
      height: 22px;
      align-items: center;
      overflow: hidden;
      padding: 0 7px;
      border: 1px solid #9fc5d9;
      background: #eef8fd;
      color: #005a7f;
      font-size: 10px;
      font-weight: 800;
      line-height: 20px;
      text-overflow: ellipsis;
    }

    .active-filter-strip button {
      height: 22px;
      min-width: 46px;
      padding: 0 7px;
      border: 1px solid #9eb1bb;
      border-radius: 2px;
      background: linear-gradient(#fff, #eef2f4);
      color: #005a7f;
      cursor: pointer;
      font-size: 10px;
      font-weight: 800;
      line-height: 20px;
    }

    .grid-shell {
      display: flex;
      min-height: 0;
      flex: 1 1 auto;
      flex-direction: column;
      padding: 0 4px;
    }

    .scroll-columns {
      display: flex;
      height: 38px;
      flex: 0 0 38px;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      padding: 0 5px;
      border-bottom: 1px solid #aeb4b8;
      background: #f7f7f7;
    }

    .scroll-button {
      display: inline-flex;
      width: 124px;
      height: 32px;
      align-items: center;
      justify-content: center;
      gap: 5px;
      padding: 0 9px;
      border: 1px solid #8cc7eb;
      border-radius: 4px;
      background: #e8f5fc;
      color: #005f92;
      cursor: pointer;
      font: inherit;
      font-weight: 700;
      line-height: 1;
      white-space: nowrap;
    }

    .scroll-button:hover,
    .scroll-button:focus-visible {
      border-color: #4ba5d8;
      background: #d9f0fb;
      outline: 2px solid #bfe6f8;
      outline-offset: 1px;
    }

    .scroll-icon {
      display: inline-flex;
      align-items: center;
      color: #0088c9;
      font-size: 25px;
      font-weight: 700;
      line-height: 1;
    }

    .scroll-text {
      display: inline-flex;
      align-items: center;
      font-size: 11px;
      line-height: 1;
    }

    .worksheet-title {
      flex: 1 1 auto;
      min-width: 0;
      color: #005a8f;
      font-size: 16px;
      font-weight: 500;
      text-align: center;
    }

    .table-wrap {
      min-height: 0;
      flex: 1 1 auto;
      overflow: auto;
      border: 0;
      border-radius: 0;
      background: #fff;
    }

    .booking-grid {
      width: 100%;
      min-width: 2089px;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      color: #111;
      font-size: 11px;
    }

    thead th {
      position: static;
      height: 38px;
      padding: 0 10px;
      border-right: 1px solid #bfc3c6;
      border-bottom: 1px solid #bfc3c6;
      background: #f7f7f7;
      color: #111;
      font-weight: 700;
      text-align: left;
      vertical-align: middle;
      white-space: nowrap;
    }

    .booking-grid thead th:nth-child(1),
    .booking-grid thead th:nth-child(2),
    .booking-grid tbody tr:not(.status-row) td:nth-child(1),
    .booking-grid tbody tr:not(.status-row) td:nth-child(2) {
      position: sticky;
      z-index: 3;
      background: inherit;
    }

    .booking-grid thead th:nth-child(1),
    .booking-grid tbody tr:not(.status-row) td:nth-child(1) {
      left: 0;
    }

    .booking-grid thead th:nth-child(2),
    .booking-grid tbody tr:not(.status-row) td:nth-child(2) {
      left: 150px;
      box-shadow: 1px 0 0 #aeb4b8;
    }

    .booking-grid thead th:nth-child(1),
    .booking-grid thead th:nth-child(2) {
      z-index: 5;
      background: #f7f7f7;
    }

    thead th:last-child,
    tbody td:last-child {
      border-right: 0;
    }

    th button {
      display: inline-flex;
      align-items: center;
      min-width: 0;
      padding: 0;
      border: 0;
      background: transparent;
      color: inherit;
      cursor: pointer;
      font-weight: 700;
    }

    th.amount,
    td.amount {
      text-align: right;
    }

    th.amount button {
      margin-left: auto;
      text-align: right;
    }

    .sort::before {
      display: inline-block;
      width: 0;
      height: 0;
      margin-right: 5px;
      vertical-align: middle;
      content: "";
    }

    .sort-none::before {
      border-top: 7px solid #767676;
      border-right: 5px solid transparent;
      border-left: 5px solid transparent;
      opacity: 0.72;
    }

    .sort-desc::before {
      border-top: 8px solid #2f2f2f;
      border-right: 5px solid transparent;
      border-left: 5px solid transparent;
    }

    .sort-asc::before {
      border-right: 5px solid transparent;
      border-bottom: 8px solid #8dc63f;
      border-left: 5px solid transparent;
    }

    .sort-asc,
    .sort-desc {
      background: #f0f8fc;
    }

    tbody tr {
      height: 34px;
      background: #fff;
      cursor: pointer;
    }

    tbody tr:nth-child(even) {
      background: #f3f3f3;
    }

    tbody tr:hover:not(.selected):not([aria-selected="true"]):not(.status-row) {
      background: #eaf6fd;
    }

    tbody tr:not(.selected):not([aria-selected="true"]):hover td:nth-child(1),
    tbody tr:not(.selected):not([aria-selected="true"]):hover td:nth-child(2) {
      background: #eaf6fd;
    }

    tbody tr.selected,
    tbody tr[aria-selected="true"] {
      background: #2d86b7;
      color: #fff;
    }

    tbody tr.highlight-created:not(.selected) {
      background: #fff7d6;
    }

    tbody tr.highlight-created:not(.selected) td:nth-child(1),
    tbody tr.highlight-created:not(.selected) td:nth-child(2) {
      background: #fff7d6;
    }

    tbody tr:focus-visible {
      outline: 2px solid #0097c9;
      outline-offset: -2px;
    }

    tbody td {
      height: 34px;
      padding: 0 10px;
      overflow: hidden;
      border-right: 1px solid #bfc3c6;
      border-bottom: 1px solid #bfc3c6;
      color: #111;
      font-weight: 400;
      text-overflow: ellipsis;
      vertical-align: middle;
      white-space: nowrap;
    }

    tbody tr.selected td,
    tbody tr[aria-selected="true"] td {
      background: #2d86b7;
      color: #fff;
    }

    .status-row {
      cursor: default;
    }

    .status-row td {
      color: #4f5d66;
      text-align: center;
    }

    .booking-pager {
      position: relative;
      height: 39px;
      min-height: 39px;
      flex: 0 0 39px;
      margin-top: 7px;
      border: 1px solid #b8c0c5;
      border-radius: 3px;
      background: #fff;
      color: #005a7f;
      font-weight: 700;
    }

    .pager-side {
      position: absolute;
      top: 5px;
      display: flex;
      gap: 2px;
    }

    .pager-side-left {
      left: 5px;
    }

    .pager-side-right {
      right: 5px;
    }

    .pager-btn {
      position: relative;
      width: 38px;
      height: 25px;
      border: 1px solid #9eb1bb;
      border-radius: 2px;
      background: linear-gradient(#fff, #eef2f4);
      cursor: pointer;
    }

    .pager-btn::before,
    .pager-btn::after {
      position: absolute;
      top: 7px;
      width: 0;
      height: 0;
      content: "";
    }

    .pager-prev::before,
    .pager-first::before,
    .pager-first::after {
      border-top: 5px solid transparent;
      border-right: 7px solid #007ac3;
      border-bottom: 5px solid transparent;
    }

    .pager-next::before,
    .pager-last::before,
    .pager-last::after {
      border-top: 5px solid transparent;
      border-bottom: 5px solid transparent;
      border-left: 7px solid #007ac3;
    }

    .pager-prev::before {
      left: 15px;
    }

    .pager-next::before {
      left: 16px;
    }

    .pager-first::before {
      left: 12px;
    }

    .pager-first::after {
      left: 19px;
    }

    .pager-last::before {
      left: 12px;
    }

    .pager-last::after {
      left: 19px;
    }

    .pager-center {
      position: absolute;
      top: 9px;
      right: 150px;
      left: 150px;
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 5px;
      color: #005a7f;
      text-align: center;
      white-space: nowrap;
    }

    .pager-center input {
      width: 35px;
      height: 17px;
      padding: 0 2px;
      border: 1px solid #a8b3b9;
      border-radius: 3px;
      color: #111;
      font-size: 11px;
      font-weight: 700;
      line-height: 17px;
      text-align: center;
    }

    .pager-total {
      margin-left: 8px;
      color: #4b5960;
    }

    @media (max-width: 1100px) {
      .ribbon-command {
        width: 46px;
      }

      .search-box {
        width: min(626px, calc(100vw - 18px));
      }
    }
  `],
})
export class BookingListPageComponent implements OnInit, OnDestroy {
  private readonly auth = inject(AuthService);
  private readonly bookingApi = inject(BookingOperationsService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly guestCustomerApi = inject(GuestCustomerService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly sourceChannelApi = inject(SourceChannelService);
  private readonly translations = inject(TranslationService);
  private unregisterShellFilters: (() => void) | null = null;

  @ViewChild('bookingTableWrap') private bookingTableWrap?: ElementRef<HTMLElement>;

  readonly bookingStatuses = ['Draft', 'PendingPayment', 'Hold', 'Confirmed', 'Cancelled', 'CheckedIn', 'CheckedOut', 'NoShow', 'Failed', 'Expired'];
  readonly paymentStatuses = ['Unpaid', 'PartiallyPaid', 'Paid', 'RefundDue', 'Refunded', 'Failed'];
  readonly quickFilters: { key: QuickFilter; label: string }[] = [
    { key: 'today', label: 'Today' },
    { key: 'tomorrow', label: 'Tomorrow' },
    { key: 'thisWeek', label: 'This Week' },
    { key: 'thisMonth', label: 'This Month' },
    { key: 'arrivalsToday', label: 'Arrivals Today' },
    { key: 'departuresToday', label: 'Departures Today' },
    { key: 'inHouseToday', label: 'In-house Today' },
    { key: 'unpaid', label: 'Unpaid' },
    { key: 'hold', label: 'Hold Bookings' },
    { key: 'pendingPayment', label: 'Pending Payment' },
    { key: 'cancelled', label: 'Cancelled' },
    { key: 'noShow', label: 'No-show' },
  ];

  hotelId = '';
  filters: BookingOperationsListQuery = defaultFilters();
  response: BookingOperationsPagedResponse = emptyResponse();
  quickView: BookingOperationsListRow | null = null;
  hotels: RateInventoryLookup[] = [];
  bookingSources: BookingSource[] = [];
  roomTypes: RateInventoryLookup[] = [];
  customerTypes: CustomerType[] = [];
  loading = false;
  loadingLookups = false;
  loadingRoomTypes = false;
  exporting = false;
  paymentDialogLoading = false;
  errorMessage = '';
  successMessage = '';
  highlightedBookingId = '';
  ribbonCollapsed = false;
  addMenuOpen = false;
  quickFilterMenuOpen = false;
  selectedQuickFilters = new Set<QuickFilter>();
  selectedPaymentSummary: PaymentSummary | null = null;
  defaultPaymentAmount: number | null = null;
  collectPaymentReturnContext: CollectPaymentReturnContext = null;
  paymentReceipt: PaymentReceipt | null = null;
  chargesBookingId = '';
  postChargeBookingId = '';
  roomMoveBookingId = '';
  checkInDrawerBooking: BookingOperationsListRow | null = null;
  checkoutDrawerBooking: BookingOperationsListRow | null = null;
  auditDrawerBooking: BookingOperationsListRow | null = null;
  screenLoadingMessage = '';
  private quickFilterSelectionOrder: QuickFilter[] = [];
  private paymentSummaryRequestId = 0;
  private paymentReceiptRequestId = 0;
  private screenLoaderTimer: number | null = null;

  ngOnInit() {
    const params = this.route.snapshot.queryParamMap;
    this.hotelId = params.get('hotelId') || '';
    this.hydrateFiltersFromQueryParams(params);
    this.highlightedBookingId = params.get('highlightBookingId') || '';
    const highlightBookingNumber = params.get('highlightBookingNumber') || params.get('search');
    const highlightCheckInDate = params.get('checkInDate');
    if (highlightBookingNumber) {
      this.filters.search = highlightBookingNumber;
    }
    if (highlightCheckInDate) {
      this.filters.dateType = 'CheckIn';
      this.filters.fromDate = highlightCheckInDate;
      this.filters.toDate = highlightCheckInDate;
    }
    if (this.router.url.includes('/front-office/cancelled-bookings')) {
      this.filters.dateType = 'Cancelled';
      this.filters.bookingStatus = 'Cancelled';
    } else if (this.router.url.includes('/front-office/no-show-bookings')) {
      this.filters.dateType = 'NoShow';
      this.filters.bookingStatus = 'NoShow';
    }
    this.registerShellFilters();
    this.loadLookups();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
    if (this.screenLoaderTimer !== null) {
      window.clearTimeout(this.screenLoaderTimer);
    }
  }

  search() {
    this.filters.pageNumber = 1;
    this.registerShellFilters();
    this.load();
  }

  load() {
    if (!this.hotelId) {
      this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
      return;
    }
    this.errorMessage = '';
    this.loading = true;
    this.bookingApi.list(this.hotelId, this.filters).subscribe({
      next: response => {
        this.response = response;
        this.filters.pageNumber = response.pageNumber;
        this.filters.pageSize = response.pageSize;
        const highlighted = response.items.find(booking => this.isHighlightedBooking(booking));
        if (highlighted) {
          this.quickView = highlighted;
        } else if (this.quickView) {
          this.quickView = response.items.find(booking => booking.bookingId === this.quickView?.bookingId) ?? response.items[0] ?? null;
        } else {
          this.quickView = response.items[0] ?? null;
        }
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingList.loadFailed', 'Unable to load bookings.'));
        this.loading = false;
      },
    });
  }

  reset() {
    this.filters = defaultFilters();
    this.quickView = null;
    this.clearQuickFilterState();
    this.registerShellFilters();
    this.load();
  }

  hotelChanged(hotelId: string) {
    this.hotelId = hotelId || '';
    this.filters.roomTypeId = null;
    this.quickView = null;
    this.loadRoomTypes(this.hotelId);
    this.registerShellFilters();
    if (this.hotelId) {
      this.search();
    } else {
      this.response = emptyResponse();
      this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
    }
  }

  toggleQuickFilterMenu() {
    this.addMenuOpen = false;
    this.quickFilterMenuOpen = !this.quickFilterMenuOpen;
  }

  toggleAddMenu() {
    this.quickFilterMenuOpen = false;
    this.addMenuOpen = !this.addMenuOpen;
  }

  @HostListener('document:click', ['$event'])
  closeRibbonMenusOnOutsideClick(event: MouseEvent) {
    const target = event.target;
    if (!(target instanceof Element)) {
      this.addMenuOpen = false;
      this.quickFilterMenuOpen = false;
      return;
    }

    if (!target.closest('.ribbon-group-booking')) {
      this.addMenuOpen = false;
    }
    if (!target.closest('.ribbon-group-filter')) {
      this.quickFilterMenuOpen = false;
    }
  }

  selectedQuickFilterCount() {
    return this.selectedQuickFilters.size;
  }

  activeFilterChips() {
    const quickFilterLabels = this.quickFilterSelectionOrder
      .filter(key => this.selectedQuickFilters.has(key))
      .map(key => this.quickFilterLabel(key));
    if (quickFilterLabels.length) {
      return quickFilterLabels;
    }

    const chips: string[] = [];
    if (this.filters.search) {
      chips.push(`${this.t('common.search', 'Search')}: ${this.filters.search}`);
    }
    if (this.filters.bookingStatus) {
      chips.push(this.label(this.filters.bookingStatus));
    }
    if (this.filters.paymentStatus) {
      chips.push(this.label(this.filters.paymentStatus));
    }
    if (this.filters.bookingType) {
      chips.push(this.label(this.filters.bookingType));
    }
    if (this.filters.bookingSourceId) {
      const source = this.bookingSources.find(item => item.id === this.filters.bookingSourceId);
      chips.push(source?.bookingSourceName ?? `${this.t('frontOffice.common.bookingSource', 'Booking Source')}: ${this.filters.bookingSourceId}`);
    }
    if (this.filters.roomTypeId) {
      const roomType = this.roomTypes.find(item => item.id === this.filters.roomTypeId);
      chips.push(roomType?.name ?? `${this.t('master.roomType', 'Room Type')}: ${this.filters.roomTypeId}`);
    }
    if (this.filters.customerTypeId) {
      const type = this.customerTypes.find(item => item.id === this.filters.customerTypeId);
      chips.push(type?.customerTypeName ?? `${this.t('frontOffice.common.customerType', 'Customer Type')}: ${this.filters.customerTypeId}`);
    }
    return chips;
  }

  clearActiveFilters() {
    this.filters = defaultFilters();
    this.quickView = null;
    this.highlightedBookingId = '';
    this.clearQuickFilterState();
    this.registerShellFilters();
    this.load();
  }

  toggleQuickFilter(key: QuickFilter, checked: boolean) {
    if (checked) {
      this.selectedQuickFilters.add(key);
      this.quickFilterSelectionOrder = this.quickFilterSelectionOrder.filter(item => item !== key);
      this.quickFilterSelectionOrder.push(key);
      return;
    }

    this.selectedQuickFilters.delete(key);
    this.quickFilterSelectionOrder = this.quickFilterSelectionOrder.filter(item => item !== key);
  }

  applySelectedQuickFilters() {
    if (!this.selectedQuickFilters.size) {
      return;
    }

    this.applyQuickFilterKeys(this.quickFilterSelectionOrder.filter(key => this.selectedQuickFilters.has(key)));
    this.quickFilterMenuOpen = false;
    this.search();
  }

  clearSelectedQuickFilters() {
    if (!this.selectedQuickFilters.size) {
      return;
    }

    this.clearQuickFilterState();
    const defaults = defaultFilters();
    this.filters.dateType = defaults.dateType;
    this.filters.fromDate = defaults.fromDate;
    this.filters.toDate = defaults.toDate;
    this.filters.bookingStatus = null;
    this.filters.paymentStatus = null;
    this.quickFilterMenuOpen = false;
    this.search();
  }

  applyQuickFilter(key: QuickFilter) {
    this.clearQuickFilterState();
    this.toggleQuickFilter(key, true);
    this.applySelectedQuickFilters();
  }

  private applyQuickFilterKeys(keys: QuickFilter[]) {
    const today = new Date();
    const tomorrow = addDays(today, 1);
    const weekStart = addDays(today, -today.getDay());
    const weekEnd = addDays(weekStart, 6);
    const monthStart = new Date(today.getFullYear(), today.getMonth(), 1);
    const monthEnd = new Date(today.getFullYear(), today.getMonth() + 1, 0);
    let dateType: BookingOperationsListQuery['dateType'] | null = null;
    let range: { from: Date; to: Date } | null = null;
    let bookingStatus: BookingOperationsListQuery['bookingStatus'] = null;
    let paymentStatus: BookingOperationsListQuery['paymentStatus'] = null;
    let defaultToMonthEnd = false;

    for (const key of keys) {
      if (key === 'today') {
        dateType ??= 'CheckIn';
        range = { from: today, to: today };
      } else if (key === 'tomorrow') {
        dateType ??= 'CheckIn';
        range = { from: tomorrow, to: tomorrow };
      } else if (key === 'thisWeek') {
        dateType ??= 'CheckIn';
        range = { from: weekStart, to: weekEnd };
      } else if (key === 'thisMonth') {
        dateType ??= 'CheckIn';
        range = { from: monthStart, to: monthEnd };
      } else if (key === 'arrivalsToday') {
        dateType = 'CheckIn';
        range = { from: today, to: today };
      } else if (key === 'departuresToday') {
        dateType = 'Checkout';
        range = { from: today, to: today };
      } else if (key === 'inHouseToday') {
        dateType = 'Stay';
        range = { from: today, to: today };
      } else if (key === 'unpaid') {
        paymentStatus = 'Unpaid';
        defaultToMonthEnd = true;
      } else if (key === 'hold') {
        bookingStatus = 'Hold';
        defaultToMonthEnd = true;
      } else if (key === 'pendingPayment') {
        bookingStatus = 'PendingPayment';
        defaultToMonthEnd = true;
      } else if (key === 'cancelled') {
        dateType = 'Cancelled';
        bookingStatus = 'Cancelled';
      } else if (key === 'noShow') {
        dateType = 'NoShow';
        bookingStatus = 'NoShow';
      }
    }

    dateType ??= 'CheckIn';
    range ??= defaultToMonthEnd ? { from: today, to: monthEnd } : { from: today, to: today };
    this.setDate(dateType, range.from, range.to);
    this.filters.bookingStatus = bookingStatus;
    this.filters.paymentStatus = paymentStatus;
  }

  private clearQuickFilterState() {
    this.selectedQuickFilters.clear();
    this.quickFilterSelectionOrder = [];
  }

  sort(field: string) {
    if (this.filters.sortBy === field) {
      this.filters.sortDirection = this.filters.sortDirection === 'asc' ? 'desc' : 'asc';
    } else {
      this.filters.sortBy = field;
      this.filters.sortDirection = 'asc';
    }
    this.filters.pageNumber = 1;
    this.load();
  }

  sortHeaderClass(field: string) {
    const direction = this.filters.sortBy === field ? this.filters.sortDirection : '';
    return ['sort', direction ? `sort-${direction}` : 'sort-none'].join(' ');
  }

  ariaSort(field: string) {
    if (this.filters.sortBy !== field) {
      return 'none';
    }

    return this.filters.sortDirection === 'asc' ? 'ascending' : 'descending';
  }

  sortLabel(label: string, field: string) {
    if (this.filters.sortBy !== field) {
      return this.translations.translateOrDefault('frontOffice.bookingList.sortAscending', 'Sort {label} ascending', { label });
    }

    return this.filters.sortDirection === 'asc'
      ? this.translations.translateOrDefault('frontOffice.bookingList.sortDescending', 'Sort {label} descending', { label })
      : this.translations.translateOrDefault('frontOffice.bookingList.sortAscending', 'Sort {label} ascending', { label });
  }

  page(delta: number) {
    this.goToPage(this.currentPage() + delta);
  }

  changePage(event: { pageIndex: number; pageSize: number }) {
    this.filters.pageNumber = event.pageIndex + 1;
    this.filters.pageSize = event.pageSize;
    this.load();
  }

  firstPage() {
    this.goToPage(1);
  }

  previousPage() {
    this.goToPage(this.currentPage() - 1);
  }

  nextPage() {
    this.goToPage(this.currentPage() + 1);
  }

  lastPage() {
    this.goToPage(this.totalPages());
  }

  goToPage(value: string | number) {
    const requestedPage = Number(value);
    const page = Number.isFinite(requestedPage)
      ? Math.min(Math.max(Math.trunc(requestedPage), 1), this.totalPages())
      : this.currentPage();

    if (page === this.currentPage()) {
      return;
    }

    this.filters.pageNumber = page;
    this.load();
  }

  totalPages() {
    return Math.max(1, Math.ceil(this.response.totalRecords / (this.response.pageSize || this.filters.pageSize || 20)));
  }

  currentPage() {
    return this.filters.pageNumber || 1;
  }

  openQuickView(booking: BookingOperationsListRow) {
    this.quickView = booking;
  }

  toggleRibbon() {
    this.ribbonCollapsed = !this.ribbonCollapsed;
  }

  openSelected() {
    if (this.quickView) {
      this.openBooking(this.quickView);
    }
  }

  openBookingCommandLabel() {
    return this.t('common.open', 'Open');
  }

  cancelSelected() {
    if (this.quickView && this.canCancel(this.quickView)) {
      this.cancel(this.quickView);
    }
  }

  checkInSelected() {
    if (this.quickView && this.canCheckIn(this.quickView)) {
      this.checkIn(this.quickView);
    }
  }

  checkoutSelected() {
    if (this.quickView && this.canCheckout(this.quickView)) {
      this.checkout(this.quickView);
    }
  }

  roomMoveSelected() {
    if (this.quickView && this.canRoomMove(this.quickView)) {
      this.roomMove(this.quickView);
    }
  }

  paymentOptionSelected() {
    if (this.quickView) {
      this.openPaymentOption(this.quickView);
    }
  }

  folioChargesSelected() {
    if (this.quickView) {
      this.openFolioCharges(this.quickView);
    }
  }

  postChargeSelected() {
    if (this.quickView) {
      this.postCharge(this.quickView);
    }
  }

  markSelectedNoShow() {
    if (this.quickView && this.canMarkNoShow(this.quickView)) {
      this.markNoShow(this.quickView);
    }
  }

  auditSelected() {
    if (this.quickView) {
      this.audit(this.quickView);
    }
  }

  exportBookings() {
    if (this.exporting || this.loading || !this.hotelId || this.response.totalRecords === 0) {
      return;
    }

    this.errorMessage = '';
    this.exporting = true;
    const exportQuery = this.exportQuery(1);

    this.bookingApi.list(this.hotelId, exportQuery).subscribe({
      next: firstPage => {
        const pageSize = firstPage.pageSize || BOOKING_EXPORT_PAGE_SIZE;
        const totalPages = Math.max(1, Math.ceil(firstPage.totalRecords / pageSize));
        if (totalPages <= 1) {
          this.downloadBookingExport(firstPage.items);
          this.exporting = false;
          return;
        }

        const pageRequests = Array.from({ length: totalPages - 1 }, (_, index) =>
          this.bookingApi.list(this.hotelId, this.exportQuery(index + 2, pageSize)).pipe(map(page => page.items))
        );

        forkJoin(pageRequests).subscribe({
          next: pages => {
            this.downloadBookingExport([firstPage.items, ...pages].flat());
            this.exporting = false;
          },
          error: error => this.finishExportWithError(error),
        });
      },
      error: error => this.finishExportWithError(error),
    });
  }

  clearSearch() {
    if (!this.filters.search) {
      return;
    }

    this.filters.search = null;
    this.search();
  }

  paymentTitle(booking: BookingOperationsListRow) {
    const payment = this.label(booking.paymentStatus);
    return moneyWithoutSymbol(booking.balanceAmount) === '0.00'
      ? payment
      : `${payment} | Balance ${this.money(booking.balanceAmount)}`;
  }

  scrollBookingColumns(direction: 'left' | 'right') {
    const target = this.bookingTableWrap?.nativeElement;
    if (!target) {
      return;
    }

    const distance = Math.max(320, Math.floor(target.clientWidth * 0.72));
    target.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
  }

  stayDetails(booking: BookingOperationsListRow) {
    const nights = Number(booking.totalNights || 0);
    const rooms = Number(booking.rooms || 0);
    const adults = Number(booking.adults || 0);
    const children = Number(booking.children || 0);
    const infants = Number(booking.infants || 0);
    const guests = infants > 0 ? `${adults}A/${children}C/${infants}I` : `${adults}A/${children}C`;
    return `${nights} ${nights === 1 ? 'night' : 'nights'} | ${rooms} ${rooms === 1 ? 'room' : 'rooms'} | ${guests}`;
  }

  openQuickViewFromKeyboard(event: Event, booking: BookingOperationsListRow) {
    const target = event.target as HTMLElement | null;
    if (target && target !== event.currentTarget && target.closest('button, a, input, select, textarea')) {
      return;
    }

    event.preventDefault();
    this.openQuickView(booking);
  }

  openBookingFromKeyboard(event: Event, booking: BookingOperationsListRow) {
    const target = event.target as HTMLElement | null;
    if (target && target !== event.currentTarget && target.closest('button, a, input, select, textarea')) {
      return;
    }

    event.preventDefault();
    this.openBooking(booking);
  }

  moveQuickViewFromKeyboard(event: Event, booking: BookingOperationsListRow, direction: -1 | 1) {
    const target = event.target as HTMLElement | null;
    if (target && target !== event.currentTarget && target.closest('button, a, input, select, textarea')) {
      return;
    }

    const currentIndex = this.response.items.findIndex(item => item.bookingId === booking.bookingId);
    const next = this.response.items[currentIndex + direction];
    if (!next) {
      return;
    }

    event.preventDefault();
    this.openQuickView(next);
  }

  isHighlightedBooking(booking: BookingOperationsListRow) {
    return !!this.highlightedBookingId && booking.bookingId === this.highlightedBookingId;
  }

  openBooking(booking: BookingOperationsListRow) {
    if (this.canEditBookings()) {
      this.edit(booking);
      return;
    }

    this.view(booking, { readOnlyReason: 'missingEditPermission' });
  }

  view(booking: BookingOperationsListRow, extra: Record<string, string> = {}) {
    this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'view'], {
      queryParams: this.detailNavigationQueryParams(booking, extra),
    });
  }

  audit(booking: BookingOperationsListRow) {
    this.addMenuOpen = false;
    this.quickFilterMenuOpen = false;
    this.errorMessage = '';
    this.successMessage = '';
    this.auditDrawerBooking = booking;
  }

  closeAuditDrawer() {
    this.auditDrawerBooking = null;
  }

  openFullHistoryFromAudit(bookingId: string) {
    const booking = this.bookingById(bookingId) ?? this.auditDrawerBooking;
    this.closeAuditDrawer();
    if (!booking) return;

    this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'view'], {
      queryParams: this.detailNavigationQueryParams(booking, { tab: 'audit' }),
    });
  }

  edit(booking: BookingOperationsListRow) {
    this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'edit'], {
      queryParams: this.detailNavigationQueryParams(booking),
    });
  }

  private canEditBookings() {
    return this.auth.hasAnyPermission('booking.edit');
  }

  openPaymentOption(booking: BookingOperationsListRow) {
    this.openCollectPaymentForBookingId(booking.bookingId, booking.balanceAmount > 0 ? booking.balanceAmount : null);
  }

  openCollectPaymentForBookingId(bookingId: string, defaultAmount: number | null = null, returnContext: CollectPaymentReturnContext = null) {
    this.addMenuOpen = false;
    this.quickFilterMenuOpen = false;
    this.errorMessage = '';
    this.paymentDialogLoading = true;
    this.selectedPaymentSummary = null;
    this.defaultPaymentAmount = defaultAmount;
    this.collectPaymentReturnContext = returnContext;
    const requestId = ++this.paymentSummaryRequestId;
    this.paymentApi.summary(bookingId).subscribe({
      next: summary => {
        if (requestId !== this.paymentSummaryRequestId) {
          return;
        }
        this.selectedPaymentSummary = summary;
        this.paymentDialogLoading = false;
      },
      error: error => {
        if (requestId !== this.paymentSummaryRequestId) {
          return;
        }
        this.paymentDialogLoading = false;
        this.errorMessage = apiMessage(error, this.t('billingPayments.paymentCollection.openError', 'Unable to open payment collection.'));
      },
    });
  }

  closeCollectPayment() {
    this.paymentSummaryRequestId++;
    this.paymentDialogLoading = false;
    this.selectedPaymentSummary = null;
    this.defaultPaymentAmount = null;
    this.collectPaymentReturnContext = null;
  }

  collectPaymentDrawerLayer(): 'default' | 'top' {
    return this.collectPaymentReturnContext ? 'top' : 'default';
  }

  collectPaymentBackLabel(): string {
    if (this.collectPaymentReturnContext === 'checkout') {
      return this.t('frontOffice.checkout.backToCheckout', 'Back to Checkout');
    }
    if (this.collectPaymentReturnContext === 'checkIn') {
      return this.t('frontOffice.arrivals.backToCheckIn', 'Back to Check-in');
    }

    return this.t('common.cancel', 'Cancel');
  }

  paymentCollected(result: CollectPaymentResponse) {
    const returnContext = this.collectPaymentReturnContext;
    this.closeCollectPayment();
    if (returnContext === 'checkout' && this.checkoutDrawerBooking) {
      this.checkoutDrawerBooking = {
        ...this.checkoutDrawerBooking,
        balanceAmount: result.balanceAmount,
        paymentStatus: result.paymentStatus,
      };
    }
    if (returnContext === 'checkIn' && this.checkInDrawerBooking) {
      this.checkInDrawerBooking = {
        ...this.checkInDrawerBooking,
        balanceAmount: result.balanceAmount,
        paymentStatus: result.paymentStatus,
      };
    }
    this.load();
    const requestId = ++this.paymentReceiptRequestId;
    this.paymentApi.receipt(result.paymentId).subscribe({
      next: receipt => {
        if (requestId === this.paymentReceiptRequestId) {
          this.paymentReceipt = receipt;
        }
      },
      error: error => {
        if (requestId === this.paymentReceiptRequestId) {
          this.errorMessage = apiMessage(error, this.t('billingPayments.paymentCollection.receiptLoadError', 'Payment collected, but receipt could not be loaded.'));
        }
      },
    });
  }

  openFolioCharges(booking: BookingOperationsListRow) {
    this.addMenuOpen = false;
    this.quickFilterMenuOpen = false;
    this.errorMessage = '';
    this.chargesBookingId = booking.bookingId;
  }

  closeChargesDrawer() {
    this.chargesBookingId = '';
  }

  collectPaymentFromCharges(bookingId: string) {
    this.closeChargesDrawer();
    this.openCollectPaymentForBookingId(bookingId);
  }

  postChargeFromCharges(bookingId: string) {
    this.closeChargesDrawer();
    this.postChargeBookingId = bookingId;
  }

  openFullFolioFromCharges(bookingId: string) {
    const booking = this.bookingById(bookingId);
    this.closeChargesDrawer();
    this.router.navigate(['/admin/billing/folios', bookingId], {
      queryParams: booking ? this.detailNavigationQueryParams(booking) : (this.hotelId ? { hotelId: this.hotelId } : undefined),
    });
  }

  postCharge(booking: BookingOperationsListRow) {
    this.addMenuOpen = false;
    this.quickFilterMenuOpen = false;
    this.errorMessage = '';
    this.postChargeBookingId = booking.bookingId;
  }

  closePostChargeDrawer() {
    this.postChargeBookingId = '';
  }

  postChargeCompleted(_result: PostFolioChargeResponse) {
    this.load();
  }

  cancel(booking: BookingOperationsListRow) {
    this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'cancel'], {
      queryParams: this.detailNavigationQueryParams(booking),
    });
  }

  checkIn(booking: BookingOperationsListRow) {
    this.addMenuOpen = false;
    this.quickFilterMenuOpen = false;
    this.errorMessage = '';
    this.successMessage = '';
    this.checkInDrawerBooking = booking;
  }

  closeCheckInDrawer() {
    this.checkInDrawerBooking = null;
  }

  checkInCompleted(response: CheckInResponse) {
    this.checkInDrawerBooking = null;
    this.successMessage = this.t('frontOffice.arrivals.checkedIn', 'Booking {bookingNumber} checked in.')
      .replace('{bookingNumber}', response.bookingNumber);
    this.load();
  }

  collectBalanceFromCheckIn(bookingId: string) {
    const booking = this.bookingById(bookingId) ?? this.checkInDrawerBooking;
    this.openCollectPaymentForBookingId(bookingId, booking && booking.balanceAmount > 0 ? booking.balanceAmount : null, 'checkIn');
  }

  openFullCheckInFromDrawer(bookingId: string) {
    const booking = this.bookingById(bookingId) ?? this.checkInDrawerBooking;
    this.closeCheckInDrawer();
    this.router.navigate(['/admin/front-office/bookings', bookingId, 'check-in'], {
      queryParams: booking ? this.detailNavigationQueryParams(booking) : (this.hotelId ? { hotelId: this.hotelId } : undefined),
    });
  }

  checkout(booking: BookingOperationsListRow) {
    this.addMenuOpen = false;
    this.quickFilterMenuOpen = false;
    this.errorMessage = '';
    this.successMessage = '';
    this.checkoutDrawerBooking = booking;
  }

  closeCheckoutDrawer() {
    this.checkoutDrawerBooking = null;
  }

  checkoutCompleted(response: CheckoutConfirmation) {
    this.checkoutDrawerBooking = null;
    this.successMessage = this.t('frontOffice.checkout.completedForBooking', 'Booking {bookingNumber} checked out successfully.')
      .replace('{bookingNumber}', response.bookingNumber);
    this.load();
  }

  collectBalanceFromCheckout(bookingId: string) {
    const booking = this.bookingById(bookingId) ?? this.checkoutDrawerBooking;
    this.openCollectPaymentForBookingId(bookingId, booking && booking.balanceAmount > 0 ? booking.balanceAmount : null, 'checkout');
  }

  viewFolioFromCheckout(bookingId: string) {
    const booking = this.bookingById(bookingId) ?? this.checkoutDrawerBooking;
    this.closeCheckoutDrawer();
    if (booking) {
      this.openFolioCharges(booking);
    }
  }

  openFullCheckoutFromDrawer(bookingId: string) {
    const booking = this.bookingById(bookingId) ?? this.checkoutDrawerBooking;
    this.closeCheckoutDrawer();
    this.router.navigate(['/admin/front-office/bookings', bookingId, 'checkout'], {
      queryParams: booking ? this.detailNavigationQueryParams(booking) : (this.hotelId ? { hotelId: this.hotelId } : undefined),
    });
  }

  roomMove(booking: BookingOperationsListRow) {
    this.addMenuOpen = false;
    this.quickFilterMenuOpen = false;
    this.errorMessage = '';
    this.roomMoveBookingId = booking.bookingId;
  }

  closeRoomMoveDrawer() {
    this.roomMoveBookingId = '';
  }

  roomMoveCompleted() {
    this.load();
  }

  markNoShow(booking: BookingOperationsListRow) {
    this.router.navigate(['/admin/front-office/no-show-pending'], {
      queryParams: {
        bookingId: booking.bookingId,
        date: booking.checkInDate,
        hotelId: this.hotelId || booking.hotelId,
      },
    });
  }

  canCancel(booking: BookingOperationsListRow | null) {
    return !!booking && ['Draft', 'Hold', 'PendingPayment', 'Confirmed'].includes(booking.bookingStatus);
  }

  canCheckIn(booking: BookingOperationsListRow | null) {
    return booking?.bookingStatus === 'Confirmed';
  }

  canCheckout(booking: BookingOperationsListRow | null) {
    return booking?.bookingStatus === 'CheckedIn';
  }

  canRoomMove(booking: BookingOperationsListRow | null) {
    return booking?.bookingStatus === 'CheckedIn';
  }

  canMarkNoShow(booking: BookingOperationsListRow | null) {
    return !!booking && booking.bookingStatus === 'Confirmed' && booking.checkInDate <= todayInput();
  }

  isFrontOfficeTabActive(tab: 'bookings' | 'planner' | 'arrivals' | 'in-house' | 'departures' | 'room-assignment' | 'walk-in') {
    const url = this.router.url;
    if (tab === 'bookings') {
      return (url.includes('/front-office/bookings') && !url.includes('/front-office/bookings/planner'))
        || url.includes('/front-office/cancelled-bookings')
        || url.includes('/front-office/no-show-bookings');
    }
    if (tab === 'planner') return url.includes('/front-office/bookings/planner');
    if (tab === 'arrivals') return url.includes('/front-office/arrivals');
    if (tab === 'in-house') return url.includes('/front-office/in-house-guests');
    if (tab === 'departures') return url.includes('/front-office/departures');
    if (tab === 'room-assignment') return url.includes('/front-office/room-assignment');
    return url.includes('/front-office/walk-in');
  }

  showScreenLoader(message = this.t('frontOffice.common.screenLoading', 'Please wait ... screen is loading')) {
    this.screenLoadingMessage = message;
    if (this.screenLoaderTimer !== null) {
      window.clearTimeout(this.screenLoaderTimer);
    }
    this.screenLoaderTimer = window.setTimeout(() => {
      this.screenLoadingMessage = '';
      this.screenLoaderTimer = null;
    }, 1800);
  }

  goBookings() {
    this.router.navigate(['/admin/front-office/bookings'], { queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined });
  }

  goPlanner(showLoader = true) {
    if (showLoader) {
      this.showScreenLoader();
    }
    this.router.navigate(['/admin/front-office/bookings/planner'], {
      queryParams: {
        ...(this.hotelId ? { hotelId: this.hotelId } : {}),
        date: this.filters.fromDate,
      },
    });
  }

  openPlannerFromRibbon() {
    this.addMenuOpen = false;
    this.quickFilterMenuOpen = false;
    this.goPlanner();
  }

  goArrivals() {
    this.router.navigate(['/admin/front-office/arrivals'], { queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined });
  }

  goInHouse() {
    this.router.navigate(['/admin/front-office/in-house-guests'], { queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined });
  }

  goDepartures() {
    this.router.navigate(['/admin/front-office/departures'], { queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined });
  }

  goRoomAssignment() {
    this.router.navigate(['/admin/front-office/room-assignment'], { queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined });
  }

  goNewReservation() {
    this.addMenuOpen = false;
    this.router.navigate(['/admin/front-office-new-reservation'], {
      queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
      state: {
        reservationTransition: 'slide-forward',
        reservationReturnTarget: {
          route: '/admin/front-office/bookings',
          queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
        },
      },
    });
  }

  goWalkIn(animate = false) {
    this.addMenuOpen = false;
    this.router.navigate(['/admin/front-office/walk-in'], {
      queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
      state: animate ? { walkInTransition: 'drop-forward' } : undefined,
    });
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  label(value?: string | null) {
    if (!value) {
      return '--';
    }

    const key = enumKey(value);
    const booking = this.translations.translateOrDefault(`status.booking.${key}`, '');
    if (booking) {
      return booking;
    }

    const payment = this.translations.translateOrDefault(`status.payment.${key}`, '');
    if (payment) {
      return payment;
    }

    return this.translations.translateOrDefault(`frontOffice.bookingType.${key}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  pageTitle() {
    if (this.router.url.includes('/front-office/cancelled-bookings')) {
      return this.t('frontOffice.bookingList.cancelledTitle', 'Cancelled Bookings');
    }

    if (this.router.url.includes('/front-office/no-show-bookings')) {
      return this.t('frontOffice.bookingList.noShowTitle', 'No-show Bookings');
    }

    return this.t('frontOffice.bookingList.title', 'Booking List');
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private setDate(dateType: BookingOperationsListQuery['dateType'], from: Date, to: Date) {
    this.filters.dateType = dateType;
    this.filters.fromDate = toDateInput(from);
    this.filters.toDate = toDateInput(to);
  }

  private exportQuery(pageNumber: number, pageSize = BOOKING_EXPORT_PAGE_SIZE): BookingOperationsListQuery {
    return {
      ...this.filters,
      pageNumber,
      pageSize,
    };
  }

  private downloadBookingExport(bookings: BookingOperationsListRow[]) {
    if (!bookings.length) {
      this.errorMessage = this.t('frontOffice.bookingList.exportEmpty', 'No bookings available to export.');
      return;
    }

    const payload: AmenityExportPayload = {
      title: this.pageTitle(),
      fileBaseName: `booking-list-${this.filters.fromDate}-to-${this.filters.toDate}`,
      headers: ['Booking No', 'Guest', 'Mobile', 'Stay', 'Room No', 'Room', 'Bed Type', 'Total', 'Room Charges', 'Extra Charges', 'Tax', 'Balance', 'State', 'Check-in', 'Checkout'],
      rows: bookings.map(booking => [
        booking.bookingNumber,
        booking.primaryGuestName || '',
        booking.mobileNumber || '',
        this.stayDetails(booking),
        booking.roomNumberSummary || '',
        booking.roomTypeSummary || booking.roomSummary || '',
        booking.bedTypeSummary || '',
        this.money(booking.grandTotalAmount),
        this.money(booking.roomChargesAmount ?? 0),
        this.money(booking.extraChargesAmount ?? 0),
        this.money(booking.taxAmount ?? 0),
        this.money(booking.balanceAmount),
        this.label(booking.bookingStatus),
        booking.checkInDate,
        booking.checkoutDate,
      ]),
    };

    exportAmenityTable(payload, 'Excel');
  }

  private finishExportWithError(error: unknown) {
    this.errorMessage = apiMessage(error, this.t('frontOffice.bookingList.exportFailed', 'Unable to export bookings.'));
    this.exporting = false;
  }

  private hydrateFiltersFromQueryParams(params: ParamMap) {
    const dateType = params.get('dateType');
    if (isDateType(dateType)) {
      this.filters.dateType = dateType;
    }

    this.filters.fromDate = params.get('fromDate') || this.filters.fromDate;
    this.filters.toDate = params.get('toDate') || this.filters.toDate;
    this.filters.bookingStatus = params.get('bookingStatus') || this.filters.bookingStatus;
    this.filters.paymentStatus = params.get('paymentStatus') || this.filters.paymentStatus;
    this.filters.bookingSourceId = toNullableNumber(params.get('bookingSourceId'));
    this.filters.bookingType = params.get('bookingType') || this.filters.bookingType;
    this.filters.roomTypeId = params.get('roomTypeId') || this.filters.roomTypeId;
    this.filters.customerTypeId = toNullableNumber(params.get('customerTypeId'));
    this.filters.search = params.get('search') || this.filters.search;
    this.filters.pageNumber = positiveInt(params.get('pageNumber')) ?? this.filters.pageNumber;
    this.filters.pageSize = positiveInt(params.get('pageSize')) ?? this.filters.pageSize;
    this.filters.sortBy = params.get('sortBy') || this.filters.sortBy;
    const sortDirection = params.get('sortDirection');
    if (sortDirection === 'asc' || sortDirection === 'desc') {
      this.filters.sortDirection = sortDirection;
    }

    const quickFilters = (params.get('quickFilters') || '')
      .split(',')
      .map(value => value.trim())
      .filter(isQuickFilter);
    if (quickFilters.length) {
      this.selectedQuickFilters = new Set(quickFilters);
      this.quickFilterSelectionOrder = [...quickFilters];
    }
  }

  private detailNavigationQueryParams(booking: BookingOperationsListRow, extra: Record<string, string> = {}) {
    return compactQueryParams({
      ...this.listQueryParams(),
      returnPath: this.currentListPath(),
      highlightBookingId: booking.bookingId,
      listIds: this.response.items.map(item => item.bookingId).join(','),
      ...extra,
    });
  }

  private bookingById(bookingId: string) {
    if (this.quickView?.bookingId === bookingId) {
      return this.quickView;
    }

    return this.response.items.find(booking => booking.bookingId === bookingId) ?? null;
  }

  private listQueryParams() {
    return {
      hotelId: this.hotelId,
      dateType: this.filters.dateType,
      fromDate: this.filters.fromDate,
      toDate: this.filters.toDate,
      bookingStatus: this.filters.bookingStatus,
      paymentStatus: this.filters.paymentStatus,
      bookingSourceId: this.filters.bookingSourceId,
      bookingType: this.filters.bookingType,
      roomTypeId: this.filters.roomTypeId,
      customerTypeId: this.filters.customerTypeId,
      search: this.filters.search,
      pageNumber: this.filters.pageNumber,
      pageSize: this.filters.pageSize,
      sortBy: this.filters.sortBy,
      sortDirection: this.filters.sortDirection,
      quickFilters: this.quickFilterSelectionOrder.filter(key => this.selectedQuickFilters.has(key)).join(','),
    };
  }

  private currentListPath() {
    if (this.router.url.includes('/front-office/cancelled-bookings')) {
      return '/admin/front-office/cancelled-bookings';
    }
    if (this.router.url.includes('/front-office/no-show-bookings')) {
      return '/admin/front-office/no-show-bookings';
    }
    return '/admin/front-office/bookings';
  }

  private quickFilterLabel(key: QuickFilter) {
    return this.t(`frontOffice.quick.${key}`, this.quickFilters.find(item => item.key === key)?.label ?? key);
  }

  private loadLookups() {
    this.loadingLookups = true;
    forkJoin({
      hotels: this.rateInventoryApi.listHotels().pipe(catchError(() => of([] as RateInventoryLookup[]))),
      bookingSources: this.sourceChannelApi
        .listBookingSources({ page: 1, size: 100, status: 'Active', sort: 'displayOrder:asc' })
        .pipe(map(page => page.items), catchError(() => of([] as BookingSource[]))),
      customerTypes: this.guestCustomerApi
        .listCustomerTypes({ page: 1, size: 100, status: 'Active' })
        .pipe(map(page => page.items), catchError(() => of([] as CustomerType[]))),
    }).subscribe({
      next: lookups => {
        this.hotels = lookups.hotels;
        this.bookingSources = lookups.bookingSources;
        this.customerTypes = lookups.customerTypes;

        const resolvedHotelId = this.defaultBookingListHotelId(this.hotelId);
        if (resolvedHotelId !== this.hotelId) {
          this.hotelId = resolvedHotelId;
          this.quickView = null;
        }

        this.registerShellFilters();
        this.loadRoomTypes(this.hotelId);
        if (this.hotelId) {
          this.load();
        } else {
          this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
        }
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.bookingList.filterLoadFailed', 'Unable to load booking filters.');
      },
      complete: () => {
        this.loadingLookups = false;
      },
    });
  }

  private loadRoomTypes(hotelId: string) {
    this.loadingRoomTypes = true;
    this.rateInventoryApi.listRoomTypeLookups(hotelId || undefined).pipe(catchError(() => of([] as RateInventoryLookup[]))).subscribe({
      next: roomTypes => {
        this.roomTypes = roomTypes;
        this.loadingRoomTypes = false;
        this.registerShellFilters();
      },
      error: () => {
        this.roomTypes = [];
        this.loadingRoomTypes = false;
        this.registerShellFilters();
      },
    });
  }

  private defaultBookingListHotelId(currentHotelId = ''): string {
    const normalizedCurrent = currentHotelId.trim();
    if (this.canUseHotel(normalizedCurrent)) {
      return normalizedCurrent;
    }

    const user = this.auth.currentUser();
    const selectedHotelId = user?.selectedHotelId?.trim() || '';
    if (this.canUseHotel(selectedHotelId)) {
      return selectedHotelId;
    }

    const primaryHotelId = user?.hotels.find(hotel => hotel.isPrimaryHotel && hotel.canAccessHotel)?.hotelId?.trim() || '';
    if (this.canUseHotel(primaryHotelId)) {
      return primaryHotelId;
    }

    const firstAccessibleHotelId = user?.hotels.find(hotel => hotel.canAccessHotel)?.hotelId?.trim() || '';
    if (this.canUseHotel(firstAccessibleHotelId)) {
      return firstAccessibleHotelId;
    }

    return this.hotels[0]?.id || '';
  }

  private canUseHotel(hotelId: string): boolean {
    if (!hotelId || !this.hotels.some(hotel => hotel.id === hotelId)) {
      return false;
    }

    const allowedHotelIds = new Set((this.auth.currentUser()?.hotels || [])
      .filter(hotel => hotel.canAccessHotel)
      .map(hotel => hotel.hotelId));

    return !allowedHotelIds.size || allowedHotelIds.has(hotelId);
  }

  private registerShellFilters(): void {
    const dateTypeOptions = [
      { label: this.t('frontOffice.dateType.checkIn', 'Check-in Date'), value: 'CheckIn' },
      { label: this.t('frontOffice.dateType.checkout', 'Checkout Date'), value: 'Checkout' },
      { label: this.t('frontOffice.dateType.created', 'Created Date'), value: 'Created' },
      { label: this.t('frontOffice.dateType.stay', 'Stay Date'), value: 'Stay' },
      { label: this.t('frontOffice.dateType.cancelled', 'Cancelled Date'), value: 'Cancelled' },
      { label: this.t('frontOffice.dateType.noShow', 'No-show Date'), value: 'NoShow' },
    ];

    this.unregisterShellFilters?.();
    this.unregisterShellFilters = this.shellFilters.register({
      screenId: 'front-office-booking-list',
      title: this.pageTitle(),
      values: {
        hotelId: this.hotelId,
        dateType: this.filters.dateType,
        fromDate: this.filters.fromDate,
        toDate: this.filters.toDate,
        bookingStatus: this.filters.bookingStatus || '',
        paymentStatus: this.filters.paymentStatus || '',
        bookingSourceId: this.filters.bookingSourceId?.toString() || '',
        roomTypeId: this.filters.roomTypeId || '',
        customerTypeId: this.filters.customerTypeId?.toString() || '',
        bookingType: this.filters.bookingType || '',
      },
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          defaultValue: this.hotelId,
          countAsActive: false,
          options: [
            { label: this.t('master.selectHotel', 'Select hotel'), value: '' },
            ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
          ],
        },
        {
          id: 'dateType',
          label: this.t('frontOffice.bookingList.dateType', 'Date Type'),
          type: 'select',
          defaultValue: 'CheckIn',
          countAsActive: false,
          options: dateTypeOptions,
        },
        {
          id: 'fromDate',
          label: this.t('common.fromDate', 'From Date'),
          type: 'date',
          defaultValue: this.filters.fromDate,
          countAsActive: false,
        },
        {
          id: 'toDate',
          label: this.t('common.toDate', 'To Date'),
          type: 'date',
          defaultValue: this.filters.toDate,
          countAsActive: false,
        },
        {
          id: 'bookingStatus',
          label: this.t('frontOffice.common.bookingStatus', 'Booking Status'),
          type: 'select',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            ...this.bookingStatuses.map(status => ({ label: this.label(status), value: status })),
          ],
        },
        {
          id: 'paymentStatus',
          label: this.t('payment.status', 'Payment Status'),
          type: 'select',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            ...this.paymentStatuses.map(status => ({ label: this.label(status), value: status })),
          ],
        },
        {
          id: 'bookingSourceId',
          label: this.t('frontOffice.common.bookingSource', 'Booking Source'),
          type: 'select',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            ...this.bookingSources.map(source => ({ label: source.bookingSourceName, value: source.id.toString() })),
          ],
        },
        {
          id: 'roomTypeId',
          label: this.t('master.roomType', 'Room Type'),
          type: 'select',
          disabled: this.loadingRoomTypes,
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            ...this.roomTypes.map(roomType => ({ label: roomType.name, value: roomType.id })),
          ],
        },
        {
          id: 'customerTypeId',
          label: this.t('frontOffice.common.customerType', 'Customer Type'),
          type: 'select',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            ...this.customerTypes.map(type => ({ label: type.customerTypeName, value: type.id.toString() })),
          ],
        },
        {
          id: 'bookingType',
          label: this.t('frontOffice.common.bookingType', 'Booking Type'),
          type: 'select',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            { label: this.t('frontOffice.bookingType.online', 'Online'), value: 'Online' },
            { label: this.t('frontOffice.bookingType.walkIn', 'Walk-in'), value: 'WalkIn' },
            { label: this.t('frontOffice.bookingType.phone', 'Phone'), value: 'Phone' },
            { label: this.t('frontOffice.bookingType.corporate', 'Corporate'), value: 'Corporate' },
            { label: this.t('frontOffice.bookingType.travelAgent', 'Travel Agent'), value: 'TravelAgent' },
            { label: this.t('frontOffice.bookingType.ota', 'OTA'), value: 'OTA' },
            { label: this.t('frontOffice.bookingType.staffBooking', 'Staff Booking'), value: 'StaffBooking' },
          ],
        },
      ],
      apply: values => this.applyShellFilters(values),
      clear: values => this.clearShellFilters(values),
    });
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const nextHotelId = values['hotelId'] || '';
    const hotelChanged = nextHotelId !== this.hotelId;

    this.hotelId = nextHotelId;
    this.filters.dateType = (values['dateType'] || 'CheckIn') as BookingOperationsListQuery['dateType'];
    this.filters.fromDate = values['fromDate'] || this.filters.fromDate;
    this.filters.toDate = values['toDate'] || this.filters.toDate;
    this.filters.bookingStatus = values['bookingStatus'] || null;
    this.filters.paymentStatus = values['paymentStatus'] || null;
    this.filters.bookingSourceId = toNullableNumber(values['bookingSourceId']);
    this.filters.roomTypeId = values['roomTypeId'] || null;
    this.filters.customerTypeId = toNullableNumber(values['customerTypeId']);
    this.filters.bookingType = values['bookingType'] || null;
    this.filters.pageNumber = 1;
    this.quickView = null;

    if (hotelChanged) {
      this.filters.roomTypeId = null;
      this.loadRoomTypes(this.hotelId);
    } else {
      this.registerShellFilters();
    }

    this.load();
  }

  private clearShellFilters(values: ShellTopFilterValues): void {
    const keepSearch = this.filters.search;
    this.hotelId = values['hotelId'] || this.hotelId;
    this.filters = {
      ...defaultFilters(),
      search: keepSearch,
      fromDate: values['fromDate'] || defaultFilters().fromDate,
      toDate: values['toDate'] || defaultFilters().toDate,
    };
    this.quickView = null;
    this.registerShellFilters();
    this.load();
  }
}

function emptyResponse(): BookingOperationsPagedResponse {
  return {
    items: [],
    summary: {
      totalBookings: 0,
      confirmed: 0,
      checkedIn: 0,
      cancelled: 0,
      noShow: 0,
      unpaid: 0,
      partiallyPaid: 0,
      totalRevenue: 0,
      totalPaid: 0,
      totalBalance: 0,
    },
    pageNumber: 1,
    pageSize: 20,
    totalRecords: 0,
  };
}

function todayInput() {
  return toDateInput(new Date());
}

function defaultFilters(): BookingOperationsListQuery {
  const today = new Date();
  return {
    dateType: 'CheckIn',
    fromDate: toDateInput(new Date(today.getFullYear(), today.getMonth(), 1)),
    toDate: toDateInput(new Date(today.getFullYear(), today.getMonth() + 1, 0)),
    bookingStatus: null,
    paymentStatus: null,
    bookingSourceId: null,
    bookingType: null,
    roomTypeId: null,
    customerTypeId: null,
    search: null,
    pageNumber: 1,
    pageSize: 20,
    sortBy: 'CreatedOnUtc',
    sortDirection: 'desc',
  };
}

function toDateInput(date: Date) {
  const month = `${date.getMonth() + 1}`.padStart(2, '0');
  const day = `${date.getDate()}`.padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

function enumKey(value: string) {
  const normalized = value.charAt(0).toLowerCase() + value.slice(1);
  return normalized.replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase());
}

function isQuickFilter(value: string): value is QuickFilter {
  return QUICK_FILTER_KEYS.includes(value as QuickFilter);
}

function isDateType(value: string | null): value is BookingOperationsListQuery['dateType'] {
  return ['CheckIn', 'Checkout', 'Created', 'Stay', 'Cancelled', 'NoShow'].includes(value ?? '');
}

function positiveInt(value: string | null) {
  const numberValue = Number(value);
  return Number.isFinite(numberValue) && numberValue > 0 ? Math.trunc(numberValue) : null;
}

function compactQueryParams(values: Record<string, unknown>) {
  return Object.fromEntries(
    Object.entries(values).filter(([, value]) => value !== null && value !== undefined && value !== '')
  );
}

function toNullableNumber(value: string | null | undefined) {
  if (!value) {
    return null;
  }

  const numberValue = Number(value);
  return Number.isFinite(numberValue) ? numberValue : null;
}

function moneyWithoutSymbol(value: number) {
  return new Intl.NumberFormat('en-IN', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(value ?? 0);
}

function addDays(date: Date, days: number) {
  const next = new Date(date);
  next.setDate(next.getDate() + days);
  return next;
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}
