export interface RoomType {
  roomTypeId: string;
  hotelId: string;
  slug?: string;
  languageCode?: string | null;
  translationFallbackUsed?: boolean | null;
  seoTitle?: string | null;
  seoDescription?: string | null;
  name: string;
  description: string;
  maxGuests: number;
  basePricePerNight: number;
  imageUrls: string[];
  isActive: boolean;
  ratePlanId?: string;
  ratePlanName?: string;
  availabilityOptionId?: string;
  quoteId?: string;
  roomCharges?: number;
  tax?: number;
  discount?: number;
  totalAmount?: number;
  currencyCode?: string;
  sizeSqFt?: number;
  bedType?: string;
  availableRooms?: number;
  features?: string[];
  refundable?: boolean;
  breakfastIncluded?: boolean;
}

export interface CreateRoomTypeRequest {
  hotelId: string;
  name: string;
  description: string;
  maxGuests: number;
  basePricePerNight: number;
  imageUrls?: string[];
}

export function hasLiveRoomRate(room: Pick<RoomType, 'ratePlanId' | 'availabilityOptionId' | 'quoteId'> | null | undefined) {
  return Boolean(room?.ratePlanId && (room.availabilityOptionId || room.quoteId));
}
