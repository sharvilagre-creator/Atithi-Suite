import { CommonModule } from '@angular/common';
import { Component, ElementRef, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, forkJoin, map, Observable, of } from 'rxjs';

import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import type {
  AvailabilitySearchRequest,
  AvailabilitySearchResponse,
  AvailabilitySearchResult,
} from '../../core/models/availability-search.model';
import type { BookingQuoteRequest, BookingQuoteResponse, BookingQuoteRoomLineResponse } from '../../core/models/booking-quote.model';
import {
  NewReservationCustomerInput,
  NewReservationGuestDocumentInput,
  NewReservationGuestInput,
  NewReservationPaymentInput,
  NewReservationRequest,
  NewReservationResponse,
  NewReservationRoomLineInput,
} from '../../core/models/new-reservation.model';
import { BookingAction, BookingPaymentMode, BookingPaymentOption, BookingType } from '../../core/models/new-reservation.model';
import type { PaymentMethodMaster } from '../../core/models/billing-promotions.model';
import type {
  CorporateCustomer,
  CustomerType,
  DocumentType,
  GuestCategory,
  GuestType,
} from '../../core/models/guest-customer.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { RoomMaster } from '../../core/models/room-setup.model';
import type {
  BookingSource,
  TravelAgent,
} from '../../core/models/source-channel.model';
import { AvailabilitySearchService } from '../../core/services/availability-search.service';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { BookingQuoteService } from '../../core/services/booking-quote.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { NewReservationService } from '../../core/services/new-reservation.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { CommonDrawerComponent } from '../../shared/components/common-drawer/common-drawer.component';
import {
  MetroStepProgressComponent,
  type MetroProgressStep,
  type MetroProgressStepStatus,
} from '../../shared/components/metro-step-progress/metro-step-progress.component';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';

type ReservationStep =
  | 'Stay Details'
  | 'Room Selection'
  | 'Customer Details'
  | 'Guest Details'
  | 'Price Summary'
  | 'Payment'
  | 'Review & Confirm';

interface PaymentOptionUi {
  value: BookingPaymentOption;
  label: string;
  hint: string;
}

interface BookingTypeUi {
  value: BookingType;
  label: string;
}

interface PaymentModeUi {
  value: BookingPaymentMode;
  label: string;
}

type HotelLookup = RateInventoryLookup;
type RoomTypeLookup = RateInventoryLookup;
type RatePlanLookup = RateInventoryLookup;
type ReservationFormRequest = Omit<NewReservationRequest, 'payment'> & { payment: NewReservationPaymentInput };
type ReservationPageTransition = 'enter-forward' | 'exit-back' | null;
type ReservationReturnQueryParams = Record<string, string | number | boolean | null | undefined>;

interface ReservationReturnTarget {
  route: string;
  queryParams?: ReservationReturnQueryParams;
}

interface ValidationIssue {
  step: number;
  key: string;
  message: string;
  targetName?: string;
}

const RESERVATION_EXIT_ANIMATION_MS = 280;
const PAGE_ERROR_AUTO_DISMISS_MS = 6000;
const VALIDATION_FEEDBACK_AUTO_DISMISS_MS = 4500;
const QUOTE_FEEDBACK_AUTO_DISMISS_MS = 5500;
const SUCCESS_TOAST_AUTO_DISMISS_MS = 4500;

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

function tomorrowIso(): string {
  const next = new Date();
  next.setDate(next.getDate() + 1);
  return next.toISOString().slice(0, 10);
}

function enumKey(value: string) {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase())
    .replace(/^./, char => char.toLowerCase());
}

@Component({
  selector: 'app-new-reservation-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, CommonDrawerComponent, MetroStepProgressComponent],
  template: `
    <section
      class="reservation-page"
      [class.reservation-page--enter-forward]="pageTransition === 'enter-forward'"
      [class.reservation-page--exit-back]="pageTransition === 'exit-back'"
    >
      <section
        class="reservation-command-ribbon pms-command-ribbon"
        [class.reservation-command-ribbon--collapsed]="ribbonCollapsed"
        aria-label="New reservation commands"
      >
        <section class="reservation-ribbon-inner">
          @if (createdReservation) {
            <section class="reservation-ribbon-group">
              <button
                type="button"
                class="reservation-ribbon-command reservation-ribbon-command--primary"
                [attr.aria-label]="t('frontOffice.common.newReservation', 'New Reservation')"
                [attr.title]="ribbonCollapsed ? t('frontOffice.common.newReservation', 'New Reservation') : null"
                (click)="startNewReservation()"
                [disabled]="isLoading"
              >
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/add%281%29.svg" alt="" /></span>
                <span class="reservation-ribbon-label">New Reservation</span>
              </button>
              <button
                type="button"
                class="reservation-ribbon-command reservation-ribbon-command--secondary"
                [attr.aria-label]="t('frontOffice.common.bookings', 'Booking List')"
                [attr.title]="ribbonCollapsed ? t('frontOffice.common.bookings', 'Booking List') : null"
                (click)="openBookingList()"
                [disabled]="isLoading"
              >
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/open.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Booking List</span>
              </button>
              <span class="reservation-ribbon-group-title">Booking</span>
            </section>
          } @else {
            <section class="reservation-ribbon-group reservation-ribbon-group-front-office">
              <button
                type="button"
                class="reservation-ribbon-command reservation-ribbon-command--secondary"
                [attr.aria-label]="t('common.exit', 'Exit')"
                [attr.title]="ribbonCollapsed ? t('common.exit', 'Exit') : null"
                (click)="exitReservation()"
                [disabled]="isLoading"
              >
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/close.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Exit</span>
              </button>
              <span class="reservation-ribbon-group-title">{{ t('nav.front-office', 'Front Office') }}</span>
            </section>

            <section class="reservation-ribbon-group reservation-ribbon-group-new">
              <button
                type="button"
                class="reservation-ribbon-command reservation-ribbon-command--accent"
                [attr.aria-label]="t('common.save', 'Save')"
                [attr.title]="ribbonCollapsed ? t('common.save', 'Save') : null"
                (click)="createReservationAction('SaveDraft')"
                [disabled]="isLoading"
              >
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/save.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Save</span>
              </button>
              <span class="reservation-ribbon-group-title">{{ t('frontOffice.newReservation.shellTab', 'New Reservation') }}</span>
            </section>
          }
        </section>

        <button
          type="button"
          class="reservation-ribbon-collapse"
          [class.reservation-ribbon-collapse--collapsed]="ribbonCollapsed"
          [attr.aria-expanded]="!ribbonCollapsed"
          [attr.aria-label]="ribbonCollapsed ? 'Expand ribbon' : 'Collapse ribbon'"
          [attr.title]="ribbonCollapsed ? 'Expand ribbon' : 'Collapse ribbon'"
          (click)="toggleRibbon()"
        >
          <span aria-hidden="true"></span>
        </button>
      </section>

      @if (shellToastVisible()) {
        <div class="reservation-toast-stack" aria-live="polite" aria-atomic="true">
          @if (errors.length) {
            <section class="reservation-toast reservation-toast--danger">
              <div class="reservation-toast__header">
                <div class="reservation-toast__icon" aria-hidden="true">!</div>
                <div class="reservation-toast__copy">
                  <strong>{{ errorBannerTitle || t('frontOffice.newReservation.actionFailed', 'Action could not be completed') }}</strong>
                  <span>{{ t('frontOffice.newReservation.errorToastSubtitle', 'Review the message and try again.') }}</span>
                </div>
                <button
                  type="button"
                  class="reservation-toast__dismiss"
                  [attr.aria-label]="t('common.close', 'Close')"
                  (click)="dismissErrorToast()"
                >
                  x
                </button>
              </div>
              <ul class="reservation-toast__list">
                @for (error of errors; track error) {
                  <li>{{ error }}</li>
                }
              </ul>
            </section>
          }

          @if (successMessage) {
            <section class="reservation-toast reservation-toast--success">
              <div class="reservation-toast__header">
                <div class="reservation-toast__icon reservation-toast__icon--success" aria-hidden="true">OK</div>
                <div class="reservation-toast__copy">
                  <strong>{{ t('frontOffice.newReservation.savedSuccessfullyTitle', 'Reservation saved') }}</strong>
                  <span>{{ successMessage }}</span>
                </div>
                <button
                  type="button"
                  class="reservation-toast__dismiss"
                  [attr.aria-label]="t('common.close', 'Close')"
                  (click)="dismissSuccessToast()"
                >
                  x
                </button>
              </div>
            </section>
          }

          @if (quoteFeedbackVisible()) {
            <section class="reservation-toast reservation-toast--warning">
              <div class="reservation-toast__header">
                <div class="reservation-toast__icon reservation-toast__icon--warning" aria-hidden="true">i</div>
                <div class="reservation-toast__copy">
                  <strong>{{ roomQuoteTitle || t('frontOffice.newReservation.quoteNeedsAttention', 'Unable to price this stay') }}</strong>
                  <span>{{ t('frontOffice.newReservation.quoteNeedsAttentionMessage', 'Review the stay details or selected rooms, then try quoting again.') }}</span>
                </div>
                <button
                  type="button"
                  class="reservation-toast__dismiss"
                  [attr.aria-label]="t('common.close', 'Close')"
                  (click)="dismissQuoteToast()"
                >
                  x
                </button>
              </div>
              <ul class="reservation-toast__list reservation-toast__list--warning">
                @for (error of roomQuoteErrors; track error) {
                  <li>{{ error }}</li>
                }
              </ul>
              @if (quoteFeedbackNeedsStayDetailsAction()) {
                <div class="reservation-toast__actions">
                  <button type="button" class="secondary-btn small" (click)="goToStep(0)">
                    {{ t('frontOffice.newReservation.reviewStayDetails', 'Review Stay Details') }}
                  </button>
                </div>
              }
            </section>
          }

          @if (validationFeedbackVisible()) {
            <section
              class="reservation-toast reservation-toast--danger validation-summary-card"
              [class.reservation-toast--closing]="validationFeedbackClosing()"
              [style.--validation-feedback-duration]="validationFeedbackDuration()"
            >
              <div class="validation-summary-header">
                <div class="validation-summary-icon" aria-hidden="true">!</div>
                <div class="validation-summary-copy">
                  <strong>{{ validationSummaryTitle() }}</strong>
                  <span>{{ validationFeedbackSubtitle() }}</span>
                </div>
                <button
                  type="button"
                  class="reservation-toast__dismiss"
                  [attr.aria-label]="t('common.close', 'Close')"
                  (click)="dismissValidationFeedback()"
                >
                  x
                </button>
              </div>
              <div class="validation-summary-meta">
                <span class="validation-summary-pill">{{ stepLabel(steps[activeStep]) }}</span>
                <span class="validation-summary-pill validation-summary-pill--count">{{ validationIssueCountLabel() }}</span>
              </div>
              <div class="validation-summary-list">
                @for (issue of visibleValidationIssues(); track issue.key; let index = $index) {
                  <div class="validation-summary-item">
                    <span class="validation-summary-item__index">{{ index + 1 }}</span>
                    @if (issue.targetName) {
                      <button type="button" class="validation-summary-link" (click)="focusValidationIssue(issue)">{{ issue.message }}</button>
                    } @else {
                      <span class="validation-summary-item__text">{{ issue.message }}</span>
                    }
                  </div>
                }
              </div>
              @if (remainingValidationIssueCount()) {
                <div class="validation-summary-more">
                  {{ validationRemainingIssuesLabel() }}
                </div>
              }
              <div class="validation-summary-actions">
                <button type="button" class="secondary-btn small validation-summary-action" (click)="reviewFirstValidationIssue()">
                  {{ t('frontOffice.newReservation.reviewFirstField', 'Review first field') }}
                </button>
              </div>
              <div class="validation-summary-progress" aria-hidden="true"></div>
            </section>
          }
        </div>
      }

      @if (!createdReservation) {
        <app-metro-step-progress
          class="reservation-step-progress"
          [steps]="reservationProgressSteps"
          [ariaLabel]="t('frontOffice.newReservation.progressLabel', 'Reservation progress')"
          (stepSelected)="goToStep($event)"
        ></app-metro-step-progress>
      }

      <div class="reservation-workspace">
        <main class="reservation-main">
          @switch (activeStep) {
            @case (0) {
              <section class="step-panel">
                <div class="section-heading">
                  <div>
                    <h2>{{ t('frontOffice.newReservation.step.stayDetails', 'Stay Details') }}</h2>
                    <p>{{ t('frontOffice.newReservation.stayShellHelp', 'Set booking source, stay dates, guest count, and reservation context.') }}</p>
                  </div>
                </div>

                <div class="form-group-block">
                  <h3>{{ t('frontOffice.newReservation.reservationContext', 'Reservation Context') }}</h3>
                  <div class="form-grid two">
                    <label [class.field-invalid]="hasValidationError('stay.bookingType')">
                      <span>{{ t('frontOffice.common.bookingType', 'Booking Type') }} <b class="required-mark">*</b></span>
                      <select name="bookingType" [(ngModel)]="request.bookingType" (ngModelChange)="bookingTypeChanged()">
                        @for (type of bookingTypes; track type.value) {
                          <option [ngValue]="type.value">{{ bookingTypeLabel(type.value, type.label) }}</option>
                        }
                      </select>
                      @if (validationError('stay.bookingType'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label [class.field-invalid]="hasValidationError('stay.bookingSourceId')">
                      <span>{{ t('frontOffice.common.bookingSource', 'Booking Source') }} <b class="required-mark">*</b></span>
                      <select name="bookingSourceId" [(ngModel)]="request.bookingSourceId" (ngModelChange)="bookingSourceChanged()">
                        <option [ngValue]="0">{{ t('frontOffice.common.selectSource', 'Select source') }}</option>
                        @for (source of bookingSources; track source.id) {
                          <option [ngValue]="source.id">{{ source.bookingSourceName }}</option>
                        }
                      </select>
                      @if (validationError('stay.bookingSourceId'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>
                  </div>

                  <div class="form-grid three conditional-grid">
                    @if (isCorporateBooking()) {
                      <label [class.field-invalid]="hasValidationError('stay.corporateCustomerId')">
                        <span>{{ t('frontOffice.newReservation.corporateCustomer', 'Corporate Customer') }} <b class="required-mark">*</b></span>
                        <select
                          name="corporateCustomerId"
                          [(ngModel)]="request.corporateCustomerId"
                          (ngModelChange)="selectedCorporateChanged()"
                        >
                          <option [ngValue]="null">{{ t('frontOffice.newReservation.selectCompany', 'Select company') }}</option>
                          @for (company of corporateCustomers; track company.id) {
                            <option [ngValue]="company.id">{{ company.companyName }}</option>
                          }
                        </select>
                        @if (validationError('stay.corporateCustomerId'); as message) {
                          <small class="field-error">{{ message }}</small>
                        }
                      </label>
                    }

                    @if (isTravelAgentBooking() || isOtaBooking()) {
                      <label [class.field-invalid]="hasValidationError('stay.travelAgentId')">
                        <span>{{ isOtaBooking() ? t('frontOffice.newReservation.otaPartner', 'OTA Partner') : t('frontOffice.bookingType.travelAgent', 'Travel Agent') }} <b class="required-mark">*</b></span>
                        <select
                          name="travelAgentId"
                          [(ngModel)]="request.travelAgentId"
                          (ngModelChange)="selectedTravelAgentChanged()"
                        >
                          <option [ngValue]="null">{{ t('frontOffice.newReservation.selectPartner', 'Select partner') }}</option>
                          @for (agent of travelAgents; track agent.id) {
                            <option [ngValue]="agent.id">{{ agent.agentName }}</option>
                          }
                        </select>
                        @if (validationError('stay.travelAgentId'); as message) {
                          <small class="field-error">{{ message }}</small>
                        }
                      </label>
                    }

                    @if (showSourceReference()) {
                      <label [class.field-invalid]="hasValidationError('stay.sourceReferenceNumber')">
                        <span>
                          {{ isOtaBooking() ? t('frontOffice.newReservation.otaReference', 'OTA Reference') : t('frontOffice.newReservation.sourceReferenceNumber', 'Source Reference Number') }}
                          @if (isOtaBooking()) {
                            <b class="required-mark">*</b>
                          }
                        </span>
                        <input
                          name="sourceReferenceNumber"
                          [(ngModel)]="request.sourceReferenceNumber"
                          [placeholder]="t('frontOffice.newReservation.sourceReferencePlaceholder', 'Example: BCOM-882712')"
                        />
                        @if (validationError('stay.sourceReferenceNumber'); as message) {
                          <small class="field-error">{{ message }}</small>
                        }
                      </label>
                    }

                    <label>
                      <span>{{ t('frontOffice.common.expectedArrival', 'Expected Arrival') }}</span>
                      <input name="expectedArrivalTime" type="time" [(ngModel)]="request.expectedArrivalTime" />
                    </label>
                  </div>
                </div>

                <div class="form-group-block">
                  <h3>{{ t('frontOffice.newReservation.stayGuests', 'Stay & Guests') }}</h3>
                  <div class="form-grid four">
                    <label [class.field-invalid]="hasValidationError('stay.checkInDate')">
                      <span>{{ t('frontOffice.common.checkIn', 'Check-in') }} <b class="required-mark">*</b></span>
                      <input name="checkInDate" type="date" [(ngModel)]="request.checkInDate" (ngModelChange)="datesChanged()" />
                      @if (validationError('stay.checkInDate'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label [class.field-invalid]="hasValidationError('stay.checkoutDate') || hasValidationError('stay.dateRange')">
                      <span>{{ t('frontOffice.common.checkout', 'Checkout') }} <b class="required-mark">*</b></span>
                      <input name="checkoutDate" type="date" [(ngModel)]="request.checkoutDate" (ngModelChange)="datesChanged()" />
                      @if (validationError('stay.checkoutDate') || validationError('stay.dateRange'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.nights', 'Nights') }}</span>
                      <input [value]="nights()" readonly />
                    </label>

                    <label [class.field-invalid]="hasValidationError('stay.totalRooms')">
                      <span>{{ t('frontOffice.common.totalRooms', 'Total Rooms') }} <b class="required-mark">*</b></span>
                      <input name="totalRooms" type="number" min="1" [(ngModel)]="request.totalRooms" (ngModelChange)="syncRoomLine()" />
                      @if (validationError('stay.totalRooms'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label [class.field-invalid]="hasValidationError('stay.adults') || hasValidationError('stay.adultsVsRooms')">
                      <span>{{ t('frontOffice.common.adults', 'Adults') }} <b class="required-mark">*</b></span>
                      <input name="adults" type="number" min="1" [(ngModel)]="request.adults" (ngModelChange)="syncRoomLine()" />
                      @if (validationError('stay.adults') || validationError('stay.adultsVsRooms'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.children', 'Children') }}</span>
                      <input name="children" type="number" min="0" [(ngModel)]="request.children" (ngModelChange)="syncRoomLine()" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.infants', 'Infants') }}</span>
                      <input name="infants" type="number" min="0" [(ngModel)]="request.infants" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.promoCode', 'Promo Code') }}</span>
                      <input name="promoCode" [(ngModel)]="request.promoCode" [placeholder]="t('frontOffice.common.promoCodePlaceholder', 'SUMMER20')" />
                    </label>
                  </div>

                  <label class="full-field">
                    <span>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</span>
                    <textarea
                      name="specialRequest"
                      [(ngModel)]="request.specialRequest"
                      rows="3"
                      [placeholder]="t('frontOffice.newReservation.specialRequestPlaceholder', 'Late check-in, high floor, quiet room...')"
                    ></textarea>
                  </label>
                </div>
              </section>
            }

            @case (1) {
              <section class="step-panel">
                <div class="section-heading">
                  <div>
                    <h2>{{ t('frontOffice.newReservation.step.roomSelection', 'Room Selection') }}</h2>
                    <p>{{ t('frontOffice.newReservation.roomSelectionHelp', 'Search date-wise availability, pick a room type and rate plan, then continue to customer details.') }}</p>
                  </div>
                </div>

                <div class="form-group-block compact">
                  <div class="form-grid four">
                    <label>
                      <span>{{ t('roomMaster.roomType', 'Room Type') }} <b class="required-mark">*</b></span>
                      <select
                        name="roomTypeId"
                        [(ngModel)]="roomDraft.roomTypeId"
                        (ngModelChange)="clearValidationIssues(1); roomDraftChanged()"
                      >
                        <option value="">{{ t('frontOffice.common.selectRoomType', 'Select room type') }}</option>
                        @for (roomType of roomTypes; track roomType.id) {
                          <option [ngValue]="roomType.id">{{ roomType.name }}</option>
                        }
                      </select>
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.ratePlan', 'Rate Plan') }} <b class="required-mark">*</b></span>
                      <select name="ratePlanId" [(ngModel)]="roomDraft.ratePlanId" (ngModelChange)="clearValidationIssues(1); roomDraftChanged()">
                        <option value="">{{ t('frontOffice.common.selectRatePlan', 'Select rate plan') }}</option>
                        @for (ratePlan of filteredRatePlans(); track ratePlan.id) {
                          <option [ngValue]="ratePlan.id">{{ ratePlan.name }}</option>
                        }
                      </select>
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.extraBeds', 'Extra Beds') }}</span>
                      <input
                        name="extraBedCount"
                        type="number"
                        min="0"
                        [(ngModel)]="roomDraft.extraBedCount"
                        (ngModelChange)="roomDraftChanged()"
                      />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.roomPreference', 'Room Preference') }}</span>
                      <input
                        name="roomPreference"
                        [(ngModel)]="roomDraft.roomPreference"
                        [placeholder]="t('frontOffice.common.highFloor', 'High floor')"
                        (ngModelChange)="roomDraftChanged()"
                      />
                    </label>
                  </div>

                  <div class="room-selection-actions">
                    <button
                      type="button"
                      class="secondary-btn small"
                      (click)="addRoomFromDraft()"
                      [disabled]="!roomDraft.roomTypeId || !roomDraft.ratePlanId || isLoading"
                    >
                      {{ request.roomLines.length ? t('frontOffice.newReservation.addAnotherRoom', 'Add Another Room') : t('frontOffice.newReservation.addRoom', 'Add Room') }}
                    </button>
                    <span class="muted-inline">
                      {{ t('frontOffice.newReservation.selectedRoomCount', 'Selected rooms') }}: {{ selectedRoomCount() }}
                    </span>
                  </div>
                </div>

                @if (availabilityResults.length) {
                  <div class="data-table-wrap">
                    <table class="data-table">
                      <thead>
                        <tr>
                          <th>{{ t('roomMaster.roomType', 'Room Type') }}</th>
                          <th>{{ t('frontOffice.common.ratePlan', 'Rate Plan') }}</th>
                          <th>{{ t('frontOffice.common.available', 'Available') }}</th>
                          <th>{{ t('frontOffice.common.baseRate', 'Base Rate') }}</th>
                          <th>{{ t('frontOffice.common.tax', 'Tax') }}</th>
                          <th>{{ t('frontOffice.common.discount', 'Discount') }}</th>
                          <th>{{ t('frontOffice.common.total', 'Total') }}</th>
                          <th>{{ t('frontOffice.common.cancellation', 'Cancellation') }}</th>
                          <th></th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (result of availabilityResults; track result.optionId) {
                          <tr>
                            <td>{{ result.roomTypeName }}</td>
                            <td>{{ result.ratePlanName }}</td>
                            <td>{{ result.availableRooms }}</td>
                            <td>{{ money(result.baseRate, result.currencyCode) }}</td>
                            <td>{{ money(result.tax, result.currencyCode) }}</td>
                            <td>{{ money(result.discount, result.currencyCode) }}</td>
                            <td><strong>{{ money(result.totalAmount, result.currencyCode) }}</strong></td>
                            <td>{{ result.cancellationPolicy?.name || t('frontOffice.common.hotelDefault', 'Hotel default') }}</td>
                            <td>
                              <button type="button" class="link-btn" (click)="selectAvailability(result)">
                                {{ request.roomLines.length ? t('common.add', 'Add') : t('common.select', 'Select') }}
                              </button>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                } @else if (!request.roomLines.length) {
                  <app-amenity-empty-state
                    [title]="t('frontOffice.newReservation.noAvailabilityLoaded', 'No availability loaded')"
                    [message]="t('frontOffice.newReservation.noAvailabilityLoadedMessage', 'Enter stay details and search availability to see room types and rate plans.')"
                  ></app-amenity-empty-state>
                }

                <div class="selected-lines">
                  <div class="selected-lines-heading">
                    <div>
                      <h3>{{ t('frontOffice.newReservation.selectedRooms', 'Selected Rooms') }}</h3>
                      <p>{{ t('frontOffice.newReservation.mixedRoomsHelp', 'Mix room types and rate plans in one reservation. Each row keeps its own room number, occupancy, and price.') }}</p>
                    </div>
                  </div>
                  @if (request.roomLines.length) {
                    <div class="data-table-wrap">
                      <table class="data-table">
                        <thead>
                          <tr>
                            <th>{{ t('roomMaster.roomType', 'Room Type') }}</th>
                            <th>{{ t('frontOffice.common.ratePlan', 'Rate Plan') }}</th>
                            <th>{{ t('frontOffice.common.roomNumber', 'Room Number') }}</th>
                            <th>{{ t('frontOffice.common.rooms', 'Rooms') }}</th>
                            <th>{{ t('frontOffice.common.adults', 'Adults') }}</th>
                            <th>{{ t('frontOffice.common.children', 'Children') }}</th>
                            <th>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</th>
                            <th>{{ t('frontOffice.common.total', 'Total') }}</th>
                            <th></th>
                          </tr>
                        </thead>
                        <tbody>
                          @for (line of request.roomLines; track $index; let index = $index) {
                            <tr>
                              <td>{{ roomLineLabel(line, index) }}</td>
                              <td>{{ ratePlanName(line.ratePlanId) }}</td>
                              <td>
                                <select
                                  class="table-select"
                                  [name]="'selectedRoomId' + index"
                                  [(ngModel)]="line.roomId"
                                  (ngModelChange)="roomAssignmentChanged()"
                                >
                                  <option [ngValue]="null">{{ t('frontOffice.newReservation.assignLater', 'Assign later') }}</option>
                                  @for (room of availableRoomsForAssignment(line); track room.roomId) {
                                    <option [ngValue]="room.roomId">{{ roomDisplayLabel(room) }}</option>
                                  }
                                </select>
                                @if (roomStatusBadges(line).length) {
                                  <div class="room-status-badges compact">
                                    @for (badge of roomStatusBadges(line); track badge) {
                                      <span>{{ badge }}</span>
                                    }
                                  </div>
                                }
                              </td>
                              <td>{{ line.numberOfRooms }}</td>
                              <td>
                                <input
                                  class="table-number"
                                  type="number"
                                  min="1"
                                  [name]="'roomLineAdults' + index"
                                  [(ngModel)]="line.adults"
                                  (ngModelChange)="roomLineOccupancyChanged(line)"
                                />
                              </td>
                              <td>
                                <input
                                  class="table-number"
                                  type="number"
                                  min="0"
                                  [name]="'roomLineChildren' + index"
                                  [(ngModel)]="line.children"
                                  (ngModelChange)="roomLineOccupancyChanged(line)"
                                />
                              </td>
                              <td>
                                <input
                                  class="table-number"
                                  type="number"
                                  min="0"
                                  [name]="'roomLineExtraBed' + index"
                                  [(ngModel)]="line.extraBedCount"
                                  (ngModelChange)="roomLineOccupancyChanged(line)"
                                />
                              </td>
                              <td>
                                @if (hasSelectedRoomLineTotal(index)) {
                                  {{ roomLineTotalText(index) }}
                                } @else {
                                  <button type="button" class="link-btn" (click)="calculateQuote()">{{ t('frontOffice.common.getQuote', 'Get Quote') }}</button>
                                }
                              </td>
                              <td>
                                <button type="button" class="link-btn danger" (click)="removeRoomLine(index)">{{ t('common.remove', 'Remove') }}</button>
                              </td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </div>
                    <div class="selected-room-cards">
                      @for (line of request.roomLines; track $index; let index = $index) {
                        <article class="selected-room-card">
                          <div class="selected-room-card-head">
                            <div>
                              <strong>{{ roomLineLabel(line, index) }}</strong>
                              <span>{{ ratePlanName(line.ratePlanId) }}</span>
                            </div>
                            <button type="button" class="link-btn danger" (click)="removeRoomLine(index)">{{ t('common.remove', 'Remove') }}</button>
                          </div>
                          <label>
                            <span>{{ t('frontOffice.common.roomNumber', 'Room Number') }}</span>
                            <select
                              [name]="'selectedRoomIdCard' + index"
                              [(ngModel)]="line.roomId"
                              (ngModelChange)="roomAssignmentChanged()"
                            >
                              <option [ngValue]="null">{{ t('frontOffice.newReservation.assignLater', 'Assign later') }}</option>
                              @for (room of availableRoomsForAssignment(line); track room.roomId) {
                                <option [ngValue]="room.roomId">{{ roomDisplayLabel(room) }}</option>
                              }
                            </select>
                          </label>
                          @if (roomStatusBadges(line).length) {
                            <div class="room-status-badges">
                              @for (badge of roomStatusBadges(line); track badge) {
                                <span>{{ badge }}</span>
                              }
                            </div>
                          }
                          <div class="selected-room-card-meta">
                            <label>
                              <span>{{ t('frontOffice.common.adults', 'Adults') }}</span>
                              <input
                                type="number"
                                min="1"
                                [name]="'roomLineAdultsCard' + index"
                                [(ngModel)]="line.adults"
                                (ngModelChange)="roomLineOccupancyChanged(line)"
                              />
                            </label>
                            <label>
                              <span>{{ t('frontOffice.common.children', 'Children') }}</span>
                              <input
                                type="number"
                                min="0"
                                [name]="'roomLineChildrenCard' + index"
                                [(ngModel)]="line.children"
                                (ngModelChange)="roomLineOccupancyChanged(line)"
                              />
                            </label>
                            <label>
                              <span>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</span>
                              <input
                                type="number"
                                min="0"
                                [name]="'roomLineExtraBedCard' + index"
                                [(ngModel)]="line.extraBedCount"
                                (ngModelChange)="roomLineOccupancyChanged(line)"
                              />
                            </label>
                            <span class="card-total">
                              {{ t('frontOffice.common.total', 'Total') }}:
                              <strong>
                                {{ roomLineTotalText(index) }}
                              </strong>
                            </span>
                          </div>
                        </article>
                      }
                    </div>
                  } @else {
                    <p class="muted-inline">{{ t('frontOffice.newReservation.noRoomSelected', 'No room selected yet.') }}</p>
                  }
                </div>
              </section>
            }

            @case (2) {
              <section class="step-panel">
                <div class="section-heading">
                  <div>
                    <h2>{{ t('frontOffice.newReservation.customerBookerDetails', 'Customer / Booker Details') }}</h2>
                    <p>{{ t('frontOffice.newReservation.customerBookerHelp', 'Capture the person or entity responsible for booking and payment.') }}</p>
                  </div>
                </div>

                <div class="form-group-block">
                  <h3>{{ t('frontOffice.newReservation.customerLookup', 'Customer Lookup') }}</h3>
                  <div class="form-grid three">
                    <label [class.field-invalid]="hasValidationError('customer.customerTypeId')">
                      <span>{{ t('frontOffice.common.customerType', 'Customer Type') }} <b class="required-mark">*</b></span>
                      <select name="customerTypeId" [(ngModel)]="request.customer.customerTypeId" (ngModelChange)="clearValidationIssues(2)">
                        <option [ngValue]="0">{{ t('frontOffice.common.selectCustomerType', 'Select customer type') }}</option>
                        @for (type of customerTypes; track type.id) {
                          <option [ngValue]="type.id">{{ type.customerTypeName }}</option>
                        }
                      </select>
                      @if (validationError('customer.customerTypeId'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label>
                      <span>{{ t('frontOffice.newReservation.searchCustomer', 'Search Customer') }}</span>
                      <input name="customerSearch" [(ngModel)]="customerSearch" [placeholder]="t('frontOffice.common.mobileOrEmail', 'Mobile or email')" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.newReservation.customerCode', 'Customer Code') }}</span>
                      <input name="customerCode" [(ngModel)]="request.customer.customerCode" [placeholder]="t('frontOffice.newReservation.autoExisting', 'Auto / existing')" />
                    </label>
                  </div>
                </div>

                <div class="form-group-block">
                  <h3>{{ t('frontOffice.newReservation.contactBilling', 'Contact & Billing') }}</h3>
                  <div class="form-grid two">
                    <label [class.field-invalid]="hasValidationError('customer.name')">
                      <span>{{ t('frontOffice.common.firstName', 'First Name') }} <b class="required-mark">*</b></span>
                      <input name="customerFirstName" [(ngModel)]="request.customer.firstName" (ngModelChange)="clearValidationIssues(2)" />
                      @if (validationError('customer.name'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.lastName', 'Last Name') }}</span>
                      <input name="customerLastName" [(ngModel)]="request.customer.lastName" />
                    </label>

                    @if (isCorporateBooking() || isCorporateCustomerType()) {
                      <label [class.field-invalid]="hasValidationError('customer.companyName')">
                        <span>{{ t('frontOffice.common.companyName', 'Company Name') }} <b class="required-mark">*</b></span>
                        <input name="customerCompanyName" [(ngModel)]="request.customer.companyName" (ngModelChange)="clearValidationIssues(2)" />
                        @if (validationError('customer.companyName'); as message) {
                          <small class="field-error">{{ message }}</small>
                        }
                      </label>
                    }

                    <label [class.field-invalid]="hasValidationError('customer.mobileNumber')">
                      <span>{{ t('frontOffice.common.mobileNumber', 'Mobile Number') }} <b class="required-mark">*</b></span>
                      <input name="customerMobileNumber" [(ngModel)]="request.customer.mobileNumber" (ngModelChange)="clearValidationIssues(2)" />
                      @if (validationError('customer.mobileNumber'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label [class.field-invalid]="hasValidationError('customer.email')">
                      <span>{{ t('frontOffice.common.email', 'Email') }}</span>
                      <input name="customerEmail" type="email" [(ngModel)]="request.customer.email" (ngModelChange)="clearValidationIssues(2)" />
                      @if (validationError('customer.email'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.taxRegistrationNumber', 'Tax Registration Number') }}</span>
                      <input name="customerTaxRegistrationNumber" [(ngModel)]="request.customer.taxRegistrationNumber" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.billingName', 'Billing Name') }}</span>
                      <input name="customerBillingName" [(ngModel)]="request.customer.billingName" />
                    </label>

                    <label class="checkbox-field">
                      <input name="customerIsVip" type="checkbox" [(ngModel)]="request.customer.isVip" />
                      <span>{{ t('frontOffice.newReservation.vipCustomer', 'VIP customer') }}</span>
                    </label>
                  </div>

                  <label class="full-field">
                    <span>{{ t('frontOffice.common.billingAddress', 'Billing Address') }}</span>
                    <textarea name="customerBillingAddress" rows="3" [(ngModel)]="request.customer.billingAddress"></textarea>
                  </label>
                </div>

                @if (selectedCorporateCustomer()) {
                  <div class="insight-strip">
                    <span><strong>{{ t('frontOffice.common.company', 'Company') }}:</strong> {{ selectedCorporateCustomer()?.companyName }}</span>
                    <span><strong>{{ t('frontOffice.common.gstTax', 'GST / Tax') }}:</strong> {{ selectedCorporateCustomer()?.taxRegistrationNumber || '--' }}</span>
                    <span><strong>{{ t('frontOffice.common.creditLimit', 'Credit Limit') }}:</strong> {{ money(selectedCorporateCustomer()?.creditLimit || 0) }}</span>
                    <span><strong>{{ t('frontOffice.common.terms', 'Terms') }}:</strong> {{ selectedCorporateCustomer()?.paymentTermsDays || 0 }} {{ t('frontOffice.common.days', 'days') }}</span>
                  </div>
                }
              </section>
            }

            @case (3) {
              <section class="step-panel">
                <div class="section-heading">
                  <div>
                    <h2>{{ t('frontOffice.newReservation.step.guestDetails', 'Guest Details') }}</h2>
                    <p>{{ t('frontOffice.newReservation.guestDetailsHelp', 'Add the staying guests, primary guest, identity verification, and booking-time document details.') }}</p>
                  </div>
                </div>

                @for (guest of request.guests; track index; let index = $index) {
                  <div class="guest-block">
                    <div class="guest-block-header">
                      <div>
                        <h3>{{ t('frontOffice.common.guest', 'Guest') }} {{ index + 1 }}</h3>
                        <p>{{ guest.isPrimaryGuest ? t('frontOffice.newReservation.primaryGuest', 'Primary guest') : t('frontOffice.newReservation.additionalGuest', 'Additional guest') }}</p>
                      </div>
                      <div class="button-row">
                        <button type="button" class="secondary-btn small" (click)="setPrimaryGuest(index)">{{ t('frontOffice.newReservation.makePrimary', 'Make Primary') }}</button>
                        @if (request.guests.length > 1) {
                          <button type="button" class="danger-btn small" (click)="removeGuest(index)">{{ t('common.remove', 'Remove') }}</button>
                        }
                      </div>
                    </div>

                    <div class="form-grid four">
                      <label [class.field-invalid]="guest.isPrimaryGuest && hasValidationError('guests.primary.guestTypeId')">
                        <span>{{ t('frontOffice.common.guestType', 'Guest Type') }} <b class="required-mark">*</b></span>
                        <select [name]="'guestTypeId' + index" [(ngModel)]="guest.guestTypeId" (ngModelChange)="clearValidationIssues(3)">
                          <option [ngValue]="0">{{ t('frontOffice.common.selectType', 'Select type') }}</option>
                          @for (type of guestTypes; track type.id) {
                            <option [ngValue]="type.id">{{ type.guestTypeName }}</option>
                          }
                        </select>
                        @if (guest.isPrimaryGuest && validationError('guests.primary.guestTypeId'); as message) {
                          <small class="field-error">{{ message }}</small>
                        }
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.guestCategory', 'Guest Category') }}</span>
                        <select [name]="'guestCategoryId' + index" [(ngModel)]="guest.guestCategoryId">
                          <option [ngValue]="null">{{ t('frontOffice.common.selectCategory', 'Select category') }}</option>
                          @for (category of guestCategories; track category.id) {
                            <option [ngValue]="category.id">{{ category.guestCategoryName }}</option>
                          }
                        </select>
                      </label>

                      <label [class.field-invalid]="guest.isPrimaryGuest && hasValidationError('guests.primary.firstName')">
                        <span>{{ t('frontOffice.common.firstName', 'First Name') }} <b class="required-mark">*</b></span>
                        <input [name]="'guestFirstName' + index" [(ngModel)]="guest.firstName" (ngModelChange)="clearValidationIssues(3)" />
                        @if (guest.isPrimaryGuest && validationError('guests.primary.firstName'); as message) {
                          <small class="field-error">{{ message }}</small>
                        }
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.lastName', 'Last Name') }}</span>
                        <input [name]="'guestLastName' + index" [(ngModel)]="guest.lastName" />
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.gender', 'Gender') }}</span>
                        <select [name]="'guestGender' + index" [(ngModel)]="guest.gender">
                          <option [ngValue]="null">{{ t('frontOffice.common.selectGender', 'Select gender') }}</option>
                          <option value="Male">{{ t('frontOffice.gender.male', 'Male') }}</option>
                          <option value="Female">{{ t('frontOffice.gender.female', 'Female') }}</option>
                          <option value="Other">{{ t('frontOffice.gender.other', 'Other') }}</option>
                        </select>
                      </label>

                      <label [class.field-invalid]="guest.isPrimaryGuest && hasValidationError('guests.primary.dateOfBirth')">
                        <span>{{ t('frontOffice.common.dateOfBirth', 'Date of Birth') }}</span>
                        <input [name]="'guestDateOfBirth' + index" type="date" [(ngModel)]="guest.dateOfBirth" (ngModelChange)="clearValidationIssues(3)" />
                        @if (guest.isPrimaryGuest && validationError('guests.primary.dateOfBirth'); as message) {
                          <small class="field-error">{{ message }}</small>
                        }
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.age', 'Age') }}</span>
                        <input [value]="guestAge(guest)" readonly />
                      </label>

                      <label [class.field-invalid]="guest.isPrimaryGuest && hasValidationError('guests.primary.mobileNumber')">
                        <span>{{ t('frontOffice.common.mobileNumber', 'Mobile Number') }}</span>
                        <input [name]="'guestMobileNumber' + index" [(ngModel)]="guest.mobileNumber" (ngModelChange)="clearValidationIssues(3)" />
                        @if (guest.isPrimaryGuest && validationError('guests.primary.mobileNumber'); as message) {
                          <small class="field-error">{{ message }}</small>
                        }
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.email', 'Email') }}</span>
                        <input [name]="'guestEmail' + index" type="email" [(ngModel)]="guest.email" />
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.nationality', 'Nationality') }}</span>
                        <input [name]="'guestNationality' + index" [(ngModel)]="guest.nationality" />
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.city', 'City') }}</span>
                        <input [name]="'guestCity' + index" [(ngModel)]="guest.city" />
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.country', 'Country') }}</span>
                        <input [name]="'guestCountry' + index" [(ngModel)]="guest.country" />
                      </label>

                      <label class="checkbox-field">
                        <input [name]="'guestIsVip' + index" type="checkbox" [(ngModel)]="guest.isVip" />
                        <span>{{ t('frontOffice.newReservation.vipGuest', 'VIP guest') }}</span>
                      </label>

                      <label class="checkbox-field">
                        <input [name]="'guestIdentityVerified' + index" type="checkbox" [(ngModel)]="guest.identityVerified" />
                        <span>{{ t('frontOffice.common.identityVerified', 'Identity verified') }}</span>
                      </label>
                    </div>

                    <div class="form-grid two">
                      <label>
                        <span>{{ t('frontOffice.common.address', 'Address') }}</span>
                        <textarea [name]="'guestAddressLine' + index" rows="3" [(ngModel)]="guest.addressLine"></textarea>
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.preferencesRemarks', 'Preferences / Remarks') }}</span>
                        <textarea
                          [name]="'guestPreferences' + index"
                          rows="3"
                          [(ngModel)]="guest.preferences"
                          [placeholder]="t('frontOffice.newReservation.preferencesPlaceholder', 'Diet, accessibility, arrival notes...')"
                        ></textarea>
                      </label>
                    </div>

                    <div class="document-section">
                      <div class="document-heading">
                        <div>
                          <h4>{{ t('frontOffice.newReservation.guestDocuments', 'Guest Documents') }}</h4>
                          <p>{{ t('frontOffice.newReservation.guestDocumentsHelp', 'ID proof can be collected now or completed during check-in based on hotel policy.') }}</p>
                        </div>
                        <button type="button" class="secondary-btn small" (click)="addDocument(guest)">{{ t('frontOffice.newReservation.addDocument', 'Add Document') }}</button>
                      </div>

                      @if (guest.documents.length) {
                        @for (document of guest.documents; track docIndex; let docIndex = $index) {
                          <div class="document-row">
                            <label [class.field-invalid]="hasValidationError('guests.' + index + '.documents.' + docIndex + '.type')">
                              <span>{{ t('frontOffice.common.documentType', 'Document Type') }}</span>
                              <select
                                [name]="'documentTypeId' + index + '-' + docIndex"
                                [(ngModel)]="document.documentTypeId"
                                (ngModelChange)="clearValidationIssues(3)"
                              >
                                <option [ngValue]="0">{{ t('frontOffice.common.selectDocument', 'Select document') }}</option>
                                @for (type of documentTypes; track type.id) {
                                  <option [ngValue]="type.id">{{ type.documentTypeName }}</option>
                                }
                              </select>
                              @if (validationError('guests.' + index + '.documents.' + docIndex + '.type'); as message) {
                                <small class="field-error">{{ message }}</small>
                              }
                            </label>

                            <label [class.field-invalid]="hasValidationError('guests.' + index + '.documents.' + docIndex + '.number')">
                              <span>{{ t('frontOffice.common.documentNumber', 'Document Number') }}</span>
                              <input
                                [name]="'documentNumber' + index + '-' + docIndex"
                                [(ngModel)]="document.documentNumber"
                                (ngModelChange)="clearValidationIssues(3)"
                              />
                              @if (validationError('guests.' + index + '.documents.' + docIndex + '.number'); as message) {
                                <small class="field-error">{{ message }}</small>
                              }
                            </label>

                            <label>
                              <span>{{ t('frontOffice.common.expiryDate', 'Expiry Date') }}</span>
                              <input
                                [name]="'documentExpiryDate' + index + '-' + docIndex"
                                type="date"
                                [(ngModel)]="document.expiryDate"
                              />
                            </label>

                            <label>
                              <span>{{ t('frontOffice.common.upload', 'Upload') }}</span>
                              <input
                                type="file"
                                [name]="'documentUpload' + index + '-' + docIndex"
                                (change)="documentFileChanged($event, document)"
                              />
                              @if (document.fileName) {
                                <small>{{ document.fileName }}</small>
                              }
                            </label>

                            <button type="button" class="link-btn danger" (click)="removeDocument(guest, docIndex)">
                              {{ t('common.remove', 'Remove') }}
                            </button>
                          </div>
                        }
                      } @else {
                        <p class="muted-inline">{{ t('frontOffice.newReservation.noGuestDocuments', 'No guest documents added yet.') }}</p>
                      }
                    </div>
                  </div>
                }
              </section>
            }

            @case (4) {
              <section class="step-panel">
                <div class="section-heading">
                  <div>
                    <h2>{{ t('frontOffice.newReservation.step.priceSummary', 'Price Summary') }}</h2>
                    <p>{{ t('frontOffice.newReservation.priceSummaryHelp', 'Backend quote snapshot for room charges, taxes, discounts, advance requirement, and daily rates.') }}</p>
                  </div>
                </div>

                @if (quote) {
                  <div class="amount-grid">
                    <div>
                      <span>{{ t('frontOffice.common.baseRoomCharges', 'Base Room Charges') }}</span>
                      <strong>{{ money(quote.roomCharges, quote.currencyCode) }}</strong>
                    </div>
                    <div>
                      <span>{{ t('frontOffice.common.extraGuestBedCharges', 'Extra Guest / Bed Charges') }}</span>
                      <strong>{{ money(quoteExtraCharges(quote), quote.currencyCode) }}</strong>
                    </div>
                    <div>
                      <span>{{ t('frontOffice.common.discounts', 'Discounts') }}</span>
                      <strong>{{ discountText(quote.discountAmount, quote.currencyCode) }}</strong>
                      @if (quotePromoCode(quote); as promoCode) {
                        <small>{{ t('frontOffice.common.promoCode', 'Promo') }}: {{ promoCode }}</small>
                      }
                    </div>
                    <div>
                      <span>{{ t('frontOffice.common.taxAmount', 'Tax Amount') }}</span>
                      <strong>{{ money(quote.taxAmount, quote.currencyCode) }}</strong>
                    </div>
                    <div class="highlight">
                      <span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span>
                      <strong>{{ money(quote.grandTotalAmount, quote.currencyCode) }}</strong>
                    </div>
                    <div>
                      <span>{{ t('frontOffice.common.depositDueNow', 'Deposit Due Now') }}</span>
                      <strong>{{ money(quote.advanceRequiredAmount, quote.currencyCode) }}</strong>
                    </div>
                    <div>
                      <span>{{ t('frontOffice.common.alreadyPaid', 'Already Paid') }}</span>
                      <strong>{{ money(paidAmount(), quote.currencyCode) }}</strong>
                    </div>
                    <div>
                      <span>{{ t('frontOffice.common.balanceDue', 'Balance Due') }}</span>
                      <strong>{{ money(balanceAmount(), quote.currencyCode) }}</strong>
                    </div>
                  </div>

                  <div class="price-equation">
                    <span>{{ t('frontOffice.common.baseRoomCharges', 'Base Room Charges') }}</span>
                    <strong>{{ money(quote.roomCharges, quote.currencyCode) }}</strong>
                    <b>+</b>
                    <span>{{ t('frontOffice.common.extraCharges', 'Extras') }}</span>
                    <strong>{{ money(quoteExtraCharges(quote), quote.currencyCode) }}</strong>
                    <b>-</b>
                    <span>{{ t('frontOffice.common.discounts', 'Discounts') }}</span>
                    <strong>{{ money(quote.discountAmount, quote.currencyCode) }}</strong>
                    <b>+</b>
                    <span>{{ t('frontOffice.common.tax', 'Tax') }}</span>
                    <strong>{{ money(quote.taxAmount, quote.currencyCode) }}</strong>
                    <b>=</b>
                    <span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span>
                    <strong>{{ money(quote.grandTotalAmount, quote.currencyCode) }}</strong>
                  </div>

                  @if (quote.roomLines?.length) {
                    <div class="quote-lines">
                      <div class="quote-lines-heading">
                        <h3>{{ t('frontOffice.newReservation.roomWisePricing', 'Room-wise Pricing') }}</h3>
                        <span>{{ t('frontOffice.newReservation.roomWisePricingHint', 'Each selected room shows its own occupancy, extras, tax, and total.') }}</span>
                      </div>
                      @for (lineQuote of quote.roomLines; track lineQuote.lineIndex) {
                        <article class="quote-line-card">
                          <div class="quote-line-intro">
                            <strong>{{ quoteRoomLineLabel(lineQuote.lineIndex) }}</strong>
                            <span>{{ ratePlanName(lineQuote.ratePlanId) }}</span>
                            <small>{{ quoteLineOccupancyText(lineQuote) }}</small>
                          </div>
                          <dl class="quote-line-pricing">
                            <div><dt>{{ t('frontOffice.common.baseRoom', 'Base Room') }}</dt><dd>{{ money(lineQuote.roomCharges, lineQuote.currencyCode) }}</dd></div>
                            <div><dt>{{ t('frontOffice.common.extraAdult', 'Extra Adult') }}</dt><dd>{{ money(lineQuote.extraAdultAmount, lineQuote.currencyCode) }}</dd></div>
                            <div><dt>{{ t('frontOffice.common.extraChild', 'Extra Child') }}</dt><dd>{{ money(lineQuote.extraChildAmount, lineQuote.currencyCode) }}</dd></div>
                            <div><dt>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</dt><dd>{{ money(lineQuote.extraBedAmount, lineQuote.currencyCode) }}</dd></div>
                            <div><dt>{{ t('frontOffice.common.discount', 'Discount') }}</dt><dd>{{ discountText(lineQuote.discountAmount, lineQuote.currencyCode) }}</dd></div>
                            <div><dt>{{ t('frontOffice.common.tax', 'Tax') }}</dt><dd>{{ money(lineQuote.taxAmount, lineQuote.currencyCode) }}</dd></div>
                            <div class="line-total"><dt>{{ t('frontOffice.common.roomTotal', 'Room Total') }}</dt><dd>{{ money(lineQuote.lineTotalAmount, lineQuote.currencyCode) }}</dd></div>
                          </dl>
                        </article>
                      }
                    </div>
                  }

                  @if (quote.nightlyBreakdown.length) {
                    <details class="rate-details">
                      <summary>
                        <span>{{ t('frontOffice.newReservation.dailyRateDetails', 'Daily Rate Details') }}</span>
                        <small>{{ nightlyBreakdownLabel(quote.nightlyBreakdown.length) }}</small>
                      </summary>
                      <div class="data-table-wrap">
                        <table class="data-table">
                          <thead>
                            <tr>
                              <th>{{ t('frontOffice.common.date', 'Date') }}</th>
                              <th>{{ t('frontOffice.common.roomRate', 'Room Rate') }}</th>
                              <th>{{ t('frontOffice.common.extraAdult', 'Extra Adult') }}</th>
                              <th>{{ t('frontOffice.common.extraChild', 'Extra Child') }}</th>
                              <th>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</th>
                              <th>{{ t('frontOffice.common.discount', 'Discount') }}</th>
                              <th>{{ t('frontOffice.common.tax', 'Tax') }}</th>
                              <th>{{ t('frontOffice.common.total', 'Total') }}</th>
                            </tr>
                          </thead>
                          <tbody>
                            @for (day of quote.nightlyBreakdown; track day.date) {
                              <tr>
                                <td>{{ day.date }}</td>
                                <td>{{ money(day.roomCharge, quote.currencyCode) }}</td>
                                <td>{{ money(day.extraAdultAmount, quote.currencyCode) }}</td>
                                <td>{{ money(day.extraChildAmount, quote.currencyCode) }}</td>
                                <td>{{ money(day.extraBedAmount, quote.currencyCode) }}</td>
                                <td>{{ discountText(day.discountAmount, quote.currencyCode) }}</td>
                                <td>{{ money(day.taxAmount, quote.currencyCode) }}</td>
                                <td><strong>{{ money(day.totalAmount, quote.currencyCode) }}</strong></td>
                              </tr>
                            }
                          </tbody>
                        </table>
                      </div>
                    </details>
                  }

                  <div class="policy-grid">
                    <div>
                      <h3>{{ t('frontOffice.common.cancellationPolicy', 'Cancellation Policy') }}</h3>
                      <p>{{ quote.cancellationPolicy?.summary || t('frontOffice.common.defaultCancellationPolicy', 'Hotel default cancellation policy will apply.') }}</p>
                    </div>
                    <div>
                      <h3>{{ t('frontOffice.common.noShowPolicy', 'No-show Policy') }}</h3>
                      <p>{{ quote.noShowPolicy?.summary || t('frontOffice.common.defaultNoShowPolicy', 'Hotel default no-show policy will apply.') }}</p>
                    </div>
                  </div>
                } @else {
                  <app-amenity-empty-state
                    [title]="t('frontOffice.newReservation.quoteNotCalculated', 'Quote not calculated')"
                    [message]="t('frontOffice.newReservation.quoteNotCalculatedMessage', 'Select a room and request a backend quote before continuing.')"
                  ></app-amenity-empty-state>
                }
              </section>
            }

            @case (5) {
              <section class="step-panel">
                <div class="section-heading">
                  <div>
                    <h2>{{ t('frontOffice.common.payment', 'Payment') }}</h2>
                    <p>{{ t('frontOffice.newReservation.paymentHelp', 'Choose whether the booking is prepaid, unpaid, held, or settled through corporate or agent credit.') }}</p>
                  </div>
                </div>

                <div class="payment-options" [class.payment-options-invalid]="hasValidationError('payment.paymentOption')">
                  @for (option of visiblePaymentOptions(); track option.value) {
                    <button
                      type="button"
                      [class.active]="request.paymentOption === option.value"
                      (click)="setPaymentOption(option.value)"
                    >
                      <span>{{ paymentOptionLabel(option.value, option.label) }}</span>
                      <small>{{ paymentOptionHint(option.value, option.hint) }}</small>
                    </button>
                  }
                </div>
                @if (validationError('payment.paymentOption'); as message) {
                  <small class="field-error field-error--block">{{ message }}</small>
                }

                <div class="form-group-block">
                  <h3>{{ t('frontOffice.newReservation.paymentDetails', 'Payment Details') }}</h3>
                  <div class="form-grid three">
                    <label [class.field-invalid]="hasValidationError('payment.paymentMethodId')">
                      <span>{{ t('frontOffice.common.paymentMethod', 'Payment Method') }}</span>
                      <select name="paymentMethodId" [(ngModel)]="request.payment.paymentMethodId" (ngModelChange)="clearValidationIssues(5)">
                        <option [ngValue]="null">{{ t('frontOffice.common.selectMethod', 'Select method') }}</option>
                        @for (method of paymentMethods; track method.id) {
                          <option [ngValue]="method.id">{{ method.paymentMethodName }}</option>
                        }
                      </select>
                      @if (validationError('payment.paymentMethodId'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label [class.field-invalid]="hasValidationError('payment.paymentAmount') || hasValidationError('payment.paymentAmount.exceedsTotal') || hasValidationError('payment.advanceRequired')">
                      <span>{{ t('frontOffice.common.paymentAmount', 'Payment Amount') }}</span>
                      <input
                        name="paymentAmount"
                        type="number"
                        min="0"
                        [(ngModel)]="request.payment.paymentAmount"
                        (ngModelChange)="clearValidationIssues(5); paymentAmountChanged()"
                      />
                      @if (validationError('payment.paymentAmount') || validationError('payment.paymentAmount.exceedsTotal') || validationError('payment.advanceRequired'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.currency', 'Currency') }}</span>
                      <input name="currencyCode" [(ngModel)]="request.payment.currencyCode" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.paymentMode', 'Payment Mode') }}</span>
                      <select name="paymentMode" [(ngModel)]="request.payment.paymentMode">
                        @for (mode of paymentModes; track mode.value) {
                          <option [ngValue]="mode.value">{{ paymentModeText(mode.value) }}</option>
                        }
                      </select>
                    </label>

                    <label [class.field-invalid]="hasValidationError('payment.transactionReference')">
                      <span>{{ t('frontOffice.common.transactionReference', 'Transaction Reference') }}</span>
                      <input name="transactionReference" [(ngModel)]="request.payment.transactionReference" (ngModelChange)="clearValidationIssues(5)" />
                      @if (validationError('payment.transactionReference'); as message) {
                        <small class="field-error">{{ message }}</small>
                      }
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.gatewayTransactionId', 'Gateway Transaction Id') }}</span>
                      <input name="gatewayTransactionId" [(ngModel)]="request.payment.gatewayTransactionId" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.receiptNumber', 'Receipt Number') }}</span>
                      <input name="receiptNumber" [(ngModel)]="request.payment.receiptNumber" [placeholder]="t('frontOffice.common.generatedAfterSuccess', 'Generated after success')" />
                    </label>

                    <label>
                      <span>{{ t('payment.status', 'Payment Status') }}</span>
                      <input [value]="paymentStatusText(request.payment.paymentStatus)" readonly />
                    </label>

                    @if (request.paymentOption === 'Hold') {
                      <label>
                        <span>{{ t('frontOffice.newReservation.holdExpiresAt', 'Hold Expires At') }}</span>
                        <input name="holdExpiresOnUtc" type="datetime-local" [(ngModel)]="request.holdExpiresOnUtc" />
                      </label>
                    }
                  </div>

                  <label class="full-field">
                    <span>{{ t('frontOffice.common.paymentRemarks', 'Payment Remarks') }}</span>
                    <textarea name="paymentRemarks" rows="3" [(ngModel)]="request.payment.remarks"></textarea>
                  </label>
                </div>

                <div class="payment-summary-strip">
                  <span><strong>{{ t('frontOffice.common.total', 'Total') }}:</strong> {{ money(quote?.grandTotalAmount || 0, quote?.currencyCode) }}</span>
                  <span><strong>{{ t('frontOffice.common.depositDueNow', 'Deposit Due Now') }}:</strong> {{ money(quote?.advanceRequiredAmount || 0, quote?.currencyCode) }}</span>
                  <span><strong>{{ t('frontOffice.common.alreadyPaid', 'Already Paid') }}:</strong> {{ money(paidAmount(), quote?.currencyCode) }}</span>
                  <span><strong>{{ t('frontOffice.common.balanceDue', 'Balance Due') }}:</strong> {{ money(balanceAmount(), quote?.currencyCode) }}</span>
                </div>
              </section>
            }

            @case (6) {
              <section class="step-panel">
                <div class="section-heading">
                  <div>
                    <h2>{{ t('frontOffice.newReservation.step.reviewConfirm', 'Review & Confirm') }}</h2>
                    <p>{{ t('frontOffice.newReservation.reviewHelp', 'Confirm the reservation, save a draft, hold inventory temporarily, or check the guest in immediately.') }}</p>
                  </div>
                  <div class="notification-row">
                    <label><input type="checkbox" name="sendEmail" [(ngModel)]="request.sendEmail" /> Email</label>
                    <label><input type="checkbox" name="sendSms" [(ngModel)]="request.sendSms" /> SMS</label>
                    <label><input type="checkbox" name="sendWhatsApp" [(ngModel)]="request.sendWhatsApp" /> WhatsApp</label>
                  </div>
                </div>

                <div class="review-grid">
                  <div class="review-section">
                    <h3>{{ t('frontOffice.common.stay', 'Stay') }}</h3>
                    <dl>
                      <div><dt>{{ t('frontOffice.common.hotel', 'Hotel') }}</dt><dd>{{ hotelName() || '--' }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.bookingType', 'Booking Type') }}</dt><dd>{{ bookingTypeLabel(request.bookingType, request.bookingType) }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.bookingSource', 'Booking Source') }}</dt><dd>{{ bookingSourceName() || '--' }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.sourceRef', 'Source Ref') }}</dt><dd>{{ request.sourceReferenceNumber || '--' }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.dates', 'Dates') }}</dt><dd>{{ request.checkInDate }} {{ t('frontOffice.common.to', 'to') }} {{ request.checkoutDate }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ nights() }}</dd></div>
                    </dl>
                  </div>

                  <div class="review-section">
                    <h3>{{ t('frontOffice.common.rooms', 'Rooms') }}</h3>
                    <dl>
                      <div><dt>{{ t('roomMaster.roomType', 'Room Type') }}</dt><dd>{{ selectedRoomTypeName() || '--' }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.ratePlan', 'Rate Plan') }}</dt><dd>{{ selectedRatePlanName() || '--' }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.rooms', 'Rooms') }}</dt><dd>{{ request.totalRooms }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.guests', 'Guests') }}</dt><dd>{{ request.adults }} {{ t('frontOffice.common.adultsLower', 'adults') }}, {{ request.children || 0 }} {{ t('frontOffice.common.childrenLower', 'children') }}, {{ request.infants || 0 }} {{ t('frontOffice.common.infantsLower', 'infants') }}</dd></div>
                    </dl>
                    @if (request.roomLines.length) {
                      <div class="room-summary-list">
                        @for (line of request.roomLines; track $index; let index = $index) {
                          <span>
                            <strong>{{ roomLineLabel(line, index) }}</strong>
                            {{ ratePlanName(line.ratePlanId) }} | {{ selectedRoom(line)?.roomNumber || t('frontOffice.newReservation.assignLater', 'Assign later') }} | {{ roomLineTotalText(index) }}
                          </span>
                        }
                      </div>
                    }
                  </div>

                  <div class="review-section">
                    <h3>{{ t('frontOffice.newReservation.customerGuests', 'Customer & Guests') }}</h3>
                    <dl>
                      <div><dt>{{ t('frontOffice.common.customer', 'Customer') }}</dt><dd>{{ customerName() || '--' }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.mobile', 'Mobile') }}</dt><dd>{{ request.customer.mobileNumber || '--' }}</dd></div>
                      <div><dt>{{ t('frontOffice.newReservation.primaryGuest', 'Primary Guest') }}</dt><dd>{{ primaryGuestName() || '--' }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.documents', 'Documents') }}</dt><dd>{{ documentCount() }}</dd></div>
                    </dl>
                  </div>

                  <div class="review-section">
                    <h3>{{ t('frontOffice.common.payment', 'Payment') }}</h3>
                    <dl>
                      <div><dt>{{ t('frontOffice.common.paymentOption', 'Payment Option') }}</dt><dd>{{ paymentOptionLabel(request.paymentOption, request.paymentOption) }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.paymentMethod', 'Payment Method') }}</dt><dd>{{ selectedPaymentMethodName() || '--' }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.alreadyPaid', 'Already Paid') }}</dt><dd>{{ money(paidAmount(), quote?.currencyCode) }}</dd></div>
                      <div><dt>{{ t('frontOffice.common.balanceDue', 'Balance Due') }}</dt><dd>{{ money(balanceAmount(), quote?.currencyCode) }}</dd></div>
                    </dl>
                  </div>
                </div>

                @if (request.roomLines.length) {
                  <div class="form-group-block">
                    <h3>{{ t('frontOffice.newReservation.roomAssignment', 'Room Assignment') }}</h3>
                    <div class="room-assignment-list">
                      @for (line of request.roomLines; track $index; let index = $index) {
                        <label [class.field-invalid]="hasValidationError('review.roomAssignment.' + index)">
                          <span>
                            {{ roomLineLabel(line, index) }}
                            @if (roomAssignmentRequired()) {
                              <b class="required-mark">*</b>
                            }
                          </span>
                          <select
                            [name]="'assignedRoomId' + index"
                            [(ngModel)]="line.roomId"
                            (ngModelChange)="roomAssignmentChanged()"
                          >
                            <option [ngValue]="null">{{ t('frontOffice.newReservation.assignLater', 'Assign later') }}</option>
                            @for (room of availableRoomsForAssignment(line); track room.roomId) {
                              <option [ngValue]="room.roomId">{{ roomDisplayLabel(room) }}</option>
                            }
                          </select>
                          @if (validationError('review.roomAssignment.' + index); as message) {
                            <small class="field-error">{{ message }}</small>
                          }
                        </label>
                      }
                    </div>
                  </div>
                }

                <div class="policy-grid">
                  <div>
                    <h3>{{ t('frontOffice.common.cancellationPolicy', 'Cancellation Policy') }}</h3>
                    <p>{{ quote?.cancellationPolicy?.summary || t('frontOffice.common.defaultCancellationPolicy', 'Hotel default cancellation policy will apply.') }}</p>
                  </div>
                  <div>
                    <h3>{{ t('frontOffice.common.noShowPolicy', 'No-show Policy') }}</h3>
                    <p>{{ quote?.noShowPolicy?.summary || t('frontOffice.common.defaultNoShowPolicy', 'Hotel default no-show policy will apply.') }}</p>
                  </div>
                </div>
              </section>
            }
          }
        </main>

        @if (!createdReservation) {
          <section class="reservation-step-toolbar" aria-label="Reservation step actions">
            <section class="reservation-step-toolbar-group">
              @switch (activeStep) {
                @case (0) {
                  <button type="button" class="primary-btn step-toolbar-btn" (click)="searchAvailability()" [disabled]="isLoading">
                    <span class="step-toolbar-btn__icon" aria-hidden="true">
                      <img src="assets/hotelerp/shell%20tabs%20icon/filter.svg" alt="" />
                    </span>
                    <span class="step-toolbar-btn__text">{{ t('frontOffice.newReservation.searchAvailability', 'Search Availability') }}</span>
                  </button>
                  <button type="button" class="secondary-btn" (click)="toggleSummaryDrawer()">
                    {{ t('frontOffice.walkIn.bookingSummary', 'Booking Summary') }}
                  </button>
                }
                @case (1) {
                  <button type="button" class="secondary-btn step-toolbar-btn" (click)="searchAvailability()" [disabled]="isLoading">
                    <span class="step-toolbar-btn__icon" aria-hidden="true">
                      <img src="assets/hotelerp/shell%20tabs%20icon/form-refresh.svg" alt="" />
                    </span>
                    <span class="step-toolbar-btn__text">{{ t('frontOffice.newReservation.reSearch', 'Re-search') }}</span>
                  </button>
                  <button type="button" class="primary-btn step-toolbar-btn" (click)="calculateQuote()" [disabled]="!request.roomLines.length || isLoading">
                    <span class="step-toolbar-btn__icon" aria-hidden="true">
                      <img src="assets/hotelerp/shell%20tabs%20icon/submit.svg" alt="" />
                    </span>
                    <span class="step-toolbar-btn__text">{{ t('frontOffice.common.getQuote', 'Get Quote') }}</span>
                  </button>
                }
                @case (2) {
                  <button type="button" class="secondary-btn" (click)="sameAsCustomer()" [disabled]="!request.customer || isLoading">
                    {{ t('frontOffice.newReservation.copyToGuest', 'Copy to Guest') }}
                  </button>
                  <button type="button" class="secondary-btn" (click)="toggleSummaryDrawer()">
                    {{ t('frontOffice.walkIn.bookingSummary', 'Booking Summary') }}
                  </button>
                }
                @case (3) {
                  <button type="button" class="secondary-btn" (click)="addGuest()" [disabled]="isLoading">
                    {{ t('frontOffice.newReservation.addGuest', 'Add Guest') }}
                  </button>
                  <button type="button" class="secondary-btn" (click)="sameAsCustomer()" [disabled]="!request.customer || isLoading">
                    {{ t('frontOffice.newReservation.copyPrimary', 'Copy Primary') }}
                  </button>
                }
                @case (4) {
                  <button type="button" class="secondary-btn" (click)="calculateQuote()" [disabled]="isLoading">
                    {{ t('frontOffice.newReservation.recalculatePrice', 'Recalculate Price') }}
                  </button>
                  <button type="button" class="primary-btn" (click)="calculateQuote()" [disabled]="!request.promoCode || isLoading">
                    {{ t('frontOffice.newReservation.applyPromo', 'Apply Promo') }}
                  </button>
                }
                @case (5) {
                  <button type="button" class="primary-btn" (click)="applyAdvanceAmount()" [disabled]="!quote || isLoading">
                    {{ t('frontOffice.newReservation.addAdvance', 'Add Advance') }}
                  </button>
                  <button type="button" class="secondary-btn" (click)="clearPayment()" [disabled]="isLoading">
                    {{ t('frontOffice.newReservation.clearPayment', 'Clear Payment') }}
                  </button>
                }
                @case (6) {
                  <button type="button" class="secondary-btn" (click)="createReservationAction('HoldBooking')" [disabled]="isLoading">
                    {{ t('frontOffice.newReservation.holdBooking', 'Hold Booking') }}
                  </button>
                  <button type="button" class="primary-btn" (click)="createReservationAction('ConfirmBooking')" [disabled]="isLoading">
                    {{ t('frontOffice.common.confirm', 'Confirm') }}
                  </button>
                  <button type="button" class="primary-btn alt" (click)="prepareCheckInConfirm()" [disabled]="isLoading">
                    {{ t('frontOffice.newReservation.confirmCheckIn', 'Confirm & Check-in') }}
                  </button>
                }
              }
            </section>

            <section class="reservation-step-toolbar-group reservation-step-toolbar-group--navigation">
              <button type="button" class="secondary-btn step-toolbar-btn step-toolbar-btn--nav" (click)="previousStep()" [disabled]="activeStep === 0 || isLoading">
                <span class="step-toolbar-btn__icon" aria-hidden="true">
                  <img src="assets/hotelerp/shell%20tabs%20icon/open.svg" alt="" />
                </span>
                <span class="step-toolbar-btn__text">{{ t('common.previous', 'Previous') }}</span>
              </button>
              <button type="button" class="primary-btn step-toolbar-btn step-toolbar-btn--nav step-toolbar-btn--next" (click)="nextStep()" [disabled]="activeStep >= steps.length - 1 || isLoading">
                <span class="step-toolbar-btn__icon" aria-hidden="true">
                  <img src="assets/hotelerp/shell%20tabs%20icon/export.svg" alt="" />
                </span>
                <span class="step-toolbar-btn__text">{{ t('common.next', 'Next') }}</span>
              </button>
            </section>
          </section>
        }

      </div>

      <button
        type="button"
        class="summary-drawer-handle"
        [class.open]="summaryDrawerOpen"
        [attr.aria-expanded]="summaryDrawerOpen"
        [attr.aria-label]="summaryDrawerOpen ? t('frontOffice.newReservation.closeBookingSummary', 'Close booking summary') : t('frontOffice.newReservation.openBookingSummary', 'Open booking summary')"
        (click)="toggleSummaryDrawer()"
      >
        <span>{{ t('frontOffice.walkIn.bookingSummary', 'Booking Summary') }}</span>
      </button>

      <app-common-drawer
        class="booking-summary-drawer"
        [open]="summaryDrawerOpen"
        [title]="t('frontOffice.walkIn.bookingSummary', 'Booking Summary')"
        [subtitle]="bookingSummarySubtitle()"
        [showPrimaryAction]="false"
        [closeLabel]="t('common.close', 'Close')"
        width="min(360px, calc(100vw - 64px))"
        (closed)="closeSummaryDrawer()"
      >
        <section class="booking-summary-drawer-body">
          <dl class="drawer-summary-list">
            <div><dt>{{ t('frontOffice.common.hotel', 'Hotel') }}</dt><dd>{{ hotelName() || '--' }}</dd></div>
            <div><dt>{{ t('frontOffice.common.source', 'Source') }}</dt><dd>{{ bookingSourceName() || '--' }}</dd></div>
            <div><dt>{{ t('frontOffice.common.dates', 'Dates') }}</dt><dd>{{ request.checkInDate }} {{ t('frontOffice.common.to', 'to') }} {{ request.checkoutDate }}</dd></div>
            <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ nights() }}</dd></div>
            <div><dt>{{ t('frontOffice.common.rooms', 'Rooms') }}</dt><dd>{{ request.totalRooms || 0 }}</dd></div>
            <div><dt>{{ t('frontOffice.common.guests', 'Guests') }}</dt><dd>{{ totalGuests() }}</dd></div>
            <div><dt>{{ t('frontOffice.common.total', 'Total') }}</dt><dd>{{ quote ? money(quote.grandTotalAmount, quote.currencyCode) : t('frontOffice.newReservation.quotePendingShort', 'Not quoted') }}</dd></div>
            <div><dt>{{ t('frontOffice.common.depositDueNow', 'Deposit Due Now') }}</dt><dd>{{ money(quote?.advanceRequiredAmount || 0, quote?.currencyCode) }}</dd></div>
            <div><dt>{{ t('frontOffice.common.alreadyPaid', 'Already Paid') }}</dt><dd>{{ money(paidAmount(), quote?.currencyCode) }}</dd></div>
            <div><dt>{{ t('frontOffice.common.balanceDue', 'Balance Due') }}</dt><dd>{{ money(balanceAmount(), quote?.currencyCode) }}</dd></div>
            <div><dt>{{ t('frontOffice.common.payment', 'Payment') }}</dt><dd>{{ paymentOptionLabel(request.paymentOption, request.paymentOption) }}</dd></div>
          </dl>

          @if (request.roomLines.length) {
            <section class="drawer-room-lines">
              <h3>{{ t('frontOffice.newReservation.roomLines', 'Room Lines') }}</h3>
              @for (line of request.roomLines; track $index; let index = $index) {
                <article>
                  <strong>{{ roomLineLabel(line, index) }}</strong>
                  <span>{{ selectedRoom(line)?.roomNumber || t('frontOffice.newReservation.assignLater', 'Assign later') }}</span>
                  <small>{{ ratePlanName(line.ratePlanId) }} | {{ roomLineTotalText(index) }}</small>
                </article>
              }
            </section>
          }
        </section>
      </app-common-drawer>

    </section>
  `,
  styles: [
    `
      :host {
        display: block;
        height: calc(100vh - 60px);
        min-height: 0;
        overflow: hidden;
        background: #f3f5f7;
        color: #11243a;
      }

      .reservation-page {
        position: relative;
        z-index: 701;
        isolation: isolate;
        display: grid;
        grid-template-areas:
          "ribbon"
          "messages"
          "progress"
          "workspace";
        grid-template-rows: auto auto auto minmax(0, 1fr);
        height: 100%;
        min-height: 0;
        overflow: hidden;
        padding: 0;
        background: #e9edf2;
        will-change: transform, opacity;
      }

      .reservation-page--enter-forward {
        animation: reservationSlideIn 380ms cubic-bezier(0.18, 0.9, 0.22, 1) both;
      }

      .reservation-page--exit-back {
        animation: reservationSlideOut 280ms cubic-bezier(0.4, 0, 0.2, 1) both;
        pointer-events: none;
      }

      @keyframes reservationSlideIn {
        from {
          opacity: 0.25;
          transform: translateX(-100%);
        }
        to {
          opacity: 1;
          transform: translateX(0);
        }
      }

      @keyframes reservationSlideOut {
        from {
          opacity: 1;
          transform: translateX(0);
        }
        to {
          opacity: 0.2;
          transform: translateX(-100%);
        }
      }

      @media (prefers-reduced-motion: reduce) {
        .reservation-page--enter-forward,
        .reservation-page--exit-back {
          animation: none;
        }
      }

      .reservation-command-ribbon {
        position: relative;
        z-index: 5;
        display: block;
        grid-area: ribbon;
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

      .reservation-ribbon-inner {
        display: flex;
        height: 100%;
        min-width: 0;
        padding-right: 22px;
      }

      .reservation-ribbon-group {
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

      .reservation-ribbon-group::before {
        position: absolute;
        top: 0;
        right: 10px;
        left: 10px;
        height: 2px;
        border-radius: 0 0 2px 2px;
        background: linear-gradient(90deg, rgba(0, 122, 195, 0.18) 0%, rgba(0, 122, 195, 0.05) 100%);
        content: "";
      }

      .reservation-ribbon-group-front-office {
        min-width: 122px;
        justify-content: center;
      }

      .reservation-ribbon-group-new {
        min-width: 128px;
        justify-content: center;
      }

      .reservation-ribbon-group-title {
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

      .reservation-ribbon-command {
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
        transition:
          background 120ms ease,
          border-color 120ms ease,
          box-shadow 120ms ease,
          transform 120ms ease;
      }

      .reservation-ribbon-command-wide {
        width: 66px;
      }

      .reservation-ribbon-command:hover:not(:disabled),
      .reservation-ribbon-command:focus-visible {
        border-color: #c7dde9;
        background: linear-gradient(180deg, rgba(239, 247, 252, 0.98) 0%, rgba(225, 239, 248, 0.94) 100%);
        box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.92), 0 1px 3px rgba(15, 31, 51, 0.08);
        outline: none;
        transform: translateY(-1px);
      }

      .reservation-ribbon-command:disabled {
        cursor: default;
        opacity: 0.58;
        transform: none;
      }

      .reservation-ribbon-icon {
        position: relative;
        display: block;
        width: 38px;
        height: 38px;
        margin-bottom: 2px;
        border: 1px solid #ccdbe4;
        border-radius: 8px;
        background: linear-gradient(180deg, #ffffff 0%, #f7fbfe 56%, #eaf3f8 100%);
        box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.95), 0 1px 2px rgba(15, 31, 51, 0.08);
      }

      .reservation-ribbon-icon {
        display: grid;
        place-items: center;
        border: 1px solid #b8d6e5;
        border-radius: 3px;
        background: linear-gradient(180deg, #ffffff 0%, #f5fbfd 45%, #e6f5fb 100%);
        box-shadow: inset 0 1px 0 #fff, 0 1px 1px rgba(0, 0, 0, 0.08);
      }

      .reservation-ribbon-icon img {
        position: relative;
        z-index: 1;
        width: 24px;
        height: 24px;
        display: block;
      }

      .reservation-ribbon-command--primary .reservation-ribbon-icon {
        border-color: #9fc6dc;
        background: linear-gradient(180deg, #ffffff 0%, #eff8ff 54%, #dbeef9 100%);
      }

      .reservation-ribbon-command--primary .reservation-ribbon-label {
        color: #0a5e8d;
      }

      .reservation-ribbon-command--accent .reservation-ribbon-icon {
        border-color: #b7d8c2;
        background: linear-gradient(180deg, #ffffff 0%, #f3fbf5 54%, #e2f2e7 100%);
      }

      .reservation-ribbon-command--accent .reservation-ribbon-label {
        color: #1c6e43;
      }

      .reservation-ribbon-command--secondary .reservation-ribbon-icon {
        border-color: #d3dde4;
        background: linear-gradient(180deg, #ffffff 0%, #f7fafc 54%, #edf3f7 100%);
      }

      .reservation-ribbon-command--secondary .reservation-ribbon-label {
        color: #36536a;
      }

      .reservation-ribbon-label {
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

      .reservation-ribbon-collapse {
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

      .reservation-ribbon-collapse span {
        position: absolute;
        right: 12px;
        top: 3px;
        width: 0;
        height: 0;
        border-right: 4px solid transparent;
        border-left: 4px solid transparent;
        border-bottom: 5px solid #007ac3;
      }

      .reservation-ribbon-collapse--collapsed span {
        top: 23px;
        border-top: 5px solid #007ac3;
        border-bottom: 0;
      }

      .reservation-command-ribbon--collapsed {
        height: 54px;
        min-height: 54px;
        flex-basis: 54px;
        border-bottom: 1px solid #bcc7cf;
        box-shadow: none;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-inner {
        height: 100%;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-group {
        min-width: auto;
        height: 53px;
        align-items: center;
        gap: 5px;
        padding: 5px 7px;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-command {
        width: 46px;
        height: 44px;
        justify-content: center;
        padding: 0;
        overflow: visible;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-icon {
        margin: 0;
        width: 36px;
        height: 36px;
        transform: none;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-collapse {
        top: 0;
        bottom: auto;
        height: 53px;
        border-left: 1px solid #d7e1e7;
        background: linear-gradient(180deg, #fafcfd 0%, #f1f5f8 100%);
      }

      .reservation-ribbon-collapse:hover,
      .reservation-ribbon-collapse:focus-visible {
        background: #edf5f9;
        outline: 2px solid #0097c9;
        outline-offset: -2px;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-label,
      .reservation-command-ribbon--collapsed .reservation-ribbon-group-title,
      .reservation-command-ribbon--collapsed .reservation-ribbon-group::before {
        display: none;
      }

      .reservation-ribbon-command:disabled .reservation-ribbon-icon {
        border-color: #dbe3e8;
        background: linear-gradient(180deg, #ffffff 0%, #f4f7f9 100%);
        filter: grayscale(0.18) saturate(0.35);
      }

      .reservation-ribbon-command:not(:disabled):hover .reservation-ribbon-icon,
      .reservation-ribbon-command:focus-visible .reservation-ribbon-icon {
        border-color: #8dbed8;
        background: linear-gradient(180deg, #ffffff 0%, #eef8fd 52%, #dfeff8 100%);
      }

      .section-heading p,
      .guest-block-header p,
      .document-heading p {
        margin: 6px 0 0;
        color: #5d6d7e;
        font-size: 14px;
      }

      .summary-drawer-handle {
        position: fixed;
        top: 48%;
        right: 0;
        z-index: 1005;
        display: inline-flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        gap: 9px;
        width: 40px;
        min-width: 40px;
        height: 178px;
        min-height: 178px;
        padding: 0;
        border: 1px solid #fff;
        border-right: 0;
        border-radius: 4px 0 0 4px;
        background: #064a66;
        box-shadow: -1px 0 4px rgba(0, 0, 0, 0.32);
        transform: translateY(-50%);
      }

      .summary-drawer-handle span {
        color: #fff;
        font-size: 11px;
        font-weight: 800;
        letter-spacing: 0;
        line-height: 1;
        text-transform: uppercase;
        white-space: nowrap;
        writing-mode: vertical-rl;
        transform: rotate(180deg);
        pointer-events: none;
      }

      .summary-drawer-handle.open {
        right: min(360px, calc(100vw - 64px));
      }

      .summary-drawer-handle::after {
        width: 0;
        height: 0;
        content: "";
        border-top: 10px solid transparent;
        border-bottom: 10px solid transparent;
        border-right: 13px solid #fff;
      }

      .summary-drawer-handle.open::after {
        border-right: 0;
        border-left: 13px solid #fff;
      }

      .summary-drawer-handle:hover,
      .summary-drawer-handle:focus-visible {
        background: #075675;
        outline: 2px solid #9ed2ee;
        outline-offset: 1px;
      }

      :host ::ng-deep app-common-drawer.booking-summary-drawer .common-drawer__back,
      :host ::ng-deep app-common-drawer.booking-summary-drawer .common-drawer__toolbar {
        display: none;
      }

      .booking-summary-drawer-body {
        display: grid;
        gap: 14px;
      }

      .drawer-summary-list {
        margin: 0;
        border: 1px solid #d6dee8;
        background: #fff;
      }

      .drawer-summary-list div {
        display: grid;
        grid-template-columns: 118px minmax(0, 1fr);
        gap: 10px;
        padding: 10px 12px;
        border-top: 1px solid #e3e9f0;
      }

      .drawer-summary-list div:first-child {
        border-top: 0;
      }

      .drawer-summary-list dt {
        color: #5c6d7f;
        font-weight: 800;
      }

      .drawer-summary-list dd {
        margin: 0;
        color: #0b2742;
        font-weight: 800;
        word-break: break-word;
      }

      .drawer-room-lines {
        display: grid;
        gap: 8px;
      }

      .drawer-room-lines h3 {
        margin: 0;
        color: #0b2742;
        font-size: 14px;
      }

      .drawer-room-lines article {
        display: grid;
        gap: 4px;
        border: 1px solid #d6dee8;
        background: #fff;
        padding: 10px 12px;
      }

      .drawer-room-lines strong {
        color: #0b2742;
      }

      .drawer-room-lines span,
      .drawer-room-lines small {
        color: #607184;
        font-size: 12px;
        font-weight: 800;
      }

      .reservation-toast-stack {
        position: fixed;
        top: 8px;
        left: 50%;
        transform: translateX(-50%);
        z-index: 1400;
        width: min(520px, calc(100vw - 28px));
        display: grid;
        gap: 10px;
        pointer-events: none;
      }

      .reservation-toast {
        --toast-border: #d8c1c1;
        --toast-accent: #c44b4b;
        --toast-bg-top: #fffefe;
        --toast-bg-bottom: #fff5f5;
        --toast-icon-bg-top: #da6464;
        --toast-icon-bg-bottom: #bc3f3f;
        --toast-title: #8f2f2f;
        --toast-subtitle: #7c5252;
        --toast-pill-bg: #f6e8e8;
        --toast-pill-text: #8a4848;
        --toast-item-border: #eed7d7;
        --toast-item-bg: rgba(255, 255, 255, 0.82);
        --toast-item-index-bg: #fce7e7;
        --toast-item-index-text: #b63e3e;
        --toast-action-track: linear-gradient(90deg, #e67878 0%, #c84646 100%);
        pointer-events: auto;
        border: 1px solid var(--toast-border);
        border-left: 4px solid var(--toast-accent);
        border-radius: 12px;
        background: linear-gradient(180deg, var(--toast-bg-top) 0%, var(--toast-bg-bottom) 100%);
        padding: 14px 14px 12px;
        box-shadow: 0 14px 32px rgba(34, 44, 58, 0.18);
        animation: shell-toast-enter 220ms ease-out forwards;
        max-height: min(320px, calc(100vh - 24px));
        overflow: auto;
      }

      .reservation-toast--danger {
        --toast-border: #e6c8c8;
        --toast-accent: #cc4a4a;
        --toast-bg-top: #fffefe;
        --toast-bg-bottom: #fff6f6;
        --toast-icon-bg-top: #d85d5d;
        --toast-icon-bg-bottom: #b93c3c;
        --toast-title: #8f2f2f;
        --toast-subtitle: #7c5252;
        --toast-pill-bg: #f4e8e8;
        --toast-pill-text: #844040;
        --toast-item-border: #f0d7d7;
        --toast-item-bg: rgba(255, 255, 255, 0.78);
        --toast-item-index-bg: #fae5e5;
        --toast-item-index-text: #b33f3f;
        --toast-action-track: linear-gradient(90deg, #e67878 0%, #c84646 100%);
      }

      .reservation-toast--warning {
        --toast-border: #e7d4b4;
        --toast-accent: #c9872b;
        --toast-bg-top: #fffdf9;
        --toast-bg-bottom: #fff7ea;
        --toast-icon-bg-top: #dfaa4a;
        --toast-icon-bg-bottom: #bf7d20;
        --toast-title: #8a5819;
        --toast-subtitle: #7b684b;
        --toast-pill-bg: #f7efdf;
        --toast-pill-text: #8a6021;
        --toast-item-border: #efe0c3;
        --toast-item-bg: rgba(255, 255, 255, 0.8);
        --toast-item-index-bg: #fbefd7;
        --toast-item-index-text: #b8771c;
        --toast-action-track: linear-gradient(90deg, #e6b45c 0%, #cb8627 100%);
      }

      .reservation-toast--success {
        --toast-border: #c5dccb;
        --toast-accent: #32935c;
        --toast-bg-top: #fcfffd;
        --toast-bg-bottom: #effaf2;
        --toast-icon-bg-top: #55b878;
        --toast-icon-bg-bottom: #2e8f59;
        --toast-title: #1f613a;
        --toast-subtitle: #476d56;
        --toast-pill-bg: #e9f5ed;
        --toast-pill-text: #2f6b46;
        --toast-item-border: #d7eadc;
        --toast-item-bg: rgba(255, 255, 255, 0.82);
        --toast-item-index-bg: #e3f4e8;
        --toast-item-index-text: #2f8c54;
        --toast-action-track: linear-gradient(90deg, #71c591 0%, #389b62 100%);
      }

      .reservation-toast--closing {
        animation: shell-toast-exit 220ms ease-in forwards;
      }

      .reservation-toast__header {
        display: grid;
        grid-template-columns: 32px minmax(0, 1fr) 24px;
        align-items: start;
        gap: 10px;
      }

      .reservation-toast__icon {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        width: 32px;
        height: 32px;
        border-radius: 50%;
        background: linear-gradient(180deg, var(--toast-icon-bg-top) 0%, var(--toast-icon-bg-bottom) 100%);
        color: #fff;
        font-size: 15px;
        font-weight: 900;
        box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.28);
      }

      .reservation-toast__icon--success {
        font-size: 10px;
        letter-spacing: 0.04em;
      }

      .reservation-toast__copy {
        display: grid;
        gap: 2px;
      }

      .reservation-toast__copy strong {
        color: var(--toast-title);
        font-size: 14px;
        line-height: 1.2;
      }

      .reservation-toast__copy span {
        color: var(--toast-subtitle);
        font-size: 12px;
        font-weight: 700;
        line-height: 1.35;
      }

      .reservation-toast__dismiss {
        width: 24px;
        height: 24px;
        border: 0;
        border-radius: 6px;
        background: transparent;
        color: color-mix(in srgb, var(--toast-title) 70%, #767676 30%);
        cursor: pointer;
        font-size: 13px;
        font-weight: 900;
        line-height: 1;
      }

      .reservation-toast__dismiss:hover,
      .reservation-toast__dismiss:focus-visible {
        background: rgba(255, 255, 255, 0.72);
        color: var(--toast-title);
        outline: none;
      }

      .reservation-toast__list {
        display: grid;
        gap: 5px;
        margin: 10px 0 0;
        padding-left: 18px;
      }

      .reservation-toast__list li {
        color: var(--toast-title);
        font-size: 13px;
        font-weight: 700;
        line-height: 1.35;
      }

      .reservation-toast__list--warning li {
        color: #7c4b16;
      }

      .reservation-toast__actions {
        display: flex;
        justify-content: flex-start;
        margin-top: 10px;
      }

      .validation-summary-card {
        display: grid;
        gap: 0;
      }

      .validation-summary-header {
        display: grid;
        grid-template-columns: 32px minmax(0, 1fr) 24px;
        align-items: start;
        gap: 10px;
      }

      .validation-summary-icon {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        width: 32px;
        height: 32px;
        border-radius: 50%;
        background: linear-gradient(180deg, var(--toast-icon-bg-top) 0%, var(--toast-icon-bg-bottom) 100%);
        color: #fff;
        font-size: 16px;
        font-weight: 900;
        box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.28);
      }

      .validation-summary-copy {
        display: grid;
        gap: 2px;
      }

      .validation-summary-copy strong {
        color: var(--toast-title);
        font-size: 14px;
        line-height: 1.2;
      }

      .validation-summary-copy span {
        color: var(--toast-subtitle);
        font-size: 12px;
        font-weight: 700;
        line-height: 1.3;
      }

      .validation-summary-meta {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
        margin: 10px 0 10px 42px;
      }

      .validation-summary-pill {
        display: inline-flex;
        align-items: center;
        min-height: 24px;
        padding: 0 10px;
        border-radius: 999px;
        background: var(--toast-pill-bg);
        color: var(--toast-pill-text);
        font-size: 11px;
        font-weight: 800;
        text-transform: uppercase;
      }

      .validation-summary-pill--count {
        background: color-mix(in srgb, var(--toast-pill-bg) 68%, #fff 32%);
        color: var(--toast-accent);
      }

      .validation-summary-list {
        display: grid;
        gap: 8px;
        margin: 0;
        padding: 0;
      }

      .validation-summary-item {
        display: grid;
        grid-template-columns: 22px minmax(0, 1fr);
        gap: 10px;
        align-items: start;
        padding: 8px 10px;
        border: 1px solid var(--toast-item-border);
        border-radius: 8px;
        background: var(--toast-item-bg);
      }

      .validation-summary-item__index {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        width: 22px;
        height: 22px;
        border-radius: 50%;
        background: var(--toast-item-index-bg);
        color: var(--toast-item-index-text);
        font-size: 11px;
        font-weight: 900;
      }

      .validation-summary-item__text {
        color: var(--toast-title);
        font-size: 13px;
        font-weight: 700;
        line-height: 1.35;
      }

      .validation-summary-link {
        padding: 0;
        border: 0;
        background: transparent;
        color: var(--toast-title);
        cursor: pointer;
        font: inherit;
        font-weight: 700;
        text-align: left;
        text-decoration: underline;
        line-height: 1.35;
      }

      .validation-summary-more {
        margin-top: 8px;
        color: var(--toast-subtitle);
        font-size: 12px;
        font-weight: 700;
      }

      .validation-summary-actions {
        display: flex;
        justify-content: flex-start;
        margin-top: 10px;
      }

      .validation-summary-action {
        min-height: 30px;
      }

      .validation-summary-progress {
        height: 3px;
        margin-top: 12px;
        border-radius: 999px;
        background: var(--toast-action-track);
        transform-origin: left center;
        animation: validation-summary-progress var(--validation-feedback-duration, 4500ms) linear forwards;
      }

      .validation-summary-link:hover,
      .validation-summary-link:focus-visible {
        color: color-mix(in srgb, var(--toast-title) 84%, #000 16%);
        outline: none;
      }

      @keyframes shell-toast-enter {
        from {
          opacity: 0;
          transform: translateY(-18px);
        }
        to {
          opacity: 1;
          transform: translateY(0);
        }
      }

      @keyframes shell-toast-exit {
        from {
          opacity: 1;
          transform: translateY(0);
        }
        to {
          opacity: 0;
          transform: translateY(-18px);
        }
      }

      @keyframes validation-summary-progress {
        from {
          transform: scaleX(1);
          opacity: 1;
        }
        to {
          transform: scaleX(0);
          opacity: 0.55;
        }
      }

      .reservation-step-progress {
        display: block;
        grid-area: progress;
        min-width: 0;
        margin: 12px 18px;
      }

      .reservation-workspace {
        grid-area: workspace;
        display: grid;
        grid-template-columns: minmax(0, 1fr);
        align-items: start;
        min-height: 0;
        overflow: hidden;
        padding: 0 18px 18px;
      }

      .reservation-main {
        min-width: 0;
        min-height: 0;
        position: relative;
      }

      .reservation-main {
        max-height: 100%;
        overflow-x: hidden;
        overflow-y: auto;
        padding-right: 6px;
        scrollbar-gutter: stable;
      }

      .step-panel {
        border: 1px solid #cfd7df;
        background: #fff;
        padding: 18px;
      }

      .reservation-step-toolbar {
        display: flex;
        flex-wrap: wrap;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        margin-top: 12px;
        border: 1px solid #cfd7df;
        border-radius: 8px;
        background: linear-gradient(180deg, #ffffff 0%, #f8fbfd 100%);
        box-shadow: 0 1px 3px rgba(15, 31, 51, 0.06);
        padding: 14px 18px;
      }

      .reservation-step-toolbar-group {
        display: flex;
        flex-wrap: wrap;
        align-items: center;
        gap: 10px;
        min-width: 0;
      }

      .reservation-step-toolbar-group--navigation {
        margin-left: auto;
        padding-left: 16px;
        border-left: 1px solid #d9e3ea;
      }

      .section-heading,
      .guest-block-header,
      .document-heading {
        display: flex;
        justify-content: space-between;
        gap: 16px;
        align-items: flex-start;
        margin-bottom: 16px;
      }

      .section-heading h2,
      .form-group-block h3,
      .guest-block h3,
      .selected-lines h3,
      .policy-grid h3,
      .review-section h3,
      .document-heading h4 {
        margin: 0;
        font-size: 18px;
        letter-spacing: 0;
      }

      .document-heading h4 {
        font-size: 15px;
      }

      .form-group-block,
      .guest-block,
      .selected-lines,
      .document-section {
        border-top: 1px solid #e0e6ed;
        padding-top: 16px;
        margin-top: 16px;
      }

      .form-group-block.compact {
        margin-bottom: 18px;
      }

      .form-group-block:first-of-type,
      .guest-block:first-of-type {
        border-top: 0;
        padding-top: 0;
        margin-top: 0;
      }

      .form-group-block h3,
      .selected-lines h3 {
        margin-bottom: 12px;
        color: #23384d;
      }

      .selected-lines-heading,
      .quote-lines-heading,
      .selected-room-card-head {
        display: flex;
        justify-content: space-between;
        gap: 12px;
        align-items: flex-start;
      }

      .selected-lines-heading {
        margin-bottom: 12px;
      }

      .selected-lines-heading h3,
      .quote-lines-heading h3 {
        margin-bottom: 4px;
      }

      .selected-lines-heading p,
      .quote-lines-heading span,
      .selected-room-card-head span,
      .quote-line-card > div span {
        display: block;
        color: #637487;
        font-size: 12px;
        font-weight: 700;
        line-height: 1.4;
      }

      .form-grid {
        display: grid;
        gap: 14px 12px;
      }

      .form-grid.two {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }

      .form-grid.three {
        grid-template-columns: repeat(3, minmax(0, 1fr));
      }

      .form-grid.four {
        grid-template-columns: repeat(4, minmax(0, 1fr));
      }

      .room-assignment-list {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
        gap: 14px 12px;
      }

      label {
        display: flex;
        flex-direction: column;
        gap: 7px;
        min-width: 0;
        color: #405366;
        font-size: 13px;
        font-weight: 600;
      }

      label.field-invalid > span {
        color: #8f2f2f;
      }

      .required-mark {
        color: #b00020;
        font-weight: 800;
      }

      input,
      select,
      textarea {
        width: 100%;
        box-sizing: border-box;
        border: 1px solid #b8c4cf;
        background: #fff;
        color: #11243a;
        min-height: 42px;
        padding: 9px 11px;
        font: inherit;
        font-weight: 500;
      }

      input.input-invalid,
      select.input-invalid,
      textarea.input-invalid,
      label.field-invalid input,
      label.field-invalid select,
      label.field-invalid textarea {
        border-color: #d39a9a;
        background: #fff8f8;
        box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.95);
      }

      textarea {
        resize: vertical;
        min-height: 78px;
      }

      input[readonly] {
        background: #f5f7f9;
        color: #5b6877;
      }

      .full-field {
        margin-top: 14px;
      }

      .room-selection-actions {
        margin-top: 14px;
      }

      .checkbox-field {
        flex-direction: row;
        align-items: center;
        min-height: 42px;
        padding-top: 22px;
      }

      .field-error {
        color: #9a2f2f;
        font-size: 12px;
        font-weight: 700;
        line-height: 1.35;
      }

      .field-error--block {
        display: block;
        margin-top: 8px;
      }

      .checkbox-field input,
      .notification-row input {
        width: auto;
        min-height: auto;
      }

      .button-row,
      .notification-row,
      .room-selection-actions {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
        align-items: center;
      }

      button {
        border: 0;
        min-height: 40px;
        padding: 10px 16px;
        cursor: pointer;
        font-weight: 800;
        font: inherit;
      }

      button:disabled {
        opacity: 0.55;
        cursor: not-allowed;
      }

      .reservation-step-toolbar .primary-btn,
      .reservation-step-toolbar .secondary-btn,
      .reservation-step-toolbar .danger-btn {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        gap: 10px;
        min-height: 46px;
        border: 1px solid #c8d4de;
        border-radius: 8px;
        box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.92), 0 1px 2px rgba(15, 31, 51, 0.06);
        transition:
          background 120ms ease,
          border-color 120ms ease,
          box-shadow 120ms ease,
          transform 120ms ease;
      }

      .reservation-step-toolbar .primary-btn:hover:not(:disabled),
      .reservation-step-toolbar .secondary-btn:hover:not(:disabled),
      .reservation-step-toolbar .danger-btn:hover:not(:disabled),
      .reservation-step-toolbar .primary-btn:focus-visible,
      .reservation-step-toolbar .secondary-btn:focus-visible,
      .reservation-step-toolbar .danger-btn:focus-visible {
        transform: translateY(-1px);
        outline: none;
      }

      .primary-btn {
        background: linear-gradient(180deg, #0f497c 0%, #0b3a66 100%);
        color: #fff;
        border-bottom: 3px solid #c48a2c;
      }

      .primary-btn.alt {
        background: linear-gradient(180deg, #1f6b4e 0%, #174f3a 100%);
      }

      .secondary-btn {
        background: linear-gradient(180deg, #f8fafc 0%, #e7edf3 100%);
        color: #102940;
        border-bottom: 3px solid #9aa8b7;
      }

      .danger-btn {
        background: #8b2c2c;
        color: #fff;
        border-bottom: 3px solid #c48a2c;
      }

      .small {
        min-height: 32px;
        padding: 7px 10px;
        font-size: 13px;
      }

      .step-toolbar-btn {
        min-width: 140px;
        padding: 10px 16px 10px 12px;
        justify-content: flex-start;
        text-align: left;
      }

      .step-toolbar-btn__icon {
        display: grid;
        width: 28px;
        height: 28px;
        flex: 0 0 28px;
        place-items: center;
        border: 1px solid rgba(17, 45, 70, 0.12);
        border-radius: 7px;
        background: rgba(255, 255, 255, 0.18);
        box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.75);
      }

      .step-toolbar-btn__icon img {
        width: 17px;
        height: 17px;
        display: block;
      }

      .step-toolbar-btn__text {
        display: block;
        min-width: 0;
        font-size: 13px;
        font-weight: 800;
        line-height: 1.2;
      }

      .reservation-step-toolbar .primary-btn .step-toolbar-btn__icon {
        border-color: rgba(255, 255, 255, 0.24);
        background: rgba(255, 255, 255, 0.16);
      }

      .reservation-step-toolbar .secondary-btn .step-toolbar-btn__icon {
        border-color: rgba(11, 60, 96, 0.14);
        background: rgba(255, 255, 255, 0.85);
      }

      .step-toolbar-btn--nav {
        min-width: 118px;
      }

      .step-toolbar-btn--next {
        flex-direction: row-reverse;
        padding-right: 12px;
        padding-left: 16px;
      }

      .link-btn {
        min-height: auto;
        padding: 0;
        color: #0b3a66;
        background: transparent;
        border: 0;
        text-decoration: underline;
      }

      .link-btn.danger {
        color: #9a2e2e;
      }

      .data-table-wrap {
        width: 100%;
        overflow-x: auto;
        border: 1px solid #d7dee6;
      }

      .data-table {
        width: 100%;
        min-width: 760px;
        border-collapse: collapse;
        background: #fff;
      }

      .data-table th,
      .data-table td {
        border-bottom: 1px solid #e0e6ed;
        padding: 11px 12px;
        text-align: left;
        vertical-align: middle;
        font-size: 13px;
      }

      .data-table th {
        background: #f1f4f7;
        color: #34475a;
        font-weight: 800;
      }

      .table-select {
        min-width: 140px;
        min-height: 36px;
        padding: 7px 9px;
      }

      .table-number {
        min-width: 78px;
        max-width: 96px;
        min-height: 34px;
        padding: 6px 8px;
      }

      .room-status-badges {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin-top: 8px;
      }

      .room-status-badges.compact {
        margin-top: 7px;
      }

      .room-status-badges span {
        display: inline-flex;
        align-items: center;
        min-height: 22px;
        padding: 3px 8px;
        border: 1px solid #bfd4c9;
        background: #edf8f2;
        color: #17513a;
        font-size: 11px;
        font-weight: 800;
      }

      .selected-room-cards {
        display: none;
      }

      .selected-room-card {
        border: 1px solid #d7e0e8;
        background: #fbfcfd;
        padding: 14px;
      }

      .selected-room-card + .selected-room-card {
        margin-top: 10px;
      }

      .selected-room-card label {
        margin-top: 12px;
      }

      .selected-room-card-meta {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
        gap: 8px;
        margin-top: 12px;
        color: #56687b;
        font-size: 12px;
        font-weight: 700;
      }

      .selected-room-card-meta label {
        margin-top: 0;
        gap: 5px;
      }

      .selected-room-card-meta input {
        min-height: 36px;
        padding: 7px 9px;
      }

      .selected-room-card-meta .card-total {
        align-self: end;
        min-height: 36px;
        padding: 8px 10px;
        background: #f3f7fa;
      }

      .muted-inline {
        color: #647486;
        margin: 0;
      }

      .insight-strip,
      .payment-summary-strip {
        display: grid;
        grid-template-columns: repeat(4, minmax(0, 1fr));
        gap: 12px;
        margin-top: 16px;
        padding: 12px;
        border: 1px solid #cdd9e4;
        background: #f5f8fb;
        font-size: 13px;
      }

      .document-row {
        display: grid;
        grid-template-columns: 1.1fr 1fr 0.8fr 1.1fr auto;
        gap: 12px;
        align-items: end;
        padding: 12px 0;
        border-top: 1px solid #e2e7ee;
      }

      .document-row:first-of-type {
        border-top: 0;
      }

      .document-row small {
        margin-top: 5px;
        color: #5f6f7e;
      }

      .amount-grid {
        display: grid;
        grid-template-columns: repeat(4, minmax(0, 1fr));
        gap: 12px;
        margin-bottom: 18px;
      }

      .amount-grid div {
        border: 1px solid #d8e0e8;
        background: #f8fafc;
        padding: 14px;
      }

      .amount-grid small {
        display: block;
        margin-top: 6px;
        color: #607184;
        font-size: 11px;
        font-weight: 700;
      }

      .amount-grid span {
        display: block;
        color: #5c6d7f;
        font-size: 13px;
        margin-bottom: 6px;
      }

      .amount-grid strong {
        display: block;
        font-size: 18px;
      }

      .amount-grid .highlight {
        background: #0b3a66;
        color: #fff;
        border-color: #0b3a66;
      }

      .amount-grid .highlight span {
        color: #dce7f2;
      }

      .price-equation {
        display: grid;
        grid-template-columns: auto auto auto auto auto auto auto auto auto auto auto auto auto;
        gap: 8px;
        align-items: center;
        margin: -4px 0 18px;
        padding: 12px 14px;
        border: 1px solid #cdd9e4;
        background: #f5f8fb;
        color: #1b3652;
        font-size: 12px;
        font-weight: 800;
        overflow-x: auto;
      }

      .price-equation span {
        color: #607184;
        font-weight: 700;
        white-space: nowrap;
      }

      .price-equation strong,
      .price-equation b {
        white-space: nowrap;
      }

      .quote-lines {
        display: grid;
        gap: 10px;
        margin: 0 0 18px;
      }

      .quote-lines-heading {
        align-items: center;
      }

      .quote-line-card {
        display: grid;
        grid-template-columns: minmax(190px, 0.8fr) minmax(0, 2.2fr);
        gap: 14px;
        align-items: stretch;
        border: 1px solid #d7e0e8;
        background: #fbfcfd;
        padding: 14px;
      }

      .quote-line-intro {
        display: grid;
        align-content: center;
        gap: 4px;
      }

      .quote-line-intro small {
        color: #52667b;
        font-size: 12px;
        font-weight: 800;
        line-height: 1.4;
      }

      .quote-line-card dl {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(112px, 1fr));
        gap: 8px;
        margin: 0;
      }

      .quote-line-card dl div {
        padding: 8px;
        background: #f3f7fa;
      }

      .quote-line-card dt {
        font-size: 11px;
      }

      .quote-line-card dd {
        margin-top: 4px;
      }

      .quote-line-card .line-total {
        background: #0b3a66;
        color: #fff;
      }

      .quote-line-card .line-total dt {
        color: #dce7f2;
      }

      .rate-details {
        margin: 0 0 18px;
        border: 1px solid #d7e0e8;
        background: #fbfcfd;
      }

      .rate-details summary {
        display: flex;
        justify-content: space-between;
        gap: 12px;
        align-items: center;
        min-height: 44px;
        padding: 12px 14px;
        cursor: pointer;
        font-weight: 800;
      }

      .rate-details summary small {
        color: #607184;
        font-size: 12px;
      }

      .rate-details .data-table-wrap {
        margin: 0;
        border-width: 1px 0 0;
      }

      .policy-grid,
      .review-grid {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
        gap: 14px;
        margin-top: 16px;
      }

      .policy-grid > div,
      .review-section {
        border: 1px solid #d8e0e8;
        background: #fbfcfd;
        padding: 14px;
      }

      .policy-grid p {
        margin: 8px 0 0;
        color: #536577;
      }

      .payment-options {
        display: grid;
        grid-template-columns: repeat(3, minmax(0, 1fr));
        gap: 10px;
        margin-bottom: 18px;
      }

      .payment-options-invalid {
        padding: 10px;
        border: 1px solid #e2c4c4;
        background: #fff8f8;
      }

      .payment-options button {
        min-height: 74px;
        border: 1px solid #c3cfdb;
        background: #fff;
        text-align: left;
        color: #11243a;
        border-bottom: 3px solid #d5dde6;
      }

      .payment-options button.active {
        background: #0b3a66;
        color: #fff;
        border-color: #0b3a66;
        border-bottom-color: #c48a2c;
      }

      .payment-options span,
      .payment-options small {
        display: block;
      }

      .payment-options small {
        margin-top: 5px;
        color: inherit;
        opacity: 0.82;
        font-weight: 600;
      }

      .review-section dl {
        margin: 12px 0 0;
      }

      .review-section dl div {
        display: grid;
        grid-template-columns: 120px minmax(0, 1fr);
        gap: 12px;
        padding: 8px 0;
        border-top: 1px solid #e2e7ed;
      }

      .review-section dl div:first-child {
        border-top: 0;
      }

      .room-summary-list {
        display: grid;
        gap: 8px;
        margin-top: 12px;
      }

      .room-summary-list span,
      .summary-room-lines dd span {
        display: block;
        padding: 8px 10px;
        background: #f3f7fa;
        color: #334a61;
        font-size: 12px;
        font-weight: 700;
      }

      .room-summary-list strong {
        display: block;
        color: #102940;
        margin-bottom: 3px;
      }

      .summary-room-lines dd {
        display: grid;
        gap: 6px;
      }

      .summary-room-lines details {
        display: grid;
        gap: 6px;
      }

      .summary-room-lines summary {
        cursor: pointer;
        color: #0b3a66;
        font-weight: 800;
      }

      dt {
        color: #617285;
        font-weight: 700;
      }

      dd {
        margin: 0;
        min-width: 0;
        color: #11243a;
        font-weight: 700;
        word-break: break-word;
      }

      @media (max-width: 1200px) {
        .reservation-workspace {
          grid-template-columns: 1fr;
          overflow-x: hidden;
          overflow-y: auto;
        }

        .reservation-main {
          max-height: none;
          overflow: visible;
          padding-right: 0;
        }
      }

      @media (max-width: 900px) {
        .form-grid.two,
        .form-grid.three,
        .form-grid.four,
        .room-assignment-list,
        .amount-grid,
        .policy-grid,
        .review-grid,
        .payment-options,
        .insight-strip,
        .payment-summary-strip {
          grid-template-columns: 1fr;
        }

        .document-row {
          grid-template-columns: 1fr;
        }

        .selected-lines > .data-table-wrap {
          display: none;
        }

        .selected-room-cards {
          display: block;
        }

        .quote-line-card,
        .quote-line-card dl {
          grid-template-columns: 1fr;
        }
      }

      @media (max-width: 640px) {
        :host {
          height: auto;
          min-height: 100vh;
          overflow: visible;
        }

        .reservation-page {
          height: auto;
          min-height: 100vh;
          overflow: visible;
          padding: 0;
        }

        .reservation-step-progress {
          margin: 10px 0;
        }

        .section-heading,
        .guest-block-header {
          align-items: stretch;
          flex-direction: column;
        }

        .button-row,
        .notification-row,
        .room-selection-actions,
        .reservation-step-toolbar,
        .reservation-step-toolbar-group,
        .reservation-step-toolbar-group--navigation {
          align-items: stretch;
          flex-direction: column;
          margin-left: 0;
        }

        button {
          width: 100%;
        }
      }
    `,
  ],
})
export class NewReservationPageComponent implements OnInit, OnDestroy {
  private readonly elementRef = inject(ElementRef<HTMLElement>);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly availabilityApi = inject(AvailabilitySearchService);
  private readonly quoteApi = inject(BookingQuoteService);
  private readonly reservationApi = inject(NewReservationService);
  private readonly draftApi = inject(BookingDraftService);
  private readonly sourceChannelApi = inject(SourceChannelService);
  private readonly guestCustomerApi = inject(GuestCustomerService);
  private readonly billingApi = inject(BillingPromotionsService);
  private readonly roomApi = inject(RoomApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly translations = inject(TranslationService);

  readonly steps: ReservationStep[] = [
    'Stay Details',
    'Room Selection',
    'Customer Details',
    'Guest Details',
    'Price Summary',
    'Payment',
    'Review & Confirm',
  ];

  get reservationProgressSteps(): MetroProgressStep[] {
    return this.steps.map((step, index) => {
      const label = this.stepLabel(step);
      return {
        id: `new-reservation-step-${index}`,
        label,
        status: this.reservationStepStatus(index),
        disabled: this.isReservationStepDisabled(index),
        ariaLabel: `${label}, step ${index + 1} of ${this.steps.length}`,
      };
    });
  }

  currentStepValidationIssues(): ValidationIssue[] {
    return this.stepValidationIssues(this.activeStep);
  }

  shellToastVisible(): boolean {
    return Boolean(this.errors.length || this.successMessage || this.quoteFeedbackVisible() || this.validationFeedbackVisible());
  }

  visibleValidationIssues(): ValidationIssue[] {
    return this.currentStepValidationIssues().slice(0, 2);
  }

  remainingValidationIssueCount(): number {
    return Math.max(0, this.currentStepValidationIssues().length - this.visibleValidationIssues().length);
  }

  validationIssueCountLabel(): string {
    const count = this.currentStepValidationIssues().length;
    return count === 1
      ? this.t('frontOffice.newReservation.validationCount.single', '1 issue')
      : this.t('frontOffice.newReservation.validationCount.multiple', '{count} issues', { count });
  }

  validationFeedbackSubtitle(): string {
    const issues = this.currentStepValidationIssues();
    const count = issues.length;
    const requiredCount = issues.filter((issue) => issue.message.toLowerCase().includes('required')).length;

    if (requiredCount === count && count > 0) {
      return count === 1
        ? this.t('frontOffice.newReservation.validationSubtitle.required.single', 'Required information is missing before you continue.')
        : this.t('frontOffice.newReservation.validationSubtitle.required.multiple', '{count} required fields still need attention.', { count });
    }

    return count === 1
      ? this.t('frontOffice.newReservation.validationSubtitle.single', '1 field needs an update before you continue.')
      : this.t('frontOffice.newReservation.validationSubtitle.multiple', '{count} fields need updates before you continue.', { count });
  }

  validationRemainingIssuesLabel(): string {
    const count = this.remainingValidationIssueCount();
    return this.t(
      'frontOffice.newReservation.validationRemainingIssues',
      '+{count} more fields highlighted below',
      { count }
    );
  }

  validationFeedbackVisible(): boolean {
    return this.validationFeedbackState !== 'hidden'
      && this.validationFeedbackStep === this.activeStep
      && this.currentStepValidationIssues().length > 0;
  }

  validationFeedbackClosing(): boolean {
    return this.validationFeedbackState === 'closing';
  }

  validationFeedbackDuration(): string {
    return `${this.validationFeedbackDurationMs}ms`;
  }

  dismissValidationFeedback(): void {
    this.hideValidationFeedback();
  }

  dismissErrorToast(): void {
    this.clearPageErrorTimer();
    this.dismissPageErrors();
  }

  dismissSuccessToast(): void {
    this.clearSuccessToastTimer();
    this.successMessage = null;
  }

  dismissQuoteToast(): void {
    this.clearRoomQuoteFeedback();
  }

  reviewFirstValidationIssue(): void {
    this.focusFirstValidationIssue(this.activeStep);
  }

  quoteFeedbackVisible(): boolean {
    return this.roomQuoteErrors.length > 0 && this.roomQuoteStep === this.activeStep;
  }

  quoteFeedbackNeedsStayDetailsAction(): boolean {
    return this.roomQuoteErrors.some((message) => {
      const text = message.toLowerCase();
      return ['same-day', 'same day', 'check-in', 'check in', 'checkout', 'check-out', 'date', 'arrival', 'stay'].some((token) => text.includes(token));
    });
  }

  stepValidationIssues(step: number): ValidationIssue[] {
    return this.validationIssues.filter(issue => issue.step === step);
  }

  hasValidationError(key: string): boolean {
    return this.validationIssues.some(issue => issue.key === key);
  }

  validationError(key: string): string | null {
    return this.validationIssues.find(issue => issue.key === key)?.message ?? null;
  }

  validationSummaryTitle(step = this.activeStep): string {
    return this.t(
      'frontOffice.newReservation.validationSummaryTitle',
      '{step} needs attention',
      { step: this.stepLabel(this.steps[step]) }
    );
  }

  validationSummaryMessage(step = this.activeStep): string {
    const count = this.stepValidationIssues(step).length;
    return count === 1
      ? this.t('frontOffice.newReservation.validationSummaryMessage.single', '1 field needs an update before you continue.')
      : this.t(
          'frontOffice.newReservation.validationSummaryMessage.multiple',
          '{count} fields need updates before you continue.',
          { count }
        );
  }

  readonly bookingTypes: BookingTypeUi[] = [
    { value: 'Phone', label: 'Phone' },
    { value: 'StaffBooking', label: 'Front Desk / Staff' },
    { value: 'Corporate', label: 'Corporate' },
    { value: 'TravelAgent', label: 'Travel Agent' },
    { value: 'OTA', label: 'OTA' },
    { value: 'Online', label: 'Website / Online' },
    { value: 'WalkIn', label: 'Walk-in' },
  ];

  readonly paymentOptions: PaymentOptionUi[] = [
    { value: 'PayAtHotel', label: 'Pay at Hotel', hint: 'Unpaid reservation with balance due at arrival' },
    { value: 'PayNow', label: 'Pay Now', hint: 'Collect advance or full payment now' },
    { value: 'Hold', label: 'Hold', hint: 'Temporarily reserve inventory until expiry' },
    { value: 'CorporateCredit', label: 'Corporate Credit', hint: 'Post charges to company billing' },
    { value: 'TravelAgentCredit', label: 'Agent Credit', hint: 'Settle through travel agent terms' },
    { value: 'NoPayment', label: 'No Payment', hint: 'Draft or informational booking only' },
  ];

  readonly paymentModes: PaymentModeUi[] = [
    { value: 'Cash', label: 'Cash' },
    { value: 'Card', label: 'Card' },
    { value: 'UPI', label: 'UPI' },
    { value: 'BankTransfer', label: 'Bank Transfer' },
    { value: 'PaymentGateway', label: 'Payment Gateway' },
    { value: 'PayAtHotel', label: 'Pay at Hotel' },
    { value: 'CorporateCredit', label: 'Corporate Credit' },
    { value: 'TravelAgentCredit', label: 'Travel Agent Credit' },
  ];

  activeStep = 0;
  highestReachableStep = 0;
  ribbonCollapsed = false;
  isLoading = false;
  errors: string[] = [];
  errorBannerTitle: string | null = null;
  roomQuoteErrors: string[] = [];
  roomQuoteTitle: string | null = null;
  roomQuoteStep: number | null = null;
  successMessage: string | null = null;
  validationIssues: ValidationIssue[] = [];
  private validationFeedbackStep: number | null = null;
  private validationFeedbackState: 'hidden' | 'visible' | 'closing' = 'hidden';
  private validationFeedbackDurationMs = VALIDATION_FEEDBACK_AUTO_DISMISS_MS;
  summaryDrawerOpen = false;
  pageTransition: ReservationPageTransition = null;
  private reservationReturnTarget: ReservationReturnTarget | null = null;
  private cancelNavigationTimer: ReturnType<typeof setTimeout> | null = null;
  private pageErrorTimer: ReturnType<typeof setTimeout> | null = null;
  private validationFeedbackTimer: ReturnType<typeof setTimeout> | null = null;
  private validationFeedbackHideTimer: ReturnType<typeof setTimeout> | null = null;
  private roomQuoteFeedbackTimer: ReturnType<typeof setTimeout> | null = null;
  private successToastTimer: ReturnType<typeof setTimeout> | null = null;
  private unregisterShellFilters: (() => void) | null = null;
  customerSearch = '';

  hotels: HotelLookup[] = [];
  roomTypes: RoomTypeLookup[] = [];
  ratePlans: RatePlanLookup[] = [];
  bookingSources: BookingSource[] = [];
  travelAgents: TravelAgent[] = [];
  corporateCustomers: CorporateCustomer[] = [];
  customerTypes: CustomerType[] = [];
  guestTypes: GuestType[] = [];
  guestCategories: GuestCategory[] = [];
  documentTypes: DocumentType[] = [];
  paymentMethods: PaymentMethodMaster[] = [];
  rooms: RoomMaster[] = [];

  availabilityResults: AvailabilitySearchResult[] = [];
  quote: BookingQuoteResponse | null = null;
  createdReservation: NewReservationResponse | null = null;
  private quoteRequestSequence = 0;
  private activeQuoteRequestId: number | null = null;

  request: ReservationFormRequest = this.emptyRequest();
  roomDraft: NewReservationRoomLineInput = this.emptyRoomLine();

  ngOnInit(): void {
    this.applyNavigationTransition();
    this.captureReservationReturnTarget();
    this.registerShellTabs();
    this.registerShellFilters();

    const draft = this.draftApi.draft();
    if (draft) {
      const adults = Math.max(1, draft.guestCount - (draft.children ?? 0));
      const rooms = Math.max(1, Number(draft.rooms ?? 1));
      const extraBeds = Math.max(0, Number(draft.extraBeds ?? 0));
      const roomLines = this.createPhysicalRoomLines(
        draft.roomTypeId,
        draft.ratePlanId ?? '',
        rooms,
        adults,
        draft.children ?? 0,
        extraBeds,
      );
      this.request = {
        ...this.emptyRequest(),
        hotelId: draft.hotelId,
        quoteId: draft.quoteId ?? null,
        availabilityOptionId: draft.availabilityOptionId ?? null,
        roomTypeId: draft.roomTypeId,
        ratePlanId: draft.ratePlanId ?? '',
        checkInDate: draft.checkIn,
        checkoutDate: draft.checkOut,
        adults,
        children: draft.children ?? 0,
        rooms,
        totalRooms: rooms,
        extraBeds,
        currencyCode: draft.currencyCode ?? 'INR',
        promoCode: draft.promoCode ?? null,
        roomLines,
      };
      this.roomDraft = this.request.roomLines[0]
        ? { ...this.request.roomLines[0], numberOfRooms: rooms, extraBedCount: extraBeds, extraBedRequired: extraBeds > 0 }
        : this.emptyRoomLine();
    }

    if (!this.request.hotelId) {
      this.request.hotelId = this.route.snapshot.queryParamMap.get('hotelId') || '';
    }

    this.applyRackQueryPrefill();
    this.loadLookups(this.request.hotelId || undefined);
  }

  ngOnDestroy(): void {
    this.unregisterShellFilters?.();
    this.shellTabStrip.clear();
    if (this.cancelNavigationTimer) {
      clearTimeout(this.cancelNavigationTimer);
    }
    this.clearPageErrorTimer();
    this.clearValidationFeedbackTimers();
    this.clearRoomQuoteFeedbackTimer();
    this.clearSuccessToastTimer();
  }

  focusValidationIssue(issue: ValidationIssue): void {
    if (!issue.targetName) {
      this.scrollValidationSummaryIntoView();
      return;
    }

    queueMicrotask(() => {
      const target = this.elementRef.nativeElement.querySelector(`[name="${issue.targetName}"]`) as HTMLElement | null;
      if (!target) {
        this.scrollValidationSummaryIntoView();
        return;
      }

      target.scrollIntoView({ block: 'center', behavior: 'smooth' });
      target.focus({ preventScroll: true });
    });
  }

  private registerShellTabs(): void {
    this.shellTabStrip.setTabs([
      {
        id: 'new-reservation-shell-tab',
        label: this.t('frontOffice.newReservation.shellTab', 'New Reservation'),
        active: true,
        select: () => undefined,
      },
    ]);
  }

  private setActiveStep(index: number): void {
    if (this.validationFeedbackStep !== null && this.validationFeedbackStep !== index) {
      this.hideValidationFeedback(true);
    }
    this.activeStep = index;
    this.highestReachableStep = Math.max(this.highestReachableStep, index);
  }

  private registerShellFilters(): void {
    const config = this.newReservationShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private newReservationShellFilterConfig(): ShellTopFilterConfig {
    const selectedHotelId = this.request.hotelId || this.hotels[0]?.id || '';
    return {
      screenId: 'new-reservation',
      title: this.t('frontOffice.newReservation.filtersTitle', 'Reservation Context'),
      summaryText: this.t('frontOffice.newReservation.filterSummary', 'Choose the hotel before building the reservation'),
      tabLabel: this.t('frontOffice.common.context', 'Context'),
      fields: [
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
      ],
      values: { hotelId: selectedHotelId },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const nextHotelId = values['hotelId'] || '';
    if (nextHotelId === this.request.hotelId) {
      return;
    }

    this.hotelChanged(nextHotelId);
  }

  private applyNavigationTransition(): void {
    const navigationState = this.router.getCurrentNavigation()?.extras.state as Record<string, unknown> | undefined;
    const historyState = (typeof window !== 'undefined' ? window.history.state : {}) as Record<string, unknown>;
    const transition = navigationState?.['reservationTransition'] ?? historyState['reservationTransition'];

    if (transition === 'slide-forward') {
      this.pageTransition = 'enter-forward';
    }
  }

  private captureReservationReturnTarget(): void {
    const navigationState = this.router.getCurrentNavigation()?.extras.state as Record<string, unknown> | undefined;
    const historyState = (typeof window !== 'undefined' ? window.history.state : {}) as Record<string, unknown>;
    const returnTarget = navigationState?.['reservationReturnTarget'] ?? historyState['reservationReturnTarget'];

    this.reservationReturnTarget = this.normalizeReturnTarget(returnTarget);
  }

  private normalizeReturnTarget(value: unknown): ReservationReturnTarget | null {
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
      ? rawQueryParams as ReservationReturnQueryParams
      : undefined;

    return { route, queryParams };
  }

  private currentRoutePrefix(): '/admin' | '/owner' {
    return this.router.url.startsWith('/owner/') ? '/owner' : '/admin';
  }

  private defaultBookingListTarget(): ReservationReturnTarget {
    return {
      route: `${this.currentRoutePrefix()}/front-office/bookings`,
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

  private navigateToTarget(target: ReservationReturnTarget): Promise<boolean> {
    const queryParams = target.queryParams
      ?? (target.route.endsWith('/front-office/bookings') && this.request.hotelId
        ? { hotelId: this.request.hotelId }
        : undefined);

    return this.router.navigate(this.routeCommands(target.route), { queryParams });
  }

  private navigateToReturnTarget(): void {
    const fallbackTarget = this.defaultBookingListTarget();
    const target = this.reservationReturnTarget ?? fallbackTarget;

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

  private applyRackQueryPrefill(): void {
    const params = this.route.snapshot.queryParamMap;
    const hotelId = params.get('hotelId');
    const roomTypeId = params.get('roomTypeId');
    const ratePlanId = params.get('ratePlanId');
    const roomId = params.get('roomId');
    const checkInDate = params.get('checkInDate');
    const checkoutDate = params.get('checkoutDate');
    const adults = Number(params.get('adults') || 0);
    const children = Number(params.get('children') || 0);
    const guestName = params.get('guestName');
    const mobileNumber = params.get('mobileNumber');
    const email = params.get('email');
    const notes = params.get('notes');
    const availabilityOptionId = params.get('availabilityOptionId');

    if (hotelId) this.request.hotelId = hotelId;
    if (roomTypeId) this.request.roomTypeId = roomTypeId;
    if (ratePlanId) this.request.ratePlanId = ratePlanId;
    if (roomId) this.request.assignedRoomId = roomId;
    if (checkInDate) this.request.checkInDate = checkInDate;
    if (checkoutDate) this.request.checkoutDate = checkoutDate;
    if (adults > 0) this.request.adults = adults;
    if (children >= 0) this.request.children = children;
    if (availabilityOptionId) this.request.availabilityOptionId = availabilityOptionId;
    if (notes) {
      this.request.specialRequest = notes;
      this.request.specialRequests = notes;
    }

    if (roomTypeId || ratePlanId) {
      this.roomDraft = {
        ...this.emptyRoomLine(),
        roomTypeId: roomTypeId || this.request.roomTypeId,
        ratePlanId: ratePlanId || this.request.ratePlanId,
        roomId: roomId || null,
        numberOfRooms: 1,
        adults: Number(this.request.adults || 1),
        children: Number(this.request.children || 0),
      };
      this.request.roomLines = [{ ...this.roomDraft }];
      this.request.rooms = 1;
      this.request.totalRooms = 1;
    }

    if (guestName || mobileNumber || email) {
      const [firstName, ...lastName] = (guestName || '').trim().split(/\s+/);
      this.request.customer.firstName = firstName || this.request.customer.firstName;
      this.request.customer.lastName = lastName.join(' ') || this.request.customer.lastName;
      this.request.customer.mobileNumber = mobileNumber || this.request.customer.mobileNumber;
      this.request.customer.phone = mobileNumber || this.request.customer.phone;
      this.request.customer.email = email || this.request.customer.email;
      this.request.guests[0] = this.withGuestDefaults({
        ...(this.request.guests[0] ?? {}),
        firstName: firstName || this.request.guests[0]?.firstName || '',
        lastName: lastName.join(' ') || this.request.guests[0]?.lastName || null,
        mobileNumber: mobileNumber || this.request.guests[0]?.mobileNumber || null,
        email: email || this.request.guests[0]?.email || null,
        isPrimary: true,
        isPrimaryGuest: true,
      });
    }
  }

  goToStep(index: number): void {
    if (index === this.activeStep || this.isReservationStepDisabled(index)) {
      return;
    }

    if (index <= this.activeStep || this.validateStep(this.activeStep)) {
      this.setActiveStep(index);
    }
  }

  nextStep(): void {
    if (!this.validateStep(this.activeStep)) {
      return;
    }

    if (this.activeStep === 1 && !this.quote) {
      this.calculateQuote(() => this.setActiveStep(this.activeStep + 1));
      return;
    }

    if (this.activeStep === 3 && !this.quote) {
      this.calculateQuote(() => this.setActiveStep(this.activeStep + 1));
      return;
    }

    if (this.activeStep < this.steps.length - 1) {
      this.setActiveStep(this.activeStep + 1);
    }
  }

  previousStep(): void {
    if (this.activeStep > 0) {
      this.setActiveStep(this.activeStep - 1);
    }
  }

  toggleRibbon(): void {
    this.ribbonCollapsed = !this.ribbonCollapsed;
  }

  hotelChanged(hotelId: string | null): void {
    this.clearValidationIssues();
    this.request.hotelId = hotelId || '';
    this.request.quoteId = null;
    this.request.availabilityOptionId = null;
    this.request.roomTypeId = '';
    this.request.ratePlanId = '';
    this.request.assignedRoomId = null;
    this.request.corporateCustomerId = null;
    this.request.travelAgentId = null;
    this.request.roomLines = [];
    this.roomDraft = this.emptyRoomLine();
    this.availabilityResults = [];
    this.invalidateQuote();
    this.createdReservation = null;
    this.loadLookups(this.request.hotelId || undefined, true);
  }

  bookingTypeChanged(): void {
    this.clearMessages();
    this.clearValidationIssues(0);

    if (this.request.bookingType === 'Corporate') {
      this.selectBookingSourceByName(['corporate']);
      this.selectCustomerTypeByName(['corporate']);
      this.setPaymentOption('CorporateCredit');
      return;
    }

    if (this.request.bookingType === 'TravelAgent') {
      this.selectBookingSourceByName(['travel agent', 'agent']);
      this.selectCustomerTypeByName(['travel agent', 'agent']);
      this.setPaymentOption('TravelAgentCredit');
      return;
    }

    if (this.request.bookingType === 'OTA') {
      this.selectBookingSourceByName(['ota', 'online travel']);
      this.selectCustomerTypeByName(['ota', 'individual']);
      this.setPaymentOption('PayAtHotel');
      return;
    }

    if (this.request.bookingType === 'Online') {
      this.selectBookingSourceByName(['website', 'online', 'web']);
      this.selectCustomerTypeByName(['individual']);
      this.setPaymentOption('PayNow');
      return;
    }

    if (this.request.bookingType === 'WalkIn') {
      this.selectBookingSourceByName(['walk-in', 'walk in', 'front desk']);
      this.selectCustomerTypeByName(['walk-in', 'walk in', 'individual']);
      this.request.checkInDate = todayIso();
      this.request.checkoutDate ||= tomorrowIso();
      return;
    }

    this.selectBookingSourceByName(['front desk', 'phone']);
    this.selectCustomerTypeByName(['individual']);
    this.setPaymentOption('PayAtHotel');
  }

  bookingSourceChanged(): void {
    this.clearMessages();
    this.clearValidationIssues(0);
    if (this.isOtaSource()) {
      this.request.bookingType = 'OTA';
      this.selectCustomerTypeByName(['ota', 'individual']);
    }
  }

  selectedCorporateChanged(): void {
    this.clearValidationIssues(0);
    const corporate = this.selectedCorporateCustomer();
    if (!corporate) {
      return;
    }

    this.request.customer.companyName = corporate.companyName;
    this.request.customer.billingName = corporate.companyName;
    this.request.customer.taxRegistrationNumber = corporate.taxRegistrationNumber || null;
    this.request.customer.billingAddress = corporate.billingAddress || null;
  }

  selectedTravelAgentChanged(): void {
    this.clearMessages();
    this.clearValidationIssues(0);
  }

  datesChanged(): void {
    this.clearValidationIssues(0);
    this.invalidateQuote();
    this.availabilityResults = [];
  }

  roomDraftChanged(): void {
    this.clearValidationIssues(1);
    if (!this.request.roomLines.length) {
      this.request.roomTypeId = this.roomDraft.roomTypeId || '';
      this.request.ratePlanId = this.roomDraft.ratePlanId || '';
    }
    this.request.extraBeds = Number(this.roomDraft.extraBedCount || 0);
    this.syncRoomLine();
    this.invalidateQuote();
  }

  syncRoomLine(): void {
    this.clearValidationIssues(0);
    this.roomDraft.numberOfRooms = Number(this.request.totalRooms || 1);
    this.roomDraft.adults = Number(this.request.adults || 1);
    this.roomDraft.children = Number(this.request.children || 0);
    this.roomDraft.extraBedRequired = Number(this.roomDraft.extraBedCount || 0) > 0;

    if (this.request.roomLines.length) {
      this.syncRoomTotalsFromLines();
      this.invalidateQuote();
    }
  }

  searchAvailability(): void {
    if (!this.validateStayDetails()) {
      return;
    }

    const payload: AvailabilitySearchRequest = {
      hotelId: this.request.hotelId,
      checkInDate: this.request.checkInDate,
      checkoutDate: this.request.checkoutDate,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
      rooms: Number(this.request.totalRooms || 1),
      promoCode: this.request.promoCode || null,
      roomTypeId: this.roomDraft.roomTypeId || null,
      ratePlanId: this.roomDraft.ratePlanId || null,
    };

    this.isLoading = true;
    this.clearMessages();
    this.availabilityApi.search(payload).pipe(
      finalize(() => {
        this.isLoading = false;
      })
    ).subscribe({
      next: (response: AvailabilitySearchResponse) => {
        this.availabilityResults = response.items;
        if (!response.items.length) {
          this.setPageErrors(
            [this.t('frontOffice.newReservation.noAvailabilityMatched', 'No available room type and rate plan matched this stay.')],
            this.t('frontOffice.newReservation.noAvailabilityFound', 'No availability found')
          );
        }
      },
      error: (error) => {
        this.setPageErrors(
          this.apiErrors(error, this.t('frontOffice.availability.searchFailed', 'Availability search failed.')),
          this.t('frontOffice.availability.searchFailed', 'Availability search failed.')
        );
      },
    });
  }

  addRoomFromDraft(): void {
    this.clearMessages();
    if (!this.roomDraft.roomTypeId || !this.roomDraft.ratePlanId) {
      this.setPageErrors(
        [this.t('validation.roomTypeAndRateRequired', 'Select a room type and rate plan before adding a room.')],
        this.t('frontOffice.newReservation.roomSelectionNeedsAttention', 'Room selection needs attention')
      );
      return;
    }

    const nextRoomCount = this.totalSelectedRooms() + 1;
    this.request.adults = Math.max(Number(this.request.adults || 1), nextRoomCount);

    const newLine = this.createPhysicalRoomLines(
      this.roomDraft.roomTypeId,
      this.roomDraft.ratePlanId,
      1,
      1,
      0,
      Number(this.roomDraft.extraBedCount || 0),
      this.roomDraft.roomPreference || null,
    )[0];

    this.request.roomLines = [...this.request.roomLines, newLine];
    this.request.roomTypeId = this.roomDraft.roomTypeId;
    this.request.ratePlanId = this.roomDraft.ratePlanId;
    this.reindexRoomLines();
    this.syncRoomTotalsFromLines();
    this.roomAssignmentChanged();
    this.invalidateQuote();
  }

  roomLineOccupancyChanged(line: NewReservationRoomLineInput): void {
    line.adults = Math.max(1, Number(line.adults || 1));
    line.children = Math.max(0, Number(line.children || 0));
    line.extraBedCount = Math.max(0, Number(line.extraBedCount || 0));
    line.extraBedRequired = line.extraBedCount > 0;
    this.request.adults = this.request.roomLines.reduce((sum, item) => sum + Math.max(1, Number(item.adults || 1)), 0);
    this.request.children = this.request.roomLines.reduce((sum, item) => sum + Math.max(0, Number(item.children || 0)), 0);
    this.syncRoomTotalsFromLines();
    this.invalidateQuote();
  }

  selectAvailability(result: AvailabilitySearchResult): void {
    this.clearMessages();
    const requestedRooms = this.request.roomLines.length
      ? 1
      : Math.max(1, Number(this.roomDraft.numberOfRooms || this.request.totalRooms || 1));
    const alreadySelected = this.request.roomLines
      .filter((line) => line.roomTypeId === result.roomTypeId && line.ratePlanId === result.ratePlanId)
      .reduce((sum, line) => sum + Number(line.numberOfRooms || 1), 0);

    if (alreadySelected + requestedRooms > Number(result.availableRooms || 0)) {
      this.setPageErrors(
        [
          this.t(
            'frontOffice.newReservation.selectedRoomsExceedAvailability',
            'Selected rooms exceed current availability for this room type and rate plan.'
          ),
        ],
        this.t('frontOffice.newReservation.roomSelectionNeedsAttention', 'Room selection needs attention')
      );
      return;
    }

    const extraBeds = Math.max(0, Number(this.roomDraft.extraBedCount || 0));
    const newLines = this.createPhysicalRoomLines(
      result.roomTypeId,
      result.ratePlanId,
      requestedRooms,
      this.request.roomLines.length ? 1 : Number(this.request.adults || 1),
      this.request.roomLines.length ? 0 : Number(this.request.children || 0),
      extraBeds,
      this.roomDraft.roomPreference || null,
    );

    this.roomDraft = {
      ...this.emptyRoomLine(),
      roomTypeId: result.roomTypeId,
      ratePlanId: result.ratePlanId,
      numberOfRooms: 1,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
      extraBedRequired: extraBeds > 0,
      extraBedCount: extraBeds,
      roomPreference: this.roomDraft.roomPreference || null,
    };
    this.request.roomLines = [...this.request.roomLines, ...newLines];
    this.reindexRoomLines();
    this.request.roomTypeId = result.roomTypeId;
    this.request.ratePlanId = result.ratePlanId;
    this.request.availabilityOptionId = result.optionId;
    this.syncRoomTotalsFromLines();
    this.invalidateQuote();
  }

  removeRoomLine(index: number): void {
    this.request.roomLines.splice(index, 1);
    this.reindexRoomLines();
    this.syncRoomTotalsFromLines();
    this.roomAssignmentChanged();
    this.invalidateQuote();
    if (!this.request.roomLines.length) {
      this.roomDraft = this.emptyRoomLine();
    }
  }

  calculateQuote(afterSuccess?: () => void): void {
    if (!this.validateRoomSelection()) {
      return;
    }

    this.syncRoomTotalsFromLines();
    const firstLine = this.request.roomLines[0];
    const payload: BookingQuoteRequest = {
      hotelId: this.request.hotelId,
      roomTypeId: firstLine?.roomTypeId || this.request.roomTypeId,
      ratePlanId: firstLine?.ratePlanId || this.request.ratePlanId,
      checkInDate: this.request.checkInDate,
      checkoutDate: this.request.checkoutDate,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
      rooms: this.totalSelectedRooms(),
      extraBeds: this.totalSelectedExtraBeds(),
      promoCode: this.request.promoCode || null,
      availabilityOptionId: this.request.availabilityOptionId || null,
      roomLines: this.normalizedRoomLines().map((line) => ({
        lineNumber: line.lineNumber,
        roomTypeId: line.roomTypeId,
        ratePlanId: line.ratePlanId,
        rooms: Number(line.numberOfRooms || 1),
        numberOfRooms: Number(line.numberOfRooms || 1),
        adults: Number(line.adults || 1),
        children: Number(line.children || 0),
        extraBeds: Number(line.extraBedCount || 0),
        availabilityOptionId: null,
      })),
    };

    const quoteRequestId = ++this.quoteRequestSequence;
    this.activeQuoteRequestId = quoteRequestId;
    this.isLoading = true;
    this.clearMessages();
    this.quoteApi.quote(payload).pipe(
      finalize(() => {
        if (quoteRequestId === this.activeQuoteRequestId) {
          this.activeQuoteRequestId = null;
          this.isLoading = false;
        }
      })
    ).subscribe({
      next: (quote) => {
        if (quoteRequestId !== this.quoteRequestSequence) {
          return;
        }
        this.clearRoomQuoteFeedback();
        this.quote = quote;
        this.request.quoteId = quote.quoteId;
        this.request.roomTypeId = firstLine?.roomTypeId || quote.roomTypeId;
        this.request.ratePlanId = firstLine?.ratePlanId || quote.ratePlanId;
        this.request.rooms = quote.rooms;
        this.request.totalRooms = quote.rooms;
        this.request.extraBeds = quote.extraBeds;
        this.request.currencyCode = quote.currencyCode || this.request.currencyCode || 'INR';
        this.request.payment.currencyCode = quote.currencyCode || this.request.payment.currencyCode || 'INR';
        this.paymentAmountChanged();
        afterSuccess?.();
      },
      error: (error) => {
        if (quoteRequestId !== this.quoteRequestSequence) {
          return;
        }
        const feedbackStep = this.activeStep === 4 ? 4 : 1;
        this.setRoomQuoteFeedback(
          this.quoteFeedbackMessages(error),
          feedbackStep,
          this.t('frontOffice.newReservation.quoteNeedsAttention', 'Unable to price this stay')
        );
        if (this.activeStep !== feedbackStep) {
          this.setActiveStep(feedbackStep);
        }
      },
    });
  }

  sameAsCustomer(targetGuest?: NewReservationGuestInput): void {
    this.clearValidationIssues(3);
    const guest = targetGuest || this.primaryGuest() || this.request.guests[0];
    if (!guest) {
      return;
    }

    guest.firstName = this.request.customer.firstName || '';
    guest.lastName = this.request.customer.lastName || null;
    guest.mobileNumber = this.request.customer.mobileNumber || null;
    guest.email = this.request.customer.email || null;
    guest.addressLine = this.request.customer.billingAddress || null;
    guest.isPrimaryGuest = true;
    this.setPrimaryGuest(this.request.guests.indexOf(guest));
  }

  addGuest(): void {
    this.clearValidationIssues(3);
    this.request.guests.push(this.emptyGuest(false));
  }

  removeGuest(index: number): void {
    this.clearValidationIssues(3);
    const wasPrimary = this.request.guests[index]?.isPrimaryGuest;
    this.request.guests.splice(index, 1);
    if (wasPrimary && this.request.guests.length) {
      this.request.guests[0].isPrimaryGuest = true;
    }
  }

  setPrimaryGuest(index: number): void {
    this.clearValidationIssues(3);
    if (index < 0) {
      return;
    }

    this.request.guests.forEach((guest, guestIndex) => {
      const primary = guestIndex === index;
      guest.isPrimaryGuest = primary;
      guest.isPrimary = primary;
      guest.isBooker = primary;
      guest.isPayer = primary;
    });
  }

  addDocument(guest: NewReservationGuestInput): void {
    this.clearValidationIssues(3);
    guest.documents ||= [];
    guest.documents.push({
      guestInputId: guest.guestInputId,
      documentTypeId: 0,
      documentNumber: '',
      expiryDate: null,
      fileUrl: null,
      fileName: null,
      isVerified: false,
    });
  }

  removeDocument(guest: NewReservationGuestInput, index: number): void {
    this.clearValidationIssues(3);
    guest.documents?.splice(index, 1);
  }

  documentFileChanged(event: Event, document: NewReservationGuestDocumentInput): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    document.fileName = file?.name || null;
    document.fileUrl = file?.name || null;
  }

  setPaymentOption(option: BookingPaymentOption): void {
    this.clearValidationIssues(5);
    this.request.paymentOption = option;
    this.request.payment ||= this.emptyPayment();

    if (option === 'PayNow') {
      this.request.payment.paymentMode = 'PaymentGateway';
      if (!Number(this.request.payment.paymentAmount || 0)) {
        this.request.payment.paymentAmount = this.quote?.advanceRequiredAmount || this.quote?.grandTotalAmount || 0;
      }
    } else if (option === 'CorporateCredit') {
      this.request.payment.paymentMode = 'CorporateCredit';
      this.request.payment.paymentAmount = 0;
    } else if (option === 'TravelAgentCredit') {
      this.request.payment.paymentMode = 'TravelAgentCredit';
      this.request.payment.paymentAmount = 0;
    } else {
      this.request.payment.paymentMode = 'PayAtHotel';
      if (option !== 'Hold') {
        this.request.holdExpiresOnUtc = null;
      } else if (!this.request.holdExpiresOnUtc) {
        this.request.holdExpiresOnUtc = this.defaultHoldExpiry();
      }
      this.request.payment.paymentAmount = 0;
    }

    this.paymentAmountChanged();
  }

  applyAdvanceAmount(): void {
    if (!this.quote) {
      return;
    }

    this.request.payment.paymentAmount = this.quote.advanceRequiredAmount || this.quote.grandTotalAmount || 0;
    this.request.payment.currencyCode = this.quote.currencyCode || 'INR';
    if (!this.request.payment.paymentMethodId && this.paymentMethods.length) {
      this.request.payment.paymentMethodId = this.paymentMethods[0].id;
    }
    if (this.request.paymentOption !== 'PayNow') {
      this.request.paymentOption = 'PayNow';
      this.request.payment.paymentMode = 'PaymentGateway';
    }
    this.paymentAmountChanged();
  }

  clearPayment(): void {
    this.request.payment = this.emptyPayment();
    this.request.paymentOption = 'PayAtHotel';
  }

  paymentAmountChanged(): void {
    this.clearValidationIssues(5);
    const amount = Number(this.request.payment?.paymentAmount || 0);
    const total = Number(this.quote?.grandTotalAmount || 0);

    if (amount <= 0) {
      this.request.payment.paymentStatus = 'Unpaid';
      return;
    }

    this.request.payment.paymentStatus = total > 0 && amount < total ? 'PartiallyPaid' : 'Paid';
  }

  prepareCheckInConfirm(): void {
    this.request.bookingAction = 'ConfirmAndCheckIn';
    this.roomAssignmentChanged();
    this.createReservationAction('ConfirmAndCheckIn');
  }

  createReservationAction(action: BookingAction): void {
    this.request.bookingAction = action;
    this.request.confirmBooking = action === 'ConfirmBooking' || action === 'ConfirmAndCheckIn';
    if (action === 'HoldBooking' && !this.request.holdExpiresOnUtc) {
      this.request.holdExpiresOnUtc = this.defaultHoldExpiry();
    }
    this.createReservation();
  }

  createReservation(): void {
    if (!this.validateAll()) {
      return;
    }

    const payload = this.normalizedRequest();
    this.isLoading = true;
    this.clearMessages();
    this.reservationApi.create(payload).pipe(
      finalize(() => {
        this.isLoading = false;
      })
    ).subscribe({
      next: (response) => {
        this.createdReservation = response;
        this.showSuccessToast(this.t(
          'frontOffice.newReservation.savedSuccessfully',
          'Reservation {bookingNumber} saved successfully.',
          { bookingNumber: response.bookingNumber || response.bookingId }
        ));
        this.draftApi.clear();
      },
      error: (error) => {
        this.setPageErrors(
          this.apiErrors(error, this.t('frontOffice.newReservation.saveFailed', 'Reservation could not be completed.')),
          this.t('frontOffice.newReservation.saveFailed', 'Reservation could not be completed.')
        );
      },
    });
  }

  exitReservation(): void {
    if (this.pageTransition === 'exit-back') {
      return;
    }

    this.pageTransition = 'exit-back';
    if (this.cancelNavigationTimer) {
      clearTimeout(this.cancelNavigationTimer);
    }

    this.cancelNavigationTimer = setTimeout(() => {
      this.cancelNavigationTimer = null;
      this.navigateToReturnTarget();
    }, RESERVATION_EXIT_ANIMATION_MS);
  }

  startNewReservation(): void {
    this.resetReservationState();
  }

  openBookingList(): void {
    void this.navigateToTarget(this.defaultBookingListTarget());
  }

  private resetReservationState(): void {
    const preservedHotelId = this.request.hotelId || this.hotels[0]?.id || '';

    if (this.cancelNavigationTimer) {
      clearTimeout(this.cancelNavigationTimer);
      this.cancelNavigationTimer = null;
    }

    this.pageTransition = null;
    this.request = {
      ...this.emptyRequest(),
      hotelId: preservedHotelId,
    };
    this.roomDraft = this.emptyRoomLine();
    this.availabilityResults = [];
    this.invalidateQuote();
    this.createdReservation = null;
    this.highestReachableStep = 0;
    this.setActiveStep(0);
    this.clearValidationIssues();
    this.clearMessages();
    this.bookingTypeChanged();
    this.registerShellFilters();
  }

  visiblePaymentOptions(): PaymentOptionUi[] {
    return this.paymentOptions.filter((option) => {
      if (option.value === 'CorporateCredit') {
        return this.isCorporateBooking();
      }
      if (option.value === 'TravelAgentCredit') {
        return this.isTravelAgentBooking() || this.isOtaBooking();
      }
      return true;
    });
  }

  filteredRatePlans(): RatePlanLookup[] {
    return this.ratePlans;
  }

  availableRoomsForAssignment(line?: NewReservationRoomLineInput): RoomMaster[] {
    const roomTypeId = line?.roomTypeId || this.request.roomLines[0]?.roomTypeId || this.roomDraft.roomTypeId;
    const selectedRoomIds = new Set(
      this.request.roomLines
        .filter((roomLine) => roomLine !== line)
        .map((roomLine) => roomLine.roomId)
        .filter(Boolean) as string[],
    );
    return this.rooms.filter(
      (room) =>
        (!roomTypeId || room.roomTypeId === roomTypeId) &&
        !selectedRoomIds.has(room.roomId) &&
        room.isAvailableForBooking &&
        room.occupancyStatus !== 'Occupied' &&
        room.operationalStatus !== 'Inactive',
    );
  }

  selectedRoom(line: NewReservationRoomLineInput): RoomMaster | undefined {
    return line.roomId ? this.rooms.find((room) => room.roomId === line.roomId) : undefined;
  }

  roomDisplayLabel(room: RoomMaster): string {
    return [
      room.roomNumber,
      room.roomTypeName,
      room.floorName || room.buildingName,
    ].filter(Boolean).join(' | ');
  }

  roomStatusBadges(line: NewReservationRoomLineInput): string[] {
    const room = this.selectedRoom(line);
    if (!room) {
      return [];
    }

    return [
      this.greenRoomStatusText(room.occupancyStatus, ['Vacant']),
      this.greenRoomStatusText(room.housekeepingStatus, ['Clean', 'Inspected']),
      this.greenRoomStatusText(room.operationalStatus, ['Active']),
    ].filter(Boolean);
  }

  roomStatusText(value: string | null | undefined): string {
    if (!value) {
      return '';
    }

    return value.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  private greenRoomStatusText(value: string | null | undefined, allowed: string[]): string {
    const status = this.roomStatusText(value);
    return allowed.includes(status) ? status : '';
  }

  roomAssignmentChanged(): void {
    this.clearValidationIssues(6);
    this.request.assignedRoomId = this.request.roomLines.find((line) => Boolean(line.roomId))?.roomId || null;
  }

  roomAssignmentRequired(): boolean {
    return this.request.bookingAction === 'ConfirmAndCheckIn' || this.request.bookingType === 'WalkIn';
  }

  selectedRoomCount(): number {
    return this.totalSelectedRooms();
  }

  isCorporateBooking(): boolean {
    return this.request.bookingType === 'Corporate';
  }

  isTravelAgentBooking(): boolean {
    return this.request.bookingType === 'TravelAgent';
  }

  isOtaBooking(): boolean {
    return this.request.bookingType === 'OTA' || this.isOtaSource();
  }

  showSourceReference(): boolean {
    return this.isOtaBooking() || this.isTravelAgentBooking() || this.request.bookingType === 'Phone';
  }

  isCorporateCustomerType(): boolean {
    const selected = this.customerTypes.find((type) => type.id === this.request.customer.customerTypeId);
    return selected?.customerTypeName?.toLowerCase().includes('corporate') ?? false;
  }

  selectedCorporateCustomer(): CorporateCustomer | undefined {
    return this.corporateCustomers.find((company) => company.id === this.request.corporateCustomerId);
  }

  selectedRoomLineTotal(index: number): number {
    const line = this.request.roomLines[index];
    if (!line || !this.quote) {
      return 0;
    }

    const quoteLine = this.selectedQuoteRoomLine(index);
    if (quoteLine) {
      return Number(quoteLine.lineTotalAmount || 0);
    }

    return this.request.roomLines.length <= 1 ? Number(this.quote.grandTotalAmount || 0) : 0;
  }

  hasSelectedRoomLineTotal(index: number): boolean {
    if (!this.quote || !this.request.roomLines[index]) {
      return false;
    }

    return Boolean(this.selectedQuoteRoomLine(index)) || this.request.roomLines.length <= 1;
  }

  roomLineTotalText(index: number): string {
    return this.hasSelectedRoomLineTotal(index)
      ? this.money(this.selectedRoomLineTotal(index), this.quote?.currencyCode)
      : this.t('frontOffice.newReservation.quotePendingShort', 'Not quoted');
  }

  roomLineLabel(line: NewReservationRoomLineInput, index: number): string {
    const roomType = this.roomTypeName(line.roomTypeId) || this.t('frontOffice.common.room', 'Room');
    return `${this.t('frontOffice.common.room', 'Room')} ${index + 1} - ${roomType}`;
  }

  quoteRoomLineLabel(lineIndex: number): string {
    const line = this.request.roomLines[lineIndex];
    return line ? this.roomLineLabel(line, lineIndex) : `${this.t('frontOffice.common.room', 'Room')} ${lineIndex + 1}`;
  }

  private selectedQuoteRoomLine(index: number): BookingQuoteRoomLineResponse | null {
    const quoteLines = this.quote?.roomLines || [];
    const requestLine = this.request.roomLines[index];
    if (!requestLine || !quoteLines.length) {
      return null;
    }

    return quoteLines.find((item) => Number(item.lineIndex) === index)
      || quoteLines.find((item) => Number(item.lineNumber) === Number(requestLine.lineNumber || index + 1))
      || (quoteLines.length === this.request.roomLines.length ? quoteLines[index] : null)
      || null;
  }

  hotelName(): string {
    return this.hotels.find((hotel) => hotel.id === this.request.hotelId)?.name || '';
  }

  bookingSourceName(): string {
    return this.selectedBookingSource()?.bookingSourceName || '';
  }

  roomTypeName(roomTypeId: string | null | undefined): string {
    return this.roomTypes.find((roomType) => roomType.id === roomTypeId)?.name || '';
  }

  ratePlanName(ratePlanId: string | null | undefined): string {
    return this.ratePlans.find((ratePlan) => ratePlan.id === ratePlanId)?.name || '';
  }

  selectedRoomTypeName(): string {
    const names = Array.from(new Set(this.request.roomLines.map((line) => this.roomTypeName(line.roomTypeId)).filter(Boolean)));
    if (names.length > 1) {
      return `${names[0]} + ${names.length - 1}`;
    }
    return names[0] || this.roomTypeName(this.roomDraft.roomTypeId);
  }

  selectedRatePlanName(): string {
    const names = Array.from(new Set(this.request.roomLines.map((line) => this.ratePlanName(line.ratePlanId)).filter(Boolean)));
    if (names.length > 1) {
      return `${names[0]} + ${names.length - 1}`;
    }
    return names[0] || this.ratePlanName(this.roomDraft.ratePlanId);
  }

  selectedPaymentMethodName(): string {
    return this.paymentMethods.find((method) => method.id === this.request.payment.paymentMethodId)?.paymentMethodName || '';
  }

  customerName(): string {
    const parts = [this.request.customer.firstName, this.request.customer.lastName].filter(Boolean);
    return parts.join(' ') || this.request.customer.companyName || '';
  }

  primaryGuestName(): string {
    const guest = this.primaryGuest();
    if (!guest) {
      return '';
    }
    return [guest.firstName, guest.lastName].filter(Boolean).join(' ');
  }

  documentCount(): number {
    return this.request.guests.reduce((sum, guest) => sum + (guest.documents?.length || 0), 0);
  }

  totalGuests(): number {
    return Number(this.request.adults || 0) + Number(this.request.children || 0) + Number(this.request.infants || 0);
  }

  nights(): number {
    if (!this.request.checkInDate || !this.request.checkoutDate) {
      return 0;
    }

    const start = new Date(this.request.checkInDate);
    const end = new Date(this.request.checkoutDate);
    const diff = Math.round((end.getTime() - start.getTime()) / 86_400_000);
    return diff > 0 ? diff : 0;
  }

  paidAmount(): number {
    return Number(this.request.payment?.paymentAmount || 0);
  }

  balanceAmount(): number {
    return Math.max(0, Number(this.quote?.grandTotalAmount || 0) - this.paidAmount());
  }

  toggleSummaryDrawer(): void {
    this.summaryDrawerOpen = !this.summaryDrawerOpen;
  }

  closeSummaryDrawer(): void {
    this.summaryDrawerOpen = false;
  }

  bookingSummarySubtitle(): string {
    const bookingNumber = this.createdReservation?.bookingNumber || this.t('frontOffice.common.notAssigned', 'Not assigned');
    return `${this.statusLabel()} | ${bookingNumber}`;
  }

  quoteExtraCharges(quote: BookingQuoteResponse | null | undefined): number {
    if (!quote) {
      return 0;
    }

    return Number(quote.extraAdultAmount || 0) + Number(quote.extraChildAmount || 0) + Number(quote.extraBedAmount || 0);
  }

  discountText(value: number | null | undefined, currency = 'INR'): string {
    const amount = Number(value || 0);
    return amount > 0 ? `-${this.money(amount, currency)}` : this.money(0, currency);
  }

  quotePromoCode(quote: BookingQuoteResponse | null | undefined): string {
    return quote?.promo?.code || '';
  }

  quoteLineOccupancyText(line: BookingQuoteRoomLineResponse): string {
    const parts = [
      this.quantityLabel(line.adults, 'frontOffice.common.adultLower', 'adult', 'frontOffice.common.adultsLower', 'adults'),
      this.quantityLabel(line.children, 'frontOffice.common.childLower', 'child', 'frontOffice.common.childrenLower', 'children'),
      this.quantityLabel(line.extraBeds, 'frontOffice.common.extraBedLower', 'extra bed', 'frontOffice.common.extraBedsLower', 'extra beds'),
    ];

    if (Number(line.rooms || line.numberOfRooms || 1) > 1) {
      parts.unshift(this.quantityLabel(line.rooms || line.numberOfRooms, 'frontOffice.common.roomLower', 'room', 'frontOffice.common.roomsLower', 'rooms'));
    }

    return parts.join(', ');
  }

  nightlyBreakdownLabel(count: number): string {
    return this.quantityLabel(count, 'frontOffice.common.stayedNight', 'stayed night', 'frontOffice.common.stayedNights', 'stayed nights');
  }

  statusLabel(): string {
    if (this.createdReservation?.bookingStatus) {
      return this.statusText(this.createdReservation.bookingStatus);
    }

    if (this.request.bookingAction === 'HoldBooking' || this.request.paymentOption === 'Hold') {
      return this.statusText('Hold');
    }

    if (this.request.bookingAction === 'ConfirmAndCheckIn') {
      return this.statusText('CheckedIn');
    }

    if (this.request.confirmBooking || this.request.bookingAction === 'ConfirmBooking') {
      return this.statusText('Confirmed');
    }

    return this.statusText('Draft');
  }

  stepLabel(step: ReservationStep): string {
    return this.t(`frontOffice.newReservation.step.${enumKey(step)}`, step);
  }

  private reservationStepStatus(index: number): MetroProgressStepStatus {
    if (this.stepValidationIssues(index).length > 0) {
      return 'error';
    }
    if (index < this.activeStep) {
      return 'complete';
    }
    if (index === this.activeStep) {
      return 'current';
    }
    return this.canOpenReservationStep(index) ? 'upcoming' : 'blocked';
  }

  private isReservationStepDisabled(index: number): boolean {
    return this.isLoading || !this.canOpenReservationStep(index);
  }

  private canOpenReservationStep(index: number): boolean {
    return index >= 0 && index < this.steps.length && (index <= this.highestReachableStep || index <= this.activeStep + 1);
  }

  bookingTypeLabel(value: BookingType, fallback: string): string {
    return this.t(`frontOffice.bookingType.${enumKey(value)}`, fallback);
  }

  paymentOptionLabel(value: BookingPaymentOption, fallback: string): string {
    return this.t(`frontOffice.paymentOption.${enumKey(value)}`, fallback);
  }

  paymentOptionHint(value: BookingPaymentOption, fallback: string): string {
    return this.t(`frontOffice.paymentOption.${enumKey(value)}.hint`, fallback);
  }

  paymentModeText(value: BookingPaymentMode | string | null | undefined): string {
    if (!value) {
      return '--';
    }
    return this.t(`frontOffice.paymentMode.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  paymentStatusText(value: string | null | undefined): string {
    if (!value) {
      return '--';
    }
    return this.t(`status.payment.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  statusText(value: string | null | undefined): string {
    if (!value) {
      return '--';
    }
    return this.t(`status.booking.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  booleanText(value: boolean): string {
    return value ? this.t('common.yes', 'Yes') : this.t('common.no', 'No');
  }

  t(key: string, fallback: string, params?: Record<string, string | number>): string {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private quantityLabel(
    value: number | null | undefined,
    singularKey: string,
    singularFallback: string,
    pluralKey: string,
    pluralFallback: string,
  ): string {
    const count = Number(value || 0);
    const label = count === 1
      ? this.t(singularKey, singularFallback)
      : this.t(pluralKey, pluralFallback);
    return `${count} ${label}`;
  }

  guestAge(guest: NewReservationGuestInput): number | string {
    if (!guest.dateOfBirth) {
      return '--';
    }

    const dob = new Date(guest.dateOfBirth);
    const now = new Date();
    let age = now.getFullYear() - dob.getFullYear();
    const monthDiff = now.getMonth() - dob.getMonth();
    if (monthDiff < 0 || (monthDiff === 0 && now.getDate() < dob.getDate())) {
      age--;
    }
    return age >= 0 ? age : '--';
  }

  money(value: number | null | undefined, currency = 'INR'): string {
    return new Intl.NumberFormat('en-IN', {
      style: 'currency',
      currency: currency || 'INR',
      maximumFractionDigits: 2,
    }).format(Number(value || 0));
  }

  private loadLookups(hotelId?: string, hotelScopedOnly = false): void {
    this.isLoading = true;
    const hotelScoped: Record<string, Observable<unknown>> = {
      roomTypes: this.safe(this.rateInventoryApi.listRoomTypeLookups(hotelId), [] as RoomTypeLookup[]),
      ratePlans: this.safe(this.rateInventoryApi.listRatePlanLookups(hotelId), [] as RatePlanLookup[]),
      travelAgents: hotelId
        ? this.safe(
            this.sourceChannelApi.listTravelAgents(hotelId, { page: 1, size: 100, status: 'Active', sort: 'agentName:asc' }).pipe(map((page) => page.items)),
            [] as TravelAgent[],
          )
        : of([] as TravelAgent[]),
      rooms: hotelId
        ? this.safe(
            this.roomApi
              .listRooms(hotelId, { page: 1, size: 250, isAvailableForBooking: true, sort: 'roomNumber:asc' })
              .pipe(map((page) => page.items)),
            [] as RoomMaster[],
          )
        : of([] as RoomMaster[]),
    };

    const baseLookups: Record<string, Observable<unknown>> = hotelScopedOnly
      ? {}
      : {
          hotels: this.safe(this.rateInventoryApi.listHotels(), [] as HotelLookup[]),
          bookingSources: this.safe(
            this.sourceChannelApi
              .listBookingSources({ page: 1, size: 100, status: 'Active', sort: 'displayOrder:asc' })
              .pipe(map((page) => page.items)),
            [] as BookingSource[],
          ),
          customerTypes: this.safe(
            this.guestCustomerApi.listCustomerTypes({ page: 1, size: 100, status: 'Active' }).pipe(map((page) => page.items)),
            [] as CustomerType[],
          ),
          guestTypes: this.safe(
            this.guestCustomerApi.listGuestTypes({ page: 1, size: 100, status: 'Active' }).pipe(map((page) => page.items)),
            [] as GuestType[],
          ),
          guestCategories: this.safe(
            this.guestCustomerApi.listGuestCategories({ page: 1, size: 100, status: 'Active' }).pipe(map((page) => page.items)),
            [] as GuestCategory[],
          ),
          documentTypes: this.safe(
            this.guestCustomerApi.listDocumentTypes({ page: 1, size: 100, status: 'Active' }).pipe(map((page) => page.items)),
            [] as DocumentType[],
          ),
          corporateCustomers: this.safe(
            this.guestCustomerApi
              .listCorporateCustomers({ hotelId: hotelId || undefined, page: 1, size: 100, status: 'Active' })
              .pipe(map((page) => page.items)),
            [] as CorporateCustomer[],
          ),
          paymentMethods: this.safe(
            this.billingApi
              .listPaymentMethods({ page: 1, size: 100, status: 'Active', sort: 'displayOrder:asc' })
              .pipe(map((page) => page.items)),
            [] as PaymentMethodMaster[],
          ),
        };

    forkJoin({ ...baseLookups, ...hotelScoped }).pipe(
      finalize(() => {
        this.isLoading = false;
      })
    ).subscribe({
      next: (lookups: Record<string, unknown>) => {
        if ('hotels' in lookups) {
          this.hotels = lookups['hotels'] as HotelLookup[];
          if (!this.request.hotelId && this.hotels.length) {
            this.request.hotelId = this.hotels[0].id;
            this.loadLookups(this.request.hotelId, true);
          }
        }
        if ('bookingSources' in lookups) {
          this.bookingSources = lookups['bookingSources'] as BookingSource[];
        }
        if ('customerTypes' in lookups) {
          this.customerTypes = lookups['customerTypes'] as CustomerType[];
        }
        if ('guestTypes' in lookups) {
          this.guestTypes = lookups['guestTypes'] as GuestType[];
          this.ensureGuestTypeDefaults();
        }
        if ('guestCategories' in lookups) {
          this.guestCategories = lookups['guestCategories'] as GuestCategory[];
        }
        if ('documentTypes' in lookups) {
          this.documentTypes = lookups['documentTypes'] as DocumentType[];
        }
        if ('corporateCustomers' in lookups) {
          this.corporateCustomers = lookups['corporateCustomers'] as CorporateCustomer[];
        }
        if ('paymentMethods' in lookups) {
          this.paymentMethods = lookups['paymentMethods'] as PaymentMethodMaster[];
        }
        this.roomTypes = lookups['roomTypes'] as RoomTypeLookup[];
        this.ratePlans = lookups['ratePlans'] as RatePlanLookup[];
        this.travelAgents = lookups['travelAgents'] as TravelAgent[];
        this.rooms = lookups['rooms'] as RoomMaster[];

        this.bookingTypeChanged();
        this.registerShellFilters();
      },
    });
  }

  private safe<T>(source: Observable<T>, fallback: T): Observable<T> {
    return source.pipe(catchError(() => of(fallback)));
  }

  private issue(step: number, key: string, message: string, targetName?: string): ValidationIssue {
    return { step, key, message, targetName };
  }

  private validateStep(step: number): boolean {
    this.clearMessages();
    let valid = true;

    if (step === 0) {
      valid = this.validateStayDetails();
    } else if (step === 1) {
      valid = this.validateRoomSelection();
    } else if (step === 2) {
      valid = this.validateCustomer();
    } else if (step === 3) {
      valid = this.validateGuests();
    } else if (step === 4) {
      valid = this.validatePriceSummary();
    } else if (step === 5) {
      valid = this.validatePayment();
    } else {
      valid = this.validateReviewAndConfirm();
    }

    if (!valid) {
      this.focusFirstValidationIssue(step);
    }

    return valid;
  }

  private validateAll(): boolean {
    this.clearMessages();
    const stepResults = [
      this.validateStayDetails(false),
      this.validateRoomSelection(false),
      this.validateCustomer(false),
      this.validateGuests(false),
      this.validatePriceSummary(false),
      this.validatePayment(false),
      this.validateReviewAndConfirm(false),
    ];
    const valid = stepResults.every(Boolean);

    if (!valid) {
      const firstInvalidStep = stepResults.findIndex(result => !result);
      if (firstInvalidStep >= 0 && firstInvalidStep !== this.activeStep) {
        this.setActiveStep(firstInvalidStep);
      }
      this.focusFirstValidationIssue(firstInvalidStep >= 0 ? firstInvalidStep : this.activeStep);
      return false;
    }

    return true;
  }

  private validateStayDetails(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const issues: ValidationIssue[] = [];

    if (!this.request.hotelId) {
      issues.push(this.issue(0, 'stay.hotelId', this.t('validation.hotelRequiredShell', 'Hotel is required. Select it from the top Filter.')));
    }
    if (!this.request.bookingType) {
      issues.push(this.issue(0, 'stay.bookingType', this.t('validation.bookingTypeRequired', 'Booking type is required.'), 'bookingType'));
    }
    if (!this.request.bookingSourceId) {
      issues.push(this.issue(0, 'stay.bookingSourceId', this.t('validation.bookingSourceRequired', 'Booking source is required.'), 'bookingSourceId'));
    }
    if (!this.request.checkInDate) {
      issues.push(this.issue(0, 'stay.checkInDate', this.t('validation.checkInRequired', 'Check-in date is required.'), 'checkInDate'));
    }
    if (!this.request.checkoutDate) {
      issues.push(this.issue(0, 'stay.checkoutDate', this.t('validation.checkoutRequired', 'Checkout date is required.'), 'checkoutDate'));
    }
    if (this.request.checkInDate && this.request.checkoutDate && this.nights() <= 0) {
      issues.push(this.issue(0, 'stay.dateRange', this.t('validation.checkoutAfterCheckin', 'Checkout date must be greater than check-in date.'), 'checkoutDate'));
    }
    if (Number(this.request.adults || 0) < 1) {
      issues.push(this.issue(0, 'stay.adults', this.t('validation.adultsAtLeastOne', 'Adults must be at least 1.'), 'adults'));
    }
    if (Number(this.request.children || 0) < 0) {
      issues.push(this.issue(0, 'stay.children', this.t('validation.childrenNotNegative', 'Children cannot be negative.'), 'children'));
    }
    if (Number(this.request.infants || 0) < 0) {
      issues.push(this.issue(0, 'stay.infants', this.t('validation.infantsNotNegative', 'Infants cannot be negative.'), 'infants'));
    }
    if (Number(this.request.totalRooms || 0) < 1) {
      issues.push(this.issue(0, 'stay.totalRooms', this.t('validation.roomsAtLeastOne', 'Number of rooms must be at least 1.'), 'totalRooms'));
    }
    if (Number(this.request.adults || 0) < Number(this.request.totalRooms || 0)) {
      issues.push(this.issue(0, 'stay.adultsVsRooms', this.t('validation.adultsAtLeastRooms', 'Adults must be at least the selected room count.'), 'adults'));
    }
    if (this.isCorporateBooking() && !this.request.corporateCustomerId) {
      issues.push(this.issue(0, 'stay.corporateCustomerId', this.t('validation.corporateCustomerRequired', 'Corporate customer is required for corporate bookings.'), 'corporateCustomerId'));
    }
    if ((this.isTravelAgentBooking() || this.isOtaBooking()) && !this.request.travelAgentId) {
      issues.push(this.issue(0, 'stay.travelAgentId', this.t('validation.travelAgentRequired', 'Travel agent / OTA partner is required.'), 'travelAgentId'));
    }
    if (this.isOtaBooking() && !this.request.sourceReferenceNumber) {
      issues.push(this.issue(0, 'stay.sourceReferenceNumber', this.t('validation.otaReferenceRequired', 'OTA booking reference is required.'), 'sourceReferenceNumber'));
    }

    return this.setStepValidationIssues(0, issues);
  }

  private validateRoomSelection(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const issues: ValidationIssue[] = [];

    if (!this.request.roomLines.length && this.roomDraft.roomTypeId && this.roomDraft.ratePlanId) {
      this.request.roomLines = this.createPhysicalRoomLines(
        this.roomDraft.roomTypeId,
        this.roomDraft.ratePlanId,
        Number(this.roomDraft.numberOfRooms || this.request.totalRooms || 1),
        Number(this.request.adults || 1),
        Number(this.request.children || 0),
        Number(this.roomDraft.extraBedCount || 0),
        this.roomDraft.roomPreference || null,
      );
      this.reindexRoomLines();
      this.request.roomTypeId = this.roomDraft.roomTypeId;
      this.request.ratePlanId = this.roomDraft.ratePlanId;
      this.syncRoomTotalsFromLines();
    }

    if (!this.request.roomLines.length) {
      issues.push(this.issue(1, 'roomSelection.roomLines', this.t('validation.roomLineRequired', 'At least one room line is required.'), 'roomTypeId'));
    }

    const roomLineAdults = this.request.roomLines.reduce((sum, line) => sum + Number(line.adults || 0), 0);
    const roomLineChildren = this.request.roomLines.reduce((sum, line) => sum + Number(line.children || 0), 0);
    const roomLineExtraBeds = this.totalSelectedExtraBeds();
    if (this.request.roomLines.length && roomLineAdults !== Number(this.request.adults || 0)) {
      issues.push(this.issue(1, 'roomSelection.adultsTotal', this.t('validation.roomLineAdultsMustMatchBooking', 'Room-line adults must match the booking adult count.')));
    }
    if (this.request.roomLines.length && roomLineChildren !== Number(this.request.children || 0)) {
      issues.push(this.issue(1, 'roomSelection.childrenTotal', this.t('validation.roomLineChildrenMustMatchBooking', 'Room-line children must match the booking child count.')));
    }
    if (this.request.roomLines.length && roomLineExtraBeds !== Number(this.request.extraBeds || 0)) {
      issues.push(this.issue(1, 'roomSelection.extraBedsTotal', this.t('validation.roomLineExtraBedsMustMatchBooking', 'Room-line extra beds must match the booking extra bed count.')));
    }

    this.request.roomLines.forEach((line, index) => {
      if (!line.roomTypeId) {
        issues.push(this.issue(1, `roomSelection.line.${index}.roomTypeId`, this.t('validation.roomTypeRequiredForLine', 'Room type is required for room line {line}.', { line: index + 1 })));
      }
      if (!line.ratePlanId) {
        issues.push(this.issue(1, `roomSelection.line.${index}.ratePlanId`, this.t('validation.ratePlanRequiredForLine', 'Rate plan is required for room line {line}.', { line: index + 1 })));
      }
      if (Number(line.numberOfRooms || 0) < 1) {
        issues.push(this.issue(1, `roomSelection.line.${index}.numberOfRooms`, this.t('validation.roomsAtLeastOneForLine', 'Rooms must be at least 1 for room line {line}.', { line: index + 1 })));
      }
      if (Number(line.adults || 0) < 1) {
        issues.push(this.issue(1, `roomSelection.line.${index}.adults`, this.t('validation.adultsAtLeastOneForLine', 'Adults must be at least 1 for room line {line}.', { line: index + 1 })));
      }
    });

    if (this.duplicateAssignedRoomIds().length) {
      issues.push(this.issue(1, 'roomSelection.duplicateRoomIds', this.t('validation.duplicatePhysicalRooms', 'Each selected room must use a different physical room assignment.')));
    }

    return this.setStepValidationIssues(1, issues);
  }

  private validateCustomer(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const issues: ValidationIssue[] = [];

    if (!this.request.customer.customerTypeId) {
      issues.push(this.issue(2, 'customer.customerTypeId', this.t('validation.customerTypeRequired', 'Customer type is required.'), 'customerTypeId'));
    }
    if (!this.request.customer.firstName && !this.request.customer.companyName) {
      issues.push(this.issue(2, 'customer.name', this.t('validation.customerNameRequired', 'Customer first name or company name is required.'), 'customerFirstName'));
    }
    if (!this.request.customer.mobileNumber) {
      issues.push(this.issue(2, 'customer.mobileNumber', this.t('validation.customerMobileRequired', 'Customer mobile number is required.'), 'customerMobileNumber'));
    }
    if (this.request.bookingType === 'Online' && !this.request.customer.email) {
      issues.push(this.issue(2, 'customer.email', this.t('validation.onlineEmailRequired', 'Email is required for website / online bookings.'), 'customerEmail'));
    }
    if ((this.isCorporateBooking() || this.isCorporateCustomerType()) && !this.request.customer.companyName) {
      issues.push(this.issue(2, 'customer.companyName', this.t('validation.companyNameRequired', 'Company name is required for corporate customer bookings.'), 'customerCompanyName'));
    }

    return this.setStepValidationIssues(2, issues);
  }

  private validateGuests(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const issues: ValidationIssue[] = [];
    const primaryGuests = this.request.guests.filter((guest) => guest.isPrimaryGuest);

    if (!primaryGuests.length) {
      issues.push(this.issue(3, 'guests.primaryRequired', this.t('validation.primaryGuestRequired', 'At least one primary guest is required.')));
    }
    if (primaryGuests.length > 1) {
      issues.push(this.issue(3, 'guests.primaryUnique', this.t('validation.onlyOnePrimaryGuest', 'Only one primary guest is allowed.')));
    }

    const primary = primaryGuests[0];
    if (primary) {
      const primaryIndex = this.request.guests.indexOf(primary);
      if (!primary.guestTypeId) {
        issues.push(this.issue(3, 'guests.primary.guestTypeId', this.t('validation.primaryGuestTypeRequired', 'Primary guest type is required.'), `guestTypeId${primaryIndex}`));
      }
      if (!primary.firstName) {
        issues.push(this.issue(3, 'guests.primary.firstName', this.t('validation.primaryGuestFirstNameRequired', 'Primary guest first name is required.'), `guestFirstName${primaryIndex}`));
      }
      if (!primary.mobileNumber) {
        issues.push(this.issue(3, 'guests.primary.mobileNumber', this.t('validation.primaryGuestMobileRequired', 'Primary guest mobile number is required.'), `guestMobileNumber${primaryIndex}`));
      }
      if (primary.dateOfBirth && this.guestAge(primary) !== '--' && Number(this.guestAge(primary)) < 18) {
        issues.push(this.issue(3, 'guests.primary.dateOfBirth', this.t('validation.primaryGuestAdultRequired', 'Primary guest must be an adult.'), `guestDateOfBirth${primaryIndex}`));
      }
    }

    this.request.guests.forEach((guest, guestIndex) => {
      guest.documents?.forEach((document, documentIndex) => {
        const hasAnyValue = Boolean(document.documentTypeId || document.documentNumber || document.fileName);
        if (hasAnyValue && !document.documentTypeId) {
          issues.push(this.issue(3, `guests.${guestIndex}.documents.${documentIndex}.type`, this.t('validation.documentTypeRequiredForGuest', 'Document type is required for guest {guest}, document {document}.', { guest: guestIndex + 1, document: documentIndex + 1 }), `documentTypeId${guestIndex}-${documentIndex}`));
        }
        if (hasAnyValue && !document.documentNumber) {
          issues.push(this.issue(3, `guests.${guestIndex}.documents.${documentIndex}.number`, this.t('validation.documentNumberRequiredForGuest', 'Document number is required for guest {guest}, document {document}.', { guest: guestIndex + 1, document: documentIndex + 1 }), `documentNumber${guestIndex}-${documentIndex}`));
        }
      });
    });

    return this.setStepValidationIssues(3, issues);
  }

  private validatePriceSummary(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }

    const issues: ValidationIssue[] = [];
    if (!this.quote) {
      issues.push(this.issue(4, 'priceSummary.quote', this.t('frontOffice.newReservation.calculatePriceBeforeContinuing', 'Calculate price before continuing.')));
    }

    return this.setStepValidationIssues(4, issues);
  }

  private validatePayment(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const issues: ValidationIssue[] = [];
    const amount = Number(this.request.payment.paymentAmount || 0);
    const total = Number(this.quote?.grandTotalAmount || 0);
    const method = this.paymentMethods.find((paymentMethod) => paymentMethod.id === this.request.payment.paymentMethodId);
    const confirming = this.request.bookingAction === 'ConfirmBooking' || this.request.bookingAction === 'ConfirmAndCheckIn';

    if (!this.request.paymentOption) {
      issues.push(this.issue(5, 'payment.paymentOption', this.t('validation.paymentOptionRequired', 'Payment option is required.')));
    }
    if (amount < 0) {
      issues.push(this.issue(5, 'payment.paymentAmount', this.t('validation.paymentAmountNotNegative', 'Payment amount cannot be negative.'), 'paymentAmount'));
    }
    if (amount > 0 && !this.request.payment.paymentMethodId) {
      issues.push(this.issue(5, 'payment.paymentMethodId', this.t('validation.paymentMethodRequiredWhenCollecting', 'Payment method is required when collecting payment.'), 'paymentMethodId'));
    }
    if (total > 0 && amount > total) {
      issues.push(this.issue(5, 'payment.paymentAmount.exceedsTotal', this.t('validation.paymentAmountCannotExceedTotal', 'Payment amount cannot exceed grand total.'), 'paymentAmount'));
    }
    if (amount > 0 && method?.requiresReferenceNumber && !this.request.payment.transactionReference) {
      issues.push(this.issue(5, 'payment.transactionReference', this.t('validation.transactionReferenceRequired', 'Transaction reference is required for the selected payment method.'), 'transactionReference'));
    }
    if (confirming && Number(this.quote?.advanceRequiredAmount || 0) > 0 && amount < Number(this.quote?.advanceRequiredAmount || 0)) {
      issues.push(this.issue(
        5,
        'payment.advanceRequired',
        this.t(
          'validation.advancePaymentRequired',
          'Advance payment of {amount} is required before confirming.',
          { amount: this.money(this.quote?.advanceRequiredAmount, this.quote?.currencyCode) }
        ),
        'paymentAmount'
      ));
    }

    return this.setStepValidationIssues(5, issues);
  }

  private validateReviewAndConfirm(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }

    const issues: ValidationIssue[] = [];
    if (this.request.bookingAction === 'ConfirmAndCheckIn' && !this.allRoomLinesAssigned()) {
      this.request.roomLines.forEach((line, index) => {
        if (!line.roomId) {
          issues.push(this.issue(
            6,
            `review.roomAssignment.${index}`,
            this.t('frontOffice.newReservation.selectPhysicalRoomsBeforeCheckIn', 'Select a physical room for every selected room before Confirm & Check-in.'),
            `assignedRoomId${index}`
          ));
        }
      });
    }

    return this.setStepValidationIssues(6, issues);
  }

  private normalizedRequest(): NewReservationRequest {
    this.paymentAmountChanged();
    const roomLines = this.normalizedRoomLines();
    const totalRooms = roomLines.reduce((sum, line) => sum + Number(line.numberOfRooms || 1), 0) || Number(this.request.totalRooms || 1);
    const extraBeds = roomLines.reduce((sum, line) => sum + Number(line.extraBedCount || 0), 0);
    const firstLine = roomLines[0];
    const assignedRoomId = roomLines.find((line) => Boolean(line.roomId))?.roomId || this.request.assignedRoomId || null;

    return {
      ...this.request,
      hotelId: this.request.hotelId,
      bookingSourceId: Number(this.request.bookingSourceId),
      corporateCustomerId: this.request.corporateCustomerId || null,
      travelAgentId: this.request.travelAgentId || null,
      sourceReferenceNumber: this.request.sourceReferenceNumber || null,
      roomTypeId: firstLine?.roomTypeId || this.request.roomTypeId,
      ratePlanId: firstLine?.ratePlanId || this.request.ratePlanId,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
      infants: Number(this.request.infants || 0),
      rooms: totalRooms,
      totalRooms,
      extraBeds,
      promoCode: this.request.promoCode || null,
      expectedArrivalTime: this.request.expectedArrivalTime || null,
      specialRequest: this.request.specialRequest || null,
      assignedRoomId,
      roomLines,
      customer: {
        ...this.request.customer,
        customerTypeId: Number(this.request.customer.customerTypeId),
        firstName: this.request.customer.firstName || this.request.customer.companyName || '',
        lastName: this.request.customer.lastName || null,
        companyName: this.request.customer.companyName || null,
        email: this.request.customer.email || null,
        taxRegistrationNumber: this.request.customer.taxRegistrationNumber || null,
        billingName: this.request.customer.billingName || null,
        billingAddress: this.request.customer.billingAddress || null,
      },
      guests: this.request.guests.map((guest) => ({
        ...guest,
        guestTypeId: Number(guest.guestTypeId),
        guestCategoryId: guest.guestCategoryId ? Number(guest.guestCategoryId) : null,
        lastName: guest.lastName || null,
        gender: guest.gender || null,
        dateOfBirth: guest.dateOfBirth || null,
        mobileNumber: guest.mobileNumber || null,
        email: guest.email || null,
        nationality: guest.nationality || null,
        addressLine: guest.addressLine || null,
        city: guest.city || null,
        state: guest.state || null,
        country: guest.country || null,
        postalCode: guest.postalCode || null,
        preferences: guest.preferences || null,
        remarks: guest.remarks || null,
        documents: (guest.documents || [])
          .filter((document) => document.documentTypeId || document.documentNumber)
          .map((document) => ({
            ...document,
            documentTypeId: Number(document.documentTypeId || 0),
            documentNumber: document.documentNumber || '',
            expiryDate: document.expiryDate || null,
            fileUrl: document.fileUrl || null,
            fileName: document.fileName || null,
          })),
      })),
      payment: {
        ...this.request.payment,
        paymentMethodId: this.request.payment.paymentMethodId ? Number(this.request.payment.paymentMethodId) : null,
        paymentAmount: Number(this.request.payment.paymentAmount || 0),
        currencyCode: this.request.payment.currencyCode || this.quote?.currencyCode || 'INR',
        transactionReference: this.request.payment.transactionReference || null,
        gatewayTransactionId: this.request.payment.gatewayTransactionId || null,
        receiptNumber: this.request.payment.receiptNumber || null,
        remarks: this.request.payment.remarks || null,
      },
    };
  }

  private createPhysicalRoomLines(
    roomTypeId: string,
    ratePlanId: string,
    roomCount: number,
    adults: number,
    children: number,
    extraBeds: number,
    roomPreference: string | null = null,
  ): NewReservationRoomLineInput[] {
    const count = Math.max(1, Math.floor(Number(roomCount || 1)));
    const adultCounts = this.distributeCount(Number(adults || 1), count, 1);
    const childCounts = this.distributeCount(Number(children || 0), count, 0);
    const extraBedCounts = this.distributeCount(Number(extraBeds || 0), count, 0);

    return Array.from({ length: count }, (_, index) => ({
      ...this.emptyRoomLine(),
      lineNumber: index + 1,
      roomTypeId,
      ratePlanId,
      numberOfRooms: 1,
      adults: adultCounts[index],
      children: childCounts[index],
      extraBedRequired: extraBedCounts[index] > 0,
      extraBedCount: extraBedCounts[index],
      roomPreference,
    }));
  }

  private distributeCount(total: number, buckets: number, minimumPerBucket: number): number[] {
    const safeBuckets = Math.max(1, Math.floor(Number(buckets || 1)));
    const minimum = Math.max(0, Math.floor(Number(minimumPerBucket || 0)));
    const safeTotal = Math.max(0, Math.floor(Number(total || 0)));
    const values = Array<number>(safeBuckets).fill(minimum);
    let remaining = Math.max(0, safeTotal - minimum * safeBuckets);

    if (minimum > 0 && safeTotal < minimum * safeBuckets) {
      return values;
    }

    for (let index = 0; remaining > 0; index = (index + 1) % safeBuckets) {
      values[index] += 1;
      remaining -= 1;
    }

    return values;
  }

  private reindexRoomLines(): void {
    this.request.roomLines = this.request.roomLines.map((line, index) => ({
      ...line,
      lineNumber: index + 1,
      numberOfRooms: Math.max(1, Number(line.numberOfRooms || 1)),
    }));
  }

  private syncRoomTotalsFromLines(): void {
    const totalRooms = this.totalSelectedRooms();
    if (totalRooms <= 0) {
      return;
    }

    const firstLine = this.request.roomLines[0];
    this.request.rooms = totalRooms;
    this.request.totalRooms = totalRooms;
    this.request.extraBeds = this.totalSelectedExtraBeds();
    this.request.roomTypeId = firstLine?.roomTypeId || this.request.roomTypeId;
    this.request.ratePlanId = firstLine?.ratePlanId || this.request.ratePlanId;
  }

  private totalSelectedRooms(): number {
    return this.request.roomLines.reduce((sum, line) => sum + Math.max(1, Number(line.numberOfRooms || 1)), 0);
  }

  private totalSelectedExtraBeds(): number {
    return this.request.roomLines.reduce((sum, line) => sum + Math.max(0, Number(line.extraBedCount || 0)), 0);
  }

  private allRoomLinesAssigned(): boolean {
    return this.request.roomLines.length > 0
      && this.request.roomLines.every((line) => Math.max(1, Number(line.numberOfRooms || 1)) === 1 && Boolean(line.roomId))
      && this.duplicateAssignedRoomIds().length === 0;
  }

  private duplicateAssignedRoomIds(): string[] {
    const seen = new Set<string>();
    const duplicates = new Set<string>();
    this.request.roomLines
      .map((line) => line.roomId)
      .filter(Boolean)
      .forEach((roomId) => {
        const id = roomId as string;
        if (seen.has(id)) {
          duplicates.add(id);
        }
        seen.add(id);
      });

    return Array.from(duplicates);
  }

  private normalizedRoomLines(): NewReservationRoomLineInput[] {
    return this.request.roomLines.map((line, index) => ({
      ...line,
      lineNumber: index + 1,
      roomId: line.roomId || null,
      numberOfRooms: Math.max(1, Number(line.numberOfRooms || 1)),
      adults: Math.max(1, Number(line.adults || 1)),
      children: Math.max(0, Number(line.children || 0)),
      extraBedRequired: Boolean(line.extraBedRequired || Number(line.extraBedCount || 0) > 0),
      extraBedCount: Math.max(0, Number(line.extraBedCount || 0)),
      roomPreference: line.roomPreference || null,
    }));
  }

  private primaryGuest(): NewReservationGuestInput | undefined {
    return this.request.guests.find((guest) => guest.isPrimaryGuest);
  }

  private selectedBookingSource(): BookingSource | undefined {
    return this.bookingSources.find((source) => source.id === Number(this.request.bookingSourceId));
  }

  private isOtaSource(): boolean {
    const source = this.selectedBookingSource();
    const text = `${source?.bookingSourceName || ''} ${source?.sourceType || ''}`.toLowerCase();
    return text.includes('ota') || text.includes('online travel');
  }

  private selectBookingSourceByName(matches: string[]): void {
    const source = this.bookingSources.find((bookingSource) => {
      const text = `${bookingSource.bookingSourceName} ${bookingSource.bookingSourceCode} ${bookingSource.sourceType}`.toLowerCase();
      return matches.some((match) => text.includes(match));
    });

    if (source) {
      this.request.bookingSourceId = source.id;
    }
  }

  private selectCustomerTypeByName(matches: string[]): void {
    const customerType = this.customerTypes.find((type) => {
      const text = `${type.customerTypeName} ${type.customerTypeCode}`.toLowerCase();
      return matches.some((match) => text.includes(match));
    });

    if (customerType) {
      this.request.customer.customerTypeId = customerType.id;
    }
  }

  private ensureGuestTypeDefaults(): void {
    const defaultType = this.guestTypes.find((type) => `${type.guestTypeName} ${type.guestTypeCode}`.toLowerCase().includes('adult'));
    if (!defaultType) {
      return;
    }

    this.request.guests.forEach((guest) => {
      guest.guestTypeId ||= defaultType.id;
    });
  }

  private apiErrors(error: unknown, fallback: string): string[] {
    const response = error as {
      error?: {
        message?: string;
        title?: string;
        detail?: string;
        errors?: Record<string, string[] | string>;
      };
    };
    const body = response.error;
    const messages: string[] = [];

    if (body?.errors) {
      Object.values(body.errors).forEach((value) => {
        if (Array.isArray(value)) {
          messages.push(...value);
        } else if (value) {
          messages.push(value);
        }
      });
    }

    if (body?.message) {
      messages.push(body.message);
    }
    if (body?.detail) {
      messages.push(body.detail);
    }
    if (body?.title && !messages.length) {
      messages.push(body.title);
    }

    return messages.length ? messages : [fallback];
  }

  private quoteFeedbackMessages(error: unknown): string[] {
    const fallback = this.t('frontOffice.newReservation.quoteNeedsAttention', 'Unable to price this stay');
    const uniqueMessages = Array.from(new Set(
      this.apiErrors(error, fallback)
        .map((message) => message.trim())
        .filter(Boolean)
    ));
    const specificMessages = uniqueMessages.filter((message) => !this.isGenericQuoteMessage(message));
    return specificMessages.length ? specificMessages : uniqueMessages;
  }

  private isGenericQuoteMessage(message: string): boolean {
    const text = message.trim().toLowerCase();
    return [
      'booking quote request is invalid',
      'price quote failed',
      'unable to price this stay',
      'action could not be completed',
      'one or more validation errors occurred',
    ].some((pattern) => text.includes(pattern));
  }

  private setPageErrors(messages: string[], title?: string): void {
    this.clearPageErrorTimer();
    this.errors = messages;
    this.errorBannerTitle = title || this.t('frontOffice.newReservation.actionFailed', 'Action could not be completed');
    if (messages.length) {
      this.pageErrorTimer = setTimeout(() => {
        this.pageErrorTimer = null;
        this.dismissPageErrors();
      }, PAGE_ERROR_AUTO_DISMISS_MS);
    }
  }

  private dismissPageErrors(): void {
    this.errors = [];
    this.errorBannerTitle = null;
  }

  private setRoomQuoteFeedback(messages: string[], step: number, title?: string): void {
    this.clearRoomQuoteFeedbackTimer();
    this.roomQuoteErrors = messages;
    this.roomQuoteTitle = title || this.t('frontOffice.newReservation.quoteNeedsAttention', 'Unable to price this stay');
    this.roomQuoteStep = messages.length ? step : null;
    if (messages.length) {
      this.roomQuoteFeedbackTimer = setTimeout(() => {
        this.roomQuoteFeedbackTimer = null;
        this.clearRoomQuoteFeedback();
      }, QUOTE_FEEDBACK_AUTO_DISMISS_MS);
    }
  }

  private clearRoomQuoteFeedback(): void {
    this.clearRoomQuoteFeedbackTimer();
    this.roomQuoteErrors = [];
    this.roomQuoteTitle = null;
    this.roomQuoteStep = null;
  }

  private showSuccessToast(message: string): void {
    this.clearSuccessToastTimer();
    this.successMessage = message;
    this.successToastTimer = setTimeout(() => {
      this.successToastTimer = null;
      this.successMessage = null;
    }, SUCCESS_TOAST_AUTO_DISMISS_MS);
  }

  private setStepValidationIssues(step: number, issues: ValidationIssue[]): boolean {
    this.validationIssues = [
      ...this.validationIssues.filter(issue => issue.step !== step),
      ...issues,
    ];
    if (issues.length) {
      this.showValidationFeedback(step);
    } else if (this.validationFeedbackStep === step) {
      this.hideValidationFeedback(true);
    }
    return !issues.length;
  }

  clearValidationIssues(step?: number): void {
    if (step === undefined) {
      this.validationIssues = [];
      this.hideValidationFeedback(true);
      return;
    }

    this.validationIssues = this.validationIssues.filter(issue => issue.step !== step);
    if (this.validationFeedbackStep === step) {
      this.hideValidationFeedback(true);
    }
  }

  private scrollValidationSummaryIntoView(): void {
    queueMicrotask(() => {
      const main = this.elementRef.nativeElement.querySelector('.reservation-main') as HTMLElement | null;
      main?.scrollTo({ top: 0, behavior: 'smooth' });
    });
  }

  private clearPageErrorTimer(): void {
    if (this.pageErrorTimer) {
      clearTimeout(this.pageErrorTimer);
      this.pageErrorTimer = null;
    }
  }

  private showValidationFeedback(step: number): void {
    this.clearValidationFeedbackTimers();
    this.validationFeedbackStep = step;
    this.validationFeedbackState = 'visible';
    this.validationFeedbackDurationMs = this.validationFeedbackTimeout(step);
    this.validationFeedbackTimer = setTimeout(() => {
      this.hideValidationFeedback();
    }, this.validationFeedbackDurationMs);
  }

  private hideValidationFeedback(immediate = false): void {
    this.clearValidationFeedbackAutoTimer();
    if (immediate) {
      this.clearValidationFeedbackHideTimer();
      this.validationFeedbackState = 'hidden';
      this.validationFeedbackStep = null;
      return;
    }

    if (this.validationFeedbackState === 'hidden' || this.validationFeedbackState === 'closing') {
      return;
    }

    this.validationFeedbackState = 'closing';
    this.validationFeedbackHideTimer = setTimeout(() => {
      this.validationFeedbackHideTimer = null;
      this.validationFeedbackState = 'hidden';
      this.validationFeedbackStep = null;
    }, 220);
  }

  private clearValidationFeedbackTimers(): void {
    this.clearValidationFeedbackAutoTimer();
    this.clearValidationFeedbackHideTimer();
  }

  private clearValidationFeedbackAutoTimer(): void {
    if (this.validationFeedbackTimer) {
      clearTimeout(this.validationFeedbackTimer);
      this.validationFeedbackTimer = null;
    }
  }

  private clearValidationFeedbackHideTimer(): void {
    if (this.validationFeedbackHideTimer) {
      clearTimeout(this.validationFeedbackHideTimer);
      this.validationFeedbackHideTimer = null;
    }
  }

  private clearRoomQuoteFeedbackTimer(): void {
    if (this.roomQuoteFeedbackTimer) {
      clearTimeout(this.roomQuoteFeedbackTimer);
      this.roomQuoteFeedbackTimer = null;
    }
  }

  private clearSuccessToastTimer(): void {
    if (this.successToastTimer) {
      clearTimeout(this.successToastTimer);
      this.successToastTimer = null;
    }
  }

  private validationFeedbackTimeout(step: number): number {
    const count = this.stepValidationIssues(step).length;
    return Math.min(7000, VALIDATION_FEEDBACK_AUTO_DISMISS_MS + Math.max(0, count - 1) * 700);
  }

  private focusFirstValidationIssue(step: number): void {
    const issue = this.stepValidationIssues(step).find(entry => Boolean(entry.targetName));
    if (issue) {
      this.focusValidationIssue(issue);
      return;
    }

    this.scrollValidationSummaryIntoView();
  }

  private clearMessages(): void {
    this.clearPageErrorTimer();
    this.dismissPageErrors();
    this.clearRoomQuoteFeedback();
    this.dismissSuccessToast();
  }

  private invalidateQuote(): void {
    this.clearRoomQuoteFeedback();
    this.quote = null;
    this.request.quoteId = null;
    this.quoteRequestSequence++;
    if (this.activeQuoteRequestId !== null) {
      this.activeQuoteRequestId = null;
      this.isLoading = false;
    }
  }

  private defaultHoldExpiry(): string {
    const expiry = new Date();
    expiry.setHours(expiry.getHours() + 2);
    return expiry.toISOString().slice(0, 16);
  }

  private emptyRequest(): ReservationFormRequest {
    return {
      hotelId: '',
      quoteId: null,
      availabilityOptionId: null,
      bookingType: 'Phone',
      bookingSourceId: 2,
      corporateCustomerId: null,
      travelAgentId: null,
      sourceReferenceNumber: null,
      roomTypeId: '',
      ratePlanId: '',
      checkInDate: todayIso(),
      checkoutDate: tomorrowIso(),
      adults: 1,
      children: 0,
      infants: 0,
      rooms: 1,
      totalRooms: 1,
      extraBeds: 0,
      currencyCode: 'INR',
      promoCode: null,
      expectedArrivalTime: null,
      specialRequest: null,
      specialRequests: null,
      customer: this.emptyCustomer(),
      roomLines: [],
      guests: [this.emptyGuest(true)],
      paymentOption: 'PayAtHotel',
      payment: this.emptyPayment(),
      confirmBooking: false,
      bookingAction: 'SaveDraft',
      holdExpiresOnUtc: null,
      assignedRoomId: null,
      sendEmail: true,
      sendSms: false,
      sendWhatsApp: false,
    };
  }

  private emptyCustomer(): NewReservationCustomerInput {
    return {
      customerTypeId: 0,
      customerCode: null,
      firstName: '',
      lastName: null,
      companyName: null,
      mobileNumber: '',
      email: null,
      taxRegistrationNumber: null,
      billingName: null,
      billingAddress: null,
      isVip: false,
    };
  }

  private emptyRoomLine(): NewReservationRoomLineInput {
    return {
      lineNumber: 1,
      roomTypeId: '',
      ratePlanId: '',
      numberOfRooms: 1,
      adults: 1,
      children: 0,
      extraBedRequired: false,
      extraBedCount: 0,
      roomPreference: null,
    };
  }

  private emptyGuest(primary: boolean): NewReservationGuestInput {
    return {
      guestInputId: primary ? 1 : Date.now(),
      guestTypeId: 0,
      guestCategoryId: null,
      roomLineIndex: 0,
      roomLineNumber: 1,
      isPrimary: primary,
      isPrimaryGuest: primary,
      isBooker: primary,
      isPayer: primary,
      firstName: '',
      lastName: null,
      gender: null,
      dateOfBirth: null,
      mobileNumber: null,
      email: null,
      nationality: 'Indian',
      addressLine: null,
      city: null,
      state: null,
      country: 'India',
      postalCode: null,
      isVip: false,
      preferences: null,
      remarks: null,
      identityVerified: false,
      documents: [],
    };
  }

  private withGuestDefaults(guest: Partial<NewReservationGuestInput>): NewReservationGuestInput {
    return {
      ...this.emptyGuest(false),
      ...guest,
      documents: guest.documents || [],
    };
  }

  private emptyPayment(): NewReservationPaymentInput {
    return {
      paymentMethodId: null,
      amount: 0,
      paymentType: 'Advance',
      paymentDirection: 'In',
      paymentAmount: 0,
      currencyCode: 'INR',
      transactionReference: null,
      gatewayTransactionId: null,
      receiptNumber: null,
      paymentMode: 'PayAtHotel',
      paymentStatus: 'Unpaid',
      remarks: null,
    };
  }
}
