import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import type { BookingOperationsDetail } from '../../core/models/booking-operations.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { CancelBookingDialogComponent } from '../booking-lifecycle/cancel-booking-dialog.component';
import { MarkNoShowDialogComponent } from '../booking-lifecycle/mark-no-show-dialog.component';

type DetailTab = 'summary' | 'rooms' | 'customer' | 'guests' | 'price' | 'payments' | 'folio' | 'documents' | 'notes' | 'history';

@Component({
  selector: 'app-booking-detail-page',
  standalone: true,
  imports: [CommonModule, CancelBookingDialogComponent, MarkNoShowDialogComponent],
  template: `
    <section class="ops-page">
      @if (loading) {
        <div class="loading-row"><span></span></div>
      } @else if (errorMessage) {
        <section class="alert error">{{ errorMessage }}</section>
      } @else if (detail) {
        <header class="detail-header">
          <div>
            <h1>Booking Details: {{ detail.booking.bookingNumber }}</h1>
            <p>
              <span class="badge booking">{{ label(detail.booking.bookingStatus) }}</span>
              <span class="badge payment">{{ label(detail.booking.paymentStatus) }}</span>
            </p>
          </div>
          <div class="header-actions">
            <button type="button" class="primary-btn" (click)="edit()" [disabled]="!detail.permissions.canEdit">Edit</button>
            <button type="button" class="secondary-btn" (click)="showCancelDialog = true" [disabled]="!canCancel()">Cancel Booking</button>
            <button type="button" class="secondary-btn" (click)="showNoShowDialog = true" [disabled]="!canMarkNoShow()">Mark No-show</button>
            <button type="button" class="secondary-btn" disabled>Print Voucher</button>
            <button type="button" class="secondary-btn" disabled>Send Confirmation</button>
            <button type="button" class="secondary-btn" (click)="viewFolio()">View Folio</button>
            <button type="button" class="secondary-btn" (click)="back()">Back to List</button>
          </div>
        </header>

        @if (showCancelDialog) {
          <app-cancel-booking-dialog [booking]="detail" (close)="showCancelDialog = false" (completed)="lifecycleCompleted()"></app-cancel-booking-dialog>
        }

        @if (showNoShowDialog) {
          <app-mark-no-show-dialog [booking]="detail" (close)="showNoShowDialog = false" (completed)="lifecycleCompleted()"></app-mark-no-show-dialog>
        }

        <section class="hero-grid">
          <div><span>Primary Guest</span><strong>{{ detail.booking.primaryGuestName || '--' }}</strong></div>
          <div><span>Mobile</span><strong>{{ detail.booking.mobileNumber || '--' }}</strong></div>
          <div><span>Hotel</span><strong>{{ detail.booking.hotelName }}</strong></div>
          <div><span>Check-in</span><strong>{{ detail.booking.checkInDate }}</strong></div>
          <div><span>Checkout</span><strong>{{ detail.booking.checkoutDate }}</strong></div>
          <div><span>Nights</span><strong>{{ detail.booking.totalNights }}</strong></div>
          <div><span>Grand Total</span><strong>{{ money(detail.booking.grandTotalAmount) }}</strong></div>
          <div><span>Paid</span><strong>{{ money(detail.booking.paidAmount) }}</strong></div>
          <div><span>Balance</span><strong>{{ money(detail.booking.balanceAmount) }}</strong></div>
        </section>

        <nav class="tabs" aria-label="Booking detail tabs">
          @for (tab of tabs; track tab.key) {
            <button type="button" [class.active]="activeTab === tab.key" (click)="activeTab = tab.key">{{ tab.label }}</button>
          }
        </nav>

        <section class="tab-panel">
          @if (activeTab === 'summary') {
            <div class="info-grid">
              <section>
                <h2>Booking Information</h2>
                <dl>
                  <div><dt>Booking Number</dt><dd>{{ detail.booking.bookingNumber }}</dd></div>
                  <div><dt>Booking Type</dt><dd>{{ label(detail.booking.bookingType) }}</dd></div>
                  <div><dt>Booking Source</dt><dd>{{ detail.booking.bookingSourceName || '--' }}</dd></div>
                  <div><dt>Source Reference</dt><dd>{{ detail.booking.sourceReferenceNumber || '--' }}</dd></div>
                  <div><dt>Created On</dt><dd>{{ detail.booking.createdOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</dd></div>
                  <div><dt>Created By</dt><dd>{{ detail.booking.createdByName || '--' }}</dd></div>
                </dl>
              </section>
              <section>
                <h2>Stay Information</h2>
                <dl>
                  <div><dt>Hotel</dt><dd>{{ detail.booking.hotelName }}</dd></div>
                  <div><dt>Check-in</dt><dd>{{ detail.booking.checkInDate }}</dd></div>
                  <div><dt>Checkout</dt><dd>{{ detail.booking.checkoutDate }}</dd></div>
                  <div><dt>Expected Arrival</dt><dd>{{ detail.booking.expectedArrivalTime || '--' }}</dd></div>
                  <div><dt>Adults / Children / Infants</dt><dd>{{ detail.booking.adults }} / {{ detail.booking.children }} / {{ detail.booking.infants }}</dd></div>
                </dl>
              </section>
              <section>
                <h2>Amount Summary</h2>
                <dl>
                  <div><dt>Subtotal</dt><dd>{{ money(detail.booking.subtotalAmount) }}</dd></div>
                  <div><dt>Discount</dt><dd>{{ money(detail.booking.discountAmount) }}</dd></div>
                  <div><dt>Tax</dt><dd>{{ money(detail.booking.taxAmount) }}</dd></div>
                  <div><dt>Grand Total</dt><dd>{{ money(detail.booking.grandTotalAmount) }}</dd></div>
                  <div><dt>Paid</dt><dd>{{ money(detail.booking.paidAmount) }}</dd></div>
                  <div><dt>Balance</dt><dd>{{ money(detail.booking.balanceAmount) }}</dd></div>
                </dl>
              </section>
            </div>
          }

          @if (activeTab === 'rooms') {
            <h2>Stay & Rooms</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Room Type</th><th>Rate Plan</th><th>Rooms</th><th>Adults</th><th>Children</th><th>Extra Bed</th><th>Preference</th><th>Total</th><th>Status</th></tr></thead>
                <tbody>
                  @for (line of detail.roomLines; track line.bookingRoomLineId) {
                    <tr><td>{{ line.roomTypeName }}</td><td>{{ line.ratePlanName }}</td><td>{{ line.numberOfRooms }}</td><td>{{ line.adults }}</td><td>{{ line.children }}</td><td>{{ line.extraBedRequired ? line.extraBedCount : 0 }}</td><td>{{ line.roomPreference || '--' }}</td><td>{{ money(line.lineTotalAmount) }}</td><td>{{ line.lineStatus }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
            <h2>Daily Rates</h2>
            <div class="table-wrap compact">
              <table>
                <thead><tr><th>Date</th><th>Room Rate</th><th>Extra Adult</th><th>Extra Child</th><th>Extra Bed</th><th>Discount</th><th>Tax %</th><th>Tax</th><th>Total</th></tr></thead>
                <tbody>
                  @for (rate of detail.dailyRates; track rate.dailyRateId) {
                    <tr><td>{{ rate.stayDate }}</td><td>{{ money(rate.roomRate) }}</td><td>{{ money(rate.extraAdultRate) }}</td><td>{{ money(rate.extraChildRate) }}</td><td>{{ money(rate.extraBedRate) }}</td><td>{{ money(rate.discountAmount) }}</td><td>{{ rate.taxPercentage }}</td><td>{{ money(rate.taxAmount) }}</td><td>{{ money(rate.totalAmount) }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (activeTab === 'customer') {
            <h2>Customer</h2>
            @if (detail.customer) {
              <dl class="wide-dl">
                <div><dt>Type</dt><dd>{{ detail.customer.customerTypeName || '--' }}</dd></div>
                <div><dt>Code</dt><dd>{{ detail.customer.customerCode || '--' }}</dd></div>
                <div><dt>Name</dt><dd>{{ fullName(detail.customer.firstName, detail.customer.lastName) || detail.customer.companyName || '--' }}</dd></div>
                <div><dt>Mobile</dt><dd>{{ detail.customer.mobileNumber || '--' }}</dd></div>
                <div><dt>Email</dt><dd>{{ detail.customer.email || '--' }}</dd></div>
                <div><dt>Tax No</dt><dd>{{ detail.customer.taxRegistrationNumber || '--' }}</dd></div>
                <div><dt>Billing Name</dt><dd>{{ detail.customer.billingName || '--' }}</dd></div>
                <div><dt>Billing Address</dt><dd>{{ detail.customer.billingAddress || '--' }}</dd></div>
                <div><dt>VIP</dt><dd>{{ detail.customer.isVip ? 'Yes' : 'No' }}</dd></div>
                <div><dt>Blacklisted</dt><dd>{{ detail.customer.isBlacklisted ? 'Yes' : 'No' }}</dd></div>
              </dl>
            } @else {
              <p class="muted">No customer attached.</p>
            }
          }

          @if (activeTab === 'guests') {
            <h2>Guests</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Name</th><th>Guest Type</th><th>Mobile</th><th>Email</th><th>Nationality</th><th>Primary</th><th>Identity Verified</th><th>Status</th></tr></thead>
                <tbody>
                  @for (guest of detail.guests; track guest.bookingGuestId) {
                    <tr><td>{{ guest.guestName }}</td><td>{{ guest.guestTypeId || '--' }}</td><td>{{ guest.mobileNumber || '--' }}</td><td>{{ guest.email || '--' }}</td><td>{{ guest.nationality || '--' }}</td><td>{{ guest.isPrimaryGuest ? 'Yes' : 'No' }}</td><td>{{ guest.identityVerified ? 'Yes' : 'No' }}</td><td>{{ guest.status }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (activeTab === 'price') {
            <h2>Price Breakdown</h2>
            <dl class="wide-dl">
              <div><dt>Subtotal</dt><dd>{{ money(detail.booking.subtotalAmount) }}</dd></div>
              <div><dt>Discount Amount</dt><dd>{{ money(detail.booking.discountAmount) }}</dd></div>
              <div><dt>Tax Amount</dt><dd>{{ money(detail.booking.taxAmount) }}</dd></div>
              <div><dt>Grand Total</dt><dd>{{ money(detail.booking.grandTotalAmount) }}</dd></div>
              <div><dt>Paid Amount</dt><dd>{{ money(detail.booking.paidAmount) }}</dd></div>
              <div><dt>Balance Amount</dt><dd>{{ money(detail.booking.balanceAmount) }}</dd></div>
              <div><dt>Refund Due</dt><dd>{{ money(detail.booking.refundDueAmount) }}</dd></div>
              <div><dt>Currency</dt><dd>{{ detail.booking.currencyCode }}</dd></div>
            </dl>
          }

          @if (activeTab === 'payments') {
            <h2>Payments</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Receipt</th><th>Type</th><th>Mode</th><th>Amount</th><th>Status</th><th>Reference</th><th>Paid On</th><th>Remarks</th></tr></thead>
                <tbody>
                  @for (payment of detail.payments; track payment.paymentId) {
                    <tr><td>{{ payment.receiptNumber || '--' }}</td><td>{{ payment.paymentType }}</td><td>{{ payment.paymentMode }}</td><td>{{ money(payment.paymentAmount) }}</td><td>{{ payment.paymentStatus }}</td><td>{{ payment.transactionReference || '--' }}</td><td>{{ payment.paidOnUtc ? (payment.paidOnUtc | date: 'dd-MMM-yyyy HH:mm') : '--' }}</td><td>{{ payment.remarks || '--' }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (activeTab === 'folio') {
            <h2>Folio / Charges</h2>
            <dl class="wide-dl">
              <div><dt>Booking Number</dt><dd>{{ detail.booking.bookingNumber }}</dd></div>
              <div><dt>Payment Status</dt><dd>{{ detail.booking.paymentStatus }}</dd></div>
              <div><dt>Grand Total</dt><dd>{{ money(detail.booking.grandTotalAmount) }}</dd></div>
              <div><dt>Paid</dt><dd>{{ money(detail.booking.paidAmount) }}</dd></div>
              <div><dt>Current Balance</dt><dd>{{ money(detail.booking.balanceAmount) }}</dd></div>
            </dl>
            <div class="folio-actions">
              <button type="button" class="primary-btn" (click)="viewFolio()">Open Folio</button>
              <button type="button" class="secondary-btn" (click)="postCharge()">Post Charge</button>
              <button type="button" class="secondary-btn" disabled>Collect Payment</button>
              <button type="button" class="secondary-btn" disabled>Print Statement</button>
            </div>
          }

          @if (activeTab === 'documents') {
            <h2>Documents</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Type</th><th>Number</th><th>File</th><th>Verified</th><th>Status</th></tr></thead>
                <tbody>
                  @for (document of detail.documents; track document.documentId) {
                    <tr><td>{{ document.documentTypeName || '--' }}</td><td>{{ document.documentNumber || '--' }}</td><td>{{ document.fileName || document.fileUrl || '--' }}</td><td>{{ document.verified ? 'Yes' : 'No' }}</td><td>{{ document.status }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          @if (activeTab === 'notes') {
            <h2>Notes & Requests</h2>
            <dl class="wide-dl">
              <div><dt>Special Request</dt><dd>{{ detail.booking.specialRequest || '--' }}</dd></div>
              <div><dt>Internal Remarks</dt><dd>{{ detail.booking.remarks || '--' }}</dd></div>
              <div><dt>Source Reference</dt><dd>{{ detail.booking.sourceReferenceNumber || '--' }}</dd></div>
              <div><dt>Expected Arrival</dt><dd>{{ detail.booking.expectedArrivalTime || '--' }}</dd></div>
            </dl>
          }

          @if (activeTab === 'history') {
            <h2>Status History</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Old Status</th><th>New Status</th><th>Reason</th><th>Remarks</th><th>Changed By</th><th>Changed On</th><th>Source Action</th></tr></thead>
                <tbody>
                  @for (history of detail.statusHistory; track history.id) {
                    <tr><td>{{ history.oldStatus || '--' }}</td><td>{{ history.newStatus }}</td><td>{{ history.reason || '--' }}</td><td>{{ history.remarks || '--' }}</td><td>{{ history.changedBy || '--' }}</td><td>{{ history.changedOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</td><td>{{ history.sourceAction || '--' }}</td></tr>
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
    .hero-grid { display: grid; grid-template-columns: repeat(9, minmax(110px, 1fr)); gap: 8px; }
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
    dt { color: #64748b; font-weight: 800; }
    dd { margin: 0; color: #0f172a; font-weight: 700; }
    .table-wrap { overflow: auto; margin-bottom: 16px; }
    .table-wrap.compact { max-height: 280px; }
    table { width: 100%; border-collapse: collapse; font-size: 13px; }
    th { background: #edf2f7; color: #24364b; text-align: left; white-space: nowrap; }
    th, td { border-top: 1px solid #e2e8f0; padding: 10px; vertical-align: top; }
    .loading-row { min-height: 360px; display: grid; place-items: center; }
    .loading-row span { width: 28px; height: 28px; border: 3px solid #cbd5e1; border-top-color: #062c55; border-radius: 50%; animation: spin .8s linear infinite; }
    .alert { border: 1px solid #fecaca; background: #fef2f2; color: #991b1b; padding: 12px; font-weight: 800; }
    .muted { color: #64748b; }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 1100px) { .hero-grid, .info-grid { grid-template-columns: repeat(3, 1fr); } }
    @media (max-width: 720px) { .detail-header { display: grid; } .hero-grid, .info-grid { grid-template-columns: 1fr; } }
  `],
})
export class BookingDetailPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly bookingApi = inject(BookingOperationsService);

  detail: BookingOperationsDetail | null = null;
  loading = true;
  errorMessage = '';
  activeTab: DetailTab = 'summary';
  showCancelDialog = false;
  showNoShowDialog = false;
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
  ];

  ngOnInit() {
    const bookingId = this.route.snapshot.paramMap.get('bookingId');
    if (!bookingId) {
      this.errorMessage = 'Booking id is required.';
      this.loading = false;
      return;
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

  private loadDetail(bookingId: string) {
    this.loading = true;
    this.bookingApi.detail(bookingId).subscribe({
      next: detail => {
        this.detail = detail;
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, 'Unable to load booking.');
        this.loading = false;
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

  label(value?: string | null) {
    return (value || '--').replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  fullName(first?: string | null, last?: string | null) {
    return [first, last].filter(Boolean).join(' ').trim();
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}

function todayInput() {
  const now = new Date();
  const month = `${now.getMonth() + 1}`.padStart(2, '0');
  const day = `${now.getDate()}`.padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}
