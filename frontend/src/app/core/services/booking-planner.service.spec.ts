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

  it('posts move and resize preview/apply requests to controlled workflow endpoints', () => {
    const movePreview = {
      hotelId: 'hotel-1',
      bookingId: 'booking-1',
      roomAssignmentId: 'assignment-1',
      fromRoomId: 'room-101',
      toRoomId: 'room-205',
      oldCheckInDate: '2026-05-10',
      oldCheckoutDate: '2026-05-13',
      newCheckInDate: '2026-05-12',
      newCheckoutDate: '2026-05-15',
      bookingRowVersion: 'AAAAAAAAB9E=',
    };

    service.movePreview(movePreview).subscribe(response => expect(response.canMove).toBe(true));
    const movePreviewRequest = http.expectOne('/api/v1/booking-planner/move-preview');
    expect(movePreviewRequest.request.method).toBe('POST');
    expect(movePreviewRequest.request.body).toEqual(movePreview);
    movePreviewRequest.flush({ canMove: true, requiresConfirmation: true, requiresManagerApproval: false, movementType: 'RoomAndDateChange', oldTotalAmount: 10000, newTotalAmount: 12000, differenceAmount: 2000, paymentImpact: 'BalanceIncreased', inventoryImpact: 'Available', warnings: [], errors: [] });

    const moveApply = {
      hotelId: 'hotel-1',
      bookingId: 'booking-1',
      roomAssignmentId: 'assignment-1',
      toRoomId: 'room-205',
      newCheckInDate: '2026-05-12',
      newCheckoutDate: '2026-05-15',
      reason: 'Guest requested date change',
      bookingRowVersion: 'AAAAAAAAB9E=',
      previewToken: 'preview-token',
    };

    service.move(moveApply).subscribe(response => expect(response.success).toBe(true));
    const moveRequest = http.expectOne('/api/v1/booking-planner/move');
    expect(moveRequest.request.method).toBe('POST');
    expect(moveRequest.request.body).toEqual(moveApply);
    moveRequest.flush({ success: true, message: 'Booking moved successfully.', data: { bookingId: 'booking-1', bookingNumber: 'BK-1', newRoomNumber: '205', newCheckInDate: '2026-05-12', newCheckoutDate: '2026-05-15', newGrandTotal: 12000, paymentStatus: 'PartiallyPaid', bookingRowVersion: 'row-version' } });

    const resizePreview = {
      hotelId: 'hotel-1',
      bookingId: 'booking-1',
      roomAssignmentId: 'assignment-1',
      oldCheckInDate: '2026-05-10',
      oldCheckoutDate: '2026-05-13',
      newCheckInDate: '2026-05-10',
      newCheckoutDate: '2026-05-15',
      bookingRowVersion: 'AAAAAAAAB9E=',
    };

    service.resizePreview(resizePreview).subscribe(response => expect(response.canResize).toBe(true));
    const resizePreviewRequest = http.expectOne('/api/v1/booking-planner/resize-preview');
    expect(resizePreviewRequest.request.method).toBe('POST');
    expect(resizePreviewRequest.request.body).toEqual(resizePreview);
    resizePreviewRequest.flush({ canResize: true, resizeType: 'ExtendStay', oldNights: 3, newNights: 5, oldTotalAmount: 12000, newTotalAmount: 20000, differenceAmount: 8000, inventoryAvailable: true, paymentImpact: 'BalanceIncreased', warnings: [], errors: [] });

    const resizeApply = {
      hotelId: 'hotel-1',
      bookingId: 'booking-1',
      roomAssignmentId: 'assignment-1',
      newCheckInDate: '2026-05-10',
      newCheckoutDate: '2026-05-15',
      reason: 'Extend stay',
      bookingRowVersion: 'AAAAAAAAB9E=',
      previewToken: 'preview-token',
    };

    service.resize(resizeApply).subscribe(response => expect(response.success).toBe(true));
    const resizeRequest = http.expectOne('/api/v1/booking-planner/resize');
    expect(resizeRequest.request.method).toBe('POST');
    expect(resizeRequest.request.body).toEqual(resizeApply);
    resizeRequest.flush({ success: true, message: 'Booking dates updated successfully.', data: { bookingId: 'booking-1', bookingNumber: 'BK-1', newCheckInDate: '2026-05-10', newCheckoutDate: '2026-05-15', newNights: 5, newGrandTotal: 20000, paymentStatus: 'PartiallyPaid', bookingRowVersion: 'row-version' } });
  });

  it('uses quick-view and split/merge workflow endpoints', () => {
    service.quickView('booking-1', 'hotel-1').subscribe(response => expect(response.bookingNumber).toBe('BK-1'));
    const quickViewRequest = http.expectOne(req => req.url === '/api/v1/bookings/booking-1/quick-view');
    expect(quickViewRequest.request.method).toBe('GET');
    expect(quickViewRequest.request.params.get('hotelId')).toBe('hotel-1');
    quickViewRequest.flush({ bookingId: 'booking-1', bookingNumber: 'BK-1', guestName: 'Raj Patel', bookingStatus: 'Confirmed', paymentStatus: 'Paid', checkInDate: '2026-05-10', checkoutDate: '2026-05-15', balanceAmount: 0, bookingRowVersion: 'row-version', allowedActions: ['QuickView'] });

    service.modificationHistory('booking-1', 'hotel-1').subscribe(response => expect(response[0].actionType).toBe('Resize'));
    const historyRequest = http.expectOne(req => req.url === '/api/v1/bookings/booking-1/modification-history');
    expect(historyRequest.request.method).toBe('GET');
    expect(historyRequest.request.params.get('hotelId')).toBe('hotel-1');
    historyRequest.flush([
      {
        id: 'history-1',
        hotelId: 'hotel-1',
        bookingId: 'booking-1',
        actionType: 'Resize',
        oldValueJson: '{}',
        newValueJson: '{}',
        reason: 'Guest extended stay',
        modifiedBy: 'user-1',
        modifiedByName: 'Admin AtithiSuite',
        modifiedOnUtc: '2026-05-28T09:00:00Z',
      },
    ]);

    const splitPreview = {
      hotelId: 'hotel-1',
      currentRoomAssignmentId: 'assignment-1',
      splitDate: '2026-05-12',
      newRoomId: 'room-205',
      reason: 'Room maintenance',
      bookingRowVersion: 'AAAAAAAAB9E=',
    };

    service.splitPreview('booking-1', splitPreview).subscribe(response => expect(response.canSplit).toBe(true));
    const splitPreviewRequest = http.expectOne('/api/v1/bookings/booking-1/room-split-preview');
    expect(splitPreviewRequest.request.method).toBe('POST');
    expect(splitPreviewRequest.request.body).toEqual(splitPreview);
    splitPreviewRequest.flush({ canSplit: true, splitDate: '2026-05-12', segments: [], priceImpact: 'NoChange', warnings: [], errors: [] });

    service.split('booking-1', { ...splitPreview, reason: 'Room maintenance', previewToken: 'preview-token' }).subscribe(response => expect(response.success).toBe(true));
    const splitRequest = http.expectOne('/api/v1/bookings/booking-1/room-split');
    expect(splitRequest.request.method).toBe('POST');
    splitRequest.flush({ success: true, message: 'Room stay split successfully.', segments: [] });

    const mergePreview = {
      hotelId: 'hotel-1',
      assignmentIds: ['assignment-1', 'assignment-2'],
      targetRoomId: 'room-205',
      reason: 'Same room available',
      bookingRowVersion: 'AAAAAAAAB9E=',
    };

    service.mergePreview('booking-1', mergePreview).subscribe(response => expect(response.canMerge).toBe(true));
    const mergePreviewRequest = http.expectOne('/api/v1/bookings/booking-1/room-merge-preview');
    expect(mergePreviewRequest.request.method).toBe('POST');
    expect(mergePreviewRequest.request.body).toEqual(mergePreview);
    mergePreviewRequest.flush({ canMerge: true, mergedFromDate: '2026-05-10', mergedToDate: '2026-05-15', targetRoomNumber: '205', availabilityImpact: 'Available', priceImpact: 'NoChange', warnings: [], errors: [] });

    service.merge('booking-1', { ...mergePreview, reason: 'Same room available', previewToken: 'preview-token' }).subscribe(response => expect(response.success).toBe(true));
    const mergeRequest = http.expectOne('/api/v1/bookings/booking-1/room-merge');
    expect(mergeRequest.request.method).toBe('POST');
    mergeRequest.flush({ success: true, message: 'Room segments merged successfully.', segment: { roomAssignmentId: 'assignment-1', roomNumber: '205', fromDate: '2026-05-10', toDate: '2026-05-15' } });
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
