import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { SeoService } from '../../core/seo/seo.service';
import type { BookingSearchQuery, Room } from '../../core/models/customer-hotel.model';
import { hasLiveRoomRate } from '../../core/models/room.model';
import type { PublicReviewSummary } from '../../core/models/customer-api.model';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';

interface CalendarDay {
  date: string;
  label: string;
  available: boolean;
}

@Component({
  selector: 'app-room-details',
  standalone: true,
  imports: [RouterLink, InrCurrencyPipe],
  template: `
    @if (loading()) {
      <section class="px-5 pb-20 pt-32 sm:px-8 lg:px-10 lg:pt-40">
        <div class="mx-auto max-w-[1420px]">
          <div class="h-[520px] animate-pulse bg-[#efe7de]"></div>
          <div class="mt-8 grid gap-6 lg:grid-cols-[1fr_380px]">
            <div class="h-80 animate-pulse bg-[#efe7de]"></div>
            <div class="h-80 animate-pulse bg-[#efe7de]"></div>
          </div>
        </div>
      </section>
    } @else if (!room()) {
      <section class="grid min-h-screen place-items-center bg-[#f7f3ee] px-5 text-center">
        <div>
          <h1 class="text-3xl font-black uppercase text-[#1d1a17]">Room not found</h1>
          <a routerLink="/accommodation" class="mt-6 inline-flex bg-[#ff8a2a] px-6 py-3 text-sm font-black uppercase text-black">Back to accommodation</a>
        </div>
      </section>
    } @else {
      <section class="bg-[#15110e] px-5 pb-10 pt-32 text-white sm:px-8 lg:px-10 lg:pt-40">
        <div class="mx-auto max-w-[1420px]">
          <a routerLink="/accommodation" class="text-sm font-black uppercase text-[#ff8a2a]">Back to accommodation</a>
          <div class="mt-6 grid gap-8 lg:grid-cols-[1fr_380px] lg:items-end">
            <div>
              <p class="text-sm font-black uppercase text-[#ff8a2a]">{{ room()!.bedType }}</p>
              <h1 class="mt-3 text-4xl font-black uppercase leading-tight sm:text-6xl">{{ room()!.name }}</h1>
              <p class="mt-4 max-w-3xl text-sm leading-7 text-white/70">{{ room()!.longDescription }}</p>
            </div>
            <div class="border border-white/10 bg-white/[.06] p-5 backdrop-blur">
              <p class="text-xs font-black uppercase text-white/60">From</p>
              <p class="mt-1 text-4xl font-black">{{ room()!.basePricePerNight | inrCurrency }}</p>
              <p class="mt-1 text-xs font-bold text-white/60">per night, taxes extra</p>
              @if (room()!.ratePlanName) {
                <p class="mt-3 text-xs font-black uppercase text-[#ff8a2a]">Rate plan: {{ room()!.ratePlanName }}</p>
              }
              <button type="button" (click)="bookNow()" class="mt-5 h-12 w-full bg-[#ff8a2a] text-sm font-black uppercase text-black hover:bg-[#ffa051]">{{ canBook() ? 'Book Now' : 'Check Availability' }}</button>
            </div>
          </div>
        </div>
      </section>

      <section class="bg-white px-5 py-10 sm:px-8 lg:px-10">
        <div class="mx-auto grid max-w-[1420px] gap-4 lg:grid-cols-[1.3fr_.7fr]">
          <img [src]="selectedImage()" [alt]="room()!.name" class="h-[360px] w-full object-cover sm:h-[520px]" />
          <div class="grid grid-cols-3 gap-4 lg:grid-cols-1">
            @for (image of room()!.gallery; track image) {
              <button type="button" (click)="selectedImage.set(image)" class="overflow-hidden border-2" [class]="selectedImage() === image ? 'border-[#ff8a2a]' : 'border-transparent'">
                <img [src]="image" [alt]="room()!.name" class="h-28 w-full object-cover sm:h-40" />
              </button>
            }
          </div>
        </div>
      </section>

      <section class="bg-[#f7f3ee] px-5 py-20 text-[#1d1a17] sm:px-8 lg:px-10">
        <div class="mx-auto grid max-w-[1420px] gap-8 lg:grid-cols-[1fr_380px]">
          <div class="grid gap-8">
            <article class="bg-white p-7 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
              <h2 class="text-2xl font-black uppercase">Room description</h2>
              <p class="mt-4 text-sm leading-7 text-[#62574f]">{{ room()!.description }}</p>
              <div class="mt-6 grid gap-4 sm:grid-cols-3">
                <div class="border-l-2 border-[#ff8a2a] pl-4">
                  <p class="text-2xl font-black">{{ room()!.sizeSqFt }}</p>
                  <p class="text-xs font-bold uppercase text-[#73685e]">Sq. ft.</p>
                </div>
                <div class="border-l-2 border-[#ff8a2a] pl-4">
                  <p class="text-2xl font-black">{{ room()!.maxGuests }}</p>
                  <p class="text-xs font-bold uppercase text-[#73685e]">Guests</p>
                </div>
                <div class="border-l-2 border-[#ff8a2a] pl-4">
                  <p class="text-2xl font-black">{{ room()!.availableRooms }}</p>
                  <p class="text-xs font-bold uppercase text-[#73685e]">Rooms left</p>
                </div>
              </div>
            </article>

            <article class="bg-white p-7 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
              <h2 class="text-2xl font-black uppercase">Amenities</h2>
              <div class="mt-5 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
                @for (feature of room()!.features; track feature) {
                  <div class="border border-[#eadfd4] bg-[#fbf8f4] px-4 py-3 text-sm font-bold text-[#4b4038]">{{ feature }}</div>
                }
              </div>
            </article>

            <article class="bg-white p-7 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
              <h2 class="text-2xl font-black uppercase">Policies</h2>
              <div class="mt-5 grid gap-3">
                @for (policy of room()!.policies; track policy) {
                  <p class="border-l-2 border-[#ff8a2a] bg-[#fbf8f4] px-4 py-3 text-sm font-bold text-[#62574f]">{{ policy }}</p>
                }
              </div>
            </article>

            <article class="bg-white p-7 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
              <h2 class="text-2xl font-black uppercase">Guest reviews</h2>
              @if (reviewsLoading()) {
                <p class="mt-4 text-sm font-bold text-[#62574f]">Loading reviews...</p>
              } @else if (reviewSummary() && reviewSummary()!.totalReviews > 0) {
                <p class="mt-3 text-sm font-bold text-[#62574f]">{{ reviewSummary()!.averageRating }} / 5 from {{ reviewSummary()!.totalReviews }} reviews</p>
                <div class="mt-5 grid gap-3">
                  @for (review of reviewSummary()!.recentReviews; track review.reviewId) {
                    <div class="border border-[#eadfd4] bg-[#fbf8f4] p-4">
                      <p class="text-sm font-black text-[#1d1a17]">{{ review.title || 'Guest review' }}</p>
                      <p class="mt-1 text-xs font-bold uppercase text-[#73685e]">{{ review.reviewerName }} - {{ review.rating }} / 5</p>
                      @if (review.comment) {
                        <p class="mt-2 text-sm leading-6 text-[#62574f]">{{ review.comment }}</p>
                      }
                    </div>
                  }
                </div>
              } @else {
                <p class="mt-4 text-sm font-bold text-[#62574f]">No approved reviews yet.</p>
              }
            </article>

            <article class="bg-white p-7 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
              <h2 class="text-2xl font-black uppercase">Availability calendar</h2>
              <div class="mt-5 grid grid-cols-2 gap-3 sm:grid-cols-4 lg:grid-cols-7">
                @for (day of calendarDays(); track day.date) {
                  <div class="border p-3 text-center" [class]="day.available ? 'border-[#d9cec2] bg-[#fbf8f4]' : 'border-[#eadfd4] bg-[#f1ece6] text-[#9c9188]'">
                    <p class="text-xs font-bold uppercase">{{ day.label }}</p>
                    <p class="mt-2 text-sm font-black">{{ day.available ? 'Available' : 'Sold' }}</p>
                  </div>
                }
              </div>
            </article>
          </div>

          <aside class="h-fit bg-white p-6 shadow-[0_18px_50px_rgba(32,22,16,.12)] lg:sticky lg:top-28">
            <h2 class="text-xl font-black uppercase">Price summary</h2>
            <div class="mt-5 grid gap-3 text-sm">
              <div class="flex justify-between gap-4">
                <span class="text-[#73685e]">Dates</span>
                <span class="font-bold text-[#1d1a17]">{{ query().checkIn }} to {{ query().checkOut }}</span>
              </div>
              <div class="flex justify-between gap-4">
                <span class="text-[#73685e]">Guests</span>
                <span class="font-bold text-[#1d1a17]">{{ query().guests }} {{ guestLabel() }}, {{ query().rooms }} {{ roomLabel() }}</span>
              </div>
              @if (room()!.ratePlanName) {
                <div class="flex justify-between gap-4">
                  <span class="text-[#73685e]">Rate plan</span>
                  <span class="text-right font-bold text-[#1d1a17]">{{ room()!.ratePlanName }}</span>
                </div>
              }
              <div class="flex justify-between gap-4">
                <span class="text-[#73685e]">Room charges</span>
                <span class="font-bold text-[#1d1a17]">{{ price().baseAmount | inrCurrency }}</span>
              </div>
              <div class="flex justify-between gap-4">
                <span class="text-[#73685e]">Taxes and fee</span>
                <span class="font-bold text-[#1d1a17]">{{ price().taxAmount + price().serviceFee | inrCurrency }}</span>
              </div>
              <div class="border-t border-[#eadfd4] pt-3">
                <div class="flex justify-between gap-4 text-lg font-black">
                  <span>Total</span>
                  <span>{{ price().totalAmount | inrCurrency }}</span>
                </div>
              </div>
            </div>
            <button type="button" (click)="bookNow()" class="mt-6 h-12 w-full bg-[#ff8a2a] text-sm font-black uppercase text-black hover:bg-[#ffa051]">{{ canBook() ? 'Book Now' : 'Check Availability' }}</button>
          </aside>
        </div>
      </section>
    }
  `,
})
export class RoomDetailsComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly hotelService = inject(LuxuryHotelService);
  private readonly customerApi = inject(CustomerBookingApiService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly seo = inject(SeoService);

  readonly room = signal<Room | null>(null);
  readonly loading = signal(true);
  readonly selectedImage = signal('');
  readonly reviewSummary = signal<PublicReviewSummary | null>(null);
  readonly reviewsLoading = signal(false);
  readonly query = signal<BookingSearchQuery>(this.hotelService.getDefaultSearch());
  readonly calendarDays = signal<CalendarDay[]>(buildCalendarDays());
  readonly canBook = computed(() => hasLiveRoomRate(this.room()));
  readonly price = computed(() => {
    const room = this.room();
    if (!room) {
      return { baseAmount: 0, taxAmount: 0, serviceFee: 0, totalAmount: 0 };
    }

    return this.hotelService.calculatePrice(this.hotelService.createDraft(room, this.query()));
  });

  ngOnInit() {
    const defaults = this.hotelService.getDefaultSearch();
    const params = this.route.snapshot.queryParamMap;
    this.query.set({
      destination: params.get('destination') ?? defaults.destination,
      checkIn: params.get('checkIn') ?? defaults.checkIn,
      checkOut: params.get('checkOut') ?? defaults.checkOut,
      guests: Number(params.get('guests') ?? defaults.guests),
      rooms: Number(params.get('rooms') ?? defaults.rooms),
      promoCode: params.get('promoCode') ?? defaults.promoCode,
    });

    const id = this.route.snapshot.paramMap.get('roomId');
    if (!id) {
      this.loading.set(false);
      return;
    }

    this.hotelService.getRoom(id, this.query()).subscribe(room => {
      this.room.set(room);
      this.selectedImage.set(room?.imageUrls[0] ?? '');
      this.loading.set(false);
      if (room) {
        this.applySeo(room);
      }
      if (room?.hotelId) {
        this.loadReviews(room.hotelId);
      }
    });
  }

  bookNow() {
    const room = this.room();
    if (!room) return;
    if (!hasLiveRoomRate(room)) {
      this.router.navigate(['/booking-search'], { queryParams: this.query() });
      return;
    }

    this.bookingDraft.addRoomLine(this.hotelService.createDraft(room, this.query()));
    this.router.navigate(['/bookings/new']);
  }

  guestLabel() {
    return this.query().guests === 1 ? 'guest' : 'guests';
  }

  roomLabel() {
    return this.query().rooms === 1 ? 'room' : 'rooms';
  }

  private loadReviews(hotelId: string) {
    this.reviewsLoading.set(true);
    this.customerApi.getHotelReviews(hotelId).subscribe({
      next: summary => {
        this.reviewSummary.set(summary);
        this.reviewsLoading.set(false);
      },
      error: () => {
        this.reviewSummary.set(null);
        this.reviewsLoading.set(false);
      },
    });
  }

  private applySeo(room: Room) {
    const url = `/accommodation/${room.slug || room.roomTypeId}`;
    const title = room.seoTitle?.trim() || `${room.name} - Atithi Suite`;
    const description = room.seoDescription?.trim() || room.longDescription || room.description;

    this.seo.apply({
      title,
      description,
      url,
      image: room.imageUrls[0],
      type: 'product',
      locale: room.languageCode?.replace('-', '_'),
      jsonLd: [
        this.seo.buildRoomJsonLd({
          name: room.name,
          description,
          url,
          imageUrls: room.imageUrls,
          maxGuests: room.maxGuests,
          amenities: room.features,
          hotelName: room.hotelName,
          price: room.basePricePerNight,
          currency: room.currencyCode,
        }),
        this.seo.buildBreadcrumbJsonLd([
          { name: 'Home', url: '/' },
          { name: 'Accommodation', url: '/accommodation' },
          { name: room.name, url },
        ]),
      ],
    });
  }
}

function buildCalendarDays(): CalendarDay[] {
  return Array.from({ length: 14 }, (_, index) => {
    const date = addDays(new Date(), index + 1);
    return {
      date: toDateInput(date),
      label: date.toLocaleDateString('en-IN', { day: '2-digit', month: 'short' }),
      available: index % 6 !== 4,
    };
  });
}

function addDays(date: Date, days: number) {
  const next = new Date(date);
  next.setDate(next.getDate() + days);
  return next;
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}
