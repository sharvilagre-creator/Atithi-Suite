import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { BookingSearchQuery, Room } from '../../core/models/customer-hotel.model';
import { hasLiveRoomRate, type RoomType } from '../../core/models/room.model';
import { BookingSearchComponent } from '../../shared/components/booking-search/booking-search.component';
import { RoomCardComponent } from '../../shared/components/room-card/room-card.component';

@Component({
  selector: 'app-booking-search-page',
  standalone: true,
  imports: [BookingSearchComponent, RoomCardComponent],
  template: `
    <section class="bg-[#15110e] px-5 pb-16 pt-32 text-white sm:px-8 lg:px-10 lg:pt-40">
      <div class="mx-auto max-w-[1420px]">
        <p class="text-sm font-black uppercase text-[#ff8a2a]">Book Online</p>
        <h1 class="mt-3 max-w-4xl text-4xl font-black uppercase leading-tight sm:text-6xl">Search availability</h1>
        <p class="mt-4 max-w-2xl text-sm leading-7 text-white/70">Select destination, dates, guests, rooms, and promo code to find the right stay.</p>
      </div>
    </section>

    <section class="relative z-10 -mt-10 px-5 pb-20 sm:px-8 lg:px-10">
      <div class="mx-auto max-w-[1420px]">
        <app-booking-search [initialQuery]="query()" (search)="search($event)" />

        <div class="mt-10">
          <div class="mb-6 flex flex-wrap items-end justify-between gap-4">
            <div>
              <p class="text-sm font-black uppercase text-[#ff8a2a]">Available rooms</p>
              <h2 class="mt-2 text-3xl font-black uppercase text-[#1d1a17]">{{ query().destination }} stays</h2>
              <p class="mt-1 text-sm font-bold text-[#73685e]">{{ query().checkIn }} to {{ query().checkOut }} - {{ query().guests }} {{ guestLabel() }} - {{ query().rooms }} {{ roomLabel() }}</p>
            </div>
          </div>

          @if (loading()) {
            <div class="grid gap-6">
              @for (item of [1, 2, 3]; track item) {
                <div class="h-80 animate-pulse bg-[#efe7de]"></div>
              }
            </div>
          } @else {
            <div class="grid gap-6">
              @for (room of rooms(); track room.roomTypeId) {
                <app-room-card [room]="room" (viewDetails)="viewRoom($event)" (bookNow)="bookRoom($event)" />
              } @empty {
                <div class="border border-dashed border-[#d9cec2] bg-[#fbf8f4] p-12 text-center">
                  <h2 class="text-2xl font-black uppercase text-[#1d1a17]">No rooms found</h2>
                  <p class="mx-auto mt-3 max-w-xl text-sm leading-7 text-[#62574f]">Try Mumbai or Shirdi with fewer guests per room, or choose nearby dates.</p>
                </div>
              }
            </div>
          }
        </div>
      </div>
    </section>
  `,
})
export class BookingSearchPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly hotelService = inject(LuxuryHotelService);
  private readonly bookingDraft = inject(BookingDraftService);

  readonly query = signal<BookingSearchQuery>(this.hotelService.getDefaultSearch());
  readonly rooms = signal<Room[]>([]);
  readonly loading = signal(true);

  ngOnInit() {
    this.route.queryParamMap.subscribe(params => {
      const defaults = this.hotelService.getDefaultSearch();
      this.query.set({
        destination: params.get('destination') ?? defaults.destination,
        checkIn: params.get('checkIn') ?? defaults.checkIn,
        checkOut: params.get('checkOut') ?? defaults.checkOut,
        guests: Number(params.get('guests') ?? defaults.guests),
        rooms: Number(params.get('rooms') ?? defaults.rooms),
        promoCode: params.get('promoCode') ?? defaults.promoCode,
      });
      this.loadRooms();
    });
  }

  search(query: BookingSearchQuery) {
    this.router.navigate(['/booking-search'], { queryParams: query });
  }

  loadRooms() {
    this.loading.set(true);
    this.hotelService.searchRooms(this.query()).subscribe(items => {
      this.rooms.set(items);
      this.loading.set(false);
    });
  }

  viewRoom(roomType: RoomType) {
    this.router.navigate(['/accommodation', roomType.roomTypeId], { queryParams: this.query() });
  }

  bookRoom(roomType: RoomType) {
    if (!hasLiveRoomRate(roomType)) {
      this.router.navigate(['/booking-search'], { queryParams: this.query() });
      return;
    }

    this.bookingDraft.addRoomLine(this.hotelService.createDraft(roomType as Room, this.query()));
    this.router.navigate(['/bookings/new']);
  }

  guestLabel() {
    return this.query().guests === 1 ? 'guest' : 'guests';
  }

  roomLabel() {
    return this.query().rooms === 1 ? 'room' : 'rooms';
  }
}
