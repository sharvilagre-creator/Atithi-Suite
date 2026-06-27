import { CommonModule } from '@angular/common';
import { Component, ElementRef, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { InHouseGuest, RegistrationCard } from '../../core/models/check-in.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { CheckInService } from '../../core/services/check-in.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { RegistrationCardDialogComponent } from './registration-card-dialog.component';

type InHouseAction = 'viewFolio' | 'postCharge' | 'collectPayment' | 'roomMove' | 'extendStay' | 'checkout' | 'printRegistration';
type AttentionFilter = '' | 'balanceDue' | 'checkoutToday' | 'roomMove';
const REGISTRATION_CARD_PRINT_MODE = 'registration-card-print-mode';

@Component({
  selector: 'app-in-house-guests-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RegistrationCardDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="ops-page pms-page">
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
        id="in-house-ribbon"
        class="booking-ribbon in-house-ribbon pms-command-ribbon"
        [class.booking-ribbon--collapsed]="ribbonCollapsed"
        [attr.aria-label]="t('frontOffice.inHouse.ribbonCommands', 'In-house operations')"
      >
        <section class="ribbon-inner">
          <section class="ribbon-group ribbon-group-attention">
            <button
              type="button"
              class="ribbon-command ribbon-command-wide"
              [class.is-active]="attentionFilter === 'balanceDue'"
              [attr.aria-label]="t('frontOffice.inHouse.balanceDue', 'Balance Due')"
              (click)="setAttentionFilter('balanceDue')"
            >
              <span class="ribbon-icon ribbon-icon-payment" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/payment-options.svg" alt="" />
              </span>
              <span class="ribbon-count-badge" aria-hidden="true">{{ balanceDueCount() }}</span>
              <span class="ribbon-label">{{ t('frontOffice.inHouse.balanceDue', 'Balance Due') }}</span>
            </button>
            <button
              type="button"
              class="ribbon-command ribbon-command-wide"
              [class.is-active]="attentionFilter === 'checkoutToday'"
              [attr.aria-label]="t('frontOffice.inHouse.checkoutToday', 'Checkout Today')"
              (click)="setAttentionFilter('checkoutToday')"
            >
              <span class="ribbon-icon ribbon-icon-checkout" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/check-out.svg" alt="" />
              </span>
              <span class="ribbon-count-badge" aria-hidden="true">{{ checkoutTodayCount() }}</span>
              <span class="ribbon-label">{{ t('frontOffice.inHouse.checkoutToday', 'Checkout Today') }}</span>
            </button>
            <button
              type="button"
              class="ribbon-command"
              [class.is-active]="attentionFilter === 'roomMove'"
              [attr.aria-label]="t('frontOffice.common.roomMove', 'Room Move')"
              (click)="setAttentionFilter('roomMove')"
            >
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
              <span class="ribbon-count-badge" aria-hidden="true">{{ roomMoveCount() }}</span>
              <span class="ribbon-label">{{ t('frontOffice.common.roomMove', 'Room Move') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.inHouse.attention', 'Attention') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-stay">
            <button
              type="button"
              class="ribbon-command ribbon-command--secondary"
              [attr.aria-label]="t('frontOffice.inHouse.viewFolio', 'View Folio')"
              (click)="viewSelectedGuestFolio()"
              [disabled]="!selectedGuest || selectedGuest.canViewFolio === false"
            >
              <span class="ribbon-icon ribbon-icon-view" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/view.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.inHouse.viewFolio', 'View Folio') }}</span>
            </button>
            <button
              type="button"
              class="ribbon-command ribbon-command--accent"
              [attr.aria-label]="t('frontOffice.inHouse.collectPayment', 'Collect Payment')"
              (click)="collectSelectedGuestPayment()"
              [disabled]="!selectedGuest || !selectedGuest.canCollectPayment"
            >
              <span class="ribbon-icon ribbon-icon-payment" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/payment-options.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.inHouse.collectPayment', 'Collect Payment') }}</span>
            </button>
            <button
              type="button"
              class="ribbon-command"
              [attr.aria-label]="t('frontOffice.inHouse.postCharge', 'Post Charge')"
              (click)="postChargeSelectedGuest()"
              [disabled]="!selectedGuest || selectedGuest.canPostCharge === false"
            >
              <span class="ribbon-icon ribbon-icon-post-charge" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/post-charges.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.inHouse.postCharge', 'Post Charge') }}</span>
            </button>
            <button
              type="button"
              class="ribbon-command ribbon-command--success"
              [attr.aria-label]="t('frontOffice.common.checkout', 'Checkout')"
              (click)="checkoutSelectedGuest()"
              [disabled]="!selectedGuest || !selectedGuest.canCheckout"
            >
              <span class="ribbon-icon ribbon-icon-checkout" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/check-out.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.checkout', 'Checkout') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.inHouse.stayDetails', 'Stay details') }}</span>
          </section>

          <section class="ribbon-group ribbon-group-tools">
            <button
              type="button"
              class="ribbon-command"
              [attr.aria-label]="t('frontOffice.common.roomMove', 'Room Move')"
              (click)="moveSelectedGuestRoom()"
              [disabled]="!selectedGuest || !selectedGuest.canRoomMove"
            >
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
            <button
              type="button"
              class="ribbon-command ribbon-command--secondary ribbon-command-wide"
              [attr.aria-label]="t('frontOffice.walkIn.printRegistrationCard', 'Print Registration Card')"
              (click)="openSelectedRegistrationCard()"
              [disabled]="!selectedGuest"
            >
              <span class="ribbon-icon ribbon-icon-registration" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/booking.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.walkIn.printRegistrationCard', 'Print Registration Card') }}</span>
            </button>
            <button
              type="button"
              class="ribbon-command ribbon-command--secondary"
              [attr.aria-label]="t('frontOffice.common.refresh', 'Refresh')"
              (click)="loadGuests()"
              [disabled]="loading || !hotelId"
            >
              <span class="ribbon-icon ribbon-icon-refresh" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/refresh_data.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.refresh', 'Refresh') }}</span>
            </button>
            <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.tools', 'Tools') }}</span>
          </section>
        </section>

        <button
          type="button"
          class="ribbon-toggle"
          [class.ribbon-toggle--collapsed]="ribbonCollapsed"
          [attr.aria-expanded]="!ribbonCollapsed"
          aria-controls="in-house-ribbon"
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
            [(ngModel)]="search"
            name="inHouseSearch"
            [placeholder]="t('common.search', 'Search')"
            [attr.aria-label]="t('frontOffice.common.searchBookingGuestMobile', 'Booking, guest, mobile')"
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
          <button type="button" class="scroll-button" (click)="scrollGuestColumns('left')">
            <span class="scroll-icon" aria-hidden="true">&laquo;</span>
            <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
          </button>
          <div class="worksheet-title">{{ t('frontOffice.inHouse.title', 'In-house Guests') }}</div>
          <button type="button" class="scroll-button" (click)="scrollGuestColumns('right')">
            <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
            <span class="scroll-icon" aria-hidden="true">&raquo;</span>
          </button>
        </section>

        <section class="table-wrap pms-grid-wrap" #inHouseTableWrap>
          <table class="pms-table inhouse-grid">
            <colgroup>
              <col style="width: 200px" />
              <col style="width: 155px" />
              <col style="width: 190px" />
              <col style="width: 140px" />
              <col style="width: 140px" />
              <col style="width: 170px" />
              <col style="width: 190px" />
              <col style="width: 190px" />
            </colgroup>
            <thead>
              <tr>
                <th>{{ t('frontOffice.common.guest', 'Guest') }}</th>
                <th>{{ t('frontOffice.common.booking', 'Booking') }}</th>
                <th>{{ t('frontOffice.common.room', 'Room') }}</th>
                <th>{{ t('frontOffice.common.checkIn', 'Check-in') }}</th>
                <th>{{ t('frontOffice.common.checkout', 'Checkout') }}</th>
                <th>{{ t('frontOffice.common.payment', 'Payment') }}</th>
                <th>{{ t('frontOffice.inHouse.attention', 'Attention') }}</th>
                <th>{{ t('common.actions', 'Actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @if (loading) {
                <tr class="status-row">
                  <td colspan="8">
                    <app-pms-screen-loader mode="inline" [message]="t('frontOffice.inHouse.loading', 'Loading in-house guests...')" [subtext]="''"></app-pms-screen-loader>
                  </td>
                </tr>
              } @else if (guests.length === 0) {
                <tr class="status-row">
                  <td colspan="8">{{ t('frontOffice.inHouse.emptyMessage', 'Checked-in bookings for the selected hotel and date will appear here.') }}</td>
                </tr>
              } @else if (visibleGuests().length === 0) {
                <tr class="status-row">
                  <td colspan="8">{{ t('frontOffice.inHouse.noFilterMatchesMessage', 'Clear a room, floor, payment, or attention filter to widen the list.') }}</td>
                </tr>
              } @else {
                @for (guest of visibleGuests(); track guest.bookingId) {
                  <tr
                    tabindex="0"
                    [class.selected]="selectedGuest?.bookingId === guest.bookingId"
                    [attr.aria-selected]="selectedGuest?.bookingId === guest.bookingId ? 'true' : 'false'"
                    (click)="openStayDrawer(guest)"
                    (keydown.enter)="openStayDrawer(guest)"
                    (keydown.space)="openStayDrawer(guest); $event.preventDefault()"
                  >
                    <td [title]="guest.guestName">
                      <button type="button" class="row-link" (click)="openStayDrawer(guest); $event.stopPropagation()">{{ guest.guestName }}</button>
                      <span>{{ guest.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</span>
                    </td>
                    <td [title]="guest.bookingNumber">
                      <strong>{{ guest.bookingNumber }}</strong>
                      <span>{{ stayNightsText(guest) }}</span>
                    </td>
                    <td [title]="guest.roomNumbers || guest.roomTypeNames || '--'">
                      <strong class="room-number">{{ guest.roomNumbers || t('frontOffice.common.notAssigned', 'Not assigned') }}</strong>
                      <span>{{ guest.roomTypeNames || '--' }}</span>
                      <span>{{ guest.floorNames || '--' }}</span>
                    </td>
                    <td [title]="guest.actualCheckInOnUtc | date: 'short'">{{ guest.actualCheckInOnUtc | date: 'short' }}</td>
                    <td [title]="guest.checkoutDate | date: 'mediumDate'">
                      {{ guest.checkoutDate | date: 'mediumDate' }}
                      <span>{{ nightsRemainingText(guest) }}</span>
                    </td>
                    <td [title]="label(guest.paymentStatus)">
                      <span [ngClass]="['status-chip', paymentTone(guest)]">{{ label(guest.paymentStatus) }}</span>
                      <span [class.amount-due]="hasBalanceDue(guest)">{{ balanceAmount(guest) | currency: 'INR' }}</span>
                    </td>
                    <td>
                      <div class="attention-chips">
                        @for (chip of attentionChips(guest); track chip) {
                          <span class="attention-chip">{{ chip }}</span>
                        }
                      </div>
                    </td>
                    <td class="actions-cell" (click)="$event.stopPropagation()">
                      <button
                        type="button"
                        class="primary-btn compact-btn"
                        (click)="runPrimaryAction(guest, $event)"
                        [disabled]="!canRunAction(guest, primaryAction(guest))"
                        [title]="actionDisabledReason(guest, primaryAction(guest))"
                      >
                        {{ actionLabel(primaryAction(guest)) }}
                      </button>
                      <div class="more-actions">
                        <button
                          type="button"
                          class="secondary-btn icon-btn"
                          [attr.aria-expanded]="openMenuBookingId === guest.bookingId"
                          [attr.aria-label]="t('frontOffice.inHouse.moreActions', 'More actions')"
                          (click)="toggleMoreActions(guest, $event)"
                        >
                          ...
                        </button>
                        @if (openMenuBookingId === guest.bookingId) {
                          <section class="more-actions-menu" role="menu">
                            @for (action of moreActions; track action) {
                              <button
                                type="button"
                                role="menuitem"
                                (click)="runAction(guest, action, $event)"
                                [disabled]="!canRunAction(guest, action)"
                                [title]="actionDisabledReason(guest, action)"
                              >
                                {{ actionLabel(action) }}
                              </button>
                            }
                          </section>
                        }
                      </div>
                    </td>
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

      @if (selectedGuest) {
        <section class="drawer-backdrop" role="presentation" (click)="closeStayDrawer()"></section>
        <aside class="stay-drawer" role="dialog" aria-modal="true" [attr.aria-label]="t('frontOffice.inHouse.stayDetails', 'Stay details')" (click)="$event.stopPropagation()">
          <header class="drawer-header">
            <div>
              <span>{{ selectedGuest.bookingNumber }}</span>
              <h2>{{ selectedGuest.guestName }}</h2>
              <p>{{ selectedGuest.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</p>
            </div>
            <button type="button" class="drawer-close" [attr.aria-label]="t('common.close', 'Close')" (click)="closeStayDrawer()">x</button>
          </header>

          <section class="drawer-actions">
            <button
              type="button"
              class="primary-btn"
              (click)="runPrimaryAction(selectedGuest, $event)"
              [disabled]="!canRunAction(selectedGuest, primaryAction(selectedGuest))"
              [title]="actionDisabledReason(selectedGuest, primaryAction(selectedGuest))"
            >
              {{ actionLabel(primaryAction(selectedGuest)) }}
            </button>
            @for (action of drawerQuickActions(selectedGuest); track action) {
              <button
                type="button"
                class="secondary-btn"
                (click)="runAction(selectedGuest, action, $event)"
                [disabled]="!canRunAction(selectedGuest, action)"
                [title]="actionDisabledReason(selectedGuest, action)"
              >
                {{ actionLabel(action) }}
              </button>
            }
          </section>

          <section class="drawer-body">
            <section class="drawer-section">
              <h3>{{ t('frontOffice.inHouse.staySnapshot', 'Stay Snapshot') }}</h3>
              <dl class="detail-grid">
                <div><dt>{{ t('frontOffice.common.room', 'Room') }}</dt><dd>{{ selectedGuest.roomNumbers || '--' }}</dd></div>
                <div><dt>{{ t('master.roomType', 'Room Type') }}</dt><dd>{{ selectedGuest.roomTypeNames || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.roomMove.currentFloor', 'Floor') }}</dt><dd>{{ selectedGuest.floorNames || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ selectedGuest.actualCheckInOnUtc | date: 'short' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ selectedGuest.checkoutDate | date: 'mediumDate' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ stayNightsText(selectedGuest) }}</dd></div>
                <div><dt>{{ t('frontOffice.inHouse.nightsRemaining', 'Nights Remaining') }}</dt><dd>{{ nightsRemainingText(selectedGuest) }}</dd></div>
                <div><dt>{{ t('frontOffice.inHouse.roomStatus', 'Room Status') }}</dt><dd><span class="status-chip good">{{ t('frontOffice.inHouse.occupied', 'Occupied') }}</span></dd></div>
                <div><dt>{{ t('frontOffice.inHouse.housekeeping', 'Housekeeping') }}</dt><dd>--</dd></div>
              </dl>
            </section>

            <section class="drawer-section">
              <h3>{{ t('frontOffice.common.payment', 'Payment') }}</h3>
              <div class="amount-grid">
                <div><span>{{ t('frontOffice.common.payment', 'Payment') }}</span><strong>{{ label(selectedGuest.paymentStatus) }}</strong></div>
                <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong [class.amount-due]="hasBalanceDue(selectedGuest)">{{ balanceAmount(selectedGuest) | currency: 'INR' }}</strong></div>
                <div><span>{{ t('frontOffice.inHouse.folioBalance', 'Folio Balance') }}</span><strong>{{ (selectedGuest.folioBalanceAmount ?? selectedGuest.balanceAmount) | currency: 'INR' }}</strong></div>
              </div>
            </section>

            <section class="drawer-section">
              <h3>{{ t('housekeeping.attention', 'Attention') }}</h3>
              <div class="attention-chips large">
                @for (chip of attentionChips(selectedGuest); track chip) {
                  <span class="attention-chip">{{ chip }}</span>
                }
              </div>
            </section>

            <section class="drawer-section">
              <h3>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</h3>
              <p class="muted">{{ t('frontOffice.inHouse.noSpecialRequest', 'No special request recorded.') }}</p>
            </section>

            <section class="drawer-section">
              <h3>{{ t('frontOffice.inHouse.recentActions', 'Recent Actions') }}</h3>
              <div class="timeline">
                <div><strong>{{ t('frontOffice.common.checkIn', 'Check-in') }}</strong><span>{{ selectedGuest.actualCheckInOnUtc | date: 'short' }}</span></div>
                @if (hasBalanceDue(selectedGuest)) {
                  <div><strong>{{ t('frontOffice.inHouse.balanceDue', 'Balance Due') }}</strong><span>{{ balanceAmount(selectedGuest) | currency: 'INR' }}</span></div>
                }
                @if (isCheckoutToday(selectedGuest)) {
                  <div><strong>{{ t('frontOffice.inHouse.checkoutToday', 'Checkout Today') }}</strong><span>{{ selectedGuest.checkoutDate | date: 'mediumDate' }}</span></div>
                }
              </div>
            </section>
          </section>
        </aside>
      }

      @if (actionGuest && activeAction) {
        <section class="modal-backdrop" role="presentation" (click)="closeActionModal()">
          <form class="action-modal" role="dialog" aria-modal="true" [attr.aria-label]="actionLabel(activeAction)" (ngSubmit)="continueAction()" (click)="$event.stopPropagation()">
            <header>
              <div>
                <span>{{ actionGuest.bookingNumber }}</span>
                <h2>{{ actionLabel(activeAction) }}</h2>
              </div>
              <button type="button" class="drawer-close" [attr.aria-label]="t('common.close', 'Close')" (click)="closeActionModal()">x</button>
            </header>

            <dl class="action-summary">
              <div><dt>{{ t('frontOffice.common.guest', 'Guest') }}</dt><dd>{{ actionGuest.guestName }}</dd></div>
              <div><dt>{{ t('frontOffice.common.room', 'Room') }}</dt><dd>{{ actionGuest.roomNumbers || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd [class.amount-due]="hasBalanceDue(actionGuest)">{{ balanceAmount(actionGuest) | currency: 'INR' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ actionGuest.checkoutDate | date: 'mediumDate' }}</dd></div>
            </dl>

            @switch (activeAction) {
              @case ('collectPayment') {
                <label>
                  <span>{{ t('frontOffice.common.paymentAmount', 'Payment Amount') }}</span>
                  <input type="number" min="0" step="0.01" name="actionAmount" [(ngModel)]="actionAmount" />
                </label>
              }
              @case ('postCharge') {
                <label>
                  <span>{{ t('frontOffice.common.amount', 'Amount') }}</span>
                  <input type="number" min="0" step="0.01" name="actionAmount" [(ngModel)]="actionAmount" />
                </label>
                <label>
                  <span>{{ t('master.remarks', 'Remarks') }}</span>
                  <textarea rows="3" name="actionRemarks" [(ngModel)]="actionRemarks"></textarea>
                </label>
              }
              @case ('checkout') {
                <section class="checkout-review">
                  <div><span>{{ t('frontOffice.inHouse.roomStatusAfterCheckout', 'Room after checkout') }}</span><strong>{{ t('frontOffice.inHouse.vacantDirty', 'Vacant / Dirty') }}</strong></div>
                  <div><span>{{ t('frontOffice.checkout.folioStatus', 'Folio Status') }}</span><strong>{{ hasBalanceDue(actionGuest) ? t('frontOffice.inHouse.balanceDue', 'Balance Due') : t('status.payment.paid', 'Paid') }}</strong></div>
                </section>
              }
              @case ('extendStay') {
                <label>
                  <span>{{ t('frontOffice.inHouse.newCheckoutDate', 'New Checkout Date') }}</span>
                  <input type="date" name="extendCheckoutDate" [(ngModel)]="extendCheckoutDate" />
                </label>
                <section class="checkout-review">
                  <div><span>{{ t('frontOffice.inHouse.availability', 'Availability') }}</span><strong>{{ extendStayMessage() }}</strong></div>
                </section>
              }
            }

            <footer class="modal-actions">
              <button type="button" class="secondary-btn" (click)="closeActionModal()">{{ t('common.cancel', 'Cancel') }}</button>
              @if (activeAction === 'extendStay') {
                <button type="button" class="secondary-btn" (click)="checkExtendStayAvailability()">{{ t('frontOffice.inHouse.checkAvailability', 'Check Availability') }}</button>
              }
              <button type="submit" class="primary-btn" [disabled]="!canContinueAction()">{{ actionContinueLabel(activeAction) }}</button>
            </footer>
          </form>
        </section>
      }

      @if (registrationCard) {
        <section class="modal-backdrop registration-print-backdrop" role="presentation" (click)="closeRegistrationCard()">
          <section class="registration-modal registration-print-modal" role="dialog" aria-modal="true" [attr.aria-label]="t('frontOffice.walkIn.printRegistrationCard', 'Print Registration Card')" (click)="$event.stopPropagation()">
            <header>
              <h2>{{ t('frontOffice.walkIn.printRegistrationCard', 'Print Registration Card') }}</h2>
              <button type="button" class="drawer-close" [attr.aria-label]="t('common.close', 'Close')" (click)="closeRegistrationCard()">x</button>
            </header>
            <app-registration-card-dialog class="registration-card-print-area" [card]="registrationCard"></app-registration-card-dialog>
            <footer class="modal-actions registration-modal-actions">
              <button type="button" class="secondary-btn" (click)="closeRegistrationCard()">{{ t('common.close', 'Close') }}</button>
              <button type="button" class="primary-btn" (click)="printRegistrationCard()">{{ t('common.print', 'Print') }}</button>
            </footer>
          </section>
        </section>
      }
    </section>
  `,
  styles: [`
    .ops-page {
      position: relative;
      display: flex;
      width: 100%;
      height: 100%;
      min-width: 0;
      min-height: 0;
      flex-direction: column;
      background: #e9eaec;
      color: #172033;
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
      border-radius: 0;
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
      min-height: 11px;
      padding: 0;
      border: 0;
      border-radius: 0;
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
    .ribbon-group-attention { min-width: 202px; }
    .ribbon-group-stay { min-width: 262px; }
    .ribbon-group-tools { min-width: 198px; }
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
      min-height: 74px;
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
    .booking-ribbon--collapsed .ribbon-command { width: 46px; height: 44px; min-height: 44px; justify-content: center; padding: 0; overflow: visible; }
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
    .ribbon-command:disabled { opacity: .58; transform: none; cursor: not-allowed; }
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
    .ribbon-icon svg {
      position: relative;
      z-index: 1;
      width: 24px;
      height: 24px;
      fill: none;
      stroke: #1a78aa;
      stroke-linecap: round;
      stroke-linejoin: round;
      stroke-width: 2.1;
    }
    .ribbon-icon .icon-fill { fill: #dff2fa; stroke: none; }
    .ribbon-icon .icon-accent { stroke: #31a66a; }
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
    .ribbon-count-badge {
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
    label { display: grid; gap: .25rem; min-width: 12rem; font-size: .82rem; color: #5b6475; }
    input, select, textarea { min-height: 2.25rem; border: 1px solid #cbd3df; border-radius: 6px; padding: .35rem .55rem; color: #172033; background: #fff; }
    textarea { resize: vertical; }
    .filter-actions, .actions-cell, .drawer-actions, .modal-actions { display: flex; flex-wrap: wrap; gap: .5rem; align-items: center; }
    .content .primary-btn,
    .content .secondary-btn,
    .content .compact-btn,
    .content .icon-btn,
    .stay-drawer button,
    .action-modal button,
    .registration-modal button { min-height: 2.25rem; border-radius: 6px; border: 1px solid #2f5d9f; padding: .35rem .7rem; background: #2f5d9f; color: #fff; font-weight: 700; }
    .content .primary-btn:disabled,
    .content .secondary-btn:disabled,
    .content .compact-btn:disabled,
    .content .icon-btn:disabled,
    .stay-drawer button:disabled,
    .action-modal button:disabled,
    .registration-modal button:disabled { opacity: .5; cursor: not-allowed; }
    .secondary-btn { background: #fff; color: #2f5d9f; }
    .compact-btn { min-height: 2rem; padding: .25rem .55rem; }
    .icon-btn { width: 2.25rem; padding: .25rem; font-size: 1rem; letter-spacing: 1px; }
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
      border-radius: 0;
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
    .inhouse-grid {
      width: 100%;
      min-width: 1375px;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      color: #111;
      font-size: 11px;
    }
    .inhouse-grid thead th {
      position: static;
      padding: 0 10px;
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
    .inhouse-grid thead th:nth-child(1),
    .inhouse-grid thead th:nth-child(2),
    .inhouse-grid tbody tr:not(.status-row) td:nth-child(1),
    .inhouse-grid tbody tr:not(.status-row) td:nth-child(2) {
      position: sticky;
      z-index: 3;
      background: inherit;
    }
    .inhouse-grid thead th:nth-child(1),
    .inhouse-grid tbody tr:not(.status-row) td:nth-child(1) { left: 0; }
    .inhouse-grid thead th:nth-child(2),
    .inhouse-grid tbody tr:not(.status-row) td:nth-child(2) {
      left: 200px;
      box-shadow: 1px 0 0 #aeb4b8;
    }
    .inhouse-grid thead th:nth-child(1),
    .inhouse-grid thead th:nth-child(2) {
      z-index: 5;
      background: #f7f7f7;
    }
    .inhouse-grid thead th:last-child,
    .inhouse-grid tbody td:last-child { border-right: 0; }
    .inhouse-grid tbody tr {
      background: #fff;
      cursor: pointer;
    }
    .inhouse-grid tbody tr:nth-child(even) { background: #f3f3f3; }
    .inhouse-grid tbody tr:hover:not(.selected):not([aria-selected="true"]):not(.status-row) { background: #eaf6fd; }
    .inhouse-grid tbody tr:not(.selected):not([aria-selected="true"]):hover td:nth-child(1),
    .inhouse-grid tbody tr:not(.selected):not([aria-selected="true"]):hover td:nth-child(2) { background: #eaf6fd; }
    .inhouse-grid tbody tr.selected,
    .inhouse-grid tbody tr[aria-selected="true"] {
      background: #2d86b7;
      color: #fff;
    }
    .inhouse-grid tbody tr:focus-visible {
      outline: 2px solid #0097c9;
      outline-offset: -2px;
    }
    .inhouse-grid tbody td {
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
    .inhouse-grid tbody tr.selected td,
    .inhouse-grid tbody tr[aria-selected="true"] td {
      background: #2d86b7;
      color: #fff;
    }
    .inhouse-grid tbody td span {
      display: block;
      margin-top: .2rem;
      color: #5b6475;
      font-size: .82rem;
      white-space: normal;
    }
    .inhouse-grid tbody tr.selected td span,
    .inhouse-grid tbody tr[aria-selected="true"] td span { color: rgba(255, 255, 255, 0.9); }
    .status-row { cursor: default; }
    .status-row td {
      padding: 14px 10px;
      color: #4f5d66;
      text-align: center;
      vertical-align: middle;
    }
    .row-link {
      display: inline;
      min-height: auto;
      padding: 0;
      border: 0;
      background: transparent;
      color: #172033;
      font-weight: 800;
      text-align: left;
    }
    .row-link:hover { color: #2f5d9f; text-decoration: underline; }
    .room-number { display: block; font-size: 1.02rem; }
    .amount-due { color: #8a1f1b !important; font-weight: 800; }
    .status-chip, .attention-chip { display: inline-flex; align-items: center; width: fit-content; min-height: 1.45rem; border-radius: 999px; padding: .15rem .5rem; font-size: .76rem; font-weight: 800; background: #eef2f6; color: #405066; }
    .status-chip.good { background: #effaf3; color: #155c32; }
    .status-chip.warn { background: #fff8e6; color: #7a4b00; }
    .status-chip.danger { background: #fff0ef; color: #8a1f1b; }
    .attention-chips { display: flex; flex-wrap: wrap; gap: .35rem; }
    .attention-chips.large { gap: .5rem; }
    .attention-chip { background: #edf5fb; color: #0b3d63; }
    .actions-cell { gap: .35rem; }
    .actions-cell .primary-btn,
    .actions-cell .secondary-btn,
    .actions-cell .icon-btn {
      min-height: 28px;
      padding: 0 9px;
      font-size: 11px;
      line-height: 1;
    }
    .actions-cell .icon-btn { width: 30px; min-width: 30px; padding: 0; }
    .more-actions { position: relative; }
    .more-actions-menu { position: absolute; right: 0; top: calc(100% + .35rem); z-index: 20; display: grid; gap: .25rem; min-width: 12.5rem; border: 1px solid #cbd3df; border-radius: 8px; background: #fff; padding: .35rem; box-shadow: 0 16px 34px rgba(15, 23, 42, .18); }
    .more-actions-menu button { justify-content: flex-start; width: 100%; border-color: transparent; background: #fff; color: #172033; text-align: left; }
    .more-actions-menu button:hover:not(:disabled) { border-color: #d9dee8; background: #f4f8fc; }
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
    .drawer-backdrop, .modal-backdrop { position: fixed; inset: 0; z-index: 940; background: rgba(15, 23, 42, .36); }
    .stay-drawer { position: fixed; top: var(--erp-topbar-height, 40px); right: 0; bottom: 0; z-index: 950; display: grid; grid-template-rows: auto auto 1fr; width: min(34rem, calc(100vw - 2rem)); border-left: 1px solid #cbd3df; background: #fff; box-shadow: -18px 0 40px rgba(15, 23, 42, .2); }
    .drawer-header, .action-modal header, .registration-modal header { display: flex; justify-content: space-between; gap: 1rem; align-items: start; padding: .9rem 1rem; border-bottom: 1px solid #e2e8f0; }
    .drawer-header h2, .action-modal h2, .registration-modal h2 { margin: .15rem 0; font-size: 1.35rem; }
    .drawer-header span, .action-modal header span { color: #5b6475; font-size: .8rem; font-weight: 800; }
    .drawer-header p { margin: 0; color: #5b6475; }
    .drawer-close { min-width: 2rem; border-color: transparent; background: #fff; color: #2f5d9f; font-size: 1.25rem; }
    .drawer-actions { padding: .75rem 1rem; border-bottom: 1px solid #edf2f7; }
    .drawer-body { overflow: auto; display: grid; gap: .8rem; padding: .9rem 1rem 1.25rem; }
    .drawer-section { display: grid; gap: .6rem; border: 1px solid #e1e7ef; border-radius: 8px; padding: .75rem; }
    .drawer-section h3 { margin: 0; font-size: .96rem; }
    .detail-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: .65rem; margin: 0; }
    .detail-grid div, .action-summary div { display: grid; gap: .2rem; }
    dt { color: #5b6475; font-size: .78rem; }
    dd { margin: 0; font-weight: 800; }
    .amount-grid, .checkout-review { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: .55rem; }
    .amount-grid div, .checkout-review div { border: 1px solid #e1e7ef; border-radius: 8px; padding: .65rem; }
    .amount-grid span, .checkout-review span { display: block; color: #5b6475; font-size: .78rem; }
    .amount-grid strong, .checkout-review strong { display: block; margin-top: .2rem; }
    .muted { margin: 0; color: #5b6475; }
    .timeline { display: grid; gap: .45rem; }
    .timeline div { display: flex; justify-content: space-between; gap: .75rem; border-bottom: 1px solid #edf2f7; padding-bottom: .45rem; }
    .timeline div:last-child { border-bottom: 0; padding-bottom: 0; }
    .modal-backdrop { z-index: 970; display: grid; place-items: center; padding: 1rem; }
    .action-modal, .registration-modal { display: grid; gap: .85rem; width: min(40rem, 100%); max-height: min(44rem, calc(100vh - 2rem)); overflow: auto; border: 1px solid #cbd3df; border-radius: 8px; background: #fff; box-shadow: 0 24px 60px rgba(15, 23, 42, .28); }
    .action-modal { padding-bottom: 1rem; }
    .action-modal > label, .action-summary, .checkout-review { margin: 0 1rem; }
    .action-modal > label { min-width: 0; }
    .action-summary { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: .6rem; padding: .75rem; border: 1px solid #e1e7ef; border-radius: 8px; }
    .modal-actions { justify-content: flex-end; padding: 0 1rem; }
    .registration-modal { width: min(48rem, 100%); }
    @media (max-width: 880px) {
      .attention-strip { grid-template-columns: 1fr; }
      .detail-grid, .amount-grid, .action-summary, .checkout-review { grid-template-columns: 1fr; }
    }
    @media (max-width: 680px) {
      .front-office-tab-strip { margin-top: 0; margin-left: 0; }
      label, .filter-actions, .filter-actions button, .drawer-actions button, .modal-actions button { width: 100%; }
      .stay-drawer { top: 0; width: 100vw; }
      .actions-cell { align-items: stretch; }
      .more-actions-menu { position: static; margin-top: .35rem; box-shadow: none; }
    }
  `],
})
export class InHouseGuestsPageComponent implements OnInit, OnDestroy {
  private readonly checkInService = inject(CheckInService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  readonly moreActions: InHouseAction[] = ['viewFolio', 'postCharge', 'collectPayment', 'roomMove', 'extendStay', 'checkout', 'printRegistration'];

  @ViewChild('inHouseTableWrap') private inHouseTableWrap?: ElementRef<HTMLElement>;

  hotels: RateInventoryLookup[] = [];
  guests: InHouseGuest[] = [];
  totalCount = 0;
  hotelId = '';
  date = new Date().toISOString().slice(0, 10);
  paymentStatus = '';
  roomTypeFilter = '';
  floorFilter = '';
  attentionFilter: AttentionFilter = '';
  search = '';
  page = 1;
  pageSize = 20;
  loading = false;
  errorMessage = '';
  successMessage = '';
  selectedGuest: InHouseGuest | null = null;
  openMenuBookingId = '';
  activeAction: InHouseAction | null = null;
  actionGuest: InHouseGuest | null = null;
  actionAmount = 0;
  actionRemarks = '';
  extendCheckoutDate = '';
  extendAvailabilityChecked = false;
  registrationCard: RegistrationCard | null = null;
  ribbonCollapsed = false;
  private unregisterShellFilters: (() => void) | null = null;

  ngOnInit() {
    this.registerShellFilters();
    this.rateInventory.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        const queryHotelId = this.route.snapshot.queryParamMap.get('hotelId')?.trim() ?? '';
        this.hotelId = hotels.some(hotel => hotel.id === queryHotelId) ? queryHotelId : (hotels[0]?.id ?? '');
        this.registerShellFilters();
        this.loadGuests();
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.');
      },
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  headerSummary() {
    return this.t('frontOffice.inHouse.subtitle', 'Guests currently staying in occupied rooms.');
  }

  loadGuests() {
    if (!this.hotelId) {
      this.guests = [];
      this.totalCount = 0;
      this.registerShellFilters();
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
        this.syncSelectedGuest();
        this.loading = false;
        this.registerShellFilters();
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.inHouse.loadFailed', 'Unable to load in-house guests.');
        this.loading = false;
        this.registerShellFilters();
      },
    });
  }

  resetFilters() {
    this.date = new Date().toISOString().slice(0, 10);
    this.paymentStatus = '';
    this.roomTypeFilter = '';
    this.floorFilter = '';
    this.attentionFilter = '';
    this.search = '';
    this.page = 1;
    this.loadGuests();
  }

  filterChanged() {
    this.page = 1;
    this.loadGuests();
  }

  clearSearch() {
    if (!this.search) {
      return;
    }

    this.search = '';
    this.page = 1;
    this.loadGuests();
  }

  activeFilterChips() {
    const chips: string[] = [];

    if (this.paymentStatus) {
      chips.push(`${this.t('frontOffice.common.payment', 'Payment')}: ${this.label(this.paymentStatus)}`);
    }

    if (this.roomTypeFilter) {
      chips.push(`${this.t('master.roomType', 'Room Type')}: ${this.roomTypeFilter}`);
    }

    if (this.floorFilter) {
      chips.push(`${this.t('frontOffice.roomMove.currentFloor', 'Floor')}: ${this.floorFilter}`);
    }

    if (this.attentionFilter) {
      chips.push(`${this.t('frontOffice.inHouse.attention', 'Attention')}: ${this.attentionFilterLabel(this.attentionFilter)}`);
    }

    if (this.search) {
      chips.push(`${this.t('common.search', 'Search')}: ${this.search}`);
    }

    return chips;
  }

  clearActiveFilters() {
    this.paymentStatus = '';
    this.roomTypeFilter = '';
    this.floorFilter = '';
    this.attentionFilter = '';
    this.search = '';
    this.page = 1;
    this.loadGuests();
  }

  scrollGuestColumns(direction: 'left' | 'right') {
    const target = this.inHouseTableWrap?.nativeElement;
    if (!target) {
      return;
    }

    const distance = Math.max(320, Math.floor(target.clientWidth * 0.72));
    target.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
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
    this.loadGuests();
  }

  totalPages() {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  currentPage() {
    return Math.min(this.page, this.totalPages());
  }

  visibleGuests() {
    return this.guests.filter(guest => {
      if (this.roomTypeFilter && !hasToken(guest.roomTypeNames, this.roomTypeFilter)) return false;
      if (this.floorFilter && !hasToken(guest.floorNames, this.floorFilter)) return false;
      if (this.attentionFilter === 'balanceDue' && !this.hasBalanceDue(guest)) return false;
      if (this.attentionFilter === 'checkoutToday' && !this.isCheckoutToday(guest)) return false;
      if (this.attentionFilter === 'roomMove' && !guest.canRoomMove) return false;
      return true;
    });
  }

  roomTypeOptions() {
    return uniqueValues(this.guests.flatMap(guest => splitList(guest.roomTypeNames)));
  }

  floorOptions() {
    return uniqueValues(this.guests.flatMap(guest => splitList(guest.floorNames)));
  }

  setAttentionFilter(filter: AttentionFilter) {
    this.attentionFilter = this.attentionFilter === filter ? '' : filter;
    if (this.selectedGuest && !this.visibleGuests().some(guest => guest.bookingId === this.selectedGuest?.bookingId)) {
      this.closeStayDrawer();
    }
    this.registerShellFilters();
  }

  balanceDueCount() {
    return this.guests.filter(guest => this.hasBalanceDue(guest)).length;
  }

  checkoutTodayCount() {
    return this.guests.filter(guest => this.isCheckoutToday(guest)).length;
  }

  roomMoveCount() {
    return this.guests.filter(guest => guest.canRoomMove).length;
  }

  attentionFilterLabel(filter: AttentionFilter) {
    switch (filter) {
      case 'balanceDue':
        return this.t('frontOffice.inHouse.balanceDue', 'Balance Due');
      case 'checkoutToday':
        return this.t('frontOffice.inHouse.checkoutToday', 'Checkout Today');
      case 'roomMove':
        return this.t('frontOffice.common.roomMove', 'Room Move');
      default:
        return this.t('common.all', 'All');
    }
  }

  openStayDrawer(guest: InHouseGuest) {
    this.selectedGuest = guest;
    this.openMenuBookingId = '';
  }

  closeStayDrawer() {
    this.selectedGuest = null;
    this.openMenuBookingId = '';
  }

  toggleMoreActions(guest: InHouseGuest, event: Event) {
    event.stopPropagation();
    this.openMenuBookingId = this.openMenuBookingId === guest.bookingId ? '' : guest.bookingId;
  }

  runPrimaryAction(guest: InHouseGuest, event?: Event) {
    this.runAction(guest, this.primaryAction(guest), event);
  }

  runAction(guest: InHouseGuest, action: InHouseAction, event?: Event) {
    event?.stopPropagation();
    this.openMenuBookingId = '';
    this.selectedGuest = guest;
    if (!this.canRunAction(guest, action)) {
      this.errorMessage = this.actionDisabledReason(guest, action);
      return;
    }

    this.errorMessage = '';
    this.successMessage = '';

    switch (action) {
      case 'viewFolio':
        this.viewFolio(guest);
        return;
      case 'roomMove':
        this.moveRoom(guest);
        return;
      case 'printRegistration':
        this.openRegistrationCard(guest);
        return;
      case 'postCharge':
      case 'collectPayment':
      case 'checkout':
      case 'extendStay':
        this.openActionModal(guest, action);
        return;
    }
  }

  primaryAction(guest: InHouseGuest): InHouseAction {
    if (this.hasBalanceDue(guest) && guest.canCollectPayment) return 'collectPayment';
    if (this.isCheckoutToday(guest) && guest.canCheckout) return 'checkout';
    if (guest.canViewFolio !== false) return 'viewFolio';
    if (guest.canRoomMove) return 'roomMove';
    if (guest.canPostCharge !== false) return 'postCharge';
    return 'checkout';
  }

  drawerQuickActions(guest: InHouseGuest) {
    const primary = this.primaryAction(guest);
    return this.moreActions.filter(action => action !== primary).slice(0, 4);
  }

  canRunAction(guest: InHouseGuest, action: InHouseAction) {
    switch (action) {
      case 'viewFolio':
        return guest.canViewFolio !== false;
      case 'postCharge':
        return guest.canPostCharge !== false;
      case 'collectPayment':
        return guest.canCollectPayment;
      case 'roomMove':
        return guest.canRoomMove;
      case 'extendStay':
        return false;
      case 'checkout':
        return guest.canCheckout;
      case 'printRegistration':
        return true;
    }
  }

  actionDisabledReason(guest: InHouseGuest, action: InHouseAction) {
    if (this.canRunAction(guest, action)) return '';
    switch (action) {
      case 'viewFolio':
        return this.t('frontOffice.inHouse.folioUnavailable', 'Folio is not available for this stay.');
      case 'postCharge':
        return this.t('frontOffice.inHouse.postChargeUnavailable', 'Posting charges is not available for this stay.');
      case 'collectPayment':
        return this.t('frontOffice.inHouse.paymentUnavailable', 'Payment collection is not available for this stay.');
      case 'roomMove':
        return this.t('frontOffice.inHouse.roomMoveUnavailable', 'Room move is not available for this stay.');
      case 'extendStay':
        return this.t('frontOffice.inHouse.extendStayNeedsWorkflow', 'Extend stay requires backend apply workflow before it can be completed.');
      case 'checkout':
        return this.t('frontOffice.inHouse.checkoutUnavailable', 'Checkout is not available for this stay.');
      case 'printRegistration':
        return '';
    }
  }

  actionLabel(action: InHouseAction) {
    switch (action) {
      case 'viewFolio':
        return this.t('frontOffice.inHouse.viewFolio', 'View Folio');
      case 'postCharge':
        return this.t('frontOffice.inHouse.postCharge', 'Post Charge');
      case 'collectPayment':
        return this.t('frontOffice.inHouse.collectPayment', 'Collect Payment');
      case 'roomMove':
        return this.t('frontOffice.common.roomMove', 'Room Move');
      case 'extendStay':
        return this.t('frontOffice.inHouse.extendStay', 'Extend Stay');
      case 'checkout':
        return this.t('frontOffice.common.checkout', 'Checkout');
      case 'printRegistration':
        return this.t('frontOffice.walkIn.printRegistrationCard', 'Print Registration Card');
    }
  }

  actionContinueLabel(action: InHouseAction) {
    switch (action) {
      case 'postCharge':
        return this.t('frontOffice.inHouse.continueToPostCharge', 'Continue to Post Charge');
      case 'collectPayment':
        return this.t('frontOffice.inHouse.continueToPayment', 'Continue to Payment');
      case 'checkout':
        return this.t('frontOffice.inHouse.reviewCheckout', 'Review Checkout');
      case 'extendStay':
        return this.t('frontOffice.inHouse.extendStay', 'Extend Stay');
      case 'viewFolio':
      case 'roomMove':
      case 'printRegistration':
        return this.actionLabel(action);
    }
  }

  openActionModal(guest: InHouseGuest, action: InHouseAction) {
    this.actionGuest = guest;
    this.activeAction = action;
    this.actionAmount = action === 'collectPayment' ? Math.max(0, this.balanceAmount(guest)) : 0;
    this.actionRemarks = '';
    this.extendCheckoutDate = nextDateIso(guest.checkoutDate);
    this.extendAvailabilityChecked = false;
  }

  closeActionModal() {
    this.activeAction = null;
    this.actionGuest = null;
    this.actionAmount = 0;
    this.actionRemarks = '';
    this.extendCheckoutDate = '';
    this.extendAvailabilityChecked = false;
  }

  continueAction() {
    if (!this.actionGuest || !this.activeAction || !this.canContinueAction()) return;
    const guest = this.actionGuest;
    const action = this.activeAction;
    const actionAmount = Number(this.actionAmount || 0);
    const actionRemarks = this.actionRemarks.trim();
    this.closeActionModal();

    switch (action) {
      case 'postCharge':
        this.postCharge(guest, actionAmount, actionRemarks);
        return;
      case 'collectPayment':
        this.collectPayment(guest, actionAmount);
        return;
      case 'checkout':
        this.checkout(guest);
        return;
      case 'extendStay':
        this.successMessage = this.t('frontOffice.inHouse.extendStayNeedsWorkflow', 'Extend stay availability is checked; backend apply workflow is not enabled yet.');
        return;
      case 'viewFolio':
      case 'roomMove':
      case 'printRegistration':
        this.runAction(guest, action);
        return;
    }
  }

  canContinueAction() {
    if (!this.actionGuest || !this.activeAction) return false;
    if (this.activeAction === 'collectPayment') return this.actionAmount > 0;
    if (this.activeAction === 'postCharge') return this.actionAmount > 0;
    if (this.activeAction === 'extendStay') return this.extendAvailabilityChecked && !!this.extendCheckoutDate;
    return true;
  }

  checkExtendStayAvailability() {
    this.extendAvailabilityChecked = !!this.extendCheckoutDate;
  }

  extendStayMessage() {
    if (!this.extendCheckoutDate) return this.t('frontOffice.inHouse.selectCheckoutDate', 'Select checkout date.');
    if (!this.extendAvailabilityChecked) return this.t('frontOffice.inHouse.availabilityNotChecked', 'Not checked');
    return this.t('frontOffice.inHouse.availabilityReviewPassed', 'Ready for backend availability apply workflow');
  }

  collectPayment(guest: InHouseGuest, amount = this.balanceAmount(guest)) {
    if (!guest.canCollectPayment) return;
    const paymentAmount = Number(amount || 0);
    this.router.navigate(['/admin/front-office/bookings', guest.bookingId, 'payment'], {
      queryParams: Number.isFinite(paymentAmount) && paymentAmount > 0 ? { amount: paymentAmount } : undefined,
    });
  }

  moveRoom(guest: InHouseGuest) {
    if (!guest.canRoomMove) return;
    this.router.navigate(['/admin/front-office/room-move'], { queryParams: { bookingId: guest.bookingId } });
  }

  viewFolio(guest: InHouseGuest) {
    if (guest.canViewFolio === false) return;
    this.router.navigate(['/admin/billing/folios', guest.bookingId]);
  }

  postCharge(guest: InHouseGuest, amount = 0, remarks = '') {
    if (guest.canPostCharge === false) return;
    const unitAmount = Number(amount || 0);
    const queryParams: Record<string, string | number> = { bookingId: guest.bookingId };
    if (Number.isFinite(unitAmount) && unitAmount > 0) {
      queryParams['unitAmount'] = unitAmount;
    }
    if (remarks) {
      queryParams['remarks'] = remarks;
      queryParams['description'] = remarks;
    } else if (Number.isFinite(unitAmount) && unitAmount > 0) {
      queryParams['description'] = this.t('frontOffice.inHouse.inHouseGuestCharge', 'In-house guest charge');
    }
    this.router.navigate(['/admin/billing/post-charges'], { queryParams });
  }

  checkout(guest: InHouseGuest) {
    if (!guest.canCheckout) return;
    this.router.navigate(['/admin/front-office/bookings', guest.bookingId, 'checkout']);
  }

  openRegistrationCard(guest: InHouseGuest) {
    this.checkInService.registrationCard(guest.bookingId).subscribe({
      next: card => {
        this.registrationCard = card;
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.inHouse.registrationCardFailed', 'Unable to load registration card.');
      },
    });
  }

  closeRegistrationCard() {
    this.registrationCard = null;
    document.body.classList.remove(REGISTRATION_CARD_PRINT_MODE);
  }

  printRegistrationCard() {
    if (!this.registrationCard) return;
    document.body.classList.add(REGISTRATION_CARD_PRINT_MODE);
    const cleanup = () => document.body.classList.remove(REGISTRATION_CARD_PRINT_MODE);
    window.addEventListener('afterprint', cleanup, { once: true });
    window.print();
    window.setTimeout(cleanup, 120000);
  }

  attentionChips(guest: InHouseGuest) {
    const chips: string[] = [];
    if (this.hasBalanceDue(guest)) chips.push(this.t('frontOffice.inHouse.balanceDue', 'Balance Due'));
    if (this.isCheckoutToday(guest)) chips.push(this.t('frontOffice.inHouse.checkoutToday', 'Checkout Today'));
    if (guest.canRoomMove) chips.push(this.t('frontOffice.common.roomMove', 'Room Move'));
    if (!chips.length) chips.push(this.t('frontOffice.inHouse.inHouse', 'In-house'));
    return chips;
  }

  hasBalanceDue(guest: InHouseGuest) {
    return this.balanceAmount(guest) > 0;
  }

  balanceAmount(guest: InHouseGuest) {
    return Number(guest.folioBalanceAmount ?? guest.balanceAmount ?? 0);
  }

  isCheckoutToday(guest: InHouseGuest) {
    return dateKey(guest.checkoutDate) === dateKey(new Date().toISOString());
  }

  paymentTone(guest: InHouseGuest) {
    if (this.hasBalanceDue(guest)) return 'danger';
    const status = normalizeStatus(guest.paymentStatus);
    if (status === 'paid') return 'good';
    if (status === 'partiallypaid') return 'warn';
    return 'neutral';
  }

  stayNightsText(guest: InHouseGuest) {
    const nights = Number(guest.nights || 0);
    return nights === 1
      ? this.t('frontOffice.inHouse.oneNight', '1 night')
      : this.t('frontOffice.inHouse.nightsCount', `${nights} nights`);
  }

  nightsRemainingText(guest: InHouseGuest) {
    const remaining = Math.max(0, daysBetween(new Date(), new Date(guest.checkoutDate)));
    if (remaining === 0) return this.t('frontOffice.inHouse.checkoutToday', 'Checkout Today');
    if (remaining === 1) return this.t('frontOffice.inHouse.oneNightRemaining', '1 night remaining');
    return this.t('frontOffice.inHouse.nightsRemainingCount', `${remaining} nights remaining`);
  }

  label(value?: string | null) {
    if (!value) {
      return '--';
    }

    return this.translations.translateOrDefault(`status.payment.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  toggleRibbon() {
    this.ribbonCollapsed = !this.ribbonCollapsed;
  }

  isFrontOfficeTabActive(tab: 'bookings' | 'planner' | 'arrivals' | 'in-house' | 'departures' | 'room-assignment' | 'walk-in') {
    return tab === 'in-house';
  }

  goBookings() {
    this.router.navigate(['/admin/front-office/bookings'], { queryParams: this.currentHotelQueryParams() });
  }

  goPlanner() {
    const queryParams: Record<string, string> = {};
    if (this.hotelId) queryParams['hotelId'] = this.hotelId;
    if (this.date) queryParams['date'] = this.date;
    this.router.navigate(['/admin/front-office/bookings/planner'], {
      queryParams: Object.keys(queryParams).length ? queryParams : undefined,
    });
  }

  goArrivals() {
    this.router.navigate(['/admin/front-office/arrivals'], { queryParams: this.currentHotelQueryParams() });
  }

  goInHouse() {}

  goDepartures() {
    this.router.navigate(['/admin/front-office/departures'], { queryParams: this.currentHotelQueryParams() });
  }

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
          route: '/admin/front-office/in-house-guests',
          queryParams,
        },
      },
    });
  }

  viewSelectedGuestFolio() {
    if (!this.selectedGuest) return;
    this.viewFolio(this.selectedGuest);
  }

  collectSelectedGuestPayment() {
    if (!this.selectedGuest) return;
    this.collectPayment(this.selectedGuest);
  }

  postChargeSelectedGuest() {
    if (!this.selectedGuest) return;
    this.postCharge(this.selectedGuest);
  }

  moveSelectedGuestRoom() {
    if (!this.selectedGuest) return;
    this.moveRoom(this.selectedGuest);
  }

  checkoutSelectedGuest() {
    if (!this.selectedGuest) return;
    this.checkout(this.selectedGuest);
  }

  openSelectedRegistrationCard() {
    if (!this.selectedGuest) return;
    this.openRegistrationCard(this.selectedGuest);
  }

  private registerShellFilters() {
    const config = this.inHouseShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private inHouseShellFilterConfig(): ShellTopFilterConfig {
    const defaultHotelId = this.hotels[0]?.id ?? '';
    return {
      screenId: 'front-office-in-house',
      title: this.t('frontOffice.inHouse.title', 'In-house Guests'),
      summaryText: this.t('frontOffice.inHouse.filterSummary', 'Hotel, date, payment, room, floor, attention, and search'),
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
          id: 'date',
          label: this.t('frontOffice.common.date', 'Date'),
          type: 'date',
          defaultValue: new Date().toISOString().slice(0, 10),
          countAsActive: false,
        },
        {
          id: 'paymentStatus',
          label: this.t('frontOffice.common.payment', 'Payment'),
          type: 'select',
          defaultValue: '',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            { label: this.t('status.payment.paid', 'Paid'), value: 'Paid' },
            { label: this.t('status.payment.partiallyPaid', 'Partially Paid'), value: 'PartiallyPaid' },
            { label: this.t('status.payment.unpaid', 'Unpaid'), value: 'Unpaid' },
          ],
        },
        {
          id: 'roomTypeFilter',
          label: this.t('master.roomType', 'Room Type'),
          type: 'select',
          defaultValue: '',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            ...this.roomTypeOptions().map(roomType => ({ label: roomType, value: roomType })),
          ],
        },
        {
          id: 'floorFilter',
          label: this.t('frontOffice.roomMove.currentFloor', 'Floor'),
          type: 'select',
          defaultValue: '',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            ...this.floorOptions().map(floor => ({ label: floor, value: floor })),
          ],
        },
        {
          id: 'attentionFilter',
          label: this.t('frontOffice.inHouse.attention', 'Attention'),
          type: 'select',
          defaultValue: '',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            { label: this.t('frontOffice.inHouse.balanceDue', 'Balance Due'), value: 'balanceDue' },
            { label: this.t('frontOffice.inHouse.checkoutToday', 'Checkout Today'), value: 'checkoutToday' },
            { label: this.t('frontOffice.common.roomMove', 'Room Move'), value: 'roomMove' },
          ],
        },
        {
          id: 'search',
          label: this.t('common.search', 'Search'),
          type: 'search',
          placeholder: this.t('frontOffice.common.searchBookingGuestMobile', 'Booking, guest, mobile'),
          defaultValue: '',
          width: 'lg',
        },
      ],
      values: {
        hotelId: this.hotelId,
        date: this.date,
        paymentStatus: this.paymentStatus,
        roomTypeFilter: this.roomTypeFilter,
        floorFilter: this.floorFilter,
        attentionFilter: this.attentionFilter,
        search: this.search,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues) {
    const nextHotelId = values['hotelId'] || this.hotels[0]?.id || '';
    const nextDate = values['date'] || new Date().toISOString().slice(0, 10);
    const nextPaymentStatus = values['paymentStatus'] || '';
    const nextRoomTypeFilter = values['roomTypeFilter'] || '';
    const nextFloorFilter = values['floorFilter'] || '';
    const nextAttentionFilter = (values['attentionFilter'] as AttentionFilter | '') || '';
    const nextSearch = values['search'] || '';
    const requiresReload =
      nextHotelId !== this.hotelId
      || nextDate !== this.date
      || nextPaymentStatus !== this.paymentStatus
      || nextSearch !== this.search;

    this.hotelId = nextHotelId;
    this.date = nextDate;
    this.paymentStatus = nextPaymentStatus;
    this.roomTypeFilter = nextRoomTypeFilter;
    this.floorFilter = nextFloorFilter;
    this.attentionFilter = nextAttentionFilter;
    this.search = nextSearch;
    this.page = 1;

    if (this.selectedGuest && !this.visibleGuests().some(guest => guest.bookingId === this.selectedGuest?.bookingId)) {
      this.closeStayDrawer();
    }

    if (requiresReload) {
      this.loadGuests();
      return;
    }

    this.registerShellFilters();
  }

  private syncSelectedGuest() {
    if (!this.selectedGuest) return;
    this.selectedGuest = this.guests.find(guest => guest.bookingId === this.selectedGuest?.bookingId) ?? this.selectedGuest;
  }

  private currentHotelQueryParams() {
    return this.hotelId ? { hotelId: this.hotelId } : undefined;
  }
}

function enumKey(value: string) {
  const normalized = value.charAt(0).toLowerCase() + value.slice(1);
  return normalized.replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase());
}

function splitList(value?: string | null) {
  return (value || '')
    .split(',')
    .map(item => item.trim())
    .filter(Boolean);
}

function uniqueValues(values: string[]) {
  return [...new Set(values)].sort((left, right) => left.localeCompare(right));
}

function hasToken(value: string | null | undefined, token: string) {
  return splitList(value).some(item => item === token);
}

function normalizeStatus(value?: string | null) {
  return (value || '').toLowerCase().replace(/[^a-z0-9]/g, '');
}

function dateKey(value: string) {
  return new Date(value).toISOString().slice(0, 10);
}

function daysBetween(start: Date, end: Date) {
  const startUtc = Date.UTC(start.getFullYear(), start.getMonth(), start.getDate());
  const endUtc = Date.UTC(end.getFullYear(), end.getMonth(), end.getDate());
  return Math.ceil((endUtc - startUtc) / 86400000);
}

function nextDateIso(value: string) {
  const date = new Date(value);
  date.setDate(date.getDate() + 1);
  return date.toISOString().slice(0, 10);
}
