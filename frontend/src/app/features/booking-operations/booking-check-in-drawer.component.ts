import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type {
  AssignableRoom,
  BookingRoomLineAssignment,
  CheckInReadiness,
  CheckInResponse,
  RoomAssignmentOptions,
} from '../../core/models/check-in.model';
import type { BookingOperationsListRow } from '../../core/models/booking-operations.model';
import { CheckInService } from '../../core/services/check-in.service';
import { TranslationService } from '../../core/services/translation.service';
import { CommonDrawerComponent } from '../../shared/components/common-drawer/common-drawer.component';
import { catchError, forkJoin, of } from 'rxjs';

@Component({
  selector: 'app-booking-check-in-drawer',
  standalone: true,
  imports: [CommonModule, FormsModule, CommonDrawerComponent],
  template: `
    <app-common-drawer
      [open]="!!booking"
      width="min(860px, calc(100vw - 66px))"
      [title]="t('frontOffice.arrivals.completeCheckIn', 'Complete Check-in')"
      [subtitle]="drawerSubtitle()"
      [primaryActionLabel]="actionLoading ? t('frontOffice.arrivals.checkingIn', 'Checking in...') : t('frontOffice.arrivals.completeCheckIn', 'Complete Check-in')"
      [primaryActionDisabled]="!canCompleteCheckIn()"
      [closeLabel]="t('frontOffice.common.close', 'Close')"
      (closed)="close.emit()"
      (primaryAction)="completeCheckIn()"
    >
      <button drawer-actions type="button" (click)="close.emit()">{{ t('common.cancel', 'Cancel') }}</button>
      <button drawer-actions type="button" [disabled]="loading || actionLoading" (click)="load()">{{ t('frontOffice.common.refresh', 'Refresh') }}</button>
      <button drawer-actions type="button" [disabled]="!booking" (click)="openFullCheckIn.emit(booking!.bookingId)">{{ t('frontOffice.arrivals.openFullCheckIn', 'Open Full Check-in') }}</button>
      @if (hasPendingBalance()) {
        <button drawer-actions type="button" [disabled]="actionLoading" (click)="collectBalance.emit(booking!.bookingId)">{{ t('frontOffice.arrivals.collectBalance', 'Collect Balance') }}</button>
      }

      @if (loading) {
        <section class="drawer-status">{{ t('frontOffice.arrivals.loadingCheckIn', 'Loading check-in details...') }}</section>
      } @else if (errorMessage && !options) {
        <section class="drawer-error">{{ errorMessage }}</section>
      } @else if (booking && options) {
        @if (errorMessage) {
          <section class="drawer-error">{{ errorMessage }}</section>
        }

        <section class="checkin-summary">
          <div>
            <span>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</span>
            <strong>{{ options.booking.bookingNumber || booking.bookingNumber }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
            <strong>{{ options.booking.primaryGuestName || booking.primaryGuestName || '--' }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.stay', 'Stay') }}</span>
            <strong>{{ options.booking.checkInDate }} - {{ options.booking.checkoutDate }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.room', 'Room') }}</span>
            <strong>{{ roomSummary() }}</strong>
          </div>
          <div>
            <span>{{ t('payment.status', 'Payment Status') }}</span>
            <strong>{{ label(options.booking.paymentStatus) }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
            <strong [class.amount-due]="hasPendingBalance()">{{ money(options.booking.balanceAmount) }}</strong>
          </div>
        </section>

        @if (readiness) {
          <section class="drawer-section">
            <header>
              <h3>{{ t('frontOffice.arrivals.readiness', 'Readiness') }}</h3>
              <span [class.ready]="readiness.canCheckIn">{{ readiness.canCheckIn ? t('frontOffice.arrivals.readyToCheckIn', 'Ready') : t('frontOffice.arrivals.needsAttention', 'Needs attention') }}</span>
            </header>
            <section class="readiness-list">
              @for (item of readiness.checklist; track item.code) {
                <div [class.ready]="item.status === 'Ready' || item.status === 'Passed'">
                  <strong>{{ item.label }}</strong>
                  <span>{{ item.message || item.status }}</span>
                </div>
              }
            </section>
            @if (readiness.issues.length) {
              <section class="issue-list">
                @for (issue of readiness.issues; track issue.code) {
                  <p>{{ issue.message }}</p>
                }
              </section>
            }
            @if (readiness.warnings.length) {
              <section class="warning-list">
                @for (warning of readiness.warnings; track warning.code) {
                  <p>{{ warning.message }}</p>
                }
              </section>
            }
          </section>
        }

        <section class="drawer-section">
          <header>
            <h3>{{ t('frontOffice.arrivals.roomAssignment', 'Room Assignment') }}</h3>
            <span>{{ assignedRoomCount() }} / {{ requiredRoomCount() }}</span>
          </header>

          <section class="line-list">
            @for (line of options.roomLines; track line.bookingRoomLineId) {
              <button
                type="button"
                [class.active]="selectedLineId === line.bookingRoomLineId"
                (click)="selectLine(line)"
              >
                <strong>{{ line.roomTypeName }}</strong>
                <span>{{ line.assignedRooms }} / {{ line.numberOfRooms }} {{ t('frontOffice.common.rooms', 'rooms') }}</span>
                <small>{{ assignedRoomsText(line) }}</small>
              </button>
            }
          </section>

          @if (selectedLine(); as line) {
            @if (line.assignedRooms < line.numberOfRooms) {
              <section class="room-grid">
                @for (room of roomsForSelectedLine(); track room.roomId) {
                  <button
                    type="button"
                    class="room-tile"
                    [class.active]="selectedRoomId === room.roomId"
                    [class.blocked]="!canSelectRoom(room)"
                    [disabled]="!canSelectRoom(room)"
                    [title]="room.blockedReason || t('frontOffice.arrivals.eligible', 'Eligible')"
                    (click)="selectRoom(room)"
                  >
                    <strong>{{ room.roomNumber }}</strong>
                    <span>{{ room.floorName || room.buildingName || room.roomTypeName }}</span>
                    <small>{{ room.occupancyStatus }} / {{ room.housekeepingStatus }}</small>
                  </button>
                }
              </section>
              @if (!roomsForSelectedLine().length) {
                <p class="muted-text">{{ t('frontOffice.arrivals.noRoomsForType', 'No rooms found for this room type.') }}</p>
              }
            }
          }

          <div class="drawer-actions-row">
            <button type="button" class="secondary-btn" [disabled]="!canAssignRoom()" (click)="assignRoom()">{{ assignRoomButtonText() }}</button>
          </div>
        </section>

        <section class="drawer-section">
          <header>
            <h3>{{ t('frontOffice.arrivals.verification', 'Verification') }}</h3>
          </header>

          @if (hasPendingBalance()) {
            <section class="balance-box">
              <div>
                <span>{{ t('frontOffice.common.pendingBalance', 'Pending Balance') }}</span>
                <strong>{{ money(options.booking.balanceAmount) }}</strong>
              </div>
              <label class="checkbox-row">
                <input type="checkbox" [(ngModel)]="balanceAllowed" name="checkInBalanceAllowed" />
                <span>{{ t('frontOffice.arrivals.allowBalance', 'Allow check-in with balance') }}</span>
              </label>
              @if (balanceAllowed) {
                <label class="drawer-field">
                  <span>{{ t('frontOffice.arrivals.balanceAllowedReason', 'Balance Allowed Reason') }}</span>
                  <textarea rows="2" [(ngModel)]="balanceAllowedReason" name="checkInBalanceAllowedReason" [placeholder]="t('frontOffice.arrivals.balanceReasonPlaceholder', 'Manager approval or reason')"></textarea>
                </label>
              }
            </section>
          }

          <label class="checkbox-row">
            <input type="checkbox" [(ngModel)]="guestDocumentsVerified" name="checkInGuestDocumentsVerified" />
            <span>{{ t('frontOffice.arrivals.documentsVerified', 'Guest identity/document details verified') }}</span>
          </label>

          <label class="checkbox-row">
            <input type="checkbox" [(ngModel)]="overrideHousekeeping" name="checkInOverrideHousekeeping" />
            <span>{{ t('frontOffice.arrivals.overrideHousekeeping', 'Override housekeeping block') }}</span>
          </label>

          <label class="drawer-field">
            <span>{{ t('master.remarks', 'Remarks') }}</span>
            <textarea rows="3" [(ngModel)]="remarks" name="checkInRemarks" [placeholder]="t('frontOffice.arrivals.notesPlaceholder', 'Assignment or check-in notes')"></textarea>
          </label>
        </section>
      }
    </app-common-drawer>
  `,
  styles: [`
    .drawer-status,
    .drawer-error {
      padding: 10px 12px;
      border: 1px solid #c8d8e0;
      background: #fff;
      color: #324357;
      font-weight: 700;
    }

    .drawer-error {
      border-color: #e3b6b6;
      background: #fff5f5;
      color: #9f1d1d;
    }

    .checkin-summary {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 8px;
      margin-bottom: 10px;
    }

    .checkin-summary div,
    .drawer-section {
      border: 1px solid #c8d8e0;
      background: #fff;
    }

    .checkin-summary div {
      display: grid;
      gap: 4px;
      min-height: 58px;
      padding: 8px 10px;
    }

    .checkin-summary span,
    .drawer-field span,
    .checkbox-row span {
      color: #586b7c;
      font-size: 11px;
      font-weight: 700;
    }

    .checkin-summary strong {
      min-width: 0;
      overflow: hidden;
      color: #102941;
      font-size: 13px;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .amount-due {
      color: #9f5a00 !important;
    }

    .drawer-section {
      display: grid;
      gap: 10px;
      margin-top: 10px;
      padding: 10px;
    }

    .drawer-section header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      border-bottom: 1px solid #e0e7ed;
      padding-bottom: 7px;
    }

    .drawer-section h3 {
      margin: 0;
      color: #0f2c45;
      font-size: 14px;
      font-weight: 800;
    }

    .drawer-section header span {
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 800;
    }

    .drawer-section header span.ready {
      color: #1d6f43;
    }

    .readiness-list {
      display: grid;
      gap: 6px;
    }

    .readiness-list div {
      display: flex;
      min-height: 32px;
      align-items: center;
      justify-content: space-between;
      gap: 10px;
      border: 1px solid #e3e8ee;
      border-left: 3px solid #cbd5e1;
      background: #fafbfc;
      padding: 6px 8px;
    }

    .readiness-list div.ready {
      border-color: #b8e2d1;
      border-left-color: #2f9f69;
      background: #f3fbf7;
    }

    .readiness-list strong,
    .readiness-list span {
      font-size: 11px;
    }

    .issue-list,
    .warning-list {
      display: grid;
      gap: 4px;
    }

    .issue-list p,
    .warning-list p {
      margin: 0;
      border: 1px solid #e3b6b6;
      background: #fff5f5;
      padding: 6px 8px;
      color: #9f1d1d;
      font-weight: 700;
    }

    .warning-list p {
      border-color: #f1d399;
      background: #fff9ea;
      color: #8a5a00;
    }

    .line-list,
    .room-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
      gap: 7px;
    }

    .line-list button,
    .room-tile {
      display: grid;
      min-height: 62px;
      gap: 3px;
      border: 1px solid #c9d5dd;
      background: #f9fbfd;
      padding: 8px;
      color: #102941;
      cursor: pointer;
      text-align: left;
    }

    .line-list button.active,
    .room-tile.active {
      border-color: #0078b7;
      background: #e8f5fc;
      box-shadow: inset 3px 0 0 #0078b7;
    }

    .room-tile.blocked {
      background: #f6f6f6;
      color: #7a7a7a;
    }

    .line-list strong,
    .room-tile strong {
      font-size: 13px;
      font-weight: 800;
    }

    .line-list span,
    .line-list small,
    .room-tile span,
    .room-tile small,
    .muted-text {
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 700;
    }

    .drawer-actions-row {
      display: flex;
      justify-content: flex-end;
    }

    .secondary-btn {
      min-height: 32px;
      border: 1px solid #9eb1bb;
      background: linear-gradient(#fff, #eef2f4);
      padding: 0 12px;
      color: #005a7f;
      cursor: pointer;
      font-weight: 800;
    }

    .secondary-btn:disabled {
      cursor: default;
      opacity: 0.55;
    }

    .balance-box {
      display: grid;
      gap: 8px;
      border: 1px solid #f1d399;
      background: #fff9ea;
      padding: 9px;
    }

    .balance-box div {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 10px;
    }

    .checkbox-row,
    .drawer-field {
      display: grid;
      gap: 5px;
    }

    .checkbox-row {
      grid-template-columns: auto minmax(0, 1fr);
      align-items: center;
    }

    .drawer-field textarea {
      min-height: 62px;
      resize: vertical;
    }

    .drawer-field textarea,
    .drawer-field input {
      border: 1px solid #b7c4ce;
      background: #fff;
      padding: 7px 8px;
      color: #111;
      font: inherit;
    }

    @media (max-width: 900px) {
      .checkin-summary {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
    }

    @media (max-width: 620px) {
      .checkin-summary {
        grid-template-columns: 1fr;
      }
    }
  `],
})
export class BookingCheckInDrawerComponent implements OnChanges {
  private readonly checkInApi = inject(CheckInService);
  private readonly translations = inject(TranslationService);

  @Input() booking: BookingOperationsListRow | null = null;

  @Output() close = new EventEmitter<void>();
  @Output() completed = new EventEmitter<CheckInResponse>();
  @Output() collectBalance = new EventEmitter<string>();
  @Output() openFullCheckIn = new EventEmitter<string>();

  options: RoomAssignmentOptions | null = null;
  readiness: CheckInReadiness | null = null;
  loading = false;
  actionLoading = false;
  errorMessage = '';
  selectedLineId = '';
  selectedRoomId = '';
  guestDocumentsVerified = false;
  balanceAllowed = false;
  balanceAllowedReason = '';
  overrideHousekeeping = false;
  remarks = '';

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['booking'] && this.booking) {
      this.resetState();
      this.load();
    }
  }

  load(): void {
    if (!this.booking) return;
    this.errorMessage = '';
    this.loading = true;
    forkJoin({
      options: this.checkInApi.roomAssignmentOptions(this.booking.bookingId),
      readiness: this.checkInApi.readiness(this.booking.bookingId).pipe(catchError(() => of(null))),
    }).subscribe({
      next: result => {
        this.options = result.options;
        this.readiness = result.readiness;
        this.selectedLineId = this.defaultSelectedLineId(result.options);
        this.selectedRoomId = '';
        if (!this.hasPendingBalance()) {
          this.balanceAllowed = false;
          this.balanceAllowedReason = '';
        }
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.optionsLoadFailed', 'Unable to load room assignment options.'));
        this.loading = false;
      },
    });
  }

  selectLine(line: BookingRoomLineAssignment): void {
    this.selectedLineId = line.bookingRoomLineId;
    this.selectedRoomId = '';
  }

  selectRoom(room: AssignableRoom): void {
    if (!this.canSelectRoom(room)) return;
    this.selectedRoomId = room.roomId;
  }

  canSelectRoom(room: AssignableRoom): boolean {
    return room.isEligible || (this.overrideHousekeeping && this.isHousekeepingBlock(room));
  }

  selectedLine(): BookingRoomLineAssignment | null {
    return this.options?.roomLines.find(line => line.bookingRoomLineId === this.selectedLineId) ?? null;
  }

  roomsForSelectedLine(): AssignableRoom[] {
    const line = this.selectedLine();
    if (!line || !this.options) return [];
    return this.options.rooms.filter(room => room.roomTypeId === line.roomTypeId);
  }

  canAssignRoom(): boolean {
    if (!this.options || !this.selectedLineId || !this.selectedRoomId || this.actionLoading) return false;
    const line = this.selectedLine();
    if (!line || line.assignedRooms >= line.numberOfRooms) return false;
    return !line.assignments.some(assignment => assignment.roomId === this.selectedRoomId);
  }

  assignRoom(): void {
    if (!this.booking || !this.canAssignRoom()) return;
    this.errorMessage = '';
    this.actionLoading = true;
    this.checkInApi.assignRoom(this.booking.bookingId, {
      bookingRoomLineId: this.selectedLineId,
      roomId: this.selectedRoomId,
      replaceExistingAssignment: true,
      overrideHousekeeping: this.overrideHousekeeping,
      remarks: this.remarks,
    }).subscribe({
      next: () => {
        this.actionLoading = false;
        this.load();
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.assignFailed', 'Room could not be assigned.'));
        this.actionLoading = false;
      },
    });
  }

  canCompleteCheckIn(): boolean {
    if (!this.booking || !this.options || this.actionLoading || this.loading) return false;
    if (this.options.booking.bookingStatus !== 'Confirmed') return false;
    if (!this.guestDocumentsVerified) return false;
    if (this.hasPendingBalance() && (!this.balanceAllowed || !this.balanceAllowedReason.trim())) return false;
    return this.assignedRoomCount() >= this.requiredRoomCount() || Boolean(this.selectedRoomId);
  }

  completeCheckIn(): void {
    if (!this.booking || !this.options || !this.canCompleteCheckIn()) return;
    this.errorMessage = '';
    this.actionLoading = true;
    const line = this.selectedLine();
    const shouldAssignDuringCheckIn = Boolean(
      this.selectedRoomId &&
      line &&
      line.assignedRooms < line.numberOfRooms &&
      !line.assignments.some(assignment => assignment.roomId === this.selectedRoomId)
    );

    this.checkInApi.checkIn(this.booking.bookingId, {
      bookingRoomLineId: shouldAssignDuringCheckIn ? this.selectedLineId : null,
      roomId: shouldAssignDuringCheckIn ? this.selectedRoomId : null,
      bookingRowVersion: this.readiness?.rowVersion || this.options.booking.rowVersion || this.booking.rowVersion || null,
      guestDocumentsVerified: this.guestDocumentsVerified,
      identityVerified: this.guestDocumentsVerified,
      paymentVerified: !this.hasPendingBalance(),
      balanceAllowed: this.balanceAllowed,
      balanceAllowedReason: this.balanceAllowedReason,
      overrideHousekeeping: this.overrideHousekeeping,
      remarks: this.remarks,
    }).subscribe({
      next: response => {
        this.actionLoading = false;
        this.completed.emit(response);
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.checkInFailed', 'Check-in could not be completed.'));
        this.actionLoading = false;
      },
    });
  }

  hasPendingBalance(): boolean {
    return Number(this.options?.booking.balanceAmount ?? this.booking?.balanceAmount ?? 0) > 0;
  }

  assignedRoomCount(): number {
    return this.options?.booking.assignedRooms ?? this.options?.roomLines.reduce((sum, line) => sum + line.assignedRooms, 0) ?? 0;
  }

  requiredRoomCount(): number {
    return this.options?.booking.requiredRooms ?? this.options?.roomLines.reduce((sum, line) => sum + line.numberOfRooms, 0) ?? 0;
  }

  roomSummary(): string {
    const booking = this.options?.booking;
    const rooms = booking?.assignedRoomNumbers || this.booking?.roomNumberSummary || '';
    const type = booking?.roomTypeNames || this.booking?.roomTypeSummary || this.booking?.roomSummary || '';
    return [rooms, type].filter(Boolean).join(' | ') || '--';
  }

  assignedRoomsText(line: BookingRoomLineAssignment): string {
    return line.assignments.map(assignment => assignment.roomNumber).join(', ') || this.t('frontOffice.arrivals.pendingAssignment', 'Pending assignment');
  }

  assignRoomButtonText(): string {
    const line = this.selectedLine();
    if (!line) return this.t('frontOffice.arrivals.assignRoom', 'Assign Room');
    if (line.assignedRooms >= line.numberOfRooms) return this.t('frontOffice.arrivals.roomAssignedButton', 'Room Assigned');
    if (this.selectedRoomId && line.assignments.some(assignment => assignment.roomId === this.selectedRoomId)) return this.t('frontOffice.arrivals.alreadyAssigned', 'Already Assigned');
    return line.assignedRooms > 0 ? this.t('frontOffice.arrivals.changeRoom', 'Change Room') : this.t('frontOffice.arrivals.assignRoom', 'Assign Room');
  }

  drawerSubtitle(): string {
    if (!this.booking) return '';
    return `${this.booking.bookingNumber} | ${this.booking.primaryGuestName || '--'} | ${this.booking.checkInDate}`;
  }

  money(value: number | null | undefined): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  label(value?: string | null): string {
    if (!value) return '--';
    return this.translations.translateOrDefault(`status.booking.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  t(key: string, fallback: string): string {
    return this.translations.translateOrDefault(key, fallback);
  }

  private resetState(): void {
    this.options = null;
    this.readiness = null;
    this.loading = false;
    this.actionLoading = false;
    this.errorMessage = '';
    this.selectedLineId = '';
    this.selectedRoomId = '';
    this.guestDocumentsVerified = false;
    this.balanceAllowed = false;
    this.balanceAllowedReason = '';
    this.overrideHousekeeping = false;
    this.remarks = '';
  }

  private defaultSelectedLineId(options: RoomAssignmentOptions): string {
    return options.roomLines.find(line => line.assignedRooms < line.numberOfRooms)?.bookingRoomLineId
      || options.roomLines[0]?.bookingRoomLineId
      || '';
  }

  private isHousekeepingBlock(room: AssignableRoom): boolean {
    return (room.blockedReason || '').toLowerCase().includes('housekeeping');
  }
}

function enumKey(value: string): string {
  return value.replace(/[^a-z0-9]/gi, '');
}

function apiMessage(error: unknown, fallback: string): string {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}
