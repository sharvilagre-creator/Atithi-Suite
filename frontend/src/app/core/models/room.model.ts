export interface RoomType {
  roomTypeId: string;
  hotelId: string;
  name: string;
  description: string;
  maxGuests: number;
  basePricePerNight: number;
  imageUrls: string[];
  isActive: boolean;
  sizeSqFt?: number;
  bedType?: string;
  availableRooms?: number;
  features?: string[];
  refundable?: boolean;
  breakfastIncluded?: boolean;
}

export interface RoomAvailability {
  date: string;
  isAvailable: boolean;
  blockedByOwner: boolean;
}

export interface CreateRoomTypeRequest {
  hotelId: string;
  name: string;
  description: string;
  maxGuests: number;
  basePricePerNight: number;
  imageUrls?: string[];
}

export interface BlockDatesRequest {
  roomTypeId: string;
  dates: string[];
}
