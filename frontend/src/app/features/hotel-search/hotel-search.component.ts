import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CustomerBookingMockService } from '../../core/services/customer-booking-mock.service';
import type { CustomerHotelSummary, CustomerSearchQuery, HotelFilters, HotelSort } from '../../core/models/customer-booking.model';
import { FilterSidebarComponent } from '../../shared/components/filter-sidebar/filter-sidebar.component';
import { HotelCardComponent } from '../../shared/components/hotel-card/hotel-card.component';
import { SearchBarComponent } from '../../shared/components/search-bar/search-bar.component';
import { SortDropdownComponent } from '../../shared/components/sort-dropdown/sort-dropdown.component';

@Component({
  selector: 'app-hotel-search',
  standalone: true,
  imports: [FilterSidebarComponent, HotelCardComponent, SearchBarComponent, SortDropdownComponent, RouterLink],
  template: `
    <section class="border-b border-slate-200 bg-slate-50">
      <div class="mx-auto max-w-7xl px-4 py-6 sm:px-6 lg:px-8">
        <app-search-bar [compact]="true" [initialQuery]="query()" (search)="onSearch($event)" />
      </div>
    </section>

    <section class="bg-white py-8">
      <div class="mx-auto grid max-w-7xl gap-6 px-4 sm:px-6 lg:grid-cols-[300px_1fr] lg:px-8">
        <div class="lg:sticky lg:top-24 lg:self-start">
          <app-filter-sidebar
            [selected]="filters()"
            [minPrice]="filterBounds().min"
            [maxPrice]="filterBounds().max"
            [amenities]="amenities()"
            [propertyTypes]="propertyTypes()"
            (filtersChange)="onFiltersChange($event)"
          />
        </div>

        <div>
          <div class="mb-5 flex flex-wrap items-center justify-between gap-4">
            <div>
              <p class="text-sm font-bold uppercase tracking-wide text-teal-700">Search results</p>
              <h1 class="mt-1 text-3xl font-black text-slate-950">Hotels in {{ query().destination || 'India' }}</h1>
              <p class="mt-1 text-sm text-slate-500">
                {{ query().checkIn }} to {{ query().checkOut }} - {{ query().adults + query().children }} guests - {{ query().rooms }} room
              </p>
            </div>
            <app-sort-dropdown [value]="sort()" (sortChange)="onSortChange($event)" />
          </div>

          @if (loading()) {
            <div class="grid gap-5 sm:grid-cols-2 xl:grid-cols-3">
              @for (item of skeletons; track item) {
                <div class="h-96 animate-pulse rounded-2xl bg-slate-200"></div>
              }
            </div>
          } @else if (error()) {
            <div class="rounded-2xl border border-rose-200 bg-rose-50 p-10 text-center">
              <p class="text-lg font-bold text-rose-700">{{ error() }}</p>
              <button type="button" (click)="loadHotels()" class="mt-4 rounded-lg bg-rose-600 px-4 py-2 text-sm font-bold text-white">Try again</button>
            </div>
          } @else {
            <div class="mb-4 flex items-center justify-between rounded-2xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm">
              <span class="font-semibold text-slate-700">{{ hotels().length }} properties found</span>
              <span class="font-medium text-slate-500">Prices shown per night before selected add-ons</span>
            </div>

            <div class="grid gap-5 sm:grid-cols-2 xl:grid-cols-3">
              @for (hotel of hotels(); track hotel.hotelId) {
                <app-hotel-card [hotel]="hotel" [queryParams]="query()" />
              } @empty {
                <div class="col-span-full rounded-2xl border border-dashed border-slate-300 bg-slate-50 p-12 text-center">
                  <h2 class="text-2xl font-black text-slate-950">No matching hotels</h2>
                  <p class="mt-2 text-sm text-slate-600">Try clearing a filter or searching a nearby destination.</p>
                  <a routerLink="/" class="mt-5 inline-flex rounded-lg bg-teal-600 px-5 py-3 text-sm font-bold text-white">Start a new search</a>
                </div>
              }
            </div>
          }
        </div>
      </div>
    </section>
  `,
})
export class HotelSearchComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly customerBooking = inject(CustomerBookingMockService);

  readonly skeletons = [1, 2, 3, 4, 5, 6];
  readonly query = signal<CustomerSearchQuery>(this.customerBooking.getDefaultSearch());
  readonly filters = signal<HotelFilters>({
    minPrice: 2500,
    maxPrice: 18000,
    starRatings: [],
    amenities: [],
    propertyTypes: [],
  });
  readonly filterBounds = signal({ min: 2500, max: 18000 });
  readonly amenities = signal<string[]>([]);
  readonly propertyTypes = signal<string[]>([]);
  readonly sort = signal<HotelSort>('popularity');
  readonly hotels = signal<CustomerHotelSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit() {
    this.customerBooking.getFilterOptions().subscribe(options => {
      this.filterBounds.set(options.price);
      this.amenities.set(options.amenities);
      this.propertyTypes.set(options.propertyTypes);
    });

    this.route.queryParamMap.subscribe(params => {
      const defaults = this.customerBooking.getDefaultSearch();
      this.query.set({
        destination: params.get('destination') ?? params.get('city') ?? defaults.destination,
        checkIn: params.get('checkIn') ?? defaults.checkIn,
        checkOut: params.get('checkOut') ?? defaults.checkOut,
        adults: Number(params.get('adults') ?? defaults.adults),
        children: Number(params.get('children') ?? defaults.children),
        rooms: Number(params.get('rooms') ?? defaults.rooms),
      });
      this.loadHotels();
    });
  }

  onSearch(query: CustomerSearchQuery) {
    this.router.navigate(['/hotels/search'], { queryParams: query });
  }

  onFiltersChange(filters: HotelFilters) {
    this.filters.set(filters);
    this.loadHotels();
  }

  onSortChange(sort: HotelSort) {
    this.sort.set(sort);
    this.loadHotels();
  }

  loadHotels() {
    this.loading.set(true);
    this.error.set(null);
    this.customerBooking.searchHotels(this.query(), this.filters(), this.sort()).subscribe({
      next: result => {
        this.hotels.set(result.hotels);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('We could not load hotel results.');
        this.loading.set(false);
      },
    });
  }
}
