import { CommonModule } from '@angular/common';
import { Component, ElementRef, OnInit, ViewChild, inject } from '@angular/core';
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
        <section class="availability-title-block">
          <h1>{{ t('frontOffice.availability.title', 'Availability & Quote') }}</h1>
          <p>{{ t('frontOffice.availability.subtitle', 'Search availability, calculate the quote, and continue to reservation or walk-in') }}</p>
        </section>
        <section class="availability-page-stats" aria-label="Availability search summary">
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
          @if (response) {
            <span class="availability-page-stat-accent">
              <strong>{{ response.items.length }}</strong>
              {{ t('frontOffice.availability.options', 'Options') }}
            </span>
          }
        </section>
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
                <option [ngValue]="null">{{ t('master.allRoomTypes', 'All Room Types') }}</option>
                @for (roomType of roomTypes; track roomType.id) {
                  <option [ngValue]="roomType.id">{{ roomType.name }}</option>
                }
              </select>
            </label>

            <label class="amenity-toolbar-field availability-filter-field">
              <span>{{ t('master.ratePlan', 'Rate Plan') }}</span>
              <select class="amenity-select" [(ngModel)]="request.ratePlanId" name="ratePlanId">
                <option [ngValue]="null">{{ t('master.allRatePlans', 'All Rate Plans') }}</option>
                @for (ratePlan of ratePlans; track ratePlan.id) {
                  <option [ngValue]="ratePlan.id">{{ ratePlan.name }}</option>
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
          <section class="amenity-table-wrap availability-grid-shell">
            <section class="scroll-columns" [attr.aria-label]="t('frontOffice.availability.columnControls', 'Availability search column controls')">
              <button type="button" class="scroll-button" (click)="scrollAvailabilityColumns('left')">
                <span class="scroll-icon" aria-hidden="true">&laquo;</span>
                <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
              </button>
              <div class="worksheet-title">{{ t('frontOffice.availability.title', 'Availability & Quote') }}</div>
              <button type="button" class="scroll-button" (click)="scrollAvailabilityColumns('right')">
                <span class="scroll-text">{{ t('frontOffice.common.scrollColumns', 'Scroll Columns') }}</span>
                <span class="scroll-icon" aria-hidden="true">&raquo;</span>
              </button>
            </section>

            <section class="table-wrap pms-grid-wrap availability-table-scroll" #availabilityTableWrap>
              <table class="pms-table availability-grid">
                <colgroup>
                  <col style="width: 180px" />
                  <col style="width: 190px" />
                  <col style="width: 126px" />
                  <col style="width: 130px" />
                  <col style="width: 120px" />
                  <col style="width: 120px" />
                  <col style="width: 140px" />
                  <col style="width: 320px" />
                  <col style="width: 118px" />
                </colgroup>
                <thead>
                  <tr>
                    <th>{{ t('master.roomType', 'Room Type') }}</th>
                    <th>{{ t('master.ratePlan', 'Rate Plan') }}</th>
                    <th>{{ t('frontOffice.common.availableRooms', 'Available Rooms') }}</th>
                    <th class="amount">{{ t('frontOffice.common.baseRate', 'Base Rate') }}</th>
                    <th class="amount">{{ t('frontOffice.common.tax', 'Tax') }}</th>
                    <th class="amount">{{ t('frontOffice.common.discount', 'Discount') }}</th>
                    <th class="amount">{{ t('frontOffice.common.totalAmount', 'Total Amount') }}</th>
                    <th>{{ t('frontOffice.common.cancellationPolicy', 'Cancellation Policy') }}</th>
                    <th>{{ t('frontOffice.common.quote', 'Quote') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (item of response.items; track item.optionId) {
                    <tr [class.is-selected]="selectedOption?.optionId === item.optionId">
                      <td><strong class="availability-cell-title">{{ item.roomTypeName }}</strong></td>
                      <td><span class="availability-rate-pill">{{ item.ratePlanName }}</span></td>
                      <td><span class="availability-room-count">{{ item.availableRooms }}</span></td>
                      <td class="amount">{{ money(item.baseRate, item.currencyCode) }}</td>
                      <td class="amount">{{ money(item.tax, item.currencyCode) }}</td>
                      <td class="amount">{{ money(item.discount, item.currencyCode) }}</td>
                      <td class="amount"><strong class="availability-total-amount">{{ money(item.totalAmount, item.currencyCode) }}</strong></td>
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
              [enableSerialNumber]="false"
              [showScrollActions]="false"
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
      --availability-accent: #0078b7;
      --availability-accent-dark: #075f8e;
      --availability-green: #16825f;
      --availability-warn: #d97706;
      --availability-border: #cfd8df;
      --availability-soft: #f6f9fc;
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
    .availability-page-header {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      align-items: center;
      gap: 16px;
      min-height: 56px;
      padding: 10px 12px;
      border: 1px solid var(--availability-border);
      background: #fff;
      box-shadow: 0 1px 2px rgba(18, 38, 63, 0.05);
    }
    .availability-title-block {
      display: grid;
      min-width: 0;
      gap: 4px;
    }
    .availability-page-header h1 {
      margin: 0;
      color: #0d2b45;
      font-size: 21px;
      font-weight: 800;
      line-height: 1.15;
    }
    .availability-page-header p {
      margin: 0;
      color: #5f6f82;
      font-size: 12px;
      font-weight: 700;
      line-height: 1.35;
    }
    .availability-page-stats {
      display: flex;
      flex-wrap: wrap;
      justify-content: flex-end;
      gap: 6px;
      min-width: 0;
    }
    .availability-page-stats span {
      display: inline-flex;
      min-height: 30px;
      align-items: center;
      gap: 5px;
      padding: 0 9px;
      border: 1px solid #d7e1ea;
      background: var(--availability-soft);
      color: #526274;
      font-size: 11px;
      font-weight: 800;
      line-height: 1;
      white-space: nowrap;
    }
    .availability-page-stats strong {
      color: #0d2b45;
      font-size: 14px;
      font-variant-numeric: tabular-nums;
    }
    .availability-page-stats .availability-page-stat-accent {
      border-color: #b9d8e9;
      background: #eaf6fb;
      color: #075f8e;
    }
    .availability-page-stats .availability-page-stat-accent strong {
      color: #075f8e;
    }
    .availability-panel {
      display: block;
      border: 0;
      background: transparent;
      box-shadow: none;
    }
    .availability-control-panel {
      position: relative;
      padding: 12px;
      overflow: hidden;
      border: 1px solid var(--availability-border);
      border-top: 2px solid var(--availability-accent);
      border-radius: 6px;
      background: #ffffff;
      box-shadow: 0 1px 2px rgba(18, 38, 63, 0.05);
    }
    .availability-toolbar {
      grid-template-columns: repeat(6, minmax(96px, 1fr));
      gap: 10px;
      align-items: flex-end;
      padding: 0;
    }
    .availability-toolbar .amenity-toolbar-field > span,
    .availability-extra-bed-field span,
    .availability-destination > span {
      color: #334155;
      font-size: 11px;
      font-weight: 800;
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
      border-radius: 4px;
      background-color: #fff;
      color: #172033;
      font-size: 12px;
      font-weight: 700;
      box-shadow: inset 0 1px 2px rgba(15, 36, 55, 0.04);
    }
    .availability-toolbar .amenity-input:focus,
    .availability-toolbar .amenity-select:focus,
    .availability-extra-bed-field .amenity-input:focus {
      border-color: var(--availability-accent);
      box-shadow: 0 0 0 3px rgba(0, 120, 183, 0.13);
      outline: 0;
    }
    .availability-hotel-field {
      grid-column: span 2;
      padding-top: 2px;
    }
    .availability-hotel-field .amenity-select {
      height: 42px;
      background-color: #fff;
    }
    .availability-date-field,
    .availability-promo-field {
      grid-column: span 1;
    }
    .availability-filter-field {
      grid-column: span 2;
    }
    .availability-small-field {
      grid-column: span 1;
    }
    .availability-toolbar .toolbar-actions {
      grid-column: 5 / span 2;
      display: flex;
      justify-content: flex-end;
      gap: 10px;
    }
    .availability-toolbar .amenity-primary-button {
      min-width: 94px;
      height: 38px;
      padding: 0 20px;
      border: 1px solid var(--availability-accent);
      border-radius: 4px;
      background: var(--availability-accent);
      color: #fff;
      font-size: 12px;
      font-weight: 800;
      line-height: 36px;
      box-shadow: 0 6px 14px rgba(0, 120, 183, 0.18);
    }
    .availability-toolbar .amenity-primary-button:hover:not(:disabled) {
      border-color: var(--availability-accent-dark);
      background: var(--availability-accent-dark);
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
      border-radius: 6px;
    }
    .availability-alert p { margin: 0 0 4px; }
    .availability-info {
      margin: 12px 0;
      padding: 10px 12px;
      border: 1px solid #bfdbfe;
      background: #eff6ff;
      color: #1e3a8a;
      border-radius: 6px;
    }
    .availability-grid-shell {
      display: flex;
      min-height: 0;
      flex: 1 1 auto;
      flex-direction: column;
      margin-top: 16px;
      overflow: hidden;
      padding: 0 4px 6px;
      border: 1px solid #b8c0c5;
      border-radius: 3px;
      background: #fff;
      box-shadow: none;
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
    .table-wrap {
      min-height: 0;
      max-height: min(52vh, 520px) !important;
      flex: 1 1 auto;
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
    .availability-grid {
      width: 100%;
      min-width: 1444px !important;
      border-collapse: collapse;
      table-layout: fixed;
      background: #fff;
      color: #111;
      font-size: 11px;
    }
    .availability-grid th,
    .availability-grid td {
      white-space: nowrap;
    }
    .availability-grid thead th {
      position: static;
      height: 38px;
      padding: 0 10px;
      border-right: 1px solid #bfc3c6;
      border-bottom: 1px solid #bfc3c6;
      background: #f7f9fb;
      color: #111;
      font-weight: 700;
      text-align: left;
      vertical-align: middle;
      white-space: nowrap;
    }
    .availability-grid tbody tr {
      height: 34px;
      background: #fff;
    }
    .availability-grid tbody tr:nth-child(even) {
      background: #f3f3f3;
    }
    .availability-grid tbody tr:hover:not(.is-selected) {
      background: #eaf6fd;
    }
    .availability-grid tbody td {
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
    .availability-grid th.amount,
    .availability-grid td.amount {
      text-align: right;
    }
    .availability-grid thead th:nth-child(1),
    .availability-grid thead th:nth-child(2),
    .availability-grid tbody td:nth-child(1),
    .availability-grid tbody td:nth-child(2) {
      position: sticky;
      z-index: 3;
      background: inherit;
    }
    .availability-grid thead th:nth-child(1),
    .availability-grid tbody td:nth-child(1) {
      left: 0;
    }
    .availability-grid thead th:nth-child(2),
    .availability-grid tbody td:nth-child(2) {
      left: 180px;
      box-shadow: 1px 0 0 #aeb4b8;
    }
    .availability-grid thead th:nth-child(1),
    .availability-grid thead th:nth-child(2) {
      z-index: 5;
      background: #f7f7f7;
    }
    .availability-grid tr.is-selected,
    .availability-grid tr.is-selected td {
      background: #2d86b7;
      color: #fff;
    }
    .availability-cell-title {
      display: inline-block;
      color: inherit;
      font-size: 12px;
      font-weight: 700;
    }
    .availability-rate-pill {
      display: inline-flex;
      max-width: 100%;
      min-height: 24px;
      align-items: center;
      padding: 2px 8px;
      border: 1px solid #d7e1ea;
      background: #f8fbfd;
      color: #35506a;
      font-size: 11px;
      font-weight: 700;
      line-height: 1.15;
      white-space: normal;
    }
    .availability-room-count {
      display: inline-flex;
      min-width: 32px;
      min-height: 24px;
      align-items: center;
      justify-content: center;
      border: 1px solid #a9d7bf;
      background: #eefaf3;
      color: #116235;
      font-weight: 900;
      font-variant-numeric: tabular-nums;
    }
    .availability-total-amount {
      color: inherit;
      font-size: 12px;
      font-variant-numeric: tabular-nums;
    }
    .availability-grid tr.is-selected .availability-rate-pill,
    .availability-grid tr.is-selected .availability-room-count {
      border-color: rgba(255, 255, 255, 0.42);
      background: rgba(255, 255, 255, 0.14);
      color: #fff;
    }
    .availability-grid .amenity-row-action {
      min-height: 28px;
      border: 1px solid #b9d8e9;
      border-radius: 4px;
      background: #eaf6fb;
      color: #075f8e;
      font-weight: 800;
    }
    .availability-grid .amenity-row-action:hover:not(:disabled) {
      border-color: var(--availability-accent);
      background: #dff1fa;
    }
    .availability-policy {
      display: block;
      max-width: 280px;
      white-space: normal;
      color: #64748b;
      font-size: 12px;
    }
    .availability-grid tr.is-selected .availability-policy {
      color: #eef8ff;
    }
    .availability-quote-panel {
      display: grid;
      gap: 12px;
      margin-top: 18px;
      padding: 12px;
      border: 1px solid var(--availability-border);
      border-top: 2px solid var(--availability-warn);
      border-radius: 6px;
      background: #fff;
      box-shadow: 0 1px 2px rgba(18, 38, 63, 0.05);
    }
    .availability-quote-header {
      display: grid;
      grid-template-columns: minmax(240px, 1fr) 120px auto;
      gap: 12px;
      align-items: end;
      padding: 0 0 12px;
      border-bottom: 1px solid #e2ecef;
    }
    .availability-quote-header span,
    .availability-extra-bed-field span,
    .availability-quote-summary span,
    .availability-quote-policy-grid span {
      display: block;
      color: #64748b;
      font-size: 11px;
      font-weight: 800;
    }
    .availability-quote-header strong,
    .availability-quote-summary strong,
    .availability-quote-policy-grid strong {
      display: block;
      margin-top: 4px;
      color: #172033;
      font-size: 13px;
      line-height: 1.25;
    }
    .availability-requote-button {
      min-width: 110px;
      justify-self: end;
      height: 40px;
      border: 1px solid var(--availability-warn);
      border-radius: 4px;
      background: var(--availability-warn);
      color: #fff;
      font-weight: 800;
      box-shadow: 0 6px 14px rgba(217, 119, 6, 0.18);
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
      border: 1px solid #dbe5ec;
      border-radius: 6px;
      background: #f8fbfd;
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
      border: 1px solid #dbe5ec;
      border-radius: 6px;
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
      font-size: 12px;
      font-weight: 700;
    }
    .availability-quote-amounts strong {
      color: #172033;
      white-space: nowrap;
    }
    .availability-quote-amounts .availability-quote-total {
      background: var(--availability-accent);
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
    .availability-quote-grid {
      min-width: 900px;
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
      border-radius: 6px;
      background: #eef3f5;
    }
    .availability-destination-toggle label {
      position: relative;
      display: inline-flex;
      align-items: center;
      min-height: 34px;
      padding: 0 14px;
      border: 1px solid transparent;
      border-radius: 4px;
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
      color: var(--availability-accent);
      box-shadow: 0 4px 12px rgba(15, 36, 55, 0.1);
    }
    .availability-destination-toggle label:focus-within {
      box-shadow: 0 0 0 3px rgba(0, 120, 183, 0.14);
    }
    .availability-continue-button {
      min-width: 190px;
      height: 42px;
      border: 1px solid var(--availability-accent);
      border-radius: 4px;
      background: var(--availability-accent);
      color: #fff;
      font-weight: 800;
      box-shadow: 0 8px 18px rgba(0, 120, 183, 0.2);
    }
    .availability-continue-button:hover:not(:disabled) {
      border-color: var(--availability-accent-dark);
      background: var(--availability-accent-dark);
    }
    .availability-quote-table-scroll {
      overflow-x: auto;
      border: 1px solid #dbe5ec;
      border-radius: 6px;
    }
    .secondary { background: #fff; }
    @media (max-width: 1100px) {
      .availability-page-header {
        grid-template-columns: 1fr;
        align-items: start;
      }
      .availability-page-stats {
        justify-content: flex-start;
      }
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
      .scroll-button {
        width: 112px;
      }
    }
    @media (max-width: 680px) {
      .availability-page {
        padding: 10px 8px 22px;
      }
      .availability-page-header {
        display: grid;
        gap: 4px;
        padding: 10px;
      }
      .availability-page-header p {
        margin-top: 0;
        text-align: left;
      }
      .availability-page-stats {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
      .availability-page-stats span {
        justify-content: center;
      }
      .availability-control-panel,
      .availability-quote-panel {
        padding: 10px;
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
      .availability-grid-shell {
        padding: 0 2px 4px;
      }
      .scroll-columns {
        gap: 4px;
        padding: 0 3px;
      }
      .scroll-button {
        width: 44px;
        min-width: 44px;
        padding: 0;
      }
      .scroll-text {
        position: absolute;
        width: 1px;
        height: 1px;
        overflow: hidden;
        clip: rect(0 0 0 0);
        white-space: nowrap;
      }
      .worksheet-title {
        font-size: 13px;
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

  @ViewChild('availabilityTableWrap') private availabilityTableWrap?: ElementRef<HTMLElement>;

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
      this.router.navigate(['/admin/front-office/walk-in'], {
        queryParams: this.walkInQueryParams(this.selectedOption),
        state: {
          walkInReturnTarget: {
            route: '/admin/availability-search',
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

  scrollAvailabilityColumns(direction: 'left' | 'right') {
    const target = this.availabilityTableWrap?.nativeElement;
    if (!target) {
      return;
    }

    const distance = Math.max(320, Math.floor(target.clientWidth * 0.72));
    target.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
  }

  stayNights() {
    if (this.response?.nights != null) {
      return this.response.nights;
    }

    if (!this.request.checkInDate || !this.request.checkoutDate) {
      return 0;
    }

    const checkIn = new Date(`${this.request.checkInDate}T00:00:00`);
    const checkout = new Date(`${this.request.checkoutDate}T00:00:00`);
    const nights = Math.round((checkout.getTime() - checkIn.getTime()) / 86_400_000);
    return Number.isFinite(nights) && nights > 0 ? nights : 0;
  }

  guestCount() {
    return Number(this.request.adults || 0) + Number(this.request.children || 0);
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
