import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, forkJoin, map, of } from 'rxjs';

import type { PaymentMethodMaster } from '../../core/models/billing-promotions.model';
import type { CustomerType, DocumentType, GuestType } from '../../core/models/guest-customer.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { BookingSource } from '../../core/models/source-channel.model';
import type {
  WalkInAssignableRoom,
  WalkInBookingAction,
  WalkInBookingRequest,
  WalkInBookingResponse,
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

type ViewAfterBookingTarget = 'planner' | 'list';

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
  extraBedRequired: boolean;
  extraBedCount: number;
  paymentOption: WalkInPaymentOption;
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

@Component({
  selector: 'app-walk-in-booking-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="walk-in-page">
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
            <span class="quick-chip">{{ staySummaryLabel() }}</span>
            <span class="quick-chip" [class.ready]="!!request.roomId">{{ selectedRoomLabel() || t('frontOffice.walkIn.roomPending', 'Room pending') }}</span>
            <span class="quick-chip" [class.ready]="quote !== null">{{ quote ? money(quote.grandTotal) : t('frontOffice.walkIn.pricePending', 'Price pending') }}</span>
          </div>
        </div>
      </header>

      @if (errors.length) {
        <div class="alert error">
          @for (error of errors; track error) {
            <div>{{ error }}</div>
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

      <div class="hotel-row">
        <label class="hotel-field">
          <span>{{ t('frontOffice.common.hotel', 'Hotel') }} <span class="required-mark">*</span></span>
          <select name="hotelId" [(ngModel)]="request.hotelId" (ngModelChange)="hotelSelectionChanged()" [class.control-invalid]="hasInvalidField('hotelId')">
            <option value="">{{ t('frontOffice.common.selectHotel', 'Select hotel') }}</option>
            @for (hotel of hotels; track hotel.id) {
              <option [ngValue]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>
        <div class="readiness-rail" [attr.aria-label]="t('frontOffice.walkIn.readiness', 'Walk-in readiness')">
          <span [class.ready]="isStayReady()">{{ t('frontOffice.walkIn.stayRoom', 'Stay & Room') }}</span>
          <span [class.ready]="isGuestReady()">{{ t('frontOffice.walkIn.guestId', 'Guest & ID') }}</span>
          <span [class.ready]="isPaymentReady()">{{ t('frontOffice.common.payment', 'Payment') }}</span>
          <span [class.ready]="isReadyForCheckIn()">{{ t('frontOffice.common.checkIn', 'Check-in') }}</span>
        </div>
      </div>

      <div class="workspace">
        <main class="form-surface">
          <section class="section-block">
            <div class="section-heading">
              <div>
                <h2>{{ t('frontOffice.walkIn.guestSearch', 'Guest Search') }}</h2>
                <span class="section-note">{{ guestSearchStatusLabel() }}</span>
              </div>
              <button type="button" class="secondary-btn" (click)="searchGuest()" [disabled]="isLoading">{{ t('frontOffice.walkIn.searchExistingGuest', 'Search Existing Guest') }}</button>
            </div>
            <div class="form-grid two">
              <label>
                <span>{{ t('frontOffice.common.mobileNumber', 'Mobile Number') }}</span>
                <input name="guestSearchMobile" [(ngModel)]="guestSearch.mobileNumber" placeholder="+91 9876543210" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.documentNumber', 'Document Number') }}</span>
                <input name="guestSearchDocument" [(ngModel)]="guestSearch.documentNumber" />
              </label>
            </div>
            @if (guestMatches.length) {
              <div class="match-list">
                @for (guest of guestMatches; track guest.guestId) {
                  <button type="button" (click)="selectGuest(guest)">
                    <strong>{{ guest.firstName }} {{ guest.lastName || '' }}</strong>
                    <span>{{ guest.mobileNumber || t('frontOffice.common.noMobile', 'No mobile') }}</span>
                    @if (guest.isBlacklisted) {
                      <em>{{ t('frontOffice.common.blacklisted', 'Blacklisted') }}</em>
                    }
                  </button>
                }
              </div>
            }
          </section>

          <section class="section-block">
            <div class="section-heading">
              <div>
                <h2>{{ t('frontOffice.walkIn.stayRoom', 'Stay & Room') }}</h2>
                <span class="section-note">{{ availabilityStatusLabel() }}</span>
              </div>
              <div class="button-row">
                <button type="button" class="secondary-btn" (click)="checkAvailability()" [disabled]="isLoading">{{ t('frontOffice.common.checkAvailability', 'Check Availability') }}</button>
                <button type="button" class="secondary-btn" (click)="refreshRooms()" [disabled]="isLoading">{{ t('frontOffice.walkIn.refreshRooms', 'Refresh Rooms') }}</button>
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
                <select name="roomId" [(ngModel)]="request.roomId" (ngModelChange)="roomSelectionChanged()" [class.control-invalid]="hasInvalidField('roomId')">
                  <option [ngValue]="null">{{ t('frontOffice.roomMove.selectRoom', 'Select room') }}</option>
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
              <label class="check-row">
                <input name="extraBedRequired" type="checkbox" [(ngModel)]="request.extraBedRequired" (ngModelChange)="quoteInputChanged('extraBedCount')" />
                <span>{{ t('frontOffice.walkIn.extraBedRequired', 'Extra Bed Required') }}</span>
              </label>
            </div>
            <label class="full-field">
              <span>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</span>
              <textarea name="specialRequest" rows="2" [(ngModel)]="request.specialRequest"></textarea>
            </label>
            @if (selectedRoom(); as room) {
              <div class="selected-room-card">
                <strong>{{ roomDisplayLabel(room) }}</strong>
                <span>{{ roomHoldStatusLabel() || (room.housekeepingStatus + ' / ' + room.occupancyStatus + ' / ' + room.maintenanceStatus) }}</span>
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
                <span>{{ t('frontOffice.common.documentType', 'Document Type') }} <span class="required-mark">*</span></span>
                <select name="documentTypeId" [(ngModel)]="request.guest.documentTypeId" (ngModelChange)="clearFieldError('guest.documentTypeId')" [class.control-invalid]="hasInvalidField('guest.documentTypeId')">
                  <option [ngValue]="null">{{ t('frontOffice.common.selectDocument', 'Select document') }}</option>
                  @for (documentType of documentTypes; track documentType.id) {
                    <option [ngValue]="documentType.id">{{ documentType.documentTypeName }}</option>
                  }
                </select>
              </label>
              <label>
                <span>{{ t('frontOffice.common.documentNumber', 'Document Number') }} <span class="required-mark">*</span></span>
                <input name="documentNumber" [(ngModel)]="request.guest.documentNumber" (ngModelChange)="clearFieldError('guest.documentNumber')" [class.control-invalid]="hasInvalidField('guest.documentNumber')" />
              </label>
              <label>
                <span>{{ t('frontOffice.walkIn.uploadIdProof', 'Upload ID Proof') }}</span>
                <input name="documentFile" type="file" (change)="idProofSelected($event)" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.vehicleNumber', 'Vehicle Number') }}</span>
                <input name="vehicleNumber" [(ngModel)]="request.vehicleNumber" />
              </label>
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
          </section>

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
            <span [class.ready]="isReadyForCheckIn()">{{ isReadyForCheckIn() ? t('frontOffice.common.ready', 'Ready') : t('frontOffice.common.pending', 'Pending') }}</span>
          </div>
          <div class="readiness-list">
            <div [class.ready]="isStayReady()"><span>{{ t('frontOffice.walkIn.stayRoom', 'Stay & Room') }}</span><strong>{{ isStayReady() ? t('frontOffice.common.ready', 'Ready') : t('frontOffice.common.needed', 'Needed') }}</strong></div>
            <div [class.ready]="isGuestReady()"><span>{{ t('frontOffice.walkIn.guestId', 'Guest & ID') }}</span><strong>{{ isGuestReady() ? t('frontOffice.common.ready', 'Ready') : t('frontOffice.common.needed', 'Needed') }}</strong></div>
            <div [class.ready]="isPaymentReady()"><span>{{ t('frontOffice.common.payment', 'Payment') }}</span><strong>{{ isPaymentReady() ? t('frontOffice.common.ready', 'Ready') : t('frontOffice.common.review', 'Review') }}</strong></div>
          </div>
          <dl>
            <div><dt>{{ t('frontOffice.common.hotel', 'Hotel') }}</dt><dd>{{ lookupName(hotels, request.hotelId) || '--' }}</dd></div>
            <div><dt>{{ t('frontOffice.common.room', 'Room') }}</dt><dd>{{ selectedRoomLabel() || '--' }}</dd></div>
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

      <footer class="action-bar">
        <div class="action-status">
          <strong>{{ actionStatusTitle() }}</strong>
          <span>{{ actionStatusDetail() }}</span>
        </div>
        <div class="action-buttons">
          <div class="view-after-control" role="group" [attr.aria-label]="t('frontOffice.walkIn.viewIn', 'View in')">
            <span>{{ t('frontOffice.walkIn.viewIn', 'View in') }}</span>
            <label>
              <input
                type="checkbox"
                name="viewInBookingPlanner"
                [checked]="viewAfterBooking === 'planner'"
                (change)="setViewAfterBooking('planner')"
              />
              <strong>{{ t('frontOffice.bookingPlanner.title', 'Booking Planner') }}</strong>
            </label>
            <label>
              <input
                type="checkbox"
                name="viewInBookingList"
                [checked]="viewAfterBooking === 'list'"
                (change)="setViewAfterBooking('list')"
              />
              <strong>{{ t('frontOffice.bookingList.title', 'Booking List') }}</strong>
            </label>
          </div>
          <button type="button" class="secondary-btn" (click)="checkAvailability()" [disabled]="isLoading">{{ t('frontOffice.common.checkAvailability', 'Check Availability') }}</button>
          <button type="button" class="secondary-btn" (click)="submit('SaveAsReservation')" [disabled]="isLoading">{{ t('frontOffice.walkIn.saveAsReservation', 'Save as Reservation') }}</button>
          <button type="button" class="secondary-btn" (click)="submit('ConfirmBooking')" [disabled]="isLoading">{{ t('frontOffice.newReservation.confirmBooking', 'Confirm Booking') }}</button>
          <button type="button" class="primary-btn" (click)="submit('ConfirmAndCheckIn')" [disabled]="isLoading || !isReadyForCheckIn()">{{ t('frontOffice.newReservation.confirmCheckIn', 'Confirm & Check-in') }}</button>
          <button type="button" class="ghost-btn" (click)="cancel()">{{ t('common.cancel', 'Cancel') }}</button>
        </div>
      </footer>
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
    }
    .page-header, .hotel-row, .section-block, .summary, .action-bar, .success-dialog {
      background: var(--surface);
      border: 1px solid var(--line);
      border-radius: 8px;
      box-shadow: 0 10px 24px rgba(20, 32, 51, 0.07);
    }
    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 14px 16px;
      border-top: 3px solid var(--gold);
      box-shadow: 0 12px 28px rgba(20, 32, 51, 0.1);
    }
    .header-copy { min-width: 190px; border-left: 4px solid var(--navy); padding-left: 12px; }
    .header-side { display: flex; flex-direction: column; align-items: flex-end; gap: 8px; }
    h1, h2, p { margin: 0; }
    h1 { font-size: 1.38rem; line-height: 1.2; letter-spacing: 0; color: #071f3a; }
    h2 { font-size: .98rem; line-height: 1.25; letter-spacing: 0; color: #142033; }
    .page-header p { color: var(--muted); margin-top: 3px; font-weight: 600; }
    .status-strip { display: flex; gap: 8px; font-size: .86rem; }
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
    .quick-strip { display: flex; justify-content: flex-end; gap: 7px; flex-wrap: wrap; }
    .quick-chip { border: 1px solid #d5dce7; border-radius: 999px; background: #f8fafc; color: #475467; font-size: .78rem; font-weight: 800; line-height: 1; padding: 7px 10px; }
    .quick-chip.ready { border-color: #8bc7b8; background: #eefaf5; color: var(--green); }
    .hotel-row { display: grid; grid-template-columns: minmax(240px, 1fr) auto; gap: 14px; align-items: end; padding: 11px 14px; }
    .readiness-rail { display: flex; align-items: center; gap: 6px; flex-wrap: wrap; padding-bottom: 1px; }
    .readiness-rail span {
      border: 1px solid #d5dce7;
      border-radius: 999px;
      background: #f8fafc;
      color: #667085;
      font-size: .76rem;
      font-weight: 800;
      padding: 7px 10px;
      white-space: nowrap;
      box-shadow: inset 0 -1px 0 rgba(20, 32, 51, 0.04);
    }
    .readiness-rail span.ready { border-color: #87c9ae; background: #ecf9f3; color: var(--green); }
    .workspace { display: grid; grid-template-columns: minmax(0, 1fr) 338px; gap: 12px; align-items: start; flex: 1 1 auto; min-height: 0; padding-right: 4px; padding-bottom: 2px; overflow-x: hidden; overflow-y: auto; scrollbar-gutter: stable; }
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
    .field-disabled span { color: #98a2b3; }
    .derived-mode { display: flex; flex-direction: column; justify-content: end; gap: 5px; min-height: 56px; font-size: .82rem; color: #4b5565; }
    .derived-mode strong { display: flex; align-items: center; min-height: 34px; border: 1px solid #d9dee7; border-radius: 6px; background: #f8fafc; color: #17202a; padding: 6px 9px; box-sizing: border-box; }
    .button-row, .dialog-actions, .action-bar, .action-buttons { display: flex; gap: 8px; flex-wrap: wrap; }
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
    .summary-heading span { border: 1px solid #e4e7ec; border-radius: 999px; background: #f8fafc; color: #667085; font-size: .75rem; font-weight: 800; padding: 5px 9px; }
    .summary-heading span.ready { border-color: #87c9ae; background: #ecf9f3; color: #16634f; }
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
    .match-list { display: grid; gap: 8px; margin-top: 12px; }
    .match-list button { display: flex; justify-content: space-between; align-items: center; text-align: left; background: #f8fafc; border-color: #d9dee7; color: #17202a; }
    .match-list em { color: #b42318; font-style: normal; }
    .alert { padding: 12px 14px; border-radius: 8px; font-weight: 650; box-shadow: 0 8px 18px rgba(138, 31, 17, 0.08); }
    .alert.error { background: #fff3f0; border: 1px solid #f3b8ad; color: #8a1f11; }
    .success-dialog { padding: 15px 16px; display: flex; justify-content: space-between; gap: 16px; align-items: flex-start; border-color: #9fd4c3; border-top: 3px solid var(--green); background: #f2fbf7; }
    .success-dialog dl { min-width: 320px; }
    .action-bar {
      flex: 0 0 auto;
      position: relative;
      z-index: 5;
      align-items: center;
      justify-content: space-between;
      padding: 10px 14px;
      border-top: 3px solid var(--gold);
      box-shadow: 0 -14px 28px rgba(15, 23, 42, 0.12);
    }
    .action-status { display: flex; flex-direction: column; gap: 2px; min-width: 210px; color: #475467; }
    .action-status strong { color: #17202a; font-size: .88rem; }
    .action-status span { font-size: .78rem; }
    .action-buttons { justify-content: flex-end; }
    .action-buttons .primary-btn { min-width: 154px; }
    .view-after-control { display: inline-flex; align-items: center; gap: 8px; min-height: 36px; border: 1px solid #d2d8e3; border-radius: 7px; background: #f8fafc; padding: 3px 7px; }
    .view-after-control > span { color: #475467; font-size: .78rem; font-weight: 800; white-space: nowrap; }
    .view-after-control label { display: inline-flex; flex-direction: row; align-items: center; gap: 5px; min-height: 26px; border-radius: 6px; padding: 0 6px; color: #1f2937; cursor: pointer; }
    .view-after-control input { width: auto; min-height: auto; margin: 0; accent-color: #1f6f5b; }
    .view-after-control strong { font-size: .8rem; white-space: nowrap; }
    @media (max-width: 980px) {
      :host { display: block; height: auto; }
      .walk-in-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
      .hotel-row { grid-template-columns: 1fr; align-items: start; }
      .workspace { grid-template-columns: 1fr; }
      .workspace { overflow: visible; padding-right: 0; }
      .summary { position: static; }
      .action-bar { position: sticky; bottom: 0; }
      .form-grid.three, .form-grid.four { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    }
    @media (max-width: 640px) {
      .walk-in-page { padding: 10px; }
      .page-header, .success-dialog { flex-direction: column; align-items: stretch; }
      .header-side { align-items: flex-start; }
      .status-strip, .action-bar, .action-buttons, .quick-strip { justify-content: flex-start; }
      .view-after-control { align-items: flex-start; flex-direction: column; width: 100%; }
      .form-grid.two, .form-grid.three, .form-grid.four, .price-strip { grid-template-columns: 1fr; }
      .selected-room-card, .action-bar { align-items: stretch; flex-direction: column; }
      .wide { grid-column: auto; }
    }
  `],
})
export class WalkInBookingPageComponent implements OnInit {
  private readonly walkInService = inject(WalkInBookingService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly sourceChannel = inject(SourceChannelService);
  private readonly guestCustomer = inject(GuestCustomerService);
  private readonly billingPromotions = inject(BillingPromotionsService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly translations = inject(TranslationService);

  hotels: RateInventoryLookup[] = [];
  roomTypes: RateInventoryLookup[] = [];
  ratePlans: RateInventoryLookup[] = [];
  bookingSources: BookingSource[] = [];
  customerTypes: CustomerType[] = [];
  guestTypes: GuestType[] = [];
  documentTypes: DocumentType[] = [];
  paymentMethods: PaymentMethodMaster[] = [];
  availableRooms: WalkInAssignableRoom[] = [];
  alternativeRoomTypes: RoomTypeAvailabilitySuggestion[] = [];
  guestMatches: WalkInGuestSearchResult[] = [];
  quote: WalkInQuoteResponse | null = null;
  result: WalkInBookingResponse | null = null;
  errors: string[] = [];
  invalidFields = new Set<string>();
  isLoading = false;
  alternativesLoading = false;
  viewAfterBooking: ViewAfterBookingTarget = 'planner';
  private quoteRequestId = 0;
  private quoteRequestInFlight = false;
  private alternativeRequestId = 0;

  readonly paymentOptions: WalkInPaymentOption[] = ['PayNow', 'PayAtHotel', 'NoPayment'];
  readonly paymentModes: WalkInPaymentMode[] = ['Cash', 'Card', 'UPI', 'BankTransfer', 'PaymentGateway', 'PayAtHotel'];

  guestSearch = {
    mobileNumber: '',
    documentNumber: '',
  };

  request: WalkInBookingRequest = this.emptyRequest();
  private shouldLoadRackAvailability = false;

  ngOnInit(): void {
    this.applyRackPrefill();
    this.loadLookups();
  }

  hotelSelectionChanged(): void {
    this.clearFieldError('hotelId');
    this.request.roomTypeId = '';
    this.request.ratePlanId = '';
    this.clearRoomAndQuoteState();
    this.hotelChanged();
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
    this.clearMessages();
    this.isLoading = true;
    this.walkInService.searchGuests({
      hotelId: this.request.hotelId || null,
      mobileNumber: this.guestSearch.mobileNumber,
      documentNumber: this.guestSearch.documentNumber,
    }).subscribe({
      next: guests => {
        this.guestMatches = guests;
        if (!guests.length) {
          this.errors = ['No existing guest found.'];
        }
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
    if (guest.documents.length) {
      this.request.guest.documentTypeId = guest.documents[0].documentTypeId;
      this.request.guest.documentNumber = this.guestSearch.documentNumber || null;
    }
    if (guest.isBlacklisted) {
      this.errors = [guest.blacklistReason || this.t('frontOffice.walkIn.guestBlacklisted', 'Guest is blacklisted.')];
    }
  }

  checkAvailability(): void {
    if (!this.validateStayRoom(false, false)) {
      return;
    }

    let shouldQuoteAfterAvailability = false;
    this.clearMessages();
    this.alternativeRoomTypes = [];
    this.alternativesLoading = false;
    this.alternativeRequestId++;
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
        this.setAvailableRooms(response.availableRooms);
        shouldQuoteAfterAvailability = this.canAutoQuote();
      },
      error: error => {
        this.clearRoomAndQuoteState();
        this.errors = this.apiErrors(error, this.t('frontOffice.walkIn.availabilityCheckFailed', 'Availability check failed.'));
        this.isLoading = false;
        this.loadAlternativeRoomTypes();
      },
      complete: () => {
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
    this.walkInService.submit({
      ...this.request,
      quoteId: this.quote?.quoteId || this.request.quoteId,
      quoteToken: this.quote?.quoteToken || this.request.quoteToken,
      roomHoldId: this.quote?.roomHoldId || this.request.roomHoldId,
      roomHoldToken: this.quote?.roomHoldToken || this.request.roomHoldToken,
      action,
    }).subscribe({
      next: response => {
        this.result = response;
        this.redirectAfterBooking(response);
      },
      error: error => {
        this.errors = this.apiErrors(error, this.t('frontOffice.walkIn.bookingFailed', 'Walk-in booking failed.'));
        this.isLoading = false;
      },
      complete: () => {
        this.isLoading = false;
      },
    });
  }

  setViewAfterBooking(target: ViewAfterBookingTarget): void {
    this.viewAfterBooking = target;
  }

  idProofSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    this.request.guest.documentFileName = file?.name || null;
    this.request.guest.documentFileUrl = null;
  }

  cancel(): void {
    this.router.navigate(['/admin/front-office/bookings'], {
      queryParams: this.request.hotelId ? { hotelId: this.request.hotelId } : undefined,
    });
  }

  viewBooking(): void {
    if (this.result?.viewUrl) {
      this.router.navigateByUrl(this.result.viewUrl);
    }
  }

  private redirectAfterBooking(response: WalkInBookingResponse): void {
    const queryParams = {
      hotelId: response.hotelId || this.request.hotelId || null,
      highlightBookingId: response.bookingId,
      highlightBookingNumber: response.bookingNumber,
      checkInDate: response.checkInDate || this.request.checkInDate,
      checkoutDate: response.checkoutDate || this.request.checkoutDate,
    };

    if (this.viewAfterBooking === 'planner') {
      this.router.navigate(['/admin/front-office/bookings/planner'], { queryParams });
      return;
    }

    this.router.navigate(['/admin/front-office/bookings'], {
      queryParams: {
        ...queryParams,
        search: response.bookingNumber || response.bookingId,
      },
    });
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
    this.request = this.emptyRequest();
    this.quote = null;
    this.result = null;
    this.availableRooms = [];
    this.alternativeRoomTypes = [];
    this.guestMatches = [];
    this.clearMessages();
    if (this.hotels.length) {
      this.request.hotelId = this.hotels[0].id;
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

    if (this.guestMatches.length) {
      return this.t('frontOffice.walkIn.matchesFound', '{count} matches found', { count: this.guestMatches.length });
    }

    return this.t('frontOffice.walkIn.searchByMobileOrDocument', 'Search by mobile or document');
  }

  availabilityStatusLabel(): string {
    if (this.request.roomId) {
      return this.t('frontOffice.walkIn.roomSelected', 'Room selected');
    }

    if (this.availableRooms.length) {
      return this.t('frontOffice.walkIn.roomsAvailable', '{count} rooms available', { count: this.availableRooms.length });
    }

    return this.t('frontOffice.walkIn.selectDatesAndRoomType', 'Select dates and room type');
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
      && !!this.request.roomId;
  }

  isGuestReady(): boolean {
    return !!this.request.guest.firstName?.trim()
      && !!this.request.guest.mobileNumber?.trim()
      && !!this.request.guest.documentTypeId
      && !!this.request.guest.documentNumber?.trim();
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
  }

  quoteInputChanged(field: string): void {
    this.clearFieldError(field);
    this.clearQuoteState();
    this.maybeAutoCalculateQuote();
  }

  roomTypeChanged(): void {
    this.clearFieldError('roomTypeId');
    this.ensureRatePlanSelected();
    this.clearRoomAndQuoteState();
  }

  roomSelectionChanged(): void {
    this.clearFieldError('roomId');
    this.clearRoomHoldState();
    this.clearQuoteState();
    this.maybeAutoCalculateQuote();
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
  }

  private setAvailableRooms(rooms: WalkInAssignableRoom[]): void {
    this.availableRooms = rooms;
    if (this.request.roomId && !rooms.some(room => room.roomId === this.request.roomId)) {
      this.request.roomId = null;
      this.clearRoomHoldState();
    }
    if (!this.request.roomId && rooms.length) {
      this.request.roomId = rooms[0].roomId;
      this.clearFieldError('roomId');
    }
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

    if (showValidationErrors) {
      this.clearMessages();
    } else {
      this.clearFieldError('quote');
    }

    const snapshot = this.createQuoteSnapshot();
    const requestId = ++this.quoteRequestId;
    this.quoteRequestInFlight = true;
    this.isLoading = true;
    this.walkInService.quote({
      hotelId: this.request.hotelId,
      checkInDate: this.request.checkInDate,
      checkoutDate: this.request.checkoutDate,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
      infants: Number(this.request.infants || 0),
      roomTypeId: this.request.roomTypeId,
      ratePlanId: this.request.ratePlanId,
      roomId: this.request.roomId || null,
      roomHoldId: this.request.roomHoldId || null,
      roomHoldToken: this.request.roomHoldToken || null,
      extraBedRequired: !!this.request.extraBedRequired,
      extraBedCount: Number(this.request.extraBedCount || 0),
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
        if (this.request.payment.paymentOption === 'PayNow' && response.advanceRequired > 0 && Number(this.request.payment.paymentAmount || 0) < response.advanceRequired) {
          this.request.payment.paymentAmount = response.advanceRequired;
        }
      },
      error: error => {
        if (!this.isCurrentQuoteRequest(requestId, snapshot)) {
          return;
        }

        this.errors = this.apiErrors(error, this.t('frontOffice.quote.calculationFailed', 'Price calculation failed.'));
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
    return {
      hotelId: this.request.hotelId,
      checkInDate: this.request.checkInDate,
      checkoutDate: this.request.checkoutDate,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
      infants: Number(this.request.infants || 0),
      roomTypeId: this.request.roomTypeId,
      ratePlanId: this.request.ratePlanId,
      roomId: this.request.roomId || null,
      extraBedRequired: !!this.request.extraBedRequired,
      extraBedCount: Number(this.request.extraBedCount || 0),
      paymentOption: this.request.payment.paymentOption,
    };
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
      && current.extraBedRequired === snapshot.extraBedRequired
      && current.extraBedCount === snapshot.extraBedCount
      && current.paymentOption === snapshot.paymentOption;
  }

  private canAutoQuote(): boolean {
    return !!this.request.hotelId
      && !!this.request.checkInDate
      && !!this.request.checkoutDate
      && this.nights() > 0
      && Number(this.request.adults || 0) >= 1
      && Number(this.request.children || 0) >= 0
      && Number(this.request.infants || 0) >= 0
      && Number(this.request.extraBedCount || 0) >= 0
      && !!this.request.roomTypeId
      && !!this.request.ratePlanId
      && !!this.request.roomId;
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
        this.hotels = lookups.hotels;
        this.bookingSources = lookups.bookingSources.items || [];
        this.customerTypes = lookups.customerTypes.items || [];
        this.guestTypes = lookups.guestTypes.items || [];
        this.documentTypes = lookups.documentTypes.items || [];
        this.paymentMethods = lookups.paymentMethods.items || [];
        this.applyDefaults();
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
    if (!this.request.hotelId && this.hotels.length) {
      this.request.hotelId = this.hotels[0].id;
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
    if (requireRoom && this.request.action === 'ConfirmAndCheckIn' && !this.request.roomId) addError('roomId', this.t('validation.roomNumberRequiredForCheckIn', 'Room number is required for Confirm & Check-in.'));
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
    if (action === 'ConfirmAndCheckIn' && !this.request.guest.documentNumber?.trim()) addError('guest.documentNumber', this.t('validation.documentNumberRequired', 'Document number is required.'));
    if (!this.quote) addError('quote', this.t('frontOffice.walkIn.calculateBeforeConfirming', 'Calculate price before confirming.'));
    if (this.quoteExpired()) addError('quote', this.t('frontOffice.walkIn.priceExpiredRefresh', 'Price quote expired. Refresh price before confirming.'));
    if (action === 'ConfirmAndCheckIn' && this.roomHoldExpired()) addError('roomId', this.t('frontOffice.walkIn.roomHoldExpiredRefresh', 'Room hold expired. Refresh availability and price.'));
    if (action === 'ConfirmAndCheckIn' && this.request.roomId && !(this.quote?.roomHoldToken || this.request.roomHoldToken)) addError('roomId', this.t('frontOffice.walkIn.roomHoldRequiredRefresh', 'Refresh price to hold the selected room before confirming.'));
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
    const response = error as { error?: { message?: string; title?: string; detail?: string; errors?: Record<string, string[] | string> } };
    const body = response.error;
    const messages: string[] = [];
    if (body?.errors) {
      Object.values(body.errors).forEach(value => Array.isArray(value) ? messages.push(...value) : value && messages.push(value));
    }
    if (body?.message) messages.push(body.message);
    if (body?.detail) messages.push(body.detail);
    if (body?.title && !messages.length) messages.push(body.title);
    return messages.length ? messages : [fallback];
  }

  private isAvailabilityError(message: string): boolean {
    const normalized = message.toLowerCase();
    return normalized.includes('availability')
      || normalized.includes('assignable')
      || normalized.includes('available room')
      || normalized.includes('vacant room');
  }

  private clearRoomAndQuoteState(): void {
    this.request.roomId = null;
    this.clearRoomHoldState();
    this.availableRooms = [];
    this.alternativeRoomTypes = [];
    this.alternativesLoading = false;
    this.alternativeRequestId++;
    this.clearQuoteState();
    this.errors = this.errors.filter(error => !this.isAvailabilityError(error));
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
  }

  private clearMessages(): void {
    this.errors = [];
    this.invalidFields = new Set<string>();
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
      'guest.documentNumber': [this.t('validation.documentNumberRequired', 'Document number is required.')],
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
      extraBedRequired: false,
      extraBedCount: 0,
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
