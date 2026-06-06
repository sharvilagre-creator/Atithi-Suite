import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CustomerBookingMockService, customerDemoDataEnabled } from './customer-booking-mock.service';

describe('CustomerBookingMockService', () => {
  it('requires an explicit environment flag before demo customer data is enabled', () => {
    expect(customerDemoDataEnabled({ customerDemoDataEnabled: true })).toBe(true);
    expect(customerDemoDataEnabled({ production: true, customerDemoDataEnabled: true })).toBe(false);
    expect(customerDemoDataEnabled({ customerDemoDataEnabled: false })).toBe(false);
    expect(customerDemoDataEnabled({})).toBe(false);
  });

  it('serves demo public hotel data only for local demo mode', async () => {
    TestBed.configureTestingModule({});
    const service = TestBed.inject(CustomerBookingMockService);

    const featured = await firstValueFrom(service.getFeaturedHotels());

    expect(featured.length).toBeGreaterThan(0);
  });

  it('does not create or expose dummy bookings when demo mode is disabled', async () => {
    const previous = environment.customerDemoDataEnabled;

    try {
      environment.customerDemoDataEnabled = false;
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({});
      const service = TestBed.inject(CustomerBookingMockService);

      const bookings = await firstValueFrom(service.getBookings('All'));
      const booking = await firstValueFrom(service.getBooking('BK-24091'));

      expect(bookings.items).toEqual([]);
      expect(booking).toBeNull();
      await expect(firstValueFrom(service.createBooking(draft(), {
        firstName: 'Asha',
        lastName: 'Patel',
        email: 'asha@example.test',
        phone: '+919876543210',
      }, 'Pay at hotel', ''))).rejects.toThrow('Demo booking creation is disabled');
    } finally {
      environment.customerDemoDataEnabled = previous;
      TestBed.resetTestingModule();
    }
  });
});

function draft() {
  return {
    hotelId: 'hotel-1',
    hotelName: 'Shiv Sai',
    roomTypeId: 'room-1',
    roomTypeName: 'Deluxe',
    checkIn: '2026-06-01',
    checkOut: '2026-06-04',
    guestCount: 2,
    rooms: 1,
    basePricePerNight: 2500,
  };
}
