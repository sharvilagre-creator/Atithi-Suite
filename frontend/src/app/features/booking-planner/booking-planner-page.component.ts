import { CommonModule } from '@angular/common';
import { CdkVirtualScrollViewport, ScrollingModule } from '@angular/cdk/scrolling';
import { Component, DestroyRef, ElementRef, HostBinding, HostListener, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, forkJoin, of, switchMap } from 'rxjs';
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
  BookingPlannerModificationHistoryItem,
  BookingPlannerMovePreviewResponse,
  BookingPlannerQuery,
  BookingPlannerResizePreviewResponse,
  BookingPlannerResponse,
  BookingPlannerRoom,
  BookingPlannerRoomMergePreviewResponse,
  BookingPlannerRoomSplitPreviewResponse,
  BookingPlannerRoomSegment,
  BookingPlannerRoomStatus,
  BookingPlannerSummary,
  BookingPlannerView,
} from '../../core/models/booking-planner.model';
import type { PlannerOverlay } from '../../core/models/demand-calendar.model';
import type { WalkInAssignableRoom } from '../../core/models/walk-in-booking.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { FloorMaster } from '../../core/models/room-setup.model';
import type { BookingSource } from '../../core/models/source-channel.model';
import { AuthService } from '../../core/auth/auth.service';
import { AvailabilitySearchService } from '../../core/services/availability-search.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { BookingPlannerService } from '../../core/services/booking-planner.service';
import { DemandCalendarService } from '../../core/services/demand-calendar.service';
import { HousekeepingMaintenanceService } from '../../core/services/housekeeping-maintenance.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import { buildFrontOfficeShellTabs } from '../../shared/components/front-office-shell-tabs';
import { bindShellTabStrip } from '../../shared/components/shell-tab-strip-binding';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';
import { BookingPlannerRibbonComponent } from './booking-planner-ribbon.component';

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

interface OverlayToggle {
  key: keyof PlannerOverlaySettings;
  label: string;
}

interface PlannerOverlaySettings {
  includeHolidays: boolean;
  includeSeasons: boolean;
  includeEvents: boolean;
  includeWeekends: boolean;
  includeLongWeekends: boolean;
  includeRateRules: boolean;
}

const PLANNER_OVERLAY_VIEW_PERMISSION = 'planner.overlay.view';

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
  | { kind: 'group'; key: string; groupKey: string; label: string; meta: string; stats: RackGroupStats; collapsed: boolean }
  | { kind: 'room'; key: string; data: RackRoomData };

interface RackGroupStats {
  rooms: number;
  bookings: number;
  blockedRooms: number;
  dirtyRooms: number;
  inCleaningRooms: number;
  maintenanceRooms: number;
}

interface RackTimelineMonthSegment {
  key: string;
  label: string;
  dateCount: number;
  gridColumn: string;
}

type RackWorkflowType = 'move' | 'resize' | 'split' | 'merge';
type RackContextType = 'empty' | 'booking' | 'room' | 'date';
type RackQuickActionType = 'walk-in' | 'reservation';
type RackQuickActionStatus = 'Idle' | 'Checking' | 'Available' | 'Unavailable' | 'Error';
type RackDirectActionType = 'block-room' | 'maintenance-request' | 'room-status';
type DayRoomActionType = 'view' | 'assign' | 'send-cleaning' | 'checkout';
type MonthGuestListType = 'arrivals' | 'departures' | 'in-house';
type RackTimelineDensity = 'compact' | 'standard' | 'detailed';
type RackDateWidthMode = 'fit' | 'comfortable' | 'wide';
type RackWorkflowTone = 'neutral' | 'info' | 'positive' | 'warning' | 'danger';
type PlannerRibbonTab = 'front-office' | 'booking-planner';
type PlannerExitTarget = 'bookings' | 'dashboard';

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

interface RackCleaningAction {
  room: BookingPlannerRoomStatus;
  reason: string;
  targetHousekeepingStatus: 'InCleaning';
  taskType: string;
  priority: string;
}

interface MonthGuestListDrawer {
  type: MonthGuestListType;
  date: string;
  loading: boolean;
  summary: BookingPlannerSummary | null;
  bookings: BookingPlannerBooking[];
  error: string;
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
  imports: [CommonModule, FormsModule, ScrollingModule, CollectPaymentDialogComponent, PaymentReceiptDialogComponent, PmsScreenLoaderComponent, BookingPlannerRibbonComponent],
  template: `
      <section
        class="planner-page compact-chrome rack-density-compact"
        [class.full-view]="fullView"
        [class.planner-page--summary-hidden]="!plannerMiniSummaryVisible"
        [class.timeline-view]="view === 'room-rack'"
        [class.timeline-density-compact]="view === 'room-rack' && rackTimelineDensity === 'compact'"
        [class.timeline-density-standard]="view === 'room-rack' && rackTimelineDensity === 'standard'"
      [class.timeline-density-detailed]="view === 'room-rack' && rackTimelineDensity === 'detailed'"
    >
      <app-booking-planner-ribbon
        [plannerRibbonTab]="plannerRibbonTab"
        [ribbonCollapsed]="ribbonCollapsed"
        [fromDateLabel]="formatDisplayDate(fromDate)"
        [toDateLabel]="formatDisplayDate(toDate)"
        [viewOptions]="viewOptions"
        [view]="view"
        [fullView]="fullView"
        [plannerMiniSummaryVisible]="plannerMiniSummaryVisible"
        [overlayToggles]="overlayToggles"
        [overlaySettings]="overlaySettings"
        [canViewOverlays]="canViewPlannerOverlays()"
        [loading]="loading"
        [hotelId]="hotelId"
        (tabChange)="selectPlannerRibbonTab($event)"
        (exitRequested)="exitPlanner()"
        (todayRequested)="jumpToTodayInCurrentView()"
        (periodMove)="movePeriod($event)"
        (viewChange)="switchView($event)"
        (fullViewToggle)="toggleFullView()"
        (summaryToggle)="togglePlannerMiniSummary()"
        (newAction)="runNewMenuAction($event)"
        (overlaySettingChange)="setOverlaySetting($event.key, $event.value)"
        (refreshRequested)="load()"
        (ribbonToggle)="toggleRibbon()">
      </app-booking-planner-ribbon>

      <section
        id="planner-mini-summary"
        class="planner-mini-summary"
        [class.planner-mini-summary--hidden]="!plannerMiniSummaryVisible"
        [class.planner-mini-summary--animated]="plannerMiniSummaryHasAnimated"
        [attr.aria-hidden]="!plannerMiniSummaryVisible"
        [attr.aria-label]="t('frontOffice.bookingPlanner.bookingSummary', 'Booking Summary')"
      >
        <div class="mini-kpi kpi-arrivals">
          <i aria-hidden="true"></i>
          <span>{{ t('frontOffice.common.arrivals', 'Arrivals') }}</span>
          <strong>{{ activeSummary().arrivals }}</strong>
        </div>
        <div class="mini-kpi kpi-departures">
          <i aria-hidden="true"></i>
          <span>{{ t('frontOffice.common.departures', 'Departures') }}</span>
          <strong>{{ activeSummary().departures }}</strong>
        </div>
        <div class="mini-kpi kpi-in-house">
          <i aria-hidden="true"></i>
          <span>{{ t('frontOffice.common.inHouse', 'In-house') }}</span>
          <strong>{{ activeSummary().inHouse }}</strong>
        </div>
        <div class="mini-kpi kpi-available">
          <i aria-hidden="true"></i>
          <span>{{ t('frontOffice.common.availableRooms', 'Available Rooms') }}</span>
          <strong>{{ activeSummary().availableRooms }}</strong>
        </div>
        <div class="mini-kpi kpi-occupancy">
          <i aria-hidden="true"></i>
          <span>{{ t('frontOffice.common.occupancy', 'Occupancy') }}</span>
          <strong>{{ activeSummary().occupancyPercentage | number: '1.0-1' }}%</strong>
        </div>
        <div class="mini-kpi kpi-revenue">
          <i aria-hidden="true"></i>
          <span>{{ t('frontOffice.common.revenue', 'Revenue') }}</span>
          <strong>{{ money(activeSummary().revenue) }}</strong>
        </div>
      </section>

      @if (errorMessage) {
        <section class="planner-alert error">{{ errorMessage }}</section>
      }
      @if (plannerOverlayError) {
        <section class="planner-alert warning">{{ plannerOverlayError }}</section>
      }

      <section class="planner-workspace" [class.loading]="loading" [class.list-view-workspace]="view === 'list'">
        @if (!loading && !hotelId) {
          <div class="empty-state">
            <h2>{{ t('master.selectHotel', 'Select hotel') }}</h2>
            <p>{{ t('frontOffice.bookingPlanner.selectHotelMessage', 'Choose a hotel to load bookings, rooms, and planner summaries.') }}</p>
          </div>
        } @else if (!loading) {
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

      @if (loading) {
        <app-pms-screen-loader
          [message]="t('frontOffice.common.screenLoading', 'Please wait ... screen is loading')"
          [subtext]="t('frontOffice.common.screenLoadingSubtext', 'Preparing your screen and data.')">
        </app-pms-screen-loader>
      }

      <ng-template #dayView>
        <div class="day-layout">
          <section class="day-column arrivals-panel">
            <div class="section-heading">
              <div class="section-title">
                <span class="section-icon" aria-hidden="true">A</span>
                <div>
                  <h2>{{ t('frontOffice.common.arrivals', 'Arrivals') }}</h2>
                  <small>{{ t('frontOffice.bookingPlanner.expectedToday', 'Expected today') }}</small>
                </div>
              </div>
              <span class="section-count">{{ arrivals().length }}</span>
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

          <section class="day-column departures-panel">
            <div class="section-heading">
              <div class="section-title">
                <span class="section-icon" aria-hidden="true">D</span>
                <div>
                  <h2>{{ t('frontOffice.common.departures', 'Departures') }}</h2>
                  <small>{{ t('frontOffice.bookingPlanner.dueToday', 'Due today') }}</small>
                </div>
              </div>
              <span class="section-count">{{ departures().length }}</span>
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

          <section class="day-column in-house-panel">
            <div class="section-heading">
              <div class="section-title">
                <span class="section-icon" aria-hidden="true">I</span>
                <div>
                  <h2>{{ t('frontOffice.common.inHouseGuests', 'In-house Guests') }}</h2>
                  <small>{{ t('frontOffice.bookingPlanner.currentlyStaying', 'Currently staying') }}</small>
                </div>
              </div>
              <span class="section-count">{{ inHouseBookings().length }}</span>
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

          <section class="day-column wide room-rack-panel">
            <div class="section-heading">
              <div class="section-title">
                <span class="section-icon" aria-hidden="true">R</span>
                <div>
                  <h2>{{ t('frontOffice.bookingPlanner.roomRack', 'Room Rack') }}</h2>
                  <small>{{ t('frontOffice.bookingPlanner.liveRoomStatus', 'Live room status') }}</small>
                </div>
              </div>
              <span class="section-count">{{ dayRooms().length }}</span>
            </div>
            <div class="room-status-list">
              @for (room of dayRooms(); track room.roomId) {
                <div
                  class="room-status-row"
                  role="button"
                  tabindex="0"
                  (click)="openRoomDrawer(room)"
                  (keydown.enter)="openRoomDrawer(room)"
                  (keydown.space)="openRoomDrawer(room)"
                >
                  <span>
                    <strong>{{ room.roomNumber }}</strong>
                    {{ room.roomTypeName }} · {{ room.floorName || '--' }}
                  </span>
                  <span class="status-chip" [ngClass]="statusClass(dayRoomOccupancy(room))">{{ label(dayRoomOccupancy(room)) }}</span>
                  <span>{{ dayRoomGuest(room) }}</span>
                  <button
                    type="button"
                    class="room-row-action"
                    [ngClass]="dayRoomActionClass(room)"
                    (click)="runDayRoomAction(room, $event)"
                  >
                    {{ dayRoomAction(room) }}
                  </button>
                </div>
              }
            </div>
          </section>
        </div>
      </ng-template>

      <ng-template #rackView>
        <section class="rack-shell">
          <div class="rack-title-row rack-title-row-with-legends">
            <div class="rack-title-main">
              <h2>{{ rackTitle() }}</h2>
              <span>{{ formatDisplayDate(fromDate) }} - {{ formatDisplayDate(toDate) }}</span>
            </div>
            <details class="rack-title-legends" [attr.aria-label]="t('frontOffice.bookingPlanner.legend', 'Calendar legend')">
              <summary class="rack-legend-summary">
                <span>{{ t('frontOffice.bookingPlanner.legend', 'Legend') }}</span>
                <small>{{ compactLegendCount() }}</small>
              </summary>
              <div class="rack-legend-menu">
                <div class="legend-card legend-booking-status">
                  <div class="legend-card-title">{{ t('frontOffice.bookingPlanner.bookingStatusLegend', 'Booking status') }}</div>
                  <div class="legend-chip-list">
                    @for (item of legendItems; track item.label) {
                      <span class="legend-item">
                        <i [ngClass]="item.className"></i>
                        {{ item.label }}
                      </span>
                    }
                  </div>
                </div>
                <div class="legend-card legend-room-status">
                  <div class="legend-card-title">{{ t('frontOffice.bookingPlanner.roomStatusLegend', 'Room status') }}</div>
                  <div class="legend-chip-list">
                    @for (item of roomStatusLegendItems; track item.label) {
                      <span class="legend-item room-status-legend-item">
                        <i [ngClass]="item.className"></i>
                        {{ item.label }}
                      </span>
                    }
                  </div>
                </div>
                @if (canViewPlannerOverlays()) {
                  <div class="legend-card legend-demand-overlay">
                    <div class="legend-card-title">{{ t('frontOffice.bookingPlanner.demandLegend', 'Demand') }}</div>
                    <div class="legend-chip-list">
                      @for (item of demandOverlayLegendItems; track item.label) {
                        <span class="legend-item demand-legend-item">
                          <i [ngClass]="item.className"></i>
                          {{ item.label }}
                        </span>
                      }
                    </div>
                  </div>
                }
              </div>
            </details>
            <div class="rack-title-tools">
              <div class="rack-counts">
                <span>{{ response.rooms.length }} {{ t('frontOffice.common.roomsLower', 'rooms') }}</span>
                <span>{{ listBookings().length }} {{ t('frontOffice.common.bookings', 'bookings') }}</span>
              </div>
              @if (view === 'room-rack') {
                <div class="timeline-density-toggle rack-density-control" [attr.aria-label]="t('frontOffice.bookingPlanner.timelineDensity', 'Timeline density')">
                  <span class="control-label">{{ t('frontOffice.bookingPlanner.density', 'Density') }}</span>
                  <button
                    type="button"
                    [class.active]="rackTimelineDensity === 'compact'"
                    [attr.aria-pressed]="rackTimelineDensity === 'compact'"
                    [attr.title]="t('frontOffice.bookingPlanner.timelineCompact', 'Compact timeline')"
                    (click)="setRackTimelineDensity('compact')"
                  >
                    C
                  </button>
                  <button
                    type="button"
                    [class.active]="rackTimelineDensity === 'standard'"
                    [attr.aria-pressed]="rackTimelineDensity === 'standard'"
                    [attr.title]="t('frontOffice.bookingPlanner.timelineStandard', 'Standard timeline')"
                    (click)="setRackTimelineDensity('standard')"
                  >
                    S
                  </button>
                  <button
                    type="button"
                    [class.active]="rackTimelineDensity === 'detailed'"
                    [attr.aria-pressed]="rackTimelineDensity === 'detailed'"
                    [attr.title]="t('frontOffice.bookingPlanner.timelineDetailed', 'Detailed timeline')"
                    (click)="setRackTimelineDensity('detailed')"
                  >
                    D
                  </button>
                </div>
                <div class="timeline-density-toggle rack-date-width-control" [attr.aria-label]="t('frontOffice.bookingPlanner.dateWidth', 'Date width')">
                  <span class="control-label">{{ t('frontOffice.bookingPlanner.zoom', 'Zoom') }}</span>
                  <button
                    type="button"
                    [class.active]="rackDateWidthMode === 'fit'"
                    [attr.aria-pressed]="rackDateWidthMode === 'fit'"
                    [attr.title]="t('frontOffice.bookingPlanner.fitDates', 'Fit more dates')"
                    (click)="setRackDateWidthMode('fit')"
                  >
                    Fit
                  </button>
                  <button
                    type="button"
                    [class.active]="rackDateWidthMode === 'comfortable'"
                    [attr.aria-pressed]="rackDateWidthMode === 'comfortable'"
                    [attr.title]="t('frontOffice.bookingPlanner.dateWidth100', '100 px per day')"
                    (click)="setRackDateWidthMode('comfortable')"
                  >
                    100
                  </button>
                  <button
                    type="button"
                    [class.active]="rackDateWidthMode === 'wide'"
                    [attr.aria-pressed]="rackDateWidthMode === 'wide'"
                    [attr.title]="t('frontOffice.bookingPlanner.dateWidth140', '140 px per day')"
                    (click)="setRackDateWidthMode('wide')"
                  >
                    140
                  </button>
                </div>
                <button
                  type="button"
                  class="timeline-jump-today"
                  [disabled]="!todayVisibleInRack()"
                  [attr.title]="todayVisibleInRack() ? t('frontOffice.bookingPlanner.jumpToToday', 'Jump to today in timeline') : t('frontOffice.bookingPlanner.todayOutsideRange', 'Today is outside this timeline range')"
                  (click)="scrollRackToToday()"
                >
                  {{ t('frontOffice.bookingPlanner.jumpToToday', 'Today') }}
                </button>
              }
              <div class="rack-action-toolbar" aria-label="Room rack quick actions">
                <div class="rack-action-group">
                  <button
                    type="button"
                    class="rack-icon-action"
                    [attr.aria-label]="t('frontOffice.bookingPlanner.expandRoomGroups', 'Expand room groups')"
                    [attr.title]="allRackGroupsExpanded() ? t('frontOffice.bookingPlanner.roomGroupsAlreadyExpanded', 'All room groups are already expanded') : t('frontOffice.bookingPlanner.expandRoomGroups', 'Expand room groups')"
                    [disabled]="allRackGroupsExpanded()"
                    (click)="expandAllRackGroups()"
                  >
                    <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false">
                      <path d="M6 7h12" />
                      <path d="m8 10 4 4 4-4" />
                      <path d="M6 17h12" />
                    </svg>
                  </button>
                  <button
                    type="button"
                    class="rack-icon-action"
                    [attr.aria-label]="t('frontOffice.bookingPlanner.collapseRoomGroups', 'Collapse room groups')"
                    [attr.title]="allRackGroupsCollapsed() ? t('frontOffice.bookingPlanner.roomGroupsAlreadyCollapsed', 'All room groups are already collapsed') : t('frontOffice.bookingPlanner.collapseRoomGroups', 'Collapse room groups')"
                    [disabled]="allRackGroupsCollapsed()"
                    (click)="collapseAllRackGroups()"
                  >
                    <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false">
                      <path d="M6 7h12" />
                      <path d="m8 14 4-4 4 4" />
                      <path d="M6 17h12" />
                    </svg>
                  </button>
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
            <div
              #rackScroll
              class="rack-scroll"
              [style.--days]="visibleDates.length"
              [style.--rack-width]="rackWidthCss()"
              [style.--rack-date-column-width]="rackDateColumnWidthCss()"
              (scroll)="syncRackFixedColumn($event)"
            >
              @if (view === 'room-rack') {
                <div class="rack-month-band" [style.--days]="visibleDates.length">
                  <div class="timeline-room-spacer">{{ t('frontOffice.bookingPlanner.timeline', 'Timeline') }}</div>
                  @for (segment of timelineMonthSegments(); track segment.key) {
                    <span class="timeline-month-segment" [style.grid-column]="segment.gridColumn">
                      <strong>{{ segment.label }}</strong>
                      <small>{{ segment.dateCount }} {{ t('frontOffice.common.days', 'days') }}</small>
                    </span>
                  }
                </div>
              }
              <div class="rack-header" [style.--days]="visibleDates.length">
                <div class="room-header">{{ t('frontOffice.common.room', 'Room') }}</div>
                @for (date of visibleDates; track date) {
                  <button
                    type="button"
                    class="date-header"
                    (click)="openDateSummary(date)"
                    (contextmenu)="openDateContext($event, date)"
                    [class.today]="isToday(date)"
                    [class.weekend]="isWeekend(date)"
                    [class.has-overlay]="primaryOverlayForDate(date)"
                    [class.hover-date]="hoveredRackDate === date"
                    [style.--overlay-color]="primaryOverlayColor(date)"
                    [attr.data-date]="date"
                    [attr.title]="dateOverlayTitle(date)"
                  >
                    <strong>{{ weekday(date) }}</strong>
                    <span>{{ dayMonth(date) }}</span>
                    @if (isToday(date)) {
                      <em>Today</em>
                    }
                    @if (dateOverlayBadges(date).length) {
                      <span class="overlay-badges">
                        @for (overlay of dateOverlayBadges(date); track overlay.overlayId ?? overlay.overlayType + overlay.title + overlay.date + overlay.fromDate) {
                          <b [ngClass]="overlayBadgeClass(overlay)">{{ overlayBadgeText(overlay) }}</b>
                        }
                      </span>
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
                      <span class="rack-group-meta-badges">
                        <em>{{ row.stats.rooms }} {{ t('frontOffice.common.roomsLower', 'rooms') }}</em>
                        @if (row.stats.bookings) {
                          <em>{{ row.stats.bookings }} {{ t('frontOffice.common.bookings', 'bookings') }}</em>
                        }
                        @if (row.stats.blockedRooms) {
                          <em class="attention">{{ row.stats.blockedRooms }} {{ t('frontOffice.common.blocked', 'blocked') }}</em>
                        }
                        @if (row.stats.dirtyRooms) {
                          <em class="warning">{{ row.stats.dirtyRooms }} {{ t('frontOffice.common.dirty', 'dirty') }}</em>
                        }
                        @if (row.stats.inCleaningRooms) {
                          <em class="info">{{ row.stats.inCleaningRooms }} {{ t('frontOffice.common.inCleaning', 'in cleaning') }}</em>
                        }
                        @if (row.stats.maintenanceRooms) {
                          <em class="danger">{{ row.stats.maintenanceRooms }} {{ t('frontOffice.common.maintenance', 'maintenance') }}</em>
                        }
                      </span>
                    </button>
                  } @else {
                  @let room = row.data.room;
                  <button type="button" class="room-cell" (click)="openRoomDrawer(row.data.room)" (contextmenu)="openRoomContext($event, row.data.room)">
                    <span class="room-cell-head">
                      <span class="room-identity-line" [attr.title]="roomIdentityLabel(room)">
                        <strong>{{ row.data.room.roomNumber }}</strong>
                        <span class="room-type-bed">
                          <b>{{ compactRoomTypeName(row.data.room.roomTypeName) }}</b>
                          @if (roomBedCode(room)) {
                            <em>| {{ roomBedCode(room) }}</em>
                          }
                        </span>
                      </span>
                      <i [ngClass]="roomReadinessClass(room)" [attr.title]="roomReadinessLabel(room)"></i>
                    </span>
                    <span class="room-status-stack">
                      <em [ngClass]="statusClass(room.housekeepingStatus)" [attr.title]="roomStatusTooltip('housekeeping', room.housekeepingStatus)">
                        {{ roomStatusBadgeLabel('housekeeping', room.housekeepingStatus) }}
                      </em>
                      <em [ngClass]="statusClass(room.maintenanceStatus)" [attr.title]="roomStatusTooltip('maintenance', room.maintenanceStatus)">
                        {{ roomStatusBadgeLabel('maintenance', room.maintenanceStatus) }}
                      </em>
                    </span>
                  </button>

                  <div class="rack-grid">
                    @for (date of visibleDates; track date) {
                      <button
                        type="button"
                        class="rack-day-cell"
                        [class.today]="isToday(date)"
                        [class.weekend]="isWeekend(date)"
                        [class.has-overlay]="primaryOverlayForDate(date)"
                        [class.hover-date]="hoveredRackDate === date"
                        [class.hover-row]="hoveredRackRoomId === room.roomId"
                        [class.busy]="row.data.blockedDates[date]"
                        [class.occupied]="row.data.busyDates[date] && !row.data.blockedDates[date]"
                        [class.drag-target]="draggingBooking && canDropBookingOnCell(room, date)"
                        [class.drag-conflict]="draggingBooking && !canDropBookingOnCell(room, date)"
                        [style.--overlay-cell-color]="primaryOverlayColor(date)"
                        (mouseenter)="setRackHover(room.roomId, date)"
                        (mouseleave)="clearRackHover()"
                        (focus)="setRackHover(room.roomId, date)"
                        (blur)="clearRackHover()"
                        (click)="openEmptyCell($event, room, date)"
                        (contextmenu)="openEmptyCellContext($event, room, date)"
                        (dragover)="allowBookingDrop($event, room, date)"
                        (drop)="dropBookingOnCell($event, room, date)"
                        [attr.aria-label]="room.roomNumber + ' ' + date + ' ' + (row.data.busyDates[date] ? t('frontOffice.bookingPlanner.occupiedOrBlocked', 'Occupied or blocked') : t('frontOffice.bookingPlanner.emptyCellHint', 'Click empty cell to create reservation'))"
                        [attr.data-tooltip]="dateOverlayTitle(date) || (row.data.busyDates[date] ? null : t('frontOffice.bookingPlanner.emptyCellHint', 'Click empty cell to create reservation'))"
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
                        [class.highlight-created]="isHighlightedBooking(bar.booking)"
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
                        <small>{{ booking.bookingNumber }} / {{ label(booking.bookingStatus) }}</small>
                        <em class="bar-range">{{ dayMonth(booking.checkInDate) }} - {{ dayMonth(booking.checkoutDate) }}</em>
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
            @if (showRackScrollHint()) {
              <div class="rack-scroll-hint">
                <span>{{ t('frontOffice.bookingPlanner.scrollForMoreDates', 'Scroll horizontally to see more dates') }}</span>
                <small>{{ formatDisplayDate(fromDate) }} - {{ formatDisplayDate(toDate) }}</small>
              </div>
            }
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
              <div
                class="month-cell"
                [class.muted]="cell.muted"
                [class.disabled]="!cell.date"
                [class.empty]="!hasMonthActivity(cell.summary)"
                [class.has-activity]="hasMonthActivity(cell.summary)"
                [class.today]="cell.date ? isToday(cell.date) : false"
                [style.--month-occ]="monthOccupancyWidth(cell.summary)"
                [attr.title]="cell.date ? monthCellTitle(cell.date, cell.summary) : null"
                [attr.role]="cell.date ? 'button' : null"
                [attr.tabindex]="cell.date ? 0 : null"
                (click)="cell.date && openDay(cell.date)"
                (keydown.enter)="cell.date && openDay(cell.date)"
                (keydown.space)="cell.date && openDay(cell.date); $event.preventDefault()"
              >
                @if (cell.date) {
                  <div class="month-cell-head">
                    <strong class="month-day-number">{{ dayNumber(cell.date) }}</strong>
                    @if (isToday(cell.date)) {
                      <em class="month-today-label">{{ t('frontOffice.bookingPlanner.today', 'Today') }}</em>
                    }
                    @if (cell.summary && cell.summary.totalBookings > 0) {
                      <span class="month-count-pill">{{ cell.summary.totalBookings }} {{ t('frontOffice.common.bookingsLower', 'bookings') }}</span>
                    }
                  </div>
                  @if (cell.summary) {
                    @if (hasMonthActivity(cell.summary)) {
                      <div class="month-metrics">
                        <button
                          type="button"
                          class="month-metric metric-arrivals"
                          (click)="openMonthGuestList($event, cell.date, 'arrivals')"
                        >
                          <b>{{ t('frontOffice.common.arrivalsShort', 'Arr') }}</b>
                          <strong>{{ cell.summary.arrivals }}</strong>
                        </button>
                        <button
                          type="button"
                          class="month-metric metric-departures"
                          (click)="openMonthGuestList($event, cell.date, 'departures')"
                        >
                          <b>{{ t('frontOffice.common.departuresShort', 'Dep') }}</b>
                          <strong>{{ cell.summary.departures }}</strong>
                        </button>
                        <button
                          type="button"
                          class="month-metric metric-in-house"
                          (click)="openMonthGuestList($event, cell.date, 'in-house')"
                        >
                          <b>{{ t('frontOffice.common.inHouseShort', 'In') }}</b>
                          <strong>{{ cell.summary.inHouse }}</strong>
                        </button>
                      </div>
                      <div class="month-occupancy-track" aria-hidden="true"><i></i></div>
                      <div class="month-revenue-row">
                        <span>{{ t('frontOffice.common.occupancyShort', 'Occ') }} {{ cell.summary.occupancyPercentage | number: '1.0-1' }}%</span>
                        <strong>{{ money(cell.summary.revenue) }}</strong>
                      </div>
                      <small class="month-available">
                        <b>{{ cell.summary.availableRooms }}</b>
                        {{ t('frontOffice.common.roomsAvailable', 'rooms available') }}
                      </small>
                    } @else {
                      <small class="month-available quiet">
                        <b>{{ cell.summary.availableRooms }}</b>
                        {{ t('frontOffice.common.availableShort', 'available') }}
                      </small>
                    }
                  }
                }
              </div>
            }
          </div>
        </section>
      </ng-template>

      <ng-template #listView>
        <section class="list-shell">
          <div class="rack-title-row list-title-row">
            <div class="list-title-main">
              <span class="list-title-icon" aria-hidden="true">
                <svg viewBox="0 0 24 24" focusable="false">
                  <path d="M8 6h12" />
                  <path d="M8 12h12" />
                  <path d="M8 18h12" />
                  <path d="M4 6h.01" />
                  <path d="M4 12h.01" />
                  <path d="M4 18h.01" />
                </svg>
              </span>
              <div>
                <h2>{{ t('frontOffice.bookingPlanner.bookingList', 'Booking List') }}</h2>
                <span>{{ formatDisplayDate(fromDate) }} - {{ formatDisplayDate(toDate) }}</span>
              </div>
            </div>
            <div class="rack-counts list-title-actions">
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
            <div class="table-wrap booking-list-wrap">
              <table class="booking-list-table">
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.common.bookingGuest', 'Booking / Guest') }}</th>
                    <th>{{ t('frontOffice.common.stay', 'Stay') }}</th>
                    <th>{{ t('frontOffice.common.room', 'Room') }}</th>
                    <th>{{ t('frontOffice.common.amount', 'Amount') }}</th>
                    <th>{{ t('frontOffice.common.status', 'Status') }}</th>
                    <th>{{ t('common.actions', 'Actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (booking of listBookings(); track booking.bookingId) {
                    <tr
                      class="booking-list-row"
                      [ngClass]="bookingListToneClass(booking)"
                      (click)="openBookingDrawer(booking)"
                      [class.selected]="selectedBooking?.bookingId === booking.bookingId"
                      [class.highlight-created]="isHighlightedBooking(booking)"
                    >
                      <td [attr.data-label]="t('frontOffice.common.bookingGuest', 'Booking / Guest')">
                        <div class="booking-list-guest">
                          <button type="button" class="booking-number-link" (click)="viewBooking(booking); $event.stopPropagation()">{{ booking.bookingNumber }}</button>
                          <strong>{{ displayGuestName(booking.guestName) }}</strong>
                          <span>{{ t('frontOffice.common.mobile', 'Mobile') }}: {{ booking.mobileNumber || '--' }}</span>
                        </div>
                      </td>
                      <td [attr.data-label]="t('frontOffice.common.stay', 'Stay')">
                        <div class="booking-list-stay">
                          <strong>{{ formatDateRange(booking.checkInDate, booking.checkoutDate) }}</strong>
                          <span>{{ nightLabel(booking.nights) }}</span>
                        </div>
                      </td>
                      <td [attr.data-label]="t('frontOffice.common.room', 'Room')">
                        <div class="booking-list-room">
                          <strong>{{ booking.roomNumber || '--' }}</strong>
                          <span>{{ booking.roomTypeName }}</span>
                        </div>
                      </td>
                      <td [attr.data-label]="t('frontOffice.common.amount', 'Amount')">
                        <div class="booking-list-amount">
                          <strong>{{ money(booking.grandTotalAmount) }}</strong>
                          <span>{{ t('frontOffice.common.balance', 'Balance') }}: {{ money(booking.balanceAmount) }}</span>
                        </div>
                      </td>
                      <td [attr.data-label]="t('frontOffice.common.status', 'Status')">
                        <div class="booking-list-status">
                          <span class="status-chip" [ngClass]="statusClass(booking.bookingStatus)">{{ label(booking.bookingStatus) }}</span>
                          <span class="status-chip" [ngClass]="statusClass(booking.paymentStatus)">{{ label(booking.paymentStatus) }}</span>
                        </div>
                      </td>
                      <td [attr.data-label]="t('common.actions', 'Actions')">
                        <div class="table-actions booking-list-actions">
                          <button type="button" class="list-action-chip primary" (click)="openBookingDrawer(booking); $event.stopPropagation()">{{ t('frontOffice.bookingPlanner.quickView', 'Quick View') }}</button>
                          <button type="button" class="list-action-chip" (click)="focusBookingInPlanner(booking); $event.stopPropagation()">{{ t('frontOffice.bookingPlanner.findInPlanner', 'Planner') }}</button>
                          <button type="button" class="list-action-chip" (click)="viewBookingAudit(booking); $event.stopPropagation()">{{ t('frontOffice.bookingDetail.tab.audit', 'Audit') }}</button>
                          <button type="button" class="list-action-chip" (click)="editBooking(booking); $event.stopPropagation()">{{ t('common.edit', 'Edit') }}</button>
                          @if (canCollectPayment(booking)) {
                            <button type="button" class="list-action-chip money" (click)="collectPayment(booking); $event.stopPropagation()">{{ t('frontOffice.common.collectPayment', 'Collect Payment') }}</button>
                          }
                          @if (canOpenFolio(booking)) {
                            <button type="button" class="list-action-chip" (click)="openFolio(booking); $event.stopPropagation()">{{ t('frontOffice.common.folio', 'Folio') }}</button>
                          }
                          @if (canPostCharge(booking)) {
                            <button type="button" class="list-action-chip money" (click)="postCharge(booking); $event.stopPropagation()">{{ t('billingPayments.postCharge', 'Post Charge') }}</button>
                          }
                          @if (canCheckInBooking(booking)) {
                            <button type="button" class="list-action-chip positive" (click)="checkIn(booking); $event.stopPropagation()">{{ t('frontOffice.common.checkIn', 'Check-in') }}</button>
                          }
                          @if (canCheckoutBooking(booking)) {
                            <button type="button" class="list-action-chip positive" (click)="checkout(booking); $event.stopPropagation()">{{ t('frontOffice.common.checkout', 'Checkout') }}</button>
                          }
                          @if (canRoomMoveBooking(booking)) {
                            <button type="button" class="list-action-chip" (click)="roomMove(booking); $event.stopPropagation()">{{ t('frontOffice.common.roomMove', 'Room Move') }}</button>
                          }
                          @if (canSplitBooking(booking)) {
                            <button type="button" class="list-action-chip" (click)="openSplitWorkflow(booking); $event.stopPropagation()">{{ t('frontOffice.bookingPlanner.splitRoomStay', 'Split') }}</button>
                          }
                          @if (canMergeBooking(booking)) {
                            <button type="button" class="list-action-chip" (click)="openMergeWorkflow(booking); $event.stopPropagation()">{{ t('frontOffice.bookingPlanner.mergeRoomSegments', 'Merge') }}</button>
                          }
                          @if (canCancelBooking(booking)) {
                            <button type="button" class="list-action-chip danger" (click)="cancelBooking(booking); $event.stopPropagation()">{{ t('common.cancel', 'Cancel') }}</button>
                          }
                          @if (canMarkNoShowBooking(booking)) {
                            <button type="button" class="list-action-chip danger" (click)="markNoShow(booking); $event.stopPropagation()">{{ t('frontOffice.common.markNoShow', 'No-show') }}</button>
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
            <p class="drawer-header-meta">
              <span>{{ selectedBooking.roomNumber || '--' }}</span>
              <span>{{ selectedBooking.roomTypeName }}</span>
              <span class="status-chip" [ngClass]="statusClass(selectedBooking.paymentStatus)">{{ label(selectedBooking.paymentStatus) }}</span>
            </p>
          </div>
          <button type="button" class="icon-btn" (click)="closeDrawers()" aria-label="Close">×</button>
        </div>

        <div class="drawer-actions">
          <button type="button" class="primary-btn" (click)="viewBooking(selectedBooking)">{{ t('frontOffice.bookingPlanner.viewFullBooking', 'View Full Booking') }}</button>
          <button type="button" class="secondary-btn" (click)="viewBookingAudit(selectedBooking)">{{ t('frontOffice.bookingDetail.viewAuditTrail', 'View Audit Trail') }}</button>
          <button type="button" class="secondary-btn" (click)="editBooking(selectedBooking)">{{ t('common.edit', 'Edit') }}</button>
          @if (canCollectPayment(selectedBooking)) {
            <button type="button" class="secondary-btn" (click)="collectPayment(selectedBooking)">{{ t('frontOffice.common.collectPayment', 'Collect Payment') }}</button>
          }
          @if (canOpenFolio(selectedBooking)) {
            <button type="button" class="secondary-btn" (click)="openFolio(selectedBooking)">{{ t('frontOffice.common.folio', 'Folio') }}</button>
          }
          @if (canPostCharge(selectedBooking)) {
            <button type="button" class="secondary-btn" (click)="postCharge(selectedBooking)">{{ t('billingPayments.postCharge', 'Post Charge') }}</button>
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
          <div class="full drawer-history-panel">
            <dt>{{ t('frontOffice.bookingPlanner.modificationHistory', 'Modification History') }}</dt>
            <dd>
              @if (selectedBookingHistoryLoading) {
                <p class="history-empty">{{ t('common.loading', 'Loading') }}...</p>
              } @else if (selectedBookingHistoryError) {
                <p class="history-error">{{ selectedBookingHistoryError }}</p>
              } @else if (selectedBookingHistory.length) {
                <ol class="booking-history-list">
                  @for (item of selectedBookingHistory; track item.id) {
                    <li>
                      <div>
                        <strong>{{ label(item.actionType) }}</strong>
                        <span>{{ formatDateTime(item.modifiedOnUtc) }}</span>
                      </div>
                      <p>{{ bookingHistorySummary(item) }}</p>
                      <small>
                        {{ item.reason || t('frontOffice.bookingPlanner.noReasonRecorded', 'No reason recorded') }}
                        @if (item.modifiedByName) {
                          <span>by {{ item.modifiedByName }}</span>
                        }
                      </small>
                    </li>
                  }
                </ol>
              } @else {
                <p class="history-empty">{{ t('frontOffice.bookingPlanner.noModificationHistory', 'No planner modifications recorded yet.') }}</p>
              }
            </dd>
          </div>
        </dl>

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

      </aside>
    }

    @if (cleaningAction) {
      <div class="drawer-backdrop" (click)="closeCleaningAction()"></div>
      <aside class="side-drawer quick-action-drawer cleaning-confirm-drawer" aria-live="polite" role="dialog" aria-modal="true">
        <div class="drawer-header">
          <div>
            <span>{{ t('frontOffice.bookingPlanner.housekeepingAction', 'Housekeeping action') }}</span>
            <h2>{{ t('frontOffice.bookingPlanner.sendRoomForCleaning', 'Send Room for Cleaning') }}</h2>
          </div>
          <button type="button" class="icon-btn" (click)="closeCleaningAction()" aria-label="Close">x</button>
        </div>

        <div class="drawer-actions quick-drawer-actions">
          <button type="button" class="primary-btn" (click)="applyCleaningAction()" [disabled]="workflowBusy || !canApplyCleaningAction()">
            {{ workflowBusy ? t('common.saving', 'Saving...') : t('frontOffice.bookingPlanner.sendToHousekeeping', 'Send to Housekeeping') }}
          </button>
          <button type="button" class="secondary-btn" (click)="closeCleaningAction()">{{ t('common.cancel', 'Cancel') }}</button>
        </div>

        <div class="quick-action-body cleaning-confirm-body">
          <div class="quick-action-summary cleaning-summary">
            <div>
              <span>{{ t('frontOffice.common.room', 'Room') }}</span>
              <strong>{{ cleaningAction.room.roomNumber }}</strong>
              <small>{{ cleaningAction.room.roomTypeName }}</small>
            </div>
            <div>
              <span>{{ t('frontOffice.common.currentStatus', 'Current') }}</span>
              <strong>{{ label(cleaningAction.room.housekeepingStatus) }}</strong>
              <small>{{ label(cleaningAction.room.maintenanceStatus) }}</small>
            </div>
            <div>
              <span>{{ t('frontOffice.common.newStatus', 'New') }}</span>
              <strong>{{ label(cleaningAction.targetHousekeepingStatus) }}</strong>
              <small>{{ t('frontOffice.bookingPlanner.housekeepingTaskWillBeCreated', 'Housekeeping task will be created') }}</small>
            </div>
          </div>

          <div class="cleaning-impact">
            <span>{{ t('frontOffice.bookingPlanner.cleaningImpactTitle', 'Impact') }}</span>
            <strong>{{ t('frontOffice.bookingPlanner.cleaningImpact', 'Room will move to In Cleaning and appear in the housekeeping work queue.') }}</strong>
          </div>

          <div class="quick-action-form">
            <label class="full">
              <span>{{ t('frontOffice.common.reason', 'Reason') }} <b>*</b></span>
              <textarea
                name="cleaningReason"
                rows="3"
                [(ngModel)]="cleaningAction.reason"
                [placeholder]="t('frontOffice.bookingPlanner.cleaningReasonPlaceholder', 'Example: Guest checked out; room requires cleaning')"
              ></textarea>
            </label>
          </div>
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

        <div class="drawer-actions">
          <button type="button" class="primary-btn" (click)="openDay(selectedDateSummary.businessDate)">{{ t('frontOffice.bookingPlanner.openDayView', 'Open Day View') }}</button>
        </div>

        <dl class="drawer-details">
          <div><dt>{{ t('frontOffice.common.arrivals', 'Arrivals') }}</dt><dd>{{ selectedDateSummary.arrivals }}</dd></div>
          <div><dt>{{ t('frontOffice.common.departures', 'Departures') }}</dt><dd>{{ selectedDateSummary.departures }}</dd></div>
          <div><dt>{{ t('frontOffice.common.inHouseGuests', 'In-house Guests') }}</dt><dd>{{ selectedDateSummary.inHouse }}</dd></div>
          <div><dt>{{ t('frontOffice.common.availableRooms', 'Available Rooms') }}</dt><dd>{{ selectedDateSummary.availableRooms }}</dd></div>
          <div><dt>{{ t('frontOffice.common.blocked', 'Blocked Rooms') }}</dt><dd>{{ blockedRoomsForDate(selectedDateSummary.businessDate) }}</dd></div>
          <div><dt>{{ t('frontOffice.common.occupancy', 'Occupancy') }}</dt><dd>{{ selectedDateSummary.occupancyPercentage | number: '1.0-1' }}%</dd></div>
          <div class="full"><dt>{{ t('frontOffice.common.revenue', 'Revenue') }}</dt><dd>{{ money(selectedDateSummary.revenue) }}</dd></div>
          @if (visibleOverlaysForDate(selectedDateSummary.businessDate).length) {
            <div class="full overlay-detail-list">
              <dt>{{ t('frontOffice.bookingPlanner.demandOverlays', 'Demand overlays') }}</dt>
              <dd>
                @for (overlay of visibleOverlaysForDate(selectedDateSummary.businessDate); track overlay.overlayId ?? overlay.overlayType + overlay.title + overlay.date + overlay.fromDate) {
                  <span class="overlay-detail-chip" [ngClass]="overlayBadgeClass(overlay)">
                    <strong>{{ overlay.title }}</strong>
                    <small>{{ overlayDetailText(overlay) }}</small>
                  </span>
                }
              </dd>
            </div>
          }
        </dl>

      </aside>
    }

    @if (monthGuestList) {
      <div class="drawer-backdrop" (click)="closeDrawers()"></div>
      <aside
        class="side-drawer month-guest-drawer"
        [ngClass]="monthGuestListToneClass()"
        aria-live="polite"
        role="dialog"
        aria-modal="true"
      >
        <div class="drawer-header">
          <div>
            <span>{{ monthGuestListTitle() }}</span>
            <h2>{{ formatDisplayDate(monthGuestList.date) }}</h2>
          </div>
          <button type="button" class="icon-btn" (click)="closeDrawers()" aria-label="Close">x</button>
        </div>

        <div class="drawer-actions">
          <button type="button" class="primary-btn" (click)="openDay(monthGuestList.date)">{{ t('frontOffice.bookingPlanner.openDayView', 'Open Day View') }}</button>
          <button type="button" class="secondary-btn" (click)="closeDrawers()">{{ t('common.close', 'Close') }}</button>
        </div>

        <div class="planner-drawer-body planner-drawer-body--month-guest">
          <div class="month-guest-summary">
            <div>
              <span>{{ t('frontOffice.common.guests', 'Guests') }}</span>
              <strong>{{ monthGuestList.bookings.length }}</strong>
            </div>
            <div>
              <span>{{ t('frontOffice.common.occupancy', 'Occupancy') }}</span>
              <strong>{{ (monthGuestList.summary?.occupancyPercentage ?? 0) | number: '1.0-1' }}%</strong>
            </div>
            <div>
              <span>{{ t('frontOffice.common.revenue', 'Revenue') }}</span>
              <strong>{{ money(monthGuestList.summary?.revenue) }}</strong>
            </div>
          </div>

          @if (monthGuestList.loading) {
            <div class="drawer-loading">
              <span></span>
              <strong>{{ t('common.loading', 'Loading...') }}</strong>
            </div>
          } @else if (monthGuestList.error) {
            <div class="planner-alert error">{{ monthGuestList.error }}</div>
          } @else if (!monthGuestList.bookings.length) {
            <div class="quiet-row">{{ monthGuestListEmptyText() }}</div>
          } @else {
            <div class="month-guest-list">
              @for (booking of monthGuestList.bookings; track booking.bookingId) {
                <button type="button" class="month-guest-card" (click)="openBookingDrawer(booking)">
                  <span class="guest-card-head">
                    <strong>{{ booking.guestName || '--' }}</strong>
                    <em>{{ booking.bookingNumber }}</em>
                  </span>
                  <span class="guest-card-meta">
                    <b>{{ booking.roomNumber || booking.roomTypeName }}</b>
                    <i>{{ booking.checkInDate }} - {{ booking.checkoutDate }}</i>
                  </span>
                  <span class="guest-card-status">
                    <span class="status-chip" [ngClass]="statusClass(booking.bookingStatus)">{{ label(booking.bookingStatus) }}</span>
                    <span class="status-chip" [ngClass]="statusClass(booking.paymentStatus)">{{ label(booking.paymentStatus) }}</span>
                  </span>
                  <span class="guest-card-foot">
                    <small>{{ t('frontOffice.common.mobile', 'Mobile') }}: {{ booking.mobileNumber || '--' }}</small>
                    <small>{{ t('frontOffice.common.balance', 'Balance') }}: {{ money(booking.balanceAmount) }}</small>
                  </span>
                </button>
              }
            </div>
          }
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

        <div class="drawer-actions quick-drawer-actions">
          <button type="button" class="secondary-btn" (click)="checkQuickActionAvailability()" [disabled]="workflowBusy">
            {{ workflowBusy ? 'Checking...' : 'Check Availability' }}
          </button>
          <button type="button" class="primary-btn" (click)="openFullQuickActionForm()">{{ quickActionPrimaryLabel() }}</button>
          <button type="button" class="secondary-btn" (click)="closeQuickAction()">Cancel</button>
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

        <div class="drawer-actions quick-drawer-actions">
          <button type="button" class="primary-btn" (click)="applyDirectAction()" [disabled]="workflowBusy || !canApplyDirectAction()">
            {{ workflowBusy ? 'Saving...' : directActionApplyLabel() }}
          </button>
          <button type="button" class="secondary-btn" (click)="closeDirectAction()">Cancel</button>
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
          @if (isEarlyCheckoutResizeDialog()) {
            <button type="button" class="primary-btn" [disabled]="workflowBusy" (click)="openEarlyCheckoutFromResize()">
              {{ t('frontOffice.bookingPlanner.openEarlyCheckout', 'Open Checkout') }}
            </button>
          } @else {
            <button type="button" class="primary-btn" [disabled]="workflowBusy || !workflowDialog.canApply || !workflowDialog.reason.trim()" (click)="applyWorkflowDialog()">
              {{ workflowBusy ? t('common.processing', 'Processing') : workflowDialog.applyLabel }}
            </button>
          }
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
  styleUrls: [
    './booking-planner-page.styles-1.css',
    './booking-planner-page.styles-2.css',
    './booking-planner-page.styles-3.css',
    './booking-planner-page.styles-4.css',
    './booking-planner-page.styles-5.css',
    './booking-planner-page.styles-6.css',
    './booking-planner-page.global-styles-1.css',
    './booking-planner-page.global-styles-2.css',
    './booking-planner-page.global-styles-3.css',
    './booking-planner-page.global-styles-4.css'
  ],
})
export class BookingPlannerPageComponent implements OnInit, OnDestroy {
  @ViewChild(CdkVirtualScrollViewport)
  private rackViewport?: CdkVirtualScrollViewport;

  @ViewChild('rackScroll')
  private rackScroll?: ElementRef<HTMLElement>;

  private readonly plannerService = inject(BookingPlannerService);
  private readonly demandCalendarService = inject(DemandCalendarService);
  private readonly auth = inject(AuthService);
  private readonly paymentService = inject(BookingPaymentService);
  private readonly rateInventoryService = inject(RateInventoryService);
  private readonly walkInService = inject(WalkInBookingService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly availabilitySearchService = inject(AvailabilitySearchService);
  private readonly sourceChannelService = inject(SourceChannelService);
  private readonly roomApiService = inject(RoomApiService);
  private readonly housekeepingService = inject(HousekeepingMaintenanceService);
  private readonly translationService = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);

  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private unregisterShellFilters: (() => void) | null = null;

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () =>
        buildFrontOfficeShellTabs({
          activeTab: 'planner',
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

  readonly viewOptions: PlannerViewOption[] = [
    { key: 'today', label: 'Today View' },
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

  readonly demandOverlayLegendItems: LegendItem[] = [
    { label: 'Holiday', className: 'overlay-holiday' },
    { label: 'Season', className: 'overlay-season' },
    { label: 'Event', className: 'overlay-event' },
    { label: 'Long Weekend', className: 'overlay-long-weekend' },
    { label: 'Weekend', className: 'overlay-weekend' },
  ];

  readonly overlayToggles: OverlayToggle[] = [
    { key: 'includeHolidays', label: 'Holidays' },
    { key: 'includeSeasons', label: 'Seasons' },
    { key: 'includeEvents', label: 'Events' },
    { key: 'includeWeekends', label: 'Weekends' },
    { key: 'includeLongWeekends', label: 'Long weekends' },
    { key: 'includeRateRules', label: 'Rate rules' },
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
  plannerOverlays: PlannerOverlay[] = [];
  plannerOverlayError = '';
  overlaySettings: PlannerOverlaySettings = {
    includeHolidays: true,
    includeSeasons: true,
    includeEvents: true,
    includeWeekends: true,
    includeLongWeekends: true,
    includeRateRules: false,
  };
  visibleDates: string[] = [];
  rackRows: RackRow[] = [];
  selectedBooking: BookingPlannerBooking | null = null;
  selectedBookingHistory: BookingPlannerModificationHistoryItem[] = [];
  selectedBookingHistoryLoading = false;
  selectedBookingHistoryError = '';
  selectedRoom: BookingPlannerRoomStatus | null = null;
  selectedDateSummary: BookingPlannerDailySummary | null = null;
  selectedPaymentSummary: PaymentSummary | null = null;
  paymentReceipt: PaymentReceipt | null = null;
  fullView = false;
  plannerMiniSummaryVisible = true;
  plannerMiniSummaryHasAnimated = false;
  plannerRibbonTab: PlannerRibbonTab = 'booking-planner';
  ribbonCollapsed = false;
  private plannerExitTarget: PlannerExitTarget = 'dashboard';
  rackTimelineDensity: RackTimelineDensity = 'standard';
  rackDateWidthMode: RackDateWidthMode = 'fit';
  hoveredRackDate = '';
  hoveredRackRoomId = '';
  private readonly collapsedRackGroups = new Set<string>();
  private overlayRefreshTimer: ReturnType<typeof window.setTimeout> | null = null;
  private plannerRefreshTimer: ReturnType<typeof window.setTimeout> | null = null;
  private summaryVisibilityTimer: ReturnType<typeof window.setTimeout> | null = null;
  private queuedPlannerLoad = false;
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
  cleaningAction: RackCleaningAction | null = null;
  monthGuestList: MonthGuestListDrawer | null = null;
  splitDialog: RackSplitDialog | null = null;
  mergeDialog: RackMergeDialog | null = null;
  highlightedBookingId = '';

  @HostBinding('class.planner-full-view-active')
  get plannerFullViewActive(): boolean {
    return this.fullView;
  }

  ngOnInit(): void {
    this.applyRouteFocus();
    this.applyRangeForView();
    this.registerShellFilters();
    this.loadLookups();
  }

  ngOnDestroy(): void {
    this.clearPendingOverlayRefresh();
    this.clearPendingPlannerRefresh();
    if (this.summaryVisibilityTimer !== null) {
      window.clearTimeout(this.summaryVisibilityTimer);
      this.summaryVisibilityTimer = null;
    }
    this.unregisterShellFilters?.();
  }

  t(key: string, fallback: string): string {
    return this.translationService.translateOrDefault(key, fallback);
  }

  plannerPurposeText(): string {
    return this.t('frontOffice.bookingPlanner.subtitle', 'Calendar, room rack, reservation timeline, and booking list for admin operations.');
  }

  private applyRouteFocus(): void {
    const params = this.route.snapshot.queryParamMap;
    this.highlightedBookingId = params.get('highlightBookingId') || '';
    this.plannerExitTarget = params.get('returnTo') === 'bookings' ? 'bookings' : 'dashboard';
    const hotelId = params.get('hotelId');
    const focusDate = params.get('date') || params.get('checkInDate');

    if (hotelId) {
      this.hotelId = hotelId;
    }

    if (focusDate) {
      this.selectedDate = focusDate;
      this.view = 'week';
    }
  }

  private apiMessage(error: unknown, fallback: string): string {
    const response = error as { error?: { message?: unknown; title?: unknown; errors?: Record<string, unknown> } };
    const errors = response.error?.errors
      ? Object.values(response.error.errors).flatMap(value => Array.isArray(value) ? value : [value]).filter(Boolean)
      : [];
    const firstError = errors.map(value => this.readableMessage(value)).find(Boolean);
    return firstError
      || this.readableMessage(response.error?.message)
      || this.readableMessage(response.error?.title)
      || fallback;
  }

  private readableMessage(value: unknown): string {
    if (typeof value === 'string') {
      return value;
    }

    if (typeof value === 'number' || typeof value === 'boolean') {
      return String(value);
    }

    if (value && typeof value === 'object') {
      const candidate = value as { message?: unknown; error?: unknown; description?: unknown; title?: unknown };
      return this.readableMessage(candidate.message)
        || this.readableMessage(candidate.error)
        || this.readableMessage(candidate.description)
        || this.readableMessage(candidate.title);
    }

    return '';
  }

  private closeNativeMenu(event: Event): void {
    const currentTarget = event.currentTarget as HTMLElement | null;
    currentTarget?.closest('details')?.removeAttribute('open');
  }

  private clearPendingOverlayRefresh(): void {
    if (!this.overlayRefreshTimer) {
      return;
    }

    window.clearTimeout(this.overlayRefreshTimer);
    this.overlayRefreshTimer = null;
  }

  private clearPendingPlannerRefresh(): void {
    if (!this.plannerRefreshTimer) {
      return;
    }

    window.clearTimeout(this.plannerRefreshTimer);
    this.plannerRefreshTimer = null;
  }

  private schedulePlannerRefresh(delayMs = 160): void {
    this.clearPendingOverlayRefresh();
    this.clearPendingPlannerRefresh();
    this.plannerRefreshTimer = window.setTimeout(() => {
      this.plannerRefreshTimer = null;
      this.load();
    }, delayMs);
  }

  private scheduleOverlayRefresh(): void {
    this.clearPendingOverlayRefresh();
    this.overlayRefreshTimer = window.setTimeout(() => {
      this.overlayRefreshTimer = null;
      this.schedulePlannerRefresh(0);
    }, 300);
  }

  switchView(view: BookingPlannerView): void {
    if (this.view === view) {
      return;
    }

    this.view = view;
    if (view === 'today') {
      this.selectedDate = this.toDateInput(new Date());
    }
    this.applyRangeForView();
    this.closeDrawers();
    this.registerShellFilters();
    this.schedulePlannerRefresh();
  }

  switchViewFromMenu(view: BookingPlannerView, event: Event): void {
    this.closeNativeMenu(event);
    this.switchView(view);
  }

  currentViewLabel(): string {
    return this.viewOptions.find(option => option.key === this.view)?.label ?? this.view;
  }

  selectedOverlayCount(): number {
    return this.overlayToggles.filter(toggle => this.overlaySettings[toggle.key]).length;
  }

  runNewMenuAction(action: RackQuickActionType, event?: Event): void {
    if (event) {
      this.closeNativeMenu(event);
    }

    if (action === 'walk-in') {
      this.goWalkInBooking();
      return;
    }

    this.goNewReservation();
  }

  dateChanged(): void {
    this.applyRangeForView();
    this.closeDrawers();
    this.registerShellFilters();
    this.schedulePlannerRefresh();
  }

  hotelChanged(hotelId: string): void {
    this.hotelId = hotelId;
    this.filters.roomTypeId = null;
    this.filters.floorId = null;
    this.loadHotelLookups();
    this.registerShellFilters();
    this.schedulePlannerRefresh();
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
    this.registerShellFilters();
    this.schedulePlannerRefresh();
  }

  overlaySettingsChanged(): void {
    if (!this.canViewPlannerOverlays()) {
      this.clearPendingOverlayRefresh();
      this.plannerOverlays = [];
      this.plannerOverlayError = '';
      return;
    }

    this.scheduleOverlayRefresh();
  }

  setOverlaySetting(key: keyof PlannerOverlaySettings, value: boolean): void {
    if (!this.canViewPlannerOverlays()) {
      this.clearPendingOverlayRefresh();
      this.plannerOverlays = [];
      this.plannerOverlayError = '';
      return;
    }

    if (this.overlaySettings[key] === value) {
      return;
    }

    this.overlaySettings = { ...this.overlaySettings, [key]: value };
    this.overlaySettingsChanged();
  }

  private registerShellFilters(): void {
    const config = this.bookingPlannerShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private bookingPlannerShellFilterConfig(): ShellTopFilterConfig {
    const selectedHotel = this.hotelId || this.hotels[0]?.id || '';
    const selectedDate = this.selectedDate || this.toDateInput(new Date());

    return {
      screenId: 'booking-planner',
      title: this.t('frontOffice.bookingPlanner.filtersTitle', 'Booking Planner Filters'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          options: [
            { label: this.t('master.selectHotel', 'Select hotel'), value: '' },
            ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
          ],
          defaultValue: selectedHotel,
          countAsActive: false,
          width: 'lg',
        },
        {
          id: 'selectedDate',
          label: this.dateLabel(),
          type: 'date',
          defaultValue: selectedDate,
          countAsActive: false,
          width: 'sm',
        },
        {
          id: 'roomTypeId',
          label: this.t('master.roomType', 'Room Type'),
          type: 'select',
          options: this.lookupOptions(this.roomTypes),
        },
        {
          id: 'floorId',
          label: this.t('master.floor', 'Floor'),
          type: 'select',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            ...this.floors.map(floor => ({ label: floor.floorName || String(floor.id), value: String(floor.id) })),
          ],
        },
        {
          id: 'bookingStatus',
          label: this.t('frontOffice.common.bookingStatus', 'Booking Status'),
          type: 'select',
          options: this.statusOptions(this.bookingStatuses),
        },
        {
          id: 'paymentStatus',
          label: this.t('payment.status', 'Payment Status'),
          type: 'select',
          options: this.statusOptions(this.paymentStatuses),
        },
        {
          id: 'bookingSourceId',
          label: this.t('frontOffice.common.source', 'Source'),
          type: 'select',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            ...this.bookingSources.map(source => ({ label: source.bookingSourceName, value: String(source.id) })),
          ],
        },
        {
          id: 'search',
          label: this.t('common.search', 'Search'),
          type: 'search',
          placeholder: this.t('frontOffice.common.searchBookingGuestMobile', 'Booking, guest, mobile'),
          width: 'lg',
        },
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      hotelId: this.hotelId || this.hotels[0]?.id || '',
      selectedDate: this.selectedDate || this.toDateInput(new Date()),
      roomTypeId: this.filters.roomTypeId ?? '',
      floorId: this.filters.floorId ? String(this.filters.floorId) : '',
      bookingStatus: this.filters.bookingStatus ?? '',
      paymentStatus: this.filters.paymentStatus ?? '',
      bookingSourceId: this.filters.bookingSourceId ? String(this.filters.bookingSourceId) : '',
      search: this.filters.search ?? '',
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const nextHotelId = values['hotelId'] || this.hotelId || this.hotels[0]?.id || '';
    const hotelChanged = nextHotelId !== this.hotelId;

    this.hotelId = nextHotelId;
    this.selectedDate = values['selectedDate'] || this.selectedDate || this.toDateInput(new Date());
    this.filters = {
      roomTypeId: values['roomTypeId'] || null,
      floorId: values['floorId'] ? Number(values['floorId']) : null,
      bookingStatus: values['bookingStatus'] || null,
      paymentStatus: values['paymentStatus'] || null,
      bookingSourceId: values['bookingSourceId'] ? Number(values['bookingSourceId']) : null,
      search: values['search']?.trim() || null,
    };

    if (hotelChanged) {
      this.filters.roomTypeId = null;
      this.filters.floorId = null;
      this.loadHotelLookups();
    }

    this.applyRangeForView();
    this.closeDrawers();
    this.registerShellFilters();
    this.schedulePlannerRefresh();
  }

  private lookupOptions(items: RateInventoryLookup[]): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...items.map(item => ({ label: item.name, value: item.id })),
    ];
  }

  private statusOptions(items: readonly string[]): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...items.map(item => ({ label: this.label(item), value: item })),
    ];
  }

  load(): void {
    this.clearPendingOverlayRefresh();
    this.clearPendingPlannerRefresh();

    if (this.loading) {
      this.queuedPlannerLoad = true;
      return;
    }

    if (!this.hotelId) {
      this.queuedPlannerLoad = false;
      this.response = this.emptyPlannerResponse();
      this.daySummary = null;
      this.plannerOverlays = [];
      this.plannerOverlayError = '';
      this.rackRows = [];
      return;
    }

    this.applyRangeForView();
    this.errorMessage = '';
    this.plannerOverlayError = '';
    this.loading = true;
    const canViewPlannerOverlays = this.canViewPlannerOverlays();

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

    const overlays = canViewPlannerOverlays
      ? this.demandCalendarService.plannerOverlays(this.hotelId, {
          fromDate: this.fromDate,
          toDate: this.toDate,
          ...this.overlaySettings,
        }).pipe(catchError(error => {
          this.plannerOverlayError = this.apiMessage(error, this.t('frontOffice.bookingPlanner.overlayLoadFailed', 'Demand calendar overlays could not be loaded.'));
          return of({ hotelId: this.hotelId, fromDate: this.fromDate, toDate: this.toDate, overlays: [] as PlannerOverlay[] });
        }))
      : of({ hotelId: this.hotelId, fromDate: this.fromDate, toDate: this.toDate, overlays: [] as PlannerOverlay[] });

    forkJoin({
      planner: this.plannerService.planner(this.hotelId, query),
      day: this.isDayMode() ? this.plannerService.daySummary(this.hotelId, dayQuery) : of(null),
      overlays,
    })
      .pipe(finalize(() => {
        this.loading = false;
        if (this.queuedPlannerLoad) {
          this.queuedPlannerLoad = false;
          this.schedulePlannerRefresh(0);
        }
      }))
      .subscribe({
        next: result => {
          this.response = result.planner;
          this.daySummary = result.day;
          this.plannerOverlays = canViewPlannerOverlays ? result.overlays.overlays : [];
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
    return `${this.rackRoomColumnWidth() + this.visibleDates.length * this.rackDateColumnWidth()}px`;
  }

  rackDateColumnWidthCss(): string {
    return `${this.rackDateColumnWidth()}px`;
  }

  private isMobileViewport(): boolean {
    return typeof window !== 'undefined' &&
      typeof window.matchMedia === 'function' &&
      window.matchMedia('(max-width: 760px)').matches;
  }

  rackRowHeight(): number {
    if (this.view === 'room-rack') {
      if (this.rackTimelineDensity === 'compact') {
        return 42;
      }

      if (this.rackTimelineDensity === 'detailed') {
        return 56;
      }
    }

    return 48;
  }

  monthTitle(): string {
    const date = this.parseDateInput(this.selectedDate);
    return new Intl.DateTimeFormat('en-IN', { month: 'long', year: 'numeric' }).format(date);
  }

  private monthKey(date: string): string {
    const value = this.parseDateInput(date);
    return `${value.getFullYear()}-${value.getMonth()}`;
  }

  private monthBandLabel(date: string): string {
    return new Intl.DateTimeFormat('en-IN', { month: 'long', year: 'numeric' }).format(this.parseDateInput(date));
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

  currentBookingRecordForDayRoom(room: BookingPlannerRoomStatus): BookingPlannerBooking | null {
    return (room.currentBookingId
      ? this.response.bookings.find(booking => booking.bookingId === room.currentBookingId)
      : null) ?? this.currentBookingForRoom(room.roomId);
  }

  upcomingBookingRecordForDayRoom(room: BookingPlannerRoomStatus): BookingPlannerBooking | null {
    return (room.upcomingBookingId
      ? this.response.bookings.find(booking => booking.bookingId === room.upcomingBookingId)
      : null) ?? this.upcomingBookingRecordForRoom(room.roomId);
  }

  dayRoomAction(room: BookingPlannerRoomStatus): string {
    switch (this.dayRoomActionType(room)) {
      case 'checkout':
        return this.t('frontOffice.common.checkout', 'Checkout');
      case 'assign':
        return this.t('frontOffice.common.assign', 'Assign');
      case 'send-cleaning':
        return this.t('frontOffice.bookingPlanner.sendCleaning', 'Send Cleaning');
      default:
        return this.t('common.view', 'View');
    }
  }

  dayRoomActionType(room: BookingPlannerRoomStatus): DayRoomActionType {
    const occupancy = this.dayRoomOccupancy(room);
    if (occupancy === 'DueOut') return 'checkout';
    if (occupancy === 'DueIn') return 'assign';
    if (this.normalizedStatusKey(room.housekeepingStatus) === 'dirty') return 'send-cleaning';
    if (occupancy === 'Vacant' && room.canAssign) return 'assign';
    return 'view';
  }

  dayRoomActionClass(room: BookingPlannerRoomStatus): string {
    return `room-row-action-${this.dayRoomActionType(room)}`;
  }

  roomBedCode(room: BookingPlannerRoom): string {
    return (room.bedTypeCode || '').trim().toUpperCase();
  }

  compactRoomTypeName(roomTypeName: string): string {
    return (roomTypeName.trim().replace(/\s+Room$/i, '') || roomTypeName).toUpperCase();
  }

  roomIdentityLabel(room: BookingPlannerRoom): string {
    const bedCode = this.roomBedCode(room);
    const roomTypeName = this.compactRoomTypeName(room.roomTypeName);
    return bedCode
      ? `${room.roomNumber} ${roomTypeName} | ${bedCode}`
      : `${room.roomNumber} ${roomTypeName}`;
  }

  runDayRoomAction(room: BookingPlannerRoomStatus, event?: Event): void {
    event?.preventDefault();
    event?.stopPropagation();

    switch (this.dayRoomActionType(room)) {
      case 'checkout': {
        const booking = this.currentBookingRecordForDayRoom(room);
        if (booking) {
          this.checkout(booking);
          return;
        }
        this.openRoomDrawer(room);
        return;
      }
      case 'assign':
        this.assignDayRoom(room);
        return;
      case 'send-cleaning':
        this.openSendCleaning(room);
        return;
      default:
        this.openRoomDrawer(room);
    }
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

  roomReadinessClass(room: BookingPlannerRoom): string {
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

  roomReadinessLabel(room: BookingPlannerRoom): string {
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

  monthOccupancyWidth(summary: BookingPlannerDailySummary | null): string {
    const occupancy = Math.max(0, Math.min(100, summary?.occupancyPercentage ?? 0));
    return `${occupancy}%`;
  }

  monthCellTitle(date: string, summary: BookingPlannerDailySummary | null): string {
    if (!summary) {
      return this.formatDisplayDate(date);
    }

    return [
      this.formatDisplayDate(date),
      `${summary.totalBookings} ${this.t('frontOffice.common.bookingsLower', 'bookings')}`,
      `${summary.availableRooms} ${this.t('frontOffice.common.roomsAvailable', 'rooms available')}`,
      `${this.t('frontOffice.common.occupancyShort', 'Occ')} ${summary.occupancyPercentage.toFixed(1)}%`,
      this.money(summary.revenue),
    ].join(' | ');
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

  allRackGroupsExpanded(): boolean {
    const groups = this.rackRows.filter(row => row.kind === 'group');
    return groups.length > 0 && groups.every(row => !row.collapsed);
  }

  allRackGroupsCollapsed(): boolean {
    const groups = this.rackRows.filter(row => row.kind === 'group');
    return groups.length > 0 && groups.every(row => row.collapsed);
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

  setRackTimelineDensity(density: RackTimelineDensity): void {
    this.rackTimelineDensity = density;
    this.refreshRackViewportSize();
  }

  setRackDateWidthMode(mode: RackDateWidthMode): void {
    this.rackDateWidthMode = mode;
    this.refreshRackViewportSize();
    queueMicrotask(() => this.syncRackFixedColumn());
  }

  compactLegendCount(): string {
    const count = this.legendItems.length + this.roomStatusLegendItems.length + (this.canViewPlannerOverlays() ? this.demandOverlayLegendItems.length : 0);
    return `${count} ${this.t('frontOffice.common.items', 'items')}`;
  }

  showRackScrollHint(): boolean {
    return this.visibleDates.length > 10;
  }

  setRackHover(roomId: string, date: string): void {
    this.hoveredRackRoomId = roomId;
    this.hoveredRackDate = date;
  }

  clearRackHover(): void {
    this.hoveredRackRoomId = '';
    this.hoveredRackDate = '';
  }

  todayVisibleInRack(): boolean {
    return this.visibleDates.includes(this.toDateInput(new Date()));
  }

  scrollRackToToday(): void {
    const todayIndex = this.visibleDates.indexOf(this.toDateInput(new Date()));
    const scrollElement = this.rackScroll?.nativeElement;

    if (todayIndex < 0 || !scrollElement) {
      return;
    }

    const idealOffset = this.rackRoomColumnWidth() + todayIndex * this.rackDateColumnWidth() - Math.round(scrollElement.clientWidth * 0.32);
    scrollElement.scrollTo({ left: Math.max(0, idealOffset), behavior: 'smooth' });
  }

  syncRackFixedColumn(event?: Event): void {
    const scrollElement = (event?.currentTarget as HTMLElement | null) ?? this.rackScroll?.nativeElement;

    if (!scrollElement) {
      return;
    }

    scrollElement.style.setProperty('--rack-scroll-left', `${scrollElement.scrollLeft}px`);
  }

  timelineMonthSegments(): RackTimelineMonthSegment[] {
    if (!this.visibleDates.length) {
      return [];
    }

    const segments: RackTimelineMonthSegment[] = [];
    let startIndex = 0;
    let currentKey = this.monthKey(this.visibleDates[0]);

    for (let index = 1; index <= this.visibleDates.length; index += 1) {
      const date = this.visibleDates[index];
      const key = date ? this.monthKey(date) : '';

      if (key === currentKey) {
        continue;
      }

      const span = index - startIndex;
      const startColumn = startIndex + 2;
      segments.push({
        key: currentKey,
        label: this.monthBandLabel(this.visibleDates[startIndex]),
        dateCount: span,
        gridColumn: `${startColumn} / ${startColumn + span}`,
      });

      startIndex = index;
      currentKey = key;
    }

    return segments;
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
      const blockedRoomCount = rooms.filter(room => this.blocksForRoom(room.roomId).length > 0).length;
      const dirtyRoomCount = rooms.filter(room => this.normalizedStatusKey(room.housekeepingStatus) === 'dirty').length;
      const inCleaningRoomCount = rooms.filter(room => this.normalizedStatusKey(room.housekeepingStatus) === 'in-cleaning').length;
      const maintenanceRoomCount = rooms.filter(room => this.normalizedStatusKey(room.maintenanceStatus) !== 'none').length;
      const stats: RackGroupStats = {
        rooms: rooms.length,
        bookings: bookingCount,
        blockedRooms: blockedRoomCount,
        dirtyRooms: dirtyRoomCount,
        inCleaningRooms: inCleaningRoomCount,
        maintenanceRooms: maintenanceRoomCount,
      };
      const metaParts = [
        `${rooms.length} ${this.t('frontOffice.common.roomsLower', 'rooms')}`,
        bookingCount ? `${bookingCount} ${this.t('frontOffice.common.bookings', 'bookings')}` : '',
        blockedRoomCount ? `${blockedRoomCount} ${this.t('frontOffice.common.blocked', 'blocked')}` : '',
      ].filter(Boolean);
      const collapsed = this.collapsedRackGroups.has(groupKey);

      rows.push({
        kind: 'group',
        key: `group:${groupKey}`,
        groupKey,
        label: `${floorName} / ${roomTypeName}`,
        meta: metaParts.join(' | '),
        stats,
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
    this.refreshRackViewportSize();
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
    this.cleaningAction = null;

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
    this.cleaningAction = null;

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
    void this.router.navigate([route], {
      queryParams,
      state: action.type === 'walk-in'
        ? {
            walkInTransition: 'drop-forward',
            walkInReturnTarget: {
              route: '/admin/front-office/bookings/planner',
              queryParams: this.plannerRouteQueryParams(action.checkInDate),
            },
          }
        : {
            reservationTransition: 'slide-forward',
            reservationReturnTarget: {
              route: '/admin/front-office/bookings/planner',
              queryParams: this.plannerRouteQueryParams(action.checkInDate),
            },
          },
    });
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

  openSendCleaning(room: BookingPlannerRoomStatus): void {
    this.closeContextMenu();
    this.closeQuickAction();
    this.selectedBooking = null;
    this.selectedRoom = null;
    this.selectedDateSummary = null;
    this.directAction = null;
    this.cleaningAction = {
      room,
      reason: this.t('frontOffice.bookingPlanner.defaultCleaningReason', 'Cleaning requested from planner'),
      targetHousekeepingStatus: 'InCleaning',
      taskType: 'ManualCleaning',
      priority: 'Normal',
    };
  }

  closeCleaningAction(): void {
    this.cleaningAction = null;
  }

  canApplyCleaningAction(): boolean {
    return !!this.hotelId && !!this.cleaningAction?.reason.trim();
  }

  applyCleaningAction(): void {
    const action = this.cleaningAction;
    if (!action || !this.canApplyCleaningAction()) {
      return;
    }

    const reason = action.reason.trim();
    this.workflowBusy = true;
    this.errorMessage = '';

    this.housekeepingService.createTask({
      hotelId: this.hotelId,
      roomId: action.room.roomId,
      taskType: action.taskType,
      priority: action.priority,
      scheduledDate: this.selectedDate,
      remarks: reason,
      taskStatus: 'Pending',
    })
      .pipe(
        switchMap(result => {
          const taskId = result.data?.id;
          if (!taskId) {
            throw new Error(this.t('frontOffice.bookingPlanner.cleaningTaskMissing', 'Housekeeping task was created, but the task id was not returned.'));
          }

          return this.housekeepingService.startTask(taskId, { remarks: reason });
        }),
        finalize(() => (this.workflowBusy = false))
      )
      .subscribe({
        next: () => {
          this.cleaningAction = null;
          this.load();
        },
        error: error => this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.cleaningSaveFailed', 'Unable to send room to housekeeping from planner.')),
      });
  }

  assignDayRoom(room: BookingPlannerRoomStatus): void {
    const dueInBooking = this.upcomingBookingRecordForDayRoom(room);
    if (dueInBooking) {
      this.openBookingDrawer(dueInBooking);
      return;
    }

    if (room.canAssign && !this.isCellBusy(room.roomId, this.selectedDate)) {
      this.openQuickActionFromCell(room, this.selectedDate, 'reservation');
      return;
    }

    this.openRoomDrawer(room);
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
    this.cleaningAction = null;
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

  isEarlyCheckoutResizeDialog(): boolean {
    const dialog = this.workflowDialog;
    if (!dialog || dialog.type !== 'resize' || !dialog.booking || !this.isCheckedInStatus(dialog.booking.bookingStatus)) {
      return false;
    }

    return dialog.errors.some(error => error.toLowerCase().includes('early checkout'));
  }

  openEarlyCheckoutFromResize(): void {
    const booking = this.workflowDialog?.booking;
    if (!booking) {
      return;
    }

    this.workflowDialog = null;
    this.checkout(booking);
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

  isHighlightedBooking(booking: BookingPlannerBooking): boolean {
    return !!this.highlightedBookingId && booking.bookingId === this.highlightedBookingId;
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

  private rackRoomColumnWidth(): number {
    return this.isMobileViewport() ? 184 : 208;
  }

  private rackDateColumnWidth(): number {
    if (this.isMobileViewport()) {
      return 104;
    }

    if (this.view === 'room-rack') {
      if (this.rackDateWidthMode === 'comfortable') {
        return 100;
      }

      if (this.rackDateWidthMode === 'wide') {
        return 140;
      }
    }

    if (this.view === 'room-rack') {
      if (this.rackTimelineDensity === 'compact') {
        return 68;
      }

      if (this.rackTimelineDensity === 'detailed') {
        return 108;
      }
    }

    return 82;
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
    this.monthGuestList = null;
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

  openMonthGuestList(event: Event, date: string, type: MonthGuestListType): void {
    event.stopPropagation();

    if (!this.hotelId) {
      return;
    }

    this.selectedBooking = null;
    this.selectedRoom = null;
    this.selectedDateSummary = null;
    this.directAction = null;
    this.quickAction = null;
    this.cleaningAction = null;
    this.monthGuestList = {
      type,
      date,
      loading: true,
      summary: null,
      bookings: [],
      error: '',
    };

    this.plannerService.daySummary(this.hotelId, {
      date,
      fromDate: date,
      toDate: date,
      view: 'day',
      roomTypeId: this.filters.roomTypeId,
      floorId: this.filters.floorId,
      bookingStatus: this.filters.bookingStatus,
      paymentStatus: this.filters.paymentStatus,
      bookingSourceId: this.filters.bookingSourceId,
      search: this.filters.search,
    }).subscribe({
      next: result => {
        if (!this.monthGuestList || this.monthGuestList.date !== date || this.monthGuestList.type !== type) {
          return;
        }

        this.monthGuestList = {
          ...this.monthGuestList,
          loading: false,
          summary: result.summary,
          bookings: this.monthGuestBookingsFromSummary(result, type),
          error: '',
        };
      },
      error: error => {
        if (!this.monthGuestList || this.monthGuestList.date !== date || this.monthGuestList.type !== type) {
          return;
        }

        this.monthGuestList = {
          ...this.monthGuestList,
          loading: false,
          error: this.apiMessage(error, this.t('frontOffice.bookingPlanner.guestListLoadFailed', 'Unable to load guest details.')),
        };
      },
    });
  }

  monthGuestListTitle(): string {
    if (!this.monthGuestList) {
      return '';
    }

    if (this.monthGuestList.type === 'arrivals') {
      return this.t('frontOffice.common.arrivals', 'Arrivals');
    }

    if (this.monthGuestList.type === 'departures') {
      return this.t('frontOffice.common.departures', 'Departures');
    }

    return this.t('frontOffice.common.inHouseGuests', 'In-house Guests');
  }

  monthGuestListEmptyText(): string {
    if (!this.monthGuestList) {
      return '';
    }

    if (this.monthGuestList.type === 'arrivals') {
      return this.t('frontOffice.bookingPlanner.noArrivalsForDate', 'No arrivals for this date.');
    }

    if (this.monthGuestList.type === 'departures') {
      return this.t('frontOffice.bookingPlanner.noDeparturesForDate', 'No departures for this date.');
    }

    return this.t('frontOffice.bookingPlanner.noInHouseForDate', 'No in-house guests for this date.');
  }

  monthGuestListToneClass(): string {
    if (!this.monthGuestList) {
      return '';
    }

    return `month-guest-${this.monthGuestList.type}`;
  }

  private monthGuestBookingsFromSummary(summary: BookingPlannerDaySummaryResponse, type: MonthGuestListType): BookingPlannerBooking[] {
    if (type === 'arrivals') {
      return summary.arrivals.filter(booking => this.isPendingArrivalStatus(booking.bookingStatus));
    }

    if (type === 'departures') {
      return summary.departures.filter(booking => this.isCheckedInStatus(booking.bookingStatus));
    }

    return summary.inHouseGuests.filter(booking => this.isCheckedInStatus(booking.bookingStatus));
  }

  openBookingDrawer(booking: BookingPlannerBooking): void {
    this.selectedRoom = null;
    this.selectedDateSummary = null;
    this.directAction = null;
    this.monthGuestList = null;
    this.selectedBooking = booking;
    this.loadSelectedBookingHistory(booking.bookingId);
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
          this.monthGuestList = null;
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
          this.loadSelectedBookingHistory(quickView.bookingId);
        },
        error: error => {
          this.errorMessage = this.apiMessage(error, this.t('frontOffice.bookingPlanner.quickViewFailed', 'Unable to open booking quick view.'));
        },
      });
  }

  private loadSelectedBookingHistory(bookingId: string): void {
    this.selectedBookingHistory = [];
    this.selectedBookingHistoryError = '';
    this.selectedBookingHistoryLoading = true;

    this.plannerService.modificationHistory(bookingId, this.hotelId || null)
      .pipe(finalize(() => {
        if (this.selectedBooking?.bookingId === bookingId) {
          this.selectedBookingHistoryLoading = false;
        }
      }))
      .subscribe({
        next: history => {
          if (this.selectedBooking?.bookingId !== bookingId) {
            return;
          }

          this.selectedBookingHistory = Array.isArray(history) ? history : [];
        },
        error: error => {
          if (this.selectedBooking?.bookingId !== bookingId) {
            return;
          }

          this.selectedBookingHistoryError = this.apiMessage(error, this.t('frontOffice.bookingPlanner.modificationHistoryFailed', 'Unable to load modification history.'));
        },
      });
  }

  private resetSelectedBookingHistory(): void {
    this.selectedBookingHistory = [];
    this.selectedBookingHistoryLoading = false;
    this.selectedBookingHistoryError = '';
  }

  bookingHistorySummary(item: BookingPlannerModificationHistoryItem): string {
    const oldValue = this.parseHistoryJson(item.oldValueJson);
    const newValue = this.parseHistoryJson(item.newValueJson);
    const parts: string[] = [];
    const oldDates = this.historyDateRange(oldValue);
    const newDates = this.historyDateRange(newValue);
    if (oldDates || newDates) {
      parts.push(`${oldDates || '--'} -> ${newDates || '--'}`);
    }

    const oldAmount = this.historyNumber(oldValue, 'grandTotalAmount');
    const newAmount = this.historyNumber(newValue, 'grandTotalAmount');
    if (oldAmount !== null || newAmount !== null) {
      parts.push(`${oldAmount === null ? '--' : this.money(oldAmount)} -> ${newAmount === null ? '--' : this.money(newAmount)}`);
    }

    const paymentStatus = this.historyString(newValue, 'paymentStatus');
    if (paymentStatus) {
      parts.push(`${this.t('payment.status', 'Payment Status')}: ${this.label(paymentStatus)}`);
    }

    return parts.join(' | ') || this.t('frontOffice.bookingPlanner.changeDetailsRecorded', 'Change details recorded.');
  }

  formatDateTime(value: string | null | undefined): string {
    if (!value) {
      return '--';
    }

    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
      return value;
    }

    return date.toLocaleString('en-IN', {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    });
  }

  private parseHistoryJson(value: unknown): Record<string, unknown> | null {
    if (!value) {
      return null;
    }

    if (typeof value === 'object' && !Array.isArray(value)) {
      return value as Record<string, unknown>;
    }

    if (typeof value !== 'string') {
      return null;
    }

    try {
      const parsed = JSON.parse(value);
      return parsed && typeof parsed === 'object' && !Array.isArray(parsed) ? parsed as Record<string, unknown> : null;
    } catch {
      return null;
    }
  }

  private historyDateRange(value: Record<string, unknown> | null): string {
    const checkInDate = this.historyString(value, 'checkInDate');
    const checkoutDate = this.historyString(value, 'checkoutDate');
    return checkInDate && checkoutDate ? this.formatDateRange(checkInDate, checkoutDate) : '';
  }

  private historyString(value: Record<string, unknown> | null, key: string): string {
    const raw = value?.[key];
    return typeof raw === 'string' ? raw : '';
  }

  private historyNumber(value: Record<string, unknown> | null, key: string): number | null {
    const raw = value?.[key];
    if (typeof raw === 'number') {
      return raw;
    }

    if (typeof raw === 'string' && raw.trim()) {
      const parsed = Number(raw);
      return Number.isFinite(parsed) ? parsed : null;
    }

    return null;
  }

  openRoomDrawer(room: BookingPlannerRoom): void {
    this.selectedBooking = null;
    this.resetSelectedBookingHistory();
    this.selectedDateSummary = null;
    this.directAction = null;
    this.cleaningAction = null;
    this.monthGuestList = null;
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
    this.resetSelectedBookingHistory();
    this.selectedRoom = null;
    this.selectedDateSummary = null;
    this.quickAction = null;
    this.directAction = null;
    this.cleaningAction = null;
    this.monthGuestList = null;
  }

  viewBooking(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'view']);
  }

  viewBookingAudit(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'view'], { queryParams: { tab: 'audit' } });
  }

  editBooking(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'edit']);
  }

  focusBookingInPlanner(booking: BookingPlannerBooking): void {
    this.highlightedBookingId = booking.bookingId;
    this.selectedDate = booking.checkInDate || this.selectedDate;
    this.view = 'week';
    this.applyRangeForView();
    this.closeDrawers();
    this.registerShellFilters();
    this.schedulePlannerRefresh();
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

  openFolio(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/billing/folios', booking.bookingId]);
  }

  postCharge(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/billing/post-charges'], { queryParams: { bookingId: booking.bookingId } });
  }

  markNoShow(booking: BookingPlannerBooking): void {
    void this.router.navigate(['/admin/front-office/no-show-pending'], { queryParams: { bookingId: booking.bookingId } });
  }

  toggleFullView(): void {
    this.fullView = !this.fullView;
    this.refreshRackViewportSize();
  }

  togglePlannerMiniSummary(): void {
    this.plannerMiniSummaryHasAnimated = true;
    this.plannerMiniSummaryVisible = !this.plannerMiniSummaryVisible;
    this.refreshRackViewportSize();
    if (this.summaryVisibilityTimer !== null) {
      window.clearTimeout(this.summaryVisibilityTimer);
    }
    this.summaryVisibilityTimer = window.setTimeout(() => {
      this.rackViewport?.checkViewportSize();
      this.syncRackFixedColumn();
      this.summaryVisibilityTimer = null;
    }, 380);
  }

  @HostListener('document:keydown.escape')
  exitFullView(): void {
    if (this.fullView) {
      this.fullView = false;
      this.refreshRackViewportSize();
    }
  }

  @HostListener('document:click', ['$event'])
  closeFloatingDropdownsOnOutsideClick(event: MouseEvent): void {
    const target = event.target;
    if (!(target instanceof Node)) {
      return;
    }

    document
      .querySelectorAll<HTMLElement>('.planner-view-dropdown[open], .planner-new-dropdown[open], .overlay-filter-dropdown[open], .rack-title-legends[open]')
      .forEach(dropdown => {
        if (!dropdown.contains(target)) {
          dropdown.removeAttribute('open');
        }
      });
  }

  @HostListener('window:resize')
  onWindowResize(): void {
    this.refreshRackViewportSize();
  }

  private refreshRackViewportSize(): void {
    window.setTimeout(() => {
      this.rackViewport?.checkViewportSize();
      this.syncRackFixedColumn();
    }, 0);
    window.setTimeout(() => {
      this.rackViewport?.checkViewportSize();
      this.syncRackFixedColumn();
    }, 80);
  }

  goToday(): void {
    this.selectedDate = this.toDateInput(new Date());
    this.view = 'today';
    this.applyRangeForView();
    this.closeDrawers();
    this.registerShellFilters();
    this.schedulePlannerRefresh();
  }

  jumpToTodayInCurrentView(): void {
    this.selectedDate = this.toDateInput(new Date());
    this.applyRangeForView();
    this.closeDrawers();
    this.registerShellFilters();
    this.schedulePlannerRefresh();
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
    this.registerShellFilters();
    this.schedulePlannerRefresh();
  }

  goNewReservation(): void {
    this.openQuickActionFromDate(this.selectedDate, 'reservation');
  }

  goWalkInBooking(): void {
    this.openQuickActionFromDate(this.selectedDate, 'walk-in');
  }

  toggleRibbon(): void {
    this.ribbonCollapsed = !this.ribbonCollapsed;
  }

  selectPlannerRibbonTab(tab: PlannerRibbonTab): void {
    this.plannerRibbonTab = tab;
  }

  exitPlanner(): void {
    if (this.plannerExitTarget === 'bookings') {
      this.goBookings();
      return;
    }

    void this.router.navigate(['/admin/dashboard'], {
      queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
    });
  }

  isFrontOfficeTabActive(tab: 'bookings' | 'planner' | 'arrivals' | 'in-house' | 'departures' | 'room-assignment' | 'walk-in'): boolean {
    const url = this.router.url;
    if (tab === 'bookings') {
      return (url.includes('/front-office/bookings') && !url.includes('/front-office/bookings/planner'))
        || url.includes('/front-office/cancelled-bookings')
        || url.includes('/front-office/no-show-bookings');
    }
    if (tab === 'planner') return url.includes('/front-office/bookings/planner');
    if (tab === 'arrivals') return url.includes('/front-office/arrivals');
    if (tab === 'in-house') return url.includes('/front-office/in-house-guests');
    if (tab === 'departures') return url.includes('/front-office/departures');
    if (tab === 'room-assignment') return url.includes('/front-office/room-assignment');
    return url.includes('/front-office/walk-in');
  }

  goBookings(): void {
    void this.router.navigate(['/admin/front-office/bookings'], {
      queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
    });
  }

  goPlanner(): void {
    void this.router.navigate(['/admin/front-office/bookings/planner'], {
      queryParams: this.plannerRouteQueryParams(),
    });
  }

  goArrivals(): void {
    void this.router.navigate(['/admin/front-office/arrivals'], {
      queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
    });
  }

  goInHouse(): void {
    void this.router.navigate(['/admin/front-office/in-house-guests'], {
      queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
    });
  }

  goDepartures(): void {
    void this.router.navigate(['/admin/front-office/departures'], {
      queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
    });
  }

  goRoomAssignment(): void {
    void this.router.navigate(['/admin/front-office/room-assignment'], {
      queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
    });
  }

  goWalkIn(): void {
    void this.router.navigate(['/admin/front-office/walk-in'], {
      queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined,
      state: {
        walkInReturnTarget: {
          route: '/admin/front-office/bookings/planner',
          queryParams: this.plannerRouteQueryParams(),
        },
      },
    });
  }

  currentHotelName(): string {
    return this.hotels.find(hotel => hotel.id === this.hotelId)?.name ?? '--';
  }

  private plannerRouteQueryParams(date: string | null = this.selectedDate): Record<string, string> | undefined {
    const queryParams: Record<string, string> = {};

    if (this.hotelId) {
      queryParams['hotelId'] = this.hotelId;
    }
    if (date) {
      queryParams['date'] = date;
    }
    if (this.plannerExitTarget === 'bookings') {
      queryParams['returnTo'] = 'bookings';
    }

    return Object.keys(queryParams).length ? queryParams : undefined;
  }

  blockedRoomsForDate(date: string): number {
    return [...this.response.roomBlocks, ...this.response.maintenanceBlocks]
      .filter(block => this.isDateWithinStay(date, block.fromDate, block.toDate))
      .map(block => block.roomId)
      .filter((roomId, index, roomIds) => roomIds.indexOf(roomId) === index)
      .length;
  }

  visibleOverlaysForDate(date: string): PlannerOverlay[] {
    if (!this.canViewPlannerOverlays()) return [];

    return this.plannerOverlays
      .filter(overlay => this.overlayAppliesToDate(overlay, date) && this.overlayTypeEnabled(overlay))
      .sort((left, right) => (right.priority ?? 0) - (left.priority ?? 0) || left.title.localeCompare(right.title));
  }

  canViewPlannerOverlays(): boolean {
    return this.auth.hasAnyPermission(PLANNER_OVERLAY_VIEW_PERMISSION);
  }

  dateOverlayBadges(date: string): PlannerOverlay[] {
    return this.visibleOverlaysForDate(date).slice(0, 3);
  }

  primaryOverlayForDate(date: string): PlannerOverlay | null {
    return this.visibleOverlaysForDate(date)[0] ?? null;
  }

  primaryOverlayColor(date: string): string | null {
    return this.primaryOverlayForDate(date)?.displayColor || null;
  }

  dateOverlayTitle(date: string): string {
    const overlays = this.visibleOverlaysForDate(date);
    return overlays
      .map(overlay => [overlay.title, this.overlayDetailText(overlay)].filter(Boolean).join('\n'))
      .join('\n\n');
  }

  overlayBadgeText(overlay: PlannerOverlay): string {
    if (overlay.overlayType === 'Weekend') return 'Weekend';
    if (overlay.overlayType === 'LongWeekend') return 'Long Weekend';
    if (overlay.overlayType === 'Season') return overlay.seasonType ? this.label(overlay.seasonType) : 'Season';
    if (overlay.overlayType === 'Event') return overlay.holidayType ? this.label(overlay.holidayType) : 'Event';
    return overlay.holidayType ? this.label(overlay.holidayType) : 'Holiday';
  }

  overlayBadgeClass(overlay: PlannerOverlay): string {
    const type = overlay.overlayType;
    if (type === 'Season') return 'overlay-season';
    if (type === 'Event') return 'overlay-event';
    if (type === 'LongWeekend') return 'overlay-long-weekend';
    if (type === 'Weekend') return 'overlay-weekend';
    if (type === 'RateRule') return 'overlay-rate-rule';
    return 'overlay-holiday';
  }

  overlayDetailText(overlay: PlannerOverlay): string {
    return this.overlayDetailParts(overlay).join(' | ');
  }

  private overlayDetailParts(overlay: PlannerOverlay): string[] {
    return [
      this.overlayCategoryLabel(overlay),
      `${this.t('frontOffice.bookingPlanner.demand', 'Demand')}: ${this.label(overlay.demandLevel)}`,
      overlay.minimumStay ? `${this.t('frontOffice.bookingPlanner.minimumStay', 'Minimum stay')}: ${overlay.minimumStay}` : '',
      this.formatRateRuleSummary(overlay),
      this.overlayNote(overlay),
    ].filter(Boolean);
  }

  private overlayCategoryLabel(overlay: PlannerOverlay): string {
    if (overlay.seasonType) return this.label(overlay.seasonType);
    if (overlay.holidayType) return this.label(overlay.holidayType);
    if (overlay.overlayType === 'LongWeekend') return 'Long Weekend';
    return this.label(overlay.overlayType);
  }

  private formatRateRuleSummary(overlay: PlannerOverlay): string {
    const rawSummary = overlay.rateRuleSummary?.trim();
    if (!rawSummary) return '';

    const summaryParts = rawSummary
      .split(';')
      .map(part => part.trim().replace(/\.$/, ''))
      .filter(Boolean)
      .map(part => this.formatRateRulePart(part, overlay))
      .filter(Boolean);

    return summaryParts.length
      ? `${this.t('frontOffice.bookingPlanner.rateGuidance', 'Rate guidance')}: ${summaryParts.join('; ')}`
      : '';
  }

  private formatRateRulePart(part: string, overlay: PlannerOverlay): string {
    const normalized = part.toLowerCase();
    const adjustment = this.formatRateAdjustment(part);
    if (adjustment) return adjustment;
    if (normalized.startsWith('approval ')) {
      return `${this.t('frontOffice.bookingPlanner.approval', 'Approval')}: ${this.label(part.slice('approval '.length))}`;
    }
    if (normalized.startsWith('min stay')) {
      const value = Number(part.replace(/[^0-9]/g, ''));
      return overlay.minimumStay === value ? '' : this.label(part);
    }
    if (normalized.startsWith('max stay')) return this.label(part);
    if (normalized === 'stop sell') return 'Stop sell';
    if (normalized === 'cta') return 'CTA';
    if (normalized === 'ctd') return 'CTD';
    return part;
  }

  private formatRateAdjustment(value: string): string {
    const match = value.match(/^(PercentageIncrease|PercentageDecrease|FixedIncrease|FixedDecrease|OverrideRate|None)\s+(-?\d+(?:\.\d+)?)$/i);
    if (!match) return '';

    const amount = Number(match[2]);
    if (Number.isNaN(amount)) return value;

    const normalizedAmount = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 }).format(amount);
    switch (match[1].toLowerCase()) {
      case 'percentageincrease':
        return `+${normalizedAmount}%`;
      case 'percentagedecrease':
        return `-${normalizedAmount}%`;
      case 'fixedincrease':
        return `+${this.money(amount)}`;
      case 'fixeddecrease':
        return `-${this.money(amount)}`;
      case 'overriderate':
        return `${this.t('frontOffice.bookingPlanner.overrideRate', 'Override rate')}: ${this.money(amount)}`;
      case 'none':
        return this.t('frontOffice.bookingPlanner.noRateChange', 'No rate change');
      default:
        return value;
    }
  }

  private overlayNote(overlay: PlannerOverlay): string {
    const rawTooltip = overlay.tooltip?.trim();
    if (!rawTooltip) return '';

    const noteParts = rawTooltip
      .split('|')
      .map(part => part.trim())
      .filter(part => part && !this.isGeneratedOverlayTooltipPart(part, overlay));

    return noteParts.join(' | ');
  }

  private isGeneratedOverlayTooltipPart(part: string, overlay: PlannerOverlay): boolean {
    const normalized = part.toLowerCase();
    return normalized === overlay.title.toLowerCase()
      || normalized === overlay.overlayType.toLowerCase()
      || normalized.startsWith('type:')
      || normalized.startsWith('demand:');
  }

  private overlayAppliesToDate(overlay: PlannerOverlay, date: string): boolean {
    if (overlay.date) {
      return overlay.date === date;
    }

    if (overlay.fromDate && overlay.toDate) {
      return date >= overlay.fromDate && date < overlay.toDate;
    }

    return false;
  }

  private overlayTypeEnabled(overlay: PlannerOverlay): boolean {
    if (overlay.overlayType === 'Holiday') return this.overlaySettings.includeHolidays;
    if (overlay.overlayType === 'Season') return this.overlaySettings.includeSeasons;
    if (overlay.overlayType === 'Event') return this.overlaySettings.includeEvents;
    if (overlay.overlayType === 'Weekend') return this.overlaySettings.includeWeekends;
    if (overlay.overlayType === 'LongWeekend') return this.overlaySettings.includeLongWeekends;
    if (overlay.overlayType === 'RateRule') return this.overlaySettings.includeRateRules;
    return true;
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

  canOpenFolio(booking: BookingPlannerBooking): boolean {
    const status = (booking.bookingStatus ?? '').toLowerCase();
    return ['checkedin', 'checkedout'].includes(status);
  }

  canPostCharge(booking: BookingPlannerBooking): boolean {
    return this.isCheckedInStatus(booking.bookingStatus);
  }

  bookingListToneClass(booking: BookingPlannerBooking): string {
    const status = (booking.bookingStatus ?? '').toLowerCase();
    if (status === 'checkedin') return 'tone-checked-in';
    if (status === 'checkedout') return 'tone-checked-out';
    if (status === 'cancelled' || status === 'noshow') return 'tone-danger';
    if (booking.balanceAmount > 0) return 'tone-balance';
    if (this.isPendingArrivalStatus(booking.bookingStatus)) return 'tone-confirmed';
    return 'tone-default';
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

  roomStatusBadgeLabel(kind: 'housekeeping' | 'maintenance', value: string | null | undefined): string {
    const normalized = this.normalizedStatusKey(value);
    if (kind === 'maintenance' && normalized === 'none') {
      return this.t('frontOffice.bookingPlanner.noMaintenanceShort', 'No Maint.');
    }

    return this.label(value);
  }

  roomStatusTooltip(kind: 'housekeeping' | 'maintenance', value: string | null | undefined): string {
    const prefix = kind === 'housekeeping'
      ? this.t('frontOffice.bookingPlanner.housekeepingStatus', 'Housekeeping')
      : this.t('frontOffice.bookingPlanner.maintenanceStatus', 'Maintenance');
    return `${prefix}: ${this.label(value)}`;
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

  isWeekend(date: string): boolean {
    const day = this.parseDateInput(date).getDay();
    return day === 0 || day === 6;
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
        }

        if (this.hotelId) {
          this.loadHotelLookups();
          this.load();
        }

        this.registerShellFilters();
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
      this.registerShellFilters();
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
