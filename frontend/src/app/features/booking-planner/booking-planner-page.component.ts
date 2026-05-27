import { CommonModule } from '@angular/common';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { Component, HostBinding, HostListener, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { catchError, finalize, forkJoin, of } from 'rxjs';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { AvailabilitySearchResult } from '../../core/models/availability-search.model';
import {
  HOUSEKEEPING_STATUSES,
  MAINTENANCE_STATUSES,
  OPERATIONAL_STATUSES,
  ROOM_BLOCK_TYPES,
  TASK_PRIORITIES,
} from '../../core/models/housekeeping-maintenance.model';
import type {
  BookingPlannerBlock,
  BookingPlannerBooking,
  BookingPlannerDailySummary,
  BookingPlannerDaySummaryResponse,
  BookingPlannerMovePreviewResponse,
  BookingPlannerQuery,
  BookingPlannerResizePreviewResponse,
  BookingPlannerResponse,
  BookingPlannerRoom,
  BookingPlannerRoomMergePreviewResponse,
  BookingPlannerRoomSplitPreviewResponse,
  BookingPlannerRoomSegment,
  BookingPlannerRoomStatus,
  BookingPlannerView,
} from '../../core/models/booking-planner.model';
import type { WalkInAssignableRoom } from '../../core/models/walk-in-booking.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { FloorMaster } from '../../core/models/room-setup.model';
import type { BookingSource } from '../../core/models/source-channel.model';
import { AvailabilitySearchService } from '../../core/services/availability-search.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { BookingPlannerService } from '../../core/services/booking-planner.service';
import { HousekeepingMaintenanceService } from '../../core/services/housekeeping-maintenance.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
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

type RackDensity = 'compact' | 'comfortable';

type RackRow =
  | { kind: 'group'; key: string; groupKey: string; label: string; meta: string; collapsed: boolean }
  | { kind: 'room'; key: string; data: RackRoomData };

type RackWorkflowType = 'move' | 'resize' | 'split' | 'merge';
type RackContextType = 'empty' | 'booking' | 'room' | 'date';
type RackQuickActionType = 'walk-in' | 'reservation';
type RackQuickActionStatus = 'Idle' | 'Checking' | 'Available' | 'Unavailable' | 'Error';
type RackDirectActionType = 'block-room' | 'maintenance-request' | 'room-status';
type RackWorkflowTone = 'neutral' | 'info' | 'positive' | 'warning' | 'danger';

interface RackWorkflowChange {
  label: string;
  before: string;
  after: string;
  badge?: string;
  tone?: RackWorkflowTone;
}

interface RackWorkflowMetric {
  label: string;
  value: string;
  hint?: string;
  tone?: RackWorkflowTone;
}

interface RackWorkflowDialog {
  type: RackWorkflowType;
  title: string;
  booking?: BookingPlannerBooking;
  changes?: RackWorkflowChange[];
  impactItems?: RackWorkflowMetric[];
  currentLines: string[];
  newLines: string[];
  impactLines: string[];
  warnings: string[];
  errors: string[];
  canApply: boolean;
  reason: string;
  reasonPlaceholder?: string;
  applyLabel: string;
  previewToken?: string | null;
  payload: Record<string, unknown>;
}

interface RackDragState {
  booking: BookingPlannerBooking;
  originalRoomId: string;
  originalCheckInDate: string;
  originalCheckoutDate: string;
}

interface RackResizeState {
  booking: BookingPlannerBooking;
  edge: 'left' | 'right';
  startClientX: number;
  draftCheckInDate: string;
  draftCheckoutDate: string;
}

interface RackContextMenu {
  type: RackContextType;
  x: number;
  y: number;
  booking?: BookingPlannerBooking;
  room?: BookingPlannerRoom;
  date?: string;
}

interface RackQuickActionDrawer {
  type: RackQuickActionType;
  room: BookingPlannerRoom | null;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children: number;
  ratePlanId: string;
  guestName: string;
  mobileNumber: string;
  email: string;
  notes: string;
  status: RackQuickActionStatus;
  message: string;
  availableRooms: number;
  totalAmount: number | null;
  availabilityOptionId?: string | null;
  selectedRoomTypeId?: string | null;
  selectedRoomTypeName?: string | null;
  selectedRatePlanName?: string | null;
}

interface RackDirectActionDrawer {
  type: RackDirectActionType;
  room: BookingPlannerRoom;
  date: string;
  blockType: string;
  blockReason: string;
  blockFromDate: string;
  blockToDate: string;
  blockDescription: string;
  issueType: string;
  priority: string;
  maintenanceDescription: string;
  createRoomBlock: boolean;
  maintenanceBlockType: string;
  maintenanceFromDate: string;
  maintenanceToDate: string;
  maintenanceRemarks: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: '' | 'true' | 'false';
  statusReason: string;
  overrideAllowed: boolean;
}

interface RackSplitDialog {
  booking: BookingPlannerBooking;
  splitDate: string;
  newRoomId: string;
  reason: string;
  preview?: BookingPlannerRoomSplitPreviewResponse;
}

interface RackMergeDialog {
  booking: BookingPlannerBooking;
  assignmentIds: string[];
  targetRoomId: string;
  reason: string;
  preview?: BookingPlannerRoomMergePreviewResponse;
}

@Component({
  selector: 'app-booking-planner-page',
  standalone: true,
  imports: [CommonModule, FormsModule, ScrollingModule, CollectPaymentDialogComponent, PaymentReceiptDialogComponent],
  template: `
    <section
      class="planner-page"
      [class.full-view]="fullView"
      [class.compact-chrome]="compactPlannerChrome"
      [class.rack-density-compact]="rackDensity === 'compact'"
      [class.rack-density-comfortable]="rackDensity === 'comfortable'"
    >
      <header class="page-header">
        <div>
          <span class="eyebrow">{{ t('frontOffice.title', 'Front Office') }}</span>
          <h1>{{ t('frontOffice.bookingPlanner.title', 'Booking Planner') }}</h1>
          <p class="page-purpose">{{ t('frontOffice.bookingPlanner.subtitle', 'Calendar, room rack, reservation timeline, and booking list for admin operations.') }}</p>
        </div>
        <div class="header-actions">
          <div class="planner-range-pill">
            <span>{{ t('frontOffice.bookingPlanner.window', 'Window') }}</span>
            <strong>{{ formatDisplayDate(fromDate) }} - {{ formatDisplayDate(toDate) }}</strong>
          </div>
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

      <section class="planner-mini-summary" [attr.aria-label]="t('frontOffice.bookingPlanner.bookingSummary', 'Booking Summary')">
        <span><b>{{ t('frontOffice.common.arrivals', 'Arrivals') }}</b>{{ activeSummary().arrivals }}</span>
        <span><b>{{ t('frontOffice.common.departures', 'Departures') }}</b>{{ activeSummary().departures }}</span>
        <span><b>{{ t('frontOffice.common.inHouse', 'In-house') }}</b>{{ activeSummary().inHouse }}</span>
        <span><b>{{ t('frontOffice.common.availableRooms', 'Available Rooms') }}</b>{{ activeSummary().availableRooms }}</span>
        <span><b>{{ t('frontOffice.common.occupancy', 'Occupancy') }}</b>{{ activeSummary().occupancyPercentage | number: '1.0-1' }}%</span>
        <span><b>{{ t('frontOffice.common.revenue', 'Revenue') }}</b>{{ money(activeSummary().revenue) }}</span>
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
            <div class="rack-action-toolbar" aria-label="Room rack quick actions">
              <div class="rack-action-group primary-actions">
                <button type="button" class="secondary-btn" (click)="openToolbarReservation()">New Booking</button>
                <button type="button" class="secondary-btn" (click)="openToolbarWalkIn()">Walk-in</button>
                <button type="button" class="secondary-btn" [disabled]="!toolbarRoom()" [attr.title]="toolbarBlockRoomTitle()" [attr.aria-label]="toolbarBlockRoomTitle()" (click)="openToolbarBlockRoom()">Block Room</button>
                <button type="button" class="secondary-btn" [disabled]="!toolbarRoom()" [attr.title]="toolbarMaintenanceTitle()" [attr.aria-label]="toolbarMaintenanceTitle()" (click)="openToolbarMaintenance()">Maintenance</button>
              </div>
              <div class="rack-action-group">
                <button type="button" class="secondary-btn" (click)="expandAllRackGroups()">Expand</button>
                <button type="button" class="secondary-btn" (click)="collapseAllRackGroups()">Collapse</button>
              </div>
              <div class="rack-action-group display-actions">
                <div class="segmented-control" aria-label="Planner display controls">
                  <button type="button" [class.active]="compactPlannerChrome" (click)="setCompactChrome(true)">Compact</button>
                  <button type="button" [class.active]="!compactPlannerChrome" (click)="setCompactChrome(false)">Full</button>
                </div>
                <div class="segmented-control" aria-label="Room rack density">
                  <button type="button" [class.active]="rackDensity === 'compact'" (click)="setRackDensity('compact')">Dense</button>
                  <button type="button" [class.active]="rackDensity === 'comfortable'" (click)="setRackDensity('comfortable')">Comfort</button>
                </div>
              </div>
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
                  <button
                    type="button"
                    class="date-header"
                    (click)="openDateSummary(date)"
                    (contextmenu)="openDateContext($event, date)"
                    [class.today]="isToday(date)"
                  >
                    <strong>{{ weekday(date) }}</strong>
                    <span>{{ dayMonth(date) }}</span>
                    @if (isToday(date)) {
                      <em>Today</em>
                    }
                  </button>
                }
              </div>

              <cdk-virtual-scroll-viewport class="rack-viewport" [itemSize]="rackRowHeight()" minBufferPx="480" maxBufferPx="960">
                <div
                  *cdkVirtualFor="let row of rackRows; trackBy: trackRackRow"
                  class="rack-row"
                  [class.group-row]="row.kind === 'group'"
                  [style.--days]="visibleDates.length"
                >
                  @if (row.kind === 'group') {
                    <button
                      type="button"
                      class="rack-group-label"
                      [attr.aria-expanded]="!row.collapsed"
                      (click)="toggleRackGroup(row.groupKey)"
                    >
                      <i aria-hidden="true">{{ row.collapsed ? '+' : '-' }}</i>
                      <strong>{{ row.label }}</strong>
                      <span>{{ row.meta }}</span>
                    </button>
                  } @else {
                  @let room = row.data.room;
                  <button type="button" class="room-cell" (click)="openRoomDrawer(row.data.room)" (contextmenu)="openRoomContext($event, row.data.room)">
                    <span class="room-cell-head">
                      <strong>{{ row.data.room.roomNumber }}</strong>
                      <i [ngClass]="roomAvailabilityClass(room)" [attr.title]="roomAvailabilityLabel(room)"></i>
                    </span>
                    <span class="room-type-line">{{ row.data.room.roomTypeName }}</span>
                    <span class="room-status-stack">
                      <em [ngClass]="statusClass(room.housekeepingStatus)">{{ label(room.housekeepingStatus) }}</em>
                      <em [ngClass]="statusClass(room.maintenanceStatus)">{{ label(room.maintenanceStatus) }}</em>
                    </span>
                  </button>

                  <div class="rack-grid">
                    @for (date of visibleDates; track date) {
                      <button
                        type="button"
                        class="rack-day-cell"
                        [class.today]="isToday(date)"
                        [class.busy]="row.data.blockedDates[date]"
                        [class.occupied]="row.data.busyDates[date] && !row.data.blockedDates[date]"
                        [class.drag-target]="draggingBooking && canDropBookingOnCell(room, date)"
                        [class.drag-conflict]="draggingBooking && !canDropBookingOnCell(room, date)"
                        (click)="openEmptyCell($event, room, date)"
                        (contextmenu)="openEmptyCellContext($event, room, date)"
                        (dragover)="allowBookingDrop($event, room, date)"
                        (drop)="dropBookingOnCell($event, room, date)"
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
                        [attr.draggable]="bar.booking.canDrag && !isResizingBooking(bar.booking) ? 'true' : null"
                        [class.workflow-disabled]="!bar.booking.canDrag"
                        [class.can-resize]="bar.booking.canResize"
                        [class.dragging]="isDraggingBooking(bar.booking)"
                        [class.resizing]="isResizingBooking(bar.booking)"
                        [attr.title]="bookingBarTitle(bar.booking)"
                        (dragstart)="startBookingDrag($event, bar.booking)"
                        (dragend)="endBookingDrag()"
                        (click)="openBookingDrawer(bar.booking); $event.stopPropagation()"
                        (contextmenu)="openBookingContext($event, bar.booking)"
                      >
                        @let booking = bar.booking;
                        @if (booking.canResize) {
                          <span
                            class="resize-handle left"
                            (pointerdown)="startBookingResize($event, booking, 'left')"
                            (click)="$event.stopPropagation()"
                            title="Resize check-in date"
                            aria-hidden="true"
                          ></span>
                        }
                        <span class="bar-primary-row">
                          <strong>{{ bar.booking.guestName || bar.booking.bookingNumber }}</strong>
                          <em class="bar-night-count">{{ bookingNightLabel(booking) }}</em>
                        </span>
                        <small>{{ booking.bookingNumber }} / {{ label(booking.bookingStatus) }} / {{ booking.roomTypeName }}</small>
                        <em class="bar-range">{{ dayMonth(booking.checkInDate) }} - {{ dayMonth(booking.checkoutDate) }}</em>
                        <span>{{ booking.roomNumber || booking.roomTypeName }} · {{ label(booking.paymentStatus) }}</span>
                        @if (isResizingBooking(booking)) {
                          <em class="resize-range">{{ resizeState?.draftCheckInDate }} - {{ resizeState?.draftCheckoutDate }}</em>
                        }
                        @if (booking.canResize) {
                          <span
                            class="resize-handle right"
                            (pointerdown)="startBookingResize($event, booking, 'right')"
                            (click)="$event.stopPropagation()"
                            title="Resize checkout date"
                            aria-hidden="true"
                          ></span>
                        }
                      </button>
                    }

                    @for (bar of row.data.blocks; track bar.block.id + bar.block.blockType) {
                      <button
                        type="button"
                        class="block-bar"
                        [ngClass]="bar.className"
                        [style.grid-column]="bar.gridColumn"
                        [style.--lane]="bar.lane"
                        [attr.title]="blockBarTitle(bar.block)"
                        (click)="openRoomDrawer(room); $event.stopPropagation()"
                      >
                        @let block = bar.block;
                        <span class="bar-primary-row">
                          <strong>{{ label(block.blockType) }}</strong>
                          <em class="bar-night-count">{{ blockNightLabel(block) }}</em>
                        </span>
                        <span>{{ block.reason || label(block.blockStatus) }}</span>
                        <small>{{ dayMonth(block.fromDate) }} - {{ dayMonth(block.toDate) }}</small>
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
          @if (canSplitBooking(selectedBooking)) {
            <button type="button" class="secondary-btn" (click)="openSplitWorkflow(selectedBooking)">{{ t('frontOffice.bookingPlanner.splitRoomStay', 'Split Room Stay') }}</button>
          }
          @if (canMergeBooking(selectedBooking)) {
            <button type="button" class="secondary-btn" (click)="openMergeWorkflow(selectedBooking)">{{ t('frontOffice.bookingPlanner.mergeRoomSegments', 'Merge Room Segments') }}</button>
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
          @if (canOpenRoomBlockAction(selectedRoom)) {
            <button type="button" class="secondary-btn" (click)="goBlockRoom(selectedRoom)">{{ t('frontOffice.common.blockRoom', 'Block Room') }}</button>
          } @else {
            <button type="button" class="secondary-btn" disabled>{{ t('frontOffice.bookingPlanner.roomAlreadyBlocked', 'Room Blocked') }}</button>
          }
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

    @if (quickAction) {
      <div class="drawer-backdrop" (click)="closeQuickAction()"></div>
      <aside class="side-drawer quick-action-drawer" aria-live="polite" role="dialog" aria-modal="true">
        <div class="drawer-header">
          <div>
            <span>{{ quickAction.type === 'walk-in' ? 'Front desk' : 'Reservation' }}</span>
            <h2>{{ quickActionTitle() }}</h2>
          </div>
          <button type="button" class="icon-btn" (click)="closeQuickAction()" aria-label="Close">x</button>
        </div>

        <div class="quick-action-body">
          <div class="quick-action-summary">
            <div>
              <span>Room</span>
              <strong>{{ quickActionRoomTitle() }}</strong>
              <small>{{ quickActionRoomSubtitle() }}</small>
            </div>
            <div>
              <span>Stay</span>
              <strong>{{ quickAction.checkInDate }} to {{ quickAction.checkoutDate }}</strong>
              <small>{{ quickActionNights() }} {{ quickActionNights() === 1 ? 'night' : 'nights' }}</small>
            </div>
            <div>
              <span>Status</span>
              <strong>{{ label(quickAction.status) }}</strong>
              <small>{{ quickAction.message || quickActionSubtitle() }}</small>
            </div>
          </div>

          <div class="quick-action-form">
            <label>
              <span>Check-in</span>
              <input type="date" name="quickCheckInDate" [(ngModel)]="quickAction.checkInDate" (ngModelChange)="quickActionChanged()" />
            </label>
            <label>
              <span>Checkout</span>
              <input type="date" name="quickCheckoutDate" [(ngModel)]="quickAction.checkoutDate" (ngModelChange)="quickActionChanged()" />
            </label>
            <label>
              <span>Adults</span>
              <input type="number" name="quickAdults" min="1" [(ngModel)]="quickAction.adults" (ngModelChange)="quickActionChanged()" />
            </label>
            <label>
              <span>Children</span>
              <input type="number" name="quickChildren" min="0" [(ngModel)]="quickAction.children" (ngModelChange)="quickActionChanged()" />
            </label>
            <label class="full">
              <span>Rate Plan</span>
              <select name="quickRatePlanId" [(ngModel)]="quickAction.ratePlanId" (ngModelChange)="quickActionChanged()">
                <option value="">Select rate plan</option>
                @for (ratePlan of ratePlans; track ratePlan.id) {
                  <option [value]="ratePlan.id">{{ ratePlan.name }}</option>
                }
              </select>
            </label>
            <label>
              <span>Guest Name</span>
              <input name="quickGuestName" [(ngModel)]="quickAction.guestName" />
            </label>
            <label>
              <span>Mobile</span>
              <input name="quickMobileNumber" [(ngModel)]="quickAction.mobileNumber" />
            </label>
            <label class="full">
              <span>Email</span>
              <input name="quickEmail" type="email" [(ngModel)]="quickAction.email" />
            </label>
            <label class="full">
              <span>Notes</span>
              <textarea name="quickNotes" rows="3" [(ngModel)]="quickAction.notes"></textarea>
            </label>
          </div>

          <div class="quick-action-status" [ngClass]="quickActionStatusClass()">
            <strong>{{ quickAction.message || 'Ready' }}</strong>
            @if (quickAction.totalAmount !== null) {
              <span>{{ money(quickAction.totalAmount) }}</span>
            }
          </div>
        </div>

        <div class="drawer-actions quick-drawer-actions">
          <button type="button" class="secondary-btn" (click)="checkQuickActionAvailability()" [disabled]="workflowBusy">
            {{ workflowBusy ? 'Checking...' : 'Check Availability' }}
          </button>
          <button type="button" class="primary-btn" (click)="openFullQuickActionForm()">{{ quickActionPrimaryLabel() }}</button>
          <button type="button" class="secondary-btn" (click)="closeQuickAction()">Cancel</button>
        </div>
      </aside>
    }

    @if (directAction) {
      <div class="drawer-backdrop" (click)="closeDirectAction()"></div>
      <aside class="side-drawer quick-action-drawer direct-action-drawer" aria-live="polite" role="dialog" aria-modal="true">
        <div class="drawer-header">
          <div>
            <span>{{ t('frontOffice.bookingPlanner.directCalendarEdit', 'Direct calendar edit') }}</span>
            <h2>{{ directActionTitle() }}</h2>
          </div>
          <button type="button" class="icon-btn" (click)="closeDirectAction()" aria-label="Close">x</button>
        </div>

        <div class="quick-action-body">
          <div class="quick-action-summary">
            <div>
              <span>Room</span>
              <strong>{{ directAction.room.roomNumber }}</strong>
              <small>{{ directAction.room.roomTypeName }}</small>
            </div>
            <div>
              <span>Date</span>
              <strong>{{ formatDisplayDate(directAction.date) }}</strong>
              <small>{{ directAction.room.floorName || directAction.room.buildingName || '--' }}</small>
            </div>
            <div>
              <span>Current Status</span>
              <strong>{{ label(directAction.room.housekeepingStatus) }} / {{ label(directAction.room.maintenanceStatus) }}</strong>
              <small>{{ directAction.room.isAvailableForBooking ? 'Available for booking' : 'Not available for booking' }}</small>
            </div>
          </div>

          @if (directAction.type === 'block-room') {
            <div class="quick-action-form">
              <label>
                <span>Block Type</span>
                <select name="directBlockType" [(ngModel)]="directAction.blockType">
                  @for (type of directBlockTypes; track type) {
                    <option [value]="type">{{ label(type) }}</option>
                  }
                </select>
              </label>
              <label>
                <span>From Date</span>
                <input type="date" name="directBlockFromDate" [(ngModel)]="directAction.blockFromDate" />
              </label>
              <label>
                <span>To Date</span>
                <input type="date" name="directBlockToDate" [(ngModel)]="directAction.blockToDate" />
              </label>
              <label class="full">
                <span>Reason <b>*</b></span>
                <input name="directBlockReason" [(ngModel)]="directAction.blockReason" placeholder="Example: Room requires maintenance block" />
              </label>
              <label class="full">
                <span>Description</span>
                <textarea name="directBlockDescription" rows="3" [(ngModel)]="directAction.blockDescription"></textarea>
              </label>
            </div>
          }

          @if (directAction.type === 'maintenance-request') {
            <div class="quick-action-form">
              <label>
                <span>Issue Type <b>*</b></span>
                <input name="directIssueType" [(ngModel)]="directAction.issueType" placeholder="Example: AC repair" />
              </label>
              <label>
                <span>Priority</span>
                <select name="directPriority" [(ngModel)]="directAction.priority">
                  @for (priority of directPriorities; track priority) {
                    <option [value]="priority">{{ label(priority) }}</option>
                  }
                </select>
              </label>
              <label class="full">
                <span>Description <b>*</b></span>
                <textarea name="directMaintenanceDescription" rows="3" [(ngModel)]="directAction.maintenanceDescription" placeholder="Describe the maintenance issue"></textarea>
              </label>
              <label class="direct-check full">
                <input type="checkbox" name="directCreateRoomBlock" [(ngModel)]="directAction.createRoomBlock" />
                <span>Create room block for this maintenance request</span>
              </label>
              @if (directAction.createRoomBlock) {
                <label>
                  <span>Block Type</span>
                  <select name="directMaintenanceBlockType" [(ngModel)]="directAction.maintenanceBlockType">
                    @for (type of directBlockTypes; track type) {
                      <option [value]="type">{{ label(type) }}</option>
                    }
                  </select>
                </label>
                <label>
                  <span>From Date</span>
                  <input type="date" name="directMaintenanceFromDate" [(ngModel)]="directAction.maintenanceFromDate" />
                </label>
                <label>
                  <span>To Date</span>
                  <input type="date" name="directMaintenanceToDate" [(ngModel)]="directAction.maintenanceToDate" />
                </label>
              }
              <label class="full">
                <span>Remarks</span>
                <textarea name="directMaintenanceRemarks" rows="2" [(ngModel)]="directAction.maintenanceRemarks"></textarea>
              </label>
            </div>
          }

          @if (directAction.type === 'room-status') {
            <div class="quick-action-form">
              <label>
                <span>Housekeeping</span>
                <select name="directHousekeepingStatus" [(ngModel)]="directAction.housekeepingStatus">
                  @for (status of directHousekeepingStatuses; track status) {
                    <option [value]="status">{{ label(status) }}</option>
                  }
                </select>
              </label>
              <label>
                <span>Maintenance</span>
                <select name="directMaintenanceStatus" [(ngModel)]="directAction.maintenanceStatus">
                  @for (status of directMaintenanceStatuses; track status) {
                    <option [value]="status">{{ label(status) }}</option>
                  }
                </select>
              </label>
              <label>
                <span>Operational</span>
                <select name="directOperationalStatus" [(ngModel)]="directAction.operationalStatus">
                  @for (status of directOperationalStatuses; track status) {
                    <option [value]="status">{{ label(status) }}</option>
                  }
                </select>
              </label>
              <label>
                <span>Booking Availability</span>
                <select name="directAvailableForBooking" [(ngModel)]="directAction.isAvailableForBooking">
                  <option value="true">Available</option>
                  <option value="false">Not available</option>
                </select>
              </label>
              <label class="direct-check full">
                <input type="checkbox" name="directOverrideAllowed" [(ngModel)]="directAction.overrideAllowed" />
                <span>Allow override if backend finds a status conflict</span>
              </label>
              <label class="full">
                <span>Reason <b>*</b></span>
                <textarea name="directStatusReason" rows="3" [(ngModel)]="directAction.statusReason" placeholder="Example: Room inspected by supervisor"></textarea>
              </label>
            </div>
          }
        </div>

        <div class="drawer-actions quick-drawer-actions">
          <button type="button" class="primary-btn" (click)="applyDirectAction()" [disabled]="workflowBusy || !canApplyDirectAction()">
            {{ workflowBusy ? 'Saving...' : directActionApplyLabel() }}
          </button>
          <button type="button" class="secondary-btn" (click)="closeDirectAction()">Cancel</button>
        </div>
      </aside>
    }

    @if (contextMenu) {
      <div class="context-scrim" (click)="closeContextMenu()"></div>
      <nav class="rack-context-menu" [style.left.px]="contextMenu.x" [style.top.px]="contextMenu.y" aria-label="Room rack actions" role="menu">
        <div class="context-menu-head">
          <span>{{ contextMenuHeader() }}</span>
          <strong>{{ contextMenuTitle() }}</strong>
          @if (contextMenuSubtitle()) {
            <small>{{ contextMenuSubtitle() }}</small>
          }
        </div>
        @if (contextMenu.type === 'empty') {
          <button type="button" class="context-action primary-action" role="menuitem" (click)="createReservationFromContext(true)"><span>W</span><strong>Walk-in Booking</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="createReservationFromContext(false)"><span>+</span><strong>New Reservation</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="blockRoomFromContext()"><span>B</span><strong>Block Room</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="maintenanceFromContext()"><span>M</span><strong>Maintenance Request</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="viewRoomFromContext()"><span>i</span><strong>View Room</strong></button>
        }
        @if (contextMenu.type === 'booking' && contextMenu.booking) {
          <button type="button" class="context-action primary-action" role="menuitem" (click)="openBookingQuickView(contextMenu.booking)"><span>Q</span><strong>Quick View</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="editBooking(contextMenu.booking)"><span>E</span><strong>Edit Booking</strong></button>
          @if (canCollectPayment(contextMenu.booking)) {
            <button type="button" class="context-action" role="menuitem" (click)="collectPayment(contextMenu.booking)"><span>$</span><strong>Collect Payment</strong></button>
          }
          @if (canCheckInBooking(contextMenu.booking)) {
            <button type="button" class="context-action" role="menuitem" (click)="checkIn(contextMenu.booking)"><span>In</span><strong>Check-in</strong></button>
          }
          @if (canCheckoutBooking(contextMenu.booking)) {
            <button type="button" class="context-action" role="menuitem" (click)="checkout(contextMenu.booking)"><span>Out</span><strong>Checkout</strong></button>
          }
          @if (canSplitBooking(contextMenu.booking)) {
            <button type="button" class="context-action" role="menuitem" (click)="openSplitWorkflow(contextMenu.booking)"><span>S</span><strong>Split Room Stay</strong></button>
          }
          @if (canMergeBooking(contextMenu.booking)) {
            <button type="button" class="context-action" role="menuitem" (click)="openMergeWorkflow(contextMenu.booking)"><span>G</span><strong>Merge Room Segments</strong></button>
          }
        }
        @if (contextMenu.type === 'room' && contextMenu.room) {
          <button type="button" class="context-action primary-action" role="menuitem" (click)="openRoomDrawer(contextMenu.room)"><span>i</span><strong>View Room</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="goRoomStatus(contextMenu.room, 'Dirty')"><span>D</span><strong>Mark Dirty</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="goRoomStatus(contextMenu.room, 'Clean')"><span>C</span><strong>Mark Clean</strong></button>
          @if (canOpenRoomBlockAction(contextMenu.room)) {
            <button type="button" class="context-action" role="menuitem" (click)="goBlockRoom(contextMenu.room)"><span>B</span><strong>Block Room</strong></button>
          } @else {
            <button type="button" class="context-action" role="menuitem" disabled><span>B</span><strong>Room Blocked</strong></button>
          }
          <button type="button" class="context-action" role="menuitem" (click)="goMaintenance(contextMenu.room)"><span>M</span><strong>Maintenance Request</strong></button>
        }
        @if (contextMenu.type === 'date' && contextMenu.date) {
          <button type="button" class="context-action primary-action" role="menuitem" (click)="openDay(contextMenu.date)"><span>A</span><strong>View Arrivals</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="openDay(contextMenu.date)"><span>D</span><strong>View Departures</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="openDateSummary(contextMenu.date)"><span>O</span><strong>View Occupancy</strong></button>
          <button type="button" class="context-action" role="menuitem" (click)="createBookingForDate(contextMenu.date)"><span>+</span><strong>Create Booking</strong></button>
        }
      </nav>
    }

    @if (workflowDialog) {
      <div class="modal-backdrop" (click)="closeWorkflowDialog()"></div>
      <section class="workflow-modal" role="dialog" aria-modal="true">
        <div class="workflow-header">
          <div>
            <span>{{ workflowDialog.booking?.bookingNumber || t('frontOffice.bookingPlanner.workflow', 'Planner Workflow') }}</span>
            <h2>{{ workflowDialog.title }}</h2>
            @if (workflowDialog.booking?.guestName) {
              <p class="workflow-guest">
                <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
                <strong>{{ displayGuestName(workflowDialog.booking?.guestName) }}</strong>
              </p>
            }
          </div>
          <button type="button" class="icon-btn" (click)="closeWorkflowDialog()" aria-label="Close">x</button>
        </div>
        @if (workflowDialog.changes?.length) {
          <div class="workflow-change-panel">
            @for (change of workflowDialog.changes; track change.label) {
              <article class="workflow-change-card">
                <span>{{ change.label }}</span>
                <div class="workflow-change-values">
                  <strong>{{ change.before }}</strong>
                  <i aria-hidden="true">→</i>
                  <strong>{{ change.after }}</strong>
                </div>
                @if (change.badge) {
                  <em [ngClass]="'tone-' + (change.tone || 'neutral')">{{ change.badge }}</em>
                }
              </article>
            }
          </div>
        } @else {
          <div class="workflow-grid">
            <div>
              <h3>Current</h3>
              @for (line of workflowDialog.currentLines; track line) {
                <p>{{ line }}</p>
              }
            </div>
            <div>
              <h3>New</h3>
              @for (line of workflowDialog.newLines; track line) {
                <p>{{ line }}</p>
              }
            </div>
          </div>
        }
        <div class="workflow-impact" [class.workflow-impact-modern]="workflowDialog.impactItems?.length">
          <h3>Impact</h3>
          @if (workflowDialog.impactItems?.length) {
            <div class="workflow-impact-list">
              @for (item of workflowDialog.impactItems; track item.label) {
                <article [ngClass]="'tone-' + (item.tone || 'neutral')">
                  <span>{{ item.label }}</span>
                  <strong>{{ item.value }}</strong>
                  @if (item.hint) {
                    <small>{{ item.hint }}</small>
                  }
                </article>
              }
            </div>
          } @else {
            @for (line of workflowDialog.impactLines; track line) {
              <p>{{ line }}</p>
            }
          }
          @for (warning of workflowDialog.warnings; track warning) {
            <p class="warning-line">{{ warning }}</p>
          }
          @for (error of workflowDialog.errors; track error) {
            <p class="error-line">{{ error }}</p>
          }
        </div>
        <label class="reason-field">
          <span>Reason <strong>*</strong></span>
          <textarea
            [(ngModel)]="workflowDialog.reason"
            rows="3"
            [attr.placeholder]="workflowDialog.reasonPlaceholder || 'Enter reason for audit trail'"
          ></textarea>
          <small>Required for audit trail.</small>
        </label>
        <div class="workflow-actions">
          <button type="button" class="secondary-btn" (click)="closeWorkflowDialog()">Cancel</button>
          <button type="button" class="primary-btn" [disabled]="workflowBusy || !workflowDialog.canApply || !workflowDialog.reason.trim()" (click)="applyWorkflowDialog()">
            {{ workflowBusy ? t('common.processing', 'Processing') : workflowDialog.applyLabel }}
          </button>
        </div>
      </section>
    }

    @if (splitDialog) {
      <div class="modal-backdrop" (click)="closeSplitMergeDialogs()"></div>
      <section class="workflow-modal" role="dialog" aria-modal="true">
        <div class="workflow-header">
          <div>
            <span>{{ splitDialog.booking.bookingNumber }}</span>
            <h2>Split Room Stay</h2>
            @if (splitDialog.booking.guestName) {
              <p class="workflow-guest">
                <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
                <strong>{{ displayGuestName(splitDialog.booking.guestName) }}</strong>
              </p>
            }
          </div>
          <button type="button" class="icon-btn" (click)="closeSplitMergeDialogs()" aria-label="Close">x</button>
        </div>
        <div class="split-setup-summary">
          <article>
            <span>Current Stay</span>
            <strong>{{ splitCurrentRoomLabel(splitDialog.booking) }}</strong>
            <small>{{ formatDateRange(splitDialog.booking.checkInDate, splitDialog.booking.checkoutDate) }}</small>
          </article>
          <article>
            <span>Planned Segments</span>
            <strong>{{ splitCurrentRoomLabel(splitDialog.booking) }}: {{ formatDateRange(splitDialog.booking.checkInDate, splitDialog.splitDate) }}</strong>
            <small>{{ splitSelectedRoomLabel(splitDialog) }}: {{ formatDateRange(splitDialog.splitDate, splitDialog.booking.checkoutDate) }}</small>
          </article>
        </div>
        <div class="workflow-grid split-setup-fields">
          <label>
            <span>Split Date</span>
            <input type="date" [(ngModel)]="splitDialog.splitDate" />
          </label>
          <label>
            <span>Second Segment Room</span>
            <select [(ngModel)]="splitDialog.newRoomId">
              @for (room of splitCandidateRooms(splitDialog.booking); track room.roomId) {
                <option [value]="room.roomId">{{ room.roomNumber }} - {{ room.roomTypeName }}</option>
              }
            </select>
          </label>
        </div>
        <label class="reason-field">
          <span>Reason <strong>*</strong></span>
          <textarea
            [(ngModel)]="splitDialog.reason"
            rows="3"
            [attr.placeholder]="t('frontOffice.bookingPlanner.splitReasonPlaceholder', 'Example: Room maintenance required')"
          ></textarea>
          <small>Required for audit trail.</small>
        </label>
        <div class="workflow-actions">
          <button type="button" class="secondary-btn" (click)="closeSplitMergeDialogs()">Cancel</button>
          <button type="button" class="primary-btn" [disabled]="workflowBusy || !splitDialog.newRoomId" (click)="previewSplitWorkflow()">Preview Split</button>
        </div>
      </section>
    }

    @if (mergeDialog) {
      <div class="modal-backdrop" (click)="closeSplitMergeDialogs()"></div>
      <section class="workflow-modal" role="dialog" aria-modal="true">
        <div class="workflow-header">
          <div>
            <span>{{ mergeDialog.booking.bookingNumber }}</span>
            <h2>Merge Room Segments</h2>
          </div>
          <button type="button" class="icon-btn" (click)="closeSplitMergeDialogs()" aria-label="Close">x</button>
        </div>
        <div class="workflow-segments">
          @for (segment of segmentsForBooking(mergeDialog.booking.bookingId); track segment.roomAssignmentId || segment.roomNumber) {
            <p>{{ segment.roomNumber }} | {{ segment.fromDate }} to {{ segment.toDate }}</p>
          }
        </div>
        <label>
          <span>Target Room</span>
          <select [(ngModel)]="mergeDialog.targetRoomId">
            @for (room of mergeCandidateRooms(mergeDialog.booking); track room.roomId) {
              <option [value]="room.roomId">{{ room.roomNumber }} - {{ room.roomTypeName }}</option>
            }
          </select>
        </label>
        <label class="reason-field">
          <span>Reason</span>
          <textarea [(ngModel)]="mergeDialog.reason" rows="3"></textarea>
        </label>
        <div class="workflow-actions">
          <button type="button" class="secondary-btn" (click)="closeSplitMergeDialogs()">Cancel</button>
          <button type="button" class="primary-btn" [disabled]="workflowBusy || mergeDialog.assignmentIds.length < 2" (click)="previewMergeWorkflow()">Preview Merge</button>
        </div>
      </section>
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
      background: #eef3f7;
      color: #172033;
    }

    button,
    input,
    select {
      font: inherit;
    }

    .planner-page {
      --rack-row-height: 96px;
      --rack-booking-bar-height: 56px;
      --planner-blue: #1e5b8f;
      --planner-line: #d9e4ef;
      --planner-soft: #f7fafc;
      display: grid;
      gap: 8px;
      padding: 10px 14px 16px;
    }

    .planner-page.rack-density-compact {
      --rack-row-height: 76px;
      --rack-booking-bar-height: 44px;
    }

    .page-header,
    .planner-toolbar,
    .filters-panel,
    .legend-panel,
    .planner-mini-summary,
    .summary-strip,
    .planner-workspace {
      border: 1px solid #d9e2ef;
      background: #ffffff;
      box-shadow: 0 10px 26px rgba(31, 45, 61, 0.05);
    }

    .page-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 18px;
      padding: 10px 14px;
      border-radius: 8px;
      border-left: 4px solid #1e5b8f;
    }

    .compact-chrome .page-header {
      align-items: center;
      padding: 8px 12px;
    }

    .compact-chrome .page-purpose {
      display: none;
    }

    .compact-chrome h1 {
      font-size: 1.26rem;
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

    .planner-range-pill {
      display: grid;
      gap: 1px;
      min-height: 38px;
      min-width: 190px;
      border: 1px solid #d7e2ee;
      border-radius: 8px;
      padding: 6px 10px;
      background: #f8fbff;
    }

    .planner-range-pill span {
      color: #64748b;
      font-size: 0.65rem;
      font-weight: 900;
      text-transform: uppercase;
    }

    .planner-range-pill strong {
      color: #172033;
      font-size: 0.78rem;
      white-space: nowrap;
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

    .primary-btn:not(:disabled):hover,
    .secondary-btn:not(:disabled):hover {
      transform: translateY(-1px);
      box-shadow: 0 10px 20px rgba(30, 91, 143, 0.12);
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

    select:focus,
    input:focus {
      border-color: #7ab0da;
      box-shadow: 0 0 0 3px rgba(30, 91, 143, 0.12);
      outline: none;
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

    .planner-mini-summary {
      display: none;
      align-items: center;
      gap: 6px;
      flex-wrap: wrap;
      position: sticky;
      top: 0;
      z-index: 6;
      padding: 6px 8px;
      border-radius: 8px;
      background: #ffffff;
    }

    .compact-chrome .planner-mini-summary {
      display: flex;
    }

    .compact-chrome .summary-strip {
      display: none;
    }

    .compact-chrome .planner-toolbar,
    .compact-chrome .filters-panel {
      gap: 6px;
      padding: 6px 10px;
    }

    .compact-chrome .legend-panel {
      padding: 4px 8px;
    }

    .planner-mini-summary span {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      min-height: 24px;
      border: 1px solid #dbe5f0;
      border-radius: 999px;
      padding: 0 9px;
      color: #172033;
      background: #f8fbff;
      font-size: 0.74rem;
      font-weight: 900;
      white-space: nowrap;
    }

    .planner-mini-summary b {
      color: #64748b;
      font-size: 0.66rem;
      font-weight: 900;
      text-transform: uppercase;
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

    .rack-title-row {
      flex-wrap: wrap;
      background: #ffffff;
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

    .rack-counts span {
      display: inline-flex;
      align-items: center;
      min-height: 24px;
      border-radius: 999px;
      padding: 0 9px;
      color: #475569;
      background: #eef4fa;
      font-size: 0.74rem;
      font-weight: 900;
    }

    .rack-action-toolbar {
      display: flex;
      align-items: center;
      justify-content: flex-end;
      gap: 8px;
      flex: 1 1 540px;
      flex-wrap: wrap;
    }

    .rack-action-group {
      display: inline-flex;
      align-items: center;
      gap: 5px;
      min-height: 36px;
      border: 1px solid #dbe5f0;
      border-radius: 8px;
      padding: 3px;
      background: #f8fbff;
    }

    .rack-action-group.primary-actions {
      background: #f3f8fd;
    }

    .rack-action-group.display-actions {
      gap: 6px;
      padding: 0;
      border: 0;
      background: transparent;
    }

    .segmented-control {
      display: inline-grid;
      grid-auto-flow: column;
      gap: 2px;
      min-height: 32px;
      border-radius: 8px;
      padding: 3px;
      background: #edf2f8;
    }

    .segmented-control button {
      min-height: 26px;
      border: 0;
      border-radius: 6px;
      padding: 0 9px;
      color: #44536a;
      background: transparent;
      cursor: pointer;
      font-weight: 850;
      white-space: nowrap;
    }

    .segmented-control button.active {
      color: #ffffff;
      background: #1e5b8f;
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

    .rack-shell {
      background: #fbfdff;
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
      background: #f8fbff;
      border-bottom: 1px solid #d9e2ef;
      box-shadow: 0 6px 16px rgba(15, 23, 42, 0.04);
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
      background: #f8fbff;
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
      background: #f8fbff;
      cursor: pointer;
      text-align: left;
    }

    .date-header.today {
      color: #124467;
      background: #e6f2fb;
      box-shadow: inset 0 -3px 0 #1e5b8f;
    }

    .date-header span {
      color: #64748b;
      font-size: 0.78rem;
    }

    .date-header em {
      justify-self: start;
      border-radius: 999px;
      padding: 1px 6px;
      color: #ffffff;
      background: #1e5b8f;
      font-size: 0.62rem;
      font-style: normal;
      font-weight: 900;
      text-transform: uppercase;
    }

    .rack-row {
      min-height: var(--rack-row-height);
      border-bottom: 1px solid #e5edf6;
    }

    .rack-row.group-row {
      min-height: var(--rack-row-height);
      background: #edf2f8;
    }

    .rack-group-label {
      position: sticky;
      left: 0;
      z-index: 3;
      display: flex;
      align-items: center;
      justify-content: flex-start;
      gap: 10px;
      grid-column: 1 / -1;
      min-height: var(--rack-row-height);
      width: 100%;
      border: 0;
      padding: 0 16px;
      color: #1f2a3a;
      background: #eaf1f8;
      border-right: 1px solid #d9e2ef;
      cursor: pointer;
      font-weight: 800;
      text-align: left;
    }

    .rack-group-label i {
      display: inline-grid;
      place-items: center;
      width: 22px;
      height: 22px;
      border-radius: 6px;
      color: #1e5b8f;
      background: #ffffff;
      font-style: normal;
      font-weight: 900;
    }

    .rack-group-label span {
      margin-left: auto;
      color: #64748b;
      font-size: 0.82rem;
    }

    .room-cell {
      display: grid;
      align-content: center;
      gap: 4px;
      min-height: var(--rack-row-height);
      border-top: 0;
      border-bottom: 0;
      border-left: 0;
      padding: 8px 12px;
      cursor: pointer;
      text-align: left;
    }

    .room-cell-head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      min-width: 0;
    }

    .room-cell-head strong {
      color: #0f2744;
      font-size: 1.02rem;
    }

    .room-cell-head i {
      width: 10px;
      height: 10px;
      flex: 0 0 auto;
      border-radius: 999px;
      box-shadow: 0 0 0 3px rgba(148, 163, 184, 0.16);
    }

    .room-availability-ready {
      background: #12b76a;
    }

    .room-availability-attention {
      background: #f59e0b;
    }

    .room-availability-occupied {
      background: #64748b;
    }

    .room-availability-blocked {
      background: #ef4444;
    }

    .room-type-line {
      color: #66758a;
      font-size: 0.76rem;
      font-weight: 700;
    }

    .room-status-stack {
      display: flex;
      gap: 4px;
      flex-wrap: wrap;
      min-width: 0;
    }

    .room-status-stack em {
      max-width: 72px;
      overflow: hidden;
      border: 1px solid #dbe5f0;
      border-radius: 999px;
      padding: 1px 6px;
      color: #475569;
      background: #f8fafc;
      font-size: 0.63rem;
      font-style: normal;
      font-weight: 900;
      line-height: 1.35;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .rack-grid {
      position: relative;
      display: grid;
      grid-column: 2 / -1;
      grid-template-columns: repeat(var(--days), minmax(106px, 1fr));
      min-height: var(--rack-row-height);
    }

    .rack-day-cell {
      grid-row: 1;
      min-height: var(--rack-row-height);
      border: 0;
      border-right: 1px solid #eef2f7;
      background: #ffffff;
      cursor: pointer;
    }

    .rack-day-cell.today {
      background: #f0f8ff;
      box-shadow: inset 1px 0 0 rgba(30, 91, 143, 0.32);
    }

    .booking-bar,
    .block-bar {
      position: relative;
      z-index: 2;
      grid-row: 1;
      align-self: center;
      display: grid;
      gap: 2px;
      min-height: var(--rack-booking-bar-height);
      margin: calc(var(--lane, 0) * 8px) 8px;
      border: 1px solid rgba(23, 32, 51, 0.08);
      border-top: 0;
      border-left: 1px solid rgba(23, 32, 51, 0.08);
      border-radius: 6px;
      padding: 9px 10px 8px 16px;
      color: #172033;
      background: #d9f0f7;
      box-shadow: 0 8px 18px rgba(15, 23, 42, 0.12);
      cursor: pointer;
      overflow: hidden;
      text-align: left;
    }

    .booking-bar::after,
    .block-bar::after {
      content: "";
      position: absolute;
      left: 0;
      top: 10px;
      bottom: 10px;
      width: 4px;
      border-radius: 0 999px 999px 0;
      background: currentColor;
      pointer-events: none;
    }

    .booking-bar strong,
    .block-bar strong {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
      font-size: 0.74rem;
    }

    .bar-primary-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      min-width: 0;
    }

    .bar-night-count {
      flex: 0 0 auto;
      border-radius: 999px;
      padding: 1px 6px;
      color: currentColor;
      background: rgba(255, 255, 255, 0.58);
      font-size: 0.62rem;
      font-style: normal;
      font-weight: 900;
      line-height: 1.35;
    }

    .booking-bar > span:not(.bar-primary-row),
    .booking-bar small,
    .booking-bar > em:not(.bar-night-count),
    .block-bar > span:not(.bar-primary-row),
    .block-bar small {
      overflow: hidden;
      color: currentColor;
      font-size: 0.68rem;
      font-weight: 700;
      opacity: 0.8;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .booking-bar > em:not(.bar-night-count),
    .block-bar small {
      font-style: normal;
      opacity: 0.72;
    }

    .room-status-stack em.status-clean,
    .room-status-stack em.status-inspected,
    .room-status-stack em.status-none {
      border-color: #b7e0c9;
      color: #146c43;
      background: #edfdf4;
    }

    .room-status-stack em.status-dirty,
    .room-status-stack em.status-in-cleaning {
      border-color: #f8d99a;
      color: #92400e;
      background: #fff7df;
    }

    .room-status-stack em.status-out-of-service,
    .room-status-stack em.status-out-of-order,
    .room-status-stack em.status-maintenance,
    .room-status-stack em.status-under-maintenance,
    .room-status-stack em.status-blocked {
      border-color: #fecaca;
      color: #991b1b;
      background: #fff1f2;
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
  private readonly walkInService = inject(WalkInBookingService);
  private readonly availabilitySearchService = inject(AvailabilitySearchService);
  private readonly sourceChannelService = inject(SourceChannelService);
  private readonly roomApiService = inject(RoomApiService);
  private readonly housekeepingService = inject(HousekeepingMaintenanceService);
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
  readonly directBlockTypes = ROOM_BLOCK_TYPES;
  readonly directPriorities = TASK_PRIORITIES;
  readonly directHousekeepingStatuses = HOUSEKEEPING_STATUSES;
  readonly directMaintenanceStatuses = MAINTENANCE_STATUSES;
  readonly directOperationalStatuses = OPERATIONAL_STATUSES;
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
  ratePlans: RateInventoryLookup[] = [];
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
  compactPlannerChrome = true;
  rackDensity: RackDensity = 'compact';
  private readonly collapsedRackGroups = new Set<string>();
  loading = false;
  loadingLookups = false;
  workflowBusy = false;
  errorMessage = '';
  draggingBooking: RackDragState | null = null;
  resizeState: RackResizeState | null = null;
  workflowDialog: RackWorkflowDialog | null = null;
  contextMenu: RackContextMenu | null = null;
  quickAction: RackQuickActionDrawer | null = null;
  directAction: RackDirectActionDrawer | null = null;
  splitDialog: RackSplitDialog | null = null;
  mergeDialog: RackMergeDialog | null = null;

  @HostBinding('class.planner-full-view-active')
  get plannerFullViewActive(): boolean {
    return this.fullView;
  }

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

  rackRowHeight(): number {
    return this.rackDensity === 'compact' ? 76 : 96;
  }

  setRackDensity(density: RackDensity): void {
    this.rackDensity = density;
    this.rebuildRackRows();
  }

  setCompactChrome(compact: boolean): void {
    this.compactPlannerChrome = compact;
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

  bookingBarTitle(booking: BookingPlannerBooking): string {
    return [
      booking.guestName || booking.bookingNumber,
      booking.bookingNumber,
      this.formatDateRange(booking.checkInDate, booking.checkoutDate),
      booking.roomNumber ? `Room ${booking.roomNumber}` : booking.roomTypeName,
      `${this.label(booking.bookingStatus)} | ${this.label(booking.paymentStatus)}`,
    ].filter(Boolean).join('\n');
  }

  bookingNightLabel(booking: BookingPlannerBooking): string {
    const nights = Math.max(1, this.daysBetween(booking.checkInDate, booking.checkoutDate));
    return `${nights}N`;
  }

  blockBarTitle(block: BookingPlannerBlock): string {
    return [
      this.label(block.blockType),
      this.formatDateRange(block.fromDate, block.toDate),
      block.reason || this.label(block.blockStatus),
      block.description || '',
    ].filter(Boolean).join('\n');
  }

  blockNightLabel(block: BookingPlannerBlock): string {
    const nights = Math.max(1, this.daysBetween(block.fromDate, block.toDate));
    return `${nights}N`;
  }

  roomAvailabilityClass(room: BookingPlannerRoom): string {
    const operationalStatus = this.normalizedStatusKey(room.operationalStatus);
    const occupancyStatus = this.normalizedStatusKey(room.occupancyStatus);
    const housekeepingStatus = this.normalizedStatusKey(room.housekeepingStatus);
    const maintenanceStatus = this.normalizedStatusKey(room.maintenanceStatus);

    if (!room.isAvailableForBooking || !room.canAssign || operationalStatus !== 'active') {
      return 'room-availability-blocked';
    }

    if (occupancyStatus === 'occupied') {
      return 'room-availability-occupied';
    }

    if (['dirty', 'in-cleaning'].includes(housekeepingStatus) || maintenanceStatus !== 'none') {
      return 'room-availability-attention';
    }

    return 'room-availability-ready';
  }

  roomAvailabilityLabel(room: BookingPlannerRoom): string {
    const operationalStatus = this.normalizedStatusKey(room.operationalStatus);
    const occupancyStatus = this.normalizedStatusKey(room.occupancyStatus);
    const housekeepingStatus = this.normalizedStatusKey(room.housekeepingStatus);
    const maintenanceStatus = this.normalizedStatusKey(room.maintenanceStatus);

    if (!room.isAvailableForBooking || !room.canAssign || operationalStatus !== 'active') {
      return this.t('frontOffice.bookingPlanner.roomNotAssignable', 'Not assignable');
    }

    if (occupancyStatus === 'occupied') {
      return this.t('frontOffice.bookingPlanner.roomOccupied', 'Occupied');
    }

    if (['dirty', 'in-cleaning'].includes(housekeepingStatus) || maintenanceStatus !== 'none') {
      return this.t('frontOffice.bookingPlanner.roomNeedsAttention', 'Needs attention');
    }

    return this.t('frontOffice.bookingPlanner.roomReady', 'Ready to assign');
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

  canOpenRoomBlockAction(room: BookingPlannerRoom): boolean {
    const maintenanceStatus = (room.maintenanceStatus || '').toLowerCase();
    const housekeepingStatus = (room.housekeepingStatus || '').toLowerCase();
    const operationalStatus = (room.operationalStatus || '').toLowerCase();

    return operationalStatus === 'active'
      && housekeepingStatus !== 'blocked'
      && !['undermaintenance', 'outofservice', 'outoforder', 'maintenance'].includes(maintenanceStatus)
      && !this.blocksForRoom(room.roomId).some(block => this.rangesOverlap(block.fromDate, block.toDate));
  }

  isMaintenanceBlock(block: BookingPlannerBlock): boolean {
    return this.response.maintenanceBlocks.some(item => item.id === block.id);
  }

  trackRackRow(_index: number, row: RackRow): string {
    return row.key;
  }

  toggleRackGroup(groupKey: string): void {
    if (this.collapsedRackGroups.has(groupKey)) {
      this.collapsedRackGroups.delete(groupKey);
    } else {
      this.collapsedRackGroups.add(groupKey);
    }

    this.rebuildRackRows();
  }

  expandAllRackGroups(): void {
    this.collapsedRackGroups.clear();
    this.rebuildRackRows();
  }

  collapseAllRackGroups(): void {
    for (const row of this.rackRows) {
      if (row.kind === 'group') {
        this.collapsedRackGroups.add(row.groupKey);
      }
    }

    this.rebuildRackRows();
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
      const bookingCount = rooms.reduce((total, room) => total + this.bookingsForRoom(room.roomId).length, 0);
      const blockCount = rooms.reduce((total, room) => total + this.blocksForRoom(room.roomId).length, 0);
      const metaParts = [
        `${rooms.length} ${this.t('frontOffice.common.roomsLower', 'rooms')}`,
        bookingCount ? `${bookingCount} ${this.t('frontOffice.common.bookings', 'bookings')}` : '',
        blockCount ? `${blockCount} ${this.t('frontOffice.common.blocked', 'blocked')}` : '',
      ].filter(Boolean);
      const collapsed = this.collapsedRackGroups.has(groupKey);

      rows.push({
        kind: 'group',
        key: `group:${groupKey}`,
        groupKey,
        label: `${floorName} / ${roomTypeName}`,
        meta: metaParts.join(' | '),
        collapsed,
      });

      if (collapsed) {
        continue;
      }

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

  openEmptyCell(eventOrRoom: MouseEvent | BookingPlannerRoom, roomOrDate: BookingPlannerRoom | string, date?: string): void {
    if ('preventDefault' in eventOrRoom) {
      eventOrRoom.preventDefault();
      eventOrRoom.stopPropagation();
      this.openEmptyCellContext(eventOrRoom, roomOrDate as BookingPlannerRoom, date ?? this.selectedDate);
      return;
    }

    this.openQuickActionFromCell(eventOrRoom, roomOrDate as string, 'reservation');
  }

  createReservationFromCell(room: BookingPlannerRoom, date: string, walkIn: boolean): void {
    this.openQuickActionFromCell(room, date, walkIn ? 'walk-in' : 'reservation');
  }

  openQuickActionFromCell(room: BookingPlannerRoom, date: string, type: RackQuickActionType): void {
    if (this.isCellBusy(room.roomId, date)) {
      return;
    }

    this.closeContextMenu();
    this.selectedBooking = null;
    this.selectedRoom = null;
    this.selectedDateSummary = null;

    this.quickAction = {
      type,
      room,
      checkInDate: date,
      checkoutDate: this.addDays(date, 1),
      adults: 1,
      children: 0,
      ratePlanId: this.defaultRatePlanId(),
      guestName: '',
      mobileNumber: '',
      email: '',
      notes: '',
      status: 'Idle',
      message: type === 'walk-in'
        ? 'Room and date selected for walk-in.'
        : 'Room and date selected for reservation.',
      availableRooms: 0,
      totalAmount: null,
      availabilityOptionId: null,
      selectedRoomTypeId: room.roomTypeId,
      selectedRoomTypeName: room.roomTypeName,
      selectedRatePlanName: null,
    };

    this.checkQuickActionAvailability();
  }

  openQuickActionFromDate(date: string, type: RackQuickActionType = 'reservation'): void {
    this.closeContextMenu();
    this.selectedBooking = null;
    this.selectedRoom = null;
    this.selectedDateSummary = null;

    this.quickAction = {
      type,
      room: null,
      checkInDate: date,
      checkoutDate: this.addDays(date, 1),
      adults: 1,
      children: 0,
      ratePlanId: '',
      guestName: '',
      mobileNumber: '',
      email: '',
      notes: '',
      status: 'Idle',
      message: 'Date selected. Availability will choose the room type in the booking flow.',
      availableRooms: 0,
      totalAmount: null,
      availabilityOptionId: null,
      selectedRoomTypeId: null,
      selectedRoomTypeName: null,
      selectedRatePlanName: null,
    };

    this.checkQuickActionAvailability();
  }

  contextMenuHeader(): string {
    switch (this.contextMenu?.type) {
      case 'booking':
        return 'Booking actions';
      case 'room':
        return 'Room actions';
      case 'date':
        return 'Date actions';
      default:
        return 'Empty cell';
    }
  }

  contextMenuTitle(): string {
    const menu = this.contextMenu;
    if (!menu) {
      return '';
    }

    if (menu.booking) {
      return `${menu.booking.guestName} - ${menu.booking.bookingNumber}`;
    }

    if (menu.room) {
      return `Room ${menu.room.roomNumber}`;
    }

    if (menu.date) {
      return this.formatDisplayDate(menu.date);
    }

    return '';
  }

  contextMenuSubtitle(): string {
    const menu = this.contextMenu;
    if (!menu) {
      return '';
    }

    if (menu.type === 'empty' && menu.room && menu.date) {
      return `${menu.room.roomTypeName} - ${this.formatDisplayDate(menu.date)}`;
    }

    if (menu.booking) {
      return `${menu.booking.roomNumber || 'Unassigned'} - ${this.formatDateRange(menu.booking.checkInDate, menu.booking.checkoutDate)}`;
    }

    if (menu.room) {
      return `${menu.room.roomTypeName} - ${this.label(menu.room.housekeepingStatus)}`;
    }

    return '';
  }

  openEmptyCellContext(event: MouseEvent, room: BookingPlannerRoom, date: string): void {
    event.preventDefault();
    event.stopPropagation();
    if (this.isCellBusy(room.roomId, date)) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.cellBusy', 'Selected room/date is occupied or blocked.');
      return;
    }

    this.contextMenu = { type: 'empty', ...this.contextMenuPosition(event, 260, 320), room, date };
  }

  openBookingContext(event: MouseEvent, booking: BookingPlannerBooking): void {
    event.preventDefault();
    event.stopPropagation();
    this.contextMenu = { type: 'booking', ...this.contextMenuPosition(event, 276, 360), booking };
  }

  openRoomContext(event: MouseEvent, room: BookingPlannerRoom): void {
    event.preventDefault();
    event.stopPropagation();
    this.contextMenu = { type: 'room', ...this.contextMenuPosition(event, 260, 320), room };
  }

  openDateContext(event: MouseEvent, date: string): void {
    event.preventDefault();
    event.stopPropagation();
    this.contextMenu = { type: 'date', ...this.contextMenuPosition(event, 250, 280), date };
  }

  closeContextMenu(): void {
    this.contextMenu = null;
  }

  createReservationFromContext(walkIn: boolean): void {
    const room = this.contextMenu?.room;
    const date = this.contextMenu?.date;
    this.closeContextMenu();
    if (room && date) {
      this.createReservationFromCell(room, date, walkIn);
    }
  }

  blockRoomFromContext(): void {
    const room = this.contextMenu?.room;
    const date = this.contextMenu?.date;
    this.closeContextMenu();
    if (room) {
      this.openDirectBlockRoom(room, date ?? this.selectedDate);
    }
  }

  maintenanceFromContext(): void {
    const room = this.contextMenu?.room;
    const date = this.contextMenu?.date;
    this.closeContextMenu();
    if (room) {
      this.openDirectMaintenanceRequest(room, date ?? this.selectedDate);
    }
  }

  viewRoomFromContext(): void {
    const room = this.contextMenu?.room;
    this.closeContextMenu();
    if (room) {
      this.openRoomDrawer(room);
    }
  }

  createBookingForDate(date: string): void {
    this.closeContextMenu();
    this.openQuickActionFromDate(date);
  }

  openToolbarReservation(): void {
    this.openQuickActionFromDate(this.selectedDate, 'reservation');
  }

  openToolbarWalkIn(): void {
    this.openQuickActionFromDate(this.selectedDate, 'walk-in');
  }

  toolbarRoom(): BookingPlannerRoom | null {
    if (!this.selectedRoom) {
      return null;
    }

    return this.response.rooms.find(room => room.roomId === this.selectedRoom?.roomId) ?? null;
  }

  toolbarRoomRequiredTitle(): string {
    return this.t('frontOffice.bookingPlanner.selectRoomFirst', 'Select a room first.');
  }

  toolbarBlockRoomTitle(): string {
    const room = this.toolbarRoom();
    return room
      ? this.t('frontOffice.bookingPlanner.blockSelectedRoom', `Block room ${room.roomNumber}.`)
      : this.toolbarRoomRequiredTitle();
  }

  toolbarMaintenanceTitle(): string {
    const room = this.toolbarRoom();
    return room
      ? this.t('frontOffice.bookingPlanner.maintenanceSelectedRoom', `Create maintenance request for room ${room.roomNumber}.`)
      : this.toolbarRoomRequiredTitle();
  }

  openToolbarBlockRoom(): void {
    const room = this.toolbarRoom();
    if (!room) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.selectRoomFirst', 'Select a room before using this action.');
      return;
    }

    this.openDirectBlockRoom(room, this.selectedDate);
  }

  openToolbarMaintenance(): void {
    const room = this.toolbarRoom();
    if (!room) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.selectRoomFirst', 'Select a room before using this action.');
      return;
    }

    this.openDirectMaintenanceRequest(room, this.selectedDate);
  }

  quickActionTitle(): string {
    if (!this.quickAction) {
      return '';
    }

    return this.quickAction.type === 'walk-in' ? 'Walk-in Booking' : 'New Reservation';
  }

  quickActionSubtitle(): string {
    if (!this.quickAction) {
      return '';
    }

    return `${this.quickActionRoomTitle()} - ${this.formatDisplayDate(this.quickAction.checkInDate)}`;
  }

  quickActionRoomTitle(): string {
    if (!this.quickAction) {
      return '';
    }

    if (this.quickAction.room) {
      return this.quickAction.room.roomNumber;
    }

    return this.quickAction.selectedRoomTypeName || 'Any available room';
  }

  quickActionRoomSubtitle(): string {
    if (!this.quickAction) {
      return '';
    }

    if (this.quickAction.room) {
      return this.quickAction.room.roomTypeName;
    }

    return this.quickAction.selectedRatePlanName || 'Choose room type in reservation form';
  }

  quickActionPrimaryLabel(): string {
    return this.quickAction?.type === 'walk-in' ? 'Open Walk-in Form' : 'Open Reservation Form';
  }

  quickActionNights(): number {
    if (!this.quickAction) {
      return 0;
    }

    return Math.max(0, this.daysBetween(this.quickAction.checkInDate, this.quickAction.checkoutDate));
  }

  quickActionStatusClass(): string {
    return this.quickAction ? `status-${this.quickAction.status.toLowerCase()}` : 'status-idle';
  }

  quickActionChanged(): void {
    if (!this.quickAction) {
      return;
    }

    this.quickAction.status = 'Idle';
    this.quickAction.message = 'Review details and check availability.';
    this.quickAction.availableRooms = 0;
    this.quickAction.totalAmount = null;
    this.quickAction.availabilityOptionId = null;
  }

  closeQuickAction(): void {
    this.quickAction = null;
  }

  checkQuickActionAvailability(): void {
    const action = this.quickAction;
    if (!action) {
      return;
    }

    if (!this.hotelId || !action.checkInDate || !action.checkoutDate || this.quickActionNights() <= 0) {
      action.status = 'Error';
      action.message = 'Select a valid stay date range.';
      return;
    }

    action.status = 'Checking';
    action.message = 'Checking backend availability...';
    action.totalAmount = null;
    this.workflowBusy = true;

    if (action.type === 'walk-in' && action.room) {
      const rackRoom = action.room;
      this.walkInService.checkAvailability({
        hotelId: this.hotelId,
        checkInDate: action.checkInDate,
        checkoutDate: action.checkoutDate,
        adults: Number(action.adults || 1),
        children: Number(action.children || 0),
        infants: 0,
        roomTypeId: rackRoom.roomTypeId,
        ratePlanId: action.ratePlanId || null,
      })
        .pipe(finalize(() => (this.workflowBusy = false)))
        .subscribe({
          next: response => {
            const selectedRoomAvailable = response.availableRooms.some(room => this.walkInRoomMatchesRackRoom(room, rackRoom));
            const hasAssignableRooms = response.availableRooms.length > 0;
            action.availableRooms = response.availableRooms.length;
            action.status = selectedRoomAvailable || hasAssignableRooms ? 'Available' : 'Unavailable';
            action.message = selectedRoomAvailable
              ? `Room ${rackRoom.roomNumber} is available.`
              : hasAssignableRooms
                ? `Room type is available. Continue to confirm room ${rackRoom.roomNumber}.`
                : 'Selected room is not currently assignable for this stay.';
          },
          error: error => {
            action.status = 'Error';
            action.message = this.apiMessage(error, 'Availability check failed.');
          },
        });
      return;
    }

    this.availabilitySearchService.search({
      hotelId: this.hotelId,
      checkInDate: action.checkInDate,
      checkoutDate: action.checkoutDate,
      adults: Number(action.adults || 1),
      children: Number(action.children || 0),
      rooms: 1,
      roomTypeId: action.room?.roomTypeId ?? null,
      ratePlanId: action.ratePlanId || null,
    })
      .pipe(finalize(() => (this.workflowBusy = false)))
      .subscribe({
        next: response => {
          const selected = this.preferredAvailabilityResult(response.items, action.ratePlanId);
          action.availableRooms = selected?.availableRooms ?? 0;
          action.totalAmount = selected?.totalAmount ?? null;
          action.availabilityOptionId = selected?.optionId ?? null;
          action.selectedRoomTypeId = selected?.roomTypeId ?? action.room?.roomTypeId ?? null;
          action.selectedRoomTypeName = selected?.roomTypeName ?? action.room?.roomTypeName ?? null;
          action.selectedRatePlanName = selected?.ratePlanName ?? null;
          if (selected && !action.ratePlanId) {
            action.ratePlanId = selected.ratePlanId;
          }
          action.status = selected ? 'Available' : 'Unavailable';
          action.message = selected
            ? action.room
              ? action.type === 'walk-in'
                ? 'Room type is available for this walk-in.'
                : 'Room type is available for this reservation.'
              : `${selected.roomTypeName} is available for this date.`
            : 'No availability found for the selected stay.';
        },
        error: error => {
          action.status = 'Error';
          action.message = this.apiMessage(error, 'Availability check failed.');
        },
      });
  }

  openFullQuickActionForm(): void {
    if (!this.quickAction) {
      return;
    }

    const action = this.quickAction;
    const queryParams = {
      hotelId: this.hotelId || null,
      roomId: action.room?.roomId ?? null,
      roomTypeId: action.room?.roomTypeId ?? action.selectedRoomTypeId ?? null,
      ratePlanId: action.ratePlanId || null,
      checkInDate: action.checkInDate,
      checkoutDate: action.checkoutDate,
      preferredRoom: action.room?.roomNumber ?? null,
      adults: action.adults,
      children: action.children,
      guestName: action.guestName || null,
      mobileNumber: action.mobileNumber || null,
      email: action.email || null,
      notes: action.notes || null,
      availabilityOptionId: action.availabilityOptionId || null,
    };
    const route = action.type === 'walk-in'
      ? '/admin/front-office/walk-in'
      : '/admin/front-office/bookings/new';

    this.closeQuickAction();
    void this.router.navigate([route], { queryParams });
  }

  openDirectBlockRoom(room: BookingPlannerRoom, date = this.selectedDate): void {
    this.openDirectAction(room, date, 'block-room');
  }

  openDirectMaintenanceRequest(room: BookingPlannerRoom, date = this.selectedDate): void {
    this.openDirectAction(room, date, 'maintenance-request');
  }

  openDirectRoomStatus(room: BookingPlannerRoom, housekeepingStatus = room.housekeepingStatus): void {
    const action = this.buildDirectAction(room, this.selectedDate, 'room-status');
    action.housekeepingStatus = housekeepingStatus || room.housekeepingStatus || 'Clean';
    action.statusReason = housekeepingStatus
      ? `Marked room ${this.label(housekeepingStatus).toLowerCase()} from planner`
      : '';
    this.setDirectAction(action);
  }

  directActionTitle(): string {
    switch (this.directAction?.type) {
      case 'block-room':
        return this.t('frontOffice.common.blockRoom', 'Block Room');
      case 'maintenance-request':
        return this.t('frontOffice.common.maintenanceRequest', 'Maintenance Request');
      case 'room-status':
        return this.t('frontOffice.common.changeRoomStatus', 'Change Room Status');
      default:
        return '';
    }
  }

  directActionApplyLabel(): string {
    switch (this.directAction?.type) {
      case 'block-room':
        return this.t('frontOffice.bookingPlanner.saveRoomBlock', 'Save Room Block');
      case 'maintenance-request':
        return this.t('frontOffice.bookingPlanner.saveMaintenanceRequest', 'Save Request');
      case 'room-status':
        return this.t('frontOffice.bookingPlanner.updateRoomStatus', 'Update Status');
      default:
        return this.t('common.save', 'Save');
    }
  }

  canApplyDirectAction(): boolean {
    const action = this.directAction;
    if (!action || !this.hotelId) {
      return false;
    }

    if (action.type === 'block-room') {
      return !!action.blockType && !!action.blockReason.trim() && !!action.blockFromDate && action.blockToDate > action.blockFromDate;
    }

    if (action.type === 'maintenance-request') {
      const hasCoreFields = !!action.issueType.trim() && !!action.maintenanceDescription.trim() && !!action.priority;
      const hasValidBlock = !action.createRoomBlock || (!!action.maintenanceBlockType && !!action.maintenanceFromDate && action.maintenanceToDate > action.maintenanceFromDate);
      return hasCoreFields && hasValidBlock;
    }

    return !!action.statusReason.trim()
      && !!action.housekeepingStatus
      && !!action.maintenanceStatus
      && !!action.operationalStatus
      && !!action.isAvailableForBooking;
  }

  closeDirectAction(): void {
    this.directAction = null;
  }

  applyDirectAction(): void {
    const action = this.directAction;
    if (!action || !this.canApplyDirectAction()) {
      return;
    }

    this.workflowBusy = true;
    this.errorMessage = '';

    if (action.type === 'block-room') {
      this.housekeepingService.createRoomBlock(action.room.roomId, {
        hotelId: this.hotelId,
        blockType: action.blockType,
        reason: action.blockReason,
        fromDate: action.blockFromDate,
        toDate: action.blockToDate,
        description: action.blockDescription || null,
      })
        .pipe(finalize(() => (this.workflowBusy = false)))
        .subscribe({
          next: () => this.finishDirectActionSuccess(),
          error: error => this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.roomBlockSaveFailed', 'Unable to block room from planner.')),
        });
      return;
    }

    if (action.type === 'maintenance-request') {
      this.housekeepingService.createMaintenanceRequest({
        hotelId: this.hotelId,
        roomId: action.room.roomId,
        issueType: action.issueType,
        priority: action.priority,
        description: action.maintenanceDescription,
        createRoomBlock: action.createRoomBlock,
        blockType: action.createRoomBlock ? action.maintenanceBlockType : null,
        fromDate: action.createRoomBlock ? action.maintenanceFromDate : null,
        toDate: action.createRoomBlock ? action.maintenanceToDate : null,
        remarks: action.maintenanceRemarks || null,
      })
        .pipe(finalize(() => (this.workflowBusy = false)))
        .subscribe({
          next: () => this.finishDirectActionSuccess(),
          error: error => this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.maintenanceSaveFailed', 'Unable to create maintenance request from planner.')),
        });
      return;
    }

    this.roomApiService.updateRoomStatuses(this.hotelId, {
      hotelId: this.hotelId,
      roomIds: [action.room.roomId],
      housekeepingStatus: action.housekeepingStatus,
      maintenanceStatus: action.maintenanceStatus,
      operationalStatus: action.operationalStatus,
      isAvailableForBooking: action.isAvailableForBooking === 'true',
      reason: action.statusReason,
      overrideAllowed: action.overrideAllowed,
    })
      .pipe(finalize(() => (this.workflowBusy = false)))
      .subscribe({
        next: result => {
          if (result.skippedCount > 0 && result.updatedCount === 0) {
            this.errorMessage = result.skippedRooms.map(item => item.reason).filter(Boolean).join(' ') || this.t('frontOffice.bookingPlanner.roomStatusSkipped', 'Room status was not updated.');
            return;
          }

          this.finishDirectActionSuccess();
        },
        error: error => this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.roomStatusSaveFailed', 'Unable to update room status from planner.')),
      });
  }

  private openDirectAction(room: BookingPlannerRoom, date: string, type: RackDirectActionType): void {
    this.setDirectAction(this.buildDirectAction(room, date, type));
  }

  private setDirectAction(action: RackDirectActionDrawer): void {
    this.closeContextMenu();
    this.closeQuickAction();
    this.selectedBooking = null;
    this.selectedRoom = null;
    this.selectedDateSummary = null;
    this.directAction = action;
  }

  private buildDirectAction(room: BookingPlannerRoom, date: string, type: RackDirectActionType): RackDirectActionDrawer {
    const startDate = date || this.selectedDate;
    const endDate = this.addDays(startDate, 1);

    return {
      type,
      room,
      date: startDate,
      blockType: 'OutOfService',
      blockReason: '',
      blockFromDate: startDate,
      blockToDate: endDate,
      blockDescription: '',
      issueType: 'Maintenance',
      priority: 'Normal',
      maintenanceDescription: '',
      createRoomBlock: true,
      maintenanceBlockType: 'OutOfService',
      maintenanceFromDate: startDate,
      maintenanceToDate: endDate,
      maintenanceRemarks: '',
      housekeepingStatus: room.housekeepingStatus || 'Clean',
      maintenanceStatus: room.maintenanceStatus || 'None',
      operationalStatus: room.operationalStatus || 'Active',
      isAvailableForBooking: room.isAvailableForBooking ? 'true' : 'false',
      statusReason: '',
      overrideAllowed: false,
    };
  }

  private finishDirectActionSuccess(): void {
    this.directAction = null;
    this.load();
  }

  private preferredAvailabilityResult(items: AvailabilitySearchResult[], ratePlanId: string | null | undefined): AvailabilitySearchResult | null {
    const availableItems = items.filter(item => item.availableRooms > 0);
    if (!availableItems.length) {
      return null;
    }

    return ratePlanId
      ? availableItems.find(item => item.ratePlanId === ratePlanId) || availableItems[0]
      : availableItems[0];
  }

  private walkInRoomMatchesRackRoom(availableRoom: WalkInAssignableRoom, rackRoom: BookingPlannerRoom): boolean {
    const runtimeRoom = availableRoom as WalkInAssignableRoom & {
      id?: string | null;
      Id?: string | null;
      RoomId?: string | null;
      RoomNumber?: string | null;
      RoomDisplayName?: string | null;
    };
    const availableIds = [
      runtimeRoom.roomId,
      runtimeRoom.id,
      runtimeRoom.RoomId,
      runtimeRoom.Id,
    ].map(value => this.normalizeMatchValue(value));
    const rackId = this.normalizeMatchValue(rackRoom.roomId);

    if (rackId && availableIds.some(value => value === rackId)) {
      return true;
    }

    const rackNumber = this.normalizeMatchValue(rackRoom.roomNumber);
    const availableNumbers = [
      runtimeRoom.roomNumber,
      runtimeRoom.RoomNumber,
      runtimeRoom.roomDisplayName,
      runtimeRoom.RoomDisplayName,
    ].map(value => this.normalizeMatchValue(value));

    return !!rackNumber && availableNumbers.some(value => value === rackNumber);
  }

  private normalizeMatchValue(value: string | null | undefined): string {
    return (value || '').trim().toLowerCase();
  }

  startBookingDrag(event: DragEvent, booking: BookingPlannerBooking): void {
    if (this.resizeState || this.isResizeHandleEvent(event) || !this.canDragBooking(booking) || !booking.roomId) {
      event.preventDefault();
      return;
    }

    this.closeContextMenu();
    this.draggingBooking = {
      booking,
      originalRoomId: booking.roomId,
      originalCheckInDate: booking.checkInDate,
      originalCheckoutDate: booking.checkoutDate,
    };
    event.dataTransfer?.setData('text/plain', booking.bookingId);
    if (event.dataTransfer) {
      event.dataTransfer.effectAllowed = 'move';
    }
  }

  endBookingDrag(): void {
    this.draggingBooking = null;
  }

  canDropBookingOnCell(room: BookingPlannerRoom, date: string): boolean {
    const state = this.draggingBooking;
    if (!state || !this.canDragBooking(state.booking)) {
      return false;
    }

    const booking = state.booking;
    const newCheckoutDate = this.addDays(date, Math.max(1, this.daysBetween(booking.checkInDate, booking.checkoutDate)));
    if (this.isCheckedInStatus(booking.bookingStatus) && (date !== booking.checkInDate || room.roomId === booking.roomId)) {
      return false;
    }

    return this.roomCanAcceptPlannerMove(room)
      && !this.hasCellConflict(room.roomId, date, newCheckoutDate, booking.bookingId);
  }

  allowBookingDrop(event: DragEvent, room: BookingPlannerRoom, date: string): void {
    if (this.canDropBookingOnCell(room, date)) {
      event.preventDefault();
      if (event.dataTransfer) {
        event.dataTransfer.dropEffect = 'move';
      }
    }
  }

  dropBookingOnCell(event: DragEvent, room: BookingPlannerRoom, date: string): void {
    event.preventDefault();
    event.stopPropagation();
    const state = this.draggingBooking;
    const canDrop = this.canDropBookingOnCell(room, date);
    this.draggingBooking = null;
    if (!state || !canDrop) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.moveNotAllowed', 'Booking cannot be moved to the selected room/date.');
      return;
    }

    this.previewMoveWorkflow(state.booking, room, date);
  }

  startBookingResize(event: PointerEvent, booking: BookingPlannerBooking, edge: 'left' | 'right'): void {
    event.preventDefault();
    event.stopPropagation();
    if (!this.canResizeBooking(booking)) {
      return;
    }

    const target = event.currentTarget as HTMLElement | null;
    target?.setPointerCapture?.(event.pointerId);

    this.resizeState = {
      booking,
      edge,
      startClientX: event.clientX,
      draftCheckInDate: booking.checkInDate,
      draftCheckoutDate: booking.checkoutDate,
    };
  }

  @HostListener('document:pointermove', ['$event'])
  updateBookingResize(event: PointerEvent): void {
    if (!this.resizeState) {
      return;
    }

    const dayDelta = Math.round((event.clientX - this.resizeState.startClientX) / this.rackDateColumnWidth());
    const booking = this.resizeState.booking;
    const draftCheckInDate = this.resizeState.edge === 'left' ? this.addDays(booking.checkInDate, dayDelta) : booking.checkInDate;
    const draftCheckoutDate = this.resizeState.edge === 'right' ? this.addDays(booking.checkoutDate, dayDelta) : booking.checkoutDate;
    if (draftCheckoutDate <= draftCheckInDate) {
      return;
    }

    this.resizeState = { ...this.resizeState, draftCheckInDate, draftCheckoutDate };
  }

  @HostListener('document:pointerup')
  finishBookingResize(): void {
    const state = this.resizeState;
    if (!state) {
      return;
    }

    this.resizeState = null;
    if (state.draftCheckInDate === state.booking.checkInDate && state.draftCheckoutDate === state.booking.checkoutDate) {
      return;
    }

    this.previewResizeWorkflow(state.booking, state.draftCheckInDate, state.draftCheckoutDate);
  }

  private previewMoveWorkflow(booking: BookingPlannerBooking, targetRoom: BookingPlannerRoom, newCheckInDate: string): void {
    if (!booking.roomId || !booking.roomAssignmentId || !booking.bookingRowVersion) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.moveMetadataMissing', 'Booking is missing assignment metadata. Refresh the room rack and try again.');
      return;
    }

    const nights = Math.max(1, this.daysBetween(booking.checkInDate, booking.checkoutDate));
    const newCheckoutDate = this.addDays(newCheckInDate, nights);
    this.workflowBusy = true;
    this.errorMessage = '';
    this.plannerService.movePreview({
      hotelId: this.hotelId || null,
      bookingId: booking.bookingId,
      roomAssignmentId: booking.roomAssignmentId,
      fromRoomId: booking.roomId,
      toRoomId: targetRoom.roomId,
      oldCheckInDate: booking.checkInDate,
      oldCheckoutDate: booking.checkoutDate,
      newCheckInDate,
      newCheckoutDate,
      bookingRowVersion: booking.bookingRowVersion,
    })
      .pipe(finalize(() => (this.workflowBusy = false)))
      .subscribe({
        next: preview => {
          this.workflowDialog = this.moveDialogFromPreview(booking, targetRoom, newCheckInDate, newCheckoutDate, preview);
        },
        error: error => {
          this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.movePreviewFailed', 'Unable to preview booking move.'));
        },
      });
  }

  private previewResizeWorkflow(booking: BookingPlannerBooking, newCheckInDate: string, newCheckoutDate: string): void {
    if (!booking.roomAssignmentId || !booking.bookingRowVersion) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.resizeMetadataMissing', 'Booking is missing assignment metadata. Refresh the room rack and try again.');
      return;
    }

    this.workflowBusy = true;
    this.errorMessage = '';
    this.plannerService.resizePreview({
      hotelId: this.hotelId || null,
      bookingId: booking.bookingId,
      roomAssignmentId: booking.roomAssignmentId,
      oldCheckInDate: booking.checkInDate,
      oldCheckoutDate: booking.checkoutDate,
      newCheckInDate,
      newCheckoutDate,
      bookingRowVersion: booking.bookingRowVersion,
    })
      .pipe(finalize(() => (this.workflowBusy = false)))
      .subscribe({
        next: preview => {
          this.workflowDialog = this.resizeDialogFromPreview(booking, newCheckInDate, newCheckoutDate, preview);
        },
        error: error => {
          this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.resizePreviewFailed', 'Unable to preview booking resize.'));
        },
      });
  }

  applyWorkflowDialog(): void {
    const dialog = this.workflowDialog;
    if (!dialog || !dialog.reason.trim()) {
      return;
    }

    this.workflowBusy = true;
    this.errorMessage = '';

    if (dialog.type === 'move') {
      const payload = dialog.payload as {
        hotelId?: string | null;
        bookingId: string;
        roomAssignmentId: string;
        toRoomId: string;
        newCheckInDate: string;
        newCheckoutDate: string;
        bookingRowVersion: string;
      };
      this.plannerService.move({ ...payload, reason: dialog.reason.trim(), previewToken: dialog.previewToken })
        .pipe(finalize(() => (this.workflowBusy = false)))
        .subscribe({
          next: () => this.finishWorkflowSuccess(),
          error: error => this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.moveApplyFailed', 'Unable to move booking.')),
        });
      return;
    }

    if (dialog.type === 'resize') {
      const payload = dialog.payload as {
        hotelId?: string | null;
        bookingId: string;
        roomAssignmentId: string;
        newCheckInDate: string;
        newCheckoutDate: string;
        bookingRowVersion: string;
      };
      this.plannerService.resize({ ...payload, reason: dialog.reason.trim(), previewToken: dialog.previewToken })
        .pipe(finalize(() => (this.workflowBusy = false)))
        .subscribe({
          next: () => this.finishWorkflowSuccess(),
          error: error => this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.resizeApplyFailed', 'Unable to resize booking.')),
        });
      return;
    }

    if (dialog.type === 'split') {
      const payload = dialog.payload as {
        hotelId?: string | null;
        bookingId: string;
        currentRoomAssignmentId: string;
        splitDate: string;
        newRoomId: string;
        bookingRowVersion: string;
      };
      this.plannerService.split(payload.bookingId, {
        hotelId: payload.hotelId,
        currentRoomAssignmentId: payload.currentRoomAssignmentId,
        splitDate: payload.splitDate,
        newRoomId: payload.newRoomId,
        reason: dialog.reason.trim(),
        bookingRowVersion: payload.bookingRowVersion,
        previewToken: dialog.previewToken,
      })
        .pipe(finalize(() => (this.workflowBusy = false)))
        .subscribe({
          next: () => this.finishWorkflowSuccess(),
          error: error => this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.splitApplyFailed', 'Unable to split room stay.')),
        });
      return;
    }

    const payload = dialog.payload as {
      hotelId?: string | null;
      bookingId: string;
      assignmentIds: string[];
      targetRoomId: string;
      bookingRowVersion: string;
    };
    this.plannerService.merge(payload.bookingId, {
      hotelId: payload.hotelId,
      assignmentIds: payload.assignmentIds,
      targetRoomId: payload.targetRoomId,
      reason: dialog.reason.trim(),
      bookingRowVersion: payload.bookingRowVersion,
      previewToken: dialog.previewToken,
    })
      .pipe(finalize(() => (this.workflowBusy = false)))
      .subscribe({
        next: () => this.finishWorkflowSuccess(),
        error: error => this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.mergeApplyFailed', 'Unable to merge room segments.')),
      });
  }

  closeWorkflowDialog(): void {
    if (this.workflowBusy) {
      return;
    }

    this.workflowDialog = null;
  }

  openSplitWorkflow(booking: BookingPlannerBooking): void {
    this.closeContextMenu();
    if (!this.canSplitBooking(booking) || !booking.roomAssignmentId || !booking.bookingRowVersion) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.splitNotAllowed', 'This booking cannot be split from the room rack.');
      return;
    }

    const candidates = this.splitCandidateRooms(booking);
    if (!candidates.length) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.noSplitRooms', 'No same-room-type target room is available in the current rack.');
      return;
    }

    this.splitDialog = {
      booking,
      splitDate: this.addDays(booking.checkInDate, 1),
      newRoomId: candidates[0].roomId,
      reason: '',
    };
    this.selectedBooking = null;
  }

  previewSplitWorkflow(): void {
    const dialog = this.splitDialog;
    if (!dialog || !dialog.booking.roomAssignmentId || !dialog.booking.bookingRowVersion) {
      return;
    }

    this.workflowBusy = true;
    this.plannerService.splitPreview(dialog.booking.bookingId, {
      hotelId: this.hotelId || null,
      currentRoomAssignmentId: dialog.booking.roomAssignmentId,
      splitDate: dialog.splitDate,
      newRoomId: dialog.newRoomId,
      reason: dialog.reason,
      bookingRowVersion: dialog.booking.bookingRowVersion,
    })
      .pipe(finalize(() => (this.workflowBusy = false)))
      .subscribe({
        next: preview => {
          this.splitDialog = null;
          this.workflowDialog = this.splitDialogFromPreview(dialog, preview);
        },
        error: error => {
          this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.splitPreviewFailed', 'Unable to preview room split.'));
        },
      });
  }

  openMergeWorkflow(booking: BookingPlannerBooking): void {
    this.closeContextMenu();
    const segments = this.segmentsForBooking(booking.bookingId);
    const assignmentIds = segments.map(segment => segment.roomAssignmentId).filter((id): id is string => !!id);
    if (!this.canMergeBooking(booking) || assignmentIds.length < 2 || !booking.bookingRowVersion) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.mergeNotAllowed', 'This booking does not have adjacent room segments to merge.');
      return;
    }

    this.mergeDialog = {
      booking,
      assignmentIds,
      targetRoomId: this.response.rooms.find(room => room.roomNumber === segments[0].roomNumber)?.roomId ?? booking.roomId ?? '',
      reason: '',
    };
    this.selectedBooking = null;
  }

  previewMergeWorkflow(): void {
    const dialog = this.mergeDialog;
    if (!dialog || !dialog.booking.bookingRowVersion) {
      return;
    }

    this.workflowBusy = true;
    this.plannerService.mergePreview(dialog.booking.bookingId, {
      hotelId: this.hotelId || null,
      assignmentIds: dialog.assignmentIds,
      targetRoomId: dialog.targetRoomId,
      reason: dialog.reason,
      bookingRowVersion: dialog.booking.bookingRowVersion,
    })
      .pipe(finalize(() => (this.workflowBusy = false)))
      .subscribe({
        next: preview => {
          this.mergeDialog = null;
          this.workflowDialog = this.mergeDialogFromPreview(dialog, preview);
        },
        error: error => {
          this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.mergePreviewFailed', 'Unable to preview room merge.'));
        },
      });
  }

  closeSplitMergeDialogs(): void {
    if (this.workflowBusy) {
      return;
    }

    this.splitDialog = null;
    this.mergeDialog = null;
  }

  splitCandidateRooms(booking: BookingPlannerBooking): BookingPlannerRoom[] {
    return this.response.rooms.filter(room =>
      room.roomId !== booking.roomId &&
      room.roomTypeId === booking.roomTypeId &&
      this.roomCanAcceptPlannerMove(room)
    );
  }

  splitCurrentRoomLabel(booking: BookingPlannerBooking): string {
    return booking.roomNumber
      ? `${booking.roomNumber} - ${booking.roomTypeName}`
      : booking.roomTypeName;
  }

  splitSelectedRoomLabel(dialog: RackSplitDialog): string {
    const room = this.response.rooms.find(item => item.roomId === dialog.newRoomId);
    if (!room) {
      return this.t('frontOffice.bookingPlanner.selectRoom', 'Select room');
    }

    return `${room.roomNumber} - ${room.roomTypeName}`;
  }

  mergeCandidateRooms(booking: BookingPlannerBooking): BookingPlannerRoom[] {
    const segmentRoomNumbers = new Set(this.segmentsForBooking(booking.bookingId).map(segment => segment.roomNumber));
    return this.response.rooms.filter(room => segmentRoomNumbers.has(room.roomNumber) || room.roomId === booking.roomId);
  }

  segmentsForBooking(bookingId: string): BookingPlannerRoomSegment[] {
    return this.response.bookings
      .filter(booking => booking.bookingId === bookingId && booking.roomAssignmentId)
      .sort((left, right) => left.checkInDate.localeCompare(right.checkInDate))
      .map(booking => ({
        roomAssignmentId: booking.roomAssignmentId,
        roomNumber: booking.roomNumber || booking.roomTypeName,
        fromDate: booking.checkInDate,
        toDate: booking.checkoutDate,
      }));
  }

  private moveDialogFromPreview(
    booking: BookingPlannerBooking,
    targetRoom: BookingPlannerRoom,
    newCheckInDate: string,
    newCheckoutDate: string,
    preview: BookingPlannerMovePreviewResponse
  ): RackWorkflowDialog {
    const amountDelta = preview.differenceAmount ?? 0;
    const amountTone: RackWorkflowTone = amountDelta > 0 ? 'warning' : amountDelta < 0 ? 'positive' : 'neutral';
    const dateChanged = booking.checkInDate !== newCheckInDate || booking.checkoutDate !== newCheckoutDate;
    const roomChanged = booking.roomId !== targetRoom.roomId;
    const inventoryImpactLabel = this.label(preview.inventoryImpact);
    const normalizedInventoryImpact = inventoryImpactLabel.toLowerCase();
    const inventoryAvailable = normalizedInventoryImpact.includes('available') && !normalizedInventoryImpact.includes('unavailable');
    const currentRoom = booking.roomNumber
      ? `${booking.roomNumber} - ${booking.roomTypeName}`
      : booking.roomTypeName;
    const newRoom = `${targetRoom.roomNumber} - ${targetRoom.roomTypeName}`;

    return {
      type: 'move',
      title: this.t('frontOffice.bookingPlanner.movePreview', 'Move Booking Preview'),
      booking,
      changes: [
        {
          label: this.t('frontOffice.common.room', 'Room'),
          before: currentRoom,
          after: newRoom,
          badge: roomChanged
            ? this.t('frontOffice.bookingPlanner.roomChange', 'Room Change')
            : this.t('frontOffice.bookingPlanner.sameRoom', 'Same Room'),
          tone: roomChanged ? 'info' : 'neutral',
        },
        {
          label: this.t('frontOffice.bookingPlanner.stayDates', 'Stay Dates'),
          before: this.formatDateRange(booking.checkInDate, booking.checkoutDate),
          after: this.formatDateRange(newCheckInDate, newCheckoutDate),
          badge: dateChanged
            ? this.t('frontOffice.bookingPlanner.dateChange', 'Date Change')
            : this.t('frontOffice.bookingPlanner.sameDates', 'Same Dates'),
          tone: dateChanged ? 'warning' : 'neutral',
        },
      ],
      impactItems: [
        {
          label: this.t('frontOffice.bookingPlanner.amountChange', 'Amount Change'),
          value: this.signedMoney(amountDelta),
          hint: `${this.money(preview.oldTotalAmount)} -> ${this.money(preview.newTotalAmount)}`,
          tone: amountTone,
        },
        {
          label: this.t('frontOffice.bookingPlanner.inventory', 'Inventory'),
          value: inventoryImpactLabel,
          hint: inventoryAvailable
            ? this.t('frontOffice.bookingPlanner.inventoryAvailableHint', 'Room inventory can cover the changed stay.')
            : this.t('frontOffice.bookingPlanner.inventoryUnavailableHint', 'Inventory conflict must be resolved before applying.'),
          tone: inventoryAvailable ? 'positive' : 'danger',
        },
        {
          label: this.t('frontOffice.bookingPlanner.paymentImpact', 'Payment Impact'),
          value: this.label(preview.paymentImpact),
          hint: amountDelta === 0
            ? this.t('frontOffice.bookingPlanner.noPaymentChange', 'No balance or refund change.')
            : amountDelta > 0
              ? this.t('frontOffice.bookingPlanner.balanceWillIncrease', 'Guest balance will increase.')
              : this.t('frontOffice.bookingPlanner.refundMayBeDue', 'Refund or balance adjustment may be due.'),
          tone: amountTone,
        },
      ],
      currentLines: [
        `Room: ${currentRoom}`,
        `Dates: ${booking.checkInDate} to ${booking.checkoutDate}`,
      ],
      newLines: [
        `Room: ${newRoom}`,
        `Dates: ${newCheckInDate} to ${newCheckoutDate}`,
      ],
      impactLines: [
        `Movement: ${this.label(preview.movementType)}`,
        `Old Total: ${this.money(preview.oldTotalAmount)}`,
        `New Total: ${this.money(preview.newTotalAmount)}`,
        `Difference: ${this.money(preview.differenceAmount)}`,
        `Inventory: ${this.label(preview.inventoryImpact)}`,
        `Payment: ${this.label(preview.paymentImpact)}`,
      ],
      warnings: preview.warnings ?? [],
      errors: preview.errors ?? [],
      canApply: preview.canMove && !(preview.errors?.length),
      reason: '',
      reasonPlaceholder: this.t('frontOffice.bookingPlanner.moveReasonPlaceholder', 'Example: Guest requested room change'),
      applyLabel: this.t('frontOffice.bookingPlanner.confirmMove', 'Confirm Move'),
      previewToken: preview.previewToken,
      payload: {
        hotelId: this.hotelId || null,
        bookingId: booking.bookingId,
        roomAssignmentId: booking.roomAssignmentId || '',
        toRoomId: targetRoom.roomId,
        newCheckInDate,
        newCheckoutDate,
        bookingRowVersion: booking.bookingRowVersion || '',
      },
    };
  }

  private resizeDialogFromPreview(
    booking: BookingPlannerBooking,
    newCheckInDate: string,
    newCheckoutDate: string,
    preview: BookingPlannerResizePreviewResponse
  ): RackWorkflowDialog {
    const nightDelta = preview.newNights - preview.oldNights;
    const amountDelta = preview.differenceAmount ?? 0;
    const resizeTone: RackWorkflowTone = amountDelta > 0 ? 'warning' : amountDelta < 0 ? 'positive' : 'neutral';

    return {
      type: 'resize',
      title: this.t('frontOffice.bookingPlanner.resizePreview', 'Resize Booking Preview'),
      booking,
      changes: [
        {
          label: this.t('frontOffice.bookingPlanner.stayDates', 'Stay Dates'),
          before: this.formatDateRange(booking.checkInDate, booking.checkoutDate),
          after: this.formatDateRange(newCheckInDate, newCheckoutDate),
          badge: this.label(preview.resizeType),
          tone: 'info',
        },
        {
          label: this.t('frontOffice.bookingPlanner.nights', 'Nights'),
          before: this.nightLabel(preview.oldNights),
          after: this.nightLabel(preview.newNights),
          badge: this.deltaNightLabel(nightDelta),
          tone: nightDelta > 0 ? 'warning' : nightDelta < 0 ? 'positive' : 'neutral',
        },
      ],
      impactItems: [
        {
          label: this.t('frontOffice.bookingPlanner.amountChange', 'Amount Change'),
          value: this.signedMoney(amountDelta),
          hint: `${this.money(preview.oldTotalAmount)} → ${this.money(preview.newTotalAmount)}`,
          tone: resizeTone,
        },
        {
          label: this.t('frontOffice.bookingPlanner.inventory', 'Inventory'),
          value: preview.inventoryAvailable ? this.t('common.available', 'Available') : this.t('common.unavailable', 'Unavailable'),
          hint: preview.inventoryAvailable
            ? this.t('frontOffice.bookingPlanner.inventoryAvailableHint', 'Room inventory can cover the changed stay.')
            : this.t('frontOffice.bookingPlanner.inventoryUnavailableHint', 'Inventory conflict must be resolved before applying.'),
          tone: preview.inventoryAvailable ? 'positive' : 'danger',
        },
        {
          label: this.t('frontOffice.bookingPlanner.paymentImpact', 'Payment Impact'),
          value: this.label(preview.paymentImpact),
          hint: amountDelta === 0
            ? this.t('frontOffice.bookingPlanner.noPaymentChange', 'No balance or refund change.')
            : amountDelta > 0
              ? this.t('frontOffice.bookingPlanner.balanceWillIncrease', 'Guest balance will increase.')
              : this.t('frontOffice.bookingPlanner.refundMayBeDue', 'Refund or balance adjustment may be due.'),
          tone: resizeTone,
        },
      ],
      currentLines: [
        `Dates: ${booking.checkInDate} to ${booking.checkoutDate}`,
        `Nights: ${booking.nights}`,
      ],
      newLines: [
        `Dates: ${newCheckInDate} to ${newCheckoutDate}`,
        `Nights: ${preview.newNights}`,
      ],
      impactLines: [
        `Type: ${this.label(preview.resizeType)}`,
        `Old Total: ${this.money(preview.oldTotalAmount)}`,
        `New Total: ${this.money(preview.newTotalAmount)}`,
        `Difference: ${this.money(preview.differenceAmount)}`,
        `Inventory: ${preview.inventoryAvailable ? 'Available' : 'Unavailable'}`,
        `Payment: ${this.label(preview.paymentImpact)}`,
      ],
      warnings: preview.warnings ?? [],
      errors: preview.errors ?? [],
      canApply: preview.canResize && !(preview.errors?.length),
      reason: '',
      reasonPlaceholder: this.resizeReasonPlaceholder(preview.resizeType),
      applyLabel: this.t('frontOffice.bookingPlanner.applyChange', 'Apply Change'),
      previewToken: preview.previewToken,
      payload: {
        hotelId: this.hotelId || null,
        bookingId: booking.bookingId,
        roomAssignmentId: booking.roomAssignmentId || '',
        newCheckInDate,
        newCheckoutDate,
        bookingRowVersion: booking.bookingRowVersion || '',
      },
    };
  }

  private splitDialogFromPreview(dialog: RackSplitDialog, preview: BookingPlannerRoomSplitPreviewResponse): RackWorkflowDialog {
    const currentRoom = this.splitCurrentRoomLabel(dialog.booking);
    const targetRoom = this.response.rooms.find(room => room.roomId === dialog.newRoomId);
    const targetRoomLabel = targetRoom ? `${targetRoom.roomNumber} - ${targetRoom.roomTypeName}` : this.splitSelectedRoomLabel(dialog);
    const segmentCount = preview.segments.length || 2;
    const segmentSummary = preview.segments.length
      ? preview.segments.map(segment => `${segment.roomNumber}: ${this.formatDateRange(segment.fromDate, segment.toDate)}`).join(' | ')
      : `${currentRoom}: ${this.formatDateRange(dialog.booking.checkInDate, preview.splitDate)} | ${targetRoomLabel}: ${this.formatDateRange(preview.splitDate, dialog.booking.checkoutDate)}`;
    const priceImpact = this.label(preview.priceImpact);
    const priceNoChange = priceImpact.toLowerCase() === 'no change';
    const sameRoomType = !targetRoom || targetRoom.roomTypeId === dialog.booking.roomTypeId;

    return {
      type: 'split',
      title: this.t('frontOffice.bookingPlanner.splitPreview', 'Split Room Stay Preview'),
      booking: dialog.booking,
      changes: [
        {
          label: this.t('frontOffice.bookingPlanner.roomPath', 'Room Path'),
          before: `${currentRoom}: ${this.formatDateRange(dialog.booking.checkInDate, dialog.booking.checkoutDate)}`,
          after: segmentSummary,
          badge: this.t('frontOffice.bookingPlanner.splitStay', 'Split Stay'),
          tone: 'info',
        },
        {
          label: this.t('frontOffice.bookingPlanner.moveDate', 'Move Date'),
          before: this.t('frontOffice.bookingPlanner.singleAssignment', 'Single assignment'),
          after: this.formatDisplayDate(preview.splitDate),
          badge: this.t('frontOffice.bookingPlanner.midStayRoomMove', 'Mid-stay room move'),
          tone: 'warning',
        },
      ],
      impactItems: [
        {
          label: this.t('frontOffice.bookingPlanner.segments', 'Segments'),
          value: `${segmentCount} ${segmentCount === 1 ? 'segment' : 'segments'}`,
          hint: segmentSummary,
          tone: 'info',
        },
        {
          label: this.t('frontOffice.bookingPlanner.priceImpact', 'Price Impact'),
          value: priceImpact,
          hint: priceNoChange
            ? this.t('frontOffice.bookingPlanner.sameRoomTypePriceHint', 'Same room type split keeps pricing unchanged.')
            : this.t('frontOffice.bookingPlanner.reviewPriceImpactHint', 'Review rate and approval impact before applying.'),
          tone: priceNoChange ? 'positive' : 'warning',
        },
        {
          label: this.t('frontOffice.bookingPlanner.targetRoom', 'Target Room'),
          value: targetRoomLabel,
          hint: sameRoomType
            ? this.t('frontOffice.bookingPlanner.sameRoomTypeSplitHint', 'Second segment stays in the same room type.')
            : this.t('frontOffice.bookingPlanner.roomTypeChangeApprovalHint', 'Room type changes may require approval.'),
          tone: sameRoomType ? 'neutral' : 'warning',
        },
      ],
      currentLines: [
        `Room: ${currentRoom}`,
        `Stay: ${dialog.booking.checkInDate} to ${dialog.booking.checkoutDate}`,
      ],
      newLines: preview.segments.length
        ? preview.segments.map(segment => `${segment.roomNumber}: ${segment.fromDate} to ${segment.toDate}`)
        : [
            `${currentRoom}: ${dialog.booking.checkInDate} to ${preview.splitDate}`,
            `${targetRoomLabel}: ${preview.splitDate} to ${dialog.booking.checkoutDate}`,
          ],
      impactLines: [
        `Split Date: ${preview.splitDate}`,
        `Price: ${priceImpact}`,
      ],
      warnings: preview.warnings ?? [],
      errors: preview.errors ?? [],
      canApply: preview.canSplit && !(preview.errors?.length),
      reason: dialog.reason,
      reasonPlaceholder: this.t('frontOffice.bookingPlanner.splitReasonPlaceholder', 'Example: Room maintenance required'),
      applyLabel: this.t('frontOffice.bookingPlanner.confirmSplit', 'Confirm Split'),
      previewToken: preview.previewToken,
      payload: {
        hotelId: this.hotelId || null,
        bookingId: dialog.booking.bookingId,
        currentRoomAssignmentId: dialog.booking.roomAssignmentId || '',
        splitDate: dialog.splitDate,
        newRoomId: dialog.newRoomId,
        bookingRowVersion: dialog.booking.bookingRowVersion || '',
      },
    };
  }

  private mergeDialogFromPreview(dialog: RackMergeDialog, preview: BookingPlannerRoomMergePreviewResponse): RackWorkflowDialog {
    return {
      type: 'merge',
      title: this.t('frontOffice.bookingPlanner.mergePreview', 'Merge Room Segments Preview'),
      booking: dialog.booking,
      currentLines: this.segmentsForBooking(dialog.booking.bookingId).map(segment => `${segment.roomNumber}: ${segment.fromDate} to ${segment.toDate}`),
      newLines: [`${preview.targetRoomNumber}: ${preview.mergedFromDate} to ${preview.mergedToDate}`],
      impactLines: [
        `Availability: ${this.label(preview.availabilityImpact)}`,
        `Price: ${this.label(preview.priceImpact)}`,
      ],
      warnings: preview.warnings ?? [],
      errors: preview.errors ?? [],
      canApply: preview.canMerge && !(preview.errors?.length),
      reason: dialog.reason,
      reasonPlaceholder: this.t('frontOffice.bookingPlanner.mergeReasonPlaceholder', 'Example: Same room available for full stay'),
      applyLabel: this.t('frontOffice.bookingPlanner.confirmMerge', 'Confirm Merge'),
      previewToken: preview.previewToken,
      payload: {
        hotelId: this.hotelId || null,
        bookingId: dialog.booking.bookingId,
        assignmentIds: dialog.assignmentIds,
        targetRoomId: dialog.targetRoomId,
        bookingRowVersion: dialog.booking.bookingRowVersion || '',
      },
    };
  }

  private finishWorkflowSuccess(): void {
    this.workflowDialog = null;
    this.closeDrawers();
    this.load();
  }

  private canDragBooking(booking: BookingPlannerBooking): boolean {
    return !!booking.canDrag && !!booking.roomId && !!booking.roomAssignmentId && !!booking.bookingRowVersion;
  }

  private canResizeBooking(booking: BookingPlannerBooking): boolean {
    return !!booking.canResize && !!booking.roomAssignmentId && !!booking.bookingRowVersion && !['CheckedOut', 'Cancelled', 'NoShow'].includes(booking.bookingStatus);
  }

  private isResizeHandleEvent(event: Event): boolean {
    return event.target instanceof Element && !!event.target.closest('.resize-handle');
  }

  private resizeReasonPlaceholder(resizeType: string | null | undefined): string {
    const normalized = (resizeType || '').toLowerCase();
    if (normalized === 'extendstay') {
      return this.t('frontOffice.bookingPlanner.extendStayReasonPlaceholder', 'Example: Guest extended stay');
    }

    if (normalized === 'shortenstay') {
      return this.t('frontOffice.bookingPlanner.shortenStayReasonPlaceholder', 'Example: Guest requested shorter stay');
    }

    if (normalized === 'earliercheckin') {
      return this.t('frontOffice.bookingPlanner.earlierCheckInReasonPlaceholder', 'Example: Guest requested earlier arrival');
    }

    if (normalized === 'latercheckin') {
      return this.t('frontOffice.bookingPlanner.laterCheckInReasonPlaceholder', 'Example: Guest postponed arrival');
    }

    return this.t('frontOffice.bookingPlanner.resizeReasonPlaceholder', 'Example: Guest requested stay date change');
  }

  private defaultRatePlanId(): string {
    return this.ratePlans[0]?.id || '';
  }

  private contextMenuPosition(event: MouseEvent, expectedWidth: number, expectedHeight: number): { x: number; y: number } {
    const gap = 8;
    const viewportWidth = window.innerWidth || expectedWidth + gap * 2;
    const viewportHeight = window.innerHeight || expectedHeight + gap * 2;
    const x = Math.max(gap, Math.min(event.clientX + 6, viewportWidth - expectedWidth - gap));
    const y = Math.max(gap, Math.min(event.clientY + 6, viewportHeight - expectedHeight - gap));
    return { x, y };
  }

  isDraggingBooking(booking: BookingPlannerBooking): boolean {
    return this.draggingBooking?.booking.bookingId === booking.bookingId;
  }

  isResizingBooking(booking: BookingPlannerBooking): boolean {
    return this.resizeState?.booking.bookingId === booking.bookingId;
  }

  canSplitBooking(booking: BookingPlannerBooking): boolean {
    return !!booking.canSplit && !!booking.roomAssignmentId && !!booking.bookingRowVersion && ['Confirmed', 'CheckedIn'].includes(booking.bookingStatus);
  }

  canMergeBooking(booking: BookingPlannerBooking): boolean {
    return !!booking.canMerge && !!booking.bookingRowVersion && this.segmentsForBooking(booking.bookingId).length > 1;
  }

  private roomCanAcceptPlannerMove(room: BookingPlannerRoom): boolean {
    return room.operationalStatus === 'Active'
      && ['Clean', 'Inspected'].includes(room.housekeepingStatus)
      && room.maintenanceStatus === 'None'
      && room.isAvailableForBooking;
  }

  private hasCellConflict(roomId: string, startDate: string, endDate: string, ignoredBookingId: string): boolean {
    const bookingConflict = this.response.bookings.some(booking =>
      booking.bookingId !== ignoredBookingId &&
      booking.roomId === roomId &&
      booking.checkInDate < endDate &&
      booking.checkoutDate > startDate
    );
    const blockConflict = [...this.response.roomBlocks, ...this.response.maintenanceBlocks].some(block =>
      block.roomId === roomId &&
      block.fromDate < endDate &&
      block.toDate > startDate
    );

    return bookingConflict || blockConflict;
  }

  private rackDateColumnWidth(): number {
    return 106;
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
    this.directAction = null;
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
    this.directAction = null;
    this.selectedBooking = booking;
  }

  openBookingQuickView(booking: BookingPlannerBooking): void {
    this.closeContextMenu();
    this.workflowBusy = true;
    this.plannerService.quickView(booking.bookingId, this.hotelId || null)
      .pipe(finalize(() => (this.workflowBusy = false)))
      .subscribe({
        next: quickView => {
          this.selectedRoom = null;
          this.selectedDateSummary = null;
          this.selectedBooking = {
            ...booking,
            bookingNumber: quickView.bookingNumber,
            guestName: quickView.guestName,
            bookingStatus: quickView.bookingStatus,
            paymentStatus: quickView.paymentStatus,
            checkInDate: quickView.checkInDate,
            checkoutDate: quickView.checkoutDate,
            balanceAmount: quickView.balanceAmount,
            bookingRowVersion: quickView.bookingRowVersion,
          };
        },
        error: error => {
          this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.quickViewFailed', 'Unable to open booking quick view.'));
        },
      });
  }

  openRoomDrawer(room: BookingPlannerRoom): void {
    this.selectedBooking = null;
    this.selectedDateSummary = null;
    this.directAction = null;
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
    this.quickAction = null;
    this.directAction = null;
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
    this.openDirectRoomStatus(room, status);
  }

  goBlockRoom(room: BookingPlannerRoom): void {
    if (!this.canOpenRoomBlockAction(room)) {
      this.errorMessage = this.t('frontOffice.bookingPlanner.roomAlreadyBlockedMessage', 'Room already has an active block or maintenance status.');
      return;
    }

    this.openDirectBlockRoom(room);
  }

  goMaintenance(room: BookingPlannerRoom): void {
    this.openDirectMaintenanceRequest(room);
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

  private normalizedStatusKey(value: string | null | undefined): string {
    return this.statusClass(value).replace(/^status-/, '');
  }

  money(value: number | null | undefined): string {
    return new Intl.NumberFormat('en-IN', {
      style: 'currency',
      currency: 'INR',
      maximumFractionDigits: 0,
    }).format(value ?? 0);
  }

  signedMoney(value: number | null | undefined): string {
    const amount = value ?? 0;
    if (amount === 0) {
      return this.money(0);
    }

    return `${amount > 0 ? '+' : '-'}${this.money(Math.abs(amount))}`;
  }

  nightLabel(value: number | null | undefined): string {
    const nights = value ?? 0;
    return `${nights} ${nights === 1 ? 'night' : 'nights'}`;
  }

  deltaNightLabel(value: number): string {
    if (value === 0) {
      return this.t('frontOffice.bookingPlanner.noNightChange', 'No night change');
    }

    const absolute = Math.abs(value);
    const unit = absolute === 1 ? 'night' : 'nights';
    return `${value > 0 ? '+' : '-'}${absolute} ${unit}`;
  }

  displayGuestName(value: string | null | undefined): string {
    const name = (value || '').trim();
    if (!name) {
      return '--';
    }

    return name
      .split(/\s+/)
      .map(part => part.length <= 2 && part === part.toUpperCase() ? part : part.charAt(0).toUpperCase() + part.slice(1).toLowerCase())
      .join(' ');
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

  formatDateRange(fromDate: string, toDate: string): string {
    return `${this.formatDisplayDate(fromDate)} to ${this.formatDisplayDate(toDate)}`;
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
      this.ratePlans = [];
      this.floors = [];
      return;
    }

    forkJoin({
      roomTypes: this.rateInventoryService.listRoomTypeLookups(this.hotelId).pipe(catchError(() => of([] as RateInventoryLookup[]))),
      ratePlans: this.rateInventoryService.listRatePlanLookups(this.hotelId).pipe(catchError(() => of([] as RateInventoryLookup[]))),
      floors: this.roomApiService.listFloors(this.hotelId, { page: 1, size: 200, status: 'Active' }).pipe(catchError(() => of({ items: [] as FloorMaster[] }))),
    }).subscribe(result => {
      this.roomTypes = result.roomTypes;
      this.ratePlans = result.ratePlans;
      this.floors = result.floors.items;
      if (this.quickAction?.room && !this.quickAction.ratePlanId) {
        this.quickAction.ratePlanId = this.defaultRatePlanId();
      }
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
      .filter(booking => (
        booking.roomId === roomId
        && booking.checkInDate >= this.selectedDate
        && !this.isDateWithinStay(this.selectedDate, booking.checkInDate, booking.checkoutDate)
      ))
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
