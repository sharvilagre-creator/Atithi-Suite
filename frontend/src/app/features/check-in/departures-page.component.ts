import { CommonModule } from '@angular/common';
import { Component, DestroyRef, ElementRef, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { DepartureListItem } from '../../core/models/checkout-invoice.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { TranslationService } from '../../core/services/translation.service';
import { buildFrontOfficeShellTabs } from '../../shared/components/front-office-shell-tabs';
import { bindShellTabStrip } from '../../shared/components/shell-tab-strip-binding';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';

type DepartureSortField =
  | 'bookingNumber'
  | 'guestName'
  | 'roomNumber'
  | 'checkInDate'
  | 'folioTotal'
  | 'paidAmount'
  | 'balanceAmount'
  | 'paymentStatus'
  | 'folioStatus'
  | 'bookingStatus';

@Component({
  selector: 'app-departures-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    CollectPaymentDialogComponent,
    PaymentReceiptDialogComponent,
    PmsScreenLoaderComponent,
  ],
  template: `
    <section class="ops-page departure-panel pms-page">
      <section
        id="departures-ribbon"
        class="booking-ribbon departures-ribbon pms-command-ribbon"
        [class.booking-ribbon--collapsed]="ribbonCollapsed"
        [attr.aria-label]="t('frontOffice.departures.ribbonCommands', 'Departure operations')"
      >
        <section class="ribbon-inner">
          <section class="ribbon-group ribbon-group-quick-date">
            <button type="button" class="ribbon-command" [class.is-active]="isDateFilterActive(0)" [attr.aria-label]="t('frontOffice.quick.today', 'Today')" (click)="setDate(0)">
              <span class="ribbon-icon ribbon-icon-today" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/today.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.quick.today', 'Today') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command-wide" [class.is-active]="isDateFilterActive(1)" [attr.aria-label]="t('frontOffice.quick.tomorrow', 'Tomorrow')" (click)="setDate(1)">
              <span class="ribbon-icon ribbon-icon-calendar" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/calendar-days.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.quick.tomorrow', 'Tomorrow') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command-wide" [class.is-active]="isWeekFilterActive()" [attr.aria-label]="t('frontOffice.quick.thisWeek', 'This Week')" (click)="setWeek()">
              <span class="ribbon-icon ribbon-icon-calendar" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/calendar-days-2.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.quick.thisWeek', 'This Week') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.departures.quickFilters', 'Quick filters') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-quick-state">
            <button type="button" class="ribbon-command ribbon-command-wide" [class.is-active]="isBalanceFilterActive('Due')" [attr.aria-label]="t('frontOffice.common.pendingBalance', 'Pending Balance')" (click)="setBalance('Due')">
              <span class="ribbon-icon ribbon-icon-payment" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/payment-options.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.pendingBalance', 'Pending Balance') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command-wide" [class.is-active]="isBalanceFilterActive('Ready')" [attr.aria-label]="t('frontOffice.departures.readyForCheckout', 'Ready for Checkout')" (click)="setBalance('Ready')">
              <span class="ribbon-icon ribbon-icon-checkout" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/check-out.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.departures.readyForCheckout', 'Ready for Checkout') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command-wide" [class.is-active]="bookingStatus === 'CheckedOut'" [attr.aria-label]="t('frontOffice.departures.alreadyCheckedOut', 'Already Checked Out')" (click)="showCheckedOut()">
              <span class="ribbon-icon ribbon-icon-view" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/view.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.departures.alreadyCheckedOut', 'Already Checked Out') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('common.status', 'Status') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-actions">
            <button type="button" class="ribbon-command ribbon-command--secondary" [attr.aria-label]="t('common.view', 'View')" (click)="viewSelectedBooking()" [disabled]="!selectedRow">
              <span class="ribbon-icon ribbon-icon-view" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/view.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('common.view', 'View') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command--secondary" [attr.aria-label]="t('frontOffice.departures.folio', 'Folio')" (click)="openSelectedFolio()" [disabled]="!selectedRow">
              <span class="ribbon-icon ribbon-icon-folio" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/charges.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.departures.folio', 'Folio') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command--accent" [attr.aria-label]="t('frontOffice.departures.collect', 'Collect')" (click)="collectSelectedPayment()" [disabled]="!selectedRow || selectedRow.paymentStatus === 'Paid'">
              <span class="ribbon-icon ribbon-icon-payment" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/payment-options.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.departures.collect', 'Collect') }}</span>
            </button>
            <button type="button" class="ribbon-command" [attr.aria-label]="t('frontOffice.inHouse.postCharge', 'Post Charge')" (click)="openSelectedPostCharge()" [disabled]="!selectedRow">
              <span class="ribbon-icon ribbon-icon-post-charge" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/post-charges.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.inHouse.postCharge', 'Post Charge') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command--success" [attr.aria-label]="t('frontOffice.common.checkout', 'Checkout')" (click)="checkoutSelected()" [disabled]="!selectedRow">
              <span class="ribbon-icon ribbon-icon-checkout" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/check-out.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.checkout', 'Checkout') }}</span>
            </button>
            <button type="button" class="ribbon-command ribbon-command--secondary" [attr.aria-label]="t('frontOffice.common.refresh', 'Refresh')" (click)="load()" [disabled]="loading || !hotelId">
              <span class="ribbon-icon ribbon-icon-refresh" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/refresh_data.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.refresh', 'Refresh') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.operations', 'Operations') }}</span>
          </section>
        </section>

        <button
          type="button"
          class="ribbon-toggle"
          [class.ribbon-toggle--collapsed]="ribbonCollapsed"
          [attr.aria-expanded]="!ribbonCollapsed"
          aria-controls="departures-ribbon"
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

        <section class="search-row">
          <label class="search-box">
            <span class="search-icon" aria-hidden="true"></span>
            <input
              type="search"
              [(ngModel)]="search"
              name="departuresSearch"
              [placeholder]="t('common.search', 'Search')"
              [attr.aria-label]="t('frontOffice.departures.searchPlaceholder', 'Booking, guest, mobile, room')"
              (keyup.enter)="filterChanged()"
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
            <button type="button" class="scroll-button" (click)="scrollDepartureColumns('left')">
              <span class="scroll-icon" aria-hidden="true">&laquo;</span>
              <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
            </button>
            <div
              class="worksheet-title departure-list-title"
              tabindex="0"
              [attr.data-tooltip]="t('frontOffice.departures.listTooltip', 'Review due checkouts, settle balances, and complete departures.')"
            >
              {{ t('frontOffice.departures.title', 'Departures') }}
            </div>
            <button type="button" class="scroll-button" (click)="scrollDepartureColumns('right')">
              <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
              <span class="scroll-icon" aria-hidden="true">&raquo;</span>
            </button>
          </section>

          <section class="table-wrap pms-grid-wrap" #departuresTableWrap>
            <table class="pms-table departure-grid">
              <colgroup>
                <col style="width: 150px" />
                <col style="width: 170px" />
                <col style="width: 160px" />
                <col style="width: 190px" />
                <col style="width: 120px" />
                <col style="width: 120px" />
                <col style="width: 120px" />
                <col style="width: 130px" />
                <col style="width: 120px" />
                <col style="width: 130px" />
              </colgroup>
              <thead>
                <tr>
                  <th [class]="sortHeaderClass('bookingNumber')" [attr.aria-sort]="ariaSort('bookingNumber')">
                    <button type="button" (click)="sort('bookingNumber')" [attr.aria-label]="sortLabel(t('frontOffice.common.bookingNumber', 'Booking Number'), 'bookingNumber')">{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('guestName')" [attr.aria-sort]="ariaSort('guestName')">
                    <button type="button" (click)="sort('guestName')" [attr.aria-label]="sortLabel(t('frontOffice.common.guest', 'Guest'), 'guestName')">{{ t('frontOffice.common.guest', 'Guest') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('roomNumber')" [attr.aria-sort]="ariaSort('roomNumber')">
                    <button type="button" (click)="sort('roomNumber')" [attr.aria-label]="sortLabel(t('frontOffice.common.room', 'Room'), 'roomNumber')">{{ t('frontOffice.common.room', 'Room') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('checkInDate')" [attr.aria-sort]="ariaSort('checkInDate')">
                    <button type="button" (click)="sort('checkInDate')" [attr.aria-label]="sortLabel(t('frontOffice.common.stay', 'Stay'), 'checkInDate')">{{ t('frontOffice.common.stay', 'Stay') }}</button>
                  </th>
                  <th [class]="'amount ' + sortHeaderClass('folioTotal')" [attr.aria-sort]="ariaSort('folioTotal')">
                    <button type="button" (click)="sort('folioTotal')" [attr.aria-label]="sortLabel(t('frontOffice.departures.folioTotal', 'Folio Total'), 'folioTotal')">{{ t('frontOffice.departures.folioTotal', 'Folio Total') }}</button>
                  </th>
                  <th [class]="'amount ' + sortHeaderClass('paidAmount')" [attr.aria-sort]="ariaSort('paidAmount')">
                    <button type="button" (click)="sort('paidAmount')" [attr.aria-label]="sortLabel(t('status.payment.paid', 'Paid'), 'paidAmount')">{{ t('status.payment.paid', 'Paid') }}</button>
                  </th>
                  <th [class]="'amount ' + sortHeaderClass('balanceAmount')" [attr.aria-sort]="ariaSort('balanceAmount')">
                    <button type="button" (click)="sort('balanceAmount')" [attr.aria-label]="sortLabel(t('frontOffice.common.balance', 'Balance'), 'balanceAmount')">{{ t('frontOffice.common.balance', 'Balance') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('paymentStatus')" [attr.aria-sort]="ariaSort('paymentStatus')">
                    <button type="button" (click)="sort('paymentStatus')" [attr.aria-label]="sortLabel(t('frontOffice.common.payment', 'Payment'), 'paymentStatus')">{{ t('frontOffice.common.payment', 'Payment') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('folioStatus')" [attr.aria-sort]="ariaSort('folioStatus')">
                    <button type="button" (click)="sort('folioStatus')" [attr.aria-label]="sortLabel(t('frontOffice.departures.folio', 'Folio'), 'folioStatus')">{{ t('frontOffice.departures.folio', 'Folio') }}</button>
                  </th>
                  <th [class]="sortHeaderClass('bookingStatus')" [attr.aria-sort]="ariaSort('bookingStatus')">
                    <button type="button" (click)="sort('bookingStatus')" [attr.aria-label]="sortLabel(t('frontOffice.common.booking', 'Booking'), 'bookingStatus')">{{ t('frontOffice.common.booking', 'Booking') }}</button>
                  </th>
                </tr>
              </thead>
              <tbody>
                @if (loading) {
                  <tr class="status-row">
                    <td colspan="10">
                      <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
                    </td>
                  </tr>
                } @else if (!rows.length) {
                  <tr class="status-row">
                    <td colspan="10">
                      {{ errorMessage || t('frontOffice.departures.emptyMessage', 'Expected checkouts for the selected hotel and date will appear here.') }}
                    </td>
                  </tr>
                } @else {
                  @for (row of visibleRows(); track row.bookingId) {
                    <tr
                      tabindex="0"
                      [class.selected]="selectedRow?.bookingId === row.bookingId"
                      [attr.aria-selected]="selectedRow?.bookingId === row.bookingId ? 'true' : 'false'"
                      (click)="selectRow(row)"
                      (keydown.enter)="selectRow(row)"
                      (keydown.space)="selectRow(row); $event.preventDefault()"
                    >
                      <td [title]="row.bookingNumber"><strong>{{ row.bookingNumber }}</strong></td>
                      <td [title]="row.guestName || '--'">
                        <strong>{{ row.guestName || '--' }}</strong>
                        <span>{{ row.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</span>
                      </td>
                      <td [title]="(row.roomNumber || '--') + ' ' + roomDisplay(row)">
                        <strong>{{ row.roomNumber || '--' }}</strong>
                        <span>{{ roomDisplay(row) }}</span>
                      </td>
                      <td [title]="(row.checkInDate | date: 'mediumDate') + ' - ' + (row.checkoutDate | date: 'mediumDate')">
                        <strong>{{ row.checkInDate | date: 'mediumDate' }}</strong>
                        <span>{{ row.checkoutDate | date: 'mediumDate' }} | {{ row.nights }} {{ row.nights === 1 ? t('frontOffice.common.night', 'night') : t('frontOffice.common.nightsLower', 'nights') }}</span>
                      </td>
                      <td class="amount" [title]="money(row.folioTotal, row.currencyCode)">{{ money(row.folioTotal, row.currencyCode) }}</td>
                      <td class="amount" [title]="money(row.paidAmount, row.currencyCode)">{{ money(row.paidAmount, row.currencyCode) }}</td>
                      <td class="amount" [class.amount-due]="row.balanceAmount > 0" [title]="money(row.balanceAmount, row.currencyCode)">{{ money(row.balanceAmount, row.currencyCode) }}</td>
                      <td [title]="label(row.paymentStatus, 'payment')">{{ label(row.paymentStatus, 'payment') }}</td>
                      <td [title]="label(row.folioStatus, 'invoice')">{{ label(row.folioStatus, 'invoice') }}</td>
                      <td [title]="label(row.bookingStatus, 'booking')">{{ label(row.bookingStatus, 'booking') }}</td>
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
              <span class="pager-total">{{ t('frontOffice.bookingList.totalRecords', 'Total: {total}', { total: totalCount }) }}</span>
            </section>
            <section class="pager-side pager-side-right">
              <button type="button" class="pager-btn pager-next" [attr.aria-label]="t('frontOffice.bookingList.nextPage', 'Next page')" [disabled]="currentPage() >= totalPages()" (click)="nextPage()"></button>
              <button type="button" class="pager-btn pager-last" [attr.aria-label]="t('frontOffice.bookingList.lastPage', 'Last page')" [disabled]="currentPage() >= totalPages()" (click)="lastPage()"></button>
            </section>
          </nav>
        </section>
      </section>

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
      position: relative;
      display: flex;
      width: 100%;
      height: 100%;
      min-width: 0;
      min-height: 0;
      flex-direction: column;
      border: 0;
      background: #e9eaec;
      color: #0f1f33;
      font-family: Raleway, Arial, sans-serif;
      overflow: hidden;
    }
    .content {
      display: flex;
      min-height: 0;
      flex: 1 1 auto;
      flex-direction: column;
      background: #f4f4f4;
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
      min-height: 32px;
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
    .front-office-tab-strip button.active { background: #0078b7; color: #fff; }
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
    .booking-ribbon--collapsed { height: 54px; min-height: 54px; flex-basis: 54px; box-shadow: none; }
    .ribbon-inner { display: flex; height: 100%; min-width: 0; padding-right: 22px; }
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
    .ribbon-toggle--collapsed span { top: 23px; border-top: 5px solid #007ac3; border-bottom: 0; }
    .booking-ribbon--collapsed .ribbon-toggle {
      top: 0;
      bottom: auto;
      height: 53px;
      border-left: 1px solid #d7e1e7;
      background: linear-gradient(180deg, #fafcfd 0%, #f1f5f8 100%);
    }
    .ribbon-toggle:hover,
    .ribbon-toggle:focus-visible { background: #edf5f9; outline: 2px solid #0097c9; outline-offset: -2px; }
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
    .ribbon-group-quick-date { min-width: 202px; }
    .ribbon-group-quick-state { min-width: 214px; }
    .ribbon-group-actions { min-width: 320px; }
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
    .booking-ribbon--collapsed .ribbon-group::before,
    .booking-ribbon--collapsed .ribbon-group-title { display: none; }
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
      transition: background 120ms ease, border-color 120ms ease, box-shadow 120ms ease, transform 120ms ease;
    }
    .ribbon-command-wide { width: 66px; }
    .booking-ribbon--collapsed .ribbon-command { width: 46px; height: 44px; justify-content: center; padding: 0; overflow: visible; }
    .ribbon-command:hover:not(:disabled),
    .ribbon-command:focus-visible {
      border-color: #c7dde9;
      background: linear-gradient(180deg, rgba(239, 247, 252, 0.98) 0%, rgba(225, 239, 248, 0.94) 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.92), 0 1px 3px rgba(15, 31, 51, 0.08);
      outline: none;
      transform: translateY(-1px);
    }
    .ribbon-command.is-active {
      border-color: #9fc6dc;
      background: linear-gradient(180deg, #f7fcff 0%, #e5f2f9 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.95);
    }
    .ribbon-command:disabled { opacity: 0.58; transform: none; cursor: not-allowed; }
    .ribbon-icon {
      position: relative;
      display: grid;
      width: 38px;
      height: 38px;
      place-items: center;
      margin-bottom: 2px;
      border: 1px solid #b8d6e5;
      border-radius: 3px;
      background: linear-gradient(180deg, #ffffff 0%, #f5fbfd 45%, #e6f5fb 100%);
      box-shadow: inset 0 1px 0 #fff, 0 1px 1px rgba(0, 0, 0, 0.08);
    }
    .booking-ribbon--collapsed .ribbon-icon { width: 36px; height: 36px; margin: 0; }
    .ribbon-icon img { position: relative; z-index: 1; display: block; width: 24px; height: 24px; }
    .ribbon-command--accent .ribbon-icon,
    .ribbon-command--success .ribbon-icon { border-color: #b7d8c2; background: linear-gradient(180deg, #ffffff 0%, #f3fbf5 54%, #e2f2e7 100%); }
    .ribbon-command--accent .ribbon-label,
    .ribbon-command--success .ribbon-label { color: #1c6e43; }
    .ribbon-command--secondary .ribbon-icon { border-color: #d3dde4; background: linear-gradient(180deg, #ffffff 0%, #f7fafc 54%, #edf3f7 100%); }
    .ribbon-command--secondary .ribbon-label { color: #36536a; }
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
    .booking-ribbon--collapsed .ribbon-label { display: none; }
    .alert {
      height: 26px;
      flex: 0 0 26px;
      padding: 6px 8px;
      border-bottom: 1px solid #e8b3b3;
      background: #fff5f5;
      color: #9f1d1d;
      font-weight: 700;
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
      min-height: 24px;
      padding: 0 27px 0 32px;
      border: 0;
      border-radius: 0;
      outline: none;
      color: #111;
      font-size: 11px;
      line-height: 24px;
    }
    .search-box input::placeholder { color: #9aa4aa; }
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
      min-width: 18px;
      height: 18px;
      min-height: 18px;
      padding: 0;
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
    .search-clear::before { transform: rotate(45deg); }
    .search-clear::after { transform: rotate(-45deg); }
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
      min-height: 22px;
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
      min-width: 124px;
      height: 32px;
      min-height: 32px;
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
    .departure-list-title {
      position: relative;
      display: flex;
      flex: 1 1 auto;
      min-width: 0;
      min-height: 28px;
      align-items: center;
      justify-content: center;
      padding: 0 8px;
      border-radius: 0;
      color: #005a8f;
      font-size: 16px;
      font-weight: 500;
      text-align: center;
      cursor: help;
      outline: none;
    }
    .departure-list-title::before {
      position: absolute;
      top: calc(100% + 4px);
      left: 50%;
      z-index: 7;
      width: 12px;
      height: 12px;
      border-left: 1px solid #0b6fa5;
      border-top: 1px solid #0b6fa5;
      background: linear-gradient(180deg, #1688c2 0%, #0d75ac 100%);
      content: "";
      opacity: 0;
      pointer-events: none;
      transform: translate(-50%, -6px) rotate(45deg);
      transition: opacity 0.14s ease, transform 0.14s ease;
    }
    .departure-list-title::after {
      content: attr(data-tooltip);
      position: absolute;
      top: calc(100% + 10px);
      left: 50%;
      z-index: 8;
      width: max-content;
      min-width: 290px;
      max-width: 420px;
      padding: 8px 12px;
      border: 1px solid #0b6fa5;
      border-radius: 7px;
      background: linear-gradient(180deg, #1688c2 0%, #0d75ac 100%);
      box-shadow: 0 12px 24px rgba(15, 23, 42, 0.2), 0 2px 5px rgba(15, 23, 42, 0.14);
      color: #fff;
      font-size: 11px;
      font-weight: 700;
      line-height: 1.35;
      opacity: 0;
      pointer-events: none;
      text-align: center;
      white-space: normal;
      transform: translate(-50%, -6px);
      transition: opacity 0.14s ease, transform 0.14s ease;
    }
    .departure-list-title:hover::before,
    .departure-list-title:focus-visible::before {
      opacity: 1;
      transform: translate(-50%, 0) rotate(45deg);
    }
    .departure-list-title:hover::after,
    .departure-list-title:focus-visible::after {
      opacity: 1;
      transform: translate(-50%, 0);
    }
    .departure-list-title:focus-visible {
      box-shadow: 0 0 0 3px rgba(22, 136, 194, 0.18);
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
    .departure-grid {
      width: 100%;
      min-width: 1410px;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      color: #111;
      font-size: 11px;
    }
    .departure-grid thead th {
      position: static;
      height: 34px;
      padding: 0;
      overflow: hidden;
      border-right: 1px solid #bfc3c6;
      border-bottom: 1px solid #bfc3c6;
      background: #f7f7f7;
      color: #111;
      font-size: 11px;
      font-weight: 700;
      text-align: left;
      vertical-align: middle;
      white-space: nowrap;
    }
    .departure-grid thead th:nth-child(1),
    .departure-grid thead th:nth-child(2),
    .departure-grid thead th:nth-child(3),
    .departure-grid tbody tr:not(.status-row) td:nth-child(1),
    .departure-grid tbody tr:not(.status-row) td:nth-child(2),
    .departure-grid tbody tr:not(.status-row) td:nth-child(3) {
      position: sticky;
      z-index: 3;
      background: inherit;
    }
    .departure-grid thead th:nth-child(1),
    .departure-grid tbody tr:not(.status-row) td:nth-child(1) { left: 0; }
    .departure-grid thead th:nth-child(2),
    .departure-grid tbody tr:not(.status-row) td:nth-child(2) {
      left: 150px;
    }
    .departure-grid thead th:nth-child(1),
    .departure-grid thead th:nth-child(2) {
      z-index: 5;
      background: #f7f7f7;
    }
    .departure-grid thead th:nth-child(3),
    .departure-grid tbody tr:not(.status-row) td:nth-child(3) {
      left: 320px;
      box-shadow: 1px 0 0 #aeb4b8;
    }
    .departure-grid thead th:nth-child(3) {
      z-index: 5;
      background: #f7f7f7;
    }
    .departure-grid thead th:last-child,
    .departure-grid tbody td:last-child { border-right: 0; }
    .departure-grid thead th button {
      display: block;
      width: 100%;
      height: 34px;
      padding: 0 22px 0 10px;
      border: 0;
      background: transparent;
      color: inherit;
      cursor: pointer;
      font: inherit;
      font-weight: 700;
      text-align: left;
      white-space: nowrap;
    }
    .departure-grid thead th.amount button,
    .departure-grid tbody td.amount { text-align: right; }
    .sort {
      position: relative;
      background: #f7f7f7;
    }
    .sort::before {
      position: absolute;
      top: 13px;
      right: 8px;
      width: 0;
      height: 0;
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
    .sort-desc { background: #f0f8fc; }
    .departure-grid tbody tr {
      background: #fff;
      cursor: pointer;
    }
    .departure-grid tbody tr:nth-child(even) { background: #f3f3f3; }
    .departure-grid tbody tr:hover:not(.selected):not([aria-selected="true"]):not(.status-row) { background: #eaf6fd; }
    .departure-grid tbody tr:not(.selected):not([aria-selected="true"]):hover td:nth-child(1),
    .departure-grid tbody tr:not(.selected):not([aria-selected="true"]):hover td:nth-child(2),
    .departure-grid tbody tr:not(.selected):not([aria-selected="true"]):hover td:nth-child(3) { background: #eaf6fd; }
    .departure-grid tbody tr.selected,
    .departure-grid tbody tr[aria-selected="true"] {
      background: #2d86b7;
      color: #fff;
    }
    .departure-grid tbody tr:focus-visible {
      outline: 2px solid #0097c9;
      outline-offset: -2px;
    }
    .departure-grid tbody td {
      padding: 7px 10px;
      overflow: hidden;
      border-right: 1px solid #bfc3c6;
      border-bottom: 1px solid #bfc3c6;
      color: #111;
      font-weight: 400;
      text-overflow: ellipsis;
      vertical-align: top;
      white-space: nowrap;
    }
    .departure-grid tbody tr.selected td,
    .departure-grid tbody tr[aria-selected="true"] td {
      background: #2d86b7;
      color: #fff;
    }
    .departure-grid tbody td span {
      display: block;
      margin-top: .2rem;
      color: #5b6475;
      font-size: .82rem;
      white-space: normal;
    }
    .departure-grid tbody tr.selected td span,
    .departure-grid tbody tr[aria-selected="true"] td span { color: rgba(255, 255, 255, 0.9); }
    .status-row { cursor: default; }
    .status-row td {
      padding: 14px 10px;
      color: #4f5d66;
      text-align: center;
      vertical-align: middle;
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
    .pager-side-left { left: 5px; }
    .pager-side-right { right: 5px; }
    .pager-btn {
      position: relative;
      width: 38px;
      min-width: 38px;
      height: 25px;
      min-height: 25px;
      padding: 0;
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
    .pager-prev::before { left: 15px; }
    .pager-next::before { left: 16px; }
    .pager-first::before { left: 12px; }
    .pager-first::after { left: 19px; }
    .pager-last::before { left: 12px; }
    .pager-last::after { left: 19px; }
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
      min-height: 17px;
      padding: 0 2px;
      border: 1px solid #a8b3b9;
      border-radius: 3px;
      color: #111;
      font-size: 11px;
      font-weight: 700;
      line-height: 17px;
      text-align: center;
    }
    .pager-total { margin-left: 8px; color: #4b5960; }
    .amount-due { color: #991b1b !important; font-weight: 800; }
    @media (max-width: 1100px) {
      .ribbon-command {
        width: 46px;
      }
      .search-box {
        width: min(626px, calc(100vw - 18px));
      }
    }
    @media (max-width: 760px) {
      .front-office-tab-strip { margin-top: 0; margin-left: 0; }
      .search-row {
        height: auto;
        flex-wrap: wrap;
        padding: 8px 10px;
      }
      .search-box {
        width: min(626px, calc(100vw - 20px));
      }
      .active-filter-strip {
        max-width: 100%;
      }
      .grid-shell {
        padding: 0;
      }
      .scroll-columns {
        height: auto;
        flex-wrap: wrap;
        padding: 8px 10px;
      }
      .scroll-button {
        width: calc(50% - 4px);
        min-width: 150px;
      }
    }
  `],
})
export class DeparturesPageComponent implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  private readonly checkoutApi = inject(CheckoutInvoiceService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly roomApi = inject(RoomApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);
  private readonly shellTabStrip = inject(ShellTabStripService);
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
  selectedRow: DepartureListItem | null = null;
  selectedSummary: PaymentSummary | null = null;
  receipt: PaymentReceipt | null = null;
  ribbonCollapsed = false;
  sortField: DepartureSortField = 'checkInDate';
  sortDirection: 'asc' | 'desc' = 'asc';
  private unregisterShellFilters: (() => void) | null = null;
  @ViewChild('departuresTableWrap') private departuresTableWrap?: ElementRef<HTMLElement>;

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () =>
        buildFrontOfficeShellTabs({
          activeTab: 'departures',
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

  ngOnInit() {
    this.registerShellFilters();
    this.rateInventoryApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        const queryHotelId = this.route.snapshot.queryParamMap.get('hotelId')?.trim() ?? '';
        this.hotelId = hotels.some(hotel => hotel.id === queryHotelId) ? queryHotelId : (hotels[0]?.id ?? '');
        this.registerShellFilters();
        if (this.hotelId) this.load();
      },
      error: () => this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.'),
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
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
        this.syncSelectedRow();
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

  clearSearch() {
    if (!this.search) {
      return;
    }

    this.search = '';
    this.page = 1;
    this.load();
  }

  activeFilterChips() {
    const chips: string[] = [];
    const today = toDateInput(new Date());

    if (this.search) {
      chips.push(`${this.t('common.search', 'Search')}: ${this.search}`);
    }
    if (this.departureDate && this.departureDate !== today) {
      chips.push(`${this.t('frontOffice.departures.departureDate', 'Departure Date')}: ${this.departureDate}`);
    }
    if (this.bookingStatus && this.bookingStatus !== 'CheckedIn') {
      chips.push(this.label(this.bookingStatus, 'booking'));
    }
    if (this.paymentStatus) {
      chips.push(this.label(this.paymentStatus, 'payment'));
    }
    if (this.balanceStatus === 'Due') {
      chips.push(this.t('frontOffice.common.pendingBalance', 'Pending Balance'));
    }
    if (this.balanceStatus === 'Ready') {
      chips.push(this.t('frontOffice.departures.readyForCheckout', 'Ready for Checkout'));
    }

    return chips;
  }

  clearActiveFilters() {
    this.departureDate = toDateInput(new Date());
    this.bookingStatus = 'CheckedIn';
    this.paymentStatus = '';
    this.folioStatus = '';
    this.balanceStatus = '';
    this.search = '';
    this.page = 1;
    this.load();
  }

  scrollDepartureColumns(direction: 'left' | 'right') {
    const target = this.departuresTableWrap?.nativeElement;
    if (!target) {
      return;
    }

    const distance = Math.max(320, Math.floor(target.clientWidth * 0.72));
    target.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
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

  visibleRows() {
    const rows = [...this.rows];
    rows.sort((left, right) => this.compareRows(left, right));
    return rows;
  }

  sort(field: DepartureSortField) {
    if (this.sortField === field) {
      this.sortDirection = this.sortDirection === 'asc' ? 'desc' : 'asc';
      return;
    }

    this.sortField = field;
    this.sortDirection = 'asc';
  }

  sortHeaderClass(field: DepartureSortField) {
    if (this.sortField !== field) {
      return 'sort sort-none';
    }

    return `sort ${this.sortDirection === 'asc' ? 'sort-asc' : 'sort-desc'}`;
  }

  ariaSort(field: DepartureSortField) {
    if (this.sortField !== field) {
      return 'none';
    }

    return this.sortDirection === 'asc' ? 'ascending' : 'descending';
  }

  sortLabel(label: string, field: DepartureSortField) {
    if (this.sortField !== field) {
      return `${this.t('common.sortBy', 'Sort by')} ${label}`;
    }

    return this.sortDirection === 'asc'
      ? `${this.t('common.sortDescending', 'Sort descending')} ${label}`
      : `${this.t('common.sortAscending', 'Sort ascending')} ${label}`;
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

    this.page = page;
    this.load();
  }

  totalPages() {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  currentPage() {
    return Math.min(this.page, this.totalPages());
  }

  selectRow(row: DepartureListItem) {
    this.selectedRow = row;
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

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  toggleRibbon() {
    this.ribbonCollapsed = !this.ribbonCollapsed;
  }

  isFrontOfficeTabActive(tab: 'bookings' | 'planner' | 'arrivals' | 'in-house' | 'departures' | 'room-assignment' | 'walk-in') {
    return tab === 'departures';
  }

  isDateFilterActive(offsetDays: number) {
    return this.bookingStatus === 'CheckedIn' && this.departureDate === toDateInput(addDays(new Date(), offsetDays));
  }

  isWeekFilterActive() {
    return this.bookingStatus === 'CheckedIn' && this.departureDate === toDateInput(addDays(new Date(), 6));
  }

  isBalanceFilterActive(status: string) {
    return this.bookingStatus === 'CheckedIn' && this.balanceStatus === status;
  }

  goBookings() {
    this.router.navigate(['/admin/front-office/bookings'], { queryParams: this.currentHotelQueryParams() });
  }

  goPlanner() {
    const queryParams: Record<string, string> = {};
    if (this.hotelId) queryParams['hotelId'] = this.hotelId;
    if (this.departureDate) queryParams['date'] = this.departureDate;
    this.router.navigate(['/admin/front-office/bookings/planner'], {
      queryParams: Object.keys(queryParams).length ? queryParams : undefined,
    });
  }

  goArrivals() {
    this.router.navigate(['/admin/front-office/arrivals'], { queryParams: this.currentHotelQueryParams() });
  }

  goInHouse() {
    this.router.navigate(['/admin/front-office/in-house-guests'], { queryParams: this.currentHotelQueryParams() });
  }

  goDepartures() {}

  goRoomAssignment() {
    this.router.navigate(['/admin/front-office/room-assignment'], { queryParams: this.currentHotelQueryParams() });
  }

  goWalkIn() {
    const queryParams = this.currentHotelQueryParams();
    this.router.navigate(['/admin/front-office/walk-in'], {
      queryParams,
      state: {
        walkInTransition: 'drop-forward',
        walkInReturnTarget: {
          route: '/admin/front-office/departures',
          queryParams,
        },
      },
    });
  }

  viewSelectedBooking() {
    if (!this.selectedRow) return;
    this.router.navigate(['/admin/front-office/bookings', this.selectedRow.bookingId, 'view']);
  }

  openSelectedFolio() {
    if (!this.selectedRow) return;
    this.router.navigate(['/admin/billing/folios', this.selectedRow.bookingId]);
  }

  collectSelectedPayment() {
    if (!this.selectedRow) return;
    this.collectPayment(this.selectedRow);
  }

  openSelectedPostCharge() {
    if (!this.selectedRow) return;
    this.router.navigate(['/admin/billing/post-charges'], {
      queryParams: { bookingId: this.selectedRow.bookingId },
    });
  }

  checkoutSelected() {
    if (!this.selectedRow) return;
    this.router.navigate(['/admin/front-office/bookings', this.selectedRow.bookingId, 'checkout']);
  }

  private syncSelectedRow() {
    if (!this.selectedRow) return;
    this.selectedRow = this.rows.find(row => row.bookingId === this.selectedRow?.bookingId) ?? null;
  }

  private compareRows(left: DepartureListItem, right: DepartureListItem) {
    const direction = this.sortDirection === 'asc' ? 1 : -1;
    const leftValue = this.sortValue(left, this.sortField);
    const rightValue = this.sortValue(right, this.sortField);

    if (typeof leftValue === 'number' && typeof rightValue === 'number') {
      return (leftValue - rightValue) * direction;
    }

    return `${leftValue ?? ''}`.localeCompare(`${rightValue ?? ''}`, undefined, { numeric: true, sensitivity: 'base' }) * direction;
  }

  private sortValue(row: DepartureListItem, field: DepartureSortField) {
    switch (field) {
      case 'bookingNumber':
        return row.bookingNumber || '';
      case 'guestName':
        return row.guestName || '';
      case 'roomNumber':
        return row.roomNumber || '';
      case 'checkInDate':
        return new Date(row.checkInDate).getTime();
      case 'folioTotal':
        return row.folioTotal || 0;
      case 'paidAmount':
        return row.paidAmount || 0;
      case 'balanceAmount':
        return row.balanceAmount || 0;
      case 'paymentStatus':
        return this.label(row.paymentStatus, 'payment');
      case 'folioStatus':
        return this.label(row.folioStatus, 'invoice');
      case 'bookingStatus':
        return this.label(row.bookingStatus, 'booking');
    }
  }

  private currentHotelQueryParams() {
    return this.hotelId ? { hotelId: this.hotelId } : undefined;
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
