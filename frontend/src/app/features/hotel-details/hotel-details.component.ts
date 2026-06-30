import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, map, of, switchMap } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { SeoService } from '../../core/seo/seo.service';
import type { CustomerHotelDetail, CustomerRoomType, CustomerSearchQuery } from '../../core/models/customer-booking.model';
import type { CustomerAvailabilityOption, PublicHotelDetail, PublicReview, PublicRoomType } from '../../core/models/customer-api.model';
import type { BookingSearchQuery, Room } from '../../core/models/customer-hotel.model';
import { hasLiveRoomRate, type RoomType } from '../../core/models/room.model';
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
  private readonly customerApi = inject(CustomerBookingApiService);
  private readonly hotelService = inject(LuxuryHotelService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly seo = inject(SeoService);

  readonly hotel = signal<CustomerHotelDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly stayQuery = signal<CustomerSearchQuery>(defaultSearch());

  ngOnInit() {
    const defaults = defaultSearch();
    const params = this.route.snapshot.queryParamMap;
    const guests = Number(params.get('guests') ?? 0);
    const children = Number(params.get('children') ?? defaults.children);
    this.stayQuery.set({
      destination: params.get('destination') ?? params.get('city') ?? defaults.destination,
      checkIn: params.get('checkIn') ?? defaults.checkIn,
      checkOut: params.get('checkOut') ?? defaults.checkOut,
      adults: Number(params.get('adults') ?? (guests > 0 ? Math.max(1, guests - children) : defaults.adults)),
      children,
      rooms: Number(params.get('rooms') ?? defaults.rooms),
    });

    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.error.set('The requested hotel link is incomplete.');
      this.loading.set(false);
      return;
    }

    const hotelId = this.resolveHotelId(id);
    this.customerApi.getHotel(hotelId).pipe(
      switchMap(hotel => this.customerApi.searchAvailability({
        hotelId: hotel.hotelId,
        checkInDate: this.stayQuery().checkIn,
        checkoutDate: this.stayQuery().checkOut,
        adults: this.stayQuery().adults,
        children: this.stayQuery().children,
        rooms: this.stayQuery().rooms,
      }).pipe(
        map(availability => mapPublicHotel(hotel, this.stayQuery(), availability.options)),
        catchError(() => of(mapPublicHotel(hotel, this.stayQuery(), [])))
      ))
    ).subscribe({
      next: hotel => {
        this.applySeo(hotel);
        this.hotel.set(hotel);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('The hotel may no longer be available.');
        this.hotel.set(null);
        this.loading.set(false);
      },
    });
  }

  bookRoom(room: RoomType) {
    const hotel = this.hotel();
    const query = this.stayQuery();
    if (!hotel) return;
    const bookingQuery = toBookingSearchQuery(hotel, query);
    if (!hasLiveRoomRate(room)) {
      this.router.navigate(['/booking-search'], { queryParams: bookingQuery });
      return;
    }

    this.bookingDraft.addRoomLine(this.hotelService.createDraft(room as Room, bookingQuery));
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
    const url = `/hotels/${slug}--${hotel.hotelId}`;
    this.seo.apply({
      title,
      description,
      url,
      image: hotel.imageUrls[0],
      type: 'hotel',
      locale: hotel.languageCode?.replace('-', '_'),
      jsonLd: [
        this.seo.buildHotelJsonLd({
          name: hotel.name,
          description,
          url,
          imageUrls: hotel.imageUrls,
          priceRange: `INR ${Math.round(hotel.lowestPricePerNight)}+`,
          address: {
            streetAddress: [hotel.address.addressLine1, hotel.address.addressLine2].filter(Boolean).join(', '),
            addressLocality: hotel.address.city,
            addressRegion: hotel.address.state,
            postalCode: hotel.address.pinCode,
            addressCountry: hotel.address.country || 'IN',
          },
          aggregateRating: hotel.reviewCount > 0
            ? { ratingValue: hotel.reviewScore, reviewCount: hotel.reviewCount }
            : null,
        }),
        this.seo.buildBreadcrumbJsonLd([
          { name: 'Home', url: '/' },
          { name: 'Hotels', url: '/booking-search' },
          { name: hotel.name, url },
        ]),
      ],
    });
  }
}

function stableSlug(value: string) {
  return value
    .trim()
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '');
}

function mapPublicHotel(
  detail: PublicHotelDetail,
  query: CustomerSearchQuery,
  options: CustomerAvailabilityOption[]
): CustomerHotelDetail {
  const city = detail.city ?? detail.address?.city ?? '';
  const state = detail.state ?? detail.address?.state ?? '';
  const imageUrls = detail.imageUrls.length ? detail.imageUrls : ['/assets/hotel-placeholder.jpg'];
  const roomTypes = options.map(option => mapAvailabilityRoom(detail, query, option));
  const lowestOptionPrice = roomTypes.length
    ? Math.min(...roomTypes.map(room => room.basePricePerNight))
    : detail.lowestPricePerNight;

  return {
    hotelId: detail.hotelId,
    slug: detail.slug ?? stableSlug(detail.hotelName),
    languageCode: detail.languageCode,
    translationFallbackUsed: detail.translationFallbackUsed,
    seoTitle: detail.seoTitle,
    seoDescription: detail.seoDescription,
    name: detail.hotelName,
    description: detail.description ?? `${detail.hotelName} in ${city || 'India'}.`,
    starRating: starRating(detail.starRating),
    checkInTime: detail.checkInTime,
    checkOutTime: detail.checkOutTime,
    address: {
      addressLine1: detail.address?.addressLine1 ?? '',
      addressLine2: detail.address?.addressLine2 ?? undefined,
      city,
      state,
      pinCode: detail.address?.postalCode ?? '',
      country: detail.country ?? detail.address?.country ?? 'India',
    },
    amenities: detail.amenities,
    roomTypes,
    reviews: detail.reviewSummary?.recentReviews.map(mapReview) ?? [],
    isActive: true,
    ownerId: '',
    propertyType: 'Hotel',
    reviewScore: detail.reviewSummary?.averageRating ?? 0,
    reviewCount: detail.reviewSummary?.totalReviews ?? 0,
    popularityScore: 0,
    thumbnailUrl: imageUrls[0],
    imageUrls,
    lowestPricePerNight: lowestOptionPrice,
    city,
    state,
    shortDescription: detail.description ?? `${detail.hotelName} with live rates and availability.`,
    neighborhood: city,
    isAvailable: roomTypes.length > 0,
    freeCancellation: options.some(option => option.cancellationPolicy?.refundAllowed),
    payAtProperty: detail.payAtHotelAvailable,
    highlights: [
      detail.onlinePaymentAvailable ? 'Secure online payment' : 'Online booking',
      detail.payAtHotelAvailable ? 'Pay at hotel available' : 'Live rates',
      'Instant availability check',
    ],
    policies: detail.policies.length ? detail.policies : ['Government-issued ID is required at check-in.'],
    mapArea: [city, state].filter(Boolean).join(', ') || detail.hotelName,
    nearbyPlaces: [],
  };
}

function mapAvailabilityRoom(
  detail: PublicHotelDetail,
  query: CustomerSearchQuery,
  option: CustomerAvailabilityOption
): CustomerRoomType {
  const source = detail.roomTypes.find(room => room.roomTypeId === option.roomTypeId);
  const ratePlan = source?.ratePlans.find(plan => plan.ratePlanId === option.ratePlanId);
  const imageUrls = source?.imageUrls.length ? source.imageUrls : (detail.imageUrls.length ? detail.imageUrls : ['/assets/hotel-placeholder.jpg']);
  const features = source?.amenities.length ? source.amenities : detail.amenities;
  const basePricePerNight = nightlyRoomRate(option.roomCharges, option.nights, option.rooms);
  const policyLines = [
    option.cancellationPolicy?.summary ?? ratePlan?.cancellationPolicy?.summary,
    option.noShowPolicy?.summary,
  ].filter((line): line is string => Boolean(line));

  return {
    roomTypeId: option.roomTypeId,
    hotelId: option.hotelId,
    slug: source?.slug?.trim() || option.roomTypeId,
    languageCode: source?.languageCode,
    translationFallbackUsed: source?.translationFallbackUsed,
    seoTitle: source?.seoTitle ?? option.roomTypeName,
    seoDescription: source?.seoDescription ?? source?.description,
    name: option.roomTypeName,
    description: source?.description ?? `${option.roomTypeName} at ${detail.hotelName}.`,
    maxGuests: source?.maxOccupancy || source?.maxAdults || Math.max(1, query.adults + query.children),
    basePricePerNight,
    imageUrls,
    isActive: true,
    ratePlanId: option.ratePlanId,
    ratePlanName: option.ratePlanName,
    availabilityOptionId: option.optionId,
    quoteId: option.quoteId,
    roomCharges: option.roomCharges,
    tax: option.taxAmount,
    discount: option.discountAmount,
    totalAmount: option.grandTotalAmount,
    currencyCode: option.currencyCode,
    availableRooms: option.availableRooms,
    sizeSqFt: 320,
    bedType: 'Hotel-selected bedding',
    features,
    refundable: option.cancellationPolicy?.refundAllowed ?? ratePlan?.isRefundable ?? true,
    breakfastIncluded: features.some(feature => feature.toLowerCase().includes('breakfast')),
    hotelName: detail.hotelName,
    hotelLocation: [detail.city, detail.state].filter(Boolean).join(', '),
    hotelImageUrl: detail.imageUrls[0],
    longDescription: source?.description ?? `${option.roomTypeName} with live public booking rates.`,
    capacityLabel: `Up to ${source?.maxOccupancy || source?.maxAdults || Math.max(1, query.adults + query.children)} guests`,
    policies: policyLines.length ? policyLines : ['Cancellation rules are shown during booking.'],
    gallery: imageUrls,
    cancellationPolicySummary: option.cancellationPolicy?.summary,
    noShowPolicySummary: option.noShowPolicy?.summary,
  } as CustomerRoomType;
}

function mapReview(review: PublicReview) {
  return {
    reviewId: review.reviewId,
    bookingId: '',
    customerId: '',
    customerName: review.reviewerName,
    rating: starRating(review.rating),
    comment: review.comment ?? review.title ?? '',
    createdAt: review.submittedOnUtc,
  };
}

function toBookingSearchQuery(hotel: CustomerHotelDetail, query: CustomerSearchQuery): BookingSearchQuery {
  return {
    destination: query.destination || hotel.city,
    checkIn: query.checkIn,
    checkOut: query.checkOut,
    guests: Math.max(1, query.adults + query.children),
    rooms: Math.max(1, query.rooms),
    promoCode: '',
  };
}

function defaultSearch(): CustomerSearchQuery {
  return {
    destination: 'Mumbai',
    checkIn: toDateInput(addDays(new Date(), 7)),
    checkOut: toDateInput(addDays(new Date(), 10)),
    adults: 2,
    children: 0,
    rooms: 1,
  };
}

function nightlyRoomRate(roomCharges: number, nights: number, rooms: number) {
  return Math.round(Number(roomCharges || 0) / Math.max(1, nights) / Math.max(1, rooms));
}

function starRating(value?: number | null): 1 | 2 | 3 | 4 | 5 {
  const rounded = Math.round(Number(value || 0));
  if (rounded <= 1) return 1;
  if (rounded >= 5) return 5;
  return rounded as 1 | 2 | 3 | 4 | 5;
}

function addDays(date: Date, days: number) {
  const next = new Date(date);
  next.setDate(next.getDate() + days);
  return next;
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}
