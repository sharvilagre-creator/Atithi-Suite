import type { BookingSummary } from './booking.model';
import type { HotelDetail, HotelSummary } from './hotel.model';
import type { RoomType } from './room.model';
import type { CustomerProfile } from './user.model';

export interface CustomerSearchQuery {
  destination: string;
  checkIn: string;
  checkOut: string;
  adults: number;
  children: number;
  rooms: number;
}

export interface HotelFilters {
  minPrice: number;
  maxPrice: number;
  starRatings: number[];
  amenities: string[];
  propertyTypes: string[];
}

export type HotelSort = 'popularity' | 'price-low' | 'price-high' | 'rating';

export interface Destination {
  name: string;
  state: string;
  imageUrl: string;
  hotels: number;
  averagePrice: number;
}

export interface SpecialOffer {
  title: string;
  description: string;
  badge: string;
  imageUrl: string;
}

export interface Testimonial {
  name: string;
  city: string;
  rating: number;
  comment: string;
  stay: string;
}

export interface CustomerHotelSummary extends HotelSummary {
  slug?: string;
  languageCode?: string | null;
  translationFallbackUsed?: boolean | null;
  seoTitle?: string | null;
  seoDescription?: string | null;
  propertyType: string;
  reviewScore: number;
  reviewCount: number;
  popularityScore: number;
  imageUrls: string[];
  shortDescription: string;
  neighborhood: string;
  freeCancellation: boolean;
  payAtProperty: boolean;
}

export interface CustomerRoomType extends RoomType {
  sizeSqFt: number;
  bedType: string;
  availableRooms: number;
  features: string[];
  refundable: boolean;
  breakfastIncluded: boolean;
}

export interface CustomerHotelDetail extends HotelDetail, CustomerHotelSummary {
  propertyType: string;
  reviewScore: number;
  reviewCount: number;
  imageUrls: string[];
  highlights: string[];
  policies: string[];
  mapArea: string;
  nearbyPlaces: string[];
  roomTypes: CustomerRoomType[];
}

export interface GuestDetails {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  specialRequests?: string;
}

export interface CustomerBookingSummary extends BookingSummary {
  hotelId: string;
  roomTypeId: string;
  hotelImageUrl: string;
  location: string;
  guestName: string;
  guestEmail: string;
  guestPhone: string;
  guests: number;
  rooms: number;
  paymentMethod: string;
  cancellationPolicy: string;
}

export interface CustomerAccount {
  profile: CustomerProfile;
  bookings: CustomerBookingSummary[];
}
