import { CommonModule } from '@angular/common';
import { CdkVirtualScrollViewport, ScrollingModule } from '@angular/cdk/scrolling';
import { Component, ElementRef, HostBinding, HostListener, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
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
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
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
  imports: [CommonModule, FormsModule, ScrollingModule, CollectPaymentDialogComponent, PaymentReceiptDialogComponent, PmsScreenLoaderComponent],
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
      <nav class="front-office-tab-strip" [attr.aria-label]="t('frontOffice.bookingList.frontOfficeScreens', 'Front office screens')">
        <button type="button" [class.active]="plannerRibbonTab === 'front-office'" (click)="selectPlannerRibbonTab('front-office')">{{ t('nav.front-office', 'Front Office') }}</button>
        <button type="button" [class.active]="plannerRibbonTab === 'booking-planner'" (click)="selectPlannerRibbonTab('booking-planner')">{{ t('frontOffice.bookingPlanner.title', 'Booking Planner') }}</button>
      </nav>

      <section
        id="booking-planner-ribbon"
        class="booking-ribbon booking-planner-ribbon pms-command-ribbon"
        [class.booking-ribbon--collapsed]="ribbonCollapsed"
        [attr.aria-label]="t('frontOffice.bookingPlanner.ribbonCommands', 'Booking planner commands')"
      >
        <section class="ribbon-inner">
          @if (plannerRibbonTab === 'front-office') {
            <section class="ribbon-group ribbon-group-front-office">
              <button
                type="button"
                class="ribbon-command ribbon-command--secondary"
                [attr.aria-label]="t('common.exit', 'Exit')"
                [attr.title]="ribbonCollapsed ? t('common.exit', 'Exit') : null"
                (click)="exitPlanner()"
              >
                <span class="ribbon-icon ribbon-icon-open" aria-hidden="true">
                  <img src="/assets/hotelerp/shell%20tabs%20icon/close.svg" alt="" />
                </span>
                <span class="ribbon-label">{{ t('common.exit', 'Exit') }}</span>
              </button>
              <span class="ribbon-group-title">{{ t('nav.front-office', 'Front Office') }}</span>
            </section>
          } @else {
            <section class="ribbon-group ribbon-group-navigation">
              <button
                type="button"
                class="ribbon-command ribbon-command--primary ribbon-command-today"
                [attr.aria-label]="t('frontOffice.bookingPlanner.today', 'Today')"
                [attr.title]="ribbonCollapsed ? t('frontOffice.bookingPlanner.today', 'Today') : null"
                (click)="jumpToTodayInCurrentView()"
              >
                <span class="ribbon-icon ribbon-icon-calendar" aria-hidden="true">
                  <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/today.svg" alt="" />
                </span>
                <span class="ribbon-label">{{ t('frontOffice.bookingPlanner.today', 'Today') }}</span>
              </button>
              <button
                type="button"
                class="ribbon-command ribbon-command--secondary"
                (click)="movePeriod(-1)"
                [attr.aria-label]="t('common.previous', 'Previous')"
                [attr.title]="ribbonCollapsed ? t('common.previous', 'Previous') : null"
              >
                <span class="ribbon-icon ribbon-icon-nav" aria-hidden="true">
                  <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/left_arrow.svg" alt="" />
                </span>
                <span class="ribbon-label">{{ t('common.previous', 'Previous') }}</span>
              </button>
              <button
                type="button"
                class="ribbon-command ribbon-command--secondary"
                (click)="movePeriod(1)"
                [attr.aria-label]="t('common.next', 'Next')"
                [attr.title]="ribbonCollapsed ? t('common.next', 'Next') : null"
              >
                <span class="ribbon-icon ribbon-icon-nav" aria-hidden="true">
                  <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/right_arrow.svg" alt="" />
                </span>
                <span class="ribbon-label">{{ t('common.next', 'Next') }}</span>
              </button>
              <div class="ribbon-date-window" aria-live="polite">
                <span>{{ t('frontOffice.bookingPlanner.dateNavigation', 'Date navigation') }}</span>
                <strong>{{ formatDisplayDate(fromDate) }} - {{ formatDisplayDate(toDate) }}</strong>
              </div>
              <span class="ribbon-group-title">{{ t('frontOffice.bookingPlanner.navigation', 'Navigation') }}</span>
            </section>

            <section class="ribbon-group ribbon-group-view">
              <details class="planner-ribbon-dropdown view-switcher planner-view-dropdown" [attr.aria-label]="t('frontOffice.bookingPlanner.views', 'Planner views')">
                <summary
                  class="ribbon-command ribbon-command-wide ribbon-command--secondary planner-ribbon-command"
                  [attr.aria-label]="t('frontOffice.bookingPlanner.views', 'Planner views')"
                  [attr.title]="ribbonCollapsed ? t('frontOffice.bookingPlanner.views', 'Planner views') : null"
                >
                  <span class="ribbon-icon ribbon-icon-planner" aria-hidden="true">
                    <img src="/assets/hotelerp/shell%20tabs%20icon/calendar-planner.svg" alt="" />
                  </span>
                  <span class="ribbon-label">{{ currentViewLabel() }}</span>
                </summary>
                <div class="planner-dropdown-menu planner-view-menu" role="menu">
                  @for (option of viewOptions; track option.key) {
                    <button
                      type="button"
                      role="menuitem"
                      class="planner-dropdown-item"
                      [class.active]="view === option.key"
                      (click)="switchViewFromMenu(option.key, $event)"
                    >
                      <span class="menu-check" [class.visible]="view === option.key" aria-hidden="true"></span>
                      <span>{{ option.label }}</span>
                    </button>
                  }
                </div>
              </details>
              <button
                type="button"
                class="ribbon-command"
                [class.ribbon-command--primary]="fullView"
                [class.ribbon-command--secondary]="!fullView"
                [attr.aria-pressed]="fullView"
                [attr.aria-label]="fullView ? t('frontOffice.bookingPlanner.exitFullView', 'Exit Full View') : t('frontOffice.bookingPlanner.fullView', 'Full View')"
                [attr.title]="ribbonCollapsed ? (fullView ? t('frontOffice.bookingPlanner.exitFullView', 'Exit Full View') : t('frontOffice.bookingPlanner.fullView', 'Full View')) : null"
                (click)="toggleFullView()"
              >
                <span class="ribbon-icon ribbon-icon-open" aria-hidden="true">
                  <img [src]="fullView ? '/assets/hotelerp/shell%20tabs%20icon/planner-min.svg' : '/assets/hotelerp/shell%20tabs%20icon/planner-expand.svg'" alt="" />
                </span>
                <span class="ribbon-label">{{ fullView ? t('frontOffice.bookingPlanner.exitFullView', 'Exit Full View') : t('frontOffice.bookingPlanner.fullView', 'Full View') }}</span>
              </button>
              <button
                type="button"
                class="ribbon-command ribbon-command-wide"
                [class.ribbon-command--primary]="plannerMiniSummaryVisible"
                [class.ribbon-command--secondary]="!plannerMiniSummaryVisible"
                [attr.aria-pressed]="plannerMiniSummaryVisible"
                [attr.aria-label]="plannerMiniSummaryVisible ? t('frontOffice.bookingPlanner.hideSummary', 'Hide Summary') : t('frontOffice.bookingPlanner.viewSummary', 'View Summary')"
                [attr.title]="ribbonCollapsed ? (plannerMiniSummaryVisible ? t('frontOffice.bookingPlanner.hideSummary', 'Hide Summary') : t('frontOffice.bookingPlanner.viewSummary', 'View Summary')) : null"
                aria-controls="planner-mini-summary"
                (click)="togglePlannerMiniSummary()"
              >
                <span class="ribbon-icon ribbon-icon-summary" aria-hidden="true">
                  <img [src]="plannerMiniSummaryVisible ? '/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/hide.svg' : '/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/view.svg'" alt="" />
                </span>
                <span class="ribbon-label">{{ plannerMiniSummaryVisible ? t('frontOffice.bookingPlanner.hideSummary', 'Hide Summary') : t('frontOffice.bookingPlanner.viewSummary', 'View Summary') }}</span>
              </button>
              <span class="ribbon-group-title">{{ t('frontOffice.bookingPlanner.views', 'View') }}</span>
            </section>

            <section class="ribbon-group ribbon-group-create">
              <details class="planner-ribbon-dropdown planner-new-dropdown" [attr.aria-label]="t('frontOffice.bookingList.addBookingOptions', 'Add booking options')">
                <summary
                  class="ribbon-command ribbon-command--accent planner-ribbon-command"
                  [attr.aria-label]="t('common.add', 'Add')"
                  [attr.title]="ribbonCollapsed ? t('common.add', 'Add') : null"
                >
                  <span class="ribbon-icon ribbon-icon-add" aria-hidden="true">
                    <img src="/assets/hotelerp/shell%20tabs%20icon/add%281%29.svg" alt="" />
                  </span>
                  <span class="ribbon-label">{{ t('common.add', 'Add') }}</span>
                </summary>
                <div class="planner-dropdown-menu planner-new-menu" role="menu">
                  <button type="button" role="menuitem" class="planner-dropdown-item" (click)="runNewMenuAction('walk-in', $event)">
                    <span class="add-menu-option-icon" aria-hidden="true">
                      <img src="/assets/hotelerp/shell%20tabs%20icon/export.svg" alt="" />
                    </span>
                    <span>{{ t('frontOffice.common.walkInBooking', 'Walk-in Booking') }}</span>
                  </button>
                  <button type="button" role="menuitem" class="planner-dropdown-item" (click)="runNewMenuAction('reservation', $event)">
                    <span class="add-menu-option-icon" aria-hidden="true">
                      <img src="/assets/hotelerp/shell%20tabs%20icon/date-picker.svg" alt="" />
                    </span>
                    <span>{{ t('frontOffice.common.newReservation', 'New Reservation') }}</span>
                  </button>
                </div>
              </details>
              <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.booking', 'Booking') }}</span>
            </section>

            <section class="ribbon-group ribbon-group-tools">
              @if (canViewPlannerOverlays()) {
                <details class="planner-ribbon-dropdown overlay-toggle-bar overlay-filter-dropdown" [attr.aria-label]="t('frontOffice.bookingPlanner.overlays', 'Planner overlays')">
                  <summary
                    class="ribbon-command ribbon-command-wide ribbon-command--secondary planner-ribbon-command"
                    [attr.aria-label]="t('frontOffice.bookingPlanner.overlays', 'Planner overlays')"
                    [attr.title]="ribbonCollapsed ? t('frontOffice.bookingPlanner.overlays', 'Planner overlays') : null"
                  >
                    <span class="ribbon-icon ribbon-icon-filter" aria-hidden="true">
                      <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/holidays.svg" alt="" />
                    </span>
                    <span class="ribbon-label">{{ t('frontOffice.bookingPlanner.overlays', 'Overlays') }}</span>
                  </summary>
                  <div class="planner-dropdown-menu overlay-dropdown-menu" role="group">
                    @for (toggle of overlayToggles; track toggle.key) {
                      <label class="overlay-toggle">
                        <input
                          type="checkbox"
                          [name]="toggle.key"
                          [checked]="overlaySettings[toggle.key]"
                          (change)="setOverlaySetting(toggle.key, $any($event.target).checked)"
                        />
                        <span>{{ toggle.label }}</span>
                      </label>
                    }
                  </div>
                </details>
              }
              <button
                type="button"
                class="ribbon-command ribbon-command--secondary"
                [attr.aria-label]="t('frontOffice.common.refresh', 'Refresh')"
                [attr.title]="ribbonCollapsed ? t('frontOffice.common.refresh', 'Refresh') : null"
                (click)="load()"
                [disabled]="loading || !hotelId"
              >
                <span class="ribbon-icon ribbon-icon-refresh" aria-hidden="true">
                  <img src="/assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/refresh_data.svg" alt="" />
                </span>
                <span class="ribbon-label">{{ t('frontOffice.common.refresh', 'Refresh') }}</span>
              </button>
              <span class="ribbon-group-title">{{ t('frontOffice.bookingList.group.tools', 'Tools') }}</span>
            </section>
          }
        </section>

        <button
          type="button"
          class="ribbon-toggle"
          [class.ribbon-toggle--collapsed]="ribbonCollapsed"
          [attr.aria-expanded]="!ribbonCollapsed"
          aria-controls="booking-planner-ribbon"
          [attr.aria-label]="ribbonCollapsed ? t('frontOffice.bookingList.expandRibbon', 'Expand ribbon') : t('frontOffice.bookingList.collapseRibbon', 'Collapse ribbon')"
          [attr.title]="ribbonCollapsed ? t('frontOffice.bookingList.expandRibbon', 'Expand ribbon') : t('frontOffice.bookingList.collapseRibbon', 'Collapse ribbon')"
          (click)="toggleRibbon()"
        >
          <span></span>
        </button>
      </section>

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
                      <i [ngClass]="roomAvailabilityClass(room)" [attr.title]="roomAvailabilityLabel(room)"></i>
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
      --rack-room-column-width: 190px;
      --rack-date-column-width: 106px;
      --planner-row-gap: 8px;
      --planner-workspace-height-offset: 220px;
      --planner-workspace-height-offset-compact: 190px;
      --planner-summary-space-reclaim: 0px;
      --planner-blue: #1e5b8f;
      --planner-line: #d9e4ef;
      --planner-soft: #f7fafc;
      position: relative;
      display: grid;
      gap: var(--planner-row-gap);
      padding: 0 0 16px;
    }

    .planner-page--summary-hidden {
      --planner-summary-space-reclaim: 64px;
    }

    .planner-page.rack-density-compact {
      --rack-row-height: 48px;
      --rack-booking-bar-height: 28px;
      --rack-room-column-width: 208px;
      --rack-date-column-width: 82px;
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
      z-index: 7;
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
      border-bottom: 1px solid #bcc7cf;
      box-shadow: none;
      z-index: 12;
    }

    .booking-planner-ribbon:has(.planner-ribbon-dropdown[open]) {
      z-index: 760;
    }

    .ribbon-inner {
      display: flex;
      height: 100%;
      min-width: 0;
      overflow: visible;
      padding-right: 22px;
      scrollbar-width: thin;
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

    .ribbon-group-navigation {
      min-width: 330px;
      align-items: flex-start;
    }

    .ribbon-group-view {
      min-width: 208px;
    }

    .ribbon-group-create {
      min-width: 78px;
    }

    .ribbon-group-tools {
      min-width: 146px;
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

    .booking-ribbon--collapsed .ribbon-group-navigation,
    .booking-ribbon--collapsed .ribbon-group-view,
    .booking-ribbon--collapsed .ribbon-group-create,
    .booking-ribbon--collapsed .ribbon-group-tools {
      min-width: auto;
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
      transition:
        background 120ms ease,
        border-color 120ms ease,
        box-shadow 120ms ease,
        transform 120ms ease;
    }

    .planner-ribbon-command {
      list-style: none;
    }

    .planner-ribbon-command::-webkit-details-marker {
      display: none;
    }

    .ribbon-command-wide {
      width: 66px;
    }

    .ribbon-command-today {
      width: 64px;
      padding-inline: 4px;
    }

    .booking-ribbon--collapsed .ribbon-command {
      width: 46px;
      height: 44px;
      justify-content: center;
      padding: 0;
      overflow: visible;
    }

    .booking-ribbon--collapsed .ribbon-command-today {
      width: 54px;
    }

    .ribbon-command:hover:not(:disabled),
    .ribbon-command:focus-visible,
    .planner-ribbon-command:hover,
    .planner-ribbon-command:focus-visible {
      border-color: #c7dde9;
      background: linear-gradient(180deg, rgba(239, 247, 252, 0.98) 0%, rgba(225, 239, 248, 0.94) 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.92), 0 1px 3px rgba(15, 31, 51, 0.08);
      outline: none;
      transform: translateY(-1px);
    }

    .ribbon-icon {
      position: relative;
      display: block;
      width: 38px;
      height: 38px;
      margin-bottom: 2px;
      border: 1px solid #ccdbe4;
      border-radius: 8px;
      background: linear-gradient(180deg, #ffffff 0%, #f7fbfe 56%, #eaf3f8 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.95), 0 1px 2px rgba(15, 31, 51, 0.08);
      transition:
        border-color 120ms ease,
        background 120ms ease,
        box-shadow 120ms ease,
        transform 120ms ease;
    }

    .booking-ribbon--collapsed .ribbon-icon {
      margin: 0;
      width: 36px;
      height: 36px;
      transform: none;
    }

    .ribbon-icon-open,
    .ribbon-icon-planner,
    .ribbon-icon-add,
    .ribbon-icon-filter,
    .ribbon-icon-refresh,
    .ribbon-icon-summary,
    .ribbon-icon-calendar,
    .ribbon-icon-nav {
      display: grid;
      place-items: center;
      border: 1px solid #b8d6e5;
      border-radius: 3px;
      background: linear-gradient(180deg, #ffffff 0%, #f5fbfd 45%, #e6f5fb 100%);
      box-shadow: inset 0 1px 0 #fff, 0 1px 1px rgba(0, 0, 0, 0.08);
    }

    .ribbon-icon::before,
    .ribbon-icon::after {
      display: none !important;
      content: none !important;
    }

    .ribbon-icon img {
      position: relative;
      z-index: 1;
      width: 24px;
      height: 24px;
      display: block;
      transition: transform 120ms ease, filter 120ms ease;
    }

    .ribbon-command:disabled {
      opacity: 0.58;
      transform: none;
    }

    .ribbon-command:disabled .ribbon-icon {
      border-color: #dbe3e8;
      background: linear-gradient(180deg, #ffffff 0%, #f4f7f9 100%);
      filter: grayscale(0.18) saturate(0.35);
    }

    .ribbon-command:not(:disabled):hover .ribbon-icon,
    .ribbon-command:focus-visible .ribbon-icon,
    .planner-ribbon-command:hover .ribbon-icon,
    .planner-ribbon-command:focus-visible .ribbon-icon {
      border-color: #73b0d3;
      background: linear-gradient(180deg, #ffffff 0%, #f2fbff 34%, #d8edf9 100%);
      box-shadow:
        inset 0 1px 0 rgba(255, 255, 255, 0.98),
        0 0 0 1px rgba(104, 176, 218, 0.24),
        0 5px 12px rgba(8, 125, 184, 0.16);
      transform: translateY(-1px);
    }

    .ribbon-command:not(:disabled):hover .ribbon-icon img,
    .ribbon-command:focus-visible .ribbon-icon img,
    .planner-ribbon-command:hover .ribbon-icon img,
    .planner-ribbon-command:focus-visible .ribbon-icon img {
      filter: saturate(1.1) brightness(1.04) drop-shadow(0 1px 1px rgba(8, 125, 184, 0.24));
      transform: scale(1.04);
    }

    .ribbon-command--primary:not(:disabled):hover .ribbon-icon,
    .ribbon-command--primary:focus-visible .ribbon-icon {
      border-color: #66add5;
      background: linear-gradient(180deg, #ffffff 0%, #ecf8ff 32%, #cfe8f8 100%);
      box-shadow:
        inset 0 1px 0 rgba(255, 255, 255, 0.98),
        0 0 0 1px rgba(84, 158, 205, 0.28),
        0 6px 14px rgba(10, 122, 179, 0.18);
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

    .ribbon-label-meta {
      color: #6b8094;
      font-size: 9px;
      font-weight: 800;
      line-height: 1;
      text-align: center;
    }

    .booking-ribbon--collapsed .ribbon-label-meta {
      display: none;
    }

    .ribbon-date-window {
      display: grid;
      gap: 2px;
      min-width: 140px;
      padding: 7px 2px 0 4px;
      color: #23374b;
    }

    .ribbon-date-window span {
      color: #60758b;
      font-size: 10px;
      font-weight: 800;
      line-height: 1.1;
      text-transform: uppercase;
    }

    .ribbon-date-window strong {
      font-size: 11px;
      font-weight: 800;
      line-height: 1.25;
    }

    .booking-ribbon--collapsed .ribbon-date-window {
      display: none;
    }

    .planner-ribbon-dropdown {
      position: relative;
      display: inline-flex;
      min-width: 0;
    }

    .ribbon-group:has(.planner-ribbon-dropdown[open]) {
      z-index: 4;
    }

    .planner-ribbon-dropdown summary {
      list-style: none;
    }

    .planner-ribbon-dropdown summary::-webkit-details-marker {
      display: none;
    }

    .planner-ribbon-dropdown[open] > .planner-ribbon-command {
      border-color: #9fc6dc;
      background: linear-gradient(180deg, #f7fcff 0%, #e5f2f9 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.95);
    }

    .planner-ribbon-dropdown[open] {
      z-index: 8;
    }

    .planner-mini-summary,
    .planner-alert,
    .planner-workspace {
      margin-inline: 14px;
    }

    .page-header,
    .booking-calendar-filters,
    .planner-toolbar,
    .filters-panel,
    .planner-mini-summary,
    .summary-strip,
    .planner-workspace {
      border: 1px solid #d9e2ef;
      background: #ffffff;
      box-shadow: 0 10px 26px rgba(31, 45, 61, 0.05);
    }

    .page-header {
      display: grid;
      grid-template-columns: minmax(160px, 1fr) auto;
      grid-template-areas: 'title actions';
      align-items: center;
      gap: 10px;
      padding: 10px 14px;
      border-radius: 8px;
      border-left: 4px solid #1e5b8f;
    }

    .compact-chrome .page-header {
      align-items: center;
      padding: 6px 10px;
    }

    .compact-chrome .page-purpose {
      display: none;
    }

    .compact-chrome h1 {
      font-size: 1.26rem;
    }

    .header-planner-controls {
      grid-area: controls;
      display: grid;
      grid-template-columns: minmax(0, 1fr);
      align-items: center;
      justify-content: stretch;
      gap: 8px;
      min-width: 0;
    }

    .header-actions {
      grid-area: actions;
      justify-content: flex-end;
      flex-wrap: nowrap;
      min-width: 0;
    }

    .page-title-block {
      grid-area: title;
      display: grid;
      align-content: center;
      gap: 2px;
      min-width: 0;
    }

    .planner-title-tooltip {
      position: relative;
      display: block;
      width: fit-content;
      cursor: help;
      outline: none;
    }

    .planner-title-tooltip::after {
      content: attr(data-tooltip);
      position: absolute;
      left: 0;
      top: calc(100% + 8px);
      z-index: 45;
      width: max-content;
      max-width: 380px;
      padding: 8px 10px;
      border: 1px solid #cfe0f4;
      border-radius: 7px;
      color: #24435f;
      background: rgba(255, 255, 255, 0.98);
      box-shadow: 0 12px 28px rgba(15, 23, 42, 0.16);
      font-size: 0.76rem;
      font-weight: 800;
      line-height: 1.3;
      opacity: 0;
      pointer-events: none;
      transform: translateY(-4px);
      transition: opacity 0.14s ease, transform 0.14s ease;
      white-space: normal;
    }

    .planner-title-tooltip:hover::after,
    .planner-title-tooltip:focus-visible::after {
      opacity: 1;
      transform: translateY(0);
    }

    .planner-title-tooltip:focus-visible {
      border-radius: 5px;
      box-shadow: 0 0 0 3px rgba(30, 91, 143, 0.16);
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
      min-width: 170px;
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

    .planner-view-toolbar {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 10px;
      min-height: 48px;
      padding: 7px 10px;
      background: linear-gradient(180deg, #ffffff 0%, #f7fbff 100%);
    }

    .filters-panel {
      grid-template-columns: repeat(6, minmax(140px, 1fr)) auto;
    }

    label {
      display: grid;
      gap: 4px;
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

    .date-nav {
      justify-content: flex-start;
      min-width: 0;
    }

    .calendar-command-bar {
      display: inline-flex;
      align-items: center;
      gap: 5px;
      width: 100%;
    }

    .view-switcher,
    .planner-new-dropdown {
      position: relative;
      display: inline-flex;
      min-width: 0;
    }

    .view-switcher summary,
    .planner-new-dropdown summary {
      list-style: none;
    }

    .view-switcher summary::-webkit-details-marker,
    .planner-new-dropdown summary::-webkit-details-marker {
      display: none;
    }

    .view-option-marker {
      width: 6px;
      height: 6px;
      border-radius: 999px;
      background: #94a3b8;
      opacity: 0.55;
      transition: background-color 0.16s ease, box-shadow 0.16s ease, opacity 0.16s ease;
    }

    .date-nav .nav-command {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: 7px;
      min-height: 34px;
      border: 1px solid #d9e5f1;
      border-radius: 9px;
      padding: 0 12px;
      color: #203246;
      background: #ffffff;
      box-shadow: 0 7px 15px rgba(31, 45, 61, 0.05);
      white-space: nowrap;
    }

    .planner-dropdown-trigger {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: 8px;
      min-height: 34px;
      border: 1px solid #d9e5f1;
      border-radius: 9px;
      padding: 0 12px;
      color: #203246;
      background: #ffffff;
      box-shadow: 0 7px 15px rgba(31, 45, 61, 0.05);
      cursor: pointer;
      font-weight: 900;
      white-space: nowrap;
      user-select: none;
    }

    .view-dropdown-trigger {
      min-width: 142px;
      justify-content: space-between;
      background: #f8fbff;
    }

    .planner-new-trigger {
      min-width: 100px;
      border-color: #1e5b8f;
      color: #ffffff;
      background: #1e5b8f;
      box-shadow: 0 10px 20px rgba(30, 91, 143, 0.18);
    }

    .calendar-window-label {
      display: inline-flex;
      align-items: center;
      min-height: 34px;
      min-width: 190px;
      border-radius: 9px;
      padding: 0 12px;
      color: #172033;
      background: transparent;
      font-weight: 900;
      white-space: nowrap;
    }

    .dropdown-chevron,
    .planner-new-trigger svg,
    .calendar-refresh-btn svg,
    .date-nav .nav-command svg {
      width: 15px;
      height: 15px;
      flex: 0 0 auto;
      fill: none;
      stroke: currentColor;
      stroke-width: 2;
      stroke-linecap: round;
      stroke-linejoin: round;
    }

    .planner-dropdown-menu {
      position: absolute;
      top: calc(100% + 6px);
      z-index: 35;
      display: grid;
      gap: 4px;
      min-width: 190px;
      border: 1px solid #d5e4f2;
      border-radius: 10px;
      padding: 6px;
      background: #ffffff;
      box-shadow: 0 18px 42px rgba(15, 23, 42, 0.18);
    }

    .planner-view-menu {
      left: 0;
    }

    .planner-new-menu {
      right: 0;
      min-width: 230px;
    }

    .planner-dropdown-item {
      display: grid;
      grid-template-columns: auto minmax(0, 1fr);
      align-items: center;
      gap: 10px;
      min-height: 36px;
      border: 0;
      border-radius: 8px;
      padding: 0 10px;
      color: #243246;
      background: transparent;
      cursor: pointer;
      font-weight: 850;
      text-align: left;
      white-space: nowrap;
    }

    .planner-dropdown-item:hover,
    .planner-dropdown-item:focus-visible,
    .planner-dropdown-item.active {
      color: #0f5d95;
      background: #eef6ff;
      outline: none;
    }

    .menu-check {
      position: relative;
      width: 16px;
      height: 16px;
      border-radius: 4px;
    }

    .menu-check.visible::after {
      content: "";
      position: absolute;
      left: 4px;
      top: 1px;
      width: 5px;
      height: 10px;
      border-right: 2px solid #1e5b8f;
      border-bottom: 2px solid #1e5b8f;
      transform: rotate(45deg);
    }

    .menu-action-icon {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 20px;
      height: 20px;
      border-radius: 6px;
      color: #1e5b8f;
      background: #e8f3ff;
      font-size: 0.72rem;
      font-weight: 950;
    }

    .add-menu-option-icon {
      display: grid;
      width: 26px;
      height: 26px;
      flex: 0 0 26px;
      place-items: center;
      border: 1px solid #b8d6e5;
      border-radius: 3px;
      background: linear-gradient(180deg, #ffffff 0%, #eef8fc 100%);
      box-shadow: inset 0 1px 0 #fff, 0 1px 1px rgba(15, 31, 51, 0.12);
    }

    .add-menu-option-icon img {
      width: 20px;
      height: 20px;
      display: block;
    }

    .date-nav .nav-command:hover,
    .date-nav .nav-command:focus-visible,
    .planner-dropdown-trigger:hover,
    .planner-dropdown-trigger:focus-visible {
      color: #0f5d95;
      border-color: #bcd3e8;
      background: #f8fbff;
      outline: none;
      transform: translateY(-1px);
      box-shadow: 0 10px 20px rgba(30, 91, 143, 0.12);
    }

    .date-nav .nav-today {
      border-color: #c6d9eb;
      background: #f7fbff;
    }

    .date-nav .nav-step {
      padding-inline: 0;
    }

    .date-nav .nav-icon-only {
      width: 34px;
      min-width: 34px;
    }

    .date-nav .full-view-toggle.active {
      color: #ffffff;
      border-color: #1e5b8f;
      background: #1e5b8f;
      box-shadow: 0 10px 22px rgba(30, 91, 143, 0.18);
    }

    .planner-new-trigger:hover,
    .planner-new-trigger:focus-visible {
      color: #ffffff;
      border-color: #174f80;
      background: #174f80;
    }

    .search-field {
      grid-column: auto;
    }

    .booking-calendar-filters {
      position: relative;
      z-index: 9;
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      min-width: 0;
      padding: 7px 10px;
      border-radius: 8px;
      background: linear-gradient(180deg, #ffffff 0%, #f8fbff 100%);
    }

    .booking-calendar-filters .calendar-command-bar {
      flex: 1 1 auto;
      width: auto;
      min-width: 0;
    }

    .booking-calendar-filters .view-switcher {
      flex: 0 1 160px;
    }

    .booking-calendar-filters .planner-new-dropdown {
      flex: 0 0 auto;
    }

    .booking-calendar-filters .calendar-refresh-btn {
      flex: 0 0 auto;
    }

    .booking-calendar-filters .overlay-toggle-bar {
      flex: 0 0 auto;
      margin-left: auto;
    }

    .booking-calendar-filters .overlay-dropdown-menu {
      right: 0;
      left: auto;
    }

    .calendar-refresh-btn {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: 8px;
      min-height: 34px;
      border: 1px solid #bdd4e8;
      color: #174f80;
      background: #f7fbff;
      box-shadow: 0 7px 15px rgba(31, 45, 61, 0.05);
      font-weight: 900;
      white-space: nowrap;
    }

    .calendar-refresh-btn:not(:disabled):hover,
    .calendar-refresh-btn:not(:disabled):focus-visible {
      color: #ffffff;
      border-color: #1e5b8f;
      background: #1e5b8f;
      outline: none;
      transform: translateY(-1px);
      box-shadow: 0 10px 20px rgba(30, 91, 143, 0.16);
    }

    .planner-mini-summary {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(148px, 1fr));
      gap: 8px;
      position: sticky;
      top: 0;
      z-index: 6;
      max-height: 120px;
      padding: 8px;
      border-radius: 8px;
      background: linear-gradient(180deg, #ffffff 0%, #f8fbff 100%);
      overflow: hidden;
      clip-path: inset(0 0 0 0 round 8px);
      opacity: 1;
      transform: translateX(0);
      transform-origin: left center;
      animation: none;
      will-change: clip-path, max-height, opacity, transform;
      transition:
        max-height 360ms cubic-bezier(0.2, 0.9, 0.24, 1),
        padding 360ms cubic-bezier(0.2, 0.9, 0.24, 1),
        margin-bottom 360ms cubic-bezier(0.2, 0.9, 0.24, 1),
        clip-path 360ms cubic-bezier(0.2, 0.9, 0.24, 1),
        opacity 240ms ease,
        transform 360ms cubic-bezier(0.2, 0.9, 0.24, 1),
        border-color 200ms ease,
        box-shadow 200ms ease;
    }

    .compact-chrome .summary-strip {
      display: none;
    }

    .planner-page.full-view .planner-mini-summary {
      position: static;
      gap: 6px;
      padding: 6px;
    }

    .planner-mini-summary--hidden {
      max-height: 0;
      padding-top: 0;
      padding-bottom: 0;
      margin-bottom: calc(-1 * var(--planner-row-gap));
      border-color: transparent;
      box-shadow: none;
      clip-path: inset(0 100% 0 0 round 8px);
      opacity: 0;
      transform: translateX(20px);
      pointer-events: none;
    }

    .planner-mini-summary--animated:not(.planner-mini-summary--hidden) {
      animation: plannerMiniSummaryReveal 520ms cubic-bezier(0.22, 1, 0.36, 1) both;
    }

    .planner-mini-summary--animated.planner-mini-summary--hidden {
      animation: plannerMiniSummaryDismiss 420ms cubic-bezier(0.4, 0, 0.2, 1) both;
    }

    @keyframes plannerMiniSummaryReveal {
      0% {
        opacity: 0;
        transform: translateX(28px) scaleX(0.985);
      }
      58% {
        opacity: 1;
        transform: translateX(-8px) scaleX(1.008);
      }
      78% {
        transform: translateX(3px) scaleX(0.998);
      }
      100% {
        opacity: 1;
        transform: translateX(0) scaleX(1);
      }
    }

    @keyframes plannerMiniSummaryDismiss {
      0% {
        opacity: 1;
        transform: translateX(0) scaleX(1);
      }
      34% {
        opacity: 1;
        transform: translateX(-4px) scaleX(1.006);
      }
      100% {
        opacity: 0;
        transform: translateX(20px) scaleX(0.985);
      }
    }

    .planner-page.full-view .mini-kpi {
      min-height: 30px;
      padding: 5px 9px 5px 11px;
    }

    .compact-chrome .planner-toolbar,
    .compact-chrome .filters-panel {
      gap: 6px;
      padding: 6px 10px;
    }

    .mini-kpi {
      --kpi-accent: #1e5b8f;
      --kpi-soft: #e7f1fb;
      position: relative;
      display: grid;
      grid-template-columns: auto minmax(0, 1fr) auto;
      align-items: center;
      column-gap: 8px;
      min-height: 34px;
      overflow: hidden;
      border: 1px solid #d9e5f1;
      border-radius: 8px;
      padding: 6px 10px 6px 12px;
      color: #172033;
      background: #ffffff;
      box-shadow: 0 8px 18px rgba(31, 45, 61, 0.05), inset 0 1px 0 rgba(255, 255, 255, 0.9);
      white-space: nowrap;
    }

    .mini-kpi::before {
      content: '';
      position: absolute;
      inset: 0 auto 0 0;
      width: 4px;
      background: var(--kpi-accent);
    }

    .mini-kpi > i {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 20px;
      height: 20px;
      border-radius: 7px;
      background: var(--kpi-soft);
    }

    .mini-kpi > i::before {
      content: '';
      width: 8px;
      height: 8px;
      border-radius: 999px;
      background: var(--kpi-accent);
      box-shadow: 0 0 0 3px rgba(255, 255, 255, 0.72);
    }

    .mini-kpi > span {
      overflow: hidden;
      color: #64748b;
      font-size: 0.64rem;
      font-weight: 900;
      letter-spacing: 0.02em;
      text-overflow: ellipsis;
      text-transform: uppercase;
    }

    .mini-kpi > strong {
      color: #14243a;
      font-size: 0.9rem;
      font-weight: 950;
      line-height: 1;
    }

    .kpi-arrivals {
      --kpi-accent: #2563eb;
      --kpi-soft: #dbeafe;
    }

    .kpi-departures {
      --kpi-accent: #7c3aed;
      --kpi-soft: #ede9fe;
    }

    .kpi-in-house {
      --kpi-accent: #0f766e;
      --kpi-soft: #ccfbf1;
    }

    .kpi-available {
      --kpi-accent: #16a34a;
      --kpi-soft: #dcfce7;
    }

    .kpi-occupancy {
      --kpi-accent: #d97706;
      --kpi-soft: #fef3c7;
    }

    .kpi-revenue {
      --kpi-accent: #be123c;
      --kpi-soft: #ffe4e6;
    }

    .legend-item {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      min-height: 24px;
      border: 1px solid #dce7f3;
      border-radius: 999px;
      padding: 0 8px;
      color: #44536a;
      background: #ffffff;
      font-size: 0.7rem;
      font-weight: 850;
      white-space: nowrap;
    }

    .legend-item i {
      width: 9px;
      height: 9px;
      border-radius: 999px;
      border: 1px solid currentColor;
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
      gap: 3px;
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

    .planner-alert.warning {
      border: 1px solid #f8d99a;
      color: #92400e;
      background: #fff7df;
    }

    .planner-workspace {
      position: relative;
      display: grid;
      min-height: 0;
      height: calc(100vh - var(--planner-workspace-height-offset) + var(--planner-summary-space-reclaim));
      border-radius: 8px;
      overflow: hidden;
      transition: height 180ms ease;
    }

    .planner-workspace.list-view-workspace {
      grid-template-rows: minmax(0, 1fr);
    }

    .compact-chrome .planner-workspace {
      height: calc(100vh - var(--planner-workspace-height-offset-compact) + var(--planner-summary-space-reclaim));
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
      gap: 10px;
      padding: 10px;
      background: linear-gradient(180deg, #f8fbff 0%, #eef4f9 100%);
    }

    .day-column {
      --panel-accent: #1e5b8f;
      --panel-soft: #e7f1fb;
      display: grid;
      align-content: start;
      min-height: 340px;
      overflow: hidden;
      border: 1px solid #d9e5f1;
      border-radius: 10px;
      background: #ffffff;
      box-shadow: 0 14px 30px rgba(31, 45, 61, 0.07);
    }

    .day-column.wide {
      grid-column: 1 / -1;
      min-height: 220px;
    }

    .arrivals-panel {
      --panel-accent: #2563eb;
      --panel-soft: #dbeafe;
    }

    .departures-panel {
      --panel-accent: #7c3aed;
      --panel-soft: #ede9fe;
    }

    .in-house-panel {
      --panel-accent: #0f766e;
      --panel-soft: #ccfbf1;
    }

    .room-rack-panel {
      --panel-accent: #d97706;
      --panel-soft: #fef3c7;
    }

    .section-heading {
      position: relative;
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      min-height: 64px;
      padding: 12px 14px 12px 16px;
      border-bottom: 1px solid #e2e8f0;
      background:
        linear-gradient(90deg, color-mix(in srgb, var(--panel-soft) 78%, #ffffff 22%) 0%, #ffffff 72%),
        #ffffff;
    }

    .section-heading::before {
      content: '';
      position: absolute;
      inset: 12px auto 12px 0;
      width: 4px;
      border-radius: 0 999px 999px 0;
      background: var(--panel-accent);
    }

    .section-title {
      display: inline-flex;
      align-items: center;
      gap: 10px;
      min-width: 0;
    }

    .section-title > div {
      display: grid;
      gap: 2px;
      min-width: 0;
    }

    .section-title small {
      overflow: hidden;
      color: #66758a;
      font-size: 0.7rem;
      font-weight: 800;
      text-overflow: ellipsis;
      text-transform: uppercase;
      white-space: nowrap;
    }

    .section-icon {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 30px;
      height: 30px;
      border-radius: 9px;
      color: #ffffff;
      background: var(--panel-accent);
      box-shadow: 0 8px 16px color-mix(in srgb, var(--panel-accent) 24%, transparent);
      font-size: 0.76rem;
      font-weight: 950;
      line-height: 1;
    }

    .section-count {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-width: 34px;
      min-height: 28px;
      border: 1px solid color-mix(in srgb, var(--panel-accent) 24%, #ffffff 76%);
      border-radius: 999px;
      padding: 0 10px;
      color: var(--panel-accent);
      background: #ffffff;
      box-shadow: inset 0 0 0 3px var(--panel-soft);
      font-size: 0.92rem;
      font-weight: 950;
    }

    .rack-title-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      flex-wrap: wrap;
      padding: 9px 12px;
      border-bottom: 1px solid #e2e8f0;
      background: #ffffff;
    }

    .rack-title-row-with-legends {
      display: grid;
      grid-template-columns: minmax(150px, 0.5fr) minmax(360px, 2fr) auto;
      justify-content: stretch;
      gap: 6px;
      padding: 6px 10px;
    }

    .rack-title-main {
      display: grid;
      gap: 2px;
      min-width: 0;
    }

    .section-heading h2,
    .rack-title-row h2 {
      font-size: 0.92rem;
    }

    .rack-title-row > div:not(.rack-title-legends):not(.rack-title-tools) > span,
    .rack-title-main > span,
    .rack-counts span {
      color: #64748b;
      font-size: 0.7rem;
      font-weight: 700;
    }

    .rack-title-legends {
      position: relative;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: fit-content;
      min-width: 0;
      overflow: visible;
      justify-self: start;
    }

    .rack-title-legends summary {
      list-style: none;
    }

    .rack-title-legends summary::-webkit-details-marker {
      display: none;
    }

    .rack-legend-summary {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: 7px;
      min-height: 30px;
      border: 1px solid #cfe0f4;
      border-radius: 999px;
      padding: 0 11px;
      color: #17324d;
      background: #f8fbff;
      box-shadow: 0 8px 18px rgba(31, 45, 61, 0.06);
      cursor: pointer;
      font-weight: 950;
      white-space: nowrap;
      user-select: none;
    }

    .rack-legend-summary small {
      color: #48627e;
      font-size: 0.65rem;
      font-weight: 900;
    }

    .rack-legend-summary::after {
      content: '';
      width: 7px;
      height: 7px;
      border-top: 2px solid currentColor;
      border-right: 2px solid currentColor;
      transform: rotate(135deg) translateY(1px);
      transition: transform 0.16s ease;
    }

    .rack-title-legends[open] .rack-legend-summary::after {
      transform: rotate(-45deg) translateY(2px);
    }

    .rack-legend-menu {
      position: absolute;
      top: calc(100% + 8px);
      left: 0;
      z-index: 45;
      display: grid;
      gap: 8px;
      width: min(640px, calc(100vw - 64px));
      max-height: min(58vh, 460px);
      overflow: auto;
      border: 1px solid #d5e4f2;
      border-radius: 10px;
      padding: 10px;
      background: #ffffff;
      box-shadow: 0 20px 48px rgba(15, 23, 42, 0.16);
    }

    .legend-card {
      display: grid;
      gap: 7px;
      border: 1px solid #e0e9f4;
      border-radius: 8px;
      padding: 9px;
      background: #f8fbff;
    }

    .legend-card-title {
      color: #50647c;
      font-size: 0.66rem;
      font-weight: 900;
      letter-spacing: 0.04em;
      text-transform: uppercase;
    }

    .legend-chip-list {
      display: flex;
      align-items: center;
      gap: 6px;
      flex-wrap: wrap;
      min-width: 0;
    }

    .overlay-toggle-bar {
      position: relative;
      display: inline-flex;
      align-items: center;
      min-width: 0;
    }

    .overlay-toggle-bar summary {
      list-style: none;
    }

    .overlay-toggle-bar summary::-webkit-details-marker {
      display: none;
    }

    .overlay-dropdown-trigger {
      min-width: 154px;
      justify-content: space-between;
      background: #ffffff;
    }

    .overlay-trigger-dot {
      width: 8px;
      height: 8px;
      border-radius: 999px;
      background: #7c3aed;
      box-shadow: 0 0 0 3px rgba(124, 58, 237, 0.12);
    }

    .overlay-dropdown-trigger small {
      min-width: 34px;
      border-radius: 999px;
      padding: 2px 6px;
      color: #475569;
      background: #eef4fa;
      font-size: 0.66rem;
      font-weight: 950;
      text-align: center;
    }

    .overlay-dropdown-menu {
      left: 0;
      min-width: 238px;
      max-height: min(52vh, 320px);
      overflow: auto;
    }

    .overlay-toggle {
      display: grid;
      grid-template-columns: 18px minmax(0, 1fr);
      align-items: center;
      gap: 10px;
      min-height: 36px;
      border: 0;
      border-radius: 8px;
      padding: 0 10px;
      color: #334155;
      background: transparent;
      cursor: pointer;
      font-size: 0.74rem;
      font-weight: 850;
      white-space: nowrap;
    }

    .overlay-toggle:hover,
    .overlay-toggle:focus-within {
      color: #0f5d95;
      background: #eef6ff;
    }

    .overlay-toggle input {
      width: 14px;
      height: 14px;
      margin: 0;
      accent-color: #1e5b8f;
    }

    .rack-title-tools {
      display: inline-flex;
      align-items: center;
      justify-content: flex-end;
      gap: 8px;
      min-width: max-content;
    }

    .rack-counts span {
      display: inline-flex;
      align-items: center;
      min-height: 22px;
      border-radius: 999px;
      padding: 0 8px;
      color: #475569;
      background: #eef4fa;
      font-size: 0.69rem;
      font-weight: 900;
    }

    .list-title-row {
      position: relative;
      align-items: center;
      border-bottom-color: #d7e5f2;
      padding: 10px 14px;
      overflow: hidden;
      background:
        linear-gradient(90deg, rgba(30, 91, 143, 0.1), transparent 34%),
        linear-gradient(135deg, #ffffff 0%, #f4f9ff 56%, #fff9ed 100%);
      box-shadow: inset 0 -1px 0 rgba(217, 226, 239, 0.8), 0 8px 20px rgba(31, 45, 61, 0.04);
    }

    .list-title-row::before {
      content: '';
      position: absolute;
      inset: 0 auto 0 0;
      width: 4px;
      background: linear-gradient(180deg, #1e5b8f 0%, #16a34a 48%, #d97706 100%);
    }

    .list-title-main {
      position: relative;
      display: flex;
      align-items: center;
      gap: 10px;
      min-width: 0;
    }

    .list-title-main > div {
      display: grid;
      gap: 2px;
      min-width: 0;
    }

    .list-title-icon {
      display: inline-grid;
      place-items: center;
      width: 36px;
      height: 36px;
      flex: 0 0 auto;
      border: 1px solid rgba(30, 91, 143, 0.28);
      border-radius: 10px;
      color: #ffffff;
      background: linear-gradient(135deg, #1e5b8f 0%, #2679ad 100%);
      box-shadow: 0 10px 18px rgba(30, 91, 143, 0.18);
    }

    .list-title-icon svg {
      width: 20px;
      height: 20px;
      fill: none;
      stroke: currentColor;
      stroke-linecap: round;
      stroke-linejoin: round;
      stroke-width: 2.2;
    }

    .list-title-row h2 {
      color: #10243b;
      font-size: 1.02rem;
      font-weight: 950;
      letter-spacing: 0;
    }

    .list-title-row .list-title-main span:not(.list-title-icon) {
      color: #52677d;
      font-size: 0.72rem;
      font-weight: 850;
    }

    .list-title-actions {
      position: relative;
      display: inline-flex;
      align-items: center;
      justify-content: flex-end;
      gap: 8px;
      min-width: max-content;
    }

    .list-title-actions span {
      min-height: 28px;
      border: 1px solid #d5e4f2;
      padding: 0 12px;
      color: #0f5d95;
      background: #ffffff;
      box-shadow: 0 8px 18px rgba(30, 91, 143, 0.08);
      font-size: 0.75rem;
    }

    .list-title-actions .secondary-btn {
      min-height: 32px;
      border: 1px solid #d5e4f2;
      border-radius: 9px;
      padding: 0 14px;
      color: #718095;
      background: #f8fbff;
      font-weight: 900;
      opacity: 0.9;
    }

    .rack-action-toolbar {
      display: flex;
      align-items: center;
      justify-content: flex-end;
      gap: 8px;
      flex: 0 0 auto;
      flex-wrap: wrap;
    }

    .timeline-density-toggle {
      display: inline-flex;
      align-items: center;
      gap: 3px;
      min-height: 26px;
      border: 1px solid #dbe5f0;
      border-radius: 8px;
      padding: 2px;
      background: #f8fbff;
    }

    .timeline-density-toggle button {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 24px;
      height: 22px;
      border: 0;
      border-radius: 7px;
      color: #50647c;
      background: transparent;
      cursor: pointer;
      font-size: 0.68rem;
      font-weight: 950;
      transition: background-color 0.16s ease, color 0.16s ease, transform 0.16s ease;
    }

    .timeline-density-toggle button:hover,
    .timeline-density-toggle button:focus-visible,
    .timeline-density-toggle button.active {
      color: #ffffff;
      background: #1e5b8f;
      outline: none;
      transform: translateY(-1px);
    }

    .rack-action-group {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      min-height: 26px;
      border: 1px solid #dbe5f0;
      border-radius: 8px;
      padding: 2px;
      background: #f8fbff;
    }

    .rack-icon-action {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 27px;
      height: 23px;
      border: 0;
      border-radius: 7px;
      color: #163957;
      background: #eef4fa;
      cursor: pointer;
      transition: background-color 0.16s ease, color 0.16s ease, transform 0.16s ease;
    }

    .rack-icon-action:hover,
    .rack-icon-action:focus-visible {
      color: #ffffff;
      background: #0f5d95;
      outline: none;
      transform: translateY(-1px);
    }

    .rack-icon-action:disabled,
    .rack-icon-action:disabled:hover,
    .rack-icon-action:disabled:focus-visible {
      color: #94a3b8;
      background: #edf2f7;
      cursor: not-allowed;
      opacity: 0.72;
      outline: none;
      transform: none;
    }

    .rack-icon-action svg {
      width: 14px;
      height: 14px;
      fill: none;
      stroke: currentColor;
      stroke-width: 2.1;
      stroke-linecap: round;
      stroke-linejoin: round;
    }

    .mini-table,
    .room-status-list {
      display: grid;
      gap: 8px;
      padding: 8px;
      background: #f8fbff;
    }

    .day-table-header {
      display: grid;
      grid-template-columns: minmax(180px, 1.3fr) minmax(110px, 0.7fr) minmax(88px, 0.55fr) minmax(112px, 0.7fr) minmax(78px, auto);
      gap: 12px;
      align-items: center;
      min-height: 32px;
      border: 1px solid #e4edf6;
      border-radius: 8px;
      padding: 0 12px;
      color: #5d6d82;
      background: #ffffff;
      font-size: 0.66rem;
      font-weight: 950;
      letter-spacing: 0.03em;
      text-transform: uppercase;
    }

    .departures-panel .day-table-header,
    .in-house-panel .day-table-header {
      grid-template-columns: minmax(180px, 1.3fr) minmax(110px, 0.7fr) minmax(88px, 0.55fr) minmax(112px, 0.7fr) minmax(78px, auto);
    }

    .booking-line,
    .room-status-row {
      position: relative;
      display: grid;
      grid-template-columns: minmax(180px, 1.3fr) minmax(110px, 0.7fr) minmax(88px, 0.55fr) minmax(112px, 0.7fr) minmax(78px, auto);
      gap: 12px;
      align-items: center;
      width: 100%;
      min-height: 64px;
      border: 1px solid #e2ebf5;
      border-radius: 9px;
      padding: 12px 14px 12px 16px;
      color: #243246;
      background: #ffffff;
      box-shadow: 0 8px 18px rgba(31, 45, 61, 0.045);
      cursor: pointer;
      text-align: left;
      transition: border-color 0.16s ease, box-shadow 0.16s ease, transform 0.16s ease, background 0.16s ease;
    }

    .booking-line::before,
    .room-status-row::before {
      content: '';
      position: absolute;
      inset: 12px auto 12px 0;
      width: 3px;
      border-radius: 0 999px 999px 0;
      background: var(--panel-accent);
      opacity: 0.76;
    }

    .room-status-row {
      grid-template-columns: minmax(220px, 1.2fr) minmax(130px, 0.6fr) minmax(170px, 1fr) minmax(90px, auto);
    }

    .booking-line:hover,
    .room-status-row:hover,
    tbody tr:hover {
      border-color: color-mix(in srgb, var(--panel-accent) 28%, #dbe5f0 72%);
      background: #ffffff;
      box-shadow: 0 12px 24px rgba(30, 91, 143, 0.1);
      transform: translateY(-1px);
    }

    .room-status-row:focus-visible {
      border-color: var(--panel-accent);
      outline: none;
      box-shadow: 0 0 0 3px color-mix(in srgb, var(--panel-accent) 18%, transparent), 0 12px 24px rgba(30, 91, 143, 0.1);
    }

    .booking-line strong,
    .room-status-row strong {
      display: block;
      color: #172033;
      font-size: 0.9rem;
    }

    .booking-line b,
    .room-status-row b {
      color: #1e5b8f;
    }

    .room-row-action {
      justify-self: end;
      min-height: 30px;
      border: 1px solid #cfe0f4;
      border-radius: 8px;
      padding: 0 12px;
      color: #1e5b8f;
      background: #f7fbff;
      box-shadow: 0 6px 14px rgba(30, 91, 143, 0.08);
      cursor: pointer;
      font-size: 0.78rem;
      font-weight: 900;
      white-space: nowrap;
      transition: transform 0.16s ease, box-shadow 0.16s ease, color 0.16s ease, background 0.16s ease;
    }

    .room-row-action:hover,
    .room-row-action:focus-visible {
      color: #ffffff;
      background: #1e5b8f;
      outline: none;
      transform: translateY(-1px);
      box-shadow: 0 10px 20px rgba(30, 91, 143, 0.18);
    }

    .room-row-action-send-cleaning {
      border-color: #f8d99a;
      color: #92400e;
      background: #fff7df;
      box-shadow: 0 6px 14px rgba(217, 119, 6, 0.1);
    }

    .room-row-action-send-cleaning:hover,
    .room-row-action-send-cleaning:focus-visible {
      color: #ffffff;
      background: #d97706;
      box-shadow: 0 10px 20px rgba(217, 119, 6, 0.2);
    }

    .room-row-action-assign {
      border-color: #bbf7d0;
      color: #166534;
      background: #f0fdf4;
      box-shadow: 0 6px 14px rgba(22, 163, 74, 0.1);
    }

    .room-row-action-assign:hover,
    .room-row-action-assign:focus-visible {
      color: #ffffff;
      background: #16a34a;
      box-shadow: 0 10px 20px rgba(22, 163, 74, 0.2);
    }

    .room-row-action-checkout {
      border-color: #ddd6fe;
      color: #6d28d9;
      background: #f5f3ff;
      box-shadow: 0 6px 14px rgba(124, 58, 237, 0.1);
    }

    .room-row-action-checkout:hover,
    .room-row-action-checkout:focus-visible {
      color: #ffffff;
      background: #7c3aed;
      box-shadow: 0 10px 20px rgba(124, 58, 237, 0.2);
    }

    .cleaning-confirm-body {
      gap: 12px;
    }

    .cleaning-summary div:nth-child(3) {
      border-color: #f8d99a;
      background: #fff7df;
    }

    .cleaning-impact {
      display: grid;
      gap: 5px;
      border: 1px solid #f8d99a;
      border-radius: 9px;
      padding: 12px;
      color: #3f2d12;
      background: #fff8e8;
    }

    .cleaning-impact span {
      color: #92400e;
      font-size: 0.68rem;
      font-weight: 950;
      letter-spacing: 0.04em;
      text-transform: uppercase;
    }

    .cleaning-impact strong {
      font-size: 0.84rem;
      line-height: 1.35;
    }

    .quiet-row {
      display: grid;
      place-items: center;
      min-height: 96px;
      border: 1px dashed color-mix(in srgb, var(--panel-accent) 28%, #d8e4ef 72%);
      border-radius: 10px;
      padding: 18px 16px;
      color: #50647c;
      background: color-mix(in srgb, var(--panel-soft) 36%, #ffffff 64%);
      font-weight: 850;
      text-align: center;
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

    .legend-item i.room-status-clean {
      color: #16a34a;
      background: #dcfce7;
    }

    .legend-item i.room-status-inspected {
      color: #0284c7;
      background: #e0f2fe;
    }

    .legend-item i.room-status-dirty {
      color: #b45309;
      background: #fef3c7;
    }

    .legend-item i.room-status-in-cleaning {
      color: #7c3aed;
      background: #ede9fe;
    }

    .legend-item i.room-status-out-service {
      color: #475569;
      background: #e2e8f0;
    }

    .legend-item i.room-status-maintenance {
      color: #8b5cf6;
      background: #f3e8ff;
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
      grid-template-rows: auto minmax(0, 1fr);
      min-width: 0;
      min-height: 0;
      height: 100%;
      overflow: hidden;
      background: #ffffff;
    }

    .rack-shell {
      background: #fbfdff;
    }

    .rack-scroll {
      position: relative;
      display: grid;
      grid-template-rows: auto minmax(0, 1fr);
      overflow: auto;
      height: 100%;
      min-height: 0;
      max-height: none;
    }

    .timeline-view .rack-scroll {
      grid-template-rows: auto auto minmax(0, 1fr);
      background:
        linear-gradient(90deg, rgba(30, 91, 143, 0.035) 1px, transparent 1px) 0 0 / var(--rack-date-column-width) 100%,
        #fbfdff;
    }

    .timeline-jump-today {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-height: 26px;
      border: 1px solid #b9d3ea;
      border-radius: 999px;
      padding: 0 10px;
      color: #ffffff;
      background: #1e5b8f;
      box-shadow: 0 8px 18px rgba(30, 91, 143, 0.18);
      cursor: pointer;
      font-size: 0.68rem;
      font-weight: 950;
      transition: opacity 0.16s ease, transform 0.16s ease;
    }

    .timeline-jump-today:hover,
    .timeline-jump-today:focus-visible {
      outline: none;
      transform: translateY(-1px);
    }

    .timeline-jump-today:disabled {
      color: #94a3b8;
      background: #edf2f7;
      border-color: #dbe5f0;
      box-shadow: none;
      cursor: not-allowed;
    }

    .rack-month-band {
      position: sticky;
      top: 0;
      z-index: 5;
      display: grid;
      grid-template-columns: var(--rack-room-column-width) repeat(var(--days), minmax(var(--rack-date-column-width), 1fr));
      min-width: calc(var(--rack-room-column-width) + (var(--days) * var(--rack-date-column-width)));
      border-bottom: 1px solid #dbe6f2;
      background: linear-gradient(180deg, #f7fbff 0%, #eef6fc 100%);
    }

    .timeline-room-spacer,
    .timeline-month-segment {
      min-height: 30px;
      border-right: 1px solid #dbe6f2;
      padding: 5px 8px;
      color: #40546c;
      font-size: 0.68rem;
      font-weight: 950;
      text-transform: uppercase;
    }

    .timeline-room-spacer {
      position: sticky;
      left: 0;
      z-index: 6;
      background: #f8fbff;
    }

    .timeline-month-segment {
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 8px;
      min-width: 0;
      text-align: center;
    }

    .timeline-month-segment small {
      color: #64748b;
      font-size: 0.6rem;
      font-weight: 850;
      text-transform: none;
      white-space: nowrap;
    }

    .rack-viewport {
      width: 100%;
      height: 100%;
      min-height: 0;
      min-width: calc(var(--rack-room-column-width) + (var(--days, 7) * var(--rack-date-column-width)));
    }

    .rack-header,
    .rack-row {
      display: grid;
      grid-template-columns: var(--rack-room-column-width) repeat(var(--days), minmax(var(--rack-date-column-width), 1fr));
      min-width: calc(var(--rack-room-column-width) + (var(--days) * var(--rack-date-column-width)));
    }

    .rack-header {
      position: sticky;
      top: 0;
      z-index: 4;
      background: #f8fbff;
      border-bottom: 1px solid #d9e2ef;
      box-shadow: 0 6px 16px rgba(15, 23, 42, 0.04);
    }

    .timeline-view .rack-header {
      top: 30px;
      z-index: 5;
      box-shadow: 0 9px 20px rgba(15, 23, 42, 0.08);
    }

    .timeline-view .rack-row .room-cell,
    .timeline-view .rack-row.group-row .rack-group-label {
      position: relative;
      left: auto;
      transform: translateX(var(--rack-scroll-left, 0px));
      will-change: transform;
    }

    .timeline-view .rack-row .room-cell {
      z-index: 8;
      box-shadow: 8px 0 18px rgba(15, 23, 42, 0.08);
    }

    .timeline-view .rack-row.group-row .rack-group-label {
      z-index: 7;
      box-shadow: 8px 0 18px rgba(15, 23, 42, 0.05);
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
      min-height: 34px;
      padding: 0 8px;
      color: #44536a;
      background: #f8fbff;
      font-weight: 900;
      font-size: 0.74rem;
    }

    .date-header {
      display: grid;
      gap: 1px;
      min-height: 34px;
      border: 0;
      border-right: 1px solid #d9e2ef;
      padding: 4px 6px;
      color: #344054;
      background: #f8fbff;
      cursor: pointer;
      text-align: left;
    }

    .date-header strong {
      font-size: 0.72rem;
      line-height: 1.1;
    }

    .date-header.today {
      color: #124467;
      background: #e6f2fb;
      box-shadow: inset 0 -3px 0 #1e5b8f, inset 2px 0 0 #1e5b8f;
    }

    .date-header.weekend {
      background: #f7fbff;
    }

    .date-header.has-overlay {
      background: color-mix(in srgb, var(--overlay-color, #fff3cd) 42%, #ffffff 58%);
      box-shadow: inset 0 -3px 0 color-mix(in srgb, var(--overlay-color, #d97706) 72%, #92400e 28%);
    }

    .date-header.hover-date {
      color: #0f5d95;
      background: #e9f5ff;
      box-shadow: inset 0 -3px 0 #69a9dc;
    }

    .date-header span {
      color: #64748b;
      font-size: 0.62rem;
    }

    .date-header em {
      justify-self: start;
      border-radius: 999px;
      padding: 0 5px;
      color: #ffffff;
      background: #1e5b8f;
      font-size: 0.5rem;
      font-style: normal;
      font-weight: 900;
      text-transform: uppercase;
    }

    .overlay-badges {
      display: flex;
      align-items: center;
      gap: 3px;
      flex-wrap: wrap;
      min-width: 0;
      margin-top: 1px;
    }

    .overlay-badges b,
    .overlay-detail-chip {
      display: inline-flex;
      align-items: center;
      max-width: 100%;
      min-height: 16px;
      border: 1px solid #d7e4f0;
      border-radius: 999px;
      padding: 0 5px;
      overflow: hidden;
      color: #334155;
      background: #ffffff;
      font-size: 0.49rem;
      font-weight: 950;
      line-height: 1.2;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .overlay-holiday,
    .legend-item i.overlay-holiday {
      border-color: #f8d99a;
      color: #92400e;
      background: #fff7df;
    }

    .overlay-season,
    .legend-item i.overlay-season {
      border-color: #fecaca;
      color: #991b1b;
      background: #fff1f2;
    }

    .overlay-event,
    .legend-item i.overlay-event {
      border-color: #ddd6fe;
      color: #6d28d9;
      background: #f5f3ff;
    }

    .overlay-long-weekend,
    .legend-item i.overlay-long-weekend {
      border-color: #bfdbfe;
      color: #1d4ed8;
      background: #eff6ff;
    }

    .overlay-weekend,
    .legend-item i.overlay-weekend {
      border-color: #cbd5e1;
      color: #475569;
      background: #f8fafc;
    }

    .overlay-rate-rule,
    .legend-item i.overlay-rate-rule {
      border-color: #bbf7d0;
      color: #166534;
      background: #f0fdf4;
    }

    .rack-row {
      min-height: var(--rack-row-height);
      border-bottom: 1px solid #e5edf6;
    }

    .rack-row.group-row {
      min-height: var(--rack-row-height);
      background: #f0f5fa;
    }

    .rack-group-label {
      position: sticky;
      left: 0;
      z-index: 3;
      display: flex;
      align-items: center;
      justify-content: flex-start;
      gap: 6px;
      grid-column: 1 / -1;
      min-height: var(--rack-row-height);
      width: 100%;
      border: 0;
      padding: 0 10px;
      color: #1f2a3a;
      background: linear-gradient(180deg, #f2f7fc 0%, #eaf2f9 100%);
      border-right: 1px solid #d9e2ef;
      cursor: pointer;
      font-weight: 800;
      text-align: left;
    }

    .rack-group-label i {
      display: inline-grid;
      place-items: center;
      width: 16px;
      height: 16px;
      border-radius: 6px;
      color: #1e5b8f;
      background: #ffffff;
      font-style: normal;
      font-weight: 900;
    }

    .rack-group-label span {
      margin-left: auto;
      color: #64748b;
      font-size: 0.66rem;
    }

    .rack-group-meta-badges {
      display: inline-flex;
      align-items: center;
      justify-content: flex-end;
      gap: 4px;
      margin-left: auto;
      min-width: 0;
      overflow-x: auto;
      scrollbar-width: none;
    }

    .rack-group-meta-badges em {
      display: inline-flex;
      align-items: center;
      min-height: 20px;
      border: 1px solid #d8e5f1;
      border-radius: 999px;
      padding: 0 7px;
      color: #50647c;
      background: #ffffff;
      font-size: 0.6rem;
      font-style: normal;
      font-weight: 900;
      white-space: nowrap;
    }

    .rack-group-meta-badges em.attention,
    .rack-group-meta-badges em.danger {
      border-color: #fecaca;
      color: #991b1b;
      background: #fff1f2;
    }

    .rack-group-meta-badges em.warning {
      border-color: #f8d99a;
      color: #92400e;
      background: #fff7df;
    }

    .rack-group-meta-badges em.info {
      border-color: #ddd6fe;
      color: #6d28d9;
      background: #f5f3ff;
    }

    .room-cell {
      display: grid;
      align-content: center;
      gap: 1px;
      min-height: var(--rack-row-height);
      border-top: 0;
      border-bottom: 0;
      border-left: 0;
      padding: 4px 8px;
      cursor: pointer;
      text-align: left;
    }

    .room-cell-head {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      align-items: center;
      justify-content: space-between;
      gap: 7px;
      min-width: 0;
    }

    .room-identity-line {
      display: flex;
      align-items: center;
      gap: 6px;
      min-width: 0;
      overflow: hidden;
      white-space: nowrap;
    }

    .room-cell-head strong {
      flex: 0 0 auto;
      min-width: 30px;
      border: 1px solid #b7d4ec;
      border-radius: 7px;
      padding: 1px 5px;
      color: #ffffff;
      background: linear-gradient(180deg, #1f6fa7 0%, #155785 100%);
      box-shadow: 0 5px 12px rgba(21, 87, 133, 0.18);
      font-size: 0.78rem;
      font-weight: 950;
      line-height: 1.35;
      text-align: center;
    }

    .room-type-bed {
      display: inline-flex;
      align-items: baseline;
      gap: 3px;
      min-width: 0;
      overflow: hidden;
    }

    .room-type-bed b,
    .room-type-bed em {
      min-width: 0;
      overflow: hidden;
      color: #334155;
      font-size: 0.58rem;
      font-style: normal;
      font-weight: 850;
      line-height: 1.1;
      text-overflow: ellipsis;
      text-transform: uppercase;
      white-space: nowrap;
    }

    .room-type-bed em {
      flex: 0 0 auto;
      color: #0f5d95;
      font-size: 0.56rem;
      font-weight: 950;
      text-transform: uppercase;
    }

    .room-cell-head i {
      width: 7px;
      height: 7px;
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

    .room-status-stack {
      display: grid;
      grid-template-columns: repeat(2, minmax(48px, max-content));
      align-items: center;
      gap: 3px;
      margin-left: 39px;
      min-width: 0;
    }

    .room-status-stack em {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-width: 48px;
      max-width: 62px;
      overflow: hidden;
      border: 1px solid #dbe5f0;
      border-radius: 7px;
      padding: 0 5px;
      color: #475569;
      background: #f8fafc;
      box-shadow: inset 0 0 0 1px rgba(255, 255, 255, 0.55);
      font-size: 0.51rem;
      font-style: normal;
      font-weight: 900;
      line-height: 1.45;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .rack-grid {
      position: relative;
      display: grid;
      grid-column: 2 / -1;
      grid-template-columns: repeat(var(--days), minmax(var(--rack-date-column-width), 1fr));
      min-height: var(--rack-row-height);
    }

    .rack-day-cell {
      grid-row: 1;
      min-height: var(--rack-row-height);
      border: 0;
      border-right: 1px solid #edf3f8;
      background: #ffffff;
      cursor: pointer;
    }

    .rack-day-cell.today {
      background: #f0f8ff;
      box-shadow: inset 2px 0 0 #1e5b8f, inset -1px 0 0 rgba(30, 91, 143, 0.18);
    }

    .rack-day-cell.weekend {
      background: #fbfdff;
      background-image: linear-gradient(135deg, rgba(30, 91, 143, 0.03) 25%, transparent 25%, transparent 50%, rgba(30, 91, 143, 0.03) 50%, rgba(30, 91, 143, 0.03) 75%, transparent 75%, transparent);
      background-size: 12px 12px;
    }

    .rack-day-cell.has-overlay {
      background: color-mix(in srgb, var(--overlay-cell-color, #fff3cd) 28%, #ffffff 72%);
      box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--overlay-cell-color, #d97706) 55%, transparent 45%);
    }

    .rack-day-cell.hover-date,
    .rack-day-cell:hover,
    .rack-day-cell:focus-visible {
      background-color: #eaf6ff;
      box-shadow: inset 0 0 0 1px rgba(30, 91, 143, 0.24);
      outline: none;
    }

    .rack-day-cell.hover-row {
      background-color: #f7fbff;
    }

    .booking-bar,
    .block-bar {
      position: relative;
      z-index: 2;
      grid-row: 1;
      align-self: center;
      display: grid;
      gap: 1px;
      min-height: var(--rack-booking-bar-height);
      margin: calc(var(--lane, 0) * 4px) 4px;
      border: 1px solid rgba(23, 32, 51, 0.08);
      border-top: 0;
      border-left: 1px solid rgba(23, 32, 51, 0.08);
      border-radius: 4px;
      padding: 4px 7px 4px 11px;
      color: #172033;
      background: #d9f0f7;
      box-shadow: 0 4px 10px rgba(15, 23, 42, 0.09);
      cursor: pointer;
      overflow: hidden;
      text-align: left;
    }

    .booking-bar::after,
    .block-bar::after {
      content: "";
      position: absolute;
      left: 0;
      top: 6px;
      bottom: 6px;
      width: 3px;
      border-radius: 0 999px 999px 0;
      background: currentColor;
      pointer-events: none;
    }

    .booking-bar.highlight-created {
      border-color: #f59e0b;
      background: #fff7d6;
      box-shadow: 0 0 0 3px rgba(245, 158, 11, 0.28), 0 14px 30px rgba(146, 64, 14, 0.22);
      animation: createdBookingPulse 1.4s ease-in-out 2;
    }

    .booking-bar.highlight-created::before {
      content: "New";
      position: absolute;
      top: 6px;
      right: 8px;
      border-radius: 999px;
      padding: 1px 6px;
      color: #78350f;
      background: #fde68a;
      font-size: 0.58rem;
      font-weight: 900;
      line-height: 1.3;
      text-transform: uppercase;
    }

    .booking-bar strong,
    .block-bar strong {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
      font-size: 0.6rem;
      line-height: 1.15;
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
      padding: 0 4px;
      color: currentColor;
      background: rgba(255, 255, 255, 0.58);
      font-size: 0.48rem;
      font-style: normal;
      font-weight: 900;
      line-height: 1.35;
    }

    @keyframes createdBookingPulse {
      0%, 100% { box-shadow: 0 0 0 3px rgba(245, 158, 11, 0.24), 0 14px 30px rgba(146, 64, 14, 0.18); }
      50% { box-shadow: 0 0 0 7px rgba(245, 158, 11, 0.34), 0 18px 34px rgba(146, 64, 14, 0.26); }
    }

    .booking-bar > span:not(.bar-primary-row):not(.resize-handle),
    .booking-bar small,
    .booking-bar > em:not(.bar-night-count),
    .block-bar > span:not(.bar-primary-row),
    .block-bar small {
      overflow: hidden;
      color: currentColor;
      font-size: 0.53rem;
      font-weight: 700;
      opacity: 0.8;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .overlay-detail-list dd {
      display: grid;
      gap: 6px;
    }

    .overlay-detail-chip {
      display: grid;
      justify-items: start;
      align-items: center;
      min-height: 42px;
      border-radius: 8px;
      padding: 6px 8px;
      white-space: normal;
    }

    .overlay-detail-chip strong {
      font-size: 0.78rem;
    }

    .overlay-detail-chip small {
      color: currentColor;
      font-size: 0.65rem;
      font-weight: 750;
      line-height: 1.35;
    }

    .booking-bar > em:not(.bar-night-count),
    .block-bar small {
      font-style: normal;
      opacity: 0.72;
    }

    .booking-bar .bar-range,
    .booking-bar > span:not(.bar-primary-row):not(.resize-handle),
    .block-bar small {
      display: none;
    }

    .timeline-view .booking-bar,
    .timeline-view .block-bar {
      min-height: 25px;
      margin: calc(var(--lane, 0) * 5px) 5px;
      border-radius: 6px;
      padding: 4px 7px 4px 13px;
      box-shadow: 0 5px 12px rgba(15, 23, 42, 0.09);
    }

    .timeline-view .booking-bar strong,
    .timeline-view .block-bar strong {
      font-size: 0.58rem;
      font-weight: 950;
    }

    .timeline-view .bar-night-count {
      min-width: 22px;
      padding: 0 5px;
      text-align: center;
    }

    .timeline-view.timeline-density-compact .booking-bar,
    .timeline-view.timeline-density-compact .block-bar {
      min-height: 22px;
      padding-block: 3px;
    }

    .timeline-view.timeline-density-detailed .booking-bar,
    .timeline-view.timeline-density-detailed .block-bar {
      min-height: 34px;
      gap: 2px;
    }

    .timeline-view.timeline-density-detailed .booking-bar small,
    .timeline-view.timeline-density-detailed .booking-bar .bar-range,
    .timeline-view.timeline-density-detailed .block-bar small {
      display: block;
    }

    .room-status-stack em.status-clean,
    .room-status-stack em.status-inspected {
      border-color: #b7e0c9;
      color: #146c43;
      background: #edfdf4;
    }

    .room-status-stack em.status-none {
      border-color: #b7e0c9;
      color: #0f5132;
      background: #f2fbf6;
    }

    .room-status-stack em.status-dirty,
    .room-status-stack em.status-in-cleaning {
      border-color: #f4b94f;
      color: #7c2d12;
      background: #fff1c2;
      box-shadow: inset 3px 0 0 #f59e0b;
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

    .timeline-view .block-bar {
      border-color: #f5c56e;
      background-color: #fff0ca;
      background-image: linear-gradient(135deg, rgba(120, 53, 15, 0.08) 25%, transparent 25%, transparent 50%, rgba(120, 53, 15, 0.08) 50%, rgba(120, 53, 15, 0.08) 75%, transparent 75%, transparent);
      background-size: 10px 10px;
    }

    .timeline-view .block-bar.status-maintenance {
      color: #6d28d9;
      border-color: #c4b5fd;
      background-color: #f1ecff;
      background-image: linear-gradient(135deg, rgba(109, 40, 217, 0.1) 25%, transparent 25%, transparent 50%, rgba(109, 40, 217, 0.1) 50%, rgba(109, 40, 217, 0.1) 75%, transparent 75%, transparent);
    }

    .month-grid {
      display: grid;
      grid-template-columns: repeat(7, minmax(150px, 1fr));
      gap: 6px;
      padding: 8px;
      border-top: 1px solid #dce7f3;
      background: #edf3f8;
      overflow: auto;
    }

    .month-weekday {
      position: sticky;
      top: 0;
      z-index: 2;
      padding: 9px 10px;
      color: #44536a;
      background: #f8fbff;
      border: 1px solid #dbe6f2;
      border-radius: 7px;
      font-size: 0.72rem;
      font-weight: 900;
      text-transform: uppercase;
    }

    .month-cell {
      position: relative;
      display: grid;
      align-content: start;
      gap: 8px;
      min-height: 128px;
      border: 1px solid #dce7f3;
      border-radius: 8px;
      padding: 10px 11px;
      color: #243246;
      background: #fbfdff;
      box-shadow: 0 8px 18px rgba(31, 42, 61, 0.05);
      cursor: pointer;
      text-align: left;
      transition: transform 0.16s ease, border-color 0.16s ease, box-shadow 0.16s ease, background 0.16s ease;
    }

    .month-cell:hover {
      z-index: 3;
      transform: translateY(-1px);
      border-color: #abcbe4;
      background: #ffffff;
      box-shadow: 0 12px 26px rgba(31, 42, 61, 0.12);
    }

    .month-cell.has-activity {
      background: linear-gradient(180deg, #ffffff 0%, #f3f9ff 100%);
      border-color: #bfd8ee;
    }

    .month-cell.has-activity::before {
      content: '';
      position: absolute;
      inset: 0 auto 0 0;
      width: 4px;
      border-radius: 8px 0 0 8px;
      background: #1e5b8f;
    }

    .month-cell.muted {
      background: transparent;
      box-shadow: none;
    }

    .month-cell.disabled {
      cursor: default;
    }

    .month-cell span,
    .month-cell small {
      color: #55657a;
      font-size: 0.77rem;
      font-weight: 700;
    }

    .month-cell-head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 6px;
      min-width: 0;
    }

    .month-day-number {
      color: #132238;
      font-size: 1.12rem;
      font-weight: 950;
      line-height: 1;
    }

    .month-today-label,
    .month-count-pill {
      display: inline-flex;
      align-items: center;
      min-height: 22px;
      border-radius: 999px;
      white-space: nowrap;
    }

    .month-today-label {
      padding: 3px 7px;
      color: #ffffff;
      background: #1e5b8f;
      font-size: 0.62rem;
      font-style: normal;
      font-weight: 900;
      text-transform: uppercase;
    }

    .month-count-pill {
      margin-left: auto;
      padding: 3px 8px;
      color: #145b8f;
      background: #e3f1fb;
      font-size: 0.7rem;
      font-weight: 900;
    }

    .month-metrics {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 5px;
    }

    .month-metric {
      display: grid;
      gap: 1px;
      min-height: 34px;
      padding: 5px 6px;
      border: 1px solid #e0ebf6;
      border-radius: 7px;
      color: #1f2a3d;
      background: #ffffff;
      box-shadow: inset 3px 0 0 #c9d9e8;
      cursor: pointer;
      text-align: left;
      transition: transform 0.16s ease, border-color 0.16s ease, box-shadow 0.16s ease, background 0.16s ease;
    }

    .month-metric:hover,
    .month-metric:focus-visible {
      border-color: #b6d1e8;
      background: #f8fbff;
      outline: none;
      transform: translateY(-1px);
      box-shadow: inset 3px 0 0 #1e5b8f, 0 8px 16px rgba(30, 91, 143, 0.12);
    }

    .month-metrics .metric-arrivals {
      box-shadow: inset 3px 0 0 #2563eb;
    }

    .month-metrics .metric-departures {
      box-shadow: inset 3px 0 0 #7c3aed;
    }

    .month-metrics .metric-in-house {
      box-shadow: inset 3px 0 0 #0f9f75;
    }

    .month-metrics b {
      color: #64748b;
      font-size: 0.6rem;
      font-weight: 900;
      letter-spacing: 0;
      text-transform: uppercase;
    }

    .month-metrics strong {
      color: #162238;
      font-size: 0.95rem;
      font-weight: 950;
      line-height: 1;
    }

    .month-occupancy-track {
      height: 5px;
      overflow: hidden;
      border-radius: 999px;
      background: #e8eff7;
    }

    .month-occupancy-track i {
      display: block;
      width: var(--month-occ, 0%);
      height: 100%;
      border-radius: inherit;
      background: linear-gradient(90deg, #1e5b8f, #1d9a8a);
    }

    .month-revenue-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      color: #58687e;
      font-size: 0.72rem;
      font-weight: 850;
    }

    .month-revenue-row strong {
      color: #172033;
      font-size: 0.78rem;
      font-weight: 950;
    }

    .month-available {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      width: fit-content;
      color: #53677f;
      font-size: 0.72rem;
      font-weight: 850;
    }

    .month-available b {
      color: #1e5b8f;
      font-weight: 950;
    }

    .month-available.quiet {
      padding: 5px 8px;
      border: 1px solid #e1eaf3;
      border-radius: 999px;
      color: #64748b;
      background: #f8fbff;
    }

    .month-guest-drawer {
      --guest-accent: #1e5b8f;
      display: grid;
      grid-template-rows: auto auto minmax(0, 1fr);
      gap: 0;
    }

    .month-guest-arrivals {
      --guest-accent: #2563eb;
      --guest-soft: #dbeafe;
    }

    .month-guest-departures {
      --guest-accent: #7c3aed;
      --guest-soft: #ede9fe;
    }

    .month-guest-in-house {
      --guest-accent: #0f766e;
      --guest-soft: #ccfbf1;
    }

    .month-guest-summary {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 8px;
      padding: 0 14px;
    }

    .month-guest-summary div {
      display: grid;
      gap: 4px;
      min-height: 62px;
      border: 1px solid color-mix(in srgb, var(--guest-accent) 18%, #dbe5f0 82%);
      border-radius: 9px;
      padding: 10px;
      background: color-mix(in srgb, var(--guest-soft, #e7f1fb) 42%, #ffffff 58%);
    }

    .month-guest-summary span {
      color: #58687e;
      font-size: 0.66rem;
      font-weight: 950;
      text-transform: uppercase;
    }

    .month-guest-summary strong {
      color: #14243a;
      font-size: 0.96rem;
      font-weight: 950;
    }

    .drawer-loading {
      display: grid;
      place-items: center;
      gap: 10px;
      min-height: 180px;
      color: #50647c;
    }

    .drawer-loading span {
      width: 34px;
      height: 34px;
      border: 3px solid #d7e1ee;
      border-top-color: var(--guest-accent);
      border-radius: 999px;
      animation: spin 0.8s linear infinite;
    }

    .month-guest-list {
      display: grid;
      align-content: start;
      gap: 8px;
      min-height: 0;
      overflow: auto;
      padding: 0 14px 4px;
    }

    .month-guest-card {
      position: relative;
      display: grid;
      gap: 8px;
      width: 100%;
      border: 1px solid #dce7f3;
      border-radius: 10px;
      padding: 12px 12px 12px 15px;
      color: #243246;
      background: #ffffff;
      box-shadow: 0 8px 18px rgba(31, 45, 61, 0.05);
      cursor: pointer;
      text-align: left;
      transition: transform 0.16s ease, border-color 0.16s ease, box-shadow 0.16s ease;
    }

    .month-guest-card::before {
      content: '';
      position: absolute;
      inset: 12px auto 12px 0;
      width: 4px;
      border-radius: 0 999px 999px 0;
      background: var(--guest-accent);
    }

    .month-guest-card:hover,
    .month-guest-card:focus-visible {
      border-color: color-mix(in srgb, var(--guest-accent) 30%, #dce7f3 70%);
      outline: none;
      transform: translateY(-1px);
      box-shadow: 0 14px 26px rgba(30, 91, 143, 0.12);
    }

    .guest-card-head,
    .guest-card-meta,
    .guest-card-status,
    .guest-card-foot {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      min-width: 0;
    }

    .guest-card-head strong {
      overflow: hidden;
      color: #172033;
      font-size: 0.96rem;
      font-weight: 950;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .guest-card-head em {
      color: var(--guest-accent);
      font-size: 0.74rem;
      font-style: normal;
      font-weight: 900;
      white-space: nowrap;
    }

    .guest-card-meta,
    .guest-card-foot {
      color: #64748b;
      font-size: 0.74rem;
      font-weight: 800;
    }

    .guest-card-meta i {
      font-style: normal;
    }

    .guest-card-status {
      justify-content: flex-start;
      flex-wrap: wrap;
    }

    .guest-card-foot {
      flex-wrap: wrap;
      border-top: 1px solid #edf2f7;
      padding-top: 8px;
    }

    .table-wrap {
      overflow: auto;
      max-height: calc(100vh - 350px);
    }

    .booking-list-wrap {
      height: 100%;
      min-height: 0;
      max-height: none;
      overflow: auto;
      overscroll-behavior: contain;
      padding: 10px;
      background: linear-gradient(180deg, #f8fbff 0%, #eef4f9 100%);
      scrollbar-gutter: stable both-edges;
    }

    table {
      width: 100%;
      min-width: 960px;
      border-collapse: collapse;
    }

    .booking-list-table {
      min-width: 1120px;
      border-spacing: 0 8px;
      border-collapse: separate;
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

    .booking-list-table th {
      border-bottom: 0;
      color: #50647c;
      background: #edf4fb;
      font-size: 0.68rem;
      font-weight: 950;
      letter-spacing: 0.04em;
    }

    .booking-list-table th:first-child {
      border-radius: 8px 0 0 8px;
    }

    .booking-list-table th:last-child {
      border-radius: 0 8px 8px 0;
    }

    td {
      color: #243246;
      font-size: 0.9rem;
    }

    tr.selected {
      background: #eef7ff;
    }

    .booking-list-row {
      position: relative;
      cursor: pointer;
    }

    .booking-list-row td {
      border-top: 1px solid #dfeaf5;
      border-bottom: 1px solid #dfeaf5;
      background: #ffffff;
      box-shadow: 0 8px 18px rgba(31, 45, 61, 0.04);
      transition: transform 0.16s ease, border-color 0.16s ease, box-shadow 0.16s ease, background 0.16s ease;
    }

    .booking-list-row td:first-child {
      border-left: 1px solid #dfeaf5;
      border-radius: 10px 0 0 10px;
      box-shadow: inset 4px 0 0 #1e5b8f, 0 8px 18px rgba(31, 45, 61, 0.04);
    }

    .booking-list-row td:last-child {
      border-right: 1px solid #dfeaf5;
      border-radius: 0 10px 10px 0;
    }

    .booking-list-row:hover td {
      border-color: #bfd8ee;
      background: #fbfdff;
      box-shadow: 0 12px 26px rgba(30, 91, 143, 0.09);
      transform: translateY(-1px);
    }

    .booking-list-row.selected td,
    .booking-list-row.highlight-created td {
      border-color: #b9d7ee;
      background: #eef8ff;
    }

    .booking-list-guest,
    .booking-list-stay,
    .booking-list-room,
    .booking-list-amount,
    .booking-list-status {
      display: grid;
      gap: 4px;
      min-width: 0;
    }

    .booking-number-link {
      justify-self: start;
      border: 0;
      padding: 0;
      color: #0f5d95;
      background: transparent;
      cursor: pointer;
      font-size: 0.82rem;
      font-weight: 950;
    }

    .booking-number-link:hover,
    .booking-number-link:focus-visible {
      color: #0b4773;
      text-decoration: underline;
      outline: none;
    }

    .booking-list-guest strong,
    .booking-list-stay strong,
    .booking-list-room strong,
    .booking-list-amount strong {
      color: #172033;
      font-size: 0.9rem;
      font-weight: 950;
      line-height: 1.2;
    }

    .booking-list-guest span,
    .booking-list-stay span,
    .booking-list-room span,
    .booking-list-amount span {
      color: #64748b;
      font-size: 0.72rem;
      font-weight: 800;
    }

    .booking-list-room strong {
      width: fit-content;
      min-width: 34px;
      border-radius: 8px;
      padding: 2px 8px;
      color: #ffffff;
      background: linear-gradient(180deg, #1f6fa7 0%, #155785 100%);
      text-align: center;
    }

    .booking-list-amount strong {
      font-variant-numeric: tabular-nums;
    }

    .booking-list-status {
      align-content: start;
      justify-items: start;
    }

    .booking-list-actions {
      display: flex;
      align-items: center;
      gap: 6px;
      flex-wrap: wrap;
      max-width: 520px;
    }

    .list-action-chip {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-height: 28px;
      border: 1px solid #cfe0f4;
      border-radius: 999px;
      padding: 0 10px;
      color: #1e5b8f;
      background: #f7fbff;
      cursor: pointer;
      font-size: 0.72rem;
      font-weight: 900;
      white-space: nowrap;
      transition: transform 0.16s ease, box-shadow 0.16s ease, color 0.16s ease, background 0.16s ease, border-color 0.16s ease;
    }

    .list-action-chip:hover,
    .list-action-chip:focus-visible {
      color: #ffffff;
      background: #1e5b8f;
      border-color: #1e5b8f;
      outline: none;
      transform: translateY(-1px);
      box-shadow: 0 9px 18px rgba(30, 91, 143, 0.18);
    }

    .list-action-chip.primary {
      color: #ffffff;
      background: #1e5b8f;
      border-color: #1e5b8f;
    }

    .list-action-chip.money {
      color: #92400e;
      border-color: #f8d99a;
      background: #fff7df;
    }

    .list-action-chip.positive {
      color: #166534;
      border-color: #bbf7d0;
      background: #f0fdf4;
    }

    .list-action-chip.danger {
      color: #991b1b;
      border-color: #fecaca;
      background: #fff1f2;
    }

    .list-action-chip.money:hover,
    .list-action-chip.money:focus-visible {
      color: #ffffff;
      background: #d97706;
      border-color: #d97706;
    }

    .list-action-chip.positive:hover,
    .list-action-chip.positive:focus-visible {
      color: #ffffff;
      background: #16a34a;
      border-color: #16a34a;
    }

    .list-action-chip.danger:hover,
    .list-action-chip.danger:focus-visible {
      color: #ffffff;
      background: #dc2626;
      border-color: #dc2626;
    }

    .booking-list-row.tone-checked-in td:first-child {
      box-shadow: inset 4px 0 0 #16a34a, 0 8px 18px rgba(31, 45, 61, 0.04);
    }

    .booking-list-row.tone-confirmed td:first-child {
      box-shadow: inset 4px 0 0 #1e5b8f, 0 8px 18px rgba(31, 45, 61, 0.04);
    }

    .booking-list-row.tone-balance td:first-child {
      box-shadow: inset 4px 0 0 #d97706, 0 8px 18px rgba(31, 45, 61, 0.04);
    }

    .booking-list-row.tone-checked-out td:first-child {
      box-shadow: inset 4px 0 0 #64748b, 0 8px 18px rgba(31, 45, 61, 0.04);
    }

    .booking-list-row.tone-danger td:first-child {
      box-shadow: inset 4px 0 0 #dc2626, 0 8px 18px rgba(31, 45, 61, 0.04);
    }

    @media (max-width: 1600px) {
      .page-header {
        grid-template-columns: minmax(220px, 1fr) auto;
        grid-template-areas: 'title actions';
      }
    }

    @media (max-width: 1180px) {
      .front-office-tab-strip {
        margin-left: 108px;
      }

      .ribbon-group-navigation {
        min-width: 300px;
      }

      .planner-toolbar,
      .filters-panel {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }

      .page-header {
        grid-template-columns: 1fr;
        grid-template-areas:
          'title'
          'actions';
      }

      .header-actions {
        justify-content: flex-start;
        flex-wrap: wrap;
      }

      .booking-calendar-filters {
        align-items: stretch;
        flex-wrap: wrap;
      }

      .booking-calendar-filters .calendar-command-bar {
        flex-basis: 100%;
      }

      .booking-calendar-filters .view-switcher {
        flex: 1 1 180px;
      }

      .booking-calendar-filters .overlay-toggle-bar {
        margin-left: 0;
      }

      .booking-calendar-filters .planner-new-dropdown {
        margin-left: auto;
      }

      .booking-calendar-filters .calendar-refresh-btn {
        flex: 0 0 auto;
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

      .planner-mini-summary {
        grid-template-columns: repeat(3, minmax(140px, 1fr));
      }

      .day-layout {
        grid-template-columns: 1fr;
      }

      .rack-title-row-with-legends {
        grid-template-columns: minmax(160px, 1fr) auto;
      }

      .rack-title-legends {
        grid-column: 1 / -1;
      }

      .rack-legend-menu {
        width: min(640px, calc(100vw - 40px));
      }
    }

    @media (max-width: 760px) {
      .planner-page {
        --rack-row-height: 54px;
        --rack-booking-bar-height: 30px;
        --rack-room-column-width: 184px;
        --rack-date-column-width: 104px;
        --planner-row-gap: 6px;
        padding: 0 0 12px;
      }

      .front-office-tab-strip {
        margin-left: 92px;
      }

      .front-office-tab-strip button {
        min-width: 84px;
        padding: 0 10px;
      }

      .ribbon-group-navigation {
        min-width: 274px;
      }

      .ribbon-group-view {
        min-width: 192px;
      }

      .ribbon-group-tools {
        min-width: 126px;
      }

      .planner-mini-summary,
      .planner-alert,
      .planner-workspace {
        margin-inline: 8px;
      }

      .page-header,
      .booking-calendar-filters,
      .planner-toolbar,
      .filters-panel {
        grid-template-columns: 1fr;
      }

      .page-header {
        display: grid;
      }

      .header-actions,
      .booking-calendar-filters,
      .date-nav,
      .filter-actions {
        width: 100%;
      }

      .header-actions {
        display: grid;
        grid-template-columns: 1fr;
      }

      .view-switcher {
        flex: 1 1 150px;
      }

      .date-nav {
        display: flex;
        flex-wrap: wrap;
        min-width: 0;
        gap: 6px;
      }

      .date-nav .nav-command {
        min-width: 0;
        padding: 0 8px;
      }

      .date-nav .nav-icon-only {
        width: 34px;
        min-width: 34px;
        padding: 0;
      }

      .calendar-window-label {
        order: 5;
        width: 100%;
        min-width: 0;
        padding: 0;
      }

      .booking-calendar-filters .view-switcher {
        flex: 1 1 100%;
      }

      .booking-calendar-filters .full-view-toggle {
        flex: 1 1 100%;
      }

      .view-dropdown-trigger,
      .overlay-dropdown-trigger,
      .planner-new-trigger,
      .booking-calendar-filters .full-view-toggle,
      .calendar-refresh-btn {
        width: 100%;
      }

      .booking-calendar-filters .overlay-toggle-bar {
        flex: 1 1 100%;
      }

      .booking-calendar-filters .planner-new-dropdown {
        flex: 1 1 calc(50% - 4px);
        margin-left: 0;
      }

      .booking-calendar-filters .calendar-refresh-btn {
        flex: 1 1 calc(50% - 4px);
      }

      .planner-dropdown-menu {
        right: 0;
        left: auto;
      }

      .header-actions button,
      .filter-actions button,
      .drawer-actions button {
        width: 100%;
        flex: 1 1 140px;
      }

      .summary-grid {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }

      .planner-mini-summary {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }

      .booking-line,
      .room-status-row {
        grid-template-columns: 1fr;
        gap: 6px;
      }

      .rack-title-row-with-legends {
        grid-template-columns: 1fr;
        align-items: stretch;
      }

      .rack-title-tools {
        justify-content: space-between;
        min-width: 0;
      }

      .rack-title-legends {
        width: 100%;
        overflow: visible;
      }

      .rack-legend-summary {
        width: fit-content;
      }

      .rack-legend-menu {
        width: calc(100vw - 32px);
        max-height: 52vh;
      }

      .rack-scroll {
        overflow-x: auto;
        overflow-y: hidden;
        touch-action: pan-x pan-y;
        -webkit-overflow-scrolling: touch;
        scrollbar-gutter: stable both-edges;
      }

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

      .booking-list-wrap {
        padding: 8px;
      }

      .booking-list-table {
        border-spacing: 0 8px;
      }

      .booking-list-row {
        border-bottom: 0;
        padding: 0;
      }

      .booking-list-row td {
        border-right: 1px solid #dfeaf5;
        border-left: 1px solid #dfeaf5;
        background: #ffffff;
        box-shadow: none;
      }

      .booking-list-row td:first-child {
        border-top: 1px solid #dfeaf5;
        border-radius: 10px 10px 0 0;
      }

      .booking-list-row td:last-child {
        border-bottom: 1px solid #dfeaf5;
        border-radius: 0 0 10px 10px;
      }

      .booking-list-actions {
        max-width: none;
      }

      .list-action-chip {
        min-height: 30px;
      }

      .list-title-row {
        align-items: stretch;
        gap: 10px;
        padding: 10px 12px;
      }

      .list-title-main {
        width: 100%;
      }

      .list-title-icon {
        width: 34px;
        height: 34px;
      }

      .list-title-actions {
        width: 100%;
        min-width: 0;
        justify-content: space-between;
      }

      .list-title-actions span {
        justify-content: center;
        flex: 1 1 auto;
      }

      .list-title-actions .secondary-btn {
        width: auto;
        flex: 0 0 auto;
      }

      .drawer-details {
        grid-template-columns: 1fr;
      }
    }
  `],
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
  private readonly availabilitySearchService = inject(AvailabilitySearchService);
  private readonly sourceChannelService = inject(SourceChannelService);
  private readonly roomApiService = inject(RoomApiService);
  private readonly housekeepingService = inject(HousekeepingMaintenanceService);
  private readonly translationService = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private unregisterShellFilters: (() => void) | null = null;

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

  runNewMenuAction(action: RackQuickActionType, event: Event): void {
    this.closeNativeMenu(event);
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
