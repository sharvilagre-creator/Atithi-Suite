import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { HotelCardComponent } from '../../shared/components/hotel-card/hotel-card.component';
import { HotelService } from '../../core/services/hotel.service';
import { signal } from '@angular/core';
import type { HotelSummary } from '../../core/models/hotel.model';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [ReactiveFormsModule, HotelCardComponent],
  template: `
    <div class="bg-primary text-white py-20 px-4 text-center">
      <h1 class="text-4xl font-bold mb-3">Find Your Perfect Stay</h1>
      <p class="text-lg text-blue-200 mb-8">Discover hotels across India</p>

      <form [formGroup]="searchForm" (ngSubmit)="search()"
        class="max-w-3xl mx-auto bg-white rounded-2xl p-4 shadow-xl flex flex-wrap gap-3 items-end">
        <div class="flex-1 min-w-[180px]">
          <label class="block text-xs text-gray-500 mb-1">Destination</label>
          <input formControlName="city" type="text" placeholder="City or hotel name"
            class="w-full border border-gray-200 rounded-lg px-3 py-2 text-gray-800 focus:outline-none focus:ring-2 focus:ring-primary text-sm" />
        </div>
        <div class="w-36">
          <label class="block text-xs text-gray-500 mb-1">Check-in</label>
          <input formControlName="checkIn" type="date"
            class="w-full border border-gray-200 rounded-lg px-3 py-2 text-gray-800 focus:outline-none focus:ring-2 focus:ring-primary text-sm" />
        </div>
        <div class="w-36">
          <label class="block text-xs text-gray-500 mb-1">Check-out</label>
          <input formControlName="checkOut" type="date"
            class="w-full border border-gray-200 rounded-lg px-3 py-2 text-gray-800 focus:outline-none focus:ring-2 focus:ring-primary text-sm" />
        </div>
        <div class="w-24">
          <label class="block text-xs text-gray-500 mb-1">Guests</label>
          <input formControlName="guestCount" type="number" min="1" max="20"
            class="w-full border border-gray-200 rounded-lg px-3 py-2 text-gray-800 focus:outline-none focus:ring-2 focus:ring-primary text-sm" />
        </div>
        <button type="submit"
          class="px-6 py-2 bg-primary text-white rounded-lg hover:bg-primary-dark transition-colors text-sm font-medium">
          Search
        </button>
      </form>
    </div>

    <div class="max-w-6xl mx-auto px-4 py-12">
      <h2 class="text-2xl font-semibold text-gray-800 mb-6">Featured Hotels</h2>
      @if (loading()) {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
          @for (i of [1,2,3,4,5,6]; track i) {
            <div class="h-72 bg-gray-200 animate-pulse rounded-xl"></div>
          }
        </div>
      } @else {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
          @for (hotel of hotels(); track hotel.hotelId) {
            <app-hotel-card [hotel]="hotel" />
          } @empty {
            <p class="col-span-3 text-center text-gray-500 py-12">No hotels available right now.</p>
          }
        </div>
      }
    </div>
  `,
})
export class HomeComponent {
  private readonly fb = inject(FormBuilder);
  private readonly hotelService = inject(HotelService);
  private readonly router = inject(Router);

  readonly hotels = signal<HotelSummary[]>([]);
  readonly loading = signal(true);

  readonly searchForm = this.fb.nonNullable.group({
    city: ['', Validators.required],
    checkIn: [''],
    checkOut: [''],
    guestCount: [1],
  });

  constructor() {
    this.hotelService.listHotels().subscribe({
      next: res => { this.hotels.set(res.items); this.loading.set(false); },
      error: () => this.loading.set(false),
    });
  }

  search() {
    if (this.searchForm.invalid) { this.searchForm.markAllAsTouched(); return; }
    const v = this.searchForm.getRawValue();
    this.router.navigate(['/hotels/search'], {
      queryParams: { city: v.city, checkIn: v.checkIn, checkOut: v.checkOut, guestCount: v.guestCount },
    });
  }
}
