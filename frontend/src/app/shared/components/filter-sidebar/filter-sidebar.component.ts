import { Component, EventEmitter, Input, Output } from '@angular/core';
import type { HotelFilters } from '../../../core/models/customer-booking.model';

@Component({
  selector: 'app-filter-sidebar',
  standalone: true,
  template: `
    <aside class="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <div class="flex items-center justify-between">
        <h2 class="text-lg font-bold text-slate-950">Filters</h2>
        <button type="button" (click)="reset()" class="text-sm font-semibold text-teal-700 hover:text-teal-900">Reset</button>
      </div>

      <section class="mt-5 border-t border-slate-100 pt-5">
        <h3 class="text-sm font-bold text-slate-900">Price per night</h3>
        <div class="mt-3 grid grid-cols-2 gap-3">
          <label class="text-xs font-semibold text-slate-500">
            Min
            <input type="number" [value]="selected.minPrice" (input)="setPrice('minPrice', $event)" class="mt-1 h-10 w-full rounded-lg border border-slate-200 px-3 text-sm text-slate-900 outline-none focus:border-teal-600" />
          </label>
          <label class="text-xs font-semibold text-slate-500">
            Max
            <input type="number" [value]="selected.maxPrice" (input)="setPrice('maxPrice', $event)" class="mt-1 h-10 w-full rounded-lg border border-slate-200 px-3 text-sm text-slate-900 outline-none focus:border-teal-600" />
          </label>
        </div>
      </section>

      <section class="mt-5 border-t border-slate-100 pt-5">
        <h3 class="text-sm font-bold text-slate-900">Star rating</h3>
        <div class="mt-3 grid gap-2">
          @for (star of stars; track star) {
            <label class="flex items-center gap-2 text-sm text-slate-700">
              <input type="checkbox" [checked]="selected.starRatings.includes(star)" (change)="toggleStar(star)" class="h-4 w-4 rounded border-slate-300 accent-teal-600" />
              <span>{{ star }} star</span>
            </label>
          }
        </div>
      </section>

      <section class="mt-5 border-t border-slate-100 pt-5">
        <h3 class="text-sm font-bold text-slate-900">Amenities</h3>
        <div class="mt-3 grid gap-2">
          @for (amenity of amenities; track amenity) {
            <label class="flex items-center gap-2 text-sm text-slate-700">
              <input type="checkbox" [checked]="selected.amenities.includes(amenity)" (change)="toggleAmenity(amenity)" class="h-4 w-4 rounded border-slate-300 accent-teal-600" />
              <span>{{ amenity }}</span>
            </label>
          }
        </div>
      </section>

      <section class="mt-5 border-t border-slate-100 pt-5">
        <h3 class="text-sm font-bold text-slate-900">Property type</h3>
        <div class="mt-3 grid gap-2">
          @for (type of propertyTypes; track type) {
            <label class="flex items-center gap-2 text-sm text-slate-700">
              <input type="checkbox" [checked]="selected.propertyTypes.includes(type)" (change)="togglePropertyType(type)" class="h-4 w-4 rounded border-slate-300 accent-teal-600" />
              <span>{{ type }}</span>
            </label>
          }
        </div>
      </section>
    </aside>
  `,
})
export class FilterSidebarComponent {
  @Input({ required: true }) selected!: HotelFilters;
  @Input() minPrice = 2500;
  @Input() maxPrice = 18000;
  @Input() amenities: string[] = [];
  @Input() propertyTypes: string[] = [];
  @Output() filtersChange = new EventEmitter<HotelFilters>();

  readonly stars = [5, 4, 3, 2, 1];

  setPrice(key: 'minPrice' | 'maxPrice', event: Event) {
    const value = Number((event.target as HTMLInputElement).value);
    this.filtersChange.emit({ ...this.selected, [key]: value });
  }

  toggleStar(star: number) {
    this.filtersChange.emit({ ...this.selected, starRatings: toggle(this.selected.starRatings, star) });
  }

  toggleAmenity(amenity: string) {
    this.filtersChange.emit({ ...this.selected, amenities: toggle(this.selected.amenities, amenity) });
  }

  togglePropertyType(type: string) {
    this.filtersChange.emit({ ...this.selected, propertyTypes: toggle(this.selected.propertyTypes, type) });
  }

  reset() {
    this.filtersChange.emit({
      minPrice: this.minPrice,
      maxPrice: this.maxPrice,
      starRatings: [],
      amenities: [],
      propertyTypes: [],
    });
  }
}

function toggle<T>(items: T[], item: T) {
  return items.includes(item) ? items.filter(existing => existing !== item) : [...items, item];
}
