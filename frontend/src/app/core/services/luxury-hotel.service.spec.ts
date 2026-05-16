import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { LuxuryHotelService } from './luxury-hotel.service';

describe('LuxuryHotelService', () => {
  let service: LuxuryHotelService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(LuxuryHotelService);
  });

  it('searches available Mumbai rooms from static data', async () => {
    const rooms = await firstValueFrom(service.searchRooms({
      destination: 'Mumbai',
      checkIn: '2026-06-01',
      checkOut: '2026-06-03',
      guests: 2,
      rooms: 1,
      promoCode: '',
    }));
    const roomNames = rooms.map(room => room.name);

    expect(roomNames).toContain('Deluxe Room');
    expect(roomNames).toContain('Ocean View Suite');
  });

  it('returns an empty state for unsupported destinations', async () => {
    const rooms = await firstValueFrom(service.searchRooms({
      destination: 'Delhi',
      checkIn: '2026-06-01',
      checkOut: '2026-06-03',
      guests: 2,
      rooms: 1,
      promoCode: '',
    }));

    expect(rooms).toHaveLength(0);
  });

  it('calculates discounts, add-ons, taxes, and service fee for a draft', () => {
    const draft = service.createDraft({
      roomTypeId: 'deluxe-room',
      hotelId: 'sun-n-sand-mumbai',
      slug: 'deluxe-room',
      name: 'Deluxe Room',
      description: 'Room',
      maxGuests: 2,
      basePricePerNight: 10000,
      imageUrls: ['room.jpg'],
      isActive: true,
      sizeSqFt: 260,
      bedType: 'King',
      availableRooms: 2,
      features: [],
      refundable: true,
      breakfastIncluded: false,
      longDescription: 'Long room',
      capacityLabel: 'Up to 2 guests',
      policies: ['Policy'],
      gallery: ['room.jpg'],
    }, {
      checkIn: '2026-06-01',
      checkOut: '2026-06-04',
      guests: 2,
      rooms: 1,
      promoCode: 'SUNSET10',
    });

    const price = service.calculatePrice(draft, [{ id: 'spa', title: 'Spa', description: 'Spa', price: 3000 }], 'SUNSET10');

    expect(price.nights).toBe(3);
    expect(price.baseAmount).toBe(30000);
    expect(price.discountAmount).toBe(3000);
    expect(price.addOnsTotal).toBe(3000);
    expect(price.serviceFee).toBe(900);
    expect(price.totalAmount).toBeGreaterThan(price.baseAmount);
  });
});
