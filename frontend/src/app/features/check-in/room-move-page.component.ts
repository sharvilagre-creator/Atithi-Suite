import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { InHouseGuest } from '../../core/models/check-in.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { RoomMoveHistoryItem, RoomMoveOptions } from '../../core/models/room-move.model';
import { CheckInService } from '../../core/services/check-in.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomMoveService } from '../../core/services/room-move.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-room-move-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="ops-page">
      <header class="ops-header">
        <div>
          <h1>{{ t('frontOffice.roomMove.title', 'Room Move') }}</h1>
          <p>{{ t('frontOffice.roomMove.subtitle', 'Move a checked-in guest from one physical room to another.') }}</p>
        </div>
      </header>

      <section class="lookup">
        <label>
          <span>{{ t('frontOffice.roomMove.bookingId', 'Booking Id') }}</span>
          <input [(ngModel)]="bookingId" name="bookingId" [placeholder]="t('frontOffice.roomMove.bookingGuid', 'Booking guid')" />
        </label>
        <label>
          <span>{{ t('frontOffice.roomMove.roomSearch', 'Room search') }}</span>
          <input [(ngModel)]="search" name="search" [placeholder]="t('frontOffice.roomMove.roomNumber', 'Room number')" (keyup.enter)="load()" />
        </label>
        <button type="button" class="primary-btn" (click)="load()" [disabled]="loading || !bookingId">{{ t('frontOffice.common.load', 'Load') }}</button>
      </section>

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
              <span>{{ inHouseGuests.length }} {{ t('frontOffice.common.visible', 'visible') }}</span>
              <strong>{{ inHouseTotalCount }} {{ t('frontOffice.common.total', 'total') }}</strong>
            </div>
          </header>

          <div class="guest-filters">
            <label>
              <span>{{ t('master.hotel', 'Hotel') }}</span>
              <select [(ngModel)]="hotelId" name="hotelId" (ngModelChange)="filterInHouseGuests()">
                <option value="">{{ t('master.selectHotel', 'Select hotel') }}</option>
                @for (hotel of hotels; track hotel.id) {
                  <option [value]="hotel.id">{{ hotel.name }}</option>
                }
              </select>
            </label>
            <label>
              <span>{{ t('frontOffice.common.date', 'Date') }}</span>
              <input type="date" [(ngModel)]="inHouseDate" name="inHouseDate" (ngModelChange)="filterInHouseGuests()" />
            </label>
            <label>
              <span>{{ t('frontOffice.roomMove.guestSearch', 'Guest search') }}</span>
              <input
                type="search"
                [(ngModel)]="guestSearch"
                name="guestSearch"
                [placeholder]="t('frontOffice.common.searchBookingGuestMobile', 'Booking, guest, mobile')"
                (keyup.enter)="filterInHouseGuests()"
              />
            </label>
            <button type="button" class="primary-btn" (click)="filterInHouseGuests()" [disabled]="guestLoading || !hotelId">{{ t('common.search', 'Search') }}</button>
          </div>

          @if (guestLoading) {
            <p class="muted">{{ t('frontOffice.inHouse.loading', 'Loading in-house guests...') }}</p>
          } @else if (inHouseGuests.length === 0) {
            <app-amenity-empty-state [title]="t('frontOffice.inHouse.emptyTitle', 'No in-house guests found')" [message]="t('frontOffice.roomMove.emptyGuestsMessage', 'Checked-in guests for the selected hotel and date will appear here.')" />
          } @else {
            <div class="guest-table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.common.booking', 'Booking') }}</th>
                    <th>{{ t('frontOffice.common.guest', 'Guest') }}</th>
                    <th>{{ t('frontOffice.roomMove.currentRoom', 'Current Room') }}</th>
                    <th>{{ t('master.roomType', 'Room Type') }}</th>
                    <th>{{ t('frontOffice.common.checkout', 'Checkout') }}</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  @for (guest of inHouseGuests; track guest.bookingId) {
                    <tr>
                      <td>{{ guest.bookingNumber }}</td>
                      <td>
                        <strong>{{ guest.guestName }}</strong>
                        <span>{{ guest.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</span>
                      </td>
                      <td>{{ guest.roomNumbers || '--' }}</td>
                      <td>{{ guest.roomTypeNames || '--' }}</td>
                      <td>{{ guest.checkoutDate | date: 'mediumDate' }}</td>
                      <td>
                        <button type="button" class="secondary-btn" (click)="selectGuest(guest)" [disabled]="!guest.canRoomMove">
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
        <button type="button" class="secondary-btn change-booking-btn" (click)="clearSelection()">{{ t('frontOffice.roomMove.changeBooking', 'Change Booking') }}</button>
        <section class="move-grid">
          <div class="summary">
            <h2>{{ options.bookingNumber }}</h2>
            <dl>
              <div><dt>{{ t('frontOffice.common.guest', 'Guest') }}</dt><dd>{{ options.guestName || '--' }}</dd></div>
              <div><dt>{{ t('common.status', 'Status') }}</dt><dd>{{ label(options.bookingStatus, 'booking') }}</dd></div>
              <div><dt>{{ t('frontOffice.roomMove.currentRoom', 'Current Room') }}</dt><dd>{{ options.currentAssignment.roomNumber }} - {{ options.currentAssignment.roomTypeName }}</dd></div>
              <div><dt>{{ t('frontOffice.roomMove.currentFloor', 'Current Floor') }}</dt><dd>{{ options.currentAssignment.floorName || '--' }}</dd></div>
              <div><dt>{{ t('master.ratePlan', 'Rate Plan') }}</dt><dd>{{ options.currentAssignment.ratePlanName || '--' }}</dd></div>
            </dl>
          </div>

          <form class="form" (ngSubmit)="confirmMove()">
            <label>
              <span>{{ t('frontOffice.roomMove.availableNewRoom', 'Available New Room') }}</span>
              <select [(ngModel)]="newRoomId" name="newRoomId" required>
                <option value="">{{ t('frontOffice.roomMove.selectRoom', 'Select room') }}</option>
                @for (room of options.availableRooms; track room.roomId) {
                  <option [value]="room.roomId" [disabled]="!room.isEligible">
                    {{ room.roomNumber }} - {{ room.roomTypeName }} - {{ room.housekeepingStatus }}{{ room.blockedReason ? ' - ' + room.blockedReason : '' }}
                  </option>
                }
              </select>
            </label>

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
              <input type="datetime-local" [(ngModel)]="moveDateTimeLocal" name="moveDateTimeLocal" />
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
              <label><input type="checkbox" [(ngModel)]="notifyHousekeeping" name="notifyHousekeeping" /> {{ t('frontOffice.roomMove.notifyHousekeeping', 'Notify Housekeeping') }}</label>
              <label><input type="checkbox" [(ngModel)]="createMaintenanceRequest" name="createMaintenanceRequest" /> {{ t('frontOffice.roomMove.createMaintenanceRequest', 'Create Maintenance Request') }}</label>
            </div>

            <div class="actions">
              <button type="submit" class="primary-btn" [disabled]="submitting || !canSubmit()">{{ t('frontOffice.roomMove.confirmRoomMove', 'Confirm Room Move') }}</button>
              <button type="button" class="secondary-btn" (click)="clearSelection()">{{ t('common.cancel', 'Cancel') }}</button>
            </div>
          </form>
        </section>

        <section class="history">
          <h2>{{ t('frontOffice.roomMove.history', 'Room Move History') }}</h2>
          @if (history.length === 0) {
            <p class="muted">{{ t('frontOffice.roomMove.noHistory', 'No room moves recorded.') }}</p>
          } @else {
            <table>
              <thead><tr><th>{{ t('frontOffice.roomMove.oldRoom', 'Old Room') }}</th><th>{{ t('frontOffice.roomMove.newRoom', 'New Room') }}</th><th>{{ t('frontOffice.roomMove.reason', 'Reason') }}</th><th>{{ t('frontOffice.roomMove.movedBy', 'Moved By') }}</th><th>{{ t('frontOffice.roomMove.movedOn', 'Moved On') }}</th><th>{{ t('frontOffice.roomMove.charge', 'Charge') }}</th><th>{{ t('frontOffice.roomMove.refund', 'Refund') }}</th></tr></thead>
              <tbody>
                @for (item of history; track item.roomMoveHistoryId) {
                  <tr><td>{{ item.oldRoomNumber }}</td><td>{{ item.newRoomNumber }}</td><td>{{ item.moveReason }}</td><td>{{ item.movedByUserName || '--' }}</td><td>{{ item.movedOnUtc | date: 'short' }}</td><td>{{ item.chargeAmount | currency: item.currencyCode }}</td><td>{{ item.refundAmount | currency: item.currencyCode }}</td></tr>
                }
              </tbody>
            </table>
          }
        </section>
      }
    </section>
  `,
  styles: [`
    .ops-page { display: grid; gap: 1rem; padding: 1rem; color: #172033; }
    .ops-header, .lookup, .actions, .flags, .amounts, .guest-filters { display: flex; flex-wrap: wrap; gap: .75rem; align-items: end; }
    h1, h2 { margin: 0; }
    .ops-header { justify-content: space-between; }
    .ops-header p, .muted { color: #5b6475; margin: .25rem 0 0; }
    .lookup, .summary, .form, .history, .guest-picker { border: 1px solid #d9dee8; border-radius: 8px; background: #fff; padding: .85rem; }
    .guest-picker { display: grid; gap: .85rem; }
    .guest-picker header { display: flex; justify-content: space-between; gap: 1rem; align-items: start; }
    .guest-picker header p { margin: .2rem 0 0; color: #5b6475; }
    .ops-counts { display: flex; gap: .75rem; align-items: center; color: #5b6475; }
    .move-grid { display: grid; grid-template-columns: minmax(18rem, 24rem) 1fr; gap: 1rem; }
    label { display: grid; gap: .3rem; min-width: 13rem; font-size: .82rem; color: #5b6475; }
    label.wide { min-width: min(100%, 42rem); }
    input, select, textarea { border: 1px solid #cbd3df; border-radius: 6px; padding: .45rem .55rem; color: #172033; background: #fff; }
    textarea { resize: vertical; }
    button { min-height: 2.25rem; border-radius: 6px; border: 1px solid #2f5d9f; padding: .35rem .7rem; background: #2f5d9f; color: #fff; }
    button:disabled { opacity: .55; cursor: not-allowed; }
    .secondary-btn { background: #fff; color: #2f5d9f; }
    .form { display: grid; gap: .85rem; }
    .flags label { min-width: auto; display: flex; align-items: center; color: #172033; }
    dl { display: grid; gap: .5rem; margin: .75rem 0 0; }
    dl div { display: grid; gap: .15rem; }
    dt { color: #5b6475; font-size: .8rem; }
    dd { margin: 0; font-weight: 700; }
    .alert { padding: .75rem; border-radius: 8px; font-weight: 700; }
    .alert.error { border: 1px solid #d9534f; color: #8a1f1b; background: #fff4f3; }
    .alert.success { border: 1px solid #3c8c5a; color: #155c32; background: #effaf3; }
    .change-booking-btn { justify-self: start; }
    .guest-table-wrap { overflow: auto; border: 1px solid var(--atithi-list-table-border-color, #b9cfdf); border-top: 2px solid var(--atithi-list-table-accent-color, #0b6fa4); background: var(--atithi-list-table-row-background-color, #fff); }
    table { width: 100%; border-collapse: collapse; background: var(--atithi-list-table-row-background-color, #fff); color: var(--atithi-list-table-cell-text-color, #0f172a); }
    th, td { padding: .65rem; text-align: left; }
    th { border-bottom: 1px solid var(--atithi-list-table-border-color, #b9cfdf); background: var(--atithi-list-table-header-background-color, #edf5fb); color: var(--atithi-list-table-header-text-color, #0b3d63); }
    td { border-bottom: 1px solid var(--atithi-list-table-cell-border-color, #dfeaf3); color: var(--atithi-list-table-cell-text-color, #0f172a); }
    tbody tr:nth-child(even) { background: var(--atithi-list-table-row-alt-background-color, #f8fbfe); }
    tbody tr:hover { background: var(--atithi-list-table-row-hover-background-color, #edf7fc); }
    td span { display: block; margin-top: .2rem; color: #5b6475; font-size: .82rem; }
    @media (max-width: 860px) { .move-grid { grid-template-columns: 1fr; } }
  `],
})
export class RoomMovePageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly checkInService = inject(CheckInService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly roomMove = inject(RoomMoveService);
  private readonly translations = inject(TranslationService);

  hotels: RateInventoryLookup[] = [];
  inHouseGuests: InHouseGuest[] = [];
  inHouseTotalCount = 0;
  inHousePage = 1;
  inHousePageSize = 20;
  hotelId = '';
  inHouseDate = new Date().toISOString().slice(0, 10);
  guestSearch = '';
  bookingId = '';
  search = '';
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

  ngOnInit() {
    this.bookingId = this.route.snapshot.queryParamMap.get('bookingId') ?? '';
    if (this.bookingId) this.load();
    this.loadHotels();
  }

  loadHotels() {
    this.rateInventory.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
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
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.inHouse.loadFailed', 'Unable to load in-house guests.');
        this.guestLoading = false;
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
    this.bookingId = guest.bookingId;
    this.load();
  }

  load() {
    if (!this.bookingId) return;
    this.loading = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.roomMove.roomMoveOptions(this.bookingId, { search: this.search || null }).subscribe({
      next: options => {
        this.options = options;
        this.newRoomId = options.availableRooms.find(room => room.isEligible)?.roomId ?? '';
        this.moveReason = this.moveReason || options.allowedReasons[0] || '';
        this.moveDateTimeLocal = toLocalInput(options.defaults.moveDateTimeUtc);
        this.markOldRoomDirty = options.defaults.markOldRoomDirty;
        this.notifyHousekeeping = options.defaults.notifyHousekeeping;
        this.createMaintenanceRequest = options.defaults.createMaintenanceRequest;
        this.rateDifferenceAmount = options.pricingImpact.rateDifferenceAmount;
        this.chargeAmount = options.pricingImpact.chargeAmount;
        this.refundAmount = options.pricingImpact.refundAmount;
        this.loading = false;
        this.loadHistory();
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.roomMove.optionsLoadFailed', 'Unable to load room move options.'));
        this.loading = false;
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

  canSubmit() {
    return Boolean(this.options && this.newRoomId && this.moveReason);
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
        this.load();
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

function enumKey(value: string) {
  const normalized = value.charAt(0).toLowerCase() + value.slice(1);
  return normalized.replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase());
}

function toLocalInput(value: string) {
  const date = new Date(value);
  const offset = date.getTimezoneOffset();
  return new Date(date.getTime() - offset * 60000).toISOString().slice(0, 16);
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}
