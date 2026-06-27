import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, forkJoin, map, Observable, of, switchMap } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import type { PaymentMethodMaster } from '../../core/models/billing-promotions.model';
import type { CustomerType, DocumentType, GuestType } from '../../core/models/guest-customer.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { BookingSource } from '../../core/models/source-channel.model';
import type {
  WalkInAssignableRoom,
  WalkInBookingAction,
  WalkInBookingRequest,
  WalkInBookingResponse,
  WalkInBookingRoomLineInput,
  WalkInGuestSearchResult,
  WalkInPaymentMode,
  WalkInPaymentOption,
  WalkInQuoteResponse,
} from '../../core/models/walk-in-booking.model';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { CommonDrawerComponent } from '../../shared/components/common-drawer/common-drawer.component';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';

function todayIso(): string {
  return localDateIso(new Date());
}

function tomorrowIso(): string {
  const date = new Date();
  date.setDate(date.getDate() + 1);
  return localDateIso(date);
}

function addDaysIso(value: string, days: number): string {
  const date = new Date(`${value}T00:00:00`);
  date.setDate(date.getDate() + days);
  return localDateIso(date);
}

function timeNow(): string {
  return new Date().toTimeString().slice(0, 5);
}

function localDateIso(date: Date): string {
  const year = date.getFullYear();
  const month = `${date.getMonth() + 1}`.padStart(2, '0');
  const day = `${date.getDate()}`.padStart(2, '0');
  return `${year}-${month}-${day}`;
}

function enumKey(value: string) {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase())
    .replace(/^./, char => char.toLowerCase());
}

type GuestSearchKind = 'mobile' | 'document' | 'email' | 'name';

interface RoomTypeAvailabilitySuggestion {
  roomTypeId: string;
  roomTypeLabel: string;
  availableRooms: WalkInAssignableRoom[];
}

interface WalkInQuoteSnapshot {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children: number;
  infants: number;
  roomTypeId: string;
  ratePlanId: string;
  roomId: string | null;
  roomLineKey: string;
  extraBedRequired: boolean;
  extraBedCount: number;
  paymentOption: WalkInPaymentOption;
}

interface SelectedWalkInRoomLine extends WalkInBookingRoomLineInput {
  roomNumber: string;
  roomLabel: string;
  roomTypeLabel: string;
  ratePlanLabel: string;
  lineTotal?: number | null;
  bedTypeName?: string | null;
  floorName?: string | null;
  housekeepingStatus?: string | null;
  occupancyStatus?: string | null;
}

interface AlternativeRoomTypeSnapshot {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children: number;
  infants: number;
  roomTypeId: string;
  ratePlanId: string | null;
}

interface AvailabilitySnapshot extends AlternativeRoomTypeSnapshot {
  roomHoldToken: string | null;
}

interface GuestSearchPayload {
  query: string;
  kind: GuestSearchKind;
  mobileNumber: string | null;
  documentNumber: string | null;
}

type IdProofKind = 'image' | 'pdf' | 'file';
type IdProofSource = 'file' | 'camera';
type WalkInReturnQueryParams = Record<string, string | number | boolean | null | undefined>;

interface WalkInReturnTarget {
  route: string;
  queryParams?: WalkInReturnQueryParams;
}

interface IdProofPreview {
  fileName: string;
  mimeType: string;
  sizeLabel: string;
  previewUrl: string;
  kind: IdProofKind;
  source: IdProofSource;
  status: 'Selected' | 'Uploading' | 'Uploaded';
}

type WalkInPageTransition = 'enter-down' | 'exit-up' | null;

const WALK_IN_EXIT_ANIMATION_MS = 280;

@Component({
  selector: 'app-walk-in-booking-page',
  standalone: true,
  imports: [CommonModule, FormsModule, CommonDrawerComponent],
  template: `
    <section
      class="walk-in-page"
      [class.walk-in-page--enter-down]="pageTransition === 'enter-down'"
      [class.walk-in-page--exit-up]="pageTransition === 'exit-up'"
    >
      <section
        class="walk-in-command-ribbon pms-command-ribbon"
        [class.walk-in-command-ribbon--collapsed]="ribbonCollapsed"
        [attr.aria-label]="t('frontOffice.walkIn.title', 'Walk-in Booking') + ' commands'"
      >
        <section class="walk-in-ribbon-inner">
          <section class="walk-in-ribbon-group walk-in-ribbon-group-front-office">
            <button
              type="button"
              class="walk-in-ribbon-command walk-in-ribbon-command--secondary"
              [attr.aria-label]="t('common.exit', 'Exit')"
              [attr.title]="ribbonCollapsed ? t('common.exit', 'Exit') : null"
              (click)="cancel()"
              [disabled]="isLoading"
            >
              <span class="walk-in-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/close.svg" alt="" /></span>
              <span class="walk-in-ribbon-label">{{ t('common.exit', 'Exit') }}</span>
            </button>
            <span class="walk-in-ribbon-group-title">{{ t('nav.front-office', 'Front Office') }}</span>
          </section>

          <section class="walk-in-ribbon-group walk-in-ribbon-group-booking">
            <button
              type="button"
              class="walk-in-ribbon-command walk-in-ribbon-command--accent"
              [attr.aria-label]="t('frontOffice.walkIn.saveAsReservation', 'Save as Reservation')"
              [attr.title]="ribbonCollapsed ? t('frontOffice.walkIn.saveAsReservation', 'Save as Reservation') : null"
              (click)="submit('SaveAsReservation')"
              [disabled]="isLoading"
            >
              <span class="walk-in-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/save.svg" alt="" /></span>
              <span class="walk-in-ribbon-label">{{ t('frontOffice.walkIn.saveAsReservation', 'Save as Reservation') }}</span>
            </button>
            <button
              type="button"
              class="walk-in-ribbon-command walk-in-ribbon-command--secondary"
              [attr.aria-label]="t('frontOffice.newReservation.confirmBooking', 'Confirm Booking')"
              [attr.title]="ribbonCollapsed ? t('frontOffice.newReservation.confirmBooking', 'Confirm Booking') : null"
              (click)="submit('ConfirmBooking')"
              [disabled]="isLoading"
            >
              <span class="walk-in-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/booking.svg" alt="" /></span>
              <span class="walk-in-ribbon-label">{{ t('frontOffice.newReservation.confirmBooking', 'Confirm Booking') }}</span>
            </button>
            <button
              type="button"
              class="walk-in-ribbon-command walk-in-ribbon-command--primary walk-in-ribbon-command-wide"
              [attr.aria-label]="t('frontOffice.newReservation.confirmCheckIn', 'Confirm & Check-in')"
              [attr.title]="ribbonCollapsed ? t('frontOffice.newReservation.confirmCheckIn', 'Confirm & Check-in') : null"
              (click)="submit('ConfirmAndCheckIn')"
              [disabled]="isLoading || !isReadyForCheckIn()"
            >
              <span class="walk-in-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/check-in.svg" alt="" /></span>
              <span class="walk-in-ribbon-label">{{ t('frontOffice.newReservation.confirmCheckIn', 'Confirm & Check-in') }}</span>
            </button>
            <span class="walk-in-ribbon-group-title">{{ t('frontOffice.walkIn.title', 'Walk-in Booking') }}</span>
          </section>

          <section class="walk-in-ribbon-group walk-in-ribbon-group-view">
            <button
              type="button"
              class="walk-in-ribbon-command walk-in-ribbon-command--secondary walk-in-ribbon-command-wide"
              [attr.aria-label]="summaryRibbonLabel()"
              [attr.title]="ribbonCollapsed ? summaryRibbonLabel() : null"
              [attr.aria-pressed]="summaryPanelOpen"
              (click)="toggleSummaryPanel()"
            >
              <span class="walk-in-ribbon-icon">
                <img [src]="summaryPanelOpen ? 'assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/hide.svg' : 'assets/hotelerp/shell%20tabs%20icon/ribbon%20icons/view.svg'" alt="" />
              </span>
              <span class="walk-in-ribbon-label">{{ summaryRibbonLabel() }}</span>
            </button>
            <span class="walk-in-ribbon-group-title">{{ t('frontOffice.bookingPlanner.views', 'View') }}</span>
          </section>
        </section>

        <button
          type="button"
          class="walk-in-ribbon-collapse"
          [class.walk-in-ribbon-collapse--collapsed]="ribbonCollapsed"
          [attr.aria-expanded]="!ribbonCollapsed"
          [attr.aria-label]="ribbonCollapsed ? t('frontOffice.bookingList.expandRibbon', 'Expand ribbon') : t('frontOffice.bookingList.collapseRibbon', 'Collapse ribbon')"
          [attr.title]="ribbonCollapsed ? t('frontOffice.bookingList.expandRibbon', 'Expand ribbon') : t('frontOffice.bookingList.collapseRibbon', 'Collapse ribbon')"
          (click)="toggleRibbon()"
        >
          <span aria-hidden="true"></span>
        </button>
      </section>

      <header class="page-header">
        <div class="header-copy">
          <h1>{{ t('frontOffice.walkIn.title', 'Walk-in Booking') }}</h1>
          <p>{{ t('frontOffice.walkIn.subtitle', 'Front desk check-in') }}</p>
        </div>
        <div class="header-side">
          <div class="status-strip">
            <span>{{ t('frontOffice.common.status', 'Status') }}: <strong>{{ result?.bookingStatus ? label(result?.bookingStatus, 'booking') : t('frontOffice.common.new', 'New') }}</strong></span>
            <span>{{ t('frontOffice.common.booking', 'Booking') }}: <strong>{{ result?.bookingNumber || '--' }}</strong></span>
          </div>
          <div class="quick-strip">
            <span class="quick-chip stay-chip">{{ staySummaryLabel() }}</span>
            <div class="guest-quick-chip" [class.ready]="isGuestReady()">
              <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
              <strong>{{ guestKpiLabel() }}</strong>
              <button type="button" class="secondary-btn" (click)="openGuestDrawer()">
                {{ isGuestReady() ? t('common.change', 'Change') : t('frontOffice.walkIn.getGuest', 'Get Guest') }}
              </button>
            </div>
            <span class="quick-chip" [class.ready]="selectedRoomCount() > 0">{{ selectedRoomsKpiLabel() }}</span>
            <span class="quick-chip" [class.ready]="quote !== null">{{ quote ? money(quote.grandTotal) : t('frontOffice.walkIn.pricePending', 'Price pending') }}</span>
          </div>
          <div class="workflow-strip" [class.ready]="isReadyForCheckIn()">
            <strong>{{ actionStatusTitle() }}</strong>
            <span>{{ actionStatusDetail() }}</span>
          </div>
        </div>
      </header>

      @if (errors.length) {
        <div class="alert error" [class.alert-compact]="hasRoomAvailabilityAlert()">
          <div class="alert-copy">
          @for (error of errors; track error) {
            <div>{{ error }}</div>
          }
          </div>
          @if (hasRoomAvailabilityAlert()) {
            <button type="button" class="secondary-btn" (click)="refreshRooms()" [disabled]="isLoading || !canAutoCheckAvailability()">
              {{ t('frontOffice.walkIn.recheckRooms', 'Recheck Rooms') }}
            </button>
          }
        </div>
      }

      @if (result) {
        <div class="success-dialog">
          <div>
            <h2>{{ t('frontOffice.walkIn.completedTitle', 'Walk-in Check-in Completed') }}</h2>
            <dl>
              <div><dt>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</dt><dd>{{ result.bookingNumber }}</dd></div>
              <div><dt>{{ t('frontOffice.common.guest', 'Guest') }}</dt><dd>{{ result.guestName }}</dd></div>
              <div><dt>{{ t('frontOffice.common.room', 'Room') }}</dt><dd>{{ result.roomNumber || selectedRoomLabel() || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ result.checkInDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ result.checkoutDate }}</dd></div>
              <div><dt>{{ t('payment.status', 'Payment Status') }}</dt><dd>{{ label(result.paymentStatus, 'payment') }}</dd></div>
              <div><dt>{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</dt><dd>{{ label(result.bookingStatus, 'booking') }}</dd></div>
            </dl>
          </div>
          <div class="dialog-actions">
            <button type="button" class="primary-btn" (click)="viewBooking()">{{ t('frontOffice.bookingList.viewFullBooking', 'View Booking') }}</button>
            <button type="button" class="secondary-btn" (click)="printRegistrationCard()">{{ t('frontOffice.walkIn.printRegistrationCard', 'Print Registration Card') }}</button>
            <button type="button" class="secondary-btn" (click)="printReceipt()">{{ t('frontOffice.walkIn.printReceipt', 'Print Receipt') }}</button>
            <button type="button" class="secondary-btn" (click)="createAnother()">{{ t('frontOffice.walkIn.createAnother', 'Create Another Walk-in') }}</button>
          </div>
        </div>
      }

      <app-common-drawer
        [open]="guestDrawerOpen"
        [title]="t('frontOffice.walkIn.searchGuest', 'Search Guest')"
        [subtitle]="guestSearchStatusLabel()"
        [primaryActionLabel]="t('frontOffice.walkIn.searchExistingGuest', 'Search Existing Guest')"
        [primaryActionDisabled]="isLoading || !guestSearch.query.trim()"
        [closeLabel]="t('common.close', 'Close')"
        (closed)="closeGuestDrawer()"
        (primaryAction)="searchGuest()"
      >
        <button drawer-actions type="button" (click)="clearGuestSearch()" [disabled]="isLoading && !guestSearch.query">
          {{ t('common.clear', 'Clear') }}
        </button>

        <section class="guest-drawer-body">
          <div class="smart-search-row">
            <label class="smart-search-field">
              <span>{{ t('frontOffice.walkIn.searchGuest', 'Search Guest') }}</span>
              <div class="smart-search-control">
                <input
                  name="guestSmartSearch"
                  [(ngModel)]="guestSearch.query"
                  (ngModelChange)="guestSearchInputChanged($event)"
                  (keyup.enter)="searchGuest()"
                  placeholder="Mobile, document, name, email"
                  autocomplete="off"
                />
                <strong>{{ guestSearchTypeLabel() }}</strong>
              </div>
            </label>
          </div>

          @if (guestSearchMessage) {
            <div class="guest-search-message">{{ guestSearchMessage }}</div>
          }
          @if (request.guest.guestId) {
            <div class="selected-guest-card" [class.blacklisted]="selectedGuestIsBlacklisted">
              <div>
                <strong>{{ selectedGuestLabel() }}</strong>
                <span>{{ request.guest.mobileNumber || request.guest.email || t('frontOffice.common.noMobile', 'No mobile') }}</span>
              </div>
              <button type="button" class="ghost-btn" (click)="clearSelectedGuest()">{{ t('common.clear', 'Clear') }}</button>
            </div>
          }
          @if (guestMatches.length) {
            <div class="match-list">
              @for (guest of guestMatches; track guest.guestId) {
                <button type="button" (click)="selectGuestFromDrawer(guest)">
                  <span class="guest-match-main">
                    <strong>{{ guestDisplayName(guest) }}</strong>
                    <small>{{ guest.mobileNumber || guest.email || t('frontOffice.common.noMobile', 'No mobile') }}</small>
                  </span>
                  <span class="guest-match-meta">{{ guestDocumentLabel(guest) || guest.nationality || t('frontOffice.walkIn.existingGuest', 'Existing guest') }}</span>
                  @if (guest.isBlacklisted) {
                    <em>{{ t('frontOffice.common.blacklisted', 'Blacklisted') }}</em>
                  }
                </button>
              }
            </div>
          }
        </section>
      </app-common-drawer>

      <div class="workspace" [class.summary-open]="summaryPanelOpen">
        <main class="form-surface">
          <section class="section-block">
            <div class="section-heading">
              <div>
                <h2>{{ t('frontOffice.walkIn.stayRoom', 'Stay & Room') }}</h2>
                <span class="section-note">{{ availabilityStatusLabel() }}</span>
              </div>
              <div class="button-row">
                <button type="button" class="secondary-btn" (click)="refreshRooms()" [disabled]="isLoading || !canAutoCheckAvailability()">{{ t('frontOffice.walkIn.recheckRooms', 'Recheck Rooms') }}</button>
              </div>
            </div>
            <div class="form-grid four">
              <label>
                <span>{{ t('frontOffice.common.checkInDate', 'Check-in Date') }} <span class="required-mark">*</span></span>
                <input name="checkInDate" type="date" [(ngModel)]="request.checkInDate" (ngModelChange)="stayAvailabilityChanged('checkInDate')" [class.control-invalid]="hasInvalidField('checkInDate')" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.checkInTime', 'Check-in Time') }}</span>
                <input name="checkInTime" type="time" [(ngModel)]="request.checkInTime" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.checkoutDate', 'Checkout Date') }} <span class="required-mark">*</span></span>
                <input name="checkoutDate" type="date" [(ngModel)]="request.checkoutDate" (ngModelChange)="stayAvailabilityChanged('checkoutDate')" [class.control-invalid]="hasInvalidField('checkoutDate')" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.nights', 'Nights') }}</span>
                <input [value]="nights()" readonly />
              </label>
              <label>
                <span>{{ t('frontOffice.common.adults', 'Adults') }} <span class="required-mark">*</span></span>
                <input name="adults" type="number" min="1" [(ngModel)]="request.adults" (ngModelChange)="stayAvailabilityChanged('adults')" [class.control-invalid]="hasInvalidField('adults')" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.children', 'Children') }}</span>
                <input name="children" type="number" min="0" [(ngModel)]="request.children" (ngModelChange)="stayAvailabilityChanged('children')" [class.control-invalid]="hasInvalidField('children')" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.infants', 'Infants') }}</span>
                <input name="infants" type="number" min="0" [(ngModel)]="request.infants" (ngModelChange)="stayAvailabilityChanged('infants')" [class.control-invalid]="hasInvalidField('infants')" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.extraBedCount', 'Extra Bed Count') }}</span>
                <input name="extraBedCount" type="number" min="0" [(ngModel)]="request.extraBedCount" (ngModelChange)="quoteInputChanged('extraBedCount')" [class.control-invalid]="hasInvalidField('extraBedCount')" />
              </label>
              <label>
                <span>{{ t('roomMaster.roomType', 'Room Type') }} <span class="required-mark">*</span></span>
                <select name="roomTypeId" [(ngModel)]="request.roomTypeId" (ngModelChange)="roomTypeChanged()" [class.control-invalid]="hasInvalidField('roomTypeId')">
                  <option value="">{{ t('frontOffice.common.selectRoomType', 'Select room type') }}</option>
                  @for (roomType of roomTypes; track roomType.id) {
                    <option [ngValue]="roomType.id">{{ roomTypeDisplayName(roomType) }}</option>
                  }
                </select>
              </label>
              <label>
                <span>{{ t('frontOffice.walkIn.availableRoom', 'Available Room') }} <span class="required-mark">*</span></span>
                <select name="roomId" [(ngModel)]="request.roomId" (ngModelChange)="roomSelectionChanged()" [disabled]="availabilityLoading || !request.roomTypeId" [class.control-invalid]="hasInvalidField('roomId')">
                  <option [ngValue]="null">{{ roomDropdownPlaceholder() }}</option>
                  @for (room of availableRooms; track room.roomId) {
                    <option [ngValue]="room.roomId">{{ roomDisplayLabel(room) }}</option>
                  }
                </select>
              </label>
              <label>
                <span>{{ t('frontOffice.common.ratePlan', 'Rate Plan') }} <span class="required-mark">*</span></span>
                <select name="ratePlanId" [(ngModel)]="request.ratePlanId" (ngModelChange)="quoteInputChanged('ratePlanId')" [class.control-invalid]="hasInvalidField('ratePlanId')">
                  <option value="">{{ t('frontOffice.common.selectRatePlan', 'Select rate plan') }}</option>
                  @for (ratePlan of ratePlans; track ratePlan.id) {
                    <option [ngValue]="ratePlan.id">{{ ratePlan.name }}</option>
                  }
                </select>
              </label>
              <div class="room-add-inline">
                <label class="check-row">
                  <input name="extraBedRequired" type="checkbox" [(ngModel)]="request.extraBedRequired" (ngModelChange)="quoteInputChanged('extraBedCount')" />
                  <span>{{ t('frontOffice.walkIn.extraBed', 'Extra Bed') }}</span>
                </label>
                <button type="button" class="secondary-btn" (click)="addSelectedRoomLine()" [disabled]="isLoading || !canAddSelectedRoomLine()">
                  {{ t('frontOffice.walkIn.addRoom', 'Add Room') }}
                </button>
              </div>
            </div>
            @if (selectedRoomLines.length) {
              <div class="selected-rooms-table" aria-label="Selected rooms">
                <div class="selected-rooms-head">
                  <strong>{{ t('frontOffice.walkIn.roomsAdded', 'Rooms Added') }}</strong>
                  <span>{{ t('frontOffice.walkIn.roomsAddedCount', '{count} rooms added', { count: selectedRoomLines.length }) }} - {{ t('frontOffice.walkIn.sameBookingSameGuest', 'Same booking and primary guest') }}</span>
                </div>
                @for (line of selectedRoomLines; track line.roomId) {
                  <div class="selected-room-row">
                    <div class="selected-room-main">
                      <strong>{{ line.roomNumber }} | {{ line.roomTypeLabel }}</strong>
                      <span>{{ line.ratePlanLabel || t('frontOffice.common.ratePlan', 'Rate Plan') }}</span>
                    </div>
                    <span class="selected-room-occupancy">{{ line.adults }} {{ t('frontOffice.common.adults', 'Adults') }} | {{ line.children }} {{ t('frontOffice.common.children', 'Children') }}</span>
                    @if (line.lineTotal !== undefined && line.lineTotal !== null) {
                      <span class="selected-room-price">{{ money(line.lineTotal) }}</span>
                    }
                    <em>{{ line.housekeepingStatus || 'Clean' }}{{ line.floorName ? ' | ' + line.floorName : '' }}</em>
                    <button type="button" class="ghost-btn" (click)="removeSelectedRoomLine(line.roomId)">{{ t('common.remove', 'Remove') }}</button>
                  </div>
                }
              </div>
            } @else {
              <div class="room-cart-hint">
                {{ t('frontOffice.walkIn.addRoomsHint', 'Add each physical room needed for this walk-in.') }}
              </div>
            }
            <label class="full-field">
              <span>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</span>
              <textarea name="specialRequest" rows="2" [(ngModel)]="request.specialRequest"></textarea>
            </label>
            @if (selectedRoomStatusCard(); as room) {
              <div class="selected-room-card">
                <strong>{{ roomDisplayLabel(room) }}</strong>
                <span>{{ selectedRoomStatusText(room) }}</span>
              </div>
            }
            @if (alternativesLoading) {
              <div class="alternative-room-panel">
                <strong>{{ t('frontOffice.walkIn.checkingAlternatives', 'Checking other room types...') }}</strong>
              </div>
            }
            @if (alternativeRoomTypes.length) {
              <div class="alternative-room-panel">
                <div>
                  <strong>{{ t('frontOffice.walkIn.otherRoomTypesAvailable', 'Other room types available now') }}</strong>
                  <span>{{ t('frontOffice.walkIn.selectAlternativeRoomType', 'Select one to continue with a clean vacant room.') }}</span>
                </div>
                <div class="alternative-room-list">
                  @for (suggestion of alternativeRoomTypes; track suggestion.roomTypeId) {
                    <button type="button" (click)="selectRoomTypeSuggestion(suggestion)">
                      <strong>{{ suggestion.roomTypeLabel }}</strong>
                      <span>{{ suggestion.availableRooms.length }} {{ t('frontOffice.common.rooms', 'rooms') }} - {{ roomDisplayLabel(suggestion.availableRooms[0]) }}</span>
                    </button>
                  }
                </div>
              </div>
            }
          </section>

          <section class="section-block">
            <div class="section-heading">
              <div>
                <h2>{{ t('frontOffice.walkIn.guestIdProof', 'Guest & ID Proof') }}</h2>
                <span class="section-note">{{ guestIdentityStatusLabel() }}</span>
              </div>
            </div>
            <div class="guest-id-layout">
              <div class="form-cluster">
                <div class="cluster-heading">
                  <strong>{{ t('frontOffice.walkIn.guestDetails', 'Guest Details') }}</strong>
                  <span>{{ t('frontOffice.walkIn.primaryGuest', 'Primary guest') }}</span>
                </div>
                <div class="form-grid three">
                  <label>
                    <span>{{ t('frontOffice.common.firstName', 'First Name') }} <span class="required-mark">*</span></span>
                    <input name="firstName" [(ngModel)]="request.guest.firstName" (ngModelChange)="clearFieldError('guest.firstName')" [class.control-invalid]="hasInvalidField('guest.firstName')" />
                  </label>
                  <label>
                    <span>{{ t('frontOffice.common.lastName', 'Last Name') }}</span>
                    <input name="lastName" [(ngModel)]="request.guest.lastName" />
                  </label>
                  <label>
                    <span>{{ t('frontOffice.common.mobileNumber', 'Mobile Number') }} <span class="required-mark">*</span></span>
                    <input name="mobileNumber" [(ngModel)]="request.guest.mobileNumber" (ngModelChange)="clearFieldError('guest.mobileNumber')" [class.control-invalid]="hasInvalidField('guest.mobileNumber')" />
                  </label>
                  <label>
                    <span>{{ t('frontOffice.common.email', 'Email') }}</span>
                    <input name="email" type="email" [(ngModel)]="request.guest.email" />
                  </label>
                  <label>
                    <span>{{ t('frontOffice.common.gender', 'Gender') }}</span>
                    <select name="gender" [(ngModel)]="request.guest.gender">
                      <option [ngValue]="null">{{ t('common.select', 'Select') }}</option>
                      <option value="Male">{{ t('frontOffice.gender.male', 'Male') }}</option>
                      <option value="Female">{{ t('frontOffice.gender.female', 'Female') }}</option>
                      <option value="Other">{{ t('frontOffice.gender.other', 'Other') }}</option>
                      <option value="PreferNotToSay">{{ t('frontOffice.gender.preferNotToSay', 'Prefer not to say') }}</option>
                    </select>
                  </label>
                  <label>
                    <span>{{ t('frontOffice.common.dateOfBirth', 'Date of Birth') }}</span>
                    <input name="dateOfBirth" type="date" [(ngModel)]="request.guest.dateOfBirth" (ngModelChange)="clearFieldError('guest.dateOfBirth')" [class.control-invalid]="hasInvalidField('guest.dateOfBirth')" />
                  </label>
                  <label>
                    <span>{{ t('frontOffice.common.nationality', 'Nationality') }}</span>
                    <input name="nationality" [(ngModel)]="request.guest.nationality" />
                  </label>
                  <label>
                    <span>{{ t('frontOffice.common.vehicleNumber', 'Vehicle Number') }}</span>
                    <input name="vehicleNumber" [(ngModel)]="request.vehicleNumber" />
                  </label>
                </div>
              </div>

              <div class="form-cluster">
                <div class="cluster-heading">
                  <strong>{{ t('frontOffice.walkIn.identityProof', 'Identity Proof') }}</strong>
                  <span>{{ t('frontOffice.walkIn.verifyBeforeCheckIn', 'Verify before check-in') }}</span>
                </div>
                <div class="form-grid two document-grid">
                  <label>
                    <span>{{ t('frontOffice.common.documentType', 'Document Type') }} <span class="required-mark">*</span></span>
                    <select name="documentTypeId" [(ngModel)]="request.guest.documentTypeId" (ngModelChange)="documentTypeChanged()" [class.control-invalid]="hasInvalidField('guest.documentTypeId')">
                      <option [ngValue]="null">{{ t('frontOffice.common.selectDocument', 'Select document') }}</option>
                      @for (documentType of documentTypes; track documentType.id) {
                        <option [ngValue]="documentType.id">{{ documentType.documentTypeName }}</option>
                      }
                    </select>
                  </label>
                  <label>
                    <span>{{ t('frontOffice.common.documentNumber', 'Document Number') }} <span class="required-mark">*</span></span>
                    <input name="documentNumber" [(ngModel)]="request.guest.documentNumber" (ngModelChange)="documentNumberChanged()" [placeholder]="documentNumberPlaceholder()" [class.control-invalid]="hasInvalidField('guest.documentNumber')" />
                  </label>
                  <div class="id-proof-field">
                    <div class="id-proof-heading">
                      <span>{{ t('frontOffice.walkIn.uploadIdProof', 'Upload ID Proof') }}</span>
                      <strong>{{ idProofPreview ? idProofStatusLabel() : t('frontOffice.walkIn.idProofNeeded', 'Needed at check-in') }}</strong>
                    </div>
                    <input #documentFileInput name="documentFile" class="sr-only-file" type="file" accept="application/pdf,image/jpeg,image/png,image/webp,.pdf,.jpg,.jpeg,.png,.webp" (change)="idProofSelected($event, 'file')" />
                    <input #documentCameraInput name="documentCameraFile" class="sr-only-file" type="file" accept="image/jpeg,image/png,image/webp" capture="environment" (change)="idProofSelected($event, 'camera')" />

                    @if (!idProofPreview) {
                      <div class="id-proof-empty">
                        <div>
                          <strong>{{ t('frontOffice.walkIn.noIdProofSelected', 'No ID proof selected') }}</strong>
                          <span>{{ t('frontOffice.walkIn.idProofAcceptedFiles', 'PDF, JPEG, PNG, or WebP up to 10 MB') }}</span>
                        </div>
                        <div class="id-proof-actions">
                          <button type="button" class="secondary-btn" (click)="documentFileInput.click()">{{ t('frontOffice.walkIn.chooseFile', 'Choose File') }}</button>
                          <button type="button" class="ghost-btn" (click)="documentCameraInput.click()">{{ t('frontOffice.walkIn.captureCamera', 'Capture from Camera') }}</button>
                        </div>
                      </div>
                    } @else {
                      <div class="id-proof-card">
                        <button type="button" class="id-proof-thumb" (click)="openIdProofPreview()" [attr.aria-label]="t('frontOffice.walkIn.viewIdProof', 'View ID proof')">
                          @if (idProofPreview.kind === 'image') {
                            <img [src]="idProofPreview.previewUrl" [alt]="idProofPreview.fileName" />
                          } @else if (idProofPreview.kind === 'pdf') {
                            <span class="file-badge">PDF</span>
                          } @else {
                            <span class="file-badge">FILE</span>
                          }
                        </button>
                        <div class="id-proof-meta">
                          <strong>{{ documentTypeDisplayName() || t('frontOffice.walkIn.idProofDocument', 'ID proof document') }}</strong>
                          <span>{{ request.guest.documentNumber || t('frontOffice.walkIn.documentNumberPending', 'Document number pending') }}</span>
                          <small>{{ idProofPreview.fileName }} - {{ idProofPreview.sizeLabel }} - {{ idProofStatusLabel() }}</small>
                        </div>
                        <div class="id-proof-card-actions">
                          <button type="button" class="text-btn" (click)="openIdProofPreview()">{{ t('common.view', 'View') }}</button>
                          <button type="button" class="text-btn" (click)="documentFileInput.click()">{{ t('common.replace', 'Replace') }}</button>
                          <button type="button" class="text-btn danger-text" (click)="removeIdProof()">{{ t('common.remove', 'Remove') }}</button>
                        </div>
                      </div>
                    }
                  </div>
                </div>
              </div>

              <div class="form-cluster">
                <div class="cluster-heading">
                  <strong>{{ t('frontOffice.walkIn.addressContact', 'Address') }}</strong>
                  <span>{{ t('frontOffice.walkIn.optionalForWalkIn', 'Optional for walk-in') }}</span>
                </div>
                <div class="form-grid two">
                  <label>
                    <span>{{ t('frontOffice.common.city', 'City') }}</span>
                    <input name="city" [(ngModel)]="request.guest.city" />
                  </label>
                  <label>
                    <span>{{ t('frontOffice.common.state', 'State') }}</span>
                    <input name="state" [(ngModel)]="request.guest.state" />
                  </label>
                </div>
                <label class="full-field">
                  <span>{{ t('frontOffice.common.address', 'Address') }}</span>
                  <textarea name="addressLine" rows="2" [(ngModel)]="request.guest.addressLine"></textarea>
                </label>
              </div>
            </div>
          </section>

          @if (idProofPreviewOpen && idProofPreview) {
            <section class="id-proof-modal-backdrop" role="presentation" (click)="closeIdProofPreview()">
              <section class="id-proof-modal" role="dialog" aria-modal="true" [attr.aria-label]="t('frontOffice.walkIn.idProofPreview', 'ID proof preview')" (click)="$event.stopPropagation()">
                <header>
                  <div>
                    <h2>{{ documentTypeDisplayName() || t('frontOffice.walkIn.idProofPreview', 'ID proof preview') }}</h2>
                    <span>{{ idProofPreview.fileName }}</span>
                  </div>
                  <button type="button" class="ghost-btn" (click)="closeIdProofPreview()">{{ t('common.close', 'Close') }}</button>
                </header>
                <div class="id-proof-preview-body">
                  @if (idProofPreview.kind === 'image') {
                    <img [src]="idProofPreview.previewUrl" [alt]="idProofPreview.fileName" />
                  } @else {
                    <div class="id-proof-file-preview">
                      <span class="file-badge">{{ idProofPreview.kind === 'pdf' ? 'PDF' : 'FILE' }}</span>
                      <strong>{{ idProofPreview.fileName }}</strong>
                      <small>{{ idProofPreview.sizeLabel }} - {{ idProofStatusLabel() }}</small>
                      <a [href]="idProofPreview.previewUrl" target="_blank" rel="noopener">{{ t('frontOffice.walkIn.openFile', 'Open file') }}</a>
                    </div>
                  }
                </div>
                <footer>
                  <button type="button" class="secondary-btn" (click)="documentFileInput.click(); closeIdProofPreview()">{{ t('common.replace', 'Replace') }}</button>
                  <button type="button" class="ghost-btn danger-text" (click)="removeIdProof()">{{ t('common.remove', 'Remove') }}</button>
                </footer>
              </section>
            </section>
          }

          <section class="section-block">
            <div class="section-heading">
              <div>
                <h2>{{ t('frontOffice.common.payment', 'Payment') }}</h2>
                <span class="section-note">{{ paymentStatusLabel() }}</span>
              </div>
              <button type="button" class="secondary-btn" (click)="calculateQuote()" [disabled]="isLoading">{{ quote ? t('frontOffice.common.refreshPrice', 'Refresh Price') : t('frontOffice.common.calculatePrice', 'Calculate Price') }}</button>
            </div>
            <div class="price-strip">
              <div><span>{{ t('frontOffice.common.roomCharges', 'Room Charges') }}</span><strong>{{ money(quote?.roomCharges) }}</strong></div>
              <div><span>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</span><strong>{{ money(quote?.extraBedCharge) }}</strong></div>
              <div><span>{{ t('frontOffice.common.tax', 'Tax') }}</span><strong>{{ money(quote?.tax) }}</strong></div>
              <div class="price-total"><span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span><strong>{{ money(quote?.grandTotal) }}</strong></div>
              <div><span>{{ t('frontOffice.common.advanceRequired', 'Advance Required') }}</span><strong>{{ money(quote?.advanceRequired) }}</strong></div>
              <div class="price-balance"><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong>{{ money(balance()) }}</strong></div>
            </div>
            @if (quote) {
              <div class="token-status" [class.warning]="quoteExpired() || roomHoldExpired()">
                <strong>{{ quoteFreshnessLabel() }}</strong>
                <span>{{ roomHoldStatusLabel() || t('frontOffice.walkIn.roomHoldPending', 'Room hold pending') }}</span>
              </div>
            }
            <div class="payment-shortcuts">
              <button type="button" class="text-btn" (click)="collectAdvance()" [disabled]="!quote || !quote.advanceRequired">{{ t('frontOffice.walkIn.collectAdvance', 'Collect Advance') }}</button>
              <button type="button" class="text-btn" (click)="collectFullAmount()" [disabled]="!quote">{{ t('frontOffice.walkIn.collectFullAmount', 'Collect Full Amount') }}</button>
              <button type="button" class="text-btn" (click)="clearPayment()">{{ t('frontOffice.paymentOption.noPayment', 'No Payment') }}</button>
            </div>
            <div class="form-grid four">
              <label>
                <span>{{ t('frontOffice.common.paymentOption', 'Payment Option') }} <span class="required-mark">*</span></span>
                <select name="paymentOption" [(ngModel)]="request.payment.paymentOption" (ngModelChange)="paymentOptionChanged()" [class.control-invalid]="hasInvalidField('payment.paymentOption')">
                  @for (option of paymentOptions; track option) {
                    <option [ngValue]="option">{{ paymentOptionText(option) }}</option>
                  }
                </select>
              </label>
              <label [class.field-disabled]="paymentCollectionDisabled()">
                <span>{{ t('frontOffice.common.paymentMethod', 'Payment Method') }}</span>
                <select name="paymentMethodId" [(ngModel)]="request.payment.paymentMethodId" (ngModelChange)="paymentMethodChanged()" [disabled]="paymentCollectionDisabled()" [class.control-invalid]="hasInvalidField('payment.paymentMethodId')">
                  <option [ngValue]="null">{{ t('frontOffice.common.selectMethod', 'Select method') }}</option>
                  @for (method of paymentMethods; track method.id) {
                    <option [ngValue]="method.id">{{ method.paymentMethodName }}</option>
                  }
                </select>
              </label>
              <label [class.field-disabled]="paymentCollectionDisabled()">
                <span>{{ t('frontOffice.common.paymentAmount', 'Payment Amount') }}</span>
                <input name="paymentAmount" type="number" min="0" [(ngModel)]="request.payment.paymentAmount" (ngModelChange)="paymentAmountChanged()" [readonly]="paymentCollectionDisabled()" [class.control-invalid]="hasInvalidField('payment.paymentAmount')" />
              </label>
              <div class="derived-mode">
                <span>{{ t('frontOffice.common.paymentMode', 'Payment Mode') }}</span>
                <strong>{{ paymentModeLabel() }}</strong>
              </div>
              <label>
                <span>{{ t('frontOffice.common.transactionReference', 'Transaction Reference') }}</span>
                <input name="transactionReference" [(ngModel)]="request.payment.transactionReference" (ngModelChange)="clearFieldError('payment.transactionReference')" [class.control-invalid]="hasInvalidField('payment.transactionReference')" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.depositAmount', 'Deposit Amount') }}</span>
                <input name="depositAmount" type="number" min="0" [(ngModel)]="request.payment.depositAmount" />
              </label>
              <label class="wide">
                <span>{{ t('frontOffice.common.remarks', 'Remarks') }}</span>
                <input name="paymentRemarks" [(ngModel)]="request.payment.remarks" />
              </label>
            </div>
          </section>
        </main>

        <aside class="summary">
          <div class="summary-heading">
            <h2>{{ t('frontOffice.walkIn.bookingSummary', 'Booking Summary') }}</h2>
            <div class="summary-heading-actions">
              <span [class.ready]="isReadyForCheckIn()">{{ isReadyForCheckIn() ? t('frontOffice.common.ready', 'Ready') : t('frontOffice.common.pending', 'Pending') }}</span>
              <button type="button" class="summary-close ghost-btn" (click)="toggleSummaryPanel()">{{ t('common.close', 'Close') }}</button>
            </div>
          </div>
          <div class="readiness-list">
            <div [class.ready]="isStayReady()"><span>{{ t('frontOffice.walkIn.stayRoom', 'Stay & Room') }}</span><strong>{{ isStayReady() ? t('frontOffice.common.ready', 'Ready') : t('frontOffice.common.needed', 'Needed') }}</strong></div>
            <div [class.ready]="isGuestReady()"><span>{{ t('frontOffice.walkIn.guestId', 'Guest & ID') }}</span><strong>{{ isGuestReady() ? t('frontOffice.common.ready', 'Ready') : t('frontOffice.common.needed', 'Needed') }}</strong></div>
            <div [class.ready]="isPaymentReady()"><span>{{ t('frontOffice.common.payment', 'Payment') }}</span><strong>{{ isPaymentReady() ? t('frontOffice.common.ready', 'Ready') : t('frontOffice.common.review', 'Review') }}</strong></div>
            <div [class.ready]="isReadyForCheckIn()"><span>{{ t('frontOffice.common.checkIn', 'Check-in') }}</span><strong>{{ isReadyForCheckIn() ? t('frontOffice.common.ready', 'Ready') : t('frontOffice.common.pending', 'Pending') }}</strong></div>
          </div>
          <dl>
            <div><dt>{{ t('frontOffice.common.hotel', 'Hotel') }}</dt><dd>{{ lookupName(hotels, request.hotelId) || '--' }}</dd></div>
            <div><dt>{{ t('frontOffice.common.room', 'Room') }}</dt><dd>{{ selectedRoomsSummaryLabel() }}</dd></div>
            <div><dt>{{ t('frontOffice.common.guest', 'Guest') }}</dt><dd>{{ request.guest.firstName || '--' }} {{ request.guest.lastName || '' }}</dd></div>
            <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ request.checkInDate }}</dd></div>
            <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ request.checkoutDate }}</dd></div>
            <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ nights() }}</dd></div>
            <div><dt>{{ t('frontOffice.common.total', 'Total') }}</dt><dd>{{ money(quote?.grandTotal) }}</dd></div>
            <div><dt>{{ t('frontOffice.common.paid', 'Paid') }}</dt><dd>{{ money(request.payment.paymentAmount) }}</dd></div>
            <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(balance()) }}</dd></div>
          </dl>
        </aside>
      </div>
    </section>
  `,
  styles: [`
    :host { display: table-cell; width: auto; height: calc(100vh - 60px); min-height: 0; vertical-align: top; }
    .walk-in-page {
      --ink: #142033;
      --muted: #5d6b7d;
      --line: #d8e0ea;
      --surface: #ffffff;
      --soft: #f6f8fb;
      --navy: #092f57;
      --green: #146c57;
      --gold: #b7811e;
      --blue: #1f5e99;
      display: flex;
      flex-direction: column;
      gap: 12px;
      height: calc(100vh - 60px);
      min-height: 0;
      padding: 14px 16px;
      color: var(--ink);
      background: #edf1f5;
      overflow: hidden;
      will-change: transform, opacity;
    }
    .walk-in-page--enter-down {
      animation: walkInSlideDown 420ms cubic-bezier(0.18, 0.9, 0.22, 1) both;
    }
    .walk-in-page--exit-up {
      animation: walkInSlideUp 280ms cubic-bezier(0.4, 0, 0.2, 1) both;
      pointer-events: none;
    }
    @keyframes walkInSlideDown {
      from {
        opacity: 0.2;
        transform: translateY(-100%) scale(0.99);
      }
      to {
        opacity: 1;
        transform: translateY(0) scale(1);
      }
    }
    @keyframes walkInSlideUp {
      from {
        opacity: 1;
        transform: translateY(0);
      }
      to {
        opacity: 0.2;
        transform: translateY(-100%) scale(0.99);
      }
    }
    @media (prefers-reduced-motion: reduce) {
      .walk-in-page--enter-down,
      .walk-in-page--exit-up {
        animation: none;
      }
    }
    .walk-in-command-ribbon {
      position: relative;
      z-index: 5;
      display: block;
      flex: 0 0 104px;
      height: 104px;
      min-height: 104px;
      overflow: visible;
      border-bottom: 1px solid #bcc7cf;
      background: linear-gradient(180deg, #ffffff 0%, #fbfdff 64%, #f4f8fb 100%);
      box-shadow: 0 2px 6px rgba(15, 31, 51, 0.14);
      transition: flex-basis 160ms ease, height 160ms ease, min-height 160ms ease;
    }
    .walk-in-ribbon-inner {
      display: flex;
      height: 100%;
      min-width: 0;
      padding-right: 22px;
    }
    .walk-in-ribbon-group {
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
    .walk-in-ribbon-group::before {
      position: absolute;
      top: 0;
      right: 10px;
      left: 10px;
      height: 2px;
      border-radius: 0 0 2px 2px;
      background: linear-gradient(90deg, rgba(0, 122, 195, 0.18) 0%, rgba(0, 122, 195, 0.05) 100%);
      content: "";
    }
    .walk-in-ribbon-group-front-office {
      min-width: 122px;
      justify-content: center;
    }
    .walk-in-ribbon-group-booking {
      min-width: 198px;
      justify-content: center;
    }
    .walk-in-ribbon-group-view {
      min-width: 90px;
      justify-content: center;
    }
    .walk-in-ribbon-group-title {
      position: absolute;
      right: 0;
      bottom: 4px;
      left: 0;
      color: #0b5c8a;
      font-size: 11px;
      font-weight: 800;
      line-height: 1;
      text-align: center;
      text-shadow: 0 1px 0 rgba(255, 255, 255, 0.9);
    }
    .walk-in-ribbon-command {
      display: flex;
      width: 52px;
      height: 74px;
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
    .walk-in-ribbon-command-wide {
      width: 66px;
    }
    .walk-in-ribbon-command:hover:not(:disabled),
    .walk-in-ribbon-command:focus-visible {
      border-color: #c7dde9;
      background: linear-gradient(180deg, rgba(239, 247, 252, 0.98) 0%, rgba(225, 239, 248, 0.94) 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.92), 0 1px 3px rgba(15, 31, 51, 0.08);
      outline: none;
      transform: translateY(-1px);
    }
    .walk-in-ribbon-command:disabled {
      cursor: default;
      opacity: 0.58;
      transform: none;
    }
    .walk-in-ribbon-icon {
      display: grid;
      place-items: center;
      width: 38px;
      height: 38px;
      margin-bottom: 2px;
      border: 1px solid #b8d6e5;
      border-radius: 3px;
      background: linear-gradient(180deg, #ffffff 0%, #f5fbfd 45%, #e6f5fb 100%);
      box-shadow: inset 0 1px 0 #fff, 0 1px 1px rgba(0, 0, 0, 0.08);
    }
    .walk-in-ribbon-icon img {
      width: 24px;
      height: 24px;
      display: block;
    }
    .walk-in-ribbon-command--primary .walk-in-ribbon-icon {
      border-color: #9fc6dc;
      background: linear-gradient(180deg, #ffffff 0%, #eff8ff 54%, #dbeef9 100%);
    }
    .walk-in-ribbon-command--primary .walk-in-ribbon-label {
      color: #0a5e8d;
    }
    .walk-in-ribbon-command--accent .walk-in-ribbon-icon {
      border-color: #b7d8c2;
      background: linear-gradient(180deg, #ffffff 0%, #f3fbf5 54%, #e2f2e7 100%);
    }
    .walk-in-ribbon-command--accent .walk-in-ribbon-label {
      color: #1c6e43;
    }
    .walk-in-ribbon-command--secondary .walk-in-ribbon-icon {
      border-color: #d3dde4;
      background: linear-gradient(180deg, #ffffff 0%, #f7fafc 54%, #edf3f7 100%);
    }
    .walk-in-ribbon-command--secondary .walk-in-ribbon-label {
      color: #36536a;
    }
    .walk-in-ribbon-label {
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
    .walk-in-ribbon-collapse {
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
    .walk-in-ribbon-collapse span {
      position: absolute;
      right: 12px;
      top: 3px;
      width: 0;
      height: 0;
      border-right: 4px solid transparent;
      border-left: 4px solid transparent;
      border-bottom: 5px solid #007ac3;
    }
    .walk-in-ribbon-collapse--collapsed span {
      top: 23px;
      border-top: 5px solid #007ac3;
      border-bottom: 0;
    }
    .walk-in-command-ribbon--collapsed {
      height: 54px;
      min-height: 54px;
      flex-basis: 54px;
      border-bottom: 1px solid #bcc7cf;
      box-shadow: none;
    }
    .walk-in-command-ribbon--collapsed .walk-in-ribbon-group {
      min-width: auto;
      height: 53px;
      align-items: center;
      gap: 5px;
      padding: 5px 7px;
    }
    .walk-in-command-ribbon--collapsed .walk-in-ribbon-command {
      width: 46px;
      height: 44px;
      justify-content: center;
      padding: 0;
      overflow: visible;
    }
    .walk-in-command-ribbon--collapsed .walk-in-ribbon-icon {
      width: 36px;
      height: 36px;
      margin: 0;
    }
    .walk-in-command-ribbon--collapsed .walk-in-ribbon-collapse {
      top: 0;
      bottom: auto;
      height: 53px;
      border-left: 1px solid #d7e1e7;
      background: linear-gradient(180deg, #fafcfd 0%, #f1f5f8 100%);
    }
    .walk-in-ribbon-collapse:hover,
    .walk-in-ribbon-collapse:focus-visible {
      background: #edf5f9;
      outline: 2px solid #0097c9;
      outline-offset: -2px;
    }
    .walk-in-command-ribbon--collapsed .walk-in-ribbon-label,
    .walk-in-command-ribbon--collapsed .walk-in-ribbon-group-title,
    .walk-in-command-ribbon--collapsed .walk-in-ribbon-group::before {
      display: none;
    }
    .walk-in-ribbon-command:disabled .walk-in-ribbon-icon {
      border-color: #dbe3e8;
      background: linear-gradient(180deg, #ffffff 0%, #f4f7f9 100%);
      filter: grayscale(0.18) saturate(0.35);
    }
    .walk-in-ribbon-command:not(:disabled):hover .walk-in-ribbon-icon,
    .walk-in-ribbon-command:focus-visible .walk-in-ribbon-icon {
      border-color: #8dbed8;
      background: linear-gradient(180deg, #ffffff 0%, #eef8fd 52%, #dfeff8 100%);
    }
    .page-header, .section-block, .summary, .success-dialog {
      background: var(--surface);
      border: 1px solid var(--line);
      border-radius: 8px;
      box-shadow: 0 10px 24px rgba(20, 32, 51, 0.07);
    }
    .page-header {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: center;
      gap: 12px;
      padding: 14px 16px;
      border-left: 4px solid var(--blue);
      box-shadow: 0 10px 22px rgba(20, 32, 51, 0.08);
    }
    .header-copy { flex: 1 1 220px; min-width: 190px; }
    .header-side { display: flex; flex: 1 1 360px; min-width: 0; flex-direction: column; align-items: flex-end; gap: 8px; }
    h1, h2, p { margin: 0; }
    h1 { font-size: 1.38rem; line-height: 1.2; letter-spacing: 0; color: #071f3a; }
    h2 { font-size: .98rem; line-height: 1.25; letter-spacing: 0; color: #142033; }
    .page-header p { color: var(--muted); margin-top: 3px; font-weight: 600; }
    .status-strip { display: flex; gap: 8px; flex-wrap: wrap; font-size: .86rem; }
    .status-strip span {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      min-height: 28px;
      border: 1px solid #d9e2ee;
      border-radius: 999px;
      background: #f8fafc;
      padding: 0 10px;
      color: #475569;
      font-weight: 700;
    }
    .status-strip strong { color: #071f3a; }
    .quick-strip { display: flex; justify-content: flex-end; gap: 7px; flex-wrap: wrap; align-items: center; }
    .quick-chip { border: 1px solid #d5dce7; border-radius: 999px; background: #f8fafc; color: #475467; font-size: .78rem; font-weight: 800; line-height: 1; padding: 7px 10px; }
    .quick-chip.ready { border-color: #8bc7b8; background: #eefaf5; color: var(--green); }
    .guest-quick-chip {
      display: inline-flex;
      align-items: center;
      gap: 8px;
      min-height: 30px;
      max-width: min(360px, 100%);
      border: 1px solid #d5dce7;
      border-left: 3px solid var(--blue);
      border-radius: 999px;
      background: #f8fafc;
      color: #475467;
      padding: 3px 4px 3px 10px;
      box-shadow: inset 0 -1px 0 rgba(20, 32, 51, 0.04);
    }
    .guest-quick-chip.ready { border-color: #87c9ae; border-left-color: var(--green); background: #ecf9f3; color: var(--green); }
    .guest-quick-chip span {
      color: #667085;
      font-size: .7rem;
      font-weight: 850;
      line-height: 1;
      text-transform: uppercase;
      white-space: nowrap;
    }
    .guest-quick-chip.ready span { color: #2f6f5e; }
    .guest-quick-chip strong {
      min-width: 0;
      max-width: 150px;
      overflow: hidden;
      color: #13243a;
      font-size: .78rem;
      font-weight: 850;
      line-height: 1;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .guest-quick-chip.ready strong { color: var(--green); }
    .guest-quick-chip button {
      min-height: 24px;
      border-color: #c4d3e4;
      border-radius: 999px;
      background: #fff;
      color: #17456f;
      font-size: .74rem;
      padding: 0 10px;
      white-space: nowrap;
    }
    .guest-quick-chip.ready button { border-color: #9bd0c0; color: var(--green); }
    .workflow-strip {
      display: grid;
      gap: 2px;
      align-self: stretch;
      width: min(100%, 420px);
      min-width: 0;
      border: 1px solid #d9e2ee;
      border-left: 3px solid #cbd5e1;
      border-radius: 10px;
      background: #f8fafc;
      padding: 8px 12px;
      color: #5d6b7d;
    }
    .workflow-strip.ready {
      border-color: #b8e2d1;
      border-left-color: var(--green);
      background: #f3fbf7;
      color: #16634f;
    }
    .workflow-strip strong {
      color: #142033;
      font-size: .84rem;
      font-weight: 800;
    }
    .workflow-strip.ready strong {
      color: #155947;
    }
    .workflow-strip span {
      font-size: .76rem;
      font-weight: 700;
    }
    .workspace {
      display: grid;
      grid-template-columns: minmax(0, 1fr);
      gap: 12px;
      align-items: start;
      flex: 1 1 auto;
      min-height: 0;
      padding-right: 4px;
      padding-bottom: 2px;
      overflow-x: hidden;
      overflow-y: auto;
      scrollbar-gutter: stable;
    }
    .workspace.summary-open {
      grid-template-columns: minmax(0, 1fr) 338px;
    }
    .workspace:not(.summary-open) .summary {
      display: none;
    }
    .form-surface { display: flex; flex-direction: column; gap: 10px; min-height: 0; padding-bottom: 4px; counter-reset: walkSection; }
    .section-block {
      position: relative;
      padding: 14px 15px 15px;
      border-left: 4px solid transparent;
    }
    .section-block:nth-of-type(1) { border-left-color: var(--blue); }
    .section-block:nth-of-type(2) { border-left-color: var(--green); }
    .section-block:nth-of-type(3) { border-left-color: var(--gold); }
    .section-block:nth-of-type(4) { border-left-color: #6b7280; }
    .section-heading { display: flex; justify-content: space-between; gap: 10px; align-items: center; margin-bottom: 10px; }
    .section-heading h2 { display: flex; align-items: center; gap: 8px; }
    .section-heading h2::before {
      counter-increment: walkSection;
      content: counter(walkSection);
      display: inline-grid;
      place-items: center;
      width: 22px;
      height: 22px;
      border-radius: 999px;
      background: #e8eef6;
      color: var(--navy);
      font-size: .74rem;
      font-weight: 900;
    }
    .section-note { display: block; margin-top: 4px; color: var(--muted); font-size: .78rem; font-weight: 700; }
    .form-grid { display: grid; gap: 10px; }
    .form-grid.two { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    .form-grid.three { grid-template-columns: repeat(3, minmax(0, 1fr)); }
    .form-grid.four { grid-template-columns: repeat(4, minmax(0, 1fr)); }
    .guest-id-layout { display: grid; gap: 14px; }
    .form-cluster { display: grid; gap: 10px; padding-top: 12px; border-top: 1px solid #e6edf4; }
    .form-cluster:first-child { padding-top: 0; border-top: 0; }
    .cluster-heading { display: flex; justify-content: space-between; gap: 12px; align-items: center; min-height: 22px; }
    .cluster-heading strong { color: #102a43; font-size: .88rem; }
    .cluster-heading span { color: #667085; font-size: .75rem; font-weight: 800; text-align: right; }
    .document-grid .id-proof-field { grid-column: 1 / -1; }
    label { display: flex; flex-direction: column; gap: 5px; font-size: .82rem; color: #435267; font-weight: 650; }
    .required-mark { color: #d92d20; font-weight: 800; }
    input, select, textarea {
      width: 100%;
      border: 1px solid #c7d2df;
      border-radius: 6px;
      min-height: 36px;
      padding: 7px 10px;
      font: inherit;
      color: var(--ink);
      background: #fff;
      box-sizing: border-box;
      transition: border-color .14s ease, box-shadow .14s ease, background-color .14s ease;
    }
    input:focus, select:focus, textarea:focus {
      border-color: #2b6fa9;
      outline: 2px solid rgba(31, 94, 153, 0.16);
      outline-offset: 1px;
      box-shadow: 0 0 0 1px rgba(31, 94, 153, 0.06);
    }
    input[readonly], select:disabled { background: #f4f6f8; color: #667085; cursor: not-allowed; }
    input.control-invalid, select.control-invalid, textarea.control-invalid { border-color: #d92d20; background: #fff5f5; box-shadow: 0 0 0 2px rgba(217, 45, 32, 0.16); }
    input.control-invalid:focus, select.control-invalid:focus, textarea.control-invalid:focus { outline: 2px solid rgba(217, 45, 32, 0.32); outline-offset: 1px; }
    textarea { resize: vertical; }
    .full-field { margin-top: 10px; }
    .wide { grid-column: span 2; }
    .check-row { flex-direction: row; align-items: center; gap: 8px; padding-top: 22px; }
    .check-row input { width: auto; min-height: auto; }
    .room-add-inline { display: flex; align-items: end; gap: 9px; padding-top: 22px; min-width: 0; }
    .room-add-inline .check-row { flex: 1 1 auto; min-width: 0; padding-top: 0; }
    .room-add-inline button { flex: 0 0 auto; white-space: nowrap; }
    .field-disabled span { color: #98a2b3; }
    .derived-mode { display: flex; flex-direction: column; justify-content: end; gap: 5px; min-height: 56px; font-size: .82rem; color: #4b5565; }
    .derived-mode strong { display: flex; align-items: center; min-height: 34px; border: 1px solid #d9dee7; border-radius: 6px; background: #f8fafc; color: #17202a; padding: 6px 9px; box-sizing: border-box; }
    .button-row, .dialog-actions { display: flex; gap: 8px; flex-wrap: wrap; }
    button {
      border-radius: 6px;
      min-height: 36px;
      border: 1px solid transparent;
      padding: 0 13px;
      font-weight: 750;
      cursor: pointer;
      letter-spacing: 0;
      transition: transform .12s ease, box-shadow .12s ease, background-color .12s ease, border-color .12s ease;
    }
    button:hover:not(:disabled) { transform: translateY(-1px); box-shadow: 0 8px 18px rgba(20, 32, 51, 0.12); }
    button:focus-visible { outline: 3px solid rgba(31, 94, 153, 0.22); outline-offset: 2px; }
    button:disabled { opacity: .58; cursor: not-allowed; }
    .primary-btn { background: var(--green); color: white; border-color: #105f4d; box-shadow: 0 7px 16px rgba(20, 108, 87, 0.2); }
    .secondary-btn { background: #f2f6fa; color: #1f2937; border-color: #cbd6e4; }
    .ghost-btn { background: transparent; color: #475467; border-color: #cbd6e4; }
    .smart-search-row { display: grid; grid-template-columns: minmax(0, 1fr) auto; gap: 10px; align-items: end; }
    .guest-drawer-body { display: grid; gap: 10px; }
    .guest-drawer-body .smart-search-row { grid-template-columns: minmax(0, 1fr); }
    .smart-search-field { min-width: 0; }
    .smart-search-control { display: grid; grid-template-columns: minmax(0, 1fr) auto; gap: 8px; align-items: center; min-height: 38px; border: 1px solid #c7d2df; border-radius: 7px; background: #fff; padding: 2px 4px 2px 2px; transition: border-color .14s ease, box-shadow .14s ease; }
    .smart-search-control:focus-within { border-color: #2b6fa9; outline: 2px solid rgba(31, 94, 153, 0.16); outline-offset: 1px; box-shadow: 0 0 0 1px rgba(31, 94, 153, 0.06); }
    .smart-search-control input { min-height: 32px; border: 0; background: transparent; box-shadow: none; outline: 0; }
    .smart-search-control input:focus { border-color: transparent; outline: 0; box-shadow: none; }
    .smart-search-control strong { display: inline-flex; align-items: center; justify-content: center; min-width: 82px; min-height: 28px; border-radius: 999px; background: #eaf2fb; color: #17456f; font-size: .76rem; font-weight: 850; padding: 0 9px; white-space: nowrap; }
    .guest-search-message { margin-top: 9px; border: 1px solid #d8e8f7; border-radius: 7px; background: #f2f7fc; color: #245f90; padding: 9px 11px; font-size: .82rem; font-weight: 700; }
    .selected-guest-card { display: flex; justify-content: space-between; gap: 12px; align-items: center; margin-top: 10px; border: 1px solid #b8e2d1; border-radius: 7px; background: #f3fbf7; padding: 10px 11px; }
    .selected-guest-card div { display: grid; gap: 3px; min-width: 0; }
    .selected-guest-card strong { color: #155947; }
    .selected-guest-card span { color: #477567; font-size: .8rem; font-weight: 700; overflow-wrap: anywhere; }
    .selected-guest-card.blacklisted { border-color: #f3b8ad; background: #fff3f0; }
    .selected-guest-card.blacklisted strong, .selected-guest-card.blacklisted span { color: #8a1f11; }
    .room-cart-hint { margin-top: 10px; border: 1px solid #d9e2ee; border-radius: 7px; background: #f8fafc; color: #667085; padding: 9px 10px; font-size: .8rem; font-weight: 750; }
    .selected-rooms-table {
      display: grid;
      gap: 7px;
      margin-top: 10px;
      border: 1px solid #cfe4dc;
      border-radius: 7px;
      background: #f6fcf9;
      padding: 10px;
    }
    .selected-rooms-head {
      display: flex;
      justify-content: space-between;
      gap: 12px;
      align-items: center;
    }
    .selected-rooms-head strong { color: #155947; }
    .selected-rooms-head span { color: #5b756b; font-size: .78rem; font-weight: 750; text-align: right; }
    .selected-room-row {
      display: grid;
      grid-template-columns: minmax(210px, 1.5fr) minmax(96px, .55fr) minmax(120px, .75fr) auto;
      gap: 10px;
      align-items: center;
      min-height: 46px;
      border: 1px solid #d9ede5;
      border-radius: 6px;
      background: #fff;
      padding: 7px 9px;
    }
    .selected-room-main { display: grid; gap: 2px; min-width: 0; }
    .selected-room-row strong { color: #102a43; overflow-wrap: anywhere; }
    .selected-room-row span, .selected-room-row em { color: #667085; font-size: .78rem; font-style: normal; font-weight: 720; overflow-wrap: anywhere; }
    .selected-room-occupancy { white-space: nowrap; }
    .selected-room-price { color: #064e3b !important; text-align: right; white-space: nowrap; }
    .selected-room-row em { text-align: right; }
    .selected-room-row button { min-height: 30px; padding-inline: 10px; }
    .selected-room-card { display: flex; justify-content: space-between; gap: 12px; align-items: center; margin-top: 10px; border: 1px solid #b6dbcf; border-radius: 7px; background: #f1fbf7; color: #155947; padding: 10px 12px; box-shadow: inset 0 0 0 1px rgba(20, 108, 87, 0.04); }
    .selected-room-card span { color: #477567; font-size: .8rem; font-weight: 700; text-align: right; }
    .alternative-room-panel { display: grid; gap: 9px; margin-top: 10px; border: 1px solid #bfdbfe; border-radius: 7px; background: #eff6ff; color: #1e3a8a; padding: 10px 11px; }
    .alternative-room-panel > div:first-child { display: grid; gap: 3px; }
    .alternative-room-panel span { color: #475569; font-size: .8rem; font-weight: 700; }
    .alternative-room-list { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 8px; }
    .alternative-room-list button { display: grid; gap: 3px; min-height: 48px; background: #fff; border-color: #93c5fd; color: #17202a; text-align: left; }
    .alternative-room-list strong { color: #0f3a6e; }
    .summary { position: sticky; top: 0; padding: 15px; max-height: 100%; overflow: auto; border-top: 3px solid var(--navy); }
    .summary-heading { display: flex; justify-content: space-between; align-items: center; gap: 12px; }
    .summary-heading-actions { display: flex; align-items: center; gap: 8px; }
    .summary-heading span { border: 1px solid #e4e7ec; border-radius: 999px; background: #f8fafc; color: #667085; font-size: .75rem; font-weight: 800; padding: 5px 9px; }
    .summary-heading span.ready { border-color: #87c9ae; background: #ecf9f3; color: #16634f; }
    .summary-close { display: none; min-height: 28px; padding-inline: 9px; }
    .readiness-list { display: grid; gap: 7px; margin-top: 11px; }
    .readiness-list div { display: flex; justify-content: space-between; align-items: center; gap: 10px; border: 1px solid #edf0f4; border-left: 3px solid #cbd5e1; border-radius: 7px; background: #fafbfc; padding: 8px 10px; color: #667085; }
    .readiness-list div.ready { border-color: #b8e2d1; border-left-color: var(--green); background: #f3fbf7; color: #155947; }
    .readiness-list strong { font-size: .78rem; }
    dl { display: flex; flex-direction: column; gap: 8px; margin: 11px 0 0; }
    dl div { display: flex; justify-content: space-between; gap: 14px; border-bottom: 1px solid #edf0f4; padding-bottom: 7px; }
    dt { color: #667085; }
    dd { margin: 0; font-weight: 700; text-align: right; }
    .price-strip { display: grid; grid-template-columns: repeat(auto-fit, minmax(130px, 1fr)); gap: 8px; margin-bottom: 10px; }
    .price-strip div { border: 1px solid #d9dee7; border-radius: 6px; padding: 10px; display: flex; flex-direction: column; gap: 4px; background: #fff; box-shadow: inset 0 -1px 0 rgba(20, 32, 51, 0.03); }
    .price-strip span { color: #667085; font-size: .8rem; }
    .price-strip strong { color: #13243a; font-size: .98rem; }
    .price-total { background: #f5f8fc !important; border-color: #b9c8da !important; }
    .price-balance { background: #fffaf0 !important; border-color: #ead3a4 !important; }
    .price-balance strong { color: #875b10; }
    .token-status { display: flex; justify-content: space-between; gap: 12px; align-items: center; margin: -2px 0 10px; border: 1px solid #b8e2d1; border-radius: 7px; background: #f3fbf7; color: #155947; padding: 9px 11px; font-size: .8rem; font-weight: 750; }
    .token-status span { color: #477567; text-align: right; }
    .token-status.warning { border-color: #f3b8ad; background: #fff3f0; color: #8a1f11; }
    .token-status.warning span { color: #8a1f11; }
    .payment-shortcuts { display: flex; gap: 8px; margin: -2px 0 10px; flex-wrap: wrap; }
    .text-btn { min-height: 30px; border-color: #d2d8e3; background: #fff; color: #245f90; padding-inline: 10px; }
    .text-btn.danger-text, .danger-text { color: #b42318; }
    .sr-only-file { position: absolute; width: 1px; height: 1px; overflow: hidden; opacity: 0; pointer-events: none; }
    .id-proof-field { display: grid; gap: 8px; min-width: 0; }
    .id-proof-heading { display: flex; justify-content: space-between; gap: 10px; align-items: center; color: #435267; font-size: .82rem; font-weight: 650; }
    .id-proof-heading strong { color: #667085; font-size: .74rem; text-transform: uppercase; letter-spacing: 0; }
    .id-proof-empty, .id-proof-card { border: 1px solid #c7d2df; border-radius: 7px; background: #f8fafc; padding: 10px; }
    .id-proof-empty { display: flex; justify-content: space-between; gap: 12px; align-items: center; min-height: 74px; }
    .id-proof-empty div:first-child, .id-proof-meta { display: grid; gap: 4px; min-width: 0; }
    .id-proof-empty strong, .id-proof-meta strong { color: #17202a; }
    .id-proof-empty span, .id-proof-meta span, .id-proof-meta small { color: #667085; font-size: .78rem; font-weight: 700; overflow-wrap: anywhere; }
    .id-proof-actions, .id-proof-card-actions { display: flex; gap: 7px; flex-wrap: wrap; justify-content: flex-end; }
    .id-proof-card { display: grid; grid-template-columns: 92px minmax(0, 1fr) auto; gap: 12px; align-items: center; background: #fff; }
    .id-proof-thumb { display: grid; place-items: center; width: 92px; height: 68px; overflow: hidden; border: 1px solid #d5dce7; border-radius: 6px; background: #eef4fb; padding: 0; }
    .id-proof-thumb img { width: 100%; height: 100%; object-fit: cover; }
    .file-badge { display: inline-flex; align-items: center; justify-content: center; min-width: 44px; min-height: 30px; border-radius: 6px; background: #0f3a6e; color: #fff; font-size: .78rem; font-weight: 900; }
    .id-proof-modal-backdrop { position: fixed; inset: 0; z-index: 900; display: grid; place-items: center; background: rgba(15, 23, 42, .42); padding: 18px; }
    .id-proof-modal { display: flex; flex-direction: column; width: min(780px, 100%); max-height: min(720px, calc(100vh - 36px)); overflow: hidden; border: 1px solid #cbd6e4; border-radius: 8px; background: #fff; box-shadow: 0 24px 60px rgba(15, 23, 42, .28); }
    .id-proof-modal header, .id-proof-modal footer { display: flex; justify-content: space-between; gap: 10px; align-items: center; padding: 12px 14px; border-bottom: 1px solid #e5ebf2; }
    .id-proof-modal footer { justify-content: flex-end; border-top: 1px solid #e5ebf2; border-bottom: 0; }
    .id-proof-modal header div { display: grid; gap: 3px; min-width: 0; }
    .id-proof-modal header span { color: #667085; font-size: .82rem; font-weight: 700; overflow-wrap: anywhere; }
    .id-proof-preview-body { display: grid; place-items: center; min-height: 260px; overflow: auto; background: #f8fafc; padding: 14px; }
    .id-proof-preview-body img { max-width: 100%; max-height: calc(100vh - 210px); object-fit: contain; border-radius: 6px; background: #fff; box-shadow: 0 8px 24px rgba(15, 23, 42, .12); }
    .id-proof-file-preview { display: grid; gap: 10px; justify-items: center; text-align: center; border: 1px solid #d9e2ee; border-radius: 8px; background: #fff; padding: 28px; }
    .id-proof-file-preview a { color: #245f90; font-weight: 800; }
    .match-list { display: grid; gap: 8px; margin-top: 12px; }
    .match-list button { display: grid; grid-template-columns: minmax(0, 1fr) auto auto; justify-content: space-between; gap: 12px; align-items: center; text-align: left; background: #f8fafc; border-color: #d9dee7; color: #17202a; min-height: 48px; }
    .guest-match-main { display: grid; gap: 2px; min-width: 0; }
    .guest-match-main small { color: #667085; font-weight: 700; overflow-wrap: anywhere; }
    .guest-match-meta { color: #475467; font-size: .78rem; font-weight: 750; white-space: nowrap; }
    .match-list em { color: #b42318; font-style: normal; font-weight: 850; white-space: nowrap; }
    .alert { display: flex; justify-content: space-between; gap: 12px; align-items: flex-start; padding: 12px 14px; border-radius: 8px; font-weight: 650; box-shadow: 0 8px 18px rgba(138, 31, 17, 0.08); }
    .alert.error { background: #fff3f0; border: 1px solid #f3b8ad; color: #8a1f11; }
    .alert-copy { display: grid; gap: 3px; min-width: 0; }
    .alert.alert-compact { align-items: center; padding: 8px 10px; }
    .alert.alert-compact .alert-copy div:not(:first-child) { display: none; }
    .alert.alert-compact button { min-height: 30px; white-space: nowrap; }
    .success-dialog { padding: 15px 16px; display: flex; justify-content: space-between; gap: 16px; align-items: flex-start; border-color: #9fd4c3; border-top: 3px solid var(--green); background: #f2fbf7; }
    .success-dialog dl { min-width: 320px; }
    @media (max-width: 1360px) and (min-width: 981px) {
      .workspace { grid-template-columns: 1fr; }
      .workspace.summary-open { grid-template-columns: 1fr; }
      .stay-chip { display: none; }
      .workspace .summary { display: none; }
      .workspace.summary-open .summary {
        display: block;
        position: fixed;
        top: 70px;
        right: 16px;
        bottom: 16px;
        width: min(360px, calc(100vw - 84px));
        max-height: none;
        z-index: 20;
        box-shadow: 0 18px 48px rgba(15, 23, 42, .22);
      }
      .workspace.summary-open .summary-close { display: inline-flex; }
      .room-add-inline { gap: 7px; }
    }
    @media (max-width: 980px) {
      :host { display: block; height: auto; }
      .walk-in-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
      .workspace { grid-template-columns: 1fr; }
      .workspace.summary-open { grid-template-columns: 1fr; }
      .workspace { overflow: visible; padding-right: 0; }
      .summary { position: static; }
      .workspace.summary-open .summary { display: block; }
      .form-grid.three, .form-grid.four { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    }
    @media (max-width: 640px) {
      .walk-in-page { padding: 10px; }
      .page-header, .success-dialog { flex-direction: column; align-items: stretch; }
      .header-side { align-items: flex-start; }
      .status-strip, .quick-strip { justify-content: flex-start; }
      .workflow-strip { min-width: 0; width: 100%; }
      .guest-quick-chip { max-width: 100%; }
      .guest-quick-chip strong { max-width: min(180px, 42vw); }
      .cluster-heading { align-items: flex-start; flex-direction: column; gap: 3px; }
      .cluster-heading span { text-align: left; }
      .id-proof-empty, .id-proof-card { grid-template-columns: 1fr; align-items: stretch; }
      .id-proof-empty { flex-direction: column; align-items: stretch; }
      .id-proof-actions, .id-proof-card-actions { justify-content: flex-start; }
      .id-proof-thumb { width: 100%; height: 120px; }
      .smart-search-row, .match-list button { grid-template-columns: 1fr; align-items: stretch; }
      .guest-match-meta, .match-list em { white-space: normal; }
      .form-grid.two, .form-grid.three, .form-grid.four, .price-strip { grid-template-columns: 1fr; }
      .room-add-inline { align-items: stretch; flex-direction: column; padding-top: 0; }
      .room-add-inline .check-row { padding-top: 0; }
      .room-add-inline button { width: 100%; }
      .selected-rooms-head { align-items: stretch; flex-direction: column; }
      .selected-rooms-head span { text-align: left; }
      .selected-room-row { grid-template-columns: 1fr; align-items: stretch; }
      .selected-room-row em, .selected-room-occupancy, .selected-room-price { text-align: left; white-space: normal; }
      .selected-room-row button { justify-self: start; }
      .selected-room-card { align-items: stretch; flex-direction: column; }
      .wide { grid-column: auto; }
    }
  `],
})
export class WalkInBookingPageComponent implements OnInit, OnDestroy {
  private readonly walkInService = inject(WalkInBookingService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly sourceChannel = inject(SourceChannelService);
  private readonly guestCustomer = inject(GuestCustomerService);
  private readonly billingPromotions = inject(BillingPromotionsService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly translations = inject(TranslationService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: RateInventoryLookup[] = [];
  roomTypes: RateInventoryLookup[] = [];
  ratePlans: RateInventoryLookup[] = [];
  bookingSources: BookingSource[] = [];
  customerTypes: CustomerType[] = [];
  guestTypes: GuestType[] = [];
  documentTypes: DocumentType[] = [];
  paymentMethods: PaymentMethodMaster[] = [];
  availableRooms: WalkInAssignableRoom[] = [];
  selectedRoomLines: SelectedWalkInRoomLine[] = [];
  alternativeRoomTypes: RoomTypeAvailabilitySuggestion[] = [];
  guestMatches: WalkInGuestSearchResult[] = [];
  quote: WalkInQuoteResponse | null = null;
  result: WalkInBookingResponse | null = null;
  errors: string[] = [];
  invalidFields = new Set<string>();
  summaryPanelOpen = false;
  ribbonCollapsed = false;
  pageTransition: WalkInPageTransition = null;
  isLoading = false;
  availabilityLoading = false;
  availabilityChecked = false;
  alternativesLoading = false;
  private availabilityRequestId = 0;
  private autoAvailabilityTimer: ReturnType<typeof setTimeout> | null = null;
  private readonly autoAvailabilityDelayMs = 650;
  private cancelNavigationTimer: ReturnType<typeof setTimeout> | null = null;
  alreadyAddedNoticeRoomId: string | null = null;
  private alreadyAddedNoticeTimer: ReturnType<typeof setTimeout> | null = null;
  private readonly alreadyAddedNoticeMs = 2500;
  private lastAvailabilityKey = '';
  private inFlightAvailabilityKey = '';
  private availabilityRateLimitedUntil = 0;
  private quoteRequestId = 0;
  private quoteRequestInFlight = false;
  private blockedAutoQuoteKey = '';
  private alternativeRequestId = 0;

  readonly paymentOptions: WalkInPaymentOption[] = ['PayNow', 'PayAtHotel', 'NoPayment'];
  readonly paymentModes: WalkInPaymentMode[] = ['Cash', 'Card', 'UPI', 'BankTransfer', 'PaymentGateway', 'PayAtHotel'];

  guestSearch = {
    query: '',
    kind: 'name' as GuestSearchKind,
  };
  guestSearchMessage: string | null = null;
  guestDrawerOpen = false;
  selectedGuestIsBlacklisted = false;
  private lastGuestSearch: GuestSearchPayload | null = null;
  idProofPreview: IdProofPreview | null = null;
  idProofPreviewOpen = false;
  private selectedIdProofFile: File | null = null;
  private walkInReturnTarget: WalkInReturnTarget | null = null;

  request: WalkInBookingRequest = this.emptyRequest();
  private shouldLoadRackAvailability = false;

  ngOnInit(): void {
    this.applyNavigationTransition();
    this.captureWalkInReturnTarget();
    this.registerShellTabs();
    this.initializeSummaryPanelState();
    this.applyRackPrefill();
    this.registerShellFilters();
    this.loadLookups();
  }

  ngOnDestroy(): void {
    this.unregisterShellFilters?.();
    this.shellTabStrip.clear();
    this.clearCancelNavigationTimer();
    this.clearAutoAvailabilityTimer();
    this.clearAlreadyAddedNotice();
    this.clearIdProofPreviewState();
  }

  private applyNavigationTransition(): void {
    const routerWithNavigation = this.router as Router & {
      getCurrentNavigation?: () => { extras?: { state?: Record<string, unknown> } } | null;
    };
    const navigationState = routerWithNavigation.getCurrentNavigation?.()?.extras?.state;
    const historyState = (typeof window !== 'undefined' ? window.history.state : {}) as Record<string, unknown>;
    const transition = navigationState?.['walkInTransition'] ?? historyState['walkInTransition'];

    if (transition === 'drop-forward') {
      this.pageTransition = 'enter-down';
    }
  }

  private captureWalkInReturnTarget(): void {
    const navigationState = this.router.getCurrentNavigation()?.extras.state as Record<string, unknown> | undefined;
    const historyState = (typeof window !== 'undefined' ? window.history.state : {}) as Record<string, unknown>;
    const returnTarget = navigationState?.['walkInReturnTarget'] ?? historyState['walkInReturnTarget'];

    this.walkInReturnTarget = this.normalizeReturnTarget(returnTarget);
  }

  private normalizeReturnTarget(value: unknown): WalkInReturnTarget | null {
    if (!value || typeof value !== 'object' || Array.isArray(value)) {
      return null;
    }

    const route = typeof (value as { route?: unknown }).route === 'string'
      ? (value as { route: string }).route
      : '';
    if (!route) {
      return null;
    }

    const rawQueryParams = (value as { queryParams?: unknown }).queryParams;
    const queryParams = rawQueryParams && typeof rawQueryParams === 'object' && !Array.isArray(rawQueryParams)
      ? rawQueryParams as WalkInReturnQueryParams
      : undefined;

    return { route, queryParams };
  }

  private currentRoutePrefix(): '/admin' | '/owner' {
    return this.router.url.startsWith('/owner/') ? '/owner' : '/admin';
  }

  private defaultExitTarget(): WalkInReturnTarget {
    return {
      route: `${this.currentRoutePrefix()}/dashboard`,
      queryParams: this.request.hotelId ? { hotelId: this.request.hotelId } : undefined,
    };
  }

  private routeCommands(route: string): readonly string[] {
    const segments = route.split('/').filter(Boolean);
    if (!segments.length) {
      return ['/'];
    }

    return [`/${segments[0]}`, ...segments.slice(1)];
  }

  private navigateToTarget(target: WalkInReturnTarget): Promise<boolean> {
    return this.router.navigate(this.routeCommands(target.route), {
      queryParams: target.queryParams,
    });
  }

  private navigateToReturnTarget(): void {
    const fallbackTarget = this.defaultExitTarget();
    const target = this.walkInReturnTarget ?? fallbackTarget;

    void this.navigateToTarget(target)
      .then(navigated => {
        if (!navigated && target.route !== fallbackTarget.route) {
          return this.navigateToTarget(fallbackTarget);
        }
        if (!navigated) {
          this.pageTransition = null;
        }
        return navigated;
      })
      .then(navigated => {
        if (navigated === false) {
          this.pageTransition = null;
        }
      })
      .catch(() => {
        void this.navigateToTarget(fallbackTarget).then(navigated => {
          if (!navigated) {
            this.pageTransition = null;
          }
        }).catch(() => {
          this.pageTransition = null;
        });
      });
  }

  private registerShellTabs(): void {
    this.shellTabStrip.setTabs([
      {
        id: 'walk-in-shell-tab',
        label: this.t('frontOffice.walkIn.title', 'Walk-in Booking'),
        active: true,
        select: () => undefined,
      },
    ]);
  }

  private initializeSummaryPanelState(): void {
    if (typeof window !== 'undefined') {
      this.summaryPanelOpen = window.innerWidth > 1360;
    }
  }

  hotelSelectionChanged(): void {
    this.clearFieldError('hotelId');
    this.request.roomTypeId = '';
    this.request.ratePlanId = '';
    this.clearRoomAndQuoteState();
    this.hotelChanged();
    this.registerShellFilters();
  }

  hotelChanged(): void {
    this.availableRooms = [];
    this.alternativeRoomTypes = [];
    this.clearQuoteState();
    if (!this.request.hotelId) {
      return;
    }

    forkJoin({
      roomTypes: this.rateInventory.listRoomTypeLookups(this.request.hotelId).pipe(catchError(() => of([]))),
      ratePlans: this.rateInventory.listRatePlanLookups(this.request.hotelId).pipe(catchError(() => of([]))),
    }).subscribe(({ roomTypes, ratePlans }) => {
      this.roomTypes = roomTypes;
      this.ratePlans = ratePlans;
      this.ensureRatePlanSelected();
      if (this.shouldLoadRackAvailability && this.request.roomTypeId) {
        this.shouldLoadRackAvailability = false;
        this.checkAvailability();
      }
    });
  }

  searchGuest(): void {
    const payload = this.buildGuestSearchPayload();
    this.clearMessages();
    this.guestSearchMessage = null;
    if (!payload) {
      this.errors = [this.t('frontOffice.walkIn.enterGuestSearch', 'Enter mobile, document, name, or email to search.')];
      return;
    }

    this.lastGuestSearch = payload;
    this.guestMatches = [];
    this.isLoading = true;
    this.walkInService.searchGuests({
      hotelId: this.request.hotelId || null,
      query: payload.query,
      mobileNumber: payload.mobileNumber,
      documentNumber: payload.documentNumber,
    }).subscribe({
      next: guests => {
        this.guestMatches = guests;
        if (!guests.length) {
          this.applySearchValueToDraft(payload);
          this.guestSearchMessage = this.t('frontOffice.walkIn.noExistingGuestContinueNew', 'No existing guest found. Continue as new guest.');
          return;
        }

        const exactMatch = guests.find(guest => this.isExactGuestMatch(guest, payload));
        if (guests.length === 1 && exactMatch && !exactMatch.isBlacklisted) {
          this.selectGuest(exactMatch);
          return;
        }

        this.guestSearchMessage = this.t('frontOffice.walkIn.matchesFound', '{count} matches found', { count: guests.length });
      },
      error: error => {
        this.errors = this.apiErrors(error, 'Guest search failed.');
        this.isLoading = false;
      },
      complete: () => {
        this.isLoading = false;
      },
    });
  }

  selectGuest(guest: WalkInGuestSearchResult): void {
    this.request.guest = {
      ...this.request.guest,
      customerId: guest.customerId || null,
      guestId: guest.guestId,
      firstName: guest.firstName,
      lastName: guest.lastName || null,
      mobileNumber: guest.mobileNumber || '',
      email: guest.email || null,
      gender: guest.gender || null,
      dateOfBirth: guest.dateOfBirth || null,
      nationality: guest.nationality || 'Indian',
      addressLine: guest.addressLine || null,
      city: guest.city || null,
      state: guest.state || null,
      country: guest.country || 'India',
      postalCode: guest.postalCode || null,
    };
    if (guest.documents?.length) {
      this.request.guest.documentTypeId = guest.documents[0].documentTypeId;
      if (this.lastGuestSearch?.kind === 'document') {
        this.request.guest.documentNumber = this.lastGuestSearch.query;
      }
    }
    this.selectedGuestIsBlacklisted = !!guest.isBlacklisted;
    this.guestMatches = [];
    this.guestSearchMessage = this.t('frontOffice.walkIn.existingGuestSelected', 'Existing guest selected');
    this.clearFieldError('guest.firstName');
    this.clearFieldError('guest.mobileNumber');
    this.clearFieldError('guest.documentTypeId');
    this.clearFieldError('guest.documentNumber');
    if (guest.isBlacklisted) {
      this.errors = [guest.blacklistReason || this.t('frontOffice.walkIn.guestBlacklisted', 'Guest is blacklisted.')];
    }
  }

  guestSearchInputChanged(value: string): void {
    const query = value || '';
    this.guestSearch.kind = this.detectGuestSearchKind(query);
    this.guestSearchMessage = null;

    if (!query.trim() || this.lastGuestSearch?.query !== query.trim()) {
      this.guestMatches = [];
    }
  }

  guestSearchTypeLabel(): string {
    const labels: Record<GuestSearchKind, string> = {
      mobile: this.t('frontOffice.common.mobile', 'Mobile'),
      document: this.t('frontOffice.common.document', 'Document'),
      email: this.t('frontOffice.common.email', 'Email'),
      name: this.t('frontOffice.common.name', 'Name'),
    };
    return labels[this.guestSearch.kind];
  }

  guestKpiLabel(): string {
    return this.request.guest.firstName?.trim()
      ? this.selectedGuestLabel()
      : this.t('frontOffice.walkIn.guestPending', 'Guest pending');
  }

  openGuestDrawer(): void {
    this.guestDrawerOpen = true;
  }

  closeGuestDrawer(): void {
    this.guestDrawerOpen = false;
  }

  toggleRibbon(): void {
    this.ribbonCollapsed = !this.ribbonCollapsed;
  }

  toggleSummaryPanel(): void {
    this.summaryPanelOpen = !this.summaryPanelOpen;
  }

  summaryRibbonLabel(): string {
    return this.summaryPanelOpen
      ? this.t('frontOffice.bookingPlanner.hideSummary', 'Hide Summary')
      : this.t('frontOffice.bookingPlanner.viewSummary', 'View Summary');
  }

  selectGuestFromDrawer(guest: WalkInGuestSearchResult): void {
    this.selectGuest(guest);
    if (!guest.isBlacklisted) {
      this.closeGuestDrawer();
    }
  }

  guestDisplayName(guest: WalkInGuestSearchResult): string {
    return [guest.firstName, guest.lastName].filter(Boolean).join(' ') || this.t('frontOffice.walkIn.existingGuest', 'Existing guest');
  }

  guestDocumentLabel(guest: WalkInGuestSearchResult): string {
    const document = guest.documents?.[0];
    if (!document) {
      return '';
    }

    const type = this.documentTypes.find(item => item.id === document.documentTypeId);
    return [type?.documentTypeName, document.maskedDocumentNumber].filter(Boolean).join(' ');
  }

  documentTypeDisplayName(): string {
    return this.selectedDocumentType()?.documentTypeName || '';
  }

  documentNumberPlaceholder(): string {
    const rule = this.documentRule();
    if (rule === 'aadhaar') return this.t('frontOffice.walkIn.aadhaarPlaceholder', '12 digit Aadhaar number');
    if (rule === 'pan') return this.t('frontOffice.walkIn.panPlaceholder', 'ABCDE1234F');
    if (rule === 'passport') return this.t('frontOffice.walkIn.passportPlaceholder', 'A1234567');
    if (rule === 'voter') return this.t('frontOffice.walkIn.voterPlaceholder', 'ABC1234567');
    if (rule === 'drivingLicense') return this.t('frontOffice.walkIn.licensePlaceholder', 'Driving licence number');
    return this.t('frontOffice.walkIn.documentNumberPlaceholder', 'Document number');
  }

  idProofStatusLabel(): string {
    if (!this.idProofPreview) {
      return this.t('frontOffice.walkIn.notSelected', 'Not selected');
    }

    if (this.idProofPreview.status === 'Uploading') {
      return this.t('frontOffice.walkIn.uploadingIdProof', 'Uploading...');
    }

    if (this.idProofPreview.status === 'Uploaded') {
      return this.t('frontOffice.walkIn.uploadedReady', 'Uploaded - ready to save');
    }

    return this.idProofPreview.source === 'camera'
      ? this.t('frontOffice.walkIn.capturedReady', 'Captured - ready to upload')
      : this.t('frontOffice.walkIn.selectedReady', 'Selected - ready to upload');
  }

  selectedGuestLabel(): string {
    return [this.request.guest.firstName, this.request.guest.lastName].filter(Boolean).join(' ')
      || this.t('frontOffice.walkIn.selectedGuest', 'Selected guest');
  }

  clearGuestSearch(): void {
    this.guestSearch = { query: '', kind: 'name' };
    this.guestMatches = [];
    this.guestSearchMessage = null;
    this.lastGuestSearch = null;
    this.errors = this.errors.filter(error => error !== this.t('frontOffice.walkIn.enterGuestSearch', 'Enter mobile, document, name, or email to search.'));
  }

  clearSelectedGuest(): void {
    this.detachSelectedGuest();
    this.guestSearchMessage = null;
    this.clearMessages();
  }

  checkAvailability(autoTriggered = false): void {
    this.clearAutoAvailabilityTimer();
    this.ensureRatePlanSelected();

    if (autoTriggered) {
      if (!this.canAutoCheckAvailability()) {
        return;
      }
      if (this.isAvailabilityRateLimited()) {
        return;
      }
      this.clearAvailabilityMessages();
    } else if (!this.validateStayRoom(false, false)) {
      return;
    }

    const snapshot = this.createAvailabilitySnapshot();
    const availabilityKey = this.availabilityKey(snapshot);
    if (autoTriggered && this.shouldSkipAutoAvailability(availabilityKey)) {
      return;
    }

    let shouldQuoteAfterAvailability = false;
    if (!autoTriggered) {
      this.clearMessages();
    }
    this.alternativeRoomTypes = [];
    this.alternativesLoading = false;
    this.alternativeRequestId++;
    const requestId = ++this.availabilityRequestId;
    this.inFlightAvailabilityKey = availabilityKey;
    this.availabilityLoading = true;
    this.availabilityChecked = false;
    this.isLoading = true;
    this.walkInService.checkAvailability({
      hotelId: this.request.hotelId,
      checkInDate: this.request.checkInDate,
      checkoutDate: this.request.checkoutDate,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
      infants: Number(this.request.infants || 0),
      roomTypeId: this.request.roomTypeId,
      ratePlanId: this.request.ratePlanId || null,
      roomHoldToken: this.request.roomHoldToken || null,
    }).subscribe({
      next: response => {
        if (!this.isCurrentAvailabilityRequest(requestId, snapshot)) {
          return;
        }
        this.availabilityChecked = true;
        this.lastAvailabilityKey = availabilityKey;
        this.setAvailableRooms(response.availableRooms);
        if (!response.availableRooms.length) {
          this.loadAlternativeRoomTypes();
        }
        shouldQuoteAfterAvailability = this.canAutoQuote();
      },
      error: error => {
        if (!this.isCurrentAvailabilityRequest(requestId, snapshot)) {
          return;
        }
        this.clearRoomAndQuoteState(false, false);
        this.availabilityChecked = true;
        this.lastAvailabilityKey = availabilityKey;
        this.inFlightAvailabilityKey = '';
        if (this.isTooManyRequests(error)) {
          this.pauseAutoAvailabilityAfterRateLimit(error);
        }
        this.errors = this.apiErrors(error, this.t('frontOffice.walkIn.availabilityCheckFailed', 'Availability check failed.'));
        this.availabilityLoading = false;
        this.isLoading = false;
        if (!this.isTooManyRequests(error)) {
          this.loadAlternativeRoomTypes();
        }
      },
      complete: () => {
        if (!this.isCurrentAvailabilityRequest(requestId, snapshot)) {
          return;
        }
        this.inFlightAvailabilityKey = '';
        this.availabilityLoading = false;
        this.isLoading = false;
        if (shouldQuoteAfterAvailability) {
          this.maybeAutoCalculateQuote();
        }
      },
    });
  }

  refreshRooms(): void {
    this.request.roomId = null;
    this.clearQuoteState();
    this.checkAvailability();
  }

  calculateQuote(): void {
    if (!this.validateStayRoom(true, true)) {
      return;
    }

    this.requestQuote(true);
  }

  submit(action: WalkInBookingAction): void {
    this.request.action = action;
    if (!this.validateAll(action)) {
      return;
    }

    this.clearMessages();
    this.isLoading = true;
    this.uploadIdProofIfNeeded().pipe(
      switchMap(() => this.walkInService.submit({
        ...this.submitRequest(action),
        quoteId: this.quote?.quoteId || this.request.quoteId,
        quoteToken: this.quote?.quoteToken || this.request.quoteToken,
        roomHoldId: this.quote?.roomHoldId || this.request.roomHoldId,
        roomHoldToken: this.quote?.roomHoldToken || this.request.roomHoldToken,
        action,
      }))
    ).subscribe({
      next: response => {
        this.result = response;
        this.redirectAfterBooking(response);
      },
      error: error => {
        this.restorePendingIdProofUpload();
        const fallbackMessage = this.selectedIdProofFile
          ? this.t('frontOffice.walkIn.idProofUploadFailed', 'ID proof upload failed.')
          : this.t('frontOffice.walkIn.bookingFailed', 'Walk-in booking failed.');
        this.errors = this.apiErrors(error, fallbackMessage);
        this.isLoading = false;
      },
      complete: () => {
        this.isLoading = false;
      },
    });
  }

  private uploadIdProofIfNeeded(): Observable<unknown> {
    if (!this.selectedIdProofFile || this.request.guest.documentFileUrl) {
      return of(null);
    }

    const file = this.selectedIdProofFile;
    if (this.idProofPreview) {
      this.idProofPreview = { ...this.idProofPreview, status: 'Uploading' };
    }

    return this.walkInService.uploadIdProof(file, this.request.hotelId).pipe(
      map(response => {
        this.request.guest.documentFileName = response.fileName || file.name;
        this.request.guest.documentFileUrl = response.fileUrl || null;
        this.request.guest.documentFileStoragePath = response.fileStoragePath || null;
        this.selectedIdProofFile = null;
        if (this.idProofPreview) {
          this.idProofPreview = {
            ...this.idProofPreview,
            fileName: response.fileName || this.idProofPreview.fileName,
            mimeType: response.contentType || this.idProofPreview.mimeType,
            status: 'Uploaded',
          };
        }
        return response;
      })
    );
  }

  private restorePendingIdProofUpload(): void {
    if (this.idProofPreview?.status === 'Uploading') {
      this.idProofPreview = { ...this.idProofPreview, status: 'Selected' };
    }
  }

  idProofSelected(event: Event, source: IdProofSource = 'file'): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';

    if (!file) {
      return;
    }

    if (!this.isSupportedIdProofFile(file)) {
      this.errors = [this.t('validation.idProofUnsupportedFile', 'ID proof must be a PDF, JPEG, PNG, or WebP file.')];
      return;
    }

    if (file.size > 10 * 1024 * 1024) {
      this.errors = [this.t('validation.idProofFileTooLarge', 'ID proof file must be 10 MB or smaller.')];
      return;
    }

    this.clearIdProofPreviewState();
    this.selectedIdProofFile = file;
    const previewUrl = typeof URL.createObjectURL === 'function' ? URL.createObjectURL(file) : '';
    this.idProofPreview = {
      fileName: file.name,
      mimeType: file.type,
      sizeLabel: this.fileSizeLabel(file.size),
      previewUrl,
      kind: this.idProofKind(file),
      source,
      status: 'Selected',
    };
    this.request.guest.documentFileName = file.name;
    this.request.guest.documentFileUrl = null;
    this.request.guest.documentFileStoragePath = null;
    this.errors = this.errors.filter(error =>
      error !== this.t('validation.idProofUnsupportedFile', 'ID proof must be a PDF, JPEG, PNG, or WebP file.')
      && error !== this.t('validation.idProofFileTooLarge', 'ID proof file must be 10 MB or smaller.')
    );
  }

  openIdProofPreview(): void {
    if (this.idProofPreview) {
      this.idProofPreviewOpen = true;
    }
  }

  closeIdProofPreview(): void {
    this.idProofPreviewOpen = false;
  }

  removeIdProof(): void {
    this.clearIdProofPreviewState();
    this.request.guest.documentFileName = null;
    this.request.guest.documentFileUrl = null;
    this.request.guest.documentFileStoragePath = null;
  }

  documentTypeChanged(): void {
    this.clearFieldError('guest.documentTypeId');
    this.clearFieldError('guest.documentNumber');
  }

  documentNumberChanged(): void {
    this.clearFieldError('guest.documentNumber');
  }

  cancel(): void {
    if (this.pageTransition === 'exit-up') {
      return;
    }

    this.pageTransition = 'exit-up';
    this.clearCancelNavigationTimer();
    this.cancelNavigationTimer = setTimeout(() => {
      this.cancelNavigationTimer = null;
      this.navigateToReturnTarget();
    }, WALK_IN_EXIT_ANIMATION_MS);
  }

  private clearCancelNavigationTimer(): void {
    if (this.cancelNavigationTimer) {
      clearTimeout(this.cancelNavigationTimer);
      this.cancelNavigationTimer = null;
    }
  }

  viewBooking(): void {
    if (this.result?.viewUrl) {
      this.router.navigateByUrl(this.result.viewUrl);
    }
  }

  private redirectAfterBooking(response: WalkInBookingResponse): void {
    this.router.navigateByUrl(response.viewUrl || `/admin/front-office/bookings/${response.bookingId}/view`);
  }

  printRegistrationCard(): void {
    if (this.result?.bookingId) {
      window.print();
    }
  }

  printReceipt(): void {
    if (this.result?.bookingId) {
      window.print();
    }
  }

  createAnother(): void {
    const currentHotelId = this.request.hotelId;
    this.clearIdProofPreviewState();
    this.request = this.emptyRequest();
    this.request.hotelId = currentHotelId || this.defaultWalkInHotelId();
    this.quote = null;
    this.result = null;
    this.availableRooms = [];
    this.selectedRoomLines = [];
    this.alternativeRoomTypes = [];
    this.guestMatches = [];
    this.selectedGuestIsBlacklisted = false;
    this.guestSearch = { query: '', kind: 'name' };
    this.guestSearchMessage = null;
    this.guestDrawerOpen = false;
    this.lastGuestSearch = null;
    this.clearMessages();
    this.registerShellFilters();
    if (this.request.hotelId) {
      this.hotelChanged();
    }
  }

  nights(): number {
    if (!this.request.checkInDate || !this.request.checkoutDate) {
      return 0;
    }
    const start = new Date(`${this.request.checkInDate}T00:00:00`);
    const end = new Date(`${this.request.checkoutDate}T00:00:00`);
    return Math.max(0, Math.round((end.getTime() - start.getTime()) / 86400000));
  }

  balance(): number {
    return Math.max(0, Number(this.quote?.grandTotal || 0) - Number(this.request.payment.paymentAmount || 0));
  }

  selectedRoomLabel(): string {
    const room = this.selectedRoom();
    return room ? this.roomDisplayLabel(room) : '';
  }

  selectedRoom(): WalkInAssignableRoom | null {
    return this.availableRooms.find(item => item.roomId === this.request.roomId) || null;
  }

  selectedRoomStatusCard(): WalkInAssignableRoom | null {
    const room = this.selectedRoom();
    if (!room) {
      return null;
    }

    return this.isRoomAlreadyAdded(room.roomId) && this.alreadyAddedNoticeRoomId !== room.roomId ? null : room;
  }

  selectedRoomStatusText(room: WalkInAssignableRoom): string {
    if (this.isRoomAlreadyAdded(room.roomId)) {
      return this.t('frontOffice.walkIn.alreadyAdded', 'Already added');
    }

    return this.roomHoldStatusLabel() || `${room.housekeepingStatus} / ${room.occupancyStatus} / ${room.maintenanceStatus}`;
  }

  roomTypeLabel(roomTypeId: string): string {
    const roomType = this.roomTypes.find(item => item.id === roomTypeId);
    return roomType ? this.roomTypeDisplayName(roomType) : '';
  }

  ratePlanLabel(ratePlanId: string): string {
    return this.ratePlans.find(item => item.id === ratePlanId)?.name || '';
  }

  lookupName(items: RateInventoryLookup[], id: string): string {
    return items.find(item => item.id === id)?.name || '';
  }

  roomTypeDisplayName(roomType: RateInventoryLookup): string {
    return roomType.bedTypeName ? `${roomType.name} | ${roomType.bedTypeName}` : roomType.name;
  }

  roomDisplayLabel(room: WalkInAssignableRoom): string {
    return [
      room.roomNumber,
      room.roomTypeName,
      room.bedTypeName,
      room.housekeepingStatus,
      room.floorName || room.buildingName,
    ].filter(Boolean).join(' | ');
  }

  money(value: number | null | undefined): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: this.quote?.currencyCode || 'INR' }).format(Number(value || 0));
  }

  quoteFreshnessLabel(): string {
    if (!this.quote?.quoteExpiresOnUtc) {
      return this.t('frontOffice.walkIn.pricePending', 'Price pending');
    }

    return this.quoteExpired()
      ? this.t('frontOffice.walkIn.priceExpiredRefresh', 'Price quote expired. Refresh price before confirming.')
      : this.t('frontOffice.walkIn.priceValidUntil', 'Price valid until {time}', { time: this.localTimeLabel(this.quote.quoteExpiresOnUtc) });
  }

  roomHoldStatusLabel(): string {
    if (!this.quote?.roomHoldExpiresOnUtc) {
      return '';
    }

    return this.roomHoldExpired()
      ? this.t('frontOffice.walkIn.roomHoldExpiredRefresh', 'Room hold expired. Refresh availability and price.')
      : this.t('frontOffice.walkIn.roomHeldUntil', 'Room held until {time}', { time: this.localTimeLabel(this.quote.roomHoldExpiresOnUtc) });
  }

  quoteExpired(): boolean {
    return this.isPast(this.quote?.quoteExpiresOnUtc || null);
  }

  roomHoldExpired(): boolean {
    return this.isPast(this.quote?.roomHoldExpiresOnUtc || null);
  }

  label(value?: string | null, group: 'booking' | 'payment' | 'room' = 'booking'): string {
    if (!value) {
      return '--';
    }
    return this.t(`status.${group}.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  paymentModeText(value: string | null | undefined): string {
    if (!value) {
      return '--';
    }
    return this.t(`frontOffice.paymentMode.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  paymentOptionText(value: string | null | undefined): string {
    if (!value) {
      return '--';
    }
    return this.t(`frontOffice.paymentOption.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  t(key: string, fallback: string, params?: Record<string, string | number>): string {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private buildGuestSearchPayload(): GuestSearchPayload | null {
    const query = this.guestSearch.query.trim();
    if (!query) {
      return null;
    }

    const kind = this.detectGuestSearchKind(query);
    this.guestSearch.kind = kind;
    return {
      query,
      kind,
      mobileNumber: kind === 'mobile' ? query : null,
      documentNumber: kind === 'document' ? query : null,
    };
  }

  private detectGuestSearchKind(value: string): GuestSearchKind {
    const query = value.trim();
    if (!query) {
      return 'name';
    }

    if (/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(query)) {
      return 'email';
    }

    const digits = this.digitsOnly(query);
    const numericLike = /^[+\d\s().-]+$/.test(query);
    if (numericLike && digits.length >= 7) {
      if (digits.length === 12 && !digits.startsWith('91')) {
        return 'document';
      }

      return 'mobile';
    }

    return /\d/.test(query) ? 'document' : 'name';
  }

  private applySearchValueToDraft(payload: GuestSearchPayload): void {
    this.detachSelectedGuest();

    if (payload.kind === 'mobile') {
      this.request.guest.mobileNumber = payload.query;
      this.clearFieldError('guest.mobileNumber');
      return;
    }

    if (payload.kind === 'email') {
      this.request.guest.email = payload.query;
      return;
    }

    if (payload.kind === 'document') {
      this.request.guest.documentNumber = payload.query;
      this.clearFieldError('guest.documentNumber');
      return;
    }

    this.prefillGuestName(payload.query);
  }

  private prefillGuestName(query: string): void {
    if (this.request.guest.firstName.trim()) {
      return;
    }

    const parts = query.split(/\s+/).filter(Boolean);
    if (!parts.length) {
      return;
    }

    this.request.guest.firstName = parts[0];
    this.request.guest.lastName = parts.slice(1).join(' ') || null;
    this.clearFieldError('guest.firstName');
  }

  private isExactGuestMatch(guest: WalkInGuestSearchResult, payload: GuestSearchPayload): boolean {
    const query = payload.query.toLowerCase();
    if (payload.kind === 'email') {
      return (guest.email || '').toLowerCase() === query;
    }

    if (payload.kind === 'name') {
      return this.guestDisplayName(guest).toLowerCase() === query;
    }

    if (payload.kind === 'document') {
      return !!guest.documents?.length;
    }

    const searchedDigits = this.digitsOnly(payload.query);
    const guestDigits = this.digitsOnly(guest.mobileNumber || '');
    if (searchedDigits.length >= 10 && guestDigits.length >= 10) {
      return guestDigits.slice(-10) === searchedDigits.slice(-10);
    }

    return searchedDigits.length >= 6 && guestDigits.includes(searchedDigits);
  }

  private digitsOnly(value: string): string {
    return value.replace(/\D/g, '');
  }

  private selectedDocumentType(): DocumentType | null {
    return this.documentTypes.find(item => item.id === this.request.guest.documentTypeId) || null;
  }

  private documentRule(): 'aadhaar' | 'pan' | 'passport' | 'voter' | 'drivingLicense' | 'generic' {
    const documentType = this.selectedDocumentType();
    const value = `${documentType?.documentTypeCode || ''} ${documentType?.documentTypeName || ''}`.toLowerCase();
    if (value.includes('aadhaar') || value.includes('aadhar')) return 'aadhaar';
    if (value.includes('pan')) return 'pan';
    if (value.includes('passport')) return 'passport';
    if (value.includes('voter') || value.includes('epic')) return 'voter';
    if (value.includes('driving') || value.includes('licence') || value.includes('license') || value.includes('dl')) return 'drivingLicense';
    return 'generic';
  }

  private documentNumberRequiredMessage(): string {
    const documentName = this.documentTypeDisplayName();
    return documentName
      ? this.t('validation.documentSpecificNumberRequired', '{documentType} number is required.', { documentType: documentName })
      : this.t('validation.documentNumberRequired', 'Document number is required.');
  }

  private documentNumberValidationMessage(): string | null {
    const value = this.request.guest.documentNumber?.trim();
    if (!value) {
      return null;
    }

    const compact = value.toUpperCase().replace(/[\s-]/g, '');
    const rule = this.documentRule();
    if (rule === 'aadhaar') {
      return this.digitsOnly(value).length === 12
        ? null
        : this.t('validation.aadhaarNumberInvalid', 'Aadhaar number must be 12 digits.');
    }

    if (rule === 'pan') {
      return /^[A-Z]{5}[0-9]{4}[A-Z]$/.test(compact)
        ? null
        : this.t('validation.panNumberInvalid', 'PAN number must be in format ABCDE1234F.');
    }

    if (rule === 'passport') {
      return /^[A-Z][0-9]{7}$/.test(compact)
        ? null
        : this.t('validation.passportNumberInvalid', 'Passport number must be 1 letter followed by 7 digits.');
    }

    if (rule === 'voter') {
      return /^[A-Z]{3}[0-9]{7}$/.test(compact)
        ? null
        : this.t('validation.voterNumberInvalid', 'Voter ID number must be in format ABC1234567.');
    }

    if (rule === 'drivingLicense') {
      return /^[A-Z0-9]{8,20}$/.test(compact)
        ? null
        : this.t('validation.licenseNumberInvalid', 'Driving licence number must be 8 to 20 letters or digits.');
    }

    return value.length >= 4 && value.length <= 30
      ? null
      : this.t('validation.documentNumberInvalid', 'Document number must be 4 to 30 characters.');
  }

  private isDocumentNumberValidationError(error: string): boolean {
    const normalized = error.toLowerCase();
    return normalized.includes('document number')
      || normalized.includes('aadhaar')
      || normalized.includes('aadhar')
      || normalized.includes('pan number')
      || normalized.includes('passport number')
      || normalized.includes('voter id')
      || normalized.includes('driving licence')
      || normalized.includes('driving license')
      || normalized.includes('number is required');
  }

  private clearIdProofPreviewState(): void {
    if (this.idProofPreview?.previewUrl && typeof URL.revokeObjectURL === 'function') {
      URL.revokeObjectURL(this.idProofPreview.previewUrl);
    }
    this.idProofPreview = null;
    this.idProofPreviewOpen = false;
    this.selectedIdProofFile = null;
  }

  private isSupportedIdProofFile(file: File): boolean {
    const type = file.type.toLowerCase();
    const name = file.name.toLowerCase();
    return type === 'application/pdf'
      || type === 'image/jpeg'
      || type === 'image/png'
      || type === 'image/webp'
      || /\.(pdf|jpe?g|png|webp)$/.test(name);
  }

  private idProofKind(file: File): IdProofKind {
    const type = file.type.toLowerCase();
    const name = file.name.toLowerCase();
    if (type === 'image/jpeg' || type === 'image/png' || type === 'image/webp' || /\.(jpe?g|png|webp)$/.test(name)) return 'image';
    if (type === 'application/pdf' || name.endsWith('.pdf')) return 'pdf';
    return 'file';
  }

  private fileSizeLabel(size: number): string {
    if (size >= 1024 * 1024) {
      return `${(size / (1024 * 1024)).toFixed(1)} MB`;
    }

    return `${Math.max(1, Math.round(size / 1024))} KB`;
  }

  private detachSelectedGuest(): void {
    this.request.guest = {
      ...this.request.guest,
      customerId: null,
      guestId: null,
    };
    this.selectedGuestIsBlacklisted = false;
  }

  private localTimeLabel(value: string): string {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
      return '--';
    }

    return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  }

  private isPast(value: string | null): boolean {
    if (!value) {
      return false;
    }

    const date = new Date(value);
    return !Number.isNaN(date.getTime()) && date.getTime() <= Date.now();
  }

  paymentCollectionDisabled(): boolean {
    return this.request.payment.paymentOption !== 'PayNow';
  }

  paymentModeLabel(): string {
    return this.request.payment.paymentMode === 'PayAtHotel'
      ? this.t('frontOffice.walkIn.notCollectedNow', 'Not collected now')
      : this.paymentModeText(this.request.payment.paymentMode);
  }

  paymentOptionChanged(): void {
    this.clearFieldError('payment.paymentOption');
    this.clearQuoteState();

    if (this.request.payment.paymentOption !== 'PayNow') {
      this.request.payment.paymentMethodId = null;
      this.request.payment.paymentMode = 'PayAtHotel';
      this.request.payment.paymentAmount = 0;
      this.request.payment.depositAmount = 0;
      this.request.payment.transactionReference = null;
      this.clearFieldError('payment.paymentMethodId');
      this.clearFieldError('payment.paymentAmount');
      this.clearFieldError('payment.transactionReference');
      this.maybeAutoCalculateQuote();
      return;
    }

    if (this.request.payment.paymentMode === 'PayAtHotel') {
      this.request.payment.paymentMode = 'Cash';
    }

    this.maybeAutoCalculateQuote();
  }

  paymentMethodChanged(): void {
    this.clearFieldError('payment.paymentMethodId');

    const method = this.paymentMethods.find(item => item.id === this.request.payment.paymentMethodId);
    if (method) {
      this.request.payment.paymentMode = this.paymentModeFromMethod(method);
    }

    if (this.request.payment.paymentMethodId && this.request.payment.paymentOption !== 'PayNow') {
      this.request.payment.paymentOption = 'PayNow';
    }
  }

  paymentAmountChanged(): void {
    this.clearFieldError('payment.paymentAmount');

    if (Number(this.request.payment.paymentAmount || 0) > 0 && this.request.payment.paymentOption !== 'PayNow') {
      this.request.payment.paymentOption = 'PayNow';
      if (this.request.payment.paymentMode === 'PayAtHotel') {
        this.request.payment.paymentMode = 'Cash';
      }
    }
  }

  staySummaryLabel(): string {
    const nights = this.nights();
    const adults = Number(this.request.adults || 0);
    return `${nights} ${nights === 1 ? this.t('frontOffice.common.night', 'night') : this.t('frontOffice.common.nightsLower', 'nights')} - ${adults} ${adults === 1 ? this.t('frontOffice.common.adult', 'adult') : this.t('frontOffice.common.adultsLower', 'adults')}`;
  }

  guestSearchStatusLabel(): string {
    if (this.request.guest.guestId) {
      return this.t('frontOffice.walkIn.existingGuestSelected', 'Existing guest selected');
    }

    if (this.guestSearchMessage) {
      return this.guestSearchMessage;
    }

    if (this.guestMatches.length) {
      return this.t('frontOffice.walkIn.matchesFound', '{count} matches found', { count: this.guestMatches.length });
    }

    return this.t('frontOffice.walkIn.searchByMobileDocumentNameEmail', 'Search by mobile, document, name, or email');
  }

  availabilityStatusLabel(): string {
    if (this.availabilityLoading) {
      return this.t('frontOffice.walkIn.checkingCleanVacantRooms', 'Checking clean vacant rooms...');
    }

    if (!this.request.roomTypeId) {
      return this.t('frontOffice.walkIn.selectRoomTypeToLoadRooms', 'Select room type to load rooms automatically');
    }

    if (this.request.roomId) {
      return this.t('frontOffice.walkIn.roomSelected', 'Room selected');
    }

    if (this.availableRooms.length) {
      return this.t('frontOffice.walkIn.roomsAvailable', '{count} rooms available', { count: this.availableRooms.length });
    }

    if (this.availabilityChecked) {
      return this.t('frontOffice.walkIn.noCleanVacantRooms', 'No clean vacant rooms found for this stay');
    }

    return this.t('frontOffice.walkIn.roomsAutoLoadAfterRoomType', 'Rooms load automatically after room type selection');
  }

  roomDropdownPlaceholder(): string {
    if (!this.request.roomTypeId) {
      return this.t('frontOffice.walkIn.selectRoomTypeFirst', 'Select room type first');
    }

    if (this.availabilityLoading) {
      return this.t('frontOffice.walkIn.checkingRooms', 'Checking clean vacant rooms...');
    }

    if (this.availabilityChecked && !this.availableRooms.length) {
      return this.t('frontOffice.walkIn.noCleanVacantRoomsShort', 'No clean vacant rooms');
    }

    return this.t('frontOffice.roomMove.selectRoom', 'Select room');
  }

  guestIdentityStatusLabel(): string {
    return this.isGuestReady()
      ? this.t('frontOffice.walkIn.guestIdentityReady', 'Guest identity ready')
      : this.t('frontOffice.walkIn.guestIdRequired', 'Guest and ID required');
  }

  paymentStatusLabel(): string {
    if (!this.quote) {
      return this.t('frontOffice.walkIn.calculatePriceFirst', 'Calculate price first');
    }

    if (this.quote.advanceRequired > 0 && Number(this.request.payment.paymentAmount || 0) < this.quote.advanceRequired) {
      return this.t('frontOffice.walkIn.advanceRequiredAmount', 'Advance {amount} required', { amount: this.money(this.quote.advanceRequired) });
    }

    if (this.balance() <= 0) {
      return this.t('status.payment.paid', 'Paid');
    }

    return Number(this.request.payment.paymentAmount || 0) > 0
      ? this.t('status.payment.partiallyPaid', 'Partially paid')
      : this.t('status.payment.pending', 'Payment pending');
  }

  isStayReady(): boolean {
    return !!this.request.hotelId
      && !!this.request.checkInDate
      && !!this.request.checkoutDate
      && this.nights() > 0
      && Number(this.request.adults || 0) >= 1
      && !!this.request.roomTypeId
      && !!this.request.ratePlanId
      && this.hasRoomForCheckIn();
  }

  isGuestReady(): boolean {
    return !!this.request.guest.firstName?.trim()
      && !!this.request.guest.mobileNumber?.trim()
      && !!this.request.guest.documentTypeId
      && !!this.request.guest.documentNumber?.trim()
      && !this.documentNumberValidationMessage();
  }

  isPaymentReady(): boolean {
    const amount = Number(this.request.payment.paymentAmount || 0);
    if (!this.quote || this.quoteExpired() || this.roomHoldExpired() || !this.request.payment.paymentOption || amount < 0) {
      return false;
    }

    if (this.quote.advanceRequired > 0 && amount < this.quote.advanceRequired) {
      return false;
    }

    if (this.quote && amount > Number(this.quote.grandTotal || 0)) {
      return false;
    }

    if (amount > 0 && !this.request.payment.paymentMethodId) {
      return false;
    }

    if (amount > 0 && this.referenceRequired(this.request.payment.paymentMode) && !this.request.payment.transactionReference?.trim()) {
      return false;
    }

    return true;
  }

  canAutoCheckAvailability(): boolean {
    return !!this.request.hotelId
      && !!this.request.checkInDate
      && !!this.request.checkoutDate
      && this.nights() > 0
      && Number(this.request.adults || 0) >= 1
      && Number(this.request.children || 0) >= 0
      && Number(this.request.infants || 0) >= 0
      && !!this.request.roomTypeId;
  }

  isReadyForCheckIn(): boolean {
    return this.isStayReady() && this.isGuestReady() && this.isPaymentReady();
  }

  actionStatusTitle(): string {
    return this.isReadyForCheckIn()
      ? this.t('frontOffice.walkIn.readyForCheckIn', 'Ready for check-in')
      : this.t('frontOffice.walkIn.draft', 'Walk-in draft');
  }

  actionStatusDetail(): string {
    if (this.isReadyForCheckIn()) {
      return this.t('frontOffice.walkIn.allDetailsReady', 'All required front desk details are ready.');
    }

    if (!this.isStayReady()) return this.t('frontOffice.walkIn.completeStayRoom', 'Complete stay and room selection.');
    if (!this.isGuestReady()) return this.t('frontOffice.walkIn.completeGuestIdentity', 'Complete guest identity details.');
    if (!this.quote) return this.t('frontOffice.walkIn.calculateBeforeConfirming', 'Calculate price before confirming.');
    if (this.quoteExpired()) return this.t('frontOffice.walkIn.priceExpiredRefresh', 'Price quote expired. Refresh price before confirming.');
    if (this.roomHoldExpired()) return this.t('frontOffice.walkIn.roomHoldExpiredRefresh', 'Room hold expired. Refresh availability and price.');
    if (this.quote.advanceRequired > 0 && Number(this.request.payment.paymentAmount || 0) < this.quote.advanceRequired) {
      return this.t('frontOffice.walkIn.collectMinimumAdvance', 'Collect minimum advance {amount}.', { amount: this.money(this.quote.advanceRequired) });
    }
    return this.t('frontOffice.walkIn.reviewPaymentDetails', 'Review payment details.');
  }

  collectAdvance(): void {
    if (!this.quote) {
      return;
    }

    this.setPaymentCollectionAmount(this.quote.advanceRequired);
  }

  collectFullAmount(): void {
    if (!this.quote) {
      return;
    }

    this.setPaymentCollectionAmount(this.quote.grandTotal);
  }

  clearPayment(): void {
    this.request.payment.paymentOption = 'NoPayment';
    this.request.payment.paymentMethodId = null;
    this.request.payment.paymentMode = 'PayAtHotel';
    this.request.payment.paymentAmount = 0;
    this.request.payment.depositAmount = 0;
    this.request.payment.transactionReference = null;
    this.clearFieldError('payment.paymentAmount');
    this.clearFieldError('payment.paymentMethodId');
    this.clearFieldError('payment.transactionReference');
  }

  stayAvailabilityChanged(field: string): void {
    this.clearFieldError(field);
    this.clearRoomAndQuoteState();
    this.scheduleAutoAvailability();
  }

  quoteInputChanged(field: string): void {
    this.clearFieldError(field);
    this.clearQuoteState();
    this.maybeAutoCalculateQuote();
  }

  roomTypeChanged(): void {
    this.clearFieldError('roomTypeId');
    this.ensureRatePlanSelected();
    this.clearRoomAndQuoteState(true, false);
    this.scheduleAutoAvailability();
  }

  roomSelectionChanged(): void {
    this.clearFieldError('roomId');
    this.clearRoomHoldState();
    this.clearQuoteState();
    if (this.request.roomId && this.isRoomAlreadyAdded(this.request.roomId)) {
      this.showAlreadyAddedNotice(this.request.roomId);
    } else {
      this.clearAlreadyAddedNotice();
    }
    this.maybeAutoCalculateQuote();
  }

  addSelectedRoomLine(): void {
    if (!this.validateStayRoom(true, true)) {
      return;
    }

    const room = this.selectedRoom();
    if (!room || !this.request.roomId) {
      this.errors = [this.t('validation.roomNumberRequiredForCheckIn', 'Room number is required for Confirm & Check-in.')];
      this.invalidFields = new Set(['roomId']);
      return;
    }

    if (this.selectedRoomLines.some(line => line.roomId === room.roomId)) {
      this.errors = [this.t('frontOffice.walkIn.roomAlreadyAdded', 'This room is already added to the booking.')];
      this.invalidFields = new Set(['roomId']);
      this.showAlreadyAddedNotice(room.roomId);
      return;
    }

    const nextLine: SelectedWalkInRoomLine = {
      lineNumber: this.selectedRoomLines.length + 1,
      roomTypeId: this.request.roomTypeId,
      ratePlanId: this.request.ratePlanId,
      roomId: room.roomId,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
      infants: Number(this.request.infants || 0),
      extraBedRequired: !!this.request.extraBedRequired,
      extraBedCount: Number(this.request.extraBedCount || 0),
      roomPreference: this.request.specialRequest?.trim() || null,
      roomNumber: room.roomNumber,
      roomLabel: this.roomDisplayLabel(room),
      roomTypeLabel: this.roomTypeLabel(this.request.roomTypeId) || room.roomTypeName,
      ratePlanLabel: this.ratePlanLabel(this.request.ratePlanId),
      bedTypeName: room.bedTypeName,
      floorName: room.floorName || room.buildingName,
      housekeepingStatus: room.housekeepingStatus,
      occupancyStatus: room.occupancyStatus,
    };

    this.selectedRoomLines = [...this.selectedRoomLines, nextLine].map((line, index) => ({ ...line, lineNumber: index + 1 }));
    this.syncRoomLinesToRequest();
    this.errors = [];
    this.invalidFields = new Set<string>();
    this.clearRoomHoldState();
    this.clearQuoteState();
    this.showAlreadyAddedNotice(room.roomId);
  }

  removeSelectedRoomLine(roomId: string): void {
    this.selectedRoomLines = this.selectedRoomLines
      .filter(line => line.roomId !== roomId)
      .map((line, index) => ({ ...line, lineNumber: index + 1 }));
    this.syncRoomLinesToRequest();
    if (this.request.roomId === roomId) {
      const nextRoom = this.selectedRoomLines[0] || null;
      this.request.roomId = nextRoom?.roomId || null;
      if (nextRoom) {
        this.request.roomTypeId = nextRoom.roomTypeId;
        this.request.ratePlanId = nextRoom.ratePlanId;
      }
    }
    if (this.alreadyAddedNoticeRoomId === roomId) {
      this.clearAlreadyAddedNotice();
    }
    this.clearQuoteState();
    this.clearFieldError('roomId');
  }

  selectedRoomCount(): number {
    return this.selectedRoomLines.length || (this.request.roomId ? 1 : 0);
  }

  selectedRoomsKpiLabel(): string {
    if (this.selectedRoomLines.length > 1) {
      return this.t('frontOffice.walkIn.roomsSelectedCount', '{count} rooms selected', { count: this.selectedRoomLines.length });
    }

    if (this.selectedRoomLines.length === 1) {
      return this.selectedRoomLines[0].roomLabel;
    }

    return this.selectedRoomLabel() || this.t('frontOffice.walkIn.roomPending', 'Room pending');
  }

  selectedRoomsSummaryLabel(): string {
    if (this.selectedRoomLines.length > 1) {
      const [first, ...rest] = this.selectedRoomLines;
      return `${first.roomNumber} +${rest.length}`;
    }

    if (this.selectedRoomLines.length === 1) {
      return this.selectedRoomLines[0].roomLabel;
    }

    return this.selectedRoomLabel() || '--';
  }

  canAddSelectedRoomLine(): boolean {
    return !!this.request.hotelId
      && !!this.request.checkInDate
      && !!this.request.checkoutDate
      && this.nights() > 0
      && !!this.request.roomTypeId
      && !!this.request.ratePlanId
      && !!this.request.roomId
      && !this.selectedRoomLines.some(line => line.roomId === this.request.roomId);
  }

  isRoomAlreadyAdded(roomId: string): boolean {
    return this.selectedRoomLines.some(line => line.roomId === roomId);
  }

  hasRoomForCheckIn(): boolean {
    return this.selectedRoomLines.length > 0 || !!this.request.roomId;
  }

  selectRoomTypeSuggestion(suggestion: RoomTypeAvailabilitySuggestion): void {
    this.clearMessages();
    this.request.roomTypeId = suggestion.roomTypeId;
    this.ensureRatePlanSelected();
    this.setAvailableRooms(suggestion.availableRooms);
    this.alternativeRoomTypes = [];
    this.clearQuoteState();
    this.maybeAutoCalculateQuote();
  }

  hasInvalidField(field: string): boolean {
    return this.invalidFields.has(field);
  }

  clearFieldError(field: string): void {
    if (!this.invalidFields.has(field) && !this.errors.length) {
      return;
    }

    const nextInvalidFields = new Set(this.invalidFields);
    nextInvalidFields.delete(field);
    this.invalidFields = nextInvalidFields;

    const fieldMessages = this.validationMessagesForField(field);
    if (fieldMessages.length) {
      this.errors = this.errors.filter(error => !fieldMessages.includes(error));
    }

    if (field === 'payment.paymentAmount') {
      this.errors = this.errors.filter(error => !error.startsWith('Advance payment of '));
    }

    if (field === 'guest.documentNumber') {
      this.errors = this.errors.filter(error => !this.isDocumentNumberValidationError(error));
    }
  }

  private setAvailableRooms(rooms: WalkInAssignableRoom[]): void {
    this.availableRooms = rooms;
    this.availabilityChecked = true;
    if (this.request.roomId && !rooms.some(room => room.roomId === this.request.roomId)) {
      this.request.roomId = null;
      this.clearRoomHoldState();
    }
    if (!this.request.roomId && rooms.length) {
      this.request.roomId = rooms[0].roomId;
      this.clearFieldError('roomId');
    }
  }

  private applyQuoteLinePricing(response: WalkInQuoteResponse): void {
    if (!this.selectedRoomLines.length || !response.roomLines?.length) {
      return;
    }

    const quoteLinesByNumber = new Map(response.roomLines.map(line => [line.lineNumber, line]));
    this.selectedRoomLines = this.selectedRoomLines.map((line, index) => {
      const quoteLine = quoteLinesByNumber.get(line.lineNumber || index + 1) || response.roomLines?.[index];
      return {
        ...line,
        lineTotal: quoteLine?.lineTotal ?? line.lineTotal ?? null,
      };
    });
  }

  private scheduleAutoAvailability(): void {
    this.clearAutoAvailabilityTimer();
    if (!this.canAutoCheckAvailability() || this.isAvailabilityRateLimited()) {
      return;
    }

    this.autoAvailabilityTimer = setTimeout(() => {
      this.autoAvailabilityTimer = null;
      this.checkAvailability(true);
    }, this.autoAvailabilityDelayMs);
  }

  private clearAutoAvailabilityTimer(): void {
    if (!this.autoAvailabilityTimer) {
      return;
    }

    clearTimeout(this.autoAvailabilityTimer);
    this.autoAvailabilityTimer = null;
  }

  private showAlreadyAddedNotice(roomId: string): void {
    this.clearAlreadyAddedNotice();
    this.alreadyAddedNoticeRoomId = roomId;
    this.alreadyAddedNoticeTimer = setTimeout(() => {
      this.alreadyAddedNoticeTimer = null;
      if (this.alreadyAddedNoticeRoomId === roomId) {
        this.alreadyAddedNoticeRoomId = null;
      }
    }, this.alreadyAddedNoticeMs);
  }

  private clearAlreadyAddedNotice(): void {
    if (this.alreadyAddedNoticeTimer) {
      clearTimeout(this.alreadyAddedNoticeTimer);
      this.alreadyAddedNoticeTimer = null;
    }
    this.alreadyAddedNoticeRoomId = null;
  }

  private maybeAutoCalculateQuote(): void {
    if (!this.canAutoQuote() || this.isLoading) {
      return;
    }

    this.requestQuote(false);
  }

  private requestQuote(showValidationErrors: boolean): void {
    if (!this.canAutoQuote()) {
      if (showValidationErrors) {
        this.validateStayRoom(true, true);
      }
      return;
    }

    const snapshot = this.createQuoteSnapshot();
    if (!showValidationErrors && this.blockedAutoQuoteKey === this.quoteBlockKey(snapshot)) {
      return;
    }

    if (showValidationErrors) {
      this.clearMessages();
    } else {
      this.clearFieldError('quote');
    }

    const requestId = ++this.quoteRequestId;
    this.quoteRequestInFlight = true;
    this.isLoading = true;
    const roomLines = this.roomLinesForSubmit();
    const totals = this.roomLineTotals(roomLines);
    const pricedLine = roomLines[0] || null;
    this.walkInService.quote({
      hotelId: this.request.hotelId,
      checkInDate: this.request.checkInDate,
      checkoutDate: this.request.checkoutDate,
      adults: totals.adults,
      children: totals.children,
      infants: totals.infants,
      roomTypeId: pricedLine?.roomTypeId || this.request.roomTypeId,
      ratePlanId: pricedLine?.ratePlanId || this.request.ratePlanId,
      roomId: pricedLine?.roomId || this.request.roomId || null,
      roomHoldId: this.request.roomHoldId || null,
      roomHoldToken: this.request.roomHoldToken || null,
      roomHolds: this.request.roomHolds || [],
      extraBedRequired: totals.extraBedRequired,
      extraBedCount: totals.extraBedCount,
      roomLines,
      paymentOption: this.request.payment.paymentOption,
    }).subscribe({
      next: response => {
        if (!this.isCurrentQuoteRequest(requestId, snapshot)) {
          return;
        }

        this.quote = response;
        this.request.quoteId = response.quoteId;
        this.request.quoteToken = response.quoteToken;
        this.request.roomHoldId = response.roomHoldId || this.request.roomHoldId || null;
        this.request.roomHoldToken = response.roomHoldToken || this.request.roomHoldToken || null;
        this.request.roomHolds = (response.roomHolds || []).map(hold => ({
          roomId: hold.roomId,
          holdId: hold.holdId,
          holdToken: hold.holdToken,
        }));
        this.applyQuoteLinePricing(response);
        if (this.request.payment.paymentOption === 'PayNow' && response.advanceRequired > 0 && Number(this.request.payment.paymentAmount || 0) < response.advanceRequired) {
          this.request.payment.paymentAmount = response.advanceRequired;
        }
      },
      error: error => {
        if (!this.isCurrentQuoteRequest(requestId, snapshot)) {
          return;
        }

        const messages = this.apiErrors(error, this.t('frontOffice.quote.calculationFailed', 'Price calculation failed.'));
        this.errors = messages;
        this.markQuoteErrorFields(messages);
        if (this.isQuotePolicyBlockError(messages)) {
          this.blockedAutoQuoteKey = this.quoteBlockKey(snapshot);
        }
        this.quoteRequestInFlight = false;
        this.isLoading = false;
      },
      complete: () => {
        if (requestId === this.quoteRequestId) {
          this.quoteRequestInFlight = false;
          this.isLoading = false;
        }
      },
    });
  }

  private createQuoteSnapshot(): WalkInQuoteSnapshot {
    const roomLines = this.roomLinesForSubmit();
    const totals = this.roomLineTotals(roomLines);
    const pricedLine = roomLines[0] || null;

    return {
      hotelId: this.request.hotelId,
      checkInDate: this.request.checkInDate,
      checkoutDate: this.request.checkoutDate,
      adults: totals.adults,
      children: totals.children,
      infants: totals.infants,
      roomTypeId: pricedLine?.roomTypeId || this.request.roomTypeId,
      ratePlanId: pricedLine?.ratePlanId || this.request.ratePlanId,
      roomId: pricedLine?.roomId || this.request.roomId || null,
      roomLineKey: this.roomLineKey(roomLines),
      extraBedRequired: totals.extraBedRequired,
      extraBedCount: totals.extraBedCount,
      paymentOption: this.request.payment.paymentOption,
    };
  }

  private quoteBlockKey(snapshot: WalkInQuoteSnapshot): string {
    return [
      snapshot.hotelId,
      snapshot.checkInDate,
      snapshot.checkoutDate,
      snapshot.adults,
      snapshot.children,
      snapshot.infants,
      snapshot.roomTypeId,
      snapshot.ratePlanId,
      snapshot.roomId || '',
      snapshot.roomLineKey,
      snapshot.extraBedRequired,
      snapshot.extraBedCount,
    ].join('|');
  }

  private createAvailabilitySnapshot(): AvailabilitySnapshot {
    return {
      ...this.createAlternativeRoomTypeSnapshot(),
      roomHoldToken: this.request.roomHoldToken || null,
    };
  }

  private availabilityKey(snapshot: AvailabilitySnapshot): string {
    return [
      snapshot.hotelId,
      snapshot.checkInDate,
      snapshot.checkoutDate,
      snapshot.adults,
      snapshot.children,
      snapshot.infants,
      snapshot.roomTypeId,
      snapshot.ratePlanId || '',
      snapshot.roomHoldToken || '',
    ].join('|');
  }

  private shouldSkipAutoAvailability(availabilityKey: string): boolean {
    if (this.inFlightAvailabilityKey === availabilityKey) {
      return true;
    }

    return this.lastAvailabilityKey === availabilityKey && this.availabilityChecked;
  }

  private isAvailabilityRateLimited(): boolean {
    return this.availabilityRateLimitedUntil > Date.now();
  }

  private pauseAutoAvailabilityAfterRateLimit(error: unknown): void {
    this.availabilityRateLimitedUntil = Date.now() + this.retryAfterMs(error);
  }

  private retryAfterMs(error: unknown): number {
    const response = error as { headers?: { get?: (name: string) => string | null } };
    const retryAfter = response.headers?.get?.('Retry-After');
    if (!retryAfter) {
      return 5000;
    }

    const retryAfterSeconds = Number(retryAfter);
    if (Number.isFinite(retryAfterSeconds) && retryAfterSeconds > 0) {
      return Math.min(30000, retryAfterSeconds * 1000);
    }

    const retryAfterDate = new Date(retryAfter).getTime();
    if (Number.isFinite(retryAfterDate)) {
      return Math.min(30000, Math.max(1000, retryAfterDate - Date.now()));
    }

    return 5000;
  }

  private isCurrentAvailabilityRequest(requestId: number, snapshot: AvailabilitySnapshot): boolean {
    if (requestId !== this.availabilityRequestId) {
      return false;
    }

    const current = this.createAvailabilitySnapshot();
    return current.hotelId === snapshot.hotelId
      && current.checkInDate === snapshot.checkInDate
      && current.checkoutDate === snapshot.checkoutDate
      && current.adults === snapshot.adults
      && current.children === snapshot.children
      && current.infants === snapshot.infants
      && current.roomTypeId === snapshot.roomTypeId
      && current.ratePlanId === snapshot.ratePlanId
      && current.roomHoldToken === snapshot.roomHoldToken;
  }

  private isCurrentQuoteRequest(requestId: number, snapshot: WalkInQuoteSnapshot): boolean {
    if (requestId !== this.quoteRequestId) {
      return false;
    }

    const current = this.createQuoteSnapshot();
    return current.hotelId === snapshot.hotelId
      && current.checkInDate === snapshot.checkInDate
      && current.checkoutDate === snapshot.checkoutDate
      && current.adults === snapshot.adults
      && current.children === snapshot.children
      && current.infants === snapshot.infants
      && current.roomTypeId === snapshot.roomTypeId
      && current.ratePlanId === snapshot.ratePlanId
      && current.roomId === snapshot.roomId
      && current.roomLineKey === snapshot.roomLineKey
      && current.extraBedRequired === snapshot.extraBedRequired
      && current.extraBedCount === snapshot.extraBedCount
      && current.paymentOption === snapshot.paymentOption;
  }

  private canAutoQuote(): boolean {
    const roomLines = this.roomLinesForSubmit();
    return !!this.request.hotelId
      && !!this.request.checkInDate
      && !!this.request.checkoutDate
      && this.nights() > 0
      && Number(this.request.adults || 0) >= 1
      && Number(this.request.children || 0) >= 0
      && Number(this.request.infants || 0) >= 0
      && Number(this.request.extraBedCount || 0) >= 0
      && (
        roomLines.length > 0
        || (!!this.request.roomTypeId && !!this.request.ratePlanId && !!this.request.roomId)
      );
  }

  private loadAlternativeRoomTypes(): void {
    if (!this.request.hotelId || !this.request.checkInDate || !this.request.checkoutDate || this.nights() <= 0 || !this.request.roomTypeId) {
      return;
    }

    const candidates = this.roomTypes.filter(roomType =>
      roomType.id !== this.request.roomTypeId
      && !roomType.status?.toLowerCase().includes('inactive')
    );
    if (!candidates.length) {
      return;
    }

    const snapshot = this.createAlternativeRoomTypeSnapshot();
    const requestId = ++this.alternativeRequestId;
    this.alternativesLoading = true;
    forkJoin(candidates.map(roomType =>
      this.walkInService.checkAvailability({
        hotelId: this.request.hotelId,
        checkInDate: this.request.checkInDate,
        checkoutDate: this.request.checkoutDate,
        adults: Number(this.request.adults || 1),
        children: Number(this.request.children || 0),
        infants: Number(this.request.infants || 0),
        roomTypeId: roomType.id,
        ratePlanId: this.request.ratePlanId || null,
        roomHoldToken: this.request.roomHoldToken || null,
      }).pipe(
        map(response => response.availableRooms.length ? {
          roomTypeId: roomType.id,
          roomTypeLabel: this.roomTypeDisplayName(roomType),
          availableRooms: response.availableRooms,
        } : null),
        catchError(() => of(null))
      )
    )).subscribe({
      next: suggestions => {
        if (!this.isCurrentAlternativeRoomTypeRequest(requestId, snapshot)) {
          return;
        }
        this.alternativeRoomTypes = suggestions.filter((suggestion): suggestion is RoomTypeAvailabilitySuggestion => !!suggestion);
      },
      complete: () => {
        if (requestId === this.alternativeRequestId) {
          this.alternativesLoading = false;
        }
      },
    });
  }

  private createAlternativeRoomTypeSnapshot(): AlternativeRoomTypeSnapshot {
    return {
      hotelId: this.request.hotelId,
      checkInDate: this.request.checkInDate,
      checkoutDate: this.request.checkoutDate,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
      infants: Number(this.request.infants || 0),
      roomTypeId: this.request.roomTypeId,
      ratePlanId: this.request.ratePlanId || null,
    };
  }

  private isCurrentAlternativeRoomTypeRequest(requestId: number, snapshot: AlternativeRoomTypeSnapshot): boolean {
    if (requestId !== this.alternativeRequestId) {
      return false;
    }

    const current = this.createAlternativeRoomTypeSnapshot();
    return current.hotelId === snapshot.hotelId
      && current.checkInDate === snapshot.checkInDate
      && current.checkoutDate === snapshot.checkoutDate
      && current.adults === snapshot.adults
      && current.children === snapshot.children
      && current.infants === snapshot.infants
      && current.roomTypeId === snapshot.roomTypeId
      && current.ratePlanId === snapshot.ratePlanId;
  }

  private ensureRatePlanSelected(): void {
    if (!this.ratePlans.length) {
      return;
    }

    if (this.request.ratePlanId && this.ratePlans.some(ratePlan => ratePlan.id === this.request.ratePlanId)) {
      return;
    }

    this.request.ratePlanId = this.preferredRatePlan()?.id || '';
  }

  private preferredRatePlan(): RateInventoryLookup | null {
    return this.ratePlans.find(ratePlan => `${ratePlan.name} ${ratePlan.code}`.toLowerCase().includes('default'))
      || this.ratePlans.find(ratePlan => `${ratePlan.name} ${ratePlan.code}`.toLowerCase().includes('room only'))
      || this.ratePlans.find(ratePlan => !ratePlan.status?.toLowerCase().includes('inactive'))
      || this.ratePlans[0]
      || null;
  }

  private registerShellFilters(): void {
    const config = this.walkInShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private walkInShellFilterConfig(): ShellTopFilterConfig {
    const selectedHotelId = this.request.hotelId || this.defaultWalkInHotelId();
    return {
      screenId: 'walk-in-booking',
      title: this.t('frontOffice.walkIn.filtersTitle', 'Walk-in Booking Filters'),
      fields: this.isSuperAdmin()
        ? [
            {
              id: 'hotelId',
              label: this.t('frontOffice.common.hotel', 'Hotel'),
              type: 'select',
              options: [
                { label: this.t('frontOffice.common.selectHotel', 'Select hotel'), value: '' },
                ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
              ],
              defaultValue: selectedHotelId,
              countAsActive: false,
              width: 'lg',
            },
          ]
        : [],
      values: { hotelId: selectedHotelId },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    if (!this.isSuperAdmin()) {
      return;
    }

    const nextHotelId = values['hotelId'] || '';
    if (nextHotelId === this.request.hotelId) {
      return;
    }

    this.request.hotelId = nextHotelId;
    this.hotelSelectionChanged();
  }

  private loadLookups(): void {
    this.isLoading = true;
    forkJoin({
      hotels: this.rateInventory.listHotels().pipe(catchError(() => of([]))),
      bookingSources: this.sourceChannel.listBookingSources({ page: 1, size: 100, status: 'Active' }).pipe(catchError(() => of({ items: [] } as any))),
      customerTypes: this.guestCustomer.listCustomerTypes({ page: 1, size: 100, status: 'Active' }).pipe(catchError(() => of({ items: [] } as any))),
      guestTypes: this.guestCustomer.listGuestTypes({ page: 1, size: 100, status: 'Active' }).pipe(catchError(() => of({ items: [] } as any))),
      documentTypes: this.guestCustomer.listDocumentTypes({ page: 1, size: 100, status: 'Active' }).pipe(catchError(() => of({ items: [] } as any))),
      paymentMethods: this.billingPromotions.listPaymentMethods({ page: 1, size: 100, status: 'Active' }).pipe(catchError(() => of({ items: [] } as any))),
    }).subscribe({
      next: lookups => {
        this.hotels = this.hotelsForCurrentUser(lookups.hotels);
        this.bookingSources = lookups.bookingSources.items || [];
        this.customerTypes = lookups.customerTypes.items || [];
        this.guestTypes = lookups.guestTypes.items || [];
        this.documentTypes = lookups.documentTypes.items || [];
        this.paymentMethods = lookups.paymentMethods.items || [];
        this.applyDefaults();
        this.registerShellFilters();
      },
      complete: () => {
        this.isLoading = false;
      },
    });
  }

  private applyRackPrefill(): void {
    const params = this.route.snapshot.queryParamMap;
    const hotelId = params.get('hotelId');
    const roomTypeId = params.get('roomTypeId');
    const roomId = params.get('roomId');
    const checkInDate = params.get('checkInDate');
    const checkoutDate = params.get('checkoutDate');
    const ratePlanId = params.get('ratePlanId');
    const adults = Number(params.get('adults') || 0);
    const children = Number(params.get('children') || 0);
    const extraBedParam = params.get('extraBedCount');
    const extraBedCount = Number(extraBedParam || 0);
    const guestName = params.get('guestName');
    const mobileNumber = params.get('mobileNumber');
    const email = params.get('email');
    const notes = params.get('notes');

    if (hotelId) {
      this.request.hotelId = hotelId;
    }
    if (roomTypeId) {
      this.request.roomTypeId = roomTypeId;
    }
    if (roomId) {
      this.request.roomId = roomId;
    }
    if (ratePlanId) {
      this.request.ratePlanId = ratePlanId;
    }
    if (checkInDate) {
      this.request.checkInDate = checkInDate;
      this.request.checkoutDate = checkoutDate || addDaysIso(checkInDate, 1);
    } else if (checkoutDate) {
      this.request.checkoutDate = checkoutDate;
    }
    if (adults > 0) {
      this.request.adults = adults;
    }
    if (children >= 0) {
      this.request.children = children;
    }
    if (extraBedParam !== null && extraBedCount >= 0) {
      this.request.extraBedRequired = extraBedCount > 0;
      this.request.extraBedCount = extraBedCount;
    }
    if (guestName) {
      const [firstName, ...lastName] = guestName.trim().split(/\s+/);
      this.request.guest.firstName = firstName || '';
      this.request.guest.lastName = lastName.join(' ') || null;
    }
    if (mobileNumber) {
      this.request.guest.mobileNumber = mobileNumber;
    }
    if (email) {
      this.request.guest.email = email;
    }
    if (notes) {
      this.request.specialRequest = notes;
    }

    this.shouldLoadRackAvailability = !!(this.request.hotelId && this.request.roomTypeId);
  }

  private applyDefaults(): void {
    if (this.request.hotelId && !this.canUseHotel(this.request.hotelId)) {
      this.request.hotelId = '';
    }

    if (!this.request.hotelId) {
      this.request.hotelId = this.defaultWalkInHotelId();
    }
    if (this.request.hotelId) {
      this.hotelChanged();
    }
    const source = this.bookingSources.find(item => `${item.bookingSourceName} ${item.bookingSourceCode}`.toLowerCase().includes('walk'))
      || this.bookingSources.find(item => `${item.bookingSourceName} ${item.bookingSourceCode}`.toLowerCase().includes('front'));
    if (source) {
      this.request.bookingSourceId = source.id;
    }
    const customerType = this.customerTypes.find(item => `${item.customerTypeName} ${item.customerTypeCode}`.toLowerCase().includes('walk'))
      || this.customerTypes.find(item => `${item.customerTypeName} ${item.customerTypeCode}`.toLowerCase().includes('individual'));
    if (customerType) {
      this.request.guest.customerTypeId = customerType.id;
    }
    const guestType = this.guestTypes.find(item => `${item.guestTypeName} ${item.guestTypeCode}`.toLowerCase().includes('adult'));
    if (guestType) {
      this.request.guest.guestTypeId = guestType.id;
    }
  }

  private hotelsForCurrentUser(hotels: RateInventoryLookup[]): RateInventoryLookup[] {
    if (this.isSuperAdmin()) {
      return hotels;
    }

    const allowedHotelIds = this.allowedHotelIds();
    if (!allowedHotelIds.size) {
      return hotels;
    }

    return hotels.filter(hotel => allowedHotelIds.has(hotel.id));
  }

  private defaultWalkInHotelId(): string {
    const user = this.auth.currentUser();
    const selectedHotelId = user?.selectedHotelId;
    if (selectedHotelId && this.canUseHotel(selectedHotelId)) {
      return selectedHotelId;
    }

    const primaryHotelId = user?.hotels.find(hotel => hotel.isPrimaryHotel && hotel.canAccessHotel)?.hotelId;
    if (primaryHotelId && this.canUseHotel(primaryHotelId)) {
      return primaryHotelId;
    }

    const firstAccessibleHotelId = user?.hotels.find(hotel => hotel.canAccessHotel)?.hotelId;
    if (firstAccessibleHotelId && this.canUseHotel(firstAccessibleHotelId)) {
      return firstAccessibleHotelId;
    }

    return this.hotels[0]?.id || '';
  }

  private canUseHotel(hotelId: string): boolean {
    if (!hotelId || this.isSuperAdmin()) {
      return !!hotelId;
    }

    const allowedHotelIds = this.allowedHotelIds();
    return !allowedHotelIds.size || allowedHotelIds.has(hotelId);
  }

  private allowedHotelIds(): Set<string> {
    return new Set((this.auth.currentUser()?.hotels || [])
      .filter(hotel => hotel.canAccessHotel)
      .map(hotel => hotel.hotelId));
  }

  private isSuperAdmin(): boolean {
    const user = this.auth.currentUser();
    return this.auth.hasRoleCode('SUPER_ADMIN') || user?.userType === 'SuperAdmin';
  }

  private validateStayRoom(requireRoom = true, requireRatePlan = true): boolean {
    this.clearMessages();
    const errors: string[] = [];
    const invalidFields = new Set<string>();
    const addError = (field: string, message: string) => {
      invalidFields.add(field);
      errors.push(message);
    };

    if (!this.request.hotelId) addError('hotelId', this.t('validation.hotelRequired', 'Hotel is required.'));
    if (!this.request.checkInDate) addError('checkInDate', this.t('validation.checkInRequired', 'Check-in date is required.'));
    if (!this.request.checkoutDate) addError('checkoutDate', this.t('validation.checkoutRequired', 'Checkout date is required.'));
    if (this.nights() <= 0) addError('checkoutDate', this.t('validation.checkoutAfterCheckin', 'Checkout date must be greater than check-in date.'));
    if (Number(this.request.adults || 0) < 1) addError('adults', this.t('validation.adultsAtLeastOne', 'Adults must be at least 1.'));
    if (Number(this.request.children || 0) < 0) addError('children', this.t('validation.childrenNotNegative', 'Children cannot be negative.'));
    if (Number(this.request.infants || 0) < 0) addError('infants', this.t('validation.infantsNotNegative', 'Infants cannot be negative.'));
    if (Number(this.request.extraBedCount || 0) < 0) addError('extraBedCount', this.t('validation.extraBedCountNotNegative', 'Extra bed count cannot be negative.'));
    if (!this.request.roomTypeId) addError('roomTypeId', this.t('validation.roomTypeRequired', 'Room type is required.'));
    if (requireRatePlan && !this.request.ratePlanId) addError('ratePlanId', this.t('validation.ratePlanRequired', 'Rate plan is required.'));
    if (requireRoom && this.request.action === 'ConfirmAndCheckIn' && !this.hasRoomForCheckIn()) addError('roomId', this.t('validation.roomNumberRequiredForCheckIn', 'Room number is required for Confirm & Check-in.'));
    this.errors = errors;
    this.invalidFields = invalidFields;
    return !errors.length;
  }

  private validateAll(action: WalkInBookingAction): boolean {
    this.request.action = action;
    if (!this.validateStayRoom(action === 'ConfirmAndCheckIn')) {
      return false;
    }
    const errors: string[] = [];
    const invalidFields = new Set<string>();
    const addError = (field: string, message: string) => {
      invalidFields.add(field);
      errors.push(message);
    };

    if (!this.request.guest.firstName.trim()) addError('guest.firstName', this.t('validation.firstNameRequired', 'First name is required.'));
    if (!this.request.guest.mobileNumber.trim()) addError('guest.mobileNumber', this.t('validation.mobileRequired', 'Mobile number is required.'));
    if (action === 'ConfirmAndCheckIn' && !this.request.guest.documentTypeId) addError('guest.documentTypeId', this.t('validation.documentTypeRequired', 'Document type is required.'));
    if (action === 'ConfirmAndCheckIn' && !this.request.guest.documentNumber?.trim()) {
      addError('guest.documentNumber', this.documentNumberRequiredMessage());
    } else if (this.request.guest.documentNumber?.trim()) {
      const documentNumberError = this.documentNumberValidationMessage();
      if (documentNumberError) {
        addError('guest.documentNumber', documentNumberError);
      }
    }
    const hasPhysicalRoomAssignment = this.hasPhysicalRoomAssignmentForSubmit();
    if (!this.quote) addError('quote', this.t('frontOffice.walkIn.calculateBeforeConfirming', 'Calculate price before confirming.'));
    if (this.quoteExpired()) addError('quote', this.t('frontOffice.walkIn.priceExpiredRefresh', 'Price quote expired. Refresh price before confirming.'));
    if (hasPhysicalRoomAssignment && this.roomHoldExpired()) addError('roomId', this.t('frontOffice.walkIn.roomHoldExpiredRefresh', 'Room hold expired. Refresh availability and price.'));
    if (hasPhysicalRoomAssignment && !this.hasRoomHoldsForSubmit()) addError('roomId', this.t('frontOffice.walkIn.roomHoldRequiredRefresh', 'Refresh price to hold the selected room before confirming.'));
    if (!this.request.payment.paymentOption) addError('payment.paymentOption', this.t('validation.paymentOptionRequired', 'Payment option is required.'));
    if (Number(this.request.payment.paymentAmount || 0) < 0) addError('payment.paymentAmount', this.t('validation.paymentAmountNotNegative', 'Payment amount cannot be negative.'));
    if (this.quote?.advanceRequired && Number(this.request.payment.paymentAmount || 0) < this.quote.advanceRequired) {
      addError('payment.paymentAmount', this.t('validation.advancePaymentRequired', 'Advance payment of {amount} is required before confirming.', { amount: this.money(this.quote.advanceRequired) }));
    }
    if (Number(this.request.payment.paymentAmount || 0) > 0 && !this.request.payment.paymentMethodId) addError('payment.paymentMethodId', this.t('validation.paymentMethodRequiredWhenCollecting', 'Payment method is required when collecting payment.'));
    if (Number(this.request.payment.paymentAmount || 0) > Number(this.quote?.grandTotal || Number.MAX_SAFE_INTEGER)) addError('payment.paymentAmount', this.t('validation.paymentAmountCannotExceedTotal', 'Payment amount cannot exceed grand total.'));
    const referenceModes = ['Card', 'UPI', 'BankTransfer', 'PaymentGateway'];
    if (Number(this.request.payment.paymentAmount || 0) > 0 && referenceModes.includes(this.request.payment.paymentMode) && !this.request.payment.transactionReference?.trim()) {
      addError('payment.transactionReference', this.t('validation.transactionReferenceRequiredForMode', 'Transaction reference is required for the selected payment mode.'));
    }
    this.errors = errors;
    this.invalidFields = invalidFields;
    return !errors.length;
  }

  private apiErrors(error: unknown, fallback: string): string[] {
    if (this.isTooManyRequests(error)) {
      return [this.tooManyRequestsMessage()];
    }

    const response = error as { error?: unknown; message?: string; statusText?: string };
    const body = response.error;
    const messages: string[] = [];
    this.collectErrorMessages(body, messages);
    this.collectErrorMessages(response.message, messages);
    this.collectErrorMessages(response.statusText, messages);
    const normalizedMessages = [...new Set(messages.map(message => message.trim()).filter(Boolean))]
      .filter(message => message !== '[object Object]' && !this.isHttpTransportMessage(message));
    const specificMessages = normalizedMessages.filter(message => !this.isGenericValidationSummary(message));
    return specificMessages.length ? specificMessages : normalizedMessages.length ? normalizedMessages : [fallback];
  }

  private collectErrorMessages(value: unknown, messages: string[]): void {
    if (!value) {
      return;
    }

    if (typeof value === 'string') {
      messages.push(value);
      return;
    }

    if (Array.isArray(value)) {
      value.forEach(item => this.collectErrorMessages(item, messages));
      return;
    }

    if (typeof value !== 'object') {
      messages.push(String(value));
      return;
    }

    const record = value as Record<string, unknown>;
    this.collectErrorMessages(record['message'], messages);
    this.collectErrorMessages(record['detail'], messages);
    if (!messages.length) {
      this.collectErrorMessages(record['title'], messages);
    }
    this.collectErrorMessages(record['errors'], messages);
    if (!record['message'] && !record['detail'] && !record['title'] && !record['errors']) {
      Object.values(record).forEach(item => this.collectErrorMessages(item, messages));
    }
  }

  private isTooManyRequests(error: unknown): boolean {
    const response = error as { status?: number; error?: unknown };
    if (response.status === 429) {
      return true;
    }

    const body = response.error as { status?: number; statusCode?: number; code?: string } | string | undefined;
    if (typeof body === 'string') {
      return body.toLowerCase().includes('too many requests');
    }

    return body?.status === 429
      || body?.statusCode === 429
      || `${body?.code || ''}`.toLowerCase() === 'too_many_requests';
  }

  private tooManyRequestsMessage(): string {
    return this.t(
      'frontOffice.walkIn.tooManyRoomChecks',
      'Too many room checks. Please wait a few seconds, then click Recheck Rooms.'
    );
  }

  private isHttpTransportMessage(message: string): boolean {
    return /^Http failure response for /i.test(message)
      || /^(Bad Request|Unauthorized|Forbidden|Not Found|Internal Server Error|OK)$/i.test(message);
  }

  private isGenericValidationSummary(message: string): boolean {
    return /^(Booking quote request|Walk-in quote request|Booking request|Walk-in booking request) is invalid\.?$/i.test(message);
  }

  private isQuotePolicyBlockError(messages: string[]): boolean {
    return messages.some(message => /same-day booking is not allowed/i.test(message));
  }

  hasRoomAvailabilityAlert(): boolean {
    return this.errors.some(error =>
      this.isAvailabilityError(error)
      || /selected room is no longer available|refresh availability|recheck rooms/i.test(error)
    );
  }

  private markQuoteErrorFields(messages: string[]): void {
    if (!this.isQuotePolicyBlockError(messages)) {
      return;
    }

    const nextInvalidFields = new Set(this.invalidFields);
    nextInvalidFields.add('checkInDate');
    this.invalidFields = nextInvalidFields;
  }

  private isAvailabilityError(message: string): boolean {
    const normalized = message.toLowerCase();
    return normalized.includes('availability')
      || normalized.includes('assignable')
      || normalized.includes('available room')
      || normalized.includes('vacant room');
  }

  private clearRoomAndQuoteState(cancelAvailability = true, clearSelectedRooms = true): void {
    if (cancelAvailability) {
      const wasAvailabilityLoading = this.availabilityLoading;
      this.clearAutoAvailabilityTimer();
      this.availabilityRequestId++;
      this.availabilityLoading = false;
      if (wasAvailabilityLoading) {
        this.isLoading = false;
      }
    }
    this.availabilityChecked = false;
    this.request.roomId = null;
    this.clearAlreadyAddedNotice();
    if (clearSelectedRooms) {
      this.selectedRoomLines = [];
      this.syncRoomLinesToRequest();
    }
    this.clearRoomHoldState();
    this.availableRooms = [];
    this.alternativeRoomTypes = [];
    this.alternativesLoading = false;
    this.alternativeRequestId++;
    this.clearQuoteState();
    this.clearAvailabilityMessages();
  }

  private clearQuoteState(): void {
    this.quoteRequestId++;
    if (this.quoteRequestInFlight) {
      this.quoteRequestInFlight = false;
      this.isLoading = false;
    }
    this.quote = null;
    this.request.quoteId = null;
    this.request.quoteToken = null;
    this.errors = this.errors.filter(error =>
      error !== this.t('frontOffice.walkIn.calculateBeforeConfirming', 'Calculate price before confirming.')
      && error !== this.t('frontOffice.walkIn.priceExpiredRefresh', 'Price quote expired. Refresh price before confirming.')
      && error !== this.t('frontOffice.walkIn.roomHoldExpiredRefresh', 'Room hold expired. Refresh availability and price.')
      && !error.startsWith('Advance payment of ')
    );
  }

  private clearRoomHoldState(): void {
    this.request.roomHoldId = null;
    this.request.roomHoldToken = null;
    this.request.roomHolds = [];
  }

  private syncRoomLinesToRequest(): void {
    this.request.roomLines = this.selectedRoomLines.map((line, index) => ({
      lineNumber: index + 1,
      roomTypeId: line.roomTypeId,
      ratePlanId: line.ratePlanId,
      roomId: line.roomId,
      adults: Number(line.adults || 1),
      children: Number(line.children || 0),
      infants: Number(line.infants || 0),
      extraBedRequired: !!line.extraBedRequired,
      extraBedCount: Number(line.extraBedCount || 0),
      roomPreference: line.roomPreference || null,
    }));

    if (!this.selectedRoomLines.length && this.request.roomLines?.length) {
      this.request.roomLines = [];
    }
  }

  private submitRequest(action: WalkInBookingAction): WalkInBookingRequest {
    this.syncRoomLinesToRequest();
    const roomLines = this.roomLinesForSubmit();
    const activeLine = roomLines.find(line => line.roomId === this.request.roomId) || roomLines[0] || null;
    const totals = this.roomLineTotals(roomLines);
    const roomHolds = this.quote?.roomHolds?.length
      ? this.quote.roomHolds.map(hold => ({
        roomId: hold.roomId,
        holdId: hold.holdId,
        holdToken: hold.holdToken,
      }))
      : [...(this.request.roomHolds || [])];

    return {
      ...this.request,
      action,
      roomLines,
      roomHolds,
      roomTypeId: activeLine?.roomTypeId || this.request.roomTypeId,
      ratePlanId: activeLine?.ratePlanId || this.request.ratePlanId,
      roomId: activeLine?.roomId || this.request.roomId || null,
      adults: totals.adults,
      children: totals.children,
      infants: totals.infants,
      extraBedRequired: totals.extraBedRequired,
      extraBedCount: totals.extraBedCount,
    };
  }

  private roomLinesForSubmit(): WalkInBookingRoomLineInput[] {
    if (this.request.roomLines?.length) {
      return this.request.roomLines.map((line, index) => ({
        ...line,
        lineNumber: index + 1,
        adults: Number(line.adults || 1),
        children: Number(line.children || 0),
        infants: Number(line.infants || 0),
        extraBedRequired: !!line.extraBedRequired,
        extraBedCount: Number(line.extraBedCount || 0),
        roomPreference: line.roomPreference || null,
      }));
    }

    if (!this.request.roomTypeId || !this.request.ratePlanId || !this.request.roomId) {
      return [];
    }

    return [
      {
        lineNumber: 1,
        roomTypeId: this.request.roomTypeId,
        ratePlanId: this.request.ratePlanId,
        roomId: this.request.roomId,
        adults: Number(this.request.adults || 1),
        children: Number(this.request.children || 0),
        infants: Number(this.request.infants || 0),
        extraBedRequired: !!this.request.extraBedRequired,
        extraBedCount: Number(this.request.extraBedCount || 0),
        roomPreference: this.request.specialRequest?.trim() || null,
      },
    ];
  }

  private hasRoomHoldsForSubmit(): boolean {
    const roomLines = this.roomLinesForSubmit().filter(line => !!line.roomId);
    if (!roomLines.length) {
      return false;
    }

    const holds = this.quote?.roomHolds?.length
      ? this.quote.roomHolds.map(hold => ({ roomId: hold.roomId, holdId: hold.holdId, holdToken: hold.holdToken }))
      : this.request.roomHolds || [];
    return roomLines.every(line =>
      holds.some(hold => hold.roomId === line.roomId && !!hold.holdId && !!hold.holdToken)
      || (this.request.roomId === line.roomId && !!(this.quote?.roomHoldToken || this.request.roomHoldToken))
    );
  }

  private hasPhysicalRoomAssignmentForSubmit(): boolean {
    return this.roomLinesForSubmit().some(line => !!line.roomId);
  }

  private roomLineTotals(roomLines: WalkInBookingRoomLineInput[]) {
    if (!roomLines.length) {
      return {
        adults: Number(this.request.adults || 1),
        children: Number(this.request.children || 0),
        infants: Number(this.request.infants || 0),
        extraBedRequired: !!this.request.extraBedRequired,
        extraBedCount: Number(this.request.extraBedCount || 0),
      };
    }

    return {
      adults: Math.max(1, roomLines.reduce((sum, line) => sum + Number(line.adults || 1), 0)),
      children: roomLines.reduce((sum, line) => sum + Number(line.children || 0), 0),
      infants: roomLines.reduce((sum, line) => sum + Number(line.infants || 0), 0),
      extraBedRequired: roomLines.some(line => !!line.extraBedRequired || Number(line.extraBedCount || 0) > 0),
      extraBedCount: roomLines.reduce((sum, line) => sum + Number(line.extraBedCount || 0), 0),
    };
  }

  private roomLineKey(roomLines: WalkInBookingRoomLineInput[]): string {
    return roomLines
      .map((line, index) => [
        index + 1,
        line.roomTypeId,
        line.ratePlanId,
        line.roomId,
        Number(line.adults || 1),
        Number(line.children || 0),
        Number(line.infants || 0),
        !!line.extraBedRequired,
        Number(line.extraBedCount || 0),
      ].join(','))
      .join(';');
  }

  private clearMessages(): void {
    this.errors = [];
    this.invalidFields = new Set<string>();
  }

  private clearAvailabilityMessages(): void {
    this.errors = this.errors.filter(error => !this.isAvailabilityError(error));
  }

  private validationMessagesForField(field: string): string[] {
    const messages: Record<string, string[]> = {
      hotelId: [this.t('validation.hotelRequired', 'Hotel is required.')],
      checkInDate: [this.t('validation.checkInRequired', 'Check-in date is required.')],
      checkoutDate: [
        this.t('validation.checkoutRequired', 'Checkout date is required.'),
        this.t('validation.checkoutAfterCheckin', 'Checkout date must be greater than check-in date.'),
      ],
      adults: [this.t('validation.adultsAtLeastOne', 'Adults must be at least 1.')],
      children: [this.t('validation.childrenNotNegative', 'Children cannot be negative.')],
      infants: [this.t('validation.infantsNotNegative', 'Infants cannot be negative.')],
      extraBedCount: [this.t('validation.extraBedCountNotNegative', 'Extra bed count cannot be negative.')],
      quote: [
        this.t('frontOffice.walkIn.calculateBeforeConfirming', 'Calculate price before confirming.'),
        this.t('frontOffice.walkIn.priceExpiredRefresh', 'Price quote expired. Refresh price before confirming.'),
      ],
      roomTypeId: [this.t('validation.roomTypeRequired', 'Room type is required.')],
      ratePlanId: [this.t('validation.ratePlanRequired', 'Rate plan is required.')],
      roomId: [
        this.t('validation.roomNumberRequiredForCheckIn', 'Room number is required for Confirm & Check-in.'),
        this.t('frontOffice.walkIn.roomHoldExpiredRefresh', 'Room hold expired. Refresh availability and price.'),
        this.t('frontOffice.walkIn.roomHoldRequiredRefresh', 'Refresh price to hold the selected room before confirming.'),
      ],
      'guest.firstName': [this.t('validation.firstNameRequired', 'First name is required.')],
      'guest.mobileNumber': [this.t('validation.mobileRequired', 'Mobile number is required.')],
      'guest.dateOfBirth': [this.t('validation.dateOfBirthCannotBeFuture', 'Date of birth cannot be a future date.')],
      'guest.documentTypeId': [this.t('validation.documentTypeRequired', 'Document type is required.')],
      'guest.documentNumber': [this.documentNumberRequiredMessage()],
      'payment.paymentOption': [this.t('validation.paymentOptionRequired', 'Payment option is required.')],
      'payment.paymentMethodId': [this.t('validation.paymentMethodRequiredWhenCollecting', 'Payment method is required when collecting payment.')],
      'payment.paymentAmount': [
        this.t('validation.paymentAmountNotNegative', 'Payment amount cannot be negative.'),
        this.t('validation.paymentAmountCannotExceedTotal', 'Payment amount cannot exceed grand total.'),
      ],
      'payment.transactionReference': [this.t('validation.transactionReferenceRequiredForMode', 'Transaction reference is required for the selected payment mode.')],
    };

    return messages[field] || [];
  }

  private setPaymentCollectionAmount(amount: number): void {
    this.request.payment.paymentOption = 'PayNow';
    this.request.payment.paymentAmount = amount;

    if (!this.request.payment.paymentMethodId && this.paymentMethods.length) {
      const cashMethod = this.paymentMethods.find(method => method.paymentMethodName.toLowerCase().includes('cash'));
      this.request.payment.paymentMethodId = (cashMethod || this.paymentMethods[0]).id;
      this.request.payment.paymentMode = this.paymentModeFromMethod(cashMethod || this.paymentMethods[0]);
    } else if (this.request.payment.paymentMethodId) {
      const method = this.paymentMethods.find(item => item.id === this.request.payment.paymentMethodId);
      this.request.payment.paymentMode = method ? this.paymentModeFromMethod(method) : 'Cash';
    } else {
      this.request.payment.paymentMode = 'Cash';
    }

    this.clearFieldError('payment.paymentAmount');
    this.clearFieldError('payment.paymentMethodId');
  }

  private referenceRequired(mode: WalkInPaymentMode): boolean {
    return ['Card', 'UPI', 'BankTransfer', 'PaymentGateway'].includes(mode);
  }

  private paymentModeFromMethod(method: PaymentMethodMaster): WalkInPaymentMode {
    const name = `${method.paymentMethodName} ${method.paymentMethodCode}`.toLowerCase();
    if (name.includes('upi')) return 'UPI';
    if (name.includes('card')) return 'Card';
    if (name.includes('bank')) return 'BankTransfer';
    if (name.includes('gateway')) return 'PaymentGateway';
    return 'Cash';
  }

  private emptyRequest(): WalkInBookingRequest {
    return {
      hotelId: '',
      quoteId: null,
      quoteToken: null,
      bookingType: 'WalkIn',
      bookingSourceId: 5,
      checkInDate: todayIso(),
      checkInTime: timeNow(),
      checkoutDate: tomorrowIso(),
      adults: 1,
      children: 0,
      infants: 0,
      roomTypeId: '',
      ratePlanId: '',
      roomId: null,
      roomHoldId: null,
      roomHoldToken: null,
      roomHolds: [],
      extraBedRequired: false,
      extraBedCount: 0,
      roomLines: [],
      guest: {
        customerId: null,
        guestId: null,
        customerTypeId: 1,
        guestTypeId: 1,
        guestCategoryId: null,
        firstName: '',
        lastName: null,
        mobileNumber: '',
        email: null,
        gender: null,
        dateOfBirth: null,
        nationality: 'Indian',
        addressLine: null,
        city: null,
        state: null,
        country: 'India',
        postalCode: null,
        documentTypeId: null,
        documentNumber: null,
        documentFileName: null,
        documentFileUrl: null,
        documentFileStoragePath: null,
        remarks: null,
      },
      payment: {
        paymentOption: 'PayAtHotel',
        paymentMethodId: null,
        paymentMode: 'PayAtHotel',
        paymentAmount: 0,
        depositAmount: 0,
        transactionReference: null,
        remarks: null,
      },
      vehicleNumber: null,
      specialRequest: null,
      action: 'ConfirmAndCheckIn',
    };
  }
}
