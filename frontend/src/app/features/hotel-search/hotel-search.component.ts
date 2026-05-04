import { Component, inject, signal, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { HotelCardComponent } from '../../shared/components/hotel-card/hotel-card.component';
import { HotelService } from '../../core/services/hotel.service';
import type { HotelSummary } from '../../core/models/hotel.model';

@Component({
  selector: 'app-hotel-search',
  standalone: true,
  imports: [HotelCardComponent, RouterLink],
  template: `
    <div class="max-w-6xl mx-auto px-4 py-8">
      <div class="mb-6">
        <h1 class="text-2xl font-bold text-gray-800">Hotels in {{ query().city || 'India' }}</h1>
        @if (query().checkIn && query().checkOut) {
          <p class="text-gray-500 text-sm mt-1">
            {{ query().checkIn }} – {{ query().checkOut }} · {{ query().guestCount }} guest(s)
          </p>
        }
      </div>

      @if (loading()) {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
          @for (i of [1,2,3,4,5,6]; track i) {
            <div class="h-72 bg-gray-200 animate-pulse rounded-xl"></div>
          }
        </div>
      } @else if (error()) {
        <div class="text-center py-16 text-red-500">
          <p>{{ error() }}</p>
          <a routerLink="/" class="text-primary hover:underline mt-2 inline-block">Go back home</a>
        </div>
      } @else {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
          @for (hotel of hotels(); track hotel.hotelId) {
            <app-hotel-card [hotel]="hotel" />
          } @empty {
            <div class="col-span-3 text-center py-16">
              <p class="text-gray-500 text-lg">No hotels found for your search.</p>
              <p class="text-gray-400 text-sm mt-1">Try adjusting your dates or destination.</p>
              <a routerLink="/" class="text-primary hover:underline mt-4 inline-block">Modify Search</a>
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class HotelSearchComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly hotelService = inject(HotelService);

  readonly hotels = signal<HotelSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly query = signal({ city: '', checkIn: '', checkOut: '', guestCount: 1 });

  ngOnInit() {
    const p = this.route.snapshot.queryParamMap;
    const q = {
      city: p.get('city') ?? '',
      checkIn: p.get('checkIn') ?? '',
      checkOut: p.get('checkOut') ?? '',
      guestCount: Number(p.get('guestCount') ?? 1),
    };
    this.query.set(q);

    if (q.city && q.checkIn && q.checkOut) {
      this.hotelService.searchHotels(q).subscribe({
        next: res => { this.hotels.set(res.hotels); this.loading.set(false); },
        error: () => { this.error.set('Failed to load results. Please try again.'); this.loading.set(false); },
      });
    } else {
      this.hotelService.listHotels().subscribe({
        next: res => { this.hotels.set(res.items); this.loading.set(false); },
        error: () => { this.error.set('Failed to load hotels.'); this.loading.set(false); },
      });
    }
  }
}
