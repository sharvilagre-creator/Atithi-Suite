import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, OnInit, Output, SimpleChanges, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { ChargeSource, ChargeType, GuestFolioDetail, PostFolioChargeResponse } from '../../core/models/guest-folio.model';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { TranslationService } from '../../core/services/translation.service';
import { CommonDrawerComponent } from '../../shared/components/common-drawer/common-drawer.component';

@Component({
  selector: 'app-post-charge-drawer',
  standalone: true,
  imports: [CommonModule, FormsModule, CommonDrawerComponent],
  template: `
    <app-common-drawer
      [open]="true"
      width="min(640px, calc(100vw - 66px))"
      [title]="t('billingPayments.postCharge', 'Post Charge')"
      [subtitle]="drawerSubtitle()"
      [primaryActionLabel]="t('billingPayments.postCharge', 'Post Charge')"
      [primaryActionDisabled]="postDisabled()"
      [closeLabel]="t('frontOffice.common.close', 'Close')"
      (closed)="close.emit()"
      (primaryAction)="post()"
    >
      <button drawer-actions type="button" (click)="close.emit()">{{ t('common.cancel', 'Cancel') }}</button>

      @if (loading) {
        <section class="drawer-status">{{ t('common.loading', 'Loading') }}</section>
      } @else if (errorMessage) {
        <section class="drawer-error">{{ errorMessage }}</section>
      } @else if (folio) {
        <form class="charge-form" (ngSubmit)="post()">
          <section class="folio-summary">
            <div>
              <span>{{ t('frontOffice.common.booking', 'Booking') }}</span>
              <strong>{{ folio.bookingNumber }}</strong>
            </div>
            <div>
              <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
              <strong>{{ folio.guestName || '--' }}</strong>
            </div>
            <div>
              <span>{{ t('frontOffice.common.room', 'Room') }}</span>
              <strong>{{ folio.roomNumber || t('frontOffice.common.notAssigned', 'Unassigned room') }}</strong>
            </div>
            <div class="summary-balance">
              <span>{{ t('frontOffice.common.balance', 'Balance') }}</span>
              <strong>{{ money(folio.summary.balance, folio.currencyCode) }}</strong>
            </div>
          </section>

          <label>
            <span>{{ t('billingPayments.chargeType', 'Charge Type') }} <b>*</b></span>
            <select name="chargeTypeId" [(ngModel)]="chargeTypeId" (ngModelChange)="chargeTypeChanged()" required>
              <option [ngValue]="0">{{ t('billingPayments.selectChargeType', 'Select charge type') }}</option>
              @for (type of chargeTypes; track type.id) {
                <option [ngValue]="type.id">{{ type.chargeTypeName }}</option>
              }
            </select>
          </label>

          <label>
            <span>{{ t('billingPayments.serviceDate', 'Service Date') }} <b>*</b></span>
            <input name="serviceDate" type="date" [(ngModel)]="serviceDate" required />
          </label>

          <label>
            <span>{{ t('frontOffice.common.source', 'Source') }}</span>
            <select name="chargeSource" [(ngModel)]="chargeSource">
              @for (source of chargeSources; track source) {
                <option [value]="source">{{ chargeSourceLabel(source) }}</option>
              }
            </select>
          </label>

          <label class="span-full">
            <span>{{ t('common.description', 'Description') }} <b>*</b></span>
            <input name="description" [(ngModel)]="description" required />
          </label>

          <label>
            <span>{{ t('billingPayments.quantity', 'Quantity') }} <b>*</b></span>
            <input name="quantity" type="number" min="0.01" step="0.01" [(ngModel)]="quantity" required />
          </label>

          <label>
            <span>{{ t('billingPayments.unitAmount', 'Unit Amount') }} <b>*</b></span>
            <input name="unitAmount" type="number" min="0" step="0.01" [(ngModel)]="unitAmount" required />
          </label>

          <label>
            <span>{{ t('frontOffice.common.discount', 'Discount') }}</span>
            <input name="discountAmount" type="number" min="0" step="0.01" [(ngModel)]="discountAmount" />
          </label>

          <label>
            <span>{{ t('billingPayments.reference', 'Reference') }}</span>
            <input name="sourceReferenceNumber" [(ngModel)]="sourceReferenceNumber" />
          </label>

          <label class="span-full">
            <span>{{ t('billingPayments.remarks', 'Remarks') }}</span>
            <textarea name="remarks" [(ngModel)]="remarks"></textarea>
          </label>

          @if (message) {
            <p class="success-message">{{ message }}</p>
          }
          @if (postErrorMessage) {
            <p class="drawer-error">{{ postErrorMessage }}</p>
          }
        </form>
      }
    </app-common-drawer>
  `,
  styles: [`
    .drawer-status,
    .drawer-error,
    .success-message {
      border-radius: 7px;
      padding: 9px 11px;
      font-size: 12px;
      font-weight: 800;
    }

    .drawer-status {
      border: 1px solid #b8c0c5;
      background: #fff;
      color: #005a8f;
    }

    .drawer-error {
      border: 1px solid #f3b8ad;
      background: #fff3f0;
      color: #8a1f11;
      margin: 0;
    }

    .success-message {
      grid-column: 1 / -1;
      border: 1px solid #b8e2d1;
      background: #f3fbf7;
      color: #155947;
      margin: 0;
    }

    .charge-form {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 12px;
    }

    .folio-summary {
      display: grid;
      grid-column: 1 / -1;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 9px;
      border: 1px solid #b8c0c5;
      border-radius: 7px;
      background: #fff;
      padding: 10px;
    }

    .folio-summary div {
      display: grid;
      gap: 3px;
      min-width: 0;
    }

    .folio-summary span,
    label span {
      overflow: hidden;
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .folio-summary strong {
      overflow: hidden;
      color: #005a8f;
      font-size: 13px;
      font-weight: 850;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .summary-balance {
      grid-column: 1 / -1;
      border-top: 1px solid #bfc3c6;
      padding-top: 8px;
    }

    .summary-balance strong {
      color: #005a8f;
      font-size: 16px;
    }

    label {
      display: grid;
      min-width: 0;
      gap: 5px;
      color: #5d6b7d;
      font-size: 12px;
      font-weight: 800;
    }

    label b {
      color: #b00020;
    }

    input,
    select,
    textarea {
      box-sizing: border-box;
      width: 100%;
      min-height: 36px;
      border: 1px solid #b8c0c5;
      border-radius: 7px;
      background: #fff;
      color: #005a8f;
      padding: 0 10px;
      font: inherit;
    }

    input:focus,
    select:focus,
    textarea:focus {
      border-color: #005a8f;
      outline: 2px solid rgba(0, 90, 143, 0.16);
      outline-offset: 1px;
      box-shadow: 0 0 0 1px rgba(0, 90, 143, 0.06);
    }

    textarea {
      min-height: 82px;
      padding-top: 8px;
      resize: vertical;
    }

    .span-full {
      grid-column: 1 / -1;
    }

    @media (max-width: 620px) {
      .charge-form,
      .folio-summary {
        grid-template-columns: 1fr;
      }

      .span-full,
      .summary-balance {
        grid-column: auto;
      }
    }
  `],
})
export class PostChargeDrawerComponent implements OnInit, OnChanges {
  private readonly folioApi = inject(GuestFolioService);
  private readonly translations = inject(TranslationService);

  @Input() bookingId = '';
  @Output() close = new EventEmitter<void>();
  @Output() completed = new EventEmitter<PostFolioChargeResponse>();

  readonly chargeSources: ChargeSource[] = ['Manual', 'Laundry', 'Restaurant', 'MiniBar', 'RoomService', 'Spa', 'Transport', 'System'];

  folio: GuestFolioDetail | null = null;
  chargeTypes: ChargeType[] = [];
  chargeTypeId = 0;
  serviceDate = new Date().toISOString().slice(0, 10);
  description = '';
  quantity = 1;
  unitAmount = 0;
  discountAmount = 0;
  chargeSource: ChargeSource = 'Manual';
  sourceReferenceNumber = '';
  remarks = '';
  loading = false;
  message = '';
  errorMessage = '';
  postErrorMessage = '';
  posting = false;

  ngOnInit() {
    this.openBooking(this.bookingId);
  }

  ngOnChanges(changes: SimpleChanges) {
    if (changes['bookingId'] && !changes['bookingId'].firstChange) {
      this.openBooking(this.bookingId);
    }
  }

  openBooking(bookingId: string, preserveMessage = false) {
    const normalizedBookingId = bookingId.trim();
    if (!normalizedBookingId) {
      this.errorMessage = this.t('validation.bookingRequired', 'Booking is required.');
      return;
    }

    this.loading = true;
    if (!preserveMessage) {
      this.message = '';
    }
    this.errorMessage = '';
    this.postErrorMessage = '';
    this.posting = false;
    this.folio = null;
    this.chargeTypes = [];
    this.folioApi.folio(normalizedBookingId).subscribe({
      next: folio => {
        this.folio = folio;
        this.loading = false;
        this.loadChargeTypes(folio.hotelId);
      },
      error: error => {
        this.loading = false;
        this.errorMessage = apiMessage(error, this.t('billingPayments.postExtraCharge.openFolioError', 'Unable to load an open folio for this booking.'));
      },
    });
  }

  loadChargeTypes(hotelId: string) {
    this.folioApi.chargeTypes(hotelId, { status: 'Active' }).subscribe({
      next: response => this.chargeTypes = response.items ?? [],
      error: error => this.postErrorMessage = apiMessage(error, this.t('billingPayments.postExtraCharge.chargeTypesError', 'Unable to load charge types.')),
    });
  }

  chargeTypeChanged() {
    const selected = this.chargeTypes.find(type => type.id === Number(this.chargeTypeId));
    if (!selected) {
      return;
    }

    if (!this.description.trim()) {
      this.description = selected.chargeTypeName;
    }
    if (Number(this.unitAmount || 0) <= 0 && Number(selected.defaultRate || 0) > 0) {
      this.unitAmount = Number(selected.defaultRate);
    }
  }

  post() {
    if (!this.folio || this.postDisabled()) {
      return;
    }

    this.postErrorMessage = '';
    this.message = '';
    this.posting = true;
    this.folioApi.postCharge(this.folio.folioId, {
      chargeTypeId: Number(this.chargeTypeId),
      serviceDate: this.serviceDate,
      description: this.description.trim(),
      quantity: Number(this.quantity),
      unitAmount: Number(this.unitAmount),
      discountAmount: Number(this.discountAmount || 0),
      chargeSource: this.chargeSource,
      sourceReferenceNumber: this.sourceReferenceNumber.trim() || null,
      remarks: this.remarks.trim() || null,
      folioRowVersion: this.folio.rowVersion,
    }).subscribe({
      next: response => {
        this.posting = false;
        this.message = response.message || this.t('billingPayments.postExtraCharge.posted', 'Charge posted successfully.');
        this.completed.emit(response.data);
        this.resetChargeFields();
        this.openBooking(this.bookingId, true);
      },
      error: error => {
        this.posting = false;
        this.postErrorMessage = apiMessage(error, this.t('billingPayments.postExtraCharge.postError', 'Unable to post this charge.'));
      },
    });
  }

  postDisabled() {
    const grossAmount = Number(this.quantity || 0) * Number(this.unitAmount || 0);
    return this.posting
      || !this.folio
      || !this.chargeTypeId
      || !this.serviceDate
      || !this.description.trim()
      || Number(this.quantity || 0) <= 0
      || Number(this.unitAmount || 0) < 0
      || Number(this.discountAmount || 0) < 0
      || Number(this.discountAmount || 0) > grossAmount;
  }

  drawerSubtitle() {
    if (this.loading) {
      return this.t('common.loading', 'Loading');
    }
    if (!this.folio) {
      return this.bookingId;
    }

    return `${this.folio.bookingNumber} | ${this.folio.guestName || '--'} | ${this.money(this.folio.summary.balance, this.folio.currencyCode)} balance`;
  }

  chargeSourceLabel(value: ChargeSource) {
    return this.t(`billingPayments.chargeSource.${enumKey(value)}`, value);
  }

  money(value: number, currencyCode: string) {
    return new Intl.NumberFormat(this.translations.activeLanguage(), { style: 'currency', currency: currencyCode || 'INR' }).format(value ?? 0);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private resetChargeFields() {
    this.chargeTypeId = 0;
    this.description = '';
    this.quantity = 1;
    this.unitAmount = 0;
    this.discountAmount = 0;
    this.sourceReferenceNumber = '';
    this.remarks = '';
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
