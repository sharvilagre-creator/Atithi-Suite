import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type {
  BookingBasicEditRequest,
  BookingCustomerEditRequest,
  BookingGuestEditItem,
  BookingGuestEditRequest,
  BookingModificationQuoteRequest,
  BookingModificationQuoteResponse,
  BookingOperationsAction,
  BookingOperationsDetail,
  BookingOperationsDocument,
  BookingOperationsGuest,
  BookingOperationsPayment,
  BookingOperationsRoomLine,
} from '../../core/models/booking-operations.model';
import { AuthService } from '../../core/auth/auth.service';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { DocumentType } from '../../core/models/guest-customer.model';
import type { FolioPayment, GuestFolioDetail } from '../../core/models/guest-folio.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { TranslationService } from '../../core/services/translation.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import { HeaderOperationNotificationService } from '../../shared/components/header-operation-notification.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';

type EditTab = 'summary' | 'stay' | 'guestCustomer' | 'rates' | 'payments' | 'folio' | 'documents' | 'communication' | 'source' | 'audit' | 'notes';
type BookingSectionTab = { key: EditTab; label: string; aliases?: EditTab[] };
type BookingEditPaymentRow = Pick<FolioPayment, 'paymentId' | 'receiptNumber' | 'paymentType' | 'paymentMethod' | 'paymentDirection' | 'amount' | 'paymentStatus' | 'paidOnUtc'>;

type StayModificationDraft = Omit<BookingModificationQuoteRequest, 'bookingRowVersion'>;

const LIST_CONTEXT_QUERY_KEYS = [
  'hotelId',
  'dateType',
  'fromDate',
  'toDate',
  'bookingStatus',
  'paymentStatus',
  'bookingSourceId',
  'bookingType',
  'roomTypeId',
  'customerTypeId',
  'search',
  'pageNumber',
  'pageSize',
  'sortBy',
  'sortDirection',
  'quickFilters',
  'highlightBookingId',
];

const EDIT_TO_DETAIL_TAB: Record<EditTab, string> = {
  summary: 'summary',
  stay: 'stay',
  guestCustomer: 'guestCustomer',
  rates: 'rates',
  payments: 'payments',
  folio: 'folio',
  documents: 'documents',
  communication: 'communication',
  source: 'source',
  audit: 'audit',
  notes: 'notes',
};

@Component({
  selector: 'app-booking-edit-page',
  standalone: true,
  imports: [CommonModule, FormsModule, CollectPaymentDialogComponent, PaymentReceiptDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="ops-page">
      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (errorMessage && !detail) {
        <section class="alert error">{{ errorMessage }}</section>
      } @else if (detail) {
        <section class="edit-content">
          <header class="edit-heading">
            <div class="edit-heading-copy">
              <h1>{{ t('frontOffice.bookingEdit.title', 'Edit Booking') }}</h1>
              <p>{{ t('frontOffice.bookingEdit.headingSummary', 'Update notes, guests, and guest-facing booking details for') }} <strong>{{ detail.booking.bookingNumber }}</strong></p>
            </div>
            <div class="edit-heading-status">
                <span class="badge booking">{{ label(detail.booking.bookingStatus) }}</span>
                <span class="badge payment">{{ label(detail.booking.paymentStatus, 'payment') }}</span>
            </div>
          </header>

          <section class="booking-action-bar" data-testid="booking-command-panel" aria-label="Booking actions">
            <div class="booking-command-context">
              <strong>{{ detail.booking.primaryGuestName || detail.booking.bookingNumber }}</strong>
              <span>
                {{ detail.booking.checkInDate }} - {{ detail.booking.checkoutDate }}
                @if (detail.booking.roomNumberSummary) {
                  <em>{{ detail.booking.roomNumberSummary }}</em>
                }
              </span>
            </div>
            <div class="booking-command-actions">
              <button type="button" class="booking-action primary" aria-label="Save" (click)="saveCurrentTab()" [disabled]="saving || !canSaveCurrentTab()">
                {{ saving ? t('common.saving', 'Saving...') : t('common.save', 'Save') }}
              </button>
              <button type="button" class="booking-action" aria-label="Exit" (click)="backToList()">{{ t('common.exit', 'Exit') }}</button>
              <details class="booking-more-actions">
                <summary>{{ t('common.moreActions', 'More Actions') }}</summary>
                <div class="booking-more-menu">
                  @for (action of secondaryBookingActions(); track action.key) {
                    <button
                      type="button"
                      [disabled]="!action.enabled"
                      [attr.data-action]="action.key"
                      [attr.title]="action.enabled ? action.label : action.reason"
                      (click)="runBookingAction(action)"
                    >
                      {{ action.label }}
                    </button>
                  }
                </div>
              </details>
            </div>
          </section>

          <nav class="booking-section-tabs" aria-label="Booking edit sections">
            @for (tab of tabs; track tab.key) {
              <button type="button" [class.active]="isTabActive(tab)" [attr.aria-pressed]="isTabActive(tab)" (click)="selectTab(tab.key)">
                {{ tabLabel(tab) }}
              </button>
            }
          </nav>

        @if (errorMessage) {
          <section class="alert error">{{ errorMessage }}</section>
        }
        @if (selectedPaymentSummary) {
          <app-collect-payment-dialog
            [summary]="selectedPaymentSummary"
            [defaultPaymentType]="'BalancePayment'"
            [defaultAmount]="detail.booking.balanceAmount"
            (close)="selectedPaymentSummary = null"
            (completed)="paymentCompleted($event.paymentId)">
          </app-collect-payment-dialog>
        }

        @if (receipt) {
          <app-payment-receipt-dialog [receipt]="receipt" (close)="receipt = null"></app-payment-receipt-dialog>
        }

        <section class="edit-panel">
          @if (activeTab === 'summary') {
            <h2>{{ t('frontOffice.bookingEdit.tab.summary', 'Summary') }}</h2>
            <dl>
              <div><dt>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</dt><dd>{{ detail.booking.bookingNumber }}</dd></div>
              <div><dt>{{ t('frontOffice.common.hotel', 'Hotel') }}</dt><dd>{{ detail.booking.hotelName }}</dd></div>
              <div><dt>{{ t('frontOffice.newReservation.primaryGuest', 'Primary Guest') }}</dt><dd>{{ detail.booking.primaryGuestName || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.mobile', 'Mobile') }}</dt><dd>{{ detail.booking.mobileNumber || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</dt><dd>{{ label(detail.booking.bookingStatus) }}</dd></div>
              <div><dt>{{ t('payment.status', 'Payment Status') }}</dt><dd>{{ label(detail.booking.paymentStatus, 'payment') }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ detail.booking.checkInDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ detail.booking.checkoutDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(detail.booking.balanceAmount) }}</dd></div>
            </dl>
          }

          @if (isHistorySectionActive()) {
            <h2>{{ t('frontOffice.bookingEdit.tab.notes', 'Notes / Internal Remarks') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.notesSafeEdit', 'Update source reference, expected arrival, guest requests, and internal front-desk remarks.') }}</p>
            <div class="form-grid">
              <label>
                <span>{{ t('frontOffice.newReservation.sourceReferenceNumber', 'Source Reference Number') }}</span>
                <input type="text" [(ngModel)]="basic.sourceReferenceNumber" name="sourceReferenceNumber" [disabled]="!canEditBasic()" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.expectedArrivalTime', 'Expected Arrival Time') }}</span>
                <input type="time" [(ngModel)]="basic.expectedArrivalTime" name="expectedArrivalTime" [disabled]="!canEditBasic()" />
              </label>
              <label class="wide">
                <span>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</span>
                <textarea rows="4" [(ngModel)]="basic.specialRequest" name="specialRequest" [disabled]="!canEditBasic()"></textarea>
              </label>
              <label class="wide">
                <span>{{ t('frontOffice.common.internalRemarks', 'Internal Remarks') }}</span>
                <textarea rows="4" [(ngModel)]="basic.remarks" name="remarks" [disabled]="!canEditBasic()"></textarea>
              </label>
            </div>
          }

          @if (activeTab === 'guestCustomer') {
            <h2>{{ t('frontOffice.bookingEdit.tab.guestCustomer', 'Guest / Customer Details') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.customerSafeEdit', 'Safe customer contact and billing edits. Stay, room, and rate changes use the planner workflow.') }}</p>
            <div class="form-grid">
              <label>
                <span>{{ t('frontOffice.common.firstName', 'First Name') }}</span>
                <input type="text" [(ngModel)]="customer.firstName" name="customerFirstName" [disabled]="!canEditCustomer()" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.lastName', 'Last Name') }}</span>
                <input type="text" [(ngModel)]="customer.lastName" name="customerLastName" [disabled]="!canEditCustomer()" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.company', 'Company') }}</span>
                <input type="text" [(ngModel)]="customer.companyName" name="companyName" [disabled]="!canEditCustomer()" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.mobile', 'Mobile') }} <b>*</b></span>
                <input type="text" [(ngModel)]="customer.mobileNumber" name="customerMobile" [disabled]="!canEditCustomer()" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.email', 'Email') }}</span>
                <input type="email" [(ngModel)]="customer.email" name="customerEmail" [disabled]="!canEditCustomer()" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.taxNo', 'Tax No') }}</span>
                <input type="text" [(ngModel)]="customer.taxRegistrationNumber" name="taxRegistrationNumber" [disabled]="!canEditCustomer()" />
              </label>
              <label>
                <span>{{ t('frontOffice.common.billingName', 'Billing Name') }}</span>
                <input type="text" [(ngModel)]="customer.billingName" name="billingName" [disabled]="!canEditCustomer()" />
              </label>
              <label>
                <span>{{ t('frontOffice.newReservation.sourceReferenceNumber', 'Source Reference Number') }}</span>
                <input type="text" [(ngModel)]="customer.sourceReferenceNumber" name="customerSourceReferenceNumber" [disabled]="!canEditCustomer()" />
              </label>
              <label class="wide">
                <span>{{ t('frontOffice.common.billingAddress', 'Billing Address') }}</span>
                <textarea rows="3" [(ngModel)]="customer.billingAddress" name="billingAddress" [disabled]="!canEditCustomer()"></textarea>
              </label>
            </div>
          }

          @if (activeTab === 'guestCustomer') {
            <h2>{{ t('frontOffice.bookingEdit.guests', 'Guests') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.guestsSafeEdit', 'Update guest identity, document proof, address, vehicle, and front-desk remarks.') }}</p>
            <div class="form-grid">
              <label>
                <span>{{ t('frontOffice.common.vehicleNumber', 'Vehicle Number') }}</span>
                <input type="text" [(ngModel)]="guestEdit.vehicleNumber" name="vehicleNumber" [disabled]="!canEditGuests()" />
              </label>
              <label class="wide">
                <span>{{ t('frontOffice.common.checkInRemarks', 'Check-in Remarks') }}</span>
                <textarea rows="2" [(ngModel)]="guestEdit.checkInRemarks" name="checkInRemarks" [disabled]="!canEditGuests()"></textarea>
              </label>
            </div>
            <div class="guest-edit-list">
              @for (guest of guestEdit.guests; track guest.bookingGuestId; let index = $index) {
                <article class="guest-edit-card">
                  <header>
                    <strong>{{ guest.isPrimaryGuest ? t('frontOffice.common.primaryGuest', 'Primary Guest') : t('frontOffice.common.guest', 'Guest') }}</strong>
                    <label class="inline-check">
                      <input type="checkbox" [(ngModel)]="guest.identityVerified" name="identityVerified{{ index }}" [disabled]="!canEditGuests()" />
                      <span>{{ t('frontOffice.common.identityVerified', 'Identity Verified') }}</span>
                    </label>
                  </header>
                  <div class="form-grid three">
                    <label>
                      <span>{{ t('frontOffice.common.firstName', 'First Name') }} <b>*</b></span>
                      <input type="text" [(ngModel)]="guest.firstName" name="guestFirst{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.lastName', 'Last Name') }}</span>
                      <input type="text" [(ngModel)]="guest.lastName" name="guestLast{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.mobile', 'Mobile') }}</span>
                      <input type="text" [(ngModel)]="guest.mobileNumber" name="guestMobile{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.email', 'Email') }}</span>
                      <input type="email" [(ngModel)]="guest.email" name="guestEmail{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.gender', 'Gender') }}</span>
                      <select [(ngModel)]="guest.gender" name="guestGender{{ index }}" [disabled]="!canEditGuests()">
                        <option [ngValue]="null">{{ t('common.select', 'Select') }}</option>
                        <option value="Male">{{ t('frontOffice.gender.male', 'Male') }}</option>
                        <option value="Female">{{ t('frontOffice.gender.female', 'Female') }}</option>
                        <option value="Other">{{ t('frontOffice.gender.other', 'Other') }}</option>
                        <option value="PreferNotToSay">{{ t('frontOffice.gender.preferNotToSay', 'Prefer not to say') }}</option>
                      </select>
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.dateOfBirth', 'Date of Birth') }}</span>
                      <input type="date" [(ngModel)]="guest.dateOfBirth" name="guestDob{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.nationality', 'Nationality') }}</span>
                      <input type="text" [(ngModel)]="guest.nationality" name="guestNationality{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.documentType', 'Document Type') }}</span>
                      <select [(ngModel)]="guest.documentTypeId" name="guestDocumentType{{ index }}" [disabled]="!canEditGuests()">
                        <option [ngValue]="null">{{ t('frontOffice.common.selectDocument', 'Select document') }}</option>
                        @for (documentType of documentTypes; track documentType.id) {
                          <option [ngValue]="documentType.id">{{ documentType.documentTypeName }}</option>
                        }
                      </select>
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.documentNumber', 'Document Number') }}</span>
                      <input type="text" [(ngModel)]="guest.documentNumber" name="guestDocumentNumber{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <div class="document-upload">
                      <span>{{ t('frontOffice.walkIn.uploadIdProof', 'Upload ID Proof') }}</span>
                      <strong>{{ guestDocumentLabel(guest) }}</strong>
                      <div>
                        @if (guest.documentFileUrl) {
                          <button type="button" class="secondary-btn" (click)="viewGuestDocument(guest)">{{ t('common.view', 'View') }}</button>
                        }
                        <label class="file-btn">
                          {{ guest.documentFileUrl ? t('common.replace', 'Replace') : t('common.upload', 'Upload') }}
                          <input type="file" accept=".pdf,.jpg,.jpeg,.png,.webp" (change)="uploadGuestDocument($event, guest)" [disabled]="!canEditGuests() || uploadingGuestId === guest.guestId" />
                        </label>
                      </div>
                    </div>
                    <label>
                      <span>{{ t('frontOffice.common.city', 'City') }}</span>
                      <input type="text" [(ngModel)]="guest.city" name="guestCity{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.state', 'State') }}</span>
                      <input type="text" [(ngModel)]="guest.state" name="guestState{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <label>
                      <span>{{ t('frontOffice.common.country', 'Country') }}</span>
                      <input type="text" [(ngModel)]="guest.country" name="guestCountry{{ index }}" [disabled]="!canEditGuests()" />
                    </label>
                    <label class="wide">
                      <span>{{ t('frontOffice.common.address', 'Address') }}</span>
                      <textarea rows="2" [(ngModel)]="guest.addressLine" name="guestAddress{{ index }}" [disabled]="!canEditGuests()"></textarea>
                    </label>
                    <label class="wide">
                      <span>{{ t('frontOffice.common.remarks', 'Remarks') }}</span>
                      <textarea rows="2" [(ngModel)]="guest.remarks" name="guestRemarks{{ index }}" [disabled]="!canEditGuests()"></textarea>
                    </label>
                  </div>
                </article>
              }
            </div>
          }

          @if (activeTab === 'stay') {
            <h2>{{ t('frontOffice.bookingEdit.tab.stay', 'Stay & Room Details') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.stayPlannerOnly', 'Room moves, date changes, and rate changes are controlled through planner workflows so inventory, assignments, and pricing stay consistent.') }}</p>
            <dl>
              <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ detail.booking.checkInDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ detail.booking.checkoutDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ detail.booking.totalNights }}</dd></div>
              <div><dt>{{ t('frontOffice.bookingEdit.roomSummary', 'Room Summary') }}</dt><dd>{{ detail.booking.roomSummary }}</dd></div>
            </dl>
            <section class="workflow-panel" aria-label="Stay modification preview">
              <header class="workflow-panel-header">
                <div>
                  <h3>{{ t('frontOffice.bookingEdit.modifyStayPreview', 'Modify Stay Preview') }}</h3>
                  <p>{{ t('frontOffice.bookingEdit.modifyStayPreviewHint', 'Preview date, room, guest, and payment impact before any stay change is applied.') }}</p>
                </div>
                <span class="badge">{{ t('frontOffice.bookingEdit.previewOnly', 'Preview only') }}</span>
              </header>
              <div class="form-grid three">
                <label>
                  <span>{{ t('frontOffice.common.checkIn', 'Check-in') }}</span>
                  <input type="date" [(ngModel)]="stayModification.checkInDate" name="modCheckInDate" [disabled]="!canModifyStay()" />
                </label>
                <label>
                  <span>{{ t('frontOffice.common.checkout', 'Checkout') }}</span>
                  <input type="date" [(ngModel)]="stayModification.checkoutDate" name="modCheckoutDate" [disabled]="!canModifyStay()" />
                </label>
                <label>
                  <span>{{ t('frontOffice.common.rooms', 'Rooms') }}</span>
                  <input type="number" min="1" [(ngModel)]="stayModification.numberOfRooms" name="modNumberOfRooms" [disabled]="!canModifyStay()" />
                </label>
                <label>
                  <span>{{ t('roomMaster.roomType', 'Room Type') }}</span>
                  <select [(ngModel)]="stayModification.roomTypeId" name="modRoomTypeId" [disabled]="!canModifyStay()">
                    @for (roomLine of uniqueRoomLines('roomTypeId'); track roomLine.roomTypeId) {
                      <option [ngValue]="roomLine.roomTypeId">{{ roomLine.roomTypeName || roomLine.roomTypeId }}</option>
                    }
                  </select>
                </label>
                <label>
                  <span>{{ t('ratePlanMaster.title', 'Rate Plan') }}</span>
                  <select [(ngModel)]="stayModification.ratePlanId" name="modRatePlanId" [disabled]="!canModifyStay()">
                    @for (roomLine of uniqueRoomLines('ratePlanId'); track roomLine.ratePlanId) {
                      <option [ngValue]="roomLine.ratePlanId">{{ roomLine.ratePlanName || roomLine.ratePlanId }}</option>
                    }
                  </select>
                </label>
                <label>
                  <span>{{ t('frontOffice.common.adults', 'Adults') }}</span>
                  <input type="number" min="0" [(ngModel)]="stayModification.adults" name="modAdults" [disabled]="!canModifyStay()" />
                </label>
                <label>
                  <span>{{ t('frontOffice.common.children', 'Children') }}</span>
                  <input type="number" min="0" [(ngModel)]="stayModification.children" name="modChildren" [disabled]="!canModifyStay()" />
                </label>
                <label class="wide">
                  <span>{{ t('frontOffice.common.reason', 'Reason') }} <b>*</b></span>
                  <textarea rows="2" [(ngModel)]="stayModification.reason" name="modReason" [disabled]="!canModifyStay()"></textarea>
                </label>
              </div>
              <div class="workflow-actions">
                <button type="button" class="primary-btn" data-testid="preview-modification" (click)="previewStayModification()" [disabled]="quotingModification || !canPreviewStayModification()">
                  {{ quotingModification ? t('common.loading', 'Loading...') : t('frontOffice.bookingEdit.previewImpact', 'Preview Impact') }}
                </button>
                <button type="button" class="secondary-btn" (click)="resetStayModification()" [disabled]="quotingModification">
                  {{ t('common.reset', 'Reset') }}
                </button>
                <button type="button" class="secondary-btn" data-testid="apply-modification" (click)="applyStayModification()" [disabled]="quotingModification || applyingModification || !canApplyStayModification()">
                  {{ applyingModification ? t('frontOffice.bookingEdit.applyingStayChange', 'Applying...') : t('frontOffice.bookingEdit.applyStayChange', 'Apply Stay Change') }}
                </button>
              </div>
              @if (modificationQuote) {
                <section class="impact-panel" data-testid="modification-impact">
                  <h3>{{ t('frontOffice.bookingEdit.impactSummary', 'Impact Summary') }}</h3>
                  <dl>
                    <div><dt>{{ t('frontOffice.bookingEdit.oldStay', 'Old Stay') }}</dt><dd>{{ modificationQuote.oldStay.checkInDate }} to {{ modificationQuote.oldStay.checkoutDate }} ({{ modificationQuote.oldStay.totalNights }} {{ t('frontOffice.common.nights', 'nights') }})</dd></div>
                    <div><dt>{{ t('frontOffice.bookingEdit.newStay', 'New Stay') }}</dt><dd>{{ modificationQuote.newStay.checkInDate }} to {{ modificationQuote.newStay.checkoutDate }} ({{ modificationQuote.newStay.totalNights }} {{ t('frontOffice.common.nights', 'nights') }})</dd></div>
                    <div><dt>{{ t('frontOffice.bookingEdit.oldAmount', 'Old Amount') }}</dt><dd>{{ money(modificationQuote.oldTotalAmount) }}</dd></div>
                    <div><dt>{{ t('frontOffice.bookingEdit.newAmount', 'New Amount') }}</dt><dd>{{ money(modificationQuote.newTotalAmount) }}</dd></div>
                    <div><dt>{{ t('frontOffice.bookingEdit.difference', 'Difference') }}</dt><dd>{{ signedMoney(modificationQuote.differenceAmount) }}</dd></div>
                    <div><dt>{{ t('frontOffice.bookingEdit.balanceImpact', 'Balance Impact') }}</dt><dd>{{ signedMoney(modificationQuote.balanceDifferenceAmount) }}</dd></div>
                    <div><dt>{{ t('frontOffice.noShowPending.refundDue', 'Refund Due') }}</dt><dd>{{ money(modificationQuote.refundDueAmount) }}</dd></div>
                    <div><dt>{{ t('frontOffice.bookingEdit.availabilityStatus', 'Availability') }}</dt><dd>{{ label(modificationQuote.availabilityStatus) }}</dd></div>
                  </dl>
                  @if (modificationQuote.warnings.length) {
                    <ul class="impact-warnings">
                      @for (warning of modificationQuote.warnings; track warning) {
                        <li>{{ warning }}</li>
                      }
                    </ul>
                  }
                </section>
              }
            </section>
            <h2>{{ t('frontOffice.bookingDetail.assignedRooms', 'Assigned Rooms') }}</h2>
            <div class="table-wrap compact">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.room', 'Room') }}</th><th>{{ t('roomMaster.roomType', 'Room Type') }}</th><th>{{ t('frontOffice.common.floor', 'Floor') }}</th><th>{{ t('frontOffice.common.guest', 'Guest') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th></tr></thead>
                <tbody>
                  @for (assignment of detail.roomAssignments; track assignment.assignmentId) {
                    <tr><td>{{ assignment.roomNumber }}</td><td>{{ assignment.roomTypeName || '--' }}</td><td>{{ assignment.floorName || '--' }}</td><td>{{ assignment.guestName || '--' }}</td><td>{{ label(assignment.assignmentStatus, 'room') }}</td></tr>
                  }
                  @if (!detail.roomAssignments.length) {
                    <tr><td colspan="5">{{ t('frontOffice.bookingDetail.noAssignedRooms', 'No physical room assigned yet.') }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (isChargesSectionActive()) {
            <h2>{{ t('frontOffice.bookingEdit.tab.rates', 'Rates & Charges') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.priceReadonly', 'Financial fields are readonly. Backend recalculation is required for major modifications.') }}</p>
            <dl>
              <div><dt>{{ t('frontOffice.common.roomCharges', 'Room Charges') }}</dt><dd>{{ money(folio ? folio.summary.roomCharges : detail.booking.subtotalAmount, folioCurrency()) }}</dd></div>
              <div><dt>{{ t('billingPayments.extraCharges', 'Extra Charges') }}</dt><dd>{{ money(folio ? folio.summary.extraCharges : 0, folioCurrency()) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.tax', 'Tax') }}</dt><dd>{{ money(folio ? folio.summary.taxAmount : detail.booking.taxAmount, folioCurrency()) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.discount', 'Discount') }}</dt><dd>{{ money(folio ? folio.summary.discountAmount : detail.booking.discountAmount, folioCurrency()) }}</dd></div>
              <div><dt>{{ t('billingPayments.totalCharges', 'Total Charges') }}</dt><dd>{{ money(folio?.summary?.totalCharges ?? detail.booking.grandTotalAmount, folioCurrency()) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.paid', 'Paid') }}</dt><dd>{{ money(folio?.summary?.payments ?? detail.booking.paidAmount, folioCurrency()) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(folio?.summary?.balance ?? detail.booking.balanceAmount, folioCurrency()) }}</dd></div>
              <div><dt>{{ t('frontOffice.noShowPending.refundDue', 'Refund Due') }}</dt><dd>{{ money(detail.booking.refundDueAmount) }}</dd></div>
            </dl>
          }

          @if (isChargesSectionActive() && canViewFolio()) {
            <h2>{{ t('frontOffice.bookingEdit.folioLineItems', 'Folio Line Items') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.folioReadonly', 'Folio and invoice state are read-only from Booking Edit.') }}</p>
            @if (folioLoading) {
              <section class="inline-status">{{ t('common.loading', 'Loading') }}</section>
            } @else if (folioErrorMessage) {
              <section class="inline-status warning">{{ folioErrorMessage }}</section>
            }
            <h3>{{ t('frontOffice.common.roomCharges', 'Room Charges') }}</h3>
            <div class="table-wrap compact">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.date', 'Date') }}</th><th>{{ t('common.description', 'Description') }}</th><th>{{ t('frontOffice.common.rate', 'Rate') }}</th><th>{{ t('frontOffice.common.discount', 'Discount') }}</th><th>{{ t('frontOffice.common.tax', 'Tax') }}</th><th>{{ t('frontOffice.common.amount', 'Amount') }}</th></tr></thead>
                <tbody>
                  @for (charge of folio?.roomCharges ?? []; track charge.stayDate + charge.description) {
                    <tr><td>{{ charge.stayDate | date: 'dd-MMM-yyyy' }}</td><td>{{ charge.description || '--' }}</td><td>{{ money(charge.roomRate, folioCurrency()) }}</td><td>{{ money(charge.discountAmount, folioCurrency()) }}</td><td>{{ money(charge.taxAmount, folioCurrency()) }}</td><td>{{ money(charge.totalAmount, folioCurrency()) }}</td></tr>
                  } @empty {
                    <tr><td colspan="6">{{ t('frontOffice.bookingEdit.noRoomChargeLines', 'No room charge line items found.') }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
            <h3>{{ t('billingPayments.charges', 'Charges') }}</h3>
            <div class="table-wrap compact">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.date', 'Date') }}</th><th>{{ t('billingPayments.chargeType', 'Charge Type') }}</th><th>{{ t('common.description', 'Description') }}</th><th>{{ t('billingPayments.qty', 'Qty') }}</th><th>{{ t('billingPayments.unit', 'Unit') }}</th><th>{{ t('frontOffice.common.tax', 'Tax') }}</th><th>{{ t('billingPayments.net', 'Net') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th></tr></thead>
                <tbody>
                  @for (charge of folio?.charges ?? []; track charge.chargeId) {
                    <tr><td>{{ (charge.serviceDate || charge.chargeDateUtc) | date: 'dd-MMM-yyyy' }}</td><td>{{ charge.chargeTypeName }}</td><td>{{ charge.description }}</td><td>{{ charge.quantity }}</td><td>{{ money(charge.unitAmount, folioCurrency()) }}</td><td>{{ money(charge.taxAmount, folioCurrency()) }}</td><td>{{ money(charge.netAmount, folioCurrency()) }}</td><td>{{ label(charge.chargeStatus, 'payment') }}</td></tr>
                  } @empty {
                    <tr><td colspan="8">{{ t('billingPayments.guestFolio.noCharges', 'No extra charges posted.') }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (isChargesSectionActive()) {
            <h2>{{ t('frontOffice.bookingEdit.tab.payments', 'Payments') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.paymentActionHint', 'Payments are posted through the billing flow.') }}</p>
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.receipt', 'Receipt') }}</th><th>{{ t('frontOffice.common.type', 'Type') }}</th><th>{{ t('frontOffice.common.mode', 'Mode') }}</th><th>{{ t('billingPayments.direction', 'Direction') }}</th><th>{{ t('frontOffice.common.amount', 'Amount') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th><th>{{ t('billingPayments.paidOn', 'Paid On') }}</th></tr></thead>
                <tbody>
                  @for (payment of folioPayments(); track folioPaymentId(payment)) {
                    <tr><td>{{ payment.receiptNumber || '--' }}</td><td>{{ payment.paymentType }}</td><td>{{ payment.paymentMethod }}</td><td>{{ payment.paymentDirection }}</td><td>{{ money(payment.amount, folioCurrency()) }}</td><td>{{ label(payment.paymentStatus, 'payment') }}</td><td>{{ payment.paidOnUtc ? (payment.paidOnUtc | date: 'dd-MMM-yyyy') : '--' }}</td></tr>
                  } @empty {
                    <tr><td colspan="7">{{ t('billingPayments.guestFolio.noPayments', 'No payments recorded.') }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (isChargesSectionActive() && canViewFolio()) {
            <h2>{{ t('frontOffice.bookingEdit.tab.folio', 'Folio') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.folioReadonly', 'Folio and invoice state are read-only from Booking Edit.') }}</p>
            <dl>
              <div><dt>{{ t('frontOffice.bookingDetail.folioStatus', 'Folio Status') }}</dt><dd>{{ detail.booking.folioStatus || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.bookingDetail.invoiceStatus', 'Invoice Status') }}</dt><dd>{{ detail.booking.invoiceStatus || '--' }}</dd></div>
              <div><dt>{{ t('billingPayments.folioNumber', 'Folio Number') }}</dt><dd>{{ folio?.folioNumber || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</dt><dd>{{ money(folio?.summary?.totalCharges ?? detail.booking.grandTotalAmount, folioCurrency()) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.paid', 'Paid') }}</dt><dd>{{ money(folio?.summary?.payments ?? detail.booking.paidAmount, folioCurrency()) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(folio?.summary?.balance ?? detail.booking.balanceAmount, folioCurrency()) }}</dd></div>
            </dl>
          }

          @if (isSourceSectionActive()) {
            <h2>{{ t('frontOffice.bookingEdit.tab.documents', 'Documents') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.documentsReadonly', 'Uploaded guest documents are reviewed here; document mutation stays with guest identity workflows.') }}</p>
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.type', 'Type') }}</th><th>{{ t('frontOffice.common.number', 'Number') }}</th><th>{{ t('frontOffice.common.file', 'File') }}</th><th>{{ t('frontOffice.common.verified', 'Verified') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th></tr></thead>
                <tbody>
                  @for (document of detail.documents; track document.documentId) {
                    <tr><td>{{ document.documentTypeName || '--' }}</td><td>{{ document.documentNumber || '--' }}</td><td>{{ document.fileName || document.fileUrl || '--' }}</td><td>{{ yesNo(document.verified) }}</td><td>{{ document.status }}</td></tr>
                  }
                  @if (!detail.documents.length) {
                    <tr><td colspan="5">{{ t('frontOffice.bookingEdit.noDocuments', 'No documents uploaded yet.') }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (isSourceSectionActive()) {
            <h2>{{ t('frontOffice.bookingEdit.tab.communication', 'Communication') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.communicationReadonly', 'Communication facts are shown here; sending confirmations is controlled by server action availability.') }}</p>
            <dl>
              <div><dt>{{ t('frontOffice.common.mobile', 'Mobile') }}</dt><dd>{{ detail.booking.mobileNumber || detail.customer?.mobileNumber || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.email', 'Email') }}</dt><dd>{{ detail.booking.email || detail.customer?.email || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.expectedArrival', 'Expected Arrival') }}</dt><dd>{{ detail.booking.expectedArrivalTime || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</dt><dd>{{ detail.booking.specialRequest || '--' }}</dd></div>
            </dl>
          }

          @if (isSourceSectionActive()) {
            <h2>{{ t('frontOffice.bookingEdit.tab.source', 'OTA / Source Details') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.sourceReadonly', 'OTA and source identifiers are protected from direct edit.') }}</p>
            <dl>
              <div><dt>{{ t('frontOffice.common.bookingType', 'Booking Type') }}</dt><dd>{{ bookingTypeText(detail.booking.bookingType) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.bookingSource', 'Booking Source') }}</dt><dd>{{ detail.booking.bookingSourceName || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.newReservation.sourceReferenceNumber', 'Source Reference') }}</dt><dd>{{ detail.booking.sourceReferenceNumber || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.bookingDetail.otaSource', 'OTA Source') }}</dt><dd>{{ yesNo(!!detail.booking.hasOtaSource) }}</dd></div>
            </dl>
          }

          @if (isHistorySectionActive()) {
            <h2>{{ t('frontOffice.bookingEdit.tab.audit', 'Audit / History') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.auditReadonly', 'Booking lifecycle history is read-only from Booking Edit.') }}</p>
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('frontOffice.bookingDetail.oldStatus', 'Old Status') }}</th><th>{{ t('frontOffice.bookingDetail.newStatus', 'New Status') }}</th><th>{{ t('frontOffice.roomMove.reason', 'Reason') }}</th><th>{{ t('frontOffice.bookingDetail.changedBy', 'Changed By') }}</th><th>{{ t('frontOffice.bookingDetail.changedOn', 'Changed On') }}</th></tr></thead>
                <tbody>
                  @for (history of detail.statusHistory; track history.id) {
                    <tr><td>{{ history.oldStatus || '--' }}</td><td>{{ history.newStatus }}</td><td>{{ history.reason || '--' }}</td><td>{{ history.changedBy || '--' }}</td><td>{{ history.changedOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</td></tr>
                  }
                  @if (!detail.statusHistory.length) {
                    <tr><td colspan="5">{{ t('frontOffice.bookingEdit.noHistory', 'No status history recorded yet.') }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>
        </section>
      }
    </section>
  `,
  styles: [`
    .ops-page {
      display: flex;
      width: 100%;
      height: 100%;
      min-height: 0;
      flex-direction: column;
      background: #e9eaec;
      color: #0f1f33;
      overflow: visible;
    }

    button {
      font: inherit;
    }

    button:disabled {
      cursor: default;
      opacity: 0.52;
    }

    .edit-ribbon {
      position: relative;
      z-index: 5;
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

    .edit-ribbon--collapsed {
      height: 54px;
      min-height: 54px;
      flex-basis: 54px;
      border-bottom: 1px solid #bcc7cf;
      box-shadow: none;
    }

    .edit-ribbon-inner {
      display: flex;
      height: 100%;
      min-width: 0;
      padding-right: 22px;
    }

    .edit-ribbon-group {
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

    .edit-ribbon-group::before {
      position: absolute;
      top: 0;
      right: 10px;
      left: 10px;
      height: 2px;
      border-radius: 0 0 2px 2px;
      background: linear-gradient(90deg, rgba(0, 122, 195, 0.18) 0%, rgba(0, 122, 195, 0.05) 100%);
      content: "";
    }

    .edit-ribbon-group-save,
    .edit-ribbon-group-exit {
      min-width: 72px;
    }

    .edit-ribbon--collapsed .edit-ribbon-group {
      min-width: auto;
      height: 53px;
      align-items: center;
      gap: 5px;
      padding: 5px 7px;
    }

    .edit-ribbon--collapsed .edit-ribbon-group::before,
    .edit-ribbon--collapsed .edit-ribbon-title {
      display: none;
    }

    .edit-ribbon--collapsed .edit-ribbon-group-save,
    .edit-ribbon--collapsed .edit-ribbon-group-exit {
      min-width: auto;
    }

    .edit-ribbon-title {
      position: absolute;
      right: 0;
      bottom: 4px;
      left: 0;
      overflow: hidden;
      color: #0b5c8a;
      font-size: 11px;
      font-weight: 800;
      line-height: 1;
      text-align: center;
      text-shadow: 0 1px 0 rgba(255, 255, 255, 0.9);
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .edit-ribbon--collapsed .edit-ribbon-title {
      display: none;
    }

    .edit-ribbon-command {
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

    .edit-ribbon--collapsed .edit-ribbon-command {
      width: 46px;
      height: 44px;
      justify-content: center;
      padding: 0;
      overflow: visible;
    }

    .edit-ribbon-command-wide {
      width: 66px;
    }

    .edit-ribbon--collapsed .edit-ribbon-command-wide {
      width: 44px;
    }

    .edit-ribbon-command:hover:not(:disabled),
    .edit-ribbon-command:focus-visible {
      border-color: #c7dde9;
      background: linear-gradient(180deg, rgba(239, 247, 252, 0.98) 0%, rgba(225, 239, 248, 0.94) 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.92), 0 1px 3px rgba(15, 31, 51, 0.08);
      outline: none;
      transform: translateY(-1px);
    }

    .edit-ribbon-icon {
      display: grid;
      width: 38px;
      height: 38px;
      margin-bottom: 2px;
      place-items: center;
      border: 1px solid #b8d6e5;
      border-radius: 8px;
      background: linear-gradient(180deg, #ffffff 0%, #f5fbfd 45%, #e6f5fb 100%);
      box-shadow: inset 0 1px 0 #fff, 0 1px 1px rgba(0, 0, 0, 0.08);
    }

    .edit-ribbon--collapsed .edit-ribbon-icon {
      margin: 0;
      width: 36px;
      height: 36px;
    }

    .edit-ribbon-icon svg {
      width: 24px;
      height: 24px;
      overflow: visible;
      fill: none;
      stroke: #147fb3;
      stroke-linecap: round;
      stroke-linejoin: round;
      stroke-width: 2.1;
    }

    .edit-ribbon-icon img {
      width: 24px;
      height: 24px;
      display: block;
    }

    .edit-ribbon-icon .icon-fill {
      fill: #dff2fa;
      stroke: none;
    }

    .edit-ribbon-icon .icon-fill-green {
      fill: #e4f4eb;
    }

    .edit-ribbon-icon .icon-fill-danger {
      fill: #f3e7e3;
    }

    .edit-ribbon-icon .icon-accent {
      stroke: #31a66a;
    }

    .edit-ribbon-icon .icon-danger {
      stroke: #8f9aa1;
    }

    .edit-ribbon-command:disabled .edit-ribbon-icon {
      border-color: #dbe3e8;
      background: linear-gradient(180deg, #ffffff 0%, #f4f7f9 100%);
      filter: grayscale(0.18) saturate(0.35);
    }

    .edit-ribbon-label {
      display: block;
      width: 100%;
      min-height: 24px;
      overflow: hidden;
      color: #112d46;
      font-size: 10px;
      font-weight: 700;
      line-height: 12px;
      overflow-wrap: anywhere;
      text-align: center;
    }

    .edit-ribbon--collapsed .edit-ribbon-label {
      display: none;
    }

    .edit-ribbon-toggle {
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

    .edit-ribbon-toggle span {
      position: absolute;
      top: 3px;
      left: 50%;
      width: 0;
      height: 0;
      border-right: 4px solid transparent;
      border-bottom: 5px solid #007ac3;
      border-left: 4px solid transparent;
      transform: translateX(-50%);
    }

    .edit-ribbon-toggle--collapsed span {
      top: 23px;
      border-top: 5px solid #007ac3;
      border-bottom: 0;
    }

    .edit-ribbon--collapsed .edit-ribbon-toggle {
      top: 0;
      bottom: auto;
      height: 53px;
      border-left: 1px solid #d7e1e7;
      background: linear-gradient(180deg, #fafcfd 0%, #f1f5f8 100%);
    }

    .edit-ribbon-toggle:hover,
    .edit-ribbon-toggle:focus-visible {
      background: #edf5f9;
      outline: 2px solid #0097c9;
      outline-offset: -2px;
    }

    .edit-content {
      display: grid;
      align-content: start;
      grid-auto-rows: max-content;
      min-height: 0;
      flex: 1 1 auto;
      gap: 10px;
      overflow: auto;
      padding: 10px 12px 18px;
      background: #e9eaec;
    }

    .edit-heading {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      min-height: 44px;
    }

    .edit-heading-copy { display: grid; gap: 4px; min-width: 0; }
    .edit-heading-status { display: inline-flex; align-items: center; gap: 8px; flex-wrap: wrap; justify-content: flex-end; }
    h1 { margin: 0; color: #031c38; font-size: 24px; font-weight: 600; text-transform: none; }
    h2 { margin: 0 0 10px; color: #102a43; font-size: 16px; }
    h3 { margin: 0; color: #102a43; font-size: 14px; }
    .edit-heading p { margin: 0; color: #52657a; font-size: 13px; font-weight: 700; }
    .edit-heading p strong { color: #0b2742; }
    .booking-action-bar { display: grid; grid-template-columns: minmax(260px, 1fr) auto; gap: 12px; align-items: center; min-height: 46px; border: 1px solid #bfc3c6; border-top: 2px solid #0b6fa4; background: #f7f7f7; padding: 7px 10px; }
    .booking-command-context { display: grid; gap: 3px; min-width: 0; }
    .booking-command-context strong { color: #111; font-size: 13px; font-weight: 800; overflow-wrap: anywhere; }
    .booking-command-context span { overflow: hidden; color: #4f5d66; font-size: 12px; font-weight: 700; text-overflow: ellipsis; white-space: nowrap; }
    .booking-command-context em { display: inline-flex; margin-left: 8px; font-style: normal; color: #0f766e; }
    .booking-command-actions { display: flex; gap: 7px; flex-wrap: wrap; justify-content: flex-end; min-width: 0; }
    .booking-action, .booking-more-actions summary, .booking-more-menu button { display: inline-flex; align-items: center; justify-content: center; min-height: 30px; border: 1px solid #aeb4b8; background: #fff; color: #002b4c; padding: 0 10px; font-size: 11px; font-weight: 800; line-height: 1; cursor: pointer; white-space: nowrap; }
    .booking-action:hover:not(:disabled), .booking-more-actions summary:hover, .booking-more-menu button:hover:not(:disabled) { border-color: #7fa8bf; background: #eaf6fd; }
    .booking-action.primary { border-color: #8dbed8; background: #eff8ff; color: #0a5e8d; }
    .booking-more-actions { position: relative; }
    .booking-more-actions summary { list-style: none; }
    .booking-more-actions summary::-webkit-details-marker { display: none; }
    .booking-more-actions summary::after { content: "\\25BE"; margin-left: 7px; color: #4f5d66; font-size: 10px; }
    .booking-more-actions[open] summary::after { content: "\\25B4"; }
    .booking-more-menu { position: absolute; right: 0; top: calc(100% + 6px); z-index: 20; display: grid; gap: 4px; min-width: 190px; border: 1px solid #bfc3c6; background: #fff; padding: 6px; box-shadow: 0 12px 26px rgba(15, 31, 51, .18); }
    .booking-more-menu button { justify-content: flex-start; width: 100%; border-color: transparent; background: #fff; color: #111; }
    .booking-section-tabs { display: flex; align-items: stretch; gap: 0; min-height: 34px; border: 1px solid #bfc3c6; border-bottom: 0; background: #f7f7f7; overflow-x: auto; scrollbar-width: thin; }
    .booking-section-tabs button { min-width: 138px; min-height: 34px; border: 0; border-right: 1px solid #bfc3c6; background: #f7f7f7; color: #111; padding: 0 12px; font-size: 12px; font-weight: 800; cursor: pointer; white-space: nowrap; }
    .booking-section-tabs button:hover { background: #eaf6fd; }
    .booking-section-tabs button.active { border-top: 2px solid #0b6fa4; background: #fff; color: #0a5e8d; }
    .primary-btn, .secondary-btn { min-height: 34px; border: 0; border-bottom: 3px solid #d9a441; padding: 0 12px; font-weight: 800; cursor: pointer; }
    .primary-btn { background: #062c55; color: #fff; }
    .collect-btn { background: #146c57; border-bottom-color: #d9a441; }
    .secondary-btn { background: #e8eef5; color: #23364d; border-bottom-color: #8fa1b5; }
    .badge { display: inline-flex; border: 1px solid #cbd5e1; background: #eef2f7; padding: 4px 7px; font-size: 12px; font-weight: 800; }
    .badge.booking { border-color: #bfdbfe; background: #eff6ff; color: #1e3a8a; }
    .badge.payment { border-color: #bbf7d0; background: #f0fdf4; color: #166534; }
    .edit-panel { border: 1px solid #cbd5e1; background: #fff; padding: 14px; }
    .form-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; }
    .form-grid.three { grid-template-columns: repeat(3, minmax(0, 1fr)); }
    .wide { grid-column: 1 / -1; }
    label { display: grid; gap: 5px; color: #475569; font-size: 12px; font-weight: 700; }
    input, select, textarea { width: 100%; border: 1px solid #b7c2d0; background: #fff; padding: 9px 10px; font: inherit; font-size: 13px; box-sizing: border-box; }
    textarea { resize: vertical; }
    .alert { border: 1px solid; padding: 12px; font-weight: 800; }
    .alert.error { border-color: #fecaca; background: #fef2f2; color: #991b1b; }
    .alert.success { border-color: #86efac; background: #f0fdf4; color: #166534; }
    .muted { color: #64748b; margin-top: 0; }
    .guest-edit-list { display: grid; gap: 12px; }
    .guest-edit-card { border: 1px solid #d8e0ea; background: #fbfcfe; padding: 12px; }
    .guest-edit-card header { display: flex; justify-content: space-between; gap: 12px; align-items: center; margin-bottom: 10px; }
    .guest-edit-card header strong { color: #102a43; }
    .inline-check { display: inline-flex; grid-auto-flow: column; grid-auto-columns: max-content; align-items: center; gap: 7px; }
    .inline-check input { width: auto; }
    .document-upload { display: grid; gap: 5px; color: #475569; font-size: 12px; font-weight: 700; }
    .document-upload strong { min-height: 34px; display: flex; align-items: center; border: 1px solid #d8e0ea; background: #fff; padding: 0 10px; color: #0f172a; overflow-wrap: anywhere; }
    .document-upload div { display: flex; gap: 8px; flex-wrap: wrap; }
    .file-btn { display: inline-flex; align-items: center; justify-content: center; min-height: 34px; border: 0; border-bottom: 3px solid #8fa1b5; background: #e8eef5; color: #23364d; padding: 0 12px; font-weight: 800; cursor: pointer; }
    .file-btn input { display: none; }
    dl { display: grid; margin: 0; border: 1px solid #bfc3c6; padding: 0; background: #fff; color: #111; font-size: 12px; }
    dl div { display: grid; min-height: 34px; grid-template-columns: 150px 1fr; gap: 10px; align-items: center; border-bottom: 1px solid #bfc3c6; padding: 0 10px; background: #fff; }
    dl div:nth-child(even) { background: #f3f3f3; }
    dl div:hover { background: #eaf6fd; }
    dl div:last-child { border-bottom: 0; }
    dt { color: #4f5d66; font-weight: 700; }
    dd { margin: 0; overflow: hidden; color: #111; font-weight: 600; text-overflow: ellipsis; white-space: nowrap; }
    .workflow-panel { display: grid; gap: 12px; margin: 14px 0; border: 1px solid #d8e0ea; background: #f8fafc; padding: 12px; }
    .workflow-panel-header { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; }
    .workflow-panel-header p { margin: 4px 0 0; color: #64748b; font-size: 13px; font-weight: 700; }
    .workflow-actions { display: flex; gap: 8px; flex-wrap: wrap; }
    .workflow-actions button:disabled { cursor: not-allowed; opacity: .62; }
    .impact-panel { display: grid; gap: 10px; border-top: 1px solid #d8e0ea; padding-top: 12px; }
    .impact-warnings { margin: 0; padding-left: 18px; color: #92400e; font-weight: 700; }
    .impact-warnings li + li { margin-top: 4px; }
    h3 { margin: 14px 0 6px; color: #062c55; font-size: 13px; font-weight: 800; }
    .inline-status { margin: 8px 0; border: 1px solid #bfc3c6; background: #fff; padding: 8px 10px; color: #005a8f; font-size: 12px; font-weight: 800; }
    .inline-status.warning { border-color: #f0b6a9; background: #fff3f0; color: #9a3412; }
    .table-wrap { overflow: auto; border: 0; border-radius: 0; background: #fff; scrollbar-color: #8da9b8 #edf2f5; scrollbar-width: thin; }
    .table-wrap::-webkit-scrollbar { width: 10px; height: 10px; }
    .table-wrap::-webkit-scrollbar-track { background: #edf2f5; }
    .table-wrap::-webkit-scrollbar-thumb { border: 2px solid #edf2f5; border-radius: 999px; background: #8da9b8; }
    .table-wrap.compact { max-height: 240px; margin-top: 10px; }
    table { width: 100%; border-collapse: collapse; table-layout: fixed; background: #fff; color: #111; font-size: 11px; }
    th { height: 38px; padding: 0 10px; border-right: 1px solid #bfc3c6; border-bottom: 1px solid #bfc3c6; background: #f7f7f7; color: #111; font-weight: 700; text-align: left; vertical-align: middle; white-space: nowrap; }
    td { height: 34px; padding: 0 10px; overflow: hidden; border-right: 1px solid #bfc3c6; border-bottom: 1px solid #bfc3c6; color: #111; font-weight: 400; text-overflow: ellipsis; vertical-align: middle; white-space: nowrap; }
    th:last-child, td:last-child { border-right: 0; }
    tbody tr { background: #fff; }
    tbody tr:nth-child(even) { background: #f3f3f3; }
    tbody tr:hover { background: #eaf6fd; }
    .loading-row { min-height: 360px; display: grid; place-items: center; }
    .loading-row span { width: 28px; height: 28px; border: 3px solid #cbd5e1; border-top-color: #062c55; border-radius: 50%; animation: spin .8s linear infinite; }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 900px) { .form-grid.three { grid-template-columns: repeat(2, minmax(0, 1fr)); } .booking-action-bar { grid-template-columns: 1fr; } .booking-command-actions { justify-content: flex-start; } }
    @media (max-width: 720px) { .edit-heading, .form-grid, .form-grid.three { display: grid; grid-template-columns: 1fr; } .wide { grid-column: auto; } .guest-edit-card header { align-items: flex-start; flex-direction: column; } }
  `],
})
export class BookingEditPageComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly bookingApi = inject(BookingOperationsService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly guestCustomerApi = inject(GuestCustomerService);
  private readonly folioApi = inject(GuestFolioService);
  private readonly auth = inject(AuthService);
  private readonly walkInApi = inject(WalkInBookingService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly translations = inject(TranslationService);
  private readonly headerNotifications = inject(HeaderOperationNotificationService);

  detail: BookingOperationsDetail | null = null;
  basic: BookingBasicEditRequest = { rowVersion: '' };
  customer: BookingCustomerEditRequest = { bookingRowVersion: '', customerRowVersion: '' };
  guestEdit: BookingGuestEditRequest = { bookingRowVersion: '', guests: [] };
  stayModification: StayModificationDraft = emptyStayModificationDraft();
  modificationQuote: BookingModificationQuoteResponse | null = null;
  folio: GuestFolioDetail | null = null;
  documentTypes: DocumentType[] = [];
  selectedPaymentSummary: PaymentSummary | null = null;
  receipt: PaymentReceipt | null = null;
  uploadingGuestId: string | null = null;
  loading = true;
  saving = false;
  quotingModification = false;
  applyingModification = false;
  folioLoading = false;
  folioErrorMessage = '';
  errorMessage = '';
  activeTab: EditTab = 'summary';
  private unregisterShellFilters: (() => void) | null = null;
  private savedBasicJson = '';
  private savedCustomerJson = '';
  private savedGuestJson = '';
  private modificationQuoteRequestJson = '';
  private folioRequestBookingId = '';
  readonly tabs: BookingSectionTab[] = [
    { key: 'summary', label: 'Summary' },
    { key: 'stay', label: 'Stay & Rooms' },
    { key: 'guestCustomer', label: 'Guest & Customer' },
    { key: 'rates', label: 'Charges & Payments', aliases: ['payments', 'folio'] },
    { key: 'source', label: 'Source & Communication', aliases: ['documents', 'communication'] },
    { key: 'notes', label: 'Notes & History', aliases: ['audit'] },
  ];

  ngOnInit() {
    this.activeTab = editTabFromQuery(this.route.snapshot.queryParamMap.get('tab'));
    this.shellTabStrip.clear();
    this.loadDocumentTypes();
    const bookingId = this.route.snapshot.paramMap.get('bookingId');
    if (!bookingId) {
      this.errorMessage = this.t('validation.bookingIdRequired', 'Booking id is required.');
      this.loading = false;
      return;
    }
    this.bookingApi.detail(bookingId).subscribe({
      next: detail => {
        this.setDetail(detail);
        this.ensureFolioLoaded();
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingDetail.loadFailed', 'Unable to load booking.'));
        this.loading = false;
      },
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
    this.shellTabStrip.clear();
  }

  selectTab(tab: EditTab) {
    this.activeTab = tab;
    this.ensureFolioLoaded();
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { tab },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  saveBasic() {
    if (!this.detail || !this.canEditNotes()) return;
    this.errorMessage = '';
    this.headerNotifications.clear();
    this.saving = true;
    this.bookingApi.updateBasic(this.detail.booking.bookingId, this.basic).subscribe({
      next: detail => {
        this.setDetail(detail);
        this.headerNotifications.success(this.t('frontOffice.bookingEdit.saved', 'Booking changes saved.'));
        this.saving = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingEdit.saveFailed', 'Booking could not be saved.'));
        this.saving = false;
      },
    });
  }

  canEditBasic() {
    return this.canEditNotes();
  }

  canEditNotes() {
    const permissions = this.detail?.permissions;
    return Boolean(permissions?.canEditNotes || permissions?.canEdit);
  }

  canEditCustomer() {
    const permissions = this.detail?.permissions;
    return Boolean(permissions?.canModifyCustomer || permissions?.canEdit);
  }

  canEditGuests() {
    const permissions = this.detail?.permissions;
    return Boolean(permissions?.canEditGuestIdentity || permissions?.canModifyGuest || permissions?.canEdit);
  }

  canCollectBalance() {
    return Boolean(this.detail?.permissions.canCollectPayment && Number(this.detail.booking.balanceAmount || 0) > 0);
  }

  canModifyStay() {
    return Boolean(this.detail?.permissions.canModifyStay);
  }

  canPreviewStayModification() {
    return Boolean(
      this.detail
      && this.canModifyStay()
      && this.stayModification.checkInDate
      && this.stayModification.checkoutDate
      && this.stayModification.roomTypeId
      && this.stayModification.ratePlanId
      && Number(this.stayModification.numberOfRooms) > 0
      && Number(this.stayModification.adults) >= 0
      && Number(this.stayModification.children) >= 0
      && this.stayModification.reason?.trim()
    );
  }

  canApplyStayModification() {
    const request = this.buildStayModificationRequest();
    return Boolean(
      this.modificationQuote
      && request
      && stableJson(request) === this.modificationQuoteRequestJson
    );
  }

  canSaveCurrentTab() {
    if (!this.detail) return false;
    if (this.isHistorySectionActive()) return this.canEditNotes();
    if (this.activeTab === 'guestCustomer') return this.canEditCustomer() || this.canEditGuests();
    return false;
  }

  visibleBookingActions() {
    return this.detail?.actions?.filter(action => action.visible) ?? [];
  }

  secondaryBookingActions() {
    return this.visibleBookingActions().filter(action => action.key !== 'editBooking');
  }

  runBookingAction(action: BookingOperationsAction) {
    if (!this.detail || !action.enabled) return;

    if (action.key === 'collectPayment') {
      this.collectBalance();
      return;
    }

    if (action.targetTab && isEditTab(action.targetTab)) {
      this.selectTab(action.targetTab);
      return;
    }

    if (action.targetRoute) {
      this.navigateToActionRoute(action.targetRoute, action.targetTab ?? null);
    }
  }

  saveCurrentTab() {
    if (this.activeTab === 'guestCustomer') {
      this.saveGuestCustomer();
      return;
    }

    if (this.isHistorySectionActive()) {
      this.saveBasic();
      return;
    }
    this.saveBasic();
  }

  saveGuestCustomer() {
    const customerChanged = this.savedCustomerJson !== stableJson(this.customer);
    const guestsChanged = this.savedGuestJson !== stableJson(this.guestEdit);

    if (customerChanged && guestsChanged && this.canEditCustomer() && this.canEditGuests()) {
      this.saveCustomerAndGuests();
      return;
    }

    if (customerChanged && this.canEditCustomer()) {
      this.saveCustomer();
      return;
    }

    if (guestsChanged && this.canEditGuests()) {
      this.saveGuests();
      return;
    }

    if (this.canEditCustomer()) {
      this.saveCustomer();
      return;
    }

    this.saveGuests();
  }

  private saveCustomerAndGuests() {
    if (!this.detail) return;
    this.errorMessage = '';
    this.headerNotifications.clear();
    this.saving = true;

    const guestPayload: BookingGuestEditRequest = {
      ...this.guestEdit,
      guests: this.guestEdit.guests.map(guest => ({ ...guest })),
    };

    this.bookingApi.updateCustomer(this.detail.booking.bookingId, this.customer).subscribe({
      next: customerDetail => {
        const nextGuestPayload: BookingGuestEditRequest = {
          ...guestPayload,
          bookingRowVersion: customerDetail.booking.rowVersion,
        };

        this.bookingApi.updateGuests(customerDetail.booking.bookingId, nextGuestPayload).subscribe({
          next: detail => {
            this.setDetail(detail);
            this.headerNotifications.success(this.t('frontOffice.bookingEdit.guestCustomerSaved', 'Guest and customer details saved.'));
            this.saving = false;
          },
          error: error => {
            this.errorMessage = apiMessage(error, this.t('frontOffice.bookingEdit.guestsSaveFailed', 'Guest details could not be saved.'));
            this.saving = false;
          },
        });
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingEdit.customerSaveFailed', 'Customer details could not be saved.'));
        this.saving = false;
      },
    });
  }

  saveCustomer() {
    if (!this.detail || !this.canEditCustomer()) return;
    this.errorMessage = '';
    this.headerNotifications.clear();
    this.saving = true;
    this.bookingApi.updateCustomer(this.detail.booking.bookingId, this.customer).subscribe({
      next: detail => {
        this.setDetail(detail);
        this.headerNotifications.success(this.t('frontOffice.bookingEdit.customerSaved', 'Customer details saved.'));
        this.saving = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingEdit.customerSaveFailed', 'Customer details could not be saved.'));
        this.saving = false;
      },
    });
  }

  saveGuests() {
    if (!this.detail || !this.canEditGuests()) return;
    this.errorMessage = '';
    this.headerNotifications.clear();
    this.saving = true;
    this.bookingApi.updateGuests(this.detail.booking.bookingId, this.guestEdit).subscribe({
      next: detail => {
        this.setDetail(detail);
        this.headerNotifications.success(this.t('frontOffice.bookingEdit.guestsSaved', 'Guest and identity details saved.'));
        this.saving = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingEdit.guestsSaveFailed', 'Guest details could not be saved.'));
        this.saving = false;
      },
    });
  }

  collectBalance() {
    if (!this.detail || !this.canCollectBalance()) return;
    this.errorMessage = '';
    this.paymentApi.summary(this.detail.booking.bookingId).subscribe({
      next: summary => this.selectedPaymentSummary = summary,
      error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.paymentOpenFailed', 'Unable to open payment collection.')),
    });
  }

  paymentCompleted(paymentId: string) {
    this.selectedPaymentSummary = null;
    if (this.detail) {
      this.bookingApi.detail(this.detail.booking.bookingId).subscribe(detail => {
        this.setDetail(detail);
        this.resetFolioState();
        this.ensureFolioLoaded();
      });
    }
    this.paymentApi.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.receiptLoadFailed', 'Payment collected, but receipt could not be loaded.')),
    });
  }

  openPlannerForModification() {
    if (!this.detail) return;
    this.router.navigate(['/admin/front-office/bookings/planner'], {
      queryParams: this.editContextQueryParams({
        bookingId: this.detail.booking.bookingId,
        hotelId: this.detail.booking.hotelId,
        date: this.detail.booking.checkInDate,
      }),
    });
  }

  previewStayModification() {
    if (!this.detail || !this.canPreviewStayModification()) return;
    const request = this.buildStayModificationRequest();
    if (!request) return;
    this.errorMessage = '';
    this.headerNotifications.clear();
    this.quotingModification = true;
    this.modificationQuote = null;
    this.modificationQuoteRequestJson = '';
    this.bookingApi.modificationQuote(this.detail.booking.bookingId, request).subscribe({
      next: quote => {
        this.modificationQuote = quote;
        this.modificationQuoteRequestJson = stableJson(request);
        this.quotingModification = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingEdit.previewFailed', 'Stay modification preview could not be calculated.'));
        this.quotingModification = false;
      },
    });
  }

  applyStayModification() {
    if (!this.detail || !this.canApplyStayModification()) return;
    const request = this.buildStayModificationRequest();
    if (!request) return;

    this.errorMessage = '';
    this.headerNotifications.clear();
    this.applyingModification = true;
    this.bookingApi.modificationApply(this.detail.booking.bookingId, request).subscribe({
      next: () => {
        const bookingId = this.detail?.booking.bookingId;
        if (!bookingId) {
          this.applyingModification = false;
          return;
        }

        this.bookingApi.detail(bookingId).subscribe({
          next: detail => {
            this.setDetail(detail);
            this.headerNotifications.success(this.t('frontOffice.bookingEdit.stayModificationApplied', 'Stay change applied.'));
            this.applyingModification = false;
          },
          error: error => {
            this.errorMessage = apiMessage(error, this.t('frontOffice.bookingDetail.loadFailed', 'Unable to load booking.'));
            this.applyingModification = false;
          },
        });
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingEdit.applyStayFailed', 'Stay change could not be applied.'));
        this.applyingModification = false;
      },
    });
  }

  resetStayModification() {
    this.stayModification = this.defaultStayModificationDraft();
    this.modificationQuote = null;
    this.modificationQuoteRequestJson = '';
  }

  uploadGuestDocument(event: Event, guest: BookingGuestEditItem) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file || !guest.guestId) return;

    this.errorMessage = '';
    this.uploadingGuestId = guest.guestId;
    this.walkInApi.uploadIdProof(file, this.detail?.booking.hotelId).subscribe({
      next: response => {
        guest.documentFileName = response.fileName;
        guest.documentFileUrl = response.fileUrl;
        guest.documentFileStoragePath = response.fileStoragePath;
        this.uploadingGuestId = null;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.walkIn.idProofUploadFailed', 'ID proof upload failed.'));
        this.uploadingGuestId = null;
      },
    });
  }

  viewGuestDocument(guest: BookingGuestEditItem) {
    if (!guest.documentFileUrl) return;
    this.walkInApi.downloadIdProof(guest.documentFileUrl).subscribe({
      next: blob => {
        const url = URL.createObjectURL(blob);
        window.open(url, '_blank', 'noopener');
        window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.walkIn.idProofOpenFailed', 'ID proof could not be opened.'));
      },
    });
  }

  guestDocumentLabel(guest: BookingGuestEditItem) {
    if (guest.documentFileName) return guest.documentFileName;
    if (guest.documentFileUrl) return guest.documentFileUrl;
    return this.t('frontOffice.walkIn.noIdProofUploaded', 'No ID proof uploaded');
  }

  view() {
    if (!this.detail) return;
    if (this.hasUnsavedChanges() && !window.confirm(this.t('frontOffice.bookingEdit.discardChangesConfirm', 'Discard unsaved booking edits?'))) {
      return;
    }

    this.router.navigate(['/admin/front-office/bookings', this.detail.booking.bookingId, 'view'], {
      queryParams: this.viewContextQueryParams(),
    });
  }

  cancel() {
    this.view();
  }

  backToList() {
    if (this.hasUnsavedChanges() && !window.confirm(this.t('frontOffice.bookingEdit.discardChangesConfirm', 'Discard unsaved booking edits?'))) {
      return;
    }

    const returnPath = this.route.snapshot.queryParamMap.get('returnPath') || '/admin/front-office/bookings';
    this.router.navigate([returnPath], { queryParams: this.listReturnQueryParams() });
  }

  money(value: number | null | undefined, currencyCode = 'INR') {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }

  signedMoney(value: number) {
    const amount = Number(value || 0);
    const formatted = this.money(Math.abs(amount));
    return amount > 0 ? `+${formatted}` : amount < 0 ? `-${formatted}` : formatted;
  }

  label(value?: string | null, group: 'booking' | 'payment' | 'room' = 'booking') {
    if (!value) {
      return '--';
    }
    return this.t(`status.${group}.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  bookingTypeText(value?: string | null) {
    if (!value) {
      return '--';
    }

    return this.t(`booking.type.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  tabLabel(tab: BookingSectionTab) {
    return this.t(`frontOffice.bookingEdit.section.${tab.key}`, tab.label);
  }

  isTabActive(tab: BookingSectionTab) {
    return this.activeTab === tab.key || Boolean(tab.aliases?.includes(this.activeTab));
  }

  isChargesSectionActive() {
    return this.activeTab === 'rates' || this.activeTab === 'payments' || this.activeTab === 'folio';
  }

  canViewFolio() {
    return Boolean(this.detail?.permissions.canViewFolio && this.auth.hasPermission('folio.view'));
  }

  folioCurrency() {
    return this.folio?.currencyCode || this.detail?.booking.currencyCode || 'INR';
  }

  folioPayments(): BookingEditPaymentRow[] {
    return this.folio?.payments ?? this.detail?.payments.map(payment => this.mapBookingPayment(payment)) ?? [];
  }

  folioPaymentId(payment: BookingEditPaymentRow) {
    return payment.paymentId || payment.receiptNumber || `${payment.paymentType}-${payment.amount}-${payment.paidOnUtc || ''}`;
  }

  isSourceSectionActive() {
    return this.activeTab === 'source' || this.activeTab === 'documents' || this.activeTab === 'communication';
  }

  isHistorySectionActive() {
    return this.activeTab === 'notes' || this.activeTab === 'audit';
  }

  uniqueRoomLines(key: 'roomTypeId' | 'ratePlanId'): BookingOperationsRoomLine[] {
    const seen = new Set<string>();
    return (this.detail?.roomLines ?? []).filter(roomLine => {
      const value = roomLine[key];
      if (!value || seen.has(value)) return false;
      seen.add(value);
      return true;
    });
  }

  private registerShellFilters() {
    if (!this.detail) {
      return;
    }

    const config = this.bookingContextShellConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  yesNo(value: boolean) {
    return value ? this.t('common.yes', 'Yes') : this.t('common.no', 'No');
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  fullName(first?: string | null, last?: string | null) {
    return [first, last].filter(Boolean).join(' ').trim();
  }

  private setDetail(detail: BookingOperationsDetail) {
    this.detail = detail;
    this.basic = {
      rowVersion: detail.booking.rowVersion,
      sourceReferenceNumber: detail.booking.sourceReferenceNumber,
      specialRequest: detail.booking.specialRequest,
      remarks: detail.booking.remarks,
      expectedArrivalTime: detail.booking.expectedArrivalTime,
    };
    this.customer = {
      bookingRowVersion: detail.booking.rowVersion,
      customerRowVersion: detail.customer?.rowVersion || '',
      customerTypeId: detail.customer?.customerTypeId ?? null,
      firstName: detail.customer?.firstName ?? null,
      lastName: detail.customer?.lastName ?? null,
      companyName: detail.customer?.companyName ?? null,
      mobileNumber: detail.customer?.mobileNumber ?? detail.booking.mobileNumber ?? null,
      email: detail.customer?.email ?? null,
      taxRegistrationNumber: detail.customer?.taxRegistrationNumber ?? null,
      billingName: detail.customer?.billingName ?? null,
      billingAddress: detail.customer?.billingAddress ?? null,
      sourceReferenceNumber: detail.booking.sourceReferenceNumber ?? null,
    };
    this.guestEdit = {
      bookingRowVersion: detail.booking.rowVersion,
      vehicleNumber: detail.booking.vehicleNumber ?? null,
      checkInRemarks: detail.booking.checkInRemarks ?? null,
      guests: detail.guests.map(guest => this.toGuestEditItem(guest, detail.documents)),
    };
    this.stayModification = this.defaultStayModificationDraft();
    this.modificationQuote = null;
    this.modificationQuoteRequestJson = '';
    this.resetEditSnapshots();
    this.registerShellFilters();
  }

  private ensureFolioLoaded() {
    if (!this.detail || !this.isChargesSectionActive()) return;

    if (!this.canViewFolio()) {
      this.resetFolioState();
      return;
    }

    const bookingId = this.detail.booking.bookingId;
    if (this.folioLoading || this.folio?.bookingId === bookingId || this.folioRequestBookingId === bookingId) return;
    this.loadFolio(bookingId);
  }

  private resetFolioState() {
    this.folio = null;
    this.folioErrorMessage = '';
    this.folioLoading = false;
    this.folioRequestBookingId = '';
  }

  private loadFolio(bookingId: string) {
    this.folio = null;
    this.folioErrorMessage = '';
    this.folioRequestBookingId = bookingId;
    this.folioLoading = true;
    this.folioApi.folio(bookingId).subscribe({
      next: folio => {
        this.folio = folio;
        this.folioLoading = false;
      },
      error: error => {
        this.folioErrorMessage = apiMessage(error, this.t('frontOffice.bookingEdit.folioLoadFailed', 'Unable to load folio line items.'));
        this.folioLoading = false;
        this.folioRequestBookingId = '';
      },
    });
  }

  private mapBookingPayment(payment: BookingOperationsPayment): BookingEditPaymentRow {
    return {
      paymentId: payment.paymentId,
      receiptNumber: payment.receiptNumber,
      paymentType: payment.paymentType,
      paymentMethod: payment.paymentMode,
      paymentDirection: 'In',
      amount: payment.paymentAmount,
      paymentStatus: payment.paymentStatus,
      paidOnUtc: payment.paidOnUtc,
    };
  }

  private buildStayModificationRequest(): BookingModificationQuoteRequest | null {
    if (!this.detail) return null;
    return {
      bookingRowVersion: this.detail.booking.rowVersion,
      checkInDate: this.stayModification.checkInDate,
      checkoutDate: this.stayModification.checkoutDate,
      roomTypeId: this.stayModification.roomTypeId,
      ratePlanId: this.stayModification.ratePlanId,
      numberOfRooms: Number(this.stayModification.numberOfRooms),
      adults: Number(this.stayModification.adults),
      children: Number(this.stayModification.children),
      reason: this.stayModification.reason?.trim() || null,
    };
  }

  private defaultStayModificationDraft(): StayModificationDraft {
    const booking = this.detail?.booking;
    const primaryLine = this.detail?.roomLines.find(line => line.lineStatus !== 'Cancelled') ?? this.detail?.roomLines[0];
    return {
      checkInDate: booking?.checkInDate ?? '',
      checkoutDate: booking?.checkoutDate ?? '',
      roomTypeId: primaryLine?.roomTypeId ?? '',
      ratePlanId: primaryLine?.ratePlanId ?? '',
      numberOfRooms: booking?.rooms ?? primaryLine?.numberOfRooms ?? 1,
      adults: booking?.adults ?? primaryLine?.adults ?? 1,
      children: booking?.children ?? primaryLine?.children ?? 0,
      reason: null,
    };
  }

  private bookingContextShellConfig(): ShellTopFilterConfig {
    const booking = this.detail!.booking;
    return {
      screenId: 'booking-edit',
      title: this.t('frontOffice.bookingEdit.contextTitle', 'Booking Context'),
      summaryText: this.t('frontOffice.bookingEdit.contextSummary', 'Hotel, stay, and reservation status'),
      tabLabel: this.t('frontOffice.common.context', 'Context'),
      fields: [
        {
          id: 'hotelName',
          label: this.t('frontOffice.common.hotel', 'Hotel'),
          type: 'text',
          disabled: true,
          countAsActive: false,
          width: 'lg',
          defaultValue: booking.hotelName || '--',
        },
        {
          id: 'bookingNumber',
          label: this.t('frontOffice.common.bookingNumber', 'Booking Number'),
          type: 'text',
          disabled: true,
          countAsActive: false,
          defaultValue: booking.bookingNumber || '--',
        },
        {
          id: 'checkInDate',
          label: this.t('frontOffice.common.checkIn', 'Check-in'),
          type: 'text',
          disabled: true,
          countAsActive: false,
          defaultValue: booking.checkInDate || '--',
        },
        {
          id: 'checkoutDate',
          label: this.t('frontOffice.common.checkout', 'Checkout'),
          type: 'text',
          disabled: true,
          countAsActive: false,
          defaultValue: booking.checkoutDate || '--',
        },
        {
          id: 'bookingStatus',
          label: this.t('frontOffice.common.bookingStatus', 'Booking Status'),
          type: 'text',
          disabled: true,
          countAsActive: false,
          defaultValue: this.label(booking.bookingStatus),
        },
        {
          id: 'paymentStatus',
          label: this.t('payment.status', 'Payment Status'),
          type: 'text',
          disabled: true,
          countAsActive: false,
          defaultValue: this.label(booking.paymentStatus, 'payment'),
        },
      ],
      values: {
        hotelName: booking.hotelName || '--',
        bookingNumber: booking.bookingNumber || '--',
        checkInDate: booking.checkInDate || '--',
        checkoutDate: booking.checkoutDate || '--',
        bookingStatus: this.label(booking.bookingStatus),
        paymentStatus: this.label(booking.paymentStatus, 'payment'),
      },
    };
  }

  private hasUnsavedChanges() {
    return this.savedBasicJson !== stableJson(this.basic)
      || this.savedCustomerJson !== stableJson(this.customer)
      || this.savedGuestJson !== stableJson(this.guestEdit);
  }

  private resetEditSnapshots() {
    this.savedBasicJson = stableJson(this.basic);
    this.savedCustomerJson = stableJson(this.customer);
    this.savedGuestJson = stableJson(this.guestEdit);
  }

  private editContextQueryParams(overrides: Record<string, string | number | null | undefined> = {}) {
    const params = this.route.snapshot.queryParamMap;
    const query: Record<string, string | number> = {};
    for (const key of params.keys) {
      const value = params.get(key);
      if (value !== null && key !== 'action') {
        query[key] = value;
      }
    }

    query['tab'] = this.activeTab;

    return compactQueryParams({ ...query, ...overrides });
  }

  private viewContextQueryParams(overrides: Record<string, string | number | null | undefined> = {}) {
    const query = this.editContextQueryParams({
      tab: EDIT_TO_DETAIL_TAB[this.activeTab],
      highlightBookingId: this.detail?.booking.bookingId,
      ...overrides,
    });
    return query;
  }

  private navigateToActionRoute(routeTemplate: string, targetTab?: string | null) {
    if (!this.detail) return;
    const route = routeTemplate.replace('{bookingId}', this.detail.booking.bookingId);
    const queryParams = this.editContextQueryParams({
      bookingId: this.detail.booking.bookingId,
      hotelId: this.detail.booking.hotelId,
      tab: targetTab || undefined,
    });
    this.router.navigate(['/admin', ...route.split('/').filter(Boolean)], { queryParams });
  }

  private listReturnQueryParams() {
    const params = this.route.snapshot.queryParamMap;
    const query: Record<string, string> = {};
    for (const key of LIST_CONTEXT_QUERY_KEYS) {
      const value = params.get(key);
      if (value !== null) {
        query[key] = value;
      }
    }
    if (this.detail) {
      query['highlightBookingId'] = this.detail.booking.bookingId;
    }
    return query;
  }

  private toGuestEditItem(guest: BookingOperationsGuest, documents: BookingOperationsDocument[]): BookingGuestEditItem {
    const document = documents.find(item => item.guestId === guest.guestId);
    return {
      bookingGuestId: guest.bookingGuestId,
      guestId: guest.guestId,
      guestTypeId: guest.guestTypeId ?? null,
      guestCategoryId: guest.guestCategoryId ?? null,
      isPrimaryGuest: guest.isPrimaryGuest,
      identityVerified: guest.identityVerified || !!document?.verified,
      status: guest.status || 'Active',
      firstName: guest.firstName ?? guest.guestName?.split(' ')[0] ?? '',
      lastName: guest.lastName ?? null,
      gender: guest.gender ?? null,
      dateOfBirth: guest.dateOfBirth ?? null,
      mobileNumber: guest.mobileNumber ?? null,
      email: guest.email ?? null,
      nationality: guest.nationality ?? null,
      addressLine: guest.addressLine ?? null,
      city: guest.city ?? null,
      state: guest.state ?? null,
      country: guest.country ?? null,
      postalCode: guest.postalCode ?? null,
      preferences: guest.preferences ?? null,
      remarks: guest.remarks ?? null,
      documentId: document?.documentId ?? null,
      documentTypeId: document?.documentTypeId ?? null,
      documentNumber: document?.documentNumber ?? null,
      documentFileName: document?.fileName ?? null,
      documentFileUrl: document?.fileUrl ?? null,
      documentFileStoragePath: document?.fileStoragePath ?? null,
    };
  }

  private loadDocumentTypes() {
    this.guestCustomerApi.listDocumentTypes({ page: 1, size: 100, status: 'Active' }).subscribe({
      next: result => this.documentTypes = result.items ?? [],
      error: () => this.documentTypes = [],
    });
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}

function enumKey(value: string) {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase())
    .replace(/^./, char => char.toLowerCase());
}

function editTabFromQuery(value: string | null): EditTab {
  if (isEditTab(value)) {
    return value;
  }

  if (value === 'rooms') return 'stay';
  if (value === 'customer' || value === 'guests' || value === 'guest-customer') return 'guestCustomer';
  if (value === 'price' || value === 'rates-charges') return 'rates';
  if (value === 'payment') return 'payments';
  if (value === 'history') return 'audit';
  return 'summary';
}

function isEditTab(value: string | null): value is EditTab {
  return [
    'summary',
    'stay',
    'guestCustomer',
    'rates',
    'payments',
    'folio',
    'documents',
    'communication',
    'source',
    'audit',
    'notes',
  ].includes(value ?? '');
}

function emptyStayModificationDraft(): StayModificationDraft {
  return {
    checkInDate: '',
    checkoutDate: '',
    roomTypeId: '',
    ratePlanId: '',
    numberOfRooms: 1,
    adults: 1,
    children: 0,
    reason: null,
  };
}

function compactQueryParams(values: Record<string, string | number | null | undefined>) {
  return Object.fromEntries(
    Object.entries(values).filter(([, value]) => value !== null && value !== undefined && value !== '')
  );
}

function stableJson(value: unknown) {
  return JSON.stringify(value ?? null);
}
