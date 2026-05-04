import { Component, input, output } from '@angular/core';
import { InrCurrencyPipe } from '../../pipes/inr-currency.pipe';
import type { RoomType } from '../../../core/models/room.model';

@Component({
  selector: 'app-room-card',
  standalone: true,
  imports: [InrCurrencyPipe],
  template: `
    <div class="bg-white border border-gray-200 rounded-xl p-4 flex items-center justify-between gap-4">
      <div class="flex-1">
        <h4 class="font-semibold text-gray-800">{{ room().name }}</h4>
        <p class="text-gray-500 text-sm mt-1">{{ room().description }}</p>
        <p class="text-gray-400 text-xs mt-1">Up to {{ room().maxGuests }} guests</p>
      </div>
      <div class="text-right shrink-0">
        <p class="text-primary font-bold text-lg">{{ room().basePricePerNight | inrCurrency }}</p>
        <p class="text-gray-400 text-xs">per night</p>
        <button (click)="bookNow.emit(room())"
          class="mt-2 px-4 py-1.5 bg-accent text-white rounded-lg text-sm hover:bg-accent-dark transition-colors">
          Book Now
        </button>
      </div>
    </div>
  `,
})
export class RoomCardComponent {
  readonly room = input.required<RoomType>();
  readonly bookNow = output<RoomType>();
}
