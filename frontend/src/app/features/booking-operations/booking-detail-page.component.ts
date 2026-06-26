import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import type { BookingOperationsDetail } from '../../core/models/booking-operations.model';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { BookingPlannerModificationHistoryItem } from '../../core/models/booking-planner.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { CancelBookingDialogComponent } from '../booking-lifecycle/cancel-booking-dialog.component';
import { MarkNoShowDialogComponent } from '../booking-lifecycle/mark-no-show-dialog.component';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';

type DetailTab = 'summary' | 'stay' | 'guestCustomer' | 'rates' | 'payments' | 'folio' | 'documents' | 'communication' | 'source' | 'audit' | 'notes';
type BookingSectionTab = { key: DetailTab; label: string; aliases?: DetailTab[] };
type LifecycleAction = 'cancel' | 'no-show';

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

@Component({
  selector: 'app-booking-detail-page',
  standalone: true,
  imports: [CommonModule, CancelBookingDialogComponent, MarkNoShowDialogComponent, CollectPaymentDialogComponent, PaymentReceiptDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="ops-page">
      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (errorMessage) {
        <section class="alert error">{{ errorMessage }}</section>
      } @else if (detail) {
        @if (noticeMessage) {
          <section class="alert notice">{{ noticeMessage }}</section>
        }
        @if (showCancelDialog) {
          <app-cancel-booking-dialog [booking]="detail" (close)="showCancelDialog = false" (completed)="lifecycleCompleted()"></app-cancel-booking-dialog>
        }

        @if (showNoShowDialog) {
          <app-mark-no-show-dialog [booking]="detail" (close)="showNoShowDialog = false" (completed)="lifecycleCompleted()"></app-mark-no-show-dialog>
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

        <section class="detail-content">
        <header class="detail-heading">
          <div class="detail-heading-copy">
            <h1>{{ t('frontOffice.bookingDetail.title', 'Booking Details') }}</h1>
            <p>{{ t('frontOffice.bookingDetail.headingSummary', 'Review stay, guest, payment, and folio details for') }} <strong>{{ detail.booking.bookingNumber }}</strong></p>
          </div>
          <div class="detail-heading-status">
            <span class="badge booking">{{ label(detail.booking.bookingStatus) }}</span>
            <span class="badge payment">{{ label(detail.booking.paymentStatus, 'payment') }}</span>
          </div>
        </header>

        <section class="booking-action-bar" data-testid="booking-action-bar" aria-label="Booking actions">
          <div class="booking-action-context">
            <strong>{{ detail.booking.bookingNumber }}</strong>
            <span>{{ detail.booking.primaryGuestName || '--' }} | {{ detail.booking.checkInDate }} - {{ detail.booking.checkoutDate }} | {{ assignedRoomsLabel() }}</span>
          </div>
          <div class="booking-action-buttons">
            <button type="button" class="booking-action primary" aria-label="Edit" (click)="edit()" [disabled]="!canOpenEdit()">{{ t('common.edit', 'Edit') }}</button>
            @if (canCollectBalance()) {
              <button type="button" class="booking-action success" aria-label="Collect Payment" (click)="collectBalance()">{{ t('frontOffice.arrivals.collectPayment', 'Collect Payment') }}</button>
            }
            <button type="button" class="booking-action" aria-label="Exit" (click)="back()">{{ t('common.exit', 'Exit') }}</button>
            <details class="booking-more-actions">
              <summary>{{ t('common.moreActions', 'More Actions') }}</summary>
              <div class="booking-more-menu">
                <button type="button" (click)="viewFolio()">{{ t('frontOffice.inHouse.viewFolio', 'View Folio') }}</button>
                <button type="button" (click)="openInPlanner()">{{ t('frontOffice.bookingPlanner.title', 'Booking Planner') }}</button>
                <button type="button" (click)="selectTab('audit')">{{ t('frontOffice.bookingDetail.tab.audit', 'Audit / History') }}</button>
                <button type="button" (click)="showCancelDialog = true" [disabled]="!canCancel()">{{ t('frontOffice.cancelBooking.title', 'Cancel Booking') }}</button>
                <button type="button" (click)="showNoShowDialog = true" [disabled]="!canMarkNoShow()">{{ t('frontOffice.noShow.title', 'Mark No-show') }}</button>
              </div>
            </details>
          </div>
        </section>

        <nav class="booking-section-tabs" aria-label="Booking detail sections">
          @for (tab of tabs; track tab.key) {
            <button type="button" [class.active]="isTabActive(tab)" [attr.aria-pressed]="isTabActive(tab)" (click)="selectTab(tab.key)">
              {{ tabLabel(tab) }}
            </button>
          }
        </nav>

        <section class="hero-grid">
          <div><span>{{ t('frontOffice.newReservation.primaryGuest', 'Primary Guest') }}</span><strong>{{ detail.booking.primaryGuestName || '--' }}</strong></div>
          <div><span>{{ t('frontOffice.common.mobile', 'Mobile') }}</span><strong>{{ detail.booking.mobileNumber || '--' }}</strong></div>
          <div><span>{{ t('frontOffice.common.hotel', 'Hotel') }}</span><strong>{{ detail.booking.hotelName }}</strong></div>
          <div><span>{{ t('frontOffice.common.checkIn', 'Check-in') }}</span><strong>{{ detail.booking.checkInDate }}</strong></div>
          <div><span>{{ t('frontOffice.common.checkout', 'Checkout') }}</span><strong>{{ detail.booking.checkoutDate }}</strong></div>
          <div><span>{{ t('frontOffice.common.nights', 'Nights') }}</span><strong>{{ detail.booking.totalNights }}</strong></div>
          <div><span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span><strong>{{ money(detail.booking.grandTotalAmount) }}</strong></div>
          <div><span>{{ t('frontOffice.common.paid', 'Paid') }}</span><strong>{{ money(detail.booking.paidAmount) }}</strong></div>
          <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong>{{ money(detail.booking.balanceAmount) }}</strong></div>
          <div><span>{{ t('frontOffice.bookingDetail.assignedRooms', 'Assigned Rooms') }}</span><strong>{{ assignedRoomsLabel() }}</strong></div>
        </section>

        <section class="tab-panel">
          @if (activeTab === 'summary') {
            <div class="info-grid">
              <section>
                <h2>{{ t('frontOffice.bookingDetail.bookingInformation', 'Booking Information') }}</h2>
                <dl>
                  <div><dt>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</dt><dd>{{ detail.booking.bookingNumber }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.bookingType', 'Booking Type') }}</dt><dd>{{ bookingTypeText(detail.booking.bookingType) }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.bookingSource', 'Booking Source') }}</dt><dd>{{ detail.booking.bookingSourceName || '--' }}</dd></div>
                  <div><dt>{{ t('frontOffice.newReservation.sourceReferenceNumber', 'Source Reference') }}</dt><dd>{{ detail.booking.sourceReferenceNumber || '--' }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.createdOn', 'Created On') }}</dt><dd>{{ detail.booking.createdOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.createdBy', 'Created By') }}</dt><dd>{{ detail.booking.createdByName || '--' }}</dd></div>
                </dl>
              </section>
              <section>
                <h2>{{ t('frontOffice.bookingDetail.stayInformation', 'Stay Information') }}</h2>
                <dl>
                  <div><dt>{{ t('frontOffice.common.hotel', 'Hotel') }}</dt><dd>{{ detail.booking.hotelName }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ detail.booking.checkInDate }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ detail.booking.checkoutDate }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.expectedArrival', 'Expected Arrival') }}</dt><dd>{{ detail.booking.expectedArrivalTime || '--' }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.adultsChildrenInfants', 'Adults / Children / Infants') }}</dt><dd>{{ detail.booking.adults }} / {{ detail.booking.children }} / {{ detail.booking.infants }}</dd></div>
                  <div><dt>{{ t('frontOffice.bookingDetail.assignedRooms', 'Assigned Rooms') }}</dt><dd>{{ assignedRoomsLabel() }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.vehicleNumber', 'Vehicle Number') }}</dt><dd>{{ detail.booking.vehicleNumber || '--' }}</dd></div>
                </dl>
              </section>
              <section>
                <h2>{{ t('frontOffice.bookingDetail.amountSummary', 'Amount Summary') }}</h2>
                <dl>
                  <div><dt>{{ t('frontOffice.common.subtotal', 'Subtotal') }}</dt><dd>{{ money(detail.booking.subtotalAmount) }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.discount', 'Discount') }}</dt><dd>{{ money(detail.booking.discountAmount) }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.tax', 'Tax') }}</dt><dd>{{ money(detail.booking.taxAmount) }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</dt><dd>{{ money(detail.booking.grandTotalAmount) }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.paid', 'Paid') }}</dt><dd>{{ money(detail.booking.paidAmount) }}</dd></div>
                  <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(detail.booking.balanceAmount) }}</dd></div>
                </dl>
              </section>
            </div>
          }

          @if (activeTab === 'stay') {
            <h2>{{ t('frontOffice.bookingDetail.tab.stay', 'Stay & Room Details') }}</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('roomMaster.roomType', 'Room Type') }}</th><th>{{ t('frontOffice.common.ratePlan', 'Rate Plan') }}</th><th>{{ t('frontOffice.common.rooms', 'Rooms') }}</th><th>{{ t('frontOffice.common.adults', 'Adults') }}</th><th>{{ t('frontOffice.common.children', 'Children') }}</th><th>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</th><th>{{ t('frontOffice.common.preference', 'Preference') }}</th><th>{{ t('frontOffice.common.total', 'Total') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th></tr></thead>
                <tbody>
                  @for (line of detail.roomLines; track line.bookingRoomLineId) {
                    <tr><td>{{ line.roomTypeName }}</td><td>{{ line.ratePlanName }}</td><td>{{ line.numberOfRooms }}</td><td>{{ line.adults }}</td><td>{{ line.children }}</td><td>{{ line.extraBedRequired ? line.extraBedCount : 0 }}</td><td>{{ line.roomPreference || '--' }}</td><td>{{ money(line.lineTotalAmount) }}</td><td>{{ line.lineStatus }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
            <h2>{{ t('frontOffice.bookingDetail.assignedRooms', 'Assigned Rooms') }}</h2>
            <div class="table-wrap compact">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.room', 'Room') }}</th><th>{{ t('roomMaster.roomType', 'Room Type') }}</th><th>{{ t('frontOffice.common.floor', 'Floor') }}</th><th>{{ t('frontOffice.common.guest', 'Guest') }}</th><th>{{ t('frontOffice.common.stay', 'Stay') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th></tr></thead>
                <tbody>
                  @for (assignment of detail.roomAssignments; track assignment.assignmentId) {
                    <tr>
                      <td>{{ assignment.roomNumber }}</td>
                      <td>{{ assignment.roomTypeName || '--' }}</td>
                      <td>{{ assignment.floorName || '--' }}</td>
                      <td>{{ assignment.guestName || '--' }}</td>
                      <td>{{ assignment.assignedFromDate || detail.booking.checkInDate }} to {{ assignment.assignedToDate || detail.booking.checkoutDate }}</td>
                      <td>{{ label(assignment.assignmentStatus, 'room') }}</td>
                    </tr>
                  }
                  @if (!detail.roomAssignments.length) {
                    <tr><td colspan="6">{{ t('frontOffice.bookingDetail.noAssignedRooms', 'No physical room assigned yet.') }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
            <h2>{{ t('frontOffice.bookingDetail.dailyRates', 'Daily Rates') }}</h2>
            <div class="table-wrap compact">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.date', 'Date') }}</th><th>{{ t('frontOffice.common.roomRate', 'Room Rate') }}</th><th>{{ t('frontOffice.common.extraAdult', 'Extra Adult') }}</th><th>{{ t('frontOffice.common.extraChild', 'Extra Child') }}</th><th>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</th><th>{{ t('frontOffice.common.discount', 'Discount') }}</th><th>{{ t('frontOffice.common.taxPercent', 'Tax %') }}</th><th>{{ t('frontOffice.common.tax', 'Tax') }}</th><th>{{ t('frontOffice.common.total', 'Total') }}</th></tr></thead>
                <tbody>
                  @for (rate of detail.dailyRates; track rate.dailyRateId) {
                    <tr><td>{{ rate.stayDate }}</td><td>{{ money(rate.roomRate) }}</td><td>{{ money(rate.extraAdultRate) }}</td><td>{{ money(rate.extraChildRate) }}</td><td>{{ money(rate.extraBedRate) }}</td><td>{{ money(rate.discountAmount) }}</td><td>{{ rate.taxPercentage }}</td><td>{{ money(rate.taxAmount) }}</td><td>{{ money(rate.totalAmount) }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (activeTab === 'guestCustomer') {
            <h2>{{ t('frontOffice.bookingDetail.tab.guestCustomer', 'Guest / Customer Details') }}</h2>
            @if (detail.customer) {
              <dl class="wide-dl">
                <div><dt>{{ t('frontOffice.common.type', 'Type') }}</dt><dd>{{ detail.customer.customerTypeName || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.code', 'Code') }}</dt><dd>{{ detail.customer.customerCode || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.name', 'Name') }}</dt><dd>{{ fullName(detail.customer.firstName, detail.customer.lastName) || detail.customer.companyName || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.mobile', 'Mobile') }}</dt><dd>{{ detail.customer.mobileNumber || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.email', 'Email') }}</dt><dd>{{ detail.customer.email || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.taxNo', 'Tax No') }}</dt><dd>{{ detail.customer.taxRegistrationNumber || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.billingName', 'Billing Name') }}</dt><dd>{{ detail.customer.billingName || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.billingAddress', 'Billing Address') }}</dt><dd>{{ detail.customer.billingAddress || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.vip', 'VIP') }}</dt><dd>{{ yesNo(detail.customer.isVip) }}</dd></div>
                <div><dt>{{ t('frontOffice.common.blacklisted', 'Blacklisted') }}</dt><dd>{{ yesNo(detail.customer.isBlacklisted) }}</dd></div>
              </dl>
            } @else {
              <p class="muted">{{ t('frontOffice.bookingDetail.noCustomer', 'No customer attached.') }}</p>
            }
          }

          @if (activeTab === 'guestCustomer') {
            <h2>{{ t('frontOffice.bookingDetail.guests', 'Guests') }}</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.name', 'Name') }}</th><th>{{ t('frontOffice.common.guestType', 'Guest Type') }}</th><th>{{ t('frontOffice.common.mobile', 'Mobile') }}</th><th>{{ t('frontOffice.common.email', 'Email') }}</th><th>{{ t('frontOffice.common.nationality', 'Nationality') }}</th><th>{{ t('frontOffice.common.primary', 'Primary') }}</th><th>{{ t('frontOffice.common.identityVerified', 'Identity Verified') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th></tr></thead>
                <tbody>
                  @for (guest of detail.guests; track guest.bookingGuestId) {
                    <tr><td>{{ guest.guestName }}</td><td>{{ guest.guestTypeId || '--' }}</td><td>{{ guest.mobileNumber || '--' }}</td><td>{{ guest.email || '--' }}</td><td>{{ guest.nationality || '--' }}</td><td>{{ yesNo(guest.isPrimaryGuest) }}</td><td>{{ yesNo(guest.identityVerified) }}</td><td>{{ guest.status }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (isChargesSectionActive()) {
            <h2>{{ t('frontOffice.bookingDetail.tab.rates', 'Rates & Charges') }}</h2>
            <dl class="wide-dl">
              <div><dt>{{ t('frontOffice.common.subtotal', 'Subtotal') }}</dt><dd>{{ money(detail.booking.subtotalAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.discountAmount', 'Discount Amount') }}</dt><dd>{{ money(detail.booking.discountAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.taxAmount', 'Tax Amount') }}</dt><dd>{{ money(detail.booking.taxAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</dt><dd>{{ money(detail.booking.grandTotalAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.paidAmount', 'Paid Amount') }}</dt><dd>{{ money(detail.booking.paidAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.balanceAmount', 'Balance Amount') }}</dt><dd>{{ money(detail.booking.balanceAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.noShowPending.refundDue', 'Refund Due') }}</dt><dd>{{ money(detail.booking.refundDueAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.currency', 'Currency') }}</dt><dd>{{ detail.booking.currencyCode }}</dd></div>
            </dl>
          }

          @if (isChargesSectionActive()) {
            <h2>{{ t('frontOffice.bookingDetail.tab.payments', 'Payments') }}</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.receipt', 'Receipt') }}</th><th>{{ t('frontOffice.common.type', 'Type') }}</th><th>{{ t('frontOffice.common.mode', 'Mode') }}</th><th>{{ t('frontOffice.common.amount', 'Amount') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th><th>{{ t('frontOffice.common.reference', 'Reference') }}</th><th>{{ t('frontOffice.common.paidOn', 'Paid On') }}</th><th>{{ t('frontOffice.common.remarks', 'Remarks') }}</th></tr></thead>
                <tbody>
                  @for (payment of detail.payments; track payment.paymentId) {
                    <tr><td>{{ payment.receiptNumber || '--' }}</td><td>{{ payment.paymentType }}</td><td>{{ payment.paymentMode }}</td><td>{{ money(payment.paymentAmount) }}</td><td>{{ payment.paymentStatus }}</td><td>{{ payment.transactionReference || '--' }}</td><td>{{ payment.paidOnUtc ? (payment.paidOnUtc | date: 'dd-MMM-yyyy HH:mm') : '--' }}</td><td>{{ payment.remarks || '--' }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (isChargesSectionActive()) {
            <h2>{{ t('frontOffice.bookingDetail.tab.folio', 'Folio') }}</h2>
            <dl class="wide-dl">
              <div><dt>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</dt><dd>{{ detail.booking.bookingNumber }}</dd></div>
              <div><dt>{{ t('payment.status', 'Payment Status') }}</dt><dd>{{ label(detail.booking.paymentStatus, 'payment') }}</dd></div>
              <div><dt>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</dt><dd>{{ money(detail.booking.grandTotalAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.paid', 'Paid') }}</dt><dd>{{ money(detail.booking.paidAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.currentBalance', 'Current Balance') }}</dt><dd>{{ money(detail.booking.balanceAmount) }}</dd></div>
            </dl>
          }

          @if (isSourceSectionActive()) {
            <h2>{{ t('frontOffice.bookingDetail.tab.documents', 'Documents') }}</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.type', 'Type') }}</th><th>{{ t('frontOffice.common.number', 'Number') }}</th><th>{{ t('frontOffice.common.file', 'File') }}</th><th>{{ t('frontOffice.common.verified', 'Verified') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th></tr></thead>
                <tbody>
                  @for (document of detail.documents; track document.documentId) {
                    <tr><td>{{ document.documentTypeName || '--' }}</td><td>{{ document.documentNumber || '--' }}</td><td>{{ document.fileName || document.fileUrl || '--' }}</td><td>{{ yesNo(document.verified) }}</td><td>{{ document.status }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (isSourceSectionActive()) {
            <h2>{{ t('frontOffice.bookingDetail.tab.communication', 'Communication') }}</h2>
            <dl class="wide-dl">
              <div><dt>{{ t('frontOffice.common.mobile', 'Mobile') }}</dt><dd>{{ detail.booking.mobileNumber || detail.customer?.mobileNumber || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.email', 'Email') }}</dt><dd>{{ detail.booking.email || detail.customer?.email || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.expectedArrival', 'Expected Arrival') }}</dt><dd>{{ detail.booking.expectedArrivalTime || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</dt><dd>{{ detail.booking.specialRequest || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.bookingDetail.confirmationStatus', 'Confirmation') }}</dt><dd>{{ detail.permissions.canSendConfirmation ? t('common.available', 'Available') : t('frontOffice.bookingDetail.notEnabled', 'Not enabled') }}</dd></div>
            </dl>
          }

          @if (isSourceSectionActive()) {
            <h2>{{ t('frontOffice.bookingDetail.tab.source', 'OTA / Source Details') }}</h2>
            <dl class="wide-dl">
              <div><dt>{{ t('frontOffice.common.bookingType', 'Booking Type') }}</dt><dd>{{ bookingTypeText(detail.booking.bookingType) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.bookingSource', 'Booking Source') }}</dt><dd>{{ detail.booking.bookingSourceName || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.newReservation.sourceReferenceNumber', 'Source Reference') }}</dt><dd>{{ detail.booking.sourceReferenceNumber || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.bookingDetail.otaSource', 'OTA Source') }}</dt><dd>{{ yesNo(!!detail.booking.hasOtaSource) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.createdOn', 'Created On') }}</dt><dd>{{ detail.booking.createdOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</dd></div>
              <div><dt>{{ t('frontOffice.bookingDetail.lastModified', 'Last Modified') }}</dt><dd>{{ detail.booking.lastModifiedOnUtc ? (detail.booking.lastModifiedOnUtc | date: 'dd-MMM-yyyy HH:mm') : '--' }}</dd></div>
            </dl>
          }

          @if (isHistorySectionActive()) {
            <h2>{{ t('frontOffice.bookingDetail.tab.notes', 'Notes / Internal Remarks') }}</h2>
            <dl class="wide-dl">
              <div><dt>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</dt><dd>{{ detail.booking.specialRequest || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.internalRemarks', 'Internal Remarks') }}</dt><dd>{{ detail.booking.remarks || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.newReservation.sourceReferenceNumber', 'Source Reference') }}</dt><dd>{{ detail.booking.sourceReferenceNumber || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.expectedArrival', 'Expected Arrival') }}</dt><dd>{{ detail.booking.expectedArrivalTime || '--' }}</dd></div>
            </dl>
          }

          @if (isHistorySectionActive()) {
            <h2>{{ t('frontOffice.bookingDetail.tab.audit', 'Audit / History') }}</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('frontOffice.bookingDetail.oldStatus', 'Old Status') }}</th><th>{{ t('frontOffice.bookingDetail.newStatus', 'New Status') }}</th><th>{{ t('frontOffice.roomMove.reason', 'Reason') }}</th><th>{{ t('frontOffice.common.remarks', 'Remarks') }}</th><th>{{ t('frontOffice.bookingDetail.changedBy', 'Changed By') }}</th><th>{{ t('frontOffice.bookingDetail.changedOn', 'Changed On') }}</th><th>{{ t('frontOffice.bookingDetail.sourceAction', 'Source Action') }}</th></tr></thead>
                <tbody>
                  @for (history of detail.statusHistory; track history.id) {
                    <tr><td>{{ history.oldStatus || '--' }}</td><td>{{ history.newStatus }}</td><td>{{ history.reason || '--' }}</td><td>{{ history.remarks || '--' }}</td><td>{{ history.changedBy || '--' }}</td><td>{{ history.changedOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</td><td>{{ history.sourceAction || '--' }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (isHistorySectionActive()) {
            <section class="audit-header">
              <div>
                <h2>{{ t('frontOffice.bookingDetail.plannerAuditTrail', 'Planner Audit Trail') }}</h2>
                <p>{{ t('frontOffice.bookingDetail.auditSubtitle', 'Planner modifications with old and new stay, room, amount, and payment impact.') }}</p>
              </div>
            </section>
            @if (modificationHistoryLoading) {
              <div class="loading-row compact-loader"><span></span></div>
            } @else if (modificationHistoryError) {
              <section class="alert error">{{ modificationHistoryError }}</section>
            } @else if (modificationHistory.length) {
              <ol class="audit-list">
                @for (item of modificationHistory; track item.id) {
                  <li>
                    <div class="audit-row-head">
                      <div>
                        <strong>{{ label(item.actionType) }}</strong>
                        <span>{{ formatDateTime(item.modifiedOnUtc) }}</span>
                      </div>
                      @if (item.modifiedByName) {
                        <em>{{ t('frontOffice.bookingDetail.by', 'by') }} {{ item.modifiedByName }}</em>
                      }
                    </div>
                    <p>{{ bookingHistorySummary(item) }}</p>
                    <small>{{ item.reason || t('frontOffice.bookingPlanner.noReasonRecorded', 'No reason recorded') }}</small>
                  </li>
                }
              </ol>
            } @else {
              <section class="empty-audit">
                <strong>{{ t('frontOffice.bookingDetail.noAuditTitle', 'No planner modifications yet') }}</strong>
                <span>{{ t('frontOffice.bookingDetail.noAuditText', 'Resize, drag move, split, and merge actions will appear here after they are applied from the planner.') }}</span>
              </section>
            }
          }
        </section>
        </section>
      }
    </section>
  `,
  styles: [`
    :host {
      display: block;
      width: 100%;
      height: calc(100vh - var(--pms-topbar-height, 76px));
      min-width: 1024px;
      min-height: 0;
      background: #e9eaec;
      color: #0f1f33;
      font: 12px/1.35 Arial, Helvetica, sans-serif;
      overflow: visible;
    }

    .ops-page {
      display: flex;
      width: 100%;
      height: 100%;
      min-height: 0;
      flex-direction: column;
      background: #e9eaec;
      color: #0f1f33;
      overflow: hidden;
    }

    button {
      font: inherit;
    }

    button:disabled {
      cursor: default;
      opacity: 0.52;
    }

    .detail-ribbon {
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

    .detail-ribbon--collapsed {
      height: 54px;
      min-height: 54px;
      flex-basis: 54px;
      border-bottom: 1px solid #bcc7cf;
      box-shadow: none;
    }

    .detail-ribbon-inner {
      display: flex;
      height: 100%;
      min-width: 0;
      padding-right: 22px;
    }

    .detail-ribbon-group {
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

    .detail-ribbon-group::before {
      position: absolute;
      top: 0;
      right: 10px;
      left: 10px;
      height: 2px;
      border-radius: 0 0 2px 2px;
      background: linear-gradient(90deg, rgba(0, 122, 195, 0.18) 0%, rgba(0, 122, 195, 0.05) 100%);
      content: "";
    }

    .detail-ribbon-group-booking {
      min-width: 122px;
    }

    .detail-ribbon-group-tab {
      min-width: 120px;
    }

    .detail-ribbon-group-nav {
      min-width: 226px;
    }

    .detail-ribbon--collapsed .detail-ribbon-group {
      min-width: auto;
      height: 53px;
      align-items: center;
      gap: 5px;
      padding: 5px 7px;
    }

    .detail-ribbon--collapsed .detail-ribbon-group::before,
    .detail-ribbon--collapsed .detail-ribbon-title {
      display: none;
    }

    .detail-ribbon--collapsed .detail-ribbon-group-booking,
    .detail-ribbon--collapsed .detail-ribbon-group-tab,
    .detail-ribbon--collapsed .detail-ribbon-group-nav {
      min-width: auto;
    }

    .detail-ribbon-title {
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

    .detail-ribbon--collapsed .detail-ribbon-title {
      display: none;
    }

    .detail-ribbon-command {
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

    .detail-ribbon--collapsed .detail-ribbon-command {
      width: 46px;
      height: 44px;
      justify-content: center;
      padding: 0;
      overflow: visible;
    }

    .detail-ribbon-command:hover:not(:disabled),
    .detail-ribbon-command:focus-visible {
      border-color: #c7dde9;
      background: linear-gradient(180deg, rgba(239, 247, 252, 0.98) 0%, rgba(225, 239, 248, 0.94) 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.92), 0 1px 3px rgba(15, 31, 51, 0.08);
      outline: none;
      transform: translateY(-1px);
    }

    .detail-ribbon-icon {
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

    .detail-ribbon--collapsed .detail-ribbon-icon {
      margin: 0;
      width: 36px;
      height: 36px;
    }

    .detail-ribbon-icon svg {
      width: 24px;
      height: 24px;
      overflow: visible;
      fill: none;
      stroke: #147fb3;
      stroke-linecap: round;
      stroke-linejoin: round;
      stroke-width: 2.1;
    }

    .detail-ribbon-icon img {
      width: 24px;
      height: 24px;
      display: block;
    }

    .detail-ribbon-icon .icon-fill {
      fill: #dff2fa;
      stroke: none;
    }

    .detail-ribbon-icon .icon-fill-green {
      fill: #e4f4eb;
    }

    .detail-ribbon-icon .icon-fill-danger {
      fill: #f3e7e3;
    }

    .detail-ribbon-icon .icon-accent {
      stroke: #31a66a;
    }

    .detail-ribbon-icon .icon-danger {
      stroke: #8f9aa1;
    }

    .detail-ribbon-command:disabled .detail-ribbon-icon {
      border-color: #dbe3e8;
      background: linear-gradient(180deg, #ffffff 0%, #f4f7f9 100%);
      filter: grayscale(0.18) saturate(0.35);
    }

    .detail-ribbon-label {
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

    .detail-ribbon--collapsed .detail-ribbon-label {
      display: none;
    }

    .detail-ribbon-toggle {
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

    .detail-ribbon-toggle span {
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

    .detail-ribbon-toggle--collapsed span {
      top: 23px;
      border-top: 5px solid #007ac3;
      border-bottom: 0;
    }

    .detail-ribbon--collapsed .detail-ribbon-toggle {
      top: 0;
      bottom: auto;
      height: 53px;
      border-left: 1px solid #d7e1e7;
      background: linear-gradient(180deg, #fafcfd 0%, #f1f5f8 100%);
    }

    .detail-ribbon-toggle:hover,
    .detail-ribbon-toggle:focus-visible {
      background: #edf5f9;
      outline: 2px solid #0097c9;
      outline-offset: -2px;
    }

    .detail-content {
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

    .detail-heading {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      min-height: 32px;
    }

    .detail-heading-copy {
      display: grid;
      gap: 4px;
      min-width: 0;
    }

    .detail-heading-status {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      flex-wrap: wrap;
      justify-content: flex-end;
    }

    h1 {
      margin: 0;
      color: #031c38;
      font-size: 24px;
      font-weight: 600;
      letter-spacing: 0;
      text-transform: none;
    }

    h2 {
      margin: 0 0 10px;
      color: #102a43;
      font-size: 16px;
      font-weight: 500;
    }

    .detail-heading p {
      margin: 0;
      color: #52657a;
      font-size: 13px;
      font-weight: 700;
    }

    .detail-heading p strong {
      color: #0b2742;
    }

    .booking-action-bar {
      display: grid;
      grid-template-columns: minmax(260px, 1fr) auto;
      gap: 12px;
      align-items: center;
      min-height: 46px;
      border: 1px solid #bfc3c6;
      border-top: 2px solid #0b6fa4;
      background: #f7f7f7;
      padding: 7px 10px;
    }

    .booking-action-context {
      display: grid;
      gap: 2px;
      min-width: 0;
    }

    .booking-action-context strong {
      color: #111;
      font-size: 13px;
      font-weight: 800;
      overflow-wrap: anywhere;
    }

    .booking-action-context span {
      color: #4f5d66;
      font-size: 12px;
      font-weight: 700;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .booking-action-buttons {
      display: flex;
      align-items: center;
      justify-content: flex-end;
      gap: 7px;
      flex-wrap: wrap;
      min-width: 0;
    }

    .booking-action,
    .booking-more-actions summary,
    .booking-more-menu button {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-height: 30px;
      border: 1px solid #aeb4b8;
      background: #fff;
      color: #002b4c;
      padding: 0 10px;
      font-size: 11px;
      font-weight: 800;
      line-height: 1;
      cursor: pointer;
      white-space: nowrap;
    }

    .booking-action:hover:not(:disabled),
    .booking-more-actions summary:hover,
    .booking-more-menu button:hover:not(:disabled) {
      border-color: #7fa8bf;
      background: #eaf6fd;
    }

    .booking-action.primary {
      border-color: #8dbed8;
      background: #eff8ff;
      color: #0a5e8d;
    }

    .booking-action.success {
      border-color: #b7d8c2;
      background: #f3fbf5;
      color: #1c6e43;
    }

    .booking-more-actions {
      position: relative;
    }

    .booking-more-actions summary {
      list-style: none;
    }

    .booking-more-actions summary::-webkit-details-marker {
      display: none;
    }

    .booking-more-actions summary::after {
      content: "\\25BE";
      margin-left: 7px;
      color: #4f5d66;
      font-size: 10px;
    }

    .booking-more-actions[open] summary::after {
      content: "\\25B4";
    }

    .booking-more-menu {
      position: absolute;
      right: 0;
      top: calc(100% + 6px);
      z-index: 20;
      display: grid;
      gap: 4px;
      min-width: 180px;
      border: 1px solid #bfc3c6;
      background: #fff;
      padding: 6px;
      box-shadow: 0 12px 26px rgba(15, 31, 51, 0.18);
    }

    .booking-more-menu button {
      justify-content: flex-start;
      width: 100%;
      border-color: transparent;
      background: #fff;
      color: #111;
    }

    .booking-section-tabs {
      display: flex;
      align-items: stretch;
      gap: 0;
      min-height: 34px;
      border: 1px solid #bfc3c6;
      border-bottom: 0;
      background: #f7f7f7;
      overflow-x: auto;
      scrollbar-width: thin;
    }

    .booking-section-tabs button {
      min-width: 138px;
      min-height: 34px;
      border: 0;
      border-right: 1px solid #bfc3c6;
      background: #f7f7f7;
      color: #111;
      padding: 0 12px;
      font-size: 12px;
      font-weight: 800;
      cursor: pointer;
      white-space: nowrap;
    }

    .booking-section-tabs button:hover {
      background: #eaf6fd;
    }

    .booking-section-tabs button.active {
      border-top: 2px solid #0b6fa4;
      background: #fff;
      color: #0a5e8d;
    }

    .badge {
      display: inline-flex;
      align-items: center;
      min-height: 24px;
      border: 1px solid #cbd5e1;
      background: #eef2f7;
      padding: 3px 7px;
      font-size: 12px;
      font-weight: 800;
    }

    .badge.booking {
      border-color: #bfdbfe;
      background: #eff6ff;
      color: #1e3a8a;
    }

    .badge.payment {
      border-color: #bbf7d0;
      background: #f0fdf4;
      color: #166534;
    }

    .hero-grid {
      display: grid;
      grid-template-columns: repeat(10, minmax(104px, 1fr));
      gap: 8px;
    }

    .hero-grid div,
    .tab-panel,
    .info-grid section {
      border: 1px solid #cbd5e1;
      background: #fff;
      padding: 10px;
    }

    .hero-grid span {
      display: block;
      color: #334e68;
      font-size: 12px;
      font-weight: 500;
    }

    .hero-grid strong {
      display: block;
      margin-top: 4px;
      color: #000;
      font-size: 14px;
      font-weight: 800;
    }

    .tab-panel {
      min-height: 0;
    }

    .info-grid {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 10px;
    }

    dl {
      display: grid;
      gap: 0;
      margin: 0;
      border: 1px solid #bfc3c6;
      background: #fff;
      color: #111;
      font-size: 12px;
    }

    dl div {
      display: grid;
      min-height: 34px;
      grid-template-columns: 150px minmax(0, 1fr);
      gap: 10px;
      align-items: center;
      border-bottom: 1px solid #bfc3c6;
      padding: 0 10px;
      background: #fff;
    }

    dl div:nth-child(even) {
      background: #f3f3f3;
    }

    dl div:hover {
      background: #eaf6fd;
    }

    dl div:last-child {
      border-bottom: 0;
    }

    .wide-dl {
      border: 1px solid #bfc3c6;
      padding: 0;
    }

    dt {
      color: #4f5d66;
      font-weight: 700;
    }

    dd {
      margin: 0;
      overflow: hidden;
      color: #111;
      font-weight: 600;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .primary-btn,
    .secondary-btn {
      min-height: 30px;
      border: 1px solid #9eb1bb;
      border-radius: 2px;
      padding: 0 10px;
      background: linear-gradient(#fff, #eef2f4);
      color: #005a7f;
      cursor: pointer;
      font-weight: 800;
    }

    .primary-btn,
    .collect-btn {
      border-color: #0078b7;
      background: #0078b7;
      color: #fff;
    }

    .folio-actions {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      margin-top: 12px;
    }

    .compact-actions {
      margin: 0 0 10px;
    }

    .table-wrap {
      overflow: auto;
      margin-bottom: 16px;
      border: 0;
      border-radius: 0;
      background: #fff;
      scrollbar-color: #8da9b8 #edf2f5;
      scrollbar-width: thin;
    }

    .table-wrap::-webkit-scrollbar {
      width: 10px;
      height: 10px;
    }

    .table-wrap::-webkit-scrollbar-track {
      background: #edf2f5;
    }

    .table-wrap::-webkit-scrollbar-thumb {
      border: 2px solid #edf2f5;
      border-radius: 999px;
      background: #8da9b8;
    }

    .table-wrap.compact {
      max-height: 280px;
    }

    table {
      width: 100%;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      color: #111;
      font-size: 11px;
    }

    th {
      height: 38px;
      padding: 0 10px;
      border-right: 1px solid #bfc3c6;
      border-bottom: 1px solid #bfc3c6;
      background: #f7f7f7;
      color: #111;
      font-weight: 700;
      text-align: left;
      vertical-align: middle;
      white-space: nowrap;
    }

    td {
      height: 34px;
      padding: 0 10px;
      overflow: hidden;
      border-right: 1px solid #bfc3c6;
      border-bottom: 1px solid #bfc3c6;
      color: #111;
      font-weight: 400;
      text-overflow: ellipsis;
      vertical-align: middle;
      white-space: nowrap;
    }

    th:last-child,
    td:last-child {
      border-right: 0;
    }

    tbody tr {
      background: #fff;
    }

    tbody tr:nth-child(even) {
      background: #f3f3f3;
    }

    tbody tr:hover {
      background: #eaf6fd;
    }

    .loading-row {
      min-height: 360px;
      display: grid;
      place-items: center;
    }

    .compact-loader {
      min-height: 140px;
    }

    .loading-row span {
      width: 28px;
      height: 28px;
      border: 3px solid #cbd5e1;
      border-top-color: #062c55;
      border-radius: 50%;
      animation: spin .8s linear infinite;
    }

    .alert {
      border: 1px solid #fecaca;
      background: #fef2f2;
      color: #991b1b;
      padding: 12px;
      font-weight: 800;
    }

    .alert.notice {
      border-color: #b8c0c5;
      background: #f7fbfd;
      color: #005a8f;
    }

    .muted {
      color: #64748b;
    }

    .audit-header {
      display: flex;
      justify-content: space-between;
      gap: 12px;
      align-items: flex-start;
      margin-bottom: 12px;
    }

    .audit-header p {
      margin: 4px 0 0;
      color: #64748b;
      font-weight: 700;
    }

    .audit-list {
      display: grid;
      gap: 10px;
      padding: 0;
      margin: 0;
      list-style: none;
    }

    .audit-list li {
      border: 1px solid #bfd4ee;
      border-left: 5px solid #0f5d9a;
      background: #f8fbff;
      padding: 12px;
    }

    .audit-row-head {
      display: flex;
      justify-content: space-between;
      gap: 12px;
      align-items: flex-start;
    }

    .audit-row-head div {
      display: grid;
      gap: 3px;
    }

    .audit-row-head strong {
      color: #083b6f;
      font-size: 15px;
    }

    .audit-row-head span,
    .audit-row-head em,
    .audit-list small {
      color: #5b6f88;
      font-size: 12px;
      font-weight: 800;
      font-style: normal;
    }

    .audit-list p {
      margin: 10px 0 8px;
      color: #0f1f33;
      font-weight: 800;
      line-height: 1.45;
    }

    .empty-audit {
      display: grid;
      gap: 6px;
      border: 1px dashed #b6c7da;
      background: #f8fafc;
      padding: 18px;
      color: #475569;
    }

    .empty-audit strong {
      color: #102a43;
    }

    @keyframes spin {
      to { transform: rotate(360deg); }
    }

    @media (max-width: 1100px) {
      .hero-grid,
      .info-grid {
        grid-template-columns: repeat(3, 1fr);
      }
    }

    @media (max-width: 720px) {
      :host {
        min-width: 0;
      }

      .detail-heading,
      .audit-header,
      .audit-row-head {
        display: grid;
      }

      .hero-grid,
      .info-grid {
        grid-template-columns: 1fr;
      }
    }
  `],
})
export class BookingDetailPageComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  private readonly bookingApi = inject(BookingOperationsService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly translations = inject(TranslationService);

  detail: BookingOperationsDetail | null = null;
  loading = true;
  errorMessage = '';
  noticeMessage = '';
  activeTab: DetailTab = 'summary';
  showCancelDialog = false;
  showNoShowDialog = false;
  selectedPaymentSummary: PaymentSummary | null = null;
  receipt: PaymentReceipt | null = null;
  modificationHistory: BookingPlannerModificationHistoryItem[] = [];
  modificationHistoryLoading = false;
  modificationHistoryError = '';
  private unregisterShellFilters: (() => void) | null = null;
  private requestedLifecycleAction: LifecycleAction | null = null;
  readonly tabs: BookingSectionTab[] = [
    { key: 'summary', label: 'Summary' },
    { key: 'stay', label: 'Stay & Rooms' },
    { key: 'guestCustomer', label: 'Guest & Customer' },
    { key: 'rates', label: 'Charges & Payments', aliases: ['payments', 'folio'] },
    { key: 'source', label: 'Source & Communication', aliases: ['documents', 'communication'] },
    { key: 'audit', label: 'Notes & History', aliases: ['notes'] },
  ];

  ngOnInit() {
    const bookingId = this.route.snapshot.paramMap.get('bookingId');
    if (!bookingId) {
      this.errorMessage = this.t('validation.bookingIdRequired', 'Booking id is required.');
      this.loading = false;
      return;
    }

    this.activeTab = detailTabFromQuery(this.route.snapshot.queryParamMap.get('tab'));
    if (this.route.snapshot.queryParamMap.get('readOnlyReason') === 'missingEditPermission' && !this.auth.hasAnyPermission('booking.edit')) {
      this.noticeMessage = this.t('frontOffice.bookingDetail.openedReadOnlyNoEditPermission', 'Opened read-only. You do not have edit permission.');
    }
    this.shellTabStrip.clear();

    const requestedAction = this.route.snapshot.queryParamMap.get('action');
    if (this.router.url.includes('/cancel')) {
      this.requestedLifecycleAction = 'cancel';
    } else if (requestedAction === 'no-show') {
      this.requestedLifecycleAction = 'no-show';
    }

    this.loadDetail(bookingId);
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
    this.shellTabStrip.clear();
  }

  lifecycleCompleted() {
    this.showCancelDialog = false;
    this.showNoShowDialog = false;
    if (this.detail) {
      this.loadDetail(this.detail.booking.bookingId);
      this.selectTab('audit');
    }
  }

  selectTab(tab: DetailTab) {
    this.activeTab = tab;
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { tab },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  canCancel() {
    const status = this.detail?.booking.bookingStatus;
    return Boolean(status && ['Draft', 'Hold', 'PendingPayment', 'Confirmed'].includes(status));
  }

  canMarkNoShow() {
    const booking = this.detail?.booking;
    return Boolean(booking?.bookingStatus === 'Confirmed' && booking.checkInDate <= todayInput());
  }

  canOpenEdit() {
    if (!this.detail) {
      return false;
    }

    if (this.openedWithoutEditPermission()) {
      return false;
    }

    const editAction = this.detail.actions?.find(action => action.key === 'editBooking');
    if (editAction) {
      return editAction.visible && editAction.enabled;
    }

    if (!this.auth.hasAnyPermission('booking.edit')) {
      return false;
    }

    return this.hasEditableDetailArea();
  }

  canCollectBalance() {
    return Boolean(this.detail?.permissions.canCollectPayment && Number(this.detail.booking.balanceAmount || 0) > 0);
  }

  collectBalance() {
    if (!this.detail || !this.canCollectBalance()) return;
    this.bookingApi.detail(this.detail.booking.bookingId).subscribe({
      next: detail => {
        this.detail = detail;
        this.paymentApi.summary(detail.booking.bookingId).subscribe({
          next: summary => this.selectedPaymentSummary = summary,
          error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.paymentOpenFailed', 'Unable to open payment collection.')),
        });
      },
      error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.bookingDetail.loadFailed', 'Unable to load booking.')),
    });
  }

  paymentCompleted(paymentId: string) {
    this.selectedPaymentSummary = null;
    if (this.detail) {
      this.loadDetail(this.detail.booking.bookingId);
    }
    this.paymentApi.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.receiptLoadFailed', 'Payment collected, but receipt could not be loaded.')),
    });
  }

  assignedRoomsLabel() {
    const rooms = this.detail?.roomAssignments
      .filter(item => !['Cancelled', 'Released'].includes(item.assignmentStatus))
      .map(item => item.roomNumber)
      .filter(Boolean) ?? [];
    return rooms.length ? rooms.join(', ') : this.detail?.booking.roomSummary || '--';
  }

  private loadDetail(bookingId: string) {
    this.loading = true;
    this.bookingApi.detail(bookingId).subscribe({
      next: detail => {
        this.detail = detail;
        this.applyRequestedLifecycleAction();
        this.loadModificationHistory(detail.booking.bookingId, detail.booking.hotelId);
        this.registerShellFilters();
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingDetail.loadFailed', 'Unable to load booking.'));
        this.loading = false;
      },
    });
  }

  refreshModificationHistory() {
    if (!this.detail) return;
    this.loadModificationHistory(this.detail.booking.bookingId, this.detail.booking.hotelId);
  }

  refreshDetail() {
    if (!this.detail) return;
    this.loadDetail(this.detail.booking.bookingId);
  }

  private loadModificationHistory(bookingId: string, hotelId?: string | null) {
    this.modificationHistory = [];
    this.modificationHistoryError = '';
    this.modificationHistoryLoading = true;
    this.bookingApi.modificationHistory(bookingId, hotelId)
      .subscribe({
        next: history => {
          if (this.detail?.booking.bookingId !== bookingId) {
            return;
          }
          this.modificationHistory = Array.isArray(history) ? history : [];
          this.modificationHistoryLoading = false;
        },
        error: error => {
          if (this.detail?.booking.bookingId !== bookingId) {
            return;
          }
          this.modificationHistoryError = apiMessage(error, this.t('frontOffice.bookingDetail.auditLoadFailed', 'Unable to load booking modification history.'));
          this.modificationHistoryLoading = false;
        },
      });
  }

  private applyRequestedLifecycleAction() {
    if (this.requestedLifecycleAction === 'cancel') {
      this.showCancelDialog = this.canCancel();
    } else if (this.requestedLifecycleAction === 'no-show') {
      this.showNoShowDialog = this.canMarkNoShow();
    }

    this.requestedLifecycleAction = null;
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

  private bookingContextShellConfig(): ShellTopFilterConfig {
    const booking = this.detail!.booking;
    return {
      screenId: 'booking-detail',
      title: this.t('frontOffice.bookingDetail.contextTitle', 'Booking Context'),
      summaryText: this.t('frontOffice.bookingDetail.contextSummary', 'Hotel, stay, and reservation status'),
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

  edit() {
    if (!this.detail || !this.canOpenEdit()) return;
    this.router.navigate(['/admin/front-office/bookings', this.detail.booking.bookingId, 'edit'], {
      queryParams: this.detailContextQueryParams({
        highlightBookingId: this.detail.booking.bookingId,
        tab: this.editTabForActiveTab(),
      }),
    });
  }

  private openedWithoutEditPermission() {
    return this.route.snapshot.queryParamMap.get('readOnlyReason') === 'missingEditPermission'
      && !this.auth.hasAnyPermission('booking.edit');
  }

  private hasEditableDetailArea() {
    const permissions = this.detail?.permissions;
    return Boolean(
      permissions?.canEdit
      || permissions?.canEditNotes
      || permissions?.canModifyCustomer
      || permissions?.canEditGuestIdentity
      || permissions?.canModifyGuest
      || permissions?.canAddNote
    );
  }

  back() {
    const returnPath = this.route.snapshot.queryParamMap.get('returnPath') || '/admin/front-office/bookings';
    this.router.navigate([returnPath], { queryParams: this.listReturnQueryParams() });
  }

  viewFolio() {
    if (!this.detail) return;
    this.router.navigate(['/admin/billing/folios', this.detail.booking.bookingId]);
  }

  postCharge() {
    if (!this.detail) return;
    this.router.navigate(['/admin/billing/post-charges'], { queryParams: { bookingId: this.detail.booking.bookingId } });
  }

  openInPlanner() {
    if (!this.detail) return;
    this.router.navigate(['/admin/front-office/bookings/planner'], {
      queryParams: {
        hotelId: this.detail.booking.hotelId,
        date: this.detail.booking.checkInDate,
        bookingId: this.detail.booking.bookingId,
      },
    });
  }

  previousBookingId() {
    return this.adjacentBookingId(-1);
  }

  nextBookingId() {
    return this.adjacentBookingId(1);
  }

  goPreviousBooking() {
    this.goAdjacentBooking(-1);
  }

  goNextBooking() {
    this.goAdjacentBooking(1);
  }

  private adjacentBookingId(offset: -1 | 1) {
    if (!this.detail) return null;
    const ids = this.listBookingIds();
    const currentIndex = ids.indexOf(this.detail.booking.bookingId);
    if (currentIndex < 0) return null;
    return ids[currentIndex + offset] ?? null;
  }

  private goAdjacentBooking(offset: -1 | 1) {
    const bookingId = this.adjacentBookingId(offset);
    if (!bookingId) return;
    this.router.navigate(['/admin/front-office/bookings', bookingId, 'view'], {
      queryParams: this.detailContextQueryParams({ highlightBookingId: bookingId, tab: this.activeTab }),
    });
  }

  private listBookingIds() {
    return (this.route.snapshot.queryParamMap.get('listIds') || '')
      .split(',')
      .map(value => value.trim())
      .filter(Boolean);
  }

  private detailContextQueryParams(overrides: Record<string, string> = {}) {
    const params = this.route.snapshot.queryParamMap;
    const query: Record<string, string> = {};
    for (const key of params.keys) {
      const value = params.get(key);
      if (value !== null && key !== 'action') {
        query[key] = value;
      }
    }
    return { ...query, ...overrides };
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

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  label(value?: string | null, group: 'booking' | 'payment' | 'room' = 'booking') {
    if (!value) {
      return '--';
    }
    return this.t(`status.${group}.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  tabLabel(tab: BookingSectionTab) {
    return this.t(`frontOffice.bookingDetail.section.${tab.key}`, tab.label);
  }

  isTabActive(tab: BookingSectionTab) {
    return this.activeTab === tab.key || Boolean(tab.aliases?.includes(this.activeTab));
  }

  activeTabDefinition() {
    return this.tabs.find(tab => this.isTabActive(tab)) ?? this.tabs[0];
  }

  isChargesSectionActive() {
    return this.activeTab === 'rates' || this.activeTab === 'payments' || this.activeTab === 'folio';
  }

  isSourceSectionActive() {
    return this.activeTab === 'source' || this.activeTab === 'documents' || this.activeTab === 'communication';
  }

  isHistorySectionActive() {
    return this.activeTab === 'audit' || this.activeTab === 'notes';
  }

  private editTabForActiveTab(): DetailTab {
    if (this.activeTab === 'documents' || this.activeTab === 'communication' || this.activeTab === 'source' || this.activeTab === 'audit') {
      return 'notes';
    }

    return this.activeTab;
  }

  bookingHistorySummary(item: BookingPlannerModificationHistoryItem): string {
    const oldValue = parseHistoryJson(item.oldValueJson);
    const newValue = parseHistoryJson(item.newValueJson);
    const parts: string[] = [];
    const oldDates = historyDateRange(oldValue);
    const newDates = historyDateRange(newValue);
    if (oldDates || newDates) {
      parts.push(`${oldDates || '--'} -> ${newDates || '--'}`);
    }

    const oldRoom = historyString(oldValue, 'roomNumber') || historyString(oldValue, 'roomId');
    const newRoom = historyString(newValue, 'roomNumber') || historyString(newValue, 'roomId');
    if (oldRoom || newRoom) {
      parts.push(`${this.t('frontOffice.common.room', 'Room')}: ${oldRoom || '--'} -> ${newRoom || '--'}`);
    }

    const oldAmount = historyNumber(oldValue, 'grandTotalAmount');
    const newAmount = historyNumber(newValue, 'grandTotalAmount');
    if (oldAmount !== null || newAmount !== null) {
      parts.push(`${oldAmount === null ? '--' : this.money(oldAmount)} -> ${newAmount === null ? '--' : this.money(newAmount)}`);
    }

    const paymentStatus = historyString(newValue, 'paymentStatus');
    if (paymentStatus) {
      parts.push(`${this.t('payment.status', 'Payment Status')}: ${this.label(paymentStatus, 'payment')}`);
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

  bookingTypeText(value?: string | null) {
    if (!value) {
      return '--';
    }
    return this.t(`frontOffice.bookingType.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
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
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: unknown; detail?: unknown; title?: unknown; errors?: Record<string, unknown> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flatMap(value => Array.isArray(value) ? value : [value]).filter(Boolean) : [];
  const firstError = errors.map(readableMessage).find(Boolean);
  return firstError || readableMessage(body?.message) || readableMessage(body?.detail) || readableMessage(body?.title) || fallback;
}

function readableMessage(value: unknown): string {
  if (typeof value === 'string') {
    return value;
  }

  if (typeof value === 'number' || typeof value === 'boolean') {
    return String(value);
  }

  if (value && typeof value === 'object') {
    const candidate = value as { message?: unknown; error?: unknown; description?: unknown; title?: unknown };
    return readableMessage(candidate.message)
      || readableMessage(candidate.error)
      || readableMessage(candidate.description)
      || readableMessage(candidate.title);
  }

  return '';
}

function todayInput() {
  const now = new Date();
  const month = `${now.getMonth() + 1}`.padStart(2, '0');
  const day = `${now.getDate()}`.padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}

function enumKey(value: string) {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase())
    .replace(/^./, char => char.toLowerCase());
}

function detailTabFromQuery(value: string | null): DetailTab {
  if (isDetailTab(value)) {
    return value;
  }

  if (value === 'rooms' || value === 'stay-room-details') return 'stay';
  if (value === 'customer' || value === 'guests' || value === 'guest-customer') return 'guestCustomer';
  if (value === 'price' || value === 'rates-charges') return 'rates';
  if (value === 'history') return 'audit';
  return 'summary';
}

function isDetailTab(value: string | null): value is DetailTab {
  return value === 'summary'
    || value === 'stay'
    || value === 'guestCustomer'
    || value === 'rates'
    || value === 'payments'
    || value === 'folio'
    || value === 'documents'
    || value === 'communication'
    || value === 'source'
    || value === 'audit'
    || value === 'notes';
}

function parseHistoryJson(value: unknown): Record<string, unknown> | null {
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

function historyDateRange(value: Record<string, unknown> | null): string {
  const checkInDate = historyString(value, 'checkInDate') || historyString(value, 'fromDate');
  const checkoutDate = historyString(value, 'checkoutDate') || historyString(value, 'toDate');
  return checkInDate && checkoutDate ? formatDateRange(checkInDate, checkoutDate) : '';
}

function historyString(value: Record<string, unknown> | null, key: string): string {
  const raw = value?.[key];
  return typeof raw === 'string' ? raw : '';
}

function historyNumber(value: Record<string, unknown> | null, key: string): number | null {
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

function formatDateRange(fromDate: string, toDate: string): string {
  return `${formatDisplayDate(fromDate)} to ${formatDisplayDate(toDate)}`;
}

function formatDisplayDate(value: string): string {
  const date = new Date(`${value}T00:00:00`);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  return date.toLocaleDateString('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });
}
