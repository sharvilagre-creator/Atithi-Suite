import { Component, OnInit, inject, signal } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CustomerBookingMockService } from '../../core/services/customer-booking-mock.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import type { CustomerHotelDetail, CustomerRoomType, CustomerSearchQuery } from '../../core/models/customer-booking.model';
import type { RoomType } from '../../core/models/room.model';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import { ReviewCardComponent } from '../../shared/components/review-card/review-card.component';
import { RoomCardComponent } from '../../shared/components/room-card/room-card.component';
import { StarRatingComponent } from '../../shared/components/star-rating/star-rating.component';

@Component({
  selector: 'app-hotel-details',
  standalone: true,
  imports: [RouterLink, InrCurrencyPipe, ReviewCardComponent, RoomCardComponent, StarRatingComponent],
  template: `
    @if (loading()) {
      <div class="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <div class="h-[420px] animate-pulse rounded-3xl bg-slate-200"></div>
        <div class="mt-8 grid gap-4 lg:grid-cols-[1fr_360px]">
          <div class="h-72 animate-pulse rounded-2xl bg-slate-200"></div>
          <div class="h-72 animate-pulse rounded-2xl bg-slate-200"></div>
        </div>
      </div>
    } @else if (error()) {
      <section class="mx-auto max-w-3xl px-4 py-20 text-center">
        <h1 class="text-3xl font-black text-slate-950">Hotel not found</h1>
        <p class="mt-3 text-slate-600">{{ error() }}</p>
        <a routerLink="/hotels/search" class="mt-6 inline-flex rounded-lg bg-teal-600 px-5 py-3 text-sm font-bold text-white">Browse hotels</a>
      </section>
    } @else if (hotel()) {
      <section class="bg-white">
        <div class="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
          <div class="mb-5 flex flex-wrap items-start justify-between gap-4">
            <div>
              <p class="text-sm font-bold uppercase tracking-wide text-teal-700">{{ hotel()!.propertyType }}</p>
              <h1 class="mt-1 text-4xl font-black text-slate-950">{{ hotel()!.name }}</h1>
              <p class="mt-2 text-sm font-semibold text-slate-500">{{ hotel()!.address.addressLine1 }}, {{ hotel()!.address.city }}, {{ hotel()!.address.state }}</p>
            </div>
            <div class="rounded-2xl border border-slate-200 bg-slate-50 p-4 text-right">
              <div class="flex items-center justify-end gap-2">
                <app-star-rating [rating]="hotel()!.starRating" />
                <span class="rounded-lg bg-teal-600 px-2.5 py-1 text-sm font-black text-white">{{ hotel()!.reviewScore }}</span>
              </div>
              <p class="mt-2 text-xs font-semibold text-slate-500">{{ hotel()!.reviewCount }} verified reviews</p>
            </div>
          </div>

          <div class="grid gap-3 overflow-hidden rounded-3xl lg:grid-cols-[1.4fr_.8fr]">
            <img [src]="hotel()!.imageUrls[0]" [alt]="hotel()!.name" class="h-80 w-full object-cover lg:h-[460px]" />
            <div class="grid grid-cols-2 gap-3">
              @for (image of hotel()!.imageUrls.slice(1, 5); track image) {
                <img [src]="image" [alt]="hotel()!.name" class="h-40 w-full object-cover lg:h-full" />
              }
            </div>
          </div>
        </div>
      </section>

      <section class="bg-slate-50 py-10">
        <div class="mx-auto grid max-w-7xl gap-8 px-4 sm:px-6 lg:grid-cols-[1fr_360px] lg:px-8">
          <div class="grid gap-8">
            <article class="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
              <h2 class="text-2xl font-black text-slate-950">About this stay</h2>
              <p class="mt-4 leading-7 text-slate-600">{{ hotel()!.description }}</p>
              <div class="mt-6 grid gap-3 sm:grid-cols-3">
                @for (highlight of hotel()!.highlights; track highlight) {
                  <div class="rounded-xl bg-teal-50 p-4 text-sm font-bold text-teal-800">{{ highlight }}</div>
                }
              </div>
            </article>

            <article class="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
              <h2 class="text-2xl font-black text-slate-950">Amenities</h2>
              <div class="mt-5 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
                @for (amenity of hotel()!.amenities; track amenity) {
                  <div class="rounded-xl border border-slate-200 px-4 py-3 text-sm font-bold text-slate-700">{{ amenity }}</div>
                }
              </div>
            </article>

            <article id="rooms">
              <div class="mb-4 flex flex-wrap items-end justify-between gap-4">
                <div>
                  <p class="text-sm font-bold uppercase tracking-wide text-teal-700">Available room types</p>
                  <h2 class="mt-1 text-2xl font-black text-slate-950">Choose your room</h2>
                </div>
                <p class="text-sm font-semibold text-slate-500">Check-in {{ stayQuery().checkIn }} - Check-out {{ stayQuery().checkOut }}</p>
              </div>
              <div class="grid gap-4">
                @for (room of hotel()!.roomTypes; track room.roomTypeId) {
                  <app-room-card [room]="room" (bookNow)="bookRoom($event)" />
                } @empty {
                  <div class="rounded-2xl border border-dashed border-slate-300 bg-white p-10 text-center">
                    <p class="font-bold text-slate-900">No rooms available for these dates.</p>
                  </div>
                }
              </div>
            </article>

            <article class="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
              <h2 class="text-2xl font-black text-slate-950">Location</h2>
              <div class="mt-5 grid min-h-64 place-items-center rounded-2xl border border-dashed border-teal-300 bg-teal-50 p-6 text-center">
                <div>
                  <p class="text-lg font-black text-teal-900">{{ hotel()!.mapArea }}</p>
                  <p class="mt-2 text-sm text-teal-800">Map placeholder for embedded maps integration.</p>
                  <div class="mt-4 flex flex-wrap justify-center gap-2">
                    @for (place of hotel()!.nearbyPlaces; track place) {
                      <span class="rounded-full bg-white px-3 py-1 text-xs font-bold text-teal-800">{{ place }}</span>
                    }
                  </div>
                </div>
              </div>
            </article>

            <article>
              <h2 class="text-2xl font-black text-slate-950">Guest reviews</h2>
              <div class="mt-5 grid gap-4 md:grid-cols-2">
                @for (review of hotel()!.reviews; track review.reviewId) {
                  <app-review-card [review]="review" />
                }
              </div>
            </article>
          </div>

          <aside class="lg:sticky lg:top-24 lg:self-start">
            <div class="rounded-2xl border border-slate-200 bg-white p-5 shadow-xl shadow-slate-900/10">
              <p class="text-sm font-semibold text-slate-500">Rooms from</p>
              <p class="mt-1 text-3xl font-black text-slate-950">{{ hotel()!.lowestPricePerNight | inrCurrency }}</p>
              <p class="text-xs font-medium text-slate-500">per night before taxes</p>
              <div class="mt-5 grid gap-3 text-sm">
                <div class="flex justify-between">
                  <span class="text-slate-500">Check-in</span>
                  <span class="font-bold text-slate-900">{{ hotel()!.checkInTime }}</span>
                </div>
                <div class="flex justify-between">
                  <span class="text-slate-500">Check-out</span>
                  <span class="font-bold text-slate-900">{{ hotel()!.checkOutTime }}</span>
                </div>
              </div>
              <div class="mt-5 rounded-xl bg-slate-50 p-4 text-sm leading-6 text-slate-600">
                @for (policy of hotel()!.policies; track policy) {
                  <p>{{ policy }}</p>
                }
              </div>
              <a href="#rooms" class="mt-5 flex rounded-lg bg-teal-600 px-5 py-3 text-center text-sm font-bold text-white shadow-lg shadow-teal-700/20 transition hover:bg-teal-700">
                Select a room
              </a>
            </div>
          </aside>
        </div>
      </section>
    }
  `,
})
export class HotelDetailsComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly customerBooking = inject(CustomerBookingMockService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);

  readonly hotel = signal<CustomerHotelDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly stayQuery = signal<CustomerSearchQuery>(this.customerBooking.getDefaultSearch());

  ngOnInit() {
    const defaults = this.customerBooking.getDefaultSearch();
    const params = this.route.snapshot.queryParamMap;
    this.stayQuery.set({
      destination: params.get('destination') ?? params.get('city') ?? defaults.destination,
      checkIn: params.get('checkIn') ?? defaults.checkIn,
      checkOut: params.get('checkOut') ?? defaults.checkOut,
      adults: Number(params.get('adults') ?? defaults.adults),
      children: Number(params.get('children') ?? defaults.children),
      rooms: Number(params.get('rooms') ?? defaults.rooms),
    });

    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.error.set('The requested hotel link is incomplete.');
      this.loading.set(false);
      return;
    }

    this.customerBooking.getHotel(this.resolveHotelId(id)).subscribe(hotel => {
      if (!hotel) {
        this.error.set('The hotel may no longer be available.');
      } else {
        this.applySeo(hotel);
      }
      this.hotel.set(hotel);
      this.loading.set(false);
    });
  }

  bookRoom(room: RoomType) {
    const hotel = this.hotel();
    const query = this.stayQuery();
    if (!hotel) return;

    this.bookingDraft.set({
      hotelId: hotel.hotelId,
      hotelName: hotel.name,
      roomTypeId: room.roomTypeId,
      roomTypeName: room.name,
      checkIn: query.checkIn,
      checkOut: query.checkOut,
      guestCount: query.adults + query.children,
      rooms: query.rooms,
      children: query.children,
      basePricePerNight: room.basePricePerNight,
      hotelImageUrl: hotel.thumbnailUrl,
      roomImageUrl: room.imageUrls[0],
      location: `${hotel.neighborhood}, ${hotel.city}`,
      cancellationPolicySummary: hotel.policies[0],
    });
    this.router.navigate(['/bookings/new']);
  }

  private resolveHotelId(routeValue: string) {
    const value = decodeURIComponent(routeValue).trim();
    return value.match(/--([^/]+)$/)?.[1] ?? value;
  }

  private applySeo(hotel: CustomerHotelDetail) {
    const title = hotel.seoTitle?.trim() || hotel.name;
    const description = hotel.seoDescription?.trim() || hotel.shortDescription || hotel.description;
    const slug = hotel.slug?.trim() || stableSlug(hotel.name);
    this.title.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: title });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.meta.updateTag({ property: 'og:url', content: `/hotels/${slug}--${hotel.hotelId}` });
  }
}

function stableSlug(value: string) {
  return value
    .trim()
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '');
}
