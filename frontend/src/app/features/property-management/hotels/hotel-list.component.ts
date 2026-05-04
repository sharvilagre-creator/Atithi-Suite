import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-hotel-list',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, AmenityPagerComponent],
  styleUrl: './hotel-list.component.css',
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar hotel-panel-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            #searchBox
            [(ngModel)]="search"
            placeholder="Search by Hotel Code / Hotel Name"
            (keyup.enter)="applyFilters(searchBox.value)"
          />
        </label>
        <label class="amenity-toolbar-field">
          <select [(ngModel)]="status" (change)="load()">
            <option value="">All Status</option>
            <option value="Draft">Draft</option>
            <option value="Active">Active</option>
            <option value="Inactive">Inactive</option>
            <option value="Suspended">Suspended</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button type="button" class="amenity-primary-button" (click)="applyFilters(searchBox.value)">Search</button>
          <a routerLink="add" class="amenity-primary-button">Add Hotel</a>
        </section>
      </header>

      @if (loading()) {
        <p class="legacy-empty-state">Loading hotels...</p>
      } @else if (error()) {
        <p class="legacy-error-state">{{ error() }}</p>
      } @else if (hotels().length === 0) {
        <p class="legacy-empty-state">No hotels found.</p>
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll hotel-table-scroll">
            <table class="amenity-grid hotel-property-grid">
              <thead>
                <tr>
                  <th scope="col" class="col-code">Hotel Code</th>
                  <th scope="col" class="col-name">Hotel Name</th>
                  <th scope="col" class="col-type">Property Type</th>
                  <th scope="col" class="col-star">Star Rating</th>
                  <th scope="col" class="col-city">City</th>
                  <th scope="col" class="col-phone">Primary Phone</th>
                  <th scope="col" class="col-email">Primary Email</th>
                  <th scope="col" class="col-currency">Default Currency</th>
                  <th scope="col" class="col-status">Status</th>
                  <th scope="col" class="col-default">Default Hotel</th>
                  <th scope="col" class="col-created">Created On</th>
                  <th scope="col" class="col-actions">Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (hotel of hotels(); track hotel.hotelId) {
                  <tr>
                    <td>{{ hotel.hotelCode }}</td>
                    <td>{{ hotel.hotelName }}</td>
                    <td>{{ hotel.propertyType || '-' }}</td>
                    <td>{{ hotel.starRating || '-' }}</td>
                    <td>{{ hotel.city || '-' }}</td>
                    <td>{{ hotel.primaryPhone || '-' }}</td>
                    <td>{{ hotel.primaryEmail || '-' }}</td>
                    <td>{{ hotel.defaultCurrencyCode }}</td>
                    <td>{{ hotel.status }}</td>
                    <td>{{ hotel.isDefaultHotel ? 'Yes' : 'No' }}</td>
                    <td>{{ hotel.createdOnUtc | date: 'dd-MMM-yyyy' }}</td>
                    <td class="amenity-actions">
                      <a class="amenity-row-action" [routerLink]="[hotel.hotelId, 'edit']">Edit</a>
                      <button class="amenity-row-action warn" type="button" (click)="toggleStatus(hotel)">
                        {{ hotel.status === 'Active' ? 'Inactivate' : 'Activate' }}
                      </button>
                      <button class="amenity-row-action" type="button" (click)="setDefault(hotel)">Set Default</button>
                      <button class="amenity-row-action warn" type="button" (click)="deleteHotel(hotel)">Delete</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="totalCount()"
            [pageIndex]="page - 1"
            [pageSize]="size"
            [pageSizeOptions]="[8, 20, 50, 100]"
            (page)="changePage($event)"
          />
        </section>
      }
    </section>
  `,
})
export class HotelListComponent {
  private readonly hotelsApi = inject(HotelPropertyService);

  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly totalCount = signal(0);
  readonly hasRows = computed(() => this.hotels().length > 0);

  search = '';
  status = '';
  page = 1;
  size = 8;

  constructor() {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set(null);
    this.hotelsApi
      .listHotels({ search: this.search, status: this.status, page: this.page, size: this.size })
      .subscribe({
        next: result => {
          this.hotels.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: () => {
          this.error.set('Could not load hotels.');
          this.loading.set(false);
        },
      });
  }

  applyFilters(search: string) {
    this.search = search.trim();
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.size = event.pageSize;
    this.load();
  }

  toggleStatus(hotel: HotelPropertyListItem) {
    const request =
      hotel.status === 'Active'
        ? this.hotelsApi.inactivateHotel(hotel.hotelId)
        : this.hotelsApi.activateHotel(hotel.hotelId);
    request.subscribe({ next: () => this.load(), error: () => this.error.set('Status update failed.') });
  }

  setDefault(hotel: HotelPropertyListItem) {
    this.hotelsApi.setDefaultHotel(hotel.hotelId).subscribe({
      next: () => this.load(),
      error: () => this.error.set('Default hotel update failed.'),
    });
  }

  deleteHotel(hotel: HotelPropertyListItem) {
    if (!window.confirm(`Delete ${hotel.hotelName}?`)) return;
    this.hotelsApi.deleteHotel(hotel.hotelId).subscribe({
      next: () => this.load(),
      error: () => this.error.set('Hotel delete failed.'),
    });
  }
}
