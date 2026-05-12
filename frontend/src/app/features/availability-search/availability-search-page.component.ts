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
import { AvailabilitySearchService } from '../../core/services/availability-search.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';

@Component({
  selector: 'app-availability-search-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent],
  template: `
    <section class="availability-page">
      <header class="availability-page-header">
        <section>
          <h1>Availability Search</h1>
        </section>
        <p>Front office availability, rate, and room count lookup</p>
      </header>

      <section class="amenity-panel availability-panel">
        <section class="availability-control-panel" aria-label="Availability search filters">
          <header class="amenity-panel-toolbar availability-toolbar">
            <label class="amenity-toolbar-field availability-hotel-field">
              <span>Hotel <b>*</b></span>
              <select class="amenity-select" [(ngModel)]="request.hotelId" name="hotelId" (ngModelChange)="hotelChanged()">
                <option value="">Select Hotel</option>
                @for (hotel of hotels; track hotel.id) {
                  <option [value]="hotel.id">{{ hotel.name }}</option>
                }
              </select>
            </label>

            <label class="amenity-toolbar-field availability-date-field">
              <span>Check-in Date <b>*</b></span>
              <input class="amenity-input" type="date" [(ngModel)]="request.checkInDate" name="checkInDate" />
            </label>

            <label class="amenity-toolbar-field availability-date-field">
              <span>Checkout Date <b>*</b></span>
              <input class="amenity-input" type="date" [(ngModel)]="request.checkoutDate" name="checkoutDate" />
            </label>

            <label class="amenity-toolbar-field availability-small-field">
              <span>Adults <b>*</b></span>
              <input class="amenity-input" type="number" min="1" [(ngModel)]="request.adults" name="adults" />
            </label>

            <label class="amenity-toolbar-field availability-small-field">
              <span>Children</span>
              <input class="amenity-input" type="number" min="0" [(ngModel)]="request.children" name="children" />
            </label>

            <label class="amenity-toolbar-field availability-small-field">
              <span>Rooms <b>*</b></span>
              <input class="amenity-input" type="number" min="1" [(ngModel)]="request.rooms" name="rooms" />
            </label>

            <label class="amenity-toolbar-field availability-filter-field">
              <span>Room Type</span>
              <select class="amenity-select" [(ngModel)]="request.roomTypeId" name="roomTypeId">
                <option value="">All Room Types</option>
                @for (roomType of roomTypes; track roomType.id) {
                  <option [value]="roomType.id">{{ roomType.name }}</option>
                }
              </select>
            </label>

            <label class="amenity-toolbar-field availability-filter-field">
              <span>Rate Plan</span>
              <select class="amenity-select" [(ngModel)]="request.ratePlanId" name="ratePlanId">
                <option value="">All Rate Plans</option>
                @for (ratePlan of ratePlans; track ratePlan.id) {
                  <option [value]="ratePlan.id">{{ ratePlan.name }}</option>
                }
              </select>
            </label>

            <label class="amenity-toolbar-field availability-promo-field">
              <span>Promo Code</span>
              <input class="amenity-input" type="text" [(ngModel)]="request.promoCode" name="promoCode" />
            </label>

            <section class="toolbar-actions">
              <button class="amenity-primary-button" type="button" (click)="search()" [disabled]="loading">Search</button>
              <button class="amenity-primary-button secondary" type="button" (click)="clear()">Clear</button>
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
          <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
        } @else if (error) {
          <app-amenity-empty-state title="Unable to search availability" [message]="error" />
        } @else if (response && response.items.length === 0) {
          <app-amenity-empty-state title="No availability found" [message]="response.message" />
        } @else if (response) {
          <section class="amenity-table-wrap">
            <section class="amenity-table-scroll availability-table-scroll">
              <table class="amenity-grid room-setup-grid availability-grid">
                <thead>
                  <tr>
                    <th>Room Type</th>
                    <th>Rate Plan</th>
                    <th>Available Rooms</th>
                    <th>Base Rate</th>
                    <th>Tax</th>
                    <th>Discount</th>
                    <th>Total Amount</th>
                    <th>Cancellation Policy</th>
                    <th>Quote</th>
                  </tr>
                </thead>
                <tbody>
                  @for (item of response.items; track item.optionId) {
                    <tr>
                      <td>{{ item.roomTypeName }}</td>
                      <td>{{ item.ratePlanName }}</td>
                      <td>{{ item.availableRooms }}</td>
                      <td>{{ money(item.baseRate, item.currencyCode) }}</td>
                      <td>{{ money(item.tax, item.currencyCode) }}</td>
                      <td>{{ money(item.discount, item.currencyCode) }}</td>
                      <td>{{ money(item.totalAmount, item.currencyCode) }}</td>
                      <td>
                        <strong>{{ item.cancellationPolicy?.name || 'Policy unavailable' }}</strong>
                        <span class="availability-policy">{{ item.cancellationPolicy?.summary || '' }}</span>
                      </td>
                      <td>
                        <button class="amenity-row-action" type="button" (click)="select(item)">Quote</button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </section>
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
      padding: 24px 18px 28px;
      border: 1px solid #d0d0d0;
      background: #e0e0e0;
      color: #111827;
      font-family: Raleway, Arial, sans-serif;
    }
    .availability-page-header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 20px;
      min-height: 28px;
      padding: 0;
    }
    .availability-page-header h1 {
      margin: 0;
      color: #031c38;
      font-size: 21px;
      font-weight: 800;
      line-height: 1.15;
      text-transform: uppercase;
    }
    .availability-page-header p {
      margin: 6px 0 0;
      color: #606060;
      font-size: 13px;
      line-height: 1.35;
      text-align: right;
    }
    .availability-panel { display: block; }
    .availability-control-panel {
      padding: 16px 10px 14px;
      border: 1px solid #d0d0d0;
      background: #e0e0e0;
    }
    .availability-toolbar {
      grid-template-columns: repeat(6, minmax(112px, 1fr));
      gap: 10px 12px;
      align-items: flex-end;
      padding: 0;
    }
    .availability-hotel-field {
      grid-column: 1 / -1;
      padding-top: 2px;
    }
    .availability-hotel-field .amenity-select {
      height: 38px;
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
    }
    .availability-toolbar .amenity-primary-button {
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
    }
    .availability-toolbar .amenity-primary-button:hover:not(:disabled) {
      background: #0b3c70;
    }
    .availability-toolbar .amenity-primary-button:disabled {
      background: #8794a3;
      border-bottom-color: #b98422;
      opacity: 0.65;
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
    .availability-table-scroll { overflow-x: auto; }
    .availability-grid th, .availability-grid td { white-space: nowrap; }
    .availability-policy { display: block; max-width: 280px; white-space: normal; color: #64748b; font-size: 12px; }
    .secondary { background: #062c55; }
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
    }
  `],
})
export class AvailabilitySearchPageComponent implements OnInit {
  private readonly availabilityApi = inject(AvailabilitySearchService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly router = inject(Router);

  hotels: AvailabilityLookup[] = [];
  roomTypes: AvailabilityLookup[] = [];
  ratePlans: AvailabilityLookup[] = [];
  response: AvailabilitySearchResponse | null = null;
  loading = false;
  error = '';
  validationMessages: string[] = [];

  request: AvailabilitySearchRequest = this.emptyRequest();

  ngOnInit() {
    this.loadLookups();
  }

  search() {
    this.validationMessages = this.localValidation();
    this.error = '';
    this.response = null;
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
        this.error = this.validationMessages.length > 0 ? '' : err?.error?.message ?? 'Availability search failed.';
        this.loading = false;
      },
    });
  }

  clear() {
    this.request = this.emptyRequest();
    this.response = null;
    this.error = '';
    this.validationMessages = [];
    this.roomTypes = [];
    this.ratePlans = [];
  }

  hotelChanged() {
    this.request.roomTypeId = null;
    this.request.ratePlanId = null;
    this.loadLookups(this.request.hotelId);
  }

  select(item: AvailabilitySearchResult) {
    this.bookingDraft.setFromAvailability({
      ...item.selection,
      hotelName: this.selectedHotelName(item),
      roomTypeName: item.roomTypeName,
      ratePlanName: item.ratePlanName,
    });
    this.router.navigate(['/admin/front-office-booking-quote-price-calculation']);
  }

  money(value: number, currencyCode = 'INR') {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: currencyCode }).format(value ?? 0);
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
        this.error = 'Unable to load search lookups.';
      },
    });
  }

  private localValidation() {
    const messages: string[] = [];
    if (!this.request.hotelId) messages.push('Hotel is required.');
    if (!this.request.checkInDate) messages.push('Check-in date is required.');
    if (!this.request.checkoutDate) messages.push('Checkout date is required.');
    if (this.request.checkInDate && this.request.checkoutDate && this.request.checkoutDate <= this.request.checkInDate) {
      messages.push('Checkout date must be after check-in date.');
    }
    if (Number(this.request.adults) <= 0) messages.push('Adults must be greater than zero.');
    if (Number(this.request.children ?? 0) < 0) messages.push('Children cannot be negative.');
    if (Number(this.request.rooms) <= 0) messages.push('Rooms must be greater than zero.');
    return messages;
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
