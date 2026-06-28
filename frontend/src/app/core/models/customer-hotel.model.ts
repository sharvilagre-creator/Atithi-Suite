import type { RoomType } from './room.model';
import type { BookingDraftRoomLine } from './booking.model';
import type { CustomerPaymentSession } from './customer-api.model';

export interface Amenity {
  id: string;
  label: string;
  description: string;
  icon: string;
}

export interface Hotel {
  id: string;
  name: string;
  shortName: string;
  location: string;
  city: string;
  address: string;
  phone: string;
  email: string;
  established: string;
  heroImageUrl: string;
  logoText: string;
  tagline: string;
  description: string;
  locations: string[];
  amenities: Amenity[];
}

export interface Room extends RoomType {
  slug: string;
  hotelName?: string;
  hotelLocation?: string;
  hotelImageUrl?: string;
  languageCode?: string | null;
  translationFallbackUsed?: boolean | null;
  seoTitle?: string | null;
  seoDescription?: string | null;
  ratePlanId?: string;
  ratePlanName?: string;
  availabilityOptionId?: string;
  quoteId?: string;
  baseRate?: number;
  roomCharges?: number;
  tax?: number;
  discount?: number;
  totalAmount?: number;
  currencyCode?: string;
  advanceRequiredAmount?: number;
  balanceAmount?: number;
  cancellationPolicySummary?: string;
  noShowPolicySummary?: string;
  sizeSqFt: number;
  bedType: string;
  availableRooms: number;
  features: string[];
  refundable: boolean;
  breakfastIncluded: boolean;
  longDescription: string;
  capacityLabel: string;
  policies: string[];
  gallery: string[];
}

export interface Guest {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  specialRequests?: string;
}

export interface BookingSearchQuery {
  destination: string;
  checkIn: string;
  checkOut: string;
  guests: number;
  rooms: number;
  promoCode: string;
}

export interface BookingAddOn {
  id: string;
  title: string;
  description: string;
  price: number;
}

export interface Booking {
  bookingId: string;
  bookingReference: string;
  hotelName: string;
  roomId: string;
  roomName: string;
  roomImageUrl: string;
  checkIn: string;
  checkOut: string;
  nights: number;
  guests: number;
  rooms: number;
  roomLines?: BookingDraftRoomLine[];
  guest: Guest;
  addOns: BookingAddOn[];
  paymentMethod: string;
  baseAmount: number;
  discountAmount: number;
  taxAmount: number;
  serviceFee: number;
  totalAmount: number;
  status: 'Confirmed' | 'Pending' | 'PendingPayment' | 'Failed' | 'Expired' | 'Cancelled';
  bookingStatus?: string;
  paymentStatus?: string;
  holdExpiresOnUtc?: string | null;
  paymentSession?: CustomerPaymentSession | null;
  createdAt: string;
}

export interface GalleryImage {
  id: string;
  category: 'Rooms' | 'Dining' | 'Banquets' | 'Gym' | 'Wedding' | 'Exterior';
  title: string;
  alt: string;
  imageUrl: string;
  featured?: boolean;
}

export interface Review {
  id: string;
  name: string;
  city: string;
  rating: 1 | 2 | 3 | 4 | 5;
  title: string;
  comment: string;
  stayDate: string;
}

export interface DiningVenue {
  id: string;
  title: string;
  subtitle: string;
  description: string;
  imageUrl: string;
  hours: string;
}

export interface StoryFeature {
  id: string;
  title: string;
  eyebrow: string;
  description: string;
  imageUrl: string;
  routeLabel: string;
}
