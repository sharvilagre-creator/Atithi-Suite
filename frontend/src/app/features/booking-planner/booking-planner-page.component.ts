import { CommonModule } from '@angular/common';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { Component, HostListener, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { catchError, finalize, forkJoin, of } from 'rxjs';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type {
  BookingPlannerBlock,
  BookingPlannerBooking,
  BookingPlannerDailySummary,
  BookingPlannerDaySummaryResponse,
  BookingPlannerQuery,
  BookingPlannerResponse,
  BookingPlannerRoom,
  BookingPlannerRoomStatus,
  BookingPlannerView,
} from '../../core/models/booking-planner.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { FloorMaster } from '../../core/models/room-setup.model';
import type { BookingSource } from '../../core/models/source-channel.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { BookingPlannerService } from '../../core/services/booking-planner.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';

interface PlannerFilters {
  roomTypeId: string | null;
  floorId: number | null;
  bookingStatus: string | null;
  paymentStatus: string | null;
  bookingSourceId: number | null;
  search: string | null;
}

interface PlannerViewOption {
  key: BookingPlannerView;
  label: string;
}

interface MonthCell {
  date: string | null;
  summary: BookingPlannerDailySummary | null;
  muted: boolean;
}

interface LegendItem {
  label: string;
  className: string;
}

interface RackBookingBar {
  booking: BookingPlannerBooking;
  gridColumn: string;
  lane: number;
  className: string;
}

interface RackBlockBar {
  block: BookingPlannerBlock;
  gridColumn: string;
  lane: number;
  className: string;
}

interface RackRoomData {
  room: BookingPlannerRoom;
  bookings: RackBookingBar[];
  blocks: RackBlockBar[];
  busyDates: Record<string, true>;
  blockedDates: Record<string, true>;
}

type RackRow =
  | { kind: 'group'; key: string; label: string; meta: string }
  | { kind: 'room'; key: string; data: RackRoomData };

@Component({
  selector: 'app-booking-planner-page',
  standalone: true,
  imports: [CommonModule, FormsModule, ScrollingModule, CollectPaymentDialogComponent, PaymentReceiptDialogComponent],
  template: `
    <section class="planner-page" [class.full-view]="fullView">
      <header class="page-header">
        <div>
          <span class="eyebrow">{{ t('frontOffice.title', 'Front Office') }}</span>
          <h1>{{ t('frontOffice.bookingPlanner.title', 'Booking Planner') }}</h1>
          <p class="page-purpose">{{ t('frontOffice.bookingPlanner.subtitle', 'Calendar, room rack, reservation timeline, and booking list for admin operations.') }}</p>
        </div>
        <div class="header-actions">
          <button type="button" class="secondary-btn" (click)="goNewReservation()">{{ t('frontOffice.common.newReservation', 'New Reservation') }}</button>
          <button type="button" class="primary-btn" (click)="load()" [disabled]="loading || !hotelId">{{ t('frontOffice.common.refresh', 'Refresh') }}</button>
        </div>
      </header>

      <section class="planner-toolbar">
        <label class="hotel-field">
          <span>{{ t('master.hotel', 'Hotel') }}</span>
          <select [(ngModel)]="hotelId" name="hotelId" (ngModelChange)="hotelChanged($event)" [disabled]="loadingLookups">
            <option value="">{{ t('master.selectHotel', 'Select hotel') }}</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>

        <label>
          <span>{{ dateLabel() }}</span>
          <input type="date" [(ngModel)]="selectedDate" name="selectedDate" (ngModelChange)="dateChanged()" />
        </label>

        <div class="view-switcher" [attr.aria-label]="t('frontOffice.bookingPlanner.views', 'Planner views')">
          @for (option of viewOptions; track option.key) {
            <button
              type="button"
              [class.active]="view === option.key"
              (click)="switchView(option.key)"
            >
              {{ option.label }}
            </button>
          }
        </div>

        <div class="date-nav" [attr.aria-label]="t('frontOffice.bookingPlanner.dateNavigation', 'Date navigation')">
          <button type="button" class="secondary-btn" (click)="goToday()">{{ t('frontOffice.bookingPlanner.goToday', 'Go Today') }}</button>
          <button type="button" class="secondary-btn" (click)="movePeriod(-1)">{{ t('common.previous', 'Prev') }}</button>
          <button type="button" class="secondary-btn" (click)="movePeriod(1)">{{ t('common.next', 'Next') }}</button>
          <button
            type="button"
            class="secondary-btn full-view-toggle"
            [class.active]="fullView"
            [attr.aria-pressed]="fullView"
            (click)="toggleFullView()"
          >
            {{ fullView ? t('frontOffice.bookingPlanner.exitFullView', 'Exit Full View') : t('frontOffice.bookingPlanner.fullView', 'Full View') }}
          </button>
        </div>
      </section>

      <section class="filters-panel">
        <label>
          <span>{{ t('master.roomType', 'Room Type') }}</span>
          <select [(ngModel)]="filters.roomTypeId" name="roomTypeId">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (roomType of roomTypes; track roomType.id) {
              <option [ngValue]="roomType.id">{{ roomType.name }}</option>
            }
          </select>
        </label>

        <label>
          <span>{{ t('master.floor', 'Floor') }}</span>
          <select [(ngModel)]="filters.floorId" name="floorId">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (floor of floors; track floor.id) {
              <option [ngValue]="floor.id">{{ floor.floorName }}</option>
            }
          </select>
        </label>

        <label>
          <span>{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</span>
          <select [(ngModel)]="filters.bookingStatus" name="bookingStatus">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (status of bookingStatuses; track status) {
              <option [value]="status">{{ label(status) }}</option>
            }
          </select>
        </label>

        <label>
          <span>{{ t('payment.status', 'Payment Status') }}</span>
          <select [(ngModel)]="filters.paymentStatus" name="paymentStatus">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (status of paymentStatuses; track status) {
              <option [value]="status">{{ label(status) }}</option>
            }
          </select>
        </label>

        <label>
          <span>{{ t('frontOffice.common.source', 'Source') }}</span>
          <select [(ngModel)]="filters.bookingSourceId" name="bookingSourceId">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (source of bookingSources; track source.id) {
              <option [ngValue]="source.id">{{ source.bookingSourceName }}</option>
            }
          </select>
        </label>

        <label class="search-field">
          <span>{{ t('common.search', 'Search') }}</span>
          <input
            type="search"
            [(ngModel)]="filters.search"
            name="search"
            [placeholder]="t('frontOffice.common.searchBookingGuestMobile', 'Booking, guest, mobile')"
            (keyup.enter)="load()"
          />
        </label>

        <div class="filter-actions">
          <button type="button" class="primary-btn" (click)="load()" [disabled]="loading || !hotelId">{{ t('common.apply', 'Apply') }}</button>
          <button type="button" class="secondary-btn" (click)="resetFilters()">{{ t('frontOffice.common.reset', 'Reset') }}</button>
        </div>
      </section>

      <section class="legend-panel" [attr.aria-label]="t('frontOffice.bookingPlanner.legend', 'Calendar legend')">
        <div class="legend-group legend-booking-status">
          <span class="legend-group-label">{{ t('frontOffice.bookingPlanner.bookingStatusLegend', 'Booking status') }}</span>
          @for (item of legendItems; track item.label) {
            <span class="legend-item">
              <i [ngClass]="item.className"></i>
              {{ item.label }}
            </span>
          }
        </div>
        <div class="legend-group legend-room-status">
          <span class="legend-group-label">{{ t('frontOffice.bookingPlanner.roomStatusLegend', 'Room status') }}</span>
          @for (item of roomStatusLegendItems; track item.label) {
            <span class="legend-item room-status-legend-item">
              <i [ngClass]="item.className"></i>
              {{ item.label }}
            </span>
          }
        </div>
      </section>

      @if (errorMessage) {
        <section class="planner-alert error">{{ errorMessage }}</section>
      }

      <section class="summary-strip">
        <div class="summary-title">
          <strong>{{ t('frontOffice.bookingPlanner.bookingSummary', 'Booking Summary') }}</strong>
          <span>{{ formatDisplayDate(fromDate) }} - {{ formatDisplayDate(toDate) }}</span>
        </div>
        <div class="summary-grid">
        <div>
          <span>{{ t('frontOffice.common.arrivals', 'Arrivals') }}</span>
          <strong>{{ activeSummary().arrivals }}</strong>
        </div>
        <div>
          <span>{{ t('frontOffice.common.departures', 'Departures') }}</span>
          <strong>{{ activeSummary().departures }}</strong>
        </div>
        <div>
          <span>{{ t('frontOffice.common.inHouse', 'In-house') }}</span>
          <strong>{{ activeSummary().inHouse }}</strong>
        </div>
        <div>
          <span>{{ t('frontOffice.common.availableRooms', 'Available Rooms') }}</span>
          <strong>{{ activeSummary().availableRooms }}</strong>
        </div>
        <div>
          <span>{{ t('frontOffice.common.occupancy', 'Occupancy') }}</span>
          <strong>{{ activeSummary().occupancyPercentage | number: '1.0-1' }}%</strong>
        </div>
        <div>
          <span>{{ t('frontOffice.common.revenue', 'Revenue') }}</span>
          <strong>{{ money(activeSummary().revenue) }}</strong>
        </div>
        <div>
          <span>{{ t('frontOffice.common.blocked', 'Blocked') }}</span>
          <strong>{{ activeSummary().blockedRooms }}</strong>
        </div>
        <div>
          <span>{{ t('frontOffice.common.maintenance', 'Maintenance') }}</span>
          <strong>{{ activeSummary().maintenanceRooms }}</strong>
        </div>
        </div>
      </section>

      <section class="planner-workspace" [class.loading]="loading">
        @if (loading) {
          <div class="loading-row"><span></span></div>
        } @else if (!hotelId) {
          <div class="empty-state">
            <h2>{{ t('master.selectHotel', 'Select hotel') }}</h2>
            <p>{{ t('frontOffice.bookingPlanner.selectHotelMessage', 'Choose a hotel to load bookings, rooms, and planner summaries.') }}</p>
          </div>
        } @else {
          @switch (view) {
            @case ('today') {
              <ng-container *ngTemplateOutlet="dayView"></ng-container>
            }
            @case ('day') {
              <ng-container *ngTemplateOutlet="dayView"></ng-container>
            }
            @case ('week') {
              <ng-container *ngTemplateOutlet="rackView"></ng-container>
            }
            @case ('room-rack') {
              <ng-container *ngTemplateOutlet="rackView"></ng-container>
            }
            @case ('month') {
              <ng-container *ngTemplateOutlet="monthView"></ng-container>
            }
            @case ('list') {
              <ng-container *ngTemplateOutlet="listView"></ng-container>
            }
          }
        }
      </section>

      <ng-template #dayView>
        <div class="day-layout">
          <section class="day-column">
            <div class="section-heading">
              <h2>{{ t('frontOffice.common.arrivals', 'Arrivals') }}</h2>
              <span>{{ arrivals().length }}</span>
            </div>
            <div class="mini-table">
              <div class="day-table-header">
                <span>{{ t('frontOffice.bookingPlanner.bookingGuest', 'Booking / Guest') }}</span>
                <span>{{ t('frontOffice.common.roomType', 'Room Type') }}</span>
                <span>{{ t('frontOffice.common.eta', 'ETA') }}</span>
                <span>{{ t('frontOffice.common.payment', 'Payment') }}</span>
                <span>{{ t('frontOffice.common.action', 'Action') }}</span>
              </div>
              @if (!arrivals().length) {
                <div class="quiet-row">{{ t('frontOffice.bookingPlanner.noArrivals', 'No arrivals for this date.') }}</div>
              } @else {
                @for (booking of arrivals(); track booking.bookingId) {
                  <button type="button" class="booking-line" (click)="openBookingDrawer(booking)">
                    <span>
                      <strong>{{ booking.bookingNumber }}</strong>
                      {{ booking.guestName || '--' }}
                    </span>
                    <span>{{ booking.roomTypeName }}</span>
                    <span>{{ booking.expectedArrivalTime || '--' }}</span>
                    <span class="status-chip" [ngClass]="statusClass(booking.paymentStatus)">{{ label(booking.paymentStatus) }}</span>
                    <b>{{ actionLabel(booking, 'arrival') }}</b>
                  </button>
                }
              }
            </div>
          </section>

          <section class="day-column">
            <div class="section-heading">
              <h2>{{ t('frontOffice.common.departures', 'Departures') }}</h2>
              <span>{{ departures().length }}</span>
            </div>
            <div class="mini-table">
              <div class="day-table-header">
                <span>{{ t('frontOffice.bookingPlanner.bookingGuest', 'Booking / Guest') }}</span>
                <span>{{ t('frontOffice.common.room', 'Room') }}</span>
                <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
                <span>{{ t('frontOffice.common.status', 'Status') }}</span>
                <span>{{ t('frontOffice.common.action', 'Action') }}</span>
              </div>
              @if (!departures().length) {
                <div class="quiet-row">{{ t('frontOffice.bookingPlanner.noDepartures', 'No departures for this date.') }}</div>
              } @else {
                @for (booking of departures(); track booking.bookingId) {
                  <button type="button" class="booking-line" (click)="openBookingDrawer(booking)">
                    <span>
                      <strong>{{ booking.bookingNumber }}</strong>
                      {{ booking.guestName || '--' }}
                    </span>
                    <span>{{ booking.roomNumber || booking.roomTypeName }}</span>
                    <span>{{ money(booking.balanceAmount) }}</span>
                    <span class="status-chip" [ngClass]="statusClass(booking.bookingStatus)">{{ label(booking.bookingStatus) }}</span>
                    <b>{{ actionLabel(booking, 'departure') }}</b>
                  </button>
                }
              }
            </div>
          </section>

          <section class="day-column">
            <div class="section-heading">
              <h2>{{ t('frontOffice.common.inHouseGuests', 'In-house Guests') }}</h2>
              <span>{{ inHouseBookings().length }}</span>
            </div>
            <div class="mini-table">
              <div class="day-table-header">
                <span>{{ t('frontOffice.bookingPlanner.roomGuest', 'Room / Guest') }}</span>
                <span>{{ t('frontOffice.common.checkout', 'Checkout') }}</span>
                <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
                <span>{{ t('frontOffice.common.payment', 'Payment') }}</span>
                <span>{{ t('frontOffice.common.action', 'Action') }}</span>
              </div>
              @if (!inHouseBookings().length) {
                <div class="quiet-row">{{ t('frontOffice.bookingPlanner.noInHouse', 'No in-house guests for this date.') }}</div>
              } @else {
                @for (booking of inHouseBookings(); track booking.bookingId) {
                  <div class="booking-line">
                    <span>
                      <strong>{{ booking.roomNumber || '--' }}</strong>
                      {{ booking.guestName || '--' }}
                    </span>
                    <span>{{ booking.checkoutDate }}</span>
                    <span>{{ money(booking.balanceAmount) }}</span>
                    <span class="status-chip" [ngClass]="statusClass(booking.paymentStatus)">{{ label(booking.paymentStatus) }}</span>
                    @if (canCollectPayment(booking)) {
                      <button type="button" class="link-btn" (click)="collectPayment(booking)">{{ t('frontOffice.common.collectPayment', 'Collect Payment') }}</button>
                    } @else {
                      <button type="button" class="link-btn" (click)="openBookingDrawer(booking)">{{ t('common.view', 'View') }}</button>
                    }
                  </div>
                }
              }
            </div>
          </section>

          <section class="day-column wide">
            <div class="section-heading">
              <h2>{{ t('frontOffice.bookingPlanner.roomRack', 'Room Rack') }}</h2>
              <span>{{ dayRooms().length }}</span>
            </div>
            <div class="room-status-list">
              @for (room of dayRooms(); track room.roomId) {
                <button type="button" class="room-status-row" (click)="openRoomDrawer(room)">
                  <span>
                    <strong>{{ room.roomNumber }}</strong>
                    {{ room.roomTypeName }} · {{ room.floorName || '--' }}
                  </span>
                  <span class="status-chip" [ngClass]="statusClass(dayRoomOccupancy(room))">{{ label(dayRoomOccupancy(room)) }}</span>
                  <span>{{ dayRoomGuest(room) }}</span>
                  <b>{{ dayRoomAction(room) }}</b>
                </button>
              }
            </div>
          </section>
        </div>
      </ng-template>

      <ng-template #rackView>
        <section class="rack-shell">
          <div class="rack-title-row">
            <div>
              <h2>{{ rackTitle() }}</h2>
              <span>{{ formatDisplayDate(fromDate) }} - {{ formatDisplayDate(toDate) }}</span>
            </div>
            <div class="rack-counts">
              <span>{{ response.rooms.length }} {{ t('frontOffice.common.roomsLower', 'rooms') }}</span>
              <span>{{ listBookings().length }} {{ t('frontOffice.common.bookings', 'bookings') }}</span>
            </div>
          </div>

          @if (!response.rooms.length) {
            <div class="empty-state">
              <h2>{{ t('frontOffice.bookingPlanner.noRooms', 'No rooms found') }}</h2>
              <p>{{ t('frontOffice.bookingPlanner.noRoomsMessage', 'Adjust the room type, floor, or hotel filter.') }}</p>
            </div>
          } @else {
            <div class="rack-scroll" [style.--days]="visibleDates.length" [style.--rack-width]="rackWidthCss()">
              <div class="rack-header" [style.--days]="visibleDates.length">
                <div class="room-header">{{ t('frontOffice.common.room', 'Room') }}</div>
                @for (date of visibleDates; track date) {
                  <button type="button" class="date-header" (click)="openDateSummary(date)" [class.today]="isToday(date)">
                    <strong>{{ weekday(date) }}</strong>
                    <span>{{ dayMonth(date) }}</span>
                  </button>
                }
              </div>

              <cdk-virtual-scroll-viewport class="rack-viewport" itemSize="52" minBufferPx="260" maxBufferPx="520">
                <div
                  *cdkVirtualFor="let row of rackRows; trackBy: trackRackRow"
                  class="rack-row"
                  [class.group-row]="row.kind === 'group'"
                  [style.--days]="visibleDates.length"
                >
                  @if (row.kind === 'group') {
                    <div class="rack-group-label">
                      <strong>{{ row.label }}</strong>
                      <span>{{ row.meta }}</span>
                    </div>
                  } @else {
                  @let room = row.data.room;
                  <button type="button" class="room-cell" (click)="openRoomDrawer(row.data.room)">
                    <strong>{{ row.data.room.roomNumber }}</strong>
                    <span>{{ row.data.room.roomTypeName }}</span>
                    <small>{{ label(room.housekeepingStatus) }} · {{ label(room.maintenanceStatus) }}</small>
                  </button>

                  <div class="rack-grid">
                    @for (date of visibleDates; track date) {
                      <button
                        type="button"
                        class="rack-day-cell"
                        [class.today]="isToday(date)"
                        [class.busy]="row.data.blockedDates[date]"
                        [class.occupied]="row.data.busyDates[date] && !row.data.blockedDates[date]"
                        (click)="openEmptyCell(room, date)"
                        [attr.aria-label]="room.roomNumber + ' ' + date + ' ' + (row.data.busyDates[date] ? t('frontOffice.bookingPlanner.occupiedOrBlocked', 'Occupied or blocked') : t('frontOffice.bookingPlanner.emptyCellHint', 'Click empty cell to create reservation'))"
                        [attr.data-tooltip]="row.data.busyDates[date] ? null : t('frontOffice.bookingPlanner.emptyCellHint', 'Click empty cell to create reservation')"
                      ></button>
                    }

                    @for (bar of row.data.bookings; track bar.booking.bookingId + bar.booking.roomId) {
                      <button
                        type="button"
                        class="booking-bar"
                        [ngClass]="bar.className"
                        [style.grid-column]="bar.gridColumn"
                        [style.--lane]="bar.lane"
                        (click)="openBookingDrawer(bar.booking); $event.stopPropagation()"
                      >
                        @let booking = bar.booking;
                        <strong>{{ bar.booking.guestName || bar.booking.bookingNumber }}</strong>
                        <small>{{ booking.bookingNumber }} / {{ label(booking.bookingStatus) }} / {{ booking.roomTypeName }}</small>
                        <span>{{ booking.roomNumber || booking.roomTypeName }} · {{ label(booking.paymentStatus) }}</span>
                      </button>
                    }

                    @for (bar of row.data.blocks; track bar.block.id + bar.block.blockType) {
                      <button
                        type="button"
                        class="block-bar"
                        [ngClass]="bar.className"
                        [style.grid-column]="bar.gridColumn"
                        [style.--lane]="bar.lane"
                        (click)="openRoomDrawer(room); $event.stopPropagation()"
                      >
                        @let block = bar.block;
                        <strong>{{ label(block.blockType) }}</strong>
                        <span>{{ block.reason || label(block.blockStatus) }}</span>
                      </button>
                    }
                  </div>
                  }
                </div>
              </cdk-virtual-scroll-viewport>
            </div>
          }
        </section>
      </ng-template>

      <ng-template #monthView>
        <section class="month-shell">
          <div class="rack-title-row">
            <div>
              <h2>{{ monthTitle() }}</h2>
              <span>{{ t('frontOffice.bookingPlanner.managementOverview', 'Management overview') }}</span>
            </div>
            <div class="rack-counts">
              <span>{{ response.dailySummaries.length }} {{ t('frontOffice.common.days', 'days') }}</span>
              <span>{{ money(activeSummary().revenue) }}</span>
            </div>
          </div>

          <div class="month-grid">
            @for (weekdayName of monthWeekdays; track weekdayName) {
              <div class="month-weekday">{{ weekdayName }}</div>
            }
            @for (cell of monthCells(); track cell.date ?? $index) {
              <button
                type="button"
                class="month-cell"
                [class.muted]="cell.muted"
                [class.empty]="!hasMonthActivity(cell.summary)"
                [class.today]="cell.date ? isToday(cell.date) : false"
                [disabled]="!cell.date"
                (click)="cell.date && openDay(cell.date)"
              >
                @if (cell.date) {
                  <div class="month-cell-head">
                    <strong>{{ dayNumber(cell.date) }}</strong>
                    @if (cell.summary && cell.summary.totalBookings > 0) {
                      <span class="month-count-pill">{{ cell.summary.totalBookings }} {{ t('frontOffice.common.bookingsLower', 'bookings') }}</span>
                    }
                  </div>
                  @if (cell.summary) {
                    @if (hasMonthActivity(cell.summary)) {
                      <div class="month-metrics">
                        <span><b>{{ t('frontOffice.common.arrivalsShort', 'Arr') }}</b>{{ cell.summary.arrivals }}</span>
                        <span><b>{{ t('frontOffice.common.departuresShort', 'Dep') }}</b>{{ cell.summary.departures }}</span>
                        <span><b>{{ t('frontOffice.common.inHouseShort', 'In') }}</b>{{ cell.summary.inHouse }}</span>
                      </div>
                      <div class="month-revenue-row">
                        <span>{{ t('frontOffice.common.occupancyShort', 'Occ') }} {{ cell.summary.occupancyPercentage | number: '1.0-0' }}%</span>
                        <span>{{ money(cell.summary.revenue) }}</span>
                      </div>
                      <small class="month-available">{{ cell.summary.availableRooms }} {{ t('frontOffice.common.roomsAvailable', 'rooms available') }}</small>
                    } @else {
                      <small class="month-available quiet">{{ cell.summary.availableRooms }} {{ t('frontOffice.common.availableShort', 'available') }}</small>
                    }
                  }
                }
              </button>
            }
          </div>
        </section>
      </ng-template>

      <ng-template #listView>
        <section class="list-shell">
          <div class="rack-title-row">
            <div>
              <h2>{{ t('frontOffice.bookingPlanner.bookingList', 'Booking List') }}</h2>
              <span>{{ formatDisplayDate(fromDate) }} - {{ formatDisplayDate(toDate) }}</span>
            </div>
            <div class="rack-counts">
              <span>{{ listBookings().length }} {{ t('frontOffice.common.bookings', 'bookings') }}</span>
              <button type="button" class="secondary-btn" disabled>{{ t('frontOffice.common.export', 'Export') }}</button>
            </div>
          </div>

          @if (!listBookings().length) {
            <div class="empty-state">
              <h2>{{ t('frontOffice.bookingList.emptyTitle', 'No bookings found') }}</h2>
              <p>{{ t('frontOffice.bookingList.emptyMessage', 'Adjust the hotel, date range, status, or search value.') }}</p>
            </div>
          } @else {
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.common.bookingNo', 'Booking No') }}</th>
                    <th>{{ t('frontOffice.common.guest', 'Guest') }}</th>
                    <th>{{ t('frontOffice.common.mobile', 'Mobile') }}</th>
                    <th>{{ t('frontOffice.common.checkIn', 'Check-in') }}</th>
                    <th>{{ t('frontOffice.common.checkout', 'Checkout') }}</th>
                    <th>{{ t('frontOffice.common.room', 'Room') }}</th>
                    <th>{{ t('frontOffice.common.amount', 'Amount') }}</th>
                    <th>{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</th>
                    <th>{{ t('payment.status', 'Payment Status') }}</th>
                    <th>{{ t('common.actions', 'Actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (booking of listBookings(); track booking.bookingId) {
                    <tr (click)="openBookingDrawer(booking)" [class.selected]="selectedBooking?.bookingId === booking.bookingId">
                      <td [attr.data-label]="t('frontOffice.common.bookingNo', 'Booking No')"><button type="button" class="link-btn" (click)="viewBooking(booking); $event.stopPropagation()">{{ booking.bookingNumber }}</button></td>
                      <td [attr.data-label]="t('frontOffice.common.guest', 'Guest')">{{ booking.guestName || '--' }}</td>
                      <td [attr.data-label]="t('frontOffice.common.mobile', 'Mobile')">{{ booking.mobileNumber || '--' }}</td>
                      <td [attr.data-label]="t('frontOffice.common.checkIn', 'Check-in')">{{ booking.checkInDate }}</td>
                      <td [attr.data-label]="t('frontOffice.common.checkout', 'Checkout')">{{ booking.checkoutDate }}</td>
                      <td [attr.data-label]="t('frontOffice.common.room', 'Room')">{{ booking.roomNumber || booking.roomTypeName }}</td>
                      <td [attr.data-label]="t('frontOffice.common.amount', 'Amount')">{{ money(booking.grandTotalAmount) }}</td>
                      <td [attr.data-label]="t('frontOffice.common.bookingStatus', 'Booking Status')"><span class="status-chip" [ngClass]="statusClass(booking.bookingStatus)">{{ label(booking.bookingStatus) }}</span></td>
                      <td [attr.data-label]="t('payment.status', 'Payment Status')"><span class="status-chip" [ngClass]="statusClass(booking.paymentStatus)">{{ label(booking.paymentStatus) }}</span></td>
                      <td [attr.data-label]="t('common.actions', 'Actions')">
                        <div class="table-actions">
                          <button type="button" class="link-btn" (click)="viewBooking(booking); $event.stopPropagation()">{{ t('common.view', 'View') }}</button>
                          <button type="button" class="link-btn" (click)="editBooking(booking); $event.stopPropagation()">{{ t('common.edit', 'Edit') }}</button>
                          @if (canCollectPayment(booking)) {
                            <button type="button" class="link-btn" (click)="collectPayment(booking); $event.stopPropagation()">{{ t('frontOffice.common.collectPayment', 'Collect Payment') }}</button>
                          }
                          @if (canCheckInBooking(booking)) {
                            <button type="button" class="link-btn" (click)="checkIn(booking); $event.stopPropagation()">{{ t('frontOffice.common.checkIn', 'Check-in') }}</button>
                          }
                          @if (canCheckoutBooking(booking)) {
                            <button type="button" class="link-btn" (click)="checkout(booking); $event.stopPropagation()">{{ t('frontOffice.common.checkout', 'Checkout') }}</button>
                          }
                          @if (canCancelBooking(booking)) {
                            <button type="button" class="link-btn danger-link" (click)="cancelBooking(booking); $event.stopPropagation()">{{ t('common.cancel', 'Cancel') }}</button>
                          }
                          @if (canMarkNoShowBooking(booking)) {
                            <button type="button" class="link-btn danger-link" (click)="markNoShow(booking); $event.stopPropagation()">{{ t('frontOffice.common.markNoShow', 'Mark No-show') }}</button>
                          }
                        </div>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>
      </ng-template>
    </section>

    @if (selectedBooking) {
      <div class="drawer-backdrop" (click)="closeDrawers()"></div>
      <aside class="side-drawer" aria-live="polite">
        <div class="drawer-header">
          <div>
            <span>{{ selectedBooking.bookingNumber }}</span>
            <h2>{{ selectedBooking.guestName || '--' }}</h2>
          </div>
          <button type="button" class="icon-btn" (click)="closeDrawers()" aria-label="Close">×</button>
        </div>

        <dl class="drawer-details">
          <div><dt>{{ t('frontOffice.common.mobile', 'Mobile') }}</dt><dd>{{ selectedBooking.mobileNumber || '--' }}</dd></div>
          <div><dt>{{ t('master.hotel', 'Hotel') }}</dt><dd>{{ currentHotelName() }}</dd></div>
          <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ selectedBooking.checkInDate }}</dd></div>
          <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ selectedBooking.checkoutDate }}</dd></div>
          <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ selectedBooking.nights }}</dd></div>
          <div><dt>{{ t('master.roomType', 'Room Type') }}</dt><dd>{{ selectedBooking.roomTypeName }}</dd></div>
          <div><dt>{{ t('frontOffice.common.room', 'Room') }}</dt><dd>{{ selectedBooking.roomNumber || '--' }}</dd></div>
          <div><dt>{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</dt><dd><span class="status-chip" [ngClass]="statusClass(selectedBooking.bookingStatus)">{{ label(selectedBooking.bookingStatus) }}</span></dd></div>
          <div><dt>{{ t('payment.status', 'Payment Status') }}</dt><dd><span class="status-chip" [ngClass]="statusClass(selectedBooking.paymentStatus)">{{ label(selectedBooking.paymentStatus) }}</span></dd></div>
          <div><dt>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</dt><dd>{{ money(selectedBooking.grandTotalAmount) }}</dd></div>
          <div><dt>{{ t('status.payment.paid', 'Paid') }}</dt><dd>{{ money(selectedBooking.paidAmount) }}</dd></div>
          <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(selectedBooking.balanceAmount) }}</dd></div>
          <div class="full"><dt>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</dt><dd>{{ selectedBooking.specialRequest || '--' }}</dd></div>
        </dl>

        <div class="drawer-actions">
          <button type="button" class="primary-btn" (click)="viewBooking(selectedBooking)">{{ t('frontOffice.bookingPlanner.viewFullBooking', 'View Full Booking') }}</button>
          <button type="button" class="secondary-btn" (click)="editBooking(selectedBooking)">{{ t('common.edit', 'Edit') }}</button>
          @if (canCollectPayment(selectedBooking)) {
            <button type="button" class="secondary-btn" (click)="collectPayment(selectedBooking)">{{ t('frontOffice.common.collectPayment', 'Collect Payment') }}</button>
          }
          @if (canCheckInBooking(selectedBooking)) {
            <button type="button" class="secondary-btn" (click)="checkIn(selectedBooking)">{{ t('frontOffice.common.checkIn', 'Check-in') }}</button>
          }
          @if (canCheckoutBooking(selectedBooking)) {
            <button type="button" class="secondary-btn" (click)="checkout(selectedBooking)">{{ t('frontOffice.common.checkout', 'Checkout') }}</button>
          }
          @if (canCancelBooking(selectedBooking)) {
            <button type="button" class="danger-btn" (click)="cancelBooking(selectedBooking)">{{ t('common.cancel', 'Cancel') }}</button>
          }
          @if (canMarkNoShowBooking(selectedBooking)) {
            <button type="button" class="danger-btn" (click)="markNoShow(selectedBooking)">{{ t('frontOffice.common.markNoShow', 'Mark No-show') }}</button>
          }
          @if (canRoomMoveBooking(selectedBooking)) {
            <button type="button" class="secondary-btn" (click)="roomMove(selectedBooking)">{{ t('frontOffice.common.roomMove', 'Room Move') }}</button>
          }
          <button type="button" class="secondary-btn" disabled>{{ t('frontOffice.common.printVoucher', 'Print Voucher') }}</button>
          <button type="button" class="secondary-btn" disabled>{{ t('frontOffice.common.sendConfirmation', 'Send Confirmation') }}</button>
        </div>
      </aside>
    }

    @if (selectedRoom) {
      <div class="drawer-backdrop" (click)="closeDrawers()"></div>
      <aside class="side-drawer" aria-live="polite">
        <div class="drawer-header">
          <div>
            <span>{{ selectedRoom.roomTypeName }}</span>
            <h2>{{ selectedRoom.roomNumber }}</h2>
          </div>
          <button type="button" class="icon-btn" (click)="closeDrawers()" aria-label="Close">×</button>
        </div>

        <dl class="drawer-details">
          <div><dt>{{ t('master.building', 'Building') }}</dt><dd>{{ selectedRoom.buildingName || '--' }}</dd></div>
          <div><dt>{{ t('master.floor', 'Floor') }}</dt><dd>{{ selectedRoom.floorName || '--' }}</dd></div>
          <div><dt>{{ t('frontOffice.common.occupancyStatus', 'Occupancy Status') }}</dt><dd>{{ label(selectedRoom.occupancyStatus) }}</dd></div>
          <div><dt>{{ t('frontOffice.common.housekeepingStatus', 'Housekeeping Status') }}</dt><dd>{{ label(selectedRoom.housekeepingStatus) }}</dd></div>
          <div><dt>{{ t('frontOffice.common.maintenanceStatus', 'Maintenance Status') }}</dt><dd>{{ label(selectedRoom.maintenanceStatus) }}</dd></div>
          <div><dt>{{ t('frontOffice.common.operationalStatus', 'Operational Status') }}</dt><dd>{{ label(selectedRoom.operationalStatus) }}</dd></div>
          <div><dt>{{ t('frontOffice.common.availableForBooking', 'Available for Booking') }}</dt><dd>{{ selectedRoom.isAvailableForBooking ? t('common.yes', 'Yes') : t('common.no', 'No') }}</dd></div>
          <div><dt>{{ t('frontOffice.bookingPlanner.canAssign', 'Can Assign') }}</dt><dd>{{ selectedRoom.canAssign ? t('common.yes', 'Yes') : t('common.no', 'No') }}</dd></div>
          <div><dt>{{ t('frontOffice.common.currentGuest', 'Current Guest') }}</dt><dd>{{ selectedRoom.currentGuestName || currentGuestForRoom(selectedRoom.roomId) || '--' }}</dd></div>
          <div class="full"><dt>{{ t('frontOffice.common.upcomingBooking', 'Upcoming Booking') }}</dt><dd>{{ selectedRoom.upcomingBookingNumber || upcomingBookingForRoom(selectedRoom.roomId) || '--' }}</dd></div>
        </dl>

        <div class="drawer-actions">
          <button type="button" class="secondary-btn" (click)="goRoomStatus(selectedRoom, 'Clean')">{{ t('frontOffice.common.markClean', 'Mark Clean') }}</button>
          <button type="button" class="secondary-btn" (click)="goRoomStatus(selectedRoom, 'Dirty')">{{ t('frontOffice.common.markDirty', 'Mark Dirty') }}</button>
          <button type="button" class="secondary-btn" (click)="goBlockRoom(selectedRoom)">{{ t('frontOffice.common.blockRoom', 'Block Room') }}</button>
          <button type="button" class="secondary-btn" (click)="goMaintenance(selectedRoom)">{{ t('frontOffice.common.maintenance', 'Maintenance') }}</button>
          <button type="button" class="primary-btn" (click)="viewRoom(selectedRoom)">{{ t('frontOffice.common.viewRoom', 'View Room') }}</button>
        </div>
      </aside>
    }

    @if (selectedDateSummary) {
      <div class="drawer-backdrop" (click)="closeDrawers()"></div>
      <aside class="side-drawer" aria-live="polite">
        <div class="drawer-header">
          <div>
            <span>{{ t('frontOffice.bookingPlanner.dateSummary', 'Date Summary') }}</span>
            <h2>{{ formatDisplayDate(selectedDateSummary.businessDate) }}</h2>
          </div>
          <button type="button" class="icon-btn" (click)="closeDrawers()" aria-label="Close">x</button>
        </div>

        <dl class="drawer-details">
          <div><dt>{{ t('frontOffice.common.arrivals', 'Arrivals') }}</dt><dd>{{ selectedDateSummary.arrivals }}</dd></div>
          <div><dt>{{ t('frontOffice.common.departures', 'Departures') }}</dt><dd>{{ selectedDateSummary.departures }}</dd></div>
          <div><dt>{{ t('frontOffice.common.inHouseGuests', 'In-house Guests') }}</dt><dd>{{ selectedDateSummary.inHouse }}</dd></div>
          <div><dt>{{ t('frontOffice.common.availableRooms', 'Available Rooms') }}</dt><dd>{{ selectedDateSummary.availableRooms }}</dd></div>
          <div><dt>{{ t('frontOffice.common.blocked', 'Blocked Rooms') }}</dt><dd>{{ blockedRoomsForDate(selectedDateSummary.businessDate) }}</dd></div>
          <div><dt>{{ t('frontOffice.common.occupancy', 'Occupancy') }}</dt><dd>{{ selectedDateSummary.occupancyPercentage | number: '1.0-1' }}%</dd></div>
          <div class="full"><dt>{{ t('frontOffice.common.revenue', 'Revenue') }}</dt><dd>{{ money(selectedDateSummary.revenue) }}</dd></div>
        </dl>

        <div class="drawer-actions">
          <button type="button" class="primary-btn" (click)="openDay(selectedDateSummary.businessDate)">{{ t('frontOffice.bookingPlanner.openDayView', 'Open Day View') }}</button>
        </div>
      </aside>
    }

    @if (selectedPaymentSummary) {
      <app-collect-payment-dialog
        [summary]="selectedPaymentSummary"
        (close)="selectedPaymentSummary = null"
        (completed)="paymentCompleted($event.paymentId)">
      </app-collect-payment-dialog>
    }

    @if (paymentReceipt) {
      <app-payment-receipt-dialog [receipt]="paymentReceipt" (close)="paymentReceipt = null"></app-payment-receipt-dialog>
    }
  `,
  styles: [`
    :host {
      display: block;
      min-height: 100%;
      background: #f4f7fb;
      color: #172033;
    }

    button,
    input,
    select {
      font: inherit;
    }

    .planner-page {
      display: grid;
      gap: 8px;
      padding: 10px 14px 14px;
    }

    .page-header,
    .planner-toolbar,
    .filters-panel,
    .legend-panel,
    .summary-strip,
    .planner-workspace {
      border: 1px solid #d9e2ef;
      background: #ffffff;
      box-shadow: 0 12px 32px rgba(31, 45, 61, 0.06);
    }

    .page-header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 18px;
      padding: 10px 14px;
      border-radius: 8px;
    }

    .eyebrow {
      display: inline-flex;
      color: #58677d;
      font-size: 0.77rem;
      font-weight: 700;
      letter-spacing: 0.08em;
      text-transform: uppercase;
    }

    h1,
    h2,
    h3,
    p {
      margin: 0;
    }

    h1 {
      margin-top: 2px;
      font-size: clamp(1.32rem, 1.8vw, 1.72rem);
      line-height: 1.12;
      letter-spacing: 0;
    }

    .header-actions,
    .filter-actions,
    .date-nav,
    .rack-counts,
    .table-actions,
    .drawer-actions {
      display: flex;
      align-items: center;
      gap: 10px;
      flex-wrap: wrap;
    }

    .primary-btn,
    .secondary-btn,
    .danger-btn,
    .link-btn,
    .icon-btn {
      border: 0;
      border-radius: 8px;
      cursor: pointer;
      font-weight: 700;
      transition: transform 0.15s ease, box-shadow 0.15s ease, background 0.15s ease;
    }

    .primary-btn,
    .secondary-btn,
    .danger-btn {
      min-height: 34px;
      padding: 0 12px;
    }

    .primary-btn {
      color: #ffffff;
      background: #1e5b8f;
      box-shadow: 0 10px 20px rgba(30, 91, 143, 0.18);
    }

    .secondary-btn {
      color: #243246;
      background: #eaf0f7;
    }

    .danger-btn {
      color: #ffffff;
      background: #b42318;
    }

    .primary-btn:disabled,
    .secondary-btn:disabled,
    .danger-btn:disabled {
      cursor: not-allowed;
      opacity: 0.56;
      box-shadow: none;
    }

    .link-btn {
      padding: 0;
      color: #1e5b8f;
      background: transparent;
      text-align: left;
    }

    .danger-link {
      color: #b42318;
    }

    .icon-btn {
      width: 36px;
      height: 36px;
      color: #4b5b70;
      background: #edf2f8;
      font-size: 1.35rem;
      line-height: 1;
    }

    .planner-toolbar,
    .filters-panel {
      display: grid;
      grid-template-columns: minmax(220px, 1.2fr) minmax(170px, 0.8fr) auto auto;
      gap: 8px;
      align-items: end;
      padding: 8px 12px;
      border-radius: 8px;
    }

    .filters-panel {
      grid-template-columns: repeat(6, minmax(140px, 1fr)) auto;
    }

    label {
      display: grid;
      gap: 3px;
      color: #59687c;
      font-size: 0.72rem;
      font-weight: 700;
    }

    select,
    input {
      min-height: 30px;
      width: 100%;
      border: 1px solid #cdd8e6;
      border-radius: 6px;
      padding: 0 11px;
      color: #172033;
      background: #ffffff;
    }

    input[type='search'] {
      min-width: 210px;
    }

    .hotel-field select {
      min-width: 260px;
    }

    .view-switcher {
      display: inline-grid;
      grid-auto-flow: column;
      grid-auto-columns: minmax(68px, auto);
      gap: 4px;
      padding: 4px;
      border-radius: 8px;
      background: #edf2f8;
      overflow-x: auto;
    }

    .date-nav {
      justify-content: flex-end;
      min-width: 220px;
    }

    .view-switcher button {
      min-height: 30px;
      border: 0;
      border-radius: 6px;
      padding: 0 10px;
      color: #44536a;
      background: transparent;
      cursor: pointer;
      font-weight: 800;
      white-space: nowrap;
    }

    .view-switcher button.active {
      color: #ffffff;
      background: #1e5b8f;
      box-shadow: 0 8px 18px rgba(30, 91, 143, 0.18);
    }

    .search-field {
      grid-column: auto;
    }

    .legend-panel {
      display: flex;
      align-items: center;
      gap: 10px;
      flex-wrap: wrap;
      padding: 6px 10px;
      border-radius: 8px;
    }

    .legend-item {
      display: inline-flex;
      align-items: center;
      gap: 7px;
      color: #44536a;
      font-size: 0.74rem;
      font-weight: 800;
    }

    .legend-item i {
      width: 12px;
      height: 12px;
      border-radius: 4px;
      border-left: 4px solid currentColor;
      background: #eef2f7;
    }

    .summary-grid {
      display: grid;
      grid-template-columns: repeat(8, minmax(120px, 1fr));
      gap: 1px;
      overflow: hidden;
      background: #d9e2ef;
    }

    .summary-grid div {
      display: grid;
      gap: 4px;
      min-height: 50px;
      padding: 8px 10px;
      background: #ffffff;
    }

    .summary-grid span {
      color: #66758a;
      font-size: 0.7rem;
      font-weight: 800;
      text-transform: uppercase;
    }

    .summary-grid strong {
      color: #14243a;
      font-size: 1rem;
    }

    .planner-alert {
      border-radius: 8px;
      padding: 12px 14px;
      font-weight: 700;
    }

    .planner-alert.error {
      border: 1px solid #fecaca;
      color: #991b1b;
      background: #fff1f2;
    }

    .planner-workspace {
      min-height: 390px;
      border-radius: 8px;
      overflow: hidden;
    }

    .loading-row {
      display: grid;
      place-items: center;
      min-height: 220px;
    }

    .loading-row span {
      width: 46px;
      height: 46px;
      border: 4px solid #d7e1ee;
      border-top-color: #1e5b8f;
      border-radius: 999px;
      animation: spin 0.8s linear infinite;
    }

    @keyframes spin {
      to {
        transform: rotate(360deg);
      }
    }

    .empty-state {
      display: grid;
      place-items: center;
      align-content: center;
      min-height: 260px;
      gap: 8px;
      padding: 28px;
      text-align: center;
    }

    .empty-state h2 {
      font-size: 1.2rem;
    }

    .empty-state p {
      max-width: 520px;
      color: #64748b;
      line-height: 1.5;
    }

    .day-layout {
      display: grid;
      grid-template-columns: repeat(3, minmax(220px, 1fr));
      gap: 1px;
      background: #d9e2ef;
    }

    .day-column {
      display: grid;
      align-content: start;
      min-height: 360px;
      background: #ffffff;
    }

    .day-column.wide {
      grid-column: 1 / -1;
    }

    .section-heading,
    .rack-title-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      padding: 12px 14px;
      border-bottom: 1px solid #e2e8f0;
    }

    .section-heading h2,
    .rack-title-row h2 {
      font-size: 1.05rem;
    }

    .section-heading span,
    .rack-title-row span,
    .rack-counts span {
      color: #64748b;
      font-size: 0.85rem;
      font-weight: 700;
    }

    .mini-table,
    .room-status-list {
      display: grid;
      gap: 0;
    }

    .booking-line,
    .room-status-row {
      display: grid;
      grid-template-columns: minmax(180px, 1.3fr) minmax(110px, 0.7fr) minmax(88px, 0.55fr) minmax(112px, 0.7fr) minmax(78px, auto);
      gap: 12px;
      align-items: center;
      width: 100%;
      min-height: 64px;
      border: 0;
      border-bottom: 1px solid #eef2f7;
      padding: 12px 16px;
      color: #243246;
      background: #ffffff;
      cursor: pointer;
      text-align: left;
    }

    .room-status-row {
      grid-template-columns: minmax(220px, 1.2fr) minmax(130px, 0.6fr) minmax(170px, 1fr) minmax(90px, auto);
    }

    .booking-line:hover,
    .room-status-row:hover,
    tbody tr:hover {
      background: #f7fafc;
    }

    .booking-line strong,
    .room-status-row strong {
      display: block;
      color: #172033;
    }

    .booking-line b,
    .room-status-row b {
      color: #1e5b8f;
    }

    .quiet-row {
      padding: 18px 16px;
      color: #64748b;
      font-weight: 700;
    }

    .status-chip {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: fit-content;
      min-height: 26px;
      border-radius: 999px;
      padding: 0 10px;
      color: #344054;
      background: #eef2f7;
      font-size: 0.76rem;
      font-weight: 800;
      white-space: nowrap;
    }

    .status-chip.status-confirmed,
    .legend-item i.status-confirmed,
    .booking-bar.status-confirmed {
      color: #0b4ea2;
      background: #d9ecff;
    }

    .status-chip.status-checked-in,
    .legend-item i.status-checked-in,
    .booking-bar.status-checked-in {
      color: #1f6b33;
      background: #e0f5e9;
    }

    .status-chip.status-checked-out,
    .legend-item i.status-checked-out,
    .booking-bar.status-checked-out {
      color: #475467;
      background: #e5e7eb;
    }

    .legend-item i.status-hold,
    .status-chip.status-hold,
    .booking-bar.status-hold {
      color: #946200;
      background: #fff4cc;
    }

    .legend-item i.status-pending-payment,
    .status-chip.status-pending-payment,
    .booking-bar.status-pending-payment {
      color: #b54708;
      background: #ffead5;
    }

    .legend-item i.status-cancelled,
    .status-chip.status-cancelled,
    .booking-bar.status-cancelled {
      color: #b42318;
      background: #fdecea;
    }

    .legend-item i.status-no-show,
    .status-chip.status-no-show,
    .booking-bar.status-no-show {
      color: #7f1d1d;
      background: #fee2e2;
    }

    .legend-item i.status-maintenance,
    .block-bar.status-maintenance {
      color: #6d28d9;
      background: #ede9fe;
    }

    .legend-item i.status-out-of-order,
    .block-bar.status-out-of-order {
      color: #111827;
      background: #d1d5db;
    }

    .status-chip.status-paid {
      color: #075e54;
      background: #dff6ed;
    }

    .status-chip.status-partial,
    .status-chip.status-partially-paid {
      color: #744210;
      background: #fff4d6;
    }

    .status-chip.status-unpaid {
      color: #8a1f11;
      background: #ffe3dd;
    }

    .rack-shell,
    .month-shell,
    .list-shell {
      display: grid;
      min-width: 0;
      background: #ffffff;
    }

    .rack-scroll {
      overflow: auto;
      max-height: calc(100vh - 248px);
      min-height: 430px;
    }

    .rack-viewport {
      width: 100%;
      height: calc(100vh - 306px);
      min-height: 386px;
      min-width: calc(190px + (var(--days, 7) * 106px));
    }

    .rack-header,
    .rack-row {
      display: grid;
      grid-template-columns: 190px repeat(var(--days), minmax(106px, 1fr));
      min-width: calc(190px + (var(--days) * 106px));
    }

    .rack-header {
      position: sticky;
      top: 0;
      z-index: 4;
      background: #f2f6fb;
      border-bottom: 1px solid #d9e2ef;
    }

    .room-header,
    .room-cell {
      position: sticky;
      left: 0;
      z-index: 3;
      border-right: 1px solid #d9e2ef;
      background: #ffffff;
    }

    .room-header {
      display: grid;
      align-items: center;
      min-height: 46px;
      padding: 0 12px;
      color: #44536a;
      background: #f2f6fb;
      font-weight: 900;
    }

    .date-header {
      display: grid;
      gap: 2px;
      min-height: 46px;
      border: 0;
      border-right: 1px solid #d9e2ef;
      padding: 7px 8px;
      color: #344054;
      background: #f2f6fb;
      cursor: pointer;
      text-align: left;
    }

    .date-header.today {
      color: #124467;
      background: #e6f2fb;
    }

    .date-header span {
      color: #64748b;
      font-size: 0.78rem;
    }

    .rack-row {
      border-bottom: 1px solid #e5edf6;
    }

    .rack-row.group-row {
      min-height: 48px;
      background: #edf2f8;
    }

    .rack-group-label {
      position: sticky;
      left: 0;
      z-index: 3;
      display: flex;
      align-items: center;
      justify-content: space-between;
      grid-column: 1 / -1;
      min-height: 48px;
      padding: 0 16px;
      color: #1f2a3a;
      background: #edf2f8;
      border-right: 1px solid #d9e2ef;
      font-weight: 800;
    }

    .rack-group-label span {
      color: #64748b;
      font-size: 0.82rem;
    }

    .room-cell {
      display: grid;
      align-content: center;
      gap: 2px;
      min-height: 52px;
      border-top: 0;
      border-bottom: 0;
      border-left: 0;
      padding: 7px 12px;
      cursor: pointer;
      text-align: left;
    }

    .room-cell strong {
      font-size: 1rem;
    }

    .room-cell span,
    .room-cell small {
      color: #66758a;
      font-size: 0.76rem;
      font-weight: 700;
    }

    .rack-grid {
      position: relative;
      display: grid;
      grid-column: 2 / -1;
      grid-template-columns: repeat(var(--days), minmax(106px, 1fr));
      min-height: 52px;
    }

    .rack-day-cell {
      grid-row: 1;
      min-height: 52px;
      border: 0;
      border-right: 1px solid #eef2f7;
      background: #ffffff;
      cursor: pointer;
    }

    .rack-day-cell.today {
      background: #f3f9fd;
    }

    .booking-bar,
    .block-bar {
      position: relative;
      z-index: 2;
      grid-row: 1;
      align-self: start;
      display: grid;
      gap: 1px;
      min-height: 34px;
      margin: calc(5px + (var(--lane, 0) * 6px)) 5px 0;
      border: 1px solid rgba(23, 32, 51, 0.08);
      border-left: 4px solid currentColor;
      border-radius: 6px;
      padding: 5px 7px;
      color: #172033;
      background: #d9f0f7;
      box-shadow: 0 8px 18px rgba(15, 23, 42, 0.12);
      cursor: pointer;
      overflow: hidden;
      text-align: left;
    }

    .booking-bar strong,
    .block-bar strong {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
      font-size: 0.74rem;
    }

    .booking-bar span,
    .booking-bar small,
    .block-bar span {
      overflow: hidden;
      color: currentColor;
      font-size: 0.68rem;
      font-weight: 700;
      opacity: 0.8;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .block-bar {
      color: #5f370e;
      background: #ffefd0;
    }

    .month-grid {
      display: grid;
      grid-template-columns: repeat(7, minmax(132px, 1fr));
      border-top: 1px solid #e2e8f0;
      overflow-x: auto;
    }

    .month-weekday {
      padding: 11px 12px;
      color: #44536a;
      background: #f2f6fb;
      border-right: 1px solid #d9e2ef;
      border-bottom: 1px solid #d9e2ef;
      font-size: 0.78rem;
      font-weight: 900;
      text-transform: uppercase;
    }

    .month-cell {
      display: grid;
      align-content: start;
      gap: 5px;
      min-height: 156px;
      border: 0;
      border-right: 1px solid #e2e8f0;
      border-bottom: 1px solid #e2e8f0;
      padding: 12px;
      color: #243246;
      background: #ffffff;
      cursor: pointer;
      text-align: left;
    }

    .month-cell:hover {
      background: #f8fbfe;
    }

    .month-cell.muted {
      background: #f8fafc;
    }

    .month-cell:disabled {
      cursor: default;
    }

    .month-cell strong {
      color: #172033;
      font-size: 1rem;
    }

    .month-cell span,
    .month-cell small {
      color: #55657a;
      font-size: 0.77rem;
      font-weight: 700;
    }

    .table-wrap {
      overflow: auto;
      max-height: calc(100vh - 350px);
    }

    table {
      width: 100%;
      min-width: 960px;
      border-collapse: collapse;
    }

    th,
    td {
      border-bottom: 1px solid #e5edf6;
      padding: 12px;
      text-align: left;
      vertical-align: middle;
    }

    th {
      position: sticky;
      top: 0;
      z-index: 1;
      color: #4b5b70;
      background: #f2f6fb;
      font-size: 0.78rem;
      text-transform: uppercase;
    }

    td {
      color: #243246;
      font-size: 0.9rem;
    }

    tr.selected {
      background: #eef7ff;
    }

    @media (max-width: 1180px) {
      .planner-toolbar,
      .filters-panel {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }

      .view-switcher,
      .date-nav,
      .filter-actions,
      .search-field {
        grid-column: 1 / -1;
      }

      .summary-grid {
        grid-template-columns: repeat(4, minmax(120px, 1fr));
      }

      .day-layout {
        grid-template-columns: 1fr;
      }
    }

    @media (max-width: 760px) {
      .planner-page {
        padding: 14px;
      }

      .page-header,
      .planner-toolbar,
      .filters-panel {
        grid-template-columns: 1fr;
      }

      .page-header {
        display: grid;
      }

      .header-actions,
      .date-nav,
      .filter-actions {
        width: 100%;
      }

      .header-actions button,
      .date-nav button,
      .filter-actions button,
      .drawer-actions button {
        flex: 1 1 150px;
      }

      .summary-grid {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }

      .booking-line,
      .room-status-row {
        grid-template-columns: 1fr;
        gap: 6px;
      }

      .rack-scroll,
      .table-wrap {
        max-height: none;
      }

      table,
      thead,
      tbody,
      th,
      td,
      tr {
        display: block;
      }

      table {
        min-width: 0;
      }

      thead {
        display: none;
      }

      tr {
        border-bottom: 1px solid #d9e2ef;
        padding: 10px 0;
      }

      td {
        display: grid;
        grid-template-columns: 118px 1fr;
        gap: 10px;
        border: 0;
        padding: 6px 12px;
      }

      td::before {
        content: attr(data-label);
        color: #64748b;
        font-weight: 800;
      }

      .drawer-details {
        grid-template-columns: 1fr;
      }
    }
  `],
})
export class BookingPlannerPageComponent implements OnInit {
  private readonly plannerService = inject(BookingPlannerService);
  private readonly paymentService = inject(BookingPaymentService);
  private readonly rateInventoryService = inject(RateInventoryService);
  private readonly sourceChannelService = inject(SourceChannelService);
  private readonly roomApiService = inject(RoomApiService);
  private readonly translationService = inject(TranslationService);
  private readonly router = inject(Router);

  readonly viewOptions: PlannerViewOption[] = [
    { key: 'today', label: 'Today' },
    { key: 'day', label: 'Day' },
    { key: 'week', label: 'Week' },
    { key: 'month', label: 'Month' },
    { key: 'room-rack', label: 'Room Rack' },
    { key: 'list', label: 'List' },
  ];

  readonly bookingStatuses = ['Draft', 'Hold', 'PendingPayment', 'Confirmed', 'CheckedIn', 'CheckedOut', 'Cancelled', 'NoShow', 'Expired', 'Failed'];
  readonly paymentStatuses = ['Unpaid', 'Partial', 'PartiallyPaid', 'Paid', 'RefundDue', 'Refunded', 'Failed'];
  readonly monthWeekdays = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
  readonly legendItems: LegendItem[] = [
    { label: 'Confirmed', className: 'status-confirmed' },
    { label: 'Checked-in', className: 'status-checked-in' },
    { label: 'Checked-out', className: 'status-checked-out' },
    { label: 'Hold', className: 'status-hold' },
    { label: 'Pending Payment', className: 'status-pending-payment' },
    { label: 'Cancelled', className: 'status-cancelled' },
    { label: 'No-show', className: 'status-no-show' },
    { label: 'Maintenance', className: 'status-maintenance' },
    { label: 'Out of Order', className: 'status-out-of-order' },
  ];
  readonly roomStatusLegendItems: LegendItem[] = [
    { label: 'Clean', className: 'room-status-clean' },
    { label: 'Inspected', className: 'room-status-inspected' },
    { label: 'Dirty', className: 'room-status-dirty' },
    { label: 'In Cleaning', className: 'room-status-in-cleaning' },
    { label: 'Out of Service', className: 'room-status-out-service' },
    { label: 'Maintenance', className: 'room-status-maintenance' },
  ];

  hotels: RateInventoryLookup[] = [];
  roomTypes: RateInventoryLookup[] = [];
  floors: FloorMaster[] = [];
  bookingSources: BookingSource[] = [];

  hotelId = '';
  view: BookingPlannerView = 'week';
  selectedDate = this.toDateInput(new Date());
  fromDate = '';
  toDate = '';

  filters: PlannerFilters = {
    roomTypeId: null,
    floorId: null,
    bookingStatus: null,
    paymentStatus: null,
    bookingSourceId: null,
    search: null,
  };

  response: BookingPlannerResponse = this.emptyPlannerResponse();
  daySummary: BookingPlannerDaySummaryResponse | null = null;
  visibleDates: string[] = [];
  rackRows: RackRow[] = [];
  selectedBooking: BookingPlannerBooking | null = null;
  selectedRoom: BookingPlannerRoomStatus | null = null;
  selectedDateSummary: BookingPlannerDailySummary | null = null;
  selectedPaymentSummary: PaymentSummary | null = null;
  paymentReceipt: PaymentReceipt | null = null;
  fullView = false;
  loading = false;
  loadingLookups = false;
  errorMessage = '';

  ngOnInit(): void {
    this.applyRangeForView();
    this.loadLookups();
  }

  t(key: string, fallback: string): string {
    return this.translationService.translateOrDefault(key, fallback);
  }

  private apiMessage(error: unknown, fallback: string): string {
    const response = error as { error?: { message?: string; errors?: Record<string, string[] | string> } };
    const errors = response.error?.errors ? Object.values(response.error.errors).flat().filter(Boolean) : [];
    return errors[0]?.toString() || response.error?.message || fallback;
  }

  switchView(view: BookingPlannerView): void {
    this.view = view;
    if (view === 'today') {
      this.selectedDate = this.toDateInput(new Date());
    }
    this.applyRangeForView();
    this.closeDrawers();
    this.load();
  }

  dateChanged(): void {
    this.applyRangeForView();
    this.closeDrawers();
    this.load();
  }

  hotelChanged(hotelId: string): void {
    this.hotelId = hotelId;
    this.filters.roomTypeId = null;
    this.filters.floorId = null;
    this.loadHotelLookups();
    this.load();
  }

  resetFilters(): void {
    this.filters = {
      roomTypeId: null,
      floorId: null,
      bookingStatus: null,
      paymentStatus: null,
      bookingSourceId: null,
      search: null,
    };
    this.load();
  }

  load(): void {
    if (!this.hotelId) {
      this.response = this.emptyPlannerResponse();
      this.daySummary = null;
      this.rackRows = [];
      return;
    }

    this.applyRangeForView();
    this.errorMessage = '';
    this.loading = true;

    const query: BookingPlannerQuery = {
      fromDate: this.fromDate,
      toDate: this.toDate,
      view: this.view,
      roomTypeId: this.filters.roomTypeId,
      floorId: this.filters.floorId,
      bookingStatus: this.filters.bookingStatus,
      paymentStatus: this.filters.paymentStatus,
      bookingSourceId: this.filters.bookingSourceId,
      search: this.filters.search,
    };

    const dayQuery = {
      ...query,
      date: this.selectedDate,
    };

    forkJoin({
      planner: this.plannerService.planner(this.hotelId, query),
      day: this.isDayMode() ? this.plannerService.daySummary(this.hotelId, dayQuery) : of(null),
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: result => {
          this.response = result.planner;
          this.daySummary = result.day;
          this.visibleDates = this.buildVisibleDates(this.response.fromDate, this.response.toDate);
          this.rebuildRackRows();
        },
        error: error => {
          this.errorMessage = error?.error?.message ?? this.t('frontOffice.bookingPlanner.loadFailed', 'Unable to load booking planner.');
        },
      });
  }

  activeSummary(): BookingPlannerResponse['summary'] {
    return this.daySummary?.summary ?? this.response.summary;
  }

  dateLabel(): string {
    if (this.view === 'month' || this.view === 'room-rack') {
      return this.t('frontOffice.bookingPlanner.monthAnchor', 'Month');
    }
    if (this.view === 'week') {
      return this.t('frontOffice.bookingPlanner.weekAnchor', 'Week Date');
    }
    return this.t('frontOffice.bookingPlanner.date', 'Date');
  }

  rackTitle(): string {
    return this.view === 'room-rack'
      ? this.t('frontOffice.bookingPlanner.roomRackTimeline', 'Room Rack Timeline')
      : this.t('frontOffice.bookingPlanner.weekRoomRack', 'Week Room Rack');
  }

  rackWidthCss(): string {
    const roomColumnWidth = 190;
    const dateColumnWidth = 106;
    return `${roomColumnWidth + this.visibleDates.length * dateColumnWidth}px`;
  }

  monthTitle(): string {
    const date = this.parseDateInput(this.selectedDate);
    return new Intl.DateTimeFormat('en-IN', { month: 'long', year: 'numeric' }).format(date);
  }

  arrivals(): BookingPlannerBooking[] {
    if (this.daySummary) {
      return this.daySummary.arrivals.filter(booking => this.isPendingArrivalStatus(booking.bookingStatus));
    }
    return this.listBookings().filter(booking => this.sameDate(booking.checkInDate, this.selectedDate) && this.isPendingArrivalStatus(booking.bookingStatus));
  }

  departures(): BookingPlannerBooking[] {
    if (this.daySummary) {
      return this.daySummary.departures.filter(booking => this.isCheckedInStatus(booking.bookingStatus));
    }
    return this.listBookings().filter(booking => this.sameDate(booking.checkoutDate, this.selectedDate) && this.isCheckedInStatus(booking.bookingStatus));
  }

  inHouseBookings(): BookingPlannerBooking[] {
    if (this.daySummary) {
      return this.daySummary.inHouseGuests.filter(booking => this.isCheckedInStatus(booking.bookingStatus));
    }
    return this.listBookings().filter(booking => this.isCheckedInStatus(booking.bookingStatus) && this.isDateWithinStay(this.selectedDate, booking.checkInDate, booking.checkoutDate));
  }

  dayRooms(): BookingPlannerRoomStatus[] {
    if (this.daySummary) {
      return this.daySummary.rooms;
    }

    return this.response.rooms.map(room => ({
      ...room,
      currentBookingId: this.currentBookingForRoom(room.roomId)?.bookingId ?? null,
      currentBookingNumber: this.currentBookingForRoom(room.roomId)?.bookingNumber ?? null,
      currentGuestName: this.currentBookingForRoom(room.roomId)?.guestName ?? null,
      currentCheckoutDate: this.currentBookingForRoom(room.roomId)?.checkoutDate ?? null,
      upcomingBookingId: this.upcomingBookingRecordForRoom(room.roomId)?.bookingId ?? null,
      upcomingBookingNumber: this.upcomingBookingRecordForRoom(room.roomId)?.bookingNumber ?? null,
      upcomingGuestName: this.upcomingBookingRecordForRoom(room.roomId)?.guestName ?? null,
      upcomingCheckInDate: this.upcomingBookingRecordForRoom(room.roomId)?.checkInDate ?? null,
    }));
  }

  dayRoomOccupancy(room: BookingPlannerRoomStatus): string {
    if (room.currentBookingId) {
      return this.sameDate(room.currentCheckoutDate ?? '', this.selectedDate) ? 'DueOut' : 'Occupied';
    }
    if (room.upcomingBookingId && this.sameDate(room.upcomingCheckInDate ?? '', this.selectedDate)) {
      return 'DueIn';
    }
    return room.occupancyStatus || (room.canAssign ? 'Vacant' : 'Reserved');
  }

  dayRoomGuest(room: BookingPlannerRoomStatus): string {
    return room.currentGuestName ?? room.upcomingGuestName ?? '--';
  }

  dayRoomAction(room: BookingPlannerRoomStatus): string {
    const occupancy = this.dayRoomOccupancy(room);
    if (occupancy === 'DueOut') return this.t('frontOffice.common.checkout', 'Checkout');
    if (occupancy === 'DueIn') return this.t('frontOffice.common.assign', 'Assign');
    if (room.housekeepingStatus === 'Dirty') return this.t('frontOffice.bookingPlanner.sendCleaning', 'Send Cleaning');
    if (occupancy === 'Vacant' && room.canAssign) return this.t('frontOffice.common.assign', 'Assign');
    return this.t('common.view', 'View');
  }

  bookingsForRoom(roomId: string): BookingPlannerBooking[] {
    return this.response.bookings.filter(booking => booking.roomId === roomId && this.rangesOverlap(booking.checkInDate, booking.checkoutDate));
  }

  blocksForRoom(roomId: string): BookingPlannerBlock[] {
    return [...this.response.roomBlocks, ...this.response.maintenanceBlocks]
      .filter(block => block.roomId === roomId && this.rangesOverlap(block.fromDate, block.toDate));
  }

  listBookings(): BookingPlannerBooking[] {
    const seen = new Set<string>();
    return this.response.bookings.filter(booking => {
      if (seen.has(booking.bookingId)) {
        return false;
      }
      seen.add(booking.bookingId);
      return true;
    });
  }

  monthCells(): MonthCell[] {
    const anchor = this.parseDateInput(this.selectedDate);
    const first = new Date(anchor.getFullYear(), anchor.getMonth(), 1);
    const last = new Date(anchor.getFullYear(), anchor.getMonth() + 1, 0);
    const leading = first.getDay();
    const cells: MonthCell[] = [];
    const summaries = new Map(this.response.dailySummaries.map(summary => [summary.businessDate, summary]));

    for (let index = 0; index < leading; index += 1) {
      cells.push({ date: null, summary: null, muted: true });
    }

    for (let day = 1; day <= last.getDate(); day += 1) {
      const date = this.toDateInput(new Date(anchor.getFullYear(), anchor.getMonth(), day));
      cells.push({
        date,
        summary: summaries.get(date) ?? null,
        muted: false,
      });
    }

    while (cells.length % 7 !== 0) {
      cells.push({ date: null, summary: null, muted: true });
    }

    return cells;
  }

  hasMonthActivity(summary: BookingPlannerDailySummary | null): boolean {
    return !!summary && (
      summary.totalBookings > 0 ||
      summary.arrivals > 0 ||
      summary.departures > 0 ||
      summary.inHouse > 0 ||
      summary.occupancyPercentage > 0 ||
      summary.revenue > 0
    );
  }

  gridColumn(startDate: string, endDate: string): string {
    if (!this.visibleDates.length) {
      return '1 / 2';
    }

    const firstVisible = this.visibleDates[0];
    const lastVisible = this.addDays(this.visibleDates[this.visibleDates.length - 1], 1);
    const start = this.maxDate(startDate, firstVisible);
    const end = this.minDate(endDate, lastVisible);
    const startIndex = this.daysBetween(firstVisible, start);
    const endIndex = Math.max(startIndex + 1, this.daysBetween(firstVisible, end));

    return `${startIndex + 1} / ${endIndex + 1}`;
  }

  barLane(booking: BookingPlannerBooking, roomId: string): number {
    return this.bookingsForRoom(roomId).findIndex(item => item.bookingId === booking.bookingId) % 3;
  }

  isCellBusy(roomId: string, date: string): boolean {
    return this.bookingsForRoom(roomId).some(booking => this.isDateWithinStay(date, booking.checkInDate, booking.checkoutDate))
      || this.blocksForRoom(roomId).some(block => this.isDateWithinStay(date, block.fromDate, block.toDate));
  }

  isMaintenanceBlock(block: BookingPlannerBlock): boolean {
    return this.response.maintenanceBlocks.some(item => item.id === block.id);
  }

  trackRackRow(_index: number, row: RackRow): string {
    return row.key;
  }

  rebuildRackRows(): void {
    const rows: RackRow[] = [];
    const groupedRooms = new Map<string, BookingPlannerRoom[]>();

    for (const room of this.response.rooms) {
      const groupKey = `${room.floorName || 'No Floor'}|${room.roomTypeName}`;
      const rooms = groupedRooms.get(groupKey) ?? [];
      rooms.push(room);
      groupedRooms.set(groupKey, rooms);
    }

    for (const [groupKey, rooms] of groupedRooms) {
      const [floorName, roomTypeName] = groupKey.split('|');
      rows.push({
        kind: 'group',
        key: `group:${groupKey}`,
        label: `${floorName} / ${roomTypeName}`,
        meta: `${rooms.length} ${this.t('frontOffice.common.roomsLower', 'rooms')}`,
      });

      for (const room of rooms) {
        rows.push({
          kind: 'room',
          key: room.roomId,
          data: {
            room,
            bookings: this.bookingsForRoom(room.roomId).map((booking, index) => ({
              booking,
              gridColumn: this.gridColumn(booking.checkInDate, booking.checkoutDate),
              lane: index % 3,
              className: this.statusClass(booking.bookingStatus),
            })),
            blocks: this.blocksForRoom(room.roomId).map((block, index) => ({
              block,
              gridColumn: this.gridColumn(block.fromDate, block.toDate),
              lane: (index % 2) + 2,
              className: this.blockClass(block),
            })),
            busyDates: this.busyDatesForRoom(room.roomId),
            blockedDates: this.blockedDatesForRoom(room.roomId),
          },
        });
      }
    }

    this.rackRows = rows;
  }

  blockClass(block: BookingPlannerBlock): string {
    const normalized = this.statusClass(block.blockType);
    return this.isMaintenanceBlock(block) ? `${normalized} status-maintenance` : normalized;
  }

  busyDatesForRoom(roomId: string): Record<string, true> {
    const busy: Record<string, true> = {};
    const bookings = this.bookingsForRoom(roomId);
    const blocks = this.blocksForRoom(roomId);

    for (const date of this.visibleDates) {
      const bookingBusy = bookings.some(booking => this.isDateWithinStay(date, booking.checkInDate, booking.checkoutDate));
      const blockBusy = blocks.some(block => this.isDateWithinStay(date, block.fromDate, block.toDate));
      if (bookingBusy || blockBusy) {
        busy[date] = true;
      }
    }

    return busy;
  }

  blockedDatesForRoom(roomId: string): Record<string, true> {
    const blocked: Record<string, true> = {};
    const blocks = this.blocksForRoom(roomId);

    for (const date of this.visibleDates) {
      if (blocks.some(block => this.isDateWithinStay(date, block.fromDate, block.toDate))) {
        blocked[date] = true;
      }
    }

    return blocked;
  }

  openEmptyCell(room: BookingPlannerRoom, date: string): void {
    if (this.isCellBusy(room.roomId, date)) {
      return;
    }

    void this.router.navigate(['/admin/front-office/bookings/new'], {
      queryParams: {
        hotelId: this.hotelId,
        roomId: room.roomId,
        roomTypeId: room.roomTypeId,
        checkInDate: date,
        preferredRoom: room.roomNumber,
      },
    });
  }

  openDay(date: string): void {
    this.selectedDate = date;
    this.view = 'day';
    this.applyRangeForView();
    this.closeDrawers();
    this.load();
  }

  openDateSummary(date: string): void {
    this.selectedBooking = null;
    this.selectedRoom = null;
    this.selectedDateSummary = this.response.dailySummaries.find(summary => summary.businessDate === date) ?? {
      businessDate: date,
      totalBookings: 0,
      arrivals: 0,
      departures: 0,
      inHouse: 0,
      availableRooms: this.response.summary.availableRooms,
      occupancyPercentage: 0,
      revenue: 0,
    };
  }

  openBookingDrawer(booking: BookingPlannerBooking): void {
    this.selectedRoom = null;
    this.selectedDateSummary = null;
    this.selectedBooking = booking;
  }

  openRoomDrawer(room: BookingPlannerRoom): void {
    this.selectedBooking = null;
    this.selectedDateSummary = null;
    const dayRoom = this.dayRooms().find(item => item.roomId === room.roomId);
    this.selectedRoom = dayRoom ?? {
      ...room,
      currentBookingId: this.currentBookingForRoom(room.roomId)?.bookingId ?? null,
      currentBookingNumber: this.currentBookingForRoom(room.roomId)?.bookingNumber ?? null,
      currentGuestName: this.currentBookingForRoom(room.roomId)?.guestName ?? null,
      currentCheckoutDate: this.currentBookingForRoom(room.roomId)?.checkoutDate ?? null,
      upcomingBookingId: this.upcomingBookingRecordForRoom(room.roomId)?.bookingId ?? null,
      upcomingBookingNumber: this.upcomingBookingRecordForRoom(room.roomId)?.bookingNumber ?? null,
      upcomingGuestName: this.upcomingBookingRecordForRoom(room.roomId)?.guestName ?? null,
      upcomingCheckInDate: this.upcomingBookingRecordForRoom(room.roomId)?.checkInDate ?? null,
    };
  }

  closeDrawers(): void {
    this.selectedBooking = null;
    this.selectedRoom = null;
    this.selectedDateSummary = null;
  }

  viewBooking(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'view']);
  }

  editBooking(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'edit']);
  }

  collectPayment(booking: BookingPlannerBooking): void {
    if (!this.canCollectPayment(booking)) {
      return;
    }

    this.errorMessage = '';
    this.paymentService.summary(booking.bookingId).subscribe({
      next: summary => {
        this.selectedPaymentSummary = summary;
      },
      error: error => {
        this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.paymentOpenFailed', 'Unable to open payment collection.'));
      },
    });
  }

  paymentCompleted(paymentId: string): void {
    this.selectedPaymentSummary = null;
    this.closeDrawers();
    this.load();
    this.paymentService.receipt(paymentId).subscribe({
      next: receipt => {
        this.paymentReceipt = receipt;
      },
      error: error => {
        this.errorMessage = this.apiMessage(error, this.t('frontOffice.arrivals.receiptLoadFailed', 'Payment collected, but receipt could not be loaded.'));
      },
    });
  }

  checkIn(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'check-in']);
  }

  checkout(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'checkout']);
  }

  cancelBooking(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'cancel']);
  }

  roomMove(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/room-move'], { queryParams: { bookingId: booking.bookingId } });
  }

  markNoShow(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/no-show-pending'], { queryParams: { bookingId: booking.bookingId } });
  }

  toggleFullView(): void {
    this.fullView = !this.fullView;
  }

  @HostListener('document:keydown.escape')
  exitFullView(): void {
    if (this.fullView) {
      this.fullView = false;
    }
  }

  goToday(): void {
    this.selectedDate = this.toDateInput(new Date());
    this.view = 'today';
    this.applyRangeForView();
    this.closeDrawers();
    this.load();
  }

  movePeriod(direction: -1 | 1): void {
    const selected = this.parseDateInput(this.selectedDate);
    if (this.view === 'month' || this.view === 'room-rack') {
      selected.setMonth(selected.getMonth() + direction);
      this.selectedDate = this.toDateInput(selected);
    } else if (this.view === 'week') {
      this.selectedDate = this.addDays(this.selectedDate, direction * 7);
    } else {
      this.selectedDate = this.addDays(this.selectedDate, direction);
    }

    this.applyRangeForView();
    this.closeDrawers();
    this.load();
  }

  goNewReservation(): void {
    void this.router.navigate(['/admin/front-office/bookings/new'], {
      queryParams: {
        hotelId: this.hotelId || null,
        checkInDate: this.selectedDate,
      },
    });
  }

  currentHotelName(): string {
    return this.hotels.find(hotel => hotel.id === this.hotelId)?.name ?? '--';
  }

  blockedRoomsForDate(date: string): number {
    return [...this.response.roomBlocks, ...this.response.maintenanceBlocks]
      .filter(block => this.isDateWithinStay(date, block.fromDate, block.toDate))
      .map(block => block.roomId)
      .filter((roomId, index, roomIds) => roomIds.indexOf(roomId) === index)
      .length;
  }

  goRoomStatus(room: BookingPlannerRoom, status: string): void {
    void this.router.navigate(['/admin/housekeeping-maintenance/room-status-board'], {
      queryParams: { roomId: room.roomId, status },
    });
  }

  goBlockRoom(room: BookingPlannerRoom): void {
    void this.router.navigate(['/admin/housekeeping-maintenance/out-of-service'], {
      queryParams: { roomId: room.roomId },
    });
  }

  goMaintenance(room: BookingPlannerRoom): void {
    void this.router.navigate(['/admin/housekeeping-maintenance/maintenance-requests'], {
      queryParams: { roomId: room.roomId },
    });
  }

  viewRoom(room: BookingPlannerRoom): void {
    void this.router.navigate(['/admin/property/rooms/rooms'], {
      queryParams: { roomId: room.roomId, hotelId: this.hotelId },
    });
  }

  currentGuestForRoom(roomId: string): string | null {
    return this.currentBookingForRoom(roomId)?.guestName ?? null;
  }

  upcomingBookingForRoom(roomId: string): string | null {
    const booking = this.upcomingBookingRecordForRoom(roomId);
    return booking ? `${booking.bookingNumber} · ${booking.guestName || '--'} · ${booking.checkInDate}` : null;
  }

  actionLabel(booking: BookingPlannerBooking, section: 'arrival' | 'departure'): string {
    if (section === 'arrival' && this.isCheckedInStatus(booking.bookingStatus)) {
      return this.t('common.view', 'View');
    }

    if (this.isClosedBookingStatus(booking.bookingStatus)) {
      return this.t('common.view', 'View');
    }

    if (section === 'departure') {
      return booking.balanceAmount > 0
        ? this.t('frontOffice.bookingPlanner.collectCheckout', 'Collect / Checkout')
        : this.t('frontOffice.common.checkout', 'Checkout');
    }

    if (booking.balanceAmount > 0 || booking.paymentStatus === 'Partial' || booking.paymentStatus === 'PartiallyPaid') {
      return this.t('frontOffice.bookingPlanner.collectCheckIn', 'Collect / Check-in');
    }

    return this.t('frontOffice.common.checkIn', 'Check-in');
  }

  isCheckedInStatus(status: string | null | undefined): boolean {
    return (status ?? '').toLowerCase() === 'checkedin';
  }

  isPendingArrivalStatus(status: string | null | undefined): boolean {
    return ['confirmed', 'hold', 'pendingpayment'].includes((status ?? '').toLowerCase());
  }

  isClosedBookingStatus(status: string | null | undefined): boolean {
    return ['checkedout', 'cancelled', 'noshow', 'expired', 'failed'].includes((status ?? '').toLowerCase());
  }

  canCollectPayment(booking: BookingPlannerBooking): boolean {
    return booking.balanceAmount > 0 && !this.isClosedBookingStatus(booking.bookingStatus);
  }

  canCheckInBooking(booking: BookingPlannerBooking): boolean {
    return this.isPendingArrivalStatus(booking.bookingStatus);
  }

  canCheckoutBooking(booking: BookingPlannerBooking): boolean {
    return this.isCheckedInStatus(booking.bookingStatus);
  }

  canCancelBooking(booking: BookingPlannerBooking): boolean {
    return this.isPendingArrivalStatus(booking.bookingStatus);
  }

  canMarkNoShowBooking(booking: BookingPlannerBooking): boolean {
    return this.isPendingArrivalStatus(booking.bookingStatus);
  }

  canRoomMoveBooking(booking: BookingPlannerBooking): boolean {
    return this.isCheckedInStatus(booking.bookingStatus) && !!booking.roomId;
  }

  label(value: string | null | undefined): string {
    if (!value) {
      return '--';
    }

    return value
      .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
      .replace(/[-_]+/g, ' ')
      .replace(/\s+/g, ' ')
      .trim();
  }

  statusClass(value: string | null | undefined): string {
    if (!value) {
      return 'status-default';
    }

    const normalized = value
      .replace(/([a-z0-9])([A-Z])/g, '$1-$2')
      .replace(/[\s_]+/g, '-')
      .toLowerCase();
    return `status-${normalized}`;
  }

  money(value: number | null | undefined): string {
    return new Intl.NumberFormat('en-IN', {
      style: 'currency',
      currency: 'INR',
      maximumFractionDigits: 0,
    }).format(value ?? 0);
  }

  weekday(date: string): string {
    return new Intl.DateTimeFormat('en-IN', { weekday: 'short' }).format(this.parseDateInput(date));
  }

  dayMonth(date: string): string {
    return new Intl.DateTimeFormat('en-IN', { day: '2-digit', month: 'short' }).format(this.parseDateInput(date));
  }

  dayNumber(date: string): string {
    return new Intl.DateTimeFormat('en-IN', { day: 'numeric' }).format(this.parseDateInput(date));
  }

  formatDisplayDate(date: string): string {
    return new Intl.DateTimeFormat('en-IN', { day: '2-digit', month: 'short', year: 'numeric' }).format(this.parseDateInput(date));
  }

  isToday(date: string): boolean {
    return this.sameDate(date, this.toDateInput(new Date()));
  }

  private loadLookups(): void {
    this.loadingLookups = true;
    forkJoin({
      hotels: this.rateInventoryService.listHotels().pipe(catchError(() => of([] as RateInventoryLookup[]))),
      sources: this.sourceChannelService.listBookingSources({ page: 1, size: 200, status: 'Active' }).pipe(catchError(() => of({ items: [] as BookingSource[] }))),
    })
      .pipe(finalize(() => (this.loadingLookups = false)))
      .subscribe(result => {
        this.hotels = result.hotels;
        this.bookingSources = result.sources.items;

        if (!this.hotelId && this.hotels.length) {
          this.hotelId = this.hotels[0].id;
          this.loadHotelLookups();
          this.load();
        }
      });
  }

  private loadHotelLookups(): void {
    if (!this.hotelId) {
      this.roomTypes = [];
      this.floors = [];
      return;
    }

    forkJoin({
      roomTypes: this.rateInventoryService.listRoomTypeLookups(this.hotelId).pipe(catchError(() => of([] as RateInventoryLookup[]))),
      floors: this.roomApiService.listFloors(this.hotelId, { page: 1, size: 200, status: 'Active' }).pipe(catchError(() => of({ items: [] as FloorMaster[] }))),
    }).subscribe(result => {
      this.roomTypes = result.roomTypes;
      this.floors = result.floors.items;
    });
  }

  private isDayMode(): boolean {
    return this.view === 'today' || this.view === 'day';
  }

  private applyRangeForView(): void {
    const selected = this.parseDateInput(this.selectedDate);

    if (this.view === 'today' || this.view === 'day') {
      this.fromDate = this.toDateInput(selected);
      this.toDate = this.toDateInput(selected);
    } else if (this.view === 'week') {
      const weekStart = this.addDays(this.toDateInput(selected), -selected.getDay());
      this.fromDate = weekStart;
      this.toDate = this.addDays(weekStart, 6);
    } else if (this.view === 'month') {
      this.fromDate = this.toDateInput(new Date(selected.getFullYear(), selected.getMonth(), 1));
      this.toDate = this.toDateInput(new Date(selected.getFullYear(), selected.getMonth() + 1, 0));
    } else if (this.view === 'room-rack') {
      this.fromDate = this.toDateInput(new Date(selected.getFullYear(), selected.getMonth(), 1));
      this.toDate = this.toDateInput(new Date(selected.getFullYear(), selected.getMonth() + 1, 0));
    } else {
      this.fromDate = this.addDays(this.toDateInput(selected), -7);
      this.toDate = this.addDays(this.toDateInput(selected), 30);
    }

    this.visibleDates = this.buildVisibleDates(this.fromDate, this.toDate);
  }

  private buildVisibleDates(fromDate: string, toDate: string): string[] {
    const dates: string[] = [];
    let cursor = fromDate;

    while (cursor <= toDate && dates.length < 62) {
      dates.push(cursor);
      cursor = this.addDays(cursor, 1);
    }

    return dates;
  }

  private rangesOverlap(startDate: string, endDate: string): boolean {
    const from = this.fromDate;
    const toExclusive = this.addDays(this.toDate, 1);
    return startDate < toExclusive && endDate > from;
  }

  private isDateWithinStay(date: string, startDate: string, endDate: string): boolean {
    return date >= startDate && date < endDate;
  }

  private currentBookingForRoom(roomId: string): BookingPlannerBooking | null {
    return this.response.bookings.find(booking => booking.roomId === roomId && this.isDateWithinStay(this.selectedDate, booking.checkInDate, booking.checkoutDate)) ?? null;
  }

  private upcomingBookingRecordForRoom(roomId: string): BookingPlannerBooking | null {
    return this.response.bookings
      .filter(booking => booking.roomId === roomId && booking.checkInDate >= this.selectedDate)
      .sort((left, right) => left.checkInDate.localeCompare(right.checkInDate))[0] ?? null;
  }

  private sameDate(left: string, right: string): boolean {
    return left === right;
  }

  private minDate(left: string, right: string): string {
    return left <= right ? left : right;
  }

  private maxDate(left: string, right: string): string {
    return left >= right ? left : right;
  }

  private daysBetween(startDate: string, endDate: string): number {
    const start = this.parseDateInput(startDate);
    const end = this.parseDateInput(endDate);
    return Math.round((end.getTime() - start.getTime()) / 86_400_000);
  }

  private addDays(date: string, amount: number): string {
    const parsed = this.parseDateInput(date);
    parsed.setDate(parsed.getDate() + amount);
    return this.toDateInput(parsed);
  }

  private parseDateInput(value: string): Date {
    const [year, month, day] = value.split('-').map(Number);
    return new Date(year, (month || 1) - 1, day || 1);
  }

  private toDateInput(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private emptyPlannerResponse(): BookingPlannerResponse {
    return {
      hotelId: this.hotelId,
      fromDate: this.fromDate,
      toDate: this.toDate,
      view: this.view,
      rooms: [],
      bookings: [],
      roomBlocks: [],
      maintenanceBlocks: [],
      dailySummaries: [],
      summary: {
        arrivals: 0,
        departures: 0,
        inHouse: 0,
        availableRooms: 0,
        blockedRooms: 0,
        maintenanceRooms: 0,
        occupancyPercentage: 0,
        revenue: 0,
      },
    };
  }
}
