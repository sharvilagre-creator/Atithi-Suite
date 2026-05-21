import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { BookingPlannerService } from './booking-planner.service';

describe('BookingPlannerService', () => {
  let service: BookingPlannerService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(BookingPlannerService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('serializes planner filters into query parameters', () => {
    service.planner('hotel-1', {
      fromDate: '2026-05-10',
      toDate: '2026-05-16',
      view: 'week',
      roomTypeId: 'room-type-1',
      floorId: 2,
      bookingStatus: 'Confirmed',
      paymentStatus: 'Paid',
      bookingSourceId: 3,
      search: ' Raj ',
    }).subscribe(response => expect(response.rooms).toEqual([]));

    const request = http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/booking-planner');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('fromDate')).toBe('2026-05-10');
    expect(request.request.params.get('toDate')).toBe('2026-05-16');
    expect(request.request.params.get('view')).toBe('week');
    expect(request.request.params.get('roomTypeId')).toBe('room-type-1');
    expect(request.request.params.get('floorId')).toBe('2');
    expect(request.request.params.get('bookingStatus')).toBe('Confirmed');
    expect(request.request.params.get('paymentStatus')).toBe('Paid');
    expect(request.request.params.get('bookingSourceId')).toBe('3');
    expect(request.request.params.get('search')).toBe('Raj');
    request.flush(emptyPlannerResponse());
  });

  it('serializes day and month summary requests', () => {
    service.daySummary('hotel-1', {
      date: '2026-05-10',
      roomTypeId: 'room-type-1',
      paymentStatus: 'Partial',
    }).subscribe(response => expect(response.arrivals).toEqual([]));

    const dayRequest = http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/booking-summary/day');
    expect(dayRequest.request.params.get('date')).toBe('2026-05-10');
    expect(dayRequest.request.params.get('roomTypeId')).toBe('room-type-1');
    expect(dayRequest.request.params.get('paymentStatus')).toBe('Partial');
    dayRequest.flush({
      hotelId: 'hotel-1',
      date: '2026-05-10',
      summary: emptySummary(),
      arrivals: [],
      departures: [],
      inHouseGuests: [],
      rooms: [],
    });

    service.monthSummary('hotel-1', {
      year: 2026,
      month: 5,
      bookingStatus: 'Confirmed',
    }).subscribe(response => expect(response.dailySummaries).toEqual([]));

    const monthRequest = http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/booking-summary/month');
    expect(monthRequest.request.params.get('year')).toBe('2026');
    expect(monthRequest.request.params.get('month')).toBe('5');
    expect(monthRequest.request.params.get('bookingStatus')).toBe('Confirmed');
    monthRequest.flush({
      hotelId: 'hotel-1',
      year: 2026,
      month: 5,
      fromDate: '2026-05-01',
      toDate: '2026-05-31',
      summary: emptySummary(),
      dailySummaries: [],
    });
  });
});

function emptyPlannerResponse() {
  return {
    hotelId: 'hotel-1',
    fromDate: '2026-05-10',
    toDate: '2026-05-16',
    view: 'week',
    rooms: [],
    bookings: [],
    roomBlocks: [],
    maintenanceBlocks: [],
    dailySummaries: [],
    summary: emptySummary(),
  };
}

function emptySummary() {
  return {
    arrivals: 0,
    departures: 0,
    inHouse: 0,
    availableRooms: 0,
    blockedRooms: 0,
    maintenanceRooms: 0,
    occupancyPercentage: 0,
    revenue: 0,
  };
}
