import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { BookingBasicEditRequest, BookingOperationsDetail } from '../../core/models/booking-operations.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { TranslationService } from '../../core/services/translation.service';

type EditTab = 'notes' | 'customer' | 'guests' | 'stay' | 'price' | 'payment';

@Component({
  selector: 'app-booking-edit-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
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
            <button type="button" class="primary-btn" (click)="saveBasic()" [disabled]="saving || !canEditBasic()">{{ t('frontOffice.bookingEdit.saveChanges', 'Save Changes') }}</button>
            <button type="button" class="secondary-btn" disabled>{{ t('frontOffice.common.recalculatePrice', 'Recalculate Price') }}</button>
            <button type="button" class="secondary-btn" disabled>{{ t('frontOffice.common.checkAvailability', 'Check Availability') }}</button>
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
            <p class="muted">{{ t('frontOffice.bookingEdit.customerReadonly', 'Customer editing is reserved for the safe-edit implementation slice. Current details are readonly.') }}</p>
            @if (detail.customer) {
              <dl>
                <div><dt>{{ t('frontOffice.common.name', 'Name') }}</dt><dd>{{ fullName(detail.customer.firstName, detail.customer.lastName) || detail.customer.companyName || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.mobile', 'Mobile') }}</dt><dd>{{ detail.customer.mobileNumber || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.email', 'Email') }}</dt><dd>{{ detail.customer.email || '--' }}</dd></div>
                <div><dt>{{ t('frontOffice.common.billing', 'Billing') }}</dt><dd>{{ detail.customer.billingName || '--' }}</dd></div>
              </dl>
            }
          }

          @if (activeTab === 'guests') {
            <h2>{{ t('frontOffice.bookingEdit.tab.guests', 'Guests') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.guestsReadonly', 'Guest editing is reserved for the safe-edit implementation slice. Current guests are readonly.') }}</p>
            <div class="table-wrap">
              <table>
                <thead><tr><th>{{ t('frontOffice.common.name', 'Name') }}</th><th>{{ t('frontOffice.common.mobile', 'Mobile') }}</th><th>{{ t('frontOffice.common.primary', 'Primary') }}</th><th>{{ t('frontOffice.common.identityVerified', 'Identity Verified') }}</th><th>{{ t('frontOffice.common.status', 'Status') }}</th></tr></thead>
                <tbody>
                  @for (guest of detail.guests; track guest.bookingGuestId) {
                    <tr><td>{{ guest.guestName }}</td><td>{{ guest.mobileNumber || '--' }}</td><td>{{ yesNo(guest.isPrimaryGuest) }}</td><td>{{ yesNo(guest.identityVerified) }}</td><td>{{ guest.status }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (activeTab === 'stay') {
            <h2>{{ t('frontOffice.bookingEdit.tab.stay', 'Stay & Rooms') }}</h2>
            <p class="muted">{{ t('frontOffice.bookingEdit.stayReadonly', 'Dates, room type, room count, and rate plan are readonly in MVP. Use modification quote in a later slice.') }}</p>
            <dl>
              <div><dt>{{ t('frontOffice.common.checkIn', 'Check-in') }}</dt><dd>{{ detail.booking.checkInDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.checkout', 'Checkout') }}</dt><dd>{{ detail.booking.checkoutDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.nights', 'Nights') }}</dt><dd>{{ detail.booking.totalNights }}</dd></div>
              <div><dt>{{ t('frontOffice.bookingEdit.roomSummary', 'Room Summary') }}</dt><dd>{{ detail.booking.roomSummary }}</dd></div>
            </dl>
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
            <p class="muted">{{ t('frontOffice.bookingEdit.paymentReadonly', 'Payment collection and refund actions are outside this MVP.') }}</p>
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
    .secondary-btn, .tabs button { background: #e8eef5; color: #23364d; border-bottom-color: #8fa1b5; }
    .tabs button.active { background: #062c55; color: #fff; border-bottom-color: #d9a441; }
    button:disabled { opacity: .55; cursor: not-allowed; }
    .badge { display: inline-flex; border: 1px solid #cbd5e1; background: #eef2f7; padding: 4px 7px; font-size: 12px; font-weight: 800; }
    .badge.booking { border-color: #bfdbfe; background: #eff6ff; color: #1e3a8a; }
    .badge.payment { border-color: #bbf7d0; background: #f0fdf4; color: #166534; }
    .edit-panel { border: 1px solid #cbd5e1; background: #fff; padding: 14px; }
    .form-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; }
    .wide { grid-column: 1 / -1; }
    label { display: grid; gap: 5px; color: #475569; font-size: 12px; font-weight: 700; }
    input, textarea { width: 100%; border: 1px solid #b7c2d0; background: #fff; padding: 9px 10px; font: inherit; font-size: 13px; }
    textarea { resize: vertical; }
    .alert { border: 1px solid; padding: 12px; font-weight: 800; }
    .alert.error { border-color: #fecaca; background: #fef2f2; color: #991b1b; }
    .alert.success { border-color: #86efac; background: #f0fdf4; color: #166534; }
    .muted { color: #64748b; margin-top: 0; }
    dl { display: grid; margin: 0; border: 1px solid #e2e8f0; padding: 0 12px; }
    dl div { display: grid; grid-template-columns: 150px 1fr; gap: 10px; border-bottom: 1px solid #edf2f7; padding: 9px 0; }
    dt { color: #64748b; font-weight: 800; }
    dd { margin: 0; color: #0f172a; font-weight: 700; }
    .table-wrap { overflow: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 13px; }
    th { background: #edf2f7; color: #24364b; text-align: left; white-space: nowrap; }
    th, td { border-top: 1px solid #e2e8f0; padding: 10px; vertical-align: top; }
    .loading-row { min-height: 360px; display: grid; place-items: center; }
    .loading-row span { width: 28px; height: 28px; border: 3px solid #cbd5e1; border-top-color: #062c55; border-radius: 50%; animation: spin .8s linear infinite; }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 720px) { .edit-header, .form-grid { display: grid; grid-template-columns: 1fr; } .wide { grid-column: auto; } }
  `],
})
export class BookingEditPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly bookingApi = inject(BookingOperationsService);
  private readonly translations = inject(TranslationService);

  detail: BookingOperationsDetail | null = null;
  basic: BookingBasicEditRequest = { rowVersion: '' };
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
    if (!this.detail || !this.canEditBasic()) return;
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
    return Boolean(this.detail?.permissions.canEdit);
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

  label(value?: string | null, group: 'booking' | 'payment' = 'booking') {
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
