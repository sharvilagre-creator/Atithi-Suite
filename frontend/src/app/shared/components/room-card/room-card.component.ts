import { Component, computed, input, output } from '@angular/core';
import { InrCurrencyPipe } from '../../pipes/inr-currency.pipe';
import { hasLiveRoomRate, type RoomType } from '../../../core/models/room.model';

@Component({
  selector: 'app-room-card',
  standalone: true,
  imports: [InrCurrencyPipe],
  template: `
    <article class="group overflow-hidden border border-[#eadfd4] bg-white shadow-[0_20px_60px_rgba(32,22,16,.08)] transition duration-300 hover:-translate-y-1 hover:shadow-[0_26px_80px_rgba(32,22,16,.16)]">
      <div class="grid md:grid-cols-[minmax(240px,.9fr)_1.1fr_auto]">
        <div class="relative min-h-72 overflow-hidden">
          <img [src]="room().imageUrls[0]" [alt]="room().name" class="absolute inset-0 h-full w-full object-cover transition duration-500 group-hover:scale-105" />
          @if ((room().availableRooms ?? 0) > 0) {
            <span class="absolute left-4 top-4 bg-black/70 px-3 py-2 text-xs font-black uppercase text-white backdrop-blur">{{ room().availableRooms }} rooms left</span>
          }
        </div>

        <div class="grid content-center p-6">
          <p class="text-xs font-black uppercase text-[#ff8a2a]">{{ room().bedType || 'King bed' }}</p>
          <h3 class="mt-2 text-3xl font-black uppercase leading-tight text-[#1d1a17]">{{ room().name }}</h3>
          <p class="mt-3 text-sm leading-7 text-[#62574f]">{{ room().description }}</p>

          <div class="mt-5 grid gap-3 text-sm font-bold text-[#4b4038] sm:grid-cols-2">
            <span>{{ room().sizeSqFt || 300 }} sq. ft.</span>
            <span>Up to {{ room().maxGuests }} guests</span>
            @if (room().refundable) {
              <span class="text-green-700">Refundable rate</span>
            }
            @if (room().breakfastIncluded) {
              <span>Breakfast included</span>
            }
          </div>

          <div class="mt-5 flex flex-wrap gap-2">
            @for (feature of (room().features ?? []).slice(0, 5); track feature) {
              <span class="border border-[#eadfd4] bg-[#fbf8f4] px-3 py-1 text-xs font-bold text-[#62574f]">{{ feature }}</span>
            }
          </div>
        </div>

        <div class="grid gap-4 border-t border-[#eadfd4] p-6 md:min-w-56 md:border-l md:border-t-0 md:content-center">
          <div>
            <p class="text-xs font-black uppercase text-[#73685e]">From</p>
            <p class="mt-1 text-3xl font-black text-[#1d1a17]">{{ room().basePricePerNight | inrCurrency }}</p>
            <p class="text-xs font-bold text-[#73685e]">per night, taxes extra</p>
            @if (room().ratePlanName) {
              <p class="mt-3 text-xs font-black uppercase text-[#ff8a2a]">Rate plan: {{ room().ratePlanName }}</p>
            }
            @if (room().totalAmount) {
              <p class="mt-1 text-xs font-bold text-[#73685e]">{{ room().totalAmount | inrCurrency }} stay total</p>
            }
          </div>
          <button type="button" (click)="viewDetails.emit(room())" class="h-11 border border-[#1d1a17] px-4 text-sm font-black uppercase text-[#1d1a17] transition hover:bg-[#1d1a17] hover:text-white">
            View Details
          </button>
          <button type="button" (click)="bookNow.emit(room())" [class]="bookingButtonClass()">
            {{ canBook() ? 'Book Now' : 'Check Availability' }}
          </button>
        </div>
      </div>
    </article>
  `,
})
export class RoomCardComponent {
  readonly room = input.required<RoomType>();
  readonly viewDetails = output<RoomType>();
  readonly bookNow = output<RoomType>();
  readonly canBook = computed(() => hasLiveRoomRate(this.room()));
  readonly bookingButtonClass = computed(() => this.canBook()
    ? 'h-11 bg-[#ff8a2a] px-4 text-sm font-black uppercase text-black transition hover:bg-[#ffa051]'
    : 'h-11 border border-[#ff8a2a] bg-white px-4 text-sm font-black uppercase text-[#1d1a17] transition hover:bg-[#fff1e5]'
  );
}
