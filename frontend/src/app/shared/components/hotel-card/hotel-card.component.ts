import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { StarRatingComponent } from '../star-rating/star-rating.component';
import { InrCurrencyPipe } from '../../pipes/inr-currency.pipe';
import type { HotelSummary } from '../../../core/models/hotel.model';

@Component({
  selector: 'app-hotel-card',
  standalone: true,
  imports: [RouterLink, StarRatingComponent, InrCurrencyPipe],
  template: `
    <a [routerLink]="['/hotels', hotel().hotelId]"
      class="block bg-white rounded-xl shadow hover:shadow-md transition-shadow overflow-hidden">
      <img [src]="hotel().thumbnailUrl || '/assets/hotel-placeholder.jpg'"
        [alt]="hotel().name"
        class="w-full h-48 object-cover" />
      <div class="p-4">
        <div class="flex items-start justify-between mb-1">
          <h3 class="font-semibold text-gray-800 text-lg leading-tight">{{ hotel().name }}</h3>
          <app-star-rating [rating]="hotel().starRating" />
        </div>
        <p class="text-gray-500 text-sm mb-3">{{ hotel().city }}, {{ hotel().state }}</p>
        <div class="flex items-center justify-between">
          <div class="flex flex-wrap gap-1">
            @for (amenity of hotel().amenities.slice(0, 3); track amenity) {
              <span class="bg-gray-100 text-gray-600 text-xs px-2 py-0.5 rounded-full">{{ amenity }}</span>
            }
          </div>
          <div class="text-right">
            <span class="text-primary font-bold">{{ hotel().lowestPricePerNight | inrCurrency }}</span>
            <span class="text-gray-400 text-xs">/night</span>
          </div>
        </div>
      </div>
    </a>
  `,
})
export class HotelCardComponent {
  readonly hotel = input.required<HotelSummary>();
}
