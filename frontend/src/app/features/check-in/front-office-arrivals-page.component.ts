import { CommonModule } from '@angular/common';
import { Component, DestroyRef, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type {
  ArrivalBooking,
  AssignableRoom,
  BookingRoomLineAssignment,
  CheckInResponse,
  RoomAssignmentOptions,
} from '../../core/models/check-in.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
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
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent } from '../amenities-master/shared/amenity-pager.component';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';

type ArrivalMode = 'check-in' | 'assignment';

type AssignmentAttentionState = {
  blockedRoomTypes: number;
  noInventoryRoomTypes: number;
  overrideUsed: boolean;
};

@Component({
  selector: 'app-front-office-arrivals-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, CollectPaymentDialogComponent, PaymentReceiptDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="ops-page pms-page">
      <section
        id="arrivals-ribbon"
        class="booking-ribbon arrivals-ribbon pms-command-ribbon"
        [class.booking-ribbon--collapsed]="ribbonCollapsed"
        [attr.aria-label]="mode === 'assignment' ? t('frontOffice.arrivals.assignmentRibbonCommands', 'Room assignment commands') : t('frontOffice.arrivals.ribbonCommands', 'Arrival operations')"
      >
        <section class="ribbon-inner">
          <section class="ribbon-group ribbon-group-screen">
            <button
              type="button"
              class="ribbon-command ribbon-command--secondary"
              [attr.aria-label]="t('frontOffice.common.refresh', 'Refresh')"
              (click)="loadArrivals()"
              [disabled]="loading || actionLoading"
            >
              <span class="ribbon-icon ribbon-icon-refresh" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/refresh_data.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ t('frontOffice.common.refresh', 'Refresh') }}</span>
            </button>
            <span class="ribbon-group-title">{{ pageTitle() }}</span>
          </section>

          @if (mode === 'check-in') {
            <section class="ribbon-group ribbon-group-payments">
              <button
                type="button"
                class="ribbon-command ribbon-command-wide ribbon-command--accent"
                [attr.aria-label]="t('frontOffice.arrivals.collectBalance', 'Collect Balance')"
                (click)="collectBalance()"
                [disabled]="!selectedBooking || !hasPendingBalance() || actionLoading"
              >
                <span class="ribbon-icon ribbon-icon-payment" aria-hidden="true">
                  <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/payment-options.svg" alt="" />
                </span>
                <span class="ribbon-label">{{ t('frontOffice.arrivals.collectBalance', 'Collect Balance') }}</span>
              </button>
              <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.payments', 'Payments') }}</span>
            </section>
          } @else {
            <section class="ribbon-group ribbon-group-readiness">
              <button
                type="button"
                class="ribbon-command ribbon-command-wide"
                [class.is-active]="overrideHousekeeping"
                [attr.aria-pressed]="overrideHousekeeping"
                [attr.aria-label]="overrideHousekeeping ? t('frontOffice.arrivals.disableHousekeepingOverride', 'Disable housekeeping override') : t('frontOffice.arrivals.overrideHousekeeping', 'Override housekeeping')"
                (click)="toggleOverrideHousekeeping()"
              >
                <span class="ribbon-icon ribbon-icon-override" aria-hidden="true">
                  <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/audit.svg" alt="" />
                </span>
                <span class="ribbon-label">{{ overrideHousekeeping ? t('frontOffice.arrivals.overrideEnabled', 'Override On') : t('frontOffice.arrivals.overrideHousekeeping', 'Override HK') }}</span>
              </button>
              <button
                type="button"
                class="ribbon-command ribbon-command--secondary"
                [attr.aria-label]="t('frontOffice.arrivals.resetSelection', 'Reset Selection')"
                (click)="clearAssignmentSelection()"
                [disabled]="!canResetAssignmentSelection()"
              >
                <span class="ribbon-icon ribbon-icon-reset" aria-hidden="true">
                  <img src="/assets/hotelerp/shell%20tabs%20icon/close.svg" alt="" />
                </span>
                <span class="ribbon-label">{{ t('frontOffice.arrivals.resetSelection', 'Reset Selection') }}</span>
              </button>
              <span class="ribbon-group-title">{{ t('frontOffice.arrivals.readiness', 'Readiness') }}</span>
            </section>
          }

          <section class="ribbon-group ribbon-group-operations">
            <button
              type="button"
              class="ribbon-command ribbon-command--primary"
              [attr.aria-label]="primaryRibbonCommandLabel()"
              (click)="assignRoom()"
              [disabled]="!canAssignRoom() || actionLoading"
            >
              <span class="ribbon-icon ribbon-icon-assignment" aria-hidden="true">
                <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/calendar-check.svg" alt="" />
              </span>
              <span class="ribbon-label">{{ primaryRibbonCommandLabel() }}</span>
            </button>
            @if (mode === 'check-in') {
              <button
                type="button"
                class="ribbon-command ribbon-command-wide ribbon-command--success"
                [attr.aria-label]="t('frontOffice.arrivals.completeCheckIn', 'Complete Check-in')"
                (click)="completeCheckIn()"
                [disabled]="!canCheckIn() || actionLoading"
              >
                <span class="ribbon-icon ribbon-icon-checkin" aria-hidden="true">
                  <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/check-in.svg" alt="" />
                </span>
                <span class="ribbon-label">{{ t('frontOffice.arrivals.completeCheckIn', 'Complete Check-in') }}</span>
              </button>
            }
            <span class="ribbon-group-title">{{ mode === 'assignment' ? t('frontOffice.common.roomAssignment', 'Room Assignment') : t('frontOffice.bookingList.group.operations', 'Operations') }}</span>
          </section>
        </section>

        <button
          type="button"
          class="ribbon-toggle"
          [class.ribbon-toggle--collapsed]="ribbonCollapsed"
          [attr.aria-expanded]="!ribbonCollapsed"
          aria-controls="arrivals-ribbon"
          [attr.aria-label]="ribbonCollapsed ? t('frontOffice.bookingList.expandRibbon', 'Expand ribbon') : t('frontOffice.bookingList.collapseRibbon', 'Collapse ribbon')"
          (click)="toggleRibbon()"
        >
          <span></span>
        </button>
      </section>

      <section class="ops-content">
      <header class="ops-header">
        <div class="ops-heading">
          <h1>{{ pageTitle() }}</h1>
          <p>{{ headerSummary() }}</p>
        </div>
        <div class="ops-counts">
          <div>
            <span>{{ t('frontOffice.common.visible', 'Visible') }}</span>
            <strong>{{ arrivals.length }}</strong>
          </div>
          <div>
            <span>{{ secondaryCountLabel() }}</span>
            <strong>{{ secondaryCountValue() }}</strong>
          </div>
        </div>
      </header>

      @if (errorMessage) {
        <section class="ops-alert error">{{ errorMessage }}</section>
      }
      @if (successMessage) {
        <section class="ops-alert success">{{ successMessage }}</section>
      }

      <section class="ops-workspace">
        <section class="arrival-list">
          <div class="panel-title">
            <div class="panel-heading-stack">
              <h2>{{ mode === 'assignment' ? t('frontOffice.arrivals.assignmentQueue', 'Room Assignment Queue') : t('frontOffice.arrivals.expectedArrivals', 'Expected Arrivals') }}</h2>
              @if (mode === 'assignment') {
                <span class="assignment-priority-hint">{{ t('frontOffice.arrivals.assignmentPriorityHint', 'Unassigned first, then partial, then fully assigned') }}</span>
              }
            </div>
            <span>{{ filters.date }}</span>
          </div>

          @if (loading) {
            <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
          } @else if (!arrivals.length) {
            <app-amenity-empty-state
              [title]="t('frontOffice.bookingList.emptyTitle', 'No bookings found')"
              [message]="t('frontOffice.arrivals.emptyMessage', 'Try another hotel, date, status, or search value.')"
            ></app-amenity-empty-state>
          } @else {
            @if (mode === 'assignment') {
              <section class="assignment-summary-strip" [attr.aria-label]="t('frontOffice.arrivals.assignmentSummaryStrip', 'Assignment summary')">
                <div>
                  <span>{{ t('frontOffice.arrivals.pendingRooms', 'Pending Rooms') }}</span>
                  <strong>{{ pendingRoomCount() }}</strong>
                </div>
                <div>
                  <span>{{ t('frontOffice.arrivals.partiallyAssigned', 'Partially Assigned') }}</span>
                  <strong>{{ partiallyAssignedCount() }}</strong>
                </div>
                <div>
                  <span>{{ t('frontOffice.arrivals.fullyAssigned', 'Fully Assigned') }}</span>
                  <strong>{{ fullyAssignedCount() }}</strong>
                </div>
              </section>
            }
            <div class="arrival-table-wrap">
              <table class="arrival-table">
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.common.booking', 'Booking') }}</th>
                    <th>{{ t('frontOffice.common.guest', 'Guest') }}</th>
                    <th>{{ t('frontOffice.common.stay', 'Stay') }}</th>
                    <th>{{ mode === 'assignment' ? t('frontOffice.arrivals.roomMix', 'Room Mix') : t('frontOffice.common.rooms', 'Rooms') }}</th>
                    <th>{{ mode === 'assignment' ? t('frontOffice.arrivals.assignmentProgress', 'Assignment Progress') : t('frontOffice.common.balance', 'Balance') }}</th>
                    <th>{{ mode === 'assignment' ? t('frontOffice.arrivals.readiness', 'Readiness') : t('common.status', 'Status') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (booking of arrivals; track booking.bookingId) {
                    <tr
                      [class.selected]="selectedBooking?.bookingId === booking.bookingId"
                      [class.needs-attention]="mode === 'assignment' && hasAssignmentAttention(booking)"
                      [attr.title]="mode === 'assignment' && hasAssignmentAttention(booking) ? assignmentAttentionSummary(booking) : null"
                      (click)="selectBooking(booking)"
                    >
                      <td [attr.data-label]="t('frontOffice.common.booking', 'Booking')">
                        <strong>{{ booking.bookingNumber }}</strong>
                        <span>{{ booking.hotelName }}</span>
                      </td>
                      <td [attr.data-label]="t('frontOffice.common.guest', 'Guest')">
                        <strong>{{ booking.primaryGuestName || booking.customerName || '--' }}</strong>
                        <span>{{ booking.primaryGuestMobile || booking.customerMobile || '--' }}</span>
                      </td>
                      <td [attr.data-label]="t('frontOffice.common.stay', 'Stay')">
                        <strong>{{ booking.checkInDate }} {{ t('common.to', 'to') }} {{ booking.checkoutDate }}</strong>
                        <span>{{ booking.nights }} {{ booking.nights === 1 ? t('frontOffice.common.night', 'night') : t('frontOffice.common.nightsLower', 'nights') }}</span>
                        @if (mode === 'assignment' && booking.expectedArrivalTime) {
                          <span>{{ t('frontOffice.arrivals.expectedArrival', 'Expected Arrival') }}: {{ booking.expectedArrivalTime }}</span>
                        }
                      </td>
                      @if (mode === 'assignment') {
                        <td [attr.data-label]="t('frontOffice.arrivals.roomMix', 'Room Mix')">
                          <strong>{{ booking.roomTypeNames || '--' }}</strong>
                          <span>{{ roomCountText(booking.requiredRooms) }}</span>
                          <span>{{ guestMixText(booking) }}</span>
                        </td>
                        <td [attr.data-label]="t('frontOffice.arrivals.assignmentProgress', 'Assignment Progress')">
                          <strong>{{ assignmentProgressLabel(booking) }}</strong>
                          <span>{{ assignmentProgressDetail(booking) }}</span>
                        </td>
                        <td [attr.data-label]="t('frontOffice.arrivals.readiness', 'Readiness')">
                          <span
                            class="status-pill"
                            [class.ready]="assignmentReadinessTone(booking) === 'ready'"
                            [class.partial]="assignmentReadinessTone(booking) === 'partial'"
                            [class.attention]="assignmentReadinessTone(booking) === 'attention'"
                          >
                            {{ assignmentReadinessLabel(booking) }}
                          </span>
                          <span>{{ assignmentStatusDetail(booking) }}</span>
                        </td>
                      } @else {
                        <td [attr.data-label]="t('frontOffice.common.rooms', 'Rooms')">
                          <strong>{{ booking.assignedRooms }}/{{ booking.requiredRooms }}</strong>
                          <span>{{ booking.assignedRoomNumbers || booking.roomTypeNames || '--' }}</span>
                        </td>
                        <td [attr.data-label]="t('frontOffice.common.balance', 'Balance')">{{ money(booking.balanceAmount) }}</td>
                        <td [attr.data-label]="t('common.status', 'Status')"><span class="status-pill" [class.ready]="isReady(booking)">{{ label(booking.bookingStatus) }}</span></td>
                      }
                    </tr>
                  }
                </tbody>
              </table>
              <app-amenity-pager
                [length]="arrivals.length"
                [pageSize]="20"
                [pageSizeOptions]="[20, 50, 100]"
                [enableDomPagination]="true"
                [enableExport]="false"
              />
            </div>
          }
        </section>

        <aside class="assignment-panel">
          @if (!selectedBooking) {
            @if (lastCompletedCheckIn) {
              <section class="completed-checkin-card">
                <strong>{{ t('frontOffice.arrivals.checkInCompletedTitle', 'Check-in completed') }}</strong>
                <span>{{ lastCompletedCheckIn.bookingNumber }} - {{ lastCompletedCheckIn.assignedRoomNumbers || t('frontOffice.common.roomAssigned', 'Room assigned') }}</span>
                <small>{{ t('frontOffice.arrivals.movedToInHouse', 'Booking moved to In-House Guests.') }}</small>
              </section>
            } @else {
              <app-amenity-empty-state
                [title]="t('frontOffice.arrivals.selectBooking', 'Select a booking')"
                [message]="t('frontOffice.arrivals.selectBookingMessage', 'Choose an arrival to review room lines, eligible rooms, and check-in actions.')"
              ></app-amenity-empty-state>
            }
          } @else {
            <div class="assignment-panel-content">
              <div class="booking-summary">
                <div class="panel-title booking-summary-title">
                  <div class="panel-heading-stack">
                    <h2>{{ selectedBooking.bookingNumber }}</h2>
                    @if (mode === 'assignment') {
                      <div class="booking-summary-status-row">
                        <span
                          class="status-pill"
                          [class.ready]="assignmentReadinessTone(selectedBooking) === 'ready'"
                          [class.partial]="assignmentReadinessTone(selectedBooking) === 'partial'"
                          [class.attention]="assignmentReadinessTone(selectedBooking) === 'attention'"
                        >
                          {{ assignmentReadinessLabel(selectedBooking) }}
                        </span>
                        <span class="booking-summary-state">{{ label(selectedBooking.bookingStatus) }}</span>
                      </div>
                    }
                  </div>
                  @if (mode !== 'assignment') {
                    <span>{{ label(selectedBooking.bookingStatus) }}</span>
                  }
                </div>
                @if (mode === 'assignment' && hasAssignmentAttention(selectedBooking)) {
                  <div class="booking-attention-banner">
                    <strong>{{ t('frontOffice.arrivals.assignmentNeedsReview', 'Assignment needs review') }}</strong>
                    <span>{{ assignmentAttentionSummary(selectedBooking) }}</span>
                  </div>
                }

                <dl>
                  <div><dt>{{ t('frontOffice.common.guest', 'Guest') }}</dt><dd>{{ selectedBooking.primaryGuestName || selectedBooking.customerName }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.stay', 'Stay') }}</dt><dd>{{ selectedBooking.checkInDate }} {{ t('common.to', 'to') }} {{ selectedBooking.checkoutDate }}</dd></div>
                  <div><dt>{{ t('master.roomType', 'Room Type') }}</dt><dd>{{ selectedBooking.roomTypeNames }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.assigned', 'Assigned') }}</dt><dd>{{ selectedBooking.assignedRooms }}/{{ selectedBooking.requiredRooms }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(selectedBooking.balanceAmount) }}</dd></div>
                </dl>
              </div>

              @if (optionsLoading) {
                <div class="loading-row compact"><span></span></div>
              } @else if (assignmentOptions) {
                <section class="room-lines">
                  <h3>{{ t('frontOffice.arrivals.bookingRoomLines', 'Booking Room Lines') }}</h3>
                  @for (line of assignmentOptions.roomLines; track line.bookingRoomLineId) {
                    <button
                      type="button"
                      class="line-button"
                      [class.active]="selectedLineId === line.bookingRoomLineId"
                      (click)="selectLine(line)"
                    >
                      <span>
                        <strong>{{ line.roomTypeName }}</strong>
                        {{ line.ratePlanName }}
                      </span>
                      <b>{{ line.assignedRooms }}/{{ line.numberOfRooms }}</b>
                    </button>
                  }
                </section>

                <section class="assigned-rooms">
                  <h3>{{ t('frontOffice.arrivals.assignedRooms', 'Assigned Rooms') }}</h3>
                  @if (!selectedLine()?.assignments?.length) {
                    <p class="muted-text">{{ t('frontOffice.arrivals.noRoomAssigned', 'No physical room assigned for this line.') }}</p>
                  } @else {
                    <div class="assigned-list">
                      @for (assignment of selectedLine()?.assignments || []; track assignment.assignmentId) {
                        <span>{{ assignment.roomNumber }} <small>{{ assignment.floorName || '' }}</small></span>
                      }
                    </div>
                  }
                </section>

                <section class="room-picker">
                  <div class="section-row">
                    <h3>{{ t('frontOffice.arrivals.eligibleRooms', 'Eligible Physical Rooms') }}</h3>
                    <label class="tiny-toggle">
                      <input type="checkbox" [(ngModel)]="overrideHousekeeping" name="overrideHousekeeping" />
                      {{ t('frontOffice.arrivals.overrideHousekeeping', 'Override housekeeping') }}
                    </label>
                  </div>

                  <div class="room-grid">
                    @for (room of roomsForSelectedLine(); track room.roomId) {
                      <button
                        type="button"
                        class="room-tile"
                        [class.active]="selectedRoomId === room.roomId"
                        [class.blocked]="!room.isEligible && !overrideHousekeeping"
                        (click)="selectRoom(room)"
                        [disabled]="!room.isEligible && !overrideHousekeeping"
                        [title]="room.blockedReason || t('frontOffice.arrivals.eligible', 'Eligible')"
                      >
                        <strong>{{ room.roomNumber }}</strong>
                        <span>{{ room.floorName || room.buildingName || room.roomTypeName }}</span>
                        <small>{{ room.occupancyStatus }} / {{ room.housekeepingStatus }}</small>
                      </button>
                    }
                  </div>

                  @if (!roomsForSelectedLine().length) {
                    <p class="muted-text">{{ t('frontOffice.arrivals.noRoomsForType', 'No rooms found for this room type.') }}</p>
                  }
                </section>

                <section class="ops-notes-box">
                  <label>
                    <span>{{ t('master.remarks', 'Remarks') }}</span>
                    <textarea rows="3" [(ngModel)]="remarks" name="remarks" [placeholder]="t('frontOffice.arrivals.notesPlaceholder', 'Assignment or check-in notes')"></textarea>
                  </label>
                </section>
              }
            </div>

            @if (assignmentOptions) {
              <section class="ops-action-box">
                @if (mode === 'check-in' && hasPendingBalance()) {
                  <section class="balance-box">
                    <div class="balance-row">
                      <span>{{ t('frontOffice.common.pendingBalance', 'Pending Balance') }}</span>
                      <strong>{{ money(selectedBooking.balanceAmount) }}</strong>
                    </div>
                    <button type="button" class="secondary-btn" (click)="collectBalance()" [disabled]="actionLoading">
                      {{ t('frontOffice.arrivals.collectBalance', 'Collect Balance') }}
                    </button>
                    <label class="checkbox-row">
                      <input type="checkbox" [(ngModel)]="balanceAllowed" name="balanceAllowed" />
                      <span>{{ t('frontOffice.arrivals.allowBalance', 'Allow check-in with balance') }}</span>
                    </label>
                    @if (balanceAllowed) {
                      <label>
                        <span>{{ t('frontOffice.arrivals.balanceAllowedReason', 'Balance Allowed Reason') }} <b class="required-star">*</b></span>
                        <textarea rows="2" [(ngModel)]="balanceAllowedReason" name="balanceAllowedReason" [placeholder]="t('frontOffice.arrivals.balanceReasonPlaceholder', 'Manager approval or reason')"></textarea>
                      </label>
                    }
                  </section>
                }

                @if (mode === 'check-in') {
                  <label class="checkbox-row">
                    <input type="checkbox" [(ngModel)]="guestDocumentsVerified" name="guestDocumentsVerified" />
                    <span>{{ t('frontOffice.arrivals.documentsVerified', 'Guest identity/document details verified') }} <b class="required-star">*</b></span>
                  </label>
                }

                <div class="action-row">
                  <button type="button" class="secondary-btn" (click)="loadAssignmentOptions()" [disabled]="actionLoading">
                    {{ t('frontOffice.common.refresh', 'Refresh') }}
                  </button>
                  <button type="button" class="primary-btn" (click)="assignRoom()" [disabled]="!canAssignRoom() || actionLoading">
                    {{ assignRoomButtonText() }}
                  </button>
                  @if (mode === 'check-in') {
                    <button type="button" class="confirm-btn" (click)="completeCheckIn()" [disabled]="!canCheckIn() || actionLoading">
                      {{ t('frontOffice.arrivals.completeCheckIn', 'Complete Check-in') }}
                    </button>
                  }
                </div>
              </section>
            }
          }
        </aside>
      </section>
      </section>

      @if (selectedSummary) {
        <app-collect-payment-dialog
          [summary]="selectedSummary"
          [defaultPaymentType]="'BalancePayment'"
          [defaultAmount]="selectedBooking?.balanceAmount ?? null"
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
    :host {
      display: block;
      width: 100%;
      height: 100%;
      min-width: 0;
      min-height: 0;
    }
    .ops-page {
      position: relative;
      display: flex;
      width: 100%;
      height: 100%;
      min-height: 0;
      background: #e9eaec;
      color: #0f1f33;
      font-family: Raleway, Arial, sans-serif;
      min-width: 0;
      flex-direction: column;
      overflow: hidden;
    }
    .ops-content {
      display: grid;
      min-height: 0;
      flex: 1 1 auto;
      align-content: start;
      gap: 14px;
      min-width: 0;
      padding: 0 18px 82px;
      overflow: auto;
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
      box-shadow: none;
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
    .ribbon-group-screen {
      min-width: 66px;
    }
    .ribbon-group-payments {
      min-width: 82px;
    }
    .ribbon-group-readiness {
      min-width: 150px;
    }
    .ribbon-group-operations {
      min-width: 138px;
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
      transition: background 120ms ease, border-color 120ms ease, box-shadow 120ms ease, transform 120ms ease;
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
    .ribbon-command.is-active {
      border-color: #9fc6dc;
      background: linear-gradient(180deg, #f7fcff 0%, #e5f2f9 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.95);
    }
    .ribbon-command:disabled {
      opacity: 0.58;
      transform: none;
      cursor: not-allowed;
    }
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
    .booking-ribbon--collapsed .ribbon-icon {
      width: 36px;
      height: 36px;
      margin: 0;
    }
    .ribbon-icon img {
      position: relative;
      z-index: 1;
      display: block;
      width: 24px;
      height: 24px;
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
    .ops-header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 16px;
      min-width: 0;
    }
    .ops-heading {
      display: grid;
      gap: 6px;
      min-width: 0;
    }
    .ops-header h1 {
      margin: 0;
      color: #031c38;
      font-size: 24px;
      font-weight: 700;
      line-height: 1.1;
      text-transform: none;
    }
    .ops-header p {
      margin: 0;
      color: #52657a;
      font-size: 13px;
      font-weight: 700;
    }
    .ops-counts {
      display: grid;
      grid-template-columns: repeat(2, minmax(110px, 1fr));
      gap: 8px;
      align-items: stretch;
      min-width: min(100%, 260px);
    }
    .ops-counts div {
      border: 1px solid #cbd5e1;
      background: #fff;
      padding: 8px 10px;
    }
    .ops-counts span {
      display: block;
      color: #64748b;
      font-size: 11px;
      font-weight: 800;
      text-transform: uppercase;
    }
    .ops-counts strong {
      display: block;
      margin-top: 4px;
      color: #0f172a;
      font-size: 16px;
      font-weight: 800;
    }
    label {
      display: grid;
      gap: 5px;
      font-size: 12px;
      color: #475569;
      font-weight: 600;
    }
    input,
    select,
    textarea {
      width: 100%;
      min-width: 0;
      border: 1px solid #b7c2d0;
      border-radius: 0;
      background: #fff;
      color: #0f172a;
      font: inherit;
      font-size: 13px;
      padding: 9px 10px;
    }
    textarea { resize: vertical; }
    .filter-actions,
    .action-row,
    .section-row {
      display: flex;
      gap: 8px;
      align-items: center;
      justify-content: flex-end;
    }
    button {
      font: inherit;
    }
    .primary-btn,
    .secondary-btn,
    .confirm-btn {
      min-height: 36px;
      border: 0;
      border-bottom: 3px solid #d9a441;
      padding: 0 16px;
      font-size: 13px;
      font-weight: 700;
      cursor: pointer;
      white-space: nowrap;
    }
    .primary-btn {
      background: #062c55;
      color: #fff;
    }
    .secondary-btn {
      background: #e8eef5;
      color: #23364d;
      border-bottom-color: #8fa1b5;
    }
    .confirm-btn {
      background: #0f6b54;
      color: #fff;
    }
    button:disabled {
      cursor: not-allowed;
      opacity: 0.55;
    }
    .ops-alert {
      border: 1px solid;
      padding: 11px 13px;
      font-size: 13px;
      font-weight: 700;
    }
    .ops-alert.error {
      border-color: #fecaca;
      background: #fef2f2;
      color: #991b1b;
    }
    .ops-alert.success {
      border-color: #86efac;
      background: #f0fdf4;
      color: #166534;
    }
    .ops-workspace {
      display: grid;
      grid-template-columns: minmax(0, 1fr) 420px;
      gap: 14px;
      align-items: start;
      min-width: 0;
    }
    .arrival-list,
    .assignment-panel,
    .booking-summary,
    .room-lines,
    .assigned-rooms,
    .room-picker,
    .ops-notes-box,
    .ops-action-box {
      border: 1px solid #cbd5e1;
      background: #fff;
    }
    .arrival-list,
    .assignment-panel {
      min-height: 420px;
      min-width: 0;
    }
    .assignment-panel {
      display: flex;
      flex-direction: column;
      position: sticky;
      top: 12px;
      max-height: calc(100vh - 260px);
      overflow: hidden;
      align-self: start;
    }
    .assignment-panel-content {
      display: grid;
      gap: 10px;
      min-height: 0;
      overflow-y: auto;
      padding: 12px;
    }
    .panel-title {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 10px;
      border-bottom: 1px solid #e2e8f0;
      padding: 12px 14px;
      min-width: 0;
    }
    .panel-heading-stack {
      display: grid;
      gap: 4px;
      min-width: 0;
    }
    .panel-title h2,
    h3 {
      margin: 0;
      color: #102a43;
      font-size: 15px;
      font-weight: 700;
    }
    .assignment-priority-hint {
      display: inline-flex;
      width: fit-content;
      align-items: center;
      min-height: 22px;
      border: 1px solid #cfe0eb;
      border-radius: 999px;
      background: linear-gradient(180deg, #f8fcff 0%, #eef6fb 100%);
      padding: 0 10px;
      color: #426178;
      font-size: 11px;
      font-weight: 700;
      line-height: 20px;
      white-space: nowrap;
    }
    .panel-title span {
      color: #64748b;
      font-size: 12px;
      font-weight: 700;
    }
    .arrival-table-wrap {
      overflow: auto;
      max-height: calc(100vh - 292px);
    }
    .assignment-summary-strip {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 10px;
      padding: 12px 14px 0;
    }
    .assignment-summary-strip div {
      border: 1px solid #d7e3ec;
      background: linear-gradient(180deg, #fbfdff 0%, #f4f8fb 100%);
      padding: 10px 12px;
    }
    .assignment-summary-strip span {
      display: block;
      color: #5e7289;
      font-size: 11px;
      font-weight: 800;
      text-transform: uppercase;
    }
    .assignment-summary-strip strong {
      display: block;
      margin-top: 4px;
      color: #0f172a;
      font-size: 18px;
      font-weight: 800;
    }
    .arrival-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 13px;
    }
    .arrival-table th {
      position: sticky;
      top: 0;
      z-index: 1;
      background: #edf2f7;
      color: #24364b;
      padding: 10px 12px;
      text-align: left;
      white-space: nowrap;
    }
    .arrival-table td {
      border-top: 1px solid #e2e8f0;
      padding: 11px 12px;
      vertical-align: top;
      overflow-wrap: anywhere;
    }
    .arrival-table tr {
      cursor: pointer;
    }
    .arrival-table tr.needs-attention td:first-child {
      box-shadow: inset 3px 0 0 #f59e0b;
    }
    .arrival-table tr:hover,
    .arrival-table tr.selected {
      background: #f1f7ff;
    }
    .arrival-table strong {
      display: block;
      color: #0f172a;
      font-size: 13px;
    }
    .arrival-table span {
      display: block;
      margin-top: 3px;
      color: #64748b;
      font-size: 12px;
    }
    .status-pill {
      display: inline-flex;
      border: 1px solid #cbd5e1;
      background: #eef2f7;
      padding: 4px 7px;
      color: #334155;
      font-weight: 700;
    }
    .status-pill.ready {
      border-color: #86efac;
      background: #f0fdf4;
      color: #166534;
    }
    .status-pill.partial {
      border-color: #facc15;
      background: #fffbeb;
      color: #92400e;
    }
    .status-pill.attention {
      border-color: #f5c38a;
      background: #fff4e8;
      color: #9a3412;
    }
    .booking-summary {
      padding-bottom: 8px;
    }
    .booking-summary-title {
      border-bottom: 0;
      padding-bottom: 10px;
    }
    .booking-summary-status-row {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px;
    }
    .booking-summary-state {
      color: #64748b;
      font-size: 12px;
      font-weight: 700;
    }
    .booking-attention-banner {
      display: grid;
      gap: 4px;
      margin: 0 14px 8px;
      border: 1px solid #f5c38a;
      border-left: 4px solid #f59e0b;
      background: linear-gradient(180deg, #fffaf2 0%, #fff4e8 100%);
      padding: 10px 12px;
    }
    .booking-attention-banner strong {
      color: #9a3412;
      font-size: 11px;
      font-weight: 800;
      text-transform: uppercase;
    }
    .booking-attention-banner span {
      color: #7c2d12;
      font-size: 13px;
      font-weight: 700;
    }
    .completed-checkin-card {
      display: grid;
      gap: 6px;
      margin: 12px;
      border: 1px solid #86efac;
      background: #f0fdf4;
      color: #14532d;
      padding: 14px;
      font-weight: 800;
    }
    .completed-checkin-card span {
      color: #166534;
      font-size: 13px;
    }
    .completed-checkin-card small {
      color: #475569;
      font-size: 12px;
      font-weight: 700;
    }
    .booking-summary dl {
      display: grid;
      gap: 0;
      margin: 0;
      padding: 0 14px;
    }
    .booking-summary div {
      display: grid;
      grid-template-columns: 112px 1fr;
      gap: 10px;
      border-bottom: 1px solid #edf2f7;
      padding: 9px 0;
    }
    dt {
      color: #64748b;
      font-weight: 700;
    }
    dd {
      margin: 0;
      color: #0f172a;
      font-weight: 700;
    }
    .room-lines,
    .assigned-rooms,
    .room-picker,
    .ops-notes-box,
    .ops-action-box,
    .balance-box {
      display: grid;
      gap: 10px;
      padding: 12px;
    }
    .ops-action-box {
      z-index: 2;
      border-right: 0;
      border-bottom: 0;
      border-left: 0;
      box-shadow: 0 -8px 18px rgba(15, 23, 42, 0.08);
    }
    .ops-notes-box textarea {
      min-height: 70px;
      max-height: 160px;
    }
    .balance-box {
      border: 1px solid #fed7aa;
      background: #fff7ed;
      padding: 10px;
    }
    .balance-row {
      display: flex;
      justify-content: space-between;
      gap: 12px;
      color: #9a3412;
      font-size: 13px;
      font-weight: 800;
    }
    .balance-row strong {
      color: #7c2d12;
    }
    .line-button {
      display: flex;
      justify-content: space-between;
      gap: 10px;
      width: 100%;
      border: 1px solid #cbd5e1;
      background: #f8fafc;
      padding: 10px;
      text-align: left;
      cursor: pointer;
      min-width: 0;
    }
    .line-button.active {
      border-color: #062c55;
      background: #eff6ff;
    }
    .line-button span {
      display: grid;
      gap: 3px;
      color: #64748b;
      font-size: 12px;
    }
    .line-button strong {
      color: #0f172a;
      font-size: 13px;
    }
    .assigned-list {
      display: flex;
      flex-wrap: wrap;
      gap: 7px;
    }
    .assigned-list span {
      border: 1px solid #bfdbfe;
      background: #eff6ff;
      padding: 6px 8px;
      color: #1e3a8a;
      font-weight: 800;
    }
    .assigned-list small {
      margin-left: 4px;
      color: #64748b;
      font-weight: 600;
    }
    .tiny-toggle,
    .checkbox-row {
      display: flex;
      grid-template-columns: unset;
      align-items: center;
      gap: 7px;
      white-space: nowrap;
    }
    .tiny-toggle input,
    .checkbox-row input {
      width: auto;
    }
    .required-star {
      color: #dc2626;
      font-weight: 900;
    }
    .room-grid {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 8px;
      min-width: 0;
    }
    .room-tile {
      display: grid;
      gap: 3px;
      min-height: 78px;
      border: 1px solid #cbd5e1;
      background: #f8fafc;
      padding: 9px;
      color: #0f172a;
      text-align: left;
      cursor: pointer;
    }
    .room-tile.active {
      border-color: #0f6b54;
      background: #ecfdf5;
    }
    .room-tile.blocked {
      background: #f8f2f2;
      color: #7f1d1d;
    }
    .room-tile strong {
      font-size: 15px;
      color: inherit;
    }
    .room-tile span,
    .room-tile small {
      color: #64748b;
      font-size: 11px;
    }
    .muted-text {
      margin: 0;
      color: #64748b;
      font-size: 12px;
    }
    .loading-row {
      display: grid;
      place-items: center;
      min-height: 180px;
    }
    .loading-row.compact {
      min-height: 80px;
    }
    .loading-row span {
      width: 28px;
      height: 28px;
      border: 3px solid #cbd5e1;
      border-top-color: #062c55;
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
    }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 1280px) {
      .ops-workspace {
        grid-template-columns: 1fr;
      }
      .assignment-panel {
        position: static;
        max-height: none;
        overflow: visible;
      }
      .assignment-panel-content {
        overflow: visible;
      }
      .ops-action-box {
        position: static;
        box-shadow: none;
      }
    }
    @media (max-width: 640px) {
      .ops-content {
        gap: 12px;
        padding: 0 10px 76px;
      }
      .front-office-tab-strip {
        margin-top: 0;
        margin-left: 0;
      }
      .ops-header {
        display: grid;
        grid-template-columns: 1fr;
      }
      .ops-counts {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
      .ops-counts span,
      .ops-counts strong {
        width: 100%;
        text-align: center;
      }
      .assignment-summary-strip {
        grid-template-columns: 1fr;
        padding: 10px 10px 0;
      }
      .filter-actions,
      .action-row,
      .section-row {
        display: grid;
        grid-template-columns: 1fr;
        justify-content: stretch;
      }
      .primary-btn,
      .secondary-btn,
      .confirm-btn {
        width: 100%;
        white-space: normal;
      }
      .arrival-table-wrap {
        max-height: none;
        overflow: visible;
      }
      .arrival-table,
      .arrival-table thead,
      .arrival-table tbody,
      .arrival-table tr,
      .arrival-table td {
        display: block;
      }
      .arrival-table {
        border-collapse: separate;
        border-spacing: 0;
      }
      .arrival-table thead {
        position: absolute;
        width: 1px;
        height: 1px;
        overflow: hidden;
        clip: rect(0 0 0 0);
      }
      .arrival-table tbody {
        display: grid;
        gap: 10px;
        padding: 10px;
        background: #f8fafc;
      }
      .arrival-table tr {
        border: 1px solid #cbd5e1;
        background: #fff;
        padding: 8px 10px;
      }
      .arrival-table tr:hover,
      .arrival-table tr.selected {
        background: #fff;
      }
      .arrival-table td {
        display: grid;
        grid-template-columns: minmax(98px, 34%) minmax(0, 1fr);
        gap: 10px;
        border-top: 1px solid #edf2f7;
        padding: 8px 0;
      }
      .arrival-table td:first-child {
        border-top: 0;
      }
      .arrival-table td::before {
        content: attr(data-label);
        color: #64748b;
        font-size: 12px;
        font-weight: 800;
      }
      .panel-title {
        display: grid;
        gap: 4px;
      }
      .assignment-panel {
        max-height: none;
      }
      .assignment-panel-content {
        padding: 10px;
      }
      .booking-summary div {
        grid-template-columns: 1fr;
        gap: 4px;
      }
      .booking-attention-banner {
        margin: 0 10px 8px;
      }
      .line-button {
        display: grid;
      }
      .tiny-toggle,
      .checkbox-row {
        white-space: normal;
        align-items: flex-start;
      }
      .room-grid {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
      .booking-ribbon {
        min-height: 112px;
      }
      .booking-ribbon--collapsed {
        min-height: 54px;
      }
    }
    @media (max-width: 430px) {
      .ops-header h1 {
        font-size: 19px;
      }
      .ops-counts,
      .room-grid {
        grid-template-columns: 1fr;
      }
      .arrival-table td {
        grid-template-columns: 1fr;
        gap: 4px;
      }
      .room-tile {
        min-height: 66px;
      }
    }
  `],
})
export class FrontOfficeArrivalsPageComponent implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly checkInApi = inject(CheckInService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly translations = inject(TranslationService);

  mode: ArrivalMode = 'check-in';
  hotels: RateInventoryLookup[] = [];
  arrivals: ArrivalBooking[] = [];
  selectedBooking: ArrivalBooking | null = null;
  assignmentOptions: RoomAssignmentOptions | null = null;
  selectedLineId = '';
  selectedRoomId = '';
  overrideHousekeeping = false;
  guestDocumentsVerified = false;
  balanceAllowed = false;
  balanceAllowedReason = '';
  remarks = '';
  selectedSummary: PaymentSummary | null = null;
  receipt: PaymentReceipt | null = null;
  lastCompletedCheckIn: CheckInResponse | null = null;
  private readonly assignmentAttentionByBookingId = new Map<string, AssignmentAttentionState>();
  private unregisterShellFilters: (() => void) | null = null;
  filters = {
    hotelId: '',
    date: toDateInput(new Date()),
    status: 'Confirmed',
    search: '',
  };
  loading = false;
  optionsLoading = false;
  actionLoading = false;
  errorMessage = '';
  successMessage = '';
  ribbonCollapsed = false;

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () =>
        buildFrontOfficeShellTabs({
          activeTab: this.currentFrontOfficeTab(),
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
    this.route.data.subscribe(data => {
      this.mode = data['mode'] === 'assignment' || this.router.url.includes('/front-office/room-assignment')
        ? 'assignment'
        : 'check-in';
      this.filters.status = this.mode === 'assignment' ? '' : 'Confirmed';
      const queryHotelId = this.route.snapshot.queryParamMap.get('hotelId')?.trim();
      if (queryHotelId) {
        this.filters.hotelId = queryHotelId;
      }
      this.loadInitialData();
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  private currentFrontOfficeTab(): 'bookings' | 'planner' | 'arrivals' | 'in-house' | 'departures' | 'room-assignment' | 'walk-in' {
    return this.route.snapshot.data['mode'] === 'assignment' || this.router.url.includes('/front-office/room-assignment')
      ? 'room-assignment'
      : 'arrivals';
  }

  pageTitle() {
    return this.mode === 'assignment'
      ? this.t('frontOffice.arrivals.assignmentTitle', 'Room Assignment')
      : this.t('frontOffice.arrivals.checkInTitle', 'Check-in');
  }

  pageSubtitle() {
    return this.mode === 'assignment'
      ? this.t('frontOffice.arrivals.assignmentSubtitle', 'Assign physical rooms to confirmed reservations before arrival.')
      : this.t('frontOffice.arrivals.checkInSubtitle', 'Review arrivals, verify room readiness, and complete guest check-in.');
  }

  headerSummary() {
    return this.mode === 'assignment'
      ? this.t('frontOffice.arrivals.assignmentSummary', 'Manage room assignment readiness for expected stays.')
      : this.t('frontOffice.arrivals.checkInSummary', 'Manage arrival readiness, guest verification, and live check-in.')
  }

  loadInitialData() {
    this.loading = true;
    this.rateInventoryApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        const queryHotelId = this.filters.hotelId.trim();
        this.filters.hotelId = hotels.some(hotel => hotel.id === queryHotelId)
          ? queryHotelId
          : (hotels[0]?.id ?? '');
        this.registerShellFilters();
        this.checkInApi.arrivals({ ...this.filters, mode: this.mode }).subscribe({
          next: arrivals => this.handleArrivalsLoaded(arrivals),
          error: error => {
            this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.loadFailed', 'Unable to load arrivals.'));
            this.loading = false;
          },
        });
      },
      error: error => {
        this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.loadFailed', 'Unable to load arrivals.'));
        this.loading = false;
      },
    });
  }

  loadArrivals(preserveMessages = false) {
    if (!preserveMessages) {
      this.clearMessages();
      this.lastCompletedCheckIn = null;
    }
    this.loading = true;
    this.checkInApi.arrivals({ ...this.filters, mode: this.mode }).subscribe({
      next: arrivals => this.handleArrivalsLoaded(arrivals),
      error: error => {
        this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.loadFailed', 'Unable to load arrivals.'));
        this.loading = false;
      },
    });
  }

  resetFilters() {
    this.filters = {
      hotelId: '',
      date: toDateInput(new Date()),
      status: this.mode === 'assignment' ? '' : 'Confirmed',
      search: '',
    };
    this.loadArrivals();
  }

  selectBooking(booking: ArrivalBooking) {
    this.lastCompletedCheckIn = null;
    const previousBookingId = this.selectedBooking?.bookingId || null;
    if (previousBookingId && previousBookingId !== booking.bookingId) {
      this.setOverrideAttentionFlag(previousBookingId, false);
      this.overrideHousekeeping = false;
    }
    this.selectedBooking = booking;
    this.balanceAllowed = false;
    this.balanceAllowedReason = '';
    this.loadAssignmentOptions();
  }

  loadAssignmentOptions() {
    if (!this.selectedBooking) return;
    this.clearMessages();
    this.optionsLoading = true;
    this.checkInApi.roomAssignmentOptions(this.selectedBooking.bookingId).subscribe({
      next: options => {
        this.assignmentOptions = options;
        this.selectedBooking = options.booking;
        this.syncAssignmentAttention(options);
        this.selectedLineId = options.roomLines[0]?.bookingRoomLineId || '';
        this.selectedRoomId = '';
        if (!this.hasPendingBalance()) {
          this.balanceAllowed = false;
          this.balanceAllowedReason = '';
        }
        this.optionsLoading = false;
      },
      error: error => {
        this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.optionsLoadFailed', 'Unable to load room assignment options.'));
        this.optionsLoading = false;
      },
    });
  }

  selectLine(line: BookingRoomLineAssignment) {
    this.selectedLineId = line.bookingRoomLineId;
    this.selectedRoomId = '';
  }

  selectRoom(room: AssignableRoom) {
    if (!room.isEligible && !this.overrideHousekeeping) return;
    this.selectedRoomId = room.roomId;
  }

  assignRoom() {
    if (!this.selectedBooking || !this.selectedLineId || !this.selectedRoomId) return;
    this.clearMessages();
    this.actionLoading = true;
    this.checkInApi.assignRoom(this.selectedBooking.bookingId, {
      bookingRoomLineId: this.selectedLineId,
      roomId: this.selectedRoomId,
      replaceExistingAssignment: true,
      overrideHousekeeping: this.overrideHousekeeping,
      remarks: this.remarks,
    }).subscribe({
      next: response => {
        this.successMessage = response.message || this.t('frontOffice.arrivals.roomAssigned', 'Room {roomNumber} assigned.').replace('{roomNumber}', response.roomNumber);
        this.actionLoading = false;
        this.loadAssignmentOptions();
        this.loadArrivals();
      },
      error: error => {
        this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.assignFailed', 'Room could not be assigned.'));
        this.actionLoading = false;
      },
    });
  }

  completeCheckIn() {
    if (!this.selectedBooking) return;
    this.clearMessages();
    this.actionLoading = true;
    const line = this.selectedLine();
    const shouldAssignDuringCheckIn = Boolean(
      this.selectedRoomId &&
      line &&
      line.assignedRooms < line.numberOfRooms &&
      !line.assignments.some(assignment => assignment.roomId === this.selectedRoomId)
    );

    this.checkInApi.checkIn(this.selectedBooking.bookingId, {
      bookingRoomLineId: shouldAssignDuringCheckIn ? this.selectedLineId : null,
      roomId: shouldAssignDuringCheckIn ? this.selectedRoomId : null,
      guestDocumentsVerified: this.guestDocumentsVerified,
      paymentVerified: !this.hasPendingBalance(),
      balanceAllowed: this.balanceAllowed,
      balanceAllowedReason: this.balanceAllowedReason,
      overrideHousekeeping: this.overrideHousekeeping,
      remarks: this.remarks,
    }).subscribe({
      next: response => {
        this.successMessage = response.message || this.t('frontOffice.arrivals.checkedIn', 'Booking {bookingNumber} checked in.').replace('{bookingNumber}', response.bookingNumber);
        this.lastCompletedCheckIn = response;
        this.clearSelection();
        this.actionLoading = false;
        this.loadArrivals(true);
      },
      error: error => {
        this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.checkInFailed', 'Check-in could not be completed.'));
        this.actionLoading = false;
      },
    });
  }

  selectedLine() {
    return this.assignmentOptions?.roomLines.find(line => line.bookingRoomLineId === this.selectedLineId) || null;
  }

  roomsForSelectedLine() {
    const line = this.selectedLine();
    if (!line || !this.assignmentOptions) return [];
    return this.assignmentOptions.rooms.filter(room => room.roomTypeId === line.roomTypeId);
  }

  canAssignRoom() {
    if (!this.selectedBooking || !this.selectedLineId || !this.selectedRoomId) return false;

    const line = this.selectedLine();
    if (!line) return false;

    const sameRoomAlreadyAssigned = line.assignments.some(assignment => assignment.roomId === this.selectedRoomId);
    if (sameRoomAlreadyAssigned) return false;

    if (this.mode === 'check-in' && line.assignedRooms >= line.numberOfRooms) return false;
    if (line.numberOfRooms > 1 && line.assignedRooms >= line.numberOfRooms) return false;

    return true;
  }

  assignRoomButtonText() {
    const line = this.selectedLine();
    if (!line) return this.t('frontOffice.arrivals.assignRoom', 'Assign Room');
    if (this.mode === 'check-in' && line.assignedRooms >= line.numberOfRooms) return this.t('frontOffice.arrivals.roomAssignedButton', 'Room Assigned');
    if (this.selectedRoomId && line.assignments.some(assignment => assignment.roomId === this.selectedRoomId)) return this.t('frontOffice.arrivals.alreadyAssigned', 'Already Assigned');
    return line.assignedRooms > 0 ? this.t('frontOffice.arrivals.changeRoom', 'Change Room') : this.t('frontOffice.arrivals.assignRoom', 'Assign Room');
  }

  primaryRibbonCommandLabel() {
    if (this.mode === 'assignment') {
      const line = this.selectedLine();
      if (!line) return this.t('frontOffice.arrivals.assignPhysicalRoom', 'Assign Physical Room');
      if (this.selectedRoomId && line.assignments.some(assignment => assignment.roomId === this.selectedRoomId)) {
        return this.t('frontOffice.arrivals.alreadyAssigned', 'Already Assigned');
      }
      return line.assignments.length
        ? this.t('frontOffice.arrivals.reassignRoom', 'Reassign Room')
        : this.t('frontOffice.arrivals.assignPhysicalRoom', 'Assign Physical Room');
    }
    return this.assignRoomButtonText();
  }

  canCheckIn() {
    if (!this.selectedBooking || this.selectedBooking.bookingStatus !== 'Confirmed') return false;
    if (this.mode === 'check-in' && !this.guestDocumentsVerified) return false;
    if (this.hasPendingBalance() && (!this.balanceAllowed || !this.balanceAllowedReason.trim())) return false;
    const assigned = this.assignmentOptions?.booking.assignedRooms ?? this.selectedBooking.assignedRooms;
    const required = this.assignmentOptions?.booking.requiredRooms ?? this.selectedBooking.requiredRooms;
    return assigned >= required || Boolean(this.selectedRoomId);
  }

  hasPendingBalance() {
    return Number(this.selectedBooking?.balanceAmount || 0) > 0;
  }

  collectBalance() {
    if (!this.selectedBooking) return;
    this.clearMessages();
    this.actionLoading = true;
    this.paymentApi.summary(this.selectedBooking.bookingId).subscribe({
      next: summary => {
        this.selectedSummary = summary;
        this.actionLoading = false;
      },
      error: error => {
        this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.paymentOpenFailed', 'Unable to open payment collection.'));
        this.actionLoading = false;
      },
    });
  }

  paymentCompleted(paymentId: string) {
    this.selectedSummary = null;
    this.balanceAllowed = false;
    this.balanceAllowedReason = '';
    this.loadAssignmentOptions();
    this.loadArrivals();
    this.successMessage = this.t('frontOffice.arrivals.paymentCollected', 'Payment collected successfully.');
    this.paymentApi.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.receiptLoadFailed', 'Payment collected, but receipt could not be loaded.')),
    });
  }

  readyCount() {
    return this.arrivals.filter(booking => this.isReady(booking)).length;
  }

  pendingRoomCount() {
    return this.arrivals.reduce((total, booking) => total + Math.max(0, booking.requiredRooms - booking.assignedRooms), 0);
  }

  partiallyAssignedCount() {
    return this.arrivals.filter(booking => booking.assignedRooms > 0 && booking.assignedRooms < booking.requiredRooms).length;
  }

  fullyAssignedCount() {
    return this.arrivals.filter(booking => booking.assignedRooms >= booking.requiredRooms).length;
  }

  isReady(booking: ArrivalBooking) {
    return booking.bookingStatus === 'Confirmed' && booking.assignedRooms >= booking.requiredRooms;
  }

  secondaryCountLabel() {
    return this.mode === 'assignment'
      ? this.t('frontOffice.arrivals.pendingRooms', 'Pending Rooms')
      : this.t('frontOffice.common.ready', 'Ready');
  }

  secondaryCountValue() {
    return this.mode === 'assignment' ? this.pendingRoomCount() : this.readyCount();
  }

  roomCountText(roomCount: number) {
    return roomCount === 1
      ? this.t('frontOffice.arrivals.oneRoom', '1 room')
      : this.t('frontOffice.arrivals.roomsCount', `${roomCount} rooms`);
  }

  guestMixText(booking: ArrivalBooking) {
    const childrenText = booking.children === 1
      ? this.t('frontOffice.arrivals.oneChild', '1 child')
      : this.t('frontOffice.arrivals.childrenCount', `${booking.children} children`);
    return `${booking.adults} ${this.t('frontOffice.common.adults', 'Adults')} · ${childrenText}`;
  }

  assignmentProgressLabel(booking: ArrivalBooking) {
    return this.t('frontOffice.arrivals.assignmentProgressValue', `${booking.assignedRooms}/${booking.requiredRooms} assigned`);
  }

  assignmentProgressDetail(booking: ArrivalBooking) {
    const pending = Math.max(0, booking.requiredRooms - booking.assignedRooms);
    if (booking.assignedRoomNumbers?.trim()) {
      return pending > 0
        ? `${booking.assignedRoomNumbers} · ${pending === 1 ? this.t('frontOffice.arrivals.oneRoomPending', '1 room pending') : this.t('frontOffice.arrivals.roomsPending', `${pending} rooms pending`)}`
        : booking.assignedRoomNumbers;
    }
    return pending > 0
      ? this.t('frontOffice.arrivals.noRoomAssignedYet', 'No room assigned yet')
      : this.t('frontOffice.common.roomAssigned', 'Room assigned');
  }

  assignmentReadinessTone(booking: ArrivalBooking) {
    if (this.hasAssignmentAttention(booking)) return 'attention';
    if (booking.assignedRooms >= booking.requiredRooms) return 'ready';
    if (booking.assignedRooms > 0) return 'partial';
    return 'pending';
  }

  assignmentReadinessLabel(booking: ArrivalBooking) {
    const tone = this.assignmentReadinessTone(booking);
    if (tone === 'attention' && this.assignmentAttention(booking)?.overrideUsed) {
      return this.t('frontOffice.arrivals.overrideActive', 'Override Active');
    }
    if (tone === 'attention') return this.t('frontOffice.arrivals.needsAttention', 'Needs Attention');
    if (tone === 'ready') return this.t('frontOffice.arrivals.fullyAssigned', 'Fully Assigned');
    if (tone === 'partial') return this.t('frontOffice.arrivals.partiallyAssigned', 'Partially Assigned');
    return this.t('frontOffice.arrivals.pendingAssignment', 'Pending Assignment');
  }

  assignmentStatusDetail(booking: ArrivalBooking) {
    const attentionSummary = this.assignmentAttentionSummary(booking);
    if (attentionSummary) {
      return attentionSummary;
    }
    return booking.roomAssignmentStatus?.trim()
      ? booking.roomAssignmentStatus.replace(/([a-z])([A-Z])/g, '$1 $2')
      : this.label(booking.bookingStatus);
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  label(value?: string | null) {
    if (!value) {
      return '--';
    }

    return this.translations.translateOrDefault(`status.booking.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }

  toggleRibbon() {
    this.ribbonCollapsed = !this.ribbonCollapsed;
  }

  toggleOverrideHousekeeping() {
    this.overrideHousekeeping = !this.overrideHousekeeping;
    if (this.selectedBooking) {
      this.setOverrideAttentionFlag(this.selectedBooking.bookingId, this.overrideHousekeeping);
    }
  }

  canResetAssignmentSelection() {
    return Boolean(
      this.selectedRoomId
      || this.overrideHousekeeping
      || this.remarks.trim()
      || (this.selectedLineId && this.selectedLineId !== this.defaultLineId())
    );
  }

  clearAssignmentSelection() {
    this.selectedLineId = this.defaultLineId() || this.selectedLineId;
    this.selectedRoomId = '';
    this.overrideHousekeeping = false;
    this.remarks = '';
    if (this.selectedBooking) {
      this.setOverrideAttentionFlag(this.selectedBooking.bookingId, false);
    }
  }

  isFrontOfficeTabActive(tab: 'bookings' | 'planner' | 'arrivals' | 'in-house' | 'departures' | 'room-assignment' | 'walk-in') {
    if (tab === 'arrivals') {
      return this.mode !== 'assignment';
    }
    if (tab === 'room-assignment') {
      return this.mode === 'assignment';
    }
    return false;
  }

  goBookings() {
    this.router.navigate(['/admin/front-office/bookings'], { queryParams: this.currentHotelQueryParams() });
  }

  goPlanner() {
    const queryParams: Record<string, string> = {};
    if (this.filters.hotelId) queryParams['hotelId'] = this.filters.hotelId;
    if (this.filters.date) queryParams['date'] = this.filters.date;
    this.router.navigate(['/admin/front-office/bookings/planner'], {
      queryParams: Object.keys(queryParams).length ? queryParams : undefined,
    });
  }

  goArrivals() {
    if (this.mode === 'assignment') {
      this.router.navigate(['/admin/front-office/arrivals'], { queryParams: this.currentHotelQueryParams() });
    }
  }

  goInHouse() {
    this.router.navigate(['/admin/front-office/in-house-guests'], { queryParams: this.currentHotelQueryParams() });
  }

  goDepartures() {
    this.router.navigate(['/admin/front-office/departures'], { queryParams: this.currentHotelQueryParams() });
  }

  goRoomAssignment() {
    if (this.mode !== 'assignment') {
      this.router.navigate(['/admin/front-office/room-assignment'], { queryParams: this.currentHotelQueryParams() });
    }
  }

  goWalkIn() {
    const queryParams = this.currentHotelQueryParams();
    this.router.navigate(['/admin/front-office/walk-in'], {
      queryParams,
      state: {
        walkInTransition: 'drop-forward',
        walkInReturnTarget: {
          route: this.mode === 'assignment' ? '/admin/front-office/room-assignment' : '/admin/front-office/arrivals',
          queryParams,
        },
      },
    });
  }

  private registerShellFilters() {
    const config = this.arrivalShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private arrivalShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: `front-office-arrivals-${this.mode}`,
      title: this.pageTitle(),
      summaryText: this.t('frontOffice.arrivals.filterSummary', 'Hotel, date, booking status, and search'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          defaultValue: '',
          countAsActive: false,
          width: 'lg',
          options: [
            { label: this.t('master.allHotels', 'All hotels'), value: '' },
            ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
          ],
        },
        {
          id: 'date',
          label: this.mode === 'assignment'
            ? this.t('frontOffice.dateType.stay', 'Stay Date')
            : this.t('frontOffice.common.arrivalDate', 'Arrival Date'),
          type: 'date',
          defaultValue: toDateInput(new Date()),
          countAsActive: false,
        },
        {
          id: 'status',
          label: this.t('common.status', 'Status'),
          type: 'select',
          defaultValue: this.mode === 'assignment' ? '' : 'Confirmed',
          options: [
            { label: this.t('frontOffice.common.operationalStatuses', 'Operational statuses'), value: '' },
            { label: this.t('status.booking.pendingPayment', 'Pending Payment'), value: 'PendingPayment' },
            { label: this.t('status.booking.hold', 'Hold'), value: 'Hold' },
            { label: this.t('status.booking.confirmed', 'Confirmed'), value: 'Confirmed' },
            { label: this.t('status.booking.checkedIn', 'Checked In'), value: 'CheckedIn' },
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
        hotelId: this.filters.hotelId,
        date: this.filters.date,
        status: this.filters.status,
        search: this.filters.search,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues) {
    this.filters = {
      hotelId: values['hotelId'] || '',
      date: values['date'] || toDateInput(new Date()),
      status: values['status'] ?? (this.mode === 'assignment' ? '' : 'Confirmed'),
      search: values['search'] || '',
    };
    this.loadArrivals();
  }

  private clearMessages() {
    this.errorMessage = '';
    this.successMessage = '';
  }

  private handleArrivalsLoaded(arrivals: ArrivalBooking[]) {
    this.arrivals = this.orderArrivals(arrivals);
    this.registerShellFilters();
    this.loading = false;
    if (this.selectedBooking && !arrivals.some(item => item.bookingId === this.selectedBooking?.bookingId)) {
      this.clearSelection();
    }
  }

  private currentHotelQueryParams() {
    return this.filters.hotelId ? { hotelId: this.filters.hotelId } : undefined;
  }

  private orderArrivals(arrivals: ArrivalBooking[]) {
    if (this.mode !== 'assignment') {
      return [...arrivals];
    }

    return [...arrivals].sort((left, right) => {
      const priorityDiff = this.assignmentPriority(left) - this.assignmentPriority(right);
      if (priorityDiff !== 0) return priorityDiff;

      const pendingDiff = this.pendingRoomsForBooking(right) - this.pendingRoomsForBooking(left);
      if (pendingDiff !== 0) return pendingDiff;

      const arrivalTimeDiff = compareNullableTime(left.expectedArrivalTime, right.expectedArrivalTime);
      if (arrivalTimeDiff !== 0) return arrivalTimeDiff;

      const dateDiff = (left.checkInDate || '').localeCompare(right.checkInDate || '');
      if (dateDiff !== 0) return dateDiff;

      return (left.bookingNumber || '').localeCompare(right.bookingNumber || '', undefined, { numeric: true, sensitivity: 'base' });
    });
  }

  private assignmentPriority(booking: ArrivalBooking) {
    if (booking.assignedRooms <= 0) return 0;
    if (booking.assignedRooms < booking.requiredRooms) return 1;
    return 2;
  }

  private pendingRoomsForBooking(booking: ArrivalBooking) {
    return Math.max(0, booking.requiredRooms - booking.assignedRooms);
  }

  private defaultLineId() {
    return this.assignmentOptions?.roomLines[0]?.bookingRoomLineId || '';
  }

  private assignmentAttention(booking: ArrivalBooking) {
    return this.assignmentAttentionByBookingId.get(booking.bookingId) || null;
  }

  hasAssignmentAttention(booking: ArrivalBooking) {
    const attention = this.assignmentAttention(booking);
    return Boolean(
      attention
      && (attention.overrideUsed || attention.blockedRoomTypes > 0 || attention.noInventoryRoomTypes > 0)
    );
  }

  assignmentAttentionSummary(booking: ArrivalBooking) {
    const attention = this.assignmentAttention(booking);
    if (!attention) {
      return '';
    }

    const messages: string[] = [];
    if (attention.overrideUsed) {
      messages.push(this.t('frontOffice.arrivals.overrideEnabled', 'Override On'));
    }
    if (attention.noInventoryRoomTypes > 0) {
      messages.push(
        attention.noInventoryRoomTypes === 1
          ? this.t('frontOffice.arrivals.noEligibleRoomSingle', '1 line has no eligible room')
          : this.t('frontOffice.arrivals.noEligibleRoomMultiple', `${attention.noInventoryRoomTypes} lines have no eligible rooms`)
      );
    }
    if (attention.blockedRoomTypes > 0) {
      messages.push(
        attention.blockedRoomTypes === 1
          ? this.t('frontOffice.arrivals.blockedRoomSingle', '1 line is blocked by room status')
          : this.t('frontOffice.arrivals.blockedRoomMultiple', `${attention.blockedRoomTypes} lines are blocked by room status`)
      );
    }
    return messages.join(' · ');
  }

  private syncAssignmentAttention(options: RoomAssignmentOptions) {
    const attention: AssignmentAttentionState = {
      blockedRoomTypes: 0,
      noInventoryRoomTypes: 0,
      overrideUsed: this.overrideHousekeeping,
    };

    for (const line of options.roomLines) {
      const roomsForType = options.rooms.filter(room => room.roomTypeId === line.roomTypeId);
      if (!roomsForType.length) {
        attention.noInventoryRoomTypes += 1;
        continue;
      }
      if (!roomsForType.some(room => room.isEligible)) {
        attention.blockedRoomTypes += 1;
      }
    }

    if (attention.overrideUsed || attention.blockedRoomTypes > 0 || attention.noInventoryRoomTypes > 0) {
      this.assignmentAttentionByBookingId.set(options.booking.bookingId, attention);
      return;
    }

    this.assignmentAttentionByBookingId.delete(options.booking.bookingId);
  }

  private setOverrideAttentionFlag(bookingId: string, overrideUsed: boolean) {
    const current = this.assignmentAttentionByBookingId.get(bookingId) || {
      blockedRoomTypes: 0,
      noInventoryRoomTypes: 0,
      overrideUsed: false,
    };
    const next = { ...current, overrideUsed };
    if (next.overrideUsed || next.blockedRoomTypes > 0 || next.noInventoryRoomTypes > 0) {
      this.assignmentAttentionByBookingId.set(bookingId, next);
      return;
    }
    this.assignmentAttentionByBookingId.delete(bookingId);
  }

  private clearSelection() {
    if (this.selectedBooking) {
      this.setOverrideAttentionFlag(this.selectedBooking.bookingId, false);
    }
    this.selectedBooking = null;
    this.assignmentOptions = null;
    this.selectedLineId = '';
    this.selectedRoomId = '';
    this.overrideHousekeeping = false;
    this.guestDocumentsVerified = false;
    this.balanceAllowed = false;
    this.balanceAllowedReason = '';
    this.remarks = '';
  }

  private apiMessage(error: unknown, fallback: string) {
    const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
    const body = response.error;
    const errors = body?.errors
      ? Object.values(body.errors).flat().filter(Boolean)
      : [];
    return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
  }
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}

function enumKey(value: string) {
  const normalized = value.charAt(0).toLowerCase() + value.slice(1);
  return normalized.replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase());
}

function compareNullableTime(left?: string | null, right?: string | null) {
  const leftMinutes = parseTimeToMinutes(left);
  const rightMinutes = parseTimeToMinutes(right);

  if (leftMinutes === rightMinutes) return 0;
  if (leftMinutes == null) return 1;
  if (rightMinutes == null) return -1;
  return leftMinutes - rightMinutes;
}

function parseTimeToMinutes(value?: string | null) {
  if (!value) return null;
  const match = /^(\d{1,2}):(\d{2})/.exec(value.trim());
  if (!match) return null;

  const hours = Number(match[1]);
  const minutes = Number(match[2]);
  if (!Number.isFinite(hours) || !Number.isFinite(minutes)) return null;
  return (hours * 60) + minutes;
}
