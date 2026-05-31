import { Injectable } from '@angular/core';
import { delay, of, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import type { BookingDraft, BookingStatus } from '../models/booking.model';
import type {
  CustomerBookingSummary,
  CustomerHotelDetail,
  CustomerHotelSummary,
  CustomerRoomType,
  CustomerSearchQuery,
  Destination,
  GuestDetails,
  HotelFilters,
  HotelSort,
  SpecialOffer,
  Testimonial,
} from '../models/customer-booking.model';
import type { CustomerProfile } from '../models/user.model';

const today = new Date();
const defaultCheckIn = toDateInput(addDays(today, 7));
const defaultCheckOut = toDateInput(addDays(today, 10));

const hotels: CustomerHotelDetail[] = [
  {
    hotelId: 'h-mumbai-bay',
    name: 'Atithi Bayfront Mumbai',
    description:
      'A polished sea-facing stay close to Colaba, business districts, art galleries, and evening promenade walks.',
    starRating: 5,
    checkInTime: '14:00',
    checkOutTime: '11:00',
    address: {
      addressLine1: 'Apollo Bunder Road',
      city: 'Mumbai',
      state: 'Maharashtra',
      pinCode: '400001',
      country: 'India',
    },
    amenities: ['Sea view', 'Spa', 'Pool', 'Airport transfer', 'Free WiFi', 'Breakfast'],
    roomTypes: [
      room('r-mum-deluxe', 'h-mumbai-bay', 'Deluxe Sea View', 2, 9200, 355, 'King bed', [
        'Arabian Sea view',
        'Work desk',
        'Rain shower',
        'Smart TV',
      ]),
      room('r-mum-suite', 'h-mumbai-bay', 'Bay Suite', 3, 14800, 580, 'King bed and lounge', [
        'Private balcony',
        'Club lounge access',
        'Bathtub',
        'Evening canapes',
      ]),
    ],
    reviews: [
      review('rv1', 'Ananya Rao', 5, 'Effortless check-in, warm staff, and the sea view felt worth every rupee.'),
      review('rv2', 'Karan Mehta', 5, 'Great for a business trip. Quiet rooms, fast WiFi, and breakfast starts early.'),
    ],
    isActive: true,
    ownerId: 'owner-1',
    propertyType: 'Hotel',
    reviewScore: 4.8,
    reviewCount: 742,
    popularityScore: 98,
    thumbnailUrl:
      'https://images.unsplash.com/photo-1566073771259-6a8506099945?auto=format&fit=crop&w=900&q=80',
    imageUrls: [
      'https://images.unsplash.com/photo-1566073771259-6a8506099945?auto=format&fit=crop&w=1200&q=80',
      'https://images.unsplash.com/photo-1582719508461-905c673771fd?auto=format&fit=crop&w=900&q=80',
      'https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=900&q=80',
      'https://images.unsplash.com/photo-1602002418082-a4443e081dd1?auto=format&fit=crop&w=900&q=80',
    ],
    lowestPricePerNight: 9200,
    city: 'Mumbai',
    state: 'Maharashtra',
    shortDescription: 'Sea-facing luxury near Colaba with spa access and quick airport transfers.',
    neighborhood: 'Colaba',
    isAvailable: true,
    freeCancellation: true,
    payAtProperty: true,
    highlights: ['Rated highly for location', 'Secure online payments', 'Flexible cancellation'],
    policies: ['Free cancellation until 24 hours before arrival', 'Government ID required at check-in'],
    mapArea: 'Colaba, Mumbai',
    nearbyPlaces: ['Gateway of India', 'Kala Ghoda', 'Marine Drive'],
  },
  {
    hotelId: 'h-jaipur-palace',
    name: 'Kesar Heritage Palace',
    description:
      'A boutique haveli-inspired property with courtyard dining, hand-painted suites, and easy access to the old city.',
    starRating: 4,
    checkInTime: '13:00',
    checkOutTime: '11:00',
    address: {
      addressLine1: 'MI Road',
      city: 'Jaipur',
      state: 'Rajasthan',
      pinCode: '302001',
      country: 'India',
    },
    amenities: ['Heritage rooms', 'Rooftop dining', 'Pool', 'Free WiFi', 'Family rooms'],
    roomTypes: [
      room('r-jai-courtyard', 'h-jaipur-palace', 'Courtyard Room', 2, 5400, 310, 'Queen bed', [
        'Courtyard view',
        'Handcrafted furniture',
        'Tea station',
      ]),
      room('r-jai-family', 'h-jaipur-palace', 'Family Heritage Room', 4, 7600, 430, 'Two queen beds', [
        'Extra seating',
        'Kids amenities',
        'Large bathroom',
      ]),
    ],
    reviews: [
      review('rv3', 'Meera Kapoor', 5, 'Beautiful interiors and the rooftop dinner was the highlight of our Jaipur trip.'),
      review('rv4', 'Nikhil Bansal', 4, 'Helpful staff and very central. The family room was spacious and clean.'),
    ],
    isActive: true,
    ownerId: 'owner-2',
    propertyType: 'Heritage Stay',
    reviewScore: 4.6,
    reviewCount: 518,
    popularityScore: 91,
    thumbnailUrl:
      'https://images.unsplash.com/photo-1599661046289-e31897846e41?auto=format&fit=crop&w=900&q=80',
    imageUrls: [
      'https://images.unsplash.com/photo-1599661046289-e31897846e41?auto=format&fit=crop&w=1200&q=80',
      'https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=900&q=80',
      'https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?auto=format&fit=crop&w=900&q=80',
      'https://images.unsplash.com/photo-1578683010236-d716f9a3f461?auto=format&fit=crop&w=900&q=80',
    ],
    lowestPricePerNight: 5400,
    city: 'Jaipur',
    state: 'Rajasthan',
    shortDescription: 'Warm heritage character, rooftop dining, and family-friendly rooms in central Jaipur.',
    neighborhood: 'MI Road',
    isAvailable: true,
    freeCancellation: true,
    payAtProperty: true,
    highlights: ['Popular with families', 'Rooftop dining', 'Pay at hotel available'],
    policies: ['Free cancellation until 6 PM one day before arrival', 'Children of all ages welcome'],
    mapArea: 'MI Road, Jaipur',
    nearbyPlaces: ['Hawa Mahal', 'City Palace', 'Jantar Mantar'],
  },
  {
    hotelId: 'h-goa-cove',
    name: 'Azure Cove Goa',
    description:
      'A relaxed coastal resort with bright rooms, a palm-lined pool, beach shuttles, and sunset dining.',
    starRating: 4,
    checkInTime: '15:00',
    checkOutTime: '11:00',
    address: {
      addressLine1: 'Candolim Beach Road',
      city: 'Goa',
      state: 'Goa',
      pinCode: '403515',
      country: 'India',
    },
    amenities: ['Beach shuttle', 'Pool', 'Bar', 'Spa', 'Free WiFi', 'Breakfast'],
    roomTypes: [
      room('r-goa-garden', 'h-goa-cove', 'Garden Room', 2, 6800, 330, 'King bed', [
        'Garden sit-out',
        'Mini fridge',
        'Walk-in shower',
      ]),
      room('r-goa-cabana', 'h-goa-cove', 'Poolside Cabana', 3, 10200, 420, 'King bed and sofa bed', [
        'Direct pool access',
        'Private deck',
        'Breakfast included',
      ]),
    ],
    reviews: [
      review('rv5', 'Devika Sen', 5, 'Calm resort energy, great pool service, and the beach shuttle was always on time.'),
      review('rv6', 'Arjun Nair', 4, 'Perfect long weekend stay. Clear pricing and no surprises at checkout.'),
    ],
    isActive: true,
    ownerId: 'owner-3',
    propertyType: 'Resort',
    reviewScore: 4.5,
    reviewCount: 639,
    popularityScore: 94,
    thumbnailUrl:
      'https://images.unsplash.com/photo-1584132967334-10e028bd69f7?auto=format&fit=crop&w=900&q=80',
    imageUrls: [
      'https://images.unsplash.com/photo-1584132967334-10e028bd69f7?auto=format&fit=crop&w=1200&q=80',
      'https://images.unsplash.com/photo-1540541338287-41700207dee6?auto=format&fit=crop&w=900&q=80',
      'https://images.unsplash.com/photo-1507525428034-b723cf961d3e?auto=format&fit=crop&w=900&q=80',
      'https://images.unsplash.com/photo-1564501049412-61c2a3083791?auto=format&fit=crop&w=900&q=80',
    ],
    lowestPricePerNight: 6800,
    city: 'Goa',
    state: 'Goa',
    shortDescription: 'Coastal resort near Candolim with beach shuttles and poolside rooms.',
    neighborhood: 'Candolim',
    isAvailable: true,
    freeCancellation: true,
    payAtProperty: false,
    highlights: ['Beach shuttle included', 'Couple friendly', 'Secure payment badge'],
    policies: ['Free cancellation on select rooms', 'Quiet hours after 11 PM'],
    mapArea: 'Candolim, Goa',
    nearbyPlaces: ['Candolim Beach', 'Fort Aguada', 'Calangute Market'],
  },
  {
    hotelId: 'h-bengaluru-business',
    name: 'Circuit House Bengaluru',
    description:
      'A quiet business hotel with ergonomic rooms, quick metro access, meeting pods, and late-night dining.',
    starRating: 4,
    checkInTime: '14:00',
    checkOutTime: '12:00',
    address: {
      addressLine1: 'Indiranagar 100 Feet Road',
      city: 'Bengaluru',
      state: 'Karnataka',
      pinCode: '560038',
      country: 'India',
    },
    amenities: ['Metro access', 'Coworking', 'Gym', 'Free WiFi', 'Restaurant'],
    roomTypes: [
      room('r-blr-smart', 'h-bengaluru-business', 'Smart Business Room', 2, 6200, 285, 'Queen bed', [
        'Standing desk',
        'Soundproof windows',
        'Express laundry',
      ]),
      room('r-blr-studio', 'h-bengaluru-business', 'Executive Studio', 2, 8400, 390, 'King bed', [
        'Kitchenette',
        'Meeting pod access',
        'Late checkout',
      ]),
    ],
    reviews: [
      review('rv7', 'Ritika Menon', 5, 'Exactly what I needed between meetings. Fast check-in and the room was quiet.'),
      review('rv8', 'Amit Varma', 4, 'Good location and transparent pricing. The coworking lounge is useful.'),
    ],
    isActive: true,
    ownerId: 'owner-4',
    propertyType: 'Business Hotel',
    reviewScore: 4.4,
    reviewCount: 386,
    popularityScore: 86,
    thumbnailUrl:
      'https://images.unsplash.com/photo-1551882547-ff40c63fe5fa?auto=format&fit=crop&w=900&q=80',
    imageUrls: [
      'https://images.unsplash.com/photo-1551882547-ff40c63fe5fa?auto=format&fit=crop&w=1200&q=80',
      'https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=900&q=80',
      'https://images.unsplash.com/photo-1497366754035-f200968a6e72?auto=format&fit=crop&w=900&q=80',
      'https://images.unsplash.com/photo-1551632436-cbf8dd35adfa?auto=format&fit=crop&w=900&q=80',
    ],
    lowestPricePerNight: 6200,
    city: 'Bengaluru',
    state: 'Karnataka',
    shortDescription: 'Business-first stay near Indiranagar with coworking and reliable late dining.',
    neighborhood: 'Indiranagar',
    isAvailable: true,
    freeCancellation: false,
    payAtProperty: true,
    highlights: ['Metro nearby', 'Business amenities', 'Late checkout on studios'],
    policies: ['Cancellation fee applies within 48 hours', 'Valid corporate ID may be requested'],
    mapArea: 'Indiranagar, Bengaluru',
    nearbyPlaces: ['Indiranagar Metro', '100 Feet Road', 'Ulsoor Lake'],
  },
];

const destinations: Destination[] = [
  destination('Mumbai', 'Maharashtra', hotels[0].thumbnailUrl, 128, 6200),
  destination('Jaipur', 'Rajasthan', hotels[1].thumbnailUrl, 86, 4200),
  destination('Goa', 'Goa', hotels[2].thumbnailUrl, 146, 5800),
  destination('Bengaluru', 'Karnataka', hotels[3].thumbnailUrl, 112, 5100),
];

const offers: SpecialOffer[] = [
  {
    title: 'Stay 3 nights, save 15%',
    description: 'Longer city breaks and workations with flexible cancellation.',
    badge: 'Limited time',
    imageUrl: 'https://images.unsplash.com/photo-1500530855697-b586d89ba3ee?auto=format&fit=crop&w=900&q=80',
  },
  {
    title: 'Breakfast included',
    description: 'Handpicked rooms with morning buffet already in the price.',
    badge: 'Guest favorite',
    imageUrl: 'https://images.unsplash.com/photo-1533089860892-a7c6f0a88666?auto=format&fit=crop&w=900&q=80',
  },
  {
    title: 'Pay at hotel',
    description: 'Reserve now and pay when you arrive at selected properties.',
    badge: 'Flexible',
    imageUrl: 'https://images.unsplash.com/photo-1556745757-8d76bdb6984b?auto=format&fit=crop&w=900&q=80',
  },
];

const testimonials: Testimonial[] = [
  {
    name: 'Priya S.',
    city: 'Delhi',
    rating: 5,
    stay: 'Azure Cove Goa',
    comment: 'The booking flow was quick, and the final price matched the hotel invoice exactly.',
  },
  {
    name: 'Vikram P.',
    city: 'Pune',
    rating: 5,
    stay: 'Atithi Bayfront Mumbai',
    comment: 'I liked seeing cancellation rules and payment security notes before confirming.',
  },
  {
    name: 'Sara D.',
    city: 'Kochi',
    rating: 4,
    stay: 'Kesar Heritage Palace',
    comment: 'Great room photos, useful filters, and the family room details were clear.',
  },
];

const profile: CustomerProfile = {
  userId: 'customer-101',
  firstName: 'Aarav',
  lastName: 'Sharma',
  email: 'aarav.sharma@example.com',
  phone: '+91 98765 43210',
  role: 'Customer',
  memberSince: '2025-08-14',
  preferredCurrency: 'INR',
  savedPaymentLabel: 'Visa ending 4821',
  loyaltyTier: 'Gold Explorer',
  upcomingTrips: 1,
};

const initialBookings: CustomerBookingSummary[] = [
  {
    bookingId: 'BK-24091',
    bookingReference: 'ATS-MUM-24091',
    hotelId: 'h-mumbai-bay',
    roomTypeId: 'r-mum-deluxe',
    hotelName: hotels[0].name,
    roomTypeName: 'Deluxe Sea View',
    checkIn: defaultCheckIn,
    checkOut: defaultCheckOut,
    totalNights: 3,
    baseAmount: 27600,
    gstRate: 0.18,
    gstAmount: 4968,
    totalAmount: 32568,
    status: 'Confirmed',
    createdAt: toDateInput(addDays(today, -10)),
    hotelImageUrl: hotels[0].thumbnailUrl,
    location: 'Colaba, Mumbai',
    guestName: 'Aarav Sharma',
    guestEmail: profile.email,
    guestPhone: profile.phone,
    guests: 2,
    rooms: 1,
    paymentMethod: 'Credit card',
    cancellationPolicy: 'Free cancellation until 24 hours before arrival.',
  },
];

interface CustomerDemoEnvironment {
  production?: boolean;
  customerDemoDataEnabled?: boolean;
}

export function customerDemoDataEnabled(config: CustomerDemoEnvironment = environment): boolean {
  return config.production !== true && config.customerDemoDataEnabled === true;
}

@Injectable({ providedIn: 'root' })
export class CustomerBookingMockService {
  private readonly demoEnabled = customerDemoDataEnabled();
  private readonly bookings = this.demoEnabled ? [...initialBookings] : [];

  getDefaultSearch(): CustomerSearchQuery {
    return {
      destination: 'Goa',
      checkIn: defaultCheckIn,
      checkOut: defaultCheckOut,
      adults: 2,
      children: 0,
      rooms: 1,
    };
  }

  getFilterOptions() {
    return this.demo(
      {
        price: { min: 2500, max: 18000 },
        amenities: ['Pool', 'Spa', 'Free WiFi', 'Breakfast', 'Family rooms', 'Airport transfer', 'Gym'],
        propertyTypes: ['Hotel', 'Resort', 'Heritage Stay', 'Business Hotel'],
      },
      {
        price: { min: 0, max: 0 },
        amenities: [],
        propertyTypes: [],
      },
      180
    );
  }

  getPopularDestinations() {
    return this.demo(destinations, [], 220);
  }

  getFeaturedHotels() {
    return this.demo(hotels.map(toSummary).slice(0, 4), [], 260);
  }

  getSpecialOffers() {
    return this.demo(offers, [], 200);
  }

  getTestimonials() {
    return this.demo(testimonials, [], 200);
  }

  searchHotels(query: CustomerSearchQuery, filters: HotelFilters, sort: HotelSort) {
    if (!this.demoEnabled) {
      return of({ hotels: [], totalCount: 0 });
    }

    const term = query.destination.trim().toLowerCase();
    let results = hotels
      .map(toSummary)
      .filter(hotel => !term || matchesDestination(hotel, term))
      .filter(hotel => hotel.lowestPricePerNight >= filters.minPrice && hotel.lowestPricePerNight <= filters.maxPrice)
      .filter(hotel => filters.starRatings.length === 0 || filters.starRatings.includes(hotel.starRating))
      .filter(hotel => filters.propertyTypes.length === 0 || filters.propertyTypes.includes(hotel.propertyType))
      .filter(hotel => filters.amenities.length === 0 || filters.amenities.every(item => hotel.amenities.includes(item)));

    results = sortHotels(results, sort);

    return of({ hotels: results, totalCount: results.length }).pipe(delay(350));
  }

  getHotel(id: string) {
    return this.demo(hotels.find(hotel => hotel.hotelId === id) ?? null, null, 260);
  }

  getRoom(hotelId: string, roomTypeId: string) {
    if (!this.demoEnabled) {
      return of(null);
    }

    const hotel = hotels.find(item => item.hotelId === hotelId);
    return of(hotel?.roomTypes.find(roomType => roomType.roomTypeId === roomTypeId) ?? null).pipe(delay(180));
  }

  createBooking(
    draft: BookingDraft,
    guest: GuestDetails,
    paymentMethod: string,
    couponCode: string
  ) {
    if (!this.demoEnabled) {
      return throwError(() => new Error('Demo booking creation is disabled. Use the customer booking API instead.'));
    }

    const nights = nightsBetween(draft.checkIn, draft.checkOut);
    const rooms = draft.rooms ?? 1;
    const baseAmount = draft.baseRate ?? draft.basePricePerNight * nights * rooms;
    const discount = couponDiscount(couponCode, baseAmount);
    const gstRate = draft.basePricePerNight < 7500 ? 0.12 : 0.18;
    const gstAmount = Math.round((baseAmount - discount) * gstRate);
    const totalAmount = Math.max(0, Math.round(baseAmount - discount + gstAmount));
    const bookingId = `BK-${Math.floor(10000 + Math.random() * 89999)}`;
    const booking: CustomerBookingSummary = {
      bookingId,
      bookingReference: `ATS-${bookingId.replace('BK-', '')}`,
      hotelId: draft.hotelId,
      roomTypeId: draft.roomTypeId,
      hotelName: draft.hotelName,
      roomTypeName: draft.roomTypeName,
      checkIn: draft.checkIn,
      checkOut: draft.checkOut,
      totalNights: nights,
      baseAmount,
      gstRate,
      gstAmount,
      totalAmount,
      status: 'Confirmed',
      createdAt: toDateInput(new Date()),
      hotelImageUrl: draft.hotelImageUrl ?? hotels.find(hotel => hotel.hotelId === draft.hotelId)?.thumbnailUrl ?? '',
      location: draft.location ?? '',
      guestName: `${guest.firstName} ${guest.lastName}`.trim(),
      guestEmail: guest.email,
      guestPhone: guest.phone,
      guests: draft.guestCount,
      rooms,
      paymentMethod,
      cancellationPolicy: draft.cancellationPolicySummary ?? 'Free cancellation until 24 hours before arrival.',
    };

    this.bookings.unshift(booking);
    return of(booking).pipe(delay(450));
  }

  getBookings(status?: BookingStatus | 'All') {
    if (!this.demoEnabled) {
      return of({ items: [], totalCount: 0, page: 1, pageSize: 10 });
    }

    const items = !status || status === 'All' ? this.bookings : this.bookings.filter(booking => booking.status === status);
    return of({ items, totalCount: items.length, page: 1, pageSize: items.length || 10 }).pipe(delay(260));
  }

  getBooking(id: string) {
    if (!this.demoEnabled) {
      return of(null);
    }

    return of(this.bookings.find(booking => booking.bookingId === id || booking.bookingReference === id) ?? null).pipe(delay(220));
  }

  cancelBooking(id: string) {
    if (!this.demoEnabled) {
      return of(null);
    }

    const booking = this.bookings.find(item => item.bookingId === id || item.bookingReference === id);
    if (booking) {
      booking.status = 'Cancelled';
    }

    return of(booking ?? null).pipe(delay(280));
  }

  getProfile() {
    return of(profile).pipe(delay(180));
  }

  private demo<T>(value: T, fallback: T, delayMs: number) {
    return of(this.demoEnabled ? value : fallback).pipe(delay(this.demoEnabled ? delayMs : 0));
  }
}

function room(
  roomTypeId: string,
  hotelId: string,
  name: string,
  maxGuests: number,
  basePricePerNight: number,
  sizeSqFt: number,
  bedType: string,
  features: string[]
): CustomerRoomType {
  return {
    roomTypeId,
    hotelId,
    name,
    description: `${bedType}, ${sizeSqFt} sq ft, ${features.slice(0, 2).join(', ').toLowerCase()}.`,
    maxGuests,
    basePricePerNight,
    imageUrls: [
      'https://images.unsplash.com/photo-1590490359683-658d3d23f972?auto=format&fit=crop&w=900&q=80',
      'https://images.unsplash.com/photo-1566665797739-1674de7a421a?auto=format&fit=crop&w=900&q=80',
    ],
    isActive: true,
    sizeSqFt,
    bedType,
    availableRooms: Math.floor(2 + Math.random() * 5),
    features,
    refundable: true,
    breakfastIncluded: features.some(feature => feature.toLowerCase().includes('breakfast')),
  };
}

function review(reviewId: string, customerName: string, rating: 1 | 2 | 3 | 4 | 5, comment: string) {
  return {
    reviewId,
    bookingId: `booking-${reviewId}`,
    customerId: `customer-${reviewId}`,
    customerName,
    rating,
    comment,
    createdAt: toDateInput(addDays(today, -Math.floor(12 + Math.random() * 120))),
  };
}

function destination(name: string, state: string, imageUrl: string, hotelCount: number, averagePrice: number): Destination {
  return {
    name,
    state,
    imageUrl,
    hotels: hotelCount,
    averagePrice,
  };
}

function toSummary(hotel: CustomerHotelDetail): CustomerHotelSummary {
  return {
    hotelId: hotel.hotelId,
    name: hotel.name,
    city: hotel.city,
    state: hotel.state,
    starRating: hotel.starRating,
    lowestPricePerNight: hotel.lowestPricePerNight,
    thumbnailUrl: hotel.thumbnailUrl,
    amenities: hotel.amenities,
    isAvailable: hotel.isAvailable,
    propertyType: hotel.propertyType,
    reviewScore: hotel.reviewScore,
    reviewCount: hotel.reviewCount,
    popularityScore: hotel.popularityScore,
    imageUrls: hotel.imageUrls,
    shortDescription: hotel.shortDescription,
    neighborhood: hotel.neighborhood,
    freeCancellation: hotel.freeCancellation,
    payAtProperty: hotel.payAtProperty,
  };
}

function matchesDestination(hotel: CustomerHotelSummary, term: string) {
  return [hotel.name, hotel.city, hotel.state, hotel.neighborhood, hotel.propertyType]
    .join(' ')
    .toLowerCase()
    .includes(term);
}

function sortHotels(items: CustomerHotelSummary[], sort: HotelSort) {
  const sorted = [...items];
  if (sort === 'price-low') return sorted.sort((a, b) => a.lowestPricePerNight - b.lowestPricePerNight);
  if (sort === 'price-high') return sorted.sort((a, b) => b.lowestPricePerNight - a.lowestPricePerNight);
  if (sort === 'rating') return sorted.sort((a, b) => b.reviewScore - a.reviewScore);

  return sorted.sort((a, b) => b.popularityScore - a.popularityScore);
}

function couponDiscount(code: string, baseAmount: number) {
  const normalized = code.trim().toUpperCase();
  if (normalized === 'ATITHI10') return Math.round(baseAmount * 0.1);
  if (normalized === 'STAYMORE' && baseAmount >= 18000) return 2500;
  return 0;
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
