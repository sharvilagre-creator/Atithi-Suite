import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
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

const RESERVATION_EXIT_ANIMATION_MS = 280;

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
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, CommonDrawerComponent],
  template: `
    <section
      class="reservation-page"
      [class.reservation-page--enter-forward]="pageTransition === 'enter-forward'"
      [class.reservation-page--exit-back]="pageTransition === 'exit-back'"
    >
      <section
        class="reservation-command-ribbon"
        [class.reservation-command-ribbon--collapsed]="ribbonCollapsed"
        aria-label="New reservation commands"
      >
        <section class="reservation-ribbon-inner">
          <section class="reservation-ribbon-group">
            @if (createdReservation) {
              <button type="button" class="reservation-ribbon-command" (click)="startNewReservation()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/add%281%29.svg" alt="" /></span>
                <span class="reservation-ribbon-label">New Reservation</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="openBookingList()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/open.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Booking List</span>
              </button>
            } @else {
              <button type="button" class="reservation-ribbon-command" (click)="createReservationAction('SaveDraft')" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/save.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Save Draft</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="cancelReservation()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/delete.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Cancel Draft</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="openBookingList()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/close.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Exit</span>
              </button>
            }
            <span class="reservation-ribbon-group-title">Booking</span>
          </section>

          @if (!createdReservation && activeStep === 0) {
            <section class="reservation-ribbon-group">
              <button type="button" class="reservation-ribbon-command reservation-ribbon-command-wide" (click)="searchAvailability()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/filter.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Search Availability</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="toggleSummaryDrawer()">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/reports-dashboard.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Summary</span>
              </button>
              <span class="reservation-ribbon-group-title">Stay Details</span>
            </section>
          }

          @if (!createdReservation && activeStep === 1) {
            <section class="reservation-ribbon-group">
              <button type="button" class="reservation-ribbon-command" (click)="searchAvailability()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/form-refresh.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Re-search</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="addRoomFromDraft()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/add%281%29.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Add Room</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="calculateQuote()" [disabled]="!request.roomLines.length || isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/submit.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Get Quote</span>
              </button>
              <span class="reservation-ribbon-group-title">Room Selection</span>
            </section>
          }

          @if (!createdReservation && activeStep === 2) {
            <section class="reservation-ribbon-group">
              <button type="button" class="reservation-ribbon-command reservation-ribbon-command-wide" (click)="sameAsCustomer()" [disabled]="!request.customer || isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/get-group.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Copy to Guest</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="toggleSummaryDrawer()">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/users.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Summary</span>
              </button>
              <span class="reservation-ribbon-group-title">Customer</span>
            </section>
          }

          @if (!createdReservation && activeStep === 3) {
            <section class="reservation-ribbon-group">
              <button type="button" class="reservation-ribbon-command" (click)="addGuest()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/users.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Add Guest</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="sameAsCustomer()" [disabled]="!request.customer || isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/get-group.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Copy Primary</span>
              </button>
              <span class="reservation-ribbon-group-title">Guests</span>
            </section>
          }

          @if (!createdReservation && activeStep === 4) {
            <section class="reservation-ribbon-group">
              <button type="button" class="reservation-ribbon-command reservation-ribbon-command-wide" (click)="calculateQuote()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/form-refresh.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Recalculate Price</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="calculateQuote()" [disabled]="!request.promoCode || isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/submit.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Apply Promo</span>
              </button>
              <span class="reservation-ribbon-group-title">Price</span>
            </section>
          }

          @if (!createdReservation && activeStep === 5) {
            <section class="reservation-ribbon-group">
              <button type="button" class="reservation-ribbon-command reservation-ribbon-command-wide" (click)="applyAdvanceAmount()" [disabled]="!quote || isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/cb-check.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Add Advance</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="clearPayment()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/close-thick.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Clear Payment</span>
              </button>
              <span class="reservation-ribbon-group-title">Payment</span>
            </section>
          }

          @if (!createdReservation && activeStep === steps.length - 1) {
            <section class="reservation-ribbon-group">
              <button type="button" class="reservation-ribbon-command" (click)="createReservationAction('HoldBooking')" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/due-date.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Hold Booking</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="createReservationAction('ConfirmBooking')" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/submit.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Confirm</span>
              </button>
              <button type="button" class="reservation-ribbon-command reservation-ribbon-command-wide" (click)="prepareCheckInConfirm()" [disabled]="isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/checkin.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Confirm & Check-in</span>
              </button>
              <span class="reservation-ribbon-group-title">Finalize</span>
            </section>
          }

          @if (!createdReservation) {
            <section class="reservation-ribbon-group">
              <button type="button" class="reservation-ribbon-command" (click)="previousStep()" [disabled]="activeStep === 0 || isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/open.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Previous</span>
              </button>
              <button type="button" class="reservation-ribbon-command" (click)="nextStep()" [disabled]="activeStep >= steps.length - 1 || isLoading">
                <span class="reservation-ribbon-icon"><img src="assets/hotelerp/shell%20tabs%20icon/export.svg" alt="" /></span>
                <span class="reservation-ribbon-label">Next</span>
              </button>
              <span class="reservation-ribbon-group-title">Navigation</span>
            </section>
          }
        </section>

        <button
          type="button"
          class="reservation-ribbon-collapse"
          [class.reservation-ribbon-collapse--collapsed]="ribbonCollapsed"
          [attr.aria-expanded]="!ribbonCollapsed"
          [attr.aria-label]="ribbonCollapsed ? 'Expand ribbon' : 'Collapse ribbon'"
          (click)="toggleRibbon()"
        >
          <span aria-hidden="true"></span>
        </button>
      </section>

      @if (errors.length) {
        <div class="alert error-alert">
          <strong>{{ t('frontOffice.newReservation.actionFailed', 'Reservation action failed') }}</strong>
          <ul>
            @for (error of errors; track error) {
              <li>{{ error }}</li>
            }
          </ul>
        </div>
      }

      @if (successMessage) {
        <div class="alert success-alert">
          <strong>{{ successMessage }}</strong>
        </div>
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
                    <label>
                      <span>{{ t('frontOffice.common.bookingType', 'Booking Type') }} <b class="required-mark">*</b></span>
                      <select name="bookingType" [(ngModel)]="request.bookingType" (ngModelChange)="bookingTypeChanged()">
                        @for (type of bookingTypes; track type.value) {
                          <option [ngValue]="type.value">{{ bookingTypeLabel(type.value, type.label) }}</option>
                        }
                      </select>
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.bookingSource', 'Booking Source') }} <b class="required-mark">*</b></span>
                      <select name="bookingSourceId" [(ngModel)]="request.bookingSourceId" (ngModelChange)="bookingSourceChanged()">
                        <option [ngValue]="0">{{ t('frontOffice.common.selectSource', 'Select source') }}</option>
                        @for (source of bookingSources; track source.id) {
                          <option [ngValue]="source.id">{{ source.bookingSourceName }}</option>
                        }
                      </select>
                    </label>
                  </div>

                  <div class="form-grid three conditional-grid">
                    @if (isCorporateBooking()) {
                      <label>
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
                      </label>
                    }

                    @if (isTravelAgentBooking() || isOtaBooking()) {
                      <label>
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
                      </label>
                    }

                    @if (showSourceReference()) {
                      <label>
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
                    <label>
                      <span>{{ t('frontOffice.common.checkIn', 'Check-in') }} <b class="required-mark">*</b></span>
                      <input name="checkInDate" type="date" [(ngModel)]="request.checkInDate" (ngModelChange)="datesChanged()" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.checkout', 'Checkout') }} <b class="required-mark">*</b></span>
                      <input name="checkoutDate" type="date" [(ngModel)]="request.checkoutDate" (ngModelChange)="datesChanged()" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.nights', 'Nights') }}</span>
                      <input [value]="nights()" readonly />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.totalRooms', 'Total Rooms') }} <b class="required-mark">*</b></span>
                      <input name="totalRooms" type="number" min="1" [(ngModel)]="request.totalRooms" (ngModelChange)="syncRoomLine()" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.adults', 'Adults') }} <b class="required-mark">*</b></span>
                      <input name="adults" type="number" min="1" [(ngModel)]="request.adults" (ngModelChange)="syncRoomLine()" />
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
                        (ngModelChange)="roomDraftChanged()"
                      >
                        <option value="">{{ t('frontOffice.common.selectRoomType', 'Select room type') }}</option>
                        @for (roomType of roomTypes; track roomType.id) {
                          <option [ngValue]="roomType.id">{{ roomType.name }}</option>
                        }
                      </select>
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.ratePlan', 'Rate Plan') }} <b class="required-mark">*</b></span>
                      <select name="ratePlanId" [(ngModel)]="roomDraft.ratePlanId" (ngModelChange)="roomDraftChanged()">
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
                    <button
                      type="button"
                      class="secondary-btn small"
                      (click)="addRoomFromDraft()"
                      [disabled]="!roomDraft.roomTypeId || !roomDraft.ratePlanId || isLoading"
                    >
                      {{ t('frontOffice.newReservation.addAnotherRoom', 'Add Another Room') }}
                    </button>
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
                                  (blur)="calculateQuote()"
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
                                  (blur)="calculateQuote()"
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
                                  (blur)="calculateQuote()"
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
                                (blur)="calculateQuote()"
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
                                (blur)="calculateQuote()"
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
                                (blur)="calculateQuote()"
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
                    <label>
                      <span>{{ t('frontOffice.common.customerType', 'Customer Type') }} <b class="required-mark">*</b></span>
                      <select name="customerTypeId" [(ngModel)]="request.customer.customerTypeId">
                        <option [ngValue]="0">{{ t('frontOffice.common.selectCustomerType', 'Select customer type') }}</option>
                        @for (type of customerTypes; track type.id) {
                          <option [ngValue]="type.id">{{ type.customerTypeName }}</option>
                        }
                      </select>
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
                    <label>
                      <span>{{ t('frontOffice.common.firstName', 'First Name') }} <b class="required-mark">*</b></span>
                      <input name="customerFirstName" [(ngModel)]="request.customer.firstName" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.lastName', 'Last Name') }}</span>
                      <input name="customerLastName" [(ngModel)]="request.customer.lastName" />
                    </label>

                    @if (isCorporateBooking() || isCorporateCustomerType()) {
                      <label>
                        <span>{{ t('frontOffice.common.companyName', 'Company Name') }} <b class="required-mark">*</b></span>
                        <input name="customerCompanyName" [(ngModel)]="request.customer.companyName" />
                      </label>
                    }

                    <label>
                      <span>{{ t('frontOffice.common.mobileNumber', 'Mobile Number') }} <b class="required-mark">*</b></span>
                      <input name="customerMobileNumber" [(ngModel)]="request.customer.mobileNumber" />
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.email', 'Email') }}</span>
                      <input name="customerEmail" type="email" [(ngModel)]="request.customer.email" />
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
                      <label>
                        <span>{{ t('frontOffice.common.guestType', 'Guest Type') }} <b class="required-mark">*</b></span>
                        <select [name]="'guestTypeId' + index" [(ngModel)]="guest.guestTypeId">
                          <option [ngValue]="0">{{ t('frontOffice.common.selectType', 'Select type') }}</option>
                          @for (type of guestTypes; track type.id) {
                            <option [ngValue]="type.id">{{ type.guestTypeName }}</option>
                          }
                        </select>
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

                      <label>
                        <span>{{ t('frontOffice.common.firstName', 'First Name') }} <b class="required-mark">*</b></span>
                        <input [name]="'guestFirstName' + index" [(ngModel)]="guest.firstName" />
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

                      <label>
                        <span>{{ t('frontOffice.common.dateOfBirth', 'Date of Birth') }}</span>
                        <input [name]="'guestDateOfBirth' + index" type="date" [(ngModel)]="guest.dateOfBirth" />
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.age', 'Age') }}</span>
                        <input [value]="guestAge(guest)" readonly />
                      </label>

                      <label>
                        <span>{{ t('frontOffice.common.mobileNumber', 'Mobile Number') }}</span>
                        <input [name]="'guestMobileNumber' + index" [(ngModel)]="guest.mobileNumber" />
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
                            <label>
                              <span>{{ t('frontOffice.common.documentType', 'Document Type') }}</span>
                              <select
                                [name]="'documentTypeId' + index + '-' + docIndex"
                                [(ngModel)]="document.documentTypeId"
                              >
                                <option [ngValue]="0">{{ t('frontOffice.common.selectDocument', 'Select document') }}</option>
                                @for (type of documentTypes; track type.id) {
                                  <option [ngValue]="type.id">{{ type.documentTypeName }}</option>
                                }
                              </select>
                            </label>

                            <label>
                              <span>{{ t('frontOffice.common.documentNumber', 'Document Number') }}</span>
                              <input
                                [name]="'documentNumber' + index + '-' + docIndex"
                                [(ngModel)]="document.documentNumber"
                              />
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

                <div class="payment-options">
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

                <div class="form-group-block">
                  <h3>{{ t('frontOffice.newReservation.paymentDetails', 'Payment Details') }}</h3>
                  <div class="form-grid three">
                    <label>
                      <span>{{ t('frontOffice.common.paymentMethod', 'Payment Method') }}</span>
                      <select name="paymentMethodId" [(ngModel)]="request.payment.paymentMethodId">
                        <option [ngValue]="null">{{ t('frontOffice.common.selectMethod', 'Select method') }}</option>
                        @for (method of paymentMethods; track method.id) {
                          <option [ngValue]="method.id">{{ method.paymentMethodName }}</option>
                        }
                      </select>
                    </label>

                    <label>
                      <span>{{ t('frontOffice.common.paymentAmount', 'Payment Amount') }}</span>
                      <input
                        name="paymentAmount"
                        type="number"
                        min="0"
                        [(ngModel)]="request.payment.paymentAmount"
                        (ngModelChange)="paymentAmountChanged()"
                      />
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

                    <label>
                      <span>{{ t('frontOffice.common.transactionReference', 'Transaction Reference') }}</span>
                      <input name="transactionReference" [(ngModel)]="request.payment.transactionReference" />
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
                        <label>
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
        display: grid;
        grid-template-areas:
          "ribbon"
          "messages"
          "workspace";
        grid-template-rows: auto auto minmax(0, 1fr);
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
        border-bottom: 1px solid #aab1b5;
        background: #fff;
        box-shadow: 0 2px 4px rgba(0, 0, 0, 0.18);
        transition: flex-basis 140ms ease, height 140ms ease, min-height 140ms ease;
      }

      .reservation-ribbon-inner {
        display: flex;
        height: 100%;
        min-width: 0;
      }

      .reservation-ribbon-group {
        position: relative;
        display: flex;
        min-width: 70px;
        height: 100%;
        gap: 5px;
        padding: 6px 5px 18px;
        border-right: 1px solid #c9c9c9;
        background: #fff;
      }

      .reservation-ribbon-group-title {
        position: absolute;
        right: 0;
        bottom: 5px;
        left: 0;
        color: #005a7f;
        font-size: 11px;
        font-weight: 700;
        line-height: 1;
        text-align: center;
      }

      .reservation-ribbon-command {
        display: flex;
        width: 50px;
        height: 72px;
        flex-direction: column;
        align-items: center;
        justify-content: flex-start;
        padding: 2px 0 0;
        border: 1px solid transparent;
        background: #fff;
        color: #000;
        cursor: pointer;
        text-align: center;
      }

      .reservation-ribbon-command-wide {
        width: 60px;
      }

      .reservation-ribbon-command:hover:not(:disabled),
      .reservation-ribbon-command:focus-visible {
        border-color: #9cc5dc;
        background: #e8f4fb;
        outline: none;
      }

      .reservation-ribbon-command:disabled {
        cursor: default;
        opacity: 0.62;
      }

      .reservation-ribbon-icon {
        position: relative;
        display: grid;
        place-items: center;
        width: 34px;
        height: 34px;
        margin-bottom: 4px;
        border: 1px solid #b8d6e5;
        border-radius: 3px;
        background: linear-gradient(180deg, #ffffff 0%, #f5fbfd 45%, #e6f5fb 100%);
        box-shadow: inset 0 1px 0 #fff, 0 1px 1px rgba(0, 0, 0, 0.08);
      }

      .reservation-ribbon-icon img {
        position: relative;
        z-index: 1;
        width: 27px;
        height: 27px;
        display: block;
      }

      .reservation-ribbon-label {
        display: block;
        width: 100%;
        height: 29px;
        overflow: hidden;
        color: #000;
        font-size: 9px;
        font-weight: 700;
        line-height: 14px;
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
        height: 52px;
        min-height: 52px;
        flex-basis: 52px;
        border-bottom: 1px solid #aab1b5;
        box-shadow: none;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-inner {
        height: 100%;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-group {
        min-width: auto;
        height: 51px;
        align-items: center;
        gap: 4px;
        padding: 5px 6px;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-command {
        width: 44px;
        height: 42px;
        justify-content: center;
        padding: 0;
        overflow: visible;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-icon {
        margin: 0;
        transform: scale(0.88);
        transform-origin: center;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-collapse {
        top: 0;
        bottom: auto;
        height: 51px;
        border-left: 1px solid #c9c9c9;
        background: #f7f7f7;
      }

      .reservation-ribbon-collapse:hover,
      .reservation-ribbon-collapse:focus-visible {
        background: #edf5f9;
        outline: 2px solid #0097c9;
        outline-offset: -2px;
      }

      .reservation-command-ribbon--collapsed .reservation-ribbon-label,
      .reservation-command-ribbon--collapsed .reservation-ribbon-group-title {
        display: none;
      }

      .reservation-ribbon-command:disabled .reservation-ribbon-icon {
        border-color: #d5dde1;
        background: linear-gradient(180deg, #ffffff 0%, #f5f7f8 100%);
        filter: saturate(0.28);
      }

      .reservation-ribbon-command:not(:disabled):hover .reservation-ribbon-icon,
      .reservation-ribbon-command:focus-visible .reservation-ribbon-icon {
        border-color: #6eb5d8;
        background: linear-gradient(180deg, #ffffff 0%, #eaf7fc 100%);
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

      .alert {
        grid-area: messages;
        margin: 0 18px 12px;
        padding: 14px 16px;
        border: 1px solid;
        background: #fff;
      }

      .error-alert {
        border-color: #d6a0a0;
        color: #842029;
        background: #fff4f4;
      }

      .success-alert {
        border-color: #8bbf99;
        color: #174b25;
        background: #eefaf1;
      }

      .alert ul {
        margin: 8px 0 0;
        padding-left: 18px;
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

      .primary-btn {
        background: #0b3a66;
        color: #fff;
        border-bottom: 3px solid #c48a2c;
      }

      .primary-btn.alt {
        background: #174f3a;
      }

      .secondary-btn {
        background: #e8edf3;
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

        .section-heading,
        .guest-block-header {
          align-items: stretch;
          flex-direction: column;
        }

        .button-row,
        .notification-row,
        .room-selection-actions {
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
  ribbonCollapsed = false;
  isLoading = false;
  errors: string[] = [];
  successMessage: string | null = null;
  summaryDrawerOpen = false;
  pageTransition: ReservationPageTransition = null;
  private cancelNavigationTimer: ReturnType<typeof setTimeout> | null = null;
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
  }

  private registerShellTabs(): void {
    this.shellTabStrip.setTabs(this.steps.map((step, index) => ({
      id: `new-reservation-step-${index}`,
      label: this.stepLabel(step),
      active: this.activeStep === index,
      select: () => this.goToStep(index),
    })));
  }

  private setActiveStep(index: number): void {
    this.activeStep = index;
    this.registerShellTabs();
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
    if (this.isOtaSource()) {
      this.request.bookingType = 'OTA';
      this.selectCustomerTypeByName(['ota', 'individual']);
    }
  }

  selectedCorporateChanged(): void {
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
  }

  datesChanged(): void {
    this.invalidateQuote();
    this.availabilityResults = [];
  }

  roomDraftChanged(): void {
    if (!this.request.roomLines.length) {
      this.request.roomTypeId = this.roomDraft.roomTypeId || '';
      this.request.ratePlanId = this.roomDraft.ratePlanId || '';
    }
    this.request.extraBeds = Number(this.roomDraft.extraBedCount || 0);
    this.syncRoomLine();
    this.invalidateQuote();
  }

  syncRoomLine(): void {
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
          this.errors = [this.t('frontOffice.newReservation.noAvailabilityMatched', 'No available room type and rate plan matched this stay.')];
        }
      },
      error: (error) => {
        this.errors = this.apiErrors(error, this.t('frontOffice.availability.searchFailed', 'Availability search failed.'));
      },
    });
  }

  addRoomFromDraft(): void {
    this.clearMessages();
    if (!this.roomDraft.roomTypeId || !this.roomDraft.ratePlanId) {
      this.errors = [this.t('validation.roomTypeAndRateRequired', 'Select a room type and rate plan before adding a room.')];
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
    this.calculateQuote();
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
      this.errors = [
        this.t(
          'frontOffice.newReservation.selectedRoomsExceedAvailability',
          'Selected rooms exceed current availability for this room type and rate plan.'
        ),
      ];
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
    this.calculateQuote();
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
        this.errors = this.apiErrors(error, this.t('frontOffice.newReservation.priceQuoteFailed', 'Price quote failed.'));
      },
    });
  }

  sameAsCustomer(targetGuest?: NewReservationGuestInput): void {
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
    this.request.guests.push(this.emptyGuest(false));
  }

  removeGuest(index: number): void {
    const wasPrimary = this.request.guests[index]?.isPrimaryGuest;
    this.request.guests.splice(index, 1);
    if (wasPrimary && this.request.guests.length) {
      this.request.guests[0].isPrimaryGuest = true;
    }
  }

  setPrimaryGuest(index: number): void {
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
    guest.documents?.splice(index, 1);
  }

  documentFileChanged(event: Event, document: NewReservationGuestDocumentInput): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    document.fileName = file?.name || null;
    document.fileUrl = file?.name || null;
  }

  setPaymentOption(option: BookingPaymentOption): void {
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
    if (!this.allRoomLinesAssigned()) {
      this.errors = [this.t('frontOffice.newReservation.selectPhysicalRoomsBeforeCheckIn', 'Select a physical room for every selected room before Confirm & Check-in.')];
      return;
    }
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
        this.successMessage = this.t(
          'frontOffice.newReservation.savedSuccessfully',
          'Reservation {bookingNumber} saved successfully.',
          { bookingNumber: response.bookingNumber || response.bookingId }
        );
        this.draftApi.clear();
      },
      error: (error) => {
        this.errors = this.apiErrors(error, this.t('frontOffice.newReservation.saveFailed', 'Reservation could not be completed.'));
      },
    });
  }

  cancelReservation(): void {
    if (this.pageTransition === 'exit-back') {
      return;
    }

    this.pageTransition = 'exit-back';
    if (this.cancelNavigationTimer) {
      clearTimeout(this.cancelNavigationTimer);
    }

    this.cancelNavigationTimer = setTimeout(() => {
      this.cancelNavigationTimer = null;
      this.openBookingList();
    }, RESERVATION_EXIT_ANIMATION_MS);
  }

  startNewReservation(): void {
    this.resetReservationState();
  }

  openBookingList(): void {
    void this.router.navigate(['/admin/front-office/bookings'], {
      queryParams: this.request.hotelId ? { hotelId: this.request.hotelId } : undefined,
    });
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
    this.setActiveStep(0);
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

  private validateStep(step: number): boolean {
    this.clearMessages();
    if (step === 0) {
      return this.validateStayDetails();
    }
    if (step === 1) {
      return this.validateRoomSelection();
    }
    if (step === 2) {
      return this.validateCustomer();
    }
    if (step === 3) {
      return this.validateGuests();
    }
    if (step === 4) {
      if (!this.quote) {
        this.errors = [this.t('frontOffice.newReservation.calculatePriceBeforeContinuing', 'Calculate price before continuing.')];
        return false;
      }
      return true;
    }
    if (step === 5) {
      return this.validatePayment();
    }
    return true;
  }

  private validateAll(): boolean {
    this.clearMessages();
    const valid =
      this.validateStayDetails(false) &&
      this.validateRoomSelection(false) &&
      this.validateCustomer(false) &&
      this.validateGuests(false) &&
      this.validatePayment(false);

    if (!valid) {
      return false;
    }

    if (!this.quote) {
      this.errors = [this.t('frontOffice.newReservation.calculatePriceBeforeSaving', 'Calculate price before saving the reservation.')];
      return false;
    }

    if (this.request.bookingAction === 'ConfirmAndCheckIn' && !this.allRoomLinesAssigned()) {
      this.errors = [this.t('frontOffice.newReservation.selectPhysicalRoomsBeforeCheckIn', 'Select a physical room for every selected room before Confirm & Check-in.')];
      return false;
    }

    return true;
  }

  private validateStayDetails(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const errors: string[] = [];

    if (!this.request.hotelId) {
      errors.push(this.t('validation.hotelRequiredShell', 'Hotel is required. Select it from the top Filter.'));
    }
    if (!this.request.bookingType) {
      errors.push(this.t('validation.bookingTypeRequired', 'Booking type is required.'));
    }
    if (!this.request.bookingSourceId) {
      errors.push(this.t('validation.bookingSourceRequired', 'Booking source is required.'));
    }
    if (!this.request.checkInDate) {
      errors.push(this.t('validation.checkInRequired', 'Check-in date is required.'));
    }
    if (!this.request.checkoutDate) {
      errors.push(this.t('validation.checkoutRequired', 'Checkout date is required.'));
    }
    if (this.request.checkInDate && this.request.checkoutDate && this.nights() <= 0) {
      errors.push(this.t('validation.checkoutAfterCheckin', 'Checkout date must be greater than check-in date.'));
    }
    if (Number(this.request.adults || 0) < 1) {
      errors.push(this.t('validation.adultsAtLeastOne', 'Adults must be at least 1.'));
    }
    if (Number(this.request.children || 0) < 0) {
      errors.push(this.t('validation.childrenNotNegative', 'Children cannot be negative.'));
    }
    if (Number(this.request.infants || 0) < 0) {
      errors.push(this.t('validation.infantsNotNegative', 'Infants cannot be negative.'));
    }
    if (Number(this.request.totalRooms || 0) < 1) {
      errors.push(this.t('validation.roomsAtLeastOne', 'Number of rooms must be at least 1.'));
    }
    if (Number(this.request.adults || 0) < Number(this.request.totalRooms || 0)) {
      errors.push(this.t('validation.adultsAtLeastRooms', 'Adults must be at least the selected room count.'));
    }
    if (this.isCorporateBooking() && !this.request.corporateCustomerId) {
      errors.push(this.t('validation.corporateCustomerRequired', 'Corporate customer is required for corporate bookings.'));
    }
    if ((this.isTravelAgentBooking() || this.isOtaBooking()) && !this.request.travelAgentId) {
      errors.push(this.t('validation.travelAgentRequired', 'Travel agent / OTA partner is required.'));
    }
    if (this.isOtaBooking() && !this.request.sourceReferenceNumber) {
      errors.push(this.t('validation.otaReferenceRequired', 'OTA booking reference is required.'));
    }

    this.errors.push(...errors);
    return !errors.length;
  }

  private validateRoomSelection(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const errors: string[] = [];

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
      errors.push(this.t('validation.roomLineRequired', 'At least one room line is required.'));
    }

    const roomLineAdults = this.request.roomLines.reduce((sum, line) => sum + Number(line.adults || 0), 0);
    const roomLineChildren = this.request.roomLines.reduce((sum, line) => sum + Number(line.children || 0), 0);
    const roomLineExtraBeds = this.totalSelectedExtraBeds();
    if (this.request.roomLines.length && roomLineAdults !== Number(this.request.adults || 0)) {
      errors.push(this.t('validation.roomLineAdultsMustMatchBooking', 'Room-line adults must match the booking adult count.'));
    }
    if (this.request.roomLines.length && roomLineChildren !== Number(this.request.children || 0)) {
      errors.push(this.t('validation.roomLineChildrenMustMatchBooking', 'Room-line children must match the booking child count.'));
    }
    if (this.request.roomLines.length && roomLineExtraBeds !== Number(this.request.extraBeds || 0)) {
      errors.push(this.t('validation.roomLineExtraBedsMustMatchBooking', 'Room-line extra beds must match the booking extra bed count.'));
    }

    this.request.roomLines.forEach((line, index) => {
      if (!line.roomTypeId) {
        errors.push(this.t('validation.roomTypeRequiredForLine', 'Room type is required for room line {line}.', { line: index + 1 }));
      }
      if (!line.ratePlanId) {
        errors.push(this.t('validation.ratePlanRequiredForLine', 'Rate plan is required for room line {line}.', { line: index + 1 }));
      }
      if (Number(line.numberOfRooms || 0) < 1) {
        errors.push(this.t('validation.roomsAtLeastOneForLine', 'Rooms must be at least 1 for room line {line}.', { line: index + 1 }));
      }
      if (Number(line.adults || 0) < 1) {
        errors.push(this.t('validation.adultsAtLeastOneForLine', 'Adults must be at least 1 for room line {line}.', { line: index + 1 }));
      }
    });

    if (this.duplicateAssignedRoomIds().length) {
      errors.push(this.t('validation.duplicatePhysicalRooms', 'Each selected room must use a different physical room assignment.'));
    }

    this.errors.push(...errors);
    return !errors.length;
  }

  private validateCustomer(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const errors: string[] = [];

    if (!this.request.customer.customerTypeId) {
      errors.push(this.t('validation.customerTypeRequired', 'Customer type is required.'));
    }
    if (!this.request.customer.firstName && !this.request.customer.companyName) {
      errors.push(this.t('validation.customerNameRequired', 'Customer first name or company name is required.'));
    }
    if (!this.request.customer.mobileNumber) {
      errors.push(this.t('validation.customerMobileRequired', 'Customer mobile number is required.'));
    }
    if (this.request.bookingType === 'Online' && !this.request.customer.email) {
      errors.push(this.t('validation.onlineEmailRequired', 'Email is required for website / online bookings.'));
    }
    if ((this.isCorporateBooking() || this.isCorporateCustomerType()) && !this.request.customer.companyName) {
      errors.push(this.t('validation.companyNameRequired', 'Company name is required for corporate customer bookings.'));
    }

    this.errors.push(...errors);
    return !errors.length;
  }

  private validateGuests(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const errors: string[] = [];
    const primaryGuests = this.request.guests.filter((guest) => guest.isPrimaryGuest);

    if (!primaryGuests.length) {
      errors.push(this.t('validation.primaryGuestRequired', 'At least one primary guest is required.'));
    }
    if (primaryGuests.length > 1) {
      errors.push(this.t('validation.onlyOnePrimaryGuest', 'Only one primary guest is allowed.'));
    }

    const primary = primaryGuests[0];
    if (primary) {
      if (!primary.guestTypeId) {
        errors.push(this.t('validation.primaryGuestTypeRequired', 'Primary guest type is required.'));
      }
      if (!primary.firstName) {
        errors.push(this.t('validation.primaryGuestFirstNameRequired', 'Primary guest first name is required.'));
      }
      if (!primary.mobileNumber) {
        errors.push(this.t('validation.primaryGuestMobileRequired', 'Primary guest mobile number is required.'));
      }
      if (primary.dateOfBirth && this.guestAge(primary) !== '--' && Number(this.guestAge(primary)) < 18) {
        errors.push(this.t('validation.primaryGuestAdultRequired', 'Primary guest must be an adult.'));
      }
    }

    this.request.guests.forEach((guest, guestIndex) => {
      guest.documents?.forEach((document, documentIndex) => {
        const hasAnyValue = Boolean(document.documentTypeId || document.documentNumber || document.fileName);
        if (hasAnyValue && !document.documentTypeId) {
          errors.push(this.t('validation.documentTypeRequiredForGuest', 'Document type is required for guest {guest}, document {document}.', { guest: guestIndex + 1, document: documentIndex + 1 }));
        }
        if (hasAnyValue && !document.documentNumber) {
          errors.push(this.t('validation.documentNumberRequiredForGuest', 'Document number is required for guest {guest}, document {document}.', { guest: guestIndex + 1, document: documentIndex + 1 }));
        }
      });
    });

    this.errors.push(...errors);
    return !errors.length;
  }

  private validatePayment(clear = true): boolean {
    if (clear) {
      this.clearMessages();
    }
    const errors: string[] = [];
    const amount = Number(this.request.payment.paymentAmount || 0);
    const total = Number(this.quote?.grandTotalAmount || 0);
    const method = this.paymentMethods.find((paymentMethod) => paymentMethod.id === this.request.payment.paymentMethodId);
    const confirming = this.request.bookingAction === 'ConfirmBooking' || this.request.bookingAction === 'ConfirmAndCheckIn';

    if (!this.request.paymentOption) {
      errors.push(this.t('validation.paymentOptionRequired', 'Payment option is required.'));
    }
    if (amount < 0) {
      errors.push(this.t('validation.paymentAmountNotNegative', 'Payment amount cannot be negative.'));
    }
    if (amount > 0 && !this.request.payment.paymentMethodId) {
      errors.push(this.t('validation.paymentMethodRequiredWhenCollecting', 'Payment method is required when collecting payment.'));
    }
    if (total > 0 && amount > total) {
      errors.push(this.t('validation.paymentAmountCannotExceedTotal', 'Payment amount cannot exceed grand total.'));
    }
    if (amount > 0 && method?.requiresReferenceNumber && !this.request.payment.transactionReference) {
      errors.push(this.t('validation.transactionReferenceRequired', 'Transaction reference is required for the selected payment method.'));
    }
    if (confirming && Number(this.quote?.advanceRequiredAmount || 0) > 0 && amount < Number(this.quote?.advanceRequiredAmount || 0)) {
      errors.push(this.t(
        'validation.advancePaymentRequired',
        'Advance payment of {amount} is required before confirming.',
        { amount: this.money(this.quote?.advanceRequiredAmount, this.quote?.currencyCode) }
      ));
    }

    this.errors.push(...errors);
    return !errors.length;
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

  private clearMessages(): void {
    this.errors = [];
    this.successMessage = null;
  }

  private invalidateQuote(): void {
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
