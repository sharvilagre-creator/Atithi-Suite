import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type {
  BookingBasicEditRequest,
  BookingCustomerEditRequest,
  BookingGuestEditItem,
  BookingGuestEditRequest,
  BookingOperationsDetail,
  BookingOperationsDocument,
  BookingOperationsGuest,
} from '../../core/models/booking-operations.model';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { DocumentType } from '../../core/models/guest-customer.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { TranslationService } from '../../core/services/translation.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import { CollectPaymentDialogComponent } from '../billing-payments/collect-payment-dialog.component';
import { PaymentReceiptDialogComponent } from '../billing-payments/payment-receipt-dialog.component';

type EditTab = 'notes' | 'customer' | 'guests' | 'stay' | 'price' | 'payment';

@Component({
  selector: 'app-booking-edit-page',
  standalone: true,
  imports: [CommonModule, FormsModule, CollectPaymentDialogComponent, PaymentReceiptDialogComponent],
  template: `
    <section class="ops-page">
      @if (loading) {
        <div class="loading-row"><span></span></div>
      } @else if (errorMessage && !detail) {
        <section class="alert error">{{ errorMessage }}</section>
      } @else if (detail) {
        <header class="edit-header">
          <div>
            <h1>{{ t('frontOffice.bookingEdit.title', 'Edit Booking') }}: {{ detail.booking.bookingNumber }}</h1>
            <p>
              <span class="badge booking">{{ label(detail.booking.bookingStatus) }}</span>
              <span class="badge payment">{{ label(detail.booking.paymentStatus, 'payment') }}</span>
            </p>
          </div>
          <div class="header-actions">
            <button type="button" class="primary-btn" (click)="saveCurrentTab()" [disabled]="saving || !canSaveCurrentTab()">{{ t('frontOffice.bookingEdit.saveChanges', 'Save Changes') }}</button>
            @if (canCollectBalance()) {
              <button type="button" class="primary-btn collect-btn" (click)="collectBalance()">{{ t('frontOffice.arrivals.collectBalance', 'Collect Balance') }}</button>
            }
            @if (activeTab === 'stay') {
              <button type="button" class="secondary-btn" (click)="openPlannerForModification()">{{ t('frontOffice.bookingEdit.modifyStayPlanner', 'Modify Stay in Planner') }}</button>
            }
            <button type="button" class="secondary-btn" (click)="cancel()">{{ t('frontOffice.bookingEdit.cancelEdit', 'Cancel Edit') }}</button>
            <button type="button" class="secondary-btn" (click)="view()">{{ t('frontOffice.bookingEdit.backToView', 'Back to View') }}</button>
          </div>
        </header>

        @if (errorMessage) {
          <section class="alert error">{{ errorMessage }}</section>
        }
        @if (successMessage) {
          <section class="alert success">{{ successMessage }}</section>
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

        <nav class="tabs">
          @for (tab of tabs; track tab.key) {
            <button type="button" [class.active]="activeTab === tab.key" (click)="activeTab = tab.key">{{ tabLabel(tab) }}</button>
          }
        </nav>

        <section class="edit-panel">
          @if (activeTab === 'notes') {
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

          @if (activeTab === 'customer') {
            <h2>{{ t('frontOffice.bookingEdit.tab.customer', 'Customer') }}</h2>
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

          @if (activeTab === 'guests') {
            <h2>{{ t('frontOffice.bookingEdit.tab.guests', 'Guests') }}</h2>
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
            <h2>{{ t('frontOffice.bookingEdit.tab.stay', 'Stay & Rooms') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.stayPlannerOnly', 'Room moves, date changes, and rate changes are controlled through planner workflows so inventory, assignments, and pricing stay consistent.') }}</p>
            <dl>
              <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ detail.booking.checkInDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ detail.booking.checkoutDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ detail.booking.totalNights }}</dd></div>
              <div><dt>{{ t('frontOffice.bookingEdit.roomSummary', 'Room Summary') }}</dt><dd>{{ detail.booking.roomSummary }}</dd></div>
            </dl>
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

          @if (activeTab === 'price') {
            <h2>{{ t('frontOffice.bookingEdit.tab.price', 'Price & Policy') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.priceReadonly', 'Financial fields are readonly. Backend recalculation is required for major modifications.') }}</p>
            <dl>
              <div><dt>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</dt><dd>{{ money(detail.booking.grandTotalAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.paid', 'Paid') }}</dt><dd>{{ money(detail.booking.paidAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(detail.booking.balanceAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.noShowPending.refundDue', 'Refund Due') }}</dt><dd>{{ money(detail.booking.refundDueAmount) }}</dd></div>
            </dl>
          }

          @if (activeTab === 'payment') {
            <h2>{{ t('frontOffice.bookingEdit.tab.payment', 'Payment Option') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.paymentActionHint', 'Payments are posted through the billing flow. Use Collect Balance to record a payment and issue a receipt.') }}</p>
            @if (canCollectBalance()) {
              <div class="inline-actions">
                <button type="button" class="primary-btn collect-btn" (click)="collectBalance()">{{ t('frontOffice.arrivals.collectBalance', 'Collect Balance') }}</button>
              </div>
            }
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.receipt', 'Receipt') }}</th><th>{{ t('frontOffice.common.mode', 'Mode') }}</th><th>{{ t('frontOffice.common.amount', 'Amount') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th></tr></thead>
                <tbody>
                  @for (payment of detail.payments; track payment.paymentId) {
                    <tr><td>{{ payment.receiptNumber || '--' }}</td><td>{{ payment.paymentMode }}</td><td>{{ money(payment.paymentAmount) }}</td><td>{{ payment.paymentStatus }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>
      }
    </section>
  `,
  styles: [`
    .ops-page { display: grid; gap: 14px; padding: 22px 18px 82px; background: #e9eaec; color: #0f1f33; }
    .edit-header { display: flex; justify-content: space-between; gap: 16px; align-items: flex-start; }
    h1 { margin: 0; color: #031c38; font-size: 22px; text-transform: uppercase; }
    h2 { margin: 0 0 10px; color: #102a43; font-size: 16px; }
    .edit-header p, .header-actions, .tabs { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; margin: 6px 0 0; }
    .primary-btn, .secondary-btn, .tabs button { min-height: 34px; border: 0; border-bottom: 3px solid #d9a441; padding: 0 12px; font-weight: 800; cursor: pointer; }
    .primary-btn { background: #062c55; color: #fff; }
    .collect-btn { background: #146c57; border-bottom-color: #d9a441; }
    .secondary-btn, .tabs button { background: #e8eef5; color: #23364d; border-bottom-color: #8fa1b5; }
    .tabs button.active { background: #062c55; color: #fff; border-bottom-color: #d9a441; }
    button:disabled { opacity: .55; cursor: not-allowed; }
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
    .inline-actions { display: flex; gap: 8px; margin-bottom: 10px; }
    dl { display: grid; margin: 0; border: 1px solid #e2e8f0; padding: 0 12px; }
    dl div { display: grid; grid-template-columns: 150px 1fr; gap: 10px; border-bottom: 1px solid #edf2f7; padding: 9px 0; }
    dt { color: #64748b; font-weight: 800; }
    dd { margin: 0; color: #0f172a; font-weight: 700; }
    .table-wrap { overflow: auto; }
    .table-wrap.compact { max-height: 240px; margin-top: 10px; }
    table { width: 100%; border-collapse: collapse; font-size: 13px; }
    th { background: #edf2f7; color: #24364b; text-align: left; white-space: nowrap; }
    th, td { border-top: 1px solid #e2e8f0; padding: 10px; vertical-align: top; }
    .loading-row { min-height: 360px; display: grid; place-items: center; }
    .loading-row span { width: 28px; height: 28px; border: 3px solid #cbd5e1; border-top-color: #062c55; border-radius: 50%; animation: spin .8s linear infinite; }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 900px) { .form-grid.three { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 720px) { .edit-header, .form-grid, .form-grid.three { display: grid; grid-template-columns: 1fr; } .wide { grid-column: auto; } .guest-edit-card header { align-items: flex-start; flex-direction: column; } }
  `],
})
export class BookingEditPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly bookingApi = inject(BookingOperationsService);
  private readonly paymentApi = inject(BookingPaymentService);
  private readonly guestCustomerApi = inject(GuestCustomerService);
  private readonly walkInApi = inject(WalkInBookingService);
  private readonly translations = inject(TranslationService);

  detail: BookingOperationsDetail | null = null;
  basic: BookingBasicEditRequest = { rowVersion: '' };
  customer: BookingCustomerEditRequest = { bookingRowVersion: '', customerRowVersion: '' };
  guestEdit: BookingGuestEditRequest = { bookingRowVersion: '', guests: [] };
  documentTypes: DocumentType[] = [];
  selectedPaymentSummary: PaymentSummary | null = null;
  receipt: PaymentReceipt | null = null;
  uploadingGuestId: string | null = null;
  loading = true;
  saving = false;
  errorMessage = '';
  successMessage = '';
  activeTab: EditTab = 'notes';
  readonly tabs: { key: EditTab; label: string }[] = [
    { key: 'notes', label: 'Notes' },
    { key: 'customer', label: 'Customer' },
    { key: 'guests', label: 'Guests' },
    { key: 'stay', label: 'Stay & Rooms' },
    { key: 'price', label: 'Price & Policy' },
    { key: 'payment', label: 'Payment Option' },
  ];

  ngOnInit() {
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
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingDetail.loadFailed', 'Unable to load booking.'));
        this.loading = false;
      },
    });
  }

  saveBasic() {
    if (!this.detail || !this.canEditNotes()) return;
    this.errorMessage = '';
    this.successMessage = '';
    this.saving = true;
    this.bookingApi.updateBasic(this.detail.booking.bookingId, this.basic).subscribe({
      next: detail => {
        this.setDetail(detail);
        this.successMessage = this.t('frontOffice.bookingEdit.saved', 'Booking changes saved.');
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
    return Boolean(this.detail?.permissions.canEditNotes ?? this.detail?.permissions.canEdit);
  }

  canEditCustomer() {
    return Boolean(this.detail?.permissions.canModifyCustomer);
  }

  canEditGuests() {
    return Boolean(this.detail?.permissions.canEditGuestIdentity || this.detail?.permissions.canModifyGuest);
  }

  canCollectBalance() {
    return Boolean(this.detail?.permissions.canCollectPayment && Number(this.detail.booking.balanceAmount || 0) > 0);
  }

  canSaveCurrentTab() {
    if (!this.detail) return false;
    if (this.activeTab === 'notes') return this.canEditNotes();
    if (this.activeTab === 'customer') return this.canEditCustomer();
    if (this.activeTab === 'guests') return this.canEditGuests();
    return false;
  }

  saveCurrentTab() {
    if (this.activeTab === 'customer') {
      this.saveCustomer();
      return;
    }
    if (this.activeTab === 'guests') {
      this.saveGuests();
      return;
    }
    this.saveBasic();
  }

  saveCustomer() {
    if (!this.detail || !this.canEditCustomer()) return;
    this.errorMessage = '';
    this.successMessage = '';
    this.saving = true;
    this.bookingApi.updateCustomer(this.detail.booking.bookingId, this.customer).subscribe({
      next: detail => {
        this.setDetail(detail);
        this.successMessage = this.t('frontOffice.bookingEdit.customerSaved', 'Customer details saved.');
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
    this.successMessage = '';
    this.saving = true;
    this.bookingApi.updateGuests(this.detail.booking.bookingId, this.guestEdit).subscribe({
      next: detail => {
        this.setDetail(detail);
        this.successMessage = this.t('frontOffice.bookingEdit.guestsSaved', 'Guest and identity details saved.');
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
      this.bookingApi.detail(this.detail.booking.bookingId).subscribe(detail => this.setDetail(detail));
    }
    this.paymentApi.receipt(paymentId).subscribe({
      next: receipt => this.receipt = receipt,
      error: error => this.errorMessage = apiMessage(error, this.t('frontOffice.arrivals.receiptLoadFailed', 'Payment collected, but receipt could not be loaded.')),
    });
  }

  openPlannerForModification() {
    if (!this.detail) return;
    this.router.navigate(['/admin/front-office/bookings/planner'], {
      queryParams: {
        bookingId: this.detail.booking.bookingId,
        hotelId: this.detail.booking.hotelId,
        date: this.detail.booking.checkInDate,
      },
    });
  }

  uploadGuestDocument(event: Event, guest: BookingGuestEditItem) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file || !guest.guestId) return;

    this.errorMessage = '';
    this.uploadingGuestId = guest.guestId;
    this.walkInApi.uploadIdProof(file).subscribe({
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
    window.open(guest.documentFileUrl, '_blank', 'noopener');
  }

  guestDocumentLabel(guest: BookingGuestEditItem) {
    if (guest.documentFileName) return guest.documentFileName;
    if (guest.documentFileUrl) return guest.documentFileUrl;
    return this.t('frontOffice.walkIn.noIdProofUploaded', 'No ID proof uploaded');
  }

  view() {
    if (!this.detail) return;
    this.router.navigate(['/admin/front-office/bookings', this.detail.booking.bookingId, 'view']);
  }

  cancel() {
    this.view();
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

  tabLabel(tab: { key: EditTab; label: string }) {
    return this.t(`frontOffice.bookingEdit.tab.${tab.key}`, tab.label);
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
