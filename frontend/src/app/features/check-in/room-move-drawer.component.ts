import { CommonModule } from '@angular/common';
import { Component, ElementRef, EventEmitter, Input, OnChanges, OnInit, Output, SimpleChanges, ViewChild, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { RoomMoveAvailableRoom, RoomMoveOperationResponse, RoomMoveOptions } from '../../core/models/room-move.model';
import { RoomMoveService } from '../../core/services/room-move.service';
import { TranslationService } from '../../core/services/translation.service';
import { CommonDrawerComponent } from '../../shared/components/common-drawer/common-drawer.component';

@Component({
  selector: 'app-room-move-drawer',
  standalone: true,
  imports: [CommonModule, FormsModule, CommonDrawerComponent],
  template: `
    <app-common-drawer
      [open]="true"
      width="min(860px, calc(100vw - 66px))"
      [title]="t('frontOffice.roomMove.title', 'Room Move')"
      [subtitle]="drawerSubtitle()"
      [primaryActionLabel]="submitting ? t('common.saving', 'Saving...') : t('frontOffice.roomMove.confirmRoomMove', 'Confirm Room Move')"
      [primaryActionDisabled]="!canSubmit()"
      [closeLabel]="t('frontOffice.common.close', 'Close')"
      (closed)="close.emit()"
      (primaryAction)="confirmMove()"
    >
      <button drawer-actions type="button" (click)="close.emit()">{{ t('common.cancel', 'Cancel') }}</button>

      @if (loading) {
        <section class="drawer-status">{{ t('frontOffice.roomMove.loadingOptions', 'Loading room move options...') }}</section>
      } @else if (errorMessage && !options) {
        <section class="drawer-error">{{ errorMessage }}</section>
      } @else if (options) {
        <section class="booking-summary">
          <div>
            <span>{{ t('frontOffice.common.booking', 'Booking') }}</span>
            <strong>{{ options.bookingNumber }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
            <strong>{{ options.guestName || '--' }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.status', 'Status') }}</span>
            <strong>{{ labelStatus(options.bookingStatus) }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.stay', 'Stay') }}</span>
            <strong>{{ options.checkInDate | date: 'dd-MMM-yyyy' }} - {{ options.checkoutDate | date: 'dd-MMM-yyyy' }}</strong>
          </div>
          <div class="summary-current-room">
            <span>{{ t('frontOffice.roomMove.currentRoom', 'Current Room') }}</span>
            <strong>{{ options.currentAssignment.roomNumber }} | {{ options.currentAssignment.roomTypeName }}</strong>
          </div>
        </section>

        @if (options.currentAssignments.length > 1) {
          <label class="drawer-field">
            <span>{{ t('frontOffice.roomMove.currentRoomToMove', 'Current room to move') }}</span>
            <select name="selectedAssignmentId" [(ngModel)]="selectedAssignmentId" (ngModelChange)="assignmentChanged($event)">
              @for (assignment of options.currentAssignments; track assignment.assignmentId) {
                <option [value]="assignment.assignmentId">{{ assignment.roomNumber }} | {{ assignment.roomTypeName }}</option>
              }
            </select>
          </label>
        }

        <section class="filter-row">
          <label>
            <span>{{ t('frontOffice.roomMove.roomSearch', 'Room search') }}</span>
            <input name="search" [(ngModel)]="search" [placeholder]="t('frontOffice.roomMove.roomNumber', 'Room number')" />
          </label>
          <label>
            <span>{{ t('frontOffice.roomMove.currentFloor', 'Floor') }}</span>
            <select name="roomFloorFilter" [(ngModel)]="roomFloorFilter">
              <option value="">{{ t('frontOffice.common.all', 'All') }}</option>
              @for (floor of roomFloorOptions(); track floor) {
                <option [value]="floor">{{ floor }}</option>
              }
            </select>
          </label>
          <label>
            <span>{{ t('frontOffice.common.roomType', 'Room Type') }}</span>
            <select name="roomTypeFilter" [(ngModel)]="roomTypeFilter">
              <option value="">{{ t('frontOffice.common.all', 'All') }}</option>
              @for (roomType of roomTypeOptions(); track roomType) {
                <option [value]="roomType">{{ roomType }}</option>
              }
            </select>
          </label>
          <label>
            <span>{{ t('frontOffice.roomMove.availability', 'Availability') }}</span>
            <select name="availabilityFilter" [(ngModel)]="availabilityFilter">
              <option value="eligible">{{ t('frontOffice.roomMove.eligibleOnly', 'Eligible only') }}</option>
              <option value="all">{{ t('frontOffice.common.all', 'All') }}</option>
              <option value="blocked">{{ t('frontOffice.roomMove.blockedOnly', 'Blocked only') }}</option>
            </select>
          </label>
        </section>

        <section class="room-section">
          <section class="room-list-toolbar" aria-label="Available room column controls">
            <button type="button" class="scroll-button" (click)="scrollRoomColumns('left')">
              <span aria-hidden="true">&laquo;</span>
              <strong>{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</strong>
            </button>
            <div class="worksheet-title">
              {{ t('frontOffice.roomMove.availableNewRoom', 'Available New Room') }}
              <small>{{ eligibleRoomCount() }} {{ t('frontOffice.roomMove.ready', 'Ready') }} / {{ options.availableRooms.length }}</small>
            </div>
            <button type="button" class="scroll-button" (click)="scrollRoomColumns('right')">
              <strong>{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</strong>
              <span aria-hidden="true">&raquo;</span>
            </button>
          </section>

          <section class="room-table-wrap" #availableRoomsWrap>
            <table class="room-table">
              <colgroup>
                <col style="width: 106px" />
                <col style="width: 170px" />
                <col style="width: 140px" />
                <col style="width: 118px" />
                <col style="width: 132px" />
                <col style="width: 142px" />
                <col style="width: 170px" />
                <col style="width: 132px" />
              </colgroup>
              <thead>
                <tr>
                  <th>{{ t('frontOffice.roomMove.roomNumber', 'Room number') }}</th>
                  <th>{{ t('frontOffice.common.roomType', 'Room Type') }}</th>
                  <th>{{ t('frontOffice.common.bedType', 'Bed Type') }}</th>
                  <th>{{ t('frontOffice.roomMove.currentFloor', 'Floor') }}</th>
                  <th>{{ t('frontOffice.roomMove.housekeeping', 'Housekeeping') }}</th>
                  <th>{{ t('frontOffice.roomMove.maintenance', 'Maintenance') }}</th>
                  <th>{{ t('frontOffice.roomMove.blockedReason', 'Rule Check') }}</th>
                  <th>{{ t('frontOffice.common.action', 'Action') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (room of visibleRooms(); track room.roomId) {
                  <tr
                    [class.selected]="newRoomId === room.roomId"
                    [class.room-row-blocked]="!room.isEligible"
                    [attr.aria-selected]="newRoomId === room.roomId ? 'true' : 'false'"
                    [attr.aria-disabled]="!room.isEligible"
                    [attr.tabindex]="room.isEligible ? 0 : null"
                    (click)="selectRoom(room)"
                    (keydown.enter)="selectRoom(room)"
                  >
                    <td class="room-no">{{ room.roomNumber }}</td>
                    <td>{{ room.roomTypeName }}</td>
                    <td>{{ room.bedTypeName || '--' }}</td>
                    <td>{{ room.floorName || '--' }}</td>
                    <td><span [ngClass]="['status-chip', statusTone(room.housekeepingStatus)]">{{ labelStatus(room.housekeepingStatus) }}</span></td>
                    <td><span [ngClass]="['status-chip', statusTone(room.maintenanceStatus)]">{{ labelStatus(room.maintenanceStatus) }}</span></td>
                    <td>{{ room.isEligible ? t('frontOffice.roomMove.ready', 'Ready') : (room.blockedReason || t('frontOffice.roomMove.blocked', 'Blocked')) }}</td>
                    <td class="action-cell">{{ newRoomId === room.roomId ? t('frontOffice.roomMove.selected', 'Selected') : (room.isEligible ? t('frontOffice.roomMove.selectRoom', 'Select room') : t('frontOffice.roomMove.blocked', 'Blocked')) }}</td>
                  </tr>
                } @empty {
                  <tr class="empty-row">
                    <td colspan="8">{{ t('frontOffice.roomMove.noRoomsMessage', 'Change the room filters or refresh availability.') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
        </section>

        <section class="review-grid">
          <section class="review-panel">
            <header>
              <span>{{ t('frontOffice.roomMove.review', 'Review') }}</span>
              <h3>{{ t('frontOffice.roomMove.confirmRoomMove', 'Confirm Room Move') }}</h3>
            </header>
            @if (selectedRoom(); as room) {
              <dl>
                <div><dt>{{ t('frontOffice.roomMove.oldRoom', 'Old Room') }}</dt><dd>{{ options.currentAssignment.roomNumber }} | {{ options.currentAssignment.roomTypeName }}</dd></div>
                <div><dt>{{ t('frontOffice.roomMove.newRoom', 'New Room') }}</dt><dd>{{ room.roomNumber }} | {{ room.roomTypeName }}</dd></div>
                <div><dt>{{ t('frontOffice.roomMove.housekeeping', 'Housekeeping') }}</dt><dd>{{ labelStatus(room.housekeepingStatus) }}</dd></div>
                <div><dt>{{ t('frontOffice.roomMove.moveDateTime', 'Move Date Time') }}</dt><dd>{{ moveDateTimeLocal || '--' }}</dd></div>
              </dl>
            } @else {
              <p>{{ t('frontOffice.roomMove.selectRoomPrompt', 'Select an eligible room to review the move.') }}</p>
            }
          </section>

          <section class="move-form">
            <label>
              <span>{{ t('frontOffice.roomMove.moveReason', 'Move Reason') }} <b>*</b></span>
              <select name="moveReason" [(ngModel)]="moveReason">
                <option value="">{{ t('frontOffice.roomMove.selectReason', 'Select reason') }}</option>
                @for (reason of options.allowedReasons; track reason) {
                  <option [value]="reason">{{ reason }}</option>
                }
              </select>
            </label>
            <label>
              <span>{{ t('frontOffice.roomMove.moveDateTime', 'Move Date Time') }}</span>
              <input name="moveDateTimeLocal" type="datetime-local" [(ngModel)]="moveDateTimeLocal" [min]="moveDateMinLocal()" [max]="moveDateMaxLocal()" />
            </label>
            <label class="span-full">
              <span>{{ t('frontOffice.common.remarks', 'Remarks') }}</span>
              <textarea name="moveRemarks" [(ngModel)]="moveRemarks"></textarea>
            </label>
            <label class="check-field"><input type="checkbox" name="markOldRoomDirty" [(ngModel)]="markOldRoomDirty" /> {{ t('frontOffice.roomMove.markOldDirty', 'Mark old room as Dirty') }}</label>
            <label class="check-field"><input type="checkbox" name="notifyHousekeeping" [(ngModel)]="notifyHousekeeping" /> {{ t('frontOffice.roomMove.recordHousekeepingFollowUp', 'Record housekeeping follow-up') }}</label>
          </section>
        </section>

        @if (roomMoveWarnings().length > 0) {
          <section class="warning-list">
            @for (warning of roomMoveWarnings(); track warning) {
              <p>{{ warning }}</p>
            }
          </section>
        }

        @if (successMessage) {
          <section class="success-message">{{ successMessage }}</section>
        }
        @if (errorMessage && options) {
          <section class="drawer-error">{{ errorMessage }}</section>
        }
      }
    </app-common-drawer>
  `,
  styles: [`
    .drawer-status,
    .drawer-error,
    .success-message,
    .warning-list {
      border-radius: 7px;
      padding: 9px 11px;
      font-size: 12px;
      font-weight: 800;
    }

    .drawer-status {
      border: 1px solid #d8e8f7;
      background: #f2f7fc;
      color: #245f90;
    }

    .drawer-error {
      border: 1px solid #f3b8ad;
      background: #fff3f0;
      color: #8a1f11;
      margin: 0;
    }

    .success-message {
      border: 1px solid #b8e2d1;
      background: #f3fbf7;
      color: #155947;
    }

    .warning-list {
      display: grid;
      gap: 4px;
      border: 1px solid #efd7a0;
      background: #fff9e9;
      color: #735312;
    }

    .warning-list p,
    .review-panel p {
      margin: 0;
    }

    .booking-summary,
    .filter-row,
    .review-grid,
    .move-form {
      display: grid;
      gap: 10px;
    }

    .booking-summary {
      grid-template-columns: repeat(4, minmax(0, 1fr));
      border: 1px solid #b8c0c5;
      border-radius: 7px;
      background: #fff;
      padding: 10px;
    }

    .summary-current-room {
      grid-column: 1 / -1;
      border-top: 1px solid #bfc3c6;
      padding-top: 8px;
    }

    .booking-summary div {
      display: grid;
      min-width: 0;
      gap: 3px;
    }

    .booking-summary span,
    .drawer-field span,
    .filter-row span,
    .move-form span {
      overflow: hidden;
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .booking-summary strong {
      overflow: hidden;
      color: #005a8f;
      font-size: 13px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .summary-current-room strong {
      color: #005a8f;
      font-size: 16px;
    }

    .drawer-field,
    .filter-row label,
    .move-form label {
      display: grid;
      min-width: 0;
      gap: 5px;
      color: #334155;
      font-size: 12px;
      font-weight: 800;
    }

    .filter-row {
      grid-template-columns: 1.35fr repeat(3, minmax(0, 1fr));
      margin-top: 10px;
    }

    input,
    select,
    textarea {
      box-sizing: border-box;
      width: 100%;
      min-height: 34px;
      border: 1px solid #c7d2df;
      border-radius: 7px;
      background: #fff;
      color: #17202a;
      padding: 0 10px;
      font: inherit;
    }

    input:focus,
    select:focus,
    textarea:focus {
      border-color: #2b6fa9;
      outline: 2px solid rgba(31, 94, 153, 0.16);
      outline-offset: 1px;
    }

    textarea {
      min-height: 72px;
      padding-top: 8px;
      resize: vertical;
    }

    .room-section {
      display: flex;
      min-height: 0;
      flex-direction: column;
      margin-top: 12px;
      border: 1px solid #b8c0c5;
      background: #fff;
    }

    .room-list-toolbar {
      display: flex;
      height: 38px;
      min-height: 38px;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      padding: 0 5px;
      border-bottom: 1px solid #aeb4b8;
      background: #f7f7f7;
    }

    .scroll-button {
      display: inline-flex;
      height: 32px;
      align-items: center;
      gap: 6px;
      padding: 0 13px;
      border: 1px solid #8cc7eb;
      border-radius: 4px;
      background: #e8f5fc;
      color: #005f92;
      cursor: pointer;
      font: inherit;
      font-weight: 700;
    }

    .scroll-button:hover,
    .scroll-button:focus-visible {
      border-color: #4ba5d8;
      background: #d9f0fb;
      outline: 2px solid #bfe6f8;
      outline-offset: 1px;
    }

    .scroll-button span {
      color: #0088c9;
      font-size: 25px;
      font-weight: 700;
      line-height: 1;
    }

    .scroll-button strong {
      font-size: 11px;
      line-height: 1;
      white-space: nowrap;
    }

    .worksheet-title {
      display: flex;
      min-width: 0;
      flex: 1 1 auto;
      align-items: center;
      justify-content: center;
      gap: 8px;
      color: #005a8f;
      font-size: 16px;
      font-weight: 500;
      text-align: center;
    }

    .worksheet-title small {
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 800;
    }

    .room-table-wrap {
      max-height: 272px;
      overflow: auto;
      background: #fff;
    }

    .room-table {
      width: 100%;
      min-width: 1110px;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      color: #111;
      font-size: 11px;
    }

    .room-table th {
      height: 36px;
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

    .room-table td {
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

    .room-table th:last-child,
    .room-table td:last-child {
      border-right: 0;
    }

    .room-table thead th:nth-child(1),
    .room-table tbody tr:not(.empty-row) td:nth-child(1) {
      position: sticky;
      left: 0;
      z-index: 3;
      background: inherit;
      box-shadow: 1px 0 0 #aeb4b8;
    }

    .room-table thead th:nth-child(1) {
      z-index: 5;
      background: #f7f7f7;
    }

    .room-table tbody tr {
      height: 34px;
      background: #fff;
      cursor: pointer;
    }

    .room-table tbody tr:nth-child(even) {
      background: #f3f3f3;
    }

    .room-table tbody tr:hover:not(.room-row-blocked):not(.selected) {
      background: #eaf6fd;
    }

    .room-table tbody tr:hover:not(.room-row-blocked):not(.selected) td:nth-child(1) {
      background: #eaf6fd;
    }

    .room-table tbody tr.selected,
    .room-table tbody tr[aria-selected="true"] {
      background: #2d86b7;
      color: #fff;
    }

    .room-table tbody tr.selected td,
    .room-table tbody tr[aria-selected="true"] td {
      background: #2d86b7;
      color: #fff;
    }

    .room-table tbody tr:focus-visible {
      outline: 2px solid #0097c9;
      outline-offset: -2px;
    }

    .room-row-blocked {
      cursor: default !important;
      opacity: 0.72;
    }

    .room-no,
    .action-cell {
      font-weight: 800 !important;
    }

    .status-chip {
      display: inline-flex;
      max-width: 100%;
      align-items: center;
      border-radius: 4px;
      padding: 3px 6px;
      overflow: hidden;
      font-size: 11px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .status-chip.good {
      background: #e8f7f0;
      color: #146348;
    }

    .status-chip.warn {
      background: #fff5d6;
      color: #815d0c;
    }

    .status-chip.danger {
      background: #fff0ed;
      color: #9b2617;
    }

    .status-chip.neutral {
      background: #eef2f6;
      color: #475569;
    }

    .room-table tr.selected .status-chip {
      border: 1px solid rgba(255, 255, 255, 0.42);
      background: rgba(255, 255, 255, 0.16);
      color: #fff;
    }

    .empty-row td {
      height: 42px;
      color: #4f5d66;
      text-align: center;
      cursor: default;
    }

    .review-grid {
      grid-template-columns: minmax(0, 0.9fr) minmax(0, 1.1fr);
      margin-top: 12px;
    }

    .review-panel,
    .move-form {
      border: 1px solid #d9e2ee;
      border-radius: 7px;
      background: #fff;
      padding: 10px;
    }

    .review-panel header {
      display: grid;
      gap: 3px;
      margin-bottom: 9px;
    }

    .review-panel h3 {
      margin: 0;
      color: #142033;
      font-size: 14px;
      font-weight: 850;
    }

    .review-panel header span {
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 850;
      text-transform: uppercase;
    }

    dl {
      display: grid;
      gap: 8px;
      margin: 0;
    }

    dl div {
      display: grid;
      grid-template-columns: 118px minmax(0, 1fr);
      gap: 8px;
    }

    dt {
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 850;
    }

    dd {
      margin: 0;
      color: #17202a;
      font-weight: 850;
    }

    .move-form {
      grid-template-columns: repeat(2, minmax(0, 1fr));
    }

    .span-full,
    .check-field {
      grid-column: 1 / -1;
    }

    .check-field {
      display: flex !important;
      align-items: center;
      gap: 8px;
      color: #344054;
    }

    .check-field input {
      width: 16px;
      min-height: 16px;
    }

    label b {
      color: #b00020;
    }

    @media (max-width: 760px) {
      .booking-summary,
      .filter-row,
      .review-grid,
      .move-form {
        grid-template-columns: 1fr;
      }

      .summary-current-room,
      .span-full,
      .check-field {
        grid-column: auto;
      }

      .room-list-toolbar {
        height: auto;
        flex-wrap: wrap;
        padding: 5px;
      }

      .worksheet-title {
        order: -1;
        width: 100%;
        flex: 0 0 100%;
      }
    }
  `],
})
export class RoomMoveDrawerComponent implements OnInit, OnChanges {
  private readonly roomMove = inject(RoomMoveService);
  private readonly translations = inject(TranslationService);

  @ViewChild('availableRoomsWrap') private availableRoomsWrap?: ElementRef<HTMLElement>;

  @Input() bookingId = '';
  @Output() close = new EventEmitter<void>();
  @Output() completed = new EventEmitter<RoomMoveOperationResponse>();

  options: RoomMoveOptions | null = null;
  selectedAssignmentId = '';
  search = '';
  roomFloorFilter = '';
  roomTypeFilter = '';
  availabilityFilter: 'all' | 'eligible' | 'blocked' = 'eligible';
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
  submitting = false;
  errorMessage = '';
  successMessage = '';

  ngOnInit() {
    this.openBooking(this.bookingId);
  }

  ngOnChanges(changes: SimpleChanges) {
    if (changes['bookingId'] && !changes['bookingId'].firstChange) {
      this.openBooking(this.bookingId);
    }
  }

  openBooking(bookingId: string, preserveSuccess = false) {
    const normalizedBookingId = bookingId.trim();
    if (!normalizedBookingId) {
      this.errorMessage = this.t('validation.bookingRequired', 'Booking is required.');
      return;
    }

    this.loading = true;
    this.errorMessage = '';
    if (!preserveSuccess) {
      this.successMessage = '';
    }
    this.roomMove.roomMoveOptions(normalizedBookingId, {
      currentRoomAssignmentId: this.selectedAssignmentId || null,
    }).subscribe({
      next: options => {
        this.options = normalizeRoomMoveOptions(options);
        this.selectedAssignmentId = this.options.currentAssignment.assignmentId;
        this.newRoomId = '';
        this.search = '';
        this.moveReason = this.moveReason || this.options.allowedReasons[0] || '';
        this.moveDateTimeLocal = clampLocalInput(
          toLocalInput(this.options.defaults.moveDateTimeUtc),
          this.moveDateMinLocal(this.options),
          this.moveDateMaxLocal(this.options)
        );
        this.markOldRoomDirty = this.options.defaults.markOldRoomDirty;
        this.notifyHousekeeping = this.options.defaults.notifyHousekeeping;
        this.createMaintenanceRequest = this.options.defaults.createMaintenanceRequest;
        this.rateDifferenceAmount = this.options.pricingImpact.rateDifferenceAmount;
        this.chargeAmount = this.options.pricingImpact.chargeAmount;
        this.refundAmount = this.options.pricingImpact.refundAmount;
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.roomMove.optionsLoadFailed', 'Unable to load room move options.'));
        this.loading = false;
      },
    });
  }

  assignmentChanged(assignmentId: string) {
    if (!assignmentId || !this.options || assignmentId === this.options.currentAssignment.assignmentId) {
      return;
    }

    this.selectedAssignmentId = assignmentId;
    this.newRoomId = '';
    this.openBooking(this.bookingId);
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

  scrollRoomColumns(direction: 'left' | 'right') {
    const target = this.availableRoomsWrap?.nativeElement;
    if (!target) {
      return;
    }

    const distance = Math.max(240, Math.floor(target.clientWidth * 0.72));
    target.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
  }

  selectRoom(room: RoomMoveAvailableRoom) {
    if (!room.isEligible) {
      return;
    }

    this.newRoomId = room.roomId;
  }

  eligibleRoomCount() {
    return (this.options?.availableRooms ?? []).filter(room => room.isEligible).length;
  }

  canSubmit() {
    return !this.submitting
      && Boolean(this.options)
      && Boolean(this.selectedAssignmentId)
      && Boolean(this.selectedRoom()?.isEligible)
      && Boolean(this.moveReason.trim())
      && !this.moveDateTimeIssue();
  }

  confirmMove() {
    if (!this.options || !this.canSubmit()) {
      return;
    }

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
        this.submitting = false;
        this.successMessage = response.message || this.t('frontOffice.roomMove.moveSuccess', 'Room moved successfully.');
        this.completed.emit(response);
        this.openBooking(this.bookingId, true);
      },
      error: error => {
        this.submitting = false;
        this.errorMessage = apiMessage(error, this.t('frontOffice.roomMove.moveFailed', 'Unable to move room.'));
      },
    });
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
    return warnings;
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

  drawerSubtitle() {
    if (this.loading) {
      return this.t('common.loading', 'Loading');
    }
    if (!this.options) {
      return this.bookingId;
    }

    return `${this.options.bookingNumber} | ${this.options.guestName || '--'} | ${this.options.currentAssignment.roomNumber}`;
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

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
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
