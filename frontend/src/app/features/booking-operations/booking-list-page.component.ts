import { CommonModule } from '@angular/common';
import { Component, DestroyRef, ElementRef, HostListener, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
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
import { HotelScopePreferenceService } from '../../core/services/hotel-scope-preference.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { buildFrontOfficeShellTabs } from '../../shared/components/front-office-shell-tabs';
import { bindShellTabStrip } from '../../shared/components/shell-tab-strip-binding';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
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
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';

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
  imports: [CommonModule, FormsModule, BookingAuditDrawerComponent, BookingCheckInDrawerComponent, BookingCheckoutDrawerComponent, ChargesDrawerComponent, CollectPaymentDialogComponent, PaymentReceiptDialogComponent, PostChargeDrawerComponent, RoomMoveDrawerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="ops-page pms-page booking-reference-page">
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
                    <td colspan="15">
                      <app-pms-screen-loader
                        mode="inline"
                        [message]="t('frontOffice.bookingList.loadingTitle', 'Loading booking list')"
                        [subtext]="t('frontOffice.bookingList.loadingSubtext', 'Fetching reservations and charges.')">
                      </app-pms-screen-loader>
                    </td>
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
        <app-pms-screen-loader
          [message]="screenLoadingMessage"
          [subtext]="t('frontOffice.common.screenLoadingSubtext', 'Preparing your screen and data.')">
        </app-pms-screen-loader>
      }
    </section>
  `,
  styleUrls: [
    './booking-list-page.styles-1.css',
    './booking-list-page.styles-2.css',
    './booking-list-page.styles-3.css'
  ],
})
export class BookingListPageComponent implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthService);
  private readonly bookingApi = inject(BookingOperationsService);
  private readonly hotelScope = inject(HotelScopePreferenceService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly guestCustomerApi = inject(GuestCustomerService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly shellTabStrip = inject(ShellTabStripService);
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

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () =>
        buildFrontOfficeShellTabs({
          activeTab: 'bookings',
          labels: {
            bookings: this.t('frontOffice.common.bookings', 'Bookings'),
            planner: this.t('frontOffice.common.planner', 'Planner'),
            arrivals: this.t('frontOffice.bookingList.tab.arrivals', 'Arrivals'),
            'in-house': this.t('frontOffice.bookingList.tab.inHouse', 'In-house'),
            departures: this.t('frontOffice.bookingList.tab.departures', 'Departures'),
            'room-assignment': this.t('frontOffice.common.roomAssignment', 'Room Assignment'),
            'walk-in': this.t('frontOffice.bookingList.tab.walkIn', 'Walk-in'),
          },
          select: {
            bookings: () => this.goBookings(),
            planner: () => this.goPlanner(),
            arrivals: () => this.goArrivals(),
            'in-house': () => this.goInHouse(),
            departures: () => this.goDepartures(),
            'room-assignment': () => this.goRoomAssignment(),
            'walk-in': () => this.goWalkIn(),
          },
        }),
      tabId: tab => tab.id,
      tabLabel: tab => tab.label,
      isActive: tab => tab.active,
      select: tab => tab.select(),
      isDisabled: tab => tab.disabled,
    });
  }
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
        returnTo: 'bookings',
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
      state: {
        ...(animate ? { walkInTransition: 'drop-forward' } : {}),
        walkInReturnTarget: {
          route: '/admin/front-office/bookings',
          queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
        },
      },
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
    const scopedHotelId = this.hotelScope.preferredHotelId(normalizedCurrent).trim();
    const hasExplicitHotelScope = this.hotelScope.selectedHotelIds().length > 0;
    if (scopedHotelId && this.canUseHotel(scopedHotelId) && (hasExplicitHotelScope || scopedHotelId === normalizedCurrent)) {
      return scopedHotelId;
    }

    if (this.canUseHotel(normalizedCurrent) && this.hotelScope.isHotelAllowed(normalizedCurrent)) {
      return normalizedCurrent;
    }

    const user = this.auth.currentUser();
    const selectedHotelId = user?.selectedHotelId?.trim() || '';
    if (this.canUseHotel(selectedHotelId) && this.hotelScope.isHotelAllowed(selectedHotelId)) {
      return selectedHotelId;
    }

    const primaryHotelId = user?.hotels.find(hotel => hotel.isPrimaryHotel && hotel.canAccessHotel)?.hotelId?.trim() || '';
    if (this.canUseHotel(primaryHotelId) && this.hotelScope.isHotelAllowed(primaryHotelId)) {
      return primaryHotelId;
    }

    const firstAccessibleHotelId = user?.hotels.find(hotel => hotel.canAccessHotel)?.hotelId?.trim() || '';
    if (this.canUseHotel(firstAccessibleHotelId) && this.hotelScope.isHotelAllowed(firstAccessibleHotelId)) {
      return firstAccessibleHotelId;
    }

    return this.hotels.find(hotel => this.hotelScope.isHotelAllowed(hotel.id))?.id || this.hotels[0]?.id || '';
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
