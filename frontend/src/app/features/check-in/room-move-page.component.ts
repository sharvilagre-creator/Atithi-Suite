import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { InHouseGuest } from '../../core/models/check-in.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { RoomMoveAvailableRoom, RoomMoveHistoryItem, RoomMoveOptions } from '../../core/models/room-move.model';
import { CheckInService } from '../../core/services/check-in.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomMoveService } from '../../core/services/room-move.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-room-move-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="ops-page">
      <header class="ops-header">
        <div class="ops-heading">
          <h1>{{ t('frontOffice.roomMove.title', 'Room Move') }}</h1>
          <p>{{ t('frontOffice.roomMove.subtitle', 'Move a checked-in guest from one physical room to another.') }}</p>
        </div>
        <nav class="workflow-steps" [attr.aria-label]="t('frontOffice.roomMove.workflow', 'Room move workflow')">
          <span class="workflow-step" [class.is-active]="workflowStep() === 1" [class.is-done]="workflowStep() > 1">
            <strong>1</strong>{{ t('frontOffice.roomMove.stepGuest', 'Select guest') }}
          </span>
          <span class="workflow-step" [class.is-active]="workflowStep() === 2" [class.is-done]="workflowStep() > 2">
            <strong>2</strong>{{ t('frontOffice.roomMove.stepRoom', 'Select room') }}
          </span>
          <span class="workflow-step" [class.is-active]="workflowStep() === 3">
            <strong>3</strong>{{ t('frontOffice.roomMove.stepConfirm', 'Confirm') }}
          </span>
        </nav>
      </header>

      @if (errorMessage) {
        <div class="alert error">{{ errorMessage }}</div>
      }
      @if (successMessage) {
        <div class="alert success">{{ successMessage }}</div>
      }

      @if (!options) {
        <section class="guest-picker">
          <header>
            <div>
              <h2>{{ t('frontOffice.roomMove.selectGuest', 'Select In-house Guest') }}</h2>
              <p>{{ t('frontOffice.roomMove.selectGuestMessage', 'Choose a checked-in guest, then confirm the new room.') }}</p>
            </div>
            <div class="ops-counts">
              <div>
                <span>{{ t('frontOffice.common.visible', 'Visible') }}</span>
                <strong>{{ inHouseGuests.length }}</strong>
              </div>
              <div>
                <span>{{ t('frontOffice.common.total', 'Total') }}</span>
                <strong>{{ inHouseTotalCount }}</strong>
              </div>
            </div>
          </header>

          @if (guestLoading) {
            <p class="muted">{{ t('frontOffice.inHouse.loading', 'Loading in-house guests...') }}</p>
          } @else if (inHouseGuests.length === 0) {
            <app-amenity-empty-state [title]="t('frontOffice.inHouse.emptyTitle', 'No in-house guests found')" [message]="inHouseEmptyMessage()" />
          } @else {
            <div class="table-wrap">
              <table class="ops-table guest-table">
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.common.guest', 'Guest') }}</th>
                    <th>{{ t('frontOffice.common.booking', 'Booking') }}</th>
                    <th>{{ t('frontOffice.roomMove.currentRoom', 'Current Room') }}</th>
                    <th>{{ t('master.roomType', 'Room Type') }}</th>
                    <th>{{ t('frontOffice.common.checkIn', 'Check-in') }}</th>
                    <th>{{ t('frontOffice.common.checkout', 'Checkout') }}</th>
                    <th>{{ t('frontOffice.common.balance', 'Balance') }}</th>
                    <th>{{ t('common.actions', 'Actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (guest of inHouseGuests; track guest.bookingId) {
                    <tr>
                      <td>
                        <strong>{{ guest.guestName }}</strong>
                        <span>{{ guest.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</span>
                      </td>
                      <td>{{ guest.bookingNumber }}</td>
                      <td>{{ guest.roomNumbers || '--' }}</td>
                      <td>{{ guest.roomTypeNames || '--' }}</td>
                      <td>{{ (guest.actualCheckInOnUtc || guest.checkInDate) | date: 'mediumDate' }}</td>
                      <td>{{ guest.checkoutDate | date: 'mediumDate' }}</td>
                      <td>{{ (guest.folioBalanceAmount ?? guest.balanceAmount) | currency: 'INR' }}</td>
                      <td>
                        <button type="button" class="secondary-btn" (click)="selectGuest(guest)" [disabled]="!guest.canRoomMove || loading">
                          {{ t('frontOffice.common.roomMove', 'Move Room') }}
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-amenity-pager
              [length]="inHouseTotalCount"
              [pageIndex]="inHousePage - 1"
              [pageSize]="inHousePageSize"
              [pageSizeOptions]="[20, 50, 100]"
              [enableExport]="false"
              [enableDomSorting]="false"
              (page)="changeInHousePage($event)"
            />
          }
        </section>
      }

      @if (options) {
        <section class="selected-stay">
          <header>
            <div>
              <span class="eyebrow">{{ t('frontOffice.roomMove.selectedStay', 'Selected stay') }}</span>
              <h2>{{ options.guestName || '--' }}</h2>
            </div>
            <button type="button" class="secondary-btn" (click)="clearSelection()">{{ t('frontOffice.roomMove.changeBooking', 'Change Booking') }}</button>
          </header>

          @if (options.currentAssignments.length > 1) {
            <label class="assignment-picker">
              <span>{{ t('frontOffice.roomMove.currentRoomToMove', 'Current room to move') }}</span>
              <select [(ngModel)]="selectedAssignmentId" name="selectedAssignmentId" (ngModelChange)="assignmentChanged($event)">
                @for (assignment of options.currentAssignments; track assignment.assignmentId) {
                  <option [value]="assignment.assignmentId">
                    {{ assignment.roomNumber }} - {{ assignment.roomTypeName }}{{ assignment.floorName ? ' - ' + assignment.floorName : '' }}
                  </option>
                }
              </select>
            </label>
          }

          <dl class="stay-metrics">
            <div><dt>{{ t('frontOffice.common.booking', 'Booking') }}</dt><dd>{{ options.bookingNumber }}</dd></div>
            <div><dt>{{ t('common.status', 'Status') }}</dt><dd><span class="status-chip good">{{ label(options.bookingStatus, 'booking') }}</span></dd></div>
            <div><dt>{{ t('frontOffice.roomMove.currentRoom', 'Current Room') }}</dt><dd>{{ options.currentAssignment.roomNumber }}</dd></div>
            <div><dt>{{ t('master.roomType', 'Room Type') }}</dt><dd>{{ options.currentAssignment.roomTypeName }}</dd></div>
            <div><dt>{{ t('frontOffice.roomMove.currentFloor', 'Current Floor') }}</dt><dd>{{ options.currentAssignment.floorName || '--' }}</dd></div>
            <div><dt>{{ t('master.ratePlan', 'Rate Plan') }}</dt><dd>{{ options.currentAssignment.ratePlanName || '--' }}</dd></div>
            <div>
              <dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt>
              <dd>
                @if (selectedGuest?.actualCheckInOnUtc || selectedGuest?.checkInDate) {
                  {{ (selectedGuest?.actualCheckInOnUtc || selectedGuest?.checkInDate) | date: 'mediumDate' }}
                } @else {
                  --
                }
              </dd>
            </div>
            <div>
              <dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt>
              <dd>
                @if (selectedGuest?.checkoutDate) {
                  {{ selectedGuest?.checkoutDate | date: 'mediumDate' }}
                } @else {
                  --
                }
              </dd>
            </div>
            <div>
              <dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt>
              <dd>
                @if (selectedBalance() !== null) {
                  {{ selectedBalance() | currency: 'INR' }}
                } @else {
                  --
                }
              </dd>
            </div>
          </dl>
        </section>

        <section class="move-workbench">
          <section class="room-panel">
            <header>
              <div>
                <h2>{{ t('frontOffice.roomMove.availableNewRoom', 'Available New Room') }}</h2>
                <p class="muted">{{ eligibleRoomCount() }} {{ t('frontOffice.roomMove.readyRooms', 'ready') }} / {{ options.availableRooms.length }} {{ t('frontOffice.roomMove.roomsFound', 'rooms found') }}</p>
              </div>
              <button type="button" class="secondary-btn" (click)="load()" [disabled]="loading || !bookingId">
                {{ loading ? t('common.loading', 'Loading...') : t('common.refresh', 'Refresh') }}
              </button>
            </header>

            <div class="room-filters">
              <label>
                <span>{{ t('frontOffice.roomMove.roomSearch', 'Room search') }}</span>
                <input
                  type="search"
                  [(ngModel)]="search"
                  name="availableRoomSearch"
                  [placeholder]="t('frontOffice.roomMove.roomNumber', 'Room number')"
                  (keyup.enter)="load()"
                />
              </label>
              <label>
                <span>{{ t('frontOffice.roomMove.currentFloor', 'Floor') }}</span>
                <select [(ngModel)]="roomFloorFilter" name="roomFloorFilter">
                  <option value="">{{ t('common.all', 'All') }}</option>
                  @for (floor of roomFloorOptions(); track floor) {
                    <option [value]="floor">{{ floor }}</option>
                  }
                </select>
              </label>
              <label>
                <span>{{ t('master.roomType', 'Room Type') }}</span>
                <select [(ngModel)]="roomTypeFilter" name="roomTypeFilter">
                  <option value="">{{ t('common.all', 'All') }}</option>
                  @for (roomType of roomTypeOptions(); track roomType) {
                    <option [value]="roomType">{{ roomType }}</option>
                  }
                </select>
              </label>
              <label>
                <span>{{ t('common.status', 'Status') }}</span>
                <select [(ngModel)]="availabilityFilter" name="availabilityFilter">
                  <option value="all">{{ t('common.all', 'All') }}</option>
                  <option value="eligible">{{ t('frontOffice.roomMove.eligibleOnly', 'Eligible only') }}</option>
                  <option value="blocked">{{ t('frontOffice.roomMove.blockedOnly', 'Blocked only') }}</option>
                </select>
              </label>
            </div>

            @if (loading) {
              <p class="muted">{{ t('frontOffice.roomMove.loadingOptions', 'Loading room move options...') }}</p>
            } @else if (visibleRooms().length === 0) {
              <app-amenity-empty-state [title]="t('frontOffice.roomMove.noRooms', 'No rooms match the filters')" [message]="t('frontOffice.roomMove.noRoomsMessage', 'Change the room filters or refresh availability.')" />
            } @else {
              <div class="table-wrap room-table-wrap">
                <table class="ops-table room-table">
                  <thead>
                    <tr>
                      <th>{{ t('frontOffice.common.room', 'Room') }}</th>
                      <th>{{ t('master.roomType', 'Room Type') }}</th>
                      <th>{{ t('frontOffice.roomMove.currentFloor', 'Floor') }}</th>
                      <th>{{ t('frontOffice.roomMove.occupancy', 'Occupancy') }}</th>
                      <th>{{ t('frontOffice.roomMove.housekeeping', 'Housekeeping') }}</th>
                      <th>{{ t('frontOffice.roomMove.maintenance', 'Maintenance') }}</th>
                      <th>{{ t('frontOffice.roomMove.blockedReason', 'Rule Check') }}</th>
                      <th>{{ t('common.actions', 'Actions') }}</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (room of visibleRooms(); track room.roomId) {
                      <tr [class.is-selected]="newRoomId === room.roomId" [class.is-blocked]="!room.isEligible">
                        <td>
                          <strong>{{ room.roomNumber }}</strong>
                          <span>{{ room.buildingName || room.viewTypeName || '--' }}</span>
                        </td>
                        <td>
                          {{ room.roomTypeName }}
                          <span>{{ room.bedTypeName || '--' }}</span>
                        </td>
                        <td>{{ room.floorName || '--' }}</td>
                        <td><span [ngClass]="['status-chip', statusTone(room.occupancyStatus)]">{{ labelStatus(room.occupancyStatus) }}</span></td>
                        <td><span [ngClass]="['status-chip', statusTone(room.housekeepingStatus)]">{{ labelStatus(room.housekeepingStatus) }}</span></td>
                        <td><span [ngClass]="['status-chip', statusTone(room.maintenanceStatus || room.operationalStatus)]">{{ labelStatus(room.maintenanceStatus || room.operationalStatus) }}</span></td>
                        <td>
                          @if (room.isEligible) {
                            <span class="status-chip good">{{ t('frontOffice.roomMove.ready', 'Ready') }}</span>
                          } @else {
                            <span class="status-chip danger">{{ room.blockedReason || t('frontOffice.roomMove.blocked', 'Blocked') }}</span>
                          }
                        </td>
                        <td>
                          <button type="button" class="secondary-btn room-select-btn" (click)="selectRoom(room)" [disabled]="!room.isEligible">
                            {{ newRoomId === room.roomId ? t('frontOffice.roomMove.selected', 'Selected') : t('frontOffice.roomMove.selectRoom', 'Select room') }}
                          </button>
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>

          <aside class="confirm-panel">
            <form class="form" (ngSubmit)="confirmMove()">
              <header>
                <div>
                  <span class="eyebrow">{{ t('frontOffice.roomMove.review', 'Review') }}</span>
                  <h2>{{ t('frontOffice.roomMove.confirmRoomMove', 'Confirm Room Move') }}</h2>
                </div>
              </header>

              @if (selectedRoom(); as room) {
                <dl class="review-list">
                  <div><dt>{{ t('frontOffice.roomMove.oldRoom', 'Old Room') }}</dt><dd>{{ options.currentAssignment.roomNumber }} - {{ options.currentAssignment.roomTypeName }}</dd></div>
                  <div><dt>{{ t('frontOffice.roomMove.newRoom', 'New Room') }}</dt><dd>{{ room.roomNumber }} - {{ room.roomTypeName }}</dd></div>
                  <div><dt>{{ t('frontOffice.roomMove.housekeeping', 'Housekeeping') }}</dt><dd><span [ngClass]="['status-chip', statusTone(room.housekeepingStatus)]">{{ labelStatus(room.housekeepingStatus) }}</span></dd></div>
                </dl>
              } @else {
                <div class="empty-review">{{ t('frontOffice.roomMove.selectRoomPrompt', 'Select an eligible room to review the move.') }}</div>
              }

              @if (roomMoveWarnings().length > 0) {
                <div class="warning-list">
                  @for (warning of roomMoveWarnings(); track warning) {
                    <p>{{ warning }}</p>
                  }
                </div>
              }

              <label>
                <span>{{ t('frontOffice.roomMove.moveReason', 'Move Reason') }} *</span>
                <select [(ngModel)]="moveReason" name="moveReason" required>
                  <option value="">{{ t('frontOffice.roomMove.selectReason', 'Select reason') }}</option>
                  @for (reason of options.allowedReasons; track reason) {
                    <option [value]="reason">{{ reason }}</option>
                  }
                </select>
              </label>

              <label>
                <span>{{ t('frontOffice.roomMove.moveDateTime', 'Move Date Time') }}</span>
                <input
                  type="datetime-local"
                  [(ngModel)]="moveDateTimeLocal"
                  name="moveDateTimeLocal"
                  [min]="moveDateMinLocal()"
                  [max]="moveDateMaxLocal()"
                />
                @if (moveDateTimeIssue()) {
                  <small class="field-error">{{ moveDateTimeIssue() }}</small>
                }
              </label>

              <div class="amounts">
                <label><span>{{ t('frontOffice.roomMove.rateDifference', 'Rate Difference') }}</span><input type="number" min="0" step="0.01" [(ngModel)]="rateDifferenceAmount" name="rateDifferenceAmount" /></label>
                <label><span>{{ t('frontOffice.roomMove.chargeDifference', 'Charge Difference') }}</span><input type="number" min="0" step="0.01" [(ngModel)]="chargeAmount" name="chargeAmount" /></label>
                <label><span>{{ t('frontOffice.roomMove.refundDifference', 'Refund Difference') }}</span><input type="number" min="0" step="0.01" [(ngModel)]="refundAmount" name="refundAmount" /></label>
              </div>

              <label class="wide">
                <span>{{ t('master.remarks', 'Remarks') }}</span>
                <textarea [(ngModel)]="moveRemarks" name="moveRemarks" rows="3"></textarea>
              </label>

              <div class="flags">
                <label><input type="checkbox" [(ngModel)]="markOldRoomDirty" name="markOldRoomDirty" /> {{ t('frontOffice.roomMove.markOldDirty', 'Mark old room as Dirty') }}</label>
                <label><input type="checkbox" [(ngModel)]="notifyHousekeeping" name="notifyHousekeeping" /> {{ t('frontOffice.roomMove.recordHousekeepingFollowUp', 'Record housekeeping follow-up') }}</label>
                <label><input type="checkbox" [(ngModel)]="createMaintenanceRequest" name="createMaintenanceRequest" /> {{ t('frontOffice.roomMove.flagMaintenanceFollowUp', 'Flag maintenance follow-up') }}</label>
              </div>

              <div class="price-summary">
                <div><span>{{ t('frontOffice.roomMove.charge', 'Charge') }}</span><strong>{{ chargeAmount | currency: options.pricingImpact.currencyCode }}</strong></div>
                <div><span>{{ t('frontOffice.roomMove.refund', 'Refund') }}</span><strong>{{ refundAmount | currency: options.pricingImpact.currencyCode }}</strong></div>
              </div>

              <div class="actions">
                <button type="submit" class="primary-btn" [disabled]="submitting || !canSubmit()">
                  {{ submitting ? t('common.saving', 'Saving...') : t('frontOffice.roomMove.confirmRoomMove', 'Confirm Room Move') }}
                </button>
                <button type="button" class="secondary-btn" (click)="clearSelection()">{{ t('common.cancel', 'Cancel') }}</button>
              </div>
            </form>
          </aside>
        </section>

        <section class="history">
          <h2>{{ t('frontOffice.roomMove.history', 'Room Move History') }}</h2>
          @if (history.length === 0) {
            <p class="muted">{{ t('frontOffice.roomMove.noHistory', 'No room moves recorded.') }}</p>
          } @else {
            <div class="table-wrap">
              <table class="ops-table">
                <thead><tr><th>{{ t('frontOffice.roomMove.oldRoom', 'Old Room') }}</th><th>{{ t('frontOffice.roomMove.newRoom', 'New Room') }}</th><th>{{ t('frontOffice.roomMove.reason', 'Reason') }}</th><th>{{ t('frontOffice.roomMove.movedBy', 'Moved By') }}</th><th>{{ t('frontOffice.roomMove.movedOn', 'Moved On') }}</th><th>{{ t('frontOffice.roomMove.charge', 'Charge') }}</th><th>{{ t('frontOffice.roomMove.refund', 'Refund') }}</th></tr></thead>
                <tbody>
                  @for (item of history; track item.roomMoveHistoryId) {
                    <tr><td>{{ item.oldRoomNumber }}</td><td>{{ item.newRoomNumber }}</td><td>{{ item.moveReason }}</td><td>{{ item.movedByUserName || '--' }}</td><td>{{ item.movedOnUtc | date: 'short' }}</td><td>{{ item.chargeAmount | currency: item.currencyCode }}</td><td>{{ item.refundAmount | currency: item.currencyCode }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>
      }
    </section>
  `,
  styles: [`
    .ops-page { display: grid; gap: 1rem; padding: 1rem; color: #172033; }
    .ops-header { display: flex; flex-wrap: wrap; justify-content: space-between; gap: 1rem; align-items: start; }
    .ops-heading { display: grid; gap: .35rem; min-width: 0; }
    h1, h2 { margin: 0; }
    .ops-header h1 { font-size: 1.55rem; }
    .ops-header p, .muted { color: #5b6475; margin: .25rem 0 0; }
    .workflow-steps { display: flex; flex-wrap: wrap; gap: .5rem; align-items: center; }
    .workflow-step { display: inline-flex; align-items: center; gap: .45rem; min-height: 2rem; border: 1px solid #cbd3df; border-radius: 999px; padding: .25rem .7rem; color: #5b6475; background: #fff; font-size: .82rem; font-weight: 700; }
    .workflow-step strong { display: grid; place-items: center; width: 1.35rem; height: 1.35rem; border-radius: 999px; background: #e8eef6; color: #2f5d9f; font-size: .75rem; }
    .workflow-step.is-active { border-color: #2f5d9f; color: #172033; box-shadow: 0 0 0 2px rgba(47, 93, 159, .1); }
    .workflow-step.is-done { border-color: #3c8c5a; color: #155c32; background: #effaf3; }
    .workflow-step.is-done strong { background: #3c8c5a; color: #fff; }
    .guest-picker, .selected-stay, .room-panel, .confirm-panel, .history { border: 1px solid #d9dee8; border-radius: 8px; background: #fff; padding: .9rem; }
    .guest-picker, .room-panel, .confirm-panel, .history { display: grid; gap: .85rem; }
    .guest-picker header, .selected-stay header, .room-panel header, .confirm-panel header { display: flex; flex-wrap: wrap; justify-content: space-between; gap: 1rem; align-items: start; }
    .guest-picker header p { margin: .2rem 0 0; color: #5b6475; }
    .ops-counts { display: grid; grid-template-columns: repeat(2, minmax(8.5rem, 1fr)); gap: .75rem; min-width: min(100%, 19rem); }
    .ops-counts div { border: 1px solid #d9dee8; border-radius: 8px; background: #fff; padding: .7rem .8rem; }
    .ops-counts span { display: block; color: #5b6475; font-size: .78rem; font-weight: 700; }
    .ops-counts strong { display: block; margin-top: .2rem; color: #172033; font-size: 1.15rem; }
    .room-filters, .actions, .amounts { display: flex; flex-wrap: wrap; gap: .75rem; align-items: end; }
    .filter-actions { display: flex; flex-wrap: wrap; gap: .5rem; align-items: end; }
    label { display: grid; gap: .3rem; min-width: 12rem; font-size: .82rem; color: #5b6475; }
    label.wide, label.wide-filter { min-width: min(100%, 20rem); }
    input, select, textarea { width: 100%; min-height: 2.25rem; border: 1px solid #cbd3df; border-radius: 6px; padding: .45rem .55rem; color: #172033; background: #fff; }
    textarea { min-height: 5rem; resize: vertical; }
    button { min-height: 2.25rem; border-radius: 6px; border: 1px solid #2f5d9f; padding: .35rem .75rem; background: #2f5d9f; color: #fff; font-weight: 700; white-space: nowrap; }
    button:disabled { opacity: .55; cursor: not-allowed; }
    .secondary-btn { background: #fff; color: #2f5d9f; }
    .selected-stay { display: grid; gap: .75rem; }
    .assignment-picker { width: min(24rem, 100%); }
    .eyebrow { display: block; color: #5b6475; font-size: .76rem; font-weight: 800; text-transform: uppercase; }
    .stay-metrics { display: grid; grid-template-columns: repeat(auto-fit, minmax(9.5rem, 1fr)); gap: .8rem; margin: 0; }
    dl div { display: grid; gap: .2rem; }
    dt { color: #5b6475; font-size: .78rem; }
    dd { margin: 0; font-weight: 800; }
    .move-workbench { display: grid; grid-template-columns: minmax(34rem, 1fr) minmax(20rem, 26rem); gap: 1rem; align-items: start; }
    .form { display: grid; gap: .85rem; }
    .flags { display: grid; gap: .45rem; }
    .flags label { min-width: auto; display: flex; align-items: center; gap: .45rem; color: #172033; }
    .flags input { width: auto; min-height: auto; }
    .alert { padding: .75rem; border-radius: 8px; font-weight: 700; }
    .alert.error { border: 1px solid #d9534f; color: #8a1f1b; background: #fff4f3; }
    .alert.success { border: 1px solid #3c8c5a; color: #155c32; background: #effaf3; }
    .table-wrap { overflow: auto; border: 1px solid var(--atithi-list-table-border-color, #b9cfdf); border-top: 2px solid var(--atithi-list-table-accent-color, #0b6fa4); background: var(--atithi-list-table-row-background-color, #fff); }
    .ops-table { width: 100%; border-collapse: collapse; min-width: 58rem; background: var(--atithi-list-table-row-background-color, #fff); color: var(--atithi-list-table-cell-text-color, #0f172a); }
    .room-table { min-width: 70rem; }
    th, td { padding: .65rem; text-align: left; vertical-align: top; }
    th { border-bottom: 1px solid var(--atithi-list-table-border-color, #b9cfdf); background: var(--atithi-list-table-header-background-color, #edf5fb); color: var(--atithi-list-table-header-text-color, #0b3d63); font-size: .78rem; }
    td { border-bottom: 1px solid var(--atithi-list-table-cell-border-color, #dfeaf3); color: var(--atithi-list-table-cell-text-color, #0f172a); }
    tbody tr:nth-child(even) { background: var(--atithi-list-table-row-alt-background-color, #f8fbfe); }
    tbody tr:hover { background: var(--atithi-list-table-row-hover-background-color, #edf7fc); }
    tbody tr.is-selected { background: #edf7fc; box-shadow: inset 3px 0 0 #2f5d9f; }
    tbody tr.is-blocked { color: #5b6475; }
    td span { display: block; margin-top: .2rem; color: #5b6475; font-size: .82rem; }
    .status-chip { display: inline-flex; align-items: center; width: fit-content; min-height: 1.45rem; border-radius: 999px; padding: .15rem .5rem; font-size: .76rem; font-weight: 800; background: #eef2f6; color: #405066; }
    .status-chip.good { background: #effaf3; color: #155c32; }
    .status-chip.warn { background: #fff8e6; color: #7a4b00; }
    .status-chip.danger { background: #fff0ef; color: #8a1f1b; }
    .status-chip.neutral { background: #eef2f6; color: #405066; }
    .room-select-btn { min-width: 7rem; }
    .review-list { display: grid; gap: .6rem; margin: 0; border-top: 1px solid #e6ebf2; border-bottom: 1px solid #e6ebf2; padding: .75rem 0; }
    .empty-review { border: 1px dashed #cbd3df; border-radius: 8px; padding: .85rem; color: #5b6475; background: #f8fbfe; }
    .warning-list { display: grid; gap: .35rem; border: 1px solid #f1c25b; border-radius: 8px; padding: .65rem .75rem; background: #fffaf0; color: #704600; font-weight: 700; }
    .warning-list p { margin: 0; }
    .field-error { display: block; margin-top: .2rem; color: #8a1f1b; font-size: .78rem; font-weight: 700; }
    .price-summary { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: .5rem; }
    .price-summary div { border: 1px solid #e1e7ef; border-radius: 8px; padding: .65rem; }
    .price-summary span { display: block; color: #5b6475; font-size: .78rem; }
    .price-summary strong { display: block; margin-top: .2rem; }
    @media (max-width: 1160px) { .move-workbench { grid-template-columns: 1fr; } }
    @media (max-width: 720px) {
      .ops-page { padding: .75rem; }
      .workflow-steps, .filter-actions, .room-filters, .actions, .amounts { align-items: stretch; }
      .ops-counts, .price-summary { grid-template-columns: 1fr; }
      label, label.wide, label.wide-filter, .filter-actions, .actions button { width: 100%; }
    }
  `],
})
export class RoomMovePageComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly checkInService = inject(CheckInService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly roomMove = inject(RoomMoveService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);

  hotels: RateInventoryLookup[] = [];
  inHouseGuests: InHouseGuest[] = [];
  inHouseTotalCount = 0;
  inHousePage = 1;
  inHousePageSize = 20;
  hotelId = '';
  inHouseDate = new Date().toISOString().slice(0, 10);
  guestSearch = '';
  selectedGuest: InHouseGuest | null = null;
  bookingId = '';
  selectedAssignmentId = '';
  search = '';
  roomFloorFilter = '';
  roomTypeFilter = '';
  availabilityFilter: 'all' | 'eligible' | 'blocked' = 'eligible';
  options: RoomMoveOptions | null = null;
  history: RoomMoveHistoryItem[] = [];
  newRoomId = '';
  moveReason = '';
  moveRemarks = '';
  moveDateTimeLocal = '';
  markOldRoomDirty = true;
  notifyHousekeeping = true;
  createMaintenanceRequest = false;
  rateDifferenceAmount = 0;
  chargeAmount = 0;
  refundAmount = 0;
  loading = false;
  guestLoading = false;
  submitting = false;
  errorMessage = '';
  successMessage = '';
  private unregisterShellFilters: (() => void) | null = null;

  ngOnInit() {
    this.registerShellFilters();
    this.bookingId = this.route.snapshot.queryParamMap.get('bookingId') ?? '';
    this.selectedAssignmentId = this.route.snapshot.queryParamMap.get('currentRoomAssignmentId')
      ?? this.route.snapshot.queryParamMap.get('assignmentId')
      ?? '';
    if (this.bookingId) this.load();
    this.loadHotels();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  loadHotels() {
    this.rateInventory.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        if (!this.hotelId) {
          this.hotelId = hotels[0]?.id ?? '';
        }
        this.registerShellFilters();
        if (!this.bookingId) this.loadInHouseGuests();
      },
      error: () => {
        if (!this.bookingId) this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.');
      },
    });
  }

  loadInHouseGuests() {
    if (!this.hotelId) {
      this.inHouseGuests = [];
      this.inHouseTotalCount = 0;
      this.registerShellFilters();
      return;
    }

    this.guestLoading = true;
    this.errorMessage = '';
    this.checkInService.inHouseGuests(this.hotelId, {
      date: this.inHouseDate,
      search: this.guestSearch || null,
      pageNumber: this.inHousePage,
      pageSize: this.inHousePageSize,
    }).subscribe({
      next: response => {
        this.inHouseGuests = response.items;
        this.inHouseTotalCount = response.totalCount;
        this.guestLoading = false;
        this.registerShellFilters();
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.inHouse.loadFailed', 'Unable to load in-house guests.');
        this.guestLoading = false;
        this.registerShellFilters();
      },
    });
  }

  filterInHouseGuests() {
    this.inHousePage = 1;
    this.loadInHouseGuests();
  }

  changeInHousePage(event: AmenityPageEvent) {
    this.inHousePage = event.pageIndex + 1;
    this.inHousePageSize = event.pageSize;
    this.loadInHouseGuests();
  }

  selectGuest(guest: InHouseGuest) {
    if (!guest.canRoomMove) return;
    this.selectedGuest = guest;
    this.bookingId = guest.bookingId;
    this.selectedAssignmentId = '';
    this.load();
  }

  load(config: { preserveSuccess?: boolean } = {}) {
    if (!this.bookingId) {
      this.registerShellFilters();
      return;
    }
    this.loading = true;
    this.errorMessage = '';
    if (!config.preserveSuccess) {
      this.successMessage = '';
    }
    this.roomMove.roomMoveOptions(this.bookingId, {
      currentRoomAssignmentId: this.selectedAssignmentId || null,
      search: this.search || null,
    }).subscribe({
      next: options => {
        const loadedOptions = normalizeRoomMoveOptions(options);
        this.options = loadedOptions;
        this.hotelId = loadedOptions.hotelId || this.hotelId;
        this.selectedGuest = this.selectedGuest?.bookingId === loadedOptions.bookingId
          ? this.selectedGuest
          : this.inHouseGuests.find(guest => guest.bookingId === loadedOptions.bookingId) ?? null;
        if (!this.selectedGuest) {
          this.loadSelectedGuestSummary(loadedOptions);
        }
        this.selectedAssignmentId = loadedOptions.currentAssignment.assignmentId;
        this.newRoomId = '';
        this.moveReason = this.moveReason || loadedOptions.allowedReasons[0] || '';
        this.moveDateTimeLocal = clampLocalInput(
          toLocalInput(loadedOptions.defaults.moveDateTimeUtc),
          this.moveDateMinLocal(loadedOptions),
          this.moveDateMaxLocal(loadedOptions)
        );
        this.markOldRoomDirty = loadedOptions.defaults.markOldRoomDirty;
        this.notifyHousekeeping = loadedOptions.defaults.notifyHousekeeping;
        this.createMaintenanceRequest = loadedOptions.defaults.createMaintenanceRequest;
        this.rateDifferenceAmount = loadedOptions.pricingImpact.rateDifferenceAmount;
        this.chargeAmount = loadedOptions.pricingImpact.chargeAmount;
        this.refundAmount = loadedOptions.pricingImpact.refundAmount;
        this.loading = false;
        this.registerShellFilters();
        this.loadHistory();
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.roomMove.optionsLoadFailed', 'Unable to load room move options.'));
        this.loading = false;
        this.registerShellFilters();
      },
    });
  }

  loadHistory() {
    if (!this.bookingId) return;
    this.roomMove.roomMoveHistory(this.bookingId).subscribe({
      next: response => {
        this.history = response.items;
      },
      error: () => {
        this.history = [];
      },
    });
  }

  private loadSelectedGuestSummary(options: RoomMoveOptions) {
    if (!options.hotelId || !options.bookingNumber) return;

    this.checkInService.inHouseGuests(options.hotelId, {
      date: this.inHouseDate,
      search: options.bookingNumber,
      pageNumber: 1,
      pageSize: 5,
    }).subscribe({
      next: response => {
        this.selectedGuest = response.items.find(guest => guest.bookingId === options.bookingId) ?? this.selectedGuest;
      },
      error: () => {},
    });
  }

  canSubmit() {
    return Boolean(this.options && this.selectedAssignmentId && this.selectedRoom()?.isEligible && this.moveReason.trim() && !this.moveDateTimeIssue());
  }

  confirmMove() {
    if (!this.options || !this.canSubmit()) return;
    this.submitting = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.roomMove.moveRoom(this.options.bookingId, {
      currentRoomAssignmentId: this.options.currentAssignment.assignmentId,
      newRoomId: this.newRoomId,
      moveReason: this.moveReason,
      moveRemarks: this.moveRemarks,
      moveDateTimeUtc: this.moveDateTimeLocal ? new Date(this.moveDateTimeLocal).toISOString() : null,
      markOldRoomDirty: this.markOldRoomDirty,
      notifyHousekeeping: this.notifyHousekeeping,
      createMaintenanceRequest: this.createMaintenanceRequest,
      rateDifferenceAmount: this.rateDifferenceAmount,
      chargeAmount: this.chargeAmount,
      refundAmount: this.refundAmount,
      bookingRowVersion: this.options.rowVersion || null,
    }).subscribe({
      next: response => {
        this.successMessage = response.message || this.t('frontOffice.roomMove.moveSuccess', 'Room moved successfully.');
        this.submitting = false;
        this.selectedAssignmentId = '';
        this.load({ preserveSuccess: true });
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.roomMove.moveFailed', 'Unable to move room.'));
        this.submitting = false;
      },
    });
  }

  clearSelection() {
    this.bookingId = '';
    this.search = '';
    this.selectedAssignmentId = '';
    this.roomFloorFilter = '';
    this.roomTypeFilter = '';
    this.availabilityFilter = 'eligible';
    this.selectedGuest = null;
    this.options = null;
    this.history = [];
    this.newRoomId = '';
    this.moveReason = '';
    this.moveRemarks = '';
    this.errorMessage = '';
    this.successMessage = '';
    this.router.navigate(['/admin/front-office/room-move']);
    this.loadInHouseGuests();
  }

  workflowStep() {
    if (!this.options) return 1;
    return this.selectedRoom()?.isEligible ? 3 : 2;
  }

  assignmentChanged(assignmentId: string) {
    if (!assignmentId || !this.options || assignmentId === this.options.currentAssignment.assignmentId) return;
    this.selectedAssignmentId = assignmentId;
    this.newRoomId = '';
    this.search = '';
    this.load();
  }

  visibleRooms() {
    const rooms = this.options?.availableRooms ?? [];
    const searchTerm = this.search.trim().toLowerCase();
    return rooms.filter(room => {
      if (this.availabilityFilter === 'eligible' && !room.isEligible) return false;
      if (this.availabilityFilter === 'blocked' && room.isEligible) return false;
      if (this.roomFloorFilter && room.floorName !== this.roomFloorFilter) return false;
      if (this.roomTypeFilter && room.roomTypeName !== this.roomTypeFilter) return false;
      if (!searchTerm) return true;

      return [
        room.roomNumber,
        room.roomTypeName,
        room.floorName,
        room.buildingName,
        room.bedTypeName,
        room.viewTypeName,
        room.occupancyStatus,
        room.housekeepingStatus,
        room.maintenanceStatus,
        room.operationalStatus,
        room.blockedReason,
      ].some(value => value?.toLowerCase().includes(searchTerm));
    });
  }

  roomFloorOptions() {
    return uniqueValues((this.options?.availableRooms ?? []).map(room => room.floorName));
  }

  roomTypeOptions() {
    return uniqueValues((this.options?.availableRooms ?? []).map(room => room.roomTypeName));
  }

  selectedRoom() {
    return this.options?.availableRooms.find(room => room.roomId === this.newRoomId);
  }

  selectRoom(room: RoomMoveAvailableRoom) {
    if (!room.isEligible) return;
    this.newRoomId = room.roomId;
  }

  eligibleRoomCount() {
    return (this.options?.availableRooms ?? []).filter(room => room.isEligible).length;
  }

  selectedBalance() {
    if (!this.selectedGuest) return null;
    return this.selectedGuest.folioBalanceAmount ?? this.selectedGuest.balanceAmount;
  }

  moveDateMinLocal(options = this.options) {
    return options ? localDayStartInput(options.checkInDate) : '';
  }

  moveDateMaxLocal(options = this.options) {
    if (!options) return '';
    return minLocalInput(localDayEndInput(options.checkoutDate), toLocalInput(new Date().toISOString()));
  }

  moveDateTimeIssue() {
    if (!this.moveDateTimeLocal) return '';
    const selectedDate = new Date(this.moveDateTimeLocal);
    if (Number.isNaN(selectedDate.getTime())) {
      return this.t('frontOffice.roomMove.moveDateInvalid', 'Move date and time is invalid.');
    }

    const min = this.moveDateMinLocal();
    const max = this.moveDateMaxLocal();
    if (min && this.moveDateTimeLocal < min) {
      return this.t('frontOffice.roomMove.moveDateOutsideStay', 'Move date must be within the current stay.');
    }
    if (max && this.moveDateTimeLocal > max) {
      return this.t('frontOffice.roomMove.moveDateFuture', 'Move date cannot be in the future.');
    }

    return '';
  }

  inHouseEmptyMessage() {
    const hotelName = this.hotels.find(hotel => hotel.id === this.hotelId)?.name;
    if (!hotelName || !this.inHouseDate) {
      return this.t('frontOffice.roomMove.emptyGuestsMessage', 'Checked-in guests for the selected hotel and date will appear here.');
    }

    return `${this.t('frontOffice.inHouse.emptyTitle', 'No in-house guests found')} for ${hotelName} on ${formatDateForMessage(this.inHouseDate)}.`;
  }

  roomMoveWarnings() {
    const room = this.selectedRoom();
    const warnings: string[] = [];
    if (!room) {
      warnings.push(this.t('frontOffice.roomMove.warningSelectRoom', 'Select an eligible destination room before confirming.'));
      return warnings;
    }

    const moveDateIssue = this.moveDateTimeIssue();
    if (moveDateIssue) {
      warnings.push(moveDateIssue);
    }

    if (!room.isEligible) {
      warnings.push(room.blockedReason || this.t('frontOffice.roomMove.warningBlockedRoom', 'The selected room is blocked by availability rules.'));
    }

    if (!isCleanStatus(room.housekeepingStatus)) {
      warnings.push(this.t('frontOffice.roomMove.warningHousekeeping', 'Housekeeping status is not clean or inspected.'));
    }

    if (hasMaintenanceIssue(room.maintenanceStatus) || hasMaintenanceIssue(room.operationalStatus)) {
      warnings.push(this.t('frontOffice.roomMove.warningMaintenance', 'Maintenance or operational status needs review.'));
    }

    if (this.options && room.roomTypeId !== this.options.currentAssignment.roomTypeId) {
      warnings.push(this.t('frontOffice.roomMove.warningRoomType', 'Room type is changing; verify rate impact before confirming.'));
    }

    if (this.chargeAmount > 0 || this.refundAmount > 0 || this.rateDifferenceAmount > 0) {
      warnings.push(this.t('frontOffice.roomMove.warningRateImpact', 'Rate, charge, or refund impact is recorded for this move.'));
    }

    return warnings;
  }

  private registerShellFilters() {
    const config = this.roomMoveShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private roomMoveShellFilterConfig(): ShellTopFilterConfig {
    const defaultHotelId = this.hotels[0]?.id ?? '';
    return {
      screenId: 'front-office-room-move',
      title: this.t('frontOffice.roomMove.title', 'Room Move'),
      summaryText: this.t('frontOffice.roomMove.filterSummary', 'Hotel, date, guest search, and booking id'),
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
          id: 'inHouseDate',
          label: this.t('frontOffice.common.date', 'Date'),
          type: 'date',
          defaultValue: new Date().toISOString().slice(0, 10),
          countAsActive: false,
        },
        {
          id: 'guestSearch',
          label: this.t('frontOffice.roomMove.guestSearch', 'Guest search'),
          type: 'search',
          defaultValue: '',
          width: 'lg',
          placeholder: this.t('frontOffice.common.searchBookingGuestMobile', 'Booking, guest, mobile'),
        },
        {
          id: 'bookingId',
          label: this.t('frontOffice.roomMove.bookingId', 'Booking Id'),
          type: 'text',
          defaultValue: '',
          width: 'lg',
          placeholder: this.t('frontOffice.roomMove.bookingGuid', 'Booking guid'),
        },
      ],
      values: {
        hotelId: this.hotelId,
        inHouseDate: this.inHouseDate,
        guestSearch: this.guestSearch,
        bookingId: this.bookingId,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues) {
    const previousBookingId = this.bookingId;
    const nextHotelId = values['hotelId'] || this.hotels[0]?.id || '';
    const nextInHouseDate = values['inHouseDate'] || new Date().toISOString().slice(0, 10);
    const nextGuestSearch = values['guestSearch'] || '';
    const nextBookingId = values['bookingId'] || '';
    const guestLookupChanged =
      nextHotelId !== this.hotelId
      || nextInHouseDate !== this.inHouseDate
      || nextGuestSearch !== this.guestSearch;

    this.hotelId = nextHotelId;
    this.inHouseDate = nextInHouseDate;
    this.guestSearch = nextGuestSearch;
    this.bookingId = nextBookingId;
    this.inHousePage = 1;

    if (nextBookingId) {
      if (nextBookingId !== previousBookingId) {
        this.selectedAssignmentId = '';
      }
      this.load();
      return;
    }

    if (this.options || previousBookingId) {
      this.clearSelection();
      return;
    }

    if (guestLookupChanged) {
      this.loadInHouseGuests();
      return;
    }

    this.registerShellFilters();
  }

  labelStatus(value?: string | null) {
    if (!value) return '--';
    return value.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  statusTone(value?: string | null) {
    const normalized = normalizeStatus(value);
    if (['clean', 'inspected', 'ready', 'vacant', 'available', 'active', 'none', 'operational', 'checkedin'].includes(normalized)) {
      return 'good';
    }
    if (['dirty', 'occupied', 'maintenance', 'outoforder', 'outofservice', 'blocked', 'unavailable', 'inactive'].includes(normalized)) {
      return 'danger';
    }
    if (['pending', 'hold', 'held', 'reserved'].includes(normalized)) {
      return 'warn';
    }
    return 'neutral';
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

function normalizeRoomMoveOptions(options: RoomMoveOptions): RoomMoveOptions {
  return {
    ...options,
    currentAssignments: options.currentAssignments?.length ? options.currentAssignments : [options.currentAssignment],
  };
}

function enumKey(value: string) {
  const normalized = value.charAt(0).toLowerCase() + value.slice(1);
  return normalized.replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase());
}

function toLocalInput(value: string) {
  const date = new Date(value);
  const offset = date.getTimezoneOffset();
  return new Date(date.getTime() - offset * 60000).toISOString().slice(0, 16);
}

function localDayStartInput(value: string) {
  const date = parseLocalDate(value);
  date.setHours(0, 0, 0, 0);
  return toLocalInput(date.toISOString());
}

function localDayEndInput(value: string) {
  const date = parseLocalDate(value);
  date.setHours(23, 59, 0, 0);
  return toLocalInput(date.toISOString());
}

function parseLocalDate(value: string) {
  const dateOnly = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
  if (dateOnly) {
    return new Date(Number(dateOnly[1]), Number(dateOnly[2]) - 1, Number(dateOnly[3]));
  }

  return new Date(value);
}

function minLocalInput(left: string, right: string) {
  if (!left) return right;
  if (!right) return left;
  return left < right ? left : right;
}

function clampLocalInput(value: string, min: string, max: string) {
  if (min && value < min) return min;
  if (max && value > max) return max;
  return value;
}

function uniqueValues(values: Array<string | null | undefined>) {
  return [...new Set(values.filter((value): value is string => Boolean(value)))].sort((left, right) => left.localeCompare(right));
}

function normalizeStatus(value?: string | null) {
  return (value || '').toLowerCase().replace(/[^a-z0-9]/g, '');
}

function isCleanStatus(value?: string | null) {
  const normalized = normalizeStatus(value);
  return normalized === 'clean' || normalized === 'inspected' || normalized === 'ready';
}

function hasMaintenanceIssue(value?: string | null) {
  const normalized = normalizeStatus(value);
  return ['maintenance', 'outoforder', 'outofservice', 'blocked', 'unavailable', 'inactive'].includes(normalized);
}

function formatDateForMessage(value: string) {
  const [year, month, day] = value.split('-');
  if (!year || !month || !day) return value;
  return `${day}-${month}-${year}`;
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}
