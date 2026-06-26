import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { forkJoin } from 'rxjs';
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

@Component({
  selector: 'app-front-office-arrivals-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, CollectPaymentDialogComponent, PaymentReceiptDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="ops-page">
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
            <span>{{ t('frontOffice.common.ready', 'Ready') }}</span>
            <strong>{{ readyCount() }}</strong>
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
            <h2>{{ mode === 'assignment' ? t('frontOffice.arrivals.needingRooms', 'Bookings Needing Rooms') : t('frontOffice.arrivals.expectedArrivals', 'Expected Arrivals') }}</h2>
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
            <div class="arrival-table-wrap">
              <table class="arrival-table">
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.common.booking', 'Booking') }}</th>
                    <th>{{ t('frontOffice.common.guest', 'Guest') }}</th>
                    <th>{{ t('frontOffice.common.stay', 'Stay') }}</th>
                    <th>{{ t('frontOffice.common.rooms', 'Rooms') }}</th>
                    <th>{{ t('frontOffice.common.balance', 'Balance') }}</th>
                    <th>{{ t('common.status', 'Status') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (booking of arrivals; track booking.bookingId) {
                    <tr
                      [class.selected]="selectedBooking?.bookingId === booking.bookingId"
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
                      </td>
                      <td [attr.data-label]="t('frontOffice.common.rooms', 'Rooms')">
                        <strong>{{ booking.assignedRooms }}/{{ booking.requiredRooms }}</strong>
                        <span>{{ booking.assignedRoomNumbers || booking.roomTypeNames || '--' }}</span>
                      </td>
                      <td [attr.data-label]="t('frontOffice.common.balance', 'Balance')">{{ money(booking.balanceAmount) }}</td>
                      <td [attr.data-label]="t('common.status', 'Status')"><span class="status-pill" [class.ready]="isReady(booking)">{{ label(booking.bookingStatus) }}</span></td>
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
                <div class="panel-title">
                  <h2>{{ selectedBooking.bookingNumber }}</h2>
                  <span>{{ label(selectedBooking.bookingStatus) }}</span>
                </div>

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
    .ops-page {
      display: grid;
      gap: 16px;
      min-height: calc(100vh - 116px);
      padding: 22px 18px 82px;
      background: #e9eaec;
      color: #0f1f33;
      font-family: Raleway, Arial, sans-serif;
      min-width: 0;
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
    .panel-title h2,
    h3 {
      margin: 0;
      color: #102a43;
      font-size: 15px;
      font-weight: 700;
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
    .booking-summary {
      padding-bottom: 8px;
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
      .ops-page {
        padding: 14px 10px 76px;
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
  private readonly route = inject(ActivatedRoute);
  private readonly checkInApi = inject(CheckInService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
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

  ngOnInit() {
    this.route.data.subscribe(data => {
      this.mode = data['mode'] === 'assignment' ? 'assignment' : 'check-in';
      this.filters.status = this.mode === 'assignment' ? '' : 'Confirmed';
      this.loadInitialData();
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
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
    forkJoin({
      hotels: this.rateInventoryApi.listHotels(),
      arrivals: this.checkInApi.arrivals({ ...this.filters, mode: this.mode }),
    }).subscribe({
      next: result => {
        this.hotels = result.hotels;
        this.arrivals = result.arrivals;
        this.registerShellFilters();
        this.loading = false;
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
      next: arrivals => {
        this.arrivals = arrivals;
        this.registerShellFilters();
        this.loading = false;
        if (this.selectedBooking && !arrivals.some(item => item.bookingId === this.selectedBooking?.bookingId)) {
          this.clearSelection();
        }
      },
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

  isReady(booking: ArrivalBooking) {
    return booking.bookingStatus === 'Confirmed' && booking.assignedRooms >= booking.requiredRooms;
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

  private clearSelection() {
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
