import type { CreateRoomTypeRequest, RoomType } from './room.model';

describe('room model legacy removal', () => {
  it('keeps room type data on room-type inventory fields', () => {
    const roomType: RoomType = {
      roomTypeId: 'room-type-1',
      hotelId: 'hotel-1',
      name: 'Deluxe',
      description: 'City view',
      maxGuests: 2,
      basePricePerNight: 5000,
      imageUrls: [],
      isActive: true,
      availableRooms: 3,
    };

    const createRequest: CreateRoomTypeRequest = {
      hotelId: 'hotel-1',
      name: 'Deluxe',
      description: 'City view',
      maxGuests: 2,
      basePricePerNight: 5000,
    };

    expect(roomType.availableRooms).toBe(3);
    expect(createRequest.hotelId).toBe('hotel-1');
  });
});
