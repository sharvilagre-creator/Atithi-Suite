import { CommonModule } from '@angular/common';
import { Component, DestroyRef, ElementRef, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { InHouseGuest, RegistrationCard } from '../../core/models/check-in.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { CheckInService } from '../../core/services/check-in.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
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
import { RegistrationCardDialogComponent } from './registration-card-dialog.component';

type InHouseAction = 'viewFolio' | 'postCharge' | 'collectPayment' | 'roomMove' | 'extendStay' | 'checkout' | 'printRegistration';
type AttentionFilter = '' | 'balanceDue' | 'checkoutToday' | 'roomMove';
const REGISTRATION_CARD_PRINT_MODE = 'registration-card-print-mode';

@Component({
  selector: 'app-in-house-guests-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RegistrationCardDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="ops-page pms-page" [style.--in-house-ribbon-height.px]="ribbonCollapsed ? 54 : 104">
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
              class="ribbon-command ribbon-command-wide"
              [attr.aria-label]="t('frontOffice.inHouse.extendStay', 'Extend Stay')"
              (click)="extendStaySelectedGuest()"
              [disabled]="!selectedGuest"
            >
              <span class="ribbon-icon ribbon-icon-extend-stay" aria-hidden="true">
                <svg viewBox="0 0 32 32">
                  <path class="icon-fill" d="M7 8h18v17H7z"></path>
                  <path d="M9 6v5"></path>
                  <path d="M23 6v5"></path>
                  <path d="M7 11h18"></path>
                  <path d="M7 8h18v17H7z"></path>
                  <path d="M12 16h8"></path>
                  <path d="M16 12v8"></path>
                  <path class="icon-accent" d="M22 22h5"></path>
                </svg>
              </span>
              <span class="ribbon-label">{{ t('frontOffice.inHouse.extendStay', 'Extend Stay') }}</span>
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
              </tr>
            </thead>
            <tbody>
              @if (loading) {
                <tr class="status-row">
                  <td colspan="7">
                    <app-pms-screen-loader mode="inline" [message]="t('frontOffice.inHouse.loading', 'Loading in-house guests...')" [subtext]="''"></app-pms-screen-loader>
                  </td>
                </tr>
              } @else if (guests.length === 0) {
                <tr class="status-row">
                  <td colspan="7">{{ t('frontOffice.inHouse.emptyMessage', 'Checked-in bookings for the selected hotel and date will appear here.') }}</td>
                </tr>
              } @else if (visibleGuests().length === 0) {
                <tr class="status-row">
                  <td colspan="7">{{ t('frontOffice.inHouse.noFilterMatchesMessage', 'Clear a room, floor, payment, or attention filter to widen the list.') }}</td>
                </tr>
              } @else {
                @for (guest of visibleGuests(); track guest.bookingId) {
                  <tr
                    tabindex="0"
                    [class.selected]="selectedGuest?.bookingId === guest.bookingId"
                    [attr.aria-selected]="selectedGuest?.bookingId === guest.bookingId ? 'true' : 'false'"
                    (click)="selectGuest(guest)"
                    (dblclick)="openStayDrawer(guest)"
                    (keydown.enter)="openStayDrawer(guest); $event.preventDefault()"
                    (keydown.space)="selectGuest(guest); $event.preventDefault()"
                  >
                    <td [title]="guest.guestName">
                      <button type="button" class="row-link" (click)="openStayDrawer(guest, $event)">{{ guest.guestName }}</button>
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

      @if (drawerGuest; as guest) {
        <section class="drawer-backdrop" role="presentation" (click)="closeStayDrawer()"></section>
        <aside class="stay-drawer" role="dialog" aria-modal="true" [attr.aria-label]="t('frontOffice.inHouse.stayDetails', 'Stay details')" (click)="$event.stopPropagation()">
          <header class="drawer-header">
            <div>
              <span>{{ guest.bookingNumber }}</span>
              <h2>{{ guest.guestName }}</h2>
              <p>{{ guest.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</p>
            </div>
            <button type="button" class="drawer-close" [attr.aria-label]="t('common.close', 'Close')" (click)="closeStayDrawer()">x</button>
          </header>

          <section class="drawer-body">
            <section class="drawer-section">
              <h3>{{ t('frontOffice.inHouse.staySnapshot', 'Stay Snapshot') }}</h3>
              <dl class="detail-grid">
                <div><dt>{{ t('frontOffice.common.room', 'Room') }}</dt><dd>{{ guest.roomNumbers || '--' }}</dd></div>
                <div><dt>{{ t('master.roomType', 'Room Type') }}</dt><dd>{{ guest.roomTypeNames || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.roomMove.currentFloor', 'Floor') }}</dt><dd>{{ guest.floorNames || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ guest.actualCheckInOnUtc | date: 'short' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ guest.checkoutDate | date: 'mediumDate' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ stayNightsText(guest) }}</dd></div>
                <div><dt>{{ t('frontOffice.inHouse.nightsRemaining', 'Nights Remaining') }}</dt><dd>{{ nightsRemainingText(guest) }}</dd></div>
                <div><dt>{{ t('frontOffice.inHouse.roomStatus', 'Room Status') }}</dt><dd><span class="status-chip good">{{ t('frontOffice.inHouse.occupied', 'Occupied') }}</span></dd></div>
                <div><dt>{{ t('frontOffice.inHouse.housekeeping', 'Housekeeping') }}</dt><dd>--</dd></div>
              </dl>
            </section>

            <section class="drawer-section">
              <h3>{{ t('frontOffice.common.payment', 'Payment') }}</h3>
              <div class="amount-grid">
                <div><span>{{ t('frontOffice.common.payment', 'Payment') }}</span><strong>{{ label(guest.paymentStatus) }}</strong></div>
                <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong [class.amount-due]="hasBalanceDue(guest)">{{ balanceAmount(guest) | currency: 'INR' }}</strong></div>
                <div><span>{{ t('frontOffice.inHouse.folioBalance', 'Folio Balance') }}</span><strong>{{ (guest.folioBalanceAmount ?? guest.balanceAmount) | currency: 'INR' }}</strong></div>
              </div>
            </section>

            <section class="drawer-section">
              <h3>{{ t('housekeeping.attention', 'Attention') }}</h3>
              <div class="attention-chips large">
                @for (chip of attentionChips(guest); track chip) {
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
                <div><strong>{{ t('frontOffice.common.checkIn', 'Check-in') }}</strong><span>{{ guest.actualCheckInOnUtc | date: 'short' }}</span></div>
                @if (hasBalanceDue(guest)) {
                  <div><strong>{{ t('frontOffice.inHouse.balanceDue', 'Balance Due') }}</strong><span>{{ balanceAmount(guest) | currency: 'INR' }}</span></div>
                }
                @if (isCheckoutToday(guest)) {
                  <div><strong>{{ t('frontOffice.inHouse.checkoutToday', 'Checkout Today') }}</strong><span>{{ guest.checkoutDate | date: 'mediumDate' }}</span></div>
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
  styleUrls: [
    './in-house-guests-page.styles-1.css',
    './in-house-guests-page.styles-2.css'
  ],
})
export class InHouseGuestsPageComponent implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  private readonly checkInService = inject(CheckInService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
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
  drawerGuest: InHouseGuest | null = null;
  activeAction: InHouseAction | null = null;
  actionGuest: InHouseGuest | null = null;
  actionAmount = 0;
  actionRemarks = '';
  extendCheckoutDate = '';
  extendAvailabilityChecked = false;
  registrationCard: RegistrationCard | null = null;
  ribbonCollapsed = false;
  private unregisterShellFilters: (() => void) | null = null;

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () =>
        buildFrontOfficeShellTabs({
          activeTab: 'in-house',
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
      this.clearSelection();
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
        this.syncSelectionState();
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
      this.clearSelection();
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

  selectGuest(guest: InHouseGuest, event?: Event) {
    event?.stopPropagation();
    this.selectedGuest = guest;
  }

  openStayDrawer(guest: InHouseGuest, event?: Event) {
    event?.stopPropagation();
    this.selectedGuest = guest;
    this.drawerGuest = guest;
  }

  closeStayDrawer() {
    this.drawerGuest = null;
  }

  runAction(guest: InHouseGuest, action: InHouseAction, event?: Event) {
    event?.stopPropagation();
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
        return true;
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

  extendStaySelectedGuest() {
    if (!this.selectedGuest) return;
    this.runAction(this.selectedGuest, 'extendStay');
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
      this.clearSelection();
    }

    if (requiresReload) {
      this.loadGuests();
      return;
    }

    this.registerShellFilters();
  }

  private syncSelectionState() {
    this.selectedGuest = this.findGuestByBookingId(this.selectedGuest?.bookingId);
    this.drawerGuest = this.findGuestByBookingId(this.drawerGuest?.bookingId);

    if (this.drawerGuest && !this.selectedGuest) {
      this.selectedGuest = this.drawerGuest;
    }
  }

  private clearSelection() {
    this.selectedGuest = null;
    this.drawerGuest = null;
  }

  private findGuestByBookingId(bookingId?: string | null) {
    if (!bookingId) {
      return null;
    }

    return this.guests.find(guest => guest.bookingId === bookingId) ?? null;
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
