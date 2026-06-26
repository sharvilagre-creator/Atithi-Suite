import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import type {
  AvailabilityLookup,
  AvailabilitySearchRequest,
  AvailabilitySearchResponse,
  AvailabilitySearchResult,
} from '../../core/models/availability-search.model';
import type { BookingQuoteRequest, BookingQuoteResponse } from '../../core/models/booking-quote.model';
import { AvailabilitySearchService } from '../../core/services/availability-search.service';
import { BookingQuoteService } from '../../core/services/booking-quote.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent } from '../amenities-master/shared/amenity-pager.component';

type QuoteRedirectTarget = 'reservation' | 'walkIn';

@Component({
  selector: 'app-availability-search-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="availability-page">
      <header class="availability-page-header">
        <section>
          <h1>{{ t('frontOffice.availability.title', 'Availability & Quote') }}</h1>
        </section>
        <p>{{ t('frontOffice.availability.subtitle', 'Search availability, calculate the quote, and continue to reservation or walk-in') }}</p>
      </header>

      <section class="amenity-panel availability-panel">
        <section class="availability-control-panel" [attr.aria-label]="t('frontOffice.availability.filters', 'Availability search filters')">
          <header class="amenity-panel-toolbar availability-toolbar">
            <label class="amenity-toolbar-field availability-hotel-field">
              <span>{{ t('master.hotel', 'Hotel') }} <b>*</b></span>
              <select class="amenity-select" [(ngModel)]="request.hotelId" name="hotelId" (ngModelChange)="hotelChanged()">
                <option value="">{{ t('master.selectHotel', 'Select Hotel') }}</option>
                @for (hotel of hotels; track hotel.id) {
                  <option [value]="hotel.id">{{ hotel.name }}</option>
                }
              </select>
            </label>

            <label class="amenity-toolbar-field availability-date-field">
              <span>{{ t('frontOffice.common.checkInDate', 'Check-in Date') }} <b>*</b></span>
              <input class="amenity-input" type="date" [(ngModel)]="request.checkInDate" name="checkInDate" />
            </label>

            <label class="amenity-toolbar-field availability-date-field">
              <span>{{ t('frontOffice.common.checkoutDate', 'Checkout Date') }} <b>*</b></span>
              <input class="amenity-input" type="date" [(ngModel)]="request.checkoutDate" name="checkoutDate" />
            </label>

            <label class="amenity-toolbar-field availability-small-field">
              <span>{{ t('frontOffice.common.adults', 'Adults') }} <b>*</b></span>
              <input class="amenity-input" type="number" min="1" [(ngModel)]="request.adults" name="adults" />
            </label>

            <label class="amenity-toolbar-field availability-small-field">
              <span>{{ t('frontOffice.common.children', 'Children') }}</span>
              <input class="amenity-input" type="number" min="0" [(ngModel)]="request.children" name="children" />
            </label>

            <label class="amenity-toolbar-field availability-small-field">
              <span>{{ t('frontOffice.common.rooms', 'Rooms') }} <b>*</b></span>
              <input class="amenity-input" type="number" min="1" [(ngModel)]="request.rooms" name="rooms" />
            </label>

            <label class="amenity-toolbar-field availability-filter-field">
              <span>{{ t('master.roomType', 'Room Type') }}</span>
              <select class="amenity-select" [(ngModel)]="request.roomTypeId" name="roomTypeId">
                <option value="">{{ t('master.allRoomTypes', 'All Room Types') }}</option>
                @for (roomType of roomTypes; track roomType.id) {
                  <option [value]="roomType.id">{{ roomType.name }}</option>
                }
              </select>
            </label>

            <label class="amenity-toolbar-field availability-filter-field">
              <span>{{ t('master.ratePlan', 'Rate Plan') }}</span>
              <select class="amenity-select" [(ngModel)]="request.ratePlanId" name="ratePlanId">
                <option value="">{{ t('master.allRatePlans', 'All Rate Plans') }}</option>
                @for (ratePlan of ratePlans; track ratePlan.id) {
                  <option [value]="ratePlan.id">{{ ratePlan.name }}</option>
                }
              </select>
            </label>

            <label class="amenity-toolbar-field availability-promo-field">
              <span>{{ t('frontOffice.common.promoCode', 'Promo Code') }}</span>
              <input class="amenity-input" type="text" [(ngModel)]="request.promoCode" name="promoCode" />
            </label>

            <section class="toolbar-actions">
              <button class="amenity-primary-button" type="button" (click)="search()" [disabled]="loading">{{ t('common.search', 'Search') }}</button>
              <button class="amenity-primary-button secondary" type="button" (click)="clear()">{{ t('frontOffice.common.clear', 'Clear') }}</button>
            </section>
          </header>
        </section>

        @if (validationMessages.length > 0) {
          <section class="availability-alert">
            @for (message of validationMessages; track message) {
              <p>{{ message }}</p>
            }
          </section>
        }

        @if (response?.promo?.message) {
          <section class="availability-info">{{ response?.promo?.message }}</section>
        }

        @if (loading) {
          <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
        } @else if (error) {
          <app-amenity-empty-state [title]="t('frontOffice.availability.unableToSearch', 'Unable to search availability')" [message]="error" />
        } @else if (response && response.items.length === 0) {
          <app-amenity-empty-state [title]="t('frontOffice.availability.noAvailability', 'No availability found')" [message]="response.message" />
        } @else if (response) {
          <section class="amenity-table-wrap">
            <section class="amenity-table-scroll availability-table-scroll">
              <table class="amenity-grid room-setup-grid availability-grid">
                <thead>
                  <tr>
                    <th>{{ t('master.roomType', 'Room Type') }}</th>
                    <th>{{ t('master.ratePlan', 'Rate Plan') }}</th>
                    <th>{{ t('frontOffice.common.availableRooms', 'Available Rooms') }}</th>
                    <th>{{ t('frontOffice.common.baseRate', 'Base Rate') }}</th>
                    <th>{{ t('frontOffice.common.tax', 'Tax') }}</th>
                    <th>{{ t('frontOffice.common.discount', 'Discount') }}</th>
                    <th>{{ t('frontOffice.common.totalAmount', 'Total Amount') }}</th>
                    <th>{{ t('frontOffice.common.cancellationPolicy', 'Cancellation Policy') }}</th>
                    <th>{{ t('frontOffice.common.quote', 'Quote') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (item of response.items; track item.optionId) {
                    <tr [class.is-selected]="selectedOption?.optionId === item.optionId">
                      <td>{{ item.roomTypeName }}</td>
                      <td>{{ item.ratePlanName }}</td>
                      <td>{{ item.availableRooms }}</td>
                      <td>{{ money(item.baseRate, item.currencyCode) }}</td>
                      <td>{{ money(item.tax, item.currencyCode) }}</td>
                      <td>{{ money(item.discount, item.currencyCode) }}</td>
                      <td>{{ money(item.totalAmount, item.currencyCode) }}</td>
                      <td>
                        <strong>{{ item.cancellationPolicy?.name || t('frontOffice.common.policyUnavailable', 'Policy unavailable') }}</strong>
                        <span class="availability-policy">{{ item.cancellationPolicy?.summary || '' }}</span>
                      </td>
                      <td>
                        <button class="amenity-row-action" type="button" (click)="select(item)" [disabled]="quoteLoading && selectedOption?.optionId === item.optionId">
                          {{ selectedOption?.optionId === item.optionId ? t('frontOffice.common.selected', 'Selected') : t('frontOffice.common.quote', 'Quote') }}
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="response.items.length"
            [pageSize]="20"
            [pageSizeOptions]="[20, 50, 100]"
            [enableDomPagination]="true"
            [enableExport]="false"
          />
        </section>
      }

        @if (selectedOption) {
          <section class="availability-quote-panel" [attr.aria-label]="t('frontOffice.quote.title', 'Booking Quote')">
            <header class="availability-quote-header">
              <section>
                <span>{{ t('frontOffice.common.selectedOption', 'Selected Option') }}</span>
                <strong>{{ selectedOption.roomTypeName }} - {{ selectedOption.ratePlanName }}</strong>
              </section>
              <label class="availability-extra-bed-field">
                <span>{{ t('frontOffice.common.extraBeds', 'Extra Beds') }}</span>
                <input class="amenity-input" type="number" min="0" [(ngModel)]="quoteExtraBeds" name="quoteExtraBeds" />
              </label>
              <button class="amenity-primary-button availability-requote-button" type="button" (click)="calculateQuote()" [disabled]="quoteLoading">
                {{ t('frontOffice.quote.calculate', 'Calculate') }}
              </button>
            </header>

            @if (quoteValidationMessages.length > 0) {
              <section class="availability-alert">
                @for (message of quoteValidationMessages; track message) {
                  <p>{{ message }}</p>
                }
              </section>
            }

            @if (quoteLoading) {
              <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
            } @else if (quoteError) {
              <app-amenity-empty-state [title]="t('frontOffice.quote.unableToCalculate', 'Unable to calculate quote')" [message]="quoteError" />
            } @else if (quote) {
              <section class="availability-quote-result">
                <section class="availability-quote-summary">
                  <article>
                    <span>{{ t('master.roomType', 'Room Type') }}</span>
                    <strong>{{ selectedOption.roomTypeName }}</strong>
                  </article>
                  <article>
                    <span>{{ t('master.ratePlan', 'Rate Plan') }}</span>
                    <strong>{{ selectedOption.ratePlanName }}</strong>
                  </article>
                  <article>
                    <span>{{ t('frontOffice.common.nights', 'Nights') }}</span>
                    <strong>{{ quote.nights }}</strong>
                  </article>
                  <article>
                    <span>{{ t('frontOffice.common.rooms', 'Rooms') }}</span>
                    <strong>{{ quote.rooms }}</strong>
                  </article>
                </section>

                <section class="availability-quote-amounts">
                  <div><span>{{ t('frontOffice.common.roomCharges', 'Room Charges') }}</span><strong>{{ money(quote.roomCharges, quote.currencyCode) }}</strong></div>
                  <div><span>{{ t('frontOffice.common.extraAdult', 'Extra Adult') }}</span><strong>{{ money(quote.extraAdultAmount, quote.currencyCode) }}</strong></div>
                  <div><span>{{ t('frontOffice.common.extraChild', 'Extra Child') }}</span><strong>{{ money(quote.extraChildAmount, quote.currencyCode) }}</strong></div>
                  <div><span>{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</span><strong>{{ money(quote.extraBedAmount, quote.currencyCode) }}</strong></div>
                  <div><span>{{ t('frontOffice.common.discount', 'Discount') }}</span><strong>-{{ money(quote.discountAmount, quote.currencyCode) }}</strong></div>
                  <div><span>{{ t('frontOffice.common.tax', 'Tax') }}</span><strong>{{ money(quote.taxAmount, quote.currencyCode) }}</strong></div>
                  <div class="availability-quote-total"><span>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</span><strong>{{ money(quote.grandTotalAmount, quote.currencyCode) }}</strong></div>
                  <div><span>{{ t('frontOffice.common.advanceRequired', 'Advance Required') }}</span><strong>{{ money(quote.advanceRequiredAmount, quote.currencyCode) }}</strong></div>
                  <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong>{{ money(quote.balanceAmount, quote.currencyCode) }}</strong></div>
                </section>

                @if (quote.promo?.message || quote.cancellationPolicy || quote.noShowPolicy) {
                  <section class="availability-quote-policy-grid">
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

                <section class="availability-quote-table-scroll">
                  <table class="amenity-grid room-setup-grid availability-quote-grid">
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

                <section class="availability-quote-actions">
                  <section class="availability-destination" [attr.aria-label]="t('frontOffice.availability.continueTo', 'Continue To')">
                    <span>{{ t('frontOffice.availability.continueTo', 'Continue To') }}</span>
                    <section class="availability-destination-toggle" role="radiogroup">
                      <label [class.is-active]="redirectTarget === 'reservation'">
                        <input type="radio" name="quoteRedirectTarget" value="reservation" [(ngModel)]="redirectTarget" />
                        <span>{{ t('frontOffice.common.newReservation', 'New Reservation') }}</span>
                      </label>
                      <label [class.is-active]="redirectTarget === 'walkIn'">
                        <input type="radio" name="quoteRedirectTarget" value="walkIn" [(ngModel)]="redirectTarget" />
                        <span>{{ t('frontOffice.common.walkInBooking', 'Walk-in Booking') }}</span>
                      </label>
                    </section>
                  </section>
                  <button class="amenity-primary-button availability-continue-button" type="button" (click)="continueToBooking()">
                    {{ redirectTarget === 'walkIn' ? t('frontOffice.common.walkInBooking', 'Walk-in Booking') : t('frontOffice.common.newReservation', 'New Reservation') }}
                  </button>
                </section>
              </section>
            }
          </section>
        }
      </section>
    </section>
  `,
  styles: [`
    .availability-page {
      display: grid;
      align-content: start;
      gap: 18px;
      min-height: calc(100vh - 116px);
      padding: 24px 22px 30px;
      border: 0;
      background:
        linear-gradient(180deg, #eef7f5 0, #f6f8fb 210px, #f7f9fc 100%);
      color: #172033;
      font-family: Raleway, Arial, sans-serif;
    }
    .availability-page-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 20px;
      min-height: 34px;
      padding: 0 2px;
    }
    .availability-page-header h1 {
      margin: 0;
      color: #0f2437;
      font-size: 24px;
      font-weight: 800;
      line-height: 1.15;
      text-transform: uppercase;
    }
    .availability-page-header p {
      max-width: 520px;
      margin: 2px 0 0;
      color: #5f6f82;
      font-size: 13px;
      line-height: 1.45;
      text-align: right;
    }
    .availability-panel {
      display: block;
      border: 0;
      background: transparent;
      box-shadow: none;
    }
    .availability-control-panel {
      position: relative;
      padding: 18px;
      overflow: hidden;
      border: 1px solid #d7e5e2;
      border-top: 4px solid #0f766e;
      border-radius: 8px;
      background: #ffffff;
      box-shadow: 0 16px 42px rgba(15, 36, 55, 0.08);
    }
    .availability-toolbar {
      grid-template-columns: repeat(6, minmax(112px, 1fr));
      gap: 14px 14px;
      align-items: flex-end;
      padding: 0;
    }
    .availability-toolbar .amenity-toolbar-field > span,
    .availability-extra-bed-field span,
    .availability-destination > span {
      color: #334155;
      font-size: 12px;
      font-weight: 700;
      line-height: 1.2;
    }
    .availability-toolbar .amenity-toolbar-field b {
      color: #be123c;
    }
    .availability-toolbar .amenity-input,
    .availability-toolbar .amenity-select,
    .availability-extra-bed-field .amenity-input {
      height: 40px;
      border: 1px solid #c8d5df;
      border-radius: 6px;
      background-color: #fff;
      color: #172033;
      box-shadow: inset 0 1px 2px rgba(15, 36, 55, 0.04);
    }
    .availability-toolbar .amenity-input:focus,
    .availability-toolbar .amenity-select:focus,
    .availability-extra-bed-field .amenity-input:focus {
      border-color: #0f766e;
      box-shadow: 0 0 0 3px rgba(15, 118, 110, 0.13);
      outline: 0;
    }
    .availability-hotel-field {
      grid-column: 1 / -1;
      padding-top: 2px;
    }
    .availability-hotel-field .amenity-select {
      height: 42px;
      background-color: #fff;
    }
    .availability-date-field,
    .availability-filter-field,
    .availability-promo-field {
      grid-column: span 2;
    }
    .availability-small-field {
      grid-column: span 1;
    }
    .availability-toolbar .toolbar-actions {
      grid-column: span 2;
      display: flex;
      justify-content: flex-end;
      gap: 10px;
    }
    .availability-toolbar .amenity-primary-button {
      min-width: 94px;
      height: 38px;
      padding: 0 20px;
      border: 1px solid #0f766e;
      border-radius: 6px;
      background: #0f766e;
      color: #fff;
      font-size: 13px;
      font-weight: 800;
      line-height: 36px;
      box-shadow: 0 10px 22px rgba(15, 118, 110, 0.22);
    }
    .availability-toolbar .amenity-primary-button:hover:not(:disabled) {
      border-color: #0b5f59;
      background: #0b5f59;
    }
    .availability-toolbar .amenity-primary-button:disabled {
      border-color: #9aa9b8;
      background: #9aa9b8;
      opacity: 0.65;
      box-shadow: none;
    }
    .availability-toolbar .amenity-primary-button.secondary {
      border-color: #c8d5df;
      background: #fff;
      color: #334155;
      box-shadow: none;
    }
    .availability-toolbar .amenity-primary-button.secondary:hover:not(:disabled) {
      border-color: #d97706;
      background: #fff7ed;
      color: #9a3412;
    }
    .availability-alert {
      margin: 12px 0;
      padding: 12px 14px;
      border: 1px solid #fecaca;
      background: #fef2f2;
      color: #991b1b;
      border-radius: 8px;
    }
    .availability-alert p { margin: 0 0 4px; }
    .availability-info {
      margin: 12px 0;
      padding: 10px 12px;
      border: 1px solid #bfdbfe;
      background: #eff6ff;
      color: #1e3a8a;
      border-radius: 8px;
    }
    .amenity-table-wrap {
      margin-top: 16px;
      overflow: hidden;
      border: 1px solid #d7e5e2;
      border-radius: 8px;
      background: #fff;
      box-shadow: 0 12px 30px rgba(15, 36, 55, 0.07);
    }
    .availability-table-scroll { overflow-x: auto; }
    .availability-grid th,
    .availability-grid td {
      white-space: nowrap;
    }
    .availability-grid th {
      border-color: #174659;
      background: #174659;
      color: #fff;
      font-weight: 800;
    }
    .availability-grid td {
      border-color: #e4edf1;
      color: #27364a;
    }
    .availability-grid tbody tr:hover td {
      background: #f8fbfb;
    }
    .availability-grid tr.is-selected td {
      background: #ecfdf5;
      box-shadow: inset 0 1px 0 #bbf7d0, inset 0 -1px 0 #bbf7d0;
    }
    .availability-grid .amenity-row-action {
      border: 1px solid #f2c888;
      border-radius: 6px;
      background: #fff7ed;
      color: #9a3412;
      font-weight: 800;
    }
    .availability-grid .amenity-row-action:hover:not(:disabled) {
      background: #fed7aa;
    }
    .availability-policy {
      display: block;
      max-width: 280px;
      white-space: normal;
      color: #64748b;
      font-size: 12px;
    }
    .availability-quote-panel {
      display: grid;
      gap: 14px;
      margin-top: 18px;
      padding: 18px;
      border: 1px solid #cfe8e4;
      border-top: 4px solid #d97706;
      border-radius: 8px;
      background: #fff;
      box-shadow: 0 18px 44px rgba(15, 36, 55, 0.1);
    }
    .availability-quote-header {
      display: grid;
      grid-template-columns: minmax(240px, 1fr) 120px auto;
      gap: 12px;
      align-items: end;
      padding-bottom: 14px;
      border-bottom: 1px solid #e2ecef;
    }
    .availability-quote-header span,
    .availability-extra-bed-field span,
    .availability-quote-summary span,
    .availability-quote-policy-grid span {
      display: block;
      color: #64748b;
      font-size: 12px;
    }
    .availability-quote-header strong,
    .availability-quote-summary strong,
    .availability-quote-policy-grid strong {
      display: block;
      margin-top: 4px;
      color: #172033;
      font-size: 13px;
    }
    .availability-requote-button {
      min-width: 110px;
      justify-self: end;
      height: 40px;
      border: 1px solid #d97706;
      border-radius: 6px;
      background: #d97706;
      color: #fff;
      font-weight: 800;
      box-shadow: 0 10px 20px rgba(217, 119, 6, 0.2);
    }
    .availability-quote-result {
      display: grid;
      gap: 14px;
    }
    .availability-quote-summary,
    .availability-quote-policy-grid {
      display: grid;
      grid-template-columns: repeat(4, minmax(140px, 1fr));
      gap: 10px;
    }
    .availability-quote-summary article,
    .availability-quote-policy-grid article {
      padding: 12px;
      border: 1px solid #dbe7e4;
      border-radius: 8px;
      background: #f8fbfb;
    }
    .availability-quote-policy-grid {
      grid-template-columns: repeat(3, minmax(180px, 1fr));
    }
    .availability-quote-policy-grid p {
      margin: 4px 0 0;
      color: #64748b;
      font-size: 12px;
      line-height: 1.35;
    }
    .availability-quote-amounts {
      display: grid;
      grid-template-columns: repeat(3, minmax(180px, 1fr));
      overflow: hidden;
      border: 1px solid #dbe7e4;
      border-radius: 8px;
      background: #fff;
    }
    .availability-quote-amounts div {
      display: flex;
      justify-content: space-between;
      gap: 12px;
      padding: 10px 12px;
      border-bottom: 1px solid #e4edf1;
      border-right: 1px solid #e4edf1;
      color: #475569;
      font-size: 13px;
    }
    .availability-quote-amounts strong {
      color: #172033;
      white-space: nowrap;
    }
    .availability-quote-amounts .availability-quote-total {
      background: #0f766e;
      color: #fff;
    }
    .availability-quote-amounts .availability-quote-total strong {
      color: #fff;
    }
    .availability-quote-table-scroll {
      overflow-x: auto;
    }
    .availability-quote-grid th,
    .availability-quote-grid td {
      white-space: nowrap;
    }
    .availability-quote-actions {
      display: flex;
      align-items: center;
      gap: 16px;
      justify-content: space-between;
      padding-top: 4px;
    }
    .availability-destination {
      display: grid;
      gap: 7px;
    }
    .availability-destination-toggle {
      display: inline-flex;
      gap: 4px;
      padding: 4px;
      border: 1px solid #d8e3e8;
      border-radius: 8px;
      background: #eef3f5;
    }
    .availability-destination-toggle label {
      position: relative;
      display: inline-flex;
      align-items: center;
      min-height: 34px;
      padding: 0 14px;
      border: 1px solid transparent;
      border-radius: 6px;
      color: #475569;
      cursor: pointer;
      font-size: 13px;
      font-weight: 800;
      line-height: 1;
      white-space: nowrap;
    }
    .availability-destination-toggle input {
      position: absolute;
      width: 1px;
      height: 1px;
      opacity: 0;
    }
    .availability-destination-toggle label.is-active {
      border-color: #bfdbd7;
      background: #fff;
      color: #0f766e;
      box-shadow: 0 4px 12px rgba(15, 36, 55, 0.1);
    }
    .availability-destination-toggle label:focus-within {
      box-shadow: 0 0 0 3px rgba(15, 118, 110, 0.14);
    }
    .availability-continue-button {
      min-width: 190px;
      height: 42px;
      border: 1px solid #0f766e;
      border-radius: 6px;
      background: #0f766e;
      color: #fff;
      font-weight: 800;
      box-shadow: 0 12px 24px rgba(15, 118, 110, 0.24);
    }
    .availability-continue-button:hover:not(:disabled) {
      border-color: #0b5f59;
      background: #0b5f59;
    }
    .availability-quote-table-scroll {
      overflow-x: auto;
      border: 1px solid #dbe7e4;
      border-radius: 8px;
    }
    .secondary { background: #fff; }
    @media (max-width: 1100px) {
      .availability-toolbar {
        grid-template-columns: repeat(2, minmax(180px, 1fr));
      }
      .availability-date-field,
      .availability-filter-field,
      .availability-promo-field,
      .availability-small-field,
      .availability-toolbar .toolbar-actions {
        grid-column: span 1;
      }
      .availability-hotel-field {
        grid-column: 1 / -1;
      }
      .availability-quote-header,
      .availability-quote-summary,
      .availability-quote-policy-grid,
      .availability-quote-amounts {
        grid-template-columns: repeat(2, minmax(180px, 1fr));
      }
      .availability-requote-button {
        justify-self: stretch;
      }
      .availability-quote-actions {
        align-items: stretch;
        flex-direction: column;
      }
      .availability-destination-toggle,
      .availability-continue-button {
        width: 100%;
      }
      .availability-destination-toggle label {
        flex: 1;
        justify-content: center;
      }
    }
    @media (max-width: 680px) {
      .availability-page {
        padding: 18px 12px 22px;
      }
      .availability-page-header {
        display: grid;
        gap: 4px;
      }
      .availability-page-header p {
        margin-top: 0;
        text-align: left;
      }
      .availability-control-panel,
      .availability-quote-panel {
        padding: 14px;
      }
      .availability-toolbar {
        grid-template-columns: 1fr;
      }
      .availability-date-field,
      .availability-filter-field,
      .availability-promo-field,
      .availability-small-field,
      .availability-hotel-field,
      .availability-toolbar .toolbar-actions {
        grid-column: 1 / -1;
      }
      .availability-toolbar .toolbar-actions {
        align-items: stretch;
        flex-direction: column;
      }
      .availability-toolbar .amenity-primary-button {
        width: 100%;
      }
      .availability-quote-header,
      .availability-quote-summary,
      .availability-quote-policy-grid,
      .availability-quote-amounts {
        grid-template-columns: 1fr;
      }
      .availability-quote-amounts div {
        align-items: flex-start;
      }
      .availability-destination-toggle {
        flex-direction: column;
      }
    }
  `],
})
export class AvailabilitySearchPageComponent implements OnInit {
  private readonly availabilityApi = inject(AvailabilitySearchService);
  private readonly quoteApi = inject(BookingQuoteService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);

  hotels: AvailabilityLookup[] = [];
  roomTypes: AvailabilityLookup[] = [];
  ratePlans: AvailabilityLookup[] = [];
  response: AvailabilitySearchResponse | null = null;
  loading = false;
  error = '';
  validationMessages: string[] = [];
  selectedOption: AvailabilitySearchResult | null = null;
  quote: BookingQuoteResponse | null = null;
  quoteLoading = false;
  quoteError = '';
  quoteValidationMessages: string[] = [];
  quoteExtraBeds = 0;
  redirectTarget: QuoteRedirectTarget = 'reservation';

  request: AvailabilitySearchRequest = this.emptyRequest();

  ngOnInit() {
    this.loadLookups();
  }

  search() {
    this.validationMessages = this.localValidation();
    this.error = '';
    this.response = null;
    this.resetQuote();
    if (this.validationMessages.length > 0) {
      return;
    }

    this.loading = true;
    this.availabilityApi.search(this.request).subscribe({
      next: response => {
        this.response = response;
        this.loading = false;
      },
      error: err => {
        this.validationMessages = Object.values(err?.error?.errors ?? {}).flat() as string[];
        this.error = this.validationMessages.length > 0 ? '' : err?.error?.message ?? this.t('frontOffice.availability.searchFailed', 'Availability search failed.');
        this.loading = false;
      },
    });
  }

  clear() {
    this.request = this.emptyRequest();
    this.response = null;
    this.error = '';
    this.validationMessages = [];
    this.resetQuote();
    this.roomTypes = [];
    this.ratePlans = [];
  }

  hotelChanged() {
    this.request.roomTypeId = null;
    this.request.ratePlanId = null;
    this.loadLookups(this.request.hotelId);
  }

  select(item: AvailabilitySearchResult) {
    this.selectedOption = item;
    this.quoteExtraBeds = 0;
    this.bookingDraft.setFromAvailability({
      ...item.selection,
      hotelName: this.selectedHotelName(item),
      roomTypeName: item.roomTypeName,
      ratePlanName: item.ratePlanName,
    });
    this.calculateQuote();
  }

  calculateQuote() {
    this.quoteValidationMessages = this.quoteValidation();
    this.quoteError = '';
    this.quote = null;
    if (this.quoteValidationMessages.length > 0 || !this.selectedOption) {
      return;
    }

    this.quoteLoading = true;
    this.quoteApi.quote(this.buildQuoteRequest(this.selectedOption)).subscribe({
      next: response => {
        this.quote = response;
        this.bookingDraft.applyQuote(response);
        this.quoteLoading = false;
      },
      error: err => {
        this.quoteValidationMessages = Object.values(err?.error?.errors ?? {}).flat() as string[];
        this.quoteError = this.quoteValidationMessages.length > 0 ? '' : err?.error?.message ?? this.t('frontOffice.quote.calculationFailed', 'Booking quote calculation failed.');
        this.quoteLoading = false;
      },
    });
  }

  continueToBooking() {
    if (this.redirectTarget === 'walkIn' && this.selectedOption) {
      this.router.navigate(['/admin/front-office/walk-in'], { queryParams: this.walkInQueryParams(this.selectedOption) });
      return;
    }

    this.router.navigate(['/admin/front-office/bookings/new']);
  }

  money(value: number, currencyCode = 'INR') {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: currencyCode }).format(value ?? 0);
  }

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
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
        this.error = this.t('frontOffice.availability.lookupLoadFailed', 'Unable to load search lookups.');
      },
    });
  }

  private localValidation() {
    const messages: string[] = [];
    if (!this.request.hotelId) messages.push(this.t('validation.hotelRequired', 'Hotel is required.'));
    if (!this.request.checkInDate) messages.push(this.t('validation.checkInRequired', 'Check-in date is required.'));
    if (!this.request.checkoutDate) messages.push(this.t('validation.checkoutRequired', 'Checkout date is required.'));
    if (this.request.checkInDate && this.request.checkoutDate && this.request.checkoutDate <= this.request.checkInDate) {
      messages.push(this.t('validation.checkoutAfterCheckin', 'Checkout date must be after check-in date.'));
    }
    if (Number(this.request.adults) <= 0) messages.push(this.t('validation.adultsGreaterThanZero', 'Adults must be greater than zero.'));
    if (Number(this.request.children ?? 0) < 0) messages.push(this.t('validation.childrenNotNegative', 'Children cannot be negative.'));
    if (Number(this.request.rooms) <= 0) messages.push(this.t('validation.roomsGreaterThanZero', 'Rooms must be greater than zero.'));
    return messages;
  }

  private quoteValidation() {
    const messages: string[] = [];
    if (!this.selectedOption) messages.push(this.t('validation.roomTypeRequired', 'Room type is required.'));
    if (Number(this.quoteExtraBeds ?? 0) < 0) messages.push(this.t('validation.extraBedsNotNegative', 'Extra beds cannot be negative.'));
    return messages;
  }

  private buildQuoteRequest(item: AvailabilitySearchResult): BookingQuoteRequest {
    return {
      hotelId: item.selection.hotelId,
      roomTypeId: item.selection.roomTypeId,
      ratePlanId: item.selection.ratePlanId,
      checkInDate: item.selection.checkInDate,
      checkoutDate: item.selection.checkoutDate,
      adults: item.selection.adults,
      children: item.selection.children,
      rooms: item.selection.rooms,
      extraBeds: Number(this.quoteExtraBeds ?? 0),
      promoCode: item.selection.promoCode ?? this.request.promoCode ?? null,
      availabilityOptionId: item.selection.optionId,
    };
  }

  private walkInQueryParams(item: AvailabilitySearchResult): Record<string, string | number> {
    const extraBedCount = Number(this.quoteExtraBeds ?? this.quote?.extraBeds ?? 0);
    const queryParams: Record<string, string | number> = {
      hotelId: item.selection.hotelId,
      roomTypeId: item.selection.roomTypeId,
      ratePlanId: item.selection.ratePlanId,
      checkInDate: item.selection.checkInDate,
      checkoutDate: item.selection.checkoutDate,
      adults: item.selection.adults,
      children: item.selection.children,
    };

    if (extraBedCount > 0) {
      queryParams['extraBedCount'] = extraBedCount;
    }

    return queryParams;
  }

  private resetQuote() {
    this.selectedOption = null;
    this.quote = null;
    this.quoteLoading = false;
    this.quoteError = '';
    this.quoteValidationMessages = [];
    this.quoteExtraBeds = 0;
  }

  private selectedHotelName(item: AvailabilitySearchResult) {
    return this.hotels.find(hotel => hotel.id === this.request.hotelId)?.name
      ?? this.hotels.find(hotel => hotel.id === item.hotelId)?.name
      ?? '';
  }

  private emptyRequest(): AvailabilitySearchRequest {
    const today = new Date();
    const tomorrow = new Date(today);
    tomorrow.setDate(today.getDate() + 1);
    return {
      hotelId: '',
      checkInDate: toDateInput(today),
      checkoutDate: toDateInput(tomorrow),
      adults: 1,
      children: 0,
      rooms: 1,
      roomTypeId: null,
      ratePlanId: null,
      promoCode: null,
    };
  }
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}
