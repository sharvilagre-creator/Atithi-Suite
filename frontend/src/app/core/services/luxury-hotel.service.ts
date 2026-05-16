import { Injectable } from '@angular/core';
import { delay, of } from 'rxjs';
import type { BookingDraft } from '../models/booking.model';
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

const today = new Date();
const defaultCheckIn = toDateInput(addDays(today, 7));
const defaultCheckOut = toDateInput(addDays(today, 10));

const hotel: Hotel = {
  id: 'sun-n-sand-mumbai',
  name: 'Sun-N-Sand Hotel',
  shortName: 'Sun-N-Sand',
  location: 'Juhu Beach, Mumbai',
  city: 'Mumbai',
  address: '39 Juhu Beach, Juhu, Mumbai, Maharashtra 400049',
  phone: '+91 22 2620 1811',
  email: 'reservations@sunnsand.example',
  established: '1962',
  logoText: 'SUN-N-SAND',
  tagline: 'Small enough to listen, big enough to serve',
  heroImageUrl:
    'https://images.unsplash.com/photo-1566073771259-6a8506099945?auto=format&fit=crop&w=2400&q=88',
  description:
    'Standing tall on Juhu beach, this premium city resort blends Arabian Sea views, warm Indian hospitality, elegant rooms, ocean-facing dining, and intimate celebrations for business and leisure travellers.',
  locations: ['Mumbai', 'Shirdi'],
  amenities: [
    amenity('wifi', 'Wi-Fi', 'High-speed connectivity across rooms and public spaces.', 'WI'),
    amenity('pool', 'Pool', 'Sea-breeze pool deck with loungers and beverage service.', 'PO'),
    amenity('gym', 'Gym', 'Ocean-view fitness studio with cardio and strength zones.', 'GY'),
    amenity('beach', 'Beach Access', 'Direct access to Juhu beach and sunset walks.', 'BA'),
    amenity('restaurant', 'Restaurant', 'All-day coffee shop, Asian dining, and private meals.', 'FB'),
    amenity('spa', 'Spa', 'Organic therapies, rituals, and couple treatments.', 'SP'),
    amenity('parking', 'Parking', 'Valet parking and airport transfer coordination.', 'PA'),
  ],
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
    9800,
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
    12800,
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
    22000,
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
    42000,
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
    city: 'Mumbai',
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
  private readonly bookings = [...initialBookings];

  getDefaultSearch(): BookingSearchQuery {
    return {
      destination: 'Mumbai',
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

  getRooms() {
    return of(rooms).pipe(delay(260));
  }

  getFeaturedRooms() {
    return of(rooms.slice(0, 3)).pipe(delay(260));
  }

  searchRooms(query: BookingSearchQuery) {
    const destination = query.destination.trim().toLowerCase();
    const isKnownDestination = hotel.locations.some(location => location.toLowerCase() === destination);
    const availableRooms = isKnownDestination
      ? rooms.filter(roomType => roomType.maxGuests >= Math.ceil(query.guests / Math.max(1, query.rooms)))
      : [];

    return of(availableRooms).pipe(delay(320));
  }

  getRoom(roomId: string) {
    return of(rooms.find(roomType => roomType.roomTypeId === roomId || roomType.slug === roomId) ?? null).pipe(delay(220));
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
    return {
      hotelId: hotel.id,
      hotelName: `${hotel.name}, ${hotel.city}`,
      roomTypeId: roomType.roomTypeId,
      roomTypeName: roomType.name,
      checkIn: query.checkIn,
      checkOut: query.checkOut,
      guestCount: query.guests,
      rooms: query.rooms,
      children: 0,
      basePricePerNight: roomType.basePricePerNight,
      hotelImageUrl: hotel.heroImageUrl,
      roomImageUrl: roomType.imageUrls[0],
      location: hotel.location,
      promoCode: query.promoCode,
      cancellationPolicySummary: roomType.policies[0],
    };
  }

  createBooking(
    draft: BookingDraft,
    guest: Guest,
    paymentMethod: string,
    selectedAddOns: BookingAddOn[],
    promoCode: string
  ) {
    const price = this.calculatePrice(draft, selectedAddOns, promoCode);
    const bookingId = `SNS-${Math.floor(100000 + Math.random() * 899999)}`;
    const booking: Booking = {
      bookingId,
      bookingReference: `${hotel.shortName.toUpperCase().replace(/[^A-Z]/g, '')}-${bookingId.replace('SNS-', '')}`,
      hotelName: draft.hotelName,
      roomId: draft.roomTypeId,
      roomName: draft.roomTypeName,
      roomImageUrl: draft.roomImageUrl ?? rooms.find(roomType => roomType.roomTypeId === draft.roomTypeId)?.imageUrls[0] ?? '',
      checkIn: draft.checkIn,
      checkOut: draft.checkOut,
      nights: price.nights,
      guests: draft.guestCount,
      rooms: draft.rooms ?? 1,
      guest,
      addOns: selectedAddOns,
      paymentMethod,
      baseAmount: price.baseAmount,
      discountAmount: price.discountAmount,
      taxAmount: price.taxAmount,
      serviceFee: price.serviceFee,
      totalAmount: price.totalAmount,
      status: 'Confirmed',
      createdAt: toDateInput(new Date()),
    };

    this.bookings.unshift(booking);
    return of(booking).pipe(delay(520));
  }

  getBooking(id: string) {
    return of(this.bookings.find(booking => booking.bookingId === id || booking.bookingReference === id) ?? null).pipe(delay(220));
  }

  calculatePrice(draft: BookingDraft, selectedAddOns: BookingAddOn[] = [], promoCode = '') {
    const nights = nightsBetween(draft.checkIn, draft.checkOut);
    const roomsCount = draft.rooms ?? 1;
    const baseAmount = draft.baseRate ?? draft.basePricePerNight * nights * roomsCount;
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
