import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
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
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { RegistrationCardDialogComponent } from './registration-card-dialog.component';

type InHouseAction = 'viewFolio' | 'postCharge' | 'collectPayment' | 'roomMove' | 'extendStay' | 'checkout' | 'printRegistration';
type AttentionFilter = '' | 'balanceDue' | 'checkoutToday' | 'roomMove';
const REGISTRATION_CARD_PRINT_MODE = 'registration-card-print-mode';

@Component({
  selector: 'app-in-house-guests-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, RegistrationCardDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="ops-page">
      <header class="ops-header">
        <div class="ops-heading">
          <h1>{{ t('frontOffice.inHouse.title', 'In-house Guests') }}</h1>
          <p>{{ headerSummary() }}</p>
        </div>
        <div class="ops-counts">
          <div>
            <span>{{ t('frontOffice.common.visible', 'Visible') }}</span>
            <strong>{{ visibleGuests().length }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.total', 'Total') }}</span>
            <strong>{{ totalCount }}</strong>
          </div>
        </div>
      </header>

      @if (errorMessage) {
        <div class="error-banner">{{ errorMessage }}</div>
      }
      @if (successMessage) {
        <div class="success-banner">{{ successMessage }}</div>
      }

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('frontOffice.inHouse.loading', 'Loading in-house guests...')" [subtext]="''"></app-pms-screen-loader>
      }

      @if (!loading && guests.length === 0) {
        <app-amenity-empty-state
          [title]="t('frontOffice.inHouse.emptyTitle', 'No in-house guests found')"
          [message]="t('frontOffice.inHouse.emptyMessage', 'Checked-in bookings for the selected hotel and date will appear here.')"
        />
      } @else if (!loading && visibleGuests().length === 0) {
        <app-amenity-empty-state
          [title]="t('frontOffice.inHouse.noFilterMatches', 'No guests match the filters')"
          [message]="t('frontOffice.inHouse.noFilterMatchesMessage', 'Clear a room, floor, payment, or attention filter to widen the list.')"
        />
      } @else {
        <section class="attention-strip" aria-label="In-house guest attention summary">
          <button type="button" [class.active]="attentionFilter === 'balanceDue'" (click)="setAttentionFilter('balanceDue')">
            <span>{{ t('frontOffice.inHouse.balanceDue', 'Balance Due') }}</span>
            <strong>{{ balanceDueCount() }}</strong>
          </button>
          <button type="button" [class.active]="attentionFilter === 'checkoutToday'" (click)="setAttentionFilter('checkoutToday')">
            <span>{{ t('frontOffice.inHouse.checkoutToday', 'Checkout Today') }}</span>
            <strong>{{ checkoutTodayCount() }}</strong>
          </button>
          <button type="button" [class.active]="attentionFilter === 'roomMove'" (click)="setAttentionFilter('roomMove')">
            <span>{{ t('frontOffice.common.roomMove', 'Room Move') }}</span>
            <strong>{{ roomMoveCount() }}</strong>
          </button>
        </section>

        <div class="ops-table-wrap">
          <table class="ops-table">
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
              @for (guest of visibleGuests(); track guest.bookingId) {
                <tr
                  tabindex="0"
                  [class.selected-row]="selectedGuest?.bookingId === guest.bookingId"
                  (click)="openStayDrawer(guest)"
                  (keydown.enter)="openStayDrawer(guest)"
                  (keydown.space)="openStayDrawer(guest); $event.preventDefault()"
                >
                  <td>
                    <button type="button" class="row-link" (click)="openStayDrawer(guest); $event.stopPropagation()">{{ guest.guestName }}</button>
                    <span>{{ guest.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</span>
                  </td>
                  <td>
                    <strong>{{ guest.bookingNumber }}</strong>
                    <span>{{ stayNightsText(guest) }}</span>
                  </td>
                  <td>
                    <strong class="room-number">{{ guest.roomNumbers || t('frontOffice.common.notAssigned', 'Not assigned') }}</strong>
                    <span>{{ guest.roomTypeNames || '--' }}</span>
                    <span>{{ guest.floorNames || '--' }}</span>
                  </td>
                  <td>{{ guest.actualCheckInOnUtc | date: 'short' }}</td>
                  <td>
                    {{ guest.checkoutDate | date: 'mediumDate' }}
                    <span>{{ nightsRemainingText(guest) }}</span>
                  </td>
                  <td>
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
    .ops-page { display: grid; gap: 1rem; padding: 1rem; color: #172033; }
    .ops-header { display: flex; flex-wrap: wrap; align-items: flex-start; justify-content: space-between; gap: 1rem; }
    .ops-heading { display: grid; gap: .35rem; min-width: 0; }
    .ops-header h1 { margin: 0; font-size: 1.6rem; }
    .ops-header p { margin: 0; color: #5b6475; }
    .ops-counts { display: grid; grid-template-columns: repeat(2, minmax(8.5rem, 1fr)); gap: .75rem; min-width: min(100%, 19rem); }
    .ops-counts div { border: 1px solid #d9dee8; border-radius: 8px; background: #fff; padding: .7rem .8rem; }
    .ops-counts span { display: block; color: #5b6475; font-size: .78rem; font-weight: 700; }
    .ops-counts strong { display: block; margin-top: .2rem; font-size: 1.15rem; color: #172033; }
    label { display: grid; gap: .25rem; min-width: 12rem; font-size: .82rem; color: #5b6475; }
    input, select, textarea { min-height: 2.25rem; border: 1px solid #cbd3df; border-radius: 6px; padding: .35rem .55rem; color: #172033; background: #fff; }
    textarea { resize: vertical; }
    .filter-actions, .actions-cell, .drawer-actions, .modal-actions { display: flex; flex-wrap: wrap; gap: .5rem; align-items: center; }
    button { min-height: 2.25rem; border-radius: 6px; border: 1px solid #2f5d9f; padding: .35rem .7rem; background: #2f5d9f; color: #fff; font-weight: 700; }
    button:disabled { opacity: .5; cursor: not-allowed; }
    .secondary-btn { background: #fff; color: #2f5d9f; }
    .compact-btn { min-height: 2rem; padding: .25rem .55rem; }
    .icon-btn { width: 2.25rem; padding: .25rem; font-size: 1rem; letter-spacing: 1px; }
    .error-banner { padding: .75rem; border: 1px solid #d9534f; border-radius: 8px; color: #8a1f1b; background: #fff4f3; }
    .success-banner { padding: .75rem; border: 1px solid #3c8c5a; border-radius: 8px; color: #155c32; background: #effaf3; }
    .loading-row { padding: .7rem .8rem; border: 1px solid #d9dee8; border-radius: 8px; background: #fff; color: #5b6475; }
    .attention-strip { display: grid; grid-template-columns: repeat(3, minmax(10rem, 1fr)); gap: .75rem; }
    .attention-strip button { display: flex; justify-content: space-between; align-items: center; min-height: 3.15rem; border-color: #d9dee8; background: #fff; color: #172033; text-align: left; }
    .attention-strip button.active { border-color: #2f5d9f; box-shadow: inset 3px 0 0 #2f5d9f; }
    .attention-strip span { color: #5b6475; font-size: .8rem; }
    .attention-strip strong { font-size: 1.15rem; }
    .ops-table-wrap { overflow: auto; border: 1px solid var(--atithi-list-table-border-color, #b9cfdf); border-top: 2px solid var(--atithi-list-table-accent-color, #0b6fa4); background: var(--atithi-list-table-row-background-color, #fff); }
    .ops-table { width: 100%; border-collapse: collapse; min-width: 70rem; background: var(--atithi-list-table-row-background-color, #fff); color: var(--atithi-list-table-cell-text-color, #0f172a); }
    th, td { padding: .7rem; text-align: left; vertical-align: top; }
    th { border-bottom: 1px solid var(--atithi-list-table-border-color, #b9cfdf); background: var(--atithi-list-table-header-background-color, #edf5fb); color: var(--atithi-list-table-header-text-color, #0b3d63); font-size: .78rem; }
    td { border-bottom: 1px solid var(--atithi-list-table-cell-border-color, #dfeaf3); color: var(--atithi-list-table-cell-text-color, #0f172a); }
    tbody tr:nth-child(even) { background: var(--atithi-list-table-row-alt-background-color, #f8fbfe); }
    tbody tr { cursor: pointer; }
    tbody tr:hover, tbody tr:focus-visible { background: var(--atithi-list-table-row-hover-background-color, #edf7fc); outline: 0; }
    tbody tr.selected-row { background: #edf7fc; box-shadow: inset 3px 0 0 #2f5d9f; }
    td span { display: block; margin-top: .2rem; color: #5b6475; font-size: .82rem; }
    .row-link { display: inline; min-height: auto; border: 0; padding: 0; background: transparent; color: #172033; font-weight: 800; text-align: left; }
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
    .more-actions { position: relative; }
    .more-actions-menu { position: absolute; right: 0; top: calc(100% + .35rem); z-index: 20; display: grid; gap: .25rem; min-width: 12.5rem; border: 1px solid #cbd3df; border-radius: 8px; background: #fff; padding: .35rem; box-shadow: 0 16px 34px rgba(15, 23, 42, .18); }
    .more-actions-menu button { justify-content: flex-start; width: 100%; border-color: transparent; background: #fff; color: #172033; text-align: left; }
    .more-actions-menu button:hover:not(:disabled) { border-color: #d9dee8; background: #f4f8fc; }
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
      .ops-page { padding: .75rem; }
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
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  readonly moreActions: InHouseAction[] = ['viewFolio', 'postCharge', 'collectPayment', 'roomMove', 'extendStay', 'checkout', 'printRegistration'];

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
  private unregisterShellFilters: (() => void) | null = null;

  ngOnInit() {
    this.registerShellFilters();
    this.rateInventory.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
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

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadGuests();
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

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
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
