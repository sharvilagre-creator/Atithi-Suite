import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { Room } from '../../core/models/customer-hotel.model';
import type { RoomType } from '../../core/models/room.model';
import { RoomCardComponent } from '../../shared/components/room-card/room-card.component';

@Component({
  selector: 'app-accommodation-page',
  standalone: true,
  imports: [RoomCardComponent],
  template: `
    <section class="relative overflow-hidden bg-[#15110e] px-5 pb-16 pt-32 text-white sm:px-8 lg:px-10 lg:pt-40">
      <img src="https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1800&q=82" alt="Luxury room" class="absolute inset-0 h-full w-full object-cover opacity-35" />
      <div class="absolute inset-0 bg-black/60"></div>
      <div class="relative mx-auto max-w-[1420px]">
        <p class="text-sm font-black uppercase text-[#ff8a2a]">Accommodation</p>
        <h1 class="mt-3 max-w-4xl text-4xl font-black uppercase leading-tight sm:text-6xl">Rooms and suites at Juhu Beach</h1>
        <p class="mt-4 max-w-2xl text-sm leading-7 text-white/70">Choose from elegant city comforts, premier rooms, ocean-view suites, and signature celebration stays.</p>
      </div>
    </section>

    <section class="bg-white px-5 py-20 sm:px-8 lg:px-10">
      <div class="mx-auto max-w-[1420px]">
        @if (loading()) {
          <div class="grid gap-6">
            @for (item of [1, 2, 3, 4]; track item) {
              <div class="h-80 animate-pulse bg-[#efe7de]"></div>
            }
          </div>
        } @else {
          <div class="grid gap-6">
            @for (room of rooms(); track room.roomTypeId) {
              <app-room-card [room]="room" (viewDetails)="viewRoom($event)" (bookNow)="bookRoom($event)" />
            } @empty {
              <div class="border border-dashed border-[#d9cec2] bg-[#fbf8f4] p-12 text-center">
                <h2 class="text-2xl font-black uppercase text-[#1d1a17]">No accommodation is available.</h2>
                <p class="mt-3 text-sm text-[#62574f]">Please check back soon.</p>
              </div>
            }
          </div>
        }
      </div>
    </section>
  `,
})
export class AccommodationPageComponent {
  private readonly hotelService = inject(LuxuryHotelService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly router = inject(Router);

  readonly rooms = signal<Room[]>([]);
  readonly loading = signal(true);

  constructor() {
    this.hotelService.getRooms().subscribe(items => {
      this.rooms.set(items);
      this.loading.set(false);
    });
  }

  viewRoom(roomType: RoomType) {
    this.router.navigate(['/accommodation', roomType.roomTypeId]);
  }

  bookRoom(roomType: RoomType) {
    this.bookingDraft.set(this.hotelService.createDraft(roomType as Room));
    this.router.navigate(['/bookings/new']);
  }
}
