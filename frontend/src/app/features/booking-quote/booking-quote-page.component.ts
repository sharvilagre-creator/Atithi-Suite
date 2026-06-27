import { CommonModule } from '@angular/common';
import { Component, ElementRef, OnInit, ViewChild, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import type { AvailabilityLookup } from '../../core/models/availability-search.model';
import type { BookingQuoteRequest, BookingQuoteResponse } from '../../core/models/booking-quote.model';
import { BookingQuoteService } from '../../core/services/booking-quote.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

type QuoteRedirectTarget = 'reservation' | 'walkIn';

@Component({
  selector: 'app-booking-quote-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, PmsScreenLoaderComponent],
  template: `
    <section class="quote-page">
      <header class="quote-page-header">
        <section class="quote-title-block">
          <h1>{{ t('frontOffice.quote.title', 'Booking Quote') }}</h1>
          <p>{{ t('frontOffice.quote.subtitle', 'Backend price calculation before booking creation') }}</p>
        </section>
        <section class="quote-page-stats" aria-label="Booking quote summary">
          <span>
            <strong>{{ stayNights() }}</strong>
            {{ t('frontOffice.common.nights', 'Nights') }}
          </span>
          <span>
            <strong>{{ request.rooms || 0 }}</strong>
            {{ t('frontOffice.common.rooms', 'Rooms') }}
          </span>
          <span>
            <strong>{{ guestCount() }}</strong>
            {{ t('frontOffice.common.guests', 'Guests') }}
          </span>
          @if (quote) {
            <span class="quote-page-stat-accent">
              <strong>{{ money(quote.grandTotalAmount, quote.currencyCode) }}</strong>
              {{ t('frontOffice.common.grandTotal', 'Grand Total') }}
            </span>
          }
        </section>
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
          <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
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

            <section class="quote-table-shell">
              <section class="scroll-columns" [attr.aria-label]="t('frontOffice.quote.columnControls', 'Booking quote column controls')">
                <button type="button" class="scroll-button" (click)="scrollQuoteColumns('left')">
                  <span class="scroll-icon" aria-hidden="true">&laquo;</span>
                  <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
                </button>
                <div class="worksheet-title">{{ t('frontOffice.quote.nightlyBreakdown', 'Nightly Breakdown') }}</div>
                <button type="button" class="scroll-button" (click)="scrollQuoteColumns('right')">
                  <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
                  <span class="scroll-icon" aria-hidden="true">&raquo;</span>
                </button>
              </section>

              <section class="quote-table-wrap pms-grid-wrap" #quoteTableWrap>
                <table class="pms-table quote-grid">
                  <colgroup>
                    <col style="width: 132px" />
                    <col style="width: 148px" />
                    <col style="width: 138px" />
                    <col style="width: 138px" />
                    <col style="width: 132px" />
                    <col style="width: 128px" />
                    <col style="width: 120px" />
                    <col style="width: 142px" />
                  </colgroup>
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.common.date', 'Date') }}</th>
                    <th class="amount">{{ t('frontOffice.common.roomCharge', 'Room Charge') }}</th>
                    <th class="amount">{{ t('frontOffice.common.extraAdult', 'Extra Adult') }}</th>
                    <th class="amount">{{ t('frontOffice.common.extraChild', 'Extra Child') }}</th>
                    <th class="amount">{{ t('frontOffice.common.extraBed', 'Extra Bed') }}</th>
                    <th class="amount">{{ t('frontOffice.common.discount', 'Discount') }}</th>
                    <th class="amount">{{ t('frontOffice.common.tax', 'Tax') }}</th>
                    <th class="amount">{{ t('frontOffice.common.total', 'Total') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (night of quote.nightlyBreakdown; track night.date) {
                    <tr>
                      <td>{{ night.date }}</td>
                      <td class="amount">{{ money(night.roomCharge, quote.currencyCode) }}</td>
                      <td class="amount">{{ money(night.extraAdultAmount, quote.currencyCode) }}</td>
                      <td class="amount">{{ money(night.extraChildAmount, quote.currencyCode) }}</td>
                      <td class="amount">{{ money(night.extraBedAmount, quote.currencyCode) }}</td>
                      <td class="amount">{{ money(night.discountAmount, quote.currencyCode) }}</td>
                      <td class="amount">{{ money(night.taxAmount, quote.currencyCode) }}</td>
                      <td class="amount">{{ money(night.totalAmount, quote.currencyCode) }}</td>
                    </tr>
                  }
                </tbody>
              </table>
              </section>
            </section>

            <section class="quote-footer-actions">
              <section class="quote-destination" [attr.aria-label]="t('frontOffice.quote.continueTo', 'Continue To')">
                <span>{{ t('frontOffice.quote.continueTo', 'Continue To') }}</span>
                <section class="quote-destination-toggle" role="radiogroup">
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
              <button class="quote-primary-button quote-continue-button" type="button" (click)="continueToBooking()">
                {{ redirectTarget === 'walkIn' ? t('frontOffice.common.walkInBooking', 'Walk-in Booking') : t('frontOffice.common.newReservation', 'New Reservation') }}
              </button>
            </section>
          </section>
        }
      </section>
    </section>
  `,
  styles: [`
    .quote-page {
      --quote-accent: #0078b7;
      --quote-accent-dark: #075f8e;
      --quote-border: #cfd8df;
      --quote-soft: #f6f9fc;
      display: grid;
      align-content: start;
      gap: 12px;
      min-height: calc(100vh - var(--erp-topbar-height, 44px));
      padding: 12px 14px 28px;
      border: 0;
      background: #eef3f7;
      color: #172033;
      font-family: Raleway, Arial, sans-serif;
    }
    .quote-page-header {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      align-items: center;
      gap: 16px;
      min-height: 56px;
      padding: 10px 12px;
      border: 1px solid var(--quote-border);
      background: #fff;
      box-shadow: 0 1px 2px rgba(18, 38, 63, 0.05);
    }
    .quote-title-block {
      display: grid;
      min-width: 0;
      gap: 4px;
    }
    .quote-page-header h1 {
      margin: 0;
      color: #0d2b45;
      font-size: 21px;
      font-weight: 800;
      line-height: 1.15;
    }
    .quote-page-header p {
      margin: 0;
      color: #5f6f82;
      font-size: 12px;
      font-weight: 700;
      line-height: 1.35;
    }
    .quote-page-stats {
      display: flex;
      flex-wrap: wrap;
      justify-content: flex-end;
      gap: 6px;
      min-width: 0;
    }
    .quote-page-stats span {
      display: inline-flex;
      min-height: 30px;
      align-items: center;
      gap: 5px;
      padding: 0 9px;
      border: 1px solid #d7e1ea;
      background: var(--quote-soft);
      color: #526274;
      font-size: 11px;
      font-weight: 800;
      line-height: 1;
      white-space: nowrap;
    }
    .quote-page-stats strong {
      color: #0d2b45;
      font-size: 14px;
      font-variant-numeric: tabular-nums;
    }
    .quote-page-stats .quote-page-stat-accent {
      border-color: #b9d8e9;
      background: #eaf6fb;
      color: var(--quote-accent-dark);
    }
    .quote-page-stats .quote-page-stat-accent strong {
      color: var(--quote-accent-dark);
    }
    .quote-panel {
      display: grid;
      gap: 16px;
    }
    .quote-control-panel {
      padding: 18px;
      overflow: hidden;
      border: 1px solid #d7e5e2;
      border-top: 4px solid #0f766e;
      border-radius: 8px;
      background: #fff;
      box-shadow: 0 16px 42px rgba(15, 36, 55, 0.08);
    }
    .quote-toolbar {
      display: grid;
      grid-template-columns: repeat(6, minmax(112px, 1fr));
      gap: 14px 14px;
      align-items: end;
    }
    .quote-field {
      display: grid;
      gap: 5px;
      color: #334155;
      font-size: 12px;
      font-weight: 700;
    }
    .quote-field b { color: #be123c; }
    .quote-input,
    .quote-select {
      width: 100%;
      height: 40px;
      border: 1px solid #c8d5df;
      border-radius: 6px;
      background: #fff;
      color: #172033;
      padding: 0 12px;
      font: inherit;
      font-size: 13px;
      box-shadow: inset 0 1px 2px rgba(15, 36, 55, 0.04);
    }
    .quote-input:focus,
    .quote-select:focus {
      border-color: #0f766e;
      box-shadow: 0 0 0 3px rgba(15, 118, 110, 0.13);
      outline: 0;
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
      justify-content: flex-end;
      gap: 8px;
    }
    .quote-primary-button {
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
      cursor: pointer;
      box-shadow: 0 10px 22px rgba(15, 118, 110, 0.22);
    }
    .quote-primary-button:hover:not(:disabled) {
      border-color: #0b5f59;
      background: #0b5f59;
    }
    .quote-primary-button:disabled {
      border-color: #9aa9b8;
      background: #9aa9b8;
      opacity: 0.65;
      box-shadow: none;
    }
    .quote-primary-button.secondary {
      border-color: #c8d5df;
      background: #fff;
      color: #334155;
      box-shadow: none;
    }
    .quote-primary-button.secondary:hover:not(:disabled) {
      border-color: #d97706;
      background: #fff7ed;
      color: #9a3412;
    }
    .quote-alert {
      padding: 12px 14px;
      border: 1px solid #fecaca;
      background: #fef2f2;
      color: #991b1b;
      border-radius: 8px;
    }
    .quote-alert p { margin: 0 0 4px; }
    .quote-result {
      display: grid;
      gap: 14px;
      padding: 18px;
      border: 1px solid #cfe8e4;
      border-top: 4px solid #d97706;
      border-radius: 8px;
      background: #fff;
      box-shadow: 0 18px 44px rgba(15, 36, 55, 0.1);
    }
    .quote-summary-grid,
    .quote-policy-grid {
      display: grid;
      grid-template-columns: repeat(4, minmax(140px, 1fr));
      gap: 10px;
    }
    .quote-summary-grid article,
    .quote-policy-grid article {
      padding: 12px;
      border: 1px solid #dbe7e4;
      border-radius: 8px;
      background: #f8fbfb;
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
      color: #172033;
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
      overflow: hidden;
      border: 1px solid #dbe7e4;
      border-radius: 8px;
      background: #fff;
    }
    .quote-amounts div {
      display: flex;
      justify-content: space-between;
      gap: 12px;
      padding: 10px 12px;
      border-right: 1px solid #e4edf1;
      border-bottom: 1px solid #e4edf1;
      color: #475569;
      font-size: 13px;
    }
    .quote-amounts strong {
      color: #172033;
      white-space: nowrap;
    }
    .quote-amounts .quote-total {
      background: #0f766e;
      color: #fff;
    }
    .quote-amounts .quote-total strong { color: #fff; }
    .quote-table-shell {
      display: flex;
      min-height: 0;
      flex-direction: column;
      overflow: hidden;
      padding: 0 4px 6px;
      border: 1px solid #b8c0c5;
      border-radius: 3px;
      background: #fff;
    }
    .scroll-columns {
      display: flex;
      height: 38px;
      flex: 0 0 38px;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      padding: 0 5px;
      border-bottom: 1px solid #aeb4b8;
      background: #f7f7f7;
    }
    .scroll-button {
      display: inline-flex;
      width: 124px;
      height: 32px;
      align-items: center;
      justify-content: center;
      gap: 5px;
      padding: 0 9px;
      border: 1px solid #8cc7eb;
      border-radius: 4px;
      background: #e8f5fc;
      color: #005f92;
      cursor: pointer;
      font: inherit;
      font-weight: 700;
      line-height: 1;
      white-space: nowrap;
    }
    .scroll-button:hover,
    .scroll-button:focus-visible {
      border-color: #4ba5d8;
      background: #d9f0fb;
      outline: 2px solid #bfe6f8;
      outline-offset: 1px;
    }
    .scroll-icon {
      display: inline-flex;
      align-items: center;
      color: #0088c9;
      font-size: 25px;
      font-weight: 700;
      line-height: 1;
    }
    .scroll-text {
      display: inline-flex;
      align-items: center;
      font-size: 11px;
      line-height: 1;
    }
    .worksheet-title {
      flex: 1 1 auto;
      min-width: 0;
      color: #005a8f;
      font-size: 16px;
      font-weight: 500;
      text-align: center;
    }
    .quote-table-wrap {
      min-height: 0;
      overflow: auto !important;
      overflow-x: auto !important;
      overflow-y: auto !important;
      border: 0;
      border-radius: 0;
      background: #fff;
      scrollbar-color: #8da9b8 #edf2f5;
      scrollbar-gutter: stable both-edges;
      scrollbar-width: thin;
    }
    .quote-table-wrap::-webkit-scrollbar {
      width: 10px;
      height: 10px;
    }
    .quote-table-wrap::-webkit-scrollbar-track {
      background: #edf2f5;
    }
    .quote-table-wrap::-webkit-scrollbar-thumb {
      border: 2px solid #edf2f5;
      border-radius: 999px;
      background: #8da9b8;
    }
    .quote-grid {
      width: 100%;
      min-width: 1078px !important;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      color: #111;
      font-size: 11px;
    }
    .quote-grid thead th {
      position: static;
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
    .quote-grid tbody tr {
      height: 34px;
      background: #fff;
    }
    .quote-grid tbody tr:nth-child(even) {
      background: #f3f3f3;
    }
    .quote-grid tbody tr:hover {
      background: #eaf6fd;
    }
    .quote-grid tbody td {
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
    .quote-grid th.amount,
    .quote-grid td.amount {
      text-align: right;
    }
    .quote-footer-actions {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 16px;
      padding-top: 4px;
    }
    .quote-destination {
      display: grid;
      gap: 7px;
    }
    .quote-destination > span {
      color: #334155;
      font-size: 12px;
      font-weight: 700;
      line-height: 1.2;
    }
    .quote-destination-toggle {
      display: inline-flex;
      gap: 4px;
      padding: 4px;
      border: 1px solid #d8e3e8;
      border-radius: 8px;
      background: #eef3f5;
    }
    .quote-destination-toggle label {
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
    .quote-destination-toggle input {
      position: absolute;
      width: 1px;
      height: 1px;
      opacity: 0;
    }
    .quote-destination-toggle label.is-active {
      border-color: #bfdbd7;
      background: #fff;
      color: #0f766e;
      box-shadow: 0 4px 12px rgba(15, 36, 55, 0.1);
    }
    .quote-destination-toggle label:focus-within {
      box-shadow: 0 0 0 3px rgba(15, 118, 110, 0.14);
    }
    .quote-continue-button {
      min-width: 190px;
      height: 42px;
      line-height: 40px;
      box-shadow: 0 12px 24px rgba(15, 118, 110, 0.24);
    }
    @media (max-width: 1100px) {
      .quote-page-header {
        grid-template-columns: 1fr;
        align-items: start;
      }
      .quote-page-stats {
        justify-content: flex-start;
      }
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
      .quote-footer-actions {
        align-items: stretch;
        flex-direction: column;
      }
      .quote-destination-toggle,
      .quote-continue-button {
        width: 100%;
      }
      .quote-destination-toggle label {
        flex: 1;
        justify-content: center;
      }
    }
    @media (max-width: 680px) {
      .quote-page { padding: 10px 8px 22px; }
      .quote-page-header {
        display: grid;
        gap: 4px;
        padding: 10px;
      }
      .quote-page-header p {
        margin-top: 0;
        text-align: left;
      }
      .quote-page-stats {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
      .quote-page-stats span {
        justify-content: center;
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
      .quote-actions {
        align-items: stretch;
        flex-direction: column;
      }
      .quote-primary-button {
        width: 100%;
      }
      .quote-control-panel,
      .quote-result {
        padding: 14px;
      }
      .quote-destination-toggle {
        flex-direction: column;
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

  @ViewChild('quoteTableWrap') private quoteTableWrap?: ElementRef<HTMLElement>;

  hotels: AvailabilityLookup[] = [];
  roomTypes: AvailabilityLookup[] = [];
  ratePlans: AvailabilityLookup[] = [];
  request: BookingQuoteRequest = this.emptyRequest();
  quote: BookingQuoteResponse | null = null;
  loading = false;
  error = '';
  validationMessages: string[] = [];
  redirectTarget: QuoteRedirectTarget = 'reservation';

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
        this.setDraftFromQuote(response);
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
    if (this.redirectTarget === 'walkIn') {
      this.router.navigate(['/admin/front-office/walk-in'], {
        queryParams: this.walkInQueryParams(),
        state: {
          walkInReturnTarget: {
            route: '/admin/front-office-booking-quote-price-calculation',
          },
        },
      });
      return;
    }

    this.router.navigate(['/admin/front-office/bookings/new']);
  }

  money(value: number, currencyCode = 'INR') {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: currencyCode }).format(value ?? 0);
  }

  stayNights() {
    if (this.quote?.nights != null) {
      return this.quote.nights;
    }

    if (!this.request.checkInDate || !this.request.checkoutDate) {
      return 0;
    }

    const nights = daysBetween(this.request.checkInDate, this.request.checkoutDate);
    return Number.isFinite(nights) && nights > 0 ? nights : 0;
  }

  guestCount() {
    return Number(this.request.adults || 0) + Number(this.request.children || 0);
  }

  scrollQuoteColumns(direction: 'left' | 'right') {
    const target = this.quoteTableWrap?.nativeElement;
    if (!target) {
      return;
    }

    const distance = Math.max(320, Math.floor(target.clientWidth * 0.72));
    target.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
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

  private setDraftFromQuote(quote: BookingQuoteResponse) {
    const rooms = Math.max(1, Number(quote.rooms || this.request.rooms || 1));
    const nights = Math.max(1, Number(quote.nights || daysBetween(this.request.checkInDate, this.request.checkoutDate)));
    this.bookingDraft.set({
      hotelId: this.request.hotelId,
      hotelName: this.selectedHotelName(),
      roomTypeId: this.request.roomTypeId,
      roomTypeName: this.selectedRoomTypeName(),
      ratePlanId: this.request.ratePlanId,
      ratePlanName: this.selectedRatePlanName(),
      checkIn: this.request.checkInDate,
      checkOut: this.request.checkoutDate,
      guestCount: Number(this.request.adults || 0) + Number(this.request.children || 0),
      basePricePerNight: quote.roomCharges / nights / rooms,
      rooms,
      children: Number(this.request.children || 0),
      baseRate: quote.roomCharges,
      roomCharges: quote.roomCharges,
      tax: quote.taxAmount,
      discount: quote.discountAmount,
      totalAmount: quote.grandTotalAmount,
      currencyCode: quote.currencyCode,
      promoCode: quote.promo?.applied ? quote.promo.code : this.request.promoCode,
      availabilityOptionId: this.request.availabilityOptionId ?? undefined,
      quoteId: quote.quoteId,
      extraBeds: Number(quote.extraBeds ?? this.request.extraBeds ?? 0),
      extraAdultAmount: quote.extraAdultAmount,
      extraChildAmount: quote.extraChildAmount,
      extraBedAmount: quote.extraBedAmount,
      advanceRequiredAmount: quote.advanceRequiredAmount,
      balanceAmount: quote.balanceAmount,
      cancellationPolicySummary: quote.cancellationPolicy?.summary,
      noShowPolicySummary: quote.noShowPolicy?.summary,
    });
  }

  private walkInQueryParams(): Record<string, string | number> {
    const extraBedCount = Number(this.request.extraBeds ?? this.quote?.extraBeds ?? 0);
    const queryParams: Record<string, string | number> = {
      hotelId: this.request.hotelId,
      roomTypeId: this.request.roomTypeId,
      ratePlanId: this.request.ratePlanId,
      checkInDate: this.request.checkInDate,
      checkoutDate: this.request.checkoutDate,
      adults: Number(this.request.adults || 1),
      children: Number(this.request.children || 0),
    };

    if (extraBedCount > 0) {
      queryParams['extraBedCount'] = extraBedCount;
    }

    return queryParams;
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

function daysBetween(checkInDate: string, checkoutDate: string) {
  const checkIn = new Date(`${checkInDate}T00:00:00Z`).getTime();
  const checkout = new Date(`${checkoutDate}T00:00:00Z`).getTime();
  return Math.round((checkout - checkIn) / 86_400_000);
}
