import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import type { BookingOperationsDetail } from '../../core/models/booking-operations.model';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { BookingPlannerModificationHistoryItem } from '../../core/models/booking-planner.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { TranslationService } from '../../core/services/translation.service';
import { CancelBookingDialogComponent } from '../booking-lifecycle/cancel-booking-dialog.component';
import { MarkNoShowDialogComponent } from '../booking-lifecycle/mark-no-show-dialog.component';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';

type DetailTab = 'summary' | 'rooms' | 'customer' | 'guests' | 'price' | 'payments' | 'folio' | 'documents' | 'notes' | 'history' | 'audit';

@Component({
  selector: 'app-booking-detail-page',
  standalone: true,
  imports: [CommonModule, CancelBookingDialogComponent, MarkNoShowDialogComponent, CollectPaymentDialogComponent, PaymentReceiptDialogComponent],
  template: `
    <section class="ops-page">
      @if (loading) {
        <div class="loading-row"><span></span></div>
      } @else if (errorMessage) {
        <section class="alert error">{{ errorMessage }}</section>
      } @else if (detail) {
        <header class="detail-header">
          <div>
            <h1>{{ t('frontOffice.bookingDetail.title', 'Booking Details') }}: {{ detail.booking.bookingNumber }}</h1>
            <p>
              <span class="badge booking">{{ label(detail.booking.bookingStatus) }}</span>
              <span class="badge payment">{{ label(detail.booking.paymentStatus, 'payment') }}</span>
            </p>
          </div>
          <div class="header-actions">
            <button type="button" class="primary-btn" (click)="edit()" [disabled]="!canOpenEdit()">{{ t('common.edit', 'Edit') }}</button>
            @if (canCollectBalance()) {
              <button type="button" class="primary-btn collect-btn" (click)="collectBalance()">{{ t('frontOffice.arrivals.collectBalance', 'Collect Balance') }}</button>
            }
            <button type="button" class="secondary-btn" (click)="showCancelDialog = true" [disabled]="!canCancel()">{{ t('frontOffice.bookingDetail.cancelBooking', 'Cancel Booking') }}</button>
            <button type="button" class="secondary-btn" (click)="showNoShowDialog = true" [disabled]="!canMarkNoShow()">{{ t('frontOffice.noShowPending.markNoShow', 'Mark No-show') }}</button>
            @if (detail.permissions.canPrintVoucher) {
              <button type="button" class="secondary-btn">{{ t('frontOffice.bookingList.printVoucher', 'Print Voucher') }}</button>
            }
            @if (detail.permissions.canSendConfirmation) {
              <button type="button" class="secondary-btn">{{ t('frontOffice.bookingList.sendConfirmation', 'Send Confirmation') }}</button>
            }
            <button type="button" class="secondary-btn" (click)="viewFolio()">{{ t('frontOffice.inHouse.viewFolio', 'View Folio') }}</button>
            <button type="button" class="secondary-btn" (click)="back()">{{ t('frontOffice.bookingDetail.backToList', 'Back to List') }}</button>
          </div>
        </header>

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

        <nav class="tabs" [attr.aria-label]="t('frontOffice.bookingDetail.tabs', 'Booking detail tabs')">
          @for (tab of tabs; track tab.key) {
            <button type="button" [class.active]="activeTab === tab.key" (click)="activeTab = tab.key">{{ tabLabel(tab) }}</button>
          }
        </nav>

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

          @if (activeTab === 'rooms') {
            <h2>{{ t('frontOffice.bookingDetail.tab.rooms', 'Stay & Rooms') }}</h2>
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

          @if (activeTab === 'customer') {
            <h2>{{ t('frontOffice.bookingDetail.tab.customer', 'Customer') }}</h2>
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

          @if (activeTab === 'guests') {
            <h2>{{ t('frontOffice.bookingDetail.tab.guests', 'Guests') }}</h2>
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

          @if (activeTab === 'price') {
            <h2>{{ t('frontOffice.bookingDetail.tab.price', 'Price Breakdown') }}</h2>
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

          @if (activeTab === 'payments') {
            <h2>{{ t('frontOffice.bookingDetail.tab.payments', 'Payments') }}</h2>
            @if (canCollectBalance()) {
              <div class="folio-actions compact-actions">
                <button type="button" class="primary-btn collect-btn" (click)="collectBalance()">{{ t('frontOffice.arrivals.collectBalance', 'Collect Balance') }}</button>
              </div>
            }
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

          @if (activeTab === 'folio') {
            <h2>{{ t('frontOffice.bookingDetail.tab.folio', 'Folio / Charges') }}</h2>
            <dl class="wide-dl">
              <div><dt>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</dt><dd>{{ detail.booking.bookingNumber }}</dd></div>
              <div><dt>{{ t('payment.status', 'Payment Status') }}</dt><dd>{{ label(detail.booking.paymentStatus, 'payment') }}</dd></div>
              <div><dt>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</dt><dd>{{ money(detail.booking.grandTotalAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.paid', 'Paid') }}</dt><dd>{{ money(detail.booking.paidAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.currentBalance', 'Current Balance') }}</dt><dd>{{ money(detail.booking.balanceAmount) }}</dd></div>
            </dl>
            <div class="folio-actions">
              <button type="button" class="primary-btn" (click)="viewFolio()">{{ t('frontOffice.bookingDetail.openFolio', 'Open Folio') }}</button>
              <button type="button" class="secondary-btn" (click)="postCharge()">{{ t('frontOffice.inHouse.postCharge', 'Post Charge') }}</button>
              @if (canCollectBalance()) {
                <button type="button" class="primary-btn collect-btn" (click)="collectBalance()">{{ t('frontOffice.inHouse.collectPayment', 'Collect Payment') }}</button>
              }
            </div>
          }

          @if (activeTab === 'documents') {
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

          @if (activeTab === 'notes') {
            <h2>{{ t('frontOffice.bookingDetail.tab.notes', 'Notes & Requests') }}</h2>
            <dl class="wide-dl">
              <div><dt>{{ t('frontOffice.common.specialRequest', 'Special Request') }}</dt><dd>{{ detail.booking.specialRequest || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.internalRemarks', 'Internal Remarks') }}</dt><dd>{{ detail.booking.remarks || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.newReservation.sourceReferenceNumber', 'Source Reference') }}</dt><dd>{{ detail.booking.sourceReferenceNumber || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.expectedArrival', 'Expected Arrival') }}</dt><dd>{{ detail.booking.expectedArrivalTime || '--' }}</dd></div>
            </dl>
          }

          @if (activeTab === 'history') {
            <h2>{{ t('frontOffice.bookingDetail.tab.history', 'Status History') }}</h2>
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

          @if (activeTab === 'audit') {
            <section class="audit-header">
              <div>
                <h2>{{ t('frontOffice.bookingDetail.tab.audit', 'Audit Trail') }}</h2>
                <p>{{ t('frontOffice.bookingDetail.auditSubtitle', 'Planner modifications with old and new stay, room, amount, and payment impact.') }}</p>
              </div>
              <button type="button" class="secondary-btn" (click)="refreshModificationHistory()" [disabled]="modificationHistoryLoading || !detail">
                {{ t('frontOffice.common.refresh', 'Refresh') }}
              </button>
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
      }
    </section>
  `,
  styles: [`
    .ops-page { display: grid; gap: 14px; padding: 22px 18px 82px; background: #e9eaec; color: #0f1f33; }
    .detail-header { display: flex; justify-content: space-between; gap: 16px; align-items: flex-start; }
    h1 { margin: 0; color: #031c38; font-size: 22px; text-transform: uppercase; }
    h2 { margin: 0 0 10px; color: #102a43; font-size: 16px; }
    .detail-header p, .header-actions { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; margin: 6px 0 0; }
    .primary-btn, .secondary-btn, .tabs button { min-height: 34px; border: 0; border-bottom: 3px solid #d9a441; padding: 0 12px; font-weight: 800; cursor: pointer; }
    .primary-btn { background: #062c55; color: #fff; }
    .secondary-btn, .tabs button { background: #e8eef5; color: #23364d; border-bottom-color: #8fa1b5; }
    button:disabled { opacity: .55; cursor: not-allowed; }
    .badge { display: inline-flex; border: 1px solid #cbd5e1; background: #eef2f7; padding: 4px 7px; font-size: 12px; font-weight: 800; }
    .badge.booking { border-color: #bfdbfe; background: #eff6ff; color: #1e3a8a; }
    .badge.payment { border-color: #bbf7d0; background: #f0fdf4; color: #166534; }
    .hero-grid { display: grid; grid-template-columns: repeat(10, minmax(110px, 1fr)); gap: 8px; }
    .hero-grid div, .tab-panel, .info-grid section { border: 1px solid #cbd5e1; background: #fff; padding: 10px; }
    .hero-grid span { display: block; color: #64748b; font-size: 12px; font-weight: 700; }
    .hero-grid strong { display: block; margin-top: 4px; color: #0f172a; font-size: 15px; }
    .tabs { display: flex; gap: 6px; flex-wrap: wrap; }
    .tabs button.active { background: #062c55; color: #fff; border-bottom-color: #d9a441; }
    .info-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 10px; }
    dl { display: grid; gap: 0; margin: 0; }
    dl div { display: grid; grid-template-columns: 150px 1fr; gap: 10px; border-bottom: 1px solid #edf2f7; padding: 9px 0; }
    .wide-dl { border: 1px solid #e2e8f0; padding: 0 12px; }
    .folio-actions { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 12px; }
    .compact-actions { margin: 0 0 10px; }
    .collect-btn { background: #146c57; border-bottom-color: #d9a441; }
    dt { color: #64748b; font-weight: 800; }
    dd { margin: 0; color: #0f172a; font-weight: 700; }
    .table-wrap { overflow: auto; margin-bottom: 16px; }
    .table-wrap.compact { max-height: 280px; }
    table { width: 100%; border-collapse: collapse; font-size: 13px; }
    th { background: #edf2f7; color: #24364b; text-align: left; white-space: nowrap; }
    th, td { border-top: 1px solid #e2e8f0; padding: 10px; vertical-align: top; }
    .loading-row { min-height: 360px; display: grid; place-items: center; }
    .compact-loader { min-height: 140px; }
    .loading-row span { width: 28px; height: 28px; border: 3px solid #cbd5e1; border-top-color: #062c55; border-radius: 50%; animation: spin .8s linear infinite; }
    .alert { border: 1px solid #fecaca; background: #fef2f2; color: #991b1b; padding: 12px; font-weight: 800; }
    .muted { color: #64748b; }
    .audit-header { display: flex; justify-content: space-between; gap: 12px; align-items: flex-start; margin-bottom: 12px; }
    .audit-header p { margin: 4px 0 0; color: #64748b; font-weight: 700; }
    .audit-list { display: grid; gap: 10px; padding: 0; margin: 0; list-style: none; }
    .audit-list li { border: 1px solid #bfd4ee; border-left: 5px solid #0f5d9a; border-radius: 8px; background: #f8fbff; padding: 12px; box-shadow: 0 8px 22px rgba(15, 93, 154, .08); }
    .audit-row-head { display: flex; justify-content: space-between; gap: 12px; align-items: flex-start; }
    .audit-row-head div { display: grid; gap: 3px; }
    .audit-row-head strong { color: #083b6f; font-size: 15px; }
    .audit-row-head span, .audit-row-head em, .audit-list small { color: #5b6f88; font-size: 12px; font-weight: 800; font-style: normal; }
    .audit-list p { margin: 10px 0 8px; color: #0f1f33; font-weight: 800; line-height: 1.45; }
    .empty-audit { display: grid; gap: 6px; border: 1px dashed #b6c7da; border-radius: 8px; background: #f8fafc; padding: 18px; color: #475569; }
    .empty-audit strong { color: #102a43; }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 1100px) { .hero-grid, .info-grid { grid-template-columns: repeat(3, 1fr); } }
    @media (max-width: 720px) { .detail-header, .audit-header, .audit-row-head { display: grid; } .hero-grid, .info-grid { grid-template-columns: 1fr; } }
  `],
})
export class BookingDetailPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly bookingApi = inject(BookingOperationsService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly translations = inject(TranslationService);

  detail: BookingOperationsDetail | null = null;
  loading = true;
  errorMessage = '';
  activeTab: DetailTab = 'summary';
  showCancelDialog = false;
  showNoShowDialog = false;
  selectedPaymentSummary: PaymentSummary | null = null;
  receipt: PaymentReceipt | null = null;
  modificationHistory: BookingPlannerModificationHistoryItem[] = [];
  modificationHistoryLoading = false;
  modificationHistoryError = '';
  readonly tabs: { key: DetailTab; label: string }[] = [
    { key: 'summary', label: 'Summary' },
    { key: 'rooms', label: 'Stay & Rooms' },
    { key: 'customer', label: 'Customer' },
    { key: 'guests', label: 'Guests' },
    { key: 'price', label: 'Price Breakdown' },
    { key: 'payments', label: 'Payments' },
    { key: 'folio', label: 'Folio / Charges' },
    { key: 'documents', label: 'Documents' },
    { key: 'notes', label: 'Notes & Requests' },
    { key: 'history', label: 'Status History' },
    { key: 'audit', label: 'Audit Trail' },
  ];

  ngOnInit() {
    const bookingId = this.route.snapshot.paramMap.get('bookingId');
    if (!bookingId) {
      this.errorMessage = this.t('validation.bookingIdRequired', 'Booking id is required.');
      this.loading = false;
      return;
    }

    const requestedTab = this.route.snapshot.queryParamMap.get('tab');
    if (isDetailTab(requestedTab)) {
      this.activeTab = requestedTab;
    }

    this.loadDetail(bookingId);
  }

  lifecycleCompleted() {
    this.showCancelDialog = false;
    this.showNoShowDialog = false;
    if (this.detail) {
      this.loadDetail(this.detail.booking.bookingId);
      this.activeTab = 'history';
    }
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
    const permissions = this.detail?.permissions;
    return Boolean(permissions?.canEditNotes || permissions?.canModifyCustomer || permissions?.canEditGuestIdentity || permissions?.canModifyGuest);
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
        this.loadModificationHistory(detail.booking.bookingId, detail.booking.hotelId);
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

  edit() {
    if (!this.detail) return;
    this.router.navigate(['/admin/front-office/bookings', this.detail.booking.bookingId, 'edit']);
  }

  back() {
    this.router.navigate(['/admin/front-office/bookings']);
  }

  viewFolio() {
    if (!this.detail) return;
    this.router.navigate(['/admin/billing/folios', this.detail.booking.bookingId]);
  }

  postCharge() {
    if (!this.detail) return;
    this.router.navigate(['/admin/billing/post-charges'], { queryParams: { bookingId: this.detail.booking.bookingId } });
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

  tabLabel(tab: { key: DetailTab; label: string }) {
    return this.t(`frontOffice.bookingDetail.tab.${tab.key}`, tab.label);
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

function isDetailTab(value: string | null): value is DetailTab {
  return value === 'summary'
    || value === 'rooms'
    || value === 'customer'
    || value === 'guests'
    || value === 'price'
    || value === 'payments'
    || value === 'folio'
    || value === 'documents'
    || value === 'notes'
    || value === 'history'
    || value === 'audit';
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
