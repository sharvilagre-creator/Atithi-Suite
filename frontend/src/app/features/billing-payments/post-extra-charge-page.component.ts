import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import type { ChargeSource, ChargeType, GuestFolioDetail } from '../../core/models/guest-folio.model';

@Component({
  selector: 'app-post-extra-charge-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent],
  template: `
    <section class="amenity-panel post-charge-panel">
      <header class="amenity-panel-toolbar post-charge-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" name="bookingId" [(ngModel)]="bookingId" [placeholder]="t('billingPayments.postExtraCharge.searchBookingId', 'Search booking id')" (keyup.enter)="loadFolio()" required />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="loadFolio()">{{ t('billingPayments.loadFolio', 'Load Folio') }}</button>
        </section>
      </header>

      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.unableToLoadFolio', 'Unable to load folio')" [message]="errorMessage" />
      } @else if (!folio) {
        <app-amenity-empty-state [title]="t('billingPayments.postExtraCharge.selectBooking', 'Select a booking')" [message]="t('billingPayments.postExtraCharge.selectBookingMessage', 'Enter a booking id or open this screen from Guest Folio.')" />
      } @else {
        <form class="charge-form" (ngSubmit)="post()">
          <section class="folio-context-grid">
            <div><span>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</span><strong>{{ folio.bookingNumber }}</strong></div>
            <div><span>{{ t('frontOffice.common.guest', 'Guest') }}</span><strong>{{ folio.guestName }}</strong></div>
            <div><span>{{ t('frontOffice.common.room', 'Room') }}</span><strong>{{ folio.roomNumber || t('frontOffice.common.notAssigned', 'Unassigned room') }}</strong></div>
            <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong>{{ folio.summary.balance | currency: folio.currencyCode }}</strong></div>
          </section>

          <label class="amenity-field">
            <span>{{ t('billingPayments.chargeType', 'Charge Type') }} <b>*</b></span>
            <select name="chargeTypeId" [(ngModel)]="chargeTypeId" required>
              <option [ngValue]="0">{{ t('billingPayments.selectChargeType', 'Select charge type') }}</option>
              <option *ngFor="let type of chargeTypes" [ngValue]="type.id">{{ type.chargeTypeName }}</option>
            </select>
          </label>
          <label class="amenity-field">
            <span>{{ t('billingPayments.serviceDate', 'Service Date') }} <b>*</b></span>
            <input class="amenity-input" name="serviceDate" type="date" [(ngModel)]="serviceDate" required />
          </label>
          <label class="amenity-field">
            <span>{{ t('frontOffice.common.source', 'Source') }}</span>
            <select name="chargeSource" [(ngModel)]="chargeSource">
              <option value="Manual">{{ chargeSourceLabel('Manual') }}</option>
              <option value="Laundry">{{ chargeSourceLabel('Laundry') }}</option>
              <option value="Restaurant">{{ chargeSourceLabel('Restaurant') }}</option>
              <option value="MiniBar">{{ chargeSourceLabel('MiniBar') }}</option>
              <option value="RoomService">{{ chargeSourceLabel('RoomService') }}</option>
              <option value="Spa">{{ chargeSourceLabel('Spa') }}</option>
              <option value="Transport">{{ chargeSourceLabel('Transport') }}</option>
              <option value="System">{{ chargeSourceLabel('System') }}</option>
            </select>
          </label>
          <label class="amenity-field span-3">
            <span>{{ t('common.description', 'Description') }} <b>*</b></span>
            <input class="amenity-input" name="description" [(ngModel)]="description" required />
          </label>
          <label class="amenity-field">
            <span>{{ t('billingPayments.quantity', 'Quantity') }} <b>*</b></span>
            <input class="amenity-input" name="quantity" type="number" min="0.01" step="0.01" [(ngModel)]="quantity" required />
          </label>
          <label class="amenity-field">
            <span>{{ t('billingPayments.unitAmount', 'Unit Amount') }} <b>*</b></span>
            <input class="amenity-input" name="unitAmount" type="number" min="0" step="0.01" [(ngModel)]="unitAmount" required />
          </label>
          <label class="amenity-field">
            <span>{{ t('frontOffice.common.discount', 'Discount') }}</span>
            <input class="amenity-input" name="discountAmount" type="number" min="0" step="0.01" [(ngModel)]="discountAmount" />
          </label>
          <label class="amenity-field">
            <span>{{ t('billingPayments.reference', 'Reference') }}</span>
            <input class="amenity-input" name="sourceReferenceNumber" [(ngModel)]="sourceReferenceNumber" />
          </label>
          <label class="amenity-field span-3">
            <span>{{ t('billingPayments.remarks', 'Remarks') }}</span>
            <textarea class="amenity-input" name="remarks" [(ngModel)]="remarks" rows="3"></textarea>
          </label>

          <footer class="form-actions">
            <span class="status-message" *ngIf="message">{{ message }}</span>
            <button class="amenity-primary-button" type="submit">{{ t('billingPayments.postCharge', 'Post Charge') }}</button>
          </footer>
        </form>
      }
    </section>
  `,
  styles: [`
    .post-charge-panel {
      --amenity-navy: #062c55;
      --amenity-navy-light: #0b3c70;
      --amenity-gold: #d9a441;
      --amenity-gold-dark: #b98422;
      --amenity-table-green: #062c55;
      --amenity-table-green-dark: #041f3f;
      --amenity-row-gray: #eeeeee;
      --amenity-row-gray-alt: #e0e0e0;
      --amenity-line: #a7a7a7;
      --amenity-soft-line: #d7d7d7;
      gap: 14px;
      min-height: calc(100vh - 158px);
      padding: 0 10px 14px;
      border: 1px solid #d7d7d7;
      background: #e0e0e0;
      color: #000;
      font-family: Raleway, Arial, sans-serif;
    }
    .post-charge-toolbar { grid-template-columns: minmax(280px, 36%) auto; }
    .post-charge-panel .amenity-primary-button { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .charge-form { display: grid; grid-template-columns: repeat(3, minmax(220px, 1fr)); gap: 14px 18px; padding: 14px; border: 1px solid #d6d6d6; background: #fff; }
    .folio-context-grid { grid-column: 1 / -1; display: grid; grid-template-columns: repeat(4, minmax(160px, 1fr)); gap: 10px; }
    .folio-context-grid div { border: 1px solid #d6d6d6; background: #fff; padding: 10px; }
    .folio-context-grid span { display: block; color: #5f6571; font-size: 12px; font-weight: 700; }
    .folio-context-grid strong { display: block; margin-top: 4px; color: #111827; font-size: 14px; font-weight: 700; }
    .charge-form select { width: 100%; height: 38px; padding: 0 34px 0 10px; border: 1px solid #a9a9a9; border-radius: 0; background: #fff; color: #111827; font-family: Raleway, Arial, sans-serif; font-size: 13px; outline: 0; }
    .span-3, .form-actions { grid-column: 1 / -1; }
    .form-actions { display: flex; align-items: center; justify-content: space-between; gap: 12px; }
    .status-message { color: #0f5132; font-size: 13px; font-weight: 700; }
    .amenity-field b { color: #b00020; }
    @media (max-width: 1100px) { .charge-form, .folio-context-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 720px) { .post-charge-toolbar, .charge-form, .folio-context-grid { grid-template-columns: 1fr; } }
  `],
})
export class PostExtraChargePageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly folioService = inject(GuestFolioService);
  private readonly translations = inject(TranslationService);

  bookingId = '';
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
  message = '';
  errorMessage = '';

  ngOnInit() {
    this.bookingId = this.route.snapshot.queryParamMap.get('bookingId') ?? '';
    if (this.bookingId) this.loadFolio();
  }

  loadFolio() {
    if (!this.bookingId.trim()) return;
    this.errorMessage = '';
    this.message = '';
    this.folioService.folio(this.bookingId.trim()).subscribe({
      next: folio => {
        this.folio = folio;
        this.folioService.chargeTypes(folio.hotelId, { status: 'Active' }).subscribe(response => this.chargeTypes = response.items);
      },
      error: () => {
        this.folio = null;
        this.chargeTypes = [];
        this.errorMessage = this.t('billingPayments.postExtraCharge.openFolioError', 'Unable to load an open folio for this booking.');
      },
    });
  }

  post() {
    if (!this.folio || !this.chargeTypeId) return;
    this.errorMessage = '';
    this.folioService.postCharge(this.folio.folioId, {
      chargeTypeId: this.chargeTypeId,
      serviceDate: this.serviceDate,
      description: this.description,
      quantity: Number(this.quantity),
      unitAmount: Number(this.unitAmount),
      discountAmount: Number(this.discountAmount || 0),
      chargeSource: this.chargeSource,
      sourceReferenceNumber: this.sourceReferenceNumber || null,
      remarks: this.remarks || null,
      folioRowVersion: this.folio.rowVersion,
    }).subscribe({
      next: response => {
        this.loadFolio();
        this.message = response.message;
      },
      error: () => {
        this.errorMessage = this.t('billingPayments.postExtraCharge.postError', 'Unable to post this charge.');
      },
    });
  }

  chargeSourceLabel(value: ChargeSource) {
    return this.t(`billingPayments.chargeSource.${enumKey(value)}`, value);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}
