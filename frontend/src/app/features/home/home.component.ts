import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { SeoService } from '../../core/seo/seo.service';
import type { BookingSearchQuery, DiningVenue, GalleryImage, Hotel, Review, Room, StoryFeature } from '../../core/models/customer-hotel.model';
import { hasLiveRoomRate, type RoomType } from '../../core/models/room.model';
import { BookingSearchComponent } from '../../shared/components/booking-search/booking-search.component';
import { DiningSectionComponent } from '../../shared/components/dining-section/dining-section.component';
import { GalleryGridComponent } from '../../shared/components/gallery-grid/gallery-grid.component';
import { HeroBannerComponent } from '../../shared/components/hero-banner/hero-banner.component';
import { RoomCardComponent } from '../../shared/components/room-card/room-card.component';
import { TestimonialCardComponent } from '../../shared/components/testimonial-card/testimonial-card.component';
import { WelcomeSectionComponent } from '../../shared/components/welcome-section/welcome-section.component';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [
    RouterLink,
    HeroBannerComponent,
    BookingSearchComponent,
    WelcomeSectionComponent,
    RoomCardComponent,
    DiningSectionComponent,
    GalleryGridComponent,
    TestimonialCardComponent,
  ],
  template: `
    @if (!hotel()) {
      <section class="grid min-h-screen place-items-center bg-[#090807] px-5 text-white">
        <div class="w-full max-w-3xl">
          <div class="h-8 w-44 animate-pulse bg-white/10"></div>
          <div class="mt-6 h-24 animate-pulse bg-white/10"></div>
          <div class="mt-6 h-5 w-3/4 animate-pulse bg-white/10"></div>
        </div>
      </section>
    } @else {
      <app-hero-banner [hotel]="hotel()!" [selectedLocation]="selectedLocation()" (selectedLocationChange)="selectedLocation.set($event)" />

      <section class="relative z-10 -mt-20 px-5 pb-14 sm:px-8 lg:px-10 2xl:-mt-20">
        <div class="mx-auto max-w-[1420px]">
          <app-booking-search [initialQuery]="defaultSearch" (search)="searchAvailability($event)" />
        </div>
      </section>

      <app-welcome-section [hotel]="hotel()!" />

      <section id="accommodation" class="bg-white py-20 text-[#1d1a17] sm:py-24">
        <div class="mx-auto max-w-[1420px] px-5 sm:px-8 lg:px-10">
          <div class="mb-10 flex flex-wrap items-end justify-between gap-5">
            <div class="max-w-3xl">
              <p class="text-sm font-black uppercase text-[#ff8a2a]">Accommodation</p>
              <h2 class="mt-3 text-4xl font-black uppercase leading-tight sm:text-6xl">Rooms shaped for sea-facing ease</h2>
            </div>
            <a routerLink="/accommodation" class="border border-[#1d1a17] px-5 py-3 text-sm font-black uppercase text-[#1d1a17] transition hover:bg-[#1d1a17] hover:text-white">All Rooms</a>
          </div>

          @if (loadingRooms()) {
            <div class="grid gap-6">
              @for (item of skeletons; track item) {
                <div class="h-80 animate-pulse bg-[#efe7de]"></div>
              }
            </div>
          } @else {
            <div class="grid gap-6">
              @for (room of featuredRooms(); track room.roomTypeId) {
                <app-room-card [room]="room" (viewDetails)="viewRoom($event)" (bookNow)="bookRoom($event)" />
              } @empty {
                <div class="border border-dashed border-[#d9cec2] bg-[#fbf8f4] p-10 text-center">
                  <p class="text-xl font-black">No rooms available right now.</p>
                  <p class="mt-2 text-sm text-[#62574f]">Please try another stay date.</p>
                </div>
              }
            </div>
          }
        </div>
      </section>

      <app-dining-section [venues]="diningVenues()" />

      <section class="bg-[#f7f3ee] py-20 text-[#1d1a17] sm:py-24">
        <div class="mx-auto max-w-[1420px] px-5 sm:px-8 lg:px-10">
          <div class="grid gap-6 lg:grid-cols-3">
            @for (feature of storyFeatures(); track feature.id) {
              <article [id]="feature.id" class="group overflow-hidden bg-white shadow-[0_18px_50px_rgba(32,22,16,.08)]">
                <div class="relative h-80 overflow-hidden">
                  <img [src]="feature.imageUrl" [alt]="feature.title" class="h-full w-full object-cover transition duration-500 group-hover:scale-105" />
                  <div class="absolute inset-0 bg-gradient-to-t from-black/72 to-transparent"></div>
                  <div class="absolute bottom-5 left-5 right-5 text-white">
                    <p class="text-sm font-black uppercase text-[#ff8a2a]">{{ feature.eyebrow }}</p>
                    <h3 class="mt-2 text-3xl font-black uppercase leading-tight">{{ feature.title }}</h3>
                  </div>
                </div>
                <div class="p-6">
                  <p class="text-sm leading-7 text-[#62574f]">{{ feature.description }}</p>
                  <a routerLink="/contact" class="mt-5 inline-flex text-sm font-black uppercase text-[#1d1a17] hover:text-[#ff8a2a]">{{ feature.routeLabel }}</a>
                </div>
              </article>
            }
          </div>
        </div>
      </section>

      <section id="promotions" class="bg-white py-20 text-[#1d1a17] sm:py-24">
        <div class="mx-auto grid max-w-[1420px] gap-8 px-5 sm:px-8 lg:grid-cols-[.85fr_1.15fr] lg:px-10">
          <div>
            <p class="text-sm font-black uppercase text-[#ff8a2a]">Promotions</p>
            <h2 class="mt-3 text-4xl font-black uppercase leading-tight sm:text-6xl">Beachside offers for longer stays</h2>
            <p class="mt-5 text-sm leading-7 text-[#62574f]">Use SUNSET10 for flexible leisure stays or WEDDING15 on eligible premium suite bookings.</p>
          </div>
          <div class="grid gap-5 sm:grid-cols-2">
            <article class="border border-[#eadfd4] bg-[#fbf8f4] p-6">
              <p class="text-xs font-black uppercase text-[#ff8a2a]">Stay offer</p>
              <h3 class="mt-3 text-2xl font-black uppercase">Sunset Saver</h3>
              <p class="mt-3 text-sm leading-7 text-[#62574f]">Save 10% on rooms and suites with advance booking dates.</p>
            </article>
            <article class="border border-[#eadfd4] bg-[#15110e] p-6 text-white">
              <p class="text-xs font-black uppercase text-[#ff8a2a]">Celebration offer</p>
              <h3 class="mt-3 text-2xl font-black uppercase">Wedding Suite</h3>
              <p class="mt-3 text-sm leading-7 text-white/70">Premium suite savings for wedding families and banquet guests.</p>
            </article>
          </div>
        </div>
      </section>

      <section class="bg-[#f7f3ee] py-20 text-[#1d1a17] sm:py-24">
        <div class="mx-auto max-w-[1420px] px-5 sm:px-8 lg:px-10">
          <div class="mb-10 flex flex-wrap items-end justify-between gap-5">
            <div>
              <p class="text-sm font-black uppercase text-[#ff8a2a]">Gallery</p>
              <h2 class="mt-3 text-4xl font-black uppercase leading-tight sm:text-6xl">A preview of the hotel</h2>
            </div>
            <a routerLink="/gallery" class="border border-[#1d1a17] px-5 py-3 text-sm font-black uppercase text-[#1d1a17] transition hover:bg-[#1d1a17] hover:text-white">Open Gallery</a>
          </div>
          <app-gallery-grid [images]="galleryImages()" [showFilters]="false" [limit]="6" />
        </div>
      </section>

      <section class="bg-white py-20 text-[#1d1a17] sm:py-24">
        <div class="mx-auto max-w-[1420px] px-5 sm:px-8 lg:px-10">
          <div class="mb-10 max-w-3xl">
            <p class="text-sm font-black uppercase text-[#ff8a2a]">Testimonials</p>
            <h2 class="mt-3 text-4xl font-black uppercase leading-tight sm:text-6xl">Guest stories with warm edges</h2>
          </div>
          <div class="grid gap-5 lg:grid-cols-3">
            @for (review of reviews(); track review.id) {
              <app-testimonial-card [review]="review" />
            }
          </div>
        </div>
      </section>

      <section class="grid bg-[#15110e] text-white lg:grid-cols-2">
        <article id="csr" class="min-h-80 p-8 sm:p-12 lg:p-16">
          <p class="text-sm font-black uppercase text-[#ff8a2a]">CSR</p>
          <h2 class="mt-4 text-3xl font-black uppercase sm:text-5xl">Responsible hospitality</h2>
          <p class="mt-5 max-w-xl text-sm leading-7 text-white/70">Community hiring, mindful operations, and local beach-care initiatives are part of the hotel story.</p>
        </article>
        <article id="blog" class="min-h-80 bg-[#ff8a2a] p-8 text-black sm:p-12 lg:p-16">
          <p class="text-sm font-black uppercase">Blog</p>
          <h2 class="mt-4 text-3xl font-black uppercase sm:text-5xl">Mumbai, meals, and monsoon stays</h2>
          <p class="mt-5 max-w-xl text-sm font-bold leading-7">Editorial space for hotel stories, wedding guides, chef notes, and Juhu weekend itineraries.</p>
        </article>
      </section>
    }
  `,
})
export class HomeComponent {
  private readonly hotelService = inject(LuxuryHotelService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly router = inject(Router);
  private readonly seo = inject(SeoService);

  readonly defaultSearch = this.hotelService.getDefaultSearch();
  readonly skeletons = [1, 2, 3];
  readonly hotel = signal<Hotel | null>(null);
  readonly selectedLocation = signal('Mumbai');
  readonly featuredRooms = signal<Room[]>([]);
  readonly diningVenues = signal<DiningVenue[]>([]);
  readonly storyFeatures = signal<StoryFeature[]>([]);
  readonly galleryImages = signal<GalleryImage[]>([]);
  readonly reviews = signal<Review[]>([]);
  readonly loadingRooms = signal(true);

  constructor() {
    this.hotelService.getHotel().subscribe(item => {
      this.hotel.set(item);
      this.selectedLocation.set(item.locations[0]);
      this.applySeo(item);
    });
    this.hotelService.getFeaturedRooms().subscribe(items => {
      this.featuredRooms.set(items);
      this.loadingRooms.set(false);
    });
    this.hotelService.getDiningVenues().subscribe(items => this.diningVenues.set(items));
    this.hotelService.getStoryFeatures().subscribe(items => this.storyFeatures.set(items));
    this.hotelService.getGallery().subscribe(items => this.galleryImages.set(items.filter(image => image.featured)));
    this.hotelService.getReviews().subscribe(items => this.reviews.set(items));
  }

  searchAvailability(query: BookingSearchQuery) {
    this.router.navigate(['/booking-search'], { queryParams: query });
  }

  viewRoom(roomType: RoomType) {
    this.router.navigate(['/accommodation', roomType.roomTypeId]);
  }

  bookRoom(roomType: RoomType) {
    if (!hasLiveRoomRate(roomType)) {
      this.searchAvailability(this.defaultSearch);
      return;
    }

    this.bookingDraft.set(this.hotelService.createDraft(roomType as Room, this.defaultSearch));
    this.router.navigate(['/bookings/new']);
  }

  private applySeo(hotel: Hotel) {
    this.seo.apply({
      title: `${hotel.name} - Hotel Booking in ${hotel.city}`,
      description: hotel.description || hotel.tagline,
      url: '/',
      image: hotel.heroImageUrl,
      jsonLd: [
        this.seo.buildWebsiteJsonLd('/'),
        this.seo.buildHotelJsonLd({
          name: hotel.name,
          description: hotel.description,
          url: '/',
          imageUrls: [hotel.heroImageUrl],
          telephone: hotel.phone,
          email: hotel.email,
          address: {
            streetAddress: hotel.address,
            addressLocality: hotel.city,
            addressCountry: 'IN',
          },
        }),
      ],
    });
  }
}
