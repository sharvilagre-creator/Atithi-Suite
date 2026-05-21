import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import type { AvailabilityLookup } from '../../core/models/availability-search.model';
import type { BookingQuoteRequest, BookingQuoteResponse } from '../../core/models/booking-quote.model';
import { BookingQuoteService } from '../../core/services/booking-quote.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-booking-quote-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent],
  template: `
    <section class="quote-page">
      <header class="quote-page-header">
        <section>
          <h1>{{ t('frontOffice.quote.title', 'Booking Quote') }}</h1>
        </section>
        <p>{{ t('frontOffice.quote.subtitle', 'Backend price calculation before booking creation') }}</p>
      </header>

      <section class="quote-panel">
        <section class="quote-control-panel" [attr.aria-label]="t('frontOffice.quote.filters', 'Booking quote filters')">
          <header class="quote-toolbar">
            <label class="quote-field quote-hotel-field">
              <span>{{ t('master.hotel', 'Hotel') }} <b>*</b></span>
              <select class="quote-select" [(ngModel)]="request.hotelId" name="hotelId" (ngModelChange)="hotelChanged()">
                <option value="">{{ t('master.selectHotel', 'Select Hotel') }}</option>
                @for (hotel of hotels; track hotel.id) {
                  <option [value]="hotel.id">{{ hotel.name }}</option>
                }
              </select>
            </label>

            <label class="quote-field quote-date-field">
              <span>{{ t('frontOffice.common.checkInDate', 'Check-in Date') }} <b>*</b></span>
              <input class="quote-input" type="date" [(ngModel)]="request.checkInDate" name="checkInDate" />
            </label>

            <label class="quote-field quote-date-field">
              <span>{{ t('frontOffice.common.checkoutDate', 'Checkout Date') }} <b>*</b></span>
              <input class="quote-input" type="date" [(ngModel)]="request.checkoutDate" name="checkoutDate" />
            </label>

            <label class="quote-field quote-small-field">
              <span>{{ t('frontOffice.common.adults', 'Adults') }} <b>*</b></span>
              <input class="quote-input" type="number" min="1" [(ngModel)]="request.adults" name="adults" />
            </label>

            <label class="quote-field quote-small-field">
              <span>{{ t('frontOffice.common.children', 'Children') }}</span>
              <input class="quote-input" type="number" min="0" [(ngModel)]="request.children" name="children" />
            </label>

            <label class="quote-field quote-small-field">
              <span>{{ t('frontOffice.common.rooms', 'Rooms') }} <b>*</b></span>
              <input class="quote-input" type="number" min="1" [(ngModel)]="request.rooms" name="rooms" />
            </label>

            <label class="quote-field quote-small-field">
              <span>{{ t('frontOffice.common.extraBeds', 'Extra Beds') }}</span>
              <input class="quote-input" type="number" min="0" [(ngModel)]="request.extraBeds" name="extraBeds" />
            </label>

            <label class="quote-field quote-filter-field">
              <span>{{ t('master.roomType', 'Room Type') }} <b>*</b></span>
              <select class="quote-select" [(ngModel)]="request.roomTypeId" name="roomTypeId">
                <option value="">{{ t('master.selectRoomType', 'Select Room Type') }}</option>
                @for (roomType of roomTypes; track roomType.id) {
                  <option [value]="roomType.id">{{ roomType.name }}</option>
                }
              </select>
            </label>

            <label class="quote-field quote-filter-field">
              <span>{{ t('master.ratePlan', 'Rate Plan') }} <b>*</b></span>
              <select class="quote-select" [(ngModel)]="request.ratePlanId" name="ratePlanId">
                <option value="">{{ t('master.selectRatePlan', 'Select Rate Plan') }}</option>
                @for (ratePlan of ratePlans; track ratePlan.id) {
                  <option [value]="ratePlan.id">{{ ratePlan.name }}</option>
                }
              </select>
            </label>

            <label class="quote-field quote-promo-field">
              <span>{{ t('frontOffice.common.promoCode', 'Promo Code') }}</span>
              <input class="quote-input" type="text" [(ngModel)]="request.promoCode" name="promoCode" />
            </label>

            <section class="quote-actions">
              <button class="quote-primary-button" type="button" (click)="calculate()" [disabled]="loading">{{ t('frontOffice.quote.calculate', 'Calculate') }}</button>
              <button class="quote-primary-button secondary" type="button" (click)="clear()">{{ t('frontOffice.common.clear', 'Clear') }}</button>
            </section>
          </header>
        </section>

        @if (validationMessages.length > 0) {
          <section class="quote-alert">
            @for (message of validationMessages; track message) {
              <p>{{ message }}</p>
            }
          </section>
        }

        @if (loading) {
          <section class="quote-loading"><span class="quote-spinner" [attr.aria-label]="t('common.loading', 'Loading')"></span></section>
        } @else if (error) {
          <app-amenity-empty-state [title]="t('frontOffice.quote.unableToCalculate', 'Unable to calculate quote')" [message]="error" />
        } @else if (quote) {
          <section class="quote-result">
            <section class="quote-summary-grid">
              <article>
                <span>{{ t('master.hotel', 'Hotel') }}</span>
                <strong>{{ selectedHotelName() }}</strong>
              </article>
              <article>
                <span>{{ t('master.roomType', 'Room Type') }}</span>
                <strong>{{ selectedRoomTypeName() }}</strong>
              </article>
              <article>
                <span>{{ t('master.ratePlan', 'Rate Plan') }}</span>
                <strong>{{ selectedRatePlanName() }}</strong>
              </article>
              <article>
                <span>{{ t('frontOffice.common.nights', 'Nights') }}</span>
                <strong>{{ quote.nights }}</strong>
              </article>
            </section>

            <section class="quote-amounts">
              <div><span>{{ t('frontOffice.common.roomCharges', 'Room Charges') }}</span><strong>{{ money(quote.roomCharges, quote.currencyCode) }}</strong></div>
              <div><span>{{ t('frontOffice.common.extraAdult', 'Extra Adult') }}</span><strong>{{ money(quote.extraAdultAmount, quote.currencyCode) }}</strong></div>
              <div><span>{{ t('frontOffice.common.extraChild', 'Extra Child') }}</span><strong>{{ money(quote.extraChildAmount, quote.currencyCode) }}</strong></div>
              <div><span>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</span><strong>{{ money(quote.extraBedAmount, quote.currencyCode) }}</strong></div>
              <div><span>{{ t('frontOffice.common.discount', 'Discount') }}</span><strong>-{{ money(quote.discountAmount, quote.currencyCode) }}</strong></div>
              <div><span>{{ t('frontOffice.common.tax', 'Tax') }}</span><strong>{{ money(quote.taxAmount, quote.currencyCode) }}</strong></div>
              <div class="quote-total"><span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span><strong>{{ money(quote.grandTotalAmount, quote.currencyCode) }}</strong></div>
              <div><span>{{ t('frontOffice.common.advanceRequired', 'Advance Required') }}</span><strong>{{ money(quote.advanceRequiredAmount, quote.currencyCode) }}</strong></div>
              <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong>{{ money(quote.balanceAmount, quote.currencyCode) }}</strong></div>
            </section>

            @if (quote.promo?.message || quote.cancellationPolicy || quote.noShowPolicy) {
              <section class="quote-policy-grid">
                @if (quote.promo?.message) {
                  <article>
                    <span>{{ t('frontOffice.common.promo', 'Promo') }}</span>
                    <strong>{{ quote.promo?.message }}</strong>
                  </article>
                }
                @if (quote.cancellationPolicy) {
                  <article>
                    <span>{{ t('frontOffice.common.cancellationPolicy', 'Cancellation Policy') }}</span>
                    <strong>{{ quote.cancellationPolicy.name }}</strong>
                    <p>{{ quote.cancellationPolicy.summary }}</p>
                  </article>
                }
                @if (quote.noShowPolicy) {
                  <article>
                    <span>{{ t('frontOffice.common.noShowPolicy', 'No-show Policy') }}</span>
                    <strong>{{ quote.noShowPolicy.name }}</strong>
                    <p>{{ quote.noShowPolicy.summary }}</p>
                  </article>
                }
              </section>
            }

            <section class="quote-table-wrap">
              <table class="quote-grid">
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.common.date', 'Date') }}</th>
                    <th>{{ t('frontOffice.common.roomCharge', 'Room Charge') }}</th>
                    <th>{{ t('frontOffice.common.extraAdult', 'Extra Adult') }}</th>
                    <th>{{ t('frontOffice.common.extraChild', 'Extra Child') }}</th>
                    <th>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</th>
                    <th>{{ t('frontOffice.common.discount', 'Discount') }}</th>
                    <th>{{ t('frontOffice.common.tax', 'Tax') }}</th>
                    <th>{{ t('frontOffice.common.total', 'Total') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (night of quote.nightlyBreakdown; track night.date) {
                    <tr>
                      <td>{{ night.date }}</td>
                      <td>{{ money(night.roomCharge, quote.currencyCode) }}</td>
                      <td>{{ money(night.extraAdultAmount, quote.currencyCode) }}</td>
                      <td>{{ money(night.extraChildAmount, quote.currencyCode) }}</td>
                      <td>{{ money(night.extraBedAmount, quote.currencyCode) }}</td>
                      <td>{{ money(night.discountAmount, quote.currencyCode) }}</td>
                      <td>{{ money(night.taxAmount, quote.currencyCode) }}</td>
                      <td>{{ money(night.totalAmount, quote.currencyCode) }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </section>

            <section class="quote-footer-actions">
              <button class="quote-primary-button" type="button" (click)="continueToBooking()">{{ t('frontOffice.common.continue', 'Continue') }}</button>
            </section>
          </section>
        }
      </section>
    </section>
  `,
  styles: [`
    .quote-page {
      display: grid;
      align-content: start;
      gap: 18px;
      padding: 24px 18px 28px;
      border: 1px solid #d0d0d0;
      background: #e0e0e0;
      color: #111827;
      font-family: Raleway, Arial, sans-serif;
    }
    .quote-page-header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 20px;
      padding: 0;
    }
    .quote-page-header h1 {
      margin: 0;
      color: #031c38;
      font-size: 21px;
      font-weight: 800;
      line-height: 1.15;
      text-transform: uppercase;
    }
    .quote-page-header p {
      margin: 6px 0 0;
      color: #606060;
      font-size: 13px;
      text-align: right;
    }
    .quote-panel {
      gap: 14px;
    }
    .quote-control-panel {
      padding: 16px 10px 14px;
      border: 1px solid #d0d0d0;
      background: #e0e0e0;
    }
    .quote-toolbar {
      display: grid;
      grid-template-columns: repeat(6, minmax(112px, 1fr));
      gap: 10px 12px;
    }
    .quote-field {
      display: grid;
      gap: 5px;
      color: #5f6770;
      font-size: 12px;
      font-weight: 500;
    }
    .quote-field b { color: #334155; }
    .quote-input,
    .quote-select {
      width: 100%;
      height: 38px;
      border: 1px solid #b4b4b4;
      background: #fff;
      color: #111827;
      padding: 0 12px;
      font: inherit;
      font-size: 13px;
    }
    .quote-hotel-field { grid-column: 1 / -1; }
    .quote-date-field,
    .quote-filter-field,
    .quote-promo-field { grid-column: span 2; }
    .quote-small-field { grid-column: span 1; }
    .quote-actions {
      grid-column: span 2;
      display: flex;
      align-items: end;
      gap: 8px;
    }
    .quote-primary-button {
      min-width: 88px;
      height: 32px;
      padding: 0 18px;
      border: 0;
      border-bottom: 3px solid #d9a441;
      border-radius: 0;
      background: #062c55;
      color: #fff;
      font-size: 13px;
      font-weight: 700;
      line-height: 29px;
      cursor: pointer;
    }
    .quote-primary-button:hover:not(:disabled) { background: #0b3c70; }
    .quote-primary-button:disabled {
      background: #8794a3;
      border-bottom-color: #b98422;
      opacity: 0.65;
    }
    .quote-alert {
      padding: 12px 14px;
      border: 1px solid #fecaca;
      background: #fef2f2;
      color: #991b1b;
      border-radius: 4px;
    }
    .quote-alert p { margin: 0 0 4px; }
    .quote-loading {
      display: grid;
      place-items: center;
    }
    .quote-spinner {
      width: 30px;
      height: 30px;
      border: 3px solid #cbd5e1;
      border-top-color: #062c55;
      border-radius: 50%;
      animation: quote-spin 0.8s linear infinite;
    }
    .quote-result {
      display: grid;
      gap: 14px;
    }
    .quote-summary-grid,
    .quote-policy-grid {
      display: grid;
      grid-template-columns: repeat(4, minmax(140px, 1fr));
      gap: 10px;
    }
    .quote-summary-grid article,
    .quote-policy-grid article {
      padding: 10px 12px;
      border: 1px solid #c8c8c8;
      background: #f7f7f7;
    }
    .quote-summary-grid span,
    .quote-policy-grid span {
      display: block;
      color: #64748b;
      font-size: 12px;
    }
    .quote-summary-grid strong,
    .quote-policy-grid strong {
      display: block;
      margin-top: 3px;
      color: #111827;
      font-size: 13px;
    }
    .quote-policy-grid { grid-template-columns: repeat(3, minmax(180px, 1fr)); }
    .quote-policy-grid p {
      margin: 4px 0 0;
      color: #64748b;
      font-size: 12px;
    }
    .quote-amounts {
      display: grid;
      grid-template-columns: repeat(3, minmax(180px, 1fr));
      border: 1px solid #d0d0d0;
      background: #f7f7f7;
    }
    .quote-amounts div {
      display: flex;
      justify-content: space-between;
      padding: 10px 12px;
      border-bottom: 1px solid #d0d0d0;
      color: #475569;
      font-size: 13px;
    }
    .quote-amounts strong {
      color: #111827;
      white-space: nowrap;
    }
    .quote-amounts .quote-total {
      background: #062c55;
      color: #fff;
    }
    .quote-amounts .quote-total strong { color: #fff; }
    .quote-table-wrap { overflow-x: auto; }
    .quote-grid {
      width: 100%;
      border-collapse: collapse;
      background: #fff;
      font-size: 13px;
    }
    .quote-grid th {
      padding: 10px 12px;
      border-bottom: 2px solid #d9a441;
      background: #062c55;
      color: #fff;
      text-align: left;
      white-space: nowrap;
    }
    .quote-grid td {
      padding: 9px 12px;
      border: 1px solid #c8c8c8;
      color: #111827;
      white-space: nowrap;
    }
    .quote-footer-actions {
      display: flex;
      justify-content: flex-end;
    }
    @keyframes quote-spin { to { transform: rotate(360deg); } }
    @media (max-width: 1100px) {
      .quote-toolbar,
      .quote-summary-grid,
      .quote-policy-grid,
      .quote-amounts {
        grid-template-columns: repeat(2, minmax(180px, 1fr));
      }
      .quote-date-field,
      .quote-filter-field,
      .quote-promo-field,
      .quote-small-field,
      .quote-actions {
        grid-column: span 1;
      }
      .quote-hotel-field { grid-column: 1 / -1; }
    }
    @media (max-width: 680px) {
      .quote-page { padding: 18px 12px 22px; }
      .quote-page-header {
        display: grid;
        gap: 4px;
      }
      .quote-page-header p {
        margin-top: 0;
        text-align: left;
      }
      .quote-toolbar,
      .quote-summary-grid,
      .quote-policy-grid,
      .quote-amounts {
        grid-template-columns: 1fr;
      }
      .quote-date-field,
      .quote-filter-field,
      .quote-promo-field,
      .quote-small-field,
      .quote-hotel-field,
      .quote-actions {
        grid-column: 1 / -1;
      }
    }
  `],
})
export class BookingQuotePageComponent implements OnInit {
  private readonly quoteApi = inject(BookingQuoteService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);

  hotels: AvailabilityLookup[] = [];
  roomTypes: AvailabilityLookup[] = [];
  ratePlans: AvailabilityLookup[] = [];
  request: BookingQuoteRequest = this.emptyRequest();
  quote: BookingQuoteResponse | null = null;
  loading = false;
  error = '';
  validationMessages: string[] = [];

  ngOnInit() {
    this.applyDraft();
    this.loadLookups(this.request.hotelId);
  }

  calculate() {
    this.validationMessages = this.localValidation();
    this.error = '';
    this.quote = null;
    if (this.validationMessages.length > 0) {
      return;
    }

    this.loading = true;
    this.quoteApi.quote(this.request).subscribe({
      next: response => {
        this.quote = response;
        this.bookingDraft.applyQuote(response);
        this.loading = false;
      },
      error: err => {
        this.validationMessages = Object.values(err?.error?.errors ?? {}).flat() as string[];
        this.error = this.validationMessages.length > 0 ? '' : err?.error?.message ?? this.t('frontOffice.quote.calculationFailed', 'Booking quote calculation failed.');
        this.loading = false;
      },
    });
  }

  clear() {
    this.request = this.emptyRequest();
    this.quote = null;
    this.error = '';
    this.validationMessages = [];
    this.roomTypes = [];
    this.ratePlans = [];
  }

  hotelChanged() {
    this.request.roomTypeId = '';
    this.request.ratePlanId = '';
    this.loadLookups(this.request.hotelId);
  }

  continueToBooking() {
    this.router.navigate(['/bookings/new']);
  }

  money(value: number, currencyCode = 'INR') {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: currencyCode }).format(value ?? 0);
  }

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }

  selectedHotelName() {
    return this.hotels.find(hotel => hotel.id === this.request.hotelId)?.name ?? this.bookingDraft.draft()?.hotelName ?? '';
  }

  selectedRoomTypeName() {
    return this.roomTypes.find(roomType => roomType.id === this.request.roomTypeId)?.name ?? this.bookingDraft.draft()?.roomTypeName ?? '';
  }

  selectedRatePlanName() {
    return this.ratePlans.find(ratePlan => ratePlan.id === this.request.ratePlanId)?.name ?? this.bookingDraft.draft()?.ratePlanName ?? '';
  }

  private applyDraft() {
    const draft = this.bookingDraft.draft();
    if (!draft) return;

    this.request = {
      hotelId: draft.hotelId,
      roomTypeId: draft.roomTypeId,
      ratePlanId: draft.ratePlanId ?? '',
      checkInDate: draft.checkIn,
      checkoutDate: draft.checkOut,
      adults: Math.max(1, draft.guestCount - (draft.children ?? 0)),
      children: draft.children ?? 0,
      rooms: draft.rooms ?? 1,
      extraBeds: draft.extraBeds ?? 0,
      promoCode: draft.promoCode ?? null,
      availabilityOptionId: draft.availabilityOptionId ?? null,
    };
  }

  private loadLookups(hotelId?: string) {
    forkJoin({
      hotels: this.rateInventoryApi.listHotels(),
      roomTypes: this.rateInventoryApi.listRoomTypeLookups(hotelId),
      ratePlans: this.rateInventoryApi.listRatePlanLookups(hotelId),
    }).subscribe({
      next: result => {
        this.hotels = result.hotels;
        this.roomTypes = result.roomTypes;
        this.ratePlans = result.ratePlans;
      },
      error: () => {
        this.error = this.t('frontOffice.quote.lookupLoadFailed', 'Unable to load quote lookups.');
      },
    });
  }

  private localValidation() {
    const messages: string[] = [];
    if (!this.request.hotelId) messages.push(this.t('validation.hotelRequired', 'Hotel is required.'));
    if (!this.request.roomTypeId) messages.push(this.t('validation.roomTypeRequired', 'Room type is required.'));
    if (!this.request.ratePlanId) messages.push(this.t('validation.ratePlanRequired', 'Rate plan is required.'));
    if (!this.request.checkInDate) messages.push(this.t('validation.checkInRequired', 'Check-in date is required.'));
    if (!this.request.checkoutDate) messages.push(this.t('validation.checkoutRequired', 'Checkout date is required.'));
    if (this.request.checkInDate && this.request.checkoutDate && this.request.checkoutDate <= this.request.checkInDate) {
      messages.push(this.t('validation.checkoutAfterCheckin', 'Checkout date must be after check-in date.'));
    }
    if (Number(this.request.adults) <= 0) messages.push(this.t('validation.adultsGreaterThanZero', 'Adults must be greater than zero.'));
    if (Number(this.request.children ?? 0) < 0) messages.push(this.t('validation.childrenNotNegative', 'Children cannot be negative.'));
    if (Number(this.request.rooms) <= 0) messages.push(this.t('validation.roomsGreaterThanZero', 'Rooms must be greater than zero.'));
    if (Number(this.request.extraBeds ?? 0) < 0) messages.push(this.t('validation.extraBedsNotNegative', 'Extra beds cannot be negative.'));
    return messages;
  }

  private emptyRequest(): BookingQuoteRequest {
    const today = new Date();
    const tomorrow = new Date(today);
    tomorrow.setDate(today.getDate() + 1);
    return {
      hotelId: '',
      roomTypeId: '',
      ratePlanId: '',
      checkInDate: toDateInput(today),
      checkoutDate: toDateInput(tomorrow),
      adults: 1,
      children: 0,
      rooms: 1,
      extraBeds: 0,
      promoCode: null,
      availabilityOptionId: null,
    };
  }
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}
