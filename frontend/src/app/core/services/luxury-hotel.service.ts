import { Injectable, inject } from '@angular/core';
import { catchError, delay, forkJoin, map, of, switchMap, throwError } from 'rxjs';
import type { BookingDraft, BookingDraftRoomLine } from '../models/booking.model';
import type {
  CustomerAvailabilityOption,
  CustomerBookingCreateRequest,
  CustomerBookingQuoteRequest,
  CustomerBookingDetail,
  CustomerBookingResponse,
  PublicHotelDetail,
  PublicHotelSummary,
  PublicRoomType,
} from '../models/customer-api.model';
import type {
  Amenity,
  Booking,
  BookingAddOn,
  BookingSearchQuery,
  DiningVenue,
  GalleryImage,
  Guest,
  Hotel,
  Review,
  Room,
  StoryFeature,
} from '../models/customer-hotel.model';
import { CustomerBookingApiService } from './customer-booking-api.service';

const today = new Date();
const defaultCheckIn = toDateInput(addDays(today, 7));
const defaultCheckOut = toDateInput(addDays(today, 10));

const hotel: Hotel = {
  id: 'sai-smruti-shirdi',
  name: 'Sai Smruti',
  shortName: 'Sai Smruti',
  location: 'New Pimpalwadi Road, Front of Bhaji Market, Shirdi 423109, Maharashtra, India',
  city: 'Mumbai',
  address: 'New Pimpalwadi Road, Front of Bhaji Market, Shirdi 423109, Maharashtra, India',
  phone: '+91 9850050336',
  email: 'reservations@saismruti.com',
  established: '2010',
  logoText: 'Sai Smruti',
  tagline: 'Small enough to listen, big enough to serve',
  heroImageUrl:
    'https://images.unsplash.com/photo-1566073771259-6a8506099945?auto=format&fit=crop&w=2400&q=88',
  description:
    'Located just 500 meters from the divine Shri Sai Baba Temple, Hotel Sai Smruti offers pilgrims a tranquil retreat blending modern comfort with spiritual convenience. Relax in thoughtfully designed rooms and enjoy nourishing 100% vegetarian dining. Renowned for our warm hospitality, we ensure your sacred journey is seamless, relaxing, and enriching.',
  locations: ['Shirdi'],
  amenities: [
    amenity('wifi', 'Wi-Fi', 'High-speed connectivity across rooms and public spaces.', 'WI'),
    amenity('pool', 'Pool', 'Sea-breeze pool deck with loungers and beverage service.', 'PO'),
    amenity('gym', 'Gym', 'Ocean-view fitness studio with cardio and strength zones.', 'GY'),
    amenity('restaurant', 'Restaurant', 'All-day coffee shop, Asian dining, and private meals.', 'FB'),
    amenity('spa', 'Spa', 'Organic therapies, rituals, and couple treatments.', 'SP'),
    amenity('parking', 'Parking', 'Valet parking and airport transfer coordination.', 'PA'),
  ],
};

const publicWebsiteHotelByDestination: Record<string, PublicHotelSummary> = {
  shirdi: {
    hotelId: 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
    hotelName: hotel.name,
    description: hotel.description,
    city: hotel.city,
    state: 'Maharashtra',
    country: 'India',
    currencyCode: 'INR',
    lowestPricePerNight: 1,
    imageUrls: [hotel.heroImageUrl],
    amenities: hotel.amenities.map(item => item.label),
    payAtHotelAvailable: true,
    onlinePaymentAvailable: true,
  },
};

const roomGallery = [
  'https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1300&q=82',
  'https://images.unsplash.com/photo-1590490359683-658d3d23f972?auto=format&fit=crop&w=1300&q=82',
  'https://images.unsplash.com/photo-1566665797739-1674de7a421a?auto=format&fit=crop&w=1300&q=82',
];

const rooms: Room[] = [
  room(
    'deluxe-room',
    'Deluxe Room',
    '260 sq. ft. city and garden-facing comfort designed for unhurried business and leisure stays.',
    2,
    1500,
    260,
    'King bed or twin beds',
    [
      'Rain shower',
      'Writing desk',
      'Premium linens',
      'Tea and coffee station',
      'City view',
    ],
    [
      'https://images.unsplash.com/photo-1590490359683-658d3d23f972?auto=format&fit=crop&w=1200&q=82',
      ...roomGallery,
    ],
    'A quiet room with warm timber notes, blackout drapes, a plush bed, and all-day comfort for guests who want a polished base close to the beach.'
  ),
  room(
    'premier-room',
    'Premier Room',
    'Elegant 330 sq. ft. rooms with upgraded lounge seating and partial sea or pool views.',
    3,
    1800,
    330,
    'King bed with day lounger',
    [
      'Partial sea view',
      'Lounge seating',
      'Mini bar',
      'Smart TV',
      'Breakfast included',
    ],
    [
      'https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1200&q=82',
      'https://images.unsplash.com/photo-1582719508461-905c673771fd?auto=format&fit=crop&w=1200&q=82',
      'https://images.unsplash.com/photo-1611892440504-42a792e24d32?auto=format&fit=crop&w=1200&q=82',
    ],
    'Designed for longer stays, the Premier Room adds a relaxed seating bay, richer finishes, and a brighter view across the hotel gardens and Arabian Sea horizon.'
  ),
  room(
    'ocean-view-suite',
    'Ocean View Suite',
    'A generous 580 sq. ft. suite with separate living area, balcony, and uninterrupted sea mood.',
    3,
    3000,
    580,
    'King bed and living room',
    [
      'Private balcony',
      'Ocean view',
      'Living area',
      'Bathtub',
      'Evening canapes',
    ],
    [
      'https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=1200&q=82',
      'https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=82',
      'https://images.unsplash.com/photo-1602002418082-a4443e081dd1?auto=format&fit=crop&w=1200&q=82',
    ],
    'The suite opens into a calm private living room before drawing you to the balcony, where Juhu evenings and ocean light do most of the talking.'
  ),
  room(
    'presidential-suite',
    'Presidential Suite',
    'A 920 sq. ft. signature suite with dining space, butler-style service cues, and premium privacy.',
    4,
    3200,
    920,
    'Master bedroom with dining lounge',
    [
      'Private dining',
      'Butler-style amenities',
      'Panoramic sea view',
      'Walk-in wardrobe',
      'Airport transfer',
    ],
    [
      'https://images.unsplash.com/photo-1578683010236-d716f9a3f461?auto=format&fit=crop&w=1200&q=82',
      'https://images.unsplash.com/photo-1591088398332-8a7791972843?auto=format&fit=crop&w=1200&q=82',
      'https://images.unsplash.com/photo-1598928506311-c55ded91a20c?auto=format&fit=crop&w=1200&q=82',
    ],
    'A celebration-ready suite with a dining lounge, expansive bedroom, and the most private version of the hotel experience.'
  ),
];

const diningVenues: DiningVenue[] = [
  {
    id: 'aqua',
    title: 'Aqua',
    subtitle: 'The 24-hour coffee shop',
    description:
      'A relaxed aquatic-themed restaurant for breakfast buffets, late-night comfort plates, coastal snacks, and conversations that stretch into the small hours.',
    imageUrl:
      'https://images.unsplash.com/photo-1552566626-52f8b828add9?auto=format&fit=crop&w=1200&q=82',
    hours: 'Open 24 hours',
  },
  {
    id: 'haaochi',
    title: 'Haaochi',
    subtitle: 'Modern Asian dining',
    description:
      'Sophisticated interiors, handcrafted dim sums, wok-led signatures, and private dining corners for family meals or quiet business dinners.',
    imageUrl:
      'https://images.unsplash.com/photo-1414235077428-338989a2e8c0?auto=format&fit=crop&w=1200&q=82',
    hours: '12:30 PM - 11:30 PM',
  },
];

const storyFeatures: StoryFeature[] = [
  {
    id: 'banquets',
    eyebrow: 'Banquets',
    title: 'Conferences by the sea',
    description:
      'Three professional meeting rooms, a dedicated board room, and attentive banquet teams for launches, conferences, and social evenings.',
    imageUrl:
      'https://images.unsplash.com/photo-1519167758481-83f550bb49b3?auto=format&fit=crop&w=1200&q=82',
    routeLabel: 'Plan an event',
  },
  {
    id: 'gym',
    eyebrow: 'Facilities',
    title: 'Ocean View Health Club',
    description:
      'Wake up to movement, sea light, and a pool deck made for a slow reset before the city begins.',
    imageUrl:
      'https://images.unsplash.com/photo-1571902943202-507ec2618e8f?auto=format&fit=crop&w=1200&q=82',
    routeLabel: 'Explore facilities',
  },
  {
    id: 'weddings',
    eyebrow: 'Plan a Wedding',
    title: 'Sunset vows and polished service',
    description:
      'Beachside ceremonies, intimate pheras, cocktail evenings, and banquet menus shaped for premium Indian celebrations.',
    imageUrl:
      'https://images.unsplash.com/photo-1519225421980-715cb0215aed?auto=format&fit=crop&w=1200&q=82',
    routeLabel: 'Start planning',
  },
];

const gallery: GalleryImage[] = [
  galleryImage('g1', 'Exterior', 'Arabian Sea Arrival', 'Luxury beachfront hotel exterior at dusk', hotel.heroImageUrl, true),
  galleryImage('g2', 'Rooms', 'Premier Room', 'Luxury premier hotel room with warm lighting', rooms[1].imageUrls[0], true),
  galleryImage('g3', 'Rooms', 'Ocean View Suite', 'Suite living room with sea-facing balcony', rooms[2].imageUrls[0], true),
  galleryImage('g4', 'Dining', 'Aqua Coffee Shop', 'Premium all-day restaurant', diningVenues[0].imageUrl, true),
  galleryImage('g5', 'Dining', 'Haaochi Dining', 'Modern Asian dining room', diningVenues[1].imageUrl),
  galleryImage('g6', 'Banquets', 'Conference Hall', 'Elegant banquet conference seating', storyFeatures[0].imageUrl),
  galleryImage('g7', 'Gym', 'Ocean View Gym', 'Luxury hotel fitness area', storyFeatures[1].imageUrl),
  galleryImage('g8', 'Wedding', 'Beach Wedding', 'Indian luxury wedding ceremony by the sea', storyFeatures[2].imageUrl, true),
  galleryImage(
    'g9',
    'Exterior',
    'Poolside Afternoons',
    'Hotel pool deck near the beach',
    'https://images.unsplash.com/photo-1540541338287-41700207dee6?auto=format&fit=crop&w=1200&q=82'
  ),
  galleryImage(
    'g10',
    'Banquets',
    'Private Celebrations',
    'Banquet table setup for celebration',
    'https://images.unsplash.com/photo-1464366400600-7168b8af9bc3?auto=format&fit=crop&w=1200&q=82'
  ),
];

const reviews: Review[] = [
  {
    id: 'r1',
    name: 'Ananya Rao',
    city: 'Shirdi',
    rating: 5,
    title: 'The sunset made the stay',
    comment:
      'The room felt calm, check-in was gracious, and dinner at Aqua after a beach walk was exactly the city escape we wanted.',
    stayDate: 'April 2026',
  },
  {
    id: 'r2',
    name: 'Vikram Shah',
    city: 'Ahmedabad',
    rating: 5,
    title: 'Polished and personal',
    comment:
      'Our small corporate offsite was handled with rare patience. Banquet service, food timing, and room allocations were all smooth.',
    stayDate: 'March 2026',
  },
  {
    id: 'r3',
    name: 'Naina Menon',
    city: 'Bengaluru',
    rating: 4,
    title: 'Classic Juhu hospitality',
    comment:
      'A warm beach hotel with old Bombay charm, excellent staff, and a booking flow that made the final price easy to understand.',
    stayDate: 'February 2026',
  },
];

const addOns: BookingAddOn[] = [
  {
    id: 'airport-transfer',
    title: 'Airport transfer',
    description: 'Private one-way sedan transfer from Mumbai airport.',
    price: 2200,
  },
  {
    id: 'spa-ritual',
    title: 'Bambuq spa ritual',
    description: '60-minute relaxing therapy for one guest.',
    price: 3800,
  },
  {
    id: 'candlelight-dinner',
    title: 'Candlelight dinner',
    description: 'Private chef-curated dinner setup for two.',
    price: 5200,
  },
];

const initialBookings: Booking[] = [];

@Injectable({ providedIn: 'root' })
export class LuxuryHotelService {
  private readonly customerApi = inject(CustomerBookingApiService);
  private readonly bookings = [...initialBookings];

  getDefaultSearch(): BookingSearchQuery {
    return {
      destination: 'Shirdi',
      checkIn: defaultCheckIn,
      checkOut: defaultCheckOut,
      guests: 2,
      rooms: 1,
      promoCode: '',
    };
  }

  getHotel() {
    return of(hotel).pipe(delay(180));
  }

  getRooms(query: BookingSearchQuery = this.getDefaultSearch()) {
    return this.loadAvailableApiRooms(query).pipe(
      switchMap(items => items.length ? of(items) : this.loadApiRooms(query)),
      switchMap(items => items.length ? of(items) : of(rooms).pipe(delay(260))),
      catchError(() => of(rooms).pipe(delay(260)))
    );
  }

  getFeaturedRooms() {
    return this.getRooms().pipe(map(items => items.slice(0, 3)));
  }

  searchRooms(query: BookingSearchQuery) {
    return this.loadAvailableApiRooms(query).pipe(
      switchMap(items => items.length ? of(items) : this.loadLocalSearchRooms(query)),
      catchError(() => this.loadLocalSearchRooms(query))
    );
  }

  getRoom(roomId: string, query: BookingSearchQuery = this.getDefaultSearch()) {
    return this.getRooms(query).pipe(
      map(items => items.find(roomType => roomType.roomTypeId === roomId || roomType.slug === roomId) ?? null),
      catchError(() => of(rooms.find(roomType => roomType.roomTypeId === roomId || roomType.slug === roomId) ?? null).pipe(delay(220)))
    );
  }

  getDiningVenues() {
    return of(diningVenues).pipe(delay(220));
  }

  getStoryFeatures() {
    return of(storyFeatures).pipe(delay(220));
  }

  getGallery(category?: GalleryImage['category'] | 'All') {
    const images = !category || category === 'All' ? gallery : gallery.filter(image => image.category === category);
    return of(images).pipe(delay(240));
  }

  getReviews() {
    return of(reviews).pipe(delay(220));
  }

  getAddOns() {
    return of(addOns).pipe(delay(180));
  }

  createDraft(roomType: Room, search: Partial<BookingSearchQuery> = {}): BookingDraft {
    const query = { ...this.getDefaultSearch(), ...search };
    const roomsCount = Math.max(1, Number(query.rooms || 1));
    const children = 0;
    const adults = Math.max(1, Number(query.guests || 1) - children);
    const line: BookingDraftRoomLine = {
      lineId: draftLineKey(roomType.roomTypeId, roomType.ratePlanId),
      roomTypeId: roomType.roomTypeId,
      roomTypeName: roomType.name,
      ratePlanId: roomType.ratePlanId,
      ratePlanName: roomType.ratePlanName,
      rooms: roomsCount,
      adults,
      children,
      extraBeds: 0,
      basePricePerNight: roomType.basePricePerNight,
      baseRate: roomType.baseRate,
      roomCharges: roomType.roomCharges,
      tax: roomType.tax,
      discount: roomType.discount,
      totalAmount: roomType.totalAmount,
      currencyCode: roomType.currencyCode,
      availabilityOptionId: roomType.availabilityOptionId,
      quoteId: roomType.quoteId,
      roomImageUrl: roomType.imageUrls[0],
      cancellationPolicySummary: roomType.cancellationPolicySummary ?? roomType.policies?.[0],
      noShowPolicySummary: roomType.noShowPolicySummary,
    };
    return {
      hotelId: roomType.hotelId || hotel.id,
      hotelName: roomType.hotelName ?? `${hotel.name}, ${hotel.city}`,
      roomTypeId: roomType.roomTypeId,
      roomTypeName: roomType.name,
      ratePlanId: roomType.ratePlanId,
      ratePlanName: roomType.ratePlanName,
      checkIn: query.checkIn,
      checkOut: query.checkOut,
      guestCount: query.guests,
      rooms: roomsCount,
      children,
      basePricePerNight: roomType.basePricePerNight,
      baseRate: roomType.baseRate,
      tax: roomType.tax,
      discount: roomType.discount,
      totalAmount: roomType.totalAmount,
      currencyCode: roomType.currencyCode,
      availabilityOptionId: roomType.availabilityOptionId,
      quoteId: roomType.quoteId,
      roomCharges: roomType.roomCharges,
      advanceRequiredAmount: roomType.advanceRequiredAmount,
      balanceAmount: roomType.balanceAmount,
      hotelImageUrl: roomType.hotelImageUrl ?? hotel.heroImageUrl,
      roomImageUrl: roomType.imageUrls[0],
      location: roomType.hotelLocation ?? hotel.location,
      promoCode: query.promoCode,
      cancellationPolicySummary: roomType.cancellationPolicySummary ?? roomType.policies?.[0],
      noShowPolicySummary: roomType.noShowPolicySummary,
      roomLines: [line],
    };
  }

  createBooking(
    draft: BookingDraft,
    guest: Guest,
    paymentMethod: string,
    selectedAddOns: BookingAddOn[],
    promoCode: string,
    termsAccepted = false
  ) {
    const roomLines = bookingDraftRoomLines(draft);
    return this.ensureLiveBookingRoomLines(draft, roomLines, promoCode).pipe(
      switchMap(({ hotelId, lines: liveRoomLines }) => {
        if (!liveRoomLines.length || !liveRoomLines.every(line => !!line.ratePlanId)) {
          return throwError(() => new Error('Selected room is missing a live rate plan. Please refresh availability and choose the room again.'));
        }

        const paymentOption: CustomerBookingCreateRequest['paymentOption'] = paymentMethod === 'Pay at hotel' ? 'PayAtHotel' : 'PayNow';
        const totals = bookingLineTotals(liveRoomLines);
        const firstLine = liveRoomLines[0];
        const request: CustomerBookingCreateRequest = {
          hotelId,
          roomTypeId: firstLine.roomTypeId,
          ratePlanId: firstLine.ratePlanId!,
          availabilityOptionId: liveRoomLines.length === 1 ? firstLine.availabilityOptionId : null,
          quoteToken: liveRoomLines.length === 1 ? firstLine.quoteId : draft.quoteId ?? null,
          checkInDate: draft.checkIn,
          checkoutDate: draft.checkOut,
          adults: totals.adults,
          children: totals.children,
          infants: 0,
          rooms: totals.rooms,
          extraBeds: totals.extraBeds,
          promoCode: promoCode || draft.promoCode || null,
          paymentOption,
          gatewayProviderCode: paymentOption === 'PayNow' ? 'RAZORPAY' : null,
          idempotencyKey: idempotencyKey(),
          termsAccepted,
          guest: {
            firstName: guest.firstName,
            lastName: guest.lastName,
            email: guest.email,
            mobileNumber: guest.phone,
          },
          roomLines: liveRoomLines.map((line, index) => ({
            lineNumber: index + 1,
            roomTypeId: line.roomTypeId,
            ratePlanId: line.ratePlanId!,
            rooms: line.rooms,
            numberOfRooms: line.rooms,
            adults: line.adults,
            children: line.children ?? 0,
            extraBeds: line.extraBeds ?? 0,
            availabilityOptionId: line.availabilityOptionId ?? null,
            quoteToken: line.quoteId ?? null,
          })),
          specialRequests: guest.specialRequests,
          sendEmail: true,
        };
        return this.customerApi.quote(toQuoteRequest(request)).pipe(
          switchMap(quote => {
            const quotedRequest = withFreshQuoteToken(request, quote.quoteId);
            return paymentOption === 'PayNow'
              ? this.customerApi.createOnlineBooking(quotedRequest)
              : this.customerApi.createBooking(quotedRequest);
          }),
          map(response => this.rememberBooking(mapApiBooking(response, draft, guest, paymentMethod, selectedAddOns)))
        );
      })
    );
  }

  getBooking(id: string) {
    const local = this.bookings.find(booking => booking.bookingId === id || booking.bookingReference === id);
    if (local) return of(local).pipe(delay(220));

    const remote = isGuid(id)
      ? this.customerApi.getBooking(id)
      : this.customerApi.getBookingByReference(id);

    return remote.pipe(
      map(response => this.rememberBooking(mapApiBookingDetail(response))),
      catchError(() => of(null).pipe(delay(220)))
    );
  }

  calculatePrice(draft: BookingDraft, selectedAddOns: BookingAddOn[] = [], promoCode = '') {
    const nights = nightsBetween(draft.checkIn, draft.checkOut);
    const roomLines = bookingDraftRoomLines(draft);
    const roomsCount = roomLines.reduce((sum, line) => sum + line.rooms, 0) || draft.rooms || 1;
    const baseAmount = draft.baseRate ?? roomLinesBaseAmount(roomLines, nights) ?? draft.basePricePerNight * nights * roomsCount;
    const addOnsTotal = selectedAddOns.reduce((sum, item) => sum + item.price, 0);
    const discountAmount = promoDiscount(promoCode || draft.promoCode || '', baseAmount);
    const taxableAmount = Math.max(0, baseAmount - discountAmount + addOnsTotal);
    const taxAmount = Math.round(taxableAmount * 0.18);
    const serviceFee = 900;
    const totalAmount = taxableAmount + taxAmount + serviceFee;

    return {
      nights,
      rooms: roomsCount,
      baseAmount,
      addOnsTotal,
      discountAmount,
      taxAmount,
      serviceFee,
      totalAmount,
    };
  }

  private ensureLiveBookingRoomLines(draft: BookingDraft, lines: BookingDraftRoomLine[], promoCode: string) {
    if (!lines.length) {
      return throwError(() => new Error('Select at least one room before confirming the booking.'));
    }

    if (lines.every(line => !!line.ratePlanId)) {
      return of({ hotelId: draft.hotelId, lines });
    }

    return this.resolveDraftHotelId(draft).pipe(
      switchMap(hotelId => forkJoin(lines.map(line =>
        line.ratePlanId
          ? of(line)
          : this.resolveLiveBookingRoomLine(hotelId, draft, line, promoCode)
      )).pipe(
        map(liveLines => ({ hotelId, lines: liveLines }))
      ))
    );
  }

  private resolveDraftHotelId(draft: BookingDraft) {
    if (draft.hotelId && draft.hotelId !== hotel.id) {
      return of(draft.hotelId);
    }

    return this.resolvePublicHotel({
      destination: draftDestination(draft),
      checkIn: draft.checkIn,
      checkOut: draft.checkOut,
      guests: Math.max(1, Number(draft.guestCount || 1)),
      rooms: Math.max(1, Number(draft.rooms || 1)),
      promoCode: draft.promoCode || '',
    }).pipe(
      switchMap(match => {
        const hotelId = match?.hotelId || draft.hotelId;
        return hotelId
          ? of(hotelId)
          : throwError(() => new Error('Unable to refresh live availability for the selected hotel.'));
      })
    );
  }

  private resolveLiveBookingRoomLine(hotelId: string, draft: BookingDraft, line: BookingDraftRoomLine, promoCode: string) {
    return this.customerApi.searchAvailability({
      hotelId,
      checkInDate: draft.checkIn,
      checkoutDate: draft.checkOut,
      adults: Math.max(1, Number(line.adults || 1)),
      children: Math.max(0, Number(line.children || 0)),
      rooms: Math.max(1, Number(line.rooms || 1)),
      roomTypeId: isGuid(line.roomTypeId) ? line.roomTypeId : null,
      promoCode: promoCode || draft.promoCode || null,
    }).pipe(
      map(response => {
        const option = response.options.find(item => roomOptionMatchesLine(item, line)) ?? response.options[0];
        if (!option?.ratePlanId) {
          throw new Error('Selected room is no longer available for these dates. Please refresh availability and choose the room again.');
        }

        return liveLineFromOption(line, option);
      }),
      catchError(error => throwError(() => error instanceof Error
        ? error
        : new Error('Selected room is no longer available for these dates. Please refresh availability and choose the room again.')))
    );
  }

  private loadApiRooms(query: BookingSearchQuery) {
    return this.customerApi.searchHotels({
      destination: query.destination,
      checkInDate: query.checkIn,
      checkoutDate: query.checkOut,
      adults: Math.max(1, query.guests),
      rooms: query.rooms,
      page: 1,
      pageSize: 1,
    }).pipe(
      switchMap(result => {
        const firstHotel = result.items[0];
        return firstHotel ? this.customerApi.getHotel(firstHotel.hotelId) : of(null);
      }),
      map(detail => detail ? detail.roomTypes.map(roomType => mapApiRoom(detail, roomType)) : [])
    );
  }

  private loadAvailableApiRooms(query: BookingSearchQuery) {
    return this.resolvePublicHotel(query).pipe(
      switchMap(firstHotel => {
        if (!firstHotel) return of([] as Room[]);
        return this.customerApi.searchAvailability({
          hotelId: firstHotel.hotelId,
          checkInDate: query.checkIn,
          checkoutDate: query.checkOut,
          adults: Math.max(1, query.guests),
          children: 0,
          rooms: Math.max(1, query.rooms),
          promoCode: query.promoCode || null,
        }).pipe(
          switchMap(response => {
            if (!response.options.length) return of([] as Room[]);
            return this.customerApi.getHotel(firstHotel.hotelId).pipe(
              catchError(() => of(localPublicHotelDetail(firstHotel))),
              map(detail => response.options.map(option => mapAvailabilityRoom(detail, option)))
            );
          })
        );
      })
    );
  }

  private resolvePublicHotel(query: BookingSearchQuery) {
    const localHotel = localPublicHotelForDestination(query.destination);
    return this.customerApi.searchHotels({
      destination: query.destination,
      checkInDate: query.checkIn,
      checkoutDate: query.checkOut,
      adults: Math.max(1, query.guests),
      rooms: Math.max(1, query.rooms),
      page: 1,
      pageSize: 1,
    }).pipe(
      map(result => result.items?.[0] ?? localHotel),
      catchError(() => of(localHotel))
    );
  }

  private loadLocalSearchRooms(query: BookingSearchQuery) {
    const destination = query.destination.trim().toLowerCase();
    const isKnownDestination = hotel.locations.some(location => location.toLowerCase() === destination);
    const guestsPerRoom = Math.ceil(query.guests / Math.max(1, query.rooms));
    const availableRooms = isKnownDestination
      ? rooms.filter(roomType => roomType.maxGuests >= guestsPerRoom)
      : [];

    return of(availableRooms);
  }

  private rememberBooking(booking: Booking) {
    const index = this.bookings.findIndex(item => item.bookingId === booking.bookingId || item.bookingReference === booking.bookingReference);
    if (index >= 0) {
      this.bookings.splice(index, 1, booking);
    } else {
      this.bookings.unshift(booking);
    }

    return booking;
  }
}

function mapApiRoom(detail: PublicHotelDetail, roomType: PublicRoomType): Room {
  const ratePlan = roomType.ratePlans[0];
  const imageUrls = roomType.imageUrls.length > 0 ? roomType.imageUrls : roomGallery;
  const cityState = [detail.city, detail.state].filter(Boolean).join(', ');
  return {
    roomTypeId: roomType.roomTypeId,
    hotelId: detail.hotelId,
    hotelName: detail.hotelName,
    hotelLocation: cityState || detail.city || hotel.location,
    hotelImageUrl: detail.imageUrls[0] ?? hotel.heroImageUrl,
    slug: roomType.slug?.trim() || roomType.roomTypeId,
    name: roomType.roomTypeName,
    description: roomType.description ?? `${roomType.roomTypeName} at ${detail.hotelName}`,
    languageCode: roomType.languageCode ?? detail.languageCode ?? 'en-IN',
    translationFallbackUsed: Boolean(roomType.translationFallbackUsed ?? detail.translationFallbackUsed),
    seoTitle: roomType.seoTitle ?? roomType.roomTypeName,
    seoDescription: roomType.seoDescription ?? roomType.description ?? detail.seoDescription,
    maxGuests: roomType.maxOccupancy || roomType.maxAdults || 2,
    basePricePerNight: roomType.baseRate,
    imageUrls,
    isActive: true,
    ratePlanId: ratePlan?.ratePlanId,
    ratePlanName: ratePlan?.ratePlanName,
    sizeSqFt: 320,
    bedType: 'Hotel-selected bedding',
    availableRooms: roomType.availableRooms,
    features: roomType.amenities,
    refundable: ratePlan?.isRefundable ?? true,
    breakfastIncluded: roomType.amenities.some(item => item.toLowerCase().includes('breakfast')),
    longDescription: roomType.description ?? `${roomType.roomTypeName} with customer-safe rates and booking policies.`,
    capacityLabel: `Up to ${roomType.maxOccupancy || roomType.maxAdults || 2} guests`,
    policies: [
      ratePlan?.cancellationPolicy?.summary || 'Cancellation rules are shown during booking.',
      ratePlan?.payAtHotelAllowed ? 'Pay at hotel available on this rate.' : 'Online payment may be required.',
      `Check-in from ${detail.checkInTime} and check-out by ${detail.checkOutTime}.`,
    ],
    gallery: imageUrls,
  };
}

function localPublicHotelForDestination(destination: string): PublicHotelSummary | null {
  return publicWebsiteHotelByDestination[normalizeKey(destination)] ?? null;
}

function localPublicHotelDetail(summary: PublicHotelSummary): PublicHotelDetail {
  return {
    ...summary,
    address: {
      addressLine1: hotel.address,
      city: summary.city,
      state: summary.state,
      country: summary.country,
      postalCode: '400049',
    },
    checkInTime: '14:00',
    checkOutTime: '11:00',
    roomTypes: [],
    policies: [
      'Pay at hotel available on eligible rates.',
      'Government-issued ID is required at check-in.',
    ],
  };
}

function mapAvailabilityRoom(detail: PublicHotelDetail, option: CustomerAvailabilityOption): Room {
  const sourceRoom = detail.roomTypes.find(roomType => roomType.roomTypeId === option.roomTypeId);
  const localRoom = rooms.find(roomType =>
    normalizeKey(roomType.roomTypeId) === normalizeKey(option.roomTypeId) ||
    normalizeKey(roomType.name) === normalizeKey(option.roomTypeName)
  );
  const baseRoom = sourceRoom
    ? mapApiRoom(detail, sourceRoom)
    : {
        ...(localRoom ?? rooms[0]),
        hotelId: option.hotelId,
        hotelName: detail.hotelName,
      };
  const basePricePerNight = nightlyRoomRate(option.roomCharges, option.nights, option.rooms) || baseRoom.basePricePerNight;
  const policyLines = [
    option.cancellationPolicy?.summary || baseRoom.policies[0],
    option.advanceRequiredAmount > 0
      ? `Advance required: ${option.currencyCode} ${option.advanceRequiredAmount}.`
      : 'No advance required before arrival.',
    option.noShowPolicy?.summary || baseRoom.policies[2],
  ].filter((line): line is string => Boolean(line));

  return {
    ...baseRoom,
    hotelId: option.hotelId,
    hotelName: detail.hotelName,
    roomTypeId: option.roomTypeId,
    slug: sourceRoom?.slug?.trim() || option.roomTypeId,
    name: option.roomTypeName || baseRoom.name,
    ratePlanId: option.ratePlanId,
    ratePlanName: option.ratePlanName,
    availabilityOptionId: option.optionId,
    quoteId: option.quoteId,
    availableRooms: option.availableRooms,
    basePricePerNight,
    baseRate: option.roomCharges,
    roomCharges: option.roomCharges,
    tax: option.taxAmount,
    discount: option.discountAmount,
    totalAmount: option.grandTotalAmount,
    currencyCode: option.currencyCode,
    advanceRequiredAmount: option.advanceRequiredAmount,
    balanceAmount: option.balanceAmount,
    cancellationPolicySummary: option.cancellationPolicy?.summary,
    noShowPolicySummary: option.noShowPolicy?.summary,
    refundable: option.cancellationPolicy?.refundAllowed ?? baseRoom.refundable,
    policies: policyLines,
  };
}

function mapApiBooking(
  response: CustomerBookingResponse,
  draft: BookingDraft,
  guest: Guest,
  paymentMethod: string,
  selectedAddOns: BookingAddOn[]
): Booking {
  const draftLines = bookingDraftRoomLines(draft);
  const total = response.grandTotalAmount ?? draft.totalAmount ?? 0;
  const bookingStatus = response.bookingStatus || (response.paymentSession ? 'PendingPayment' : 'Confirmed');
  return {
    bookingId: response.bookingId,
    bookingReference: response.bookingNumber,
    hotelName: draft.hotelName,
    roomId: draft.roomTypeId,
    roomName: response.roomTypeName || draft.roomTypeName,
    roomImageUrl: draft.roomImageUrl ?? '',
    checkIn: response.checkInDate ?? draft.checkIn,
    checkOut: response.checkoutDate ?? draft.checkOut,
    nights: draft.checkIn && draft.checkOut ? nightsBetween(draft.checkIn, draft.checkOut) : 1,
    guests: response.guests || draft.guestCount,
    rooms: response.rooms || draftLines.reduce((sum, line) => sum + line.rooms, 0) || draft.rooms || 1,
    roomLines: response.roomLines?.length ? response.roomLines.map((line, index) => ({
      lineId: draftLineKey(line.roomTypeId, line.ratePlanId ?? undefined, index),
      roomTypeId: line.roomTypeId,
      roomTypeName: line.roomTypeName,
      ratePlanId: line.ratePlanId ?? undefined,
      ratePlanName: line.ratePlanName ?? undefined,
      rooms: line.rooms,
      adults: line.adults,
      children: line.children,
      basePricePerNight: line.rooms > 0 && draft.checkIn && draft.checkOut
        ? Math.round(line.lineTotalAmount / Math.max(1, nightsBetween(draft.checkIn, draft.checkOut)) / line.rooms)
        : draft.basePricePerNight,
      totalAmount: line.lineTotalAmount,
    })) : draftLines,
    guest,
    addOns: selectedAddOns,
    paymentMethod,
    baseAmount: draft.roomCharges ?? draft.basePricePerNight,
    discountAmount: draft.discount ?? 0,
    taxAmount: draft.tax ?? 0,
    serviceFee: 0,
    totalAmount: total,
    status: mapBookingStatus(bookingStatus),
    bookingStatus,
    paymentStatus: response.paymentStatus,
    holdExpiresOnUtc: response.paymentSession?.expiresOnUtc ?? null,
    paymentSession: response.paymentSession ?? null,
    createdAt: toDateInput(new Date()),
  };
}

function mapApiBookingDetail(response: CustomerBookingDetail): Booking {
  const room = response.roomLines[0];
  const guest = splitGuestName(response.guestName);
  const roomLines = response.roomLines.map((line, index) => ({
    lineId: draftLineKey(line.roomTypeId, line.ratePlanId ?? undefined, index),
    roomTypeId: line.roomTypeId,
    roomTypeName: line.roomTypeName,
    ratePlanId: line.ratePlanId ?? undefined,
    ratePlanName: line.ratePlanName ?? undefined,
    rooms: line.rooms,
    adults: line.adults,
    children: line.children,
    basePricePerNight: line.rooms > 0 && response.nights > 0 ? Math.round(line.lineTotalAmount / response.nights / line.rooms) : 0,
    totalAmount: line.lineTotalAmount,
  }));
  return {
    bookingId: response.bookingId,
    bookingReference: response.bookingNumber,
    hotelName: response.hotelName,
    roomId: response.roomTypeId ?? room?.roomTypeId ?? '',
    roomName: response.roomTypeName || room?.roomTypeName || 'Room',
    roomImageUrl: response.heroImageUrl ?? hotel.heroImageUrl,
    checkIn: response.checkInDate,
    checkOut: response.checkoutDate,
    nights: response.nights || nightsBetween(response.checkInDate, response.checkoutDate),
    guests: response.guests,
    rooms: response.rooms,
    roomLines,
    guest: {
      firstName: guest.firstName,
      lastName: guest.lastName,
      email: response.guestEmail ?? '',
      phone: response.guestMobileNumber ?? '',
      specialRequests: response.specialRequests ?? undefined,
    },
    addOns: [],
    paymentMethod: response.paymentStatus === 'Paid' ? 'Online payment' : 'Online payment pending',
    baseAmount: response.grandTotalAmount,
    discountAmount: 0,
    taxAmount: 0,
    serviceFee: 0,
    totalAmount: response.grandTotalAmount,
    status: mapBookingStatus(response.bookingStatus),
    bookingStatus: response.bookingStatus,
    paymentStatus: response.paymentStatus,
    holdExpiresOnUtc: null,
    paymentSession: null,
    createdAt: toDateInput(new Date()),
  };
}

function bookingDraftRoomLines(draft: BookingDraft): BookingDraftRoomLine[] {
  if (draft.roomLines?.length) {
    return draft.roomLines.map((line, index) => ({
      ...line,
      lineId: line.lineId || draftLineKey(line.roomTypeId, line.ratePlanId, index),
      rooms: Math.max(1, Number(line.rooms || 1)),
      adults: Math.max(1, Number(line.adults || 1)),
      children: Math.max(0, Number(line.children || 0)),
      extraBeds: Math.max(0, Number(line.extraBeds || 0)),
      basePricePerNight: Number(line.basePricePerNight || draft.basePricePerNight || 0),
    }));
  }

  const children = Math.max(0, Number(draft.children || 0));
  return [{
    lineId: draftLineKey(draft.roomTypeId, draft.ratePlanId),
    roomTypeId: draft.roomTypeId,
    roomTypeName: draft.roomTypeName,
    ratePlanId: draft.ratePlanId,
    ratePlanName: draft.ratePlanName,
    rooms: Math.max(1, Number(draft.rooms || 1)),
    adults: Math.max(1, Number(draft.guestCount || 1) - children),
    children,
    extraBeds: Math.max(0, Number(draft.extraBeds || 0)),
    basePricePerNight: draft.basePricePerNight,
    baseRate: draft.baseRate,
    roomCharges: draft.roomCharges,
    tax: draft.tax,
    discount: draft.discount,
    totalAmount: draft.totalAmount,
    currencyCode: draft.currencyCode,
    availabilityOptionId: draft.availabilityOptionId,
    quoteId: draft.quoteId,
    roomImageUrl: draft.roomImageUrl,
    cancellationPolicySummary: draft.cancellationPolicySummary,
    noShowPolicySummary: draft.noShowPolicySummary,
  }];
}

function draftDestination(draft: BookingDraft) {
  const location = draft.location?.trim();
  if (location) {
    return location;
  }

  const hotelName = draft.hotelName?.trim();
  if (hotelName) {
    return hotelName;
  }

  return hotel.city;
}

function roomOptionMatchesLine(option: CustomerAvailabilityOption, line: BookingDraftRoomLine) {
  const optionRoomTypeId = normalizeKey(option.roomTypeId);
  const optionRoomTypeName = normalizeKey(option.roomTypeName);
  return optionRoomTypeId === normalizeKey(line.roomTypeId)
    || optionRoomTypeName === normalizeKey(line.roomTypeName);
}

function liveLineFromOption(line: BookingDraftRoomLine, option: CustomerAvailabilityOption): BookingDraftRoomLine {
  return {
    ...line,
    lineId: draftLineKey(option.roomTypeId, option.ratePlanId),
    roomTypeId: option.roomTypeId,
    roomTypeName: option.roomTypeName || line.roomTypeName,
    ratePlanId: option.ratePlanId,
    ratePlanName: option.ratePlanName,
    rooms: Math.max(1, Number(option.rooms || line.rooms || 1)),
    adults: Math.max(1, Number(option.adults || line.adults || 1)),
    children: Math.max(0, Number(option.children ?? line.children ?? 0)),
    extraBeds: Math.max(0, Number(option.extraBeds ?? line.extraBeds ?? 0)),
    basePricePerNight: nightlyRoomRate(option.roomCharges, option.nights, option.rooms) || line.basePricePerNight,
    baseRate: option.roomCharges,
    roomCharges: option.roomCharges,
    tax: option.taxAmount,
    discount: option.discountAmount,
    totalAmount: option.grandTotalAmount,
    currencyCode: option.currencyCode,
    availabilityOptionId: option.optionId,
    quoteId: option.quoteId,
    cancellationPolicySummary: option.cancellationPolicy?.summary ?? line.cancellationPolicySummary,
    noShowPolicySummary: option.noShowPolicy?.summary ?? line.noShowPolicySummary,
  };
}

function bookingLineTotals(lines: BookingDraftRoomLine[]) {
  return {
    rooms: Math.max(1, lines.reduce((sum, line) => sum + Math.max(1, Number(line.rooms || 1)), 0)),
    adults: Math.max(1, lines.reduce((sum, line) => sum + Math.max(1, Number(line.adults || 1)), 0)),
    children: lines.reduce((sum, line) => sum + Math.max(0, Number(line.children || 0)), 0),
    extraBeds: lines.reduce((sum, line) => sum + Math.max(0, Number(line.extraBeds || 0)), 0),
  };
}

function toQuoteRequest(request: CustomerBookingCreateRequest): CustomerBookingQuoteRequest {
  return {
    hotelId: request.hotelId,
    roomTypeId: request.roomTypeId,
    ratePlanId: request.ratePlanId,
    checkInDate: request.checkInDate,
    checkoutDate: request.checkoutDate,
    adults: request.adults,
    children: request.children ?? 0,
    rooms: request.rooms,
    extraBeds: request.extraBeds ?? 0,
    promoCode: request.promoCode,
    availabilityOptionId: request.availabilityOptionId,
    roomLines: request.roomLines,
  };
}

function withFreshQuoteToken(request: CustomerBookingCreateRequest, quoteToken: string): CustomerBookingCreateRequest {
  return {
    ...request,
    quoteToken,
    roomLines: request.roomLines?.map(line => ({
      ...line,
      quoteToken: null,
    })) ?? [],
  };
}

function roomLinesBaseAmount(lines: BookingDraftRoomLine[], nights: number) {
  if (lines.some(line => line.roomCharges !== undefined || line.baseRate !== undefined)) {
    return lines.reduce((sum, line) => sum + Number(line.roomCharges ?? line.baseRate ?? 0), 0);
  }

  return lines.length
    ? lines.reduce((sum, line) => sum + line.basePricePerNight * nights * line.rooms, 0)
    : undefined;
}

function draftLineKey(roomTypeId: string, ratePlanId?: string, index = 0) {
  return `${roomTypeId}:${ratePlanId || 'rate'}:${index}`;
}

function mapBookingStatus(status: string): Booking['status'] {
  const normalized = status.trim().toLowerCase();
  if (normalized === 'confirmed') return 'Confirmed';
  if (normalized === 'cancelled' || normalized === 'canceled') return 'Cancelled';
  if (normalized === 'failed') return 'Failed';
  if (normalized === 'expired') return 'Expired';
  if (normalized === 'hold' || normalized === 'pendingpayment' || normalized === 'pending payment') return 'PendingPayment';
  return 'Pending';
}

function splitGuestName(value?: string | null) {
  const parts = (value ?? '').trim().split(/\s+/).filter(Boolean);
  return {
    firstName: parts[0] ?? 'Guest',
    lastName: parts.slice(1).join(' '),
  };
}

function amenity(id: string, label: string, description: string, icon: string): Amenity {
  return { id, label, description, icon };
}

function room(
  slug: string,
  name: string,
  description: string,
  maxGuests: number,
  basePricePerNight: number,
  sizeSqFt: number,
  bedType: string,
  features: string[],
  imageUrls: string[],
  longDescription: string
): Room {
  return {
    roomTypeId: slug,
    hotelId: hotel.id,
    slug,
    name,
    description,
    maxGuests,
    basePricePerNight,
    imageUrls,
    isActive: true,
    sizeSqFt,
    bedType,
    availableRooms: slug === 'presidential-suite' ? 1 : 4,
    features,
    refundable: slug !== 'presidential-suite',
    breakfastIncluded: slug !== 'deluxe-room',
    longDescription,
    capacityLabel: `Up to ${maxGuests} guests`,
    policies: [
      'Free cancellation until 24 hours before arrival on flexible rates.',
      'Government-issued ID is required at check-in.',
      'Check-in from 2:00 PM and check-out by 11:00 AM.',
    ],
    gallery: imageUrls,
  };
}

function galleryImage(
  id: string,
  category: GalleryImage['category'],
  title: string,
  alt: string,
  imageUrl: string,
  featured = false
): GalleryImage {
  return { id, category, title, alt, imageUrl, featured };
}

function promoDiscount(code: string, baseAmount: number) {
  const normalized = code.trim().toUpperCase();
  if (normalized === 'SUNSET10') return Math.round(baseAmount * 0.1);
  if (normalized === 'WEDDING15' && baseAmount >= 30000) return Math.round(baseAmount * 0.15);
  return 0;
}

function nightlyRoomRate(roomCharges: number, nights: number, roomCount: number) {
  const divisor = Math.max(1, nights) * Math.max(1, roomCount);
  return Math.round(Number(roomCharges || 0) / divisor);
}

function normalizeKey(value: string) {
  return value.toLowerCase().replace(/[^a-z0-9]/g, '');
}

function isGuid(value: string) {
  return /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(value);
}

function idempotencyKey() {
  if (globalThis.crypto && 'randomUUID' in globalThis.crypto) {
    return globalThis.crypto.randomUUID();
  }

  return `web-${Date.now()}-${Math.floor(Math.random() * 1_000_000)}`;
}

function nightsBetween(checkIn: string, checkOut: string) {
  const start = new Date(`${checkIn}T00:00:00`).getTime();
  const end = new Date(`${checkOut}T00:00:00`).getTime();
  return Math.max(1, Math.round((end - start) / 86_400_000));
}

function addDays(date: Date, days: number) {
  const next = new Date(date);
  next.setDate(next.getDate() + days);
  return next;
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}
