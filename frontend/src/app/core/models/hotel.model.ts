export interface HotelAddress {
  addressLine1: string;
  addressLine2?: string;
  city: string;
  state: string;
  pinCode: string;
  country: string;
}

export interface HotelSummary {
  hotelId: string;
  name: string;
  city: string;
  state: string;
  starRating: 1 | 2 | 3 | 4 | 5;
  lowestPricePerNight: number;
  thumbnailUrl: string;
  amenities: string[];
  isAvailable: boolean;
  propertyType?: string;
  reviewScore?: number;
  reviewCount?: number;
  popularityScore?: number;
  imageUrls?: string[];
  shortDescription?: string;
  neighborhood?: string;
  freeCancellation?: boolean;
  payAtProperty?: boolean;
}

export interface HotelDetail {
  hotelId: string;
  name: string;
  description: string;
  starRating: 1 | 2 | 3 | 4 | 5;
  checkInTime: string;
  checkOutTime: string;
  address: HotelAddress;
  amenities: string[];
  roomTypes: import('./room.model').RoomType[];
  reviews: import('./review.model').Review[];
  isActive: boolean;
  ownerId: string;
  propertyType?: string;
  reviewScore?: number;
  reviewCount?: number;
  imageUrls?: string[];
  highlights?: string[];
  policies?: string[];
  mapArea?: string;
  nearbyPlaces?: string[];
}

export interface CreateHotelRequest {
  hotelCode?: string;
  name: string;
  legalName?: string;
  propertyTypeCode?: string;
  description?: string;
  starRating?: number;
  establishedYear?: number;
  defaultCurrencyCode?: string;
  timeZoneCode?: string;
  defaultLanguageCode?: string;
  checkInTime: string;
  checkOutTime: string;
  earlyCheckInAllowed?: boolean;
  lateCheckoutAllowed?: boolean;
  minimumBookingNights?: number;
  maximumBookingNights?: number;
  advanceBookingDays?: number;
  sameDayBookingAllowed?: boolean;
  autoRoomAssignment?: boolean;
  overbookingAllowed?: boolean;
  housekeepingRequiredBeforeCheckIn?: boolean;
  defaultRoomStatusOnCheckout?: string;
  addressType?: string;
  addressLine1?: string;
  addressLine2?: string;
  landmark?: string;
  city?: string;
  state?: string;
  country?: string;
  pincode?: string;
  latitude?: number;
  longitude?: number;
  mapUrl?: string;
  primaryPhone?: string;
  alternatePhone?: string;
  whatsAppNumber?: string;
  primaryEmail?: string;
  reservationEmail?: string;
  supportEmail?: string;
  websiteUrl?: string;
  managerMobile?: string;
  taxRegistrationType?: string;
  taxRegistrationNumber?: string;
  businessIdType?: string;
  businessIdNumber?: string;
  legalBillingName?: string;
  placeOfSupply?: string;
  stateCode?: string;
  taxApplicable?: boolean;
  defaultAdvancePercentage?: number;
  allowPayAtHotel?: boolean;
  allowOnlinePayment?: boolean;
  allowPartialPayment?: boolean;
  idProofRequired?: boolean;
  idProofRequiredAt?: string;
  minimumGuestAge?: number;
  childrenAllowed?: boolean;
  childAgeLimit?: number;
  petsAllowed?: boolean;
  smokingAllowed?: boolean;
  unmarriedCouplesAllowed?: boolean;
  localIdAllowed?: boolean;
  termsAndConditions?: string;
  privacyPolicyText?: string;
  logoFileName?: string;
  logoFileUrl?: string;
  sendBookingConfirmationEmail?: boolean;
  sendBookingConfirmationSms?: boolean;
  sendBookingConfirmationWhatsApp?: boolean;
  senderEmailName?: string;
  replyToEmail?: string;
  smsSenderId?: string;
  whatsAppBusinessNumber?: string;
  amenityIds: number[];
}

export type UpdateHotelRequest = Partial<CreateHotelRequest>;

export interface HotelSearchQuery {
  city: string;
  checkIn: string;
  checkOut: string;
  guestCount: number;
}

export interface HotelSearchResult {
  hotels: HotelSummary[];
  totalCount: number;
}
