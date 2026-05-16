import { Component, input } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { StarRatingComponent } from '../star-rating/star-rating.component';
import { InrCurrencyPipe } from '../../pipes/inr-currency.pipe';
import type { HotelSummary } from '../../../core/models/hotel.model';

@Component({
  selector: 'app-hotel-card',
  standalone: true,
  imports: [RouterLink, StarRatingComponent, InrCurrencyPipe],
  template: `
    <a [routerLink]="['/hotels', hotel().hotelId]" [queryParams]="queryParams()"
      class="group block overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm transition duration-200 hover:-translate-y-1 hover:shadow-xl">
      <img [src]="hotel().thumbnailUrl || '/assets/hotel-placeholder.jpg'"
        [alt]="hotel().name"
        class="h-52 w-full object-cover transition duration-300 group-hover:scale-105" />
      <div class="p-5">
        <div class="mb-2 flex items-start justify-between gap-3">
          <div>
            <p class="text-xs font-bold uppercase tracking-wide text-teal-700">{{ hotel().propertyType || 'Hotel' }}</p>
            <h3 class="mt-1 text-lg font-bold leading-tight text-slate-950">{{ hotel().name }}</h3>
          </div>
          <span class="rounded-lg bg-teal-600 px-2.5 py-1 text-sm font-black text-white">{{ hotel().reviewScore || '4.5' }}</span>
        </div>
        <div class="mb-3 flex items-center gap-2">
          <app-star-rating [rating]="hotel().starRating" />
          <span class="text-xs font-medium text-slate-500">{{ hotel().reviewCount || 120 }} reviews</span>
        </div>
        <p class="text-sm font-medium text-slate-500">{{ hotel().neighborhood || hotel().city }}, {{ hotel().state }}</p>
        <p class="mt-3 line-clamp-2 min-h-10 text-sm leading-5 text-slate-600">{{ hotel().shortDescription || 'Comfortable rooms, trusted service, and clear pricing for your stay.' }}</p>
        <div class="mt-4 flex flex-wrap gap-2">
            @for (amenity of hotel().amenities.slice(0, 3); track amenity) {
              <span class="rounded-full bg-slate-100 px-2.5 py-1 text-xs font-semibold text-slate-600">{{ amenity }}</span>
            }
        </div>
        <div class="mt-5 flex items-end justify-between gap-4 border-t border-slate-100 pt-4">
          <div class="grid gap-1 text-xs font-semibold text-slate-500">
            @if (hotel().freeCancellation) {
              <span class="text-emerald-700">Free cancellation</span>
            }
            @if (hotel().payAtProperty) {
              <span>Pay at hotel</span>
            }
          </div>
          <div class="text-right">
            <span class="text-xl font-black text-slate-950">{{ hotel().lowestPricePerNight | inrCurrency }}</span>
            <span class="block text-xs font-medium text-slate-500">per night</span>
          </div>
        </div>
      </div>
    </a>
  `,
})
export class HotelCardComponent {
  readonly hotel = input.required<HotelSummary>();
  readonly queryParams = input<Params | null>(null);
}
